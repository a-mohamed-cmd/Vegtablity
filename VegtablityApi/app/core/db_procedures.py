class StoredProcedures:
    """
    A centralized class containing all Stored Procedures used across the application.
    This helps in maintaining consistency, avoiding typos, and documenting database operations.
    """

    # =========================================================================
    # Security & Authentication
    # =========================================================================
    
    # Used to authenticate a user by username and password
    USER_LOGIN = "{CALL [Security].[sp_User_Login] (?, ?)}"

    # Used to list users and resolve fresh user permissions
    USER_GET_ALL = "{CALL [Security].[sp_User_GetAll]}"

    # Used to verify live payment gateway refund permission before calling gateway APIs
    USER_CAN_REFUND_PAYMENT_GATEWAY = "EXEC [Security].[sp_User_CanRefundPaymentGateway] @UserID=?"

    # Used to resolve role permissions (PaymentGatewayInvoices -> CanDelete controls refund)
    PERMISSION_GET_BY_ROLE = "EXEC [Security].[sp_Permission_GetByRole] @RoleID=?"
    
    # Used to verify if a POS machine hardware ID is licensed and active
    DEVICE_LICENSE_CHECK = "SELECT IsActive, ExpiryDate FROM [Security].[DeviceLicenses] WHERE MachineHWID = ?"

    # =========================================================================
    # Shifts Management
    # =========================================================================
    
    # Opens a new shift for the current user and records the starting cash
    SHIFT_OPEN = """
    DECLARE @ShiftID INT;
    EXEC [Sales].[sp_Shift_Open] @UserID=?, @StartingCash=?, @ShiftID=@ShiftID OUTPUT;
    SELECT @ShiftID AS ShiftID;
    """
    
    # Retrieves the currently active shift for the user, if any
    SHIFT_GET_ACTIVE = "EXEC [Sales].[sp_Shift_GetActive] @UserID=?"
    
    # Closes an active shift and records the ending cash
    SHIFT_CLOSE = "EXEC [Sales].[sp_Shift_Close] @ShiftID=?, @EndingCash=?"
    
    # Retrieves a complete summary of the shift (sales, purchases, cash flows)
    SHIFT_GET_SUMMARY = "EXEC [Sales].[sp_Shift_GetSummary] @ShiftID=?"
    
    # Retrieves all vouchers linked to a specific shift
    SHIFT_GET_VOUCHERS = "EXEC [Sales].[sp_Shift_GetVouchers] @ShiftID=?"

    # =========================================================================
    # Products & Inventory
    # =========================================================================
    
    # Accounting
    ACCOUNT_REVENUE = "EXEC [Accounting].[sp_Account_Revenue]"
    ACCOUNT_EXPENSES = "EXEC [Accounting].[sp_Account_Expenses]"
    VOUCHER_GET_ACCOUNTS = "EXEC [Accounting].[sp_GetPaymentAccounts]"
    SP_GET_PARTNER_GENERAL = "EXEC [Sales].[sp_GetCode_PartnerGeneral]"  # جلب بيانات العميل الثابت 'سند مباشر'
    VOUCHER_SAVE = """
        EXEC [Accounting].[sp_Voucher_Save]
            @VoucherID=?, @VoucherType=?, @VoucherDate=?, @PartnerID=?, 
            @AccountID=?, @Amount=?, @Description=?, @PaymentMethod=?, @UserID=?
    """
    
    VOUCHER_GENERAL_SAVE = """
        EXEC [Accounting].[sp_VoucherGeneral_Save]
            @VoucherType=?, @VoucherDate=?, @AccountID=?, @Amount=?, 
            @Description=?, @PaymentMethod=?, @UserID=?, @ShiftID=?
    """
    
    # Searches for products based on a text query
    PRODUCT_SEARCH = "{CALL [Inventory].[sp_Product_Search] (?)}"
    
    # Retrieves all available products
    PRODUCT_GET_ALL = "{CALL [Inventory].[sp_Product_GetAll]}"
    
    # Retrieves a specific product using its barcode or ID
    PRODUCT_GET_BY_BARCODE = "{CALL [Inventory].[sp_Product_GetByBarcode] (?)}"
    PRODUCT_GET_BY_ID = "EXEC [Inventory].[sp_Product_GetByID] @ProductID=?"

    # Retrieves product stock for a specific warehouse
    PRODUCT_STOCK_GET = "EXEC [Inventory].[sp_Stock_GetByProduct] @ProductID=?, @WarehouseID=?"
    
    # Retrieves average cost of a product for a specific warehouse
    PRODUCT_AVGCOST_GET = "EXEC [Inventory].[sp_Inventory_GetAvgCostByProduct] @ProductID=?, @WarehouseID=?"

    # Resolves product cost/price dynamically per InventoryCostingSettings & pricing priority
    PRODUCT_COST_BY_POLICY = "EXEC [Inventory].[sp_Inventory_GetProductCostByPolicy] @ProductID=?, @WarehouseID=?, @Module=?, @PartnerID=?"

    # Retrieves centralized Inventory Costing Settings
    INVENTORY_COSTING_SETTINGS_GET = "EXEC [Settings].[sp_InventoryCostingSettings_Get]"
    INVENTORY_COSTING_SETTINGS_SAVE = """
        EXEC [Settings].[sp_InventoryCostingSettings_Save]
            @RecipeCostCalculationMode=?,
            @TransferRawNormalCostMode=?,
            @TransferManufacturedCostMode=?,
            @WastageCostMode=?,
            @StockTakeCostMode=?,
            @ManufacturedCostPriorityMode=?,
            @FilterTransferProductsByWarehouseStock=?
    """

    # Product filtering procedures
    PRODUCT_GET_FOR_PURCHASE = "EXEC [Inventory].[sp_Product_GetForPurchase]"
    PRODUCT_GET_FOR_SALES = "EXEC [Inventory].[sp_Product_GetForSales]"
    PRODUCT_GET_FOR_RECIPE_INGREDIENTS = "EXEC [Inventory].[sp_Product_GetForRecipeIngredients] @WarehouseID=?, @IncludeManufactured=?, @OnlyPositiveStock=?, @ForStockTake=?"
    PRODUCT_GET_FOR_RECIPE_INGREDIENTS_3P = "EXEC [Inventory].[sp_Product_GetForRecipeIngredients] @WarehouseID=?, @IncludeManufactured=?, @OnlyPositiveStock=?"
    PRODUCT_GET_FOR_RECIPE_INGREDIENTS_1P = "EXEC [Inventory].[sp_Product_GetForRecipeIngredients] @WarehouseID=?"
    PRODUCT_GET_FOR_RECIPE_TARGET = "EXEC [Inventory].[sp_Product_GetForRecipeTarget] @WarehouseID=?, @IncludeAll=?"
    GET_PRODUCT_PRICING_FOR_INVOICE = "EXEC [Sales].[sp_GetProductPricingForInvoice] @Barcode=?, @PartnerID=?, @InvType=?, @WarehouseID=?, @ProductID=?"
    GET_PRODUCT_PRICING_FOR_INVOICE_2P = "EXEC [Sales].[sp_GetProductPricingForInvoice] @Barcode=?, @PartnerID=?"

    # Recipe procedures
    RECIPE_GET_ALL = "EXEC [Inventory].[sp_Recipe_GetAll]"
    RECIPE_GET_BY_PRODUCT = "EXEC [Inventory].[sp_Recipe_GetByProduct] @ProductID=?, @WarehouseID=?"
    RECIPE_SAVE_XML = "EXEC [Inventory].[sp_Recipe_Save_XML] @ProductID=?, @Notes=?, @DetailsXML=?, @WarehouseID=?, @YieldQty=?, @UserID=?"
    RECIPE_SAVE_XML_5P = "EXEC [Inventory].[sp_Recipe_Save_XML] @ProductID=?, @Notes=?, @DetailsXML=?, @WarehouseID=?, @YieldQty=?"
    RECIPE_DELETE = "EXEC [Inventory].[sp_Recipe_Delete] @RecipeID=?"


    # =========================================================================
    # Partners (Customers & Vendors)
    # =========================================================================
    
    # Searches for partners (Customers/Vendors) by name or phone
    PARTNER_SEARCH = "{CALL [Sales].[sp_Partner_Search] (?, ?)}"
    
    # Retrieves all partners of a specific type
    PARTNER_GET_ALL = "{CALL [Sales].[sp_Partner_GetAll] (?)}"

    # Retrieves a single partner by ID
    PARTNER_GET_BY_ID = "EXEC [Sales].[sp_Partner_GetByID] @PartnerID=?"

    # Creates or updates a partner (Customer / Supplier) - same SP used by WPF
    PARTNER_SAVE = "EXEC [Sales].[sp_Partner_Save] @PartnerID=?, @PartnerName=?, @PartnerType=?, @Phone=?, @Address=?, @AccountID=?"
    
    # Retrieves vendors that have active purchase quotes
    PURCHASE_ACTIVE_PARTNERS = "EXEC [Purchases].[sp_PurchaseQuote_GetActivePartners]"
    
    # Retrieves customers that have active sales quotes
    SALES_ACTIVE_PARTNERS = "EXEC [Sales].[sp_SalesQuote_GetActivePartners]"

    # =========================================================================
    # Quotes (Sales & Purchases)
    # =========================================================================
    
    # Retrieves paginated sales quotations
    SALES_QUOTES_GET_PAGED = "EXEC [Sales].[sp_Quotations_GetPaged] @PageNumber=?, @PageSize=?, @SearchText=?"
    
    # Retrieves details/items for a specific sales quotation
    SALES_QUOTE_DETAILS = "EXEC [Sales].[sp_QuotationDetails_GetByQuoteID] @QuoteID=?, @PageNumber=?, @PageSize=?"
    
    # Retrieves purchase quotations based on a search text
    PURCHASE_QUOTES_GET_ALL = "{CALL [Purchases].[sp_PurchaseQuote_GetAll] (?)}"
    PURCHASE_QUOTE_GET_BY_ID = "EXEC [Purchases].[sp_PurchaseQuote_GetByID] @PurchaseQuoteID=?"
    PURCHASE_QUOTE_DELETE = "EXEC [Purchases].[sp_PurchaseQuote_Delete] @PurchaseQuoteID=?"

    # Retrieves details/items for a specific purchase quotation
    PURCHASE_QUOTE_DETAILS = "EXEC [Purchases].[sp_PurchaseQuote_GetDetails] @PurchaseQuoteID=?"

    # =========================================================================
    # Invoices (Sales & Purchases)
    # =========================================================================
    
    # Retrieves all invoices for a specific type (Sales/Purchase) and optionally filters by shift
    INVOICE_GET_ALL_POS = "EXEC [Sales].[sp_Invoice_GetAll_Pos] @InvType=?, @ShiftID=?"
    
    # Adds a payment allocation to a specific invoice
    INVOICE_ADD_PAYMENT = "EXEC [Sales].[sp_Invoice_AddPayment_pos] @InvID=?, @PaymentAmount=?, @PaymentAccountID=?, @UserID=?"
    
    # Payment Splits
    INVOICE_SPLITS_SAVE = "EXEC [Sales].[sp_InvoicePaymentSplits_Save] @InvID=?, @PaymentAccountID=?, @Amount=?"
    INVOICE_SPLITS_GET = "EXEC [Sales].[sp_InvoicePaymentSplits_GetByInvID] @InvID=?"
    SHIFT_GET_PAYMENT_TOTALS = "EXEC [Sales].[sp_Shift_GetPaymentMethodTotals] @ShiftID=?"
    
    # Retrieves the header details of a specific invoice
    INVOICE_GET_BY_ID = "{CALL [Sales].[sp_Invoice_GetByID] (?)}"
    INVOICE_SEARCH_BY_PHONE = "EXEC [Sales].[sp_Invoice_SearchByPhone] @Phone=?"
    INVOICE_DELETE_BY_ID = "EXEC [Sales].[sp_Invoice_DeleteByID] @InvID=?, @UserID=?"
    INVOICE_CHECK_UNPOST_IMPACT = "EXEC [Sales].[sp_Invoice_CheckUnpostImpact] @InvID=?"
    
    # Retrieves the line items for a specific invoice
    INVOICE_DETAILS_GET = "{CALL [Sales].[sp_InvoiceDetails_GetByInvID] (?)}"
    
    # Retrieves daily delivery orders by date
    TEMPORDER_GETDAILYDELIVERIES = "EXEC [Sales].[sp_TempOrder_GetDailyDeliveries] @DeliveryDate=?"
    TEMPORDER_GETDAILYDELIVERIES_REPORT = "EXEC [Sales].[sp_TempOrder_GetDailyDeliveriesReport] @DeliveryDate=?"
    
    # Saves a new invoice and its line items using XML format
    INVOICE_SAVE_XML = """
        SET NOCOUNT ON;
        DECLARE @InvID INT = ?;
        EXEC [Sales].[sp_Invoice_Save_XML] 
            @InvID = @InvID OUTPUT,
            @InvType = ?,
            @InvDate = ?,
            @PartnerID = ?,
            @WarehouseID = ?,
            @TotalAmount = ?,
            @Discount = ?,
            @NetAmount = ?,
            @PaidAmount = ?,
            @Remainder = ?,
            @UserID = ?,
            @Notes = ?,
            @IsPosted = ?,
            @ReferenceNo = ?,
            @PaymentAccountID = ?,
            @ShiftID = ?,
            @DetailsXml = ?,
            @TempCustomerName = ?,
            @TempPhone = ?,
            @TempAddress = ?,
            @TempDeliveryDate = ?,
            @TempDeliveryTime = ?,
            @ClearDeliveryInfo = ?,
            @DeviceName = ?,
            @ClientRequestId = ?;
        SELECT CAST(@InvID AS INT) AS InvID;
    """

    # Atomically updates an invoice, its details, splits, and delivery info (TempOrderInfo)
    INVOICE_UPDATE_WITH_DELIVERY_XML = """
        SET NOCOUNT ON;
        EXEC [Sales].[sp_Invoice_UpdateWithDelivery_XML]
            @InvID = ?,
            @InvType = ?,
            @InvDate = ?,
            @PartnerID = ?,
            @WarehouseID = ?,
            @TotalAmount = ?,
            @Discount = ?,
            @NetAmount = ?,
            @PaidAmount = ?,
            @Remainder = ?,
            @UserID = ?,
            @Notes = ?,
            @IsPosted = ?,
            @ReferenceNo = ?,
            @PaymentAccountID = ?,
            @ShiftID = ?,
            @DetailsXml = ?,
            @TempCustomerName = ?,
            @TempPhone = ?,
            @TempAddress = ?,
            @TempDeliveryDate = ?,
            @TempDeliveryTime = ?,
            @ClearDeliveryInfo = ?,
            @DeviceName = ?,
            @ClientRequestId = ?;
    """

    # =========================================================================
    # Vouchers & Accounts
    # =========================================================================
    
    # Retrieves all unpaid invoices for a specific partner (for partial/bulk payments)
    VOUCHER_GET_UNPAID_INVOICES = "EXEC [Sales].[sp_Partner_GetUnpaidInvoices] @PartnerID=?, @InvType=?"
    
    # Performs a bulk payment and creates a voucher allocating amounts to multiple invoices
    VOUCHER_BULK_PAYMENT = """
        EXEC [Sales].[sp_Partner_BulkPayment_pos]
            @PartnerID=?, @VoucherType=?, @TotalAmount=?, @AccountID=?, 
            @UserID=?, @ShiftID=?, @Description=?, @AllocationsXML=?
    """
    
    # Retrieves the full Chart of Accounts (All levels and types)
    ACCOUNT_GET_ALL = "EXEC [Accounting].[sp_Account_GetAll]"
    
    # Retrieves transactional accounts suitable for vouchers (Cash/Bank)
    ACCOUNT_GET_TRANSACTIONAL = """
        SELECT AccountID, AccountCode, AccountName
        FROM [Accounting].[ChartOfAccounts]
        WHERE IsTransactional = 1
          AND (AccountName LIKE N'%صندوق%' OR AccountName LIKE N'%بنك%' OR AccountName LIKE N'%كاش%')
        ORDER BY AccountCode
    """
    
    # Retrieves the invoice allocations tied to a specific voucher
    VOUCHER_GET_ALLOCATIONS = """
        SELECT v.InvID, v.Amount, h.InvDate
        FROM [Accounting].[VoucherAllocations] v
        LEFT JOIN [Sales].[InvoiceHeader] h ON v.InvID = h.InvID
        WHERE v.VoucherID = ?
    """

    # =========================================================================
    # Settings
    # =========================================================================
    
    # Retrieves global company settings and defaults
    SETTINGS_COMPANY_GET = "{CALL [Settings].[sp_CompanySettings_Get]}"
    
    # Saves or updates printer settings for a specific POS hardware ID
    SETTINGS_PRINTER_SAVE = "{CALL [Settings].[sp_PrinterSettings_Save] (?, ?, ?, ?, ?)}"
    
    # Retrieves printer settings for a specific POS hardware ID
    SETTINGS_PRINTER_GET = "{CALL [Settings].[sp_PrinterSettings_Get] (?)}"

    # Retrieves all warehouses from settings
    WAREHOUSE_GETALL = "EXEC [Settings].[sp_Warehouse_GetAll]"


    # =========================================================================
    # Inventory Operations (Wastage & Stock Take)
    # =========================================================================
    
    # Saves a wastage document (draft/pending) with details using XML
    WASTAGE_SAVE_XML = """
        DECLARE @WastageID INT = ?;
        EXEC [Inventory].[sp_Wastage_Save_XML]
            @WastageID = @WastageID OUTPUT,
            @WastageDate = ?,
            @UserID = ?,
            @ShiftID = ?,
            @WarehouseID = ?,
            @TotalValue = ?,
            @Notes = ?,
            @DetailsXml = ?;
        SELECT @WastageID as WastageID;
    """

    # Saves a stocktake document (draft/pending) with details using JSON (with fallback for older DBs)
    STOCKTAKE_SAVE_JSON = """
        DECLARE @StockTakeID INT = ?;
        EXEC [Inventory].[sp_StockTake_Save_JSON]
            @StockTakeID = @StockTakeID OUTPUT,
            @StockTakeDate = ?,
            @UserID = ?,
            @WarehouseID = ?,
            @TotalDifferenceValue = ?,
            @Notes = ?,
            @DetailsJson = ?,
            @UserName = ?,
            @DeviceName = ?;
        SELECT @StockTakeID as StockTakeID;
    """

    STOCKTAKE_SAVE_JSON_LEGACY = """
        DECLARE @StockTakeID INT = ?;
        EXEC [Inventory].[sp_StockTake_Save_JSON]
            @StockTakeID = @StockTakeID OUTPUT,
            @StockTakeDate = ?,
            @UserID = ?,
            @WarehouseID = ?,
            @TotalDifferenceValue = ?,
            @Notes = ?,
            @DetailsJson = ?;
        SELECT @StockTakeID as StockTakeID;
    """

    STOCKTAKE_SAVE_XML = """
        DECLARE @StockTakeID INT = ?;
        EXEC [Inventory].[sp_StockTake_Save_XML]
            @StockTakeID = @StockTakeID OUTPUT,
            @StockTakeDate = ?,
            @UserID = ?,
            @WarehouseID = ?,
            @TotalDifferenceValue = ?,
            @Notes = ?,
            @DetailsXml = ?;
        SELECT @StockTakeID as StockTakeID;
    """

    # =========================================================================
    # Sales Discounts & Product Bundles
    # =========================================================================
    PRODUCT_DISCOUNTS_GET_ALL = "EXEC [Sales].[sp_ProductDiscounts_GetAll]"
    PRODUCT_DISCOUNTS_GET_ACTIVE_FOR_POS = "EXEC [Sales].[sp_ProductDiscounts_GetActiveForPos]"
    PRODUCT_DISCOUNTS_GET_PRODUCT_IDS = "EXEC [Sales].[sp_ProductDiscounts_GetProductIDs] @DiscountID=?"
    PRODUCTS_GET_FOR_DISCOUNTS = "EXEC [Sales].[sp_Products_GetForDiscounts]"
    PRODUCT_DISCOUNTS_SAVE_XML = """
        DECLARE @OutID INT = ?;
        EXEC [Sales].[sp_ProductDiscounts_Save_XML]
            @DiscountID = @OutID OUTPUT,
            @DiscountName = ?,
            @DiscountType = ?,
            @DiscountValue = ?,
            @MinQuantity = ?,
            @IsActive = ?,
            @ProductIDsXml = ?;
        SELECT @OutID AS SavedID;
    """
    PRODUCT_DISCOUNTS_DELETE = "EXEC [Sales].[sp_ProductDiscounts_Delete] @DiscountID=?"

    # =========================================================================
    # Reports & Dashboard Analytics (Schema: Reports)
    # Aligned with Helpers/StoredProcedures.vb & SQLVegtablity.sql
    # =========================================================================
    DASHBOARD_GET_SUMMARY = "EXEC [Reports].[sp_Dashboard_GetSummary]"
    DASHBOARD_GET_SALES_CHART = "EXEC [Reports].[sp_Dashboard_GetSalesChart] @Days=?"
    DASHBOARD_GET_ALERT_PRODUCTS = "EXEC [Reports].[sp_Dashboard_GetAlertProducts]"
    DASHBOARD_GET_CUSTOMER_DEBTS = "EXEC [Reports].[sp_Dashboard_GetCustomerDebts]"
    DASHBOARD_GET_SUPPLIER_DEBTS = "EXEC [Reports].[sp_Dashboard_GetSupplierDebts]"

    REPORT_DASHBOARD_SALES_SUMMARY = "EXEC [Reports].[sp_Report_DashboardSalesSummary] @StartDate=?, @EndDate=?"
    REPORT_TOTAL_RECEIVABLES = "EXEC [Reports].[sp_Report_TotalReceivables]"
    REPORT_INVENTORY_SUMMARY = "EXEC [Reports].[sp_Report_InventorySummary]"
    REPORT_PRODUCT_PROFITS = "EXEC [Reports].[sp_Report_ProductProfits] @StartDate=?, @EndDate=?, @OrderBy=?, @WarehouseID=?, @GroupByWarehouse=?"
    REPORT_INVOICE_PROFITS = "EXEC [Reports].[sp_Report_InvoiceProfits] @StartDate=?, @EndDate=?"
    REPORT_SALES_TRENDS = "EXEC [Reports].[sp_Report_SalesTrends] @StartDate=?, @EndDate=?, @PeriodType=?"
    REPORT_SALES_SUMMARY_BY_PERIOD = "EXEC [Reports].[sp_Report_SalesSummaryByPeriod] @StartDate=?, @EndDate=?, @PeriodType=?"
    REPORT_TOP_CUSTOMERS = "EXEC [Reports].[sp_Report_TopCustomers] @StartDate=?, @EndDate=?, @TopN=?"
    REPORT_AGING_DEBT = "EXEC [Reports].[sp_Report_AgingDebt] @AsOfDate=?"
    REPORT_UNPAID_INVOICES_AGING = "EXEC [Reports].[sp_Report_UnpaidInvoicesAging] @AsOfDate=?, @PartnerID=?"
    REPORT_INVENTORY_VALUATION = "EXEC [Reports].[sp_Report_InventoryValuation]"
    REPORT_SLOW_MOVING_STOCK = "EXEC [Reports].[sp_Report_SlowMovingStock] @ThresholdDays=?"
    REPORT_STOCK_MOVEMENT = "EXEC [Reports].[sp_Report_StockMovement] @ProductID=?, @WarehouseID=?, @StartDate=?, @EndDate=?"
    REPORT_EXPENSES_ANALYSIS = "EXEC [Reports].[sp_Report_ExpensesAnalysis] @StartDate=?, @EndDate=?"
    REPORT_QUOTATIONS_STATUS = "EXEC [Reports].[sp_Report_QuotationsStatus] @Status=?"

    # Advanced Profitability & Analytics Procedures
    REPORT_CATEGORY_PROFITS = "EXEC [Reports].[sp_Report_CategoryProfits] @StartDate=?, @EndDate=?"
    REPORT_CASHIER_PERFORMANCE = "EXEC [Reports].[sp_Report_CashierPerformance] @StartDate=?, @EndDate=?"
    REPORT_PAYMENT_METHODS_BREAKDOWN = "EXEC [Reports].[sp_Report_PaymentMethodsBreakdown] @StartDate=?, @EndDate=?"
    REPORT_CUSTOMER_PROFITABILITY = "EXEC [Sales].[sp_Report_CustomerSalesSummary] @StartDate=?, @EndDate=?, @TopN=?"
    REPORT_EXECUTIVE_PNL_SUMMARY = "EXEC [Reports].[sp_Report_ExecutivePnLSummary] @StartDate=?, @EndDate=?"
    REPORT_WASTAGE_ANALYSIS = "EXEC [Reports].[sp_Report_WastageAnalysis] @StartDate=?, @EndDate=?"
    REPORT_SHIFTS_ANALYTICS = "EXEC [Reports].[sp_Report_ShiftsAnalytics] @StartDate=?, @EndDate=?"

    # =========================================================================
    # Integrations & Payment Gateways (Isolated Module)
    # =========================================================================
    INTEGRATION_ENSURE_ACCOUNT = "EXEC [Accounting].[sp_Integration_EnsureProviderEntityAndAccount] @ProviderID=?"
    INTEGRATION_GET_PROVIDERS = "EXEC [Settings].[sp_Integration_GetProviders] @OnlyEnabled=?"
    INTEGRATION_DISCONNECT_PROVIDER = "EXEC [Settings].[sp_Integration_DisconnectProvider] @ProviderID=?"
    INTEGRATION_SAVE_PROVIDER_CONFIG = """
        EXEC [Settings].[sp_Integration_SaveProviderConfig]
            @ProviderID=?, @EnvironmentMode=?, @BaseUrl=?, @MerchantID=?, @PublicKey=?,
            @SecretKeyEncrypted=?, @WebhookSecret=?, @CallbackUrl=?, @DefaultCurrency=?,
            @CommissionPercent=?, @FixedFee=?, @AutoSendLinkOnInvoiceSave=?,
            @PrintQrOnPos80mm=?, @PrintQrOnPos58mm=?, @PrintQrOnWpfInvoice=?,
            @AutoSendWhatsApp=?, @AutoSendSms=?, @LinkExpiryHours=?,
            @EnableConsolidatedLinks=?, @DeductCommissionOnShiftClose=?,
            @EnableGatewayRefunds=?, @AllowPartialRefunds=?, @AutoPostRefundJournalEntry=?,
            @RefundChargeOnCustomer=?, @ServiceChargeOnCustomer=?,
            @EnableNfcMode=?, @ConnectionStatus=?, @StatusMessageAr=?
    """
    PAYMENT_LINK_SAVE = """
        EXEC [Sales].[sp_InvoicePaymentLink_Save]
            @InvID=?, @PartnerID=?, @ProviderID=?, @ProviderCode=?,
            @ExternalChargeID=?, @ExternalInvoiceID=?, @PaymentUrl=?, @QrCodePayload=?,
            @Amount=?, @CurrencyCode=?, @CustomerName=?, @CustomerPhone=?, @CustomerEmail=?,
            @SendViaWhatsApp=?, @SendViaSms=?, @SendViaEmail=?, @PrintQrMode=?,
            @CreatedByUserID=?, @ShiftID=?, @RawResponseJson=?, @Notes=?,
            @IsConsolidated=?, @ConsolidatedInvoicesCsv=?
    """
    PAYMENT_LINK_UPDATE_STATUS = "EXEC [Sales].[sp_InvoicePaymentLink_UpdateStatus] @LinkID=?, @ExternalChargeID=?, @NewStatus=?, @RawResponseJson=?"
    PAYMENT_LINK_RECORD_REFUND = "EXEC [Sales].[sp_InvoicePaymentLink_RecordRefund] @LinkID=?, @RefundAmount=?, @ExternalRefundID=?, @RefundReason=?, @UserID=?"
    PAYMENT_LINK_GET_FILTERED = "EXEC [Sales].[sp_InvoicePaymentLink_GetFiltered] @ProviderCode=?, @LinkStatus=?, @StartDate=?, @EndDate=?, @SearchText=?, @PageNumber=?, @PageSize=?"
    PAYMENT_LINK_GET_INVOICE_QUICK_INFO = "EXEC [Sales].[sp_InvoicePaymentLink_GetInvoiceQuickInfo] @InvID=?"
    TALABAT_ORDER_SAVE_OR_UPDATE = """
        EXEC [Sales].[sp_TalabatOrder_SaveOrUpdate]
            @OrderToken=?, @OrderCode=?, @ShortCode=?, @RemoteVendorId=?,
            @ExpeditionType=?, @PaymentType=?, @SubTotal=?, @DeliveryFee=?,
            @DiscountAmount=?, @GrandTotal=?, @CurrencyCode=?, @OrderStatus=?,
            @CustomerName=?, @CustomerPhone=?, @DeliveryAddress=?, @Comments=?,
            @ItemsJson=?, @RawPayloadJson=?, @RejectionReason=?, @UserID=?, @AutoCreateSalesInvoice=?
    """
    TALABAT_ORDER_GET_FILTERED = "EXEC [Sales].[sp_TalabatOrder_GetFiltered] @OrderStatus=?, @StartDate=?, @EndDate=?, @SearchText=?"

    # =========================================================================
    # Warehouse Transfers (التحويلات المخزنية)
    # =========================================================================
    TRANSFER_GET_PRODUCT_COST = "EXEC [Inventory].[sp_Transfer_GetProductCost] @ProductID=?, @WarehouseID=?"
    TRANSFER_SAVE_JSON = """
        DECLARE @OutTransferID INT = ?;
        EXEC [Inventory].[sp_Transfer_Save_JSON]
            @TransferID = @OutTransferID OUTPUT,
            @TransferDate = ?,
            @FromWarehouseID = ?,
            @ToWarehouseID = ?,
            @UserID = ?,
            @ShiftID = ?,
            @Notes = ?,
            @IsPosted = ?,
            @DeviceName = ?,
            @ClientRequestId = ?,
            @DetailsJson = ?;
    """
    TRANSFER_POST = "EXEC [Inventory].[sp_Transfer_Post] @TransferID=?, @UserID=?"
    TRANSFER_UNPOST = "EXEC [Inventory].[sp_Transfer_Unpost] @TransferID=?, @UserID=?"
    TRANSFER_CHECK_UNPOST_IMPACT = "EXEC [Inventory].[sp_Transfer_CheckUnpostImpact] @TransferID=?"
    TRANSFER_DELETE = "EXEC [Inventory].[sp_Transfer_Delete] @TransferID=?"
    TRANSFER_GET_BY_ID = "EXEC [Inventory].[sp_Transfer_GetByID] @TransferID=?"
    TRANSFER_GET_PAGED = """
        EXEC [Inventory].[sp_Transfer_GetPaged]
            @PageNumber=?, @PageSize=?, @FromDate=?, @ToDate=?,
            @WarehouseID=?, @StatusFilter=?, @SearchText=?
    """







