Imports System.Collections.ObjectModel
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports System.Windows.Input
Imports System.Linq
Imports System.ComponentModel
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class SalesInvoiceViewModel
        Inherits BaseInvoiceViewModel

        Private ReadOnly _invoiceService As InvoiceService
        Private ReadOnly _partnerService As PartnerService
        Private ReadOnly _productService As ProductService
        Private ReadOnly _warehouseService As WarehouseService
        Private ReadOnly _inventoryService As InventoryService
        Private ReadOnly _accountingService As AccountingService

        ' --- Collections for UI Dropdowns ---
        Public Property AllPartners As List(Of Partner)          ' المصدر الكامل (لا يتغير)
        Public Property FilteredPartners As ObservableCollection(Of Partner)  ' المعروض في القائمة
        Public Property Warehouses As ObservableCollection(Of Warehouse)
        Public Property FilteredWarehouses As ObservableCollection(Of Warehouse)
        Public Property Products As ObservableCollection(Of Product)
        Public Property CashAccounts As ObservableCollection(Of Account)

        ' --- Partner Search Text (binding من الـ ComboBox) ---
        Private _partnerSearchText As String = ""
        Public Property PartnerSearchText As String
            Get
                Return _partnerSearchText
            End Get
            Set(value As String)
                _partnerSearchText = If(value, "")
                OnPropertyChanged(NameOf(PartnerSearchText))
            End Set
        End Property

        ' --- Invoice Date Text (إدخال يدوي مرن) ---
        Private _invDateText As String = ""
        Public Property InvDateText As String
            Get
                Return _invDateText
            End Get
            Set(value As String)
                _invDateText = If(value, "")
                OnPropertyChanged(NameOf(InvDateText))
            End Set
        End Property

        ''' <summary>تزامن نص التاريخ من CurrentInvoice.InvDate</summary>
        Public Sub SyncDateText()
            If CurrentInvoice IsNot Nothing Then
                InvDateText = CurrentInvoice.InvDate.ToString("dd/MM/yyyy")
            End If
        End Sub

        ''' <summary>فلترة قائمة الشركاء محلياً في الذاكرة بحسب نص البحث دون استعلام قاعدة البيانات مع كل حرف</summary>
        Public Sub ApplyPartnerFilter(Optional searchText As String = "")
            If AllPartners Is Nothing Then
                Dim settingsSvc As New Vegtablity.Services.SettingsService()
                Dim compInfo = settingsSvc.GetCompanyInfo()
                Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)
                AllPartners = If(isUnified, _partnerService.SearchAllPartners(""), _partnerService.GetAllPartners("Customer"))
            End If

            FilteredPartners = New ObservableCollection(Of Partner)(Services.PartnerService.FilterPartners(AllPartners, searchText))
            OnPropertyChanged(NameOf(FilteredPartners))
        End Sub

        ''' <summary>فلترة قائمة المستودعات محلياً بحسب نص البحث</summary>
        Public Sub ApplyWarehouseFilter(Optional searchText As String = "")
            FilteredWarehouses = New ObservableCollection(Of Warehouse)(WarehouseService.FilterWarehouses(Warehouses, searchText))
            OnPropertyChanged(NameOf(FilteredWarehouses))
        End Sub



        Private _historyPage As Integer = 0
        Private ReadOnly _historyPageSize As Integer = 20
        Private _historyTotalCount As Integer = 0
        Public Property InvoicesHistory As ObservableCollection(Of InvoiceHeader)

        ' Event raised to ask the View to show a Snackbar notification
        Public Event RequestSnackbar As Action(Of String)

        ''' <summary>يُطلَق بعد تحميل فاتورة أو إنشاء جديدة لتحديث الـ View (التاريخ + الشريك)</summary>
        Public Event InvoiceLoaded As Action(Of Integer?, String)

        ' --- Current Invoice Data ---
        Private _currentInvoice As InvoiceHeader
        Public Property CurrentInvoice As InvoiceHeader
            Get
                Return _currentInvoice
            End Get
            Set(value As InvoiceHeader)
                If _currentInvoice IsNot Nothing Then
                    RemoveHandler _currentInvoice.PropertyChanged, AddressOf OnInvoicePropertyChanged
                End If
                SetProperty(_currentInvoice, value)
                If _currentInvoice IsNot Nothing Then
                    AddHandler _currentInvoice.PropertyChanged, AddressOf OnInvoicePropertyChanged
                End If
                ' Notify all derived UI state properties when invoice is replaced (e.g. New Invoice)
                NotifyActionButtonStates()
            End Set
        End Property

        Protected Overrides ReadOnly Property ActiveInvoiceHeader As InvoiceHeader
            Get
                Return _currentInvoice
            End Get
        End Property

        Private _canDeleteFromDashboard As Boolean = False
        Private _canCopySalesInvoice As Boolean = False
        Public ReadOnly Property HasDeleteInvoicePermission As Boolean
            Get
                Return (CurrentPermissions IsNot Nothing AndAlso CurrentPermissions.CanDelete) OrElse _canDeleteFromDashboard
            End Get
        End Property

        Public ReadOnly Property CanShowDeleteButton As Boolean
            Get
                Return HasDeleteInvoicePermission AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.InvID > 0 AndAlso Not IsInvoicePosted
            End Get
        End Property

        Public ReadOnly Property CanShowAddButton As Boolean
            Get
                Return CurrentPermissions IsNot Nothing AndAlso CurrentPermissions.CanAdd
            End Get
        End Property

        Public ReadOnly Property CanShowSaveButton As Boolean
            Get
                Return CanExecuteSave(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowPostButton As Boolean
            Get
                Return CanExecutePost(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowUnpostButton As Boolean
            Get
                Return CanExecuteUnpostInvoice(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowPrintButton As Boolean
            Get
                Return CanExecutePrint(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowImportButton As Boolean
            Get
                Return CanExecuteImportExcel(Nothing) AndAlso CurrentPermissions IsNot Nothing AndAlso (CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Public ReadOnly Property CanShowDownloadTemplateButton As Boolean
            Get
                Return IsEditAllowed AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentPermissions IsNot Nothing AndAlso (CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Public ReadOnly Property CanShowSendPaymentLinkButton As Boolean
            Get
                Return IsPaymentGatewaySelected AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.InvID > 0 AndAlso CurrentInvoice.NetAmount > 0D
            End Get
        End Property

        Public ReadOnly Property CanShowCopyButton As Boolean
            Get
                Return _canCopySalesInvoice AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.InvID > 0
            End Get
        End Property

        Private Sub NotifyActionButtonStates()
            OnPropertyChanged(NameOf(IsInvoicePosted))
            OnPropertyChanged(NameOf(IsEditAllowed))
            OnPropertyChanged(NameOf(IsDataGridReadOnly))
            OnPropertyChanged(NameOf(IsPaymentAccountEnabled))
            OnPropertyChanged(NameOf(IsPaymentGatewaySelected))
            OnPropertyChanged(NameOf(IsPaymentGatewayAvailable))
            OnPropertyChanged(NameOf(HasDeleteInvoicePermission))
            OnPropertyChanged(NameOf(CanShowDeleteButton))
            OnPropertyChanged(NameOf(CanShowAddButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowPostButton))
            OnPropertyChanged(NameOf(CanShowUnpostButton))
            OnPropertyChanged(NameOf(CanShowPrintButton))
            OnPropertyChanged(NameOf(CanShowImportButton))
            OnPropertyChanged(NameOf(CanShowDownloadTemplateButton))
            OnPropertyChanged(NameOf(CanShowSendPaymentLinkButton))
            OnPropertyChanged(NameOf(CanShowCopyButton))
            System.Windows.Input.CommandManager.InvalidateRequerySuggested()
        End Sub

        Public ReadOnly Property IsInvoicePosted As Boolean
            Get
                If CurrentInvoice IsNot Nothing Then Return CurrentInvoice.IsPosted
                Return False
            End Get
        End Property

        Public ReadOnly Property IsEditAllowed As Boolean
            Get
                Return Not IsInvoicePosted
            End Get
        End Property

        ''' <summary>Used by DataGrid.IsReadOnly</summary>
        Public ReadOnly Property IsDataGridReadOnly As Boolean
            Get
                Return IsInvoicePosted
            End Get
        End Property

        Public ReadOnly Property IsPaymentAccountEnabled As Boolean
            Get
                Return IsEditAllowed AndAlso CurrentInvoice IsNot Nothing AndAlso (CurrentInvoice.PaidAmount > 0 OrElse IsPaymentGatewaySelected)
            End Get
        End Property

        ' --- Delivery Info (temp_order) Card State ---
        Private _isTempOrderDeliveryMode As Boolean = False
        Public Property IsTempOrderDeliveryMode As Boolean
            Get
                Return _isTempOrderDeliveryMode
            End Get
            Set(value As Boolean)
                SetProperty(_isTempOrderDeliveryMode, value)
            End Set
        End Property

        Private _isDeliveryEditorOpen As Boolean = False
        Public Property IsDeliveryEditorOpen As Boolean
            Get
                Return _isDeliveryEditorOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isDeliveryEditorOpen, value)
            End Set
        End Property

        Private _isSearchingDeliveryPhone As Boolean = False
        Public Property IsSearchingDeliveryPhone As Boolean
            Get
                Return _isSearchingDeliveryPhone
            End Get
            Set(value As Boolean)
                SetProperty(_isSearchingDeliveryPhone, value)
            End Set
        End Property

        Private _isPopulatingDeliveryDraft As Boolean = False
        Private _lastSearchedDeliveryPhone As String = String.Empty

        Private _draftTempPhone As String = String.Empty
        Public Property DraftTempPhone As String
            Get
                Return _draftTempPhone
            End Get
            Set(value As String)
                Dim cleanVal = If(value, String.Empty)
                If SetProperty(_draftTempPhone, cleanVal) AndAlso Not _isPopulatingDeliveryDraft Then
                    TriggerPhoneLookupIfEligible(cleanVal)
                End If
            End Set
        End Property

        Private _draftTempCustomerName As String = String.Empty
        Public Property DraftTempCustomerName As String
            Get
                Return _draftTempCustomerName
            End Get
            Set(value As String)
                SetProperty(_draftTempCustomerName, If(value, String.Empty))
            End Set
        End Property

        Private _draftTempAddress As String = String.Empty
        Public Property DraftTempAddress As String
            Get
                Return _draftTempAddress
            End Get
            Set(value As String)
                SetProperty(_draftTempAddress, If(value, String.Empty))
            End Set
        End Property

        Private _draftTempDeliveryDateText As String = String.Empty
        Public Property DraftTempDeliveryDateText As String
            Get
                Return _draftTempDeliveryDateText
            End Get
            Set(value As String)
                SetProperty(_draftTempDeliveryDateText, If(value, String.Empty))
            End Set
        End Property

        Private _draftTempDeliveryTime As String = String.Empty
        Public Property DraftTempDeliveryTime As String
            Get
                Return _draftTempDeliveryTime
            End Get
            Set(value As String)
                SetProperty(_draftTempDeliveryTime, If(value, String.Empty))
            End Set
        End Property

        Public Property OpenDeliveryCardCommand As ICommand
        Public Property SaveDeliveryCardCommand As ICommand
        Public Property ClearDeliveryCardCommand As ICommand
        Public Property CloseDeliveryCardCommand As ICommand
        Public Property SetDeliveryDateTodayCommand As ICommand
        Public Property SetDeliveryDateTomorrowCommand As ICommand
        Public Property SetDeliveryTimeSlotCommand As ICommand

        Private Sub RefreshDeliveryModeSetting(Optional compInfo As CompanyInfo = Nothing)
            Try
                Dim info = If(compInfo, New SettingsService().GetCompanyInfo())
                Dim mode = If(info IsNot Nothing AndAlso info.DeliverySystemMode IsNot Nothing, info.DeliverySystemMode.Trim().ToLowerInvariant(), "direct")
                IsTempOrderDeliveryMode = (mode = "temp_order")
            Catch
                IsTempOrderDeliveryMode = False
            End Try
        End Sub

        Private Sub TriggerPhoneLookupIfEligible(rawPhone As String)
            Dim digits = rawPhone.Trim().Replace(" ", "").Replace("-", "").Replace("+", "")
            If digits.Length < 8 Then
                _lastSearchedDeliveryPhone = String.Empty
                Return
            End If
            If String.Equals(digits, _lastSearchedDeliveryPhone, StringComparison.Ordinal) Then Return
            _lastSearchedDeliveryPhone = digits
            IsSearchingDeliveryPhone = True
            System.Threading.Tasks.Task.Run(Sub()
                Dim res = _invoiceService.SearchDeliveryCustomerByPhone(digits)
                System.Windows.Application.Current?.Dispatcher?.BeginInvoke(New Action(Sub()
                    IsSearchingDeliveryPhone = False
                    Dim currentClean = If(DraftTempPhone, String.Empty).Trim().Replace(" ", "").Replace("-", "").Replace("+", "")
                    If currentClean <> digits Then Return
                    If String.IsNullOrWhiteSpace(DraftTempCustomerName) AndAlso Not String.IsNullOrWhiteSpace(res.CustomerName) Then
                        DraftTempCustomerName = res.CustomerName
                    End If
                    If String.IsNullOrWhiteSpace(DraftTempAddress) AndAlso Not String.IsNullOrWhiteSpace(res.Address) Then
                        DraftTempAddress = res.Address
                    End If
                End Sub))
            End Sub)
        End Sub

        Private Sub ExecuteOpenDeliveryCard(parameter As Object)
            If CurrentInvoice Is Nothing OrElse Not IsTempOrderDeliveryMode Then Return
            _isPopulatingDeliveryDraft = True
            Try
                Dim partnerObj As Partner = Nothing
                If CurrentInvoice.PartnerID.HasValue AndAlso AllPartners IsNot Nothing Then
                    partnerObj = AllPartners.FirstOrDefault(Function(p) p.PartnerID = CurrentInvoice.PartnerID.Value)
                End If
                Dim isGeneralCashPartner = (partnerObj Is Nothing) OrElse
                                           String.Equals(If(partnerObj.PartnerName, "").Trim(), "نقدي عام", StringComparison.Ordinal) OrElse
                                           String.Equals(If(partnerObj.PartnerName, "").Trim(), "سند مباشر", StringComparison.Ordinal)

                DraftTempPhone = If(Not String.IsNullOrWhiteSpace(CurrentInvoice.TempPhone),
                                    CurrentInvoice.TempPhone.Trim(),
                                    If(Not isGeneralCashPartner AndAlso Not String.IsNullOrWhiteSpace(partnerObj.Phone), partnerObj.Phone.Trim(), String.Empty))
                DraftTempCustomerName = If(Not String.IsNullOrWhiteSpace(CurrentInvoice.TempCustomerName),
                                           CurrentInvoice.TempCustomerName.Trim(),
                                           If(Not isGeneralCashPartner AndAlso Not String.IsNullOrWhiteSpace(partnerObj.PartnerName), partnerObj.PartnerName.Trim(), String.Empty))
                DraftTempAddress = If(Not String.IsNullOrWhiteSpace(CurrentInvoice.TempAddress),
                                      CurrentInvoice.TempAddress.Trim(),
                                      If(Not isGeneralCashPartner AndAlso Not String.IsNullOrWhiteSpace(partnerObj.Address), partnerObj.Address.Trim(), String.Empty))
                DraftTempDeliveryDateText = If(CurrentInvoice.TempDeliveryDate.HasValue,
                                               CurrentInvoice.TempDeliveryDate.Value.ToString("dd/MM/yyyy"),
                                               String.Empty)
                DraftTempDeliveryTime = If(CurrentInvoice.TempDeliveryTime, String.Empty).Trim()
                _lastSearchedDeliveryPhone = DraftTempPhone.Trim().Replace(" ", "").Replace("-", "").Replace("+", "")
            Finally
                _isPopulatingDeliveryDraft = False
            End Try
            IsDeliveryEditorOpen = True
        End Sub

        Private Function TryParseDeliveryDate(raw As String, ByRef parsed As DateTime?) As Boolean
            Dim clean = If(raw, String.Empty).Trim().Replace("-", "/").Replace(".", "/")
            If String.IsNullOrWhiteSpace(clean) Then
                parsed = Nothing
                Return True
            End If
            If clean.Length = 8 AndAlso Not clean.Contains("/") Then
                clean = clean.Substring(0, 2) & "/" & clean.Substring(2, 2) & "/" & clean.Substring(4, 4)
            End If
            Dim dt As DateTime
            If DateTime.TryParseExact(clean, {"dd/MM/yyyy", "d/M/yyyy", "yyyy/MM/dd", "dd/MM/yy"},
                                      System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.None, dt) Then
                parsed = dt.Date
                Return True
            End If
            Return False
        End Function

        Private Sub ExecuteSaveDeliveryCard(parameter As Object)
            If CurrentInvoice Is Nothing OrElse Not IsEditAllowed Then
                IsDeliveryEditorOpen = False
                Return
            End If

            Dim parsedDate As DateTime? = Nothing
            If Not TryParseDeliveryDate(DraftTempDeliveryDateText, parsedDate) Then
                Errors.SnapMessageService.ShowWarning("صيغة تاريخ التوصيل غير صحيحة. استخدم: dd/MM/yyyy (مثال: 05/12/2026).", "تنبيه التاريخ")
                Return
            End If

            CurrentInvoice.TempCustomerName = If(String.IsNullOrWhiteSpace(DraftTempCustomerName), Nothing, DraftTempCustomerName.Trim())
            CurrentInvoice.TempPhone = If(String.IsNullOrWhiteSpace(DraftTempPhone), Nothing, DraftTempPhone.Trim())
            CurrentInvoice.TempAddress = If(String.IsNullOrWhiteSpace(DraftTempAddress), Nothing, DraftTempAddress.Trim())
            CurrentInvoice.TempDeliveryDate = parsedDate
            CurrentInvoice.TempDeliveryTime = If(String.IsNullOrWhiteSpace(DraftTempDeliveryTime), Nothing, DraftTempDeliveryTime.Trim())
            CurrentInvoice.ClearDeliveryInfo = Not CurrentInvoice.HasTempDeliveryInfo

            IsDeliveryEditorOpen = False
        End Sub

        Private Sub ExecuteClearDeliveryCard(parameter As Object)
            If CurrentInvoice Is Nothing OrElse Not IsEditAllowed Then Return
            _isPopulatingDeliveryDraft = True
            Try
                DraftTempPhone = String.Empty
                DraftTempCustomerName = String.Empty
                DraftTempAddress = String.Empty
                DraftTempDeliveryDateText = String.Empty
                DraftTempDeliveryTime = String.Empty
                _lastSearchedDeliveryPhone = String.Empty
            Finally
                _isPopulatingDeliveryDraft = False
            End Try
            CurrentInvoice.TempCustomerName = Nothing
            CurrentInvoice.TempPhone = Nothing
            CurrentInvoice.TempAddress = Nothing
            CurrentInvoice.TempDeliveryDate = Nothing
            CurrentInvoice.TempDeliveryTime = Nothing
            CurrentInvoice.ClearDeliveryInfo = True
            IsDeliveryEditorOpen = False
            RaiseEvent RequestSnackbar("تم مسح بيانات التوصيل من الفاتورة")
        End Sub

        ' --- Commands ---
        Public Property SaveCommand As ICommand
        Public Property PostCommand As ICommand
        Public Property NewCommand As ICommand
        Public Property AddItemCommand As ICommand
        Public Property RemoveItemCommand As ICommand
        Public Property PrintCommand As ICommand
        Public Property PrintStockIssueCommand As ICommand
        Public Property UnpostInvoiceCommand As ICommand
        Public Property DeleteInvoiceCommand As ICommand
        Public Property ImportExcelCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property SendPaymentLinkCommand As ICommand
        Public Property CopyInvoiceCommand As ICommand

        Private _configuredGateways As New List(Of Models.Integrations.IntegrationProviderConfig)()
        Private _isResettingGatewayPaidAmount As Boolean = False

        ''' <summary>
        ''' يحدد ما إذا كان المستخدم قد اختار إحدى بوابات الدفع الإلكتروني المضافة كطريقة دفع في الفاتورة الحالية
        ''' </summary>
        Public ReadOnly Property IsPaymentGatewaySelected As Boolean
            Get
                If CurrentInvoice Is Nothing OrElse Not CurrentInvoice.PaymentAccountID.HasValue Then
                    Return False
                End If
                Return IsPaymentGatewayAccount(CurrentInvoice.PaymentAccountID.Value)
            End Get
        End Property

        Public ReadOnly Property IsPaymentGatewayAvailable As Boolean
            Get
                Return IsPaymentGatewaySelected
            End Get
        End Property

        ' Pagination Commands
        Public Property LoadHistoryCommand As ICommand
        Public Property NextHistoryPageCommand As ICommand
        Public Property PrevHistoryPageCommand As ICommand

        Private ReadOnly _quoteService As QuoteService

        Public Sub New()
            If System.ComponentModel.DesignerProperties.GetIsInDesignMode(New System.Windows.DependencyObject()) Then
                AllPartners = New List(Of Partner)()
                FilteredPartners = New ObservableCollection(Of Partner)()
                Warehouses = New ObservableCollection(Of Warehouse)()
                FilteredWarehouses = New ObservableCollection(Of Warehouse)()
                Products = New ObservableCollection(Of Product)()
                CurrentInvoice = New InvoiceHeader() With {
                    .InvDate = DateTime.Now,
                    .Details = New ObservableCollection(Of InvoiceDetail)()
                }
                Return
            End If

            _invoiceService = New InvoiceService()
            _partnerService = New PartnerService()
            _productService = New ProductService()
            _warehouseService = New WarehouseService()
            _inventoryService = New InventoryService()
            _accountingService = New AccountingService()
            _quoteService = New QuoteService()

            AllPartners = New List(Of Partner)()
            FilteredPartners = New ObservableCollection(Of Partner)()
            Warehouses = New ObservableCollection(Of Warehouse)()
            FilteredWarehouses = New ObservableCollection(Of Warehouse)()
            Products = New ObservableCollection(Of Product)()
            CashAccounts = New ObservableCollection(Of Account)()

            SaveCommand = New RelayCommand(AddressOf ExecuteSave, AddressOf CanExecuteSave)
            PostCommand = New RelayCommand(AddressOf ExecutePost, AddressOf CanExecutePost)
            NewCommand = New RelayCommand(AddressOf ExecuteNew)
            AddItemCommand = New RelayCommand(AddressOf ExecuteAddItem, AddressOf CanExecuteAddItem)
            RemoveItemCommand = New RelayCommand(AddressOf ExecuteRemoveItem, AddressOf CanExecuteRemoveItem)
            PrintCommand = New RelayCommand(AddressOf ExecutePrint, AddressOf CanExecutePrint)
            PrintStockIssueCommand = New RelayCommand(AddressOf ExecutePrintStockIssue, AddressOf CanExecutePrint)
            UnpostInvoiceCommand = New RelayCommand(AddressOf ExecuteUnpostInvoice, AddressOf CanExecuteUnpostInvoice)
            DeleteInvoiceCommand = New RelayCommand(AddressOf ExecuteDeleteInvoice, AddressOf CanExecuteDeleteInvoice)
            ImportExcelCommand = New RelayCommand(AddressOf ExecuteImportExcel, AddressOf CanExecuteImportExcel)
            DownloadTemplateCommand = New RelayCommand(Sub(p) ExcelImporter.DownloadTemplate())
            SendPaymentLinkCommand = New RelayCommand(AddressOf ExecuteSendPaymentLink, AddressOf CanExecuteSendPaymentLink)
            CopyInvoiceCommand = New RelayCommand(AddressOf ExecuteCopyInvoice, AddressOf CanExecuteCopyInvoice)
            OpenDeliveryCardCommand = New RelayCommand(AddressOf ExecuteOpenDeliveryCard, Function(p) IsTempOrderDeliveryMode AndAlso CurrentInvoice IsNot Nothing)
            SaveDeliveryCardCommand = New RelayCommand(AddressOf ExecuteSaveDeliveryCard)
            ClearDeliveryCardCommand = New RelayCommand(AddressOf ExecuteClearDeliveryCard, Function(p) IsEditAllowed)
            CloseDeliveryCardCommand = New RelayCommand(Sub(p) IsDeliveryEditorOpen = False)
            SetDeliveryDateTodayCommand = New RelayCommand(Sub(p) DraftTempDeliveryDateText = DateTime.Today.ToString("dd/MM/yyyy"))
            SetDeliveryDateTomorrowCommand = New RelayCommand(Sub(p) DraftTempDeliveryDateText = DateTime.Today.AddDays(1).ToString("dd/MM/yyyy"))
            SetDeliveryTimeSlotCommand = New RelayCommand(Sub(p) If p IsNot Nothing Then DraftTempDeliveryTime = p.ToString())

            ' Pagination Commands
            InitializeInvoiceDetailsBase()
            LoadHistoryCommand = New RelayCommand(AddressOf ExecuteLoadHistory)
            NextHistoryPageCommand = New RelayCommand(Sub() HistoryPage += 1, Function() CanGoNextHistory)
            PrevHistoryPageCommand = New RelayCommand(Sub() HistoryPage -= 1, Function() CanGoPrevHistory)

            LoadLookups()
            LoadPermissions("Sales")
            Try
                Dim compInfo = New Services.SettingsService().GetCompanyInfo()
                Dim isCopyEnabled = (compInfo IsNot Nothing AndAlso compInfo.EnableInvoiceCopy)
                If Services.Session.CurrentUser IsNot Nothing Then
                    Dim permSvc As New Services.PermissionService()
                    Dim dashPerm = permSvc.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "InvoiceDashboard")
                    _canDeleteFromDashboard = (dashPerm IsNot Nothing AndAlso dashPerm.CanDelete)
                    Dim copyPerm = permSvc.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "SalesCopy")
                    _canCopySalesInvoice = Services.PermissionService.CanCopyDocument(isCopyEnabled, copyPerm, CurrentPermissions)
                Else
                    _canCopySalesInvoice = False
                End If
            Catch
                _canCopySalesInvoice = False
            End Try
            NotifyActionButtonStates()
            ExecuteNew(Nothing)
        End Sub

        Private Sub LoadLookups()
            Try
                Dim settingsSvc As New Vegtablity.Services.SettingsService()
                Dim compInfo = settingsSvc.GetCompanyInfo()
                RefreshDeliveryModeSetting(compInfo)
                Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)

                Dim partnerList As System.Collections.Generic.List(Of Partner)
                If isUnified Then
                    partnerList = _partnerService.SearchAllPartners("")
                Else
                    partnerList = _partnerService.GetAllPartners("Customer")
                End If

                AllPartners = New List(Of Partner)(partnerList)
                FilteredPartners = New ObservableCollection(Of Partner)(partnerList)
                OnPropertyChanged(NameOf(FilteredPartners))

                Dim warehouseList = _warehouseService.GetAllWarehouses()
                Warehouses = New ObservableCollection(Of Warehouse)(warehouseList)
                OnPropertyChanged(NameOf(Warehouses))
                FilteredWarehouses = New ObservableCollection(Of Warehouse)(warehouseList)
                OnPropertyChanged(NameOf(FilteredWarehouses))

                Dim cashList = _accountingService.GetCashAccounts(includePaymentGateways:=True)
                CashAccounts = New ObservableCollection(Of Account)(cashList)
                OnPropertyChanged(NameOf(CashAccounts))

                Dim productList = _productService.GetProductsForSales()
                Products.Clear()
                For Each p In productList
                    Products.Add(p)
                Next

                Try
                    Dim intSvc As New Vegtablity.Services.Integrations.IntegrationManagerService()
                    _configuredGateways = intSvc.GetProviders(onlyEnabled:=True) _
                        .Where(Function(p) p.IsPaymentGateway AndAlso (p.IsConfigured OrElse p.IsConnectionVerified)) _
                        .ToList()
                Catch
                    _configuredGateways = New List(Of Models.Integrations.IntegrationProviderConfig)()
                End Try
                OnPropertyChanged(NameOf(IsPaymentGatewaySelected))
                OnPropertyChanged(NameOf(IsPaymentGatewayAvailable))
                NotifyActionButtonStates()
            Catch ex As Exception
                ' Log
            End Try
        End Sub

        Private Sub OnInvoicePropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(InvoiceHeader.IsPosted) Then
                OnPropertyChanged(NameOf(IsCanChangeHistoryPage))
            End If
            If e.PropertyName = NameOf(InvoiceHeader.PaidAmount) Then
                ' Clear payment account if amount becomes 0 (unless resetting PaidAmount during gateway save)
                If Not _isResettingGatewayPaidAmount AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.PaidAmount = 0 Then
                    CurrentInvoice.PaymentAccountID = Nothing
                End If
            End If
            If e.PropertyName = NameOf(InvoiceHeader.WarehouseID) Then
                ' Revalidate stock for all items if warehouse changes
                ValidateStockForAllItems()
            End If
            NotifyActionButtonStates()
        End Sub



        Public Property HistoryPage As Integer
            Get
                Return _historyPage
            End Get
            Set(value As Integer)
                If value < 1 Then value = 1
                SetProperty(_historyPage, value)
                UpdateHistoryPagination()
            End Set
        End Property

        Public ReadOnly Property HistoryPageLabel As String
            Get
                Dim totalPages = Math.Max(1, CInt(Math.Ceiling(_historyTotalCount / _historyPageSize)))
                Return $"صفحة {HistoryPage} من {totalPages}"
            End Get
        End Property

        Public ReadOnly Property CanGoNextHistory As Boolean
            Get
                Dim totalPages = Math.Max(1, CInt(Math.Ceiling(_historyTotalCount / _historyPageSize)))
                Return HistoryPage < totalPages
            End Get
        End Property

        Public ReadOnly Property CanGoPrevHistory As Boolean
            Get
                Return HistoryPage > 1
            End Get
        End Property

        Public ReadOnly Property IsCanChangeHistoryPage As Boolean
            Get
                Return True
            End Get
        End Property

        Private Sub UpdateHistoryPagination()
            Dim paged = _invoiceService.GetInvoicesPaged(HistoryPage, _historyPageSize, "Sales")
            _historyTotalCount = paged.TotalCount
            InvoicesHistory = New ObservableCollection(Of InvoiceHeader)(paged.Data)
            OnPropertyChanged(NameOf(InvoicesHistory))
            OnPropertyChanged(NameOf(HistoryPageLabel))
            OnPropertyChanged(NameOf(CanGoNextHistory))
            OnPropertyChanged(NameOf(CanGoPrevHistory))
        End Sub



        Private Sub ExecuteNew(parameter As Object)
            RefreshDeliveryModeSetting()
            IsDeliveryEditorOpen = False
            ResetDetailsState()
            CurrentInvoice = New InvoiceHeader() With {
                .InvType = "Sales",
                .InvDate = DateTime.Now,
                .CreatedAt = DateTime.Now,
                .ReferenceNo = Nothing,
                .Discount = 0,
                .PaidAmount = 0,
                .ShiftID = Nothing,
                .DeviceName = SafeMachineName(),
                .ClientRequestId = Guid.NewGuid().ToString("N"),
                .TempCustomerName = Nothing,
                .TempPhone = Nothing,
                .TempAddress = Nothing,
                .TempDeliveryDate = Nothing,
                .TempDeliveryTime = Nothing,
                .ClearDeliveryInfo = False,
                .Details = New ObservableCollection(Of InvoiceDetail)()
            }
            If Warehouses.Any() Then
                CurrentInvoice.WarehouseID = Warehouses.First().WarehouseID
            End If

            ' Automatically add an empty row for the new invoice
            ExecuteAddItem(Nothing)

            ' أبلغ الـ View بمسح الشريك وتحديث التاريخ
            SyncDateText()
            RaiseEvent InvoiceLoaded(Nothing, Nothing)
        End Sub

        ''' <summary>Load an existing invoice by ID (called from Invoice Dashboard)</summary>
        Public Sub LoadInvoice(invID As Integer)
            Try
                RefreshDeliveryModeSetting()
                IsDeliveryEditorOpen = False
                Dim loaded = _invoiceService.LoadInvoiceForEdit(invID)
                If loaded IsNot Nothing Then
                    ResetDetailsState()
                    ' Move all loaded details to in-memory list
                    For Each d In loaded.Details
                        AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                        _allInvoiceDetails.Add(d)
                    Next
                    ' Replace Details with an empty observable (UpdateDetailsPagination will populate it)
                    loaded.Details = New ObservableCollection(Of InvoiceDetail)()
                    loaded.ClearDeliveryInfo = False
                    CurrentInvoice = loaded

                    If Not CurrentInvoice.IsPosted AndAlso _allInvoiceDetails.Count = 0 Then
                        ExecuteAddItem(Nothing)
                    Else
                        UpdateDetailsPagination()
                    End If

                    ' أبلغ الـ View بتحديث التاريخ واسم الشريك
                    SyncDateText()
                    RaiseEvent InvoiceLoaded(CurrentInvoice.PartnerID, CurrentInvoice.PartnerName)
                Else
                    Errors.SnapMessageService.ShowWarning($"عذراً، تعذر العثور على الفاتورة رقم {invID} أو بياناتها ناقصة.", "خطأ في التحميل")
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "خطأ أثناء تحميل الفاتورة")
            End Try
        End Sub

        Private Function CanExecuteSave(parameter As Object) As Boolean
            If _isSaving Then Return False
            If CurrentInvoice Is Nothing OrElse CurrentInvoice.IsPosted Then Return False
            ' Permission Check
            If CurrentInvoice.InvID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
            If CurrentInvoice.InvID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False

            If Not CurrentInvoice.PartnerID.HasValue Then Return False
            If Not CurrentInvoice.WarehouseID.HasValue Then Return False

            ' Must have at least one valid product identified
            If Not _allInvoiceDetails.Any(Function(d) d.ProductID > 0) Then Return False

            If CurrentInvoice.PaidAmount > 0 AndAlso Not CurrentInvoice.PaymentAccountID.HasValue Then Return False

            Return True
        End Function

        Private _lastSavedFingerprint As String = String.Empty
        Private _lastSavedUtc As DateTime = DateTime.MinValue

        Private Sub ExecuteSave(parameter As Object)
            If _isSaving Then Return
            _isSaving = True
            OnPropertyChanged(NameOf(IsSaving))
            NotifyActionButtonStates()
            Try
                ' Identify valid rows (those with a ProductID) and empty rows to be ignored
                Dim validDetails = _allInvoiceDetails.Where(Function(d) d.ProductID > 0).ToList()
                Dim emptyRows = _allInvoiceDetails.Where(Function(d) d.ProductID = 0).ToList()

                If validDetails.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning("يجب إضافة صنف واحد على الأقل (يحتوي على كود صنف) لحفظ الفاتورة.", "تحذير")
                    Return
                End If

                ' ── مراجعة الكميات والأسعار الصفرية قبل الحفظ ──
                If Not ValidateInvoiceItemsBeforeSave(validDetails, isSalesInvoice:=True) Then
                    Return
                End If

                ' Build the details collection for the service with CURRENTLY VALID items only
                CurrentInvoice.Details = New ObservableCollection(Of InvoiceDetail)(validDetails)
                RecalculateTotals()

                ' ── فحص حدود القيم المالية (الخصم والمدفوع) لمنع أخطاء الإدخال ──
                Dim boundsErr = ValidateFinancialBounds(CurrentInvoice)
                If Not String.IsNullOrEmpty(boundsErr) Then
                    Errors.SnapMessageService.ShowWarning(boundsErr, "تحقق من القيم المالية")
                    Return
                End If

                ' ── تنبيه تكرار نفس الصنف داخل الفاتورة ──
                Dim dupNames = FindDuplicateProductNames(validDetails)
                If dupNames.Count > 0 Then
                    Dim dupMsg = "تنبيه: تم إدخال نفس الصنف في أكثر من سطر داخل الفاتورة:" & vbCrLf &
                                 String.Join(vbCrLf, dupNames.Select(Function(n) "  • " & n)) & vbCrLf & vbCrLf &
                                 "هل تريد المتابعة والحفظ أم مراجعة الأصناف؟"
                    If Not Errors.SnapMessageService.Confirm(dupMsg, "فحص تكرار الأصناف", Errors.SnapConfirmIntent.WarningAction, "نعم، متابعة والحفظ", "مراجعة") Then
                        Return
                    End If
                End If

                ' ── حماية من التكرار المتتالي العرضي لنفس الفاتورة خلال 45 ثانية ──
                Dim currentFingerprint = ComputeInvoiceFingerprint(CurrentInvoice, validDetails)
                If CurrentInvoice.InvID = 0 AndAlso
                   Not String.IsNullOrEmpty(_lastSavedFingerprint) AndAlso
                   String.Equals(currentFingerprint, _lastSavedFingerprint, StringComparison.Ordinal) AndAlso
                   (DateTime.UtcNow - _lastSavedUtc).TotalSeconds <= 45 Then
                    If Not Errors.SnapMessageService.Confirm(
                        "تنبيه حماية من التكرار: بيانات هذه الفاتورة مطابقة تماماً لآخر فاتورة تم حفظها قبل قليل." & vbCrLf & "هل تريد حفظها كفاتورة جديدة على أي حال؟",
                        "تأكيد منع التكرار", Errors.SnapConfirmIntent.WarningAction, "نعم، حفظ كفاتورة جديدة", "إلغاء ومراجعة") Then
                        Return
                    End If
                End If

                ' Validate Stock (soft warning)
                If Not ValidateStockForAllItems() Then
                    If Not Errors.SnapMessageService.Confirm(Errors.SystemMessages.Invoices.OverStockDraftConfirm, Errors.SystemMessages.Invoices.OverStockTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.Invoices.OverStockDraftBtn, Errors.SystemMessages.Common.BtnCancel) Then
                        UpdateDetailsPagination()
                        Return
                    End If
                End If

                If Services.Session.CurrentUser IsNot Nothing Then
                    CurrentInvoice.UserID = Services.Session.CurrentUser.UserID
                End If
                If String.IsNullOrWhiteSpace(CurrentInvoice.DeviceName) Then
                    CurrentInvoice.DeviceName = SafeMachineName()
                End If
                If CurrentInvoice.InvID = 0 AndAlso String.IsNullOrWhiteSpace(CurrentInvoice.ClientRequestId) Then
                    CurrentInvoice.ClientRequestId = Guid.NewGuid().ToString("N")
                End If

                ' منع ازدواجية قيد التحصيل للبوابات الإلكترونية:
                _lastGatewayLinkTargetAmount = 0D
                _lastSavedViaGateway = False
                If CurrentInvoice.PaidAmount > 0D AndAlso CurrentInvoice.PaymentAccountID.HasValue Then
                    If IsPaymentGatewayAccount(CurrentInvoice.PaymentAccountID.Value) Then
                        _lastGatewayLinkTargetAmount = CurrentInvoice.PaidAmount
                        _lastSavedViaGateway = True
                        _isResettingGatewayPaidAmount = True
                        Try
                            CurrentInvoice.PaidAmount = 0D
                            CurrentInvoice.Remainder = CurrentInvoice.NetAmount
                        Finally
                            _isResettingGatewayPaidAmount = False
                        End Try
                    End If
                End If

                ' Execute Atomic Save (with TempOrderInfo delivery linkage when temp_order is active)
                Dim isEditWithDelivery = (CurrentInvoice.InvID > 0 AndAlso IsTempOrderDeliveryMode)
                Dim invId = If(isEditWithDelivery,
                               _invoiceService.UpdateInvoiceWithDelivery(CurrentInvoice),
                               _invoiceService.SaveInvoice(CurrentInvoice))

                ' Cleanup: Automatically remove ignored/empty rows from the grid AFTER successful save
                For Each row In emptyRows
                    RemoveHandler row.PropertyChanged, AddressOf OnDetailPropertyChanged
                    _allInvoiceDetails.Remove(row)
                Next

                If CurrentInvoice.InvID = 0 Then
                    CurrentInvoice.InvID = invId
                    Dim freshInvoice = _invoiceService.GetInvoiceByID(invId)
                    If freshInvoice IsNot Nothing Then
                        CurrentInvoice.ReferenceNo = freshInvoice.ReferenceNo
                        CurrentInvoice.CreatedAt = freshInvoice.CreatedAt
                        CurrentInvoice.DeviceName = freshInvoice.DeviceName
                        CurrentInvoice.ShiftID = freshInvoice.ShiftID
                    End If
                End If
                CurrentInvoice.ClearDeliveryInfo = False
                _lastSavedFingerprint = currentFingerprint
                _lastSavedUtc = DateTime.UtcNow

                UpdateDetailsPagination()
                NotifyActionButtonStates()
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.SaveSuccess)

                ' فحص تلقائي لبوابات الدفع الإلكتروني فقط عند اختيار المستخدم لإحدى بوابات الدفع المضافة
                CheckAndPromptPaymentLinkAfterSave()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.SaveError)
            Finally
                _isSaving = False
                OnPropertyChanged(NameOf(IsSaving))
                NotifyActionButtonStates()
            End Try
        End Sub

        Private Function CanExecuteSendPaymentLink(parameter As Object) As Boolean
            Return IsPaymentGatewaySelected AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.InvID > 0 AndAlso CurrentInvoice.NetAmount > 0D
        End Function

        Private Sub ExecuteSendPaymentLink(parameter As Object)
            If Not IsPaymentGatewaySelected Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Invoices.SelectGatewayFirst, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If
            If CurrentInvoice Is Nothing OrElse CurrentInvoice.InvID <= 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Invoices.SaveBeforePaymentLink, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If
            OpenPaymentLinkDialog(isPaidViaGateway:=True)
        End Sub

        Private _lastGatewayLinkTargetAmount As Decimal = 0D
        Private _lastSavedViaGateway As Boolean = False

        Private Function IsPaymentGatewayAccount(accountId As Integer) As Boolean
            If accountId <= 0 Then Return False
            Try
                If _configuredGateways Is Nothing OrElse _configuredGateways.Count = 0 Then
                    Dim intSvc As New Vegtablity.Services.Integrations.IntegrationManagerService()
                    _configuredGateways = intSvc.GetProviders(onlyEnabled:=True) _
                        .Where(Function(p) p.IsPaymentGateway AndAlso (p.IsConfigured OrElse p.IsConnectionVerified)) _
                        .ToList()
                End If

                If _configuredGateways.Count = 0 Then Return False

                ' 1. تطابق مباشر مع الحساب المربوط بالبوابة في إعدادات الربط (LinkedAccountID)
                If _configuredGateways.Any(Function(g) g.LinkedAccountID.HasValue AndAlso g.LinkedAccountID.Value = accountId) Then
                    Return True
                End If

                ' 2. تطابق بالاسم فقط مع البوابات التي قام المستخدم بإضافتها وتفعيلها
                If CashAccounts IsNot Nothing Then
                    Dim selectedAcc = CashAccounts.FirstOrDefault(Function(a) a.AccountID = accountId)
                    If selectedAcc IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(selectedAcc.AccountName) Then
                        For Each gw In _configuredGateways
                            If (Not String.IsNullOrWhiteSpace(gw.ProviderCode) AndAlso selectedAcc.AccountName.IndexOf(gw.ProviderCode, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                               (Not String.IsNullOrWhiteSpace(gw.ProviderNameEn) AndAlso selectedAcc.AccountName.IndexOf(gw.ProviderNameEn, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                               (Not String.IsNullOrWhiteSpace(gw.ProviderNameAr) AndAlso selectedAcc.AccountName.IndexOf(gw.ProviderNameAr, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                               (Not String.IsNullOrWhiteSpace(gw.LinkedAccountName) AndAlso String.Equals(selectedAcc.AccountName.Trim(), gw.LinkedAccountName.Trim(), StringComparison.OrdinalIgnoreCase)) Then
                                Return True
                            End If
                        Next
                    End If
                End If
            Catch
            End Try
            Return False
        End Function

        Private Sub CheckAndPromptPaymentLinkAfterSave()
            Try
                If CurrentInvoice Is Nothing OrElse CurrentInvoice.InvID <= 0 OrElse CurrentInvoice.NetAmount <= 0D Then Return

                ' يظهر نافذة إرسال رابط الدفع حصراً عندما يختار المستخدم إحدى بوابات الدفع الإلكتروني المضافة
                If IsPaymentGatewaySelected AndAlso (_lastSavedViaGateway OrElse CurrentInvoice.PaidAmount > 0D OrElse CurrentInvoice.PaymentAccountID.HasValue) Then
                    OpenPaymentLinkDialog(isPaidViaGateway:=True)
                End If
            Catch
            End Try
        End Sub

        Private Sub OpenPaymentLinkDialog(isPaidViaGateway As Boolean)
            Try
                Dim partnerObj As Partner = Nothing
                If CurrentInvoice.PartnerID.HasValue AndAlso AllPartners IsNot Nothing Then
                    partnerObj = AllPartners.FirstOrDefault(Function(p) p.PartnerID = CurrentInvoice.PartnerID.Value)
                End If

                Dim custName As String = If(partnerObj IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(partnerObj.PartnerName),
                                            partnerObj.PartnerName,
                                            If(Not String.IsNullOrWhiteSpace(CurrentInvoice.PartnerName), CurrentInvoice.PartnerName, "عميل نقدي"))
                Dim custPhone As String = If(partnerObj IsNot Nothing, partnerObj.Phone, "")
                Dim targetAmount As Decimal = If(isPaidViaGateway AndAlso _lastGatewayLinkTargetAmount > 0D,
                                                 _lastGatewayLinkTargetAmount,
                                                 If(isPaidViaGateway AndAlso CurrentInvoice.PaidAmount > 0D,
                                                    CurrentInvoice.PaidAmount,
                                                    If(CurrentInvoice.Remainder > 0D, CurrentInvoice.Remainder, CurrentInvoice.NetAmount)))

                Dim dlg As New Views.Integrations.SendPaymentLinkDialog(
                    invId:=CurrentInvoice.InvID,
                    partnerId:=CurrentInvoice.PartnerID,
                    customerName:=custName,
                    customerPhone:=custPhone,
                    amount:=targetAmount,
                    isPaidViaGateway:=isPaidViaGateway,
                    preferredAccountId:=CurrentInvoice.PaymentAccountID
                )
                Try
                    If System.Windows.Application.Current IsNot Nothing Then
                        Dim activeWin = System.Windows.Application.Current.Windows.OfType(Of System.Windows.Window)().FirstOrDefault(Function(w) w IsNot dlg AndAlso w.IsLoaded AndAlso w.IsVisible)
                        If activeWin IsNot Nothing Then
                            dlg.Owner = activeWin
                            dlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner
                        End If
                    End If
                Catch
                    dlg.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterScreen
                End Try
                dlg.ShowDialog()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر فتح نافذة رابط الدفع الإلكتروني", "SalesInvoiceViewModel.OpenPaymentLinkDialog")
            End Try
        End Sub

        Private Function CanExecutePost(parameter As Object) As Boolean
            If Not CurrentPermissions.CanEdit Then Return False
            If CurrentInvoice Is Nothing OrElse CurrentInvoice.IsPosted Then Return False
            If CurrentInvoice.InvID = 0 Then Return False ' Must be saved first
            Return True
        End Function

        Private Sub ExecutePost(parameter As Object)
            ' Stock Warning: Notify user but allow posting to continue
            If Not ValidateStockForAllItems() Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.PostOverStockNotice)
            End If

            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Invoices.SalesPostConfirmMessage, Errors.SystemMessages.Invoices.PostConfirmTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.Invoices.PostConfirmBtn, Errors.SystemMessages.Common.BtnCancel) Then
                Try
                    Dim userID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 0)
                    _invoiceService.PostInvoice(CurrentInvoice.InvID, userID)

                    ' Reload To Refresh UI state (IsPosted, JournalEntries, etc.)
                    LoadInvoice(CurrentInvoice.InvID)

                    RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.PostSuccess)
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.PostError)
                End Try
            End If
        End Sub

        Private Function CanExecuteUnpostInvoice(parameter As Object) As Boolean
            If Not CurrentPermissions.CanEdit Then Return False
            Return CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.IsPosted AndAlso CurrentInvoice.InvID > 0
        End Function

        Private Sub ExecuteUnpostInvoice(parameter As Object)
            If Not Errors.SnapMessageService.Confirm(
                Errors.SystemMessages.Invoices.SalesUnpostConfirmMessage,
                Errors.SystemMessages.Invoices.UnpostConfirmTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.Invoices.UnpostConfirmBtn, Errors.SystemMessages.Common.BtnBack) Then Return

            Try
                Dim userID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 0)
                _invoiceService.UnpostInvoice(CurrentInvoice.InvID, userID)
                ' أعد تحميل الفاتورة كمسودة قابلة للتعديل
                LoadInvoice(CurrentInvoice.InvID)
                NotifyActionButtonStates()
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.UnpostSuccess)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.UnpostError)
            End Try
        End Sub

        Private Function CanExecuteCopyInvoice(parameter As Object) As Boolean
            Return CanShowCopyButton
        End Function

        Private Sub ExecuteCopyInvoice(parameter As Object)
            CopyCurrentInvoiceAsNew()
        End Sub

        ''' <summary>تحويل فاتورة المبيعات المفتوحة في الذاكرة إلى فاتورة جديدة دون المساس بالفاتورة الأصلية</summary>
        Public Sub CopyCurrentInvoiceAsNew()
            If Not CanShowCopyButton Then
                Helpers.SnackbarService.ShowWarning("ميزة نسخ فواتير المبيعات غير مفعّلة في الإعدادات أو ليست ضمن صلاحياتك.")
                Return
            End If

            Dim sourceInvId = CurrentInvoice.InvID
            PrepareCopiedInvoiceInMemory(CurrentInvoice, sourceInvId, SafeMachineName(), isSales:=True)
            _lastSavedFingerprint = String.Empty
            _lastSavedUtc = DateTime.MinValue
            IsDeliveryEditorOpen = False
            RecalculateTotals()
            SyncDateText()
            UpdateDetailsPagination()
            NotifyActionButtonStates()
            RaiseEvent InvoiceLoaded(CurrentInvoice.PartnerID, CurrentInvoice.PartnerName)
            Helpers.SnackbarService.ShowSuccess($"تم تجهيز نسخة جديدة من فاتورة المبيعات رقم #{sourceInvId} — راجع البيانات ثم اضغط حفظ.")
        End Sub

        Private Function CanExecuteDeleteInvoice(parameter As Object) As Boolean
            Return CanShowDeleteButton
        End Function

        Private Sub ExecuteDeleteInvoice(parameter As Object)
            If Not CanShowDeleteButton Then Return

            If Not Errors.SnapMessageService.Confirm(
                Errors.SystemMessages.Invoices.ConfirmDeleteSalesInvoice(CurrentInvoice.InvID),
                Errors.SystemMessages.Invoices.DeleteConfirmTitle,
                Errors.SnapConfirmIntent.DangerDelete, Errors.SystemMessages.Invoices.DeleteConfirmBtn, Errors.SystemMessages.Common.BtnCancel) Then Return

            Try
                Dim userID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 0)
                _invoiceService.DeleteInvoice(CurrentInvoice.InvID, userID)
                ExecuteNew(Nothing)
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.DeleteSuccess)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.DeleteError)
            End Try
        End Sub

        Private Function CanExecutePrint(parameter As Object) As Boolean
            If Not CurrentPermissions.CanPrint Then Return False
            If CurrentInvoice Is Nothing OrElse CurrentInvoice.InvID = 0 Then Return False
            Return True
        End Function

        Private Function CanExecuteImportExcel(parameter As Object) As Boolean
            Return IsEditAllowed AndAlso CurrentInvoice IsNot Nothing
        End Function

        Private Sub ExecuteImportExcel(parameter As Object)
            Try
                Dim importedRows = ExcelImporter.ReadExcelRows()
                If importedRows Is Nothing OrElse importedRows.Count = 0 Then
                    Return
                End If

                ' جلب كافة الأصناف من قاعدة البيانات عبر الـ SPs المعتمدة في الإدخال اليدوي (دون التأثر بالصفحات)
                Dim salesProducts = _productService.GetProductsForSales()
                Dim allDbProducts As List(Of Product) = Nothing

                Dim unknownRows As New List(Of ImportedRow)()
                Dim newDetails As New List(Of InvoiceDetail)()
                Dim partnerID = If(CurrentInvoice.PartnerID, 0)

                For Each row In importedRows
                    Dim cleanBarcode = If(row.Barcode, "").Trim()
                    Dim cleanName = If(row.ProductName, "").Trim()
                    If String.IsNullOrWhiteSpace(cleanBarcode) AndAlso String.IsNullOrWhiteSpace(cleanName) Then Continue For

                    Dim matched As Product = Nothing

                    ' 1. البحث بالباركود في قائمة أصناف المبيعات المحملة من sp_Product_GetForSales
                    If Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                        matched = salesProducts.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.Trim().Equals(cleanBarcode, StringComparison.OrdinalIgnoreCase))
                    End If

                    ' 2. البحث بالباركود مباشرة عبر sp_Product_GetByBarcode (نفس إجراء الإدخال اليدوي للباركود)
                    If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                        matched = _productService.GetProductByBarcode(cleanBarcode)
                    End If

                    ' 3. البحث باسم الصنف في قائمة أصناف المبيعات
                    If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                        matched = salesProducts.FirstOrDefault(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)) OrElse
                                                                           (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
                    End If

                    ' 4. فحص شامل في كل أصناف قاعدة البيانات sp_Product_GetAll (لضمان عدم اعتبار صنف موجود كغير معروف بسبب ProductionMode)
                    If matched Is Nothing Then
                        If allDbProducts Is Nothing Then
                            allDbProducts = _productService.GetAllProducts()
                        End If
                        If Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                            matched = allDbProducts.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.Trim().Equals(cleanBarcode, StringComparison.OrdinalIgnoreCase))
                        End If
                        If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                            matched = allDbProducts.FirstOrDefault(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)) OrElse
                                                                               (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
                        End If
                    End If

                    Dim detail As New InvoiceDetail() With {
                        .Barcode = cleanBarcode,
                        .Quantity = row.Quantity,
                        .UnitPrice = row.UnitPrice,
                        .TotalPrice = row.Quantity * row.UnitPrice
                    }

                    If matched IsNot Nothing AndAlso matched.ProductID > 0 Then
                        ' التأكد من وجود الصنف في قائمة Products الخاصة بالواجهة ليظهر في الـ Dropdown
                        If Not Products.Any(Function(p) p.ProductID = matched.ProductID) Then
                            Products.Add(matched)
                        End If

                        detail.ProductID = matched.ProductID
                        detail.Barcode = If(Not String.IsNullOrWhiteSpace(matched.Barcode), matched.Barcode, cleanBarcode)
                        detail.ProductName = matched.ProductName
                        detail.ProductNameEn = matched.ProductNameEn
                        detail.UnitName = matched.UnitName

                        ' تحديد التكلفة بنفس منطق الإدخال اليدوي
                        If CurrentInvoice.WarehouseID.HasValue AndAlso CurrentInvoice.WarehouseID.Value > 0 Then
                            Dim avgCost = _inventoryService.GetAvgCostByProduct(matched.ProductID, CurrentInvoice.WarehouseID.Value)
                            detail.CostPrice = If(avgCost > 0, avgCost, matched.PurchasePrice)
                        Else
                            detail.CostPrice = matched.PurchasePrice
                        End If

                        ' منطق التسعير: سعر ملف Excel (إن وجد) > عرض السعر الفعال للعميل > سعر البيع الافتراضي
                        If detail.UnitPrice = 0 Then
                            Dim quotedPrice As Decimal? = Nothing
                            If partnerID > 0 Then
                                quotedPrice = _quoteService.GetActiveQuotePrice(partnerID, matched.ProductID)
                            End If
                            detail.UnitPrice = If(quotedPrice.HasValue AndAlso quotedPrice.Value > 0, quotedPrice.Value, matched.SalePrice)
                        End If

                        detail.CalculateTotal()
                        detail.IsUnknown = False
                    Else
                        detail.ProductName = cleanName
                        detail.IsUnknown = True
                        unknownRows.Add(row)
                    End If

                    newDetails.Add(detail)
                Next

                ' إزالة السطر الفارغ الافتراضي إن كانت الفاتورة جديدة قبل إضافة الأصناف المستوردة
                Dim emptyPlaceholder = _allInvoiceDetails.Where(Function(d) d.ProductID = 0 AndAlso Not d.IsUnknown AndAlso String.IsNullOrWhiteSpace(d.Barcode) AndAlso String.IsNullOrWhiteSpace(d.ProductName)).ToList()
                For Each ep In emptyPlaceholder
                    RemoveHandler ep.PropertyChanged, AddressOf OnDetailPropertyChanged
                    _allInvoiceDetails.Remove(ep)
                Next

                ' Add all to grid
                For Each d In newDetails
                    AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                    _allInvoiceDetails.Add(d)
                Next

                If unknownRows.Count > 0 Then
                    Dim dlg As New Views.UnknownProductsDialog(unknownRows)
                    If dlg.ShowDialog() = True AndAlso dlg.Approved Then
                        ' Auto-add
                        Dim invService As New Services.InventoryService()
                        For Each row In unknownRows
                            Dim newId = invService.QuickAddProduct(row.Barcode, row.ProductName, 0, row.UnitPrice)

                            ' Link in grid
                            Dim matchingDetails = _allInvoiceDetails.Where(Function(d) d.IsUnknown AndAlso d.Barcode = row.Barcode AndAlso d.ProductName = row.ProductName).ToList()
                            For Each d In matchingDetails
                                d.ProductID = newId
                                d.IsUnknown = False
                            Next
                        Next
                        ' Refresh products
                        LoadLookups()
                    Else
                        ' Remove unknown rows
                        Dim rowsToRemove = _allInvoiceDetails.Where(Function(d) d.IsUnknown).ToList()
                        For Each r In rowsToRemove
                            RemoveHandler r.PropertyChanged, AddressOf OnDetailPropertyChanged
                            _allInvoiceDetails.Remove(r)
                        Next
                    End If
                End If

                _detailsPage = Math.Max(0, DetailsTotalPages - 1)
                UpdateDetailsPagination()
                RecalculateTotals()

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.ImportError)
            End Try
        End Sub

        Private Sub ExecutePrint(parameter As Object)
            PrintCurrentInvoice(isStockIssue:=False)
        End Sub

        Private Sub ExecutePrintStockIssue(parameter As Object)
            PrintCurrentInvoice(isStockIssue:=True)
        End Sub

        Private Sub PrintCurrentInvoice(isStockIssue As Boolean)
            Try
                Dim printed As Boolean = If(isStockIssue,
                    StockIssuePrinter.PrintByInvoiceId(CurrentInvoice.InvID, _invoiceService),
                    InvoicePrinter.PrintInvoiceById(CurrentInvoice.InvID, _invoiceService))

                If Not printed Then
                    RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.SaveBeforePrint)
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.PrintPrepError)
            End Try
        End Sub

        Private Function ValidateStockForAllItems() As Boolean
            If CurrentInvoice Is Nothing Then Return True
            If Not CurrentInvoice.WarehouseID.HasValue Then Return True

            Dim isAllValid As Boolean = True
            For Each detail In _allInvoiceDetails
                If detail.ProductID > 0 Then
                    Dim availableQty = _inventoryService.GetStockByProduct(detail.ProductID, CurrentInvoice.WarehouseID.Value)
                    If detail.Quantity > availableQty Then
                        isAllValid = False
                    End If
                End If
            Next
            Return isAllValid
        End Function

        ''' <summary>
        ''' فحص مراجعة الأصناف قبل الحفظ (الكميات الصفرية والأسعار الصفرية)
        ''' </summary>
        Private Function ValidateInvoiceItemsBeforeSave(validDetails As List(Of InvoiceDetail), isSalesInvoice As Boolean) As Boolean
            Dim zeroQtyItems As New System.Collections.Generic.List(Of String)()
            Dim zeroPriceItems As New System.Collections.Generic.List(Of String)()

            For i As Integer = 0 To validDetails.Count - 1
                Dim detailItem = validDetails(i)
                Dim rowNum = i + 1
                Dim pName = If(Not String.IsNullOrWhiteSpace(detailItem.ProductName), detailItem.ProductName, "صنف بدون اسم")

                If detailItem.Quantity <= 0 Then
                    zeroQtyItems.Add($"  • الصف رقم [{rowNum}]: {pName} (الكمية = {detailItem.Quantity:0.##})")
                End If

                If detailItem.UnitPrice <= 0 Then
                    Dim priceLabel As String = If(isSalesInvoice, "سعر البيع", "سعر الشراء")
                    zeroPriceItems.Add($"  • الصف رقم [{rowNum}]: {pName} ({priceLabel} = {detailItem.UnitPrice:0.###})")
                End If
            Next

            If zeroQtyItems.Count > 0 OrElse zeroPriceItems.Count > 0 Then
                Dim msgParts As New System.Collections.Generic.List(Of String)()

                If zeroQtyItems.Count > 0 Then
                    msgParts.Add("⚠️ توجد أصناف بدون كمية (الكمية = 0) في الفاتورة:" & vbCrLf & String.Join(vbCrLf, zeroQtyItems))
                End If

                If zeroPriceItems.Count > 0 Then
                    Dim priceSectionTitle As String = If(isSalesInvoice, "⚠️ توجد أصناف بدون سعر (سعر البيع = 0) في الفاتورة:", "⚠️ توجد أصناف بدون سعر (سعر الشراء = 0) في الفاتورة:")
                    msgParts.Add(priceSectionTitle & vbCrLf & String.Join(vbCrLf, zeroPriceItems))
                End If

                Dim warningMsg As String = String.Join(vbCrLf & vbCrLf & "──────────────────────────────────" & vbCrLf & vbCrLf, msgParts) & _
                                           vbCrLf & vbCrLf & "هل تريد الاستمرار والحفظ على أي حال؟"

                If Not Errors.SnapMessageService.Confirm(warningMsg, "تنبيه قبل حفظ الفاتورة", Errors.SnapConfirmIntent.WarningAction, "نعم، استمرار وحفظ", "مراجعة") Then
                    Return False
                End If
            End If

            Return True
        End Function

        Private Function CanExecuteAddItem(parameter As Object) As Boolean
            Return IsEditAllowed
        End Function

        Private Sub ExecuteAddItem(parameter As Object)
            Dim newItem = New InvoiceDetail() With {.Quantity = 1, .UnitPrice = 0}
            AddHandler newItem.PropertyChanged, AddressOf OnDetailPropertyChanged
            AppendDetailItemAndNavigate(newItem)
            RecalculateTotals()
        End Sub

        Private Function CanExecuteRemoveItem(parameter As Object) As Boolean
            Dim item = TryCast(parameter, InvoiceDetail)
            Return IsEditAllowed AndAlso item IsNot Nothing
        End Function

        Private Sub ExecuteRemoveItem(parameter As Object)
            Dim item = TryCast(parameter, InvoiceDetail)
            If item IsNot Nothing Then
                RemoveHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
                RemoveDetailItemAndRefresh(item)
                RecalculateTotals()
            End If
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            Dim detail = CType(sender, InvoiceDetail)

            If e.PropertyName = NameOf(InvoiceDetail.ProductID) Then
                ' Auto-fill Price and reset Quantity based on Product Select for Sales
                ' Try to find product in current list OR in our global selection map
                Dim prod = Products.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)

                If prod IsNot Nothing Then

                    ' Keep existing quantity if already set, otherwise default to 1
                    If detail.Quantity <= 0 Then detail.Quantity = 1
                    detail.ProductName = prod.ProductName
                    detail.ProductNameEn = prod.ProductNameEn
                    detail.UnitName = prod.UnitName

                    ' Check for Custom Quoted Price First
                    Dim quotedPrice As Decimal? = Nothing
                    If CurrentInvoice.PartnerID.HasValue Then
                        quotedPrice = _quoteService.GetActiveQuotePrice(CurrentInvoice.PartnerID.Value, detail.ProductID)
                    End If

                    If quotedPrice.HasValue Then
                        detail.UnitPrice = quotedPrice.Value
                        RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.QuotePriceApplied(quotedPrice.Value, prod.ProductName))
                    Else
                        detail.UnitPrice = prod.SalePrice
                        ' Only warn if a customer is selected and no quote was found
                        If CurrentInvoice.PartnerID.HasValue Then
                            RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.QuotePriceMissingFallback(prod.ProductName))
                        End If
                    End If

                    ' Use weighted average cost from ProductStock for this warehouse;
                    ' fallback to static PurchasePrice if no stock record exists yet.
                    If CurrentInvoice.WarehouseID.HasValue AndAlso CurrentInvoice.WarehouseID.Value > 0 Then
                        Dim avgCost = _inventoryService.GetAvgCostByProduct(detail.ProductID, CurrentInvoice.WarehouseID.Value)
                        detail.CostPrice = If(avgCost > 0, avgCost, prod.PurchasePrice)
                    Else
                        detail.CostPrice = prod.PurchasePrice ' fallback: no warehouse selected yet
                    End If
                    detail.Barcode = prod.Barcode ' Sync Barcode
                End If
            End If

            If e.PropertyName = NameOf(InvoiceDetail.Quantity) OrElse e.PropertyName = NameOf(InvoiceDetail.UnitPrice) OrElse e.PropertyName = NameOf(InvoiceDetail.TotalPrice) Then
                RecalculateTotals()
            End If

            If e.PropertyName = NameOf(InvoiceDetail.Quantity) OrElse e.PropertyName = NameOf(InvoiceDetail.ProductID) Then
                If CurrentInvoice.WarehouseID.HasValue AndAlso detail.ProductID > 0 Then
                    Dim whId = CurrentInvoice.WarehouseID.Value
                    Dim pId = detail.ProductID
                    Dim requestedQty = detail.Quantity
                    Dim pName = If(Not String.IsNullOrEmpty(detail.ProductName), detail.ProductName, "الصنف")

                    ' فحص رصيد المخزون في الخلفية بدون تجميد الـ UI Thread
                    System.Threading.Tasks.Task.Run(Sub()
                        Try
                            Dim available = _inventoryService.GetStockByProduct(pId, whId)
                            If requestedQty > available Then
                                System.Windows.Application.Current?.Dispatcher?.BeginInvoke(New Action(Sub()
                                    RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.StockExceededNotice(pName, requestedQty, available))
                                End Sub))
                            End If
                        Catch
                            ' Non-blocking
                        End Try
                    End Sub)
                End If
            End If

            NotifyActionButtonStates()
        End Sub

        Private Sub RecalculateTotals()
            If CurrentInvoice Is Nothing Then Return

            Dim total As Decimal = 0
            For Each item In _allInvoiceDetails
                total += item.TotalPrice
            Next
            CurrentInvoice.TotalAmount = total
            NotifyActionButtonStates()
        End Sub

        Private Sub ExecuteLoadHistory(parameter As Object)
            HistoryPage = 1 ' This triggers UpdateHistoryPagination
        End Sub

    End Class
End Namespace
