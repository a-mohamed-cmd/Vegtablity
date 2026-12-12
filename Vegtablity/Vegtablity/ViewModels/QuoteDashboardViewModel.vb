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
    ''' ViewModel للوحة وسجل عروض الأسعار الموحدة (عروض أسعار العملاء وعروض أسعار الموردين) بنمط لوحة الفواتير والتحويلات المخزنية.
    ''' </summary>
    Public Class QuoteDashboardViewModel
        Inherits BaseViewModel

        Private ReadOnly _quoteService As QuoteService
        Private ReadOnly _purchaseQuoteService As PurchaseQuoteService

        Private Const PAGE_SIZE As Integer = 20

        Private ReadOnly _allCachedQuotes As New List(Of QuoteDashboardItem)()
        Private ReadOnly _filteredQuotes As New List(Of QuoteDashboardItem)()

        ' ── Events for View Navigation ──
        Public Event RequestOpenCustomerQuote As Action(Of QuoteHeader)
        Public Event RequestOpenSupplierQuote As Action(Of PurchaseQuoteHeader)
        Public Event RequestNewCustomerQuote As Action
        Public Event RequestNewSupplierQuote As Action

        Public Property Quotes As New ObservableCollection(Of QuoteDashboardItem)()

        Private _selectedQuote As QuoteDashboardItem
        Public Property SelectedQuote As QuoteDashboardItem
            Get
                Return _selectedQuote
            End Get
            Set(value As QuoteDashboardItem)
                SetProperty(_selectedQuote, value)
            End Set
        End Property

        ' ── Type Filters (الكل / عملاء / موردين) ──
        Private _filterAllTypes As Boolean = True
        Public Property FilterAllTypes As Boolean
            Get
                Return _filterAllTypes
            End Get
            Set(value As Boolean)
                If SetProperty(_filterAllTypes, value) AndAlso value Then
                    _filterCustomerQuotes = False
                    _filterSupplierQuotes = False
                    OnPropertyChanged(NameOf(FilterCustomerQuotes))
                    OnPropertyChanged(NameOf(FilterSupplierQuotes))
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        Private _filterCustomerQuotes As Boolean
        Public Property FilterCustomerQuotes As Boolean
            Get
                Return _filterCustomerQuotes
            End Get
            Set(value As Boolean)
                If SetProperty(_filterCustomerQuotes, value) AndAlso value Then
                    _filterAllTypes = False
                    _filterSupplierQuotes = False
                    OnPropertyChanged(NameOf(FilterAllTypes))
                    OnPropertyChanged(NameOf(FilterSupplierQuotes))
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        Private _filterSupplierQuotes As Boolean
        Public Property FilterSupplierQuotes As Boolean
            Get
                Return _filterSupplierQuotes
            End Get
            Set(value As Boolean)
                If SetProperty(_filterSupplierQuotes, value) AndAlso value Then
                    _filterAllTypes = False
                    _filterCustomerQuotes = False
                    OnPropertyChanged(NameOf(FilterAllTypes))
                    OnPropertyChanged(NameOf(FilterCustomerQuotes))
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        ' ── Status Filters (الكل / فعال / غير فعال أو منتهي) ──
        Private _filterAllStatus As Boolean = True
        Public Property FilterAllStatus As Boolean
            Get
                Return _filterAllStatus
            End Get
            Set(value As Boolean)
                If SetProperty(_filterAllStatus, value) AndAlso value Then
                    _filterActive = False
                    _filterInactive = False
                    OnPropertyChanged(NameOf(FilterActive))
                    OnPropertyChanged(NameOf(FilterInactive))
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        Private _filterActive As Boolean
        Public Property FilterActive As Boolean
            Get
                Return _filterActive
            End Get
            Set(value As Boolean)
                If SetProperty(_filterActive, value) AndAlso value Then
                    _filterAllStatus = False
                    _filterInactive = False
                    OnPropertyChanged(NameOf(FilterAllStatus))
                    OnPropertyChanged(NameOf(FilterInactive))
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        Private _filterInactive As Boolean
        Public Property FilterInactive As Boolean
            Get
                Return _filterInactive
            End Get
            Set(value As Boolean)
                If SetProperty(_filterInactive, value) AndAlso value Then
                    _filterAllStatus = False
                    _filterActive = False
                    OnPropertyChanged(NameOf(FilterAllStatus))
                    OnPropertyChanged(NameOf(FilterActive))
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        ' ── Search ──
        Private _searchText As String = String.Empty
        Public Property SearchText As String
            Get
                Return _searchText
            End Get
            Set(value As String)
                If SetProperty(_searchText, value) Then
                    _currentPage = 0
                    ApplyInMemoryFilters()
                End If
            End Set
        End Property

        ' ── KPI Stats ──
        Private _totalQuotesCount As Integer
        Public Property TotalQuotesCount As Integer
            Get
                Return _totalQuotesCount
            End Get
            Set(value As Integer)
                SetProperty(_totalQuotesCount, value)
            End Set
        End Property

        Private _customerQuotesCount As Integer
        Public Property CustomerQuotesCount As Integer
            Get
                Return _customerQuotesCount
            End Get
            Set(value As Integer)
                SetProperty(_customerQuotesCount, value)
            End Set
        End Property

        Private _supplierQuotesCount As Integer
        Public Property SupplierQuotesCount As Integer
            Get
                Return _supplierQuotesCount
            End Get
            Set(value As Integer)
                SetProperty(_supplierQuotesCount, value)
            End Set
        End Property

        Private _activeQuotesCount As Integer
        Public Property ActiveQuotesCount As Integer
            Get
                Return _activeQuotesCount
            End Get
            Set(value As Integer)
                SetProperty(_activeQuotesCount, value)
            End Set
        End Property

        ' ── Pagination ──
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
                Return $"صفحة {CurrentPage + 1} من {TotalPages}  ({TotalCount} عرض سعر)"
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

        Public ReadOnly Property HasNoResults As Boolean
            Get
                Return TotalCount = 0 AndAlso Not IsLoading
            End Get
        End Property

        Private _isLoading As Boolean
        Public Property IsLoading As Boolean
            Get
                Return _isLoading
            End Get
            Set(value As Boolean)
                If SetProperty(_isLoading, value) Then
                    OnPropertyChanged(NameOf(HasNoResults))
                End If
            End Set
        End Property

        ' ── Permissions ──
        Private _canViewCustomerPerm As Boolean
        Private _canAddCustomerPerm As Boolean
        Private _canDeleteCustomerPerm As Boolean
        Private _canViewSupplierPerm As Boolean
        Private _canAddSupplierPerm As Boolean

        Public ReadOnly Property CanAddCustomerQuote As Boolean
            Get
                Return _canAddCustomerPerm
            End Get
        End Property

        Public ReadOnly Property CanAddSupplierQuote As Boolean
            Get
                Return _canAddSupplierPerm
            End Get
        End Property

        ' ── Commands ──
        Public Property RefreshCommand As ICommand
        Public Property NextPageCommand As ICommand
        Public Property PrevPageCommand As ICommand
        Public Property ClearSearchCommand As ICommand
        Public Property NewCustomerQuoteCommand As ICommand
        Public Property NewSupplierQuoteCommand As ICommand
        Public Property OpenQuoteCommand As ICommand
        Public Property DeleteQuoteCommand As ICommand

        Public Sub New()
            If System.ComponentModel.DesignerProperties.GetIsInDesignMode(New System.Windows.DependencyObject()) Then Return

            _quoteService = New QuoteService()
            _purchaseQuoteService = New PurchaseQuoteService()

            RefreshCommand = New RelayCommand(Sub(p) LoadQuotes())
            NextPageCommand = New RelayCommand(Sub(p)
                                                   If CanGoNext Then CurrentPage += 1
                                               End Sub)
            PrevPageCommand = New RelayCommand(Sub(p)
                                                   If CanGoPrev Then CurrentPage -= 1
                                               End Sub)
            ClearSearchCommand = New RelayCommand(Sub(p) SearchText = String.Empty)
            NewCustomerQuoteCommand = New RelayCommand(Sub(p)
                                                           If Not CanAddCustomerQuote Then
                                                               Errors.SnapMessageService.ShowWarning("ليس لديك صلاحية إنشاء عرض سعر عميل.", "تنبيه الصلاحيات", "QuoteDashboard")
                                                               Return
                                                           End If
                                                           RaiseEvent RequestNewCustomerQuote()
                                                       End Sub)
            NewSupplierQuoteCommand = New RelayCommand(Sub(p)
                                                           If Not CanAddSupplierQuote Then
                                                               Errors.SnapMessageService.ShowWarning("ليس لديك صلاحية إنشاء عرض سعر مورد.", "تنبيه الصلاحيات", "QuoteDashboard")
                                                               Return
                                                           End If
                                                           RaiseEvent RequestNewSupplierQuote()
                                                       End Sub)
            OpenQuoteCommand = New RelayCommand(AddressOf ExecuteOpenQuote, Function(p) p IsNot Nothing OrElse SelectedQuote IsNot Nothing)
            DeleteQuoteCommand = New RelayCommand(AddressOf ExecuteDeleteQuote, AddressOf CanExecuteDeleteQuote)

            RefreshPermissions()
            LoadQuotes()
        End Sub

        Public Sub RefreshPermissions()
            Try
                If Services.Session.CurrentUser IsNot Nothing Then
                    Dim permSvc As New PermissionService()
                    Dim roleID = Services.Session.CurrentUser.RoleID
                    Dim permDash = permSvc.GetPermissionsForForm(roleID, "QuoteDashboard")
                    Dim permCustomer = permSvc.GetPermissionsForForm(roleID, "Quotes")
                    Dim permSupplier = permSvc.GetPermissionsForForm(roleID, "PurchaseQuotes")

                    Dim hasDashView = (permDash IsNot Nothing AndAlso permDash.CanView)

                    _canViewCustomerPerm = (permCustomer IsNot Nothing AndAlso permCustomer.CanView) OrElse (hasDashView AndAlso permCustomer Is Nothing)
                    _canAddCustomerPerm = (permCustomer IsNot Nothing AndAlso permCustomer.CanAdd) OrElse (permDash IsNot Nothing AndAlso permDash.CanAdd AndAlso permCustomer Is Nothing)
                    _canDeleteCustomerPerm = (permCustomer IsNot Nothing AndAlso permCustomer.CanDelete) OrElse (permDash IsNot Nothing AndAlso permDash.CanDelete AndAlso permCustomer Is Nothing)

                    _canViewSupplierPerm = (permSupplier IsNot Nothing AndAlso permSupplier.CanView) OrElse (hasDashView AndAlso permSupplier Is Nothing)
                    _canAddSupplierPerm = (permSupplier IsNot Nothing AndAlso permSupplier.CanAdd) OrElse (permDash IsNot Nothing AndAlso permDash.CanAdd AndAlso permSupplier Is Nothing)
                Else
                    _canViewCustomerPerm = True
                    _canAddCustomerPerm = True
                    _canDeleteCustomerPerm = True
                    _canViewSupplierPerm = True
                    _canAddSupplierPerm = True
                End If
                OnPropertyChanged(NameOf(CanAddCustomerQuote))
                OnPropertyChanged(NameOf(CanAddSupplierQuote))
            Catch
            End Try
        End Sub

        Public Sub LoadQuotes(Optional preserveState As Boolean = False)
            Dim prevType As String = If(preserveState AndAlso SelectedQuote IsNot Nothing, SelectedQuote.QuoteType, Nothing)
            Dim prevID As Integer = If(preserveState AndAlso SelectedQuote IsNot Nothing, SelectedQuote.QuoteID, 0)
            Try
                IsLoading = True
                RefreshPermissions()
                _allCachedQuotes.Clear()

                If _canViewCustomerPerm Then
                    Dim pagedCust = _quoteService.GetQuotesPaged(1, 5000)
                    If pagedCust IsNot Nothing AndAlso pagedCust.Data IsNot Nothing Then
                        For Each q In pagedCust.Data
                            _allCachedQuotes.Add(New QuoteDashboardItem With {
                                .QuoteID = q.QuoteID,
                                .QuoteType = "Customer",
                                .PartnerID = q.PartnerID,
                                .PartnerName = q.PartnerName,
                                .QuoteDate = q.QuoteDate,
                                .ExpiryDate = q.ExpiryDate,
                                .IsActive = q.IsActive,
                                .Notes = q.Notes,
                                .SourceCustomerQuote = q,
                                .CanUserDeletePermission = _canDeleteCustomerPerm
                            })
                        Next
                    End If
                End If

                If _canViewSupplierPerm Then
                    Dim pagedSupp = _purchaseQuoteService.GetQuotesPaged(1, 5000)
                    If pagedSupp IsNot Nothing AndAlso pagedSupp.Data IsNot Nothing Then
                        For Each pq In pagedSupp.Data
                            _allCachedQuotes.Add(New QuoteDashboardItem With {
                                .QuoteID = pq.PurchaseQuoteID,
                                .QuoteType = "Supplier",
                                .PartnerID = pq.PartnerID,
                                .PartnerName = pq.PartnerName,
                                .QuoteDate = pq.QuoteDate,
                                .ExpiryDate = pq.ExpiryDate,
                                .IsActive = True,
                                .Notes = pq.Notes,
                                .SourceSupplierQuote = pq,
                                .CanUserDeletePermission = False
                            })
                        Next
                    End If
                End If

                UpdateKpiCards()
                ApplyInMemoryFilters(preservePage:=preserveState)

                If preserveState AndAlso prevID > 0 AndAlso Not String.IsNullOrEmpty(prevType) Then
                    SelectedQuote = Quotes.FirstOrDefault(Function(q) q.QuoteID = prevID AndAlso q.QuoteType = prevType)
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تحميل سجل عروض الأسعار.", "QuoteDashboard")
            Finally
                IsLoading = False
            End Try
        End Sub

        Private Sub UpdateKpiCards()
            TotalQuotesCount = _allCachedQuotes.Count
            CustomerQuotesCount = _allCachedQuotes.Where(Function(q) q.QuoteType = "Customer").Count()
            SupplierQuotesCount = _allCachedQuotes.Where(Function(q) q.QuoteType = "Supplier").Count()
            ActiveQuotesCount = _allCachedQuotes.Where(AddressOf IsEffectivelyActive).Count()
        End Sub

        Private Shared Function IsEffectivelyActive(item As QuoteDashboardItem) As Boolean
            If item Is Nothing OrElse Not item.IsActive Then Return False
            If item.ExpiryDate.HasValue AndAlso item.ExpiryDate.Value.Date < DateTime.Today Then Return False
            Return True
        End Function

        Private Sub ApplyInMemoryFilters(Optional preservePage As Boolean = False)
            _filteredQuotes.Clear()

            Dim rawSearch = If(SearchText, String.Empty).Trim()
            Dim searchTokens As String() = If(String.IsNullOrWhiteSpace(rawSearch),
                                              Array.Empty(Of String)(),
                                              rawSearch.Split({" "c}, StringSplitOptions.RemoveEmptyEntries))

            Dim orderedSource = _allCachedQuotes.OrderByDescending(Function(q) q.QuoteDate).ThenByDescending(Function(q) q.QuoteID)

            For Each item In orderedSource
                If FilterCustomerQuotes AndAlso item.QuoteType <> "Customer" Then Continue For
                If FilterSupplierQuotes AndAlso item.QuoteType <> "Supplier" Then Continue For

                Dim effActive = IsEffectivelyActive(item)
                If FilterActive AndAlso Not effActive Then Continue For
                If FilterInactive AndAlso effActive Then Continue For

                If searchTokens.Length > 0 Then
                    Dim indexText = BuildRowSearchIndex(item)
                    Dim matchesAll = True
                    For Each token In searchTokens
                        If indexText.IndexOf(token, StringComparison.OrdinalIgnoreCase) < 0 Then
                            matchesAll = False
                            Exit For
                        End If
                    Next
                    If Not matchesAll Then Continue For
                End If

                _filteredQuotes.Add(item)
            Next

            If Not preservePage Then
                _currentPage = 0
            End If
            TotalCount = _filteredQuotes.Count
            If preservePage Then
                _currentPage = Math.Max(0, Math.Min(_currentPage, TotalPages - 1))
            End If
            OnPropertyChanged(NameOf(CurrentPage))
            UpdatePaginationState()
            BuildCurrentPageRows()
        End Sub

        Private Shared Function BuildRowSearchIndex(item As QuoteDashboardItem) As String
            If item Is Nothing Then Return String.Empty
            Return String.Join(" ",
                item.QuoteID.ToString(CultureInfo.InvariantCulture),
                item.QuoteNumberDisplay,
                item.QuoteTypeLabel,
                item.PartnerRoleLabel,
                If(item.PartnerName, String.Empty),
                item.QuoteDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture),
                item.QuoteDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                item.QuoteDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                item.ExpiryDateDisplay,
                item.StatusText,
                If(item.Notes, String.Empty))
        End Function

        Private Sub BuildCurrentPageRows()
            Quotes.Clear()
            For Each row In _filteredQuotes.Skip(CurrentPage * PAGE_SIZE).Take(PAGE_SIZE)
                Quotes.Add(row)
            Next
        End Sub

        Private Sub UpdatePaginationState()
            OnPropertyChanged(NameOf(TotalPages))
            OnPropertyChanged(NameOf(PageLabel))
            OnPropertyChanged(NameOf(CanGoNext))
            OnPropertyChanged(NameOf(CanGoPrev))
            OnPropertyChanged(NameOf(HasNoResults))
        End Sub

        Private Sub ExecuteOpenQuote(parameter As Object)
            Dim item = If(TryCast(parameter, QuoteDashboardItem), SelectedQuote)
            If item Is Nothing Then Return

            SelectedQuote = item
            If item.QuoteType = "Customer" AndAlso item.SourceCustomerQuote IsNot Nothing Then
                RaiseEvent RequestOpenCustomerQuote(item.SourceCustomerQuote)
            ElseIf item.QuoteType = "Supplier" AndAlso item.SourceSupplierQuote IsNot Nothing Then
                RaiseEvent RequestOpenSupplierQuote(item.SourceSupplierQuote)
            End If
        End Sub

        Private Function CanExecuteDeleteQuote(parameter As Object) As Boolean
            Dim item = If(TryCast(parameter, QuoteDashboardItem), SelectedQuote)
            Return item IsNot Nothing AndAlso item.CanDeleteQuote
        End Function

        Private Sub ExecuteDeleteQuote(parameter As Object)
            Dim item = If(TryCast(parameter, QuoteDashboardItem), SelectedQuote)
            If item Is Nothing OrElse Not item.CanDeleteQuote Then Return

            If Not Errors.SnapMessageService.Confirm(
                $"هل أنت متأكد من حذف عرض سعر العميل رقم {item.QuoteNumberDisplay}؟",
                "تأكيد الحذف",
                Errors.SnapConfirmIntent.DangerDelete,
                "حذف العرض",
                Errors.SystemMessages.Common.BtnCancel) Then Return

            Try
                _quoteService.DeleteQuote(item.QuoteID)
                Errors.SnapMessageService.ShowSuccess($"تم حذف عرض السعر {item.QuoteNumberDisplay} بنجاح.")
                LoadQuotes()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حذف عرض السعر.", "QuoteDashboard")
            End Try
        End Sub
    End Class
End Namespace
