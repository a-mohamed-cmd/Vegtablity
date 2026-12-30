Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.Globalization
Imports System.Linq
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace ViewModels
    ''' <summary>
    ''' ViewModel للوحة وسجل التحويلات المخزنية بنمط لوحة الفواتير:
    ''' يدعم تصفية الكل / صادر / وارد وحالة المسودة والترحيل، مع بحث فوري ذكي في الذاكرة عبر كامل أعمدة الجدول دون إعادة الاتصال بقاعدة البيانات.
    ''' </summary>
    Public Class WarehouseTransferDashboardViewModel
        Inherits BaseViewModel

        Private ReadOnly _transferService As WarehouseTransferService
        Private ReadOnly _cancelledTransferService As CancelledTransferService
        Private ReadOnly _warehouseService As WarehouseService

        Private Const PAGE_SIZE As Integer = 20

        ' الكاش المحلي الكامل لتمكين البحث والتصفية الفورية بدون إعادة استعلام SQL
        Private ReadOnly _allCachedTransfers As New List(Of TransferHeader)()
        Private ReadOnly _allCancelledTransfers As New List(Of TransferHeader)()
        Private ReadOnly _filteredTransfers As New List(Of TransferHeader)()
        Private _allWarehousesWithAllOption As New List(Of Warehouse)()
        Private _cancelledCacheLoaded As Boolean = False

        ' ── Events for View ──
        Public Event RequestOpenTransfer As Action(Of Integer)
        Public Event RequestOpenCancelledTransfer As Action(Of Integer?, Integer)
        Public Event RequestCopyTransfer As Action(Of Integer)
        Public Event RequestNewTransfer As Action
        Public Event RequestWarehouseSelectionSync As Action(Of String)

        Public Property Transfers As New ObservableCollection(Of TransferHeader)()
        Public Property FilteredWarehouses As New ObservableCollection(Of Warehouse)()

        Private _selectedTransfer As TransferHeader
        Public Property SelectedTransfer As TransferHeader
            Get
                Return _selectedTransfer
            End Get
            Set(value As TransferHeader)
                SetProperty(_selectedTransfer, value)
            End Set
        End Property

        Private _selectedWarehouseID As Integer = 0
        Public Property SelectedWarehouseID As Integer
            Get
                Return _selectedWarehouseID
            End Get
            Set(value As Integer)
                If SetProperty(_selectedWarehouseID, value) Then
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        ' "All" | "Outgoing" | "Incoming"
        Private _filterDirection As String = "All"
        Public Property FilterDirection As String
            Get
                Return _filterDirection
            End Get
            Set(value As String)
                Dim normalized = If(String.IsNullOrWhiteSpace(value), "All", value)
                If (normalized = "Outgoing" OrElse normalized = "Incoming") AndAlso SelectedWarehouseID <= 0 Then
                    Dim firstReal = _allWarehousesWithAllOption.FirstOrDefault(Function(w) w.WarehouseID > 0)
                    If firstReal IsNot Nothing Then
                        _selectedWarehouseID = firstReal.WarehouseID
                        OnPropertyChanged(NameOf(SelectedWarehouseID))
                        RaiseEvent RequestWarehouseSelectionSync(firstReal.WarehouseName)
                    End If
                End If
                SetProperty(_filterDirection, normalized)
                _currentPage = 0
                ApplyInMemoryFilters()
            End Set
        End Property

        ' "All" | "Posted" | "Draft" | "Cancelled"
        Private _filterStatus As String = "All"
        Public Property FilterStatus As String
            Get
                Return _filterStatus
            End Get
            Set(value As String)
                Dim normalized = If(String.IsNullOrWhiteSpace(value), "All", value)
                SetProperty(_filterStatus, normalized)
                _currentPage = 0
                If normalized = "Cancelled" AndAlso Not _cancelledCacheLoaded Then
                    LoadCancelledTransfers()
                Else
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        Private _searchText As String = String.Empty
        Public Property SearchText As String
            Get
                Return _searchText
            End Get
            Set(value As String)
                If SetProperty(_searchText, If(value, String.Empty)) Then
                    _currentPage = 0
                    OnPropertyChanged(NameOf(HasSearchText))
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        Public ReadOnly Property HasSearchText As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(SearchText)
            End Get
        End Property

        ' ── Stats Cards (محسوبة في الذاكرة) ──
        Private _totalTransfersCount As Integer
        Public Property TotalTransfersCount As Integer
            Get
                Return _totalTransfersCount
            End Get
            Set(value As Integer)
                SetProperty(_totalTransfersCount, value)
            End Set
        End Property

        Private _postedTransfersCount As Integer
        Public Property PostedTransfersCount As Integer
            Get
                Return _postedTransfersCount
            End Get
            Set(value As Integer)
                SetProperty(_postedTransfersCount, value)
            End Set
        End Property

        Private _draftTransfersCount As Integer
        Public Property DraftTransfersCount As Integer
            Get
                Return _draftTransfersCount
            End Get
            Set(value As Integer)
                SetProperty(_draftTransfersCount, value)
            End Set
        End Property

        Private _totalTransfersCostFormatted As String = "0.000"
        Public Property TotalTransfersCostFormatted As String
            Get
                Return _totalTransfersCostFormatted
            End Get
            Set(value As String)
                SetProperty(_totalTransfersCostFormatted, value)
            End Set
        End Property

        Private _postedTransfersCostFormatted As String = "0.000"
        Public Property PostedTransfersCostFormatted As String
            Get
                Return _postedTransfersCostFormatted
            End Get
            Set(value As String)
                SetProperty(_postedTransfersCostFormatted, value)
            End Set
        End Property

        Private _draftTransfersQtyFormatted As String = "0.000"
        Public Property DraftTransfersQtyFormatted As String
            Get
                Return _draftTransfersQtyFormatted
            End Get
            Set(value As String)
                SetProperty(_draftTransfersQtyFormatted, value)
            End Set
        End Property

        ' ── Pagination (في الذاكرة) ──
        Private _currentPage As Integer = 0
        Public Property CurrentPage As Integer
            Get
                Return _currentPage
            End Get
            Set(value As Integer)
                If SetProperty(_currentPage, value) Then
                    UpdatePaginationState()
                    BuildCurrentPageRows()
                End If
            End Set
        End Property

        Private _totalCount As Integer = 0
        Public Property TotalCount As Integer
            Get
                Return _totalCount
            End Get
            Set(value As Integer)
                If SetProperty(_totalCount, value) Then
                    UpdatePaginationState()
                End If
            End Set
        End Property

        Public ReadOnly Property TotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(TotalCount / CDbl(PAGE_SIZE))))
            End Get
        End Property

        Public ReadOnly Property PageLabel As String
            Get
                Return $"صفحة {CurrentPage + 1} من {TotalPages}  ({TotalCount} تحويل)"
            End Get
        End Property

        Public ReadOnly Property CanGoNext As Boolean
            Get
                Return CurrentPage < TotalPages - 1
            End Get
        End Property

        Public ReadOnly Property CanGoPrev As Boolean
            Get
                Return CurrentPage > 0
            End Get
        End Property

        Private _isLoading As Boolean
        Public Property IsLoading As Boolean
            Get
                Return _isLoading
            End Get
            Set(value As Boolean)
                If SetProperty(_isLoading, value) Then
                    OnPropertyChanged(NameOf(CanShowRefreshButton))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Public ReadOnly Property CanShowRefreshButton As Boolean
            Get
                Return Not IsLoading
            End Get
        End Property

        Private _canAddPerm As Boolean
        Private _canEditPerm As Boolean
        Private _canDeletePerm As Boolean
        Private _canPrintPerm As Boolean
        Private _canCopyPerm As Boolean

        Public ReadOnly Property CanAddTransfer As Boolean
            Get
                Return _canAddPerm
            End Get
        End Property

        ' ── Commands ──
        Public Property RefreshCommand As ICommand
        Public Property NextPageCommand As ICommand
        Public Property PrevPageCommand As ICommand
        Public Property ClearSearchCommand As ICommand
        Public Property NewTransferCommand As ICommand
        Public Property OpenTransferCommand As ICommand
        Public Property CopyTransferCommand As ICommand
        Public Property PostTransferCommand As ICommand
        Public Property UnpostTransferCommand As ICommand
        Public Property PrintTransferCommand As ICommand
        Public Property DeleteTransferCommand As ICommand

        Public Sub New()
            If System.ComponentModel.DesignerProperties.GetIsInDesignMode(New System.Windows.DependencyObject()) Then Return

            _transferService = New WarehouseTransferService()
            _cancelledTransferService = New CancelledTransferService()
            _warehouseService = New WarehouseService()

            RefreshCommand = New RelayCommand(Sub(p) LoadTransfers(), Function(p) Not IsLoading)
            NextPageCommand = New RelayCommand(Sub(p)
                                                   If CanGoNext Then CurrentPage += 1
                                               End Sub, Function(p) CanGoNext)
            PrevPageCommand = New RelayCommand(Sub(p)
                                                   If CanGoPrev Then CurrentPage -= 1
                                               End Sub, Function(p) CanGoPrev)
            ClearSearchCommand = New RelayCommand(Sub(p) SearchText = String.Empty, Function(p) HasSearchText)
            NewTransferCommand = New RelayCommand(Sub(p)
                                                      If Not CanAddTransfer Then
                                                          Errors.SnapMessageService.ShowWarning("ليس لديك صلاحية إنشاء تحويل مخزني جديد.", "تنبيه الصلاحيات", "WarehouseTransferDashboard")
                                                          Return
                                                      End If
                                                      RaiseEvent RequestNewTransfer()
                                                  End Sub, Function(p) CanAddTransfer)
            OpenTransferCommand = New RelayCommand(AddressOf ExecuteOpenTransfer, AddressOf CanExecuteOpenTransfer)
            CopyTransferCommand = New RelayCommand(AddressOf ExecuteCopyTransfer, AddressOf CanExecuteCopyTransfer)
            PostTransferCommand = New RelayCommand(AddressOf ExecutePostTransfer, AddressOf CanExecutePostTransfer)
            UnpostTransferCommand = New RelayCommand(AddressOf ExecuteUnpostTransfer, AddressOf CanExecuteUnpostTransfer)
            PrintTransferCommand = New RelayCommand(AddressOf ExecutePrintTransfer, AddressOf CanExecutePrintTransfer)
            DeleteTransferCommand = New RelayCommand(AddressOf ExecuteDeleteTransfer, AddressOf CanExecuteDeleteTransfer)

            RefreshPermissions()
            LoadWarehouses()
            LoadTransfers()
        End Sub

        Public Sub RefreshPermissions()
            Try
                Dim compInfo = New SettingsService().GetCompanyInfo()
                Dim isCopyEnabled = (compInfo IsNot Nothing AndAlso compInfo.EnableTransferCopy)
                If Services.Session.CurrentUser IsNot Nothing Then
                    Dim permSvc As New PermissionService()
                    Dim perm = permSvc.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "WarehouseTransfers")
                    Dim copyPerm = permSvc.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "WarehouseTransfersCopy")
                    _canAddPerm = (perm IsNot Nothing AndAlso perm.CanAdd)
                    _canEditPerm = (perm IsNot Nothing AndAlso perm.CanEdit)
                    _canDeletePerm = (perm IsNot Nothing AndAlso perm.CanDelete)
                    _canPrintPerm = (perm IsNot Nothing AndAlso perm.CanPrint)
                    _canCopyPerm = PermissionService.CanCopyDocument(isCopyEnabled, copyPerm, perm)
                Else
                    _canAddPerm = True
                    _canEditPerm = True
                    _canDeletePerm = True
                    _canPrintPerm = True
                    _canCopyPerm = isCopyEnabled
                End If
                OnPropertyChanged(NameOf(CanAddTransfer))
                CommandManager.InvalidateRequerySuggested()
            Catch
            End Try
        End Sub

        Private Sub LoadWarehouses()
            Try
                Dim list = _warehouseService.GetAllWarehouses()
                _allWarehousesWithAllOption = New List(Of Warehouse)() From {
                    New Warehouse With {.WarehouseID = 0, .WarehouseName = "كل المستودعات"}
                }
                If list IsNot Nothing Then
                    _allWarehousesWithAllOption.AddRange(list)
                End If
                ApplyWarehouseFilter(String.Empty)
            Catch
            End Try
        End Sub

        Public Sub ApplyWarehouseFilter(searchText As String)
            FilteredWarehouses.Clear()
            For Each w In WarehouseService.FilterWarehouses(_allWarehousesWithAllOption, searchText)
                FilteredWarehouses.Add(w)
            Next
        End Sub

        Public Sub LoadTransfers()
            Try
                IsLoading = True
                RefreshPermissions()
                Dim paged = _transferService.GetTransfersPaged(1, 5000)

                _allCachedTransfers.Clear()
                If paged IsNot Nothing AndAlso paged.Items IsNot Nothing Then
                    For Each item In paged.Items
                        item.CanUserEditPermission = _canEditPerm
                        item.CanUserDeletePermission = _canDeletePerm
                        item.CanUserPrintPermission = _canPrintPerm
                        item.CanUserCopyPermission = (Not item.IsCancelled) AndAlso _canCopyPerm
                        _allCachedTransfers.Add(item)
                    Next
                End If

                UpdateKpiCards()
                _cancelledCacheLoaded = False
                If FilterStatus = "Cancelled" Then
                    LoadCancelledTransfers()
                Else
                    ApplyInMemoryFilters()
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تحميل سجل التحويلات المخزنية.", "WarehouseTransferDashboard")
            Finally
                IsLoading = False
            End Try
        End Sub

        Public Sub LoadCancelledTransfers()
            Try
                IsLoading = True
                Dim paged = _cancelledTransferService.GetCancelledTransfersPaged(1, 5000)
                _allCancelledTransfers.Clear()
                If paged IsNot Nothing AndAlso paged.Items IsNot Nothing Then
                    For Each item In paged.Items
                        item.CanUserEditPermission = False
                        item.CanUserDeletePermission = False
                        item.CanUserPrintPermission = _canPrintPerm
                        item.CanUserCopyPermission = False
                        _allCancelledTransfers.Add(item)
                    Next
                End If
                _cancelledCacheLoaded = True
                ApplyInMemoryFilters()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تحميل سجل التحويلات المحذوفة / الملغاة.", "WarehouseTransferDashboard")
            Finally
                IsLoading = False
            End Try
        End Sub

        Private Sub UpdateKpiCards()
            TotalTransfersCount = _allCachedTransfers.Count
            Dim posted = _allCachedTransfers.Where(Function(t) t.IsPosted).ToList()
            Dim drafts = _allCachedTransfers.Where(Function(t) Not t.IsPosted).ToList()

            PostedTransfersCount = posted.Count
            DraftTransfersCount = drafts.Count
            TotalTransfersCostFormatted = _allCachedTransfers.Sum(Function(t) t.TotalCost).ToString("N3")
            PostedTransfersCostFormatted = posted.Sum(Function(t) t.TotalCost).ToString("N3")
            DraftTransfersQtyFormatted = drafts.Sum(Function(t) t.TotalQty).ToString("N3")
        End Sub

        Private Sub ApplyInMemoryFilters()
            _filteredTransfers.Clear()

            Dim rawSearch = If(SearchText, String.Empty).Trim()
            Dim terms As String() = If(String.IsNullOrEmpty(rawSearch),
                                       Array.Empty(Of String)(),
                                       rawSearch.Split({" "c}, StringSplitOptions.RemoveEmptyEntries))

            Dim sourceList = If(FilterStatus = "Cancelled", _allCancelledTransfers, _allCachedTransfers)
            For Each item In sourceList
                ' 1. تعيين اتجاه التحويل نسبةً للمستودع المختار
                If SelectedWarehouseID > 0 Then
                    If item.FromWarehouseID.HasValue AndAlso item.FromWarehouseID.Value = SelectedWarehouseID Then
                        item.DirectionType = "Outgoing"
                    ElseIf item.ToWarehouseID.HasValue AndAlso item.ToWarehouseID.Value = SelectedWarehouseID Then
                        item.DirectionType = "Incoming"
                    Else
                        item.DirectionType = "Transfer"
                    End If
                Else
                    item.DirectionType = "Transfer"
                End If

                ' 2. تصفية الاتجاه والمستودع (الكل / صادر / وارد)
                If SelectedWarehouseID > 0 Then
                    Select Case FilterDirection
                        Case "Outgoing"
                            If Not (item.FromWarehouseID.HasValue AndAlso item.FromWarehouseID.Value = SelectedWarehouseID) Then Continue For
                        Case "Incoming"
                            If Not (item.ToWarehouseID.HasValue AndAlso item.ToWarehouseID.Value = SelectedWarehouseID) Then Continue For
                        Case Else
                            Dim matchesWh = (item.FromWarehouseID.HasValue AndAlso item.FromWarehouseID.Value = SelectedWarehouseID) OrElse
                                            (item.ToWarehouseID.HasValue AndAlso item.ToWarehouseID.Value = SelectedWarehouseID)
                            If Not matchesWh Then Continue For
                    End Select
                End If

                ' 3. تصفية الحالة (الكل / مرحّل / مسودة / ملغى)
                If FilterStatus = "Posted" AndAlso Not item.IsPosted Then Continue For
                If FilterStatus = "Draft" AndAlso item.IsPosted Then Continue For

                ' 4. البحث الذكي الفوري في كامل أعمدة الجدول دون استعلام SQL
                If terms.Length > 0 Then
                    Dim rowText = BuildRowSearchIndex(item)
                    Dim allMatch As Boolean = True
                    For Each term In terms
                        If rowText.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 Then
                            allMatch = False
                            Exit For
                        End If
                    Next
                    If Not allMatch Then Continue For
                End If

                _filteredTransfers.Add(item)
            Next

            _currentPage = 0
            TotalCount = _filteredTransfers.Count
            UpdatePaginationState()
            BuildCurrentPageRows()
        End Sub

        Private Shared Function BuildRowSearchIndex(item As TransferHeader) As String
            If item Is Nothing Then Return String.Empty
            Return String.Join(" ",
                item.TransferID.ToString(CultureInfo.InvariantCulture),
                item.TransferNumberDisplay,
                item.TransferDate.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture),
                item.TransferDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                item.TransferDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                If(item.FromWarehouseName, String.Empty),
                If(item.ToWarehouseName, String.Empty),
                item.TotalQty.ToString("0.###", CultureInfo.InvariantCulture),
                item.TotalQty.ToString("N3", CultureInfo.InvariantCulture),
                item.TotalCost.ToString("0.###", CultureInfo.InvariantCulture),
                item.TotalCost.ToString("N3", CultureInfo.InvariantCulture),
                item.StatusText,
                item.DirectionLabel,
                If(item.Notes, String.Empty),
                If(item.UserName, String.Empty),
                If(item.DeviceName, String.Empty),
                item.ShiftBadgeText)
        End Function

        Private Sub BuildCurrentPageRows()
            Transfers.Clear()
            For Each row In _filteredTransfers.Skip(CurrentPage * PAGE_SIZE).Take(PAGE_SIZE)
                Transfers.Add(row)
            Next
        End Sub

        Private Sub UpdatePaginationState()
            OnPropertyChanged(NameOf(TotalPages))
            OnPropertyChanged(NameOf(PageLabel))
            OnPropertyChanged(NameOf(CanGoNext))
            OnPropertyChanged(NameOf(CanGoPrev))
        End Sub

        Private Function CanExecuteOpenTransfer(parameter As Object) As Boolean
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            Return item IsNot Nothing AndAlso item.CanOpenTransfer
        End Function

        Private Sub ExecuteOpenTransfer(parameter As Object)
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            If item IsNot Nothing AndAlso item.TransferID > 0 Then
                If item.IsCancelled Then
                    RaiseEvent RequestOpenCancelledTransfer(item.ArchiveID, item.TransferID)
                Else
                    RaiseEvent RequestOpenTransfer(item.TransferID)
                End If
            End If
        End Sub

        Private Function CanExecuteCopyTransfer(parameter As Object) As Boolean
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            Return item IsNot Nothing AndAlso item.CanCopyTransfer
        End Function

        Private Sub ExecuteCopyTransfer(parameter As Object)
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            If item Is Nothing OrElse Not item.CanCopyTransfer Then Return
            RaiseEvent RequestCopyTransfer(item.TransferID)
        End Sub

        Private Function CanExecutePostTransfer(parameter As Object) As Boolean
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            Return item IsNot Nothing AndAlso item.CanPostUnposted
        End Function

        Private Sub ExecutePostTransfer(parameter As Object)
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            If item Is Nothing OrElse Not item.CanPostUnposted Then Return

            If Not Errors.SnapMessageService.Confirm(
                Errors.SystemMessages.WarehouseTransfers.ConfirmPost,
                $"ترحيل سند التحويل #{item.TransferID}") Then Return

            Try
                Dim uid = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 1)
                _transferService.PostTransfer(item.TransferID, uid)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.WarehouseTransfers.PostSuccess)
                LoadTransfers()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر ترحيل سند التحويل المخزني.", "WarehouseTransferDashboard")
            End Try
        End Sub

        Private Function CanExecuteUnpostTransfer(parameter As Object) As Boolean
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            Return item IsNot Nothing AndAlso item.CanUnpostPosted
        End Function

        Private Sub ExecuteUnpostTransfer(parameter As Object)
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            If item Is Nothing OrElse Not item.CanUnpostPosted Then Return

            Dim confirmMsg = _transferService.CheckUnpostImpact(item.TransferID).BuildWarningMessage(
                $"سند التحويل #{item.TransferID}",
                Errors.SystemMessages.WarehouseTransfers.ConfirmUnpost)

            If Not Errors.SnapMessageService.Confirm(
                confirmMsg,
                "إلغاء ترحيل سند التحويل",
                Errors.SnapConfirmIntent.WarningAction,
                "نعم، إلغاء الترحيل",
                "تراجع") Then Return

            Try
                Dim uid = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 1)
                _transferService.UnpostTransfer(item.TransferID, uid)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.WarehouseTransfers.UnpostSuccess)
                LoadTransfers()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر إلغاء ترحيل سند التحويل المخزني.", "WarehouseTransferDashboard")
            End Try
        End Sub

        Private Function CanExecutePrintTransfer(parameter As Object) As Boolean
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            Return item IsNot Nothing AndAlso item.CanPrintTransfer
        End Function

        Private Sub ExecutePrintTransfer(parameter As Object)
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            If item Is Nothing OrElse Not item.CanPrintTransfer Then Return

            Try
                Dim fullDoc = If(item.IsCancelled,
                                 _cancelledTransferService.GetCancelledTransferById(item.ArchiveID, item.TransferID),
                                 _transferService.GetTransferByID(item.TransferID))
                If fullDoc Is Nothing Then
                    Errors.SnapMessageService.ShowWarning("تعذر جلب تفاصيل التحويل للطباعة.", "تنبيه", "WarehouseTransferDashboard")
                    Return
                End If
                If Not WarehouseTransferPrinter.PrintTransfer(fullDoc, fullDoc.Details) Then
                    Errors.SnapMessageService.ShowWarning("تعذر فتح معاينة الطباعة لسند التحويل.", "تنبيه الطباعة", "WarehouseTransferDashboard")
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تجهيز طباعة سند التحويل.", "WarehouseTransferDashboard")
            End Try
        End Sub

        Private Function CanExecuteDeleteTransfer(parameter As Object) As Boolean
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            Return item IsNot Nothing AndAlso item.CanDeleteUnposted
        End Function

        Private Sub ExecuteDeleteTransfer(parameter As Object)
            Dim item = If(TryCast(parameter, TransferHeader), SelectedTransfer)
            If item Is Nothing OrElse Not item.CanDeleteUnposted Then Return

            If Not Errors.SnapMessageService.Confirm(
                $"هل أنت متأكد من حذف مسودة التحويل رقم #{item.TransferID}؟",
                "تأكيد الحذف",
                Errors.SnapConfirmIntent.DangerDelete,
                "حذف المسودة",
                Errors.SystemMessages.Common.BtnCancel) Then Return

            Try
                Dim uid = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 1)
                _transferService.DeleteTransfer(item.TransferID, uid)
                Errors.SnapMessageService.ShowSuccess($"تم حذف مسودة التحويل #{item.TransferID} ونقلها إلى سجل Cancel بنجاح.")
                LoadTransfers()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حذف مسودة التحويل المخزني.", "WarehouseTransferDashboard")
            End Try
        End Sub
    End Class
End Namespace
