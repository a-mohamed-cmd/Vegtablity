Imports System.Collections.ObjectModel
Imports Vegtablity.Models

Namespace Helpers

    ''' <summary>
    ''' تعريف موحّد لجميع التقارير وصلاحيات الشاشات والوحدات في النظام لتفادي التكرار بين التقارير والصلاحيات.
    ''' </summary>
    Public NotInheritable Class ReportDefinition
        Public Property TabIndex As Integer
        Public Property FormName As String
        Public Property DisplayName As String
        Public Property Category As String
        Public Property CategoryAccent As String
        Public Property RequiresTempOrder As Boolean
    End Class

    Public NotInheritable Class PermissionModuleItemDefinition
        Public Property FormName As String
        Public Property DisplayName As String
        Public Property BadgeText As String = String.Empty
    End Class

    Public NotInheritable Class PermissionModuleDefinition
        Public Property GroupKey As String
        Public Property Title As String
        Public Property Icon As String
        Public Property AccentColor As String
        Public Property Items As New List(Of PermissionModuleItemDefinition)()
    End Class

    Public NotInheritable Class PermissionCatalog
        Private Sub New()
        End Sub

        Private Shared ReadOnly _allReports As New List(Of ReportDefinition) From {
            New ReportDefinition With {.TabIndex = 2, .FormName = "Report_DailyMonthlySales", .DisplayName = "📅 المبيعات اليومية / الشهرية", .Category = "📈 المبيعات والأرباح", .CategoryAccent = "#2563EB"},
            New ReportDefinition With {.TabIndex = 14, .FormName = "Report_BranchWarehouseSales", .DisplayName = "🏬 مبيعات الفروع والمخازن", .Category = "📈 المبيعات والأرباح", .CategoryAccent = "#2563EB"},
            New ReportDefinition With {.TabIndex = 0, .FormName = "Report_ProductProfits", .DisplayName = "📦 أرباح الأصناف والمنتجات", .Category = "📈 المبيعات والأرباح", .CategoryAccent = "#2563EB"},
            New ReportDefinition With {.TabIndex = 1, .FormName = "Report_InvoiceProfits", .DisplayName = "🧾 أرباح الفواتير التفصيلي", .Category = "📈 المبيعات والأرباح", .CategoryAccent = "#2563EB"},
            New ReportDefinition With {.TabIndex = 9, .FormName = "Report_Quotes", .DisplayName = "📜 عروض الأسعار", .Category = "📈 المبيعات والأرباح", .CategoryAccent = "#2563EB"},
            New ReportDefinition With {.TabIndex = 3, .FormName = "Report_TopCustomers", .DisplayName = "🏆 مبيعات العملاء - أقوى شركاء", .Category = "👥 العملاء والربحية", .CategoryAccent = "#7C3AED"},
            New ReportDefinition With {.TabIndex = 10, .FormName = "Report_CustomerProfitSummary", .DisplayName = "📊 ملخص ربحية العملاء", .Category = "👥 العملاء والربحية", .CategoryAccent = "#7C3AED"},
            New ReportDefinition With {.TabIndex = 11, .FormName = "Report_CustomerInvoiceProfits", .DisplayName = "📑 تفاصيل أرباح فواتير العميل", .Category = "👥 العملاء والربحية", .CategoryAccent = "#7C3AED"},
            New ReportDefinition With {.TabIndex = 12, .FormName = "Report_CustomerProductProfits", .DisplayName = "🛒 ربحية أصناف العميل", .Category = "👥 العملاء والربحية", .CategoryAccent = "#7C3AED"},
            New ReportDefinition With {.TabIndex = 15, .FormName = "Report_PurchaseInvoices", .DisplayName = "📥 تقرير فواتير المشتريات", .Category = "🛒 المشتريات والتكلفة", .CategoryAccent = "#0284C7"},
            New ReportDefinition With {.TabIndex = 19, .FormName = "Report_RawPurchasesDetailed", .DisplayName = "🛒 مشتريات الخام والعادية (تفصيلي)", .Category = "🛒 المشتريات والتكلفة", .CategoryAccent = "#0284C7"},
            New ReportDefinition With {.TabIndex = 20, .FormName = "Report_RawPurchasesSummary", .DisplayName = "📦 مشتريات الخام والعادية (مجمع)", .Category = "🛒 المشتريات والتكلفة", .CategoryAccent = "#0284C7"},
            New ReportDefinition With {.TabIndex = 5, .FormName = "Report_InventoryValuation", .DisplayName = "🏢 جرد وتقييم المخزون", .Category = "🏭 المخازن والتحويلات", .CategoryAccent = "#0F766E"},
            New ReportDefinition With {.TabIndex = 7, .FormName = "Report_StockMovement", .DisplayName = "🔄 حركة صنف في مستودع", .Category = "🏭 المخازن والتحويلات", .CategoryAccent = "#0F766E"},
            New ReportDefinition With {.TabIndex = 23, .FormName = "Report_RawRecipeConsumption", .DisplayName = "🧪 استهلاك ومشاركة الخام بالوصفات", .Category = "🏭 المخازن والتحويلات", .CategoryAccent = "#0F766E"},
            New ReportDefinition With {.TabIndex = 21, .FormName = "Report_WarehouseTransfers", .DisplayName = "🚚 سندات التحويلات المخزنية", .Category = "🏭 المخازن والتحويلات", .CategoryAccent = "#0F766E"},
            New ReportDefinition With {.TabIndex = 22, .FormName = "Report_WarehouseTransfersSummary", .DisplayName = "📊 التحويلات المخزنية (مجمع بالأصناف)", .Category = "🏭 المخازن والتحويلات", .CategoryAccent = "#0F766E"},
            New ReportDefinition With {.TabIndex = 6, .FormName = "Report_SlowMovingProducts", .DisplayName = "🕸️ الأصناف الراكدة", .Category = "🏭 المخازن والتحويلات", .CategoryAccent = "#0F766E"},
            New ReportDefinition With {.TabIndex = 13, .FormName = "Report_Wastage", .DisplayName = "🗑️ تقرير الهالك والتوالف", .Category = "🏭 المخازن والتحويلات", .CategoryAccent = "#0F766E"},
            New ReportDefinition With {.TabIndex = 4, .FormName = "Report_AgingOverdueInvoices", .DisplayName = "⏳ أعمار الديون - فواتير متأخرة", .Category = "💰 المالية والذمم", .CategoryAccent = "#D97706"},
            New ReportDefinition With {.TabIndex = 16, .FormName = "Report_CustomerLedgerAging", .DisplayName = "⏳ أعمار ديون العملاء (القيود)", .Category = "💰 المالية والذمم", .CategoryAccent = "#D97706"},
            New ReportDefinition With {.TabIndex = 8, .FormName = "Report_ExpensesAnalysis", .DisplayName = "💸 تحليل المصروفات", .Category = "💰 المالية والذمم", .CategoryAccent = "#D97706"},
            New ReportDefinition With {.TabIndex = 17, .FormName = "Report_DeliveryByDeliveryDate", .DisplayName = "🚚 طلبات التوصيل (تاريخ التوصيل)", .Category = "🚚 طلبات التوصيل", .CategoryAccent = "#059669", .RequiresTempOrder = True},
            New ReportDefinition With {.TabIndex = 18, .FormName = "Report_DeliveryByOrderDate", .DisplayName = "📦 طلبات التوصيل (تاريخ الطلب)", .Category = "🚚 طلبات التوصيل", .CategoryAccent = "#059669", .RequiresTempOrder = True}
        }

        Public Shared Function GetAllReports() As IReadOnlyList(Of ReportDefinition)
            Return _allReports
        End Function

        Public Shared Function GetReportByTabIndex(tabIndex As Integer) As ReportDefinition
            Return _allReports.FirstOrDefault(Function(r) r.TabIndex = tabIndex)
        End Function

        Public Shared Function IsTempOrderFeatureEnabled(compInfo As CompanyInfo) As Boolean
            If compInfo Is Nothing Then Return False
            Return compInfo.EnableDailyOrders OrElse
                   String.Equals(If(compInfo.DeliverySystemMode, "").Trim(), "temp_order", StringComparison.OrdinalIgnoreCase)
        End Function

        Public Shared Function BuildModuleDefinitions(compInfo As CompanyInfo) As List(Of PermissionModuleDefinition)
            Dim isProductionMode = (compInfo IsNot Nothing AndAlso compInfo.ProductionMode)
            Dim enableDailyOrders = (compInfo IsNot Nothing AndAlso compInfo.EnableDailyOrders)
            Dim enableSalesDiscounts = (compInfo IsNot Nothing AndAlso compInfo.EnableSalesDiscounts)
            Dim enableHR = (compInfo IsNot Nothing AndAlso compInfo.EnableHR)
            Dim enableInvoiceCopy = (compInfo IsNot Nothing AndAlso compInfo.EnableInvoiceCopy)
            Dim enableQuoteCopy = (compInfo IsNot Nothing AndAlso compInfo.EnableQuoteCopy)
            Dim enableTransferCopy = (compInfo IsNot Nothing AndAlso compInfo.EnableTransferCopy)
            Dim hasIntegrations = (compInfo IsNot Nothing AndAlso compInfo.HasAnyIntegrationEnabled)
            Dim enableTalabat = (compInfo IsNot Nothing AndAlso compInfo.EnableTalabatIntegration)

            Dim modules As New List(Of PermissionModuleDefinition)()

            ' 1. الرئيسية
            Dim gHome As New PermissionModuleDefinition With {.GroupKey = "Home", .Title = "الرئيسية والملخص التنفيذي", .Icon = "🏠", .AccentColor = "#2563EB"}
            gHome.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Dashboard", .DisplayName = "لوحة المعلومات الرئيسية"})
            modules.Add(gHome)

            ' 2. المبيعات والعملاء
            Dim gSales As New PermissionModuleDefinition With {.GroupKey = "Sales", .Title = "المبيعات ونقاط البيع والعروض", .Icon = "🛒", .AccentColor = "#0284C7"}
            gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Sales", .DisplayName = "فاتورة مبيعات"})
            If enableInvoiceCopy Then
                gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "SalesCopy", .DisplayName = "نسخ فواتير المبيعات", .BadgeText = "ميزة مفعّلة"})
            End If
            gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "InvoiceDashboard", .DisplayName = "لوحة الفواتير"})
            gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Quotes", .DisplayName = "عروض أسعار العملاء"})
            If enableQuoteCopy Then
                gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "QuotesCopy", .DisplayName = "نسخ عروض أسعار العملاء", .BadgeText = "ميزة مفعّلة"})
            End If
            gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "QuoteDashboard", .DisplayName = "سجل عروض الأسعار"})
            If enableSalesDiscounts Then
                gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "SalesDiscounts", .DisplayName = "خصومات المبيعات", .BadgeText = "ميزة مفعّلة"})
            End If
            If enableDailyOrders Then
                gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "DailyOrders", .DisplayName = "الطلبات اليومية", .BadgeText = "ميزة مفعّلة"})
            End If
            If hasIntegrations Then
                gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "PaymentGatewayInvoices", .DisplayName = "طلبات وفواتير بوابات الدفع", .BadgeText = "ربط إلكتروني"})
            End If
            If enableTalabat Then
                gSales.Items.Add(New PermissionModuleItemDefinition With {.FormName = "TalabatOrders", .DisplayName = "طلبات ومبيعات Talabat", .BadgeText = "ربط إلكتروني"})
            End If
            modules.Add(gSales)

            ' 3. المشتريات والموردين
            Dim gPurchases As New PermissionModuleDefinition With {.GroupKey = "Purchases", .Title = "المشتريات وعروض الموردين", .Icon = "📦", .AccentColor = "#7C3AED"}
            gPurchases.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Purchases", .DisplayName = "فاتورة مشتريات"})
            If enableInvoiceCopy Then
                gPurchases.Items.Add(New PermissionModuleItemDefinition With {.FormName = "PurchasesCopy", .DisplayName = "نسخ فواتير المشتريات", .BadgeText = "ميزة مفعّلة"})
            End If
            gPurchases.Items.Add(New PermissionModuleItemDefinition With {.FormName = "PurchaseQuotes", .DisplayName = "عروض المشتريات (الموردين)"})
            If enableQuoteCopy Then
                gPurchases.Items.Add(New PermissionModuleItemDefinition With {.FormName = "PurchaseQuotesCopy", .DisplayName = "نسخ عروض أسعار الموردين", .BadgeText = "ميزة مفعّلة"})
            End If
            modules.Add(gPurchases)

            ' 4. الشركاء
            Dim gPartners As New PermissionModuleDefinition With {.GroupKey = "Partners", .Title = "العملاء والموردين", .Icon = "🤝", .AccentColor = "#0D9488"}
            gPartners.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Partners", .DisplayName = "إدارة العملاء والموردين"})
            modules.Add(gPartners)

            ' 5. المخزون والتصنيع
            Dim gInv As New PermissionModuleDefinition With {.GroupKey = "Inventory", .Title = "المخزون والوصفات والجرد", .Icon = "🏬", .AccentColor = "#0F766E"}
            gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Inventory", .DisplayName = "المخزون والمنتجات"})
            If isProductionMode Then
                gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Recipes", .DisplayName = "وصفات المنتجات", .BadgeText = "التصنيع"})
                gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "MaintenanceCenter", .DisplayName = "مركز صيانة الأصناف والوصفات", .BadgeText = "التصنيع"})
            End If
            gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Wastage", .DisplayName = "إدارة التوالف والهوالك"})
            gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "StockTaking", .DisplayName = "إدارة الجرد الآلي"})
            gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "WarehouseTransfers", .DisplayName = "التحويلات المخزنية"})
            If enableTransferCopy Then
                gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "WarehouseTransfersCopy", .DisplayName = "نسخ سندات التحويلات المخزنية", .BadgeText = "ميزة مفعّلة"})
            End If
            gInv.Items.Add(New PermissionModuleItemDefinition With {.FormName = "InventoryCostingSettings", .DisplayName = "إعدادات تسعير وتكلفة المخزون"})
            modules.Add(gInv)

            ' 6. المحاسبة والورديات
            Dim gAcc As New PermissionModuleDefinition With {.GroupKey = "Accounting", .Title = "الحسابات والمالية والورديات", .Icon = "💰", .AccentColor = "#D97706"}
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Accounting", .DisplayName = "الحسابات (الرئيسية)"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "ChartOfAccounts", .DisplayName = "شجرة الحسابات"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "ReceiptVoucher", .DisplayName = "سند قبض"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "PaymentVoucher", .DisplayName = "سند صرف"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "JournalEntries", .DisplayName = "قيود اليومية"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "AccountStatement", .DisplayName = "كشف حساب"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "TrialBalance", .DisplayName = "ميزان المراجعة"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "BalanceSheet", .DisplayName = "المركز المالي"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "ProfitLoss", .DisplayName = "أرباح وخسائر"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "YearEndClose", .DisplayName = "الإقفال السنوي"})
            gAcc.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Shifts", .DisplayName = "الورديات"})
            modules.Add(gAcc)

            ' 7. الموارد البشرية
            If enableHR Then
                Dim gHr As New PermissionModuleDefinition With {.GroupKey = "HR", .Title = "الموارد البشرية والرواتب", .Icon = "👥", .AccentColor = "#E11D48"}
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HRParent", .DisplayName = "الموارد البشرية (الرئيسية)"})
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HREmployees", .DisplayName = "شؤون الموظفين والملفات"})
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HRLeaves", .DisplayName = "الإجازات ومباشرة العمل"})
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HRAttendance", .DisplayName = "تسجيل الحضور والانصراف"})
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HRPayroll", .DisplayName = "مسير الرواتب والاعتماد"})
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HREndOfService", .DisplayName = "مكافأة نهاية الخدمة وتصفية المستحقات"})
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HRAlerts", .DisplayName = "تنبيهات انتهاء الوثائق"})
                gHr.Items.Add(New PermissionModuleItemDefinition With {.FormName = "HRSettings", .DisplayName = "إعدادات الموارد وضوابط الرواتب"})
                modules.Add(gHr)
            End If

            ' 8. الإعدادات والإدارة
            Dim gSet As New PermissionModuleDefinition With {.GroupKey = "Settings", .Title = "الإدارة والإعدادات والصلاحيات", .Icon = "⚙️", .AccentColor = "#475569"}
            gSet.Items.Add(New PermissionModuleItemDefinition With {.FormName = "SettingsParent", .DisplayName = "قسم الإعدادات"})
            gSet.Items.Add(New PermissionModuleItemDefinition With {.FormName = "Settings", .DisplayName = "إعدادات عامة"})
            gSet.Items.Add(New PermissionModuleItemDefinition With {.FormName = "CompanySettings", .DisplayName = "بيانات الشركة"})
            gSet.Items.Add(New PermissionModuleItemDefinition With {.FormName = "UserManagement", .DisplayName = "إدارة المستخدمين"})
            If hasIntegrations Then
                gSet.Items.Add(New PermissionModuleItemDefinition With {.FormName = "IntegrationSettings", .DisplayName = "إعدادات الربط وبوابات الدفع", .BadgeText = "ربط إلكتروني"})
            End If
            modules.Add(gSet)

            Return modules
        End Function

        Public Shared Function BuildAvailableFormsMap(compInfo As CompanyInfo) As Dictionary(Of String, String)
            Dim map As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each m In BuildModuleDefinitions(compInfo)
                For Each item In m.Items
                    If Not map.ContainsKey(item.FormName) Then
                        map.Add(item.FormName, item.DisplayName)
                    End If
                Next
            Next

            If Not map.ContainsKey("Reports") Then
                map.Add("Reports", "التقارير (الشاشة الرئيسية)")
            End If

            Dim includeTempOrder = IsTempOrderFeatureEnabled(compInfo)
            For Each rep In _allReports
                If rep.RequiresTempOrder AndAlso Not includeTempOrder Then Continue For
                If Not map.ContainsKey(rep.FormName) Then
                    map.Add(rep.FormName, rep.DisplayName)
                End If
            Next

            Return map
        End Function

        Private Shared Function ResolveOrCreatePermission(roleId As Integer,
                                                          formName As String,
                                                          displayName As String,
                                                          existingLookup As Dictionary(Of String, RolePermission)) As RolePermission
            Dim existing As RolePermission = Nothing
            If existingLookup IsNot Nothing AndAlso existingLookup.TryGetValue(formName, existing) Then
                existing.DisplayName = displayName
                Return existing
            End If
            Return New RolePermission With {
                .RoleID = roleId,
                .FormName = formName,
                .DisplayName = displayName,
                .CanView = False,
                .CanAdd = False,
                .CanEdit = False,
                .CanDelete = False,
                .CanPrint = False
            }
        End Function

        ''' <summary>
        ''' بناء شجرة الصلاحيات المجمّعة (الوحدات الـ 8 + شجرة التقارير الفرعية حسب تصنيف كل تقرير) وإرجاع قائمة الصلاحيات المسطحة المتزامنة.
        ''' </summary>
        Public Shared Function BuildPermissionTree(compInfo As CompanyInfo,
                                                   existingPerms As IEnumerable(Of RolePermission),
                                                   roleId As Integer,
                                                   ByRef outFlatPermissions As List(Of RolePermission)) As ObservableCollection(Of PermissionTreeGroup)
            Dim lookup As New Dictionary(Of String, RolePermission)(StringComparer.OrdinalIgnoreCase)
            If existingPerms IsNot Nothing Then
                For Each p In existingPerms
                    If p IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(p.FormName) AndAlso Not lookup.ContainsKey(p.FormName) Then
                        lookup.Add(p.FormName, p)
                    End If
                Next
            End If

            Dim flatList As New List(Of RolePermission)()
            Dim groups As New ObservableCollection(Of PermissionTreeGroup)()

            Dim modules = BuildModuleDefinitions(compInfo)
            ' إدراج كل الوحدات باستثناء الإعدادات حتى تبقى التقارير قبل الإعدادات بنفس ترتيب القائمة الجانبية
            For Each m In modules.Where(Function(x) Not String.Equals(x.GroupKey, "Settings", StringComparison.Ordinal))
                Dim grp As New PermissionTreeGroup(m.GroupKey, m.Title, m.Icon, m.AccentColor)
                For Each itemDef In m.Items
                    Dim perm = ResolveOrCreatePermission(roleId, itemDef.FormName, itemDef.DisplayName, lookup)
                    flatList.Add(perm)
                    grp.AddItem(New PermissionTreeItem(perm, m.Title, itemDef.BadgeText))
                Next
                grp.RefreshStatesRecursiveDown()
                groups.Add(grp)
            Next

            ' مجموعة التقارير الرئيسية مع 6 مجموعات فرعية حسب تصنيف التقارير
            Dim reportsRoot As New PermissionTreeGroup("Reports", "التقارير التفصيلية والتحليلية", "📊", "#1D4ED8")
            Dim mainReportsPerm = ResolveOrCreatePermission(roleId, "Reports", "فتح شاشة التقارير (الصلاحية العامة)", lookup)
            flatList.Add(mainReportsPerm)
            reportsRoot.AddItem(New PermissionTreeItem(mainReportsPerm, reportsRoot.Title, "وصول الشاشة"))

            Dim includeTempOrder = IsTempOrderFeatureEnabled(compInfo)
            Dim reportCategories = _allReports.Where(Function(r) Not r.RequiresTempOrder OrElse includeTempOrder).
                                               GroupBy(Function(r) r.Category)

            For Each catGroup In reportCategories
                Dim firstRep = catGroup.First()
                Dim subTitle = catGroup.Key
                Dim subIcon = "📁"
                Dim cleanSubTitle = subTitle
                Dim spaceIdx = subTitle.IndexOf(" "c)
                If spaceIdx > 0 Then
                    subIcon = subTitle.Substring(0, spaceIdx)
                    cleanSubTitle = subTitle.Substring(spaceIdx + 1).Trim()
                End If

                Dim subNode As New PermissionTreeGroup("RepCat_" & cleanSubTitle, cleanSubTitle, subIcon, firstRep.CategoryAccent)
                For Each rep In catGroup
                    Dim repPerm = ResolveOrCreatePermission(roleId, rep.FormName, rep.DisplayName, lookup)
                    flatList.Add(repPerm)
                    subNode.AddItem(New PermissionTreeItem(repPerm, $"التقارير / {cleanSubTitle}", "تقرير"))
                Next
                subNode.RefreshStatesRecursiveDown()
                reportsRoot.AddSubGroup(subNode)
            Next
            reportsRoot.RefreshStatesRecursiveDown()
            groups.Add(reportsRoot)

            ' وحدة الإعدادات في النهاية
            Dim settingsMod = modules.FirstOrDefault(Function(x) String.Equals(x.GroupKey, "Settings", StringComparison.Ordinal))
            If settingsMod IsNot Nothing Then
                Dim sGrp As New PermissionTreeGroup(settingsMod.GroupKey, settingsMod.Title, settingsMod.Icon, settingsMod.AccentColor)
                For Each itemDef In settingsMod.Items
                    Dim perm = ResolveOrCreatePermission(roleId, itemDef.FormName, itemDef.DisplayName, lookup)
                    flatList.Add(perm)
                    sGrp.AddItem(New PermissionTreeItem(perm, settingsMod.Title, itemDef.BadgeText))
                Next
                sGrp.RefreshStatesRecursiveDown()
                groups.Add(sGrp)
            End If

            outFlatPermissions = flatList
            Return groups
        End Function
    End Class

End Namespace
