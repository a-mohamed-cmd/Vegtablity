Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows.Data
Imports System.Windows.Input
Imports Vegtablity.Models
Imports Vegtablity.Reports
Imports Vegtablity.Services
Imports Vegtablity.Helpers
Imports System.Windows

Namespace ViewModels
    Public Class ReportsViewModel
        Inherits BaseViewModel

        Private ReadOnly _reportService As New ReportService()
        Private ReadOnly _warehouseService As New WarehouseService()
        Private ReadOnly _productService As New ProductService()
        Private ReadOnly _partnerService As New PartnerService()
        Private ReadOnly _settingsService As New SettingsService()

        Private ReadOnly _allWarehouses As New List(Of Warehouse)()
        Private ReadOnly _allProducts As New List(Of Product)()
        Private ReadOnly _allPartners As New List(Of Partner)()

        ' ViewModel مستقل لتقرير أعمار الديون للعملاء من واقع القيود المحاسبية (MVVM)
        Public ReadOnly Property JournalDebtAgingVM As New CustomerJournalDebtAgingViewModel()

        ' كلاسات التقارير المستقلة للمشتريات والتحويلات المخزنية
        Private ReadOnly _rawPurchasesDetailedReport As New RawPurchasesDetailedReport()
        Private ReadOnly _rawPurchasesSummaryReport As New RawPurchasesSummaryReport()
        Private ReadOnly _transfersDetailedReport As New WarehouseTransfersDetailedReport()
        Private ReadOnly _transfersByProductReport As New WarehouseTransfersByProductReport()
        Private ReadOnly _rawRecipeConsumptionReport As New RawRecipeConsumptionReport()

        Public Sub New()
            ' Default Dates to current month (date-only, without time component)
            SelectedStartDate = New DateTime(DateTime.Now.Year, DateTime.Now.Month, 1)
            SelectedEndDate = DateTime.Now.Date

            ' Initialize Collections
            ProductProfits = New ObservableCollection(Of ReportProductProfit)()
            InvoiceProfits = New ObservableCollection(Of ReportInvoiceProfit)()
            SalesSummary = New ObservableCollection(Of ReportSalesSummary)()
            TopCustomers = New ObservableCollection(Of ReportTopCustomer)()
            UnpaidInvoices = New ObservableCollection(Of ReportUnpaidInvoice)()
            InventoryValuation = New ObservableCollection(Of ReportInventoryValuation)()
            SlowMovingStock = New ObservableCollection(Of ReportSlowMovingStock)()
            StockMovement = New ObservableCollection(Of ReportStockMovement)()
            ExpenseAnalysis = New ObservableCollection(Of ReportExpenseAnalysis)()
            QuotationStatus = New ObservableCollection(Of ReportQuotationStatus)()

            ' Customer & Wastage & Warehouse & Purchase Reports
            CustomerSalesSummary = New ObservableCollection(Of ReportCustomerSalesSummary)()
            CustomerInvoicesDetail = New ObservableCollection(Of ReportCustomerInvoiceDetail)()
            CustomerProductSales = New ObservableCollection(Of ReportCustomerProductSale)()
            WastageReport = New ObservableCollection(Of ReportWastageItem)()
            WarehouseSales = New ObservableCollection(Of ReportWarehouseSales)()
            PurchaseInvoicesReport = New ObservableCollection(Of ReportPurchaseInvoice)()
            TempOrderDeliveryReport = New ObservableCollection(Of ReportTempOrderDelivery)()

            RefreshTempOrderVisibility()
            AddHandler SettingsService.CompanyInfoChanged, AddressOf OnCompanyInfoChanged

            ' Unified Summary Bar & Custom UserControl Row Collections
            SummaryMetrics = New ObservableCollection(Of ReportSummaryMetric)()
            CurrentReportHeaders = New ObservableCollection(Of ReportColumnHeader)()
            CurrentReportRows = New ObservableCollection(Of ReportRowItem)()

            AddHandler JournalDebtAgingVM.FiltersChanged, Sub(s, e)
                                                              If SelectedReportTab = 16 Then
                                                                  SyncJournalDebtAgingSummaryBar()
                                                              End If
                                                          End Sub

            NextReportPageCommand = New RelayCommand(Sub() ReportPage += 1, Function() CanGoNextReport)
            PrevReportPageCommand = New RelayCommand(Sub() ReportPage -= 1, Function() CanGoPrevReport)

            SetTodayRangeCommand = New RelayCommand(Sub() SetQuickDateRange("Today"))
            SetWeekRangeCommand = New RelayCommand(Sub() SetQuickDateRange("Week"))
            SetMonthRangeCommand = New RelayCommand(Sub() SetQuickDateRange("Month"))
            SetYearRangeCommand = New RelayCommand(Sub() SetQuickDateRange("Year"))
            ClearQuickSearchCommand = New RelayCommand(Sub() ReportQuickSearch = "")
            ClearSidebarSearchCommand = New RelayCommand(Sub() SidebarSearchText = "")
            SetDeliveryStatusCommand = New RelayCommand(Sub(param)
                                                            Dim parsed As Integer
                                                            If param IsNot Nothing AndAlso Integer.TryParse(param.ToString(), parsed) Then
                                                                DeliveryStatusFilter = parsed
                                                            End If
                                                        End Sub)
            SetTransferStatusCommand = New RelayCommand(Sub(param)
                                                            Dim parsed As Integer
                                                            If param IsNot Nothing AndAlso Integer.TryParse(param.ToString(), parsed) Then
                                                                TransferStatusFilter = parsed
                                                            End If
                                                        End Sub)
            SetProductProfitGroupModeCommand = New RelayCommand(Sub(param)
                                                                    Dim modeVal As Boolean = (param IsNot Nothing AndAlso param.ToString() = "1")
                                                                    ProductProfitsByWarehouse = modeVal
                                                                End Sub)

            ReportColumns = New ObservableCollection(Of ReportColumnOption)()
            ToggleColumnPickerCommand = New RelayCommand(Sub() IsColumnPickerOpen = Not IsColumnPickerOpen, Function() CanShowColumnPickerButton)
            ShowAllColumnsCommand = New RelayCommand(AddressOf ExecuteShowAllColumns, Function() ReportColumns IsNot Nothing AndAlso ReportColumns.Count > 0)
            CloseColumnPickerCommand = New RelayCommand(Sub() IsColumnPickerOpen = False)
            ToggleFilterBarCommand = New RelayCommand(Sub() IsFilterBarExpanded = Not IsFilterBarExpanded)

            ' Filter options
            RefreshReportPermissions()
            InitializeReportNavigation()
            Dim warehouseList = _warehouseService.GetAllWarehouses()
            _allWarehouses.Clear()
            _allWarehouses.Add(New Warehouse() With {.WarehouseID = 0, .WarehouseName = "الكل (جميع الفروع والمخازن)"})
            If warehouseList IsNot Nothing Then
                For Each w In warehouseList
                    _allWarehouses.Add(w)
                Next
            End If
            Warehouses = New ObservableCollection(Of Warehouse)(_allWarehouses)
            ToWarehouses = New ObservableCollection(Of Warehouse)(_allWarehouses)

            SelectedWarehouseID = 0
            SelectedToWarehouseID = 0
            Dim productList = _productService.GetAllProducts()
            _allProducts.Clear()
            If productList IsNot Nothing Then
                _allProducts.AddRange(productList)
            End If
            Products = New ObservableCollection(Of Product)(_allProducts)

            ' Load Partners (Customers & Suppliers) for Filters
            Dim customerList = _partnerService.GetAllPartners("All")
            _allPartners.Clear()
            _allPartners.Add(New Partner() With {.PartnerID = 0, .PartnerName = "الكل (جميع العملاء والموردين)"})
            If customerList IsNot Nothing Then
                For Each c In customerList
                    _allPartners.Add(c)
                Next
            End If
            Partners = New ObservableCollection(Of Partner)(_allPartners)
            SelectedPartnerID = 0

            ' Select first permitted report tab (preferring Tab 0 if authorized)
            Dim firstAllowed = _allReportNavItems.FirstOrDefault(Function(n) (Not n.RequiresTempOrder OrElse IsTempOrderEnabled) AndAlso CanViewReportTab(n.TabIndex))
            If CanViewReportTab(0) Then
                SelectedReportTab = 0
            ElseIf firstAllowed IsNot Nothing Then
                SelectedReportTab = firstAllowed.TabIndex
            Else
                _selectedReportTab = -1
                OnPropertyChanged(NameOf(SelectedReportTab))
            End If

            ' Load data for the initial tab
            ExecuteLoadReport(Nothing)
        End Sub

        ' =======================================================
        ' Quick Date Presets & Search Commands
        ' =======================================================
        Public Property SetTodayRangeCommand As ICommand
        Public Property SetWeekRangeCommand As ICommand
        Public Property SetMonthRangeCommand As ICommand
        Public Property SetYearRangeCommand As ICommand
        Public Property ClearQuickSearchCommand As ICommand
        Public Property ClearSidebarSearchCommand As ICommand
        Public Property SetDeliveryStatusCommand As ICommand
        Public Property SetTransferStatusCommand As ICommand
        Public Property SetProductProfitGroupModeCommand As ICommand
        Public Property ToggleColumnPickerCommand As ICommand
        Public Property ShowAllColumnsCommand As ICommand
        Public Property CloseColumnPickerCommand As ICommand
        Public Property ToggleFilterBarCommand As ICommand

        Private _isTempOrderEnabled As Boolean
        Public Property IsTempOrderEnabled As Boolean
            Get
                Return _isTempOrderEnabled
            End Get
            Set(value As Boolean)
                If SetProperty(_isTempOrderEnabled, value) Then
                    OnPropertyChanged(NameOf(ReportsCountSubtitle))
                    _reportNavItemsView?.Refresh()
                    If Not _isTempOrderEnabled AndAlso (SelectedReportTab = 17 OrElse SelectedReportTab = 18) Then
                        SelectedReportTab = 0
                    End If
                End If
            End Set
        End Property

        Public ReadOnly Property ReportsCountSubtitle As String
            Get
                Dim cnt = _allReportNavItems.Where(Function(n) (Not n.RequiresTempOrder OrElse IsTempOrderEnabled) AndAlso CanViewReportTab(n.TabIndex)).Count()
                Return $"{cnt} تقرير متاح حسب الصلاحية"
            End Get
        End Property

        Private ReadOnly _rolePermissionsCache As New Dictionary(Of String, RolePermission)(StringComparer.OrdinalIgnoreCase)
        Private _hasExplicitReportPerms As Boolean = False

        ''' <summary>
        ''' تحديث صلاحيات التقارير التفصيلية للمستخدم الحالي وإعادة تصفية القائمة الجانبية وأزرار التصدير.
        ''' </summary>
        Public Sub RefreshReportPermissions()
            _rolePermissionsCache.Clear()
            _hasExplicitReportPerms = False
            Try
                If Services.Session.CurrentUser IsNot Nothing AndAlso Services.Session.CurrentUser.RoleID > 0 Then
                    Dim perms = New Services.PermissionService().GetPermissionsForRole(Services.Session.CurrentUser.RoleID)
                    For Each p In perms
                        If p IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(p.FormName) AndAlso Not _rolePermissionsCache.ContainsKey(p.FormName) Then
                            _rolePermissionsCache.Add(p.FormName, p)
                            If p.FormName.StartsWith("Report_", StringComparison.OrdinalIgnoreCase) Then
                                _hasExplicitReportPerms = True
                            End If
                        End If
                    Next
                End If
            Catch
            End Try

            _reportNavItemsView?.Refresh()
            OnPropertyChanged(NameOf(ReportsCountSubtitle))
            OnPropertyChanged(NameOf(CanShowExportButtons))
            EnsureSelectedReportAllowed()
        End Sub

        Public Function CanViewReportTab(tabIndex As Integer) As Boolean
            If Services.Session.CurrentUser Is Nothing Then Return True
            Dim parentPerm As RolePermission = Nothing
            _rolePermissionsCache.TryGetValue("Reports", parentPerm)

            If _hasExplicitReportPerms Then
                Dim def = Helpers.PermissionCatalog.GetReportByTabIndex(tabIndex)
                If def IsNot Nothing Then
                    Dim repPerm As RolePermission = Nothing
                    If _rolePermissionsCache.TryGetValue(def.FormName, repPerm) Then
                        Return repPerm.CanView
                    End If
                    Return False
                End If
            End If

            Return (parentPerm Is Nothing OrElse parentPerm.CanView)
        End Function

        Public Function CanPrintReportTab(tabIndex As Integer) As Boolean
            If Not CanViewReportTab(tabIndex) Then Return False
            If Services.Session.CurrentUser Is Nothing Then Return True
            Dim parentPerm As RolePermission = Nothing
            _rolePermissionsCache.TryGetValue("Reports", parentPerm)

            If _hasExplicitReportPerms Then
                Dim def = Helpers.PermissionCatalog.GetReportByTabIndex(tabIndex)
                If def IsNot Nothing Then
                    Dim repPerm As RolePermission = Nothing
                    If _rolePermissionsCache.TryGetValue(def.FormName, repPerm) Then
                        Return repPerm.CanPrint
                    End If
                    Return False
                End If
            End If

            Return (parentPerm Is Nothing OrElse parentPerm.CanPrint)
        End Function

        Public ReadOnly Property CanShowExportButtons As Boolean
            Get
                Return SelectedReportTab >= 0 AndAlso CanPrintReportTab(SelectedReportTab)
            End Get
        End Property

        Private Sub EnsureSelectedReportAllowed()
            If _allReportNavItems.Count = 0 Then Return
            If _selectedReportTab >= 0 AndAlso CanViewReportTab(_selectedReportTab) Then
                Dim currDef = _allReportNavItems.FirstOrDefault(Function(n) n.TabIndex = _selectedReportTab)
                If currDef Is Nothing OrElse Not currDef.RequiresTempOrder OrElse IsTempOrderEnabled Then
                    Return
                End If
            End If

            Dim firstAllowed = _allReportNavItems.FirstOrDefault(Function(n) (Not n.RequiresTempOrder OrElse IsTempOrderEnabled) AndAlso CanViewReportTab(n.TabIndex))
            If firstAllowed IsNot Nothing Then
                SelectedReportTab = firstAllowed.TabIndex
            Else
                _selectedReportTab = -1
                OnPropertyChanged(NameOf(SelectedReportTab))
                OnPropertyChanged(NameOf(CanShowExportButtons))
                ExecuteLoadReport(Nothing)
            End If
        End Sub

        Private ReadOnly _allReportNavItems As New ObservableCollection(Of ReportNavItem)()
        Private _reportNavItemsView As ICollectionView
        Public ReadOnly Property ReportNavItemsView As ICollectionView
            Get
                Return _reportNavItemsView
            End Get
        End Property

        Private _sidebarSearchText As String = ""
        Public Property SidebarSearchText As String
            Get
                Return _sidebarSearchText
            End Get
            Set(value As String)
                If SetProperty(_sidebarSearchText, If(value, "")) Then
                    _reportNavItemsView?.Refresh()
                End If
            End Set
        End Property

        Private Sub InitializeReportNavigation()
            _allReportNavItems.Clear()

            For Each rep In Helpers.PermissionCatalog.GetAllReports()
                _allReportNavItems.Add(New ReportNavItem With {
                    .TabIndex = rep.TabIndex,
                    .DisplayText = rep.DisplayName,
                    .Category = rep.Category,
                    .CategoryAccent = rep.CategoryAccent,
                    .RequiresTempOrder = rep.RequiresTempOrder
                })
            Next

            _reportNavItemsView = CollectionViewSource.GetDefaultView(_allReportNavItems)
            _reportNavItemsView.GroupDescriptions.Clear()
            _reportNavItemsView.GroupDescriptions.Add(New PropertyGroupDescription(NameOf(ReportNavItem.Category)))
            _reportNavItemsView.Filter = Function(obj)
                                             Dim nav = TryCast(obj, ReportNavItem)
                                             If nav Is Nothing Then Return False
                                             If nav.RequiresTempOrder AndAlso Not IsTempOrderEnabled Then Return False
                                             If Not CanViewReportTab(nav.TabIndex) Then Return False
                                             If String.IsNullOrWhiteSpace(_sidebarSearchText) Then Return True
                                             Dim q = _sidebarSearchText.Trim().ToLower()
                                             Return nav.DisplayText.ToLower().Contains(q) OrElse nav.Category.ToLower().Contains(q)
                                         End Function
            OnPropertyChanged(NameOf(ReportNavItemsView))
        End Sub

        Private _transferStatusFilter As Integer = -1
        Public Property TransferStatusFilter As Integer
            Get
                Return _transferStatusFilter
            End Get
            Set(value As Integer)
                If SetProperty(_transferStatusFilter, value) Then
                    If ShowTransferStatusFilter Then
                        ExecuteLoadReport(Nothing)
                    End If
                End If
            End Set
        End Property

        Private _deliveryStatusFilter As Integer = -1
        Public Property DeliveryStatusFilter As Integer
            Get
                Return _deliveryStatusFilter
            End Get
            Set(value As Integer)
                If SetProperty(_deliveryStatusFilter, value) Then
                    If ShowDeliveryStatusFilter Then
                        ExecuteLoadReport(Nothing)
                    End If
                End If
            End Set
        End Property

        Public Sub RefreshTempOrderVisibility()
            Try
                Dim info = _settingsService.GetCompanyInfo()
                IsTempOrderEnabled = (info IsNot Nothing) AndAlso (
                    info.EnableDailyOrders OrElse
                    String.Equals(If(info.DeliverySystemMode, "").Trim(), "temp_order", StringComparison.OrdinalIgnoreCase)
                )
            Catch
                IsTempOrderEnabled = False
            End Try
        End Sub

        Private Sub OnCompanyInfoChanged(sender As Object, e As EventArgs)
            RefreshTempOrderVisibility()
        End Sub

        Private Sub SetQuickDateRange(mode As String)
            Dim today As DateTime = DateTime.Now.Date
            Select Case mode
                Case "Today"
                    SelectedStartDate = today
                    SelectedEndDate = today
                Case "Week"
                    SelectedStartDate = today.AddDays(-6)
                    SelectedEndDate = today
                Case "Month"
                    SelectedStartDate = New DateTime(today.Year, today.Month, 1)
                    SelectedEndDate = today
                Case "Year"
                    SelectedStartDate = New DateTime(today.Year, 1, 1)
                    SelectedEndDate = today
            End Select
            SelectedStartDateText = SelectedStartDate.ToString("dd/MM/yyyy")
            SelectedEndDateText = SelectedEndDate.ToString("dd/MM/yyyy")
            ExecuteLoadReport(Nothing)
        End Sub

        ' =======================================================
        ' Global Filters mapped to UI
        ' =======================================================
        Private _selectedStartDate As DateTime
        Public Property SelectedStartDate As DateTime
            Get
                Return _selectedStartDate
            End Get
            Set(value As DateTime)
                Dim dateOnly = value.Date
                If SetProperty(_selectedStartDate, dateOnly) Then
                    _selectedStartDateText = dateOnly.ToString("dd/MM/yyyy")
                    OnPropertyChanged(NameOf(SelectedStartDateText))
                End If
            End Set
        End Property

        Private _selectedStartDateText As String = New DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).ToString("dd/MM/yyyy")
        Public Property SelectedStartDateText As String
            Get
                Return _selectedStartDateText
            End Get
            Set(value As String)
                SetProperty(_selectedStartDateText, value)
            End Set
        End Property

        Private _selectedEndDate As DateTime
        Public Property SelectedEndDate As DateTime
            Get
                Return _selectedEndDate
            End Get
            Set(value As DateTime)
                Dim dateOnly = value.Date
                If SetProperty(_selectedEndDate, dateOnly) Then
                    _selectedEndDateText = dateOnly.ToString("dd/MM/yyyy")
                    OnPropertyChanged(NameOf(SelectedEndDateText))
                End If
            End Set
        End Property

        Private _selectedEndDateText As String = DateTime.Now.Date.ToString("dd/MM/yyyy")
        Public Property SelectedEndDateText As String
            Get
                Return _selectedEndDateText
            End Get
            Set(value As String)
                SetProperty(_selectedEndDateText, value)
            End Set
        End Property

        Private _selectedReportTab As Integer
        Public Property SelectedReportTab As Integer
            Get
                Return _selectedReportTab
            End Get
            Set(value As Integer)
                Dim prevTab As Integer = _selectedReportTab
                If SetProperty(_selectedReportTab, value) Then
                    _reportQuickSearch = ""
                    OnPropertyChanged(NameOf(ReportQuickSearch))
                    If (prevTab = 4 OrElse value = 4 OrElse prevTab = 10 OrElse value = 10 OrElse prevTab = 11 OrElse value = 11 OrElse prevTab = 12 OrElse value = 12 OrElse prevTab = 15 OrElse value = 15 OrElse prevTab = 16 OrElse value = 16 OrElse prevTab = 17 OrElse value = 17 OrElse prevTab = 18 OrElse value = 18 OrElse prevTab = 19 OrElse value = 19 OrElse prevTab = 20 OrElse value = 20) Then
                        Dim prevIsSupplier = (prevTab = 15 OrElse prevTab = 19 OrElse prevTab = 20)
                        Dim nextIsSupplier = (value = 15 OrElse value = 19 OrElse value = 20)
                        If prevIsSupplier <> nextIsSupplier OrElse prevTab = 15 OrElse value = 15 OrElse prevTab = 16 OrElse value = 16 OrElse prevTab = 17 OrElse value = 17 OrElse prevTab = 18 OrElse value = 18 OrElse prevTab = 19 OrElse value = 19 OrElse prevTab = 20 OrElse value = 20 Then
                            SelectedPartnerID = 0
                        End If
                        ApplyPartnerFilter("")
                    End If
                    If (prevTab = 7 OrElse value = 7 OrElse prevTab = 19 OrElse value = 19 OrElse prevTab = 20 OrElse value = 20 OrElse prevTab = 22 OrElse value = 22 OrElse prevTab = 23 OrElse value = 23) Then
                        SelectedProductID = 0
                    End If
                    If value = 16 AndAlso (SelectedEndDate.Date - SelectedStartDate.Date).TotalDays < 95 Then
                        SelectedStartDate = DateTime.Now.Date.AddMonths(-6)
                        SelectedStartDateText = SelectedStartDate.ToString("dd/MM/yyyy")
                    End If
                    OnPropertyChanged(NameOf(ShowPartnerFilter))
                    OnPropertyChanged(NameOf(PartnerFilterLabel))
                    OnPropertyChanged(NameOf(PartnerFilterWatermark))
                    OnPropertyChanged(NameOf(ShowWarehouseFilter))
                    OnPropertyChanged(NameOf(WarehouseFilterLabel))
                    OnPropertyChanged(NameOf(ShowToWarehouseFilter))
                    OnPropertyChanged(NameOf(ShowProductFilter))
                    OnPropertyChanged(NameOf(ShowDeliveryStatusFilter))
                    OnPropertyChanged(NameOf(ShowTransferStatusFilter))
                    OnPropertyChanged(NameOf(ShowProductProfitGroupMode))
                    OnPropertyChanged(NameOf(IsJournalDebtAgingTabSelected))
                    OnPropertyChanged(NameOf(IsStandardReportTableVisible))
                    OnPropertyChanged(NameOf(CanShowColumnPickerButton))
                    OnPropertyChanged(NameOf(CanShowExportButtons))
                    If SelectedReportTab = 16 Then
                        IsColumnPickerOpen = False
                    End If
                    ApplyProductFilter("")
                    ExecuteLoadReport(Nothing) ' Auto load when switching tabs
                End If
            End Set
        End Property

        Public ReadOnly Property IsJournalDebtAgingTabSelected As Boolean
            Get
                Return SelectedReportTab = 16
            End Get
        End Property

        Public ReadOnly Property IsStandardReportTableVisible As Boolean
            Get
                Return SelectedReportTab <> 16
            End Get
        End Property

        Public ReadOnly Property ShowPartnerFilter As Boolean
            Get
                Return SelectedReportTab = 4 OrElse SelectedReportTab = 10 OrElse SelectedReportTab = 11 OrElse SelectedReportTab = 12 OrElse SelectedReportTab = 15 OrElse SelectedReportTab = 16 OrElse SelectedReportTab = 17 OrElse SelectedReportTab = 18 OrElse SelectedReportTab = 19 OrElse SelectedReportTab = 20
            End Get
        End Property

        Public ReadOnly Property PartnerFilterLabel As String
            Get
                Return If(SelectedReportTab = 15 OrElse SelectedReportTab = 19 OrElse SelectedReportTab = 20, "المورد:", "العميل / الشريك:")
            End Get
        End Property

        Public ReadOnly Property PartnerFilterWatermark As String
            Get
                Return If(SelectedReportTab = 15 OrElse SelectedReportTab = 19 OrElse SelectedReportTab = 20, "ابحث عن المورد...", "ابحث عن العميل...")
            End Get
        End Property

        Public ReadOnly Property ShowWarehouseFilter As Boolean
            Get
                Return SelectedReportTab = 0 OrElse SelectedReportTab = 1 OrElse SelectedReportTab = 5 OrElse SelectedReportTab = 7 OrElse SelectedReportTab = 13 OrElse SelectedReportTab = 14 OrElse SelectedReportTab = 15 OrElse SelectedReportTab = 17 OrElse SelectedReportTab = 18 OrElse SelectedReportTab = 19 OrElse SelectedReportTab = 20 OrElse SelectedReportTab = 21 OrElse SelectedReportTab = 22 OrElse SelectedReportTab = 23
            End Get
        End Property

        Public ReadOnly Property ShowProductProfitGroupMode As Boolean
            Get
                Return SelectedReportTab = 0
            End Get
        End Property

        Private _productProfitsByWarehouse As Boolean = False
        Public Property ProductProfitsByWarehouse As Boolean
            Get
                Return _productProfitsByWarehouse
            End Get
            Set(value As Boolean)
                If SetProperty(_productProfitsByWarehouse, value) Then
                    If SelectedReportTab = 0 Then
                        ExecuteLoadReport(Nothing)
                    End If
                End If
            End Set
        End Property

        Public ReadOnly Property WarehouseFilterLabel As String
            Get
                Return If(SelectedReportTab = 21 OrElse SelectedReportTab = 22, "من مخزن (الصادر):", "الفرع / المخزن:")
            End Get
        End Property

        Public ReadOnly Property ShowToWarehouseFilter As Boolean
            Get
                Return SelectedReportTab = 21 OrElse SelectedReportTab = 22
            End Get
        End Property

        Public ReadOnly Property ShowProductFilter As Boolean
            Get
                Return SelectedReportTab = 7 OrElse SelectedReportTab = 19 OrElse SelectedReportTab = 20 OrElse SelectedReportTab = 22 OrElse SelectedReportTab = 23
            End Get
        End Property

        Public ReadOnly Property ShowDeliveryStatusFilter As Boolean
            Get
                Return SelectedReportTab = 17 OrElse SelectedReportTab = 18
            End Get
        End Property

        Public ReadOnly Property ShowTransferStatusFilter As Boolean
            Get
                Return SelectedReportTab = 21 OrElse SelectedReportTab = 22
            End Get
        End Property

        Private _reportQuickSearch As String = ""
        Public Property ReportQuickSearch As String
            Get
                Return _reportQuickSearch
            End Get
            Set(value As String)
                If SetProperty(_reportQuickSearch, value) Then
                    _reportPage = 0
                    OnPropertyChanged(NameOf(ReportPage))
                    ApplyInReportQuickSearchAndPaginate()
                End If
            End Set
        End Property

        ' For Inventory Valuation / Stock Movement / Warehouse Sales
        Private _warehouses As ObservableCollection(Of Warehouse)
        Public Property Warehouses As ObservableCollection(Of Warehouse)
            Get
                Return _warehouses
            End Get
            Set(value As ObservableCollection(Of Warehouse))
                SetProperty(_warehouses, value)
            End Set
        End Property

        Private _selectedWarehouseID As Integer = 0
        Public Property SelectedWarehouseID As Integer
            Get
                Return _selectedWarehouseID
            End Get
            Set(value As Integer)
                SetProperty(_selectedWarehouseID, value)
            End Set
        End Property

        Private _toWarehouses As ObservableCollection(Of Warehouse)
        Public Property ToWarehouses As ObservableCollection(Of Warehouse)
            Get
                Return _toWarehouses
            End Get
            Set(value As ObservableCollection(Of Warehouse))
                SetProperty(_toWarehouses, value)
            End Set
        End Property

        Private _selectedToWarehouseID As Integer = 0
        Public Property SelectedToWarehouseID As Integer
            Get
                Return _selectedToWarehouseID
            End Get
            Set(value As Integer)
                SetProperty(_selectedToWarehouseID, value)
            End Set
        End Property

        ' For Stock Movement
        Private _products As ObservableCollection(Of Product)
        Public Property Products As ObservableCollection(Of Product)
            Get
                Return _products
            End Get
            Set(value As ObservableCollection(Of Product))
                SetProperty(_products, value)
            End Set
        End Property

        Private _selectedProductID As Integer = 0
        Public Property SelectedProductID As Integer
            Get
                Return _selectedProductID
            End Get
            Set(value As Integer)
                SetProperty(_selectedProductID, value)
            End Set
        End Property

        ' For Customer Reports
        Private _partners As ObservableCollection(Of Partner)
        Public Property Partners As ObservableCollection(Of Partner)
            Get
                Return _partners
            End Get
            Set(value As ObservableCollection(Of Partner))
                SetProperty(_partners, value)
            End Set
        End Property

        Private _selectedPartnerID As Integer = 0
        Public Property SelectedPartnerID As Integer
            Get
                Return _selectedPartnerID
            End Get
            Set(value As Integer)
                SetProperty(_selectedPartnerID, value)
            End Set
        End Property

        ' =======================================================
        ' SearchableDropdown Filter Helpers (In-Memory)
        ' =======================================================
        Public Sub ApplyPartnerFilter(Optional searchText As String = "")
            Dim isSupplierTab = (SelectedReportTab = 15 OrElse SelectedReportTab = 19 OrElse SelectedReportTab = 20)
            Dim isCustomerTab = (SelectedReportTab = 4 OrElse SelectedReportTab = 16 OrElse SelectedReportTab = 17 OrElse SelectedReportTab = 18)

            Dim baseList As IEnumerable(Of Partner) = _allPartners
            If isSupplierTab Then
                baseList = _allPartners.Where(Function(p) p.PartnerID = 0 OrElse
                                                          String.Equals(p.PartnerType, "Supplier", StringComparison.OrdinalIgnoreCase) OrElse
                                                          String.Equals(p.PartnerType, "Both", StringComparison.OrdinalIgnoreCase) OrElse
                                                          (p.PartnerType IsNot Nothing AndAlso p.PartnerType.Contains("مورد")))
            ElseIf isCustomerTab Then
                baseList = _allPartners.Where(Function(p) p.PartnerID = 0 OrElse
                                                          String.Equals(p.PartnerType, "Customer", StringComparison.OrdinalIgnoreCase) OrElse
                                                          String.Equals(p.PartnerType, "Both", StringComparison.OrdinalIgnoreCase) OrElse
                                                          (p.PartnerType IsNot Nothing AndAlso (p.PartnerType.Contains("عميل") OrElse p.PartnerType.Contains("زبون"))))
            End If

            Dim allLabel As String = If(isSupplierTab, "الكل (جميع الموردين)", If(isCustomerTab, "الكل (جميع العملاء)", "الكل (جميع العملاء والموردين)"))
            Dim resultItems As New List(Of Partner)()
            For Each p In baseList
                If p.PartnerID = 0 Then
                    If String.IsNullOrWhiteSpace(searchText) Then
                        resultItems.Add(New Partner() With {.PartnerID = 0, .PartnerName = allLabel})
                    End If
                ElseIf String.IsNullOrWhiteSpace(searchText) Then
                    resultItems.Add(p)
                Else
                    Dim lower = searchText.Trim().ToLower()
                    If (p.PartnerName IsNot Nothing AndAlso p.PartnerName.ToLower().Contains(lower)) OrElse
                       (p.Phone IsNot Nothing AndAlso p.Phone.ToLower().Contains(lower)) OrElse
                       (p.AccountCode IsNot Nothing AndAlso p.AccountCode.ToLower().Contains(lower)) Then
                        resultItems.Add(p)
                    End If
                End If
            Next

            Partners = New ObservableCollection(Of Partner)(resultItems)
            OnPropertyChanged(NameOf(Partners))
        End Sub

        Public Sub ApplyProductFilter(Optional searchText As String = "")
            Dim includeAllOption As Boolean = (SelectedReportTab = 19 OrElse SelectedReportTab = 20 OrElse SelectedReportTab = 22 OrElse SelectedReportTab = 23)
            Dim onlyRawAndNormal As Boolean = (SelectedReportTab = 19 OrElse SelectedReportTab = 20)

            Dim baseList As IEnumerable(Of Product) = _allProducts
            If onlyRawAndNormal Then
                baseList = baseList.Where(Function(p) p.ProductType = 0 OrElse p.ProductType = 1)
            End If

            Dim resultList As New List(Of Product)()
            If includeAllOption AndAlso String.IsNullOrWhiteSpace(searchText) Then
                resultList.Add(New Product() With {
                    .ProductID = 0,
                    .ProductName = If(onlyRawAndNormal, "الكل (جميع الأصناف الخام والعادية)", "الكل (جميع الأصناف)")
                })
            End If

            If String.IsNullOrWhiteSpace(searchText) Then
                resultList.AddRange(baseList)
            Else
                Dim lower = searchText.Trim().ToLower()
                resultList.AddRange(baseList.Where(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.ToLower().Contains(lower)) OrElse
                                                               (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.ToLower().Contains(lower)) OrElse
                                                               (p.Barcode IsNot Nothing AndAlso p.Barcode.ToLower().Contains(lower))))
            End If

            Products = New ObservableCollection(Of Product)(resultList)
            OnPropertyChanged(NameOf(Products))
        End Sub

        Public Sub ApplyWarehouseFilter(Optional searchText As String = "")
            If String.IsNullOrWhiteSpace(searchText) Then
                Warehouses = New ObservableCollection(Of Warehouse)(_allWarehouses)
            Else
                Dim lower = searchText.Trim().ToLower()
                Dim filtered = _allWarehouses.Where(Function(w) w.WarehouseName IsNot Nothing AndAlso w.WarehouseName.ToLower().Contains(lower)).ToList()
                Warehouses = New ObservableCollection(Of Warehouse)(filtered)
            End If
            OnPropertyChanged(NameOf(Warehouses))
        End Sub

        Public Sub ApplyToWarehouseFilter(Optional searchText As String = "")
            If String.IsNullOrWhiteSpace(searchText) Then
                ToWarehouses = New ObservableCollection(Of Warehouse)(_allWarehouses)
            Else
                Dim lower = searchText.Trim().ToLower()
                Dim filtered = _allWarehouses.Where(Function(w) w.WarehouseName IsNot Nothing AndAlso w.WarehouseName.ToLower().Contains(lower)).ToList()
                ToWarehouses = New ObservableCollection(Of Warehouse)(filtered)
            End If
            OnPropertyChanged(NameOf(ToWarehouses))
        End Sub

        ' =======================================================
        ' Data Collections
        ' =======================================================
        Private _productProfits As ObservableCollection(Of ReportProductProfit)
        Public Property ProductProfits As ObservableCollection(Of ReportProductProfit)
            Get
                Return _productProfits
            End Get
            Set(value As ObservableCollection(Of ReportProductProfit))
                SetProperty(_productProfits, value)
            End Set
        End Property

        Private _invoiceProfits As ObservableCollection(Of ReportInvoiceProfit)
        Public Property InvoiceProfits As ObservableCollection(Of ReportInvoiceProfit)
            Get
                Return _invoiceProfits
            End Get
            Set(value As ObservableCollection(Of ReportInvoiceProfit))
                SetProperty(_invoiceProfits, value)
            End Set
        End Property

        Private _salesSummary As ObservableCollection(Of ReportSalesSummary)
        Public Property SalesSummary As ObservableCollection(Of ReportSalesSummary)
            Get
                Return _salesSummary
            End Get
            Set(value As ObservableCollection(Of ReportSalesSummary))
                SetProperty(_salesSummary, value)
            End Set
        End Property

        Private _topCustomers As ObservableCollection(Of ReportTopCustomer)
        Public Property TopCustomers As ObservableCollection(Of ReportTopCustomer)
            Get
                Return _topCustomers
            End Get
            Set(value As ObservableCollection(Of ReportTopCustomer))
                SetProperty(_topCustomers, value)
            End Set
        End Property

        Private _unpaidInvoices As ObservableCollection(Of ReportUnpaidInvoice)
        Public Property UnpaidInvoices As ObservableCollection(Of ReportUnpaidInvoice)
            Get
                Return _unpaidInvoices
            End Get
            Set(value As ObservableCollection(Of ReportUnpaidInvoice))
                SetProperty(_unpaidInvoices, value)
            End Set
        End Property

        Private _inventoryValuation As ObservableCollection(Of ReportInventoryValuation)
        Public Property InventoryValuation As ObservableCollection(Of ReportInventoryValuation)
            Get
                Return _inventoryValuation
            End Get
            Set(value As ObservableCollection(Of ReportInventoryValuation))
                SetProperty(_inventoryValuation, value)
            End Set
        End Property

        Private _slowMovingStock As ObservableCollection(Of ReportSlowMovingStock)
        Public Property SlowMovingStock As ObservableCollection(Of ReportSlowMovingStock)
            Get
                Return _slowMovingStock
            End Get
            Set(value As ObservableCollection(Of ReportSlowMovingStock))
                SetProperty(_slowMovingStock, value)
            End Set
        End Property

        Private _stockMovement As ObservableCollection(Of ReportStockMovement)
        Public Property StockMovement As ObservableCollection(Of ReportStockMovement)
            Get
                Return _stockMovement
            End Get
            Set(value As ObservableCollection(Of ReportStockMovement))
                SetProperty(_stockMovement, value)
            End Set
        End Property

        Private _expenseAnalysis As ObservableCollection(Of ReportExpenseAnalysis)
        Public Property ExpenseAnalysis As ObservableCollection(Of ReportExpenseAnalysis)
            Get
                Return _expenseAnalysis
            End Get
            Set(value As ObservableCollection(Of ReportExpenseAnalysis))
                SetProperty(_expenseAnalysis, value)
            End Set
        End Property

        Private _quotationStatus As ObservableCollection(Of ReportQuotationStatus)
        Public Property QuotationStatus As ObservableCollection(Of ReportQuotationStatus)
            Get
                Return _quotationStatus
            End Get
            Set(value As ObservableCollection(Of ReportQuotationStatus))
                SetProperty(_quotationStatus, value)
            End Set
        End Property

        Private _customerSalesSummary As ObservableCollection(Of ReportCustomerSalesSummary)
        Public Property CustomerSalesSummary As ObservableCollection(Of ReportCustomerSalesSummary)
            Get
                Return _customerSalesSummary
            End Get
            Set(value As ObservableCollection(Of ReportCustomerSalesSummary))
                SetProperty(_customerSalesSummary, value)
            End Set
        End Property

        Private _customerInvoicesDetail As ObservableCollection(Of ReportCustomerInvoiceDetail)
        Public Property CustomerInvoicesDetail As ObservableCollection(Of ReportCustomerInvoiceDetail)
            Get
                Return _customerInvoicesDetail
            End Get
            Set(value As ObservableCollection(Of ReportCustomerInvoiceDetail))
                SetProperty(_customerInvoicesDetail, value)
            End Set
        End Property

        Private _customerProductSales As ObservableCollection(Of ReportCustomerProductSale)
        Public Property CustomerProductSales As ObservableCollection(Of ReportCustomerProductSale)
            Get
                Return _customerProductSales
            End Get
            Set(value As ObservableCollection(Of ReportCustomerProductSale))
                SetProperty(_customerProductSales, value)
            End Set
        End Property

        Private _wastageReport As ObservableCollection(Of ReportWastageItem)
        Public Property WastageReport As ObservableCollection(Of ReportWastageItem)
            Get
                Return _wastageReport
            End Get
            Set(value As ObservableCollection(Of ReportWastageItem))
                SetProperty(_wastageReport, value)
            End Set
        End Property

        Private _warehouseSales As ObservableCollection(Of ReportWarehouseSales)
        Public Property WarehouseSales As ObservableCollection(Of ReportWarehouseSales)
            Get
                Return _warehouseSales
            End Get
            Set(value As ObservableCollection(Of ReportWarehouseSales))
                SetProperty(_warehouseSales, value)
            End Set
        End Property

        Private _purchaseInvoicesReport As ObservableCollection(Of ReportPurchaseInvoice)
        Public Property PurchaseInvoicesReport As ObservableCollection(Of ReportPurchaseInvoice)
            Get
                Return _purchaseInvoicesReport
            End Get
            Set(value As ObservableCollection(Of ReportPurchaseInvoice))
                SetProperty(_purchaseInvoicesReport, value)
            End Set
        End Property

        Private _tempOrderDeliveryReport As ObservableCollection(Of ReportTempOrderDelivery)
        Public Property TempOrderDeliveryReport As ObservableCollection(Of ReportTempOrderDelivery)
            Get
                Return _tempOrderDeliveryReport
            End Get
            Set(value As ObservableCollection(Of ReportTempOrderDelivery))
                SetProperty(_tempOrderDeliveryReport, value)
            End Set
        End Property

        ' =======================================================
        ' Unified Summary Bar & Custom UserControl Table Properties
        ' =======================================================
        Private _currentReportTitle As String = "تقرير أرباح الأصناف"
        Public Property CurrentReportTitle As String
            Get
                Return _currentReportTitle
            End Get
            Set(value As String)
                SetProperty(_currentReportTitle, value)
            End Set
        End Property

        Private _currentReportSubtitle As String = ""
        Public Property CurrentReportSubtitle As String
            Get
                Return _currentReportSubtitle
            End Get
            Set(value As String)
                SetProperty(_currentReportSubtitle, value)
            End Set
        End Property

        Private _summaryMetrics As ObservableCollection(Of ReportSummaryMetric)
        Public Property SummaryMetrics As ObservableCollection(Of ReportSummaryMetric)
            Get
                Return _summaryMetrics
            End Get
            Set(value As ObservableCollection(Of ReportSummaryMetric))
                SetProperty(_summaryMetrics, value)
            End Set
        End Property

        Private _currentReportHeaders As ObservableCollection(Of ReportColumnHeader)
        Public Property CurrentReportHeaders As ObservableCollection(Of ReportColumnHeader)
            Get
                Return _currentReportHeaders
            End Get
            Set(value As ObservableCollection(Of ReportColumnHeader))
                SetProperty(_currentReportHeaders, value)
            End Set
        End Property

        Private _currentReportRows As ObservableCollection(Of ReportRowItem)
        Public Property CurrentReportRows As ObservableCollection(Of ReportRowItem)
            Get
                Return _currentReportRows
            End Get
            Set(value As ObservableCollection(Of ReportRowItem))
                SetProperty(_currentReportRows, value)
            End Set
        End Property

        Private _allConvertedRows As New List(Of ReportRowItem)()
        Private _filteredConvertedRows As New List(Of ReportRowItem)()
        Private _masterHeaders As New List(Of ReportColumnHeader)()
        Private _lastColumnsTabIndex As Integer = -1
        Private _isApplyingColumnVisibility As Boolean = False

        Private _reportColumns As ObservableCollection(Of ReportColumnOption)
        Public Property ReportColumns As ObservableCollection(Of ReportColumnOption)
            Get
                Return _reportColumns
            End Get
            Set(value As ObservableCollection(Of ReportColumnOption))
                If SetProperty(_reportColumns, value) Then
                    OnPropertyChanged(NameOf(CanShowColumnPickerButton))
                End If
            End Set
        End Property

        Private _isColumnPickerOpen As Boolean = False
        Public Property IsColumnPickerOpen As Boolean
            Get
                Return _isColumnPickerOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isColumnPickerOpen, value)
            End Set
        End Property

        Private _isFilterBarExpanded As Boolean = True
        Public Property IsFilterBarExpanded As Boolean
            Get
                Return _isFilterBarExpanded
            End Get
            Set(value As Boolean)
                If SetProperty(_isFilterBarExpanded, value) Then
                    OnPropertyChanged(NameOf(FilterToggleIcon))
                    OnPropertyChanged(NameOf(FilterToggleToolTip))
                End If
            End Set
        End Property

        Public ReadOnly Property FilterToggleIcon As String
            Get
                Return If(IsFilterBarExpanded, "🔼", "🔽")
            End Get
        End Property

        Public ReadOnly Property FilterToggleToolTip As String
            Get
                Return If(IsFilterBarExpanded, "إخفاء شريط الفلاتر لإعطاء مساحة أكبر للجدول", "إظهار شريط الفلاتر")
            End Get
        End Property

        Public ReadOnly Property CanShowColumnPickerButton As Boolean
            Get
                Return IsStandardReportTableVisible AndAlso ReportColumns IsNot Nothing AndAlso ReportColumns.Count > 0
            End Get
        End Property

        Public ReadOnly Property AllFilteredRowsForExport As List(Of ReportRowItem)
            Get
                Return _filteredConvertedRows
            End Get
        End Property

        Public ReadOnly Property HasReportRows As Boolean
            Get
                Return _filteredConvertedRows IsNot Nothing AndAlso _filteredConvertedRows.Count > 0
            End Get
        End Property

        ' =======================================================
        ' Legacy Totals (Kept for backward compatibility)
        ' =======================================================
        Private _totalNetProfit As Decimal
        Public Property TotalNetProfit As Decimal
            Get
                Return _totalNetProfit
            End Get
            Set(value As Decimal)
                SetProperty(_totalNetProfit, value)
            End Set
        End Property

        Private _totalInventoryValue As Decimal
        Public Property TotalInventoryValue As Decimal
            Get
                Return _totalInventoryValue
            End Get
            Set(value As Decimal)
                SetProperty(_totalInventoryValue, value)
            End Set
        End Property

        Private _totalWastageValue As Decimal
        Public Property TotalWastageValue As Decimal
            Get
                Return _totalWastageValue
            End Get
            Set(value As Decimal)
                SetProperty(_totalWastageValue, value)
            End Set
        End Property

        ' =======================================================
        ' Pagination Logic (Client-Side)
        ' =======================================================
        Public Event ReportLoaded As EventHandler
        Public Event ColumnsChanged As EventHandler
        Private _allReportData As New List(Of Object)()
        Private ReadOnly PAGE_SIZE As Integer = 30
        Private _reportPage As Integer = 0

        Public Property NextReportPageCommand As ICommand
        Public Property PrevReportPageCommand As ICommand

        Public Property ReportPage As Integer
            Get
                Return _reportPage
            End Get
            Set(value As Integer)
                If value < 0 Then value = 0
                Dim maxPage = Math.Max(0, ReportTotalPages - 1)
                If value > maxPage Then value = maxPage
                SetProperty(_reportPage, value)
                UpdateReportPagination()
            End Set
        End Property

        Public ReadOnly Property ReportTotalPages As Integer
            Get
                Dim count = If(_filteredConvertedRows IsNot Nothing, _filteredConvertedRows.Count, _allReportData.Count)
                Return Math.Max(1, CInt(Math.Ceiling(count / PAGE_SIZE)))
            End Get
        End Property

        Public ReadOnly Property ReportPageLabel As String
            Get
                Dim count = If(_filteredConvertedRows IsNot Nothing, _filteredConvertedRows.Count, _allReportData.Count)
                Return $"صفحة {ReportPage + 1} من {ReportTotalPages} ({count} سجل)"
            End Get
        End Property

        Public ReadOnly Property CanGoNextReport As Boolean
            Get
                Return ReportPage < ReportTotalPages - 1
            End Get
        End Property

        Public ReadOnly Property CanGoPrevReport As Boolean
            Get
                Return ReportPage > 0
            End Get
        End Property

        Private Sub ApplyInReportQuickSearchAndPaginate()
            If SelectedReportTab = 16 Then
                JournalDebtAgingVM.ApplyQuickSearch(ReportQuickSearch)
                SyncJournalDebtAgingSummaryBar()
                Return
            End If

            Dim terms = Helpers.SearchFilterHelper.ParseSearchTerms(ReportQuickSearch)
            If terms.Length = 0 Then
                _filteredConvertedRows = _allConvertedRows.ToList()
            Else
                _filteredConvertedRows = _allConvertedRows.Where(Function(r) Helpers.SearchFilterHelper.MatchesSearchTerms(terms, r.SearchableText)).ToList()
            End If

            ' Renumber filtered rows
            For i As Integer = 0 To _filteredConvertedRows.Count - 1
                _filteredConvertedRows(i).RowNumber = i + 1
                _filteredConvertedRows(i).IsEvenRow = ((i + 1) Mod 2 = 0)
            Next

            BuildSummaryMetricsForActiveReport(_filteredConvertedRows.Select(Function(r) r.RawItem).ToList())
            UpdateReportPagination()
        End Sub

        Private Sub UpdateReportPagination()
            Try
                Dim skip = ReportPage * PAGE_SIZE
                Dim pageRows = _filteredConvertedRows.Skip(skip).Take(PAGE_SIZE).ToList()

                CurrentReportRows.Clear()
                For Each r In pageRows
                    ' Fresh wrapper instance ensures Virtualized ReportRowControl always fires DataContextChanged when columns toggle
                    CurrentReportRows.Add(New ReportRowItem() With {
                        .RowNumber = r.RowNumber,
                        .IsEvenRow = r.IsEvenRow,
                        .RawItem = r.RawItem,
                        .SearchableText = r.SearchableText,
                        .AllCells = r.AllCells,
                        .Cells = r.Cells
                    })
                Next

                ' Also keep typed collections synced for any legacy consumers
                Dim pageItems = pageRows.Select(Function(r) r.RawItem).Where(Function(x) x IsNot Nothing).ToList()
                ProductProfits.Clear()
                InvoiceProfits.Clear()
                SalesSummary.Clear()
                TopCustomers.Clear()
                UnpaidInvoices.Clear()
                InventoryValuation.Clear()
                SlowMovingStock.Clear()
                StockMovement.Clear()
                ExpenseAnalysis.Clear()
                QuotationStatus.Clear()
                CustomerSalesSummary.Clear()
                CustomerInvoicesDetail.Clear()
                CustomerProductSales.Clear()
                WastageReport.Clear()
                WarehouseSales.Clear()
                PurchaseInvoicesReport.Clear()
                TempOrderDeliveryReport.Clear()

                Select Case SelectedReportTab
                    Case 0
                        For Each item In pageItems.OfType(Of ReportProductProfit)()
                            ProductProfits.Add(item)
                        Next
                    Case 1
                        For Each item In pageItems.OfType(Of ReportInvoiceProfit)()
                            InvoiceProfits.Add(item)
                        Next
                    Case 2
                        For Each item In pageItems.OfType(Of ReportSalesSummary)()
                            SalesSummary.Add(item)
                        Next
                    Case 3
                        For Each item In pageItems.OfType(Of ReportTopCustomer)()
                            TopCustomers.Add(item)
                        Next
                    Case 4
                        For Each item In pageItems.OfType(Of ReportUnpaidInvoice)()
                            UnpaidInvoices.Add(item)
                        Next
                    Case 5
                        For Each item In pageItems.OfType(Of ReportInventoryValuation)()
                            InventoryValuation.Add(item)
                        Next
                    Case 6
                        For Each item In pageItems.OfType(Of ReportSlowMovingStock)()
                            SlowMovingStock.Add(item)
                        Next
                    Case 7
                        For Each item In pageItems.OfType(Of ReportStockMovement)()
                            StockMovement.Add(item)
                        Next
                    Case 8
                        For Each item In pageItems.OfType(Of ReportExpenseAnalysis)()
                            ExpenseAnalysis.Add(item)
                        Next
                    Case 9
                        For Each item In pageItems.OfType(Of ReportQuotationStatus)()
                            QuotationStatus.Add(item)
                        Next
                    Case 10
                        For Each item In pageItems.OfType(Of ReportCustomerSalesSummary)()
                            CustomerSalesSummary.Add(item)
                        Next
                    Case 11
                        For Each item In pageItems.OfType(Of ReportCustomerInvoiceDetail)()
                            CustomerInvoicesDetail.Add(item)
                        Next
                    Case 12
                        For Each item In pageItems.OfType(Of ReportCustomerProductSale)()
                            CustomerProductSales.Add(item)
                        Next
                    Case 13
                        For Each item In pageItems.OfType(Of ReportWastageItem)()
                            WastageReport.Add(item)
                        Next
                    Case 14
                        For Each item In pageItems.OfType(Of ReportWarehouseSales)()
                            WarehouseSales.Add(item)
                        Next
                    Case 15
                        For Each item In pageItems.OfType(Of ReportPurchaseInvoice)()
                            PurchaseInvoicesReport.Add(item)
                        Next
                    Case 17, 18
                        For Each item In pageItems.OfType(Of ReportTempOrderDelivery)()
                            TempOrderDeliveryReport.Add(item)
                        Next
                End Select

                OnPropertyChanged(NameOf(HasReportRows))
                OnPropertyChanged(NameOf(ReportTotalPages))
                OnPropertyChanged(NameOf(ReportPageLabel))
                OnPropertyChanged(NameOf(CanGoNextReport))
                OnPropertyChanged(NameOf(CanGoPrevReport))
                System.Windows.Input.CommandManager.InvalidateRequerySuggested()
            Catch ex As Exception
            End Try
        End Sub

        ' =======================================================
        ' Commands
        ' =======================================================
        Public ReadOnly Property LoadReportCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteLoadReport)
            End Get
        End Property

        Private Sub ExecuteLoadReport(parameter As Object)
            Try
                _allReportData.Clear()
                _reportPage = 0

                If SelectedReportTab < 0 OrElse Not CanViewReportTab(SelectedReportTab) Then
                    CurrentReportTitle = "🔒 لا توجد تقارير مفعّلة ضمن صلاحيات هذا الحساب"
                    CurrentReportSubtitle = "يرجى مراجعة مسؤول النظام لتفعيل صلاحية العرض للتقارير المطلوبة."
                    CurrentReportHeaders.Clear()
                    CurrentReportRows.Clear()
                    SummaryMetrics.Clear()
                    OnPropertyChanged(NameOf(HasReportRows))
                    Return
                End If

                Select Case SelectedReportTab
                    Case 0 ' أرباح المنتجات
                        CurrentReportTitle = "📦 تقرير أرباح الأصناف والمنتجات"
                        Dim whLabel As String = "جميع الفروع والمخازن"
                        If SelectedWarehouseID > 0 Then
                            Dim foundWh = _allWarehouses.FirstOrDefault(Function(w) w.WarehouseID = SelectedWarehouseID)
                            If foundWh IsNot Nothing Then whLabel = foundWh.WarehouseName
                        End If
                        Dim modeLabel As String = If(ProductProfitsByWarehouse, "تفصيل حسب المخازن", "تجميع إجمالي")
                        CurrentReportSubtitle = $"المخزن: {whLabel} ({modeLabel}) | من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        Dim data = _reportService.GetProductProfits(SelectedStartDate, SelectedEndDate, "ProfitDesc", SelectedWarehouseID, ProductProfitsByWarehouse)
                        TotalNetProfit = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalNetProfit += item.NetProfit
                        Next

                    Case 1 ' أرباح الفواتير
                        CurrentReportTitle = "🧾 تقرير أرباح الفواتير التفصيلي"
                        Dim invWhLabel As String = "جميع الفروع والمخازن"
                        If SelectedWarehouseID > 0 Then
                            Dim foundInvWh = _allWarehouses.FirstOrDefault(Function(w) w.WarehouseID = SelectedWarehouseID)
                            If foundInvWh IsNot Nothing Then invWhLabel = foundInvWh.WarehouseName
                        End If
                        CurrentReportSubtitle = $"المخزن: {invWhLabel} | تحليل صافي المبيعات والتكلفة والربح لكل فاتورة من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        Dim data = _reportService.GetInvoiceProfits(SelectedStartDate, SelectedEndDate, SelectedWarehouseID)
                        TotalNetProfit = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalNetProfit += item.NetProfit
                        Next

                    Case 2 ' مبيعات يومية / شهرية
                        CurrentReportTitle = "📅 ملخص المبيعات اليومية والشهرية"
                        CurrentReportSubtitle = $"إجمالي الفواتير والمبيعات والتحصيلات والآجل خلال الفترة المحددة"
                        Dim data = _reportService.GetSalesSummaryByPeriod(SelectedStartDate, SelectedEndDate, "Daily")
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 3 ' أقوى العملاء
                        CurrentReportTitle = "🏆 مبيعات العملاء - أقوى الشركاء"
                        CurrentReportSubtitle = $"ترتيب العملاء الأعلى مساهمة في المبيعات والتحصيلات"
                        Dim data = _reportService.GetTopCustomers(SelectedStartDate, SelectedEndDate)
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 4 ' أعمار الديون
                        CurrentReportTitle = "⏳ تقرير أعمار الديون والفواتير المتأخرة"
                        CurrentReportSubtitle = $"متابعة الذمم والمديونيات المستحقة للفواتير المنشأة من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        Dim partnerIdParam As Integer? = If(SelectedPartnerID > 0, CType(SelectedPartnerID, Integer?), Nothing)
                        Dim data = _reportService.GetUnpaidInvoicesAging(SelectedEndDate.Date, partnerIdParam, SelectedStartDate.Date, SelectedEndDate.Date)
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 5 ' تقييم المخزون
                        CurrentReportTitle = "🏢 تقرير جرد وتقييم المخزون الحالي"
                        CurrentReportSubtitle = $"تقييم الكميات المتوفرة بالتكلفة وسعر البيع"
                        Dim data = _reportService.GetInventoryValuation(SelectedWarehouseID)
                        TotalInventoryValue = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalInventoryValue += item.TotalCostValue
                        Next

                    Case 6 ' الأصناف الراكدة
                        CurrentReportTitle = "🕸️ تقرير الأصناف الراكدة"
                        CurrentReportSubtitle = $"الأصناف المتوفرة بالمخزون التي لم تسجل حركة بيع مؤخراً"
                        Dim data = _reportService.GetSlowMovingStock(3)
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 7 ' حركة مستودع (الصنف)
                        CurrentReportTitle = "🔄 كارت حركة صنف في مستودع"
                        If SelectedProductID = 0 Then
                            If Products.Count > 0 Then SelectedProductID = Products(0).ProductID
                        End If
                        Dim selectedProdObj = _allProducts.FirstOrDefault(Function(pr) pr.ProductID = SelectedProductID)
                        Dim data = _reportService.GetStockMovement(SelectedProductID, SelectedWarehouseID, SelectedStartDate, SelectedEndDate)
                        Dim firstUnit As String = data.FirstOrDefault()?.UnitName
                        Dim prodSubLabel As String = If(selectedProdObj IsNot Nothing, ReportFormatHelper.WithUnit(selectedProdObj.ProductName, firstUnit), "")
                        CurrentReportSubtitle = If(Not String.IsNullOrWhiteSpace(prodSubLabel), $"الصنف: {prodSubLabel} | تتبع حركات الوارد والمنصرف والرصيد التراكمي", "تتبع حركات الوارد والمنصرف والرصيد التراكمي للصنف")
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 8 ' تحليل المصاريف
                        CurrentReportTitle = "💸 تقرير تحليل المصروفات التشغيلية"
                        CurrentReportSubtitle = $"توزيع المصروفات المسجلة على الحسابات خلال الفترة"
                        Dim data = _reportService.GetExpensesAnalysis(SelectedStartDate, SelectedEndDate)
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 9 ' عروض الأسعار
                        CurrentReportTitle = "📜 تقرير حالة عروض الأسعار"
                        CurrentReportSubtitle = $"متابعة عروض الأسعار المعتمدة والمنتهية"
                        Dim data = _reportService.GetQuotationsStatus("All")
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 10 ' ملخص ربحية العملاء
                        CurrentReportTitle = "📊 ملخص ربحية العملاء الشامل"
                        CurrentReportSubtitle = $"مقارنة إجمالي المبيعات وتكلفة البضاعة وصافي الربح لكل عميل"
                        Dim data = _reportService.GetCustomerSalesSummary(SelectedStartDate, SelectedEndDate)
                        If SelectedPartnerID > 0 Then
                            data = data.Where(Function(x) x.PartnerID = SelectedPartnerID).ToList()
                        End If
                        TotalNetProfit = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalNetProfit += item.TotalProfit
                        Next

                    Case 11 ' فواتير العميل
                        CurrentReportTitle = "📑 تفاصيل أرباح فواتير العميل"
                        Dim custInvLabel As String = "جميع العملاء"
                        If SelectedPartnerID > 0 Then
                            Dim selectedCust = _allPartners.FirstOrDefault(Function(p) p.PartnerID = SelectedPartnerID)
                            If selectedCust IsNot Nothing Then custInvLabel = selectedCust.PartnerName
                        End If
                        CurrentReportSubtitle = $"كشف تفصيلي بفواتير المبيعات وتكلفتها وربحيتها ({custInvLabel})"
                        Dim data = _reportService.GetCustomerInvoicesDetail(SelectedPartnerID, SelectedStartDate, SelectedEndDate)
                        TotalNetProfit = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalNetProfit += item.Profit
                        Next

                    Case 12 ' مبيعات الأصناف (عميل معين أو الكل)
                        CurrentReportTitle = "🛒 ربحية أصناف العميل"
                        CurrentReportSubtitle = $"تحليل الكميات والقيمة والربح للأصناف المسحوبة بواسطة العميل"
                        Dim data = _reportService.GetCustomerProductSales(SelectedPartnerID, SelectedStartDate, SelectedEndDate)
                        TotalNetProfit = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalNetProfit += item.NetProfit
                        Next

                    Case 13 ' تقرير الهالك
                        CurrentReportTitle = "🗑️ تقرير الهالك والتوالف"
                        CurrentReportSubtitle = $"سجل الأصناف التالفة والكميات المستبعدة وتكلفتها المالية"
                        Dim whId As Integer? = If(SelectedWarehouseID = 0, Nothing, CType(SelectedWarehouseID, Integer?))
                        Dim data = _reportService.GetWastageReport(SelectedStartDate, SelectedEndDate, whId)
                        TotalWastageValue = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalWastageValue += item.TotalCost
                        Next

                    Case 14 ' تقرير مبيعات الفروع والمخازن (الجديد)
                        CurrentReportTitle = "🏬 تقرير مبيعات الفروع والمخازن"
                        CurrentReportSubtitle = $"تحليل مبيعات وتحصيلات وتكلفة وصافي أرباح كل فرع ومخزن من واقع الفواتير (WarehouseID)"
                        Dim whId As Integer? = If(SelectedWarehouseID = 0, Nothing, CType(SelectedWarehouseID, Integer?))
                        Dim data = _reportService.GetWarehouseSales(SelectedStartDate, SelectedEndDate, whId)
                        TotalNetProfit = 0
                        For Each item In data
                            _allReportData.Add(item)
                            TotalNetProfit += item.NetProfit
                        Next

                    Case 15 ' تقرير فواتير المشتريات
                        CurrentReportTitle = "📥 تقرير فواتير المشتريات والموردين"
                        Dim supplierLabel As String = "جميع الموردين"
                        If SelectedPartnerID > 0 Then
                            Dim sup = _allPartners.FirstOrDefault(Function(p) p.PartnerID = SelectedPartnerID)
                            If sup IsNot Nothing Then supplierLabel = sup.PartnerName
                        End If
                        CurrentReportSubtitle = $"كشف فواتير المشتريات ({supplierLabel}) من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        Dim pId As Integer? = If(SelectedPartnerID > 0, CType(SelectedPartnerID, Integer?), Nothing)
                        Dim whId As Integer? = If(SelectedWarehouseID > 0, CType(SelectedWarehouseID, Integer?), Nothing)
                        Dim data = _reportService.GetPurchaseInvoicesReport(SelectedStartDate, SelectedEndDate, pId, whId)
                        For Each item In data
                            _allReportData.Add(item)
                        Next

                    Case 16 ' تقرير أعمار الديون للعملاء (القيود المحاسبية)
                        CurrentReportTitle = "⏳ تقرير أعمار الديون للعملاء (القيود المحاسبية)"
                        Dim custLabel As String = "جميع العملاء"
                        If SelectedPartnerID > 0 Then
                            Dim cust = _allPartners.FirstOrDefault(Function(p) p.PartnerID = SelectedPartnerID)
                            If cust IsNot Nothing Then custLabel = cust.PartnerName
                        End If
                        CurrentReportSubtitle = $"تحليل الفواتير والسداد في نفس الفترة لكل عميل من جدول القيود ({custLabel}) من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        Dim pId As Integer? = If(SelectedPartnerID > 0, CType(SelectedPartnerID, Integer?), Nothing)
                        JournalDebtAgingVM.LoadReport(SelectedStartDate, SelectedEndDate, pId, ReportQuickSearch)
                        SyncJournalDebtAgingSummaryBar()
                        RaiseEvent ReportLoaded(Me, EventArgs.Empty)
                        Return

                    Case 17 ' طلبات التوصيل (حسب تاريخ التوصيل)
                        LoadTempOrderDeliveryTab(
                            dateFilterMode:="DeliveryDate",
                            title:="🚚 تقرير طلبات التوصيل (حسب تاريخ التوصيل)",
                            subtitlePrefix:="عرض الطلبات المرتبطة بالتوصيل المؤقت حسب تاريخ التوصيل المحدد"
                        )

                    Case 18 ' طلبات التوصيل (حسب تاريخ الطلب)
                        LoadTempOrderDeliveryTab(
                            dateFilterMode:="OrderDate",
                            title:="📦 تقرير طلبات التوصيل (حسب تاريخ الطلب)",
                            subtitlePrefix:="عرض الطلبات المرتبطة بالتوصيل المؤقت حسب تاريخ إنشاء الفاتورة"
                        )

                    Case 19 ' تفاصيل مشتريات المواد الخام والعادية
                        CurrentReportTitle = "🛒 تفاصيل مشتريات المواد الخام والعادية"
                        CurrentReportSubtitle = $"تفاصيل الكميات وأرقام فواتير المشتريات وأسعار الوحدة من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        For Each item In _rawPurchasesDetailedReport.Load(SelectedStartDate, SelectedEndDate, SelectedProductID, SelectedPartnerID, SelectedWarehouseID)
                            _allReportData.Add(item)
                        Next

                    Case 20 ' ملخص مشتريات المواد الخام والعادية (مجمع)
                        CurrentReportTitle = "📦 ملخص مشتريات الخام والعادية (مجمّع حسب الصنف)"
                        CurrentReportSubtitle = $"إجمالي الكميات ومتوسط سعر الوحدة وإجمالي الشراء لكل صنف من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        For Each item In _rawPurchasesSummaryReport.Load(SelectedStartDate, SelectedEndDate, SelectedProductID, SelectedPartnerID, SelectedWarehouseID)
                            _allReportData.Add(item)
                        Next

                    Case 21 ' تقرير سندات التحويلات المخزنية التفصيلي
                        CurrentReportTitle = "🚚 تقرير سندات التحويلات المخزنية"
                        CurrentReportSubtitle = $"عرض السندات حسب الرقم والجهة الصادرة/الواردة والتكلفة والملاحظات من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        For Each item In _transfersDetailedReport.Load(SelectedStartDate, SelectedEndDate, SelectedWarehouseID, SelectedToWarehouseID, TransferStatusFilter)
                            _allReportData.Add(item)
                        Next

                    Case 22 ' تقرير التحويلات المخزنية مجمّع بالأصناف
                        CurrentReportTitle = "📊 تقرير التحويلات المخزنية (مجمّع حسب الأصناف)"
                        CurrentReportSubtitle = $"إجمالي الكميات وتكاليف الأصناف المحوّلة من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        For Each item In _transfersByProductReport.Load(SelectedStartDate, SelectedEndDate, SelectedWarehouseID, SelectedToWarehouseID, SelectedProductID, TransferStatusFilter)
                            _allReportData.Add(item)
                        Next

                    Case 23 ' تقرير استهلاك ومشاركة المادة الخام في المنتجات (الوصفات والمبيعات والتحويلات والهوالك)
                        CurrentReportTitle = "🧪 تقرير استهلاك ومشاركة المواد الخام بالوصفات"
                        CurrentReportSubtitle = $"تتبع مشاركة المواد الخام داخل المنتجات المصنّعة والوسيطة عبر الفواتير والتحويلات والهوالك من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"
                        For Each item In _rawRecipeConsumptionReport.Load(SelectedStartDate, SelectedEndDate, SelectedProductID, SelectedWarehouseID, "ALL")
                            _allReportData.Add(item)
                        Next
                End Select

                BuildHeadersAndRowsForActiveReport()
                ApplyInReportQuickSearchAndPaginate()
                RaiseEvent ReportLoaded(Me, EventArgs.Empty)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل التقرير")
            End Try
        End Sub

        Private Sub LoadTempOrderDeliveryTab(dateFilterMode As String, title As String, subtitlePrefix As String)
            CurrentReportTitle = title

            Dim custLabel As String = "جميع العملاء"
            If SelectedPartnerID > 0 Then
                Dim cust = _allPartners.FirstOrDefault(Function(p) p.PartnerID = SelectedPartnerID)
                If cust IsNot Nothing Then custLabel = cust.PartnerName
            End If

            Dim statusText As String = If(DeliveryStatusFilter = 1, "تم التوصيل (مرحّل)", If(DeliveryStatusFilter = 0, "قيد التجهيز (مسودة)", "الكل"))
            CurrentReportSubtitle = $"{subtitlePrefix} | العميل: {custLabel} | الحالة: {statusText} | من {SelectedStartDate:yyyy/MM/dd} إلى {SelectedEndDate:yyyy/MM/dd}"

            Dim data = _reportService.GetTempOrderDeliveryReport(
                SelectedStartDate,
                SelectedEndDate,
                dateFilterMode,
                SelectedWarehouseID,
                SelectedPartnerID,
                DeliveryStatusFilter
            )

            For Each item In data
                _allReportData.Add(item)
            Next
        End Sub

        ' =======================================================
        ' Top Summary Bar Builder (شريط الإجمالي أعلى كل تقرير)
        ' =======================================================
        Private Sub BuildSummaryMetricsForActiveReport(items As List(Of Object))
            SummaryMetrics.Clear()

            Select Case SelectedReportTab
                Case 0 ' أرباح الأصناف
                    Dim list = items.OfType(Of ReportProductProfit)().ToList()
                    Dim distinctProducts = list.Select(Function(x) x.ProductID).Distinct().Count()
                    Dim totalQty = list.Sum(Function(x) x.TotalQtySold)
                    Dim totalRev = list.Sum(Function(x) x.TotalRevenue)
                    Dim totalCost = list.Sum(Function(x) x.TotalCost)
                    Dim netProf = list.Sum(Function(x) x.NetProfit)
                    Dim countSubText As String = If(list.Count > distinctProducts, $"إجمالي الكميات: {totalQty:N2} | {list.Count:N0} سجل بالمخازن", $"إجمالي الكميات: {totalQty:N2}")
                    SummaryMetrics.Add(CreateMetric("عدد الأصناف المباعة", $"{distinctProducts:N0} صنف", countSubText, "📦", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("إجمالي إيرادات المبيعات", $"{totalRev:N2}", "قيمة المبيعات", "💰", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي التكلفة", $"{totalCost:N2}", "تكلفة البضاعة المباعة", "📉", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("صافي أرباح الأصناف", $"{netProf:N2}", If(totalRev > 0, $"نسبة الربح: {(netProf / totalRev) * 100:N1}%", "0%"), "✨", "#10B981", "#ECFDF5", "#A7F3D0"))

                Case 1 ' أرباح الفواتير
                    Dim list = items.OfType(Of ReportInvoiceProfit)().ToList()
                    Dim totalNet = list.Sum(Function(x) x.NetAmount)
                    Dim totalCost = list.Sum(Function(x) x.TotalCost)
                    Dim totalDisc = list.Sum(Function(x) x.Discount)
                    Dim netProf = list.Sum(Function(x) x.NetProfit)
                    SummaryMetrics.Add(CreateMetric("عدد الفواتير", $"{list.Count:N0} فاتورة", $"إجمالي الخصومات: {totalDisc:N2}", "🧾", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("صافي قيمة الفواتير", $"{totalNet:N2}", "بعد الخصم", "💳", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي تكلفة الفواتير", $"{totalCost:N2}", "التكلفة الفعلية", "📦", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("صافي ربح الفواتير", $"{netProf:N2}", If(totalNet > 0, $"هامش الربح: {(netProf / totalNet) * 100:N1}%", "0%"), "📈", "#10B981", "#ECFDF5", "#A7F3D0"))

                Case 2 ' المبيعات اليومية / الشهرية
                    Dim list = items.OfType(Of ReportSalesSummary)().ToList()
                    Dim invCount = list.Sum(Function(x) x.InvoiceCount)
                    Dim netSales = list.Sum(Function(x) x.TotalNetSales)
                    Dim paid = list.Sum(Function(x) x.TotalPaid)
                    Dim remAmt = list.Sum(Function(x) x.TotalRemainder)
                    SummaryMetrics.Add(CreateMetric("إجمالي الفواتير", $"{invCount:N0} فاتورة", $"خلال {list.Count} فترة/يوم", "📅", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("صافي المبيعات الكلي", $"{netSales:N2}", $"الخصومات: {list.Sum(Function(x) x.TotalDiscounts):N2}", "💰", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المحصل (المدفوع)", $"{paid:N2}", "نقد وشبكة", "✅", "#10B981", "#ECFDF5", "#A7F3D0"))
                    SummaryMetrics.Add(CreateMetric("إجمالي الآجل المتبقي", $"{remAmt:N2}", "ذمم العملاء", "⏳", "#E11D48", "#FFF1F2", "#FECDD3"))

                Case 3 ' أقوى العملاء
                    Dim list = items.OfType(Of ReportTopCustomer)().ToList()
                    Dim totalInv = list.Sum(Function(x) x.TotalInvoices)
                    Dim totalPurchases = list.Sum(Function(x) x.TotalPurchases)
                    Dim totalPaid = list.Sum(Function(x) x.TotalPaid)
                    Dim totalRem = list.Sum(Function(x) x.TotalRemainder)
                    SummaryMetrics.Add(CreateMetric("عدد العملاء", $"{list.Count:N0} عميل", $"إجمالي الفواتير: {totalInv:N0}", "👥", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المسحوبات", $"{totalPurchases:N2}", "صافي المشتريات", "🛒", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المسدد", $"{totalPaid:N2}", "التحصيلات", "✅", "#10B981", "#ECFDF5", "#A7F3D0"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المديونية المتبقية", $"{totalRem:N2}", "الرصيد الآجل", "⚠️", "#E11D48", "#FFF1F2", "#FECDD3"))

                Case 4 ' أعمار الديون
                    Dim list = items.OfType(Of ReportUnpaidInvoice)().ToList()
                    Dim totalNet = list.Sum(Function(x) x.NetAmount)
                    Dim totalPaid = list.Sum(Function(x) x.PaidAmount)
                    Dim totalDebt = list.Sum(Function(x) x.UnpaidBalance)
                    Dim maxDays = If(list.Count > 0, list.Max(Function(x) x.DaysOverdue), 0)
                    SummaryMetrics.Add(CreateMetric("الفواتير المتأخرة", $"{list.Count:N0} فاتورة", $"أقصى تأخير: {maxDays} يوم", "⏳", "#E11D48", "#FFF1F2", "#FECDD3"))
                    SummaryMetrics.Add(CreateMetric("أصل قيمة الفواتير", $"{totalNet:N2}", "قيمة الفواتير الأصلية", "🧾", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("المسدد جزئياً", $"{totalPaid:N2}", "ما تم تحصيله", "✅", "#10B981", "#ECFDF5", "#A7F3D0"))
                    SummaryMetrics.Add(CreateMetric("إجمالي الديون المستحقة", $"{totalDebt:N2}", "المبلغ المتبقي للتحصيل", "🚨", "#DC2626", "#FEF2F2", "#FECACA"))

                Case 5 ' جرد وتقييم المخزون
                    Dim list = items.OfType(Of ReportInventoryValuation)().ToList()
                    Dim totalQty = list.Sum(Function(x) x.CurrentQty)
                    Dim totalCostVal = list.Sum(Function(x) x.TotalCostValue)
                    SummaryMetrics.Add(CreateMetric("عدد بنود المخزون", $"{list.Count:N0} صنف", "الأصناف المسجلة بالجرد", "🏢", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("إجمالي الكميات المتوفرة", $"{totalQty:N2}", "مجموع الأرصدة الحالية", "📦", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي تقييم المخزون بالتكلفة", $"{totalCostVal:N2}", "بسعر التكلفة المرجح", "💎", "#7C3AED", "#F5F3FF", "#DDD6FE"))

                Case 6 ' الأصناف الراكدة
                    Dim list = items.OfType(Of ReportSlowMovingStock)().ToList()
                    Dim totalQty = list.Sum(Function(x) x.CurrentQty)
                    Dim avgDays = If(list.Count > 0, CInt(list.Average(Function(x) x.DaysSinceLastSale)), 0)
                    SummaryMetrics.Add(CreateMetric("عدد الأصناف الراكدة", $"{list.Count:N0} صنف", "أصناف بدون مبيعات نشطة", "🕸️", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("إجمالي الكميات الراكدة", $"{totalQty:N2}", "الرصيد المتوقف بالمخازن", "📦", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("متوسط أيام الركود", $"{avgDays:N0} يوم", "منذ آخر عملية بيع", "⏱️", "#E11D48", "#FFF1F2", "#FECDD3"))

                Case 7 ' حركة صنف في مستودع
                    Dim list = items.OfType(Of ReportStockMovement)().ToList()
                    Dim totalIn = list.Sum(Function(x) x.QtyIn)
                    Dim totalOut = list.Sum(Function(x) x.QtyOut)
                    Dim netMove = totalIn - totalOut
                    Dim openBal As Decimal = If(list.Count > 0, list(0).OpeningBalance, 0D)
                    Dim closeBal As Decimal = If(list.Count > 0, list(0).RunningBalance, openBal)
                    SummaryMetrics.Add(CreateMetric("عدد الحركات المخزنية", $"{list.Count:N0} حركة", $"الرصيد الافتتاحي قبل الفترة: {openBal:N2}", "🔄", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("إجمالي الوارد (+)", $"+{totalIn:N2}", "مشتريات، تحويل وارد، تسوية جرد+", "📥", "#10B981", "#ECFDF5", "#A7F3D0"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المنصرف (-)", $"-{totalOut:N2}", "مبيعات، وصفات إنتاج، تحويل، هالك", "📤", "#E11D48", "#FFF1F2", "#FECDD3"))
                    SummaryMetrics.Add(CreateMetric("صافي الحركة / الختامي", $"{closeBal:N2}", $"صافي الفترة: {netMove:N2}", "⚖️", "#7C3AED", "#F5F3FF", "#DDD6FE"))

                Case 8 ' تحليل المصروفات
                    Dim list = items.OfType(Of ReportExpenseAnalysis)().ToList()
                    Dim totalExp = list.Sum(Function(x) x.TotalExpenses)
                    Dim totalVouchers = list.Sum(Function(x) x.VoucherCount)
                    SummaryMetrics.Add(CreateMetric("عدد بنود المصروفات", $"{list.Count:N0} حساب", "حسابات المصروفات النشطة", "📂", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("عدد السندات والقيود", $"{totalVouchers:N0} عملية", "عمليات الصرف المسجلة", "🧾", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المصروفات التشغيلية", $"{totalExp:N2}", "إجمالي المبالغ المنصرفة", "💸", "#E11D48", "#FFF1F2", "#FECDD3"))

                Case 9 ' عروض الأسعار
                    Dim list = items.OfType(Of ReportQuotationStatus)().ToList()
                    Dim totalVal = list.Sum(Function(x) x.TotalAmount)
                    Dim totalItems = list.Sum(Function(x) x.ItemsCount)
                    SummaryMetrics.Add(CreateMetric("إجمالي عروض الأسعار", $"{list.Count:N0} عرض", "العروض المسجلة بالنظام", "📜", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("إجمالي بنود العروض", $"{totalItems:N0} صنف", "مجموع الأصناف المسعرة", "📦", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي القيمة التقديرية", $"{totalVal:N2}", "مجموع قيم العروض", "💰", "#10B981", "#ECFDF5", "#A7F3D0"))

                Case 10 ' ملخص ربحية العملاء
                    Dim list = items.OfType(Of ReportCustomerSalesSummary)().ToList()
                    Dim totalInv = list.Sum(Function(x) x.InvoiceCount)
                    Dim totalSales = list.Sum(Function(x) x.TotalSales)
                    Dim totalCogs = list.Sum(Function(x) x.TotalCOGS)
                    Dim totalProf = list.Sum(Function(x) x.TotalProfit)
                    SummaryMetrics.Add(CreateMetric("عدد العملاء", $"{list.Count:N0} عميل", $"إجمالي الفواتير: {totalInv:N0}", "👥", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("إجمالي مبيعات العملاء", $"{totalSales:N2}", "صافي المبيعات", "💰", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي التكلفة (COGS)", $"{totalCogs:N2}", "تكلفة البضاعة المباعة", "📦", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("صافي أرباح العملاء", $"{totalProf:N2}", If(totalSales > 0, $"هامش الربح: {(totalProf / totalSales) * 100:N1}%", "0%"), "✨", "#10B981", "#ECFDF5", "#A7F3D0"))

                Case 11 ' تفاصيل أرباح فواتير العميل
                    Dim list = items.OfType(Of ReportCustomerInvoiceDetail)().ToList()
                    Dim totalNet = list.Sum(Function(x) x.NetAmount)
                    Dim totalCogs = list.Sum(Function(x) x.TotalCOGS)
                    Dim totalProf = list.Sum(Function(x) x.Profit)
                    SummaryMetrics.Add(CreateMetric("عدد فواتير العميل", $"{list.Count:N0} فاتورة", $"إجمالي الخصم: {list.Sum(Function(x) x.Discount):N2}", "📑", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("صافي قيمة الفواتير", $"{totalNet:N2}", "إجمالي مسحوبات العميل", "💳", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي التكلفة", $"{totalCogs:N2}", "تكلفة الفواتير", "📦", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("صافي الربح من العميل", $"{totalProf:N2}", If(totalNet > 0, $"هامش الربح: {(totalProf / totalNet) * 100:N1}%", "0%"), "📈", "#10B981", "#ECFDF5", "#A7F3D0"))

                Case 12 ' ربحية أصناف العميل
                    Dim list = items.OfType(Of ReportCustomerProductSale)().ToList()
                    Dim totalQty = list.Sum(Function(x) x.TotalQty)
                    Dim totalSales = list.Sum(Function(x) x.TotalSalesValue)
                    Dim totalCost = list.Sum(Function(x) x.TotalCostValue)
                    Dim totalProf = list.Sum(Function(x) x.NetProfit)
                    SummaryMetrics.Add(CreateMetric("عدد الأصناف المسحوبة", $"{list.Count:N0} صنف", $"إجمالي الكميات: {totalQty:N2}", "🛒", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("إجمالي قيمة المبيعات", $"{totalSales:N2}", "قيمة البيع للعميل", "💰", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي التكلفة", $"{totalCost:N2}", "تكلفة الأصناف", "📦", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("صافي الربح المحقق", $"{totalProf:N2}", If(totalSales > 0, $"هامش الربح: {(totalProf / totalSales) * 100:N1}%", "0%"), "✨", "#10B981", "#ECFDF5", "#A7F3D0"))

                Case 13 ' تقرير الهالك والتوالف
                    Dim list = items.OfType(Of ReportWastageItem)().ToList()
                    Dim totalQty = list.Sum(Function(x) x.Quantity)
                    Dim totalLoss = list.Sum(Function(x) x.TotalCost)
                    SummaryMetrics.Add(CreateMetric("عدد سجلات الهالك", $"{list.Count:N0} سجل", "بنود التوالف المسجلة", "🗑️", "#E11D48", "#FFF1F2", "#FECDD3"))
                    SummaryMetrics.Add(CreateMetric("إجمالي الكميات التالفة", $"{totalQty:N3}", "مجموع الكميات المستبعدة", "📉", "#D97706", "#FFFBEB", "#FDE68A"))
                    SummaryMetrics.Add(CreateMetric("إجمالي تكلفة الهالك", $"{totalLoss:N3}", "القيمة المالية للخسائر", "🚨", "#DC2626", "#FEF2F2", "#FECACA"))

                Case 14 ' تقرير مبيعات الفروع والمخازن (الجديد)
                    Dim list = items.OfType(Of ReportWarehouseSales)().ToList()
                    Dim totalInv = list.Sum(Function(x) x.InvoiceCount)
                    Dim totalNet = list.Sum(Function(x) x.TotalNetSales)
                    Dim totalPaid = list.Sum(Function(x) x.TotalPaid)
                    Dim totalProf = list.Sum(Function(x) x.NetProfit)
                    SummaryMetrics.Add(CreateMetric("عدد الفروع والمخازن", $"{list.Count:N0} فرع/مخزن", $"إجمالي الفواتير: {totalInv:N0} فاتورة", "🏬", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("صافي مبيعات الفروع", $"{totalNet:N2}", $"الخصومات: {list.Sum(Function(x) x.TotalDiscounts):N2}", "💰", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المحصل بالفروع", $"{totalPaid:N2}", $"الآجل المتبقي: {list.Sum(Function(x) x.TotalRemainder):N2}", "✅", "#7C3AED", "#F5F3FF", "#DDD6FE"))
                    SummaryMetrics.Add(CreateMetric("صافي أرباح الفروع", $"{totalProf:N2}", If(totalNet > 0, $"هامش الربح العام: {(totalProf / totalNet) * 100:N1}%", "0%"), "✨", "#10B981", "#ECFDF5", "#A7F3D0"))

                Case 15 ' تقرير فواتير المشتريات
                    Dim list = items.OfType(Of ReportPurchaseInvoice)().ToList()
                    Dim totalDisc = list.Sum(Function(x) x.Discount)
                    Dim totalNet = list.Sum(Function(x) x.NetAmount)
                    Dim totalPaid = list.Sum(Function(x) x.PaidAmount)
                    Dim totalRem = list.Sum(Function(x) x.Remainder)
                    Dim suppliersCount = list.Select(Function(x) x.SupplierName).Distinct().Count()
                    SummaryMetrics.Add(CreateMetric("عدد فواتير المشتريات", $"{list.Count:N0} فاتورة", $"عدد الموردين: {suppliersCount:N0} مورد", "📥", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("صافي قيمة المشتريات", $"{totalNet:N2}", $"الخصومات المكتسبة: {totalDisc:N2}", "💰", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المدفوع للموردين", $"{totalPaid:N2}", "المسدد نقداً أو بنكي", "✅", "#10B981", "#ECFDF5", "#A7F3D0"))
                    SummaryMetrics.Add(CreateMetric("إجمالي المتبقي للموردين", $"{totalRem:N2}", "ذمم الموردين المستحقة", "⏳", "#E11D48", "#FFF1F2", "#FECDD3"))

                Case 17, 18 ' تقارير طلبات التوصيل (حسب تاريخ التوصيل / حسب تاريخ الطلب)
                    Dim list = items.OfType(Of ReportTempOrderDelivery)().ToList()
                    Dim deliveredOrders = list.Where(Function(x) x.IsPosted).ToList()
                    Dim draftCount As Integer = list.Count - deliveredOrders.Count
                    Dim deliveredValue As Decimal = deliveredOrders.Sum(Function(x) x.NetAmount)
                    Dim totalNet As Decimal = list.Sum(Function(x) x.NetAmount)
                    Dim totalPaid As Decimal = list.Sum(Function(x) x.PaidAmount)
                    Dim totalRem As Decimal = list.Sum(Function(x) x.Remainder)
                    Dim uniqueCustomers As Integer = list.Select(Function(x) x.CustomerName).Distinct().Count()

                    SummaryMetrics.Add(CreateMetric("الطلبات الموصّلة (المرحّلة)", $"{deliveredOrders.Count:N0} طلب", If(draftCount > 0, $"إجمالي الطلبات: {list.Count:N0} | مسودة: {draftCount:N0}", $"إجمالي الطلبات: {list.Count:N0} | العملاء: {uniqueCustomers:N0}"), "🚚", "#059669", "#ECFDF5", "#A7F3D0"))
                    SummaryMetrics.Add(CreateMetric("قيمة الطلبات الموصّلة", $"{deliveredValue:N2}", If(totalNet <> deliveredValue, $"إجمالي كل الطلبات: {totalNet:N2}", $"الخصومات: {list.Sum(Function(x) x.Discount):N2}"), "💰", "#0284C7", "#F0F9FF", "#BAE6FD"))
                    SummaryMetrics.Add(CreateMetric("إجمالي قيمة الطلبات", $"{totalNet:N2}", $"{list.Count:N0} فاتورة توصيل | {uniqueCustomers:N0} عميل", "🧾", "#2563EB", "#EFF6FF", "#BFDBFE"))
                    SummaryMetrics.Add(CreateMetric("المحصل / المتبقي", $"{totalPaid:N2}", $"المتبقي الآجل: {totalRem:N2}", "💳", If(totalRem > 0, "#E11D48", "#7C3AED"), If(totalRem > 0, "#FFF1F2", "#F5F3FF"), If(totalRem > 0, "#FECDD3", "#DDD6FE")))

                Case 19
                    For Each m In _rawPurchasesDetailedReport.BuildSummaryMetrics(items.OfType(Of RawPurchaseDetailedItem)())
                        SummaryMetrics.Add(m)
                    Next

                Case 20
                    For Each m In _rawPurchasesSummaryReport.BuildSummaryMetrics(items.OfType(Of RawPurchaseSummaryItem)())
                        SummaryMetrics.Add(m)
                    Next

                Case 21
                    For Each m In _transfersDetailedReport.BuildSummaryMetrics(items.OfType(Of WarehouseTransferDetailedItem)())
                        SummaryMetrics.Add(m)
                    Next

                Case 22
                    For Each m In _transfersByProductReport.BuildSummaryMetrics(items.OfType(Of WarehouseTransferByProductItem)())
                        SummaryMetrics.Add(m)
                    Next

                Case 23
                    For Each m In _rawRecipeConsumptionReport.BuildSummaryMetrics(items.OfType(Of RawRecipeConsumptionItem)())
                        SummaryMetrics.Add(m)
                    Next
            End Select
        End Sub

        Private Sub SyncJournalDebtAgingSummaryBar()
            SummaryMetrics.Clear()
            For Each m In JournalDebtAgingVM.BuildSummaryMetrics()
                SummaryMetrics.Add(m)
            Next
        End Sub

        Private Function CreateMetric(title As String, valueText As String, subText As String, icon As String, accent As String, bg As String, border As String) As ReportSummaryMetric
            Return New ReportSummaryMetric() With {
                .Title = title,
                .ValueText = valueText,
                .SubText = subText,
                .Icon = icon,
                .AccentColor = accent,
                .BgColor = bg,
                .BorderColor = border
            }
        End Function

        ' =======================================================
        ' Custom UserControl Header & Row Builder for All 15 Reports
        ' =======================================================
        Private Sub BuildHeadersAndRowsForActiveReport()
            CurrentReportHeaders.Clear()
            _allConvertedRows.Clear()

            Select Case SelectedReportTab
                Case 0 ' أرباح الأصناف
                    AddHeader("الباركود", 1.0)
                    AddHeader("اسم الصنف", 2.0)
                    AddHeader("المخزن / الفرع", 1.3)
                    AddHeader("الكمية المباعة", 1.0)
                    AddHeader("إجمالي الإيرادات", 1.15)
                    AddHeader("إجمالي التكلفة", 1.15)
                    AddHeader("صافي الربح", 1.2, True, "#10B981")
                    AddHeader("هامش الربح %", 0.95)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportProductProfit)()
                        Dim whDisplay As String = If(String.IsNullOrWhiteSpace(item.WarehouseName), "جميع الفروع والمخازن", item.WarehouseName)
                        Dim row As New ReportRowItem() With {
                            .RowNumber = idx,
                            .IsEvenRow = (idx Mod 2 = 0),
                            .RawItem = item,
                            .SearchableText = $"{item.Barcode} {item.ProductName} {item.UnitName} {whDisplay}"
                        }
                        row.Cells.Add(CreateCell(If(String.IsNullOrEmpty(item.Barcode), "-", item.Barcode), 1.0, "#475569"))
                        row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 2.0, "#0F172A", True))
                        row.Cells.Add(CreateBadgeCell(whDisplay, 1.3, "#1D4ED8", "#EFF6FF", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.TotalQtySold.ToString("N2"), 1.0, "#1E293B", True, "Center", item.UnitName))
                        row.Cells.Add(CreateCell(item.TotalRevenue.ToString("N2"), 1.15, "#0284C7", True))
                        row.Cells.Add(CreateCell(item.TotalCost.ToString("N2"), 1.15, "#64748B"))
                        row.Cells.Add(CreateProfitBadgeCell(item.NetProfit, 1.2))
                        row.Cells.Add(CreateBadgeCell($"{item.ProfitMarginPercent:N1}%", 0.95, If(item.ProfitMarginPercent >= 0, "#0369A1", "#B91C1C"), If(item.ProfitMarginPercent >= 0, "#E0F2FE", "#FEE2E2"), If(item.ProfitMarginPercent >= 0, "#BAE6FD", "#FECACA")))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 1 ' أرباح الفواتير
                    AddHeader("رقم الفاتورة", 0.9)
                    AddHeader("التاريخ", 1.2)
                    AddHeader("العميل", 1.7)
                    AddHeader("المخزن", 1.2)
                    AddHeader("الكاشير", 1.1)
                    AddHeader("الإجمالي", 1.0)
                    AddHeader("الخصم", 0.9)
                    AddHeader("الصافي", 1.1)
                    AddHeader("التكلفة", 1.1)
                    AddHeader("صافي الربح", 1.2, True, "#10B981")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportInvoiceProfit)()
                        Dim whDisplay = If(String.IsNullOrWhiteSpace(item.WarehouseName), "غير محدد", item.WarehouseName)
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.InvID} {item.CustomerName} {whDisplay} {item.CashierName} {item.InvDate:yyyy/MM/dd}"}
                        row.Cells.Add(CreateBadgeCell($"#{item.InvID}", 0.9, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.InvDate.ToString("yyyy/MM/dd HH:mm"), 1.2, "#475569"))
                        row.Cells.Add(CreateCell(item.CustomerName, 1.7, "#0F172A", True))
                        row.Cells.Add(CreateCell(whDisplay, 1.2, "#0F766E", True))
                        row.Cells.Add(CreateCell(item.CashierName, 1.1, "#475569"))
                        row.Cells.Add(CreateCell(item.TotalAmount.ToString("N2"), 1.0, "#334155"))
                        row.Cells.Add(CreateCell(item.Discount.ToString("N2"), 0.9, "#E11D48"))
                        row.Cells.Add(CreateCell(item.NetAmount.ToString("N2"), 1.1, "#0284C7", True))
                        row.Cells.Add(CreateCell(item.TotalCost.ToString("N2"), 1.1, "#64748B"))
                        row.Cells.Add(CreateProfitBadgeCell(item.NetProfit, 1.2))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 2 ' المبيعات اليومية / الشهرية
                    AddHeader("الفترة / التاريخ", 1.4)
                    AddHeader("عدد الفواتير", 1.0)
                    AddHeader("المبيعات الكلية", 1.2)
                    AddHeader("إجمالي الخصم", 1.0)
                    AddHeader("صافي المبيعات", 1.3, True, "#2563EB")
                    AddHeader("المدفوع (كاش/شبكة)", 1.3, True, "#10B981")
                    AddHeader("الآجل المتبقي", 1.2, True, "#E11D48")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportSalesSummary)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.PeriodLabel}"}
                        row.Cells.Add(CreateCell(item.PeriodLabel, 1.4, "#0F172A", True))
                        row.Cells.Add(CreateBadgeCell($"{item.InvoiceCount} فاتورة", 1.0, "#1E40AF", "#EFF6FF", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.TotalGrossSales.ToString("N2"), 1.2, "#334155"))
                        row.Cells.Add(CreateCell(item.TotalDiscounts.ToString("N2"), 1.0, "#D97706"))
                        row.Cells.Add(CreateCell(item.TotalNetSales.ToString("N2"), 1.3, "#2563EB", True))
                        row.Cells.Add(CreateBadgeCell(item.TotalPaid.ToString("N2"), 1.3, "#047857", "#ECFDF5", "#A7F3D0"))
                        row.Cells.Add(CreateBadgeCell(item.TotalRemainder.ToString("N2"), 1.2, If(item.TotalRemainder > 0, "#BE123C", "#475569"), If(item.TotalRemainder > 0, "#FFF1F2", "#F1F5F9"), If(item.TotalRemainder > 0, "#FECDD3", "#E2E8F0")))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 3 ' أقوى العملاء
                    AddHeader("اسم العميل", 2.0)
                    AddHeader("رقم الهاتف", 1.2)
                    AddHeader("عدد الفواتير", 1.0)
                    AddHeader("إجمالي المشتريات", 1.3, True, "#2563EB")
                    AddHeader("إجمالي المسدد", 1.3, True, "#10B981")
                    AddHeader("المتبقي بالذمة", 1.3, True, "#E11D48")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportTopCustomer)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.PartnerName} {item.Phone} {item.TotalInvoices} {item.TotalPurchases:N2} {item.TotalPaid:N2} {item.TotalRemainder:N2}"}
                        row.Cells.Add(CreateCell(item.PartnerName, 2.0, "#0F172A", True))
                        row.Cells.Add(CreateCell(If(String.IsNullOrEmpty(item.Phone), "-", item.Phone), 1.2, "#475569"))
                        row.Cells.Add(CreateBadgeCell($"{item.TotalInvoices} فاتورة", 1.0, "#1E40AF", "#EFF6FF", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.TotalPurchases.ToString("N2"), 1.3, "#2563EB", True))
                        row.Cells.Add(CreateCell(item.TotalPaid.ToString("N2"), 1.3, "#10B981", True))
                        row.Cells.Add(CreateBadgeCell(item.TotalRemainder.ToString("N2"), 1.3, If(item.TotalRemainder > 0, "#BE123C", "#047857"), If(item.TotalRemainder > 0, "#FFF1F2", "#ECFDF5"), If(item.TotalRemainder > 0, "#FECDD3", "#A7F3D0")))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 4 ' أعمار الديون
                    AddHeader("رقم الفاتورة", 0.9)
                    AddHeader("التاريخ", 1.1)
                    AddHeader("اسم العميل", 1.7)
                    AddHeader("الهاتف", 1.0)
                    AddHeader("أصل الفاتورة", 1.0)
                    AddHeader("المدفوع", 1.0)
                    AddHeader("الدين المتبقي", 1.1, True, "#E11D48")
                    AddHeader("أيام التأخير", 0.9)
                    AddHeader("الفئة العمرية", 1.2)
                    AddHeader("الملاحظات", 1.8)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportUnpaidInvoice)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.InvID} {item.InvDate:yyyy/MM/dd} {item.CustomerName} {item.Phone} {item.AgingCategory} {item.Notes} {item.UnpaidBalance:N2}"}
                        row.Cells.Add(CreateBadgeCell($"#{item.InvID}", 0.9, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.InvDate.ToString("yyyy/MM/dd"), 1.1, "#475569"))
                        row.Cells.Add(CreateCell(item.CustomerName, 1.7, "#0F172A", True))
                        row.Cells.Add(CreateCell(If(String.IsNullOrEmpty(item.Phone), "-", item.Phone), 1.0, "#475569"))
                        row.Cells.Add(CreateCell(item.NetAmount.ToString("N2"), 1.0, "#334155"))
                        row.Cells.Add(CreateCell(item.PaidAmount.ToString("N2"), 1.0, "#10B981"))
                        row.Cells.Add(CreateBadgeCell(item.UnpaidBalance.ToString("N2"), 1.1, "#BE123C", "#FFF1F2", "#FECDD3"))
                        row.Cells.Add(CreateCell($"{item.DaysOverdue} يوم", 0.9, "#D97706", True, "Center"))
                        row.Cells.Add(CreateBadgeCell(item.AgingCategory, 1.2, "#9A3412", "#FFEDD5", "#FED7AA"))
                        row.Cells.Add(CreateCell(If(String.IsNullOrWhiteSpace(item.Notes), "-", item.Notes), 1.8, "#475569"))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 5 ' جرد وتقييم المخزون
                    AddHeader("المستودع / الفرع", 1.4)
                    AddHeader("الباركود", 1.1)
                    AddHeader("اسم الصنف", 2.0)
                    AddHeader("التصنيف", 1.2)
                    AddHeader("الوحدة", 0.9)
                    AddHeader("الكمية المتوفرة", 1.1, True, "#2563EB")
                    AddHeader("متوسط التكلفة", 1.1)
                    AddHeader("إجمالي قيمة التكلفة", 1.4, True, "#7C3AED")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportInventoryValuation)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.WarehouseName} {item.Barcode} {item.ProductName} {item.UnitName} {item.CategoryName}"}
                        row.Cells.Add(CreateBadgeCell(item.WarehouseName, 1.4, "#1E40AF", "#EFF6FF", "#BFDBFE"))
                        row.Cells.Add(CreateCell(If(String.IsNullOrEmpty(item.Barcode), "-", item.Barcode), 1.1, "#475569"))
                        row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 2.0, "#0F172A", True))
                        row.Cells.Add(CreateCell(item.CategoryName, 1.2, "#475569"))
                        row.Cells.Add(CreateCell(item.UnitName, 0.9, "#64748B", False, "Center"))
                        row.Cells.Add(CreateCell(item.CurrentQty.ToString("N2"), 1.1, "#2563EB", True, "Center"))
                        row.Cells.Add(CreateCell(item.AvgCostPrice.ToString("N2"), 1.1, "#334155"))
                        row.Cells.Add(CreateBadgeCell(item.TotalCostValue.ToString("N2"), 1.4, "#6D28D9", "#F5F3FF", "#DDD6FE"))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 6 ' الأصناف الراكدة
                    AddHeader("الباركود", 1.2)
                    AddHeader("اسم الصنف", 2.2)
                    AddHeader("التصنيف", 1.4)
                    AddHeader("الرصيد الحالي بالمخازن", 1.3)
                    AddHeader("تاريخ آخر بيع", 1.3)
                    AddHeader("أيام التوقف والركود", 1.3, True, "#E11D48")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportSlowMovingStock)()
                        Dim lastDateStr As String = If(item.LastSaleDate.HasValue, item.LastSaleDate.Value.ToString("yyyy/MM/dd"), "لم يُبع مطلقاً")
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.Barcode} {item.ProductName} {item.UnitName} {item.CategoryName}"}
                        row.Cells.Add(CreateCell(If(String.IsNullOrEmpty(item.Barcode), "-", item.Barcode), 1.2, "#475569"))
                        row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 2.2, "#0F172A", True))
                        row.Cells.Add(CreateCell(item.CategoryName, 1.4, "#475569"))
                        row.Cells.Add(CreateCell(item.CurrentQty.ToString("N2"), 1.3, "#2563EB", True, "Center", item.UnitName))
                        row.Cells.Add(CreateCell(lastDateStr, 1.3, "#64748B"))
                        row.Cells.Add(CreateBadgeCell($"{item.DaysSinceLastSale} يوم", 1.3, "#BE123C", "#FFF1F2", "#FECDD3"))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 7 ' حركة صنف في مستودع
                    AddHeader("التاريخ والوقت", 1.3)
                    AddHeader("نوع الحركة", 1.45)
                    AddHeader("رقم المرجع", 0.95)
                    AddHeader("الجهة / الوصفة والطرف المعني", 1.85)
                    AddHeader("الكمية المتحركة", 1.1)
                    AddHeader("الرصيد التراكمي", 1.2, True, "#2563EB")
                    AddHeader("التكلفة / السعر", 1.0)
                    AddHeader("المستخدم", 1.1)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportStockMovement)()
                        Dim refLabel As String = If(String.IsNullOrWhiteSpace(item.ReferenceNo), $"#{item.InvID}", item.ReferenceNo)
                        Dim row As New ReportRowItem() With {
                            .RowNumber = idx,
                            .IsEvenRow = (idx Mod 2 = 0),
                            .RawItem = item,
                            .SearchableText = $"{item.MovementType} {refLabel} {item.PartnerName} {item.ParentProductName} {item.ParentUnitName} {item.UnitName} {item.CashierName}"
                        }
                        row.Cells.Add(CreateCell(item.MovementDate.ToString("yyyy/MM/dd HH:mm"), 1.3, "#475569"))
                        row.Cells.Add(CreateBadgeCell(item.MovementType, 1.45, If(item.QtyMoved >= 0, "#047857", "#BE123C"), If(item.QtyMoved >= 0, "#ECFDF5", "#FFF1F2"), If(item.QtyMoved >= 0, "#A7F3D0", "#FECDD3")))
                        row.Cells.Add(CreateCell(refLabel, 0.95, "#334155", True, "Center"))
                        row.Cells.Add(CreateCell(item.PartnerName, 1.85, "#0F172A", True))
                        Dim qtyNumStr As String = If(item.QtyMoved > 0, $"+{item.QtyMoved:N3}", item.QtyMoved.ToString("N3"))
                        Dim qtyStr As String = If(String.IsNullOrWhiteSpace(item.UnitName), qtyNumStr, $"{qtyNumStr} {item.UnitName}")
                        row.Cells.Add(CreateCell(qtyStr, 1.1, If(item.QtyMoved >= 0, "#10B981", "#E11D48"), True, "Center"))
                        Dim balDisplayStr As String = If(String.IsNullOrWhiteSpace(item.UnitName), item.RunningBalance.ToString("N3"), $"{item.RunningBalance:N3} {item.UnitName}")
                        row.Cells.Add(CreateBadgeCell(balDisplayStr, 1.2, "#1D4ED8", "#EFF6FF", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.UnitPrice.ToString("N3"), 1.0, "#334155"))
                        row.Cells.Add(CreateCell(item.CashierName, 1.1, "#64748B"))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 8 ' تحليل المصروفات
                    AddHeader("كود الحساب", 1.1)
                    AddHeader("اسم حساب المصروف", 2.2)
                    AddHeader("عدد السندات / القيود", 1.2)
                    AddHeader("إجمالي المصروفات المنصرفة", 1.5, True, "#E11D48")
                    AddHeader("تاريخ آخر صرف", 1.3)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportExpenseAnalysis)()
                        Dim lastDateStr As String = If(item.LastExpenseDate > DateTime.MinValue, item.LastExpenseDate.ToString("yyyy/MM/dd"), "-")
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.AccountCode} {item.ExpenseCategory}"}
                        row.Cells.Add(CreateBadgeCell(item.AccountCode, 1.1, "#475569", "#F1F5F9", "#E2E8F0"))
                        row.Cells.Add(CreateCell(item.ExpenseCategory, 2.2, "#0F172A", True))
                        row.Cells.Add(CreateCell($"{item.VoucherCount} عملية", 1.2, "#334155", True, "Center"))
                        row.Cells.Add(CreateBadgeCell(item.TotalExpenses.ToString("N2"), 1.5, "#BE123C", "#FFF1F2", "#FECDD3"))
                        row.Cells.Add(CreateCell(lastDateStr, 1.3, "#64748B"))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 9 ' عروض الأسعار
                    AddHeader("رقم العرض", 0.9)
                    AddHeader("تاريخ العرض", 1.2)
                    AddHeader("تاريخ الانتهاء", 1.2)
                    AddHeader("اسم العميل", 2.0)
                    AddHeader("عدد الأصناف", 1.0)
                    AddHeader("إجمالي قيمة العرض", 1.3, True, "#2563EB")
                    AddHeader("حالة العرض", 1.2)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportQuotationStatus)()
                        Dim expStr As String = If(item.ExpiryDate.HasValue, item.ExpiryDate.Value.ToString("yyyy/MM/dd"), "-")
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.QuoteID} {item.CustomerName} {item.QuoteStatus}"}
                        row.Cells.Add(CreateBadgeCell($"#{item.QuoteID}", 0.9, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.QuoteDate.ToString("yyyy/MM/dd"), 1.2, "#475569"))
                        row.Cells.Add(CreateCell(expStr, 1.2, "#64748B"))
                        row.Cells.Add(CreateCell(item.CustomerName, 2.0, "#0F172A", True))
                        row.Cells.Add(CreateCell($"{item.ItemsCount} صنف", 1.0, "#334155", True, "Center"))
                        row.Cells.Add(CreateCell(item.TotalAmount.ToString("N2"), 1.3, "#2563EB", True))
                        row.Cells.Add(CreateBadgeCell(item.QuoteStatus, 1.2, "#047857", "#ECFDF5", "#A7F3D0"))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 10 ' ملخص ربحية العملاء
                    AddHeader("اسم العميل", 2.2)
                    AddHeader("عدد الفواتير", 1.0)
                    AddHeader("إجمالي المبيعات", 1.4, True, "#2563EB")
                    AddHeader("تكلفة البضاعة المباعة", 1.4)
                    AddHeader("صافي الربح المحقق", 1.4, True, "#10B981")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportCustomerSalesSummary)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.PartnerName}"}
                        row.Cells.Add(CreateCell(item.PartnerName, 2.2, "#0F172A", True))
                        row.Cells.Add(CreateBadgeCell($"{item.InvoiceCount} فاتورة", 1.0, "#1E40AF", "#EFF6FF", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.TotalSales.ToString("N2"), 1.4, "#2563EB", True))
                        row.Cells.Add(CreateCell(item.TotalCOGS.ToString("N2"), 1.4, "#64748B"))
                        row.Cells.Add(CreateProfitBadgeCell(item.TotalProfit, 1.4))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 11 ' تفاصيل أرباح فواتير العميل
                    AddHeader("رقم الفاتورة", 0.9)
                    AddHeader("التاريخ", 1.25)
                    AddHeader("اسم العميل", 1.6)
                    AddHeader("رقم المرجع", 1.0)
                    AddHeader("الإجمالي", 1.1)
                    AddHeader("الخصم", 0.9)
                    AddHeader("الصافي", 1.15, True, "#2563EB")
                    AddHeader("تكلفة البضاعة", 1.15)
                    AddHeader("صافي الربح", 1.25, True, "#10B981")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportCustomerInvoiceDetail)()
                        Dim custDisplay As String = If(String.IsNullOrWhiteSpace(item.PartnerName), "عميل نقدي", item.PartnerName)
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.InvID} {custDisplay} {item.ReferenceNo} {item.InvDate:yyyy/MM/dd}"}
                        row.Cells.Add(CreateBadgeCell($"#{item.InvID}", 0.9, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.InvDate.ToString("yyyy/MM/dd HH:mm"), 1.25, "#475569"))
                        row.Cells.Add(CreateCell(custDisplay, 1.6, "#0F172A", True))
                        row.Cells.Add(CreateCell(If(String.IsNullOrEmpty(item.ReferenceNo), "-", item.ReferenceNo), 1.0, "#64748B"))
                        row.Cells.Add(CreateCell(item.TotalAmount.ToString("N2"), 1.1, "#334155"))
                        row.Cells.Add(CreateCell(item.Discount.ToString("N2"), 0.9, "#E11D48"))
                        row.Cells.Add(CreateCell(item.NetAmount.ToString("N2"), 1.15, "#2563EB", True))
                        row.Cells.Add(CreateCell(item.TotalCOGS.ToString("N2"), 1.15, "#64748B"))
                        row.Cells.Add(CreateProfitBadgeCell(item.Profit, 1.25))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 12 ' ربحية أصناف العميل
                    AddHeader("اسم العميل", 1.8)
                    AddHeader("اسم الصنف", 2.0)
                    AddHeader("إجمالي الكمية", 1.1)
                    AddHeader("إجمالي قيمة المبيعات", 1.3, True, "#2563EB")
                    AddHeader("إجمالي التكلفة", 1.3)
                    AddHeader("صافي الربح", 1.3, True, "#10B981")

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportCustomerProductSale)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.PartnerName} {item.ProductName} {item.UnitName}"}
                        row.Cells.Add(CreateCell(item.PartnerName, 1.8, "#0F172A", True))
                        row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 2.0, "#1E293B", True))
                        row.Cells.Add(CreateCell(item.TotalQty.ToString("N2"), 1.1, "#2563EB", True, "Center", item.UnitName))
                        row.Cells.Add(CreateCell(item.TotalSalesValue.ToString("N2"), 1.3, "#0284C7", True))
                        row.Cells.Add(CreateCell(item.TotalCostValue.ToString("N2"), 1.3, "#64748B"))
                        row.Cells.Add(CreateProfitBadgeCell(item.NetProfit, 1.3))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 13 ' تقرير الهالك والتوالف
                    AddHeader("رقم السند", 0.8)
                    AddHeader("التاريخ", 1.1)
                    AddHeader("المخزن", 1.3)
                    AddHeader("الباركود", 1.1)
                    AddHeader("اسم الصنف", 1.8)
                    AddHeader("الكمية التالفة", 1.0)
                    AddHeader("تكلفة الوحدة", 1.0)
                    AddHeader("إجمالي الخسارة", 1.2, True, "#E11D48")
                    AddHeader("الحالة", 0.9)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportWastageItem)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.WastageID} {item.WarehouseName} {item.ProductCode} {item.ProductName} {item.UnitName} {item.Notes}"}
                        row.Cells.Add(CreateBadgeCell($"#{item.WastageID}", 0.8, "#475569", "#F1F5F9", "#E2E8F0"))
                        row.Cells.Add(CreateCell(item.WastageDate.ToString("yyyy/MM/dd"), 1.1, "#475569"))
                        row.Cells.Add(CreateCell(item.WarehouseName, 1.3, "#1E293B", True))
                        row.Cells.Add(CreateCell(If(String.IsNullOrEmpty(item.ProductCode), "-", item.ProductCode), 1.1, "#64748B"))
                        row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 1.8, "#0F172A", True, "Left", item.Notes))
                        row.Cells.Add(CreateCell(item.Quantity.ToString("N3"), 1.0, "#D97706", True, "Center", item.UnitName))
                        row.Cells.Add(CreateCell(item.CostPrice.ToString("N3"), 1.0, "#475569"))
                        row.Cells.Add(CreateBadgeCell(item.TotalCost.ToString("N3"), 1.2, "#BE123C", "#FFF1F2", "#FECDD3"))
                        row.Cells.Add(CreateBadgeCell(item.StatusText, 0.9, If(item.IsPosted, "#047857", "#B45309"), If(item.IsPosted, "#ECFDF5", "#FFFBEB"), If(item.IsPosted, "#A7F3D0", "#FDE68A")))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 14 ' تقرير مبيعات الفروع والمخازن (الجديد)
                    AddHeader("الفرع / المخزن", 1.8)
                    AddHeader("عدد الفواتير", 1.0)
                    AddHeader("إجمالي المبيعات", 1.2)
                    AddHeader("الخصومات", 0.9)
                    AddHeader("صافي المبيعات", 1.3, True, "#2563EB")
                    AddHeader("المحصل (مدفوع)", 1.2, True, "#10B981")
                    AddHeader("الآجل المتبقي", 1.1, True, "#E11D48")
                    AddHeader("التكلفة", 1.1)
                    AddHeader("صافي الربح", 1.3, True, "#10B981")
                    AddHeader("حصة الفرع %", 1.0)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportWarehouseSales)()
                        Dim row As New ReportRowItem() With {.RowNumber = idx, .IsEvenRow = (idx Mod 2 = 0), .RawItem = item, .SearchableText = $"{item.WarehouseID} {item.WarehouseName}"}
                        row.Cells.Add(CreateCell($"🏬 {item.WarehouseName}", 1.8, "#0F172A", True, "Left", $"كود الفرع/المخزن: #{item.WarehouseID}"))
                        row.Cells.Add(CreateBadgeCell($"{item.InvoiceCount} فاتورة", 1.0, "#1E40AF", "#EFF6FF", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.TotalGrossSales.ToString("N2"), 1.2, "#334155"))
                        row.Cells.Add(CreateCell(item.TotalDiscounts.ToString("N2"), 0.9, "#D97706"))
                        row.Cells.Add(CreateCell(item.TotalNetSales.ToString("N2"), 1.3, "#2563EB", True))
                        row.Cells.Add(CreateCell(item.TotalPaid.ToString("N2"), 1.2, "#059669", True))
                        row.Cells.Add(CreateCell(item.TotalRemainder.ToString("N2"), 1.1, If(item.TotalRemainder > 0, "#E11D48", "#64748B"), item.TotalRemainder > 0))
                        row.Cells.Add(CreateCell(item.TotalCost.ToString("N2"), 1.1, "#64748B"))
                        row.Cells.Add(CreateProfitBadgeCell(item.NetProfit, 1.3))
                        row.Cells.Add(CreateBadgeCell($"{item.SalesSharePercent:N1}%", 1.0, "#6D28D9", "#F5F3FF", "#DDD6FE"))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 15 ' تقرير فواتير المشتريات
                    AddHeader("رقم الفاتورة", 0.9)
                    AddHeader("التاريخ", 1.2)
                    AddHeader("المورد", 1.8)
                    AddHeader("المخزن", 1.2)
                    AddHeader("الأصناف", 0.8)
                    AddHeader("الإجمالي", 1.0)
                    AddHeader("الخصم", 0.9)
                    AddHeader("الصافي", 1.1, True, "#2563EB")
                    AddHeader("المدفوع", 1.1, True, "#10B981")
                    AddHeader("المتبقي", 1.1, True, "#E11D48")
                    AddHeader("الحالة", 0.9)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportPurchaseInvoice)()
                        Dim subInfo As String = If(Not String.IsNullOrWhiteSpace(item.ReferenceNo) AndAlso item.ReferenceNo <> "-", $"مرجع: {item.ReferenceNo}", "")
                        If Not String.IsNullOrWhiteSpace(item.Notes) Then
                            subInfo = If(String.IsNullOrEmpty(subInfo), item.Notes, $"{subInfo} | {item.Notes}")
                        End If
                        Dim row As New ReportRowItem() With {
                            .RowNumber = idx,
                            .IsEvenRow = (idx Mod 2 = 0),
                            .RawItem = item,
                            .SearchableText = $"{item.InvID} {item.ReferenceNo} {item.SupplierName} {item.SupplierPhone} {item.WarehouseName} {item.UserName} {item.InvDate:yyyy/MM/dd}"
                        }
                        row.Cells.Add(CreateBadgeCell($"#{item.InvID}", 0.9, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                        row.Cells.Add(CreateCell(item.InvDate.ToString("yyyy/MM/dd HH:mm"), 1.2, "#475569"))
                        row.Cells.Add(CreateCell(item.SupplierName, 1.8, "#0F172A", True, "Left", subInfo))
                        row.Cells.Add(CreateCell(item.WarehouseName, 1.2, "#475569"))
                        row.Cells.Add(CreateCell($"{item.ItemsCount} صنف", 0.8, "#334155", True, "Center"))
                        row.Cells.Add(CreateCell(item.TotalAmount.ToString("N2"), 1.0, "#334155"))
                        row.Cells.Add(CreateCell(item.Discount.ToString("N2"), 0.9, "#D97706"))
                        row.Cells.Add(CreateCell(item.NetAmount.ToString("N2"), 1.1, "#2563EB", True))
                        row.Cells.Add(CreateCell(item.PaidAmount.ToString("N2"), 1.1, "#059669", True))
                        row.Cells.Add(CreateBadgeCell(item.Remainder.ToString("N2"), 1.1, If(item.Remainder > 0, "#BE123C", "#475569"), If(item.Remainder > 0, "#FFF1F2", "#F1F5F9"), If(item.Remainder > 0, "#FECDD3", "#E2E8F0")))
                        row.Cells.Add(CreateBadgeCell(item.StatusText, 0.9, If(item.IsPosted, "#047857", "#B45309"), If(item.IsPosted, "#ECFDF5", "#FFFBEB"), If(item.IsPosted, "#A7F3D0", "#FDE68A")))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 17, 18 ' تقارير طلبات التوصيل (تاريخ التوصيل / تاريخ الطلب)
                    AddHeader("رقم الفاتورة", 0.85)
                    AddHeader("تاريخ التوصيل", 1.15, SelectedReportTab = 17, "#0284C7")
                    AddHeader("تاريخ الطلب", 1.1, SelectedReportTab = 18, "#0284C7")
                    AddHeader("العميل والتواصل", 1.7)
                    AddHeader("المخزن", 1.0)
                    AddHeader("الأصناف", 0.7)
                    AddHeader("الإجمالي", 0.95)
                    AddHeader("الخصم", 0.8)
                    AddHeader("قيمة الطلب", 1.1, True, "#2563EB")
                    AddHeader("المدفوع", 1.0, True, "#10B981")
                    AddHeader("المتبقي", 1.0, True, "#E11D48")
                    AddHeader("الحالة", 1.05)

                    Dim idx As Integer = 1
                    For Each item In _allReportData.OfType(Of ReportTempOrderDelivery)()
                        Dim deliveryDateStr As String = If(item.DeliveryDate.HasValue, item.DeliveryDate.Value.ToString("yyyy/MM/dd"), "-")
                        Dim deliverySubStr As String = If(Not String.IsNullOrWhiteSpace(item.DeliveryTime) AndAlso item.DeliveryTime <> "-", $"الوقت: {item.DeliveryTime}", "")
                        Dim contactParts As New List(Of String)()
                        If Not String.IsNullOrWhiteSpace(item.Phone) AndAlso item.Phone <> "-" Then contactParts.Add(item.Phone)
                        If Not String.IsNullOrWhiteSpace(item.Address) AndAlso item.Address <> "-" Then contactParts.Add(item.Address)
                        Dim customerSubInfo As String = String.Join(" | ", contactParts)

                        Dim row As New ReportRowItem() With {
                            .RowNumber = idx,
                            .IsEvenRow = (idx Mod 2 = 0),
                            .RawItem = item,
                            .SearchableText = $"{item.InvID} {item.CustomerName} {item.PartnerName} {item.Phone} {item.Address} {item.WarehouseName} {item.UserName} {deliveryDateStr} {item.DeliveryTime} {item.InvDate:yyyy/MM/dd} {item.Notes} {item.StatusText}"
                        }
                        row.Cells.Add(CreateBadgeCell($"#{item.InvID}", 0.85, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                        row.Cells.Add(CreateCell(deliveryDateStr, 1.15, If(SelectedReportTab = 17, "#0369A1", "#334155"), SelectedReportTab = 17, "Left", deliverySubStr))
                        row.Cells.Add(CreateCell(item.InvDate.ToString("yyyy/MM/dd HH:mm"), 1.1, If(SelectedReportTab = 18, "#0369A1", "#475569"), SelectedReportTab = 18))
                        row.Cells.Add(CreateCell(item.CustomerName, 1.7, "#0F172A", True, "Left", customerSubInfo))
                        row.Cells.Add(CreateCell(item.WarehouseName, 1.0, "#475569"))
                        row.Cells.Add(CreateCell($"{item.ItemsCount} صنف", 0.7, "#334155", True, "Center"))
                        row.Cells.Add(CreateCell(item.TotalAmount.ToString("N2"), 0.95, "#334155"))
                        row.Cells.Add(CreateCell(item.Discount.ToString("N2"), 0.8, "#D97706"))
                        row.Cells.Add(CreateCell(item.NetAmount.ToString("N2"), 1.1, "#2563EB", True))
                        row.Cells.Add(CreateCell(item.PaidAmount.ToString("N2"), 1.0, "#059669", True))
                        row.Cells.Add(CreateBadgeCell(item.Remainder.ToString("N2"), 1.0, If(item.Remainder > 0, "#BE123C", "#475569"), If(item.Remainder > 0, "#FFF1F2", "#F1F5F9"), If(item.Remainder > 0, "#FECDD3", "#E2E8F0")))
                        row.Cells.Add(CreateBadgeCell(item.StatusText, 1.05, If(item.IsPosted, "#047857", "#B45309"), If(item.IsPosted, "#ECFDF5", "#FFFBEB"), If(item.IsPosted, "#A7F3D0", "#FDE68A")))
                        _allConvertedRows.Add(row)
                        idx += 1
                    Next

                Case 19
                    For Each h In _rawPurchasesDetailedReport.BuildHeaders()
                        CurrentReportHeaders.Add(h)
                    Next
                    For Each r In _rawPurchasesDetailedReport.BuildRows(_allReportData.OfType(Of RawPurchaseDetailedItem)())
                        _allConvertedRows.Add(r)
                    Next

                Case 20
                    For Each h In _rawPurchasesSummaryReport.BuildHeaders()
                        CurrentReportHeaders.Add(h)
                    Next
                    For Each r In _rawPurchasesSummaryReport.BuildRows(_allReportData.OfType(Of RawPurchaseSummaryItem)())
                        _allConvertedRows.Add(r)
                    Next

                Case 21
                    For Each h In _transfersDetailedReport.BuildHeaders()
                        CurrentReportHeaders.Add(h)
                    Next
                    For Each r In _transfersDetailedReport.BuildRows(_allReportData.OfType(Of WarehouseTransferDetailedItem)())
                        _allConvertedRows.Add(r)
                    Next

                Case 22
                    For Each h In _transfersByProductReport.BuildHeaders()
                        CurrentReportHeaders.Add(h)
                    Next
                    For Each r In _transfersByProductReport.BuildRows(_allReportData.OfType(Of WarehouseTransferByProductItem)())
                        _allConvertedRows.Add(r)
                    Next

                Case 23
                    For Each h In _rawRecipeConsumptionReport.BuildHeaders()
                        CurrentReportHeaders.Add(h)
                    Next
                    For Each r In _rawRecipeConsumptionReport.BuildRows(_allReportData.OfType(Of RawRecipeConsumptionItem)())
                        _allConvertedRows.Add(r)
                    Next
            End Select

            SyncMasterColumnsAndProjection()
        End Sub

        Private Sub SyncMasterColumnsAndProjection()
            _masterHeaders = CurrentReportHeaders.ToList()
            For Each r In _allConvertedRows
                If r.AllCells Is Nothing OrElse r.AllCells.Count = 0 Then
                    r.AllCells = r.Cells.ToList()
                End If
            Next

            Dim preservePrevious As Boolean = (_lastColumnsTabIndex = SelectedReportTab AndAlso ReportColumns IsNot Nothing AndAlso ReportColumns.Count = _masterHeaders.Count)
            Dim prevStates As New Dictionary(Of Integer, Boolean)()
            If preservePrevious Then
                For idx As Integer = 0 To ReportColumns.Count - 1
                    prevStates(idx) = ReportColumns(idx).IsVisible
                Next
            Else
                IsColumnPickerOpen = False
            End If

            If ReportColumns IsNot Nothing Then
                For Each colOpt In ReportColumns
                    RemoveHandler colOpt.PropertyChanged, AddressOf OnReportColumnOptionChanged
                Next
                ReportColumns.Clear()
            Else
                ReportColumns = New ObservableCollection(Of ReportColumnOption)()
            End If

            For i As Integer = 0 To _masterHeaders.Count - 1
                Dim isVis As Boolean = If(preservePrevious AndAlso prevStates.ContainsKey(i), prevStates(i), True)
                Dim opt As New ReportColumnOption() With {
                    .ColumnIndex = i,
                    .ColumnKey = $"COL_{i}",
                    .Title = _masterHeaders(i).Title,
                    .CanHide = True,
                    .IsVisible = isVis
                }
                AddHandler opt.PropertyChanged, AddressOf OnReportColumnOptionChanged
                ReportColumns.Add(opt)
            Next

            _lastColumnsTabIndex = SelectedReportTab
            OnPropertyChanged(NameOf(CanShowColumnPickerButton))
            ApplyColumnVisibilityProjection(raiseColumnsEvent:=False)
        End Sub

        Private Sub OnReportColumnOptionChanged(sender As Object, e As PropertyChangedEventArgs)
            If _isApplyingColumnVisibility Then Return
            If e.PropertyName <> NameOf(ReportColumnOption.IsVisible) Then Return

            If ReportColumns IsNot Nothing AndAlso ReportColumns.All(Function(c) Not c.IsVisible) Then
                Dim toggled = TryCast(sender, ReportColumnOption)
                If toggled IsNot Nothing Then
                    _isApplyingColumnVisibility = True
                    toggled.IsVisible = True
                    _isApplyingColumnVisibility = False
                End If
                Errors.SnapMessageService.ShowWarning("يجب إبقاء عمود واحد على الأقل ظاهراً في التقرير.")
                Return
            End If

            ApplyColumnVisibilityProjection(raiseColumnsEvent:=True)
        End Sub

        Private Sub ExecuteShowAllColumns()
            If ReportColumns Is Nothing Then Return
            _isApplyingColumnVisibility = True
            For Each colOpt In ReportColumns
                colOpt.IsVisible = True
            Next
            _isApplyingColumnVisibility = False
            ApplyColumnVisibilityProjection(raiseColumnsEvent:=True)
        End Sub

        Private Sub ApplyColumnVisibilityProjection(raiseColumnsEvent As Boolean)
            If _masterHeaders Is Nothing OrElse _masterHeaders.Count = 0 Then Return

            Dim visibleIndices = ReportColumns.Where(Function(c) c.IsVisible AndAlso c.ColumnIndex >= 0 AndAlso c.ColumnIndex < _masterHeaders.Count) _
                                              .Select(Function(c) c.ColumnIndex) _
                                              .ToList()
            If visibleIndices.Count = 0 Then
                visibleIndices = Enumerable.Range(0, _masterHeaders.Count).ToList()
            End If

            CurrentReportHeaders.Clear()
            For Each idx In visibleIndices
                CurrentReportHeaders.Add(_masterHeaders(idx))
            Next

            For Each r In _allConvertedRows
                Dim srcCells = If(r.AllCells IsNot Nothing AndAlso r.AllCells.Count > 0, r.AllCells, r.Cells)
                Dim projected As New List(Of ReportCellInfo)(visibleIndices.Count)
                For Each idx In visibleIndices
                    If idx < srcCells.Count Then
                        projected.Add(srcCells(idx))
                    End If
                Next
                r.Cells = projected
            Next

            If raiseColumnsEvent Then
                UpdateReportPagination()
                RaiseEvent ColumnsChanged(Me, EventArgs.Empty)
            End If
        End Sub

        Private Sub AddHeader(title As String, weight As Double, Optional isHighlight As Boolean = False, Optional accentColor As String = "#334155")
            CurrentReportHeaders.Add(New ReportColumnHeader() With {
                .Title = title,
                .WidthWeight = weight,
                .IsHighlight = isHighlight,
                .AccentColor = accentColor
            })
        End Sub

        Private Function CreateCell(text As String, weight As Double, Optional fg As String = "#1E293B", Optional isBold As Boolean = False, Optional align As String = "Left", Optional subText As String = "") As ReportCellInfo
            Return New ReportCellInfo() With {
                .Text = If(text, ""),
                .SubText = If(subText, ""),
                .WidthWeight = weight,
                .ForegroundColor = fg,
                .IsBold = isBold,
                .IsBadge = False,
                .HorizontalAlign = align
            }
        End Function

        Private Function CreateBadgeCell(text As String, weight As Double, fg As String, bg As String, border As String, Optional align As String = "Center") As ReportCellInfo
            Return New ReportCellInfo() With {
                .Text = If(text, ""),
                .WidthWeight = weight,
                .ForegroundColor = fg,
                .IsBold = True,
                .IsBadge = True,
                .BadgeBgColor = bg,
                .BadgeBorderColor = border,
                .HorizontalAlign = align
            }
        End Function

        Private Function CreateProfitBadgeCell(profit As Decimal, weight As Double) As ReportCellInfo
            If profit >= 0 Then
                Return CreateBadgeCell(profit.ToString("N2"), weight, "#047857", "#ECFDF5", "#A7F3D0")
            Else
                Return CreateBadgeCell(profit.ToString("N2"), weight, "#BE123C", "#FFF1F2", "#FECDD3")
            End If
        End Function

    End Class
End Namespace
