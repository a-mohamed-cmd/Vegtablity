Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Globalization
Imports System.Linq
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace ViewModels
    ''' <summary>متحكم شاشة التحويلات المخزنية بنمط MVVM مع إعادة استخدام BaseInvoiceViewModel وأدوات Controls/.</summary>
    Public Class WarehouseTransferViewModel
        Inherits BaseInvoiceViewModel

        Private ReadOnly _transferService As New WarehouseTransferService()
        Private ReadOnly _cancelledTransferService As New CancelledTransferService()
        Private ReadOnly _warehouseService As New WarehouseService()
        Private ReadOnly _productService As New ProductService()
        Private ReadOnly _inventoryService As New InventoryService()
        Private ReadOnly _permissionService As New PermissionService()
        Public Class TransferProductTypeFilterOption
            Public Property Key As String
            Public Property DisplayName As String
            Public Property AllowedTypes As HashSet(Of Integer)

            Public Overrides Function ToString() As String
                Return DisplayName
            End Function
        End Class

        Private _filterProductsByWarehouseStock As Boolean = True
        Private _allActiveProductsCache As New List(Of Product)()
        Private _loadedWarehouseProducts As New List(Of Product)()

        Private ReadOnly _bridgeHeader As New InvoiceHeader()

        Protected Overrides ReadOnly Property ActiveInvoiceHeader As InvoiceHeader
            Get
                Return _bridgeHeader
            End Get
        End Property

        Public Property AllWarehouses As New List(Of Warehouse)()
        Public Property FilteredFromWarehouses As New ObservableCollection(Of Warehouse)()
        Public Property FilteredToWarehouses As New ObservableCollection(Of Warehouse)()

        Public Property AllProductTypeFilters As New List(Of TransferProductTypeFilterOption)()
        Public Property FilteredProductTypeFilters As New ObservableCollection(Of TransferProductTypeFilterOption)()

        Private _selectedProductTypeFilter As TransferProductTypeFilterOption
        Public Property SelectedProductTypeFilter As TransferProductTypeFilterOption
            Get
                Return _selectedProductTypeFilter
            End Get
            Set(value As TransferProductTypeFilterOption)
                If SetProperty(_selectedProductTypeFilter, value) Then
                    ApplyProductTypeFilter()
                End If
            End Set
        End Property

        Private _products As New ObservableCollection(Of Product)()
        Public Property Products As ObservableCollection(Of Product)
            Get
                Return _products
            End Get
            Set(value As ObservableCollection(Of Product))
                SetProperty(_products, value)
            End Set
        End Property

        Private _currentTransfer As New TransferHeader()
        Public Property CurrentTransfer As TransferHeader
            Get
                Return _currentTransfer
            End Get
            Set(value As TransferHeader)
                If _currentTransfer IsNot Nothing Then
                    RemoveHandler _currentTransfer.PropertyChanged, AddressOf OnTransferHeaderPropertyChanged
                End If
                SetProperty(_currentTransfer, value)
                If _currentTransfer IsNot Nothing Then
                    If _currentTransfer.Details Is Nothing Then
                        _currentTransfer.Details = New ObservableCollection(Of InvoiceDetail)()
                    End If
                    _bridgeHeader.Details = _currentTransfer.Details
                    AddHandler _currentTransfer.PropertyChanged, AddressOf OnTransferHeaderPropertyChanged
                    TransferDateText = _currentTransfer.TransferDate.ToString("dd/MM/yyyy")
                End If
                LoadProductsForCurrentWarehouse()
                RaiseAllTransferStateProperties()
            End Set
        End Property

        Private _transferDateText As String = DateTime.Now.ToString("dd/MM/yyyy")
        Public Property TransferDateText As String
            Get
                Return _transferDateText
            End Get
            Set(value As String)
                SetProperty(_transferDateText, value)
            End Set
        End Property

        Private _fromWarehouseSearchText As String = String.Empty
        Public Property FromWarehouseSearchText As String
            Get
                Return _fromWarehouseSearchText
            End Get
            Set(value As String)
                SetProperty(_fromWarehouseSearchText, value)
            End Set
        End Property

        Private _toWarehouseSearchText As String = String.Empty
        Public Property ToWarehouseSearchText As String
            Get
                Return _toWarehouseSearchText
            End Get
            Set(value As String)
                SetProperty(_toWarehouseSearchText, value)
            End Set
        End Property

        Public ReadOnly Property CanShowDeleteButton As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso CurrentTransfer.TransferID > 0 AndAlso Not CurrentTransfer.IsPosted AndAlso
                       Not CurrentTransfer.IsCancelled AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanDelete)
            End Get
        End Property

        Public ReadOnly Property TotalItemsCount As Integer
            Get
                Return _allInvoiceDetails.Where(Function(d) d IsNot Nothing AndAlso d.ProductID > 0).Count()
            End Get
        End Property

        Public ReadOnly Property IsTransferCancelled As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso CurrentTransfer.IsCancelled
            End Get
        End Property

        Private _isGuideCardOpen As Boolean = False
        Public Property IsGuideCardOpen As Boolean
            Get
                Return _isGuideCardOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isGuideCardOpen, value)
            End Set
        End Property

        Public ReadOnly Property IsTransferPosted As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso CurrentTransfer.IsPosted AndAlso Not CurrentTransfer.IsCancelled
            End Get
        End Property

        Public ReadOnly Property IsEditAllowed As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso Not CurrentTransfer.IsPosted AndAlso Not CurrentTransfer.IsCancelled
            End Get
        End Property

        Public ReadOnly Property IsTransferLocked As Boolean
            Get
                Return CurrentTransfer Is Nothing OrElse CurrentTransfer.IsPosted OrElse CurrentTransfer.IsCancelled
            End Get
        End Property

        Private _canCopyWarehouseTransfer As Boolean = False

        Public ReadOnly Property CanShowAddButton As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd
            End Get
        End Property

        Public ReadOnly Property CanShowCopyButton As Boolean
            Get
                Return _canCopyWarehouseTransfer AndAlso
                       CurrentTransfer IsNot Nothing AndAlso
                       CurrentTransfer.TransferID > 0 AndAlso
                       Not CurrentTransfer.IsCancelled AndAlso
                       Not _isSaving
            End Get
        End Property

        Public ReadOnly Property CanShowSaveButton As Boolean
            Get
                Return CanExecuteSaveDraft(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowPostButton As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso CurrentTransfer.TransferID > 0 AndAlso
                       Not CurrentTransfer.IsPosted AndAlso Not CurrentTransfer.IsCancelled AndAlso
                       Not _isSaving AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit) AndAlso
                       CurrentTransfer.FromWarehouseID.HasValue AndAlso CurrentTransfer.FromWarehouseID.Value > 0 AndAlso
                       CurrentTransfer.ToWarehouseID.HasValue AndAlso CurrentTransfer.ToWarehouseID.Value > 0 AndAlso
                       CurrentTransfer.FromWarehouseID.Value <> CurrentTransfer.ToWarehouseID.Value AndAlso
                       _allInvoiceDetails.Any(Function(d) d IsNot Nothing AndAlso d.ProductID > 0 AndAlso d.Quantity > 0D)
            End Get
        End Property

        Public ReadOnly Property CanShowUnpostButton As Boolean
            Get
                Return IsTransferPosted AndAlso Not _isSaving AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Public ReadOnly Property CanShowPrintButton As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso CurrentTransfer.TransferID > 0 AndAlso Not _isSaving AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
            End Get
        End Property

        Public ReadOnly Property CanShowImportButton As Boolean
            Get
                Return IsEditAllowed AndAlso Not _isSaving AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Public ReadOnly Property CanShowDownloadTemplateButton As Boolean
            Get
                Return IsEditAllowed AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Private Function CanExecuteSaveDraft(obj As Object) As Boolean
            If _isSaving OrElse Not IsEditAllowed OrElse CurrentTransfer Is Nothing Then Return False
            If CurrentTransfer.TransferID = 0 AndAlso CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanAdd Then Return False
            If CurrentTransfer.TransferID > 0 AndAlso CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanEdit Then Return False
            If Not CurrentTransfer.FromWarehouseID.HasValue OrElse CurrentTransfer.FromWarehouseID.Value <= 0 OrElse
               Not CurrentTransfer.ToWarehouseID.HasValue OrElse CurrentTransfer.ToWarehouseID.Value <= 0 OrElse
               CurrentTransfer.FromWarehouseID.Value = CurrentTransfer.ToWarehouseID.Value Then Return False
            Return _allInvoiceDetails.Any(Function(d) d IsNot Nothing AndAlso d.ProductID > 0 AndAlso d.Quantity > 0D)
        End Function

        Public Property NewCommand As ICommand
        Public Property CopyTransferCommand As ICommand
        Public Property AddItemCommand As ICommand
        Public Property RemoveItemCommand As ICommand
        Public Property SaveCommand As ICommand
        Public Property PostCommand As ICommand
        Public Property SaveAndPostCommand As ICommand
        Public Property UnpostCommand As ICommand
        Public Property DeleteTransferCommand As ICommand
        Public Property PrintCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property ImportExcelCommand As ICommand
        Public Property ToggleGuideCardCommand As ICommand
        Public Property CloseGuideCardCommand As ICommand

        Public Event TransferLoaded As Action

        Public Sub New()
            InitializeInvoiceDetailsBase()
            NewCommand = New RelayCommand(AddressOf ExecuteNew, Function(o) CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd)
            CopyTransferCommand = New RelayCommand(AddressOf ExecuteCopyTransfer, AddressOf CanExecuteCopyTransfer)
            AddItemCommand = New RelayCommand(AddressOf ExecuteAddItem, Function(o) IsEditAllowed)
            RemoveItemCommand = New RelayCommand(AddressOf ExecuteRemoveItem, Function(o) IsEditAllowed)
            SaveCommand = New RelayCommand(AddressOf ExecuteSaveDraft, AddressOf CanExecuteSaveDraft)
            PostCommand = New RelayCommand(AddressOf ExecutePost, Function(o) CanShowPostButton)
            SaveAndPostCommand = New RelayCommand(AddressOf ExecutePost, Function(o) CanShowPostButton)
            UnpostCommand = New RelayCommand(AddressOf ExecuteUnpost, Function(o) CanShowUnpostButton)
            DeleteTransferCommand = New RelayCommand(AddressOf ExecuteDelete, Function(o) CanShowDeleteButton AndAlso Not IsSaving)
            PrintCommand = New RelayCommand(AddressOf ExecutePrint, Function(o) CanShowPrintButton)
            DownloadTemplateCommand = New RelayCommand(AddressOf ExecuteDownloadTemplate, Function(o) CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd)
            ImportExcelCommand = New RelayCommand(AddressOf ExecuteImportExcel, Function(o) IsEditAllowed AndAlso Not IsSaving)
            ToggleGuideCardCommand = New RelayCommand(Sub(o) IsGuideCardOpen = Not IsGuideCardOpen)
            CloseGuideCardCommand = New RelayCommand(Sub(o) IsGuideCardOpen = False)

            LoadPermissions("WarehouseTransfers")
            If CurrentPermissions Is Nothing Then
                CurrentPermissions = New RolePermission With {.CanView = True, .CanAdd = True, .CanEdit = True, .CanDelete = True, .CanPrint = True}
            End If
            Try
                Dim compInfo = New SettingsService().GetCompanyInfo()
                Dim isCopyEnabled = (compInfo IsNot Nothing AndAlso compInfo.EnableTransferCopy)
                If Session.CurrentUser IsNot Nothing Then
                    Dim copyPerm = _permissionService.GetPermissionsForForm(Session.CurrentUser.RoleID, "WarehouseTransfersCopy")
                    _canCopyWarehouseTransfer = PermissionService.CanCopyDocument(isCopyEnabled, copyPerm, CurrentPermissions)
                Else
                    _canCopyWarehouseTransfer = False
                End If
            Catch
                _canCopyWarehouseTransfer = False
            End Try
            LoadReferenceData()
            ExecuteNew(Nothing)
        End Sub

        Private Sub RaiseAllTransferStateProperties()
            OnPropertyChanged(NameOf(IsTransferCancelled))
            OnPropertyChanged(NameOf(IsTransferPosted))
            OnPropertyChanged(NameOf(IsEditAllowed))
            OnPropertyChanged(NameOf(IsTransferLocked))
            OnPropertyChanged(NameOf(CanShowAddButton))
            OnPropertyChanged(NameOf(CanShowCopyButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowPostButton))
            OnPropertyChanged(NameOf(CanShowUnpostButton))
            OnPropertyChanged(NameOf(CanShowDeleteButton))
            OnPropertyChanged(NameOf(CanShowPrintButton))
            OnPropertyChanged(NameOf(CanShowImportButton))
            OnPropertyChanged(NameOf(CanShowDownloadTemplateButton))
            OnPropertyChanged(NameOf(TotalItemsCount))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub OnTransferHeaderPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(TransferHeader.FromWarehouseID) Then
                If _filterProductsByWarehouseStock Then
                    LoadProductsForCurrentWarehouse()
                End If
                RefreshCostsForSelectedFromWarehouse()
            End If
            RaiseAllTransferStateProperties()
        End Sub

        Private Sub LoadReferenceData()
            Try
                InitializeProductTypeFilters()
                AllWarehouses = _warehouseService.GetAllWarehouses()
                ApplyFromWarehouseFilter(String.Empty)
                ApplyToWarehouseFilter(String.Empty)

                Dim costingSettings = _inventoryService.GetInventoryCostingSettings()
                _filterProductsByWarehouseStock = If(costingSettings IsNot Nothing, costingSettings.FilterTransferProductsByWarehouseStock, True)
                If Not _filterProductsByWarehouseStock Then
                    _allActiveProductsCache = _productService.GetAllProducts().
                        Where(Function(p) p IsNot Nothing AndAlso p.IsActive).ToList()
                End If
            Catch ex As Exception
                SnackbarService.ShowError(ex, "تعذر تحميل بيانات المستودعات والأصناف")
            End Try
        End Sub

        Private Sub InitializeProductTypeFilters()
            AllProductTypeFilters = New List(Of TransferProductTypeFilterOption) From {
                New TransferProductTypeFilterOption With {
                    .Key = "APPROVED",
                    .DisplayName = "المعتمد للتحويل (عادي + مصنّع + وسيط)",
                    .AllowedTypes = New HashSet(Of Integer) From {1, 2, 3}
                },
                New TransferProductTypeFilterOption With {
                    .Key = "ALL",
                    .DisplayName = "الكل (شامل المواد الخام)",
                    .AllowedTypes = New HashSet(Of Integer) From {0, 1, 2, 3}
                },
                New TransferProductTypeFilterOption With {
                    .Key = "MANUFACTURED",
                    .DisplayName = "منتج مصنّع فقط",
                    .AllowedTypes = New HashSet(Of Integer) From {2}
                },
                New TransferProductTypeFilterOption With {
                    .Key = "INTERMEDIATE",
                    .DisplayName = "منتج وسيط فقط",
                    .AllowedTypes = New HashSet(Of Integer) From {3}
                },
                New TransferProductTypeFilterOption With {
                    .Key = "REGULAR",
                    .DisplayName = "أصناف عادية فقط",
                    .AllowedTypes = New HashSet(Of Integer) From {1}
                },
                New TransferProductTypeFilterOption With {
                    .Key = "RAW",
                    .DisplayName = "مواد أولية (خام) فقط",
                    .AllowedTypes = New HashSet(Of Integer) From {0}
                }
            }
            _selectedProductTypeFilter = AllProductTypeFilters.FirstOrDefault()
            ApplyProductTypeFilterSearch(String.Empty)
            OnPropertyChanged(NameOf(SelectedProductTypeFilter))
        End Sub

        Public Sub ApplyProductTypeFilterSearch(searchText As String)
            Dim term = If(searchText, String.Empty).Trim()
            FilteredProductTypeFilters.Clear()
            For Each opt In AllProductTypeFilters
                If String.IsNullOrEmpty(term) OrElse
                   opt.DisplayName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredProductTypeFilters.Add(opt)
                End If
            Next
        End Sub

        Public Sub ApplyProductTypeFilter()
            Dim source = If(_loadedWarehouseProducts, New List(Of Product)())
            Dim allowed = _selectedProductTypeFilter?.AllowedTypes
            If allowed Is Nothing OrElse allowed.Count = 0 Then
                Products = New ObservableCollection(Of Product)(source)
            Else
                Products = New ObservableCollection(Of Product)(
                    source.Where(Function(p) p IsNot Nothing AndAlso allowed.Contains(p.ProductType)))
            End If
        End Sub

        Private Sub LoadProductsForCurrentWarehouse()
            Try
                If _filterProductsByWarehouseStock Then
                    Dim fromWh = If(CurrentTransfer IsNot Nothing, CurrentTransfer.FromWarehouseID, CType(Nothing, Integer?))
                    If fromWh.HasValue AndAlso fromWh.Value > 0 Then
                        Dim list = _productService.GetProductsForRecipeIngredients(
                            fromWh.Value,
                            includeManufactured:=True,
                            onlyPositiveStock:=True)
                        _loadedWarehouseProducts = If(list, New List(Of Product)())
                    Else
                        _loadedWarehouseProducts = New List(Of Product)()
                    End If
                Else
                    If _allActiveProductsCache.Count = 0 Then
                        _allActiveProductsCache = _productService.GetAllProducts().
                            Where(Function(p) p IsNot Nothing AndAlso p.IsActive).ToList()
                    End If
                    _loadedWarehouseProducts = _allActiveProductsCache
                End If
                ApplyProductTypeFilter()
            Catch ex As Exception
                SnackbarService.ShowError(ex, "تعذر تحميل قائمة الأصناف للمستودع المحدد")
            End Try
        End Sub

        Public Sub ApplyFromWarehouseFilter(searchText As String)
            FromWarehouseSearchText = If(searchText, String.Empty)
            FilteredFromWarehouses.Clear()
            For Each w In WarehouseService.FilterWarehouses(AllWarehouses, searchText)
                FilteredFromWarehouses.Add(w)
            Next
        End Sub

        Public Sub ApplyToWarehouseFilter(searchText As String)
            ToWarehouseSearchText = If(searchText, String.Empty)
            FilteredToWarehouses.Clear()
            For Each w In WarehouseService.FilterWarehouses(AllWarehouses, searchText)
                FilteredToWarehouses.Add(w)
            Next
        End Sub

        Private Sub RefreshCostsForSelectedFromWarehouse()
            If CurrentTransfer Is Nothing OrElse Not CurrentTransfer.FromWarehouseID.HasValue OrElse CurrentTransfer.FromWarehouseID.Value <= 0 Then Return
            If CurrentTransfer.IsPosted Then Return
            Dim fromWh = CurrentTransfer.FromWarehouseID.Value
            For Each d In _allInvoiceDetails
                If d IsNot Nothing AndAlso d.ProductID > 0 Then
                    Dim costRes = _transferService.GetProductCostForTransfer(d.ProductID, fromWh)
                    If costRes IsNot Nothing Then
                        d.UnitPrice = costRes.ResolvedCost
                        d.CostPrice = costRes.StockQuantity
                    End If
                End If
            Next
            RecalculateTotals()
        End Sub

        Public Sub ExecuteNew(obj As Object)
            For Each d In _allInvoiceDetails
                RemoveHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
            Next
            ResetDetailsState()

            Dim defaultFrom As Integer? = If(AllWarehouses.Count > 0, AllWarehouses(0).WarehouseID, CType(Nothing, Integer?))
            Dim defaultTo As Integer? = If(AllWarehouses.Count > 1, AllWarehouses(1).WarehouseID, CType(Nothing, Integer?))

            ' مثل فاتورة المبيعات: لا يتم تمرير ShiftID عند الإنشاء من WPF لعدم وجود وردية
            Dim fresh As New TransferHeader With {
                .TransferID = 0,
                .TransferDate = DateTime.Now,
                .FromWarehouseID = defaultFrom,
                .FromWarehouseName = If(AllWarehouses.Count > 0, AllWarehouses(0).WarehouseName, String.Empty),
                .ToWarehouseID = defaultTo,
                .ToWarehouseName = If(AllWarehouses.Count > 1, AllWarehouses(1).WarehouseName, String.Empty),
                .UserID = If(Session.CurrentUser IsNot Nothing, Session.CurrentUser.UserID, 1),
                .UserName = If(Session.CurrentUser IsNot Nothing, Session.CurrentUser.Username, String.Empty),
                .ShiftID = Nothing,
                .DeviceName = SafeMachineName(),
                .ClientRequestId = Guid.NewGuid().ToString("N"),
                .IsPosted = False
            }

            CurrentTransfer = fresh
            Dim firstRow As New InvoiceDetail With {.Quantity = 1D}
            AddHandler firstRow.PropertyChanged, AddressOf OnDetailPropertyChanged
            AppendDetailItemAndNavigate(firstRow)
            RecalculateTotals()
            RaiseEvent TransferLoaded()
        End Sub

        Private Sub ExecuteAddItem(obj As Object)
            If Not IsEditAllowed Then Return
            Dim row As New InvoiceDetail With {.Quantity = 1D}
            AddHandler row.PropertyChanged, AddressOf OnDetailPropertyChanged
            AppendDetailItemAndNavigate(row)
            RecalculateTotals()
        End Sub

        Private Sub ExecuteRemoveItem(obj As Object)
            If Not IsEditAllowed Then Return
            Dim item = TryCast(obj, InvoiceDetail)
            If item Is Nothing Then Return
            RemoveHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
            RemoveDetailItemAndRefresh(item)
            RecalculateTotals()
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            Dim detail = TryCast(sender, InvoiceDetail)
            If detail Is Nothing Then Return

            If e.PropertyName = NameOf(InvoiceDetail.ProductID) AndAlso detail.ProductID > 0 Then
                Dim fromWh = If(CurrentTransfer?.FromWarehouseID, 0)
                If fromWh > 0 Then
                    Dim costRes = _transferService.GetProductCostForTransfer(detail.ProductID, fromWh)
                    If costRes IsNot Nothing Then
                        detail.UnitPrice = costRes.ResolvedCost
                        detail.CostPrice = costRes.StockQuantity
                    End If
                End If
                RecalculateTotals()
                OnPropertyChanged(NameOf(TotalItemsCount))
            ElseIf e.PropertyName = NameOf(InvoiceDetail.Quantity) OrElse e.PropertyName = NameOf(InvoiceDetail.UnitPrice) Then
                RecalculateTotals()
            End If
        End Sub

        Public Sub RecalculateTotals()
            If CurrentTransfer Is Nothing Then Return
            Dim valid = _allInvoiceDetails.Where(Function(d) d IsNot Nothing AndAlso d.ProductID > 0).ToList()
            CurrentTransfer.TotalQty = valid.Sum(Function(d) d.Quantity)
            CurrentTransfer.TotalCost = valid.Sum(Function(d) d.TotalPrice)
            RaiseAllTransferStateProperties()
        End Sub

        Private Function ValidateBeforeSave() As Boolean
            If CurrentTransfer Is Nothing Then Return False
            If Not CurrentTransfer.FromWarehouseID.HasValue OrElse CurrentTransfer.FromWarehouseID.Value <= 0 OrElse
               Not CurrentTransfer.ToWarehouseID.HasValue OrElse CurrentTransfer.ToWarehouseID.Value <= 0 OrElse
               CurrentTransfer.FromWarehouseID.Value = CurrentTransfer.ToWarehouseID.Value Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.SelectDifferentWarehouses, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return False
            End If

            ' Sync parsed TransferDateText if user typed manually
            Dim parsedDate As DateTime
            If DateTime.TryParseExact(If(TransferDateText, "").Trim(), New String() {"dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"},
                                      CultureInfo.InvariantCulture, DateTimeStyles.None, parsedDate) Then
                CurrentTransfer.TransferDate = parsedDate.Date.Add(DateTime.Now.TimeOfDay)
            End If

            Dim validRows = _allInvoiceDetails.Where(Function(d) d IsNot Nothing AndAlso d.ProductID > 0 AndAlso d.Quantity > 0).ToList()
            If validRows.Count = 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.AddAtLeastOneItem, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return False
            End If

            RecalculateTotals()
            Return True
        End Function

        Private Sub ExecuteSaveDraft(obj As Object)
            SaveInternal(False)
        End Sub

        Private Sub ExecutePost(obj As Object)
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.WarehouseTransfers.ConfirmPost, "ترحيل التحويل المخزني") Then
                SaveInternal(True)
            End If
        End Sub

        Private Sub SaveInternal(postImmediately As Boolean)
            If _isSaving Then Return
            If CurrentTransfer Is Nothing Then Return

            Dim isNew = (CurrentTransfer.TransferID = 0)
            If isNew AndAlso CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanAdd Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.NoPermissionAdd, Errors.SystemMessages.Common.InsufficientPermissionsTitle)
                Return
            End If
            If Not isNew AndAlso CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanEdit Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.NoPermissionEdit, Errors.SystemMessages.Common.InsufficientPermissionsTitle)
                Return
            End If
            If Not IsEditAllowed Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.PostedCannotEdit, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If
            If Not ValidateBeforeSave() Then Return

            _isSaving = True
            OnPropertyChanged(NameOf(IsSaving))
            RaiseAllTransferStateProperties()

            Try
                If String.IsNullOrWhiteSpace(CurrentTransfer.ClientRequestId) Then
                    CurrentTransfer.ClientRequestId = Guid.NewGuid().ToString("N")
                End If
                CurrentTransfer.UserID = If(Session.CurrentUser IsNot Nothing, Session.CurrentUser.UserID, 1)
                If String.IsNullOrWhiteSpace(CurrentTransfer.DeviceName) Then
                    CurrentTransfer.DeviceName = SafeMachineName()
                End If

                Dim savedId = _transferService.SaveTransfer(CurrentTransfer, _allInvoiceDetails, postImmediately)
                LoadTransferById(savedId)
                Errors.SnapMessageService.ShowSuccess(If(postImmediately, Errors.SystemMessages.WarehouseTransfers.PostSuccess, Errors.SystemMessages.WarehouseTransfers.SaveSuccess))
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حفظ سند التحويل المخزني", NameOf(WarehouseTransferViewModel))
            Finally
                _isSaving = False
                OnPropertyChanged(NameOf(IsSaving))
                RaiseAllTransferStateProperties()
            End Try
        End Sub

        Private Sub ExecuteUnpost(obj As Object)
            If _isSaving OrElse CurrentTransfer Is Nothing OrElse CurrentTransfer.TransferID <= 0 Then Return
            If CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanEdit Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.NoPermissionEdit, Errors.SystemMessages.Common.InsufficientPermissionsTitle)
                Return
            End If
            If Not Errors.SnapMessageService.Confirm(
                _transferService.CheckUnpostImpact(CurrentTransfer.TransferID).BuildWarningMessage("سند التحويل", Errors.SystemMessages.WarehouseTransfers.ConfirmUnpost),
                "إلغاء ترحيل سند التحويل",
                Errors.SnapConfirmIntent.WarningAction,
                "نعم، إلغاء الترحيل",
                "تراجع") Then Return

            _isSaving = True
            OnPropertyChanged(NameOf(IsSaving))
            RaiseAllTransferStateProperties()
            Try
                Dim uid = If(Session.CurrentUser IsNot Nothing, Session.CurrentUser.UserID, 1)
                _transferService.UnpostTransfer(CurrentTransfer.TransferID, uid)
                LoadTransferById(CurrentTransfer.TransferID)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.WarehouseTransfers.UnpostSuccess)
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر إلغاء ترحيل سند التحويل", NameOf(WarehouseTransferViewModel))
            Finally
                _isSaving = False
                OnPropertyChanged(NameOf(IsSaving))
                RaiseAllTransferStateProperties()
            End Try
        End Sub

        Private Sub ExecuteDelete(obj As Object)
            If _isSaving OrElse CurrentTransfer Is Nothing OrElse CurrentTransfer.TransferID <= 0 Then Return
            If CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanDelete Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.NoPermissionDelete, Errors.SystemMessages.Common.InsufficientPermissionsTitle)
                Return
            End If
            If Not Errors.SnapMessageService.Confirm(Errors.SystemMessages.WarehouseTransfers.ConfirmDelete, "حذف سند التحويل", Errors.SnapConfirmIntent.DangerDelete) Then Return

            Try
                Dim uid = If(Session.CurrentUser IsNot Nothing, Session.CurrentUser.UserID, 1)
                _transferService.DeleteTransfer(CurrentTransfer.TransferID, uid)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.WarehouseTransfers.DeleteSuccess)
                ExecuteNew(Nothing)
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حذف سند التحويل المخزني", NameOf(WarehouseTransferViewModel))
            End Try
        End Sub

        Private Sub ExecuteDownloadTemplate(obj As Object)
            Try
                ExcelImporter.DownloadTemplate("warehouse_transfer_template.xlsx", "تحويل مخزني")
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تنزيل قالب Excel للتحويل المخزني.", NameOf(WarehouseTransferViewModel))
            End Try
        End Sub

        Private Sub ExecuteImportExcel(obj As Object)
            If Not IsEditAllowed Then Return
            Try
                Dim importedRows = ExcelImporter.ReadExcelRows()
                If importedRows Is Nothing OrElse importedRows.Count = 0 Then Return

                Dim fromWh = If(CurrentTransfer IsNot Nothing AndAlso CurrentTransfer.FromWarehouseID.HasValue, CurrentTransfer.FromWarehouseID.Value, 0)
                Dim currentList = If(Products, New ObservableCollection(Of Product)())
                Dim allDbProducts As List(Of Product) = Nothing

                Dim unknownNames As New List(Of String)()
                Dim importedCount As Integer = 0
                Dim newDetails As New List(Of InvoiceDetail)()

                For Each row In importedRows
                    Dim cleanBarcode = If(row.Barcode, String.Empty).Trim()
                    Dim cleanName = If(row.ProductName, String.Empty).Trim()
                    If String.IsNullOrWhiteSpace(cleanBarcode) AndAlso String.IsNullOrWhiteSpace(cleanName) Then Continue For

                    Dim matched As Product = Nothing
                    If Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                        matched = currentList.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.Trim().Equals(cleanBarcode, StringComparison.OrdinalIgnoreCase))
                    End If
                    If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                        matched = currentList.FirstOrDefault(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)) OrElse
                                                                         (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
                    End If

                    If matched Is Nothing AndAlso Not _filterProductsByWarehouseStock Then
                        If Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                            matched = _productService.GetProductByBarcode(cleanBarcode)
                        End If
                        If matched Is Nothing Then
                            If allDbProducts Is Nothing Then allDbProducts = _productService.GetAllProducts()
                            If Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                                matched = allDbProducts.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.Trim().Equals(cleanBarcode, StringComparison.OrdinalIgnoreCase))
                            End If
                            If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                                matched = allDbProducts.FirstOrDefault(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)) OrElse
                                                                                   (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
                            End If
                        End If
                    End If

                    If matched Is Nothing OrElse matched.ProductID <= 0 Then
                        unknownNames.Add(If(Not String.IsNullOrWhiteSpace(cleanName), cleanName, cleanBarcode))
                        Continue For
                    End If

                    If Not currentList.Any(Function(p) p.ProductID = matched.ProductID) Then
                        currentList.Add(matched)
                    End If

                    Dim qty = If(row.Quantity > 0D, row.Quantity, 1D)
                    Dim detail As New InvoiceDetail() With {
                        .ProductID = matched.ProductID,
                        .Barcode = If(Not String.IsNullOrWhiteSpace(matched.Barcode), matched.Barcode, cleanBarcode),
                        .ProductName = matched.ProductName,
                        .ProductNameEn = matched.ProductNameEn,
                        .UnitName = matched.UnitName,
                        .Quantity = qty
                    }

                    If fromWh > 0 Then
                        Dim costRes = _transferService.GetProductCostForTransfer(matched.ProductID, fromWh)
                        If costRes IsNot Nothing Then
                            detail.UnitPrice = If(row.UnitPrice > 0D, row.UnitPrice, costRes.ResolvedCost)
                            detail.CostPrice = costRes.StockQuantity
                        Else
                            detail.UnitPrice = If(row.UnitPrice > 0D, row.UnitPrice, matched.PurchasePrice)
                        End If
                    Else
                        detail.UnitPrice = If(row.UnitPrice > 0D, row.UnitPrice, matched.PurchasePrice)
                    End If

                    detail.CalculateTotal()
                    newDetails.Add(detail)
                    importedCount += 1
                Next

                If newDetails.Count > 0 Then
                    Dim emptyPlaceholders = _allInvoiceDetails.Where(Function(d) d.ProductID = 0).ToList()
                    For Each ep In emptyPlaceholders
                        RemoveHandler ep.PropertyChanged, AddressOf OnDetailPropertyChanged
                        _allInvoiceDetails.Remove(ep)
                    Next

                    For Each d In newDetails
                        AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                        _allInvoiceDetails.Add(d)
                    Next
                End If

                _detailsPage = Math.Max(0, DetailsTotalPages - 1)
                UpdateDetailsPagination()
                RecalculateTotals()

                If unknownNames.Count > 0 Then
                    Dim preview = String.Join("، ", unknownNames.Take(5))
                    Dim extra = If(unknownNames.Count > 5, $" (+{unknownNames.Count - 5})", String.Empty)
                    Errors.SnapMessageService.ShowWarning($"تم استيراد {importedCount} صنف، وتجاهل {unknownNames.Count} صنف غير متاح أو غير موجود بالمخزن المصدر: {preview}{extra}", "استيراد Excel")
                ElseIf importedCount > 0 Then
                    Errors.SnapMessageService.ShowSuccess($"تم استيراد {importedCount} صنف من ملف Excel بنجاح.")
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر استيراد أصناف التحويل من ملف Excel.", NameOf(WarehouseTransferViewModel))
            End Try
        End Sub

        Private Sub ExecutePrint(obj As Object)
            If CurrentTransfer Is Nothing Then Return
            RecalculateTotals()
            WarehouseTransferPrinter.PrintTransfer(CurrentTransfer, _allInvoiceDetails)
        End Sub

        Private Function CanExecuteCopyTransfer(obj As Object) As Boolean
            Return CanShowCopyButton
        End Function

        Private Sub ExecuteCopyTransfer(obj As Object)
            CopyCurrentTransferAsNew()
        End Sub

        ''' <summary>تحويل سند التحويل المفتوح في الذاكرة إلى سند تحويل جديد دون المساس بالسند الأصلي.</summary>
        Public Sub CopyCurrentTransferAsNew()
            If Not CanShowCopyButton Then
                Errors.SnapMessageService.ShowWarning("ميزة نسخ سندات التحويلات المخزنية غير مفعّلة في الإعدادات أو ليست ضمن صلاحياتك.")
                Return
            End If

            Dim sourceTransferId = CurrentTransfer.TransferID
            CurrentTransfer.TransferID = 0
            CurrentTransfer.IsPosted = False
            CurrentTransfer.IsCancelled = False
            CurrentTransfer.ArchiveID = 0
            CurrentTransfer.CancelledAt = Nothing
            CurrentTransfer.CancelledByUserName = String.Empty
            CurrentTransfer.PostedBy = Nothing
            CurrentTransfer.PostedAt = Nothing
            CurrentTransfer.TransferDate = DateTime.Now
            CurrentTransfer.CreatedAt = DateTime.Now
            CurrentTransfer.ShiftID = Nothing
            CurrentTransfer.DeviceName = SafeMachineName()
            CurrentTransfer.ClientRequestId = Guid.NewGuid().ToString("N")
            If Session.CurrentUser IsNot Nothing Then
                CurrentTransfer.UserID = Session.CurrentUser.UserID
                CurrentTransfer.UserName = Session.CurrentUser.Username
            End If
            CurrentTransfer.Notes = BuildCopiedDocumentNotes($"منسوخ من سند تحويل رقم #{sourceTransferId}", CurrentTransfer.Notes)

            For Each d In _allInvoiceDetails
                d.DetID = 0
                d.InvID = 0
            Next

            TransferDateText = CurrentTransfer.TransferDate.ToString("dd/MM/yyyy")
            UpdateDetailsPagination()
            RecalculateTotals()
            RaiseAllTransferStateProperties()
            RaiseEvent TransferLoaded()
            Errors.SnapMessageService.ShowSuccess($"تم تجهيز نسخة جديدة من سند التحويل رقم #{sourceTransferId} — راجع البيانات ثم اضغط حفظ.")
        End Sub

        Public Sub LoadTransferById(transferID As Integer)
            Dim loaded = _transferService.GetTransferByID(transferID)
            If loaded Is Nothing Then Return
            ApplyLoadedTransfer(loaded)
        End Sub

        Public Sub LoadCancelledTransfer(archiveID As Integer?, originalTransferID As Integer)
            Dim loaded = _cancelledTransferService.GetCancelledTransferById(archiveID, originalTransferID)
            If loaded Is Nothing Then Return
            ApplyLoadedTransfer(loaded)
        End Sub

        Private Sub ApplyLoadedTransfer(loaded As TransferHeader)
            For Each d In _allInvoiceDetails
                RemoveHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
            Next
            ResetDetailsState()

            Dim rows = If(loaded.Details, New ObservableCollection(Of InvoiceDetail)()).ToList()
            loaded.Details = New ObservableCollection(Of InvoiceDetail)()
            CurrentTransfer = loaded

            For Each r In rows
                AddHandler r.PropertyChanged, AddressOf OnDetailPropertyChanged
                _allInvoiceDetails.Add(r)
            Next
            UpdateDetailsPagination()
            RecalculateTotals()
            RaiseEvent TransferLoaded()
        End Sub
    End Class
End Namespace
