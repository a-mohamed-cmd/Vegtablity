Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Globalization
Imports System.Windows
Imports System.Windows.Data
Imports System.Windows.Input
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class StockTakeViewModel
        Inherits BaseViewModel

        ' Events
        Public Event RequestSnackbar(message As String)
        Public Event StockTakeLoaded As Action
        Public Event RequestFocusFirstUncounted As Action

        Private ReadOnly _stockTakeService As New StockTakeService()
        Private ReadOnly _productService As New ProductService()
        Private ReadOnly _inventoryService As New InventoryService()
        Private ReadOnly _warehouseService As New WarehouseService()

        ' Products for Autocomplete (filtered by selected warehouse & IncludeZeroStock)
        Private _availableProducts As New ObservableCollection(Of Product)()
        Public Property AvailableProducts As ObservableCollection(Of Product)
            Get
                Return _availableProducts
            End Get
            Set(value As ObservableCollection(Of Product))
                SetProperty(_availableProducts, value)
            End Set
        End Property

        ' Warehouses
        Private _warehouses As ObservableCollection(Of Warehouse)
        Public Property Warehouses As ObservableCollection(Of Warehouse)
            Get
                Return _warehouses
            End Get
            Set(value As ObservableCollection(Of Warehouse))
                SetProperty(_warehouses, value)
            End Set
        End Property

        Public Property FilteredWarehouses As New ObservableCollection(Of Warehouse)()

        Private _includeZeroStock As Boolean = False
        Public Property IncludeZeroStock As Boolean
            Get
                Return _includeZeroStock
            End Get
            Set(value As Boolean)
                If SetProperty(_includeZeroStock, value) Then
                    LoadProductsForCurrentWarehouse()
                End If
            End Set
        End Property

        ' History
        Private _stockTakeHistory As ObservableCollection(Of StockTakeHeader)
        Public Property StockTakeHistory As ObservableCollection(Of StockTakeHeader)
            Get
                Return _stockTakeHistory
            End Get
            Set(value As ObservableCollection(Of StockTakeHeader))
                SetProperty(_stockTakeHistory, value)
            End Set
        End Property

        Public Property FilteredStockTakeHistory As New ObservableCollection(Of StockTakeHeader)()

        Private _historySearchText As String = ""
        Public Property HistorySearchText As String
            Get
                Return _historySearchText
            End Get
            Set(value As String)
                If SetProperty(_historySearchText, value) Then
                    OnPropertyChanged(NameOf(HasHistoryFilter))
                    FilterHistory()
                End If
            End Set
        End Property

        Private _historyStatusFilter As Integer = 0 ' 0: All, 1: Pending (مسودة), 2: Approved (معتمد)
        Public Property HistoryStatusFilter As Integer
            Get
                Return _historyStatusFilter
            End Get
            Set(value As Integer)
                If SetProperty(_historyStatusFilter, value) Then
                    OnPropertyChanged(NameOf(HasHistoryFilter))
                    FilterHistory()
                End If
            End Set
        End Property

        Public ReadOnly Property HasHistoryFilter As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(HistorySearchText) OrElse HistoryStatusFilter <> 0
            End Get
        End Property

        Private _selectedStockTake As StockTakeHeader
        Public Property SelectedStockTake As StockTakeHeader
            Get
                Return _selectedStockTake
            End Get
            Set(value As StockTakeHeader)
                _selectedStockTake = value
                OnPropertyChanged(NameOf(SelectedStockTake))
                If value IsNot Nothing Then
                    OpenStockTakeInEditor(value)
                End If
                CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        ' يُستدعى من Code-Behind لإعادة فتح السجل عند النقر عليه في السجل
        Public Sub ForceLoadDetails(header As StockTakeHeader)
            If header Is Nothing Then Return
            If IsEditing AndAlso CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.StockTakeID = header.StockTakeID AndAlso Object.ReferenceEquals(CurrentStockTake, header) Then
                Return
            End If
            OpenStockTakeInEditor(header)
            CommandManager.InvalidateRequerySuggested()
        End Sub

        ' Current Stock Take
        Private _currentStockTake As StockTakeHeader
        Public Property CurrentStockTake As StockTakeHeader
            Get
                Return _currentStockTake
            End Get
            Set(value As StockTakeHeader)
                If _currentStockTake IsNot Nothing Then
                    RemoveHandler _currentStockTake.PropertyChanged, AddressOf CurrentStockTake_PropertyChanged
                End If
                SetProperty(_currentStockTake, value)
                If _currentStockTake IsNot Nothing Then
                    AddHandler _currentStockTake.PropertyChanged, AddressOf CurrentStockTake_PropertyChanged
                End If
                _detailSearchText = String.Empty
                OnPropertyChanged(NameOf(DetailSearchText))
                OnPropertyChanged(NameOf(HasDetailSearch))
                LoadProductsForCurrentWarehouse()
                RefreshDetailsViewSource()
                NotifyActionButtonStates()
            End Set
        End Property

        Private _detailsView As ICollectionView
        Public Property DetailsView As ICollectionView
            Get
                Return _detailsView
            End Get
            Private Set(value As ICollectionView)
                SetProperty(_detailsView, value)
            End Set
        End Property

        Private _detailSearchText As String = String.Empty
        Public Property DetailSearchText As String
            Get
                Return _detailSearchText
            End Get
            Set(value As String)
                Dim nextVal = If(value, String.Empty)
                If SetProperty(_detailSearchText, nextVal) Then
                    OnPropertyChanged(NameOf(HasDetailSearch))
                    ApplyDetailsSearchFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasDetailSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(DetailSearchText)
            End Get
        End Property

        Public ReadOnly Property VisibleDetailsCount As Integer
            Get
                If DetailsView Is Nothing Then Return 0
                Dim cnt As Integer = 0
                For Each item In DetailsView
                    Dim det = TryCast(item, StockTakeDetails)
                    If det IsNot Nothing AndAlso det.ProductID > 0 Then
                        cnt += 1
                    End If
                Next
                Return cnt
            End Get
        End Property

        Public ReadOnly Property DetailsFilterSummaryText As String
            Get
                If Not HasDetailSearch Then Return String.Empty
                Return $"عرض {VisibleDetailsCount} من {TotalDetailsCount}"
            End Get
        End Property

        Private _isHeaderCardExpanded As Boolean = True
        Public Property IsHeaderCardExpanded As Boolean
            Get
                Return _isHeaderCardExpanded
            End Get
            Set(value As Boolean)
                If SetProperty(_isHeaderCardExpanded, value) Then
                    OnPropertyChanged(NameOf(HeaderToggleIcon))
                End If
            End Set
        End Property

        Public ReadOnly Property HeaderToggleIcon As String
            Get
                Return If(IsHeaderCardExpanded, "▲", "▼")
            End Get
        End Property

        Public ReadOnly Property SelectedWarehouseSummary As String
            Get
                If CurrentStockTake Is Nothing OrElse CurrentStockTake.WarehouseID <= 0 Then
                    Return "غير محدد"
                End If
                Dim wh = Warehouses?.FirstOrDefault(Function(w) w.WarehouseID = CurrentStockTake.WarehouseID)
                Return If(wh IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(wh.WarehouseName), wh.WarehouseName, $"#{CurrentStockTake.WarehouseID}")
            End Get
        End Property

        Public Sub RefreshDetailsViewSource()
            If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Details IsNot Nothing Then
                Dim view = CollectionViewSource.GetDefaultView(CurrentStockTake.Details)
                view.Filter = AddressOf FilterDetailItem
                DetailsView = view
            Else
                DetailsView = Nothing
            End If
            ApplyDetailsSearchFilter()
        End Sub

        Private Sub ApplyDetailsSearchFilter()
            If DetailsView IsNot Nothing Then
                DetailsView.Refresh()
            End If
            OnPropertyChanged(NameOf(VisibleDetailsCount))
            OnPropertyChanged(NameOf(DetailsFilterSummaryText))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Shared Function NormalizeSearchText(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return String.Empty
            Dim sb As New System.Text.StringBuilder(raw.Length)
            For Each ch In raw.Trim()
                Select Case ch
                    Case "٠"c, "۰"c : sb.Append("0"c)
                    Case "١"c, "۱"c : sb.Append("1"c)
                    Case "٢"c, "۲"c : sb.Append("2"c)
                    Case "٣"c, "۳"c : sb.Append("3"c)
                    Case "٤"c, "۴"c : sb.Append("4"c)
                    Case "٥"c, "۵"c : sb.Append("5"c)
                    Case "٦"c, "۶"c : sb.Append("6"c)
                    Case "٧"c, "۷"c : sb.Append("7"c)
                    Case "٨"c, "۸"c : sb.Append("8"c)
                    Case "٩"c, "۹"c : sb.Append("9"c)
                    Case "٫"c : sb.Append("."c)
                    Case Else : sb.Append(ch)
                End Select
            Next
            Return sb.ToString()
        End Function

        Private Function FilterDetailItem(obj As Object) As Boolean
            Dim detail = TryCast(obj, StockTakeDetails)
            If detail Is Nothing Then Return False

            Dim normalizedQuery = NormalizeSearchText(DetailSearchText)
            If String.IsNullOrWhiteSpace(normalizedQuery) Then Return True

            ' إبقاء الأسطر الفارغة المضافة حديثاً ظاهرة لسهولة الإدخال المباشر
            If detail.ProductID <= 0 AndAlso
               String.IsNullOrWhiteSpace(detail.ProductCode) AndAlso
               String.IsNullOrWhiteSpace(detail.ProductName) Then
                Return True
            End If

            Dim terms = normalizedQuery.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
            If terms.Length = 0 Then Return True

            Dim statusKeywords = If(detail.IsCounted, "مجرود تم مكتمل", "غير مجرود متبقي معلق")
            Dim rowIndexText = String.Join(" ",
                detail.ProductID.ToString(CultureInfo.InvariantCulture),
                If(detail.ProductCode, String.Empty),
                If(detail.ProductName, String.Empty),
                detail.SystemQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                detail.SystemQuantity.ToString("N3", CultureInfo.InvariantCulture),
                detail.ActualQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                detail.ActualQuantity.ToString("N3", CultureInfo.InvariantCulture),
                detail.DifferenceQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                detail.DifferenceQuantity.ToString("N3", CultureInfo.InvariantCulture),
                detail.CostPrice.ToString("0.###", CultureInfo.InvariantCulture),
                detail.CostPrice.ToString("N3", CultureInfo.InvariantCulture),
                detail.DifferenceValue.ToString("0.###", CultureInfo.InvariantCulture),
                detail.DifferenceValue.ToString("N3", CultureInfo.InvariantCulture),
                statusKeywords)

            For Each term In terms
                If rowIndexText.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 Then
                    Return False
                End If
            Next
            Return True
        End Function

        Public ReadOnly Property IsStockTakeEditable As Boolean
            Get
                Return CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Status <> "Approved"
            End Get
        End Property

        Public ReadOnly Property IsCurrentStockTakeLocked As Boolean
            Get
                Return Not IsStockTakeEditable
            End Get
        End Property

        Public ReadOnly Property HasValidDetails As Boolean
            Get
                Return CurrentStockTake IsNot Nothing AndAlso
                       CurrentStockTake.Details IsNot Nothing AndAlso
                       CurrentStockTake.Details.Any(Function(d) d IsNot Nothing AndAlso d.ProductID > 0)
            End Get
        End Property

        Public ReadOnly Property CanChangeWarehouse As Boolean
            Get
                If CurrentStockTake Is Nothing OrElse Not IsStockTakeEditable Then Return False
                If CurrentStockTake.StockTakeID > 0 Then Return False
                Return Not HasValidDetails
            End Get
        End Property

        Public ReadOnly Property IsWarehouseLockedHintVisible As Boolean
            Get
                Return IsStockTakeEditable AndAlso Not CanChangeWarehouse
            End Get
        End Property

        Public ReadOnly Property CanShowClearDetailsButton As Boolean
            Get
                Return IsStockTakeEditable AndAlso CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.StockTakeID <= 0 AndAlso HasValidDetails
            End Get
        End Property

        Public ReadOnly Property CanShowAddNewButton As Boolean
            Get
                Return CanAddNew()
            End Get
        End Property

        Public ReadOnly Property CanShowSaveButton As Boolean
            Get
                Return CanSave()
            End Get
        End Property

        Public ReadOnly Property CanShowApproveButton As Boolean
            Get
                Return IsEditing AndAlso CanApprove()
            End Get
        End Property

        Public ReadOnly Property CanShowPrintButton As Boolean
            Get
                Return IsEditing AndAlso CanPrintStockTake()
            End Get
        End Property

        Public ReadOnly Property CanShowImportButtons As Boolean
            Get
                Return CanImport()
            End Get
        End Property

        Public ReadOnly Property CanShowAddItemButton As Boolean
            Get
                Return CanImport()
            End Get
        End Property

        Public ReadOnly Property CanShowCancelButton As Boolean
            Get
                Return IsEditing
            End Get
        End Property

        Private Sub NotifyActionButtonStates()
            IsWarehouseEnabled = CanChangeWarehouse
            OnPropertyChanged(NameOf(IsStockTakeEditable))
            OnPropertyChanged(NameOf(IsCurrentStockTakeLocked))
            OnPropertyChanged(NameOf(HasValidDetails))
            OnPropertyChanged(NameOf(CanChangeWarehouse))
            OnPropertyChanged(NameOf(IsWarehouseLockedHintVisible))
            OnPropertyChanged(NameOf(CanShowClearDetailsButton))
            OnPropertyChanged(NameOf(CanShowAddNewButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowApproveButton))
            OnPropertyChanged(NameOf(CanShowPrintButton))
            OnPropertyChanged(NameOf(CanShowImportButtons))
            OnPropertyChanged(NameOf(CanShowAddItemButton))
            OnPropertyChanged(NameOf(CanShowCancelButton))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private _lockedWarehouseId As Integer = 0
        Private _isRevertingWarehouse As Boolean = False

        Public Sub HandleWarehouseSelection(selectedWarehouse As Warehouse)
            If CurrentStockTake Is Nothing OrElse Not IsStockTakeEditable Then Return
            Dim newWhId As Integer = If(selectedWarehouse IsNot Nothing, selectedWarehouse.WarehouseID, 0)
            If newWhId <= 0 OrElse newWhId = CurrentStockTake.WarehouseID Then Return

            ' 1) ورقة محفوظة مسبقاً: المستودع ثابت للورقة ولا يجوز تغييره نهائياً
            If CurrentStockTake.StockTakeID > 0 Then
                Errors.SnapMessageService.ShowWarning("لا يمكن تغيير المستودع بعد حفظ ورقة الجرد؛ كل ورقة جرد مخصصة لمستودع واحد فقط.", "تخصيص المستودع")
                RaiseEvent StockTakeLoaded()
                Return
            End If

            ' 2) ورقة جديدة وتحتوي بالفعل على أصناف: يمنع الخلط بين مخزنين إلا بتفريغ الأصناف السابقة
            If HasValidDetails Then
                Dim confirm = MessageBox.Show(
                    "تغيير المستودع سيؤدي إلى تفريغ كافة الأصناف الحالية المحمّلة للمستودع السابق حتى تبقى ورقة الجرد مخصصة لمستودع واحد فقط." & Environment.NewLine & Environment.NewLine & "هل تريد تفريغ الأصناف الحالية والانتقال للمستودع الجديد؟",
                    "تأكيد تغيير مستودع الجرد",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No,
                    MessageBoxOptions.RtlReading Or MessageBoxOptions.RightAlign)

                If confirm <> MessageBoxResult.Yes Then
                    RaiseEvent StockTakeLoaded()
                    Return
                End If

                ClearCurrentDetailsInternal()
            ElseIf CurrentStockTake.Details IsNot Nothing AndAlso CurrentStockTake.Details.Count > 0 Then
                ' تنظيف أي أسطر فارغة غير مختارة قبل الانتقال للمستودع الجديد
                CurrentStockTake.Details.Clear()
            End If

            _lockedWarehouseId = newWhId
            CurrentStockTake.WarehouseID = newWhId
        End Sub

        Private Sub ClearCurrentDetailsInternal()
            If CurrentStockTake Is Nothing Then Return
            If CurrentStockTake.Details Is Nothing Then
                CurrentStockTake.Details = New ObservableCollection(Of StockTakeDetails)()
            Else
                CurrentStockTake.Details.Clear()
            End If
            CurrentStockTake.TotalDifferenceValue = 0D
            DetailSearchText = String.Empty
            RefreshDetailsViewSource()
            SyncUsedProductsDimState()
            NotifyDetailsCountStats()
        End Sub

        Private Sub CurrentStockTake_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(StockTakeHeader.Status) Then
                NotifyActionButtonStates()
                Return
            End If
            If e.PropertyName = NameOf(StockTakeHeader.WarehouseID) AndAlso CurrentStockTake IsNot Nothing Then
                If _isRevertingWarehouse Then Return

                ' حراسة إلزامية ضد تغيير المستودع لأي ورقة محفوظة أو تحتوي أصنافاً من مخزن آخر
                If CurrentStockTake.StockTakeID > 0 AndAlso _lockedWarehouseId > 0 AndAlso CurrentStockTake.WarehouseID <> _lockedWarehouseId Then
                    _isRevertingWarehouse = True
                    Try
                        CurrentStockTake.WarehouseID = _lockedWarehouseId
                    Finally
                        _isRevertingWarehouse = False
                    End Try
                    RaiseEvent StockTakeLoaded()
                    Return
                End If

                If CurrentStockTake.StockTakeID <= 0 AndAlso HasValidDetails AndAlso _lockedWarehouseId > 0 AndAlso CurrentStockTake.WarehouseID <> _lockedWarehouseId Then
                    ClearCurrentDetailsInternal()
                End If

                _lockedWarehouseId = CurrentStockTake.WarehouseID
                OnPropertyChanged(NameOf(SelectedWarehouseSummary))
                LoadProductsForCurrentWarehouse()
                NotifyActionButtonStates()
            End If
        End Sub

        Private _isEditing As Boolean
        Public Property IsEditing As Boolean
            Get
                Return _isEditing
            End Get
            Set(value As Boolean)
                SetProperty(_isEditing, value)
                NotifyActionButtonStates()
            End Set
        End Property

        Private _isNewEntry As Boolean
        Public Property IsNewEntry As Boolean
            Get
                Return _isNewEntry
            End Get
            Set(value As Boolean)
                SetProperty(_isNewEntry, value)
                NotifyActionButtonStates()
            End Set
        End Property

        ' تحكم في تفعيل ComboBox المستودع
        Private _isWarehouseEnabled As Boolean = True
        Public Property IsWarehouseEnabled As Boolean
            Get
                Return _isWarehouseEnabled
            End Get
            Set(value As Boolean)
                SetProperty(_isWarehouseEnabled, value)
            End Set
        End Property

        ' Pagination (10 records per page)
        Private _currentPage As Integer = 1
        Public Property CurrentPage As Integer
            Get
                Return _currentPage
            End Get
            Set(value As Integer)
                SetProperty(_currentPage, value)
            End Set
        End Property

        Public Const PageSize As Integer = 10

        Private _totalRecords As Integer = 0
        Public Property TotalRecords As Integer
            Get
                Return _totalRecords
            End Get
            Set(value As Integer)
                SetProperty(_totalRecords, value)
            End Set
        End Property

        Public ReadOnly Property TotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(TotalRecords / CDbl(PageSize))))
            End Get
        End Property

        Public ReadOnly Property HasPreviousPage As Boolean
            Get
                Return CurrentPage > 1
            End Get
        End Property

        Public ReadOnly Property HasNextPage As Boolean
            Get
                Return CurrentPage < TotalPages
            End Get
        End Property

        Public ReadOnly Property PageInfo As String
            Get
                Return $"صفحة {CurrentPage} من {TotalPages} (إجمالي: {TotalRecords})"
            End Get
        End Property

        ' Commands
        Public ReadOnly Property HasDetails As Boolean
            Get
                Return CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Details IsNot Nothing AndAlso CurrentStockTake.Details.Count > 0
            End Get
        End Property

        Public ReadOnly Property TotalDetailsCount As Integer
            Get
                If CurrentStockTake Is Nothing OrElse CurrentStockTake.Details Is Nothing Then Return 0
                Return CurrentStockTake.Details.Where(Function(d) d.ProductID > 0).Count()
            End Get
        End Property

        Public ReadOnly Property CountedItemsCount As Integer
            Get
                If CurrentStockTake Is Nothing OrElse CurrentStockTake.Details Is Nothing Then Return 0
                Return CurrentStockTake.Details.Where(Function(d) d.ProductID > 0 AndAlso d.IsCounted).Count()
            End Get
        End Property

        Public ReadOnly Property UncountedItemsCount As Integer
            Get
                Return Math.Max(0, TotalDetailsCount - CountedItemsCount)
            End Get
        End Property

        Public ReadOnly Property ProgressSummaryText As String
            Get
                Return $"تم جرد: {CountedItemsCount} من {TotalDetailsCount}  •  متبقي: {UncountedItemsCount}"
            End Get
        End Property

        Public Sub NotifyDetailsCountStats()
            OnPropertyChanged(NameOf(HasDetails))
            OnPropertyChanged(NameOf(TotalDetailsCount))
            OnPropertyChanged(NameOf(CountedItemsCount))
            OnPropertyChanged(NameOf(UncountedItemsCount))
            OnPropertyChanged(NameOf(ProgressSummaryText))
            OnPropertyChanged(NameOf(VisibleDetailsCount))
            OnPropertyChanged(NameOf(DetailsFilterSummaryText))
            OnPropertyChanged(NameOf(SelectedWarehouseSummary))
            NotifyActionButtonStates()
        End Sub

        Public Sub SyncUsedProductsDimState()
            If AvailableProducts Is Nothing Then Return
            Dim usedIds As New HashSet(Of Integer)()
            If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Details IsNot Nothing Then
                For Each d In CurrentStockTake.Details
                    If d.ProductID > 0 Then usedIds.Add(d.ProductID)
                Next
            End If
            For Each p In AvailableProducts
                p.IsAlreadyInStockTake = usedIds.Contains(p.ProductID)
            Next
        End Sub

        Public Property AddNewCommand As ICommand
        Public Property SaveCommand As ICommand
        Public Property EditCommand As ICommand
        Public Property ApproveCommand As ICommand
        Public Property RefreshCommand As ICommand
        Public Property FetchSystemQuantityCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property ImportExcelCommand As ICommand
        Public Property ExportCsvCommand As ICommand
        Public Property LoadAllProductsCommand As ICommand
        Public Property PrintCommand As ICommand
        Public Property ApproveCardCommand As ICommand
        Public Property PrintCardCommand As ICommand
        Public Property ClearDetailsCommand As ICommand
        Public Property CancelCommand As ICommand
        Public Property ClearHistoryFilterCommand As ICommand
        Public Property ClearDetailSearchCommand As ICommand
        Public Property ToggleHeaderCardCommand As ICommand
        Public Property NextPageCommand As ICommand
        Public Property PreviousPageCommand As ICommand
        Public Property FirstPageCommand As ICommand
        Public Property LastPageCommand As ICommand

        Public Sub New()
            AddNewCommand = New RelayCommand(AddressOf AddNew, AddressOf CanAddNew)
            SaveCommand = New RelayCommand(AddressOf Save, AddressOf CanSave)
            EditCommand = New RelayCommand(AddressOf EditDraft, AddressOf CanEditDraft)
            ApproveCommand = New RelayCommand(AddressOf Approve, AddressOf CanApprove)
            RefreshCommand = New RelayCommand(AddressOf LoadHistory)
            FetchSystemQuantityCommand = New RelayCommand(AddressOf FetchSystemQuantity)
            DownloadTemplateCommand = New RelayCommand(AddressOf DownloadTemplate, AddressOf CanImport)
            ImportExcelCommand = New RelayCommand(AddressOf ImportFromExcel, AddressOf CanImport)
            ExportCsvCommand = New RelayCommand(AddressOf ExportStockTakeToCsv, AddressOf CanPrintStockTake)
            LoadAllProductsCommand = New RelayCommand(AddressOf ExecuteLoadAllProducts, AddressOf CanImport)
            PrintCommand = New RelayCommand(AddressOf PrintStockTake, AddressOf CanPrintStockTake)
            ClearDetailsCommand = New RelayCommand(AddressOf ExecuteClearDetails, Function() CanShowClearDetailsButton)
            ApproveCardCommand = New RelayCommand(AddressOf ExecuteApproveCard, AddressOf CanExecuteApproveCard)
            PrintCardCommand = New RelayCommand(AddressOf ExecutePrintCard, AddressOf CanExecutePrintCard)
            CancelCommand = New RelayCommand(AddressOf ExecuteCancel, Function() IsEditing)
            ClearHistoryFilterCommand = New RelayCommand(AddressOf ClearHistoryFilter, Function() HasHistoryFilter)
            ClearDetailSearchCommand = New RelayCommand(Sub(o) DetailSearchText = String.Empty, Function(o) HasDetailSearch)
            ToggleHeaderCardCommand = New RelayCommand(Sub(o) IsHeaderCardExpanded = Not IsHeaderCardExpanded)
            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            FirstPageCommand = New RelayCommand(AddressOf GoToFirstPage, Function() HasPreviousPage)
            LastPageCommand = New RelayCommand(AddressOf GoToLastPage, Function() HasNextPage)
            
            LoadStockTakePermissions()
            LoadWarehouses()
            LoadHistory()
            NotifyActionButtonStates()
        End Sub

        Private Sub LoadStockTakePermissions()
            LoadPermissions("StockTaking")
            If CurrentPermissions IsNot Nothing AndAlso CurrentPermissions.PermID = 0 AndAlso Services.Session.CurrentUser IsNot Nothing Then
                Dim legacyPerm = New PermissionService().GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "StockTake")
                If legacyPerm IsNot Nothing AndAlso legacyPerm.PermID > 0 Then
                    CurrentPermissions = legacyPerm
                End If
            End If
        End Sub

        Private Function CanAddNew() As Boolean
            Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd
        End Function

        Private Sub LoadProductsForCurrentWarehouse()
            Try
                If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.WarehouseID > 0 Then
                    Dim prods = _productService.GetProductsForRecipeIngredients(
                        CurrentStockTake.WarehouseID,
                        includeManufactured:=False,
                        onlyPositiveStock:=Not IncludeZeroStock,
                        forStockTake:=True)
                    AvailableProducts = New ObservableCollection(Of Product)(If(prods, New List(Of Product)()))
                    SyncUsedProductsDimState()
                Else
                    AvailableProducts = New ObservableCollection(Of Product)()
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل أصناف المخزن المحدد للجرد")
            End Try
        End Sub

        Private Sub LoadWarehouses()
            Try
                Dim list = _warehouseService.GetAllWarehouses()
                Warehouses = New ObservableCollection(Of Warehouse)(list)
                ApplyWarehouseFilter(String.Empty)
            Catch ex As Exception
                ' Log error
            End Try
        End Sub

        Public Sub ApplyWarehouseFilter(searchText As String)
            FilteredWarehouses.Clear()
            For Each w In WarehouseService.FilterWarehouses(Warehouses, searchText)
                FilteredWarehouses.Add(w)
            Next
        End Sub

        Private Sub LoadHistory()
            Try
                Dim result = _stockTakeService.GetStockTakeHistory(_currentPage, PageSize)
                Dim canEditPerm = (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit)
                Dim canPrintPerm = (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
                If result IsNot Nothing AndAlso result.Data IsNot Nothing Then
                    For Each item In result.Data
                        item.CanUserEditPermission = canEditPerm
                        item.CanUserPrintPermission = canPrintPerm
                    Next
                End If
                If StockTakeHistory Is Nothing Then
                    StockTakeHistory = New ObservableCollection(Of StockTakeHeader)(result.Data)
                Else
                    StockTakeHistory.Clear()
                    For Each item In result.Data
                        StockTakeHistory.Add(item)
                    Next
                End If
                _totalRecords = result.TotalCount
                NotifyPaginationChanged()
                FilterHistory()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل سجل الجرد")
            End Try
        End Sub

        Private Sub NotifyPaginationChanged()
            OnPropertyChanged(NameOf(CurrentPage))
            OnPropertyChanged(NameOf(TotalRecords))
            OnPropertyChanged(NameOf(TotalPages))
            OnPropertyChanged(NameOf(HasPreviousPage))
            OnPropertyChanged(NameOf(HasNextPage))
            OnPropertyChanged(NameOf(PageInfo))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Public Sub GoToNextPage()
            If HasNextPage Then
                CurrentPage += 1
                LoadHistory()
            End If
        End Sub

        Public Sub GoToPreviousPage()
            If HasPreviousPage Then
                CurrentPage -= 1
                LoadHistory()
            End If
        End Sub

        Public Sub GoToFirstPage()
            If CurrentPage <> 1 Then
                CurrentPage = 1
                LoadHistory()
            End If
        End Sub

        Public Sub GoToLastPage()
            If CurrentPage <> TotalPages Then
                CurrentPage = TotalPages
                LoadHistory()
            End If
        End Sub

        Public Sub FilterHistory()
            FilteredStockTakeHistory.Clear()
            If StockTakeHistory Is Nothing Then Return

            Dim query = If(HistorySearchText, "").Trim().ToLower()

            For Each item In StockTakeHistory
                ' Status match
                Dim statusMatch As Boolean = True
                If HistoryStatusFilter = 1 Then
                    statusMatch = (item.Status = "Pending")
                ElseIf HistoryStatusFilter = 2 Then
                    statusMatch = (item.Status = "Approved")
                End If

                If Not statusMatch Then Continue For

                ' Text match
                Dim textMatch As Boolean = String.IsNullOrWhiteSpace(query) OrElse
                                           item.StockTakeID.ToString().Contains(query) OrElse
                                           (item.WarehouseName IsNot Nothing AndAlso item.WarehouseName.ToLower().Contains(query)) OrElse
                                           (item.UserName IsNot Nothing AndAlso item.UserName.ToLower().Contains(query)) OrElse
                                           (item.DeviceName IsNot Nothing AndAlso item.DeviceName.ToLower().Contains(query)) OrElse
                                           (item.Notes IsNot Nothing AndAlso item.Notes.ToLower().Contains(query)) OrElse
                                           item.StockTakeDate.ToString("dd/MM/yyyy").Contains(query)

                If textMatch Then
                    FilteredStockTakeHistory.Add(item)
                End If
            Next
        End Sub

        Public Sub ClearHistoryFilter(parameter As Object)
            _historySearchText = ""
            _historyStatusFilter = 0
            OnPropertyChanged(NameOf(HistorySearchText))
            OnPropertyChanged(NameOf(HistoryStatusFilter))
            OnPropertyChanged(NameOf(HasHistoryFilter))
            FilterHistory()
        End Sub

        Private Sub OpenStockTakeInEditor(header As StockTakeHeader)
            If header Is Nothing Then Return
            Try
                Dim details = _stockTakeService.GetStockTakeDetails(header.StockTakeID)
                header.Details = New ObservableCollection(Of StockTakeDetails)(If(details, New List(Of StockTakeDetails)()))
                If header.Status <> "Approved" Then
                    For Each d In header.Details
                        AttachDetailHandler(d)
                    Next
                End If
                IsNewEntry = False
                _lockedWarehouseId = header.WarehouseID
                CurrentStockTake = header
                IsWarehouseEnabled = CanChangeWarehouse
                IsEditing = True
                SyncUsedProductsDimState()
                NotifyDetailsCountStats()
                RaiseEvent StockTakeLoaded()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل تفاصيل ورقة الجرد")
            End Try
        End Sub

        Private Sub ExecuteCancel()
            IsEditing = False
            IsNewEntry = False
            _lockedWarehouseId = 0
            CurrentStockTake = Nothing
            _selectedStockTake = Nothing
            OnPropertyChanged(NameOf(SelectedStockTake))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub ExecuteClearDetails()
            If Not CanShowClearDetailsButton Then Return
            If CountedItemsCount > 0 Then
                Dim confirm = MessageBox.Show(
                    $"تم إدخال جرد فعلي لـ {CountedItemsCount} صنف. هل تريد تفريغ كافة الأصناف لإعادة فتح اختيار المستودع؟",
                    "تأكيد تفريغ جدول الجرد",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No,
                    MessageBoxOptions.RtlReading Or MessageBoxOptions.RightAlign)
                If confirm <> MessageBoxResult.Yes Then Return
            End If
            ClearCurrentDetailsInternal()
            RaiseEvent RequestSnackbar("ℹ️ تم تفريغ جدول الأصناف — يمكنك الآن اختيار المستودع المطلوب")
        End Sub

        Private Shared Function SafeMachineName() As String
            Try
                Return Environment.MachineName
            Catch
                Return Nothing
            End Try
        End Function

        Private Shared Function ResolveCurrentUserDisplayName() As String
            If Services.Session.CurrentUser Is Nothing Then Return String.Empty
            If Not String.IsNullOrWhiteSpace(Services.Session.CurrentUser.FullName) Then
                Return Services.Session.CurrentUser.FullName.Trim()
            End If
            Return If(Services.Session.CurrentUser.Username, String.Empty).Trim()
        End Function

        Private Sub AddNew()
            Dim defaultWarehouseId = If(Warehouses IsNot Nothing AndAlso Warehouses.Any(), Warehouses.First().WarehouseID, 1)

            _selectedStockTake = Nothing
            OnPropertyChanged(NameOf(SelectedStockTake))
            IsNewEntry = True
            _lockedWarehouseId = defaultWarehouseId
            CurrentStockTake = New StockTakeHeader() With {
                .StockTakeDate = DateTime.Now,
                .UserID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 1),
                .UserName = ResolveCurrentUserDisplayName(),
                .DeviceName = SafeMachineName(),
                .WarehouseID = defaultWarehouseId,
                .Status = "Pending",
                .Details = New ObservableCollection(Of StockTakeDetails)()
            }
            ' فعّل اختيار المستودع عند إنشاء ورقة جديدة طالما لم تُدرج أصناف بعد
            IsWarehouseEnabled = CanChangeWarehouse
            IsEditing = True
            SyncUsedProductsDimState()
            NotifyDetailsCountStats()
            RaiseEvent StockTakeLoaded()
        End Sub

        Private Function CanEditDraft() As Boolean
            Return SelectedStockTake IsNot Nothing AndAlso SelectedStockTake.Status = "Pending" AndAlso Not IsEditing
        End Function

        Private Sub EditDraft()
            OpenStockTakeInEditor(SelectedStockTake)
        End Sub

        Public Sub AttachDetailHandler(detail As StockTakeDetails)
            If detail Is Nothing Then Return
            RemoveHandler detail.PropertyChanged, AddressOf OnDetailPropertyChanged
            AddHandler detail.PropertyChanged, AddressOf OnDetailPropertyChanged
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            Dim detail = TryCast(sender, StockTakeDetails)
            If detail Is Nothing Then Return

            If e.PropertyName = NameOf(StockTakeDetails.ProductID) Then
                Dim prod = AvailableProducts.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)
                If prod IsNot Nothing Then
                    detail.ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString())
                    detail.ProductName = prod.ProductName
                    ' Automatically fetch quantity from system when product selected
                    FetchSystemQuantity(detail)
                End If
                SyncUsedProductsDimState()
                NotifyDetailsCountStats()
            ElseIf e.PropertyName = NameOf(StockTakeDetails.IsCounted) Then
                NotifyDetailsCountStats()
            ElseIf e.PropertyName = NameOf(StockTakeDetails.ProductCode) Then
                ' User typed code manually
                If Not String.IsNullOrEmpty(detail.ProductCode) Then
                    Dim prod = AvailableProducts.FirstOrDefault(Function(p) p.Barcode = detail.ProductCode OrElse p.ProductID.ToString() = detail.ProductCode)
                    If prod IsNot Nothing AndAlso prod.ProductID <> detail.ProductID Then
                        detail.ProductID = prod.ProductID
                        detail.ProductName = prod.ProductName
                        FetchSystemQuantity(detail)
                    End If
                End If
            End If

            ' If differences are changed, recalculate total
            If e.PropertyName = NameOf(StockTakeDetails.DifferenceValue) Then
                If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Details IsNot Nothing Then
                    CurrentStockTake.TotalDifferenceValue = CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
                SyncUsedProductsDimState()
                NotifyDetailsCountStats()
                End If
            End If
        End Sub

        Private Sub FetchSystemQuantity(param As Object)
            Dim detail = TryCast(param, StockTakeDetails)
            If detail IsNot Nothing AndAlso detail.ProductID > 0 AndAlso CurrentStockTake IsNot Nothing Then
                Try
                    detail.SystemQuantity = _inventoryService.GetStockByProduct(detail.ProductID, CurrentStockTake.WarehouseID)
                    Dim costRes = _inventoryService.GetProductCostByPolicy(detail.ProductID, CurrentStockTake.WarehouseID, "StockTake")
                    detail.CostPrice = If(costRes IsNot Nothing AndAlso costRes.ResolvedCost > 0D, costRes.ResolvedCost, _inventoryService.GetAvgCostByProduct(detail.ProductID, CurrentStockTake.WarehouseID))
                Catch ex As Exception
                    ' Log error
                End Try
            End If
        End Sub

        Private Function CanSave() As Boolean
            If Not IsEditing OrElse CurrentStockTake Is Nothing Then Return False
            If CurrentStockTake.WarehouseID <= 0 OrElse CurrentStockTake.Status <> "Pending" Then Return False
            If CurrentPermissions IsNot Nothing Then
                If CurrentStockTake.StockTakeID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
                If CurrentStockTake.StockTakeID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False
            End If
            Return CurrentStockTake.Details IsNot Nothing AndAlso
                   CurrentStockTake.Details.Any(Function(d) d IsNot Nothing AndAlso d.ProductID > 0)
        End Function

        Private Sub ExecuteLoadAllProducts()
            If CurrentStockTake Is Nothing OrElse Not IsStockTakeEditable Then Return
            If CurrentStockTake.WarehouseID <= 0 Then
                Errors.SnapMessageService.ShowWarning("يرجى اختيار المستودع أولاً.", "تنبيه")
                Return
            End If

            Try
                LoadProductsForCurrentWarehouse()
                If AvailableProducts Is Nothing OrElse AvailableProducts.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning("لا توجد أصناف متاحة لهذا المستودع وفق خيار الرصيد المحدد.", "قائمة الأصناف")
                    Return
                End If

                If CurrentStockTake.Details Is Nothing Then
                    CurrentStockTake.Details = New ObservableCollection(Of StockTakeDetails)()
                End If

                ' إزالة الأسطر الفارغة قبل التحميل الجماعي
                Dim empties = CurrentStockTake.Details.Where(Function(d) d.ProductID <= 0).ToList()
                For Each em In empties
                    CurrentStockTake.Details.Remove(em)
                Next

                Dim existingByProductId As New Dictionary(Of Integer, StockTakeDetails)()
                For Each d In CurrentStockTake.Details
                    If d.ProductID > 0 AndAlso Not existingByProductId.ContainsKey(d.ProductID) Then
                        existingByProductId(d.ProductID) = d
                    End If
                Next

                Dim addedCount As Integer = 0
                For Each prod In AvailableProducts
                    If prod.ProductID <= 0 Then Continue For
                    If existingByProductId.ContainsKey(prod.ProductID) Then
                        Dim exDet = existingByProductId(prod.ProductID)
                        exDet.SystemQuantity = prod.StockQuantity
                        If exDet.CostPrice <= 0 AndAlso prod.PurchasePrice > 0 Then
                            exDet.CostPrice = prod.PurchasePrice
                        End If
                    Else
                        Dim newDet As New StockTakeDetails() With {
                            .ProductID = prod.ProductID,
                            .ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString()),
                            .ProductName = prod.ProductName,
                            .SystemQuantity = prod.StockQuantity,
                            .ActualQuantity = 0D,
                            .CostPrice = prod.PurchasePrice,
                            .IsCounted = False
                        }
                        AttachDetailHandler(newDet)
                        CurrentStockTake.Details.Add(newDet)
                        addedCount += 1
                    End If
                Next

                CurrentStockTake.TotalDifferenceValue = CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
                DetailSearchText = String.Empty
                RefreshDetailsViewSource()
                SyncUsedProductsDimState()
                NotifyDetailsCountStats()

                If addedCount > 0 Then
                    RaiseEvent RequestSnackbar($"✅ تم إدراج {addedCount} صنف متاح في المستودع — أدخل الكميات وتنقّل بالأسهم ↑ ↓")
                Else
                    RaiseEvent RequestSnackbar("ℹ️ جميع أصناف المستودع المتاحة مُدرجة بالفعل في ورقة الجرد.")
                End If
                RaiseEvent RequestFocusFirstUncounted()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل أصناف المستودع إلى ورقة الجرد")
            End Try
        End Sub

        Private Sub Save()
            Try
                If CurrentStockTake Is Nothing OrElse CurrentStockTake.Details Is Nothing Then Return

                ' 1. تنظيف الأسطر الفارغة وحماية عدم تكرار نفس الصنف
                Dim empties = CurrentStockTake.Details.Where(Function(d) d.ProductID <= 0).ToList()
                For Each em In empties
                    CurrentStockTake.Details.Remove(em)
                Next

                If CurrentStockTake.Details.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning("لا يمكن حفظ ورقة جرد فارغة بدون أصناف.", "تنبيه")
                    Return
                End If

                Dim dupGroups = CurrentStockTake.Details.GroupBy(Function(d) d.ProductID).Where(Function(g) g.Count() > 1).ToList()
                If dupGroups.Count > 0 Then
                    Dim dupNames = String.Join("، ", dupGroups.Take(5).Select(Function(g) g.First().ProductName))
                    Errors.SnapMessageService.ShowWarning($"يوجد تكرار لبعض الأصناف في ورقة الجرد، يرجى مراجعتها وحذف المكرر قبل الحفظ: {dupNames}", "تنبيه التكرار")
                    Return
                End If

                ' 2. فحص الأصناف غير المجرودة (سد ثغرة التصفير غير المقصود عند التحميل الجماعي)
                Dim uncounted = CurrentStockTake.Details.Where(Function(d) Not d.IsCounted).ToList()
                If uncounted.Count > 0 Then
                    Dim countedList = CurrentStockTake.Details.Where(Function(d) d.IsCounted).ToList()
                    Dim uncountedWithStock = uncounted.Where(Function(d) Math.Abs(d.SystemQuantity) > 0.0001D).ToList()
                    Dim uncountedZeroCount = uncounted.Count - uncountedWithStock.Count

                    Dim msg As New System.Text.StringBuilder()
                    msg.AppendLine($"يوجد {uncounted.Count} صنف لم يتم جردهم بعد:")
                    msg.AppendLine($"• أصناف لها رصيد دفتري سيتحول إلى 0 عند الاعتماد: {uncountedWithStock.Count} صنف")
                    If uncountedWithStock.Count > 0 Then
                        For Each u In uncountedWithStock.Take(6)
                            msg.AppendLine($"   - {u.ProductName} (الدفتري: {u.SystemQuantity:0.##} ← سيصبح 0)")
                        Next
                        If uncountedWithStock.Count > 6 Then
                            msg.AppendLine($"   ... و {uncountedWithStock.Count - 6} صنف آخر")
                        End If
                    End If
                    msg.AppendLine($"• أصناف رصيدها الدفتري يساوي 0 بالفعل: {uncountedZeroCount} صنف")
                    msg.AppendLine()
                    msg.AppendLine("اختر الإجراء المطلوب:")
                    msg.AppendLine("• نعم (Yes): حفظ الكل وتصفير الباقي")
                    msg.AppendLine($"• لا (No): حفظ المجرودة فقط ({countedList.Count} صنف)")
                    msg.AppendLine("• إلغاء (Cancel): العودة لاستكمال الجرد")

                    Dim res = MessageBox.Show(msg.ToString(), "تنبيه: أصناف لم تُجرد بعد", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel, MessageBoxOptions.RtlReading Or MessageBoxOptions.RightAlign)
                    If res = MessageBoxResult.Cancel Then
                        RaiseEvent RequestFocusFirstUncounted()
                        Return
                    ElseIf res = MessageBoxResult.No Then
                        If countedList.Count = 0 Then
                            Errors.SnapMessageService.ShowWarning("لا توجد أصناف مجرودة لحفظها.", "تنبيه")
                            RaiseEvent RequestFocusFirstUncounted()
                            Return
                        End If
                        For Each u In uncounted
                            CurrentStockTake.Details.Remove(u)
                        Next
                    End If
                End If

                If CurrentStockTake.UserID <= 0 AndAlso Services.Session.CurrentUser IsNot Nothing Then
                    CurrentStockTake.UserID = Services.Session.CurrentUser.UserID
                End If
                If String.IsNullOrWhiteSpace(CurrentStockTake.UserName) Then
                    CurrentStockTake.UserName = ResolveCurrentUserDisplayName()
                End If
                If String.IsNullOrWhiteSpace(CurrentStockTake.DeviceName) Then
                    CurrentStockTake.DeviceName = SafeMachineName()
                End If
                CurrentStockTake.TotalDifferenceValue = CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
                SyncUsedProductsDimState()
                NotifyDetailsCountStats()
                Dim newId = _stockTakeService.SaveStockTake(CurrentStockTake, CurrentStockTake.Details.ToList())
                SyncUsedProductsDimState()
                NotifyDetailsCountStats()
                RaiseEvent RequestSnackbar("✅ تم حفظ مسودة الجرد بنجاح")
                IsEditing = False
                LoadHistory()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر حفظ الجرد")
            End Try
        End Sub

        Private Function CanApprove() As Boolean
            Dim target = If(CurrentStockTake, SelectedStockTake)
            If target Is Nothing OrElse target.StockTakeID <= 0 OrElse target.WarehouseID <= 0 OrElse target.Status <> "Pending" Then Return False
            Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit
        End Function

        Private Sub Approve()
            ExecuteApproveStockTake(If(CurrentStockTake, SelectedStockTake))
        End Sub

        Private Function CanExecuteApproveCard(parameter As Object) As Boolean
            Dim header = TryCast(parameter, StockTakeHeader)
            Return header IsNot Nothing AndAlso header.CanShowApproveCard
        End Function

        Private Sub ExecuteApproveCard(parameter As Object)
            ExecuteApproveStockTake(TryCast(parameter, StockTakeHeader))
        End Sub

        Private Sub ExecuteApproveStockTake(target As StockTakeHeader)
            If target Is Nothing OrElse target.StockTakeID <= 0 OrElse target.Status <> "Pending" Then Return
            If CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanEdit Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.StockTake.ConfirmApproveMessage, Errors.SystemMessages.StockTake.ConfirmApproveTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.StockTake.ConfirmApproveBtn, Errors.SystemMessages.Common.BtnCancel) Then
                Try
                    _stockTakeService.ApproveStockTake(target.StockTakeID, Services.Session.CurrentUser.UserID)
                    target.Status = "Approved"
                    If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.StockTakeID = target.StockTakeID Then
                        CurrentStockTake.Status = "Approved"
                        IsWarehouseEnabled = False
                    End If
                    NotifyActionButtonStates()
                    RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.ApprovedSuccess)
                    LoadHistory()
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.ApproveError)
                End Try
            End If
        End Sub

        ' ─────────────────────────────────────────────
        ' استيراد وتنزيل قالب Excel
        ' ─────────────────────────────────────────────
        Private Function CanImport() As Boolean
            If Not IsEditing OrElse CurrentStockTake Is Nothing OrElse CurrentStockTake.Status <> "Pending" OrElse CurrentStockTake.WarehouseID <= 0 Then Return False
            If CurrentPermissions IsNot Nothing Then
                If CurrentStockTake.StockTakeID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
                If CurrentStockTake.StockTakeID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False
            End If
            Return True
        End Function

        Private Sub DownloadTemplate()
            Try
                Dim dlg As New Microsoft.Win32.SaveFileDialog() With {
                    .Title           = "حفظ قالب استيراد الجرد",
                    .FileName        = "قالب_استيراد_الجرد.xlsx",
                    .Filter          = "Excel Files (*.xlsx)|*.xlsx",
                    .DefaultExt      = "xlsx",
                    .OverwritePrompt = True
                }
                If dlg.ShowDialog() <> True Then Return

                Using ms As New System.IO.MemoryStream()
                    Using doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(
                                    ms, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook)

                        Dim wbPart = doc.AddWorkbookPart()
                        wbPart.Workbook = New DocumentFormat.OpenXml.Spreadsheet.Workbook()

                        Dim wsPart = wbPart.AddNewPart(Of DocumentFormat.OpenXml.Packaging.WorksheetPart)()
                        Dim sheetData As New DocumentFormat.OpenXml.Spreadsheet.SheetData()
                        wsPart.Worksheet = New DocumentFormat.OpenXml.Spreadsheet.Worksheet(sheetData)

                        Dim sheets As New DocumentFormat.OpenXml.Spreadsheet.Sheets()
                        wbPart.Workbook.AppendChild(sheets)
                        Dim sh As New DocumentFormat.OpenXml.Spreadsheet.Sheet() With {
                            .Id      = wbPart.GetIdOfPart(wsPart),
                            .SheetId = 1,
                            .Name    = "الجرد"
                        }
                        sheets.AppendChild(sh)

                        ' Header
                        Dim headerRow As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 1}
                        Dim hdrLabels = {"كود الصنف / الباركود (*)", "الكمية الفعلية (*)", "اسم الصنف (للمرجع)"}
                        Dim hdrCols   = {"A", "B", "C"}
                        For i = 0 To hdrLabels.Length - 1
                            headerRow.AppendChild(MakeTextCell(hdrCols(i) & "1", hdrLabels(i)))
                        Next
                        sheetData.AppendChild(headerRow)

                        ' Rows 2-33: Empty data rows
                        For r = 2 To 33
                            Dim dr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {
                                .RowIndex = CUInt(r)
                            }
                            dr.AppendChild(MakeTextCell("A" & r, ""))
                            dr.AppendChild(MakeNumberCell("B" & r, ""))
                            sheetData.AppendChild(dr)
                        Next

                        ' Instructions
                        Dim instrHdr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 35}
                        instrHdr.AppendChild(MakeTextCell("A35", "تعليمات الاستيراد:"))
                        sheetData.AppendChild(instrHdr)

                        Dim notes() As String = {
                            "1. العمود A (إلزامي): كود الصنف أو الباركود.",
                            "2. العمود B (إلزامي): الكمية الفعلية الموجودة في المستودع.",
                            "3. العمود C (اختياري): اسم الصنف للمرجع فقط."
                        }
                        For n = 0 To notes.Length - 1
                            Dim nr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {
                                .RowIndex = CUInt(36 + n)
                            }
                            nr.AppendChild(MakeTextCell("A" & (36 + n), notes(n)))
                            sheetData.AppendChild(nr)
                        Next

                        wbPart.Workbook.Save()
                    End Using

                    System.IO.File.WriteAllBytes(dlg.FileName, ms.ToArray())
                End Using

                Process.Start(New System.Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.TemplateCreatedSuccess)

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.TemplateError)
            End Try
        End Sub

        ' ─────────────────────────────────────────────
        ' طباعة سند الجرد (PDF)
        ' ─────────────────────────────────────────────
        Private Function CanPrintStockTake() As Boolean
            Dim target = If(CurrentStockTake, SelectedStockTake)
            Return target IsNot Nothing AndAlso target.StockTakeID > 0 AndAlso (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
        End Function

        Private Sub PrintStockTake()
            ExecutePrintStockTake(If(CurrentStockTake, SelectedStockTake))
        End Sub

        Private Function CanExecutePrintCard(parameter As Object) As Boolean
            Dim header = TryCast(parameter, StockTakeHeader)
            Return header IsNot Nothing AndAlso header.CanShowPrintCard
        End Function

        Private Sub ExecutePrintCard(parameter As Object)
            ExecutePrintStockTake(TryCast(parameter, StockTakeHeader))
        End Sub

        Private Function PrepareStockTakeForExport(target As StockTakeHeader) As Boolean
            If target Is Nothing OrElse target.StockTakeID = 0 Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.SelectSavedDocFirst)
                Return False
            End If

            ' Ensure details are loaded for export/print
            If target.Details Is Nothing OrElse target.Details.Count = 0 Then
                Dim details = _stockTakeService.GetStockTakeDetails(target.StockTakeID)
                target.Details = New ObservableCollection(Of StockTakeDetails)(details)
            End If

            ' Attach warehouse name
            If Warehouses IsNot Nothing Then
                Dim wh = Warehouses.FirstOrDefault(Function(w) w.WarehouseID = target.WarehouseID)
                If wh IsNot Nothing Then target.WarehouseName = wh.WarehouseName
            End If

            Return True
        End Function

        Private Sub ExecutePrintStockTake(target As StockTakeHeader)
            Try
                If Not PrepareStockTakeForExport(target) Then Return
                Helpers.ReportExporter.ExportStockTakeVoucherToPdf(target)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.PrintError)
            End Try
        End Sub

        Private Sub ExportStockTakeToCsv()
            Try
                Dim target = If(CurrentStockTake, SelectedStockTake)
                If Not PrepareStockTakeForExport(target) Then Return
                Helpers.ReportExporter.ExportStockTakeVoucherToCsv(target)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تصدير ورقة الجرد إلى CSV")
            End Try
        End Sub

        Private Sub ImportFromExcel()
            Try
                Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
                    .Title  = "استيراد الجرد من Excel",
                    .Filter = "Excel Files (*.xlsx)|*.xlsx",
                    .CheckFileExists = True
                }
                If dlg.ShowDialog() <> True Then Return

                Dim parsedEntries As New List(Of Helpers.ImportedRow)()

                Using doc As DocumentFormat.OpenXml.Packaging.SpreadsheetDocument =
                          DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(dlg.FileName, False)

                    Dim wbPart  = doc.WorkbookPart
                    Dim sheet   = wbPart.Workbook.Sheets.Elements(Of DocumentFormat.OpenXml.Spreadsheet.Sheet)().FirstOrDefault()
                    If sheet Is Nothing Then
                        RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.EmptyImportFile)
                        Return
                    End If

                    Dim wsPart = CType(wbPart.GetPartById(sheet.Id), DocumentFormat.OpenXml.Packaging.WorksheetPart)
                    Dim allRows = wsPart.Worksheet.Descendants(Of DocumentFormat.OpenXml.Spreadsheet.Row)().ToList()
                    Dim sst As DocumentFormat.OpenXml.Packaging.SharedStringTablePart = wbPart.SharedStringTablePart

                    If allRows.Count = 0 Then
                        RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.EmptyImportFile)
                        Return
                    End If

                    Dim dataStartIndex As Integer = 1
                    For idx = 0 To Math.Min(9, allRows.Count - 1)
                        Dim scanCells = allRows(idx).Elements(Of DocumentFormat.OpenXml.Spreadsheet.Cell)().ToList()
                        Dim scanVal = GetCellStringValue(scanCells, "A", sst).Trim()
                        If scanVal.Contains("كود") OrElse scanVal.ToLower().Contains("code") OrElse scanVal.ToLower().Contains("barcode") Then
                            dataStartIndex = idx + 1
                            Exit For
                        End If
                    Next

                    For rowIdx = dataStartIndex To allRows.Count - 1
                        Dim cells = allRows(rowIdx).Elements(Of DocumentFormat.OpenXml.Spreadsheet.Cell)().ToList()
                        If cells.Count = 0 Then Continue For

                        Dim codeVal = Helpers.ExcelImporter.NormalizeBarcode(GetCellStringValue(cells, "A", sst))
                        Dim qtyStr  = GetCellStringValue(cells, "B", sst).Trim()
                        If String.IsNullOrEmpty(codeVal) Then Continue For

                        parsedEntries.Add(New Helpers.ImportedRow() With {
                            .Barcode = codeVal,
                            .Quantity = Helpers.CsvImporter.ParseQuantity(qtyStr)
                        })
                    Next
                End Using

                ApplyImportedStockTakeEntries(parsedEntries)

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.ImportExcelError)
            End Try
        End Sub

        Private Sub ApplyImportedStockTakeEntries(entries As List(Of Helpers.ImportedRow))
            If CurrentStockTake Is Nothing Then Return
            If entries Is Nothing OrElse entries.Count = 0 Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.EmptyImportFile)
                Return
            End If

            If CurrentStockTake.Details Is Nothing Then
                CurrentStockTake.Details = New ObservableCollection(Of StockTakeDetails)()
            End If

            Dim empties = CurrentStockTake.Details.Where(Function(d) d.ProductID <= 0).ToList()
            For Each em In empties
                CurrentStockTake.Details.Remove(em)
            Next

            Dim existingByProductId As New Dictionary(Of Integer, StockTakeDetails)()
            For Each d In CurrentStockTake.Details
                If d.ProductID > 0 AndAlso Not existingByProductId.ContainsKey(d.ProductID) Then
                    existingByProductId(d.ProductID) = d
                End If
            Next

            Dim matchedCount As Integer = 0
            Dim unmatchedList As New System.Text.StringBuilder()

            For Each entry In entries
                Dim codeVal = If(entry.Barcode, String.Empty).Trim()
                If String.IsNullOrEmpty(codeVal) Then Continue For
                Dim qty = entry.Quantity

                Dim prod = AvailableProducts.FirstOrDefault(
                    Function(p) (Not String.IsNullOrEmpty(p.Barcode) AndAlso String.Equals(p.Barcode.Trim(), codeVal, StringComparison.OrdinalIgnoreCase)) OrElse
                                p.ProductID.ToString() = codeVal OrElse
                                (Not String.IsNullOrEmpty(p.ProductName) AndAlso
                                 String.Equals(p.ProductName.Trim(), codeVal, StringComparison.OrdinalIgnoreCase)))

                If prod IsNot Nothing Then
                    If existingByProductId.ContainsKey(prod.ProductID) Then
                        Dim existingDetail = existingByProductId(prod.ProductID)
                        existingDetail.ActualQuantity = qty
                        existingDetail.IsCounted = True
                    Else
                        Dim newDetail As New StockTakeDetails() With {
                            .ProductID = prod.ProductID,
                            .ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString()),
                            .ProductName = prod.ProductName,
                            .ActualQuantity = qty,
                            .IsCounted = True
                        }
                        Try
                            Dim costRes = _inventoryService.GetProductCostByPolicy(prod.ProductID, CurrentStockTake.WarehouseID, "StockTake")
                            Dim policyCost = If(costRes IsNot Nothing, costRes.ResolvedCost, 0D)
                            newDetail.CostPrice = If(policyCost > 0, policyCost, prod.PurchasePrice)
                        Catch
                            newDetail.CostPrice = prod.PurchasePrice
                        End Try
                        Try
                            newDetail.SystemQuantity = _inventoryService.GetStockByProduct(prod.ProductID, CurrentStockTake.WarehouseID)
                        Catch
                            newDetail.SystemQuantity = 0
                        End Try

                        AttachDetailHandler(newDetail)
                        CurrentStockTake.Details.Add(newDetail)
                        existingByProductId(prod.ProductID) = newDetail
                    End If
                    matchedCount += 1
                Else
                    unmatchedList.AppendLine($"  • {codeVal}")
                End If
            Next

            CurrentStockTake.TotalDifferenceValue = CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
            DetailSearchText = String.Empty
            RefreshDetailsViewSource()
            SyncUsedProductsDimState()
            NotifyDetailsCountStats()

            If unmatchedList.Length > 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.StockTake.ImportPartialSummary(matchedCount), Errors.SystemMessages.StockTake.ImportResultTitle, Errors.SystemMessages.StockTake.ImportPartialDetails(unmatchedList.ToString()))
            Else
                RaiseEvent RequestSnackbar($"✅ تم استيراد {matchedCount} صنف بنجاح.")
            End If
        End Sub

        ' ── OpenXml Helpers ──────────────────
        Private Function GetCellStringValue(cells As List(Of DocumentFormat.OpenXml.Spreadsheet.Cell), colRef As String, sst As DocumentFormat.OpenXml.Packaging.SharedStringTablePart) As String
            Dim cell = cells.FirstOrDefault(Function(c) c.CellReference IsNot Nothing AndAlso c.CellReference.Value.StartsWith(colRef))
            If cell Is Nothing OrElse cell.CellValue Is Nothing Then Return ""

            Dim val = cell.CellValue.Text
            If cell.DataType IsNot Nothing AndAlso cell.DataType.Value = DocumentFormat.OpenXml.Spreadsheet.CellValues.SharedString Then
                If sst IsNot Nothing Then
                    Return sst.SharedStringTable.ElementAt(Integer.Parse(val)).InnerText
                End If
            End If
            Return val
        End Function

        Private Function MakeTextCell(cellRef As String, text As String) As DocumentFormat.OpenXml.Spreadsheet.Cell
            Return New DocumentFormat.OpenXml.Spreadsheet.Cell() With {
                .CellReference = cellRef,
                .DataType      = DocumentFormat.OpenXml.Spreadsheet.CellValues.String,
                .CellValue     = New DocumentFormat.OpenXml.Spreadsheet.CellValue(text)
            }
        End Function

        Private Function MakeNumberCell(cellRef As String, text As String) As DocumentFormat.OpenXml.Spreadsheet.Cell
            Return New DocumentFormat.OpenXml.Spreadsheet.Cell() With {
                .CellReference = cellRef,
                .DataType      = DocumentFormat.OpenXml.Spreadsheet.CellValues.Number,
                .CellValue     = New DocumentFormat.OpenXml.Spreadsheet.CellValue(text)
            }
        End Function

    End Class
End Namespace
