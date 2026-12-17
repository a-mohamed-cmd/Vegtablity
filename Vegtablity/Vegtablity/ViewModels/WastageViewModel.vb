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
    Public Class WastageStatusFilterOption
        Public Property Value As Integer
        Public Property Title As String
    End Class

    Public Class WastageViewModel
        Inherits BaseViewModel

        Private ReadOnly _wastageService As New WastageService()
        Private ReadOnly _productService As New ProductService()
        Private ReadOnly _inventoryService As New InventoryService()
        Private ReadOnly _warehouseService As New WarehouseService()
        Private ReadOnly _permissionService As New PermissionService()

        Public Event RequestSnackbar As Action(Of String)
        Public Event WastageLoaded As Action
        Public Event HistoryFilterCleared As Action

        Public Property Warehouses As New ObservableCollection(Of Warehouse)()
        Public Property FilteredWarehouses As New ObservableCollection(Of Warehouse)()

        Private ReadOnly _allStatusFilterOptions As New List(Of WastageStatusFilterOption) From {
            New WastageStatusFilterOption With {.Value = 0, .Title = "الكل (جميع الحالات)"},
            New WastageStatusFilterOption With {.Value = 1, .Title = "📝 مسودة فقط"},
            New WastageStatusFilterOption With {.Value = 2, .Title = "✔ مرحل ومعتمد فقط"}
        }
        Public Property FilteredStatusFilterOptions As New ObservableCollection(Of WastageStatusFilterOption)()

        ' Products for Autocomplete (filtered by selected warehouse positive stock)
        Private _availableProducts As New ObservableCollection(Of Product)()
        Public Property AvailableProducts As ObservableCollection(Of Product)
            Get
                Return _availableProducts
            End Get
            Set(value As ObservableCollection(Of Product))
                SetProperty(_availableProducts, value)
            End Set
        End Property

        ' History
        Private _wastageHistory As ObservableCollection(Of WastageHeader)
        Public Property WastageHistory As ObservableCollection(Of WastageHeader)
            Get
                Return _wastageHistory
            End Get
            Set(value As ObservableCollection(Of WastageHeader))
                SetProperty(_wastageHistory, value)
            End Set
        End Property

        Public Property FilteredWastageHistory As New ObservableCollection(Of WastageHeader)()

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

        Private _historyStatusFilter As Integer = 0 ' 0: All, 1: Drafts, 2: Posted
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

        Private _selectedWastage As WastageHeader
        Public Property SelectedWastage As WastageHeader
            Get
                Return _selectedWastage
            End Get
            Set(value As WastageHeader)
                SetProperty(_selectedWastage, value)
                If value IsNot Nothing Then
                    LoadWastageDetails(value)
                End If
            End Set
        End Property

        ' Current Wastage
        Private _currentWastage As WastageHeader
        Public Property CurrentWastage As WastageHeader
            Get
                Return _currentWastage
            End Get
            Set(value As WastageHeader)
                If _currentWastage IsNot Nothing Then
                    RemoveHandler _currentWastage.PropertyChanged, AddressOf CurrentWastage_PropertyChanged
                End If
                SetProperty(_currentWastage, value)
                If _currentWastage IsNot Nothing Then
                    AddHandler _currentWastage.PropertyChanged, AddressOf CurrentWastage_PropertyChanged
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

        Public ReadOnly Property TotalDetailsCount As Integer
            Get
                If CurrentWastage Is Nothing OrElse CurrentWastage.Details Is Nothing Then Return 0
                Return CurrentWastage.Details.Where(Function(d) d IsNot Nothing AndAlso d.ProductID > 0).Count()
            End Get
        End Property

        Public ReadOnly Property VisibleDetailsCount As Integer
            Get
                If DetailsView Is Nothing Then Return 0
                Dim cnt As Integer = 0
                For Each item In DetailsView
                    Dim det = TryCast(item, WastageDetails)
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
                If CurrentWastage Is Nothing OrElse CurrentWastage.WarehouseID <= 0 Then
                    Return "غير محدد"
                End If
                Dim wh = Warehouses?.FirstOrDefault(Function(w) w.WarehouseID = CurrentWastage.WarehouseID)
                Return If(wh IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(wh.WarehouseName), wh.WarehouseName, $"#{CurrentWastage.WarehouseID}")
            End Get
        End Property

        Public Sub RefreshDetailsViewSource()
            If CurrentWastage IsNot Nothing AndAlso CurrentWastage.Details IsNot Nothing Then
                Dim view = CollectionViewSource.GetDefaultView(CurrentWastage.Details)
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
            OnPropertyChanged(NameOf(TotalDetailsCount))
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
            Dim detail = TryCast(obj, WastageDetails)
            If detail Is Nothing Then Return False

            Dim normalizedQuery = NormalizeSearchText(DetailSearchText)
            If String.IsNullOrWhiteSpace(normalizedQuery) Then Return True

            ' إبقاء الأسطر الجديدة الفارغة ظاهرة لسهولة الإدخال المباشر
            If detail.ProductID <= 0 AndAlso
               String.IsNullOrWhiteSpace(detail.ProductCode) AndAlso
               String.IsNullOrWhiteSpace(detail.ProductName) Then
                Return True
            End If

            Dim terms = normalizedQuery.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
            If terms.Length = 0 Then Return True

            Dim stockStatusKeywords = If(detail.Quantity > detail.AvailableQuantity, "تجاوز عجز سالب", "متاح سليم")
            Dim rowIndexText = String.Join(" ",
                detail.ProductID.ToString(CultureInfo.InvariantCulture),
                If(detail.ProductCode, String.Empty),
                If(detail.ProductName, String.Empty),
                detail.Quantity.ToString("0.###", CultureInfo.InvariantCulture),
                detail.Quantity.ToString("N3", CultureInfo.InvariantCulture),
                detail.AvailableQuantity.ToString("0.###", CultureInfo.InvariantCulture),
                detail.AvailableQuantity.ToString("N3", CultureInfo.InvariantCulture),
                detail.CostPrice.ToString("0.###", CultureInfo.InvariantCulture),
                detail.CostPrice.ToString("N3", CultureInfo.InvariantCulture),
                detail.TotalCost.ToString("0.###", CultureInfo.InvariantCulture),
                detail.TotalCost.ToString("N3", CultureInfo.InvariantCulture),
                detail.BalanceAfter.ToString("0.###", CultureInfo.InvariantCulture),
                detail.BalanceAfter.ToString("N3", CultureInfo.InvariantCulture),
                stockStatusKeywords)

            For Each term In terms
                If rowIndexText.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 Then
                    Return False
                End If
            Next
            Return True
        End Function

        Public ReadOnly Property IsWastageEditable As Boolean
            Get
                Return CurrentWastage IsNot Nothing AndAlso Not CurrentWastage.IsPosted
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

        Public ReadOnly Property CanShowPostButton As Boolean
            Get
                Return IsEditing AndAlso CanPost()
            End Get
        End Property

        Public ReadOnly Property CanShowUnpostButton As Boolean
            Get
                Return IsEditing AndAlso CanUnpost()
            End Get
        End Property

        Public ReadOnly Property CanShowPrintButton As Boolean
            Get
                Return IsEditing AndAlso CanPrint()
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
            OnPropertyChanged(NameOf(IsWastageEditable))
            OnPropertyChanged(NameOf(CanShowAddNewButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowPostButton))
            OnPropertyChanged(NameOf(CanShowUnpostButton))
            OnPropertyChanged(NameOf(CanShowPrintButton))
            OnPropertyChanged(NameOf(CanShowImportButtons))
            OnPropertyChanged(NameOf(CanShowAddItemButton))
            OnPropertyChanged(NameOf(CanShowCancelButton))
            OnPropertyChanged(NameOf(TotalDetailsCount))
            OnPropertyChanged(NameOf(VisibleDetailsCount))
            OnPropertyChanged(NameOf(DetailsFilterSummaryText))
            OnPropertyChanged(NameOf(SelectedWarehouseSummary))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub CurrentWastage_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = "IsPosted" Then
                NotifyActionButtonStates()
                Return
            End If
            If e.PropertyName = "WarehouseID" AndAlso CurrentWastage IsNot Nothing Then
                OnPropertyChanged(NameOf(SelectedWarehouseSummary))
                LoadProductsForCurrentWarehouse()
                If CurrentWastage.Details IsNot Nothing Then
                    ' Re-evaluate available stock when warehouse changes
                    For Each detail In CurrentWastage.Details
                        If detail.ProductID > 0 Then
                            detail.AvailableQuantity = _inventoryService.GetStockByProduct(detail.ProductID, CurrentWastage.WarehouseID)
                        End If
                    Next
                End If
            End If
            NotifyActionButtonStates()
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

        ' صلاحية إلغاء الترحيل (مربوطة بـ CanDelete في الـ RolePermissions)
        Private _canUnpostAllowed As Boolean = False
        Public Property CanUnpostAllowed As Boolean
            Get
                Return _canUnpostAllowed
            End Get
            Set(value As Boolean)
                SetProperty(_canUnpostAllowed, value)
                If WastageHistory IsNot Nothing Then
                    For Each h In WastageHistory
                        h.CanUserUnpostPermission = value
                    Next
                End If
                NotifyActionButtonStates()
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
        Public Property AddNewCommand As ICommand
        Public Property AddItemCommand As ICommand
        Public Property SaveCommand As ICommand
        Public Property PostCommand As ICommand
        Public Property UnpostCommand As ICommand
        Public Property RefreshCommand As ICommand
        Public Property RemoveItemCommand As ICommand
        Public Property PrintCommand As ICommand
        Public Property PostCardCommand As ICommand
        Public Property UnpostCardCommand As ICommand
        Public Property PrintCardCommand As ICommand
        Public Property ImportFromExcelCommand As ICommand
        Public Property ExportCsvCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property ClearHistoryFilterCommand As ICommand
        Public Property ClearDetailSearchCommand As ICommand
        Public Property ToggleHeaderCardCommand As ICommand
        Public Property CancelCommand As ICommand
        Public Property NextPageCommand As ICommand
        Public Property PreviousPageCommand As ICommand
        Public Property FirstPageCommand As ICommand
        Public Property LastPageCommand As ICommand

        Public Sub New()
            AddNewCommand = New RelayCommand(AddressOf AddNew, AddressOf CanAddNew)
            AddItemCommand = New RelayCommand(AddressOf AddItem, AddressOf CanImport)
            SaveCommand = New RelayCommand(AddressOf Save, AddressOf CanSave)
            PostCommand = New RelayCommand(AddressOf Post, AddressOf CanPost)
            UnpostCommand = New RelayCommand(AddressOf Unpost, AddressOf CanUnpost)
            RefreshCommand = New RelayCommand(AddressOf LoadHistory)
            RemoveItemCommand = New RelayCommand(AddressOf RemoveItem)
            PrintCommand = New RelayCommand(AddressOf PrintWastage, AddressOf CanPrint)
            PostCardCommand = New RelayCommand(AddressOf ExecutePostCard, AddressOf CanExecutePostCard)
            UnpostCardCommand = New RelayCommand(AddressOf ExecuteUnpostCard, AddressOf CanExecuteUnpostCard)
            PrintCardCommand = New RelayCommand(AddressOf ExecutePrintCard, AddressOf CanExecutePrintCard)
            ImportFromExcelCommand = New RelayCommand(AddressOf ImportFromExcel, AddressOf CanImport)
            ExportCsvCommand = New RelayCommand(AddressOf ExportWastageToCsv, AddressOf CanPrint)
            DownloadTemplateCommand = New RelayCommand(AddressOf DownloadTemplate, AddressOf CanImport)
            ClearHistoryFilterCommand = New RelayCommand(AddressOf ClearHistoryFilter, Function() HasHistoryFilter)
            ClearDetailSearchCommand = New RelayCommand(Sub(o) DetailSearchText = String.Empty, Function(o) HasDetailSearch)
            ToggleHeaderCardCommand = New RelayCommand(Sub(o) IsHeaderCardExpanded = Not IsHeaderCardExpanded)
            CancelCommand = New RelayCommand(AddressOf ExecuteCancel, Function() IsEditing)
            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            FirstPageCommand = New RelayCommand(AddressOf GoToFirstPage, Function() HasPreviousPage)
            LastPageCommand = New RelayCommand(AddressOf GoToLastPage, Function() HasNextPage)
            
            ApplyStatusFilterSearch(String.Empty)
            LoadWarehouses()
            LoadPermissions()
            LoadHistory()
            NotifyActionButtonStates()
        End Sub

        Private Function CanAddNew() As Boolean
            Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd
        End Function

        Private Sub ExecuteCancel()
            IsEditing = False
            IsNewEntry = False
            CurrentWastage = Nothing
            _selectedWastage = Nothing
            OnPropertyChanged(NameOf(SelectedWastage))
            NotifyActionButtonStates()
        End Sub

        Public Sub ApplyStatusFilterSearch(searchText As String)
            FilteredStatusFilterOptions.Clear()
            Dim query = If(searchText, String.Empty).Trim()
            For Each opt In _allStatusFilterOptions
                If String.IsNullOrEmpty(query) OrElse opt.Title.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredStatusFilterOptions.Add(opt)
                End If
            Next
        End Sub

        Public Function GetCurrentStatusFilterOption() As WastageStatusFilterOption
            Return _allStatusFilterOptions.FirstOrDefault(Function(o) o.Value = HistoryStatusFilter)
        End Function

        Private Overloads Sub LoadPermissions()
            Try
                MyBase.LoadPermissions("Wastage")
                CanUnpostAllowed = If(CurrentPermissions IsNot Nothing, CurrentPermissions.CanDelete, False)
            Catch
                CanUnpostAllowed = False
            End Try
        End Sub

        Private Sub LoadWarehouses()
            Try
                Dim list = _warehouseService.GetAllWarehouses()
                Warehouses.Clear()
                For Each w In list
                    Warehouses.Add(w)
                Next
                ApplyWarehouseFilter(String.Empty)
            Catch ex As Exception
                ' Handle error silently or log
            End Try
        End Sub

        Public Sub ApplyWarehouseFilter(searchText As String)
            FilteredWarehouses.Clear()
            For Each w In WarehouseService.FilterWarehouses(Warehouses, searchText)
                FilteredWarehouses.Add(w)
            Next
        End Sub

        Private Sub LoadProductsForCurrentWarehouse()
            Try
                If CurrentWastage IsNot Nothing AndAlso CurrentWastage.WarehouseID > 0 Then
                    Dim prods = _productService.GetProductsForRecipeIngredients(
                        CurrentWastage.WarehouseID,
                        includeManufactured:=True,
                        onlyPositiveStock:=True)
                    AvailableProducts = New ObservableCollection(Of Product)(If(prods, New List(Of Product)()))
                Else
                    AvailableProducts = New ObservableCollection(Of Product)()
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل أصناف المخزن المحدد")
            End Try
        End Sub

        Private Sub LoadHistory()
            Try
                Dim result = _wastageService.GetWastageHistory(_currentPage, PageSize)
                Dim canEditPerm = (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit)
                Dim canPrintPerm = (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
                If result IsNot Nothing AndAlso result.Data IsNot Nothing Then
                    For Each item In result.Data
                        item.CanUserEditPermission = canEditPerm
                        item.CanUserPrintPermission = canPrintPerm
                        item.CanUserUnpostPermission = CanUnpostAllowed
                        If String.IsNullOrWhiteSpace(item.WarehouseName) AndAlso Warehouses IsNot Nothing Then
                            Dim wh = Warehouses.FirstOrDefault(Function(w) w.WarehouseID = item.WarehouseID)
                            If wh IsNot Nothing Then item.WarehouseName = wh.WarehouseName
                        End If
                    Next
                End If
                WastageHistory = New ObservableCollection(Of WastageHeader)(result.Data)
                _totalRecords = result.TotalCount
                NotifyPaginationChanged()
                FilterHistory()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل سجل التوالف")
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
            FilteredWastageHistory.Clear()
            If WastageHistory Is Nothing Then Return

            Dim query = If(HistorySearchText, "").Trim().ToLower()

            For Each item In WastageHistory
                ' Status match
                Dim statusMatch As Boolean = True
                If HistoryStatusFilter = 1 Then
                    statusMatch = Not item.IsPosted
                ElseIf HistoryStatusFilter = 2 Then
                    statusMatch = item.IsPosted
                End If

                If Not statusMatch Then Continue For

                ' Text match
                Dim textMatch As Boolean = String.IsNullOrWhiteSpace(query) OrElse
                                           item.WastageID.ToString().Contains(query) OrElse
                                           (item.WarehouseName IsNot Nothing AndAlso item.WarehouseName.ToLower().Contains(query)) OrElse
                                           (item.UserName IsNot Nothing AndAlso item.UserName.ToLower().Contains(query)) OrElse
                                           (item.Notes IsNot Nothing AndAlso item.Notes.ToLower().Contains(query)) OrElse
                                           item.WastageDate.ToString("dd/MM/yyyy").Contains(query) OrElse
                                           item.TotalValue.ToString("N3").Contains(query)

                If textMatch Then
                    FilteredWastageHistory.Add(item)
                End If
            Next
        End Sub

        Public Sub ClearHistoryFilter(parameter As Object)
            _historySearchText = ""
            _historyStatusFilter = 0
            OnPropertyChanged(NameOf(HistorySearchText))
            OnPropertyChanged(NameOf(HistoryStatusFilter))
            OnPropertyChanged(NameOf(HasHistoryFilter))
            ApplyStatusFilterSearch(String.Empty)
            FilterHistory()
            RaiseEvent HistoryFilterCleared()
        End Sub

        Private Sub LoadWastageDetails(header As WastageHeader)
            Try
                Dim details = _wastageService.GetWastageDetails(header.WastageID)
                header.Details = New ObservableCollection(Of WastageDetails)(details)
                AddHandler header.Details.CollectionChanged, AddressOf OnDetailsCollectionChanged
                For Each d In header.Details
                    AttachDetailHandler(d)
                Next
                ' Load into CurrentWastage for unified editing form
                CurrentWastage = header
                IsNewEntry = False
                IsEditing = True
                RaiseEvent WastageLoaded()
            Catch ex As Exception
                ' Log
            End Try
        End Sub

        Private Sub AddNew()
            Dim newWastage = New WastageHeader() With {
                .UserID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 0),
                .WastageDate = DateTime.Now,
                .WarehouseID = If(Warehouses.Any(), Warehouses.First().WarehouseID, 1)
            }
            newWastage.Details = New ObservableCollection(Of WastageDetails)()
            AddHandler newWastage.Details.CollectionChanged, AddressOf OnDetailsCollectionChanged
            CurrentWastage = newWastage
            IsNewEntry = True
            IsEditing = True
            AddItem()
            RaiseEvent WastageLoaded()
        End Sub

        Public Sub AddItem()
            If CurrentWastage Is Nothing OrElse CurrentWastage.Details Is Nothing Then Return
            Dim newDetail As New WastageDetails()
            AttachDetailHandler(newDetail)
            CurrentWastage.Details.Add(newDetail)
        End Sub

        Public Sub AttachDetailHandler(item As WastageDetails)
            If item IsNot Nothing Then
                RemoveHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
                AddHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
            End If
        End Sub

        Private Sub OnDetailsCollectionChanged(sender As Object, e As Specialized.NotifyCollectionChangedEventArgs)
            If e.NewItems IsNot Nothing Then
                For Each item As WastageDetails In e.NewItems
                    AttachDetailHandler(item)
                Next
            End If
            If e.OldItems IsNot Nothing Then
                For Each item As WastageDetails In e.OldItems
                    RemoveHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
                Next
            End If
            NotifyActionButtonStates()
        End Sub

        Private _isUpdatingDetail As Boolean = False

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If _isUpdatingDetail Then Return

            Dim detail = DirectCast(sender, WastageDetails)
            
            If e.PropertyName = "ProductCode" AndAlso Not String.IsNullOrEmpty(detail.ProductCode) Then
                _isUpdatingDetail = True
                Try
                    Dim prod = AvailableProducts.FirstOrDefault(Function(p) (Not String.IsNullOrEmpty(p.Barcode) AndAlso p.Barcode = detail.ProductCode) OrElse p.ProductID.ToString() = detail.ProductCode)
                    If prod IsNot Nothing Then
                        detail.ProductID = prod.ProductID
                        detail.ProductName = prod.ProductName
                        If detail.Quantity = 0 Then detail.Quantity = 1
                        
                        ' Use InventoryService to get Cost (according to InventoryCostingSettings) and Stock
                        Try
                            Dim costRes = _inventoryService.GetProductCostByPolicy(detail.ProductID, CurrentWastage.WarehouseID, "Wastage")
                            Dim policyCost = If(costRes IsNot Nothing, costRes.ResolvedCost, 0D)
                            detail.CostPrice = If(policyCost > 0, policyCost, prod.PurchasePrice)
                        Catch ex As Exception
                            detail.CostPrice = prod.PurchasePrice
                        End Try
                        
                        Try
                            detail.AvailableQuantity = _inventoryService.GetStockByProduct(detail.ProductID, CurrentWastage.WarehouseID)
                        Catch ex As Exception
                            detail.AvailableQuantity = 0
                        End Try
                    End If
                Catch ex As Exception
                    Errors.SnapMessageService.ShowError(ex, "خطأ أثناء جلب بيانات الصنف", "WastageViewModel")
                End Try
                _isUpdatingDetail = False
            ElseIf e.PropertyName = "ProductID" AndAlso detail.ProductID > 0 Then
                _isUpdatingDetail = True
                Try
                    Dim prod = AvailableProducts.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)
                    If prod IsNot Nothing Then
                        detail.ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString())
                        detail.ProductName = prod.ProductName
                        If detail.Quantity = 0 Then detail.Quantity = 1
                        
                        Try
                            Dim costRes = _inventoryService.GetProductCostByPolicy(detail.ProductID, CurrentWastage.WarehouseID, "Wastage")
                            Dim policyCost = If(costRes IsNot Nothing, costRes.ResolvedCost, 0D)
                            detail.CostPrice = If(policyCost > 0, policyCost, prod.PurchasePrice)
                        Catch ex As Exception
                            detail.CostPrice = prod.PurchasePrice
                        End Try
                        
                        Try
                            detail.AvailableQuantity = _inventoryService.GetStockByProduct(detail.ProductID, CurrentWastage.WarehouseID)
                        Catch ex As Exception
                            detail.AvailableQuantity = 0
                        End Try
                    End If
                Catch ex As Exception
                    Errors.SnapMessageService.ShowError(ex, "خطأ أثناء جلب بيانات الصنف", "WastageViewModel")
                End Try
                _isUpdatingDetail = False
            ElseIf e.PropertyName = "Quantity" Then
                If detail.Quantity > detail.AvailableQuantity Then
                    RaiseEvent RequestSnackbar($"⚠️ تنبيه: الكمية المدخلة ({detail.Quantity}) تتجاوز الرصيد المتاح ({detail.AvailableQuantity}) للصنف: {detail.ProductName}")
                End If
            End If
            NotifyActionButtonStates()
        End Sub

        Private Sub RemoveItem(parameter As Object)
            Dim item = TryCast(parameter, WastageDetails)
            If item IsNot Nothing AndAlso CurrentWastage IsNot Nothing AndAlso CurrentWastage.Details IsNot Nothing Then
                CurrentWastage.Details.Remove(item)
                CurrentWastage.TotalValue = CurrentWastage.Details.Sum(Function(d) d.TotalCost)
                NotifyActionButtonStates()
            End If
        End Sub

        Private Function CanSave() As Boolean
            If Not IsEditing OrElse CurrentWastage Is Nothing OrElse CurrentWastage.IsPosted OrElse CurrentWastage.WarehouseID <= 0 Then Return False
            If CurrentPermissions IsNot Nothing Then
                If CurrentWastage.WastageID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
                If CurrentWastage.WastageID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False
            End If
            Return CurrentWastage.Details IsNot Nothing AndAlso
                   CurrentWastage.Details.Any(Function(d) d IsNot Nothing AndAlso d.ProductID > 0 AndAlso d.Quantity > 0D)
        End Function

        Private Sub Save()
            Try
                ' حذف الصفوف الفارغة (لا كود ولا اسم صنف) قبل الحفظ
                If CurrentWastage.Details IsNot Nothing Then
                    Dim emptyRows = CurrentWastage.Details.Where(
                        Function(d) d.ProductID = 0 AndAlso
                                    String.IsNullOrWhiteSpace(d.ProductCode) AndAlso
                                    String.IsNullOrWhiteSpace(d.ProductName)).ToList()
                    For Each row In emptyRows
                        CurrentWastage.Details.Remove(row)
                    Next
                End If

                CurrentWastage.TotalValue = CurrentWastage.Details.Sum(Function(d) d.TotalCost)
                Dim newId = _wastageService.SaveWastage(CurrentWastage, CurrentWastage.Details.ToList())
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.Wastage.SavedSuccess, "نجاح")
                IsEditing = False
                LoadHistory()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Wastage.OperationFailed)
            End Try
        End Sub

        Private Function CanPost() As Boolean
            If CurrentWastage Is Nothing OrElse CurrentWastage.IsPosted OrElse CurrentWastage.WastageID <= 0 OrElse CurrentWastage.WarehouseID <= 0 Then Return False
            If CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanEdit Then Return False
            Return CurrentWastage.Details IsNot Nothing AndAlso
                   CurrentWastage.Details.Any(Function(d) d IsNot Nothing AndAlso d.ProductID > 0 AndAlso d.Quantity > 0D)
        End Function

        Private Sub Post()
            ExecutePostWastage(CurrentWastage)
        End Sub

        Private Function CanExecutePostCard(parameter As Object) As Boolean
            Dim header = TryCast(parameter, WastageHeader)
            Return header IsNot Nothing AndAlso header.CanShowPostCard
        End Function

        Private Sub ExecutePostCard(parameter As Object)
            ExecutePostWastage(TryCast(parameter, WastageHeader))
        End Sub

        Private Sub ExecutePostWastage(target As WastageHeader)
            If target Is Nothing OrElse target.IsPosted OrElse target.WastageID <= 0 Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Wastage.ConfirmPostMessage,
                                                 Errors.SystemMessages.Wastage.ConfirmPostTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.Wastage.ConfirmPostBtn, Errors.SystemMessages.Common.BtnCancel) Then
                Try
                    _wastageService.PostWastage(target.WastageID)
                    target.IsPosted = True
                    If CurrentWastage IsNot Nothing AndAlso CurrentWastage.WastageID = target.WastageID Then
                        CurrentWastage.IsPosted = True
                    End If
                    NotifyActionButtonStates()
                    Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.Wastage.PostedSuccess, "نجاح")
                    LoadHistory()
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Wastage.OperationFailed)
                End Try
            End If
        End Sub
        Private Function CanUnpost() As Boolean
            Return CanUnpostAllowed AndAlso
                   CurrentWastage IsNot Nothing AndAlso
                   CurrentWastage.IsPosted AndAlso
                   CurrentWastage.WastageID > 0
        End Function

        Private Sub Unpost()
            ExecuteUnpostWastage(CurrentWastage)
        End Sub

        Private Function CanExecuteUnpostCard(parameter As Object) As Boolean
            Dim header = TryCast(parameter, WastageHeader)
            Return CanUnpostAllowed AndAlso header IsNot Nothing AndAlso header.IsPosted AndAlso header.WastageID > 0
        End Function

        Private Sub ExecuteUnpostCard(parameter As Object)
            ExecuteUnpostWastage(TryCast(parameter, WastageHeader))
        End Sub

        Private Sub ExecuteUnpostWastage(target As WastageHeader)
            If Not CanUnpostAllowed OrElse target Is Nothing OrElse Not target.IsPosted OrElse target.WastageID <= 0 Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Wastage.ConfirmUnpostMessage,
                                                 Errors.SystemMessages.Wastage.ConfirmUnpostTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.Wastage.ConfirmUnpostBtn, Errors.SystemMessages.Common.BtnBack) Then
                Try
                    _wastageService.UnpostWastage(target.WastageID)
                    target.IsPosted = False
                    If CurrentWastage IsNot Nothing AndAlso CurrentWastage.WastageID = target.WastageID Then
                        CurrentWastage.IsPosted = False
                    End If
                    NotifyActionButtonStates()
                    RaiseEvent RequestSnackbar(Errors.SystemMessages.Wastage.UnpostedSuccess)
                    LoadHistory()
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Wastage.OperationFailed)
                End Try
            End If
        End Sub

        ' ─────────────────────────────────────────────
        ' طباعة مستند الهالك (PDF)
        ' ─────────────────────────────────────────────
        Private Function CanPrint() As Boolean
            Return CurrentWastage IsNot Nothing AndAlso CurrentWastage.WastageID > 0 AndAlso (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
        End Function

        Private Sub PrintWastage()
            ExecutePrintWastage(CurrentWastage)
        End Sub

        Private Function CanExecutePrintCard(parameter As Object) As Boolean
            Dim header = TryCast(parameter, WastageHeader)
            Return header IsNot Nothing AndAlso header.CanShowPrintCard
        End Function

        Private Sub ExecutePrintCard(parameter As Object)
            ExecutePrintWastage(TryCast(parameter, WastageHeader))
        End Sub

        Private Function PrepareWastageForExport(target As WastageHeader) As Boolean
            If target Is Nothing OrElse target.WastageID = 0 Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Wastage.SaveBeforePrint)
                Return False
            End If
            ' Ensure details are loaded for export/print
            If target.Details Is Nothing OrElse target.Details.Count = 0 Then
                Dim details = _wastageService.GetWastageDetails(target.WastageID)
                target.Details = New System.Collections.ObjectModel.ObservableCollection(Of WastageDetails)(details)
            End If
            ' Attach warehouse name
            Dim wh = Warehouses.FirstOrDefault(Function(w) w.WarehouseID = target.WarehouseID)
            If wh IsNot Nothing Then target.WarehouseName = wh.WarehouseName
            Return True
        End Function

        Private Sub ExecutePrintWastage(target As WastageHeader)
            Try
                If Not PrepareWastageForExport(target) Then Return
                Helpers.ReportExporter.ExportWastageVoucherToPdf(target)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Wastage.PrintError)
            End Try
        End Sub

        Private Sub ExportWastageToCsv()
            Try
                If Not PrepareWastageForExport(CurrentWastage) Then Return
                Helpers.ReportExporter.ExportWastageVoucherToCsv(CurrentWastage)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تصدير ورقة الهالك إلى CSV")
            End Try
        End Sub

        ' ─────────────────────────────────────────────
        ' استيراد من Excel
        ' ─────────────────────────────────────────────
        Private Function CanImport() As Boolean
            If Not IsEditing OrElse CurrentWastage Is Nothing OrElse CurrentWastage.IsPosted OrElse CurrentWastage.WarehouseID <= 0 Then Return False
            If CurrentPermissions IsNot Nothing Then
                If CurrentWastage.WastageID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
                If CurrentWastage.WastageID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False
            End If
            Return True
        End Function

        Private Sub ImportFromExcel()
            Try
                Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
                    .Title  = "استيراد أصناف الهالك من Excel",
                    .Filter = "Excel Files (*.xlsx)|*.xlsx",
                    .CheckFileExists = True
                }
                If dlg.ShowDialog() <> True Then Return

                Dim parsedEntries As New List(Of Helpers.ImportedRow)()

                ' ── Read using DocumentFormat.OpenXml (same as ExcelImporter pattern) ──
                Using doc As DocumentFormat.OpenXml.Packaging.SpreadsheetDocument =
                          DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(dlg.FileName, False)

                    Dim wbPart  = doc.WorkbookPart
                    Dim sheet   = wbPart.Workbook.Sheets.Elements(Of DocumentFormat.OpenXml.Spreadsheet.Sheet)().FirstOrDefault()
                    If sheet Is Nothing Then
                        RaiseEvent RequestSnackbar("⚠️ الملف فارغ أو لا يحتوي على بيانات")
                        Return
                    End If

                    Dim wsPart = CType(wbPart.GetPartById(sheet.Id), DocumentFormat.OpenXml.Packaging.WorksheetPart)
                    Dim allRows = wsPart.Worksheet.Descendants(Of DocumentFormat.OpenXml.Spreadsheet.Row)().ToList()
                    Dim sst As DocumentFormat.OpenXml.Packaging.SharedStringTablePart = wbPart.SharedStringTablePart

                    If allRows.Count = 0 Then
                        RaiseEvent RequestSnackbar("⚠️ الملف فارغ أو لا يحتوي على بيانات")
                        Return
                    End If

                    ' Smart header detection: find the row containing "كود" in column A
                    Dim dataStartIndex As Integer = 1  ' default: skip row 1 (header)
                    For idx = 0 To Math.Min(9, allRows.Count - 1)
                        Dim scanCells = allRows(idx).Elements(Of DocumentFormat.OpenXml.Spreadsheet.Cell)().ToList()
                        Dim scanVal = GetCellStringValue(scanCells, "A", sst).Trim()
                        If scanVal.Contains("كود") OrElse scanVal.ToLower().Contains("code") OrElse scanVal.ToLower().Contains("barcode") Then
                            dataStartIndex = idx + 1  ' start from next row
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

                ApplyImportedWastageEntries(parsedEntries)

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Wastage.ImportExcelError)
            End Try
        End Sub

        Private Sub ApplyImportedWastageEntries(entries As List(Of Helpers.ImportedRow))
            If CurrentWastage Is Nothing Then Return
            If entries Is Nothing OrElse entries.Count = 0 Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.EmptyImportFile)
                Return
            End If

            If CurrentWastage.Details Is Nothing Then
                CurrentWastage.Details = New System.Collections.ObjectModel.ObservableCollection(Of WastageDetails)()
            End If

            Dim empties = CurrentWastage.Details.Where(Function(d) d.ProductID <= 0).ToList()
            For Each em In empties
                CurrentWastage.Details.Remove(em)
            Next

            Dim existingByProductId As New Dictionary(Of Integer, WastageDetails)()
            For Each d In CurrentWastage.Details
                If d.ProductID > 0 AndAlso Not existingByProductId.ContainsKey(d.ProductID) Then
                    existingByProductId(d.ProductID) = d
                End If
            Next

            Dim matchedCount As Integer = 0
            Dim unmatchedList As New System.Text.StringBuilder()

            For Each entry In entries
                Dim codeVal = If(entry.Barcode, String.Empty).Trim()
                If String.IsNullOrEmpty(codeVal) Then Continue For
                Dim qty As Decimal = If(entry.Quantity > 0D, entry.Quantity, 1D)

                ' Match by Barcode, ProductID, or ProductName
                Dim prod = AvailableProducts.FirstOrDefault(
                    Function(p) (Not String.IsNullOrEmpty(p.Barcode) AndAlso String.Equals(p.Barcode.Trim(), codeVal, StringComparison.OrdinalIgnoreCase)) OrElse
                                p.ProductID.ToString() = codeVal OrElse
                                (Not String.IsNullOrEmpty(p.ProductName) AndAlso
                                 String.Equals(p.ProductName.Trim(), codeVal, StringComparison.OrdinalIgnoreCase)))

                If prod IsNot Nothing Then
                    If existingByProductId.ContainsKey(prod.ProductID) Then
                        existingByProductId(prod.ProductID).Quantity = qty
                    Else
                        Dim newDetail As New WastageDetails() With {
                            .ProductID   = prod.ProductID,
                            .ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString()),
                            .ProductName = prod.ProductName,
                            .Quantity    = qty
                        }
                        Try
                            Dim costRes = _inventoryService.GetProductCostByPolicy(prod.ProductID, CurrentWastage.WarehouseID, "Wastage")
                            Dim policyCost = If(costRes IsNot Nothing, costRes.ResolvedCost, 0D)
                            newDetail.CostPrice = If(policyCost > 0, policyCost, prod.PurchasePrice)
                        Catch
                            newDetail.CostPrice = prod.PurchasePrice
                        End Try
                        Try
                            newDetail.AvailableQuantity = _inventoryService.GetStockByProduct(prod.ProductID, CurrentWastage.WarehouseID)
                        Catch
                            newDetail.AvailableQuantity = 0
                        End Try
                        AttachDetailHandler(newDetail)
                        CurrentWastage.Details.Add(newDetail)
                        existingByProductId(prod.ProductID) = newDetail
                    End If
                    matchedCount += 1
                Else
                    unmatchedList.AppendLine($"  • {codeVal}")
                End If
            Next

            CurrentWastage.TotalValue = CurrentWastage.Details.Sum(Function(d) d.TotalCost)
            DetailSearchText = String.Empty
            RefreshDetailsViewSource()
            NotifyActionButtonStates()

            Dim msg = $"✅ تم استيراد {matchedCount} صنف بنجاح."
            If unmatchedList.Length > 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.StockTake.ImportPartialSummary(matchedCount), Errors.SystemMessages.Wastage.ImportResultTitle, Errors.SystemMessages.StockTake.ImportPartialDetails(unmatchedList.ToString()))
            Else
                RaiseEvent RequestSnackbar(msg)
            End If
        End Sub

        ' ─────────────────────────────────────────────
        ' تنزيل قالب Excel للاستيراد
        ' ─────────────────────────────────────────────
        Private Sub DownloadTemplate()
            Try
                Dim dlg As New Microsoft.Win32.SaveFileDialog() With {
                    .Title           = "حفظ قالب استيراد الهالك",
                    .FileName        = "قالب_استيراد_الهالك.xlsx",
                    .Filter          = "Excel Files (*.xlsx)|*.xlsx",
                    .DefaultExt      = "xlsx",
                    .OverwritePrompt = True
                }
                If dlg.ShowDialog() <> True Then Return

                Using ms As New System.IO.MemoryStream()
                    Using doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(
                                    ms, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook)

                        ' ── Workbook
                        Dim wbPart = doc.AddWorkbookPart()
                        wbPart.Workbook = New DocumentFormat.OpenXml.Spreadsheet.Workbook()

                        ' ── Worksheet
                        Dim wsPart = wbPart.AddNewPart(Of DocumentFormat.OpenXml.Packaging.WorksheetPart)()
                        Dim sheetData As New DocumentFormat.OpenXml.Spreadsheet.SheetData()
                        wsPart.Worksheet = New DocumentFormat.OpenXml.Spreadsheet.Worksheet(sheetData)

                        ' ── Sheets registry
                        Dim sheets As New DocumentFormat.OpenXml.Spreadsheet.Sheets()
                        wbPart.Workbook.AppendChild(sheets)
                        Dim sh As New DocumentFormat.OpenXml.Spreadsheet.Sheet() With {
                            .Id      = wbPart.GetIdOfPart(wsPart),
                            .SheetId = 1,
                            .Name    = "الهالك"
                        }
                        sheets.AppendChild(sh)

                        ' ── Row 1: Header
                        Dim headerRow As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 1}
                        Dim hdrLabels = {"كود الصنف / الباركود (*)", "الكمية (*)", "اسم الصنف (للمرجع)", "ملاحظات"}
                        Dim hdrCols   = {"A", "B", "C", "D"}
                        For i = 0 To hdrLabels.Length - 1
                            headerRow.AppendChild(MakeTextCell(hdrCols(i) & "1", hdrLabels(i)))
                        Next
                        sheetData.AppendChild(headerRow)

                        ' ── Row 2: Sample 1
                        Dim row2 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 2}
                        row2.AppendChild(MakeTextCell("A2",   "1001"))
                        row2.AppendChild(MakeNumberCell("B2", "5"))
                        row2.AppendChild(MakeTextCell("C2",   "مثال - تفاح أحمر"))
                        row2.AppendChild(MakeTextCell("D2",   "صنف تالف"))
                        sheetData.AppendChild(row2)

                        ' ── Row 3: Sample 2
                        Dim row3 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 3}
                        row3.AppendChild(MakeTextCell("A3",   "BARCODE123"))
                        row3.AppendChild(MakeNumberCell("B3", "2.5"))
                        row3.AppendChild(MakeTextCell("C3",   "مثال - عصير برتقال"))
                        row3.AppendChild(MakeTextCell("D3",   "تلف بسبب التخزين"))
                        sheetData.AppendChild(row3)

                        ' ── Rows 4-33: Empty data rows
                        For r = 4 To 33
                            Dim dr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {
                                .RowIndex = CUInt(r)
                            }
                            dr.AppendChild(MakeTextCell("A" & r, ""))
                            dr.AppendChild(MakeNumberCell("B" & r, ""))
                            sheetData.AppendChild(dr)
                        Next

                        ' ── Row 35: Instructions header
                        Dim instrHdr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 35}
                        instrHdr.AppendChild(MakeTextCell("A35", "تعليمات الاستيراد:"))
                        sheetData.AppendChild(instrHdr)

                        ' ── Rows 36-41: Instruction lines
                        Dim notes() As String = {
                            "1. العمود A (إلزامي): كود الصنف أو الباركود أو رقم ID الصنف في النظام.",
                            "2. العمود B (إلزامي): الكمية التالفة — يمكن استخدام الكسور مثل: 2.500",
                            "3. العمود C (اختياري): اسم الصنف للمرجع فقط — لن يُستخدم في الاستيراد.",
                            "4. العمود D (اختياري): ملاحظات — لن تُستخدم في الاستيراد.",
                            "5. ابدأ الإدخال من الصف 4 — الصفوف 2-3 هي بيانات تجريبية يمكن حذفها.",
                            "6. الأصناف التي لا يجد النظام لها تطابق سيُبلَّغ عنها بعد الاستيراد."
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

                ' Open the saved file
                Process.Start(New System.Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                RaiseEvent RequestSnackbar("✅ تم إنشاء القالب — افتحه وأدخل البيانات ثم استورد")

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر إنشاء القالب")
            End Try
        End Sub

        ' ── OpenXml helpers (match ExcelImporter pattern) ──────────────────

        ''' <summary>Gets the display string of a cell, resolving SharedString if needed.</summary>
        Private Shared Function GetCellStringValue(
                cells As System.Collections.Generic.List(Of DocumentFormat.OpenXml.Spreadsheet.Cell),
                colLetter As String,
                sst As DocumentFormat.OpenXml.Packaging.SharedStringTablePart) As String

            Dim cell = cells.FirstOrDefault(
                Function(c) c.CellReference IsNot Nothing AndAlso
                            c.CellReference.Value IsNot Nothing AndAlso
                            c.CellReference.Value.StartsWith(colLetter, StringComparison.OrdinalIgnoreCase))

            If cell Is Nothing OrElse cell.CellValue Is Nothing Then Return ""

            Dim val = cell.CellValue.Text
            If cell.DataType IsNot Nothing AndAlso
               cell.DataType.Value = DocumentFormat.OpenXml.Spreadsheet.CellValues.SharedString AndAlso
               sst IsNot Nothing Then
                Dim idx As Integer
                If Integer.TryParse(val, idx) Then
                    val = sst.SharedStringTable.Elements(Of DocumentFormat.OpenXml.Spreadsheet.SharedStringItem)().
                              ElementAtOrDefault(idx)?.InnerText
                End If
            End If
            Return If(val, "")
        End Function

        Private Shared Function MakeTextCell(ref As String, text As String) As DocumentFormat.OpenXml.Spreadsheet.Cell
            Return New DocumentFormat.OpenXml.Spreadsheet.Cell() With {
                .CellReference = ref,
                .DataType      = DocumentFormat.OpenXml.Spreadsheet.CellValues.InlineString,
                .InlineString  = New DocumentFormat.OpenXml.Spreadsheet.InlineString(
                                     New DocumentFormat.OpenXml.Spreadsheet.Text(text))
            }
        End Function

        Private Shared Function MakeNumberCell(ref As String, number As String) As DocumentFormat.OpenXml.Spreadsheet.Cell
            Return New DocumentFormat.OpenXml.Spreadsheet.Cell() With {
                .CellReference = ref,
                .CellValue     = New DocumentFormat.OpenXml.Spreadsheet.CellValue(number)
            }
        End Function

    End Class
End Namespace

