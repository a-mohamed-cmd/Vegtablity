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
        Private ReadOnly _warehouseService As New WarehouseService()
        Private ReadOnly _productService As New ProductService()
        Private ReadOnly _permissionService As New PermissionService()

        Private ReadOnly _bridgeHeader As New InvoiceHeader()

        Protected Overrides ReadOnly Property ActiveInvoiceHeader As InvoiceHeader
            Get
                Return _bridgeHeader
            End Get
        End Property

        Public Property AllWarehouses As New List(Of Warehouse)()
        Public Property FilteredFromWarehouses As New ObservableCollection(Of Warehouse)()
        Public Property FilteredToWarehouses As New ObservableCollection(Of Warehouse)()
        Public Property Products As New ObservableCollection(Of Product)()

        Public Property HistoryTransfers As New ObservableCollection(Of TransferHeader)()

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
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanDelete)
            End Get
        End Property

        Public ReadOnly Property TotalItemsCount As Integer
            Get
                Return _allInvoiceDetails.Where(Function(d) d IsNot Nothing AndAlso d.ProductID > 0).Count()
            End Get
        End Property

        ' History Pagination & Filters
        Public ReadOnly Property IsTransferPosted As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso CurrentTransfer.IsPosted
            End Get
        End Property

        Public ReadOnly Property IsEditAllowed As Boolean
            Get
                Return CurrentTransfer IsNot Nothing AndAlso Not CurrentTransfer.IsPosted
            End Get
        End Property

        Private _historyPage As Integer = 1
        Public Property HistoryPage As Integer
            Get
                Return _historyPage
            End Get
            Set(value As Integer)
                SetProperty(_historyPage, Math.Max(1, value))
            End Set
        End Property

        Private _historyTotalCount As Integer = 0
        Public Property HistoryTotalCount As Integer
            Get
                Return _historyTotalCount
            End Get
            Set(value As Integer)
                If SetProperty(_historyTotalCount, value) Then
                    OnPropertyChanged(NameOf(HistoryPageLabel))
                    OnPropertyChanged(NameOf(CanGoNextHistory))
                    OnPropertyChanged(NameOf(CanGoPrevHistory))
                End If
            End Set
        End Property

        Public ReadOnly Property HistoryTotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(HistoryTotalCount / 15.0)))
            End Get
        End Property

        Public ReadOnly Property HistoryPageLabel As String
            Get
                Return $"صفحة {HistoryPage} من {HistoryTotalPages} ({HistoryTotalCount} سند)"
            End Get
        End Property

        Public ReadOnly Property CanGoNextHistory As Boolean
            Get
                Return HistoryPage < HistoryTotalPages
            End Get
        End Property

        Public ReadOnly Property CanGoPrevHistory As Boolean
            Get
                Return HistoryPage > 1
            End Get
        End Property

        Private _historySearchText As String = String.Empty
        Public Property HistorySearchText As String
            Get
                Return _historySearchText
            End Get
            Set(value As String)
                SetProperty(_historySearchText, value)
            End Set
        End Property

        Private _historyStatusIndex As Integer = 0 ' 0=All, 1=Posted, 2=Draft
        Public Property HistoryStatusIndex As Integer
            Get
                Return _historyStatusIndex
            End Get
            Set(value As Integer)
                If SetProperty(_historyStatusIndex, value) Then
                    HistoryPage = 1
                    ExecuteLoadHistory(Nothing)
                End If
            End Set
        End Property

        Public Property NewCommand As ICommand
        Public Property AddItemCommand As ICommand
        Public Property RemoveItemCommand As ICommand
        Public Property SaveCommand As ICommand
        Public Property PostCommand As ICommand
        Public Property SaveAndPostCommand As ICommand
        Public Property UnpostCommand As ICommand
        Public Property DeleteTransferCommand As ICommand
        Public Property PrintCommand As ICommand
        Public Property LoadHistoryCommand As ICommand
        Public Property SearchHistoryCommand As ICommand
        Public Property NextHistoryPageCommand As ICommand
        Public Property PrevHistoryPageCommand As ICommand
        Public Property LoadTransferCommand As ICommand

        Public Event TransferLoaded As Action

        Public Sub New()
            InitializeInvoiceDetailsBase()
            NewCommand = New RelayCommand(AddressOf ExecuteNew, Function(o) CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd)
            AddItemCommand = New RelayCommand(AddressOf ExecuteAddItem, Function(o) IsEditAllowed)
            RemoveItemCommand = New RelayCommand(AddressOf ExecuteRemoveItem, Function(o) IsEditAllowed)
            SaveCommand = New RelayCommand(AddressOf ExecuteSaveDraft, Function(o) IsEditAllowed AndAlso Not IsSaving)
            PostCommand = New RelayCommand(AddressOf ExecutePost, Function(o) IsEditAllowed AndAlso Not IsSaving)
            SaveAndPostCommand = New RelayCommand(AddressOf ExecutePost, Function(o) IsEditAllowed AndAlso Not IsSaving)
            UnpostCommand = New RelayCommand(AddressOf ExecuteUnpost, Function(o) IsTransferPosted AndAlso Not IsSaving)
            DeleteTransferCommand = New RelayCommand(AddressOf ExecuteDelete, Function(o) CanShowDeleteButton AndAlso Not IsSaving)
            PrintCommand = New RelayCommand(AddressOf ExecutePrint, Function(o) CurrentTransfer IsNot Nothing AndAlso (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint))
            LoadHistoryCommand = New RelayCommand(AddressOf ExecuteLoadHistory)
            SearchHistoryCommand = New RelayCommand(Sub(o)
                                                        HistoryPage = 1
                                                        ExecuteLoadHistory(Nothing)
                                                    End Sub)
            NextHistoryPageCommand = New RelayCommand(Sub(o)
                                                          HistoryPage += 1
                                                          ExecuteLoadHistory(Nothing)
                                                      End Sub, Function(o) CanGoNextHistory)
            PrevHistoryPageCommand = New RelayCommand(Sub(o)
                                                          HistoryPage -= 1
                                                          ExecuteLoadHistory(Nothing)
                                                      End Sub, Function(o) CanGoPrevHistory)
            LoadTransferCommand = New RelayCommand(AddressOf ExecuteLoadTransferFromHistory)

            LoadPermissions("WarehouseTransfers")
            If CurrentPermissions Is Nothing Then
                CurrentPermissions = New RolePermission With {.CanView = True, .CanAdd = True, .CanEdit = True, .CanDelete = True, .CanPrint = True}
            End If
            LoadReferenceData()
            ExecuteNew(Nothing)
        End Sub

        Private Sub RaiseAllTransferStateProperties()
            OnPropertyChanged(NameOf(IsTransferPosted))
            OnPropertyChanged(NameOf(IsEditAllowed))
            OnPropertyChanged(NameOf(CanShowDeleteButton))
            OnPropertyChanged(NameOf(TotalItemsCount))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub OnTransferHeaderPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(TransferHeader.IsPosted) OrElse e.PropertyName = NameOf(TransferHeader.TransferID) Then
                RaiseAllTransferStateProperties()
            ElseIf e.PropertyName = NameOf(TransferHeader.FromWarehouseID) Then
                RefreshCostsForSelectedFromWarehouse()
            End If
        End Sub

        Private Sub LoadReferenceData()
            Try
                AllWarehouses = _warehouseService.GetAllWarehouses()
                ApplyFromWarehouseFilter(String.Empty)
                ApplyToWarehouseFilter(String.Empty)

                Products.Clear()
                For Each p In _productService.GetAllProducts()
                    If p IsNot Nothing AndAlso p.IsActive Then
                        Products.Add(p)
                    End If
                Next
            Catch ex As Exception
                SnackbarService.ShowError(ex, "تعذر تحميل بيانات المستودعات والأصناف")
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
            OnPropertyChanged(NameOf(TotalItemsCount))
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
            CommandManager.InvalidateRequerySuggested()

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
                CommandManager.InvalidateRequerySuggested()
            End Try
        End Sub

        Private Sub ExecuteUnpost(obj As Object)
            If _isSaving OrElse CurrentTransfer Is Nothing OrElse CurrentTransfer.TransferID <= 0 Then Return
            If CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanEdit Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.WarehouseTransfers.NoPermissionEdit, Errors.SystemMessages.Common.InsufficientPermissionsTitle)
                Return
            End If
            If Not Errors.SnapMessageService.Confirm(Errors.SystemMessages.WarehouseTransfers.ConfirmUnpost, "إلغاء ترحيل سند التحويل") Then Return

            _isSaving = True
            OnPropertyChanged(NameOf(IsSaving))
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
                CommandManager.InvalidateRequerySuggested()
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
                _transferService.DeleteTransfer(CurrentTransfer.TransferID)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.WarehouseTransfers.DeleteSuccess)
                ExecuteNew(Nothing)
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حذف سند التحويل المخزني", NameOf(WarehouseTransferViewModel))
            End Try
        End Sub

        Private Sub ExecutePrint(obj As Object)
            If CurrentTransfer Is Nothing Then Return
            RecalculateTotals()
            WarehouseTransferPrinter.PrintTransfer(CurrentTransfer, _allInvoiceDetails)
        End Sub

        Public Sub LoadTransferById(transferID As Integer)
            Dim loaded = _transferService.GetTransferByID(transferID)
            If loaded Is Nothing Then Return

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

        Private Sub ExecuteLoadTransferFromHistory(obj As Object)
            Dim item = TryCast(obj, TransferHeader)
            If item IsNot Nothing AndAlso item.TransferID > 0 Then
                LoadTransferById(item.TransferID)
            End If
        End Sub

        Private Sub ExecuteLoadHistory(obj As Object)
            Try
                Dim statusParam As Integer? = Nothing
                If HistoryStatusIndex = 1 Then statusParam = 1
                If HistoryStatusIndex = 2 Then statusParam = 0

                Dim paged = _transferService.GetTransfersPaged(
                    HistoryPage,
                    15,
                    Nothing,
                    Nothing,
                    Nothing,
                    statusParam,
                    If(String.IsNullOrWhiteSpace(HistorySearchText), Nothing, HistorySearchText.Trim()))

                HistoryTransfers.Clear()
                For Each t In paged.Items
                    HistoryTransfers.Add(t)
                Next
                HistoryTotalCount = paged.TotalCount
            Catch ex As Exception
                SnackbarService.ShowError(ex, "تعذر جلب سجل التحويلات المخزنية")
            End Try
        End Sub
    End Class
End Namespace
