# خطة تطوير نظام POS (Point of Sale) المتكامل
## التقنيات المستخدمة:
*   **الواجهة الأمامية (Frontend):** Flutter (لضمان العمل على Android, iOS, Windows, and Web).
*   **الواجهة الخلفية (Backend):** FastAPI (Python) لسرعة الأداء والتوافق مع الـ SQL Server.
*   **قاعدة البيانات:** SQL Server (VegtablityDB) عبر الإجراءات المخزنة (Stored Procedures) القائمة.

---

## 📌 الفهرس العام الشامل لكافة صفحات وملفات وأقسام النظام (Comprehensive System Index)

### 1. الصفحات وعناصر التحكم الجديدة والمعدلة (Added & Modified Pages, Screens & UI Controls):
*   **نظام بطاقات العملاء والموردين التفاعلية (Partners Cards Grid Ecosystem):**
    *   [PartnerCardControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PartnerCardControl.xaml) & [PartnerCardControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PartnerCardControl.xaml.vb) - أداة بطاقة الشريك المخصصة (عميل / مورد) للتصميم الشبكي المتجاوب (`WrapPanel`) بمقاس 320px، تتضمن شارات الأنواع الذكية، الأرصدة الملونة، وقائمة عروض الأسعار المصغرة التفاعلية مع دعم النقر المباشر للتعديل أو فتح تفاصيل عرض السعر.
    *   [PartnersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PartnersPage.xaml) - شاشة العملاء والموردين المطورة كلياً بالتصميم الشبكي التفاعلي وإلغاء جداول الـ DataGrid والقوائم الجانبية المزدحمة.

*   **مركز تنبيهات انتهاء الوثائق الرسمية للموظفين (HR Alerts & Document Expiry):**
    *   [DocumentAlertRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DocumentAlertRowControl.xaml) & [DocumentAlertRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DocumentAlertRowControl.xaml.vb) - أداة عرض صفوف تنبيهات الوثائق المنتهية والتي قاربت على الانتهاء، مزودة بشريط مؤشر رأسي ملون (🔴 أحمر منتهي / 🟠 كهرماني ينتهي قريباً)، وأزرار الإجراء السريع لإرسال إشعار WhatsApp المباشر ونسخ نص الرسالة.
    *   [HRAlertsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAlertsPage.xaml) - مركز متابعة وتصفية الوثائق بالبحث اللحظي السريع، الكروت الإحصائية التفاعلية للفلترة الفورية، وتبويبات الفرز السريع (الكل / منتهية / تنتهي قريباً).

*   **تطبيق المشرف وإدارة التراخيص [LicenseManagerApp]:**
    *   [company_settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/company_settings_screen.dart) - شاشة الخصائص وتفضيلات النظام المستقلة لإدارة قواعد البيانات والتحكم بمفتاح تفعيل الموارد البشرية `EnableHR`، وضع التصنيع `ProductionMode`، وتصاميم الفواتير المخصصة والعملات وزر الحفظ المباشر.
    *   [dashboard_home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/dashboard_home_screen.dart) - لوحة التحكم الرئيسية المنظمة لكارتي إدارة التراخيص والخصائص، مع الفحص التلقائي واليدوي للتحديثات بضغطة زر.

*   **منظومة التقارير والتحليلات التنفيذية لمدراء الفروع [VegtablityManagerApp] (16 شاشة وتبويباً بنمط MVVM وتحديثات الداشبورد التفاعلية Clickable):**
    *   [ManagerMainScreen](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/manager_main_screen.dart) - الشاشة الرئيسية الشاملة للوحة الإدارة متعددة الشركات مع شريط التصفية الزمني الذكي، القائمة الجانبية المتكيفة (Sidebar/Drawer)، ومزامنة `initState` اللحظية لاسم وشعار الشركة من قاعدة البيانات مع حظر الكاش القديم.
    *   [LoginScreen](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/login_screen.dart) - بوابة تسجيل الدخول الموحدة للشركات مع التعرف التلقائي على الدومين الفرعي، وحفظ الجلسة الآمنة، وجلب الشعار والاسم الفعلي.
    *   [DashboardOverviewTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/dashboard_overview_tab.dart) - لوحة المؤشرات التفاعلية بالكامل (Clickable KPI Cards)، تدعم النقر الفوري على كافة البطاقات والرسوم البيانية وقائمة كبار العملاء لفتح التفاصيل المالية العميقة.
    *   [MetricDetailSheet](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/metric_detail_sheet.dart) - نافذة التفاصيل العميقة المنبثقة الذكية (Modal Bottom Sheet للجوال و Dialog فخم للديسكتوب) لاستعراض تفاصيل المبيعات، الأرباح، الفواتير، الديون، وبطاقات العملاء مع الإلغاء الكامل لحقل الضريبة.
    *   [ProductProfitsTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/product_profits_tab.dart) - تبويب أرباح الأصناف مع البحث اللحظي وتصنيف الهوامش الربحية الملونة والفرز التفاعلي.
    *   [InvoiceProfitsTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/invoice_profits_tab.dart) - تبويب أرباح الفواتير وتحليل هوامش كل فاتورة وتكلفة بضاعتها واسم الكاشير والعميل.
    *   [CategoryProfitsTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/category_profits_tab.dart) - تبويب أرباح التصنيفات ومقارنة مساهمة كل قسم في المبيعات والأرباح الإجمالية.
    *   [ExecutivePnLTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/executive_pnl_tab.dart) - تبويب قائمة الأرباح والخسائر التنفيذية (P&L) وحساب صافي الدخل التشغيلي ومجمل الربح والمصروفات.
    *   [CustomerProfitabilityTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/customer_profitability_tab.dart) - تبويب ربحية العملاء ورصد العملاء الأكثر والأقل تحقيقاً للأرباح.
    *   [SalesTrendsTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/sales_trends_tab.dart) - تبويب حركة واتجاهات المبيعات وتحليل فترات الذروة والمقارنة بالرسوم البيانية.
    *   [TopCustomersTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/top_customers_tab.dart) - تبويب كبار العملاء وترتيبهم بحجم المبيعات والمدفوعات والمستحقات وبطاقات التفاصيل المنبثقة.
    *   [AgingDebtTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/aging_debt_tab.dart) - تبويب تقادم وأعمار الديون بجدولة الفترات الائتمانية (0-30، 31-60، 61-90، +90 يوم).
    *   [InventoryValuationTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/inventory_valuation_tab.dart) - تبويب تقييم المخزون ورأس المال المجمد وقيمة البيع والأرباح الكامنة بالمستودعات.
    *   [SlowMovingTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/slow_moving_tab.dart) - تبويب الأصناف الراكدة وبطيئة الحركة وتحليل رأس المال المعطل.
    *   [ExpensesAnalysisTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/expenses_analysis_tab.dart) - تبويب تحليل وتصنيف المصروفات والبنود التشغيلية والإدارية.
    *   [CashierPerformanceTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/cashier_performance_tab.dart) - تبويب أداء الكاشيرات ومتابعة كفاءة المستخدمين وحجم فواتيرهم.
    *   [PaymentMethodsTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/payment_methods_tab.dart) - تبويب تحليل وتوزيع طرق الدفع (نقد، شبكة/كي نت، آجل، دفع مقسم).
    *   [WastageAnalysisTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/wastage_analysis_tab.dart) - تبويب تحليل الهوالك والتوالف وتكلفتها الإجمالية ونسب الهدر لكل صنف ومستودع.
    *   [ShiftsAnalyticsTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/shifts_analytics_tab.dart) - تبويب تحليلات وحركة الورديات ومقارنة النقدية الفعلية بالمتوقعة بالدرج ورصد الفروقات.

*   **نظام الموارد البشرية والرواتب لسطح المكتب (WPF HR & Payroll):**
    *   [HREmployeesPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HREmployeesPage.xaml) - شاشة إدارة شؤون الموظفين، الترقيم (10 موظفين/صفحة)، الحقول المخصصة العمودية (EAV)، ومفردات الرواتب.
    *   [DynamicFieldEditorControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DynamicFieldEditorControl.xaml) - محرر ديناميكي مخصص لإنشاء وتعديل قيم الحقول والوثائق وشارات التنبيه المسبق 🔔.
    *   [HRLeavesPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRLeavesPage.xaml) & [HRLeavesPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRLeavesPage.xaml.vb) - شاشة طلبات الإجازات واحتساب الرصيد السنوي، زر "➕ جديد / مسح"، مزامنة اسم الموظف، البحث الفوري الذكي بالموظف مع فتح القائمة المنسدلة تلقائياً بمجرد إدخال النص دون الحاجة للضغط على السهم، وإمكانية تعديل السجل الحالي مع حماية الصلاحيات.
    *   [LeaveRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/LeaveRowControl.xaml) & [LeaveRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/LeaveRowControl.xaml.vb) - أداة السطر المخصصة لسجل الإجازات ومباشرات العمل وبادجات التأخير وطباعة النماذج الفورية مع زر "✏️ تعديل".
    *   [HRAttendancePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAttendancePage.xaml) - شاشة تسجيل الحضور والانصراف، ساعات الإضافي، دقائق التأخير، وخصومات الغياب وزر التحضير الجماعي.
    *   [AttendanceRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AttendanceRowControl.xaml) - أداة السطر التفاعلية لسجل الحضور والانصراف مع التلوين حسب الحالة.
    *   [HRPayrollPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRPayrollPage.xaml) - شاشة توليد مسير الرواتب الشهري، تعديل الاستحقاقات والاستقطاعات، الاعتماد المالي وقفل التعديل، وطباعة قسائم الرواتب، مع حظر قاطع لتوليد مسير جديد لشهر معتمد ومقفل وإلزام المستخدم بإلغاء الاعتماد أولاً لحماية سلامة البيانات المالية.
    *   [PayrollRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PayrollRowControl.xaml) - أداة السطر التفاعلية الذكية لمسير الرواتب بالتنقل بـ Enter وإعادة الاحتساب الفوري وقفل السطور المعتمدة.
    *   [HREndOfServicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HREndOfServicePage.xaml) - حاسبة مكافأة نهاية الخدمة، البحث بالموظف عبر SearchableDropdown، والتحكم الذكي بالأرقام وبدل الإجازات النقدي.
    *   [EndOfServiceRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/EndOfServiceRowControl.xaml) - أداة السطر المخصصة لسجل تصفيات نهاية الخدمة وبادجات أسباب الترك والطباعة الفورية.
    *   [HRSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRSettingsPage.xaml) - إعدادات وتخصيص الحقول بتصميم شبكي (Cards Grid) وتلميحات الأنواع الفورية (Tooltips & Tags).
    *   [CustomFieldCardControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/CustomFieldCardControl.xaml) - أداة البطاقة الشبكية للحقول المخصصة بأيقونات الأنواع (📅 📝 🔢) وتلميحات التاج وشارات التفعيل.
    *   [DateBoxControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DateBoxControl.xaml) - أداة الإدخال والتنسيق التلقائي الموحد للتواريخ بدلاً من DatePicker.

*   **أدوات إدخال السطور وعناصر التحكم لسطح المكتب (Desktop Controls & Custom Row Controls):**
    *   [InvoiceItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/InvoiceItemRowControl.xaml) & [InvoiceItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/InvoiceItemRowControl.xaml.vb) - عنصر تحكم مخصص لحل محل DataGrid في فواتير المبيعات والمشتريات، يدعم البحث بالباركود وبالقائمة الذكية `SearchableDropdown`، فحص عروض الأسعار، الحماية من تكرار الفاصلة العشرية، فحص رصيد المخزون بشكل غير متزامن `Task.Run`، وتسريع دورة التنقل بـ Enter دون تجميد الواجهة.
    *   [QuoteItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/QuoteItemRowControl.xaml) & [QuoteItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/QuoteItemRowControl.xaml.vb) - عنصر تحكم مخصص لسطور عروض الأسعار (مبيعات ومشتريات) مع التنقل السريع، التحديث اللحظي للسعر في الذاكرة أثناء الكتابة، ودالة التمييز البصري والتركيز الفوري `HighlightAndFocusPrice()`.
    *   [RecipeItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/RecipeItemRowControl.xaml) & [RecipeItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/RecipeItemRowControl.xaml.vb) - عنصر تحكم مخصص لسطور مكونات الوصفات والمواد الخام بالبحث الذكي وحساب تكلفة الوحدة والتنقل بـ Enter.
    *   [WastageItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/WastageItemRowControl.xaml) & [WastageItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/WastageItemRowControl.xaml.vb) - عنصر تحكم مخصص لسطور التوالف والهوالك وعرض الرصيد بعد الخصم وحذف الصف.
    *   [StockTakeItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/StockTakeItemRowControl.xaml) & [StockTakeItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/StockTakeItemRowControl.xaml.vb) - عنصر تحكم مخصص لسطور الجرد الآلي وحساب الفروقات وزر تحديث الرصيد الدفتري 🔄.
    *   [AccountTreeControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AccountTreeControl.xaml) & [AccountNode.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/AccountNode.vb) - أداة شجرة الحسابات الهرمية التفاعلية متعددة المستويات مع التظليل الذكي وإضافة الحسابات الفرعية التلقائية.
    *   [SearchableDropdown.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml) & [SearchableDropdown.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml.vb) - أداة القائمة المنسدلة الذكية القابلة للبحث البديلة للـ ComboBox، والمستخدمة على نطاق واسع في النظام (اختيار الموظفين، الشركاء، الحسابات، والأصناف). تم تطويرها وتحديثها لمعالجة تداخل أحداث ماوس WPF، دعم التحديد الكلي الفوري بنقرة واحدة (Single-Click SelectAll) والنقر المزدوج، إضافة أزرار الإجراء السريع (زر المسح المباشر ✕ وزر السهم المنسدل ▼)، دعم زر Esc الذكي، وتكييف الارتفاع تلقائياً مع دعم كامل لاتجاه RTL.

*   **شاشات سطح المكتب المطورة (WPF Desktop Pages):**
    *   [SalesInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml) & [PurchaseInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml) - فواتير المبيعات والمشتريات المطورة بالـ ItemsControl وسطور `InvoiceItemRowControl` وسرعة الإضافة المباشرة للسطور والفوكس التلقائي على الكمية وتصدير PDF.
    *   [QuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/QuotePage.xaml) & [PurchaseQuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml) - شاشات عروض أسعار العملاء والموردين مع سطور `QuoteItemRowControl` المتجاوبة وأداة البحث السريع في أصناف العرض (`QuoteItemSearchDropdown` باستخدام `SearchableDropdown`) للانتقال الفوري لصفحة الصنف وتحديده للتعديل دون التأثير على باقي الأصناف عند الحفظ.
    *   [JournalEntryPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/JournalEntryPage.xaml) - كارت البحث والتصفية المتقدم المتحرك (Animation) للبحث برقم القيد والحالة ونطاق التاريخ.
    *   [ProfitLossPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ProfitLossPage.xaml) - تقرير الأرباح والخسائر والمقارنة الشهرية الأفقية ورسوم LiveCharts والنسبة من المبيعات.
    *   [RecipePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml) - إدارة الوصفات مع كارت الفلترة المنزلق وترقيم الصفحات 10/صفحة واللوحة الجانبية القابلة للطي.
    *   [WastagePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/WastagePage.xaml) & [StockTakePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/StockTakePage.xaml) - كروت الفلترة وترقيم صفحات سجلات الهالك والجرد الآلي بمعدل 10 سجلات/صفحة وزر طباعة سند الجرد الرسمي PDF.
    *   [ShiftsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ShiftsPage.xaml) - ضبط وتوحيد رؤوس أقسام التدفق النقدي الفعلي بالدرج وتثبيت حساب الصندوق الرئيسي على 1101.
    *   [CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml) - قصر الشاشة على البيانات التجارية الأساسية، وإزالة كروت التفضيلات ليتم التحكم بها من تطبيق الإدارة وقواعد البيانات.
    *   [UpdateAvailableDialog.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/UpdateAvailableDialog.xaml) - نافذة حوار التحديث التلقائي لسطح المكتب مع شريط تقدم التنزيل الفوري.
    *   [ReportsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ReportsPage.xaml) & [ReportsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ReportsViewModel.vb) & [ReportRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/ReportRowControl.xaml) - التطوير الشامل لشاشة التقارير (15 تقريراً بما فيها تقرير مبيعات الفروع والمخازن `WarehouseID`، شريط الإجماليات العلوي لكل تقرير، استبدال `DataGrid` بأداة `ReportRowControl` المخصصة، طي القائمة الجانبية بـ Animation انسيابي، الفلاتر السياقية بـ `SearchableDropdown`، والبحث الفوري داخل النتائج).
    *   [AccountStatementPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/AccountStatementPage.xaml) & [AccountingService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/AccountingService.vb) & [ReportModels.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/ReportModels.vb) - عرض أرقام كشف الحساب بـ 3 أرقام عشرية مطابقة لقاعدة البيانات بدون أي تقريب (`TruncateTo3Decimals` / `ROUND(..., 3, 1)`) في الشاشة وتصدير PDF و CSV.

*   **شاشات وتحديثات تطبيق الموبايل [Vegtablity_App]:**
    *   [BarcodePrintScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/barcode_print_screen.dart) - شاشة طباعة ملصقات الباركود للمنتجات (عادية/تصنيع/وسيط) وتحديد النسخ والمعاينة والطباعة الحرارية المباشرة.
    *   [InvoiceLookupScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/invoice_lookup_screen.dart) - شاشة الاستعلام السريع برقم الفاتورة لعرض التفاصيل المالية والبيانات والدليفري وإعادة الطباعة.
    *   [DailyOrdersScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_orders_screen.dart) - شاشة متابعة وجدولة شحنات التوصيل اليومية وإعادة طباعتها حرارياً.
    *   [RecipeManagementScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/recipe_management_screen.dart) & [AddRecipeScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/add_recipe_screen.dart) - شاشات استعراض وإدخال الوصفات بالكاميرا ومسح الباركود السريع لمنتجات التصنيع.
    *   [CloseShiftScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/close_shift_screen.dart) - إعادة تنظيم بطاقة تسوية الكاش لعرض مبيعات ومشتريات الكاش النقدية الفعلية فقط وسندات الصندوق وعزل مبيعات الشبكة.
    *   [TemporaryOrderScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/temp_order_screen.dart) - إدخال تفاصيل ومواعيد شحن وتوصيل الطلبات للعملاء وإخفاء تفاصيل الزبون المؤقت للعملاء المسجلين.
    *   [PrinterSettingsScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/printer_settings_screen.dart) - خيار نمط طباعة الشبكة (Direct Text vs HD Canvas Raster) وعدد النسخ وحفظ الإعدادات محلياً في SharedPreferences.
    *   [UpdateDialog](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/update_dialog.dart) - نافذة حوار التحديث التلقائي للموبايل لتنزيل الـ APK وتثبيته بـ `open_filex`.
    *   [SyncCenterScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/sync_center_screen.dart) & [SyncViewModel](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/sync_viewmodel.dart) & [OfflineSyncService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/offline_sync_service.dart) - منظومة مركز المزامنة المستقلة بنمط MVVM لإدارة ومزامنة العمليات المحفوظة بدون إنترنت (فواتير، سندات، هالك، جرد مخزني) بشكل جماعي أو منفرد لكل عملية مع شريط مؤشر تقدم مباشر وتقرير تفصيلي لما تم مزامنته.
    *   [payment_link_issue_dialog.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/payment_link_issue_dialog.dart) - أداة حوار مستقلة (`showConsolidatedPaymentLinkDialog`) لإصدار روابط الدفع المنفردة والمجمعة لعدة فواتير غير محصلة مع اختيار البوابة وتعبئة بيانات العميل ومشاركة الرابط عبر WhatsApp وعرض وطباعة QR.
    *   [ReceiptVoucherScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/receipt_voucher_screen.dart) & [PaymentVoucherScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/payment_voucher_screen.dart) & [GeneralReceiptVoucherScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_receipt_voucher_screen.dart) & [GeneralPaymentVoucherScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_payment_voucher_screen.dart) - عزل حسابات بوابات الدفع عن سندات الصرف والقبض والمشتريات، ودعم إصدار رابط دفع مجمع في شاشة تحصيلات العملاء دون إنشاء سند قبض لمنع ازدواجية القيود، مع ترقية التصميم البصري (Modern Light Theme & Gradient AppBar) وإصلاح توازن الأقواس البرمجية في قائمة الحسابات بشاشة سند القبض.
    *   [PosScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart) & [DeliverySummaryCard](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/delivery_summary_card.dart) - اعتماد بطاقة بيانات التوصيل المدمجة في شاشة الفاتورة (`temp_order` مع إخفائها في وضع `direct`)، وتنظيف بيانات توصيل العميل `_clearDeliveryInfo` تلقائياً بعد الحفظ/الطباعة لمنع تداخل بيانات العملاء، وحماية الإرسال ضد التكرار (`_isSubmittingInvoice` وبصمة الفاتورة).
    *   [SalesInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml) & [SalesInvoicePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml.vb) & [PurchaseInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml) - إضافة كارت ونافذة إدخال/تعديل بيانات التوصيل المربوطة بخاصية `temp_order` ذرياً في WPF عند الإنشاء أو فتح فاتورة قديمة، وإظهار شارة رقم الوردية (`HasShiftID`) واسم الجهاز المنشئ (`HasDeviceName`) شرطياً في ترويسة الفاتورة.
    *   [ReceiptVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ReceiptVoucherPage.xaml) & [PaymentVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PaymentVoucherPage.xaml) & [VouchersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/VouchersPage.xaml) - استبدال `ComboBox` حقل المستلم/المستلم منه بأداة [SearchableDropdown](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml.vb) الذكية مع الفلترة اللحظية في الذاكرة.
    *   [DailyOrdersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/DailyOrdersPage.xaml) & [DailyOrdersScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_orders_screen.dart) - إضافة زر وبطاقة ملخص وطباعة تقرير الطلبات اليومية المجمع والتفصيلي في WPF (A4) وتطبيق Flutter (80mm / 58mm) بنمط MVVM.
    *   [PartnerSelectionScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/supplier_selection_screen.dart) & [QuickAddPartnerDialog](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/quick_add_partner_dialog.dart) - إضافة زر `+` في قائمة موردي فاتورة المشتريات بـ Flutter لفتح حوار منبثق لإضافة مورد جديد عبر نفس SP الخاص بـ WPF (`sp_Partner_Save`) واختياره تلقائياً فور الحفظ.
    *   [InventoryCostingSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/InventoryCostingSettingsPage.xaml) & [InventoryCostingSettingsPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/InventoryCostingSettingsPage.xaml.vb) - صفحة إعدادات تسعير وتكلفة المخزون والوصفات في قسم المخازن باستخدام `SearchableDropdown` و`SetupReadinessBannerControl` ومؤشر تقدم التحديث المباشر ومقارنة أسعار الوصفات (قبل / بعد).

---

### 2. الكلاسات ومزودات الحالة ومحركات الطباعة والخدمات (Classes, ViewModels, Providers & Services):
*   **نماذج ومزودات تطبيق إدارة التقارير [VegtablityManagerApp]:**
    *   [ReportsProvider](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/providers/reports_provider.dart) - مزود الحالة الرئيسي بنمط MVVM لإدارة جلب وتحميل التقارير الـ 16 والفلترة الزمنية والتكامل مع الشركة النشطة.
    *   [AuthProvider](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/providers/auth_provider.dart) - إدارة جلسات الدخول والتوكن والربط الحي التلقائي الفوري لإعدادات واسم وشعار الشركة من قاعدة البيانات مع منع الكاش القديم `force: true` ومطابقة الشركة المحددة بـ `SharedPreferences`.
    *   [CompanySettingsModel](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/models/company_settings_model.dart) - نموذج إعدادات المنشأة، مزود بآلية مرنة ديناميكية 100% لاستخلاص اسم الشركة `CompanyName` بجميع الصيغ بدون أي تثبيت مسبق.
    *   [DashboardSummaryModel](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/models/dashboard_summary_model.dart) - نموذج الملخص التنفيذي ومؤشرات الأداء مع الحذف التام لحقل الضريبة الملغي.
    *   [KpiCardWidget](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/kpi_card_widget.dart) - عنصر واجهة تفاعلي قابل للنقر دائماً بمؤشر الفأرة اليدوي والتموج المائي وشارة `تفاصيل ❯`.
    *   [CompanySelectorHeader](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/company_selector_header.dart) - ترويسة الشركة الحية لعرض الاسم التجاري الفعلي المأخوذ من الداتابيز والشعار المعتمد.
    *   [ApiClient](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/core/api_client.dart) - عميل Dio الموحد لإرسال ترويسات التفويض وتوجيه الروابط.

*   **محرك وسيرفر الـ API الخلفي [VegtablityApi]:**
    *   [NoCacheStaticFiles](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/main.py) - فئة مخصصة في خادم FastAPI لخدمة ملفات الويب مع حظر كاش المتصفح نهائياً وإلزام المتصفح بتحميل أحدث ملفات JS وحظر Service Worker القديم.
    *   [report_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/report_service.py) - محرك التقارير المعتمد حصرياً على الإجراءات المخزنة (Pure Stored Procedures) وحظر أي استعلام SQL مباشر، مع إلغاء حقل الضريبة كلياً.
    *   [license_control_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/license_control_service.py) & [db_procedures_controls.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures_controls.py) - إدارة إعدادات المنشآت والتراخيص بالـ API وتمرير باراميتر `@EnableHR` و `@ProductionMode`.
    *   [update_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/update_service.py) & [updates_manifest.json](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/data/updates_manifest.json) - محرك إدارة التحديثات التلقائية ودعم نكهة تطبيق الإدارة `license_manager`.
    *   [shift_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/shift_service.py) & [shift.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/shift.py) - دعم تفصيل الكاش والشبكة وحساب النقدية المتوقعة بالدرج وتصفير كاش الوردية عند الإغلاق.
    *   [myfatoorah_gateway.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/integrations/myfatoorah_gateway.py) & [integration_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/integrations/integration_service.py) & [integrations.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/integrations.py) - الكلاس المعزول `MyFatoorahGateway` لبوابة MyFatoorah API v2 (`InitiatePayment`, `SendPayment`, `ExecutePayment`, `GetPaymentStatus`, `MakeRefund`, `GetRefundStatus`) مع استخلاص `ValidationErrors`/`FieldsErrors` والتحقق الأمني من توقيع `MyFatoorah-Signature` (HMAC-SHA256 Base64) في Webhook V2.

*   **متحكمات ونماذج الموارد البشرية والرواتب (WPF ViewModels & Models):**
    *   [PartnersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PartnersViewModel.vb) - إدارة البطاقات الشبكية للعملاء والموردين وربط عروض الأسعار المجمعة `PartnerQuoteSummaryItem` لسرعة العرض دون استعلامات متكررة.
    *   [HRAlertsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAlertsViewModel.vb) - إدارة وتصفية تنبيهات الوثائق المنتهية، الفلترة اللحظية، وتوليد إشعار واتساب التلقائي وفحص WhatsApp Desktop أولاً ثم التحول لـ WhatsApp Web ونسخ النص للحافظة.
    *   [HRDocumentPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/HRDocumentPrinter.vb) - محرك طباعة مستندات الموارد البشرية الـ 5 مع رسم شعار وبيانات الشركة ديناميكياً من `CompanySettings` مع الحفاظ على النسبة والتناسب `Aspect Ratio`.
    *   [HREmployeesViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HREmployeesViewModel.vb) - إدارة الموظفين، الترقيم 10/صفحة، والحقول المرنة.
    *   [HRLeavesViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRLeavesViewModel.vb) & [EmployeeLeave.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/HR/EmployeeLeave.vb) - إدارة الإجازات، أمر الإضافة الجديد `NewLeaveCommand`، وتحديث سجلات الإجازة والمباشرة القائمة وحمايتها بالصلاحيات.
    *   [HRAttendanceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAttendanceViewModel.vb) - متابعة الحضور والانصراف والإضافي والغياب.
    *   [HRPayrollViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRPayrollViewModel.vb) - توليد مسيرات الرواتب الشهرية، الاعتماد المالي وترحيل القيد، وإلغاء الاعتماد.
    *   [HREndOfServiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HREndOfServiceViewModel.vb) - احتساب مكافأة نهاية الخدمة، بدل الإجازات النقدي، والطباعة الرسمية.
    *   [HRSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRSettingsViewModel.vb) - تعريف وتعديل الحقول المخصصة EAV.
    *   [HRService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/HRService.vb) - خدمة استدعاء كافة الإجراءات المخزنة لمخطط [HR].

*   **خدمات ومتحكمات ومصممي الطباعة لسطح المكتب والموبايل:**
    *   [SalesInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SalesInvoiceViewModel.vb) & [PurchaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseInvoiceViewModel.vb) - التحقق قبل الحفظ `ValidateInvoiceItemsBeforeSave`، والإضافة المباشرة السريعة للسطور `ObservableCollection` وتصدير PDF.
    *   [QuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/QuoteViewModel.vb) & [PurchaseQuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseQuoteViewModel.vb) - إدارة عروض الأسعار والربط المباشر مع سطور `QuoteItemRowControl`.
    *   [RecipeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/RecipeViewModel.vb) & [ProductService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/ProductService.vb) & [RecipeService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/RecipeService.vb) - ربط المستودع وجلب تكلفة المواد الخام وترقيم الصفحات وتصدير PDF/CSV.
    *   [WastageViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/WastageViewModel.vb) & [StockTakeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/StockTakeViewModel.vb) - إدارة الجرد والهالك وترقيم الصفحات وطباعة السندات الرسمية.
    *   [ShiftsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ShiftsViewModel.vb) - تحسين التعرف على حساب الكاش `1101` ومسميات الصندوق وحصر الكاش الفعلي.
    *   [ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb) - تصدير الفواتير، الوصفات، تقرير الأرباح والخسائر، وسندات الجرد إلى PDF و Excel باحترافية.
    *   [InvoicePrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/InvoicePrinter.vb) - محرك طباعة فواتير المبيعات المكتبي (التصميم التلقائي والتفصيلي)، مع تخصيص نقطة بداية مستقلة للورقة الثانية `ITEM_START_CM_PAGE2 = 5.2F` (على بعد 2.0 سم من `Account No:`) لتقليص المسافة الفارغة بعد نهاية الورقة الأولى دون المساس إطلاقاً بتخطيط وأبعاد الورقة الأولى.
    *   [AutoUpdateService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/AutoUpdateService.vb) & [UpdateService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/update_service.dart) & [update_service.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/services/update_service.dart) - خدمات التحديث التلقائي الشاملة للتطبيقات الثلاثة (WPF, Mobile, LicenseManager).
    *   [DatabaseHelper.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/DatabaseHelper.vb) - تشفير بيانات الاتصال بـ AES-256 وقراءة اسم قاعدة البيانات من `dbconfig.dat`.
    *   [BarcodePrintViewModel](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/barcode_print_viewmodel.dart) & [BarcodePrintDesigner](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/barcode_print_designer.dart) - متحكم ومصمم ملصقات الباركود عالي الدقة (HD Canvas + Bluetooth ESC/POS + Sunmi Native).
    *   [InvoicePrintDesigner](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/invoice_print_designer.dart) & [ReceiptDesigner](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/receipt_designer.dart) - محركات وتصاميم الطباعة الحرارية والمصورة وطباعة بطاقات الوصفات بجميع المقاسات (58mm و 80mm).
    *   [PrinterService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart) - طباعة أحدث مستند `printLastAddedDocument()` وتكرار النسخ وقصر الإعدادات على الذاكرة المحلية للجهاز.
    *   [PosProvider](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart) & [ShiftProvider](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/shift_provider.dart) - حفظ واسترجاع `ShiftID` تلقائياً وحساب الخصم والمدفوع والمتبقي.
    *   [MyFatoorahProvider.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/Integrations/MyFatoorahProvider.vb) & [MyFatoorahGatewayService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/integrations/myfatoorah_gateway_service.dart) & [IntegrationPosService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/integrations/integration_service.dart) - العزل الكامل لبوابة MyFatoorah API v2 في كلاسات مستقلة على مستوى WPF و Flutter (`SendOrExecutePaymentAsync`, `GetPaymentStatus`, `MakeRefund`, `GetRefundStatus`)، مع آلية `cacheGatewayAccountIds` و `filterOutGatewayAccounts` لعزل حسابات البوابات عن السندات والمشتريات.
    *   [IntegrationSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/Integrations/IntegrationSettingsViewModel.vb) & [IntegrationSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/Integrations/IntegrationSettingsPage.xaml) - فصل قوائم الحسابات المتاحة لكل قائمة منسدلة (`AvailableDebitAccounts`, `AvailableCreditAccounts`, `AvailableCommissionAccounts`, `AvailableRefundDebitAccounts`, `AvailableRefundCreditAccounts`) وإعادة ربطها ديناميكياً عند البحث والاختيار.
    *   [VoucherPrintDesigner](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/voucher_print_designer.dart) - تحسين طباعة جدول الفواتير المسددة بالسند باستخدام عمودين (`addTwoColumnRow`) في القوالب الحرارية.
    *   [DailyOrdersReportPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/DailyOrdersReportPrinter.vb) & [DailyOrdersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DailyOrdersViewModel.vb) & [OrderService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/OrderService.vb) - محرك وخدمة ومتحكم تقرير الطلبات اليومية المجمع والتفصيلي في WPF (جدول الأصناف المجمع بالكمية وعدد الطلبات + جدول تفاصيل الطلبات والفواتير والتوصيل).
    *   [DailyOrdersReportPrintDesigner](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/daily_orders_report_print_designer.dart) & [DailyOrdersViewModel](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/daily_orders_viewmodel.dart) & [DailyOrdersReportModel](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/daily_orders_report_model.dart) - منظومة MVVM القابلة لإعادة الاستخدام في Flutter لطباعة تقرير وملخص الطلبات اليومية بمقاسي `80mm` و`58mm` (Sunmi / Bluetooth ESC/POS / Network Direct & Raster) عبر [PrinterService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart).
    *   [DeviceIdentityHelper](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/core/utils/device_identity_helper.dart) & [MainActivity.kt](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/android/app/src/main/kotlin/com/example/vegtablity_app/MainActivity.kt) - جلب اسم الجهاز المنشئ للفاتورة (`getDeviceName`) وتوليد معرف عدم التكرار (`newRequestId`) وربطهما مع `DeviceName` و`ClientRequestId` في [PosProvider](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart) و[BaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/BaseInvoiceViewModel.vb) و[InvoiceService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/InvoiceService.vb) و[invoice_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/invoice_service.py).
    *   [PartnerService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/PartnerService.vb) & [Partner.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/Partner.vb) & [partner_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/partner_service.py) & [partners.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/partners.py) - إضافة دالة الفلترة في الذاكرة `FilterPartners` لإلغاء ثقل البحث لكل حرف في الفواتير وعروض الأسعار والسندات، وإضافة مسار `POST /partners/` بالـ FastAPI المرتبط بـ `[Sales].[sp_Partner_Save]`.
    *   [InventoryCostingSettings.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/InventoryCostingSettings.vb) & [InventoryCostingSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/InventoryCostingSettingsViewModel.vb) & [InventoryService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/InventoryService.vb) & [SetupReadinessHelper.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/SetupReadinessHelper.vb) - إدارة سياسات تسعير المخزون (المشتريات، التحويلات، الهوالك، الجرد، الوصفات)، وتكامل فحص الجاهزية `IsInventoryCostingApproved` وأولوية التسعير الموحدة ورسائل `@errors` في [SystemMessages.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Errors/SystemMessages.vb).

---

### 3. الإجراءات المخزنة وتعديلات قاعدة البيانات المضافة والمعدلة (Added & Modified SQL, Stored Procedures & Triggers):
*   **تريجر تحديث حالة الوردية [Sales].[trg_Shifts_StatusChange] في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):**
    *   فصل مسار `Open` عن `Closed` كلياً: عند الفتح يتم إلغاء قيود التسوية الوهمية وإلغاء ترحيل الفواتير (`IsPosted = 0`) دون إنشاء قيد تسوية. وعند الإغلاق يتم ترحيل الفواتير وإنشاء قيد عجز/فائض الكاش فقط عند وجود فرق فعلي.
    *   حصر رصيد الكاش بالمدفوعات النقدية الفعلية لحساب الصندوق `1101%`، واستبعاد مبيعات الشبكة (K-Net/Visa) أو البنوك أو الآجل من رصيد الكاش المتوقع بالدرج.
*   **إجراءات لوحة المؤشرات والتقارير التنفيذية (Executive Reports Stored Procedures):**
    *   `[Reports].[sp_DashboardSummary]` - حساب مؤشرات الأداء الحية (المبيعات، الأرباح، الفواتير، الديون) مع الإلغاء الكامل لحقل الضريبة.
    *   `[Reports].[sp_ExecutivePnLSummary]` - استخراج تقرير قائمة الأرباح والخسائر التنفيذية ومجمل الربح وصافي الدخل والمصروفات.
    *   `[Settings].[sp_CompanySettings_Get]` - جلب اسم وشعار وإعدادات المنشأة ديناميكياً للـ API وتطبيق الويب.
*   **إجراءات لوحة التحكم والتراخيص [License Control Procedures]:**
    *   `[Settings].[sp_CompanySettings_Get_Ctrl]` - قراءة وتصدير تفضيلات النظام وقواعد البيانات.
    *   `[Settings].[sp_CompanySettings_Save_Ctrl]` - تحديث وتخزين خيارات `EnableHR` و `ProductionMode` وتصاميم الفواتير المخصصة والبيانات العامة بأمان.
*   **إجراءات ترقيم الصفحات والبحث المتقدم (Pagination & Paged Search Procedures):**
    *   `[Accounting].[38_sp_JournalEntry_GetPaged_Search.sql]` - ترقيم وبحث وتصفية القيود اليومية مع الحفاظ على التوافق الرجعي 100%.
    *   `[Inventory].[sp_Recipe_GetAll]` - تطبيق ترقيم صفحات سجل الوصفات بمعدل 10 وصفات/صفحة.
    *   `[Inventory].[sp_StockTake_GetAll_Paged]` & `[Inventory].[sp_Wastage_GetAll_Paged]` - ترقيم صفحات سجلات الجرد الآلي والتوالف بمعدل 10 سجلات/صفحة.
*   **إجراءات الورديات وإغلاق الصندوق:**
    *   `[Sales].[sp_Shift_GetSummary]` & `[Sales].[sp_Shift_Close]` - تثبيت حساب الصندوق الرئيسي على `1101` و `1101%` حصراً، وعزل مبيعات ومشتريات الشبكة والبنوك `1102`.
*   **إجراءات الوصفات والتصنيع المخزني:**
    *   `[Inventory].[sp_Product_GetForRecipeIngredients]` - جلب المواد الخام وحساب متوسط التكلفة `AvgCostPrice` حسب المستودع.
    *   `[Inventory].[sp_Recipe_Save_XML]` & `[Inventory].[sp_Recipe_GetByProduct]` - حفظ واسترجاع تفاصيل ومكونات الوصفة بالربط مع `@WarehouseID`.
*   **المخطط المتكامل للموارد البشرية [HR] في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):**
    *   جداول الموظفين، الحقول المرنة EAV، الإجازات، الحضور والانصراف، مسيرات الرواتب والاعتماد المالي، وتصفية نهاية الخدمة، مع 12 إجراءً مخزناً مخصصاً لمخطط `[HR]`.
*   **إجراءات بوابات الدفع، عزل حسابات الدفع، وضبط إغلاق الوردية في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):**
    *   `[Accounting].[sp_GetPaymentAccounts]` — جلب حسابات الصندوق والبنوك (`AccountCode LIKE '11%'`) مع استبعاد حسابات بوابات الدفع افتراضياً (`@IncludePaymentGateways = 0` للسندات والمشتريات، و `= 1` للمبيعات).
    *   `[Accounting].[sp_Integration_EnsureProviderEntityAndAccount]` — التوليد التلقائي لحساب البوابة الفرعي تحت الحساب الرئيسي `'11'` وحساب مصروف العمولات الفرعي تحت `'65'` (`مصروف عمولات - <اسم البوابة>`).
    *   `[Sales].[sp_Shift_Close]` — إزالة إنشاء قيد فرق الكاش المكرر من الإجراء المخزن والاكتفاء بالتوليد التلقائي عبر التريجر `[Sales].[trg_Shifts_StatusChange]` عند تحول الحالة إلى `'Closed'`.
*   **تأمين الفواتير، الربط الذري للتوصيل، وتقرير الطلبات اليومية في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):**
    *   `[Sales].[InvoiceHeader]` (`DeviceName`, `ClientRequestId`, `UX_InvoiceHeader_ClientRequestId`) — حفظ اسم الجهاز المنشئ للفاتورة وفهرس عدم تكرار فريد مصفى (`WHERE ClientRequestId IS NOT NULL`) لمنع حفظ نفس الفاتورة مرتين.
    *   `[Sales].[sp_Invoice_Save_XML]` & `[Sales].[sp_Invoice_UpdateWithDelivery_XML]` — دعم `@DeviceName`، `@ClientRequestId` (Idempotency Check قبل الإدراج)، `@ClearDeliveryInfo`، والتحديث الذري للفاتورة مع بيانات التوصيل في معاملة واحدة (`Transaction`).
    *   `[Sales].[sp_TempOrder_GetDailyDeliveriesReport]` — إجراء مخزن موحد يرجع في استدعاء واحد 3 مجموعات نتائج: ملخص الأصناف المجمع، رؤوس الطلبات والفواتير والتوصيل، وتفاصيل منتجات كل طلب.
*   **التسعير المزدوج، إعدادات تكلفة المخزون، وحماية التريجر في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):**
    *   `[Inventory].[ProductStock].LastPurchasePrice` + `[Inventory].[sp_ProductStock_UpdateLastPurchasePrice]` — تحديث آخر سعر شراء للوحدة للأصناف `(0, 1)` عند ترحيل المشتريات واستعادته عند إلغاء الترحيل من داخل `[Sales].[trg_Invoice_Post]`.
    *   `[Sales].[trg_Invoice_Post]` + `[Inventory].[sp_Update_Manufactured_Costs]` — حماية ذرية كاملة بـ `SAVE TRANSACTION trg_InvPost_SP` و`THROW 503xx` المرتبطة بـ `@errors`، وقراءة سياسة الوصفات ديناميكياً (`AvgCostPrice` / `LastPurchasePrice`).
    *   `[Settings].[InventoryCostingSettings]` (مع Auto-Seed للبيانات التلقائية)، `sp_InventoryCostingSettings_Get/Save`، `[Inventory].[sp_Inventory_GetProductCostByPolicy]`، و`[Inventory].[sp_InventoryCosting_RecalculateRecipesWithPreview]`.

---

### 4. دليل وفهرس الأقسام الشامل لوثيقة خطة التطوير (Complete Table of Contents - Sections 1 to 79):

| # | عنوان القسم والمحور التطويري | النطاق والمجال الرئيسي |
|---|---|---|
| **01** | [الهيكل المعماري للنظام (System Architecture)](#1-الهيكل-المعماري-system-architecture) | المعمارية العامة والربط بـ FastAPI |
| **02** | [المسارات التدفقية للمستخدم والمبيعات والمشتريات](#2-المسارات-التدفقية-application-flows) | دورات العمل وتدفق البيانات |
| **03** | [خطة التنفيذ التقنية والمراحل البرمجية](#3-خطة-التنفيذ-التقنية-implementation-roadmap) | خارطة طريق الـ Backend والـ Frontend |
| **04** | [المزايا التنافسية ومرونة الواجهات المتجاوبة](#4-المزايا-التنافسية) | Responsive UI & Offline Mode |
| **05** | [ما تم إنجازه في خادم الـ API (VegtablityApi)](#5-ما-تم-إنجازه-في-الـ-api-vegtablityapi) | بنية الطبقات والتشفير وقواعد البيانات |
| **06** | [قسم عروض المشتريات (Purchase Quotations)](#6-قسم-عروض-المشتريات-purchase-quotations) | دورة عروض أسعار الموردين |
| **07** | [التحديثات والتحسينات المنجزة (مايو 2026)](#7-التحديثات-والتحسينات-المنجزة-مايو-2026) | مراجعات وتطويرات النظام الشاملة |
| **08** | [تحسينات لوحة المفاتيح والتنقل (Keyboard & Navigation)](#8-تحسينات-لوحة-المفاتيح-والتنقل-keyboard--navigation) | اختصارات الإدخال السريع |
| **09** | [تحديثات نظام عروض المشتريات (المرحلة الثانية)](#9-تحديثات-نظام-عروض-المشتريات-مايو-2026---المرحلة-الثانية) | مطابقة عروض الأسعار مع الفواتير |
| **10** | [تحديثات وهيكلة تطبيق الموبايل والربط بـ APIs](#10-تحديثات-وهيكلة-تطبيق-الموبايل-والربط-بـ-apis-مايو-2026) | تطبيق Flutter ونقاط الاتصال |
| **11** | [الميزات البرمجية المتقدمة في تطبيق الموبايل](#11-الميزات-البرمجية-المتقدمة-في-تطبيق-الموبايل-مايو-2026---المرحلة-الثالثة) | الكاميرا والماسح الضوئي وإدارة الحالات |
| **12** | [نظام ترخيص الأجهزة ومسبق التشغيل](#12-نظام-ترخيص-الأجهزة-ومسبق-التشغيل-مايو-2026---المرحلة-الرابعة) | حماية النسخ وتفعيل التراخيص |
| **13** | [تكامل وتحديثات خادم الـ APIs الخلفي المنجزة](#13-تكامل-وتحديثات-خادم-الـ-apis-الخلفي-المنجزة-fastapi-backend---مايو-2026) | تحسين استعلامات وسرعة الخادم |
| **14** | [نظام الترويسة الديناميكية للفواتير وإصلاحات الطباعة](#14-نظام-الترويسة-الديناميكية-للفواتير-وإصلاحات-الطباعة-مايو-2026---المرحلة-الخامسة) | هوية المنشأة وشعار الفواتير |
| **15** | [المكتبات والحزم المستخدمة في تطبيق الهاتف](#15-المكتبات-والحزم-المستخدمة-في-تطبيق-الهاتف-app-dependencies--packages) | حزم ومكتبات Flutter المعتمدة |
| **16** | [نظام المزامنة السحابية لإعدادات الطابعات الحرارية](#16-نظام-المزامنة-السحابية-لإعدادات-الطابعات-الحرارية-مايو-2026---المرحلة-السادسة) | إعدادات ومقاسات الطباعة |
| **17** | [نظام عروض الشركاء وتعدد واجهات الشاشة الرئيسية](#17-نظام-عروض-الشركاء-وتعدد-واجهات-الشاشة-الرئيسية-مايو-2026---المرحلة-السابعة) | العروض والواجهات المتعددة |
| **18** | [تطوير نظام حماية وتراخيص الأجهزة والاشتراكات](#18-تطوير-نظام-حماية-وتراخيص-الأجهزة-والاشتراكات-مايو-2026---المرحلة-الثامنة) | تشفير UUID وتأمين التراخيص |
| **19** | [تكامل ودعم حفظ الفواتير بنظام الـ XML](#19-تكامل-ودعم-حفظ-الفواتير-بنظام-الـ-xml-مايو-2026---المرحلة-التاسعة) | معالجة الفواتير عبر XML Procedures |
| **20** | [شاشة تقرير الفواتير اليومية والمستخدم](#20-شاشة-تقرير-الفواتير-اليومية-والمستخدم-مايو-2026---المرحلة-العاشرة) | استعراض ومطابقة فواتير اليوم |
| **21** | [تطوير معمارية إدارة الورديات وتسوية القيود النقدية](#١٢-تطوير-معمارية-إدارة-الورديات-وتسوية-القيود-النقدية-shift-architecture--cash-flow-settlement) | الورديات والتدفق النقدي |
| **22** | [تطوير السندات (Vouchers) والطباعة ومزامنة البيانات](#١٣-تطوير-السندات-vouchers-والطباعة-ومزامنة-البيانات) | سندات القبض والصرف |
| **23** | [نظام الترجمة المتعددة اللغات وإصلاحات التخطيط](#14-نظام-الترجمة-المتعددة-اللغات-وإصلاحات-التخطيط-مايو-2026---المرحلة-الرابعة-عشرة) | التعريب واللغة الإنجليزية RTL/LTR |
| **24** | [تنسيق الأرقام والعملات في المطبوعات](#15-تنسيق-الأرقام-في-المطبوعات-مايو-2026---المرحلة-الخامسة-عشرة) | تنسيق الفاصلة والكسور العشرية |
| **25** | [تحسينات التنقل وواجهة المستخدم في لوحة التحكم](#17-تحسينات-التنقل-وواجهة-المستخدم-في-لوحة-التحكم-يونيو-2026---المرحلة-السابعة-عشرة) | تجربة المستخدم وسلاسة التنقل |
| **26** | [نظام إدارة الهوالك والتوالف المخزنية](#18-نظام-إدارة-الهوالك-والتوالف-يونيو-2026---wastage-management) | إتلاف الأصناف والتسويات المخزنية |
| **27** | [نظام الجرد والهالك لتطبيق الموبايل والـ APIs](#19-نظام-الجرد-والهالك-لتطبيق-الموبايل-والـ-apis-fastapi--flutter---يونيو-2026) | الجرد عبر كاميرا الهاتف |
| **28** | [تحسينات وتعديلات نظام الجرد والهالك وإصلاحات الطباعة](#20-تحسينات-وتعديلات-نظام-الجرد-والهالك-وإصلاحات-الطباعة-يوليو-2026) | ضبط الفروقات وطباعة الجرد |
| **29** | [دمج الجرد والهلاك في حركة الصنف (Product Card)](#21-دمج-الجرد-والهلاك-في-حركة-الصنف-product-card-وتنسيق-الصفحة-والعملات-يوليو-2026) | سجل حركة الصنف التفصيلي |
| **30** | [ربط وتعميم المستودعات في الوردية وتطوير الطباعة](#22-ربط-وتعميم-المستودعات-في-الوردية-وتطوير-الطباعة-وواجهة-التقرير-اليومي-بالـ-flutter-يوليو-2026) | مستودع الوردية المعتمد |
| **31** | [تطوير نظام السداد في الوردية ونموذج الفاتورة المكتبي](#23-تطوير-نظام-السداد-في-الوردية-وبدء-المشتريات-وتفصيل-نموذج-الفاتورة-المكتبي-يوليو-2026) | طرق السداد والفاتورة التفصيلية A4 |
| **32** | [إضافة خيار تصميم الطباعة المخصص الجديد وأبعاد الفاتورة](#24-إضافة-خيار-تصميم-الطباعة-المخصص-الجديد-وتنسيق-أبعاد-الفاتورة-يوليو-2026) | محاذاة وتفقيط الطباعة المخصصة |
| **33** | [تعديل واجهة المورد والعميل ورقم الحساب المالي بالـ POS](#25-تعديل-واجهة-المورد-والعميل-ورقم-الحساب-المالي-بالـ-pos-يوليو-2026) | إبراز أرقام الحسابات المالية |
| **34** | [دمج عروض وسندات الشركاء بالواجهة الكلاسيكية](#26-دمج-عروض-وسندات-الشركاء-بالواجهة-الكلاسيكية-للشاشة-الرئيسية-يوليو-2026) | توحيد شاشة البداية |
| **35** | [إدارة المبيعات السريعة والمسجلة بنقاط البيع](#27-إدارة-المبيعات-السريعة-والمسجلة-بنقاط-البيع-يوليو-2026) | البيع النقدي المباشر |
| **36** | [تسريع أداء شاشات نقاط البيع وتخفيض استهلاك الموارد](#28-تسريع-أداء-شاشات-نقاط-البيع-وتخفيض-استهلاك-المعالج-والذاكرة-يوليو-2026) | تحسين الذاكرة والمعالج |
| **37** | [نقل واجهة إجمالي ودفع الفواتير إلى نافذة منبثقة أسفل الشاشة](#29-نقل-واجهة-إجمالي-ودفع-الفواتير-إلى-نافذة-منبثقة-أسفل-الشاشة-يوليو-2026) | Bottom Sheet للدفع السريع |
| **38** | [إضافة دعم أحجام الورق الحراري (58 ملم و 80 ملم)](#30-إضافة-دعم-أحجام-الورق-الحراري-58-ملم-و-80-ملم-لطباعة-الفواتير-يوليو-2026) | توافق كافة مقاسات الرول |
| **39** | [تنفيذ ميزة طلبات الزبائن المؤقتة والتوصيل بالـ POS](#31-تنفيذ-ميزة-طلبات-الزبائن-المؤقتة-والتوصيل-بنقاط-البيع-يوليو-2026) | إدارة التوصيل والدليفري |
| **40** | [تصميم الفاتورة الجديد وفصل التنسيق ودعم طباعة الشعار](#32-تصميم-الفاتورة-الجديد-وفصل-التنسيق-ودعم-طباعة-الشعار-يوليو-2026) | استقلالية مظهر الفاتورة |
| **41** | [استقرار بطاقات عروض الأسعار بالوضع الكلاسيكي](#33-إزالة-نمط-عروض-الشركاء-الجديد-والصفحات-التابعة-له-مع-الحفاظ-على-بطاقات-عروض-الأسعار-بالوضع-الكلاسيكي-يوليو-2026) | تبسيط تجربة الشركاء |
| **42** | [تخصيص معروضات الصفحة الرئيسية في شاشة الإعدادات العامة](#34-إضافة-قسم-لتخصيص-معروضات-الصفحة-الرئيسية-في-شاشة-الإعدادات-العامة-يوليو-2026) | إظهار وإخفاء بطاقات الواجهة |
| **43** | [إعادة طباعة تفاصيل الزبون المؤقت والشحن بالتقرير اليومي](#35-إعادة-طباعة-تفاصيل-الزبون-المؤقت-والشحن-في-تقرير-الفواتير-اليومية-يوليو-2026) | مراجعة بيانات التوصيل المطبوعة |
| **44** | [تعميم إدخال موعد وبيانات التوصيل وتكاملها مع عروض المبيعات](#36-تعميم-إدخال-موعد-وبيانات-التوصيل-لجميع-العملاء-وتكاملها-مع-عروض-مبيعات-الشركاء-يوليو-2026) | جدولة مواعيد الشحن |
| **45** | [إخفاء تفاصيل الزبون المؤقت للعملاء العاديين وتلقائية حفظ الاسم](#37-إخفاء-تفاصيل-الزبون-المؤقت-للعملاء-العاديين-وتلقائية-حفظ-الاسم-يوليو-2026) | مرونة بطاقة العميل المسجل |
| **46** | [إضافة شاشة الطلبات اليومية وجدولة التوصيل بالقائمة الجانبية](#38-إضافة-شاشة-الطلبات-اليومية-وجدولة-التوصيل-في-القائمة-الجانبية-والصلاحيات-يوليو-2026) | شاشة متابعة الشحنات |
| **47** | [تحسين الواجهات المتجاوبة للتطبيق على شاشات التابلت](#39-تحسين-الواجهات-المتجاوبة-للتطبيق-على-شاشات-التابلت-والأجهزة-اللوحية-يوليو-2026) | التكيف مع الشاشات اللوحية الكبيرة |
| **48** | [حل مشكلة ترحيل فواتير المبيعات وتصحيح حسابات الإيرادات](#40-حل-مشكلة-ترحيل-فواتير-المبيعات-بشجرة-الحسابات-وتصحيح-تهيئة-حسابات-الإيرادات-يوليو-2026) | ترحيل قيود الإيرادات 411 و 412 |
| **49** | [ميزة الفوكس والانتقال التلقائي للكمية بفواتير WPF](#41-ميزة-الفوكس-والانتقال-التلقائي-لخانة-الكمية-عند-اختيار-الصنف-بفاتورتي-المبيعات-والمشتريات-wpf-يوليو-2026) | Focus Management التلقائي |
| **50** | [حل تعارض التشغيل وتصحيح خطأ 10022 لخادم الـ API](#42-حل-تعارض-خيارات-التشغيل-وتصحيح-خطأ-10022-لخادم-الـ-api-على-نظام-windows-يوليو-2026) | استقرار خادم Uvicorn على Windows |
| **51** | [نظام الوصفات والتصنيع الشامل ومتعدد المستويات](#43-نظام-الوصفات-والتصنيع-الشامل-ومتعدد-المستويات-multi-level-recipe--manufacturing-system-يوليو-2026) | تصنيع الأصناف وحساب التكاليف |
| **52** | [التوثيق النهائي لتحسينات شاشة الوصفات وتصنيع المخزون](#44-التوثيق-النهائي-لتطوير-وتحسينات-شاشة-الوصفات-وتصنيع-المخزون-recipe--manufacturing-enhancements-يوليو-2026) | شاشات ومحركات ومستودعات الوصفات |
| **53** | [نظام الخصومات وحفظ الإجماليات وتطوير الطباعة الحرارية](#45-التوثيق-الشامل-لنظام-الخصومات-وحفظ-الإجماليات-وتطوير-الطباعة-الحرارية-للفواتير-أغسطس-2026) | صافي وإجمالي الخصومات |
| **54** | [تحديثات شاشة البحث عن الفاتورة ورأس بطاقة الدفع](#46-تحديثات-شاشة-البحث-عن-الفاتورة-وتخصيص-رأس-بطاقة-الدفع-وطباعة-الدليفري-أغسطس-2026) | استعلام وإعادة طباعة الدليفري |
| **55** | [تحديثات صفحة الورديات بتطبيق WPF وكروت التدفق النقدي](#47-تحديثات-صفحة-الورديات-بتطبيق-wpf-وكروت-التدفق-النقدي-وطرق-الدفع-الأخرى-أغسطس-2026) | ملخص الورديات المكتبي |
| **56** | [تخصيص أيقونة تطبيق الويندوز وبنائه بنجاح](#48-تخصيص-أيقونة-تطبيق-الويندوز-وبنائه-بنجاح-windows-app-icon--release-build-أغسطس-2026) | Windows Desktop Release Build |
| **57** | [تقييد صلاحيات الإعدادات والحفظ الذاتي بـ SharedPreferences](#49-تقييد-صلاحيات-الإعدادات-للآدمن-وتحليل-الحفظ-الذاتي-بـ-sharedpreferences-أغسطس-2026) | أمان إعدادات التطبيق |
| **58** | [التصحيح المالي وتخصيص مبيعات الكاش النقدية الفعلية](#50-التصحيح-المالي-وتخصيص-مبيعات-الكاش-النقدية-الفعلية-بملخص-الوردية-physical-cash-flow-optimization-أغسطس-2026) | ضبط رصيد الكاش بالدرج |
| **59** | [تحديث وتأمين نظام الورديات وتزامن الـ ShiftID الشامل](#51-تحديث-وتأمين-نظام-الورديات-وتزامن-الـ-shiftid-بين-الجوال-والـ-api-والـ-desktop-أغسطس-2026) | تزامن رقم الوردية مع الفواتير |
| **60** | [إضافة شاشة طباعة ملصقات الباركود للمنتجات والمحرك المزدوج](#52-إضافة-شاشة-طباعة-ملصقات-الباركود-للمنتجات-مع-تكامل-الإعدادات-العامة-والسايدبار-والمحرك-المزدوج-أغسطس-2026) | ملصقات الباركود الحرارية |
| **61** | [تطوير منظومة القيود المحاسبية اليدوية وتكامل MVVM](#53-تطوير-وتحديث-منظومة-القيود-المحاسبية-اليدوية-journal-entries-system-وتكامل-الطباعة-والتصدير-والـ-mvvm-أغسطس-2026) | قيود اليومية والطباعة والتصدير |
| **62** | [تحديثات وتوحيد جرد وتسوية الكاش وتثبيت حساب 1101](#54-تحديثات-وتوحيد-جرد-وتسوية-الكاش-لوردية-وتثبيت-حساب-الصندوق-على-1101-أغسطس-2026) | إغلاق الصندوق والتسوية |
| **63** | [سكربتات بناء جميع نسخ Flutter دفعة واحدة (APK + EXE)](#55-سكربتات-بناء-جميع-نسخ-flutter-دفعة-واحدة-android-apk--windows-desktop-build-scripts-أغسطس-2026) | أتمتة البناء والتجميع |
| **64** | [إعداد نظام Product Flavors لشركتي واشا والجوهرة](#56-إعداد-نظام-الـ-product-flavors-لشركتي-واشا-والجوهرة-washa--jawhara-app-variants-أغسطس-2026) | تعدد نكهات وتطبيقات الشركات |
| **65** | [ديناميكية عنوان السايدبار ورقم الوردية المفتوحة](#57-ديناميكية-عنوان-القائمة-الجانبية-اسم-الشركة--pos-وعرض-رقم-الوردية-المفتوحة-أغسطس-2026) | الهوية الحية بالقائمة الجانبية |
| **66** | [تفعيل وتخصيص تعديل الفواتير غير المرحلة (مبيعات ومشتريات)](#58-تفعيل-وتخصيص-تعديل-الفواتير-غير-المرحلة-sales--purchases-وإدارتها-في-التطبيق-أغسطس-2026) | تعديل المسودات قبل الترحيل |
| **67** | [منظومة التحديث التلقائي الشاملة وتشفير الاتصال بـ AES-256](#59-منظومة-التحديث-التلقائي-الشاملة-in-app-auto-update-وتشفير-بيانات-الاتصال-بـ-aes-256-أغسطس-2026) | أمان الاتصال والتحديث المباشر |
| **68** | [أداة تفاصيل سطور الأصناف الجديدة (InvoiceItemRowControl)](#60-أداة-تفاصيل-سطور-الأصناف-الجديدة-invoiceitemrowcontrol-وإحلالها-في-فواتير-المبيعات-أغسطس-2026) | إحلال DataGrid بـ WPF |
| **69** | [تعميم أدوات تفاصيل الأصناف على المشتريات وعروض الأسعار](#61-تعميم-أدوات-تفاصيل-الأصناف-المخصصة-على-فواتير-المشتريات-وعروض-الأسعار-أغسطس-2026) | توحيد أدوات السطور |
| **70** | [كارت البحث والتصفية المتحرك وإجراء القيود اليومية](#62-كارت-البحث-والتصفية-المتحرك-وتطوير-إجراء-القيود-اليومية-أغسطس-2026) | تصفية وبحث القيود اليومية |
| **71** | [شجرة الحسابات الهرمية التفاعلية وترقيم السندات بالصفحات](#63-شجرة-الحسابات-الهرمية-التفاعلية-وترقيم-السندات-بالصفحات-أغسطس-2026) | الدليل المحاسبي الشجري |
| **72** | [تطوير تقرير الأرباح والخسائر والتحليل المالي المقارن](#64-تطوير-تقرير-الأرباح-والخسائر-والمقارنة-الشهرية-الأفقية-والرسوم-البيانية-المتقدمة-أغسطس-2026) | القوائم المالية والرسوم المتجهة |
| **73** | [تطوير إدارة الوصفات وأداة السطور المخصصة والفلترة التفاعلية](#65-تطوير-صفحة-إدارة-الوصفات-ومكونات-المنتجات-وأداة-السطور-المخصصة-والفلترة-التفاعلية-أغسطس-2026) | سطور الوصفات والفلترة المنزلقة |
| **74** | [تطوير صفحة التوالف وأداة السطور والفلترة القابلة للطي](#66-تطوير-صفحة-إدارة-التوالف-والهوالك-وأداة-السطور-wastageitemrowcontrol-والفلترة-القابلة-للطي) | إدخال وتصفية الهوالك |
| **75** | [تطوير إدارة الجرد الآلي وترقيم صفحات سجل الجرد والتوالف](#67-تطوير-إدارة-الجرد-الآلي-وترقيم-صفحات-سجل-الجرد-وسجل-التوالف-10-سجلات--صفحة) | ترقيم صفحات الجرد والتوالف |
| **76** | [تطبيق ترقيم الصفحات (Pagination) في سجل الوصفات](#68-تطبيق-ترقيم-الصفحات-pagination-في-سجل-الوصفات-المسجلة-10-وصفات--صفحة) | ترقيم سجل الوصفات 10/صفحة |
| **77** | [منظومة الموارد البشرية وشؤون الموظفين والرواتب المتكاملة](#69-منظومة-الموارد-البشرية-وشؤون-الموظفين-والرواتب-المتكاملة-comprehensive-hr--payroll-system) | نظام HR & Payroll المتكامل بـ 7 شاشات |
| **78** | [تطوير شاشة العملاء والموردين ونظام البطاقات الشبكية](#70-تطوير-شاشة-العملاء-والموردين-ونظام-البطاقات-الشبكية-التفاعلية-partners-cards-grid-ecosystem) | بطاقات الشركاء وعروض الأسعار المصغرة |
| **79** | [تحسين الأداء وسرعة التنقل بلوحة المفاتيح وفحص المخزون Asynchronous](#71-تحسين-الأداء-وسرعة-التنقل-بلوحة-المفاتيح-في-الفواتير-وعروض-الأسعار-invoice--quote-item-row-performance) | تسريع Enter وفحص الرصيد بـ Task.Run |
| **80** | [تصحيح وتطوير تريجر تغيير حالة الوردية [trg_Shifts_StatusChange]](#72-تصحيح-وتطوير-تريجر-تغيير-حالة-الوردية-salestrg_shifts_statuschange-shift-status-change-trigger) | دقة الكاش وإلغاء قيود التسوية الوهمية |
| **81** | [مركز تنبيهات الوثائق وأداة DocumentAlertRowControl وإشعار WhatsApp](#73-مركز-تنبيهات-انتهاء-الوثائق-أداة-العرض-الجديدة-documentalertrowcontrol-ونظام-التنبيهات) | تنبيهات الوثائق وإشعارات واتساب التلقائية |
| **82** | [توحيد وترقية ترويسة طباعة مستندات ونماذج الموارد البشرية](#74-توحيد-وترقية-ترويسة-طباعة-مستندات-ونماذج-الموارد-البشرية-hrdocumentprinter) | طباعة الشعار والبيانات بنسبة وتناسب ديناميكياً |
| **83** | [نقل تحكم تفعيل نظام الموارد البشرية (EnableHR) لتطبيق الإدارة](#75-نقل-تحكم-تفعيل-نظام-الموارد-البشرية-enablehr-إلى-تطبيق-الإدارة-licensemanagerapp) | عزل تفعيل HR بتطبيق المشرف |
| **84** | [إدراج تطبيق إدارة التراخيص في منظومة التحديث التلقائي الشاملة](#76-إدراج-تطبيق-إدارة-التراخيص-licensemanagerapp-في-منظومة-التحديث-التلقائي-الشاملة-auto-update) | Auto-Update لتطبيق LicenseManager |
| **85** | [إطلاق تطبيق الويب والتقارير التنفيذية [VegtablityManagerApp]](#77-إطلاق-تطبيق-الويب-والتقارير-التنفيذية-vegtablitymanagerapp-وتوجيه-الروابط-المتعددة-multi-tenant-web-system) | لوحة PWA متعددة الشركات + Cloudflare |
| **86** | [تطوير الداشبورد التفاعلية Clickable واعتماد Pure Stored Procedures وحظر الكاش](#78-تطوير-الداشبورد-التفاعلية-clickable-deep-drill-down-والتوافق-الصارم-مع-الإجراءات-المخزنة-pure-stored-procedures-وحظر-الكاش) | بطاقات تفاعلية، Pure SPs، وحظر الكاش |
| **87** | [تحسين الطباعة في الوضع التلقائي وتقليص المسافة للورقة الثانية [InvoicePrinter]](#79-تحسين-الطباعة-في-الوضع-التلقائي-وتقليص-المسافة-للورقة-الثانية-مع-حماية-الورقة-الأولى-invoiceprinter) | تقليص مسافة الورقة الثانية دون المساس بالأولى |
| **88** | [أداة البحث السريع في أصناف عروض الأسعار للعملاء والموردين [QuotePage & PurchaseQuotePage]](#80-أداة-البحث-السريع-في-أصناف-عروض-الأسعار-للعملاء-والموردين-وتحديد-البند-للتعديل-الفوري-مع-حماية-الحفظ) | بحث فوري بأصناف العرض وتعديل السعر بأمان |
| **89** | [استبدال ComboBox بأداة SearchableDropdown في صفحة التقارير [ReportsPage]](#81-استبدال-combobox-بأداة-searchabledropdown-في-صفحة-التقارير-reportspage-بنفس-المنطق-دون-التأثير-على-أداء-التقرير) | بحث وتصفية فورية بالعملاء والأصناف والمستودعات |
| **90** | [التطوير الشامل لصفحة التقارير: تقرير مبيعات الفروع، شريط الإجماليات، وأداة ReportRowControl](#82-التطوير-الشامل-لصفحة-التقارير-تقرير-مبيعات-الفروع-والمخازن-شريط-الإجماليات-وأداة-reportrowcontrol-وطي-القائمة-الجانبية) | تقرير مبيعات الفروع + شريط الإجماليات + إحلال DataGrid |
| **91** | [عرض الأرقام في صفحة كشف الحساب بـ 3 أرقام عشرية بدون تقريب كما في قاعدة البيانات](#83-عرض-الأرقام-في-صفحة-كشف-الحساب-بـ-3-أرقام-عشرية-بدون-تقريب-كما-في-قاعدة-البيانات-accountstatementpage) | دقة 3 خانات عشرية بدون تقريب في الشاشة و PDF و CSV و SQL |
| **92** | [العزل المعماري لبوابة MyFatoorah، شجرة حسابات البوابات (11/65)، وإصدار الروابط المجمعة من سند القبض ومنع تكرار قيد الوردية](#92-العزل-المعماري-لبوابة-myfatoorah-api-v2-شجرة-حسابات-البوابات-1165-وإصدار-الروابط-المجمعة-من-سند-القبض) | عزل MyFatoorah (WPF/FastAPI/Flutter) + `sp_GetPaymentAccounts` + `payment_link_issue_dialog` + `sp_Shift_Close` |
| **93** | [توثيق القواعد الهندسية المعمارية (`Plans/rolles.md`) وترقية واجهات `Vegtablity_App` وطباعة السندات](#93-توثيق-القواعد-الهندسية-المعمارية-plansrollesmd-وترقية-واجهات-vegtablity_app-وطباعة-السندات) | توثيق MVVM/SQL Rules + Modern Light UI + طباعة جدول الفواتير بالسندات |
| **94** | [الربط الذري لتوصيل الفواتير (`temp_order`) في WPF، تنظيف بيانات العميل بـ Flutter، إظهار الوردية واسم الجهاز، تأمين منع التكرار، وطباعة تقرير الطلبات اليومية](#94-الربط-الذري-لتوصيل-الفواتير-temp_order-في-wpf-تنظيف-بيانات-العميل-بـ-flutter-إظهار-الوردية-واسم-الجهاز-تأمين-منع-التكرار-وطباعة-تقرير-الطلبات-اليومية) | كارت توصيل WPF + `_clearDeliveryInfo` + `ShiftID` & `DeviceName` + `ClientRequestId` + طباعة تقرير الطلبات اليومية (A4 و 80/58mm MVVM) |
| **95** | [إضافة مورد سريع (`+`) في Flutter، حل ثقل البحث في الفواتير وعروض الأسعار، تحويل المستلم بالسندات لـ `SearchableDropdown`، وتحديث `rolles.md` وخطة التحويلات المخزنية](#95-إضافة-مورد-سريع--في-flutter-حل-ثقل-البحث-في-الفواتير-وعروض-الأسعار-تحويل-المستلم-بالسندات-لـ-searchabledropdown-وتحديث-rollesmd-وخطة-التحويلات-المخزنية) | `QuickAddPartnerDialog` + `POST /partners/` + `PartnerService.FilterPartners` + سندات `SearchableDropdown` + `Plans/warehouse_transfers_plan.md` |
| **96** | [التسعير المزدوج (`LastPurchasePrice` + `AvgCostPrice`)، حماية تريجر المشتريات المرتبطة بـ `@errors`، وصفحة إعدادات تكلفة المخزون ونظام الجاهزية](#96-التسعير-المزدوج-lastpurchaseprice--avgcostprice-حماية-تريجر-المشتريات-المرتبطة-بـ-errors-وصفحة-إعدادات-تكلفة-المخزون-ونظام-الجاهزية) | `LastPurchasePrice` + `sp_ProductStock_UpdateLastPurchasePrice` + `InventoryCostingSettingsPage` + `SetupReadiness` + أولوية التسعير |

---

## 1. الهيكل المعماري (System Architecture)
يتم الربط بين تطبيق Flutter وقاعدة البيانات الحالية من خلال API موحد مبني بـ FastAPI، مما يضمن أمان البيانات وتوحيد العمليات الحسابية مع نظام الـ Desktop الحالي.

---

## 2. المسارات التدفقية (Application Flows)

### أ- تسجيل دخول المستخدم (User Login)
1.  شاشة تسجيل دخول تطلب (اسم المستخدم، كلمة المرور).
2.  يتم التحقق عبر `FastAPI` من جدول `Users` في `VegtablityDB`.
3.  يتم تخزين `JWT Token` في التطبيق للجلسة الحالية.

### ب- نظام المشتريات (Purchases Flow)
1.  **القائمة الرئيسية:** اختيار "مشتريات".
2.  **صفحة الموردين:** عرض قائمة الموردين (Searchable List) المعتمدة في السيستم.
3.  **صفحة الأصناف:** 
    *   البحث عن الأصناف بالاسم أو الباركود.
    *   إدخال الكمية وسعر الشراء.
4.  **المراجعة والحفظ:** إرسال البيانات للـ API ليقوم باستدعاء `sp_Invoice_Save` بنوع `Purchase`.

### ج- نظام المبيعات (Sales Flow)
1.  **القائمة الرئيسية:** اختيار "مبيعات".
2.  **صفحة العملاء:** عرض قائمة العملاء مع إمكانية البحث السريع.
3.  **صفحة الأصناف:**
    *   واجهة سريعة لإضافة الأصناف (Grid or List).
    *   جلب سعر البيع الافتراضي أو السعر من آخر عرض سعر (Quote) نشط لهذا العميل.
    *   **ملاحظة:** يجب أن يدعم التطبيق إمكانية تعديل سعر البيع لكل صنف في الفاتورة مع تسجيل ذلك في جدول `Invoice_Details`.
    *   **ملاحظة:** فاتوره البيع يجب أن يدعم التطبيق إمكانية تعديل الكميات و حزف الاصناف من الفاتوره
    * امكانيه البحث باستخدام barcode و اسم الصنف باستخدام كاميرا الموبايل

4.  **المراجعة والتحصيل:** اختيار طريقة الدفع (كاش / آجل) والحفظ عبر `sp_Invoice_Save`.

---

## 3. خطة التنفيذ التقنية (Implementation Roadmap)

### المرحلة الأولى: Backend (FastAPI)
*   إعداد بيئة Python وربطها بـ SQL Server باستخدام `pyodbc`.
*   بناء Endpoints لـ:
    *   `POST /auth/login`: التحقق من الهوية.
    *   `GET /partners`: جلب العملاء والموردين.
    *   `GET /products`: جلب الأصناف والأسعار والمخزون.
    *   `POST /invoices`: حفظ الفواتير (نفس الـ Logic المستخدم في VB.NET).

### المرحلة الثانية: Frontend (Flutter)
*   تصميم واجهة مستخدم (UI) احترافية تدعم اللمس (Touch-friendly).
*   إعداد إدارة الحالة (State Management) باستخدام `Provider`  
*   برمجة خدمات الاتصال بالـ API باستخدام مكتبة `dio`.

### المرحلة الثالثة: التكامل والاختبار
*   اختبار مزامنة البيانات بين تطبيق الـ POS ونظام الـ Desktop.
*   تطبيق الطباعة الحرارية (Thermal Printing) للفواتير من خلال التطبيق.

---

## 4. المزايا التنافسية
*   **Offline Mode:** إمكانية العمل المؤقت عند انقطاع الإنترنت (اختياري لاحقاً).

*   **Cross-platform & Responsive UI:** العمل على أجهزة التابلت والموبايل مع تصميم "متجاوب" (Responsive) يتكيف تلقائياً مع أي حجم شاشة لضمان أفضل تجربة مستخدم (UX).

---

## 5. ما تم إنجازه في الـ API (VegtablityApi)

تم بناء هيكل الـ Backend بالكامل باستخدام **FastAPI** ليكون جاهزاً للربط مع تطبيق Flutter. أهم النقاط التقنية:

### أ- المعمارية البرمجية (Layered Architecture):
*   **Schemas:** تعريف البيانات في `app/schemas` لضمان صحة المدخلات من تطبيق الموبايل.
*   **Services:** فصل منطق العمل في `app/services` لاستدعاء الإجراءات المخزنة مباشرة.
*   **Routes:** توزيع المسارات في `app/routes` (Auth, Partners, Products, Invoices).

### ب- المسارات الجاهزة للربط (Endpoints):
*   `POST /auth/login`: للتحقق من هوية المستخدم وإصدار Token.
*   `GET /partners?type=Customer`: جلب قائمة العملاء أو الموردين.
*   `GET /products?search=...`: البحث عن الأصناف بالاسم أو الباركود.
*   `POST /invoices`: حفظ فاتورة كاملة (رأس وتفاصيل) في عملية واحدة مؤمنة.

### ج- نقاط هامة للصيانة المستقبلية:
*   **الربط بقاعدة البيانات:** يتم عبر ملف `app/core/database.py`. يعتمد حالياً على `Trusted_Connection=yes`.
*   **التشفير:** يتم استخدام **JWT** لتأمين الجلسات، والمفتاح السري موجود في ملف `.env`.
*   **توافق كلمات المرور:** يتم تشفير كلمات المرور بأسلوب SHA256 (Upper Case) ليتطابق مع نسخة الـ Desktop الحالية.
*   **سلامة البيانات:** يتم استخدام `Transaction` (Rollback) في خدمة الفواتير لضمان عدم حفظ رأس الفاتورة دون تفاصيلها في حال حدوث خطأ.
*   **الإعدادات:** يتم التحكم في السيرفر وقاعدة البيانات عبر ملف `.env` الخارجي دون الحاجة لتعديل الكود.

---

## 6. قسم عروض المشتريات (Purchase Quotations)

سيتم إضافة نظام لإدارة عروض الأسعار المقدمة من الموردين، لمحاكاة دورة المشتريات بشكل احترافي، مع اتباع نفس نمط الـ MVVM المستخدم في عروض المبيعات.

### أ- هيكل البيانات (Models):
*   **PurchaseQuoteHeader:** يحتوي على (ID العرض، ID المورد، تاريخ العرض، تاريخ الانتهاء، ملاحظات).
*   **PurchaseQuoteDetail:** يحتوي على (ID الصنف، الكمية المطلوبة، السعر المعروض من المورد).

### ب- الإجراءات المخزنة المطلوبة (Stored Procedures):
*   `[Purchases].[sp_PurchaseQuote_Save]`: لحفظ رأس وتفاصيل عرض المشتريات.
*   `[Purchases].[sp_PurchaseQuote_GetAll]`: لجلب تاريخ عروض المشتريات مع البحث.
*   `[Purchases].[sp_PurchaseQuote_GetDetails]`: لجلب تفاصيل عرض معين عند التعديل أو التحويل لفاتورة شراء.

### ج- منطق العمل (ViewModel Logic):
*   **مزامنة التواريخ:** استخدام نفس منطق `SyncDateText` و `LostFocus` لضمان مرونة إدخال التواريخ (مثل 11052026).
*   **البحث عن الموردين:** تصفية تلقائية للموردين فقط (PartnerType = 'Supplier').
*   **التحويل لمشتريات:** ميزة مستقبلية لتحويل عرض سعر المورد المقبول إلى "فاتورة مشتريات" بضغطة زر واحدة لتوفير الوقت.

### د- الإضافات المطلوبة في الـ API:
*   `GET /purchase-quotes`: لجلب قائمة عروض المشتريات للموبايل.
*   `POST /purchase-quotes`: لإرسال عرض مشتريات جديد تم تصويره أو إدخاله يدوياً من مندوب المشتريات عبر تطبيق الـ POS.

### هـ- واجهة المستخدم (UI):
*   تصميم مشابه لـ `QuotePage.xaml` ولكن بألوان تميز قسم المشتريات (مثلاً اللون البرتقالي أو الأزرق الداكن).
*   إدراج حقل "سعر الشراء الأخير" بجانب كل صنف للمقارنة مع السعر الجديد المعروض.---

## 7. التحديثات والتحسينات المنجزة (مايو 2026)

تم تنفيذ مجموعة من التحديثات الجوهرية لضمان استقرار النظام وتحسين تجربة المستخدم:

### أ- تحديثات قاعدة البيانات (Database):
*   **تغيير الاسم:** تم توحيد اسم قاعدة البيانات لتصبح `zatterDB` في كافة إعدادات النظام (Desktop + API).
*   **عروض المشتريات:** تم بناء الجداول والإجراءات المخزنة لقسم عروض المشتريات، مع اعتماد تقنية **XML** بدلاً من JSON لضمان التوافق التام مع إصدارات SQL Server القديمة (2014 وما قبلها).

### ب- تطوير واجهة المستخدم (UI/UX):
*   **السايد بار التفاعلي (Collapsible Sidebar):** 
    *   إضافة خاصية التصغير والتكبير للقائمة الجانبية لتوفير مساحة عمل أكبر.
    *   تطبيق **Animations** سلسة باستخدام Storyboards للتحكم في العرض (من 260 إلى 75).
    *   إخفاء النصوص والبيانات التعريفية تلقائياً عند التصغير والاكتفاء بالأيقونات.
*   **هيكلة المشتريات:** إعادة تنظيم قائمة المشتريات لتصبح قائمة منسدلة تحتوي على (فاتورة مشتريات، عروض المشتريات).

### ج- التوافق التقني (Compatibility):
*   تعديل منطق حفظ الفواتير في الـ SPs ليعمل بنظام استخراج البيانات من الـ XML باستخدام `.nodes()` و `.value()`، مما يحل مشكلة عدم التعرف على دالة `JSON_VALUE` في السيرفرات القديمة.

---

## 8. تحسينات لوحة المفاتيح والتنقل (Keyboard & Navigation)

لضمان سرعة فائقة في إدخال البيانات (Data Entry)، تم اعتماد نمط تنقل متقدم يعتمد كلياً على مفتاح **Enter** في جميع جداول الأصناف (DataGrids).

### أ- دورة حياة مفتاح Enter (Enter Key Cycle):
عند ضغط المفتاح في أي خلية، يتم الانتقال آلياً للخلية التالية حسب الترتيب المنطقي:
1.  **كود الصنف:** يقوم بالبحث عن الصنف وتعبئة بياناته ثم ينتقل لـ **الكمية**.
2.  **الكمية:** يثبت القيمة وينتقل لـ **السعر**.
3.  **السعر:** يثبت القيمة وينتقل لـ **الإجمالي**.
4.  **الإجمالي:** يقوم بإضافة **سطر جديد** فارغ وينقل التركيز لـ **كود الصنف** في السطر الجديد.

### ب- التقنيات المستخدمة:
*   **Template Columns:** استخدام `DataGridTemplateColumn` للتحكم الكامل في أحداث `PreviewKeyDown`.
*   **Visual Tree Navigation:** استخدام دوال برمجية للبحث في شجرة العناصر المرئية للوصول للـ `TextBox` المطلوب داخل خلايا الجدول.
*   **Product Pre-loading:** تحميل كافة الأصناف في الـ ViewModel عند فتح الصفحة لضمان استجابة لحظية للبحث بالكود.

### ج- التنقل بالأسهم (Excel-style Navigation):
تم تفعيل التنقل بمفاتيح الأسهم (↑ ↓ ← →) داخل الجدول حتى أثناء وضع التعديل، مع مراعاة اتجاه الكتابة العربي (RTL)، مما يسهل مراجعة وتعديل البيانات المدخلة بسرعة.

---

## 9. تحديثات نظام عروض المشتريات (مايو 2026 - المرحلة الثانية)

تم الانتهاء من تطوير وحدة "عروض المشتريات" لتصبح أداة احترافية لإدارة قوائم الأسعار، مع التركيز على الأداء العالي وتجربة المستخدم.

### أ- تبسيط البيانات (Data Simplification):
*   **إزالة الكمية والإجمالي:** تم تعديل فلسفة الوحدة لتصبح "قوائم أسعار" (Price Lists) فقط، حيث تم حذف أعمدة الكمية والعمليات الحسابية من الواجهة وقاعدة البيانات لتبسيط عملية مقارنة الأسعار.
*   **التركيز على السعر:** أصبح تدفق البيانات يركز على (الباركود -> اسم الصنف -> الوحدة -> السعر) فقط.

### ب- محرك التصدير والاستيراد (Export/Import Engine):
*   **تصدير PDF:** تصميم جدول ديناميكي بـ 5 أعمدة مع توزيع مساحات ذكي وتنسيق احترافي.
*   **تصدير CSV:** توفير ميزة استخراج البيانات بصيغة نصية خفيفة.
*   **قالب Excel:** إنشاء قالب موحد (Template) يحتوي على الأصناف المطلوبة لإرسالها للموردين.
*   **الاستيراد الذكي:** تطوير محرك استيراد من ملفات Excel يقوم بربط الأصناف آلياً عبر الباركود مع معالجة الأصناف غير الموجودة (Unmatched Items).

### ج- الأداء العالي والـ Pagination:
*   **تقسيم الصفحات (History Pagination):** تطبيق نظام تقسيم الصفحات في سجل العروض التاريخية باستخدام `sp_PurchaseQuote_GetPaged` لضمان سرعة التحميل حتى مع وجود آلاف السجلات.
*   **البحث اللحظي (Real-time Search):** إضافة مربع بحث في سجل العروض يدعم البحث باسم المورد أو رقم العرض مع تحديث النتائج فور الكتابة.
*   **تحميل التفاصيل الذكي:** استخدام `sp_PurchaseQuote_GetDetails` لجلب تفاصيل العرض عند الاختيار من السجل بشكل منفصل لتقليل استهلاك موارد السيرفر.

### د- تحسينات واجهة المستخدم (UI/UX):
*   **دورة الـ Enter المختصرة:** تعديل التنقل ليصبح (اسم الصنف -> سعر الشراء -> سطر جديد) لتسريع عملية إدخال قوائم الأسعار الطويلة.
*   **التحقق من الصلاحيات:** ربط أزرار التحكم (حفظ، تصدير، استيراد) بنظام الصلاحيات (Role-Based Access) لضمان أمن البيانات.

---

## 10. تحديثات وهيكلة تطبيق الموبايل والربط بـ APIs (مايو 2026)

تمت إعادة هيكلة وتطوير تطبيق الموبايل (`Vegtablity_App`) بنجاح بالاعتماد على أفضل الممارسات في مشاريع Flutter لضمان الفصل التام بين منطق العمل (Business Logic) وواجهات العرض (UI).

### أ- عزل وهيكلة طبقة الـ APIs (خادم الاتصال):
*   **مركزية الاتصالات (`ApiService`):** تجميع كافة استدعاءات الخادم في فئة منفصلة ومعزولة كلياً باستخدام عميل HTTP القوي `Dio` مع إعداد المهلات الزمنية للتأمين.
*   **حقن ترويسات الأمان تلقائياً:** إضافة آلية تحديث وحقن رمز التحقق (`updateToken`) تلقائياً في الترويسات (Headers) بعد تسجيل الدخول الناجح أو إعادة تشغيل التطبيق، مما يلغي تماماً التكرار اليدوي لتمرير الـ Token في دوال التطبيق المختلفة.
*   **دعم عمليات الفواتير والباركود:** تضمين مسارات ديناميكية لقراءة الأصناف بواسطة الباركود ومسار حفظ الفاتورة النهائية بالخادم الخلفي.

### ب- استخدام نمط المتحكمات (Controllers) عبر حزمة `Provider`:
تم عزل منطق تشغيل الشاشات في فئات تحكم (Providers) منفصلة لضمان الكفاءة البرمجية وقابلية التوسع:
*   **`AuthProvider` (متحكم الهوية والجلسات):** يتولى معالجة طلب الدخول، التفاعل التلقائي مع الذاكرة المحلية (`SharedPreferences`) لتمكين الدخول التلقائي، وتأمين عمليات تسجيل الخروج ومسح بيانات الجلسة.
*   **`ShiftProvider` (متحكم الوردية المالية):** يدير حالة فتح الوردية وإقرار مبلغ العهدة الافتتاحية للكاشير.
*   **`PosProvider` (متحكم سلة المبيعات والعمليات):** 
    *   يدير محتويات سلة الفاتورة بدقة (إضافة، زيادة كمية، وتصفير).
    *   يرتبط بنظام فحص الباركود بالـ API لجلب الصنف وتحديث السلة لحظياً.
    *   **وضع التلاشي والتحول الآمن (Fallback/Mock mode):** تمت إضافة آلية ذكية تقوم بإدراج صنف تجريبي تلقائياً في حال فقدان الاتصال بالشبكة لضمان بقاء التطبيق حياً وقابلاً للاختبار الكامل من قبل المطور والمستخدم في بيئة التطوير.
    *   حفظ الفواتير محلياً أو إرسالها للخادم بالكامل.

### ج- تفعيل وتحديث واجهات المستخدم (UI/UX Integration):
*   **شاشة تسجيل الدخول (`LoginScreen`):** ربط الحقول وعملية التأكيد بـ `AuthProvider` مع إبراز مؤشرات التحميل والتحقق من صحة المدخلات.
*   **شاشة الوردية (`ShiftScreen`):** ربط إقرار العهدة الافتتاحية بـ `ShiftProvider` وتفعيل الحماية من النقر المزدوج أثناء التحميل.
*   **شاشة نقطة البيع (`PosScreen`):** ربط السلة ومتحكم الباركود بـ `PosProvider` لتحديث الإجمالي لحظياً، وعرض تفاصيل السلة، وتفعيل زر الدفع والطباعة مع التنبيهات اللازمة باللغة العربية.
*   **الواجهة الرئيسية (`HomeScreen`):** تعديل قائمة الخيارات الجانبية لتستمع لعملية تسجيل الخروج من `AuthProvider` وإعادة توجيه الكاشير لصفحة الدخول الآمن.

---

## 11. الميزات البرمجية المتقدمة في تطبيق الموبايل (مايو 2026 - المرحلة الثالثة)

تم بنجاح كامل تطبيق ميزات تشغيلية متقدمة لضمان أداء تجاري مستقر تحت كافة ظروف الشبكة:

### أ- نظام الدخول التلقائي الذكي (Auto-Login System):
*   **بوابة التوجيه الافتتاحية (`AuthWrapper`):** تم تطوير ويدجت مستقل يتحقق عند تشغيل التطبيق من صلاحية رمز التحقق (Token) والبيانات المحفوظة في الذاكرة الدائمة (`SharedPreferences`).
*   **التوجيه الفوري:** في حال وجود جلسة صالحة ومفتوحة، يتم توجيه الكاشير صامتاً ومباشرة إلى صفحة الوردية (`ShiftScreen`) دون الحاجة لإعادة كتابة اسم المستخدم وكلمة المرور، مما يوفر وقتاً تشغيلياً مهماً.

### ب- نظام العمل بدون اتصال بالشبكة (Offline Engine & Local Sync):
*   **التخزين والبيانات المحلية:** في حال انقطاع الشبكة أو تعثر خادم الـ API، يقوم `PosProvider` بتخزين الفاتورة كـ JSON محلياً في الذاكرة الدائمة لملفات الهاتف، وتصفير السلة فوراً للسماح للكاشير بمتابعة عمليات البيع.
*   **مؤشر المزامنة المعلقة:** تصميم شريط تنبيه برتقالي في الشاشة الرئيسية يظهر آلياً في حال وجود فواتير محلية غير متزامنة، مع تزويده زر "مزامنة الآن" لإعادة إرسالها دفعة واحدة للخادم الخلفي فور استقرار جودة الشبكة.
*   **مؤشر جودة الاتصال:** إدراج شارة مرئية دائرية في شريط التطبيق العلوي توضح حالة اتصال السيرفر وجودة المزامنة باللونين الأخضر والبرتقالي.

### ج- تكامل ومحرك الطباعة الحرارية للفواتير (Thermal POS Printing Service):
*   **إدارة وتنسيق الإيصالات (`PrinterService`):** صياغة وتنسيق الأوامر الحرارية القياسية لإخراج إيصال البيع بشكل احترافي ومنسق (Store Info, Date, Items table, Total amount, VAT, footer).
*   **واجهة إعدادات الطابعة (`PrinterSettingsScreen`):** واجهة مخصصة تتيح للكاشير أو المشرف التحكم في خيارات اتصال طابعة الفواتير وحفظ إعداداتها محلياً:
    *   **اتصال شبكي (Network IP Printer):** كتابة الـ IP والمنفذ المخصص (Port 9100).
    *   **اتصال بلوتوث (Bluetooth Printer):** كتابة اسم الطابعة أو عنوان الـ MAC الخاص بها.
    *   **اختبار الطابعة:** زر مخصص لطباعة إيصال تجريبي (Test Receipt) للتأكد من نجاح الاتصال.
*   **الطباعة التلقائية:** تم ربط زر "دفع وطباعة (F12)" باستدعاء محرك الطباعة الحرارية فور نجاح الحفظ الفعلي (الشبكي أو المحلي الأوفلاين) لضمان خروج الفاتورة فورياً للكاشير.

---

## 12. نظام ترخيص الأجهزة ومسبق التشغيل (مايو 2026 - المرحلة الرابعة)

تم دمج نظام ترخيص مسبق ومستقل كأول شاشة تنطلق في تطبيق الموبايل لتعطيل استخدام التطبيق على الأجهزة غير المصرح بها:

### أ- تحديد هوية الجهاز الفريدة (`MachineHWID`):
*   **البصمة الفريدة المستقرة:** يتم توليد بصمة عشوائية ومستقرة ممثلة برمز هيكساديسيمال فريد بطول 16 حرفاً (مثال: `F888D91A03E6D92F`) وحفظه محلياً في الذاكرة الدائمة (`SharedPreferences`) لتمثيل هوية العميل البرمجية للجهاز.

### ب- التحقق والربط بالخادم الخلفي:
*   **مسار استعلام الترخيص:** استدعاء API مخصص `/security/check-license` لتشغيل الإجراء المخزن `sp_License_Check` في قاعدة البيانات.
*   **التحكم والتوجيه التلقائي:**
    *   **في حال الترخيص النشط:** ينتقل التطبيق تلقائياً وبشكل سلس لبوابة تسجيل الدخول الذاتية `AuthWrapper`.
    *   **في حال عدم الترخيص/انتهائه:** يتم تحويل المستخدم فوراً لشاشة الأمان المانعة.

### ج- شاشة منع الأجهزة غير المرخصة (`LicenseCheckScreen`):
*   **الواجهة الرسومية:** تصميم فاخر باللونين الأحمر والرمادي الداكن ليعلن حجب الجهاز بوضوح.
*   **تسهيل الترخيص والتواصل:**
    *   **بصمة الجهاز القابلة للنسخ:** عرض بصمة الجهاز الـ `HWID` بوضوح مع توفير زر لنسخ البصمة بلمسة واحدة للحافظة.
    *   **بيانات التواصل والمبرمج:** عرض رقم هاتف التواصل مع المبرمج لطلب تفعيل الترخيص: **55381505**.
    *   **إرسال البصمة الفوري (WhatsApp Integration):** زر أخضر تفاعلي يقوم بفتح تطبيق WhatsApp تلقائياً وإنشاء رسالة مهيأة مسبقاً تحتوي على رقم البصمة الفريد لإرساله للدعم الفني بضغطة زر واحدة.
    *   **زر إعادة التحقق:** يتيح للكاشير إعادة اختبار حالة ترخيص الجهاز فوراً بعد قيام المشرف بتفعيله بسجل قاعدة البيانات دون إعادة تشغيل التطبيق.

---

## 13. تكامل وتحديثات خادم الـ APIs الخلفي المنجزة (FastAPI Backend - مايو 2026)

تم بنجاح كامل بناء وتكامل وتفعيل كافة الـ APIs المكملة والضرورية لدورة تشغيل نقطة البيع المحمولة والربط المستقر مع قاعدة البيانات `VegtablityDB`:

### أ- نظام فحص أمان وترخيص الأجهزة (`POST /security/check-license`):
*   **النموذج البرمجي (Schema):** إنشاء نموذج التحقق `LicenseCheckRequest` في [security.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/security.py) لاستلام المعرف الفريد للجهاز `MachineHWID`.
*   **الخدمة البرمجية (Service):** بناء الخدمة `SecurityService` في [security_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/security_service.py) والتي تنفذ بدقة الإجراء المخزن:
    ```sql
    EXEC [Security].[sp_License_Check] @MachineHWID = ?
    ```
*   **المسار (Route):** تشييد المسار `POST /security/check-license` في [security.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/security.py) لإجراء عملية الفحص وإرجاع نتيجة موحدة ومطابقة للهاتف بالصيغة: `{"IsLicensed": true/false}`.
*   **التسجيل المركزي:** تسجيل موجه التراخيص الجديد في ملف التشغيل الرئيسي [main.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/main.py).

### ب- البحث والاستعلام الفوري عن الأصناف بالباركود (`GET /products/barcode/{barcode}`):
*   **الخدمة البرمجية (Service):** إضافة تابع مخصص `get_product_by_barcode` داخل [product_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/product_service.py) يستدعي الإجراء المخزن الجاهز بالسيستم:
    ```sql
    EXEC [Inventory].[sp_Product_GetByBarcode] @Barcode = ?
    ```
    مع تحويل وتنسيق أسعار الشراء والبيع بشكل معنوي دقيق لـ `float` لتفادي أخطاء التحقق.
*   **المسار (Route):** إدراج المسار المخصص `GET /products/barcode/{barcode}` داخل [products.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/products.py) لتلبية الطلبات اللحظية لقارئ الباركود بالتطبيق وإرجاع بيانات الصنف بالكامل أو خطأ 404 في حال عدم توفره.

### ج- التوجيه التوافقي لحفظ الفواتير (Sales Invoice Compatibility Mapping):
*   **الملف المعدل:** [main.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/main.py)
*   **التفاصيل الفنية:** لضمان التشغيل المتوافق والكامل لتطبيق الموبايل، تم إدراج موجه توافقي بديل (Alias Router) تحت بادئة `/sales` يربط تلقائياً طلبات الهاتف الموجهة لـ `POST /sales/invoice` بدالة الحفظ المركزية للفواتير بالخلفية (`create_invoice`). يضمن هذا التوافق المطلق وتخطي أخطاء الـ HTTP 404 دون إدخال تعديلات إضافية على تطبيق الموبايل.

---

## 14. نظام الترويسة الديناميكية للفواتير وإصلاحات الطباعة (مايو 2026 - المرحلة الخامسة)

تم بنجاح ربط ترويسة الفاتورة المطبوعة بقاعدة البيانات وتعميمها على جميع منافذ الطباعة لتسهيل التخصيص وإصلاح التحذيرات البرمجية:

### أ- السيرفر الخلفي (FastAPI Backend):
*   **إضافة مسار إعدادات الشركة (`GET /settings/company`):**
    *   إنشاء مسار مخصص في [settings.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/settings.py) وجدولته تحت البادئة `/settings` في ملف التشغيل الرئيسي [main.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/main.py).
    *   بناء خدمة `SettingsService` في [settings_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/settings_service.py) لتنفيذ الإجراء المخزن:
        ```sql
        EXEC [Settings].[sp_CompanySettings_Get]
        ```
    *   **التحويل التلقائي للبيانات الثنائية (Logo binary decoding):** إضافة منطق ذكي يقوم باكتشاف البيانات الثنائية (مثل لوجو الشركة) وتحويلها ديناميكياً لـ Base64 لضمان توافق الـ JSON وتفادي توقف الاتصال بالـ API.

### ب- تطبيق الهاتف (Flutter App):
*   **عنونة الطباعة الديناميكية:**
    *   إضافة دالة `getCompanySettings()` في [api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart) لاستجلاب البيانات من السيرفر.
    *   تعديل [printer_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart) لاستقبال `ApiService` وحفظ حالة ترويسة الفاتورة محلياً (`_companySettings`) عند بدء تشغيل التطبيق.
    *   تطبيق الترويسة المحدثة (اسم الشركة، العنوان، ورقم الهاتف) بشكل متناسق وممركز في كافة أنماط الطباعة:
        *   **محاكي الكونسول (Console Simulator):** يطبع الترويسة الجديدة بدلاً من الاسم الثابت.
        *   **طابعة Sunmi الحرارية:** طباعة اسم الشركة ووسم العنوان والهاتف في المنتصف (`SunmiPrintAlign.CENTER`).
        *   **طابعات الشبكة (Network IP Printers):** إرسال أوامر المحاذاة للمنتصف عبر منفذ الـ Socket وكتابة ترويسة الشركة الجديدة.
    *   **آلية التراجع الآمنة (Fallback Mechanism):** إعداد قيم افتراضية متطابقة مع تفاصيل الشركة الحالية لتعمل كتراجع آمن وفوري في حال عدم توفر اتصال بالشبكة أو تعطل السيرفر.

### ج- تحسينات الجودة البرمجية وإصلاح الـ Lint:
*   إصلاح تحذير تحليل الكود الخاص بـ `unnecessary_string_interpolations` في ملف الطباعة عن طريق استبدال `buffer.writeln('$name')` بـ `buffer.writeln(name)` لتتوافق بنسبة 100% مع قواعد التحليل الساكن لـ Flutter.

### د- تحسينات الطباعة العامة والتشغيل (POS Printing Improvements):
*   **اختصار الدفع والطباعة السريع (F12):**
    *   تزويد شاشة البيع `PosScreen` بمستمع لوحة المفاتيح `KeyboardListener` لربط المفتاح الفيزيائي `F12` مباشرة بعملية الدفع والطباعة، مما يتيح للكاشير إتمام عملية البيع فوراً دون الحاجة للمس الشاشة أو الماوس.
*   **المزامنة وحماية عمليات البيع أوفلاين:**
    *   تحسين آلية `saveInvoice` في `PosProvider` لحفظ الفاتورة محلياً في الذاكرة الدائمة عند تعثر خادم الـ API، مع إرجاع استجابة إيجابية تتيح طباعة الفاتورة للعميل فوراً دون تعطيل العمل التجاري.
*   **توحيد رسائل الإعلام والتنبيه:**
    *   تبسيط نص تنبيه نجاح الطباعة في شريط التنبيهات السفلي للتطبيق ليظهر بعبارة مخصصة وواضحة: **`"تم الطباعة"`** لمطابقة طلب المستخدم وتحسين مظهر واجهة نقطة البيع.
*   **شاشة الإعدادات والطباعة التجريبية (Test Print):**
    *   إعادة برمجة زر **"طباعة تجريبية"** ليقوم بإرسال أمر طباعة حقيقي للرأس الفيزيائي للطابعة النشطة بدلاً من المحاكاة فقط.
    *   إدراج إشعارات ذكية ملونة تبين نجاح الاتصال الفعلي بالطابعة (أخضر)، أو محاكاة الكونسول لعدم تحديد طابعة (رمادي)، أو التنبيه بفشل الاتصال لإعادة التحقق من الكابلات أو البلوتوث (أحمر).

---

## 15. المكتبات والحزم المستخدمة في تطبيق الهاتف (App Dependencies & Packages)

لضمان كفاءة تشغيل عالية وأمان تام، تم اختيار مجموعة من أفضل الحزم البرمجية والمكتبات مفتوحة المصدر وتكاملها في تطبيق الموبايل (`Vegtablity_App`):

### 1. الصفحات الجديدة والمعدلة (Added & Modified Pages / Screens):
*   **نظام الموارد البشرية والرواتب (جديد بالكامل):**
    *   [HREmployeesPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HREmployeesPage.xaml) - شاشة إدارة شؤون الموظفين، الترقيم (10 موظفين/صفحة)، الحقول المخصصة العمودية (EAV)، ومفردات الرواتب.
    *   [DynamicFieldEditorControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DynamicFieldEditorControl.xaml) - محرر ديناميكي مخصص لإنشاء وتعديل قيم الحقول والوثائق وشارات التنبيه المسبق 🔔.
    *   [HRLeavesPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRLeavesPage.xaml) - شاشة طلبات الإجازات واحتساب الرصيد السنوي المتبقي آلياً، وتسجيل مباشرة العمل بعد العودة وحساب أيام التأخير.
    *   [LeaveRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/LeaveRowControl.xaml) - أداة السطر المخصصة لسجل الإجازات ومباشرات العمل وبادجات التأخير وطباعة النماذج الفورية.
    *   [HRAttendancePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAttendancePage.xaml) - شاشة تسجيل الحضور والانصراف، ساعات وأيام الإضافي، دقائق التأخير، وخصومات الغياب.
    *   [AttendanceRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AttendanceRowControl.xaml) - أداة السطر التفاعلية لسجل الحضور والانصراف مع التلوين حسب الحالة وأزرار التحضير السريع.
    *   [HRPayrollPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRPayrollPage.xaml) - شاشة توليد مسير الرواتب الشهري، تعديل الاستحقاقات والاستقطاعات، الاعتماد المالي وقفل التعديل، وطباعة قسائم الرواتب.
    *   [PayrollRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PayrollRowControl.xaml) - أداة السطر التفاعلية الذكية لمسير الرواتب بالتنقل بـ Enter وإعادة الاحتساب الفوري وقفل السطور المعتمدة.
    *   [HREndOfServicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HREndOfServicePage.xaml) - حاسبة مكافأة نهاية الخدمة، البحث بالموظف عبر SearchableDropdown، والتحكم الذكي بالأرقام والكسور.
    *   [EndOfServiceRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/EndOfServiceRowControl.xaml) - أداة السطر المخصصة لسجل تصفيات نهاية الخدمة وبادجات أسباب الترك والطباعة الفورية.
    *   [HRAlertsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAlertsPage.xaml) - لوحة متابعة الوثائق المنتهية والتي قاربت على الانتهاء مع إمكانية إرسال إشعارات سريعة.
    *   [HRSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRSettingsPage.xaml) - إعدادات وتخصيص الحقول، بتصميم شبكي (Cards Grid) وتلميحات الأنواع الفورية (Tooltips & Tags).
    *   [CustomFieldCardControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/CustomFieldCardControl.xaml) - أداة البطاقة الشبكية للحقول المخصصة بأيقونات الأنواع (📅 📝 🔢) وتلميحات التاج وشارات التفعيل.
    *   [DateBoxControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DateBoxControl.xaml) - أداة الإدخال والتنسيق التلقائي الموحد للتواريخ بدلاً من DatePicker.

*   **`provider` (الإصدار: `^6.1.1`):**
    *   **الاستخدام:** الحزمة الرسمية المعتمدة لإدارة حالة التطبيق وضمان عزل منطق العمل (Business Logic) عن واجهات العرض (UI). 
    *   **المهام الأساسية:** تغذية حقول الهوية وفتح الوردية ومشتريات/مبيعات الفواتير لحظياً للشاشات وإشعار الواجهات بالتحديثات عبر منطق `ChangeNotifier`.

### 2. الكلاسات ومزودات الحالة الجديدة والمعدلة (Added & Modified Classes / ViewModels / Providers):
*   **نماذج ومتحكمات الموارد البشرية والرواتب (جديدة):**
    *   [HREmployeesViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HREmployeesViewModel.vb) - إدارة الموظفين، الترقيم 10/صفحة، والحقول المرنة.
    *   [HRLeavesViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRLeavesViewModel.vb) - إدارة الإجازات، الرصيد المتبقي، والمباشرة بعد العودة.
    *   [HRAttendanceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAttendanceViewModel.vb) - متابعة الحضور والانصراف والإضافي والغياب.
    *   [HRPayrollViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRPayrollViewModel.vb) - توليد مسيرات الرواتب الشهرية، الاعتماد المالي وترحيل القيد، وإلغاء الاعتماد.
    *   [HREndOfServiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HREndOfServiceViewModel.vb) - احتساب مكافأة نهاية الخدمة، بدل الإجازات، والطباعة.
    *   [HRAlertsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAlertsViewModel.vb) - رصد الوثائق المنتهية وإرسال رسائل WhatsApp المباشرة.
    *   [HRSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRSettingsViewModel.vb) - تعريف وتعديل الحقول المخصصة EAV.
    *   [HRService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/HRService.vb) - خدمة التعامل مع كافة الإجراءات المخزنة لمخطط [HR].
    *   [HRDocumentPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/HRDocumentPrinter.vb) - محرك طباعة المستندات الرسمية الـ 5 (المباشرة، الإجازة، المخالصة، القسيمة، والكشف الكامل).

*   **`dio` (الإصدار: `^5.4.0`):**
    *   **الاستخدام:** عميل HTTP قوي وسريع جداً لإدارة اتصالات الشبكة مع خادم FastAPI.
    *   **المهام الأساسية:** إرسال طلبات الـ HTTP (تسجيل الدخول، التحقق من التراخيص، حفظ الفواتير، الاستعلام عن الأصناف بالباركود) مع دعم ضبط المهلات الزمنية وحقن ترويسات الأمان (JWT Token Interceptors) بشكل آلي ومستقر.

### 3. التخزين المحلي والذاكرة الدائمة (Local Persistence):
*   **`shared_preferences` (الإصدار: `^2.2.2`):**
    *   **الاستخدام:** لحفظ وتخزين البيانات الخفيفة والبسيطة بشكل دائم ومحلي على القرص الصلب للجهاز.
    *   **المهام الأساسية:** الاحتفاظ ببيانات جلسة المستخدم (Token)، بصمة الجهاز الفريدة (`MachineHWID`)، تخزين الفواتير محلياً للعمل بدون إنترنت (Offline Mode)، وحفظ إعدادات اتصال طابعة الفواتير (نوع الاتصال، عنوان IP، اسم البلوتوث).

### 4. واجهة المستخدم المتجاوبة والممتازة (Responsive Layouts):
*   **`responsive_builder` (الإصدار: `^0.7.0`):**
    *   **الاستخدام:** لتوفير تخطيط متجاوب وسلس يتوافق مع مختلف قياسات الشاشات والأجهزة.
    *   **المهام الأساسية:** تكييف واجهة نقاط البيع (POS Grid/List) لتظهر بشكل احترافي وجذاب على أجهزة التابلت الذكية، الهواتف المحمولة، وشاشات الـ Sunmi المخصصة.

### 5. محرك قراءة الرموز البصرية وقارئ الباركود:
*   **`mobile_scanner` (الإصدار: `^3.5.5`):**
    *   **الاستخدام:** لاستخدام كاميرا الهاتف كقارئ باركود فائق السرعة والاستجابة.
    *   **المهام الأساسية:** قراءة الرموز الخطية (Barcodes/QR Codes) للمنتجات وعكسها مباشرة لجلب بيانات الصنف من الـ API وإضافته فوراً لسلة المبيعات.

### 6. الربط والاتصالات الخارجية (System Integration):
*   **`url_launcher` (الإصدار: `^6.2.5`):**
    *   **الاستخدام:** للتفاعل مع نظام التشغيل وفتح التطبيقات والروابط الخارجية.
    *   **المهام الأساسية:** فتح تطبيق WhatsApp تلقائياً وإنشاء رسالة منسقة بالكامل تحمل كود بصمة الجهاز لإرسالها مباشرة لخدمة الدعم الفني بلمسة واحدة لطلب التنشيط.

### 7. الطباعة الحرارية الفيزيائية (Thermal Printing Engine):
*   **`sunmi_printer_plus` (الإصدار: `4.1.1` - إصدار حديث ومستقر):**
    *   **الاستخدام:** المحرك الأساسي للتحكم والتكامل البرمجي مع طابعة الإيصالات الحرارية المدمجة في أجهزة Sunmi V2s.
    *   **المهام الأساسية:** تهيئة رأس الطباعة الحراري، إرسال وتنسيق النصوص والجداول باللغة العربية (ترويسة الشركة، تفاصيل الفاتورة، المجاميع)، التحكم في حجم الخط والخط العريض والمحاذاة، وتنفيذ القطع التلقائي للورق (`cutPaper`).

---

## 16. نظام المزامنة السحابية لإعدادات الطابعات الحرارية (مايو 2026 - المرحلة السادسة)

تم بنجاح ربط إعدادات الطابعات ديناميكياً بقاعدة البيانات المركزية وحفظها بالربط مع بصمة الجهاز الفريدة `MachineHWID`. يضمن ذلك استرداد الإعدادات الصحيحة تلقائياً في أي وقت ومنع فقدانها محلياً:

### أ- قاعدة البيانات والـ Stored Procedures:
* **الجدول (`[Settings].[PrinterSettings]`):** جدول مخصص يربط كل بصمة جهاز `MachineHWID` بنوع الاتصال (`ConnectionType`) والـ IP والمنفذ (`Port`) واسم جهاز البلوتوث (`BluetoothDevice`).
* **إجراء الحفظ والمزامنة (`[Settings].[sp_PrinterSettings_Save]`):** يفحص وجود البصمة، ويقوم بعمل تحديث (Update) للإعدادات الحالية أو إدراج سجل جديد (Insert) للجهاز.
* **إجراء الاسترجاع (`[Settings].[sp_PrinterSettings_Get]`):** يجلب إعدادات الجهاز المطابقة للبصمة عند بداية تشغيل التطبيق.

### ب- السيرفر الخلفي (FastAPI Backend):
* **التحقق من البيانات (Schema):** إعداد النموذج `PrinterSettingsSaveRequest` في [settings.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/settings.py) للتحقق من صحة الحقول المرسلة من تطبيق الهاتف.
* **الخدمة والمسارات (Service & Routes):**
  * `POST /settings/printer` في [settings.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/settings.py): لحفظ ومزامنة إعدادات الطابعة.
  * `GET /settings/printer/{machine_hwid}` في [settings.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/settings.py): لاسترجاع التهيئة السحابية الخاصة بـ `HWID` للجهاز الحالي.

### ج- تطبيق الهاتف (Flutter App):
* **تحديث خادم الاتصالات (`api_service.dart`):** إدراج توابع الاتصال `getPrinterSettings` و `savePrinterSettings` لطلب واستقبال إحصائيات الطابعات مباشرة من الـ API.
* **هيكلة مزامنة وإدارة الحالة (`printer_service.dart`):**
  * ترقية الفئة لتستخدم **`ChangeNotifier`** بدلاً من الفئات الساكنة العادية، مع دمج الميثود `notifyListeners()` لتنبيه الواجهات عند المزامنة أو الحفظ.
  * **استراتيجية المزامنة الهجينة (Hybrid Sync Model):** استخدام الذاكرة المحلية `SharedPreferences` ككاش افتراضي وسريع جداً للعمل دون تأخير، مع استعلام الخادم الخلفي بشكل متوازي عند الإطلاق لتحديث الكاش تلقائياً.
  * إضافة الميثود العام `refreshSettings()` لإعادة سحب وتنزيل أحدث تهيئة محفوظة على قاعدة البيانات وإقرارها.
* **تطوير شاشة الإعدادات وتزامن البيانات (`printer_settings_screen.dart`):**
  * إدراج مؤشر تحميل رسومي ودائري (`CircularProgressIndicator`) لحجب الواجهة بنعومة عند سحب وتنزيل البيانات لأول مرة من قاعدة البيانات.
  * **شارة المزامنة السحابية الذكية (Cloud Sync Status Badge):** شارة تفاعلية فائقة الجمال تظهر حالة الاتصال والتزامن بدقة:
    * باللون **الأخضر** مع أيقونة السحابة النشطة: تعلن للمستخدم `"مزامنة نشطة مع السيرفر"` (أن البيانات محفوظة في قاعدة البيانات السحابية).
    * باللون **البرتقالي** مع أيقونة غير متصل: تعلن للمستخدم `"حفظ محلي فقط (أوفلاين)"` (عند انقطاع الاتصال بالسيرفر أو تعثر الاستعلام).

---

## 17. نظام عروض الشركاء وتعدد واجهات الشاشة الرئيسية (مايو 2026 - المرحلة السابعة)

تم بنجاح إضافة نظام كامل ومنفصل لفواتير عروض الشركاء المعتمدة مع إمكانية تبديل واجهة الشاشة الرئيسية لحظياً:

### أ- تعدد واجهات الشاشة الرئيسية (Dynamic Layout Switching):
* **شاشة الإعدادات العامة (`GeneralSettingsScreen`):** تم بناء شاشة حديثة كلياً تتيح للمستخدم التبديل بنقرة واحدة بين:
  * **النمط الكلاسيكي (الافتراضي):** الواجهة الأصلية للـ POS المباشر وإدارة الحسابات.
  * **نمط عروض الشركاء (الجديد):** واجهةPOS مخصصة بالكامل لعروض أسعار الموردين والعملاء النشطة.
* **الحفظ الفوري والتبديل اللحظي:** يتم حفظ الخيار محلياً بـ `SharedPreferences` وتحديث الواجهة فورياً عند العودة دون الحاجة لإعادة تشغيل التطبيق.

### ب- نظام فواتير عروض الشركاء المخصص والمنفصل:
* **شاشة "عروض الشركاء النشطة" (`PartnerOffersScreen`):** تعرض قائمة تفاعلية بالشركاء الذين يمتلكون عروضاً نشطة بالاعتماد على الـ APIs الجديدة:
  * للعملاء (Sales): بالاعتماد على `[Sales].[sp_SalesQuote_GetActivePartners]`.
  * للموردين (Purchases): بالاعتماد على `[Purchases].[sp_PurchaseQuote_GetActivePartners]`.
* **كتالوج الأصناف المسموح بها فقط (`PartnerBillingScreen`):**
  * شاشة كاشير معزولة ومخصصة لا تعرض سوى الأصناف المسموح بها والأسعار المعتمدة داخل عرض الشريك المختار.
  * **منع التلاعب:** يُمنع تماماً إضافة أو إدخال أي صنف خارج العرض لضمان الالتزام بأسعار وقوائم العروض.

### ج- مسح الباركود ثنائي المصدر (كود يدوي + كاميرا الهاتف):
* **مسح الكاميرا الذكي:** دمج حزمة `mobile_scanner` لتشغيل كاميرا الهاتف والتابلت كقارئ باركود فائق السرعة مع واجهة مستخدم منسقة وخط ليزر متحرك.
* **التحقق والتحذير المطور:** عند مسح باركود صنف، يتم التحقق فوراً:
  * إذا كان معتمداً في العرض: يُضاف تلقائياً مع اهتزاز خفيف (`HapticFeedback.lightImpact()`).
  * إذا كان غير معتمد: يمنع النظام الإضافة ويطلق اهتزازاً قوياً (`HapticFeedback.heavyImpact()`) مع نافذة تنبيه مرئية باللون الأحمر توضح عدم اعتماد الصنف.

### د- خيارات الدفع والطباعة المزدوجة:
* **حفظ ودفع نقدي (كاش):** يرسل الفاتورة للـ API بقيمة `PaidAmount = NetAmount` و `Remainder = 0` (مفتاح F12 السريع).
* **حفظ آجل (Credit):** يرسل الفاتورة بقيمة `PaidAmount = 0` و `Remainder = NetAmount` لتسجيل الذمم.
* **الطباعة التلقائية:** فور نجاح الحفظ، يستدعي النظام تلقائياً خدمة الطابعة الحرارية `PrinterService` لإخراج إيصال الفاتورة المنسق شاملاً حالة الدفع وتفاصيل الشريك والترويسة المحدثة.

---

## 18. تطوير نظام حماية وتراخيص الأجهزة والاشتراكات (مايو 2026 - المرحلة الثامنة)

تم بنجاح ترقية وتأمين نظام ترخيص الأجهزة المتصلة بقاعدة البيانات بشكل كامل ليتأكد من فحص صلاحية الدخول وتاريخ انتهاء اشتراك الجهاز بشكل متكامل وتقديم استجابة دقيقة:

### أ- تطوير طبقة الخدمات بالخلفية (FastAPI Backend):
* **تعديل الاستعلام لـ `DeviceLicenses`:** تم تحديث ملف `security_service.py` ليقوم بطلب مباشر لجدول `[Security].[DeviceLicenses]` للاستعلام عن الخصائص التالية بشكل كامل وتفصيلي:
  * `IsActive`: لتحديد حالة صلاحية الدخول للجهاز وما إذا كان مفعلاً من قبل الإدارة.
  * `ExpiryDate`: تاريخ انتهاء الاشتراك الفعلي الخاص بالجهاز.
* **تحديد حالة الترخيص الديناميكية:**
  * مقارنة تاريخ اليوم الفعلي بالتوقيت المحلي مع تاريخ انتهاء الاشتراك `ExpiryDate`.
  * إقرار عدم الصلاحية وتفعيل شارة انتهى الاشتراك `IsExpired = true` إذا تجاوز تاريخ اليوم تاريخ الانتهاء.
  * إرجاع استجابة تفصيلية للـ API بهيئة JSON:
    ```json
    {
      "IsLicensed": true/false,
      "ExpiryDate": "YYYY-MM-DD" or null,
      "IsActive": true/false,
      "IsExpired": true/false
    }
    ```

### ب- ترقية موفر التراخيص بالتطبيق (`LicenseProvider`):
* **تحديث وإدراج حقول المراقبة:** إضافة خصائص المراقبة `expiryDate`, `isActive`, و `isExpired` داخل `LicenseProvider` لتمكين واجهات العرض من التفاعل اللحظي مع حالة الاشتراك.
* **فك ترميز وقراءة تفاصيل الاستجابة:** ترقية المعالج لقراءة الاستجابة العائدة من خادم الـ API بكفاءة ومرونة عالية، مع الحفاظ على آليات الحماية والتجربة التجريبية للمطورين.

### ج- ترقية شاشة فحص التراخيص والاشتراكات (`LicenseCheckScreen`):
* **واجهات مستخدم مخصصة وتفاعلية للأخطاء:** تم استبدال رسالة الخطأ العامة بواجهات تفصيلية ورسومية جذابة باللغة العربية تبين سبب رفض الترخيص بدقة:
  * **شاشة انتهى الاشتراك (Expiry Warning):** تعرض أيقونة المؤقت المتوقف `Icons.history_toggle_off` باللون البرتقالي الجذاب، وتوضح للمستخدم تاريخ انتهاء الاشتراك بدقة، وتوجهه لتجديده.
  * **شاشة ترخيص غير نشط (Inactive Warning):** تعرض أيقونة الحجب `Icons.block` باللون الأحمر، وتبين أن الجهاز مسجل في النظام ولكن تم إلغاء تفعيل صلاحية الدخول الخاصة به من قبل الإدارة.
  * **شاشة جهاز غير مسجل (Unregistered ID):** تعرض بصمة الإصبع `Icons.fingerprint` باللون الأحمر لتوضيح أن معرّف الجهاز جديد وغير مسجل لدعم ترخيصه.
  * **شاشة انقطاع الاتصال (Connection Error):** تعرض أيقونة الواي فاي المتوقف `Icons.wifi_off` باللون الأصفر لتوجيه المستخدم للتحقق من جودة الإنترنت.

---

## 19. تكامل ودعم حفظ الفواتير بنظام الـ XML (مايو 2026 - المرحلة التاسعة)

تم بنجاح ربط وتأمين منطق حفظ الفواتير (المبيعات والمشتريات) بالاعتماد الكامل على المعالجة المتقدمة بنظام الـ XML عبر الاستجابة المباشرة للإجراء المخزن الجديد `[Sales].[sp_Invoice_Save_XML]`:

### أ- تحليل وتأمين معالجة الـ XML بالخلفية:
* **بناء هيكل البيانات الرأسي والفرعي:** يقوم ملف `invoice_service.py` ببناء مستند الـ XML بشكل تفصيلي ديناميكي يحتوي على كافة تفاصيل المنتجات المشتراة أو المباعة بالهيكل التالي:
  ```xml
  <Details>
    <Item ProductID="1" UnitPrice="10.00" Quantity="5.00" TotalPrice="50.00" CostPrice="8.00" />
  </Details>
  ```
* **تفكيك البيانات برمجياً:** يتكفل الإجراء المخزن `sp_Invoice_Save_XML` بقراءة هذا المستند دفعة واحدة وتخزينه في جدول تفاصيل الفواتير `[Sales].[InvoiceDetails]` مستخدماً `.nodes('//Item')`.

### ب- التغلب على قيود معاملات المخرجات (pyodbc OUTPUT Parameter Resolution):
  * **الحل المعماري الذكي:** قمنا بإعادة صياغة استدعاء الاستعلام برمجياً داخل الخلفية باستخدام **تكتل الإعلان المباشر (T-SQL DECLARE)**، حيث يتم إسناد المعامل محلياً وتمريره كـ `OUTPUT` داخل جملة EXEC:
  ```sql
  DECLARE @InvID INT = 0;
  EXEC [Sales].[sp_Invoice_Save_XML] 
      @InvID = @InvID OUTPUT,
      -- باقي المعاملات...
  ```
  يضمن هذا التحديث إتمام عملية الحفظ الكامل للفواتير وسرعة الاسترجاع التلقائي لرقم الفاتورة الجديد بشكل مستقر وآمن 100%.

---

## 20. شاشة تقرير الفواتير اليومية والمستخدم (مايو 2026 - المرحلة العاشرة)

تم بنجاح إضافة وتكامل شاشة جديدة بالكامل مخصصة لعرض **تقرير الفواتير اليومية والمستخدم**، مع تزويدها بمدخل مباشر وتفاعلي من القائمة الجانبية (Sidebar):

### أ- هيكلة الواجهات وتوزيع الفواتير اليومية (Dual Split Layout):
* **ترويسة المستخدم الحالي والتاريخ:** يعرض الجزء العلوي من الشاشة تفاصيل المستخدم النشط حالياً وجلسة عمله، وتاريخ التقرير اليومي الفعلي بالصيغة المحلية المقروءة.
* **قسم المشتريات اليومية (Daily Purchases):**
  * يعرض في النصف العلوي للشاشة بلون برتقالي جذاب.
  * يدرج كافة فواتير المشتريات الصادرة للموردين في اليوم الحالي مع تفاصيل معرّف الفاتورة، اسم المورد، التوقيت المحلي الفعلي، وقيم المبالغ والآجل.
  * يحسب تلقائياً إجمالي المشتريات اليومية داخل صندوق مالي glowing مخصص.
* **قسم المبيعات اليومية (Daily Sales):**
  * يعرض في النصف السفلي للشاشة بلون أزرق/أخضر نابض بالحياة.
  * يدرج كافة فواتير المبيعات الصادرة للعملاء في اليوم الحالي بتفاصيلها الكاملة والآجل منها.
  * يحسب تلقائياً إجمالي المبيعات اليومية داخل صندوق مالي glowing مخصص.
* **التمييز البصري واللوني الفوري للفواتير (Paid vs Credit Invoices):**
  * **الفواتير المدفوعة بالكامل (نقدي):** تُميز بشارة خضراء براقة مكتوب عليها `"نقدي / مدفوع"`، ويُعرض إجمالي الفاتورة باللون الأخضر المضيء مع سطر فرعي يوضح `"مدفوع بالكامل"`.
  * **الفواتير غير المدفوعة أو الآجلة (Credit):** تُميز بشارة حمراء مكتوب عليها `"آجل"`، ويُعرض إجمالي الفاتورة باللون البرتقالي التحذيري مع سطر فرعي تفصيلي يوضح قيمة المبلغ المتبقي الفعلي بدقة: `"متبقي آجل: XX.XX د.ك"` باللون الأحمر الفاتح لسهولة الحصر.

### ب- التلخيص المالي الذكي وعرض تفاصيل الأصناف (Cash Flow & Bottom Sheet Details):
* **تذييل التدفق المالي الكلي (Net Cash Flow Footer):** لوحة تذييل تفاعلية تعرض في أسفل الشاشة لحساب وتوضيح **صافي التدفق اليومي** (إجمالي المبيعات - إجمالي المشتريات) باللون الأخضر في حال الفائض المالي والأحمر في حال العجز.
* **نافذة التفاصيل التفاعلية (Detailed Bottom Sheet):**
  * عند النقر على أي فاتورة يومية، ينبثق نموذج سفلي متطور للغاية وذو طراز تقني فاخر.
  * يستدعي الـ API المحدث `GET /invoices/{inv_id}` لجلب كامل رأس الفاتورة وتفاصيل جدول الأصناف المشتراة أو المباعة (الصنف، سعر الوحدة, الكمية، الإجمالي، والخصم المالي والمدفوع والآجل) وعرضها بطريقة منسقة كلياً.

### ج- الأمان وتوافق البيئة البرمجية (Analyzer Compatibility & Package-Free Design):
* **التنسيق المحلي الخالي من الحزم:** تم تصميم وتطوير معالجات التاريخ والوقت والتنسيق المالي كدوال Dart برمجية ذاتية بالكامل دون الاعتماد على حزمة `intl` الخارجية، مما يضمن خفة وزن التطبيق، ومنع أي مشاكل مستندة لتثبيت الحزم في بيئة الإنتاج.
* **سلامة الأكواد وموثوقيتها:** يمر كود الشاشة بالكامل بنسبة 100% من اختبارات أداة Flutter للتحليل البرمجي التلقائي مع تسجيل **صفر أخطاء أو تحذيرات**.

---

## ١٢. تطوير معمارية إدارة الورديات وتسوية القيود النقدية (Shift Architecture & Cash Flow Settlement)

في المرحلة الأخيرة، تم إعادة تصميم جوهر عمل الورديات ونظام الإغلاق المالي بالكامل ليكون مستقلاً عن قيود الوقت (التاريخ والساعة) وأكثر دقة ومركزية في ربط الفواتير.

### أ- فك ارتباط الفواتير بالوقت والاعتماد المباشر على (ShiftID):
* **إضافة عمود `ShiftID` لجدول الفواتير:** تم إضافة عمود `ShiftID` إلى جدول `[Sales].[InvoiceHeader]` لربط كل فاتورة مباعة أو مشتراة بشكل مباشر وأكيد برقم الوردية التي تمت خلالها، بدلاً من الاعتماد السابق على حصر الفواتير داخل نطاق زمني (`StartTime` و `EndTime`). 
* **الدقة المالية (حل مشكلة الفواتير الآجلة):** أدى هذا التعديل المعماري إلى حل خلل كان يتسبب في عدم ظهور الفواتير الآجلة (غير المسددة) بشكل دقيق ضمن ملخص الوردية. الآن أصبح جلب المبالغ (`TotalSales` و `TotalPurchases`) يعتمد على الربط الصريح للـ `ShiftID` ويجمع إجمالي `NetAmount` الذي يعبر عن القيمة الكاملة للفاتورة (مسدد + آجل) بشكل مضمون.

### ب- التخزين المؤقت الذكي في الذاكرة (In-Memory Shift Caching):
* **صفر استعلامات SQL إضافية:** لتجنب إرهاق قاعدة البيانات أثناء الضغط وذروة العمل عند إصدار كل فاتورة جديدة لمعرفة "الوردية النشطة" للكاشير، تم بناء نظام كاش (Cache) في طبقة `ShiftService` بلغة Python (`_active_shift_cache`).
* **دورة حياة الكاش:** يُسجل الـ `ShiftID` في ذاكرة الخادم فور فتح الكاشير لورديته، ويُستدعى مباشرةً وفي أجزاء من الثانية مع كل عملية حفظ فاتورة عن طريق `invoice_service` دون الحاجة لاستعلام قاعدة البيانات، ويتم محوه آلياً عند إغلاق الوردية للحفاظ على استقرار الذاكرة.

### ج- تحديث هندسة تسجيل السداد وإغلاق الورديات (Payment & Shift Close Logic):
* **تعديل إجراء السداد (`sp_Invoice_AddPayment_pos`):** تم تطويره ليقوم بتحديث مباشر وديناميكي للمبالغ المدفوعة والمتبقية (`PaidAmount`, `Remainder`)، مع شرط ذكي يضمن **إنشاء القيود المحاسبية المزدوجة (Journal Entries)** فقط إذا كانت الفاتورة "مرحلّة" (Posted).
* **قيد تسوية الفروقات:** أثناء إغلاق الوردية عبر `sp_Shift_Close`، يقوم النظام بحساب (الكاش المتوقع = كاش الافتتاح + إجمالي مبيعات مسددة - إجمالي مشتريات مسددة)، ثم يقارنه بالكاش الفعلي الذي أدخله الكاشير. إذا وجد عجزاً أو فائضاً أكبر من (0.001 د.ك)، يتم أوتوماتيكياً إنشاء قيد محاسبي مزدوج بين حساب "الصندوق" وحساب "الإيرادات الأخرى (412)" لتسوية العهدة بالمليم.

---

## ١٣. تطوير السندات (Vouchers) والطباعة ومزامنة البيانات

تم التركيز في هذه المرحلة على تمكين التطبيق من معالجة السندات (صرف/قبض) المرتبطة بالفواتير، وتقوية نظام العمل دون اتصال، وترتيب بنية الخادم.

### أ- نظام السندات المجمعة والدقة المالية (Bulk Payment Vouchers):
* **الإجراءات المخزنة للسندات:** تم إنشاء `sp_Partner_GetUnpaidInvoices` و `sp_Partner_BulkPayment_pos` لتسديد فواتير مجمعة للعملاء والموردين. يعتمد النظام على استقبال بيانات توزيع المبالغ (Allocations) على شكل `XML` لضمان التوافقية والأمان المالي للفواتير.
* **الارتباط الدقيق بالورديات:** تم إضافة عمود `ShiftID` لجدول `[Accounting].[Vouchers]` لربط جميع السندات المنشأة عبر التطبيق بوردية الكاشير الحالية، مما ينعكس مباشرة في تقرير ملخص إغلاق الوردية.
* **إصلاحات PyODBC (Multiple Result Sets):** تم حل مشكلة الإرجاع الفارغ (NoneType Error 500) عند تنفيذ السندات باستخدام بايثون، وذلك بإضافة آلية التخطي `cursor.nextset()` لتجاوز أي رسائل قواعد إلحاقية (Triggers) والوصول للجدول الفعلي.

### ب- واجهات العرض والطباعة (UI & Printing):
* **استعراض وتفاصيل السندات:** تم تحديث شاشة "الفواتير اليومية" (`DailyInvoicesScreen`) لتعرض السندات مع الفواتير. وأصبح بإمكان المستخدم الضغط على أي سند لرؤية نافذة سفلية (Bottom Sheet) توضح **الفواتير المدفوعة داخل هذا السند** ومقدار السداد لكل فاتورة.
* **الطباعة الحرارية:** تمت إضافة زر "طباعة" من داخل تفاصيل كل سند وفاتورة، وهو متصل بالـ `ThermalPrinterService` لطباعة إيصال السند مباشرة متضمناً أرقام الفواتير التي تمت تسويتها.
* **استعلام الفواتير بالـ ShiftID:** تم التعديل الجذري على استعلام الفواتير اليومية `sp_Invoice_GetAll_Pos` والـ API ليقوم بالفلترة بناءً على معرّف الوردية `ShiftID` المفتوحة، بدلاً من الفلترة غير الدقيقة عبر التاريخ.

### ج- العمل دون اتصال وإدارة المزامنة (Offline Mode & Sync Management):
* **حماية إغلاق الوردية:** إضافة نظام قفل ذكي يمنع المستخدم من إغلاق الورديات في حال وجود (سندات أو فواتير غير متزامنة) محفوظة محلياً. وتظهر نافذة تفصيلية تطلب من الكاشير إجراء "المزامنة مع الخادم" أولاً لضمان عدم ضياع البيانات.
* **معالجة أخطاء السندات (Clear Offline Data):** تمت برمجة دالة `clearOfflineVouchers` في مزود الحالة `VoucherProvider` للتعامل مع السيناريوهات المعقدة (مثل حجب التزامن بسبب نقص حساب مالي للمورد/العميل)، مما يوفر مرونة للتعامل مع البيانات المعلقة.
* **تتبع أخطاء الـ API العميق:** تزويد الـ Backend بخاصية إرجاع تتبع الأخطاء التفصيلي (Traceback) في حالة انهيار الخادم (Error 500)، وعرضها داخل الكونسول في فلاتر `DioException` لتسريع عملية الصيانة واكتشاف الخلل.

### د- معمارية الخادم (Backend Clean Code):
* **كلاس الإجراءات المركزية (`StoredProcedures`):** تم إنشاء ملف `app/core/db_procedures.py` ليجمع كافة الإجراءات المخزنة كمتغيرات ثابتة (Constants) مصنفة ومنظمة لتفادي الأخطاء الإملائية وتنظيف شفرة الخدمات (`Services`) الخاصة بـ FastAPI.

---

## 14. نظام الترجمة المتعددة اللغات وإصلاحات التخطيط (مايو 2026 - المرحلة الرابعة عشرة)

تم تطبيق نظام متكامل للتوطين والترجمة (i18n) على شاشات التطبيق المختلفة، مع إصلاح مشاكل تخطيط العرض الناجمة عن الـ Overflow.

### أ- نظام التوطين (`AppLocalizations`):
* **الهيكل المعتمد:** نظام ترجمة مركزي معتمد على مفاتيح نصية (String Keys) في `lib/core/localization/app_localizations.dart`، يدعم العربية والإنجليزية.
* **آلية التطبيق:** استدعاء الترجمة عبر `context.tr('key')` في جميع واجهات العرض.
* **قاعدة الترجمة:** النصوص القادمة من API لا تُترجم وتُحتفظ بها كما هي.
* **حل مشكلة `const` widgets:** استبدال `const Text(...)` بـ `Text(context.tr(...))` لأن `context.tr()` لا يصلح `const expression`.

### ب- ترجمة شاشة إغلاق الوردية (`close_shift_screen.dart`):
* إضافة مجموعة مفاتيح `cs_*` بالعربية والإنجليزية تغطي عناوين الأقسام، رسائل التأكيد والخطأ، وأسماء الحقول المالية.
* **إصلاح Overflow:** تطبيق `Expanded` على عناصر `Row` لتوزيع المساحة وحل `RenderFlex overflow`.

### ج- ترجمة شاشة الفواتير اليومية (`daily_invoices_screen.dart`):
* إضافة مجموعة مفاتيح `di_*` شاملة تغطي:
  * تبويبات الشاشة والملخصات المالية.
  * أعمدة جدول التفاصيل: `di_item_col`، `di_price_col`، `di_qty_col`، `di_total_col`.
  * مفاتيح حوارات السداد الآجل: `di_payment_dialog_title`، `di_payment_remaining`، `di_confirm_payment`، ...
  * أزرار الـ BottomSheet: `di_reprint`، `di_close_popup`، `di_register_payment`.

---

## 15. تنسيق الأرقام في المطبوعات (مايو 2026 - المرحلة الخامسة عشرة)

تم تطبيق معيار موحد لتنسيق الأرقام في جميع المطبوعات دون الاستعانة بحزم خارجية.

### أ- دالة تنسيق العملة `_formatCurrency` في `printer_service.dart`:
* **الصيغة المعتمدة:** `0,000.00` — فاصل آلاف مع رقمين عشريين ثابتين.
* **التقنية:** RegEx مخصص `(\d{1,3})(?=(\d{3})+(?!\d))` بدلاً من حزمة `intl` المرفوضة.
* **التطبيق:** استبدال `.toStringAsFixed(2)` في كل المجاميع بـ `_formatCurrency()` عبر جميع دوال الطباعة.

### ب- دالة تنسيق الكمية `_formatQuantity` في `printer_service.dart`:
تم إعادة بناء `_InvoiceDetailsBottomSheet` بالكامل لإصلاح الـ Overflow وتحسين التجربة.

### أ- إصلاح مشكلة الـ Overflow:
* **المشكلة:** `Column` ذو `mainAxisSize: min` يتجاوز ارتفاع الـ BottomSheet عند كثرة الأصناف (`RenderFlex overflowed`).
* **الحل:**
  * تغليف المحتوى بـ `Flexible + SingleChildScrollView`.
  * استبدال `ConstrainedBox + ListView.builder` بـ `spread operator` لعرض الأصناف مباشرةً داخل Column بلا scroll متداخل.
  * تثبيت أزرار الإجراءات خارج منطقة التمرير لتبقى دائمة الظهور.

### ب- تحسين جدول الأصناف:
* جدول منسق بـ `Row + Expanded` بأربعة أعمدة: **الصنف** (flex:3) | **السعر** (flex:1) | **الكمية** (flex:1) | **الإجمالي** (flex:2).
* عرض الكمية مع رمز الوحدة (`كيلو 2`، `حبة 10`) بنفس منطق `_formatQuantity`.
* تلوين عمود الإجمالي بـ `Colors.tealAccent` للتمييز البصري.
* إضافة عنوان ثابت للنافذة (`di_invoice_details`) فوق منطقة التمرير.

### ج- الترجمة الكاملة للنافذة:
* استبدال جميع النصوص الثابتة بمفاتيح `context.tr(...)` للعربية والإنجليزية.
* استخدام `builder: (ctx)` في `showDialog` بدلاً من `(context)` لتفادي تعارض المتغير.

### د- إصلاحات جودة الكود:
* إضافة `mounted` check في `_reprintInvoice` لتفادي `use_build_context_synchronously`.
* حذف دالة `_formatDateTime` الغير مستخدمة لإزالة تحذير `unused_element`.
* تعطيل زر الطباعة (`onPressed: null`) عند غياب بيانات الفاتورة لمنع الـ null crash.


---

## 17. تحسينات التنقل وواجهة المستخدم في لوحة التحكم (يونيو 2026 - المرحلة السابعة عشرة)

تم تنفيذ مجموعة من التحسينات الهامة على نظام التنقل وواجهة المستخدم لتسهيل وسرعة العمل اليومي:

### أ- التنقل الذكي من شاشة الورديات (Smart Navigation from Shifts):
* **النقر المزدوج (Double-Click):** تم ربط كافة الجداول في شاشة الورديات (`ShiftsPage`) بخاصية النقر المزدوج لفتح تفاصيل الحركة مباشرة. يشمل ذلك:
  * فواتير المبيعات (`SalesInvoicePage`).
  * فواتير المشتريات (`PurchaseInvoicePage`).
  * سندات القبض (`ReceiptVoucherPage`).
  * سندات الصرف (`PaymentVoucherPage`).
* **التحميل التلقائي:** بمجرد النقر المزدوج، يقوم النظام باستنساخ الشاشة المطلوبة، وتمرير الـ `ID`، وتعبئة البيانات تلقائياً للمراجعة أو التعديل.

### ب- دعم التراجع في السندات (Navigation Stack Back Support):
* **تخزين حالة الشاشة:** تم تعديل أوامر فتح الفواتير والسندات لتستخدم `NavigateTo(page, True)` مما يحفظ شاشة "الورديات" الحالية في الذاكرة (Navigation Stack).
* **زر الرجوع السريع:** تمت إضافة زر **"← رجوع"** في أعلى شاشات سندات القبض والصرف، ليتيح للمستخدم العودة الفورية لشاشة الورديات بنفس حالتها السابقة دون فقدان البيانات.

### ج- أزرار الإضافة السريعة للشركاء (Quick Add Partner Buttons):
* **اختصارات شاشة الشركاء (`PartnersPage`):** 
  * إضافة زر **"➕ إضافة عميل"** في الترويسة العلوية لتبويب العملاء.
  * إضافة زر **"➕ إضافة مورد"** في الترويسة العلوية لتبويب الموردين.
* **الاستجابة الفورية:** ترتبط هذه الأزرار بالأوامر `NewCustomerCommand` و `NewSupplierCommand` لتقوم بتصفير الحقول وفتح اللوحة الجانبية الجاهزة للإدخال مباشرة، مما يحل مشكلة الإضافة السريعة دون الحاجة للبحث أو تحديد شريك موجود مسبقاً.


---

## 18. نظام إدارة الهوالك والتوالف (يونيو 2026 - Wastage Management)

تم بناء نظام متكامل لإدارة هوالك البضاعة والتوالف يشمل واجهة المستخدم وطبقة الخدمات وقاعدة البيانات والمحاسبة بشكل كامل.

### أ- هيكل ملفات الوحدة (Module Structure):

| النوع | الملف | الوصف |
|---|---|---|
| **Model** | `Models/WastageModel.vb` | يحتوي على `WastageHeader` و `WastageDetails` |
| **ViewModel** | `ViewModels/WastageViewModel.vb` | منطق العمل الكامل لصفحة الهالك |
| **View XAML** | `Views/WastagePage.xaml` | واجهة المستخدم (MVVM Binding) |
| **Code-Behind** | `Views/WastagePage.xaml.vb` | معالجة أحداث لوحة المفاتيح والـ Visual Tree |
| **Service** | `Services/WastageService.vb` | طبقة الوصول لقاعدة البيانات عبر Dapper |

### ب- الإجراءات المخزنة (Stored Procedures):

| الإجراء | الوصف |
|---|---|
| `[Inventory].[sp_Wastage_GetAll]` | جلب سجلات الهالك مع Pagination |
| `[Inventory].[sp_Wastage_GetDetails]` | جلب تفاصيل الأصناف مع كود الصنف |
| `[Inventory].[sp_Wastage_Save_XML]` | حفظ/تعديل مستند الهالك (XML للتفاصيل) |
| `[Inventory].[sp_Wastage_Post]` | اعتماد الهالك (IsPosted = 1) |
| `[Inventory].[sp_Wastage_Unpost]` | إلغاء الاعتماد (IsPosted = 0) |

### ج- الـ Trigger المحاسبي:

**`[Inventory].[trg_Wastage_Post]`** يعمل على AFTER UPDATE لجدول WastageHeader:

- **ترحيل (0→1):** خصم الكمية من ProductStock + قيد مدين حساب 6401 / دائن حساب المخزن
- **إلغاء (1→0):** إعادة الكمية + حذف قيود ReferenceType = 'Wastage'
- محاط بـ BEGIN TRY/CATCH مع ROLLBACK لضمان الـ Atomicity

### د- الأوامر (Commands) في WastageViewModel:

| الأمر | الشرط | الوصف |
|---|---|---|
| `PostCommand` | Not IsPosted AND WastageID > 0 | اعتماد وخصم المخزون |
| `UnpostCommand` | IsPosted AND CanUnpostAllowed | إلغاء الاعتماد (بصلاحية CanDelete) |
| `SaveCommand` | Not IsPosted | حفظ كمسودة أو حفظ التعديلات |

### هـ- وظائف Code-Behind (WastagePage.xaml.vb):

| الدالة | الوصف |
|---|---|
| `ShowSnackbar` | إشعار سفلي مع إخفاء تلقائي بعد 3 ثوان |
| `FocusLastRowBarcode` | تحريك التركيز لخانة الكود في آخر صف |
| `Barcode_PreviewKeyDown` | Enter في الكود → بحث + انتقال للكمية |
| `ProductComboBox_DropDownClosed` | اختيار الصنف → تعبئة الكود + انتقال |
| `Quantity_PreviewKeyDown` | Enter في الكمية → صف جديد + تركيز |
| `MoveFocusToNextColumn` | تنقل بين الأعمدة بصرياً عبر Visual Tree |
| `FindVisualChild<T>` | بحث نزولاً في الشجرة البصرية |
| `FindVisualParent<T>` | بحث صعوداً في الشجرة البصرية |

### و- حسابات شجرة الحسابات المضافة:

| الكود | الاسم | النوع |
|---|---|---|
| `64` | مصروف الهالك والتوالف | رئيسي (Expenses) |
| `6401` | هالك وتوالف بضاعة | تفصيلي - قابل للترحيل |

### ز- نظام الصلاحيات لصفحة الهالك:

| صلاحية RolePermissions | الوظيفة |
|---|---|
| `CanView` | عرض الصفحة |
| `CanAdd` | إضافة هالك جديد |
| `CanEdit` | تعديل المسودات |
| `CanDelete` | إلغاء الترحيل (زر إلغاء الترحيل) |

### ح- ثوابت StoredProcedures.vb المضافة:

| الثابت | القيمة |
|---|---|
| `SP_WASTAGE_GETALL` | `[Inventory].[sp_Wastage_GetAll]` |
| `SP_WASTAGE_GETDETAILS` | `[Inventory].[sp_Wastage_GetDetails]` |
| `SP_WASTAGE_SAVE_XML` | `[Inventory].[sp_Wastage_Save_XML]` |
| `SP_WASTAGE_POST` | `[Inventory].[sp_Wastage_Post]` |
| `SP_WASTAGE_UNPOST` | `[Inventory].[sp_Wastage_Unpost]` |

---

## قاموس النظام (System Dictionary) — تحديث يونيو 2026

### الجداول المضافة:

| الجدول | المخطط | الوصف |
|---|---|---|
| `WastageHeader` | `[Inventory]` | رؤوس مستندات الهالك |
| `WastageDetails` | `[Inventory]` | تفاصيل أصناف كل مستند |

### الـ Triggers المضافة:

| الـ Trigger | الجدول | الوصف |
|---|---|---|
| `trg_Wastage_Post` | `[Inventory].[WastageHeader]` | خصم المخزون + قيود محاسبية عند الترحيل وعكسهما عند الإلغاء |

### الملفات المضافة (Desktop - VB.NET):

| الملف | النوع | الوصف |
|---|---|---|
| `Models/WastageModel.vb` | Model | WastageHeader و WastageDetails |
| `ViewModels/WastageViewModel.vb` | ViewModel | منطق العمل الكامل |
| `Views/WastagePage.xaml` | UserControl | واجهة المستخدم |
| `Views/WastagePage.xaml.vb` | Code-Behind | أحداث لوحة المفاتيح والـ Visual Tree |
| `Services/WastageService.vb` | Service | CRUD عبر Dapper |

---

## 19. نظام الجرد والهالك لتطبيق الموبايل والـ APIs (FastAPI & Flutter - يونيو 2026)

تم بنجاح ربط وتفعيل نظام **الجرد (Stock Take)** و **الهالك (Wastage)** لتطبيق الهاتف المحمول (`Vegtablity_App`) والواجهة الخلفية الموحدة (`VegtablityApi`). تضمن التعديلات حفظ المستندات كـ **مسودات معلقة** فقط مع إتاحة طباعتها حرارياً.

### أ- هيكل ملفات السيرفر الخلفي (FastAPI Backend Structure):

| المسار | النوع | الوصف |
|---|---|---|
| [schemas/inventory.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/inventory.py) | Schema (Pydantic) | نماذج التحقق للمستندات وتفاصيلها (`WastageSaveRequest`, `StockTakeSaveRequest`) |
| [services/inventory_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/inventory_service.py) | Service | بناء الـ XML والتواصل مع قاعدة البيانات عبر `pyodbc` |
| [routes/inventory.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/inventory.py) | Route | مسارات الـ API لحفظ الجرد والهالك وجلب كمية مخزون وتكلفة المواد |
| [core/db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py) | Database Procedures | إضافة الثوابت النصية للاستدعاء المركزي للإجراءات المخزنة |

### ب- الإجراءات المخزنة والمسارات المفعلة (SP & APIs Mapping):

| نوع العملية | مسار الـ API | الإجراء المخزن (Stored Procedure) |
|---|---|---|
| **حفظ الهالك** | `POST /inventory/wastage` | `[Inventory].[sp_Wastage_Save_XML]` |
| **حفظ الجرد** | `POST /inventory/stocktake` | `[Inventory].[sp_StockTake_Save_XML]` |
| **معلومات المادة** | `GET /inventory/stock-cost` | `[Inventory].[sp_Stock_GetByProduct]` و `[Inventory].[sp_Inventory_GetAvgCostByProduct]` |
| **المستودعات** | `GET /settings/warehouses` | `[Settings].[sp_Warehouse_GetAll]` |

### ج- هيكل ملفات تطبيق الموبايل (Flutter POS App Structure):

| المسار | النوع | الوصف |
|---|---|---|
| [models/inventory_model.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/inventory_model.dart) | Model | تمثيل بيانات الأصناف المحسوبة بالهالك والجرد (`WastageItem`, `StockTakeItem`) |
| [providers/wastage_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/wastage_provider.dart) | Provider (State) | إدارة السلة واحتساب التكاليف وحفظ البيانات احتياطياً أوفلاين |
| [providers/stocktake_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/stocktake_provider.dart) | Provider (State) | إدارة السلة واحتساب الفروقات والكميات الدفترية والفعلية أوفلاين |
| [widgets/product_entry_scanner.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/product_entry_scanner.dart) | Widget | شريط إدخال مدمج يدعم الكاميرا والبحث اليدوي والكتالوج |
| [screens/inventory/wastage_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/wastage_screen.dart) | UI Screen | شاشة إعداد وحفظ مسودة الهالك وتعديل التكلفة والكميات |
| [screens/inventory/stocktake_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/stocktake_screen.dart) | UI Screen | شاشة إعداد وحفظ مسودة جرد المخزون الفعلي ومقارنته بالدفترية |
| [services/printer_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart) | Service | إضافة دوال الطباعة الحرارية للمسودات (`printWastageReceipt`, `printStockTakeReceipt`) |

### د- قواعد وضوابط الجرد والهالك المعتمدة بالهاتف:
1. **قفل المستودع المالي:** يمنع التطبيق تغيير مستودع الجرد أو الهالك بمجرد البدء بإضافة صنف واحد داخل السلة لضمان تماسك البيانات.
2. **استجلاب المخزون والتكلفة ديناميكياً:** يرتبط التطبيق بمسار جلب معلومات المادة لجلب الكمية الدفترية الحالية للفرع والـ Average Cost بناءً على المستودع المحدد.
3. **طباعة المسودات:** عند إتمام الحفظ، يتم استدعاء أوامر الطباعة الحرارية (طابعة Sunmi أو طابعة الشبكة) تلقائياً لطباعة إيصال مخصص وموسوم بـ `"مسودة معلقة للاعتماد"` أو `"مسودة إهلاك بضاعة"`.

---

## 20. تحسينات وتعديلات نظام الجرد والهالك وإصلاحات الطباعة (يوليو 2026)

تم إجراء مجموعة من التحسينات الفنية والبرمجية لضمان تماسك البيانات وسلامة مخرجات الطباعة واستقرار واجهة مستخدم الجرد والهالك:

### أ- تدفق حفظ رصيد الصنف قبل الهالك (StockBefore):
لضمان دقة الرصد المحاسبي وحفظ كمية الصنف المتوفرة في المستودع لحظة إهلاك البضاعة، تم إدراج وحفظ حقل `StockBefore` في كافة طبقات النظام وفق التسلسل التالي:

1. **قاعدة البيانات (SQL Server):**
   * تم تعديل جدول تفاصيل الهوالك `[Inventory].[WastageDetails]` بإضافة عمود `StockBefore DECIMAL(18,3) NULL`.
   * تم تحديث الإجراء المخزن `[Inventory].[sp_Wastage_Save_XML]` ليقوم باستخراج وتخزين قيمة `@StockBefore` من عقد الـ XML الممررة كالتالي:
     ```sql
     INSERT INTO [Inventory].[WastageDetails] (WastageID, ProductID, Quantity, CostPrice, StockBefore)
     SELECT @WastageID,
            x.item.value('@ProductID', 'INT'),
            x.item.value('@Quantity', 'DECIMAL(18,3)'),
            x.item.value('@CostPrice', 'DECIMAL(18,3)'),
            ISNULL(x.item.value('@StockBefore', 'DECIMAL(18,3)'), 0)
     FROM @DetailsXml.nodes('/Details/Item') AS x(item);
     ```

2. **الواجهة الخلفية (FastAPI API):**
   * تحديث نموذج التحقق للبيانات في [schemas/inventory.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/inventory.py) لدعم الحقل:
     ```python
     class WastageDetailRequest(BaseModel):
         ProductID: int
         Quantity: float
         CostPrice: float
         StockBefore: float = 0.0
     ```
   * تحديث بناء الـ XML في [services/inventory_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/inventory_service.py) لإدراج السمة التلقائية في التفاصيل:
     ```python
     "StockBefore": f"{detail.StockBefore:.3f}"
     ```

3. **تطبيق الموبايل (Flutter App):**
   * **تحديث النموذج:** إضافة حقل `stockBefore` إلى كلاس `WastageItem` داخل [inventory_model.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/inventory_model.dart) وتجهيز عمليات التحويل من وإلى JSON.
   * **الاستعلام التلقائي:** تحديث منطق إضافة الأصناف بالـ Barcode أو الاختيار اليدوي في `WastageProvider` ليستدعي API جلب الكمية والتكلفة بالخلفية للفرع المحدد، وتعبئة حقل `stockBefore` بالقيمة المرتجعة من قاعدة البيانات (`StockQuantity`).

---

### ب- إصلاح احتساب فروقات الجرد الإجمالية بالطباعة:
* **المشكلة:** عند طباعة إيصال مسودة الجرد، كان يظهر إجمالي الفروقات بقيمة `0.00 KWD` بالرغم من احتواء السلة على أصناف بفروقات مالية.
* **السبب:** كان التطبيق يستدعي حفظ البيانات أولاً والذي يقوم بتصفير عناصر السلة في الـ Provider عند النجاح، ومن ثم يتم جلب قيمة الفروقات الإجمالية للطباعة من السلة الفارغة.
* **الحل:** تم تحديث الكود في [stocktake_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/stocktake_screen.dart) ليقوم بالتقاط وتخزين قيمة `provider.totalDifferenceValue` في متغير مؤقت `totalDiffValue` **قبل** استدعاء دالة الحفظ وتصفير القائمة، وتمرير القيمة المخزنة للطباعة.

---

### ج- تنسيق العملات في طباعة المسودة:
* **المشكلة:** ظهور رمز العملة بجانب فروقات كل صنف فردي في الإيصال كان يسبب تكدس النصوص وصعوبة قراءتها.
* **التعديل:** تم تعديل منطق صياغة الإيصال الحراري في [printer_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart) (لطابعات Sunmi والـ Network) لإزالة رمز العملة `_currencySymbol` من سطر تفاصيل الصنف الواحد والإبقاء عليه فقط في سطر إجمالي الفروقات النهائي كالتالي:
  * **سطر الصنف:** `الفرق: 2.00 حبه (قيمة: 5.00)`
  * **سطر الإجمالي:** `إجمالي قيمة الفرق: 5.00 KWD`

---

### د- تحسينات التصميم والتمرير (Scroll & UI Layout):
* **المشكلة:** كانت شاشات الجرد والهالك تتوقف وتسبب أخطاء تجاوز الأبعاد المرئية (RenderFlex Overflow) بسبب استخدام `Expanded` لقائمة الأصناف داخل شاشات تحتوي على مدخلات وحقول ملاحظات متعددة.
* **الحل:**
  1. قمنا بالتخلص من عناصر الـ `Expanded` حول الـ `ListView` الخاصة بالسلة.
  2. تم دمج كافة مكونات الصفحة (المستودع، حقل المسح، قائمة السلة، وحقل الملاحظات مع زر الحفظ) داخل `SingleChildScrollView` رئيسي واحد ممتد.
  3. إعداد الـ `ListView.builder` لتأخذ الخواص التالية لمنع تعارض التمرير:
     * `shrinkWrap: true` لتمتد القائمة ديناميكياً بحسب حجم العناصر.
     * `physics: const NeverScrollableScrollPhysics()` لإسناد مهمة التمرير الكلي للـ `ScrollView` الخارجي.
  4. إصلاح خلل تطابق الأقواس المفقودة في نهاية إرجاع خلايا الـ `Card` و `Padding` لاستعادة إمكانية البناء بنجاح.

---

## 21. دمج الجرد والهلاك في حركة الصنف (Product Card) وتنسيق الصفحة والعملات (يوليو 2026)

تم دمج حركات الجرد المخزني وهلاك البضاعة بشكل كامل داخل واجهة **بطاقة الصنف (Product Card)** لتتبع الكميات بدقة، بالإضافة لتحديث المظهر البصري لبطاقة الصنف وتهيئة العملة ديناميكياً:

### أ- دمج حركات الجرد والهلاك في سجل حركة الصنف:
1. **قاعدة البيانات (SQL Server Stored Procedures):**
   * تحديث `[Inventory].[sp_ProductCard_GetSummary]`: تم دمج كميات الجرد بالزيادة ضمن "إجمالي الوارد"، وتضمين كميات الجرد بالعجز وكميات الهلاك ضمن "إجمالي الصادر" لتحديث قيم متوسط التكلفة وحسابات الأرباح الإجمالية بدقة.
   * تحديث `[Inventory].[sp_ProductCard_GetStockByWarehouse]`: لحساب إجمالي الوارد، الصادر، والهالك الخاص بالصنف مفرزاً لكل مستودع بشكل مستقل.
   * تحديث `[Inventory].[sp_ProductCard_GetMovements]`: تم استخدام `UNION ALL` لضم حركات الهوالك المرحلة والجرود المعتمدة في كشف حركات الصنف الموحد، مع جلب رقم الفاتورة `InvID` مباشرة كـ `ReferenceNo` لعرضه للمستخدم في عمود "رقم السند".
   * تحديث `[Inventory].[sp_ProductCard_GetChartData]`: لتضمين كميات الجرد والهلاك في الرسم البياني للرصيد التراكمي وتحديث التقارير.
2. **النماذج وطبقة منطق العمل (VB.NET):**
   * تحديث [ProductCardModels.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/ProductCardModels.vb): إدراج الحقول `IncomingQty` و `OutgoingQty` و `WastageQty` ضمن كلاس `WarehouseStock`.
   * تحديث [ProductCardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ProductCardViewModel.vb):
     * تحديث الدالة `ExecuteOpenInvoice` لتوجيه المستخدم لصفحة الجرد أو الهالك الأصلية (الكود 3 للهلاك والكود 4 للجرد).
     * زيادة حجم الصفحة الافتراضي `_pageSize` إلى 20 حركة، مع تهيئة الكوماند `NextPageCommand` للتنقل السلس.
     * تعريف حقل `CurrencySymbol` واستدعاء `GetCompanyInfo` عبر الـ `SettingsService` لتمرير الرمز للواجهة ديناميكياً.
   * تحديث [InventoryPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/InventoryPage.xaml.vb): استيراد مساحة الأسماء `Vegtablity.Models` وتوسيع معالج `RequestNavigateToInvoiceAction` للتوجيه وعرض تفاصيل مستندات الهالك والجرد المحددة.

### ب- التنسيق البصري وعرض العملات الديناميكية:
1. **المظهر الرأسي الممتد (UI Layout):**
   * في [ProductCardControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ProductCardControl.xaml), تم إعادة توزيع العناصر لتنصيف الصفحة عمودياً:
     * تم وضع **الرسم البياني (Cumulative Chart)** ممتداً بعرض الصفحة بالكامل في الجزء العلوي لتسهيل التتبع والتحليل.
     * تم وضع **جدول الحركات (DataGrid)** ممتداً بعرض الصفحة بالكامل في الجزء السفلي أسفل الرسم البياني لتوفير عرض مريح وخالٍ من الانضغاط لكافة أعمدة الحركات.
2. **العملة الديناميكية من إعدادات قاعدة البيانات:**
   * تم استبدال رمز العملة الثابت `KWD` في واجهة بطاقة الصنف بالرابط ديناميكياً `{Binding CurrencySymbol}` بجميع بطاقات الإحصائيات (متوسط سعر التكلفة، آخر سعر شراء، إجمالي قيمة الوارد، وإجمالي قيمة الصادر).

---

## 22. ربط وتعميم المستودعات في الوردية وتطوير الطباعة وواجهة التقرير اليومي بالـ Flutter (يوليو 2026)

تم إدخال تحديثات جوهرية على تطبيق الهاتف المحمول (Flutter) لتعزيز التحكم بالمستودعات، وتسهيل الفوترة، وتحسين المظهر البصري لتقارير الفواتير اليومية وإيصالات الطباعة:

### أ- ربط المستودع بالوردية وتعميمه في الفواتير (Warehouse & Shift Integration):
1. **مزود الوردية ([shift_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/shift_provider.dart)):**
   * إدخال دوال تحميل وتخزين المستودعات `loadWarehouses()` عبر الـ API.
   * ربط اختيار المستودع بذاكرة الجهاز المؤقتة والدائمة `SharedPreferences` تحت مفاتيح `selected_warehouse_id` و `selected_warehouse_name` ليبقى المستودع فعالاً طوال فترة فتح الوردية.
   * استرجاع المستودع تلقائياً عند فحص حالة الوردية الفعالة `checkActiveShiftStatus()`.
2. **واجهة فتح الوردية ([shift_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/shift_screen.dart)):**
   * إضافة قائمة منسدلة (DropdownButtonFormField) لاختيار المستودع المناسب قبل فتح الوردية، ومنع المستخدم من فتح الوردية دون تحديد المستودع.
3. **مزود الحسابات ([account_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/account_provider.dart)):**
   * تحديث دالة `fetchGeneralPartnerId()` لحفظ معرف العميل العام (كاش / سند مباشر) في الـ `SharedPreferences` بعد جلبه من الـ API، مع استدعائها في الخلفية فور تحميل الصفحة الرئيسية ([home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)).
4. **مزود نقطة البيع ([pos_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart)):**
   * تعديل منطق مسح الأصناف للاحتفاظ بالمعرف الحقيقي للصنف `ProductID` قادماً من السيرفر.
   * إعادة تصميم دالة `saveInvoice` لبناء حزمة بيانات كاملة متوافقة 100% مع نموذج التحقق بالـ Backend (`InvoiceCreate` Schema)، لتضمين المستودع الفعال للوردية ومعرف العميل كاش والكميات وتفاصيل الأسعار بشكل سليم.
5. **شاشة فواتير الشركاء ([partner_billing_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_billing_screen.dart)):**
   * تعديل حقل المستودع لقراءة معرف المستودع ديناميكياً من الـ `SharedPreferences` بدلاً من استخدام القيمة الثابتة (`1`).

### ب- تطوير تقرير إيصال الطباعة الموحد (Receipt Print Layout Updates):
1. **ترويسة المستودع المفتوح ([printer_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart)):**
   * إضافة كود قراءة اسم المستودع المختار للوردية وطباعته بوضوح في رأس التقارير للفواتير (`printReceipt`)، وتقرير إغلاق الوردية اليومي (`printDailyReport`)، وسندات القبض والصرف الفردية والعامة (`printVoucher` و `printGeneralVoucher`).
2. **تبسيط وحذف تكرار العملة:**
   * تعديل أسطر تفاصيل الأصناف المطبوعة وحذف تكرار رمز العملة (`د.ك` أو `KWD`) من جانب أسعار الوحدات وإجماليات السطور في الفواتير ومسودات الهالك (`printWastageReceipt`)، والاكتفاء فقط بعرض رمز العملة في تذييل التقرير والمجاميع المالية النهائية لسهولة القراءة وترتيب التصميم.

### ج- تنظيم واجهة تقرير الفواتير اليومية وتخطيط الوضع الكلاسيكي:
1. **شاشة تقرير الفواتير اليومية ([daily_invoices_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_invoices_screen.dart)):**
   * التخلص من تكرار رمز العملة بجوار كل معاملة فردية في قوائم المبيعات والمشتريات والسندات، والإبقاء عليها فقط في الإجماليات وملخصات الصندوق والتدفق النقدي أسفل الشاشة لإراحة عين المستخدم.
2. **ترتيب وتناسق الوضع الكلاسيكي ([home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)):**
   * إعادة بناء واجهة الوضع الكلاسيكي بالكامل لتعمل بنظام شبكي متجاوب (`GridView.count`) بدلاً من الـ `Wrap` القديم.
   * تترتب البطاقات تلقائياً بجانب بعضها البعض كصفين متتاليين (2 في كل صف على الهواتف، و3 في كل صف على الأجهزة اللوحية الكبيرة).
   * إلغاء كرت "إدارة الموردين / العملاء" وكرت "استدعاء عرض مبيعات" بالكامل لتبسيط الواجهة وتركيز العمل على المبيعات الجديدة، والجرد، والهالك.



---

## 23. تطوير نظام السداد في الوردية وبدء المشتريات وتفصيل نموذج الفاتورة المكتبي (يوليو 2026)

تم تصميم وتطوير الميزات التالية لضمان تلبية طلبات التحكم بطرق السداد في شاشة الوردية والـ POS بالـ Flutter، ودعم نموذج طباعة تفصيلي للفواتير A4 بالـ WPF المكتبي:

### أ- خيار نوع السداد (نقدي / آجل) بالـ POS والـ Flutter:
1. **مزود نقطة البيع ([pos_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart)):**
   * إدخال معامل نوع الدفع (`paymentType` بـ 'Cash' أو 'Credit').
   * تعديل حساب المدفوع (`PaidAmount`) والمتبقي (`RemainingAmount`) ديناميكياً بناءً على الخيار المختار.
   * إرسال معالم الدفع للـ API بطريقة صحيحة لحفظ السندات والحركات بشكل دقيق.
2. **واجهة نقطة البيع ([pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart)):**
   * إدراج `ChoiceChip` للتبديل السريع والواضح بين مبيعات كاش ومبيعات آجلة.
   * التحكم في إظهار وإخفاء قائمة الخزائن وحسابات السداد تبعاً لنوع السداد لمنع إدخال خاطئ.
   * إدراج زر ديناميكي لتغيير العميل أو المورد المختار حالياً للفاتورة مباشرة من شاشة الـ POS لتسجيل الفاتورة على حسابه الآجل.

### ب- واجهة الموردين وبدء المشتريات من الوضع الكلاسيكي:
1. **شاشة اختيار الشركاء والموردين ([partner_selection_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_selection_screen.dart)) - [جديدة]:**
   * ملف جديد تماماً يعرض قائمة للعملاء والموردين ويدعم البحث الفوري بالاسم أو برقم الحساب.
   * تحتوي الشاشة على باني يقبل متغير `isSelectionOnly` و `type`.
     - **الحالة الأولى (`isSelectionOnly = false`):** عند النقر على المشتريات بالوضع الكلاسيكي، تفتح الشاشة لاختيار المورد، وعند اختياره توجه المستخدم تلقائياً لـ `PosScreen` الخاص بالمشتريات لبدء الفوترة محملة بالـ `partnerID` والاسم.
     - **الحالة الثانية (`isSelectionOnly = true`):** عند النقر لتغيير العميل/المورد من داخل شاشة الـ POS، تعود الشاشة بالـ `Pop` محملة بالبيانات فقط لتحديث حالة الـ POS النشط.

### ج- نموذج الفاتورة التفصيلي الجديد بالـ WPF (Desktop App):
1. **إعدادات قاعدة البيانات (Stored Procedures):**
   * تم إدراج العمود الجديد `UseDetailedInvoiceDesign` بقيمة افتراضية `0` في جدول `CompanySettings`.
   * تحديث إجراء الجلب `[Settings].[sp_CompanySettings_Get]` لترقية قراءة الحقل الجديد صراحةً.
   * تحديث إجراء الحفظ `[Settings].[sp_CompanySettings_Save]` لحفظ حالة التفعيل في النظام.
2. **تعديل الـ Models والـ ViewModels:**
   * **[CompanyInfo.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/CompanyInfo.vb):** إضافة الخاصية `UseDetailedInvoiceDesign`.
   * **[CompanySettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/CompanySettingsViewModel.vb):** إدارة تحميل وتخزين الخاصية وربطها بالواجهة.
   * **[CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml):** إضافة CheckBox بالواجهة للسماح للمستخدم بتفعيل أو إلغاء تفعيل التصميم التفصيلي للفاتورة.
3. **تطوير محرك الطباعة المكتبي ([InvoicePrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/InvoicePrinter.vb)):**
   * يدعم المحرك فحص حالة `UseDetailedInvoiceDesign`:
     * **حالة False:** رسم الفاتورة بالتصميم الكلاسيكي القديم لضمان ثباته بالكامل.
     * **حالة True:** تشغيل التصميم التفصيلي الجديد:
       - **ترويسة مكررة:** رسم شعار الشركة موسطاً بالأعلى، تحته اسم وعنوان الشركة موسطين، ثم عنوان الفاتورة وصناديق معلومات العميل والفاتورة الموحدة في رأس **كل صفحة**.
       - **حدود الجدول (Gridlines):** رسم خطوط الجدول الرأسية والأفقية التي تقسم وتحدد خانات الأصناف السبعة بجمالية عالية.
       - **تذييل مكرر:** رسم معلومات التواصل (الهاتف والإيميل) موسطة بالأسفل مع أرقام الصفحات ورقم الفاتورة في أسفل **كل صفحة**.



---

## 24. إضافة خيار تصميم الطباعة المخصص الجديد وتنسيق أبعاد الفاتورة (يوليو 2026)

تم تصميم وتطوير وإدراج خيار جديد كلياً للطباعة المخصصة لتمكين إدارة وتخصيص هوامش وأبعاد فواتير المبيعات والمشتريات المكتبية بشكل منفصل وتفادي التأثير على التصميم القديم الثابت للبرنامج.

### أ- التعديلات على مستوى قاعدة البيانات (SQL Server):
1. **جدول الإعدادات:** تم إضافة عمود `UseCustomInvoiceDesign` من نوع `BIT` بقيمة افتراضية `0` في جدول الإعدادات.
2. **الإجراءات المخزنة (SPs):**
   * تحديث الإجراء `[Settings].[sp_CompanySettings_Get]` ليتضمن جلب الحقل الجديد.
   * تحديث الإجراء `[Settings].[sp_CompanySettings_Save]` لحفظ حالة التفعيل في جدول الإعدادات.
   * تحديث الإجراء `[Sales].[sp_Report_InvoicePrint]` ليقوم بجلب حقول `Remainder` 
و `PaidAmount` لتحديد نوع الفاتورة تلقائياً (نقدي / آجل).

### ب- التعديلات على كلاسات ونموذج الإعدادات (VB.NET):
1. **الـ Model والـ Service:**
   * تم تعديل [CompanyInfo.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/CompanyInfo.vb) لإدراج الخاصية `UseCustomInvoiceDesign`.
   * تم تعديل [SettingsService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/SettingsService.vb) لتضمين الحقل في جمل استعلام وحفظ بيانات الشركة عبر Dapper.
2. **واجهة الإعدادات والـ ViewModel:**
   * تم إضافة CheckBox مخصص بصفحة [CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml) لربط القيمة برمجياً بـ `UseCustomInvoiceDesign`.
   * تم تحديث [CompanySettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/CompanySettingsViewModel.vb) لإرسال واستقبل القيمة ومزامنتها مع الخادم.

### ج- كلاس طابعة الفواتير المخصصة [InvoicePrinterCustom.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/InvoicePrinterCustom.vb):
تم إنشاء كلاس طابعة جديد ومستقل تماماً لحمل التصميم المخصص للفاتورة والتحكم بكافة أبعاده ومقاساته بدقة:
1. **تعديل أبعاد الترويسة والصفحة بالكامل للأسفل بمقدار 1 سم:**
   * أسطر الترويسة باليسار: اسم العميل (`gt(4.0F)`)، نوع الفاتورة (`gt(5.0F)`)، الملاحظات (`gt(6.0F)`).
   * أسطر الترويسة باليمين: رقم الفاتورة (`gt(4.0F)`)، التاريخ (`gt(5.0F)`)، رقم الحساب (`gt(6.0F)`).
   * بداية جدول الأصناف `ITEM_START_CM` تم تحديدها بـ `8.0F`.
   * نهاية جدول الأصناف `ITEM_END_CM` تم تحديدها بـ `22.0F`.
   * إزاحة سطر التفقيط الإجمالي والمجموع ليصبح عند الارتفاع `footerY = gt(21.0F)`.
   * إزاحة سطر رقم الصفحة (السطر التالي) ليصبح عند الارتفاع `pageRect = gt(25F)`.
2. **إزاحة نصوص الترويسة اليمين (رقم الفاتورة، التاريخ، رقم الحساب) إلى اليسار بمقدار 2 سم:**
   * ملصق وقيمة رقم الفاتورة: `gl(12.5F)` و `gl(16.0F)`.
   * ملصق وقيمة تاريخ الفاتورة: `gl(12.0F)` و `gl(16.0F)`.
   * ملصق وقيمة رقم الحساب: `gl(12.0F)` و `gl(16.0F)`.
3. **تحديث إحداثيات أعمدة الأصناف بجدول الأصناف:**
   * **الوحدة:** إزاحة إلى اليمين بمقدار 1 سم لتصبح عند `gl(11.7F)`.
   * **الكمية:** إزاحة إلى اليمين بمقدار 0.5 سم لتصبح عند `gl(13.7F)`.
   * **السعر:** إزاحة إلى اليمين بمقدار 0.5 سم لتصبح عند `gl(15.9F)`.
   * **الإجمالي:** إزاحة إلى اليسار بمقدار 0.5 سم لتصبح عند `gl(18.0F)`.
4. **تحديد نوع الفاتورة تلقائياً:** يتم فحص المتبقي `Remainder` في الفاتورة؛ فإذا كان مساوياً أو أقل من الصفر يتم طباعة نوع الفاتورة كـ `cash` (نقدي)، وإلا يتم طباعتها كـ `credit` (آجل) بشكل ديناميكي مدمج تحت سطر اسم العميل.

### د- توجيه منطق الطباعة بـ [SalesInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SalesInvoiceViewModel.vb):
* تم تعديل تابع الطباعة `ExecutePrint` لفحص حالة الإعدادات:
  * **إذا كان خيار التصميم المخصص نِشطاً:** يتم إنشاء كائن من `InvoicePrinterCustom` لطباعة الفاتورة بالتصميم الجديد.
  * **إذا كان غير نشط:** يتم التراجع تلقائياً لتشغيل `InvoicePrinter` الكلاسيكي القديم لضمان عدم حدوث أي تغيير مفاجئ للمستخدمين الآخرين.



---

## 25. تعديل واجهة المورد والعميل ورقم الحساب المالي بالـ POS (يوليو 2026)

تم حل مشكلة رصيد الشركاء وعرض أرقام الحسابات المالية الخاصة بهم كالتالي:

### أ- جعل رصيد المورد/العميل ديناميكياً:
- تم تعديل شاشة اختيار الشريك [supplier_selection_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/supplier_selection_screen.dart) في تطبيق الـ Flutter.
- تم استبدال الكود الثابت للعلامة بحيث يفحص قيمة الرصيد `balance`:
  - إذا كان الرصيد موجباً (`balance >= 0`): يعرض النص **"مستحق له"** باللون الأخضر.
  - إذا كان الرصيد سالباً (`balance < 0`): يعرض النص **"مستحق عليه"** باللون الأحمر.

### ب- عرض رقم الحساب المالي [AccountCode] من شجرة الحسابات:
- **المشكلة:** كانت الواجهة تعرض معرف الحساب `AccountID` بدلاً من رقم الحساب المالي `AccountCode` عند فتح الواجهة لأول مرة (قبل البحث).
- **السبب:** الإجراء المخزن `sp_Partner_GetAll` لم يكن يدمج جدول شجرة الحسابات `ChartOfAccounts` ولا يرجع الحقل `AccountCode` في جملة التحديد `SELECT`؛ كما أن الـ Schema الخاص بـ `Partner` في FastAPI لم يكن يحتوي على حقل `AccountCode` لتمثيل وتمرير البيانات.
- **الحل:**
  1. تحديث الإجراء المخزن `[Sales].[sp_Partner_GetAll]` في ملف السكربت الموحد [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) ليدمج جدول `[Accounting].[ChartOfAccounts]` ويرجع `c.AccountCode`.
  2. تحديث الإجراء نفسه في ملف السكربت الفرعي [05_StoredProcedures_Partners.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/05_StoredProcedures_Partners.sql) لضمان اتساق السكربتات بجميع مجلدات المشروع.
  3. تحديث الـ API Schema بملف [partners.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/partners.py) لإدراج الحقول `AccountID` و `AccountCode` لكي يقوم السيرفر بإرجاعها إلى التطبيق بنجاح.


---

## 26. دمج عروض وسندات الشركاء بالواجهة الكلاسيكية للشاشة الرئيسية (يوليو 2026)

تم نقل شاشات عروض الشركاء وسندات الصرف والقبض إلى الواجهة الكلاسيكية الرئيسية في [home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart) لتسهيل إدارتها:
* **مجموعات البطاقات الجديدة بالشبكة (Classic Grid Layout):**
  1. **مجموعة المبيعات ونقاط البيع:** 
     - *فاتورة مبيعات جديدة* (`PosScreen(type: 'Sales')`)
     - *مبيعات العملاء - عروض الأسعار* (`PartnerOffersScreen(type: 'Sales')`)
  2. **مجموعة المشتريات:** 
     - *فاتورة مشتريات جديدة* (`PartnerSelectionScreen(type: 'Purchase')`)
     - *مشتريات الموردين - عروض الأسعار* (`PartnerOffersScreen(type: 'Purchases')`)
  3. **مجموعة الصندوق والمالية:** 
     - *تحصيل العملاء - سند قبض* (`ReceiptVoucherScreen`)
     - *دفع الموردين - سند صرف* (`PaymentVoucherScreen`)
  4. **مجموعة المخازن:** 
     - *جرد المخزون* (`StockTakeScreen`)
     - *إهلاك بضاعة* (`WastageScreen`)


---

## 27. إدارة المبيعات السريعة والمسجلة بنقاط البيع (يوليو 2026)

تم تحسين تدفق بدء فاتورة مبيعات جديدة ليتيح اختيار العميل أولاً (بين المبيعات السريعة كاش أو العملاء المسجلين):
* **توجيه شاشة المبيعات:** عند الضغط على "فاتورة مبيعات جديدة" بالشاشة الرئيسية، يتم توجيه الكاشير أولاً لشاشة اختيار الشريك `PartnerSelectionScreen(type: 'Sales')` عوضاً عن الدخول المباشر.
* **البطاقة السريعة للعميل العام (نقدي عام):** تم إضافة بطاقة ثابتة ومميزة باللون الأخضر الفاتح لـ **"نقدي عام"** في مقدمة قائمة العملاء (تظهر كأول عنصر دائماً).
* **دورة العمل المحسنة:**
  - **مبيعات سريعة (walk-in):** يضغط الكاشير على بطاقة "نقدي عام" مباشرة للدخول لشاشة الـ POS وبدء الفوترة مباشرة.
  - **مبيعات لعميل مسجل:** يبحث الكاشير عن اسم العميل أو هاتفه أو حسابه المالي بالأسفل ويختاره ليتم فتح الـ POS بالاسم المحدد للتسجيل المالي.


---

## 28. تسريع أداء شاشات نقاط البيع وتخفيض استهلاك المعالج والذاكرة (يوليو 2026)

تم تنفيذ باقة تحسينات للأداء للتخلص من أي ثقل أو تباطؤ (Lag) وتخفيض حرارة واستهلاك طاقة أجهزة الأندرويد الضعيفة (مثل Sunmi V2s) كالتالي:
* **تخزين كتالوج الأصناف بالذاكرة (Product Catalog Caching):**
  - تم إزالة الـ `FutureBuilder` المباشر الذي كان يعيد تحميل الأصناف وفك ترميز JSON لآلاف الأصناف عند كل رسم للواجهة.
  - تم إنشاء مصفوفة كاش بذاكرة الشاشة `_allProducts` وتحميل قائمة الأصناف وفرزها برمجياً لمرة واحدة فقط عند الدخول لشاشة الـ POS. أصبح رسم المنتجات يعتمد بالكامل على قراءة الذاكرة الفورية ($O(1)$) مما جعل التحرك والتصفح سلساً جداً وبدون استخدام للإنترنت أو الشبكة.
* **زر تحديث المنتجات اليدوي (Refresh Catalog Button):**
  - تم إضافة زر تحديث دائري مميز في ترويسة الكتالوج، يتيح للكاشير النقر عليه يدوياً لتحديث قائمة المنتجات والأسعار من السيرفر عند اللزوم (Force Refresh).
* **إدارة دورة حياة كاميرا الباركود (Mobile Scanner Controller Management):**
  - تم تعريف الـ `MobileScannerController` خارج البناء المستمر، وضمان عمل `dispose()` له فور إغلاق نافذة المسح لتحرير مستشعرات الكاميرا بالكامل وتوفير طاقة بطارية ومعالج الجهاز.
* **تخفيف المعالجة وفك الترميز (Optimized JSON Processing):**
  - بالاعتماد على معالجة الخلفية بـ Dio 5.4 (`BackgroundTransformer`) ونقل حلقات تصنيف وتجميع الأصناف لتتم مرة واحدة فقط عند استقبال البيانات، تم تحرير المسار الرسومي بالكامل (UI Thread) من أي عمليات جرد حسابية متكررة مما يوفر 60 إطاراً بالثانية (FPS) مستقرة.


---

## 29. نقل واجهة إجمالي ودفع الفواتير إلى نافذة منبثقة أسفل الشاشة (يوليو 2026)

تم إعادة تصميم طريقة إنهاء الفواتير للمبيعات والمشتريات على الهواتف لتصبح أكثر انسيابية وتوفر مساحة عرض أكبر لقائمة أصناف السلة:
* **شريط الإجمالي المضغوط (Compact Bottom Bar):** تم استبدال لوحة الدفع الثابتة الكبيرة بأسفل الشاشة بشريط مضغوط وأنيق يعرض فقط (الإجمالي الكلي بالدينار الكويتي) و(زر "إنهاء الطلب").
* **نافذة الدفع المنبثقة (Checkout Popup BottomSheet):** عند الضغط على "إنهاء الطلب":
  - تظهر نافذة منبثقة بتأثير حركي سلس من أسفل الشاشة.
  - تعرض النافذة الإجمالي بوضوح، مع خيارات تحديد نوع الفاتورة (نقدي / آجل).
  - عند اختيار "نقدي / كاش"، يظهر بشكل تفاعلي قائمة اختيار حساب الدفع / الصندوق.
  - عند الضغط على زر الدفع النهائي بالنافذة، يتم إغلاقها تلقائياً ثم استدعاء دالة الحفظ والطباعة فوراً.
* **التعميم الكامل:** تعمل هذه النافذة بشكل متوافق وتلقائي مع فواتير المبيعات وفواتير المشتريات على حد سواء، مع تلوين الأزرار والعمليات ديناميكياً لتطابق طبيعة الشاشة (أخضر للمبيعات، برتقالي للمشتريات).


---

## 30. إضافة دعم أحجام الورق الحراري (58 ملم و 80 ملم) لطباعة الفواتير (يوليو 2026)

تم دعم ميزة اختيار حجم ورق الطباعة الحراري وتعديل أطوال الخطوط الفاصلة والمحتوى تلقائياً:
* **تخزين الإعداد محلياً (Paper Size Preference):**
  - تم إضافة الحقل `_paperSize` وقيمته الافتراضية `80`.
  - يتم قراءة الإعداد محلياً من الذاكرة (`printer_paper_size`) وتحديث قيمته فور الحفظ.
* **المرونة وتكامل الفواصل (Adaptive Separators):**
  - تم تعريف خطوط فاصلة ديناميكية `_separator` و `_dashedSeparator` تتغير تلقائياً حسب حجم الورق المحدد:
    * **80 ملم (Desktop/Standard):** يعطي فاصل بـ 48 حرفاً (`================================================`).
    * **58 ملم (Mobile/Sunmi):** يعطي فاصل بـ 32 حرفاً (`================================`).
* **شاشة إعدادات الطابعة (Printer Settings Screen):**
  - تم إضافة حقل اختيار منسدل (Dropdown) لاختيار حجم الورق (58 ملم أو 80 ملم) أسفل خيار تحديد نوع الاتصال.
  - يتم تحميل الخيار وحفظه وتطبيقه مباشرة على الطباعة الحرارية المتصلة بالشبكة أو البلوتوث.


---

## 31. تنفيذ ميزة طلبات الزبائن المؤقتة والتوصيل بنقاط البيع (يوليو 2026)

تم تطبيق واجهة ودورة عمل متكاملة لحفظ طلبات الزبائن المؤقتة وتفاصيل التوصيل:
* **التخزين وقاعدة البيانات (SQL Database):**
  - تم إنشاء جدول مستقل `Sales.TempOrderInfo` لتخزين معلومات التوصيل والزبون المؤقت مع ربط `InvID` كـ `UNIQUE FOREIGN KEY` لحمايتها وتجنب تعديل جدول `InvoiceHeader` الأساسي.
  - تم تحديث الإجراء المخزن `sp_Invoice_Save_XML` لإضافة المعاملات الجديدة بقيم افتراضية `NULL` لضمان التوافق المطلق، وحفظ البيانات بالجدول الجديد تحت نفس الـ Transaction بنهج `XACT_STATE` الآمن.
* **الخادم الخلفي (FastAPI Backend):**
  - تم تحديث مخطط `InvoiceCreate` في `app/schemas/invoices.py` لإضافة المعاملات الجديدة اختيارياً.
  - تم تحديث ملفات `db_procedures.py` و`invoice_service.py` لتمرير المعطيات إلى الإجراء المخزن.
* **تطبيق الموبايل (Flutter App):**
  - تم إضافة خيار **نمط عمل العميل النقدي العام** في شاشة الإعدادات `printer_settings_screen.dart` لحفظ التفضيل محلياً بـ `SharedPreferences` (البيع المباشر الفوري أو طلب لزبون مؤقت وتوصيل).
  - تم إنشاء شاشة `TemporaryOrderScreen` لجمع (الاسم، الهاتف، العنوان، تاريخ التوصيل، وقت التسليم، والملاحظات) مع توفير خيار للتخطي والمتابعة المباشرة.
  - تم تحديث `supplier_selection_screen.dart` لتوجيه المستخدم للشاشة الجديدة عند النقر على "نقدي عام" وبشرط تفعيل الخيار من الإعدادات.
  - تم تحديث `printer_service.dart` لطباعة تفاصيل الزبون والتوصيل ديناميكياً على الفواتير الحرارية (لـ Sunmi والشبكة).


---

## 32. تصميم الفاتورة الجديد وفصل التنسيق ودعم طباعة الشعار (يوليو 2026)

تم تحسين وتسهيل صيانة كود الطباعة عبر إدخال كلاس تصميم فواتير مخصص وإدماج طباعة الشعارات:
* **فصل التنسيق وتطوير ReceiptDesigner:**
  - تم إنشاء كلاس مستقل `ReceiptDesigner` في `lib/services/receipt_designer.dart` ليحوي كامل منطق تنسيق وحساب المحاذاة والخطوط الفاصلة متأقلمة مع حجم الورقة المحددة (58 ملم أو 80 ملم).
  - تم تقليص حجم ملف `printer_service.dart` بأكثر من 300 سطر وتفويض طباعة الفواتير بشكل كامل إلى الكلاس الجديد.
* **دعم طباعة الشعار (Company Logo) تكيفياً:**
  - **طابعات Sunmi:** قراءة الشعار الـ Base64 من إعدادات الشركة وفك تشفيره وطباعته بالمنتصف عبر `SunmiPrinter.printImage`.
  - **طابعات الشبكة IP:** استخدام خوارزمية ذكية مدمجة لتحويل وفك تشفير وتحجيم الشعار باستخدام `dart:ui` والـ Canvas وإنتاج الأوامر النقطية الناتجة المتوافقة مع بروتوكول `ESC/POS` بأمر `GS v 0` ليعمل على كافة أجهزة الطباعة المكتبية بنجاح ودون مكاتب إضافية.
  - تم تطبيق طباعة الشعار على الفواتير، وسندات المقبوضات والمدفوعات العامة، وملخص إغلاق الوردية وكافة المطبوعات.


---

## 33. إزالة نمط عروض الشركاء الجديد والصفحات التابعة له نهائياً (يوليو 2026)

بناءً على طلب المستخدم، تم إيقاف وإلغاء ميزة نمط عروض الشركاء الجديد كلياً من الكود والواجهات:
* **حذف خيارات التخصيص والواجهات:**
  - تعديل شاشة الإعدادات العامة `settings_screen.dart` لإلغاء قسم "تخصيص الواجهة" بالكامل ليعود التطبيق إلى استخدام النمط الكلاسيكي الشبكي بشكل دائم ومستقر.
  - إزالة خيارات وتوابع تخزين `pref_home_layout` وتطهير الكود منها.
* **تنظيف الشاشة الرئيسية وحذف الملفات:**
  - تعديل الشاشة الرئيسية `home_screen.dart` لإلغاء دالة بناء واجهة عروض الشركاء `_buildPartnersOffersLayout` ودالة البطاقات المتوهجة التابعة لها.
  - إزالة أزرار عروض الأسعار النشطة للعملاء والموردين من الشبكة الكلاسيكية لعدم الحاجة إليها.
  - حذف الملف البرمجي بالكامل من النظام: `lib/screens/partner_offers_screen.dart`.


---

## 33. إزالة نمط عروض الشركاء الجديد والصفحات التابعة له مع الحفاظ على بطاقات عروض الأسعار بالوضع الكلاسيكي (يوليو 2026)

بناءً على طلب المستخدم، تم إيقاف وإلغاء ميزة نمط عروض الشركاء الجديد كلياً مع استعادة بطاقات العروض في النمط الكلاسيكي:
* **تحديث شاشة الإعدادات العامة:**
  - تعديل شاشة الإعدادات العامة `settings_screen.dart` لإلغاء قسم "تخصيص الواجهة" بالكامل ليعود التطبيق إلى استخدام النمط الكلاسيكي الشبكي بشكل دائم ومستقر.
* **تنظيف الشاشة الرئيسية واستعادة شاشة العروض:**
  - تعديل الشاشة الرئيسية `home_screen.dart` لإلغاء دالة بناء واجهة عروض الشركاء `_buildPartnersOffersLayout` ودالة البطاقات المتوهجة التابعة لها.
  - إبقاء وإعادة بطاقتي "مبيعات عروض العملاء" و"مشتريات عروض الموردين" داخل واجهة الشبكة الكلاسيكية لتعمل بصورة طبيعية.
  - استعادة ملف الشاشة [partner_offers_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_offers_screen.dart) لضمان عدم وجود أخطاء في مسارات البطاقات.


---

## 34. إضافة قسم لتخصيص معروضات الصفحة الرئيسية في شاشة الإعدادات العامة (يوليو 2026)

تم تمكين المستخدم من اختيار وتخصيص البطاقات والاختصارات التي تظهر في الصفحة الرئيسية بالتطبيق:
* **تخزين وتعديل التفضيلات:**
  - تعديل شاشة الإعدادات العامة `settings_screen.dart` لإضافة قسم جديد "تخصيص معروضات الصفحة الرئيسية" ويحتوي على مفاتيح تبديل (`SwitchListTile`) لكل بطاقة من بطاقات المظهر الكلاسيكي الثمانية.
  - يتم حفظ وتخزين التفضيلات مباشرة في الذاكرة المحلية `SharedPreferences` باستخدام مفاتيح `show_new_invoice`, `show_new_purchase`, `show_customer_sales`, `show_supplier_purchases`, `show_customer_receipts`, `show_supplier_payments`, `show_stocktake`, `show_wastage` بقيمة افتراضية `true`.
* **فلترة الصفحة الرئيسية ديناميكياً:**
  - تعديل الشاشة الرئيسية `home_screen.dart` لتحميل التفضيلات ديناميكياً داخل دالة `_loadHomeLayout()`.
  - تطبيق الفلترة البرمجية في `_buildClassicLayout()` لبناء مصفوفة البطاقات بشكل ديناميكي كامل.
  - إظهار رسالة تحذيرية منسقة في حال قام المستخدم بتعطيل ظهور كافة البطاقات لإعلامه بالذهاب إلى الإعدادات العامة وتفعيل بطاقة واحدة على الأقل.


---

## 35. إعادة طباعة تفاصيل الزبون المؤقت والشحن في تقرير الفواتير اليومية (يوليو 2026)

تم تعديل كود الخادم والتطبيق لإتاحة إعادة طباعة بيانات الزبون المؤقت والتوصيل عند معاينة أو إعادة طباعة الفاتورة من تقرير اليومية:
* **الإجراء المخزن المحدث:**
  - تعديل الإجراء المخزن `[Sales].[sp_Invoice_GetByID]` ليتضمن عملية ربط يساري `LEFT JOIN` مع جدول `[Sales].[TempOrderInfo]` لاستخراج حقول `CustomerName`, `Phone`, `Address`, `DeliveryDate`, `DeliveryTime` كأعمدة مستقلة في المخرجات في حال توفرها.
* **تحديث تطبيق الهاتف (Flutter Application):**
  - تعديل دالة إعادة الطباعة `_reprintInvoice()` في [daily_invoices_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_invoices_screen.dart) لتأمين خريطة البيانات `printData` بالمتغيرات المستلمة من السيرفر كحقول مؤقتة (`temp_customer_name`, `temp_phone`, `temp_address`, `temp_delivery_date`, `temp_delivery_time`).
  - في حال لم تتوفر هذه البيانات، يتابع البرنامج الطباعة العادية دون تغيير.


---

## 36. تعميم إدخال موعد وبيانات التوصيل لجميع العملاء وتكاملها مع عروض مبيعات الشركاء (يوليو 2026)

تم تعميم شاشة تفاصيل وموعد التوصيل لتغطي كافة العملاء وتتكامل مع عروض مبيعات العملاء:
* **تعديل التطبيق المحمول (Flutter Application):**
  - تعديل [supplier_selection_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/supplier_selection_screen.dart) لتعميم التوجيه إلى شاشة التوصيل `TemporaryOrderScreen` عند اختيار أي عميل (وليس فقط الزبون النقدي العام) عند تفعيل خيار `temp_order` من الإعدادات.
  - تعديل [temp_order_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/temp_order_screen.dart) لملء وتعبئة الاسم والهاتف وعنوان التوصيل ديناميكياً ببيانات العميل المختار، وجعل خيارات التخطي والتسميات مرنة وتكيفية.
  - تعديل [partner_offers_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_offers_screen.dart) لتوجيه المستخدم لشاشة التوصيل قبل فتح شاشة الفوترة.
  - تعديل [partner_billing_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_billing_screen.dart) لاستلام حقول تفاصيل الشحن والتوصيل وإضافتها إلى حمولة البيانات المرسلة للسيرفر (`payload`) وبيانات الطباعة للمشترين.


---

## 37. إخفاء تفاصيل الزبون المؤقت للعملاء العاديين وتلقائية حفظ الاسم (يوليو 2026)

تم تخصيص شاشة التوصيل لتعرض فقط خيارات الجدولة للعملاء المسجلين، مع تعيين اسم العميل الفعلي تلقائياً في قاعدة البيانات:
* **تصفية بطاقة الزبون المؤقت برمجياً:**
  - تعديل [temp_order_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/temp_order_screen.dart) ليعرف ما إذا كان العميل نقدي عام (`نقدي عام` أو `سند مباشر` أو معرف الشريك فارغ).
  - إذا كان العميل مسجلاً (وليس نقدي عام)، يتم إخفاء بطاقة *"معلومات الزبون المؤقت"* (التي تسأل عن الاسم والهاتف والعنوان) تلقائياً، والاحتفاظ ببطاقة *"موعد التسليم والملاحظات"* فقط لتحديد تاريخ ووقت الشحن.
* **التعيين التلقائي للاسم الفعلي:**
  - في حال كان العميل مسجلاً، تقوم دالة `_proceedToPOS` بتعيين اسم العميل، هاتفه، وعنوانه المسجلين تلقائياً وتمريرهم كمعاملات توصيل لشاشة البيع/عروض الشركاء.
  - يضمن هذا التعديل حفظ وتخزين اسم العميل الفعلي في عمود `CustomerName` ضمن جدول `[Sales].[TempOrderInfo]` في قاعدة البيانات فور حفظ الفاتورة.


---

## 38. إضافة شاشة الطلبات اليومية وجدولة التوصيل في القائمة الجانبية والصلاحيات (يوليو 2026)

تم إدخال واجهة مستخدم متكاملة على نظام سطح المكتب (WPF / VB.NET) لمتابعة وتسيير طلبات التوصيل اليومية وجدولة أوقات الشحن:
* **واجهات وتصميم العرض (WPF Views):**
  - إنشاء صفحة المستخدم [DailyOrdersPage](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/DailyOrdersPage.xaml) لتنسيق وعرض الطلبات اليومية على شكل كروت (Cards) بطريقة الـ Expander القابل للطي والفرد مع أنميشن انسيابي سلس.
  - **رأس الكارت (Header):** يعرض رقم الهاتف، ومبلغ الطلب الإجمالي، وميعاد التوصيل، وحالة الفاتورة (مسددة/آجلة) ملونة، وعنوان الشحن.
  - **تفاصيل الكارت (Details):** تحتوي على قائمة الأصناف والكميات المطلوبة، واسم المستلم، والملاحظات، وزر لعرض تفاصيل الفاتورة.
  - **تصنيف الأوقات الفائتة:** كروت الطلبات التي مضى وقت تسليمها عن التوقيت الحالي للنظام يتم تلوينها تلقائياً بلون مختلف مميز (رمادي داكن أو أحمر فاتح منبه) للدلالة على فوات وقت تسليمها.
  - **صندوق إدخال التاريخ:** تطبيق صندوق نصوص TextBox منسق بستايل `ModernTextBoxStyle` المعتمد في بقية صفحات المشروع مع تلميح مائي "يوم/شهر/سنة" وربطه بالتحقق البرمجي التلقائي.
* **التحكم والمنطق وقاموس الصلاحيات (Sidebar & Permissions):**
  - تعديل [DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb) لإضافة بند "الطلبات اليومية" برمز شاحنة التوصيل `🚚` في قائمة الـ Sidebar وتفعيل التوجيه لصفحة `DailyOrdersPage` عند التنقل.
  - تعديل [UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb) بإضافة الصلاحية `"DailyOrders"` باسم "الطلبات اليومية" ضمن القاموس البرمجي `AvailableForms` لتمكين إدارتها وتخصيصها لمختلف الأدوار والمسؤولين.

* **تطوير الـ API ومسارات البيانات (FastAPI Backend):**
  - إضافة الثابت `TEMPORDER_GETDAILYDELIVERIES` في [db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py) لربط استدعاء الإجراء المخزن.
  - إضافة دالة `get_daily_orders` في [invoice_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/invoice_service.py) لتعبئة رؤوس الطلبات والتفاصيل التفصيلية للأصناف المجدولة.
  - إضافة مسار الـ API الموثق `GET /invoices/daily-orders` في [invoices.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/invoices.py).
* **شاشة وتجهيزات تطبيق الموبايل (Flutter App):**
  - إنشاء الشاشة الكاملة [daily_orders_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_orders_screen.dart) لعرض الطلبات اليومية في شكل كروت ExpansionTile مطوية، مع إبراز وتلوين المواعيد الفائتة باللون الأحمر/الوردي للتنبيه، وزر مدمج لإعادة طباعة الإيصال الحراري.
  - تعديل [api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart) لإضافة دالة جلب الطلبات اليومية.
  - تعديل [settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart) لإضافة خيار التخصيص وإظهار/إخفاء بطاقة الطلبات بالصفحة الرئيسية.
  - تعديل [home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart) لعرض الاختصار الجديد بالصفحة الرئيسية كبطاقة أرجوانية مميزة وأيقونة شاحنة التوصيل `Icons.local_shipping`.
  - إضافة الترجمات ومفاتيح التعريب كاملة بملف التوطين [app_localizations.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/core/localization/app_localizations.dart).


## 39. تحسين الواجهات المتجاوبة للتطبيق على شاشات التابلت والأجهزة اللوحية (يوليو 2026)

تم إجراء مراجعة شاملة لجميع واجهات وشاشات تطبيق الموبايل (Flutter) لضمان تفاعليتها وتجاوبها التام (Adaptive / Responsive Design) مع مقاسات الشاشات اللوحية (Tablets & iPads) مقارنة بشاشات الهواتف الذكية الصغيرة، وتجنب التمدد المفرط للنصوص والحقول:

* **إضافة حاويات الاحتواء والتموضع الموسط (Constrained Layouts):**
  - **شاشة الطلبات اليومية للتوصيل ([daily_orders_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_orders_screen.dart)):** تغليف الواجهة بـ `ConstrainedBox` بحد أقصى للعرض `800` بكسل موسطاً في منتصف الشاشة.
  - **شاشة الإعدادات العامة ([settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart)):** تقييد عرض قائمة الإعدادات بحد أقصى `700` بكسل موسطاً.
  - **شاشات سندات الصرف والقبض للشركاء ([payment_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/payment_voucher_screen.dart)، [receipt_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/receipt_voucher_screen.dart)):** تغليف الجسم الرئيسي بـ `ConstrainedBox` بعرض أقصى `800` بكسل.
  - **شاشات السندات العامة ([general_payment_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_payment_voucher_screen.dart)، [general_receipt_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_receipt_voucher_screen.dart)):** تغليف نموذج الإدخال بـ `ConstrainedBox` بحد أقصى للعرض `700` بكسل موسطاً.
  - **شاشات تقرير الفواتير والسندات اليومية ([daily_invoices_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_invoices_screen.dart)):** تقييد عرض التقارير والإجماليات بحد أقصى `850` بكسل موسطاً.
  - **شاشات جرد المخازن وإهلاك البضاعة ([stocktake_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/stocktake_screen.dart)، [wastage_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/wastage_screen.dart)):** تغليف جداول وعمليات الجرد بـ `ConstrainedBox` بحد أقصى للعرض `800` بكسل.
* **آلية التجاوب:** تتمدد الواجهات تلقائياً لتملأ الشاشة بالكامل (Edge-to-Edge) على شاشات الهواتف المحمولة وتتوسط بشكل عائم ومريح جداً للقراءة والضغط على الشاشات الكبيرة واللوحية.

---

## 40. حل مشكلة ترحيل فواتير المبيعات بشجرة الحسابات وتصحيح تهيئة حسابات الإيرادات (يوليو 2026)

تم حل مشكلة الفشل في ترحيل الفواتير (`IsPosted = 1`) نتيجة تعذر إدخال قيمة فارغة `NULL` في حقل `AccountID` بجدول قيود اليومية المحاسبية:
*   **سبب المشكلة:** كان الـ Trigger المحاسبي يبحث عن حساب إيرادات المبيعات الافتراضي للفرع `41` بشرط أن يكون حساب حركة نشط (`IsTransactional = 1`). وبسبب خطأ في تهيئة قاعدة البيانات الجديدة، أُدخلت الحسابات الفرعية `411` (إيرادات المبيعات) و `412` (إيرادات أخرى) بقيمة `IsTransactional = 0` (حساب رئيسي غير نشط)، مما تسبب في إرجاع القيمة فارغة وفشل الترحيل بالكامل.
*   **التعديل المنجز:**
    *   تعديل السكربت الرئيسي لقاعدة البيانات [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) لتهيئة الحسابات `411` و `412` بقيمة `IsTransactional = 1` بشكل دائم.
    *   تنفيذ جمل تحديث مباشرة على قاعدة البيانات النشطة `WashaDB` لتنشيط الحسابات `411` و `412` و `1201` وتصحيح شجرة الحسابات الحالية.

---

## 41. ميزة الفوكس والانتقال التلقائي لخانة الكمية عند اختيار الصنف بفاتورتي المبيعات والمشتريات (WPF) (يوليو 2026)

تم تحسين سرعة وسلاسة إدخال البيانات بجدول الأصناف في شاشتي فواتير المبيعات والمشتريات عن طريق تفعيل انتقال تلقائي وتظليل فوري لخانة الكمية عند تحديد الصنف:
*   **فاتورة المبيعات ([SalesInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml)):**
    *   ربط حدث `SelectionChanged` للـ ComboBox الخاص باختيار الصنف بـ `ProductComboBox_SelectionChanged`.
    *   إنشاء معالج الحدث في كود الخلفية للتحقق من تفاعل المستخدم الفعلي ثم تفعيل التركيز التلقائي لعمود الكمية وتظليل القيمة بالكامل لتسهيل وتعديل الكمية مباشرة بدون استخدام الفأرة.
    *   تبسيط معالج `DropDownClosed` وإلغاء تداخل التركيز التلقائي منه لمنع حدوث قفز مكرر للمؤشر.
*   **فاتورة المشتريات ([PurchaseInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml)):**
    *   تطبيق نفس المنطق التفاعلي البرمجي تماماً لحدث `SelectionChanged` للـ ComboBox لنقل الفوكس وتظليل خانة الكمية في جدول المشتريات بالتزامن.

---

## 42. حل تعارض خيارات التشغيل وتصحيح خطأ 10022 لخادم الـ API على نظام Windows (يوليو 2026)

تم تصحيح مشكلة فشل تشغيل خادم الـ API بظهور خطأ المقابس `WinError 10022` (Invalid argument) عند استدعاء uvicorn على نظام تشغيل ويندوز:
*   **سبب المشكلة:** كان سكربت التشغيل يعتمد على تشغيل خادم uvicorn بتمرير معاملين متعارضين وهما `--reload` (المطورين) و `--workers 4` (الإنتاج). في بيئة ويندوز، تحاول بايثون مشاركة ونسخ نفس المقبس عبر العمليات المتعددة (Socket Duplication under spawn start method) وهو ما يرفضه نظام التشغيل ويؤدي لتعطل تشغيل السيرفر.
*   **التعديل المنجز:**
    *   تحديث ملفي التشغيل [Run.bat](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/Run.bat) و [start_server.bat](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/start_server.bat) بإزالة المعامل المتعارض والمسبب للخطأ `--workers 4` ليعمل الخادم بـ Worker افتراضي واحد مدعوم بالكامل على نظام ويندوز.


---

## 43. نظام الوصفات والتصنيع الشامل ومتعدد المستويات (Multi-Level Recipe & Manufacturing System) (يوليو 2026)

تم تصميم وتطوير نظام تصنيع ووصفات منتجات متعدد المستويات (Raw Materials -> Semi-Finished -> Finished Manufactured Products) لحساب تكلفة المخزون بدقة متناهية ودون إجهاد أداء كاشير الـ POS:

### 🛠️ 1. مستوى قواعد البيانات (SQL Server - `SQLVegtablity.sql`):
* **جداول الوصفات:**
  - إنشاء جدول رأس الوصفة `[Inventory].[Recipes]` وجدول التفاصيل `[Inventory].[RecipeDetails]`.
* **الأعمدة الجديدة والحماية:**
  - إضافة عمود `ProductType INT DEFAULT 1` لجدول المنتجات `[Inventory].[Products]` لتحديد نوع المنتج (0: مادة خام، 1: صنف عادي، 2: منتج مصنع، 3: منتج وسيط).
  - إضافة عمود `ProductionMode BIT DEFAULT 0` لجدول إعدادات الشركة `[Settings].[CompanySettings]`.
* **التريجر الشامل `[Sales].[trg_Invoice_Post]`:**
  - يدعم النمط القياسي `ProductionMode = 0` والنمط المصنع `ProductionMode = 1`.
  - تحويل صريح للكميات `CAST(TargetQty AS DECIMAL(18, 4))` لتوحيد أنواع البيانات ومنع خطأ `Msg 240`.
  - تفكيك وإعادة تجميع تكراري متناظر للترحيل وإلغاء الترحيل (Posting & Unposting Symmetry).
* **إجراء التحديث المتسلسل للتكاليف `[Inventory].[sp_Update_Manufactured_Costs]`:**
  - يعمل بتسلسل تصاعدي (Bottom-Up) حتى 5 مستويات تداخل لتحديث تكاليف المنتجات الوسيطة والمنتجات النهائية تلقائياً فور شراء مادة خام جديدة أو حفظ وصفة.
* **فهارس منع القفول المتبادلة (Deadlock Prevention Indexes):**
  - إنشاء فهارس `IX_ProductStock_ProductID_WarehouseID`, `IX_RecipeDetails_RecipeID_Ingredient`, `IX_Recipes_ProductID`, `IX_InvoiceDetails_InvID_ProductID`.
* **إجراءات فلترة أصناف الفواتير (حسْب وضع التصنيع `ProductionMode`):**
  - `[Inventory].[sp_Product_GetForPurchase]`: جلب المواد الخام والأصناف العادية واستثناء الأصناف المصنعة عند تفعيل `ProductionMode`.
  - `[Inventory].[sp_Product_GetForSales]`: جلب الأصناف المباعة والمصنعة واستثناء المواد الخام عند تفعيل `ProductionMode`.
* **إجراءات الوصفات المخزنة:**
  - `sp_Recipe_GetAll`, `sp_Recipe_GetByProduct`, `sp_Recipe_Save_XML`, `sp_Recipe_Delete`.
* **إجراءات إعدادات الشركة:**
  - تحديث `sp_CompanySettings_Get` و `sp_CompanySettings_Save` بقيم افتراضية لجميع المعاملات الاختيارية لضمان سلامة الاستدعاءات القديمة 100%.

---

### 💻 2. تطبيق الـ Desktop (WPF VB.NET - `Vegtablity`):
* **ثوابت الإجراءات المخزنة ([StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb)):**
  - إضافة كافة ثوابت الوصفات والفلترة `SP_RECIPE_*` و `SP_PRODUCT_GETFOR*`.
* **تحديث النماذج والخدمات:**
  - تحديث [CompanyInfo.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/CompanyInfo.vb) وتحديث [CompanySettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/CompanySettingsViewModel.vb) و [CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml) لإضافة خيار زر التفعيل التفاعلي لـ `ProductionMode`.
  - تحديث [Product.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/Product.vb) بإضافة `ProductType` و `ProductTypeName`.
  - تحديث [ProductService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/ProductService.vb) بإضافة `GetProductsForPurchase` و `GetProductsForSales`.
  - تحديث [InventoryViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/InventoryViewModel.vb) و [InventoryPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/InventoryPage.xaml) لإضافة اختيار وعرض نوع المنتج شرطياً حسْب `ProductionMode`.
  - إنشاء [Recipe.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/Recipe.vb) و [RecipeService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/RecipeService.vb) لإدارة بيانات الوصفات بالـ Dapper والـ XML.
  - إنشاء واجهة [RecipePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml)، [RecipePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml.vb) و [RecipeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/RecipeViewModel.vb) مع حساب التكلفة الدقيقة حياً وتحديث المخزون.
  - تحديث [UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb) لإضافة صلاحية `"Recipes"` ("وصفات المنتجات") شرطياً بحسب `ProductionMode`.
  - تحديث [DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb) لإظهار بند **"وصفات المنتجات"** `📜` تحت قائمة **إدارة المخزون** بالشريط الجانبي شرطياً بحسب `ProductionMode`.
  - تسجيل كافة الملفات بملف المشروع [Vegtablity.vbproj](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Vegtablity.vbproj).

---

### 🐍 3. خادم الـ API (FastAPI Backend - `VegtablityApi`):
* **تعاريف الإجراءات ([db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py)):** إضافة ثوابت إجراءات الوصفات والفلترة.
* **الخدمات والراوتر:**
  - إنشاء [recipe_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/recipe_service.py) لمعالجة الـ XML والاستدلالات.
  - إنشاء [recipes.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/recipes.py) بجميع نقاط الـ API (`GET /recipes/`, `GET /recipes/{id}`, `POST /recipes/`, `DELETE /recipes/{id}`).
  - تسجيل الـ Router في [main.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/main.py).

---

### 📱 4. تطبيق الموبايل (Flutter Client - `Vegtablity_App`):
* **النموذج ومزود الحالة:**
  - إنشاء [recipe_model.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/recipe_model.dart) لتمثيل `RecipeHeader` و `RecipeDetailItem`.
  - إنشاء [recipe_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/recipe_provider.dart) لاستدعاء الـ API عبر Dio.
  - تسجيل `RecipeProvider` في [main.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/main.dart).
* **شاشة العرض:**
  - إنشاء [recipe_management_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/recipe_management_screen.dart) لاستعراض الوصفات وعرض تفاصيل مكوناتها عبر نافذة Bottom Sheet تفاعلية.


---

## 44. التوثيق النهائي لتطوير وتحسينات شاشة الوصفات وتصنيع المخزون (Recipe & Manufacturing Enhancements) (يوليو 2026)

تم إنجاز التوثيق الكامل والتحديثات الهيكلية لشاشة الوصفات والتصنيع متعدد المستويات لضمان دقة التكاليف وسلاسة تجربة المستخدم:

### 🛠️ 1. مستوى قاعدة البيانات والإجراءات المخزنة (SQL Server - `SQLVegtablity.sql`):
* **الإجراء المخزن الجديد `[Inventory].[sp_Product_GetForRecipeTarget]`:**
  - يستقبل المعامل الاختياري `@WarehouseID INT = NULL`.
  - يستجلب حصرياً المنتجات المصنعة (ProductType = 2) والمنتجات الوسيطة (ProductType = 3) التي ليس لها وصفة مسجلة سابقاً في جدول `[Inventory].[Recipes]` (`NOT EXISTS`) مع توليد التراجع لـ (1, 2, 3) غير المسجلة بالوصفات، لاستبعاد المنتجات ذات الوصفات المسجلة سابقاً والمواد الخام من قائمة اختيار إضافة وصفة جديدة.
* **الإجراء المخزن الجديد `[Inventory].[sp_Product_GetForRecipeIngredients]`:**
  - يستقبل المعامل الاختياري `@WarehouseID INT = NULL`.
  - يجلب الأصناف ذات الأنواع (0: مادة خام، 1: قياسي، 3: شبه مصنع).
  - يحسب تكلفة `PurchasePrice` المرجحة حصرياً من جدول `[Inventory].[ProductStock]` للمستودع المحدد (`PS.AvgCostPrice`)، وفي حال عدم تحديد مستودع يجلب أقل سعر تكلفة متاح بين المستودعات (`MIN(AvgCostPrice) WHERE AvgCostPrice > 0`) مع التراجع التلقائي لـ 0 عند انعدام التكلفة.
* **تحديث الإجراء `[Inventory].[sp_Recipe_Save_XML]`:**
  - استقبال البرامتر الاختياري `@WarehouseID INT = NULL`.
  - بعد نجاح حفظ التفاصيل وحساب التكلفة الكلية للوصفة (`@RecipeTotalCost`)، يتم فحص وجود المنتج المصنع في جدول `ProductStock`:
    - إن كان جديداً: يُدرج تلقائياً برصيد كمية صفر `CurrentQty = 0` وتكلفة `AvgCostPrice = @RecipeTotalCost`.
    - إن كان موجوداً: تُحدث تكلفته المرجحة بـ `@RecipeTotalCost`.
  - استدعاء التحديث المتسلسل `sp_Update_Manufactured_Costs` ممرراً `@WarehouseID`.
* **تحديث الإجراء `[Inventory].[sp_Recipe_GetByProduct]`:**
  - جلب بيانات رأس الوصفة ومكوناتها بالربط المباشر مع `@WarehouseID` لإرجاع التكلفة الدقيقة الخاصة بالمستودع المحدد بدلاً من إظهار أقل سعر تكلفة عبر المخازن بالخطأ في الـ UI.

---

### 💻 2. تطبيق الـ Desktop (WPF VB.NET - `Vegtablity`):
* **فهرس الإجراءات والثوابت ([StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb)):**
  - تسجيل الثابت `SP_PRODUCT_GETFORRECIPEINGREDIENTS`.
* **خدمة الأصناف والوصفات ([ProductService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/ProductService.vb) & [RecipeService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/RecipeService.vb)):**
  - إضافة دالة `GetProductsForRecipeIngredients(Optional warehouseID As Integer? = Nothing)`.
  - تحديث `SaveRecipe` و `GetRecipeByProduct` لتمرير البرامتر `@WarehouseID`.
* **ربط المستودع برأس الوصفة ([RecipePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml) & [RecipeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/RecipeViewModel.vb)):**
  - إضافة قائمة اختيار المستودع `Warehouses` برأس الوصفة.
  - عند اختيار أو تغيير المستودع `SelectedWarehouseID` يتم تلقائياً:
    1. إعادة جلب أسعار تكلفة المواد الخام الخاصة بهذا المستودع عبر `GetProductsForRecipeIngredients`.
    2. إعادة تحميل تفاصيل الوصفة المفتوحة وتحديث التكلفة المعروضة في الـ UI للتطابق 100% مع الـ PDF وقاعدة البيانات.
* **التحكم بالتنقل بخلية الباركود ([RecipePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml.vb)):**
  - عند الضغط على Enter في خلية الباركود: يتم الانتقال لخلية الكمية **فقط في حال مطابقة العثور على الصنف**، وإلا يظل التركيز في خلية الباركود ويُظلل النص لتسهيل تعديله.
* **إشعار الحفظ المنزلق (Snackbar Notification):**
  - إضافة عنصر `SnackbarBorder` بأسفل الصفحة برسم أنيق وربطه بحدث `RequestSnackbar` لعرض إشعار الحفظ نجاحاً لمدة 3 ثوانٍ واختفائه تلقائياً دون تعطيل شاشات النظام.
* **التنظيف التلقائي قبل الحفظ:**
  - تصفية وحذف الصفوف غير المكتملة تلقائياً قبل تنفيذ عملية الحفظ (الصفوف بدون صنف، أو بدون باركود/اسم، أو بكمية أقل من أو تساوي 0).
* **تصدير التقارير ([ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb)):**
  - إضافة دالتي `ExportRecipeToPdf` و `ExportRecipeToCsv` وتزويدهما بالبيانات الكاملة عبر `sp_Recipe_GetByProduct` لطباعة وتصدير جميع أعمدة الوصفة (الباركود، الاسم، الوحدة، الكمية، تكلفة الوحدة، التكلفة الإجمالية) بهيكل احترافي كلياً.

---

### 🐍 3. خادم الـ API (FastAPI Backend - `VegtablityApi`):
* **فهرس الإجراءات ([db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py)):**
  - إضافة `PRODUCT_GET_FOR_RECIPE_INGREDIENTS = "EXEC [Inventory].[sp_Product_GetForRecipeIngredients] @WarehouseID=?"`.
  - تحديث `RECIPE_SAVE_XML` لتمرير البرامتر `@WarehouseID`.
* **مسارات المنتجات والفلترة ([product_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/product_service.py) & [products.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/products.py)):**
  - إضافة مسارات الـ API: `GET /products/for-purchase` و `GET /products/for-sales` و `GET /products/for-recipe-ingredients`.
* **خدمة الوصفات ([recipe_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/recipe_service.py) & [recipes.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/recipes.py)):**
  - استقبال وتمرير `WarehouseID` في استدعاءات جلب وحفظ الوصفات لتشغيل التحديث المتسلسل للتكلفة بنجاح.

---

### 📱 4. تطبيق الموبايل (Flutter Client - `Vegtablity_App`):
* **خدمة الـ API ([api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart)):**
  - إضافة استدعاءات `getProductsForPurchase`, `getProductsForSales`, `getProductsForRecipeIngredients`, `getAllRecipes`, `getRecipeByProduct`, `saveRecipe`, `deleteRecipe`.
* **تصميم الإيصالات الحرارية ([receipt_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/receipt_designer.dart)):**
  - إضافة دالة `printRecipeReceipt` لطباعة بطاقات الوصفات حرارياً على طابعات Sunmi وطابعات ESC/POS.
* **مزود حالة الوصفات ([recipe_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/recipe_provider.dart)):**
  - دعم جلب وحفظ الوصفات ومكوناتها ممررة بـ `warehouseId` (المستودع المختار عند بداية الوردية) والتنظيف التلقائي للكونات الفارغة قبل التمرير.
* **واجهة إدارة الوصفات ([recipe_management_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/recipe_management_screen.dart)):**
  - الاعتماد التلقائي على المستودع المحدد في بداية الوردية من الـ `SharedPreferences`.
  - إلغاء زر إضافة + العلوي وإلغاء قلم التعديل من الكروت لتوفير المساحة، والاكتفاء بالضغط المباشر على الكارت أو الزر العائم (FAB).
  - مسح باركود الكاميرا المتقدم لمنتجات التصنيع (2) والوسيطة (3):
    1. منتج له وصفة مسجلة ⬅️ فتح التعديل مباشرة.
    2. منتج موجود وليس له وصفة ⬅️ فتح شاشة الإدخال ممرراً المنتج مع تلميح (Snap Bar): *"هذا المنتج ليس له وصفة مسجلة بعد"*.
    3. باركود غير موجود بالنظام ⬅️ فتح حوار الحفظ السريع المنبثق للحفظ التلقائي مقتصراً في خيار تصنيف المنتج حصرياً على نوعين: (**منتج مصنع نهائي 🏭** أو **منتج وسيط ⚙️**) واستدعاء الإجراء `sp_Product_QuickAdd`.
* **واجهة إدخال وحفظ الوصفات الجديدة ([add_recipe_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/add_recipe_screen.dart)):**
  - شاشة مخصصة لإدخال/تعديل الوصفات تتيح اختيار المنتج المصنع/الوسيط وإظهاره بوضوح في الـ ComboBox العلوي.
  - إلغاء مربع البحث اليدوي للمواد الأولية والاكتفاء بزر وقائمة الباركود بالكاميرا الشاملة.
  - تنسيق وإعادة ترتيب أدوات الصفحة واستغلال المساحة بجمالية عالية.
  - **تعديل وتوحيد ترويسة إيصال الوصفة ودعم مقاسات الورق (58mm و 80mm) ([receipt_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/receipt_designer.dart) & [printer_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart)):** 
    - تم مطابقة ترويسة بطاقة الوصفة مع الترويسة القياسية لفواتير النظام: (**شعار الشركة الديناميكي** ⬅️ **اسم الشركة** ⬅️ **العنوان** ⬅️ **رقم الهاتف**)، متبوعاً بالفاصل، ثم عنوان المستند (`بطاقة وصفة ومكونات صنف`)، وتفاصيل المنتج والمستودع والمكونات والتكلفة الكلية مع رمز العملة الديناميكية المعتمدة بالخادم (`_getCurrencySymbol`).
    - دعم طباعة الوصفة عبر جميع أنواع الطابعات (Sunmi POS، Bluetooth، والطابعات الشبكية Network IP) بكافة مقاسات الورق (80mm و 58mm).
    - إصلاح وتحديث زر الطباعة السريعة في كارت الوصفة بشاشة إدارة الوصفات ([recipe_management_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/recipe_management_screen.dart)) ليمرر بيانات الشركة والشعار والعملة ديناميكياً فوراً ودون الحاجة للدخول للوصفة.
* **ماسح الباركود وقائمة المنتجات والمواد ([product_entry_scanner.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/product_entry_scanner.dart)):**
  - **الفصل الكلي والديناميكي بين قوائم البحث الكتالوجية (`CatalogSearchMode`):**
    1. **نمط فواتير المشتريات (`CatalogSearchMode.purchase`):** يفرز عبر الإجراء المخزن المحدث `sp_Product_GetForPurchase` المواد الأولية (0) والمواد العادية (1) فقط دون عرض المصنعة (2) أو الوسيطة (3). وهو النمط المربوط حكراً وفورياً بكل من شاشة فواتير المشتريات الرئيسية ([pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart) عند اختيار نوع `Purchase`) وشاشة فواتير الموردين ([partner_billing_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_billing_screen.dart))، حيث يستدعي الماسح والكتالوج الإجراء المخزن `sp_Product_GetForPurchase` مباشرة.
    2. **نمط فواتير المبيعات (`CatalogSearchMode.sales`):** يفرز عبر الإجراء المخزن المحدث `sp_Product_GetForSales` المنتجات المصنعة النهائية (2) والأصناف العادية (1) لضمان دعم نظامي البيع المباشر والتصنيع معاً.
    3. **نمط مكونات الوصفة (`CatalogSearchMode.ingredients`):** يفرز عبر `sp_Product_GetForRecipeIngredients` المواد الخام (0)، العادية (1)، والوسيطة (3).
    4. **نمط هدف الوصفة (`CatalogSearchMode.targetProducts`):** يفرز عبر `sp_Product_GetForRecipeTarget` (مع `@IncludeAll = 1`) المنتجات المصنعة (2) والوسيطة (3).
  - إضافة زر **`+`** علوي بجوار العنوان لفتح الحفظ السريع `sp_Product_QuickAdd` مباشرة، مع تخصيص الخيارات المتاحة لتصنيف المنتج في نافذة الحفظ السريع وفق النمط الفعال:
    - **في نمط إضافة المواد/المكونات (`CatalogSearchMode.ingredients`):** يقتصر التصنيف حصرياً على 3 اختيارات: **مادة أولية (0)**، **مادة عادية (1)**، **مادة مؤقتة/وسيطة (3)**.
    - **في نمط المنتجات المستهدفة (`CatalogSearchMode.targetProducts`):** يقتصر التصنيف حصرياً على اختيارين: **منتج مصنع نهائي (2)**، **منتج وسيط (3)**، وعند حفظ المنتج الجديد بالضغط على "حفظ وفتح الوصفة ⚡"، يتم إغلاق الحوار المنبثق وقائمة الكاميرا السفلية فوراً، والانتقال التلقائي لشاشة الوصفة ([AddRecipeScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/add_recipe_screen.dart)) ممرراً المنتج الجديد بالـ ComboBox للبدء في إضافة المكونات مباشرة.
  - **منطق الباركود التلقائي واليدوي:** يظهر مربع إدخال الباركود اليدوي حصرياً عند الإضافة اليدوية (بدون مسح بالكاميرا)، ويكون محقوناً تلقائياً بباركود فريد تم إنتاجه عشوائياً بدون تكرار مع المنتجات السابقة (`29XXXXXXXX`)، مع إمكانية تعديل الباركود يدوياً أو التوليد الجديد بضغطة زر.
* **إصلاح وحل مشكلة الشاشة البيضاء في شاشتي الجرد والهلاك ([stocktake_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/stocktake_screen.dart) & [wastage_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/wastage_screen.dart)):**
  - **سبب الشاشة البيضاء:** كان عنصر `ProductEntryScanner` المحتوي على كاميرا المسح والـ `Expanded` المباشر يُدرج داخل قائمة التمرير غير المحدودة الارتفاع `SingleChildScrollView` بدون تحديد ارتفاع ثابث، مما يسبب استثناء `RenderFlex / Unbounded Height Exception` وينتج عنه شاشة بيضاء.
  - **الحل المطبق:**
    1. تقييد ارتفاع مكون مسح وإدخال المنتجات بداخل `SizedBox` بارتفاع ثابت (380px) وحوايا دائرية أنيقة `ClipRRect(borderRadius: 12)` ليعمل الكاميرا والكتالوج بسلاسة بدون استثناءات layout.
    2. إلغاء الـ `DropdownButton` اليدوي بالكامل واستبداله ببطاقة وشارة عرض تظهر اسم المستودع النشط المعتمد تلقائياً من ذاكرة الوردية `SharedPreferences` دون إتاحة التعديل اليدوي العشوائي لضمان سلامة قيد الجرد والإهلاك.
* **ربط إظهار ووصفات المنتجات والتصنيع بقيمة `[ProductionMode]`:**
  - تم ربط إظهار أيقونة وعنصر "وصفات المنتجات والتصنيع" في كل من **الشاشة الرئيسية (الشبكة الرئيسية)**، **القائمة الجانبية (Sidebar Drawer)**، و**شاشة الإعدادات العامة (General Settings)** بشرط تفعيل خيار `ProductionMode == 1` في إعدادات الشركة (`CompanySettings`).
  - في حال تعطيل `ProductionMode` بالشركة، يتم إخفاء أزرار وقوائم الوصفات والتصنيع تلقائياً من التطبيق لتبسيط الواجهة وحظر الدخول غير المصرح به للنظام الإنتاجي.
  - إزالة مربع الاختيار الخاص بوضع التصنيع (`ProductionMode CheckBox`) من شاشة إعدادات المؤسسة بالكمبيوتر ([CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml)) بناءً على الطلب، ليتم التحكم بالقيمة مباشرة من قواعد البيانات دون تدخل المستخدم.
* **إضافة خيار وزر طباعة سند الجرد في تطبيق سطح المكتب WPF ([StockTakePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/StockTakePage.xaml)):**
  - تخصيص وتثبيت زر **`طباعة`** بأسفل الصفحة بجانب زر اعتماد التقرير مباشرة مع حذف الزر العلوي لتبسيط الواجهة وتجنب التكرار.
  - ربط الزر مع الأمر `PrintCommand` في [StockTakeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/StockTakeViewModel.vb).
  - إضافة الدالة المخصصة `ExportStockTakeVoucherToPdf` بالملف [ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb) لطباعة وتصدير سند تسوية الجرد بصيغة PDF الرسمية موثقة بترويسة الشركة، حالة السند (معتمد / مسودة)، تفاصيل الأصناف والكميات الدفترية والفعلية ومبالغ الفروقات وإجمالي التسوية الختامي.
* **إضافة تبويب وإمكانية التحكم في جدول `CompanySettings` بتطبيق التراخيص ([LicenseManagerApp](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp)):**
  - إضافة واجهة التحكم في إعدادات وتفضيلات النظام وتغيير قواعد البيانات ديناميكياً حسب اختيار الـ ComboBox.
  - إضافة مفاتيح تفعيل/تعطيل (`SwitchListTile`) للتحكم في أعمدة `ProductionMode` و`UseCustomInvoiceDesign` و`UseDetailedInvoiceDesign` و`UnifiedPartnerSearch`.
  - اعتماد خيار **زر الحفظ المباشر 💾 (Save Button)** لحفظ التغييرات بأمان بعد المعاينة والتأكد، وتجنب التعديلات العشوائية السريعة لقواعد بيانات الشركات والعملاء.
* **تحديث واجهات وتنظيم تطبيق المشرف والتراخيص ([LicenseManagerApp](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp)):**
  - **تخصيص الشاشة الرئيسية ([DashboardHomeScreen](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/dashboard_home_screen.dart)):** إزالة كروت المعاينة القديمة وحذف صفحة الميزات والتحديثات، والاعتماد على كارتين صغيرين مخصصين:
    1. **كارت إدارة تراخيص الأجهزة 🔐:** يحمل شعار لوحة التحكم ويوجه لصفحة التراخيص دون المساس بها ([LicenseManagerScreen](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/license_manager_screen.dart)).
    2. **كارت الخصائص وتفضيلات النظام 🔑:** يحمل رمز المفتاح ويوجه لصفحة التفضيلات وإعدادات قواعد البيانات المستقلة ([CompanySettingsScreen](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/company_settings_screen.dart)).
  - **فصل صفحة الخصائص وتفضيلات النظام ([CompanySettingsScreen](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/company_settings_screen.dart)):** إنشاء شاشة مخصصة منفصلة كلياً للتحكم بقواعد البيانات وخيارات `ProductionMode` وتصاميم الفواتير والعملة دون الاعتماد على التبويبات المتداخلة.
* **إصلاح زر وسلوك الرجوع بشاشات تحصيل العملاء وسداد الموردين ([ReceiptVoucherScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/receipt_voucher_screen.dart) & [PaymentVoucherScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/payment_voucher_screen.dart)):**
  - إضافة `PopScope` وتطوير سهم الرجوع `leading: IconButton` في كلا الشاشتين.
  - عند اختيار عميل أو مورد والدخول لقائمة الفواتير المستحقة، يتولى الضغط على زر الرجوع (أو زر الجهاز) تصفير العميل/المورد المحدد `_selectedPartner = null` للعودة لقائمة العملاء والموردين بدلاً من الخروج المفاجئ للشاشة الرئيسية.
* **إضافة Stored Procedures للتحكم في إعدادات الشركة ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql)):**
  - إضافة `[Settings].[sp_CompanySettings_Get_Ctrl]` لقراءة وتصدير إعدادات وتفضيلات النظام.
  - إضافة `[Settings].[sp_CompanySettings_Save_Ctrl]` لتحديث وخزن خيارات `ProductionMode` والتصميم والبيانات العامة بأمان.
  - ربط الإجراءات في [db_procedures_controls.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures_controls.py) واستدعائها من [license_control_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/license_control_service.py).
* **دعم الطباعة الديناميكية بحسب لغة التطبيق ونمط طباعة الشبكة المخصص للجهاز (Dynamic Print Language & Device-Specific Network Print Mode):**
  - **الطباعة بحسب لغة التطبيق الحالية:** فحص لغة التطبيق المحددة (`ar` أو `en`) عند طباعة الفواتير والتقارير والسندات، وطباعة الترويسات والمسميات والإجماليات تلقائياً باللغة العربية عند اختيار اللغة العربية، أو باللغة الإنجليزية (`SALES INVOICE`, `GRAND TOTAL`, `Paid Amount`, `Balance Due`) عند اختيار اللغة الإنجليزية.
  - **نمط طباعة الشبكة المخصص لكل جهاز (Network Engine Mode):** الإبقاء على النظام القديم المباشر (`direct`) كخيار افتراضي تلقائي لكافة الأجهزة، مع إضافة خيار مخصص في شاشة [PrinterSettingsScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/printer_settings_screen.dart) لتمكين نمط الطباعة الصورية عالية الدقة (`raster` / Canvas Image) محلياً للجهاز المتصل بطابعة POS 80 عبر الشبكة لحل مشكلة الحروف العربية المتداخلة واللوجو على هذا الجهاز فقط دون التأثير على بقية أجهزة النظام.







* **مراجعة وتدقيق الكميات الصفرية عند حفظ الفواتير (Zero Quantity Validation Before Save):**
  - عند الضغط على زر الحفظ في شاشة المبيعات أو المشتريات، يتم فحص كامل الأصناف المضافة.
  - في حال وجود صنف أو أكثر كميته تسادي صفر (0)، يتم تجميع قائمة تفصيلية تتضمن: رقم الصف داخل الجدول + اسم الصنف + قيمة الكمية (0).
  - يتم عرض رسالة تحذيرية للمستخدم تتضمن القائمة الكاملة مع السؤال: *"هل تريد الاستمرار والحفظ على أي حال؟"*
  - عند اختيار **نعم**: تكتمل عملية الحفظ بأمان.
  - عند اختيار **لا**: تتوقف عملية الحفظ ويعود المستخدم إلى الجدول لتعديل أو تصحيح الكميات.


* **ربط صلاحية شاشة الطلبات اليومية بإعداد تصميم الفواتير المخصص (UseCustomInvoiceDesign):**
  - **تطبيق سطح المكتب (WPF):** في شاشة إدارة المستخدمين [UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb)، أصبحت صلاحية `الطلبات اليومية (DailyOrders)` تظهر في قائمة الصلاحيات فقط عندما تكون قيمة `UseCustomInvoiceDesign` في جدول `CompanySettings` تساوي `True`. إذا كانت `False` تختفي الصلاحية تماماً من شاشة إدارة المستخدمين.
  - **تطبيق الهاتف/المحمول (Flutter):**
    1. تم إضافة الخاصية `useCustomInvoiceDesign` إلى [SettingsProvider](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/settings_provider.dart).
    2. في شاشة الإعدادات العامة [GeneralSettingsScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart)، لا يظهر مفتاح تفعيل/إخفاء الطلبات اليومية إلا إذا كانت `UseCustomInvoiceDesign` تساوي `true`. إذا كانت `false` يختفي خيار التفعيل تماماً من الإعدادات.
    3. في الشاشة الرئيسية [HomeScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)، يختفي زر/أيقونة الطلبات اليومية للمستخدم إذا كانت `UseCustomInvoiceDesign` تساوي `false` وتظهر فقط إذا كانت `true` مع تفعيل الخيار في الإعدادات.


* **إحلال وتخصيص عمودين جديدين لخاصية الطلبات اليومية ونظام التوصيل (EnableDailyOrders & DeliverySystemMode):**
  - **إلغاء الاعتماد على `UseCustomInvoiceDesign`:** تم تخصيص العمود المستقل `EnableDailyOrders` (نوع `BIT DEFAULT 0`) لتكون هي المسؤولة عن تفعيل خاصية الطلبات اليومية والتوصيل.
  - **عمود نظام ومواعيد التوصيل (`DeliverySystemMode`):** تم إضافة عمود جديد بقيمة افتراضية `NULL` لربط نظام التوصيل ومواعيد التسليم مباشرةً من إعدادات الشركة بالسيرفر.
  - **تحديث برنامج سطح المكتب (WPF):**
    1. تحديث [CompanyInfo.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/CompanyInfo.vb) و [SettingsService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/SettingsService.vb) لإدراج وتمرير `EnableDailyOrders` و `DeliverySystemMode`.
    2. تحديث [UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb) لربط إظهار صلاحية "الطلبات اليومية" بـ `EnableDailyOrders`.
    3. تحديث [CompanySettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/CompanySettingsViewModel.vb) و [CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml) لإتاحة التحكم بـ `EnableDailyOrders` و `DeliverySystemMode`.
  - **تحديث خادم الـ API (VegtablityApi):**
    1. ترقية النماذج في [settings.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/settings.py).
    2. ترقية الاستدعاءات والإجراءات في [license_control_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/license_control_service.py) و [db_procedures_controls.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures_controls.py).
  - **تحديث تطبيق الهاتف (Flutter App):**
    1. تحديث [SettingsProvider](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/settings_provider.dart) بالخاصيتين `enableDailyOrders` و `deliverySystemMode` مع التخزين المحلي والبحث المرن عن المفاتيح.
    2. تحديث [HomeScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart) لتعتمد على `enableDailyOrders`.
    3. تحديث [GeneralSettingsScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart) لتعتمد على `enableDailyOrders` وتربط نظام التوصيل بـ `deliverySystemMode`.


* **تحديث تطبيق لوحة تحكم التراخيص (LicenseManagerApp):**
  - تم تحديث [company_settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/company_settings_screen.dart) ليشمل خيارات التحكم المباشرة بالعمودين الجديدين `EnableDailyOrders` و `DeliverySystemMode`.
  - إضافة مفتاح التفعيل `SwitchListTile` لـ `EnableDailyOrders` وحقل النص `TextFormField` لـ `DeliverySystemMode` وإرسالهما ضمن الـ payload إلى الـ API عند الحفظ.


* **إزالة خيار التحكم المحلي بنظام التوصيل ومواعيد التسليم من الإعدادات العامة بتطبيق الهاتف (`Vegtablity_App`):**
  - تم حذف قسم القائمة المنسدلة للتحكم الفردي بنظام التوصيل من شاشة [GeneralSettingsScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart).
  - تم ربط الشاشات المختلفة مثل [supplier_selection_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/supplier_selection_screen.dart) و [partner_offers_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_offers_screen.dart) مباشرةً بـ `SettingsProvider.deliverySystemMode` المسجل بالسيرفر والداتابيز (`DeliverySystemMode`).


* **🕒 طباعة وقت وحفظ الفاتورة (Invoice Date & Time Printing):**
  - تم التحديث في [InvoicePrintDesigner](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/invoice_print_designer.dart) لطباعة وقت الفاتورة بصيغة `HH:mm:ss A` بجانب التاريخ `YYYY-MM-DD` في ترويسة جميع فواتير المبيعات والمشتريات عبر جميع محركات الطباعة الثلاثة (Sunmi, Direct ESC/POS, Canvas ESC/POS).

* **🖨️ زر علوي موحد لطباعة أحدث إضافة بالنظام (Global Reprint Last Added Document Button):**
  - تم إضافة زر علوي ثابت بأعلى شريط التطبيقات (AppBar) برمز الطابعة 🖨️ في شاشات [HomeScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)، [PosScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart)، و[PartnerBillingScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_billing_screen.dart).
  - يرتبط الزر بـ [PrinterService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart) لإعادة طباعة أحدث مستند تم إضافته بالنظام (سواء كان فاتورة مبيعات، مشتريات، أو سندات) فوراً كنسخة إضافية.

* **🔢 ضبط عدد نسخ طباعة الشبكة (Network Print Copies):**
  - تم إضافة خيار تحديد عدد النسخ المطبوعة (من 1 إلى 5 نسخ) في شاشة [PrinterSettingsScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/printer_settings_screen.dart) بحيث يظهر ويُفعل **فقط** عند اختيار طابعة شبكة (`Network`).
  - تقوم دالة الطباعة بالربط مع [PrinterService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart) لتكرار أمر الطباعة لعدد النسخ المحددة.

* **📱 قصر حفظ إعدادات الطباعة على الذاكرة المحلية للجهاز فقط (`Shared Storage`):**
  - تم الغاء مزامنة وحفظ إعدادات الطباعة مع قاعدة البيانات في [PrinterService](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart)، وقصرها تماماً على ذاكرة الجهاز المحلية (`SharedPreferences`) لضمان استقلالية كل جهاز بالشبكة دون تضارب.

* **🛠️ معالجة وتفادي خطأ الطفح الأفقي (RenderFlex Overflow Fix):**
  - تم إضافة خاصية `isExpanded: true` شمولياً لكافة القوائم المنسدلة `DropdownButtonFormField` عبر كافة شاشات التطبيق لتقييد العرض وتفادي خطأ `RenderFlex OVERFLOWING: Row ← InputDecorator`.

* **🏷️ مراجعة الكميات الصفرية والأسعار الصفرية قبل الحفظ بفواتير WPF (Zero Qty & Zero Price Validation):**
  - تم إضافة الدالة الموحدة `ValidateInvoiceItemsBeforeSave` في كل من [SalesInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SalesInvoiceViewModel.vb) و[PurchaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseInvoiceViewModel.vb).
  - تقوم الدالة بجمع الأصناف بدون كمية (`الكمية = 0`) بالأعلى، وإدراج الأصناف بدون سعر (`سعر البيع = 0` / `سعر الشراء = 0`) بقسم خاص أسفل الرسالة التنبيهية بفاصل مميز قبل تخيير المستخدم بين الحفظ أو التعديل.

* **🖨️ نقل وتوسيط نوع الفاتورة بترويسة الطباعة التلقائية (InvoicePrinter.vb Header Layout):**
  - تم تعديل وتوسيط موقع رسم نوع الفاتورة (`نوع الفاتورة / cash` أو `credit`) في [InvoicePrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/InvoicePrinter.vb) ليرسم موسطاً بمنتصف الصفحة تماماً عند المستوى الرأسي (`gt(5.0F)`).
  - ضبط واستكمال رسم الملاحظات أسفل اسم العميل مباشرة (`gt(4.0F)`) لمنع أي تداخل بصري بالترويسة.

* **🛒 اعتماد وإرسال سعر الشراء للصنوف الجديدة وتعديله بكارت الفاتورة (Purchase Invoice Unit Price Persistence & Card Editor):**
  - تم تحديث [pos_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart) لدعم نمط فواتير المشتريات (`invoiceType: 'Purchase'`) والاعتماد على `PurchasePrice` كـ `price` لوحدة الشراء بسلة المشتريات، وإرساله بحقل `UnitPrice` للـ API عند حفظ الفاتورة.
  - تخصيص نوابض الحفظ السريع للأصناف غير المعروفة عند مسح الباركود بفواتير المشتريات لتطلب **"سعر الشراء الافتراضي"** وإرسال `PurchasePrice` لـ `quickAddProduct`.
  - إضافة مكون محرر السعر `_PriceEditor` بكارت الصنف في [pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart) لإتاحة تعديل سعر الشراء مباشرة بنقرة واحدة عند اختلافه عن السعر المسجل بالسيرفر، وتحديث الإجمالي الجزئي والكلي آلياً.

* **🏷️ نظام خصومات وباقات المبيعات الشامل (Sales Discounts & Product Bundles System):**
  - **قاعدة البيانات (`SQLVegtablity.sql`)**:
    - إضافة العمود `EnableSalesDiscounts` في جدول `[Settings].[CompanySettings]`.
    - إضافة جدول الخصومات `[Sales].[ProductDiscounts]` وجدول الربط بالأصناف `[Sales].[ProductDiscountItems]`.
    - إضافة 5 إجراءات مخزنة جديدة: `sp_Products_GetForDiscounts`, `sp_ProductDiscounts_GetAll`, `sp_ProductDiscounts_GetActiveForPos`, `sp_ProductDiscounts_GetProductIDs`, `sp_ProductDiscounts_Save_XML`, `sp_ProductDiscounts_Delete`.
  - **تطبيق المشرف (`LicenseManagerApp`)**:
    - إضافة `SwitchListTile` لتفعيل/تعطيل خاصية `EnableSalesDiscounts` بشاشة [company_settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/company_settings_screen.dart).
  - **برنامج سطح المكتب (`Vegtablity` - WPF)**:
    - إضافة النموذج `ProductDiscount.vb` والخدمة `ProductDiscountService.vb` ومتحكم `SalesDiscountsViewModel.vb` والصفحة `SalesDiscountsPage.xaml`.
    - إدراج صلاحية `SalesDiscounts` ("خصومات المبيعات") بشرط التفعيل بقيمتها الافتراضية `False` في [UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb).
    - إضافة الخيار لقائمة "المبيعات" بـ Sidebar في [DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb).
  - **خادم الـ API (`VegtablityApi`)**:
    - إضافة الروت `app/routes/discounts.py` والخدمة `app/services/discount_service.py` مع مسارات `GET/POST/DELETE /discounts/` و `GET /discounts/pos/active`.
  - **تطبيق الموبايل (`Vegtablity_App`)**:
    - إضافة النموذج [product_discount.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/product_discount.dart) والدالة `getActiveDiscountsForPos()` بـ [api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart).
    - إضافة منطق **الخصم الحصري (Exclusive Toggle)** بـ [pos_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart).
    - عرض أزرار الخصومات (ChoiceChips) بكارت الصنف بشاشة [pos_screen.dart](file:///d:/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart) وتحديث السعر وإجماليات الخصوم آلياً.
    - طباعة تفاصيل خصم كل صنف وإجمالي الخصم والصافي النهائي بعد الخصم بـ [invoice_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/invoice_print_designer.dart).


---

## 45. التوثيق الشامل لنظام الخصومات وحفظ الإجماليات وتطوير الطباعة الحرارية للفواتير (أغسطس 2026)

تم بحمد الله إنجاز التحديثات الهيكلية الشاملة لنظام الخصومات وحفظ بيانات الفواتير وتنسيق الطباعة الحرارية لضمان الدقة المالية والجمالية:

### 💾 1. حفظ وتوثيق الخصم في قاعدة البيانات (Database Persistence):
* **حفظ الخصم بحقل `[Sales].[InvoiceHeader].[Discount]`:**
  - تم ربط وتمرير قيمة إجمالي الخصوم المطبقة بـ [pos_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart) ضمن كائن الفاتورة المعتمد بالـ API والخادم:
    - `TotalAmount`: الإجمالي الكلي للمنتجات قبل الخصومات (`totalOriginalAmount`).
    - `Discount`: إجمالي مبلغ الخصم المستقطع بالفاتورة (`totalDiscountAmount`).
    - `NetAmount`: الصافي النهائي المستحق بعد الخصم (`totalAmount`).
  - يتم تمرير الخصم للإجراء المخزن `[Sales].[sp_Invoice_Save_XML]` عبر المعامل `@Discount` وحفظه في الجدول الأصلي للفواتير دون التأثير على الإصدارات القديمة أو تداول السجلات.

### 🎨 2. تطوير واجهة كارت الصنف بشاشة نقطة البيع (`pos_screen.dart`):
* **إلغاء تعديل سعر البيع بـ POS:** تم حظر وتوجيه تعديل أسعار بيع الوحدات من فاتورة المبيعات والاكتفاء بإتاحتها حصرياً في فاتورة المشتريات.
* **إعادة تموضع باج الخصم في أقصى اليمين:** تم تعديل ترتيب عناصر السطر الموجه لليمين في عنوان كارت المنتجات بـ [pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart) ليكون باج الخصم هو العنصر الأول (أقصى اليمين `اقصي اليمين`).
* **التناسب ومنع خطأ الـ RenderFlex Overflow:**
  - وضع مسمى الصنف بداخل ويدجت `Expanded` وتحديده بـ `maxLines: 1` و `TextOverflow.ellipsis`.
  - تغليف باج الخصم بـ `Flexible` ودالة الاحتواء الذكي `FittedBox(fit: BoxFit.scaleDown, alignment: Alignment.centerRight)` لتقليص حجم الباج تلقائياً في الشاشات الصغيرة ومنع خطأ الطفح البكسلي الأصفر والأسود نهائياً.

### 🖨️ 3. تطوير تقرير وطباعة الفواتير المطبوعة (`invoice_print_designer.dart`):
* **طباعة الإجماليات الثلاثة بالفاتورة والتقرير:** تم تحديث كافة محركات الطباعة (Sunmi POS Thermal, Direct ESC/POS, Canvas HD Raster Image) بـ [invoice_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/invoice_print_designer.dart) لطباعة:
  1. **الإجمالي (Gross Total):** المبلغ قبل الخصومات (مثال: `الإجمالي: 10.000 د.ك`).
  2. **الخصم (Total Discount):** إجمالي الخصم المالي المقتطع (مثال: `الخصم: -1.000`).
  3. **الصافي النهائي (Net Total):** المبلغ الصافي المستحق للدفع (مثال: `الصافي (Net Total): 9.000 د.ك`).
* **اعتماد المسمى المترجم (`خصم الصنف`):** ربط طباعة مسمى خصم الصنف بـ `خصم الصنف` للغة العربية و `Item Discount` للغة الإنجليزية.
* **حذف إلغاء العملة من بنود الخصم:** تم حذف رمز العملة (`د.ك` / `KWD`) من أسطر الخصومات المطبوعة (سواء تحت الصنف أو في إجمالي الخصوم) لتظهر كقيمة مقتطعة مجردة بدون رمز عملة (مثل: `(خصم الصنف: -1.000)` و `الخصم: -1.000`).

### 🏷️ 4. إضافة مربع الخصم الإضافي اليدوي على الفاتورة (Extra Manual Discount):
* **إدارة الحالة (`pos_provider.dart`):** إضافة متغير `_extraDiscountAmount` والدالة `setExtraDiscount(amount)` لتحديث الخصم اليدوي. يجمع الخصم اليدوي آلياً على خصومات الأصناف `totalItemDiscountAmount` ليكوّنا إجمالي الخصم `totalDiscountAmount` والنعكاس التلقائي على الصافي `totalAmount`.
* **مكون الواجهة (`pos_screen.dart`):** إضافة المكون `_ExtraDiscountInputField` بداخل لوحة إتمام الفاتورة للشاشات الكبيرة والموبايل، مع التحديث اللحظي المباشر وحفظ وطباعة إجمالي الخصوم الكلية بالداتابيز والإيصال المطبوع.

### 🔍 5. شاشة البحث السريع عن الفواتير والطباعة الحرارية المباشرة (Invoice Lookup & Quick Re-Print):
* **البنية المعمارية (MVVM):**
  - **الـ API وخادم البيانات:** اعتماد استدعاء `[Sales].[sp_Invoice_GetByID]` و `[Sales].[sp_InvoiceDetails_GetByInvID]` بالـ `VegtablityApi` عبر المسار `GET /invoices/{inv_id}` وإرجاع كائن الفاتورة الشامل.
  - **خدمة الـ API ([api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart)):** إضافة الدالة `getInvoiceById(invId)`.
  - **متحكم الـ ViewModel ([invoice_lookup_viewmodel.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/invoice_lookup_viewmodel.dart)):** كلاس ViewModel مخصص للتحكم بالبحث وجلب البيانات وتجهيز الفاتورة للطباعة.
  - **شاشة العرض ([invoice_lookup_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/invoice_lookup_screen.dart)):** استعراض تماثيل وبيانات الفاتورة، تاريخها، الكاشير، الإجماليات الثلاثة، وبيانات التوصيل (الدليفري) عند توفرها (الاسم، الهاتف، العنوان، موعد التسليم، والملاحظات).
  - **زر القائمة الجانبية ([home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)):** إضافة أيقونة "البحث عن فاتورة (مبيعات / مشتريات)" في الـ Drawer Sidebar.
  - **الطباعة الحرارية السريعة 🖨️:** تزويد الفاتورة بزر طباعة حرارية يستدعي `PrinterService.instance.printReceipt(invoiceData, isReprint: true)` لإعادة الطباعة الحرارية بنفس التصميم الرسمي للفواتير دون أي تغيير أو فقدان للبيانات.

---

## 46. تحديثات شاشة البحث عن الفاتورة وتخصيص رأس بطاقة الدفع وطباعة الدليفري (أغسطس 2026)

* **تنسيق التاريخ والوقت (Date & Time Format):**
  - تم تحسين دالة التنسيق `_formatDateTime` بشاشة [invoice_lookup_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/invoice_lookup_screen.dart) لتعرض التاريخ والوقت بصيغة `dd-MM-yyyy HH:mm`.

* **تخصيص رأس حقل الدفع (Payment Account Metadata Header):**
  - تحديث الدالة `_resolvePaymentAccountName` لتعرض في رأس بطاقة الفاتورة إما **`مدفوع`** (Paid) أو **`آجل`** (Credit) حصراً.
  - في حال كانت الفاتورة تتضمن تقسيم وسائل دفع متعددة (`Split Payments`)، يتم عرض **`مدفوع`** في رأس الفاتورة دون إدراج أسطر التفاصيل في الخلية العلوية، اعتماداً على وجود البطاقة المستقلة المخصصة للتقسيم بالأسفل.

* **بطاقة وسجلات تقسيم الدفع (`Split Payments Card`):**
  - تم تبسيط عنوان بطاقة تفاصيل طرق الدفع ليصبح **`Split Payments`** فقط دون أي نصوص أو إضافات أخرى.

* **بيانات التوصيل والدليفري (`[Sales].[TempOrderInfo]`):**
  - تحديث الإجراء المخزن `[Sales].[sp_Invoice_GetByID]` بـ [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) لربط جدول الطلبات المؤقتة `LEFT JOIN [Sales].[TempOrderInfo]`.
  - جلب وعرض بيانات الدليفري الحقيقية (`TempCustomerName`, `TempPhone`, `TempAddress`, `TempDeliveryDate`, `TempDeliveryTime`) بداخل كارت منفصل باللون الأزرق بشاشة البحث عن فاتورة، وطباعتها حرارياً بقسم `*** بيانات التوصيل والشحن ***` دون الاعتماد على الملاحظات المالية العامة.

* **تنظيف واجهة الشاشة (UI Button Cleanup):**
  - تم إزالة زر الطباعة الصغير العلوي بشرائح الهيدر بشاشة البحث عن فاتورة، والاعتماد حصراً على زر إعادة الطباعة الحرارية السفلي العريض **`إعادة طباعة الفاتورة 🖨️`**.

---

## 47. تحديثات صفحة الورديات بتطبيق WPF وكروت التدفق النقدي وطرق الدفع الأخرى (أغسطس 2026)

* **إجراء قاعدة البيانات المخزن (`sp_Shift_GetPaymentMethodTotals`):**
  - تم تحديث الإجراء المخزن `[Sales].[sp_Shift_GetPaymentMethodTotals]` بـ [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) و [37_PaymentMethods_SplitPayment.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/37_PaymentMethods_SplitPayment.sql) ليجمع مبالغ المقبوضات والمدفوعات من الفواتير **المسددة مباشرة عبر `InvoiceHeader` (مثل الكي نت المباشر أو الكاش المباشر عند `PaidAmount > 0`) بالإضافة إلى الفواتير المسددة بالتجزئة عبر `InvoicePaymentSplits`** والسندات المالية، مع تجميع الشروط بشرط مانع للتكرار (`NOT EXISTS`) لضمان صحة الأرقام المالية ودقتها بنسبة 100%.

* **نموذج البيانات وتسجيل الملف بالمشروع (`PaymentMethodSummary.vb` & `Vegtablity.vbproj`):**
  - إنشاء نموذج البيانات [PaymentMethodSummary.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/PaymentMethodSummary.vb) لتمثيل إجماليات وسيلة الدفع.
  - تسجيل الملف في مشروع الـ Visual Studio بـ [Vegtablity.vbproj](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Vegtablity.vbproj#L204) تحت العنصر `<Compile Include="Models\PaymentMethodSummary.vb" />` لتفادي أخطاء التجميع BC30002.

* **طبقة الخدمات والمتحكمات (`ShiftService.vb` & `ShiftsViewModel.vb`):**
  - إضافة الثابت `SP_SHIFT_GETPAYMENTMETHODTOTALS` في [StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb).
  - إضافة الدالة `GetShiftPaymentMethodTotals` في [ShiftService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/ShiftService.vb).
  - تحديث [ShiftsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ShiftsViewModel.vb) لإضافة الخاصية `NetCashFlow` وتصفية وإضافة وسائط الدفع الإلكترونية إلى القائمة `NonCashPaymentSummaries` وحساب إجمالي باقي طرق الدفع `TotalNonCashAmount`.

* **تصميم واجهة المستخدم بـ XAML (`ShiftsPage.xaml`):**
  - **كارت إجمالي صافي الكاش (Net Cash Flow Card):** إضافة حقل إبراز `إجمالي صافي الكاش` المحسوب كـ `(مبيعات كاش محصلة + سندات قبض) - (مشتريات كاش مدفوعة + سندات صرف)` بشرائح كارت التدفق النقدي [ShiftsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ShiftsPage.xaml#L187).
  - **كارت منفصل لباقي طرق الدفع (`💳 باقي طرق الدفع (K-Net / فيزا / بنك)`):** تصميم كارت مستقل بـ [ShiftsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ShiftsPage.xaml#L254) يعرض جدولاً كاملاً لوسائل الدفع الأخرى غير الكاش والعمليات المحصلة بها مع إدراج إجمالي باقي طرق الدفع بوضوح.

---

## 48. تخصيص أيقونة تطبيق الويندوز وبنائه بنجاح (`Windows App Icon & Release Build`) (أغسطس 2026)

* **توليد أيقونة الويندوز (`app_icon.ico`):**
  - تم تحديث ملف التكوين [pubspec.yaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/pubspec.yaml) وتفعيل خيار بناء أيقونة منصة الويندوز بـ `flutter_launcher_icons` باستخدام الأيقونة الرسمية للتطبيق `lettuce.png` بحجم 256 بكسل.
  - تم توليد الملف المستهدف `windows/runner/resources/app_icon.ico` بنجاح واستبدال الأيقونة الافتراضية.

* **تجميع وبناء تطبيق الويندوز (`Release Executable`):**
  - تم تنفيذ وبناء النسخة النهائية التنفيذية بنجاح بنتيجة سليمة 100%:
    `√ Built build\windows\x64\runner\Release\vegtablity_app.exe`.

---

## 49. تقييد صلاحيات الإعدادات للآدمن وتحليل الحفظ الذاتي بـ `SharedPreferences` (أغسطس 2026)

* **تحليل الحفظ الدائم بـ `SharedPreferences` (Device-Level Persistence Analysis):**
  - الإعدادات العامة وإعدادات الطباعة المتمثلة بـ `PrinterService` و `SettingsProvider` تحفظ وتعمل على **مستوى الجهاز الفيزيائي (Device Scope)** في ملف الذاكرة الدائمة `SharedPreferences`.
  - عند خروج المستخدم الأدمن وتسجيل الدخول بمستخدم جديد عادي، يتم مسح بيانات الـ Token فقط من الذاكرة بـ `logout()` بـ [AuthProvider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/auth_provider.dart#L93)، **وتظل إعدادات الشبكة والطباعة والإعدادات العامة محفوظة 100% وتعمل آلياً لخدمة الكاشير**.

* **ترقية خادم الـ API لتمرير اسم الدور (`RoleName`):**
  - تم تحديث [auth.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/auth.py) و [auth.py Schema](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/auth.py) لإرجاع `role_name` مستخرجاً من الإجراء المخزن `sp_User_Login` في استجابة تسجيل الدخول.

* **إدارة الصلاحية والتحقق (`AuthProvider.dart`):**
  - إضافة الخاصية `isAdmin` بـ [AuthProvider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/auth_provider.dart#L28) للتحقق مما إذا كان المستخدم هو `admin` أو أن دور حسابه ينتمي لـ `admin`.
  - حفظ الـ `role_name` في `SharedPreferences` وتحديثه عند الدخول/الخروج.

* **تقييد واجهة القائمة الجانبية (`HomeScreen.dart`):**
  - تغليف عنصري القائمة الجانبية "الإعدادات العامة" و "إعدادات الطباعة" بشرط `if (authProvider.isAdmin) ...[...]` بـ [HomeScreen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart#L209) لإخفائهما تماماً عن المستخدمين غير المصرح لهم.

* **حماية الشاشات الداخلية (`GeneralSettingsScreen` & `PrinterSettingsScreen`):**
  - تزويد دالة `build` بكل من [settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart#L143) و [printer_settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/printer_settings_screen.dart#L144) بشرط حماية داخلي يمنع فتح الشاشات لغير الأدمن ويعرض لوحة تنبيه: **`غير مسموح بالوصول: هذه الشاشة مخصصة للمدير (Admin) فقط`**.

---

## 50. التصحيح المالي وتخصيص مبيعات الكاش النقدية الفعلية بملخص الوردية (`Physical Cash Flow Optimization`) (أغسطس 2026)

* **تصحيح الإجراء المخزن (`sp_Shift_GetSummary`):**
  - تم تحديث الإجراء المخزن `[Sales].[sp_Shift_GetSummary]` بـ [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) ليفصل **مبيعات الكاش النقدي الورقي (`TotalPaidSales`)** و **مشتريات الكاش النقدي (`TotalPaidPurchases`)** و **سندات القبض/الصرف النقدية** عن عمليات الـ K-Net والفيزا والبنك.
  - إدراج حقل مخصص جديد `TotalNonCashSales` لإرجاع إجمالي المقبوضات غير النقدية (كي نت / فيزا / تحويل بنكي) بشكل مستقل دون خلطها بصندوق الكاش الورقي.

* **ضبط معادلة نهاية الوردية المتوقع وجرد النقدية (`Expected Ending Cash`):**
  - **تطبيقات الـ Flutter (`CloseShiftScreen.dart` & `ShiftReportPrintDesigner.dart`):** أصبح حساب المبلغ المتوقع في الدرج يعتمد حصراً على النقدية الكاش الورقية `Starting Cash + Cash Sales + Cash Receipts - Cash Purchases - Cash Payments` ليظهر للكاشير الجرد الفعلي الدقيق المطابق للدرج، وإبراز مبيعات الكي نت والفيزا في خانات مستقلة بالتقرير والشاشة والطباعة دون أي عجز وهمي.
  - **تطبيقات الـ WPF (`ShiftsViewModel.vb` & `ShiftsPage.xaml`):** مطابقة تامة للمعادلة واستعراض صافي الكاش الحقيقي بالصندوق وإبراز جدول باقي طرق الدفع بشكل منفصل.

---

## 51. تحديث وتأمين نظام الورديات وتزامن الـ ShiftID بين الجوال والـ API والـ Desktop (أغسطس 2026)

* **تزامن واستدامة معرف الوردية بالجوال (`SharedPreferences & ShiftProvider`):**
  - **التخزين المحلي المستمر:** تم تحديث [ShiftProvider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/shift_provider.dart) لتخزين `ShiftID` الخاص بالوردية المفتوحة حالياً في الذاكرة الدائمة `SharedPreferences` تحت مفتاح `active_shift_id` فور فتح الوردية أو التحقق من وجود وردية نشطة.
  - **مسح بيانات الوردية:** إضافة دالة `clearShiftData()` ومسح مفتاح `active_shift_id` من الذاكرة المحلية والـ Provider عند تسجيل الخروج بـ [AuthProvider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/auth_provider.dart) وعند إغلاق الوردية لتفادي استخدام وردية منتهية.

  - تمرير `ShiftID` بالفواتير المحفوظة (`PosProvider` & `PartnerBillingScreen`):
  - تم تحديث [PosProvider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart) و [PartnerBillingScreen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_billing_screen.dart) ليتم جلب `active_shift_id` وإرفاقه تلقائياً بحقل `ShiftID` بداخل جسم الفاتورة (`JSON Payload`) سواء عند الحفظ المباشر عبر الـ API أو التخزين الأوفلاين.

* **تحديث نماذج وخدمات الـ API (`FastAPI Backend`):**
  - **مخطط البيانات ([invoices.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/invoices.py)):** إضافة حقل `ShiftID: Optional[int] = None` بداخل نموذج `InvoiceCreate`.
  - **خدمة الفواتير ([invoice_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/invoice_service.py)):** اعتماد `ShiftID` القادم مباشرة من تطبيق الجوال بداخل جسم الفاتورة `invoice.ShiftID` لتقليل زمن الاستعلام، مع التراجع التلقائي لاستدعاء `get_active_shift_id(user_id)`.
  - **خدمة الورديات ([shift_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/shift_service.py)):** تعديل دالة `get_active_shift_id` للتأكد الجازم من أن حالة الوردية المسترجعة هي `Open` حصراً ومسح `_active_shift_cache` كلياً عند إغلاق الوردية لمنع ربط أي فاتورة بوردية مغلقة نهائياً.

* **تصحيح خطوات حفظ أرقام الورديات والتدفق النقدي بـ WPF:**
  - **متحكم الورديات ([ShiftsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ShiftsViewModel.vb)):** تحسين التعرف على حسابات الكاش `AccountCode = "1101"` أو المسمى `صندوق`/`كاش` بشكل دقيق، ومعالجة تحويلات الأرقام والخطوات عند حفظ وإغلاق الوردية لمنع حدوث استثناءات التحويل `Format Exceptions`.
  - **الإجراءات المخزنة ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql)):** تحديث `[Sales].[sp_Shift_GetSummary_and_Close]` لتجميع إجماليات الكاش والمبيعات والـ Split Payments وحساب مبيعات النقدية بدقة.
  - **تقرير أعمار الديون ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql)):** إضافة المعامل `@PartnerID` للإجراء `[Reports].[sp_Report_UnpaidInvoicesAging]` لتصفية ديون عميل محدد.

* **تحديث ملف حزمة التثبيت (`Washa.iss`):**
  - تحديث ثوابت السكربت بـ [Washa.iss](file:///d:/VB.NET/backup/Vegtablity/setup/Washa.iss) لرفع رقم الإصدار إلى `MyAppVersion "7"` وإنتاج ملف التثبيت باسم `WhashaApp_SetupV7`.

---

## 52. إضافة شاشة طباعة ملصقات الباركود للمنتجات مع تكامل الإعدادات العامة والسايدبار والمحرك المزدوج (أغسطس 2026)

* **التحكم والربط بالإعدادات العامة (`GeneralSettingsScreen & HomeScreen`):**
  - تم تحديث [settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart) لإدراج مفتاح `show_barcode_printing` وحفظ تفضيلات المستخدم محلياً بـ `SharedPreferences`.
  - تم تحديث [home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart) لإضافة خيار "طباعة ملصقات الباركود" بأيقونة `Icons.qr_code_2` بالقائمة الجانبية (Drawer)، يظهر ويختفي تلقائياً حسب تفضيل المستخدم.

* **محرك طباعة ملصقات الباركود الحرارية المزدوج (`BarcodePrintDesigner & PrinterService`):**
  - **طريقة Canvas HD Raster:** بناء [barcode_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/barcode_print_designer.dart) لرسم ملصق الباركود بـ `ui.Canvas` بترميز Code 128 الصريح ومصفوفة بكسلات عالية الوضوح تناسب طابعات الـ IP والشبكة وطابعات الملصقات.
  - **طريقة Bluetooth & Direct Thermal:** دعم إرسال أوامر Code 128 النقطية والنسيجية المباشرة وطباعة الباركود بنجاح وقراءته بجميع ماسحات الباركود على طابعات البلوتوث المربوطة حالياً.
  - **خدمة الطباعة (`PrinterService.dart`):** إضافة الدالة `printBarcodeLabel({required Map<String, dynamic> product, required int copies})` لطباعة وتكرار الملصقات بعدد النسخ المحدد.

* **شاشة طباعة الباركود وتصفية الأصناف (`BarcodePrintScreen.dart`):**
  - بناء الشاشة التفاعلية [barcode_print_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/barcode_print_screen.dart) لاستدعاء `[Inventory].[sp_Product_GetForSales]` عبر `ApiService` لجلب كافة الأصناف (العادية، المصنعة، والوسيطة).
  - شريط بحث بالاسم ورقم الباركود وشريط تصفية الفئات (Category Chips).
  - شبكة الأصناف (Grid View) مع شارات توضح نوع المنتج والسعر والباركود.
  - نافذة تحديد عدد النسخ `Print Copies Dialog` مع معاينة حية للملصق وزر الطباعة الحرارية المباشرة.

* **تطبيق نمط المعمارية MVVM وتصحيح استثناء 401 Unauthorized (`BarcodePrintViewModel` & `main.dart`):**
  - إنشاء [barcode_print_viewmodel.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/barcode_print_viewmodel.dart) لإدارة حالة وجلب الأصناف بالـ MVVM واقتناص أخطاء الاتصال، وحقن كائن `ApiService` المعتمد بالـ JWT Token المحدث عند الدخول لتفادي أخطاء الـ `401 Unauthorized`.
  - تحديث [main.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/main.dart) وتسجيل الـ ViewModel بـ `MultiProvider` وإضافة `WidgetsFlutterBinding.ensureInitialized()` في أول دالة `main()`.

* **حل استثناءات طفح البكسلات (`RenderFlex OVERFLOWING`) بـ [barcode_print_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/barcode_print_screen.dart):**
  - تعديل كروت الأصناف بالشبكة وإحاطة المكونات بـ `Expanded` واستخدام `FittedBox` للسعر والتصنيف وتعديل نسبة التناسب إلى `childAspectRatio: 0.95` لمنع أخطاء الطفح البصري كلياً.

* **تكامل دالة الطباعة الحرارية لطابعات الإيصالات و Sunmi (`barcode_print_designer.dart` & `printer_service.dart`):**
  - دعم الطباعة المباشرة لطابعات Sunmi والإيصالات الحرارية عبر `SunmiPrinter.printText` وطباعة رمز الـ 2D/QR Code عبر `SunmiPrinter.printQRCode` وتمرير شفرات Code 128 / Code 39 الهاردويرية.

---

## 53. تطوير وتحديث منظومة القيود المحاسبية اليدوية (Journal Entries System) وتكامل الطباعة والتصدير والـ MVVM (أغسطس 2026)

* **الواجهات والأدوات التفاعلية المخصصة (Views & Custom UserControls):**
  - **صفحة القيود اليومية ([JournalEntryPage.xaml / .vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/JournalEntryPage.xaml)):**
    - بناء واجهة متقدمة لإدارة القيود المحاسبية بنمط MVVM كامل.
    - **شريط علوي متكامل:** أزرار قيد جديد (`F2`)، تحديث (`F5`)، حفظ (`Ctrl + S`)، ترحيل (`Ctrl + D`)، إلغاء الترحيل، موازنة تلقائية، طباعة مباشرة مع اختيار الطابعة (`Ctrl + P`)، وتصدير PDF (`📤`).
    - **قائمة القيود الجانبية (Collapsible Sidebar):** قائمة جانبية قابلة للطي والإظهار السلس لعرض القيود المسجلة مع شارات الحالة (مرحل / قيد الانتظار) والترقيم الصفحي (Pagination).
    - **محرر القيد والجدول:** ترويسة التاريخ والبيان العام، جدول تفاصيل السطور التفاعلي، وصندوق إجماليات المدين والدائن الموزون مع مؤشر فرق الاتزان الملون لحظياً.
  - **أداة سطر القيد المخصصة ([JournalRowControl.xaml / .vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/JournalRowControl.xaml)):**
    - تحويل سطور القيد إلى `UserControl` مخصص فائق الاستجابة والخفة دون الاعتماد على مشاكل DataGrid الافتراضية.
    - تثبيت عرض حقل الحساب على `Width="280"` لمنح وضوح تام للاسم ورقم الحساب، وجعل حقل البيان متمدداً تلقائياً (`Width="*"`) لاستغلال كامل المساحة عند تكبير الشاشة.
    - توسيط مبالغ المدين والدائن في منتصف الخانات (`TextAlignment="Center"` و `HorizontalContentAlignment="Center"`).
    - ضبط الهوامش والبادينج الداخلي (`Padding="8,4"` و `MinHeight="46"`) لحل مشكل14. **📱 التجاوب الكامل مع كافة أحجام شاشات الموبايل (Full Mobile Responsiveness & Adaptive UI):**
    - **شاشة تسجيل الدخول [LoginScreen](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/login_screen.dart):** تكيف الهوامش وأحجام الخطوط والشعار مع الشاشات الضيقة (< 400px)، وتأمين الواجهة بـ `SafeArea` و `SingleChildScrollView` لمنع أي RenderFlex Overflow عند ظهور لوحة المفاتيح.
    - **كروت المؤشرات [KpiCardWidget](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/kpi_card_widget.dart):** إضافة `FittedBox` التلقائي لتقليص حجم المبالغ المالية الكبيرة تلقائياً داخل البطاقة دون الخروج عن الإطار.
    - **أشرطة التصفية والتقارير:** تزويد جميع الأشرطة العلوية بالتمرير الأفقي السلس `SingleChildScrollView(scrollDirection: Axis.horizontal)`, وتنسيق بطاقات الفواتير والأصناف والديون عبر `Wrap` التلقائي لمنع تداخل النصوص.
    - **الرسوم البيانية [SalesChartWidget](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/sales_chart_widget.dart):** ضبط الترويسة ومفتاح الألوان عبر `Wrap` لتتكيف تلقائياً مع الشاشات الضيقة.

---

## 78. تحديثات وتطويرات نظام إدارة الإجازات ومباشرة العمل (HR Leaves & Resumptions) بنظام WPF

### 📌 الأهداف والتطوير المنفذ:
1. **معالجة مزامنة وتحديد اسم الموظف بالقائمة المنسدلة (`SearchableDropdown`):**
   - **المشكلة السابقة:** عند الضغط على أي سطر إجازة في الجدول، كانت البيانات تتحمل في اللوحة الجانبية، ولكن اسم الموظف في القائمة المنسدلة الذكية `EmployeeDropdown` يظل ثابتاً ولا يعكس اسم الموظف صاحب السجل المختار.
   - **السبب الجذري:** كان موجه التحديد `SelectedLeave` يستدعي فقط دالة احتساب الرصيد `LoadLeaveBalance` دون تحديث الخاصية المرتبطة بالقائمة `SelectedEmployeeForLeave`.
   - **الحل الجذري:**
     - تحديث [HRLeavesViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRLeavesViewModel.vb) بإضافة دالة `LoadSelectedLeaveDetails`: تبحث عن كائن الموظف المطابق لـ `Leave.EmployeeID` من قائمة الموظفين `Employees` وتعيينه في `SelectedEmployeeForLeave`، مما يطلق حدث التغيير `OnSelectedItemChanged` في أداة `SearchableDropdown` ويقوم بتحديث نص صندوق البحث `SearchBox.Text` فورياً باسم الموظف.
     - في [HRLeavesPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRLeavesPage.xaml.vb): استدعاء `ExpandSidePanel()` تلقائياً عند تحديد أي سجل لفتح اللوحة الجانبية بسلاسة وإظهار كافة تفاصيل الإجازة والمباشرة.

2. **إضافة زر مخصص "جديد / مسح" (New Record Creation):**
   - إضافة زر "➕ جديد / مسح" في اللوحة الجانبية وزر "➕ إجازة جديدة" في الهيدر العلوي لشاشة [HRLeavesPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRLeavesPage.xaml).
   - تنفيذ أمر `NewLeaveCommand` (`ExecuteNewLeave`):
     - تصفير `SelectedLeave` وتهيئته إلى وضع الإضافة الجديد (`LeaveID = 0`).
     - إنشاء كائن `NewLeave` جديد بالقيم الافتراضية، وتصفير `SelectedEmployeeForLeave`.
     - تصفير حقول مباشرة العمل وملاحظاتها وتصفير أيام التأخير.
     - إطلاق حدث `RequestClearDropdown` الموجه إلى واجهة `HRLeavesPage.xaml.vb` لاستدعاء `EmployeeDropdown.ClearSelection()` لتفريغ أداة الاختيار تماماً لتمكين تسجيل موظف جديد.

3. **إمكانية تعديل السجل الحالي وتحديث البيانات (In-place Record Editing):**
   - **ترقية النموذج [EmployeeLeave.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/HR/EmployeeLeave.vb):** تم توريث النموذج من `BaseViewModel` وتطبيق نمط `SetProperty` لكافة الحقول (LeaveID, EmployeeID, LeaveTypeID, StartDate, EndDate, DaysCount, Reason, Notes, Status, ResumptionDate, ResumptionNotes, DelayDays) لدعم الربط ثنائي الاتجاه (Two-Way Data Binding) اللحظي.
   - **الزر الديناميكي للحفظ:** يتحول الزر تلقائياً إلى "💾 حفظ التعديلات" بلون كهرماني/أزرق مع إظهار شارة "✏️ وضع التعديل (سجل رقم #...)" عند تحديد سجل قائم (`LeaveID > 0`)، ويتحول إلى "✈️ تسجيل واعتماد الإجازة" عند إضافة سجل جديد.
   - **زر الإجراء السريع بالجدول:** إضافة زر "✏️ تعديل" في سطر كل إجازة داخل [LeaveRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/LeaveRowControl.xaml) و [LeaveRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/LeaveRowControl.xaml.vb) لاختيار السجل وفتح لوحة التعديل فوراً.
   - **حفظ الإجازة والمباشرة:**
     - في `HRLeavesViewModel.SaveLeave()`: في حال `LeaveID > 0` يتم إرسال معرف السجل للإجراء المخزن `[HR].[sp_Leave_Save]` لتحديث بيانات الإجازة والسبب والتواريخ، وتحديث الجدول تلقائياً.
     - في `HRLeavesViewModel.RecordResumption()`: تسجيل مباشرة العمل وتحديث تاريخ العودة الفعلي وملاحظات المباشرة وأيام التأخير وتحديث حالة الموظف بالدوام عبر `[HR].[sp_Leave_RecordResumption]`.

4. **إدارة وتطبيق الصلاحيات الأمنية (Role-Based Access Control):**
   - ربط إمكانية الحفظ والتعديل والمباشرة بنظام الصلاحيات العام للمستخدم الحالي عبر `CurrentPermissions` و `LoadPermissions("HRLeaves")`.
   - توفير خصائص الصلاحيات الصارمة: `CanAdd`, `CanEdit`, `CanDelete`, `CanPrint`, `CanSaveLeave`, `CanRecordResumption`.
   - إظهار شريط تنبيهي واضح للمستخدمين الذين يملكون صلاحية القراءة فقط ("⚠️ لديك صلاحية القراءة فقط، لا يمكنك تعديل أو إضافة إجازات") مع تعطيل أزرار الحفظ والمباشرة تلقائياً.

5. **الالتزام الكامل بالهيكل المعماري للإجراءات المخزنة (Stored Procedures Compliance):**
   - الالتزام الصارم باستدعاء كافة الإجراءات المخزنة الخاصة بمخطط `[HR]` حصراً عبر الفئة المركزية [StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb) دون أي نصوص SQL مدمجة (Hardcoded SQL) داخل الخدمات أو الـ ViewModels:
     - `Helpers.StoredProcedures.SP_HR_LEAVE_GETALL` ⬅️ جلب سجلات الإجازات والمباشرات.
     - `Helpers.StoredProcedures.SP_HR_LEAVE_SAVE` ⬅️ إضافة وتعديل الإجازات.
     - `Helpers.StoredProcedures.SP_HR_LEAVE_RECORDRESUMPTION` ⬅️ تسجيل واعتماد مباشرة العمل.
     - `Helpers.StoredProcedures.SP_HR_LEAVE_GETBALANCE` ⬅️ احتساب الرصيد المتبقي والمستهلك آلياً.
     - `Helpers.StoredProcedures.SP_HR_LEAVETYPE_GETALL` ⬅️ جلب أنواع الإجازات الرسمية.

---

## 79. ضبط توجيه الدومين المتعدد (Multi-Tenant Routing) لرابط https://vegtablity.vegtablity.cc وموقف الاعتماد والتشغيل

### 📌 الأهداف والتطوير المنفذ:
1. **توجيه النطاق `https://vegtablity.vegtablity.cc` إلى قاعدة بيانات [VegtablityDB]:**
   - **الخادم الخلفي FastAPI ([database.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/database.py) & [reports.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/reports.py) & [auth.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/auth.py)):**
     - تم تحديث مصفوفة الأسماء المستعارة `DATABASE_ALIASES` لتشمل:
       - `vegtablity.vegtablity.cc` ⬅️ `VegtablityDB`
       - `veg.vegtablity.cc` ⬅️ `VegtablityDB`
       - `vegtablity.cc` ⬅️ `VegtablityDB`
     - تم ضبط اسم قاعدة البيانات الاحتياطية الافتراضية `DB_NAME` في حال عدم وجود أي ساب دومين لتكون `VegtablityDB` بدلاً من `WashaDB`.
     - تم التحقق من سلامة وعزل كافة الشركات الأخرى (`washa` ⬅️ `WashaDB`, `jawhara` ⬅️ `JawharaDB`, `zatter` ⬅️ `zatterDB`, `oman` ⬅️ `OmanCustmerDB`) دون أي تداخل أو تأثير على قواعد بياناتهم أو إعداداتهم.
   - **تطبيق الويب للمديرين Flutter Web ([app_config.dart](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/core/app_config.dart) & [reports_provider.dart](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/providers/reports_provider.dart)):**
     - تم تحديث دالة `detectDefaultCompany`: تحليل الساب دومين الأول؛ فإذا كان `vegtablity` أو `veg` يتم اختيار معرف شركة الخضار الرئيسية `VegtablityDB` تلقائياً.
     - إضافة دالة `isDedicatedCompanySubdomain()`: معالجة مشكلة الكاش القديم (Stale Cache) بـ `SharedPreferences`, بحيث يتم تجاوز أي معرف شركة مخزن محلياً إذا كان المستخدم يتصفح نطاقاً فرعياً مخصصاً لشركة معينة، لضمان استعراض قاعدة بيانات `VegtablityDB` دائماً وبشكل قطعي.

2. **القاعدة الأساسية في جلب التقارير المالية (Posted Journal Entries):**
   - التأكيد البرمجي والمحاسبي في استعلامات النظام وتقارير الأرباح والخسائر وقوائم الدخل وميزان المراجعة على أن **القاعدة الأساسية في جلب البيانات المالية هي جدول القيود اليومية المرحلة** `[Accounting].[JournalDetails]` مع شرط الترحيل الإلزامي `IsPosted = 1` لضمان صحة وسلامة الأرقام المحاسبية المعتمدة.

3. **موقف الاعتماد وحالة بيئة الإنتاج الحالية (Current Deployment Status):**
   - **حالة الكود والملفات:** تم استكمال وتنفيذ كافة التعديلات والتطويرات البرمجية أعلاه في الكود المصدري، وبناء واختبار تطبيق WPF بنجاح عبر MSBuild وخلوه تماماً من أية أخطاء (0 Errors).
   - **موقف العميل والاعتماد الفعلي:** **لم يقم المستخدم باعتماد الإضافات والتعديلات الأخيرة للنشر الحي، وتم الإبقاء على الوضع الحالي المشغل في بيئة الإنتاج كما هو**، مع توثيق كافة التفاصيل والحلول في هذا الملف لتبقى مرجعاً جاهزاً عند الرغبة في الاعتماد والنشر المستقبلي.
  - حساب فوري وتحديث حي لإجماليات المدين والدائن وفارق الاتزان ولون الحالة (`DifferenceFormatted`, `DifferenceColor`).
  - التحقق الصارم من قواعد القيود المحاسبية قبل الحفظ (سطرين على الأقل، اتزان المدين والدائن، اختيار الحسابات لكافة الأسطر، ومنع القيود الصفرية، وتنظيف الأسطر الفارغة تلقائياً).
  - معالجة التحديث السلس لتفادي تجميد الواجهة أثناء التحميل وإعادة جلب البيانات.

* **محرك الطباعة المباشرة واختيار الطابعة ([JournalPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/JournalPrinter.vb)):**
  - بناء محرك طباعة مستقل لسندات القيود اليومية بالاعتماد على `System.Drawing.Printing.PrintDocument` و `System.Windows.Forms.PrintDialog`.
  - إظهار نافذة إعدادات وخيارات الطابعة القياسية لتحديد الطابعة وعدد النسخ وخيارات الورق.
  - تخطيط هندسي دقيق لسند القيد على ورق A4 يشمل:
    1. ترويسة وشعار الشركة وبيانات التواصل.
    2. صندوق عنوان السند ورقم القيد والتاريخ والحالة والبيان العام.
    3. جدول الحسابات والبيان والمدين والدائن بتنسيق عالي الدقة يدعم اللغة العربية (RTL).
    4. صندوق الإجماليات وحالة اتزان القيد.
    5. صناديق الاعتماد والتوقيعات الرسمية (المحاسب، المراجعة والتدقيق، اعتماد المدير).
    6. دعم الترقيم والطباعة متعددة الصفحات تلقائياً للقيود الطويلة.

* **تصدير ملفات PDF ([ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb)):**
  - تخصيص زر التصدير `📤` لحفظ واستخراج القيد كملف PDF رقمي عبر `SaveFileDialog` باستخدام مكتبة `PdfSharp`.

* **تحسين الستايل العام والقوالب ([Styles.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Resources/Styles.xaml)):**
  - تحديث `ModernTextBoxStyle` و `ModernPasswordBoxStyle` بربط `Padding="{TemplateBinding Padding}"` و `VerticalAlignment="{TemplateBinding VerticalContentAlignment}"` على `PART_ContentHost` لضمان توسيط النصوص ومنع اقتطاع الخطوط السفلية في جميع حقول النظام.

* **اختصارات لوحة المفاتيح المعتمدة:**
  - **`F2`**: قيد جديد فارغ.
  - **`F5`**: تحديث البيانات وإعادة تحميل قائمة القيود.
  - **`Ctrl + S`**: حفظ القيد المحاسبي.
  - **`Ctrl + D`**: ترحيل القيد إلى الدفتر العام.
  - **`Ctrl + P`**: فتح نافذة إعدادات واختيار الطابعة والطباعة المباشرة.

---

## 54. تحديثات وتوحيد جرد وتسوية الكاش للوردية وتثبيت حساب الصندوق على 1101 (أغسطس 2026)

* **تثبيت وتحديد حساب الكاش الرئيسي (Cash Account Anchoring):**
  - تم توجيه وتثبيت حساب الصندوق النقدي حصراً على كود الحساب **`1101`** و **`1101%`** في كافة الإجراءات المخزنة ونظام الـ API وواجهات الديسكتوب وتطبيق الفلاتر، بصرف النظر عن اختلاف وتغيير اسم الحساب (سواء كان اسمه `Cash` أو `الصندوق الرئيسي` أو `كاش الخزينة`).
  - تم عزل الحسابات البنكية وحسابات الشبكة K-Net (مثل الحساب `1102` أو الحسابات غير النقدية) ومنع احتسابها ضمن الكاش الورقي للدرج، لضمان تطابق الجرد الفعلي مع النقدية الملموسة في الدرج.

* **تعديلات قاعدة البيانات (`SQL Server Stored Procedures`):**
  - **الإجراءان المخزنان ([sp_Shift_GetSummary_and_Close.sql](file:///d:/VB.NET/backup/Vegtablity/SQL/sp_Shift_GetSummary_and_Close.sql) & [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql)):**
    - تم تحديث `[Sales].[sp_Shift_GetSummary]` و `[Sales].[sp_Shift_Close]` ليحصرا المبيعات والمشتريات النقدية المسددة بالدرج `@TotalPaidSalesCash` و `@TotalPaidPurchasesCash` على الحساب `1101` ومشتقاته حصراً.
    - تم عزل مبيعات ومشتريات الشبكة والبطاقات في `@TotalPaidSalesNonCash` و `@TotalPaidPurchasesNonCash`.
    - ضبط معادلة الكاش المتوقع بالدرج بدقة:
      $$\text{ExpectedCash} = \text{StartingCash} + \text{TotalPaidSalesCash} - \text{TotalPaidPurchasesCash} + \text{ReceiptVouchers} - \text{PaymentVouchers}$$
    - قيد تسوية فرق الكاش (العجز / الزيادة) عند إغلاق الوردية يرحل آلياً إلى حساب الصندوق `1101` وحساب الأرباح/الإيرادات `412`.

* **تحديثات الواجهة الخلفية (`FastAPI Backend`):**
  - **خدمة الورديات ([shift_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/shift_service.py)):**
    - تحديث دالة `get_shift_summary` لتعيين كاش المبيعات `TotalCashSales`، ومبيعات الشبكة `TotalKnetSales` / `TotalNonCashSales`، وكاش المشتريات `TotalCashPurchases`، والمشتريات غير النقدية `TotalNonCashPurchases`.
    - ربط وتطبيق معادلة الكاش المتوقع `ExpectedCash` بدقة واحتساب فارق الجرد `Difference`.
  - **مخطط البيانات ([shift.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/shift.py)):**
    - تحديث نموذج الاستجابة `ShiftSummaryResponse` ليتضمن الحقول المالية الجديدة مع قيم افتراضية متوافقة.

* **تحديثات تطبيق الفلاتر (`Flutter App`):**
  - **شاشة إغلاق الوردية ([close_shift_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/close_shift_screen.dart)):**
    - **بطاقة تسوية وجرد الكاش بالدرج (`cs_cash_drawer_calc`)**: أصبحت تعرض كاش المبيعات المحصل فقط `(+) مبيعات كاش محصلة`، وكاش المشتريات `(-) مشتريات كاش مدفوعة`، وسندات القبض `(+)` والصرف `(-)`، ومبلغ الكاش المتوقع بالدرج وحقل إدخال الكاش الفعلي واحتساب العجز/الفائض لحظياً.
    - **بطاقة ملخص المبيعات (`cs_sales_summary`)**: تعرض إجمالي المبيعات، وتفصيل المبيعات النقدية (كاش)، ومبيعات الشبكة والبطاقات (K-Net)، والآجل المتبقي.
    - **بطاقة ملخص المشتريات (`cs_purchases_summary`)**: تعرض إجمالي المشتريات، والمشتريات النقدية (كاش)، والمشتريات غير النقدية، والآجل المتبقي.
    - **بطاقة تفاصيل طرق الدفع**: تعرض التقسيم المفصل لجميع وسائل الدفع بالوردية.
  - **ملف الترجمة واللغات ([app_localizations.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/core/localization/app_localizations.dart)):**
    - إضافة النصوص ومفاتيح الترجمة `cs_cash_sales_label`, `cs_knet_sales_label`, `cs_cash_purchases_label`, `cs_non_cash_purchases_label`, `cs_add_cash_sales`, `cs_sub_cash_purchases` باللغتين العربية والإنجليزية.
  - **مصمم تقرير الوردية الحراري ([shift_report_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/shift_report_print_designer.dart)):**
    - تحديث منطق الطباعة الحرارية (لطابعات Sunmi وطابعات ESC/POS المكتبية) لخصم مشتريات الكاش من النقدية المتوقعة وفصل مبيعات الكاش عن مبيعات الشبكة.

* **تحديثات تطبيق سطح المكتب (`WPF Desktop App`):**
  - **نموذج البيانات ([Shift.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/Shift.vb)):**
    - إضافة خصائص `TotalCashSales`, `TotalNonCashSales`, `TotalKnetSales`, `TotalCashPurchases`, `TotalNonCashPurchases`.
  - **متحكم الورديات ([ShiftsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ShiftsViewModel.vb)):**
    - تحديث معالجة ملخص الوردية، وتثبيت فحص حساب الكاش على كود الحساب `1101` واستبعاد حسابات البنوك والشبكة.
  - **واجهة العرض ([ShiftsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ShiftsPage.xaml)):**
    - تحديث ترويسة أقسام الإيرادات والمدفوعات لعرض إجمالي المبيعات وإجمالي المشتريات، مع إبراز كارت التدفق النقدي الفعلي بالدرج.

---

## 55. سكربتات بناء جميع نسخ Flutter دفعة واحدة (`Android APK + Windows Desktop Build Scripts`) (أغسطس 2026)

* **سكربت الدُفعات التنفيذي ([build_all.bat](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/build_all.bat)):**
  - بناء سكربت تنفيذي بنقرة واحدة (Double Click) يقوم بـ:
    1. تحديث وجلب حزم المشروع عبر `flutter pub get`.
    2. بناء نسخة أندرويد واشا `flutter build apk --flavor washa --release` لإنتاج `app-washa-release.apk`.
    3. بناء نسخة أندرويد الجوهرة `flutter build apk --flavor jawhara --release` لإنتاج `app-jawhara-release.apk`.
    4. بناء نسخة الويندوز `flutter build windows --release` لإنتاج `vegtablity_app.exe`.
    5. فتح مجلدات المخرجات تلقائياً بعد اكتمال البناء.

* **سكربت PowerShell المتقدم ([build_all.ps1](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/build_all.ps1)):**
  - سكربت PowerShell يدعم بناء نسختي الأندرويد والويندوز مع مخرجات ملونة وتنسيق UTF-8 وفتح المجلدات تلقائياً.

---

## 56. إعداد نظام الـ Product Flavors لشركتي واشا والجوهرة (`Washa & Jawhara App Variants`) (أغسطس 2026)

* **تهيئة Gradle للأندرويد ([build.gradle.kts](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/android/app/build.gradle.kts)):**
  - إضافة `flavorDimensions += "default"` وتعريف نسختين منفصلتين:
    1. **نسخة `washa`:**
       - **Application ID:** `com.example.vegtablity_app` (الاحتفاظ بالمعرف الأصلي لمنع تعارض التثبيت والتحديثات).
       - **App Name (`@string/app_name`):** "واشا POS".
    2. **نسخة `jawhara`:**
       - **Application ID:** `com.jawhara.vegtablity_app` (معرف مستقل تماماً يتيح التثبيت جنباً إلى جنب على نفس الجهاز).
       - **App Name (`@string/app_name`):** "الجوهرة POS".
  - تحديث [AndroidManifest.xml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/android/app/src/main/AndroidManifest.xml) لاعتماد `android:label="@string/app_name"`.

* **توجيه الـ API التلقائي حسب الـ Flavor ([api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart)):**
  - اعتماد المتغير `appFlavor` من `package:flutter/services.dart` لتحديد سيرفر الاتصال ديناميكياً:
    - نسخة **`jawhara`** تتصل تلقائياً بسيرفر الجوهرة: `185.216.203.50:8001`.
    - نسخة **`washa`** (والافتراضي) تتصل بسيرفر واشا: `185.216.203.50:8000`.

* **أوامر التشغيل والبناء لكل شركة:**
  - **تشغيل في بيئة التطوير (Debug Run):**
    - تشغيل واشا: `flutter run --flavor washa`
    - تشغيل الجوهرة: `flutter run --flavor jawhara`
  - **بناء حزمة APK النهائية (Release APK):**
    - بناء واشا: `flutter build apk --flavor washa --release`
    - بناء الجوهرة: `flutter build apk --flavor jawhara --release`
  - **بناء حزمة Windows Desktop النهائية:**
    - بناء واشا: `flutter build windows --release --dart-define=FLAVOR=washa`
    - بناء الجوهرة: `flutter build windows --release --dart-define=FLAVOR=jawhara`

---

## 57. ديناميكية عنوان القائمة الجانبية (اسم الشركة + POS) وعرض رقم الوردية المفتوحة (أغسطس 2026)

* **عرض اسم الشركة ديناميكياً في الـ Sidebar ([home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)):**
  - استبدال العنوان الثابت `Vegtablity POS` بعنوان ديناميكي يستقبل اسم الشركة المحفوظ من `SettingsProvider` المحمل مسبقاً من `CompanySettings` (`<CompanyName> POS`) دون استدعاءات إضافية متكررة للـ API.
  - إضافة خاصية `companyName` والتخزين المحلي `cached_company_name` في [SettingsProvider](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/settings_provider.dart) للظهور الفوري حتى في وضع عدم الاتصال.

* **عرض رقم الوردية المفتوحة أسفل اسم المستخدم:**
  - إضافة بادج تفاعلي أنيق داخل `DrawerHeader` يعرض:
    - في حال وجود وردية مفتوحة: أيقونة خضراء مع نص `الوردية رقم: #X` (`Shift No: #X`).
    - في حال عدم وجود وردية: أيقونة تنبيه مع نص `لا توجد وردية مفتوحة` (`No Active Shift`).
  - تحديث [ShiftProvider](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/shift_provider.dart) لتحميل رقم وحالة الوردية من الذاكرة المحلية `active_shift_id` فورياً عند بدء التطبيق والتحقق من السيرفر في الخلفية.

* **تعريب عناصر القائمة الجانبية والشاشة الرئيسية بالكامل ([app_localizations.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/core/localization/app_localizations.dart)):**
  - إضافة مفاتيح الترجمة لعناصر السايد بار وبطاقات الشاشة الرئيسية باللغتين العربية والإنجليزية:
    - `home_drawer_stocktake`: "جرد المخزون (مسودة)" / "Stock Take (Draft)"
    - `home_drawer_wastage`: "إهلاك بضاعة (الهالك)" / "Wastage / Damaged Goods"
    - `home_drawer_recipes`: "وصفات المنتجات والتصنيع" / "Product Recipes & Manufacturing"
    - `home_classic_recipes`: "وصفات المنتجات" / "Product Recipes"

---

## 58. تفعيل وتخصيص تعديل الفواتير غير المرحلة (Sales & Purchases) وإدارتها في التطبيق (أغسطس 2026)

* **خيار جديد في الإعدادات العامة ([settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart)):**
  - إضافة خيار `pref_allow_edit_unposted_invoices` (تفعيل تعديل الفواتير غير المرحلة لهذا الجهاز).
  - يُحفظ الإعداد محلياً في `SharedPreferences` للتحكم في الصلاحية على مستوى كل جهاز كاشير.

* **تعديل الفواتير من شاشة البحث ([invoice_lookup_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/invoice_lookup_screen.dart)):**
  - عند البحث عن فاتورة، إذا كان الإعداد مفعلاً والفاتورة غير مرحلة (`IsPosted != true`)، يظهر زر "تعديل الفاتورة ✏️" ليتم فتح الفاتورة بكافة أصنافها وكمياتها وبياناتها في شاشة الـ POS.
  - عند حفظ التعديل، يتم تحديث بيانات الفاتورة وإعادة عرضها في شاشة البحث فورياً.

* **تعديل الفواتير من تقرير الفواتير اليومية ([daily_invoices_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_invoices_screen.dart)):**
  - في نافذة تفاصيل الفاتورة، يظهر زر "تعديل الفاتورة ✏️" إذا كانت الفاتورة غير مرحلة، مع فتحها للتعديل وتحديث إجماليات التقرير اليومي تلقائياً.

* **دعم وضع التعديل وتقسيم طرق الدفع في شاشة الـ POS ([pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart) & [pos_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart)):**
  - استقبال `editingInvoice` وتعبئة السلة `loadInvoiceIntoCart` بالأصناف والكميات والأسعار والخصومات والعميل/المورد.
  - دعم استرجاع وتعديل تقسيم طرق الدفع السابقة (`PaymentSplits`) داخل حوار الدفع.
  - إرسال المعامل `InvID` إلى الـ API لحفظ التعديل تحت نفس رقم الفاتورة دون إنشاء فاتورة مكررة.

* **تحديث الـ Backend و SQL بالتوافق الكامل مع كافة الإصدارات السابقة ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) & [db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py)):**
  - الإجراء المخزن `[Sales].[sp_Invoice_Save_XML]` يدعم تحديث الرأس والتفاصيل وحذف وإعادة إدراج `[Sales].[InvoicePaymentSplits]` عند تمرير `@InvID > 0`.
  - تحديث [invoice_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/invoice_service.py) و [invoices.py Schema](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/invoices.py) لدعم `InvID: Optional[int] = 0`.

---

## 59. منظومة التحديث التلقائي الشاملة (In-App Auto Update) وتشفير بيانات الاتصال بـ AES-256 (أغسطس 2026)

تم بناء منظومة تحديث تلقائي سحابية موحدة وذكية لكافة المنصات والأنظمة (WPF Desktop، Flutter Android APK، و Windows Flutter) مع تشفير مشدد لبيانات الاتصال بقواعد البيانات لمنع أي تسريب أو وصول غير مصرح به.

### أ- تشفير بيانات الاتصال واستيراد اسم قاعدة البيانات خارجياً بـ AES-256 ([DatabaseHelper.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/DatabaseHelper.vb)):
* **تشفير قالب السيرفر داخلياً:** تم تشفير وإخفاء عنوان السيرفر (`185.216.203.50,1422`) واسم المستخدم وكلمة المرور داخلياً في ثابت مشفر (`ENCODED_CONN_TEMPLATE`) لحمايتها من الاستخراج.
* **استيراد اسم قاعدة البيانات فقط من الخارج:** ملف `dbconfig.dat` الخارجي يحتوي **فقط على اسم قاعدة البيانات** (مثل `WashaDB` أو `JawharaDB` أو `VegtablityDB` أو `zatterDB` أو `OmanCustmerDB`) مشفراً بخوارزمية AES-256 (Key 32 bytes + IV 16 bytes).
* **إلغاء القيم الافتراضية (Strict Error Handling):**
  - إذا لم يوجد ملف `dbconfig.dat` بجوار ملف التشغيل، يرمي النظام فوراً `FileNotFoundException` صريح يمنع تشغيل البرنامج ويطلب ملف التهيئة الخاص بالشركة.
  - تم تجهيز المجلد `d:\VB.NET\backup\Vegtablity\TenantConfigs\` بكافة ملفات التهيئة المشفرة الجاهزة للشركات.

### ب- التحديث التلقائي لبرنامج الـ WPF مع Inno Setup ([AutoUpdateService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/AutoUpdateService.vb)):
* **الفحص والمقارنة التلقائية:** عند فتح شاشة تسجيل الدخول [LoginWindow.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/LoginWindow.xaml.vb) أو الشاشة الرئيسية [DashboardWindow.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/DashboardWindow.xaml.vb)، يتصل البرنامج بـ `GET /updates/check?platform=wpf&flavor=<Flavor>&current_version=<Version>`.
* **واجهة التحديث التفاعلية ([UpdateAvailableDialog.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/UpdateAvailableDialog.xaml)):** عرض رقم الإصدار الجديد وملاحظات التحديث وشريط تقدم التحميل بالنسبة المئوية.
* **التثبيت الصامت الذكي:** يقوم بتنزيل ملف الـ `Setup.exe` إلى `%TEMP%` وتشغيله بالوضع الصامت `/SILENT /CLOSEAPPLICATIONS` واستبدال الملفات دون مساس بملف `dbconfig.dat` الخاص بالعميل.
* **تكامل Inno Setup:** استخدام خاصية `Flags: onlyifdoesntexist uninsneveruninstall` لملف `dbconfig.dat` في سكريبت التثبيت لضمان الحفاظ على قاعدة بيانات العميل للأبد أثناء التحديثات التلقائية.

### ج- التحديث التلقائي لتطبيق Flutter للموبايل والويندوز ([update_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/update_service.dart)):
* **قراءة الإصدار الديناميكي:** استخدام حزمة `package_info_plus` لقراءة `version` و `version_code` تلقائياً من [pubspec.yaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/pubspec.yaml) دون الحاجة لتعديل الكود البرمجي عند كل إصدار.
* **تنزيل وتثبيت الـ APK مباشرة ([update_dialog.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/update_dialog.dart)):** تنزيل حزمة الـ APK مع شريط تقدم تفاعلي وتشغيل معالج التثبيت فوراً عبر مكتبة `open_filex`.
* **الفحص الصامت واليدوي:** فحص صامت مع تأخير ثانيتين عند تشغيل [HomeScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)، وزر فحص يدوي في شاشة الإعدادات العامة [GeneralSettingsScreen](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart).

### د- مركز التحكم والتحديثات بالخادم الخلفي ([VegtablityApi](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi)):
* **قاعدة بيانات التحديثات ([updates_manifest.json](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/data/updates_manifest.json)):** ملف JSON مركزي يحدد الإصدارات ورابط التنزيل وملاحظات التحديث لكل منصة (`wpf`, `android`, `windows_flutter`) ولكل شركة (`washa`, `jawhara`, `vegtablity`, `zatter`, `oman`).
* **مقارنة الإصدارات الدقيقة ([update_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/update_service.py)):** خوارزمية تطبيع أرقام الإصدارات لـ 4 خانات عددية (`2.1.0` vs `2.1.0.0`) لمنع تكرار طلب التحديث بعد التثبيت.
* **مسارات الـ API المباشرة ([updates.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/updates.py)):**
  - `GET /updates/check`: فحص التحديثات والمقارنة.
  - `GET /updates/manifest`: جلب ملف الـ Manifest الكامل.
  - `POST /updates/publish`: نشر تحديث جديد بضغطة زر.
  - استضافة ملفات التثبيت الثابتة عبر مسار `/static/updates/`.

---

## 60. أداة تفاصيل سطور الأصناف الجديدة (InvoiceItemRowControl) وإحلالها في فواتير المبيعات (أغسطس 2026)

تم إنشاء وتطوير عنصر تحكم مخصص حديث `InvoiceItemRowControl` يحل محل جدول الـ `DataGrid` القديم في صفحة فواتير المبيعات [SalesInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml)، مدمجاً بكافة آليات البحث الذكي والتحقق الصارم والتنقل السريع.

### أ- البنية المعمارية للأداة ([InvoiceItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/InvoiceItemRowControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/InvoiceItemRowControl.xaml.vb)):
* **كود الصنف (الباركود):** `TextBox` مخصص للبحث الفوري؛ عند الضغط على Enter يتم البحث في قائمة الأصناف:
  - إذا تم العثور على الصنف، يتم تعبئة بياناته فوراً ونقل المؤشر إلى خانة **الكمية**.
  - إذا لم يتم العثور عليه بالباركود، يتم نقل التركيز تلقائياً إلى خانة **اسم الصنف** لإتاحة البحث بالاسم.
* **اسم الصنف ([SearchableDropdown.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml)):** أداة البحث المنسدلة الذكية للبحث الفوري بالاسم أو الكود، وتعبئة بيانات الصنف والانتقال إلى **الكمية**.
* **عروض الأسعار المخصصة أولاً عبر Stored Procedure:**
  - يتم استدعاء الإجراء المخزن المعتمد `sp_Quotation_GetActivePrice` لفحص وتطبيق سعر عرض السعر النشط الخاص بالعميل أولاً، مع إشعار المستخدم عبر Snackbar. وفي حال عدم وجود عرض سعر، يتم اعتماد السعر الافتراضي `SalePrice`.
* **الوحدة:** حقل قراءة فقط لعرض وحدة قياس الصنف.
* **الكمية:** 
  - دعم الكسور العشرية دون فرض أصفار وهمية إجبارية (`StringFormat=\{0:0.###\}`).
  - تحديد النص بالكامل `SelectAll()` عند الدخول للخلية `GotFocus` لاستبدال القيمة فور بدء الكتابة ومنع تكرار الفاصلة العشرية.
  - منع كتابة أي حروف غير رقمية مع السماح بفاصلة عشرية واحدة فقط عبر `PreviewTextInput`.
  - الضغط على Enter ينقل المؤشر إلى **سعر الوحدة**.
* **سعر الوحدة:** إدخال رقمي مرن، والضغط على Enter ينقل المؤشر إلى **الإجمالي**.
* **الإجمالي:** حقل قراءة فقط بخط عريض، والضغط على Enter يطلق حدث `RequestAddNewRow` لإنشاء سطر جديد والتركيز على الباركود فيه.
* **زر الحذف:** زر أحمر `❌` لحذف السطر وإعادة احتساب الإجماليات فورياً.

### ب- الدمج في صفحة فواتير المبيعات ([SalesInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml.vb)):
* تم استبدال الـ `DataGrid` بـ ترويسة أنيقة ثابتة وقائمة مرنة `ItemsControl` تحتوي على `InvoiceItemRowControl`.
* معالجة أحداث إضافة السطور والحذف وإعادة الحساب والتحقق من الكميات والأسعار الصفرية قبل الحفظ عبر `ValidateInvoiceItemsBeforeSave`.

---

## 61. تعميم أدوات تفاصيل الأصناف المخصصة على فواتير المشتريات وعروض الأسعار (أغسطس 2026)

تم بنجاح تعميم نمط عناصر التحكم المخصصة `UserControls` بدلاً من جداول الـ `DataGrid` القديمة عبر جميع شاشات الفواتير وعروض الأسعار في نظام سطح المكتب:

### أ- إحلال الأداة في فاتورة المشتريات ([PurchaseInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml.vb)):
* تم إحلال الأداة المعتمدة `InvoiceItemRowControl` في صفحة فواتير المشتريات بدلاً من جدول الـ `DataGrid` القديم.
* ربط ترويسة الأعمدة المتناسقة [كود الصنف / الباركود | اسم الصنف | الوحدة | الكمية | سعر الشراء | الإجمالي | حذف].
* ربط أحداث `InvoiceItemRow_RequestAddNewRow` و `InvoiceItemRow_RequestDeleteRow` و `InvoiceItemRow_AmountChanged`، وتحديث دالة `FocusLastRowBarcode()` لنقل التركيز لخانة الباركود في السطر الجديد فوراً.
* الاحتفاظ الكامل بآليات التحقق من الكميات وأسعار الشراء قبل الحفظ وتحديث الإجماليات اللحظية.

### ب- إنشاء أداة عروض الأسعار المخصصة ([QuoteItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/QuoteItemRowControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/QuoteItemRowControl.xaml.vb)):
* تم تصميم عنصر تحكم مخصص خفيف وسريع يلبي متطلبات عروض الأسعار بدون حقول كمية أو إجمالي زائدة:
  - **الأعمدة:** [كود الصنف (160px) | اسم الصنف عبر `SearchableDropdown` (*) | الوحدة (100px) | سعر العرض المقترح (140px) | زر الحذف ❌ (40px)].
  - **التوافقية المزدوجة:** دعم التزامن الآلي مع نموذجي `QuoteDetail` (عروض أسعار المبيعات - `SalePrice`) و `PurchaseQuoteDetail` (عروض أسعار المشتريات - `PurchasePrice`).
  - **دورة التنقل بـ Enter:**
    - الباركود $\rightarrow$ سعر العرض (إذا وُجد الصنف) أو قائمة البحث عن الصنف (إذا لم يوجد).
    - اسم الصنف $\rightarrow$ سعر العرض.
    - سعر العرض $\rightarrow$ إطلاق حدث `RequestAddNewRow` لإنشاء سطر جديد والتركيز التلقائي على الباركود الجديد.

### ج- إحلال الأداة في عروض أسعار المبيعات ([QuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/QuotePage.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/QuotePage.xaml.vb)):
* استبدال جدول الـ `DataGrid` بـ `ItemsControl` و `QuoteItemRowControl` مع ترويسة واضحة.
* ربط أزرار الإضافة والتنقل وإدارة السطور بدقة وسلاسة.

### د- إحلال الأداة في عروض أسعار المشتريات ([PurchaseQuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml.vb)):
* استبدال جدول الـ `DataGrid` بـ `ItemsControl` و `QuoteItemRowControl` مع ترويسة [سعر الشراء المقترح].
* دعم نموذج `PurchaseQuoteDetail` وتعيين سعر الشراء الافتراضي والتنقل السريع بالـ Enter.

---

## 62. كارت البحث والتصفية المتحرك وتطوير إجراء القيود اليومية (أغسطس 2026)

تم بنجاح تزويد قائمة القيود اليومية في شاشة القيود المحاسبية [JournalEntryPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/JournalEntryPage.xaml) بكارت بحث وتصفية متقدم وتفاعلي يدعم الحركة الانسيابية (`Animation`)، مع تحديث وتطوير الإجراء المخزن المعتمد في SQL Server مع الحفاظ الكامل على التوافق الرجعي 100%:

### أ- تطوير الإجراء المخزن ([38_sp_JournalEntry_GetPaged_Search.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/38_sp_JournalEntry_GetPaged_Search.sql)):
* تحديث الإجراء `[Accounting].[sp_JournalEntry_GetPaged]` في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) و [setup/SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/setup/SQLVegtablity.sql).
* إضافة معاملات اختيارية بـ `= NULL` (`@JournalNo`, `@SearchText`, `@IsPosted`, `@StartDate`, `@EndDate`) مع الحفاظ على الترقيم `OFFSET / FETCH NEXT` وحساب `@TotalCount OUTPUT`.
* دعم البحث الجزئي برقم القيد والبيان العام والفلترة بحالة الترحيل ونطاق التواريخ مع الاحتفاظ بالتوافقية الرجعية الكاملة للنسخ القديمة.

### ب- تطوير الخدمات ونموذج العرض ([JournalEntryViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/JournalEntryViewModel.vb) & [AccountingService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/AccountingService.vb)):
* تحديث دالة `AccountingService.GetPagedJournalHeaders` لتمرير المعاملات الاختيارية.
* تزويد الـ ViewModel بخصائص وأوامر الفلترة: `SearchJournalNo`, `SearchDescription`, `SearchStatusIndex`, `SearchDateFrom`, `SearchDateTo`, `IsDateFilterEnabled`, `IsFilterActive`, `ActiveFilterSummaryText`, `ApplyFilterCommand`, `ClearFilterCommand`, `ToggleFilterCardCommand`.

### ج- واجهة المستخدم والتحريك الانسيابي ([JournalEntryPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/JournalEntryPage.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/JournalEntryPage.xaml.vb)):
* زر تصفية أنيق `🔍 تصفية` في ترويسة القائمة مع شارة حمراء `نشط` عند تفعيل أي معيار تصفية.
* كارت تحكم قابل للطي والفتح مع `DoubleAnimation` انسيابي للارتفاع والشفافية (`CubicEase`).
* إدخال رقم القيد، البيان، حالة الترحيل، فلترة التاريخ، وزري تطبيق ومسح التصفية، مع دعم البحث بالضغط على `Enter`.
* شريط تنبيه النتائج النشطة أعلى قائمة القيود مع زر إلغاء سريع.

---

## 63. شجرة الحسابات الهرمية التفاعلية وترقيم السندات بالصفحات (أغسطس 2026)

تم ابتكار وبناء عنصر تحكم تفاعلي هرمي متكامل لشجرة دليل الحسابات `AccountTreeControl` ليحل محل الجداول المسطحة التقليدية، لتمثيل الشجرة المحاسبية بأسلوب هرمي بديهي متعدد المستويات (المستوى 0: الرئيسي، المستوى 1: الفرعي، المستوى 2: المجموعات، والمستويات التفصيلية اللاحقة):

### أ- البنية الهيكلية والبرمجية لشجرة الحسابات ([AccountTreeControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AccountTreeControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AccountTreeControl.xaml.vb)):
* **كائن العقدة الهرمية ([AccountNode.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/AccountNode.vb)):**
  - بناء كائن `AccountNode` المرن الذي يحمل بيانات الحساب، ومستوى الحساب `AccountLevel`، وقائمة الأبناء `Children As ObservableCollection(Of AccountNode)`، وحالة الطي/الفتح `IsExpanded`، وحالة الرؤية والتظليل `IsVisible` و `IsHighlighted`، وعقدة الأب `ParentNode`.
  - خوارزمية ذكية لاحتساب الإجماليات التراكمية للحسابات الرئيسية `TotalBalance` تلقائياً من مجموع أرصدة الحسابات الفرعية التابعة لها.
* **التحكم بالطي والتوسيع (Expand & Collapse):**
  - زر طي وتوسيع فردي بجانب كل عقدة حساب رئيسي أو فرعي يحتوي على حسابات تابعة.
  - زران علويان في شريط أدوات الشجرة: `🔽 توسيع الكل` لفتح كامل فروع الشجرة، و `🔼 طي الكل` لطي كافة المستويات وإبقاء الحسابات الرئيسية فقط لسهولة التصفح.
* **البحث والتصفية والتظليل الذكي (Smart Search & Highlighting):**
  - حقل بحث فوري بالكود أو الاسم؛ عند كتابة أي كلمة يتم تظليل العقد المطابقة تلقائياً باللون الأصفر الفاتح وتوسيع مسار الآباء التابعين لها فورياً لتسهيل الوصول للحساب المطلوب.
* **الشارات والأيقونات المحاسبية:**
  - تمييز نوع الحساب بألوان قياسية (الأصول: أزرق، الالتزامات: أحمر، الملكية: بنفسجي، الإيرادات: أخضر، المصروفات: برتقالي).
  - زر مخصص لإضافة حساب فرعي `+ فرعي` يقوم بتوليد الكود التالي واختيار الحساب الأب تلقائياً، وزر تعديل الحساب `✏️`.
* **إحلال الأداة في صفحة دليل الحسابات ([AccountsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/AccountsPage.xaml)):**
  - استبدال جدول الـ DataGrid القديم بأداة `AccountTreeControl` مع المحافظة على لوحة تفاصيل وإدخال الحساب في النصف الأيسر والتزامن اللحظي عند التحديد `SelectedItemChanged`.

### ب- ترقيم وتصفح السندات بالصفحات ([PaymentVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PaymentVoucherPage.xaml) & [ReceiptVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ReceiptVoucherPage.xaml)):
* إضافة شريط تحكم بالصفحات (Pagination) أسفل قائمة السندات في سندات الصرف وسندات القبض:
  - أزرار التنقل السريع: `⏮ الأولى`، `◀ السابق`، `التالي ▶`، `الأخيرة ⏭`.
  - تقسيم السجلات إلى 15 سندا لكل صفحة لتسريع استجابة الواجهة ومنع ثقل التمرير.
  - مؤشر واضح لرقم الصفحة الحالية وإجمالي عدد الصفحات وإجمالي عدد السندات المسجلة.

---

## 64. تطوير تقرير الأرباح والخسائر والمقارنة الشهرية الأفقية والرسوم البيانية المتقدمة (أغسطس 2026)

تم إنجاز ترقية شاملة لمنظومة تقارير الأرباح والخسائر والتحليل المالي لتقديم تحليلات مالية متقدمة تفيد الإدارة في اتخاذ القرارات:

### أ- عمود النسبة المئوية من المبيعات (% of Sales - التحليل المالي الرأسي):
* **منهجية الاحتساب المحاسبي:**
  - **الإيرادات:** نسبة كل بند إيراد = `(قيمة البند / إجمالي المبيعات) * 100%` (حيث إجمالي المبيعات = 100.0%).
  - **المصروفات:** نسبة كل بند مصروف = `(قيمة المصروف / إجمالي المبيعات) * 100%` لتوضيح نسبة استهلاك كل بند مصروف من إجمالي الإيرادات المحققة.
  - **صافي الربح:** نسبة صافي الربح = `(صافي الربح / إجمالي المبيعات) * 100%` (هامش صافي الربح Net Margin).
  - حماية كاملة ضد القسمة على صفر بعرض `0.0%` بأمان في حال كانت المبيعات صفراً.
* **العرض والتنسيق:** إدراج عمود `% من المبيعات` في جدولي الإيرادات والمصروفات وشريط الإجماليات وبطاقة صافي الربح في [ProfitLossPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ProfitLossPage.xaml).

### ب- التصدير المالي المتقدم للـ PDF مع ورقة الرسوم البيانية المتجهة:
* تم تطوير دالة `ExportProfitLossToPdf` في [ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb) لإنشاء ملف PDF من صفحتين احترافيتين:
  - **الصفحة 1 (الجدول المالي الرسمي):** ترويسة الشركة، عنوان التقرير والفترة، جدول الإيرادات مع عمود النسبة، جدول المصروفات مع عمود النسبة، وبطاقة صافي الربح/الخسارة الملونة.
  - **الصفحة 2 (ورقة التحليل والرسوم البيانية المتجهة عالية الدقة Vector Graphics):**
    1. **بطاقات المؤشرات المالية الرئيسية (KPI Cards):** بطاقة إجمالي المبيعات، بطاقة إجمالي المصروفات ونسبتها، وبطاقة صافي الربح وهامش الربح.
    2. **مخطط بياني شريطي (Revenues vs Expenses vs Net Profit Bar Chart):** رسم بياني يقارن بين الإيرادات والمصروفات وصافي الربح مع الأرقام التوضيحية.
    3. **مخطط دائري (Donut/Pie Chart) لتوزيع المصروفات التشغيلية:** تجزئة أهم بنود المصروفات كقطاعات دائرية ملونة مع وسيلة إيضاح (Legend) ونسب مئوية.

### ج- التصدير الاحترافي لـ Excel / CSV:
* إضافة دالة `ExportProfitLossToExcel` لإنشاء ملفات `.csv` معيارية مدمجة بترميز `UTF-8 BOM` لتفتح مباشرة في Microsoft Excel باللغة العربية مع الحفاظ التام على الأعمدة والنسب المئوية والإجماليات ودون أي اعتماد على مكتبات خارجية.
* حماية البيانات وتهريب الفواصل والنصوص `EscapeCsv` وتنسيق الأرقام والنسب المئوية.

### د- تقرير المقارنة الشهرية الأفقي (Horizontal Monthly Comparative P&L Report):
* **البنية البرمجية والموديلات ([ReportModels.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/ReportModels.vb) & [AccountingService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/AccountingService.vb)):**
  - موديلات `MonthlyPeriodHeader`، `MonthlyComparativeRow`، و `MonthlyComparativeReport`.
  - دالة `GetMonthlyComparativeProfitLoss`: تقسم الفترة المحددة تلقائياً إلى شهور تقويمية متتابعة، وتجمع قيم كل حساب شهراً بشهر، وتحسب الإجماليات الشهرية للإيرادات والمصروفات وصافي الربح لكل شهر.
* **التبويبات واختيار طريقة العرض ([ProfitLossPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ProfitLossPage.xaml)):**
  - إتاحة التقرير التراكمي والمقارنة الشهرية عبر تبويبات علوية أنيقة:
    1. **📊 قائمة الأرباح والخسائر التراكمية**.
    2. **📅 المقارنة الشهرية الأفقية (شهور الفترة)**.
  - توليد ديناميكي لأعمدة الشهور في الـ DataGrid في كود الواجهة [ProfitLossPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ProfitLossPage.xaml.vb).
* **الرسم البياني التفاعلي الحي (LiveCharts):**
  - مخطط بياني تفاعلي يدمج أعمدة الإيرادات (الأخضر)، أعمدة المصروفات (الأحمر)، ومنحنى صافي الربح (البنفسجي) عبر شهور الفترة.
* **تصدير المقارنة الشهرية (PDF بالعرض Landscape & Excel / CSV):**
  - `ExportMonthlyComparativeToPdf`: صفحة جدول أفقي عريض (Landscape) لجميع الشهور + صفحة ثانية مخصصة للرسم البياني لمسار الأداء الشهري ومقارنة نمو الأرباح.
  - `ExportMonthlyComparativeToExcel`: ملف CSV / Excel كامل بالأعمدة الشهرية وإجمالي الفترة ونسب المبيعات بترميز UTF-8.

---

## 65. تطوير صفحة إدارة الوصفات ومكونات المنتجات وأداة السطور المخصصة والفلترة التفاعلية (أغسطس 2026)

تم تنفيذ تطوير شامل لصفحة إدارة وتحديد وصفات المنتجات المصنعة والوسيطة ([RecipePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml)) يشمل الآتي:

### أ- أداة إدخال سطر مكونات الوصفة المخصصة ([RecipeItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/RecipeItemRowControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/RecipeItemRowControl.xaml.vb)):
* **الأعمدة والمكونات:**
  1. **الباركود (`BarcodeBox`):** حقل نصي؛ عند إدخال الباركود والضغط على Enter يقوم بمطابقة الصنف من المواد الخام المتاحة تلقائياً، وتعبئة كافة الحقول، ونقل التركيز مباشرة لحقل الكمية (أو إلى قائمة البحث الذكية في حال عدم وجود الباركود).
  2. **اسم الصنف عبر القائمة الذكية (`SearchableDropdown`):** أداة بحث منسدلة ذكية تتيح البحث الفوري بالاسم أو الباركود، وعند الاختيار والضغط على Enter تنتقل مباشرة لحقل الكمية.
  3. **الوحدة (`UnitBox`):** حقل للقراءة فقط يعرض وحدة المادة الخام.
  4. **الكمية (`QuantityBox`):** حقل نصي يدعم التحقق الصارم من الأرقام والفاصلة العشرية، وعند الضغط على Enter ينتقل لسعر تكلفة الوحدة.
  5. **سعر تكلفة الوحدة (`UnitCostBox`):** حقل نصي يعرض سعر شراء وتكلفة الوحدة مع إمكانية التعديل، وعند الضغط على Enter ينتقل للإجمالي.
  6. **إجمالي تكلفة المكون (`TotalPriceBox`):** حقل للقراءة فقط يعرض ناتج (الكمية × التكلفة)؛ وعند الضغط على Enter يطلق حدث `RequestAddNewRow`.
  7. **حذف الصف ❌ (`DeleteButton`):** زر حذف السطر يطلق حدث `RequestDeleteRow`.
* **دورة التنقل التلقائي وتوليد السطور الجديدة:**
  - الانتقال التلقائي بين الخلايا بمفتاح `Enter`.
  - عند الضغط على Enter في نهاية السطر يتم توليد سطر جديد فوراً ونقل التركيز التلقائي لباركود السطر الجديد عبر `FocusLastRowBarcode()`.
  - تحديد النص بالكامل عند التركيز `SelectAll` لمنع تداخل الأرقام.

### ب- كارت الفلترة والتصفية القابل للطي للوحة الوصفات المسجلة:
* **التصفية المزدوجة بالاسم والباركود:**
  - حقل بحث فوري باسم المنتج وحقل بحث فوري بالباركود.
  - زر تفريغ التصفية السريع لإعادة عرض كامل الوصفات.
  - عداد ذكي يعرض عدد الوصفات المفلترة لحظياً في شارة ملونة.
* **الطي والفتح مع التحريك الانسيابي (DoubleAnimation & CubicEase):**
  - إمكانية طي وفتح صندوق الفلترة مع حركة شفافة انسيابية عبر زر `🔍 تصفية ▼`.
  - إمكانية طي وفتح اللوحة الجانبية ككل (Sidebar) مع حركة انسحاب كاملة للعرض والشفافية عبر زر الهمبرجر `☰`.

### ج- إحلال الـ DataGrid في واجهة التحرير:
* استبدال جدول الـ `DataGrid` القديم بـ `ItemsControl` مع ترويسة متناسقة تماماً مع أعمدة `RecipeItemRowControl` وتمرير سلس `ScrollViewer` وتصميم عصري متناسق مع هوية النظام.

---

## 66. تطوير صفحة إدارة التوالف والهوالك وأداة السطور WastageItemRowControl والفلترة القابلة للطي

تم تحديث وتطوير صفحة إدارة التوالف والهوالك ([WastagePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/WastagePage.xaml) & [WastagePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/WastagePage.xaml.vb)) ونموذج العرض ([WastageViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/WastageViewModel.vb))، وإنشاء عنصر التحكم المخصص لسطور التوالف ([WastageItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/WastageItemRowControl.xaml) & [WastageItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/WastageItemRowControl.xaml.vb)) وفقاً للنمط المعماري الموحد المعمول به في النظام:

### أ- أداة السطور المخصصة لسطور التوالف (WastageItemRowControl):
* **الأعمدة المدعومة:**
  1. `ProductCodeBox` (110px): كود الصنف / الباركود مع البحث الفوري ومطابقة الصنف في المخزون.
  2. `ProductDropdown` (*): أداة `SearchableDropdown` المنسدلة للبحث الذكي عن الأصناف والمواد التالفة بالاسم أو الباركود.
  3. `QuantityBox` (85px): الكمية التالفة مع التحقق الصارم من الأرقام، وتنبيه تجاوز الرصيد المتاح.
  4. `AvailableQtyBox` (85px): الرصيد المتاح للصنف في المستودع المختار للقراءة فقط (لون أزرق مميز `#2563EB`).
  5. `CostPriceBox` (95px): تكلفة الوحدة (تُجلب تلقائياً بناءً على متوسط التكلفة أو سعر الشراء مع إمكانية التعديل).
  6. `TotalCostBox` (105px): إجمالي التكلفة للقراءة فقط (تنسيق `N3` ولون وردي عريض `#E11D48`).
  7. `BalanceAfterBox` (95px): الرصيد بعد الخصم (الرصيد المتاح - الكمية التالفة) للقراءة فقط بلون أحمر `#DC2626`.
  8. `DeleteButton` (40px): زر الحذف ❌ لحذف السطر وإعادة احتساب الإجمالي تلقائياً.
* **دورة التنقل التلقائي بمفتاح `Enter`:**
  - `الباركود` ⬅️ `Enter` ⬅️ مطابقة الصنف وجلب التكلفة والرصيد المتاح ونقل التركيز لـ `الكمية التالفة`.
  - `SearchableDropdown` ⬅️ `Enter` / ConfirmedAndMoveNext ⬅️ نقل التركيز لـ `الكمية التالفة`.
  - `الكمية التالفة` ⬅️ `Enter` ⬅️ تحديث الإجمالي ونقل التركيز لـ `تكلفة الوحدة`.
  - `تكلفة الوحدة` ⬅️ `Enter` ⬅️ نقل التركيز لـ `الإجمالي`.
  - `الإجمالي` ⬅️ `Enter` ⬅️ إطلاق حدث `RequestAddNewRow`، إضافة سطر جديد ونقل التركيز تلقائياً لباركود السطر الجديد عبر `FocusLastRowBarcode()`.
* **خاصية القفل التلقائي `IsLocked`:**
  - قفل كافة حقول السطر تلقائياً عند اعتماد وترحيل السند (`IsPosted = True`) لمنع التعديل غير المصرح به.

### ب- كارت الفلترة والتصفية القابل للطي لسجل التوالف:
* **البحث المزدوج والمتعدد في سجل التوالف:**
  - `HistorySearchText`: بحث تفاعلي فوري برقم السند، اسم المستخدم، الملاحظات، التاريخ، أو القيمة الإجمالية.
  - `HistoryStatusFilter`: تصفية حسب حالة السند (الكل / مسودة فقط / مرحل ومعتمد فقط).
  - زر تفريغ التصفية السريع `ClearHistoryFilterCommand` 🔄.
  - شارة ذكية لعرض عدد السجلات المفلترة لحظياً.
* **الطي والفتح مع التحريك الانسيابي (Animations):**
  - طي وفتح كارت التصفية مع حركة انسيابية شفافة عبر زر `🔍 تصفية ▼`.
  - طي وفتح اللوحة الجانبية ككل (Sidebar) مع حركة انسحاب كاملة للعرض والشفافية (`DoubleAnimation` و `CubicEase`) عبر زر `☰`.

### ج- إحلال الـ DataGrid في واجهة التحرير:
* استبدال جدول الـ `DataGrid` القديم بـ `ItemsControl` و `ScrollViewer` وأداة `WastageItemRowControl` مع ترويسة متطابقة، وتصميم عصري متناسق مع هوية النظام.

---

## 67. تطوير إدارة الجرد الآلي وترقيم صفحات سجل الجرد وسجل التوالف (10 سجلات / صفحة)

تم تطوير وتحديث صفحة إدارة الجرد الآلي ([StockTakePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/StockTakePage.xaml) & [StockTakePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/StockTakePage.xaml.vb)) ونموذج العرض ([StockTakeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/StockTakeViewModel.vb))، وإنشاء عنصر التحكم المخصص لسطور الجرد ([StockTakeItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/StockTakeItemRowControl.xaml) & [StockTakeItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/StockTakeItemRowControl.xaml.vb))، وتطبيق نظام ترقيم الصفحات في سجل الجرد وسجل التوالف:

### أ- أداة السطور المخصصة لسطور الجرد (StockTakeItemRowControl):
* **الأعمدة المدعومة:**
  1. `ProductCodeBox` (100px): كود الصنف / الباركود مع البحث الفوري ومطابقة الصنف في المخزون.
  2. `ProductDropdown` (*): أداة `SearchableDropdown` للبحث الذكي عن الأصناف بالاسم أو الباركود.
  3. `RefreshStockBtn` (32px): زر تحديث الرصيد الدفتري الحالي والتكلفة من المخزون 🔄.
  4. `SystemQtyBox` (85px): الكمية الدفترية الحالية في المستودع المختار للقراءة فقط (`#2563EB`).
  5. `ActualQtyBox` (85px): الكمية الفعلية مع التحقق الصارم من الأرقام، وتحديث الفروقات المالية والكمية فوراً.
  6. `DiffQtyBox` (80px): فرق الكمية (الكمية الفعلية - الكمية الدفترية) ملون (أخضر إذا 0، رمادي/أحمر إذا غير ذلك).
  7. `CostPriceBox` (85px): تكلفة الوحدة مع إمكانية التعديل.
  8. `DiffValueBox` (95px): قيمة الفرق المالي (فرق الكمية × التكلفة) للقراءة فقط (`#E11D48`).
  9. `DeleteButton` (36px): زر الحذف ❌ لحذف السطر وإعادة احتساب إجمالي الفروقات المالية.
* **دورة التنقل التلقائي بمفتاح `Enter`:**
  - `الباركود` ⬅️ `Enter` ⬅️ مطابقة الصنف وجلب الرصيد الدفتري والتكلفة ونقل التركيز لـ `الكمية الفعلية`.
  - `SearchableDropdown` ⬅️ `Enter` ⬅️ نقل التركيز لـ `الكمية الفعلية`.
  - `الكمية الفعلية` ⬅️ `Enter` ⬅️ تحديث الفروقات ونقل التركيز لـ `تكلفة الوحدة`.
  - `تكلفة الوحدة` ⬅️ `Enter` ⬅️ نقل التركيز لـ `قيمة الفرق`.
  - `قيمة الفرق` ⬅️ `Enter` ⬅️ إطلاق حدث `RequestAddNewRow`، إضافة سطر جديد ونقل التركيز لباركود السطر الجديد تلقائياً.
* **خاصية القفل التلقائي `IsLocked`:**
  - قفل كافة حقول السطر تلقائياً عند اعتماد تسوية الجرد النهائية لمنع التعديل.

### ب- الفلترة القابلة للطي وترقيم الصفحات (Pagination) في سجل الجرد وسجل التوالف:
* **الفلترة القابلة للطي لسجل الجرد:**
  - كارت تصفية قابل للطي والفتح بالبحث برقم المستند، المستودع، اسم المستخدم، الملاحظات، أو التاريخ.
  - تصفية الحالة: الكل / مسودة فقط (قيد المراجعة) / معتمد فقط.
  - زر تفريغ التصفية السريع وشارة ذكية لعدد السجلات المفلترة.
  - طي وفتح اللوحة الجانبية ككل بحركة انسحاب ناعمة عبر زر `☰`.
* **نظام ترقيم الصفحات (Pagination) بمعدل 10 سجلات في الصفحة:**
  - تم تقليص حجم الصفحة من 20 إلى **10 سجلات في الصفحة الواحدة** في سجل الجرد وفي سجل التوالف.
  - إضافة شريط تنقل متقدم في أسفل القائمة الجانبية يضم:
    - زر `◀ السابق` (PreviousPageCommand).
    - عداد الصفحات الذكي `صفحة X من Y (إجمالي: N)`.
    - زر `التالي ▶` (NextPageCommand).
  - تحديث الإجراءات المخزنة `[Inventory].[sp_StockTake_GetAll]` و `[Inventory].[sp_Wastage_GetAll]` في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) بتوافق رجعي تام 100%.

### ج- إحلال الـ DataGrid في واجهة تحرير الجرد:
* استبدال جدول الـ `DataGrid` في مسودة الجرد بـ `ItemsControl` و `ScrollViewer` وأداة `StockTakeItemRowControl` مع ترويسة متطابقة، وتصميم عصري متناسق مع هوية النظام.

---

## 68. تطبيق ترقيم الصفحات (Pagination) في سجل الوصفات المسجلة (10 وصفات / صفحة)

تم تطوير وتحديث صفحة إدارة الوصفات ([RecipePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml)) ونموذج العرض ([RecipeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/RecipeViewModel.vb)) وخدمة الوصفات ([RecipeService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/RecipeService.vb)) والإجراء المخزن `[Inventory].[sp_Recipe_GetAll]` في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):

### أ- ترقيم الصفحات في واجهة المستخدم (RecipePage.xaml):
* إضافة شريط ترقيم الصفحات أسفل القائمة الجانبية لسجل الوصفات المسجلة يضم:
  - زر `◀ السابق` (PreviousPageCommand).
  - عداد الصفحات التفاعلي `صفحة X من Y (إجمالي: N)`.
  - زر `التالي ▶` (NextPageCommand).
* دعم كامل للفلترة المزدوجة بالاسم والباركود والربط مع الترقيم.

### ب- نموذج العرض والخدمات (RecipeViewModel & RecipeService):
* إضافة خصائص الترقيم: `CurrentPage` (افتراضي 1)، `PageSize = 10`، `TotalRecords`، `TotalPages`، `HasPreviousPage`، `HasNextPage`، و `PageInfo`.
* إضافة دالة `GetRecipesPaged(pageNumber, pageSize)` في `RecipeService.vb` لجلب البيانات مع العدد الإجمالي عبر `Dapper.QueryMultiple`.

### ج- ترقية الإجراء المخزن مع التوافق الرجعي 100% (sp_Recipe_GetAll):
* الإجراء المخزن `[Inventory].[sp_Recipe_GetAll]` يدعم الآن معاملات اختيارية:
  ```sql
  CREATE PROCEDURE [Inventory].[sp_Recipe_GetAll]
      @PageNumber INT = NULL,
      @PageSize   INT = NULL
  ```
  - عند تمرير `@PageNumber` و `@PageSize`، يقوم بإرجاع نتيجتين (إجمالي العدد `TotalCount` والسجلات المفلترة مع `OFFSET .. FETCH NEXT`).
  - عند استدعائه بدون معاملات (كما في الاستخدامات السابقة للنسخ القديمة)، يقوم بإرجاع كامل السجلات في جدول واحد دون أي تغيير، مما يضمن توافقاً رجعياً تاماً 100%.

---

## 69. منظومة الموارد البشرية وشؤون الموظفين والرواتب المتكاملة (Comprehensive HR & Payroll System)

تم بناء وتطوير منظومة موارد بشرية وإدارية ومالية متكاملة لسطح المكتب داخل برنامج `Vegtablity`، تعتمد على معمارية MVVM الصارمة، وترتبط بمخطط مخصص `[HR]` في قاعدة بيانات SQL Server، مع مراعاة أعلى معايير تجربة المستخدم (Modern UX)، وتوحيد أدوات الإدخال والتنقل الذكي بمفتاح `Enter`، ونظام الإشعارات العائمة المنزلقة أسفل الشاشة (Floating Snackbar):

```
┌──────────────────────────────────────────────────────────────────────────────────────────────────┐
│                                   VEGTABLITY ERP - HR ECOSYSTEM                                  │
├──────────────────────┬─────────────────────────────┬────────────────────────┬────────────────────┤
│ 👥 شؤون الموظفين      │ 🏖️ الإجازات والمباشرات      │ ⏰ الحضور والانصراف     │ 💵 مسير الرواتب    │
│  - HREmployeesPage   │  - HRLeavesPage             │  - HRAttendancePage    │  - HRPayrollPage   │
│  - DynamicFields EAV │  - LeaveRowControl          │  - AttendanceRowControl│  - PayrollRowCtrl  │
├──────────────────────┼─────────────────────────────┼────────────────────────┼────────────────────┤
│ 📑 نهاية الخدمة       │ 🔔 مركز التنبيهات والوثائق  │ ⚙️ إعدادات الحقول      │ 🖨️ مركز الطباعة    │
│  - HREndOfService    │  - HRAlertsPage             │  - HRSettingsPage      │  - HRDocPrinter    │
│  - EndOfServiceRow   │  - إرسال WhatsApp           │  - CustomFieldCardCtrl │  - 5 نماذج رسمية   │
└──────────────────────┴─────────────────────────────┴────────────────────────┴────────────────────┘
```

---

### أ- أدوات التحكم المخصصة المنشأة في مجلد الكنترولات (Custom Controls):

1. **[DateBoxControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DateBoxControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DateBoxControl.xaml.vb)**:
   * **الوظيفة:** أداة إدخال وتنسيق التاريخ اليدوي الموحدة (UserControl) لحل محل `DatePicker` التقليدي.
   * **الميزات:**
     - دعم الربط ثنائي الاتجاه Two-Way مع خاصية `SelectedDate`.
     - التحويل الذكي التلقائي: يقبل التواريخ بالصيغ المباشرة مثل `01082026` أو `1/8/2026` ويحولها فورياً لصيغة `dd/MM/yyyy`.
     - التنقل السلس بمفتاح `Enter` ونقل التركيز للخلية التالية مع تظليل النص بالكامل تلقائياً عند الدخول.
     - أزرار منبثقة للتقويم السريع أو تصفير الحقل.

2. **[DynamicFieldEditorControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DynamicFieldEditorControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DynamicFieldEditorControl.xaml.vb)**:
   * **الوظيفة:** محرر الحقول المخصصة العمودية بنمط (Entity-Attribute-Value - EAV) للموظفين.
   * **الميزات:**
     - توليد عناصر التحكم ديناميكياً بحسب نوع الحقل (نص، رقم، تاريخ، اختيار من قائمة، وثيقة مع تاريخ انتهاء وتنبيه مسبق).
     - دمج `DateBoxControl` لحقول التواريخ مع شارات تحذيرية ملونة لانتهاء الصلاحية 🔔.

3. **[LeaveRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/LeaveRowControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/LeaveRowControl.xaml.vb)**:
   * **الوظيفة:** أداة السطر المخصصة لسجل الإجازات ومباشرات العمل (استبدال الـ DataGrid).
   * **الميزات:**
     - بادجات الحالة: كود الموظف `#EMP-001`، نوع الإجازة، مدة الإجازة، وتاريخ العودة والمباشرة.
     - بادج التأخير الذكي: إظهار `⚠️ +X يوم` باللون الأحمر إذا تأخر الموظف عن المباشرة، أو `✓ منتظم` بالأخضر.
     - أزرار الإجراءات السريعة: 📄 طباعة طلب الإجازة المعتمد، و 🏢 طباعة نموذج مباشرة العمل.

4. **[AttendanceRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AttendanceRowControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AttendanceRowControl.xaml.vb)**:
   * **الوظيفة:** أداة السطر التفاعلية لسجل الحضور والانصراف اليومي وساعات الإضافي والخصومات.
   * **الميزات:**
     - تلوين السطر تفاعلياً حسب الحالة: حاضر (أبيض)، غائب (أحمر ناعم)، متأخر (عنبري)، إجازة (أزرق)، عطلة (بنفسجي).
     - ضبط تلقائي لساعات العمل والغياب عند تغيير الحالة من القائمة المنسدلة.
     - أزرار التحضير السريع: زر `✓` للتحضير الفوري (8 ساعات)، وزر `✗` لتسجيل الغياب وخصم اليوم مباشرة.

5. **[PayrollRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PayrollRowControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PayrollRowControl.xaml.vb)**:
   * **الوظيفة:** أداة السطر التفاعلية الذكية لمسير الرواتب الشهري (استبدال الـ DataGrid).
   * **الميزات:**
     - **دورة التنقل الكاملة بمفتاح `Enter`:** الانتقال السلس بين الخلايا: الأساسي ⬅️ ساعات إضافي ⬅️ مبلغ إضافي ⬅️ أيام خصم ⬅️ مبلغ خصم ⬅️ سلف ⬅️ حالة الصرف ⬅️ زر الحفظ 💾، مع تظليل النص بالكامل تلقائياً عند الدخول.
     - **الترابط التفاعلي الفوري (Live Reactivity):** عند تعديل الراتب الأساسي أو ساعات الإضافي أو أيام الخصم، يتم إعادة احتساب أجر اليوم وقيم الإضافي والخصومات وصافي الراتب وشريط الإجماليات العلوي للمسير فورياً.
     - **قفل وحماية التعديل عند الاعتماد (`IsLocked`):** عند اعتماد المسير، يتم قفل كافة الحقول تلقائياً وتتحول لوضع القراءة فقط مع خلفية رمادية ناعمة وتعطيل أزرار الحفظ لحماية الحسابات.
     - **الأزرار السريعة:** زر 💾 لحفظ سطر الموظف وإطلاق الـ Floating Snackbar، وزر 🖨️ لطباعة قسيمة الراتب الفردية.
     - عرض أرقام صافية ومريحة للعين بدون رموز عملة مكررة.

6. **[EndOfServiceRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/EndOfServiceRowControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/EndOfServiceRowControl.xaml.vb)**:
   * **الوظيفة:** أداة السطر المخصصة لسجل تصفيات ومكافآت نهاية الخدمة (استبدال الـ DataGrid).
   * **الميزات:**
     - بادجات الحالة والبيانات: كود الموظف، الاسم، القسم، تاريخ نهاية الخدمة ومدة الخدمة التراكمية (سنة، شهر، يوم).
     - شارة ملونة دلالية لسبب ترك العمل (استقالة، إنهاء خدمة، انتهاء عقد، تقاعد).
     - تفاصيل المبالغ والبدلات: مكافأة نهاية الخدمة، بدل رصيد الإجازات، والخصومات والسلف.
     - الصافي الإجمالي المستحق للصرف بخط عريض ولون أخضر مميز (`#059669`).
     - زر الإجراء السريع: 🖨️ طباعة نموذج تصفية نهاية الخدمة والمخالصة الرسمية وإبراء الذمة بضغطة زر.

7. **[CustomFieldCardControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/CustomFieldCardControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/CustomFieldCardControl.xaml.vb)**:
   * **الوظيفة:** أداة البطاقة الشبكية (Grid Card Control) لعرض وتخصيص الحقول المعرفة في النظام (EAV Definition Cards).
   * **الميزات:**
     - أيقونات وشارات دلالية مميزة لكل نوع بيانات (📅 تاريخ Date، 📝 نص Text، 🔢 رقم Number).
     - تلميح توضيحي فوري (Tooltip & Tag) يظهر عند الوقوف على شارة نوع البيانات لشرح طبيعة الحقل واستخدامه.
     - شارة حالة التفعيل (`✓ مفعل` بالأخضر / `⏸️ معطل` بالرمادي)، والمفتاح البرمجي (`FieldKey`).
     - شارة التنبيه المسبق (`🔔 تنبيه مسبق: قبل X يوم`).
     - أزرار سريعة للتعديل (✏️) والحذف المباشر (🗑️)، مع إمكانية النقر على أي مكان في البطاقة لاختيارها وتعديلها فوراً في المحرر الجانبي.

---

### ب- واجهات وشاشات الموارد البشرية (WPF Views & ViewModels):

1. **شاشة شؤون الموظفين ([HREmployeesPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HREmployeesPage.xaml) & [HREmployeesViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HREmployeesViewModel.vb)):**
   * إدارة كامل بيانات الموظفين (الكود، الاسم، الرقم المدني، المسمى الوظيفي، القسم، تاريخ التعيين، الراتب الأساسي، والبدلات).
   * نظام ترقيم الصفحات (10 موظفين في الصفحة) مع قائمة جانبية قابلة للطي والفتح مع Animation انسيابي.
   * دمج `DynamicFieldEditorControl` للتحكم بالحقول الإضافية والوثائق، والـ Floating Snackbar في أسفل الـ UI.

2. **شاشة الإجازات ومباشرة العمل ([HRLeavesPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRLeavesPage.xaml) & [HRLeavesViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRLeavesViewModel.vb)):**
   * احتساب الرصيد التراكمي المكتسب آلياً وفق مدة خدمة الموظف (بمعدل 2.5 يوم/شهر = 30 يوماً/سنة).
   * تسجيل طلبات الإجازات، التحقق من الرصيد، وتسجيل مباشرة العمل بعد العودة مع احتساب أيام التأخير تلقائياً.
   * دمج `SearchableDropdown` لاختيار الموظف وعرض سجل الإجازات باستخدام `LeaveRowControl`.

3. **شاشة الحضور والانصراف اليومي ([HRAttendancePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAttendancePage.xaml) & [HRAttendanceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAttendanceViewModel.vb)):**
   * اختيار تاريخ اليوم عبر `DateBoxControl` وجلب سجل الحضور والانصراف لكافة الموظفين.
   * إمكانية تعيين الكل حاضرين (8 ساعات) بضغطة زر واحدة `⚡ تعيين الكل حاضر`.
   * عرض وتعديل السجلات باستخدام `AttendanceRowControl` مع حفظ السجل وإظهار الـ Snackbar بالأسفل.

4. **شاشة مسير الرواتب الشهري ([HRPayrollPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRPayrollPage.xaml) & [HRPayrollViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRPayrollViewModel.vb)):**
   * توليد واحتساب مسير رواتب الشهر والسنة بضغطة زر مع جلب الأساسي والبدلات وساعات الإضافي وخصومات الحضور.
   * شريط ملخص الإجماليات العلوي (إجمالي الأساسي، البدلات، الإضافي، الخصومات، والصافي الإجمالي) بتحديث لحظي.
   * عرض وتعديل السطور عبر `PayrollRowControl` مع دعم كامل للتنقل بـ `Enter` وقفل التعديل عند الاعتماد (`IsLocked`).
   * زر طباعة كشف مسير الرواتب الكامل بالأيقونة والـ Tag `🖨️`.
   * زر الاعتماد التفاعلي الذكي:
     - في حالة المسودة (`Draft`): يظهر باللون الأخضر بالنص **`اعتماد`** لترحيل القيد المحاسبي.
     - في حالة الاعتماد (`Approved`): يتحول للون الأحمر بالنص **`إلغاء الاعتماد`** لإلغاء الاعتماد وفتح المسير للتعديل مجدداً.

5. **شاشة حاسبة مكافأة نهاية الخدمة ([HREndOfServicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HREndOfServicePage.xaml) & [HREndOfServiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HREndOfServiceViewModel.vb)):**
   * حاسبة تفاعلية دقيقة لمكافأة نهاية الخدمة وفق قانون العمل والعمال (حساب مدة الخدمة بالسنوات والأشهر والأيام، ونسبة الاستحقاق حسب سبب ترك العمل: استقالة / إنهاء عقد / تقاعد).
   * دمج أداة البحث السريع **`SearchableDropdown`** لاختيار الموظف بالكود أو الاسم.
   * ضبط وتحسين خانات الإدخال الرقمية (الراتب الأساسي، البدلات، رصيد الإجازات، الخصومات) لمنع تكرار الفاصلة العشرية، تفريغ الصفر الافتراضي تلقائياً عند الدخول (`GotFocus`)، والتحديث الفوري للنتائج.
   * احتساب **تعويض رصيد الإجازات المتبقي نقداً** تلقائياً بناءً على أجر اليوم والراتب الشامل.
   * عرض سجل التصفيات المعتمدة عبر أداة السطر المخصصة **`EndOfServiceRowControl`** بدلاً من DataGrid.
   * طباعة وثيقة تصفية المستحقات وبراءة الذمة الرسمية مع نظام الـ Floating Snackbar.

6. **مركز التنبيهات وانتهاء الوثائق ([HRAlertsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAlertsPage.xaml) & [HRAlertsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAlertsViewModel.vb)):**
   * متابعة المواعيد الحرجة للوثائق الرسمية (الإقامات، الجوازات، رخص القيادة، عقود العمل، الفحص الطبي، البطاقات الصحية).
   * بطاقات ملونة حسب درجة الإلحاح (أحمر: منتهية، أصفر: تنتهي قريباً، أخضر: سارية).
   * زر إرسال تنبيه واتساب مباشر للموظف بنص التذكير وتاريخ التجديد.

7. **شاشة إعدادات وتخصيص الحقول ([HRSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRSettingsPage.xaml) & [HRSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRSettingsViewModel.vb)):**
   * تعريف حقول إضافية للموظفين (نوع الحقل، اسم الحقل، إمكانية التنبيه المسبق، وعدد أيام التنبيه قبل الانتهاء).
   * تحويل قائمة الحقول المعرفة إلى **تصميم شبكي (WrapPanel Cards Grid Layout)** باستخدام بطاقات `CustomFieldCardControl`.
   * دعم الأيقونات الدلالية (📅 تاريخ، 📝 نص، 🔢 رقم) مع التلميحات الفورية (Tooltips & Tags) عند التمرير.

---

### ج- مركز الطباعة ونماذج الوثائق الرسمية ([HRDocumentPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/HRDocumentPrinter.vb)):

يدعم النظام محرك طباعة احترافي A4 يرسم 5 نماذج مستندات رسمية بجودة عالية:
1. **نموذج مباشرة عمل (Job Commencement):** بيانات الموظف، تاريخ التعيين/العودة، نوع المباشرة، وأيام التأخير مع التوقيعات.
2. **نموذج طلب إجازة رسمية (Leave Application):** نوع الإجازة، الفترة، رصيد الموظف المتبقي، سبب الإجازة، واعتماد الإدارة.
3. **نموذج تصفية نهاية الخدمة (End of Service Settlement):** تفصيل مدة الخدمة، مكافأة نهاية الخدمة، بدل رصيد الإجازات، الخصومات، والصافي النهائي.
4. **قسيمة الراتب الفردية (Salary Payslip):** مفردات الراتب الأساسي، البدلات، الإضافي، والاستقطاعات للموظف.
5. **كشف مسير الرواتب الكامل (Payroll Batch Report):** طباعة أفقية A4 Landscape تضم جدول كافة الموظفين، شريط الإجماليات، وخانات التوقيع الثلاثية (إعداد المحاسب، تدقيق الموارد البشرية، واعتماد المدير المالي).

---

### د- نظام الإشعارات المنزلقة أسفل الشاشة (Floating Snackbar System):

* تم توحيد كافة رسائل التأكيد والعمليات الناجحة والتنبيهات في شاشات الـ HR لتطفو كشريط داكن حديث في **أسفل منتصف الواجهة بالكامل** (`Grid.RowSpan="2"`, `VerticalAlignment="Bottom"`, `Panel.ZIndex="500"`, `Margin="0,0,0,30"`).
* دعم الأنيميشن التدريجي (Fade In / Fade Out) ومؤقت الاختفاء التلقائي (3 ثوانٍ) لمنح تجربة استخدام فائقة السلاسة دون مقاطعة المستخدم برسائل الحوار المنبثقة.

---

### هـ- هيكل قاعدة البيانات والإجراءات المخزنة (Database Schema & Stored Procedures):

* **المخطط `[HR]` في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):**
  - `[HR].[Employees]`: بيانات الموظفين، الرواتب، البدلات، والوظائف.
  - `[HR].[CustomFieldDefinitions]` & `[HR].[EmployeeCustomValues]`: هيكل EAV للحقول المرنة.
  - `[HR].[EmployeeLeaves]`: سجل الإجازات وتواريخ المباشرة والتأخير.
  - `[HR].[Attendance]`: سجل الحضور والانصراف والإضافي والتأخير اليومي.
  - `[HR].[PayrollBatches]` & `[HR].[PayrollDetails]`: مسيرات الرواتب الشهرية والاعتماد المالي.
  - `[HR].[EndOfServiceSettlements]`: تسويات ومكافآت نهاية الخدمة وبدل الإجازات.
* **أبرز الإجراءات المخزنة (Stored Procedures):**
  - `[HR].[sp_Employee_GetAll_Paged]` & `[HR].[sp_Employee_Save]`
  - `[HR].[sp_Leave_GetBalance]` & `[HR].[sp_Leave_Save]` & `[HR].[sp_Leave_RecordResumption]`
  - `[HR].[sp_Attendance_GetByDate]` & `[HR].[sp_Attendance_Save]`
  - `[HR].[sp_Payroll_GenerateBatch]` & `[HR].[sp_Payroll_SaveDetail]`
  - `[HR].[sp_Payroll_ApproveBatch]` & `[HR].[sp_Payroll_UnapproveBatch]`
  - `[HR].[sp_EndOfService_GetAll]` & `[HR].[sp_EndOfService_Save]`
  - `[HR].[sp_Alerts_GetExpiringDocuments]`
* **مفتاح التفعيل والتوافق الرجعي 100%:** خاصية `EnableHR` في `CompanySettings` تضمن تمكين أو تعطيل التبويب للمنشأة دون المساس بأي من وظائف المحاسبة أو نقاط البيع القائمة.

---

## 70. تطوير شاشة العملاء والموردين ونظام البطاقات الشبكية التفاعلية (Partners Cards Grid Ecosystem)

تمت إعادة تصميم شاشة إدارة العملاء والموردين ([PartnersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PartnersPage.xaml)) بالكامل، لتحويلها من الجداول الكلاسيكية (`DataGrid`) إلى **تصميم شبكي عصري بالبطاقات التفاعلية (`WrapPanel Cards Grid`)**، مع دمج حالة وأزرار عروض الأسعار مباشرة داخل كل بطاقة وإلغاء القوائم الجانبية المزدحمة:

```
┌──────────────────────────────────────────────────────────────────────────────────────────────────┐
│                                 PARTNER CARD (عميل / مورد)                                       │
├───────────────────────────────────────────────────────────────────┬──────────────────────────────┤
│ 👤 عميل  أو  🏭 مورد                                               │ # 105   [ACC-1002]           │
├───────────────────────────────────────────────────────────────────┴──────────────────────────────┤
│ 🏷️  شركة الأمل للتجارة العامة والتوزيع                                                             │
│ 📞 الهاتف: 96598765432                                                                            │
│ 📍 العنوان: الشويخ الصناعية - شارع البنوك                                                          │
├──────────────────────────────────────────────────────────────────────────────────────────────────┤
│ 💳 الرصيد المالي الحالي:                                                     + 1,450.00 د.ك (دائن)│
├──────────────────────────────────────────────────────────────────────────────────────────────────┤
│ 📋 عروض الأسعار:                                                                                 │
│ ┌─────────────────────────────────────────────────────────────────┬────────────────────────────┐ │
│ │ 🏷️ عرض سعر #105                                                 │ 📅 2026/08/28              │ │
│ └─────────────────────────────────────────────────────────────────┴────────────────────────────┘ │
│ ┌─────────────────────────────────────────────────────────────────┬────────────────────────────┐ │
│ │ 🏷️ عرض سعر #102                                                 │ 📅 2026/08/15              │ │
│ └─────────────────────────────────────────────────────────────────┴────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────────────────────────────────────┘
  💡 النقر على أي عرض سعر مصغر يفتح تفاصيل العرض مباشرة في صفحة عروض الأسعار
  💡 النقر على أي مكان آخر في البطاقة يفتح القائمة الجانبية لتعديل بيانات العميل/المورد
```

---

### أ- أداة بطاقة الشريك المخصصة ([PartnerCardControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PartnerCardControl.xaml) & [.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PartnerCardControl.xaml.vb)):

1. **الهيكل والتصميم البصري والتفاعل:**
   * تم بناء البطاقة داخل مجلد الكنترولات الموحد `Controls` بمقاس `320px` مع حواف دائرية `CornerRadius="14"`، وظلال ناعمة (Drop Shadow).
   * **النقر المباشر للتعديل:** النقر على أي مكان في البطاقة (خارج بطاقات عروض الأسعار) يفتح القائمة الجانبية لتعديل بيانات العميل/المورد بانسيابية وسلاسة تامة، مع تأثير تحويم (Hover Effect) أنيق.
   * **شارات الأنواع الذكية:**
     - 👤 **عميل (`Customer`):** شارة زرقاء ملكية ناعمة (خلفية `#EFF6FF`، حدود `#BFDBFE`، ونص عريض `#1D4ED8`).
     - 🏭 **مورد (`Supplier`):** شارة عنبرية مميزة (خلفية `#FEF3C7`، حدود `#FDE68A`، ونص عريض `#B45309`).
   * **كود الشريك ورقم الحساب:** إبراز رقم المعرف `#ID` مع كود الحساب المحاسبي التلقائي `[AccountCode]`.

2. **عرض البيانات المالية والاتصال:**
   * عرض اسم الشريك بخط بارز عريض `15.5px` مع دعم الالتفاف التلقائي (`TextWrapping`).
   * بيانات الاتصال: 📞 رقم الهاتف المباشر، 📍 العنوان الجغرافي.
   * **صندوق الرصيد المالي التفاعلي:**
     - تلوين تلقائي فوري: الأخضر الزمردي (`#059669`) للأرصدة الدائنة، الأحمر الصريح (`#DC2626`) للمدين، والرمادي المتزن (`#475569`).

3. **قائمة بطاقات عروض الأسعار التفاعلية (Embedded Mini Quote Cards):**
   * **في حال توفر عروض أسعار (`HasQuotes = True`):** تظهر قائمة مصغرة أنيقة لكافة عروض الأسعار الخاصة بالعميل/المورد في أسفل البطاقة.
   * كل عرض يظهر كبطاقة تفاعلية مميزة (`Mini Card`) تحتوي على:
     - عنوان ورقم العرض (مثل `عرض سعر #105` أو `عرض مشتريات #42`).
     - تاريخ العرض بالتنسيق الكامل `📅 2026/08/28`.
     - تأثير تحويم أنيق (`BorderBrush="#4F46E5"`, `Background="#EEF2FF"`).
   * **النقر المباشر على بطاقة عرض السعر:** يفتح تفاصيل العرض مباشرة داخل صفحة عروض الأسعار (`QuotePage` للعملاء أو `PurchaseQuotePage` للموردين) محملة بكافة الأصناف واسم العميل/المورد تلقائياً.
   * **في حال عدم وجود عروض أسعار (`HasQuotes = False`):** تظهر شارة هادئة واضحة `⚪ لا توجد عروض أسعار`.

---

### ب- التعديلات في واجهة [PartnersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PartnersPage.xaml) و [PartnersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PartnersViewModel.vb):

* **استبدال جداول الـ DataGrid القديمة** بمساحة عرض شبكية متجاوبة (`WrapPanel ItemsControl`) داخل `ScrollViewer` لكلا تبويبي العملاء والموردين.
* **إلغاء القوائم الجانبية الإضافية القديمة لعروض الأسعار** وزر التعديل التقليدي لتوفير مساحة شاشة أوسع وتجربة بصرية نقية وسلسة تعتمد على النقر المباشر للبطاقة.
* **الربط المحسن للبيانات:** تحديث `PartnersViewModel` بربط جماعي ذكي (Batch Grouping) لعروض الأسعار وتحويلها لهيكل `PartnerQuoteSummaryItem` لسرعة العرض والتنقل دون أي استعلامات متكررة.

---

## 71. تحسين الأداء وسرعة التنقل بلوحة المفاتيح في الفواتير وعروض الأسعار (Invoice & Quote Item Row Performance)

### 📌 الأهداف المنفذة:
1. **القضاء على بطء التنقل بمفتاح Enter بين خانات الصنف (الكمية ⬅️ السعر ⬅️ الإجمالي ⬅️ السطر التالي / سعر العرض ⬅️ السطر التالي):**
   * منع التحديث المزدوج المتكرر للأحداث الحسابية (`LostFocus` + `InvalidateRequerySuggested`) في `InvoiceItemRowControl` و `QuoteItemRowControl`.
   * تحديث الموديل الحسابي مباشرة مرة واحدة فقط عند تغير القيمة الفعلية.
2. **فحص رصيد المخزون في الخلفية بشكل غير متزامن (Asynchronous Non-Blocking Stock Check):**
   * نقل استعلام رصيد المخزون من الـ UI Thread إلى خيط خلفي مستقل عبر `Task.Run`.
   * إشعار المستخدم فوراً عبر شريط التنبيهات السفلي (`RequestSnackbar`) كرسالة إخبارية تفاعلية دون إيقاف أو تعطيل العمل:
     `⚠️ تنبيه: الكمية المطلوبة للصنف [اسم الصنف] (X) تتجاوز الرصيد المتاح بالمخزن (Y).`
3. **تحسين إضافة السطور الجديدة في الجدول (Fast Row Insertion):**
   * تجنب تفريغ وإعادة بناء قائمة السطور بالكامل (`Clear()` + `Add()`) في الفواتير وعروض الأسعار (`SalesInvoice`, `PurchaseInvoice`, `Quote`, `PurchaseQuote`)، وإضافة السطر الجديد مباشرة للـ `ObservableCollection` لتفادي هدم وإعادة بناء الـ Visual Tree.
4. **استجابة فورية للفوكس (Instant Barcode Focus):**
   * ترقية أولوية الـ Dispatcher في `FocusLastRowBarcode` عبر جميع الشاشات إلى `DispatcherPriority.Input` لتحديد خانة الباركود في السطر الجديد بأقصى سرعة ممكنة.

---

## 72. تصحيح وتطوير تريجر تغيير حالة الوردية [Sales].[trg_Shifts_StatusChange] (Shift Status Change Trigger)

### 📌 المشاكل السابقة في التريجر:
1. **إنشاء قيود تسوية عند الفتح `Open`:** كان التريجر يقوم بإعادة احتساب وإنشاء قيد فرق كاش حتى عندما تتحول الوردية إلى `Open`، وهو خطأ محاسبي لأن الوردية المفتوحة لم تنتهِ بعد.
2. **عدم التمييز بين الكاش والشبكة/الآجل:** كان يحسب إجمالي المبيعات والمشتريات والمدفوعات من `InvoiceHeader` دون تصفية المقبوضات النقدية (الكاش) التي دخلت الدرج فعلياً، مما كان يسبب عجزاً وهمياً عند وجود مبيعات بالشبكة أو بطرق دفع أخرى.

### 🛠️ الحلول والتعديلات المطبقة في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):
1. **فصل مسار `Open` عن `Closed`:**
   - **عند التحول إلى `Open`:** مسح قيد تسوية الوردية `ShiftClose` من قيود اليومية (`JournalEntries` و `JournalHeader`/`JournalEntryDetails`) وإلغاء ترحيل الفواتير والسندات (`IsPosted = 0`) دون إنشاء أي قيد تسوية.
   - **عند التحول إلى `Closed`:** مسح القيد القديم، ترحيل الفواتير والسندات (`IsPosted = 1`)، ثم حساب الكاش الفعلي وإنشاء قيد تسوية عجز/فائض الكاش فقط عند وجود فرق فعلي.
2. **حساب الكاش النقدي بدقة تامة:**
   - تصفية المبيعات النقدية (`TotalPaidSalesCash`): الفواتير المجزأة المسددة كاش على حساب الصندوق `1101%` + الفواتير المباشرة المسددة كاش.
   - تصفية المشتريات النقدية (`TotalPaidPurchasesCash`): مدفوعات المشتريات النقدية من حساب الصندوق `1101%`.
   - تصفية سندات القبض والصرف النقدية فقط (`TotalReceiptV` و `TotalPaymentV`) المرتبطة بحساب الصندوق `1101%` أو `PaymentMethod = 'Cash'`.
   - استبعاد أي مبيعات شبكة (K-Net/Visa) أو بنكية أو آجلة من رصيد الكاش المتوقع بالدرج.

---

## 73. مركز تنبيهات انتهاء الوثائق: أداة العرض الجديدة [DocumentAlertRowControl] ونظام التنبيهات

### 📌 الأهداف والتطوير المنفذ:
1. **إنشاء أداة عرض مخصصة [DocumentAlertRowControl](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DocumentAlertRowControl.xaml) بدلاً من الـ DataGrid التقليدي:**
   - تصميم صفوف وبطاقات فخمة ومتناسقة مع واجهات الموارد البشرية المطورة (`LeaveRowControl`, `PayrollRowControl`, `EndOfServiceRowControl`).
   - شريط مؤشر رأسي ملون (Accent Strip): 🔴 أحمر للوثائق المنتهية (`Expired`)، 🟠 كهرماني للوثائق التي تنتهي قريباً (`ExpiringSoon`).
   - عرض منظم لبيانات الموظف: كود الموظف، الاسم الكامل، القسم/الإدارة، نوع الوثيقة/الحقل، تاريخ الانتهاء بصيغة واضحة، وشارة الحالة التفاعلية مع عدد الأيام المتبقية أو المنقضية.
   - أزرار إجراء سريعة: زر إشعار واتساب المباشر (`#25D366`) وزر نسخ نص التنبيه الجاهز إلى الحافظة.

2. **ترقية شاشة مركز التنبيهات [HRAlertsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAlertsPage.xaml) و [HRAlertsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAlertsViewModel.vb):**
   - **فلاتر وبحث فوري:** إضافة حقل بحث لحظي سريع (باسم الموظف أو الكود أو القسم أو الوثيقة).
   - **كروت إحصائية تفاعلية:** إمكانية الضغط المباشر على كروت الإحصائيات (منتهية، تنتهي قريباً، الإجمالي) لفلترة القائمة فورياً.
   - **تبويبات فلترة سريعة:** (الكل / منتهية / تنتهي قريباً) مع عداد النتائج المطابقة.
   - **شاشة فارغة أنيقة (Empty State):** تظهر أيقونة ورسالة توضيحية عند عدم وجود وثائق منتهية أو تطابق شروط الفلترة.

3. **شرح وفائدة إشعار الواتساب (WhatsApp Reminder):**
   - تجهيز رسالة رسمية ومنسقة باسم الموظف ونوع الوثيقة وتاريخ الانتهاء والمهلة المتبقية وتعليمات المراجعة.
   - **أولوية الفتح الذكي (Desktop-First then Web Fallback):**
     - يفحص النظام أولاً وجود برنامج WhatsApp المكتبي المثبت على جهاز ويندوز (`whatsapp://send?text=...`) ويفتحه مباشرة إذا وُجد.
     - في حال عدم وجود البرنامج المكتبي أو تعذر فتحه، ينتقل النظام تلقائياً لفتح موقع WhatsApp Web بالمتصفح (`https://web.whatsapp.com/send?text=...`).
     - يتم نسخ نص الرسالة تلقائياً للحافظة (Clipboard) كإجراء احتياطي لضمان توفر النص دائماً.


---

## 74. توحيد وترقية ترويسة طباعة مستندات ونماذج الموارد البشرية [HRDocumentPrinter]

### 📌 الأهداف والتطوير المنفذ:
1. **إدراج شعار وبيانات الشركة بالكامل من إعدادات الشركة (`CompanySettings`):**
   - ترقية [HRDocumentPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/HRDocumentPrinter.vb) ليعتمد على `SettingsService.GetCompanyInfo()` لجلب أحدث بيانات الشركة ديناميكياً قبل كل عملية طباعة.
   - **رسم شعار الشركة (Company Logo):** رسم الشعار من الجهة اليسرى بأعلى جودة مع الحفاظ التام على النسبة والتناسب (`Aspect Ratio`) داخل صندوق مخصص.
   - **بيانات الشركة المتكاملة:**
     - اسم المنشأة / الشركة بخط عريض وفخم (`_printFontTitle`) بلون كحلي داكن (`MidnightBlue`).
     - المسمى الفرعي: "إدارة الموارد البشرية والشؤون الإدارية والمالية".
     - تفاصيل الاتصال والعنوان: العنوان (`Address`)، الهاتف (`Phone`)، والبريد الإلكتروني (`Email`) مفصولة بفواصل أنيقة.
   - **تاريخ ووقت الطباعة:** إدراج تاريخ ووقت استخراج النموذج في الجهة اليسرى (`تاريخ الطباعة: yyyy/MM/dd HH:mm`).
   - **خط فاصل علوي جمالي:** خط فاصل مزدوج باللون البنفسجي والرمادي يفصل الترويسة عن صندوق عنوان المستند.
2. **الشمولية عبر جميع نماذج الموارد البشرية:**
   - نموذج مباشرة العمل والتعيين (`PrintJobCommencement`).
   - نموذج طلب وموافقة الإجازة (`PrintLeaveApplication`).
   - نموذج تصفية نهاية الخدمة وإبراء الذمة (`PrintEndOfServiceSettlement`).
   - قسيمة راتب الموظف (`PrintSalaryPayslip`).
   - كشف مسير الرواتب والأجور المعتمد (`PrintPayrollBatchReport` - Landscape).
---

## 75. نقل تحكم تفعيل نظام الموارد البشرية (EnableHR) إلى تطبيق الإدارة [LicenseManagerApp]

### 📌 الأهداف والتطوير المنفذ:
1. **حذف خيار تفعيل الموارد البشرية من شاشة إعدادات الشركة في تطبيق الـ POS:**
   - تعديل واجهة [CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml) بإزالة صندوق الاختيار الخاص بتفعيل الموارد البشرية ليبقى مقتصراً على البيانات العامة والتجارية للشركة.
   - تعديل [CompanySettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/CompanySettingsViewModel.vb) لاستبقاء حالة تفعيل الموارد البشرية المخزنة بقاعدة البيانات (`_currentCompanyInfo.EnableHR`) بأمان عند حفظ الشعار أو البيانات الأساسية دون تغييرها أو تصفيرها.

2. **إضافة خيار التحكم بـ (EnableHR) في تطبيق إدارة التراخيص [LicenseManagerApp]:**
   - ترقية شاشة الخصائص وتفضيلات النظام [company_settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/company_settings_screen.dart) بإضافة مفتاح تبديل ذكي (`SwitchListTile`) بلون سماوي مميز:
     `تفعيل نظام الموارد البشرية والرواتب (EnableHR)`
   - ربط حفظ الخيار وإرساله عبر الـ Payload وحفظه بقاعدة البيانات المستهدفة.

3. **ترقية طبقة خدمات السيرفر [VegtablityApi]:**
   - تعديل [db_procedures_controls.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures_controls.py) و [license_control_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/license_control_service.py) لتمرير واستقبال باراميتر `@EnableHR` واستدعاء `[Settings].[sp_CompanySettings_Save_Ctrl]` بدقة.

---

## 76. إدراج تطبيق إدارة التراخيص [LicenseManagerApp] في منظومة التحديث التلقائي الشاملة (Auto-Update)

### 📌 الأهداف والتطوير المنفذ:
1. **تحديث بيان الإصدارات المركزي [updates_manifest.json](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/data/updates_manifest.json):**
   - إضافة نكهة تطبيق الإدارة `license_manager` لنظامي التشغيل `android` (بصيغة APK) و `windows_flutter` (بصيغة ZIP).
   - توفير رقم الإصدار `latest_version: 1.0.1`، ورابط التحميل، وملاحظات التحديث (`release_notes`).

2. **تحديث محرك فحص التحديثات [update_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/update_service.py):**
   - إضافة التعرف التلقائي الذكي على نكهات وتسميات تطبيق الإدارة (`license_manager`, `license`, `manager`, `admin`) عند طلب مسار `GET /updates/check`.

3. **بناء خدمة التحديث وواجهات العرض داخل [LicenseManagerApp]:**
   - إنشاء [update_service.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/services/update_service.dart): لفحص التحديثات تلقائياً مع السيرفر ومقارنة الإصدارات وعرض نافذة التحديث المنسقة (Update Dialog).
   - ترقية [dashboard_home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/LicenseManagerApp/lib/screens/dashboard_home_screen.dart):
     - فحص التحديثات تلقائياً في الخلفية عند فتح لوحة التحكم الرئيسية.
     - إضافة زر مخصص في الشريط العلوي (AppBar) للفحص اليدوي اللحظي للتحديثات مع مؤشر تحميل وتنبيهات تفاعلية.

---

## 77. إطلاق تطبيق الويب والتقارير التنفيذية [VegtablityManagerApp] وتوجيه الروابط المتعددة (Multi-Tenant Web System)

### 📌 الأهداف والتطوير المنفذ:
1. **إنشاء تطبيق الويب والـ PWA المخصص للمديرين [VegtablityManagerApp]:**
   - تطبيق عصري فخم مبني بـ **Flutter Web / PWA** متوافق 100% مع متصفح سفاري على هواتف الآيفون (iOS Safari Standalone) بدون شريط عنوان المتصفح.
   - **الداشبورد التنفيذية (Executive KPI Dashboard):** كروت إحصائية ومؤشرات مالية فورية (المبيعات، الأرباح الصافية، هامش الربح %، عدد الفواتير، متوسط قيمة الفاتورة، الديون والذمم المتبقية، تقييم المخزون).
   - **رسوم بيانية تفاعلية (fl_chart):**
     - منحنى المبيعات وتدفق الأرباح اليومية والشهرية مع التدرج اللوني.
     - أعمدة مقارنة أعلى الأصناف تحقيقاً للأرباح.
   - **شاشات وتقارير تفصيلية شاملة مطابقة لتقارير WPF:**
     1. 📊 **أرباح الأصناف:** مع شريط بحث لحظي وفرز وهوامش الربح الملونة (أخضر/برتقالي/أحمر).
     2. 🧾 **أرباح الفواتير:** تفاصيل الفواتير، التكلفة، والربح المحقق واسم العميل والكاشير.
     3. 📅 **حركة المبيعات:** تحليل مبيعات النقد والشبكة والأرباح اليومية.
     4. 👤 **كبار العملاء:** ترتيب العملاء بحجم المشتريات والمدفوعات والمتبقي.
     5. ⏳ **أعمار الديون:** تصنيف الديون حسب فترات التأخير (0-30، 31-60، 61-90، +90 يوم).
     6. 📦 **تقييم المخزون:** حساب رأس المال المجمد وقيمة البيع والأرباح المتوقعة.
     7. 💤 **الأصناف الراكدة:** رصد الأصناف بطيئة الحركة وتكلفة رأس المال المجمد.
     8. 💰 **تحليل المصروفات:** تصنيف بنود الصرف ومجاميعها.

2. **دعم التوجيه التلقائي والعزل التام للشركات (Multi-Tenant Subdomain Isolation):**
   - دعم التوجيه التلقائي والعزل الصارم عبر [AppConfig.dart](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/core/app_config.dart):
     - `https://washa.vegtablity.cc` ⬅️ يفتح مباشرة على بوابة وبيانات مغسلة وشا (`WashaDB`).
     - `https://jawhara.vegtablity.cc` ⬅️ يفتح مباشرة على بوابة وبيانات شركة الجوهرة (`JawharaDB`).
     - `https://veg.vegtablity.cc` ⬅️ يفتح مباشرة على بوابة وبيانات نظام الخضار الرئيسي (`VegtablityDB`).
     - `https://zatter.vegtablity.cc` ⬅️ يفتح مباشرة على بوابة وبيانات مطاعم زعتر (`zatterDB`).
     - `https://oman.vegtablity.cc` ⬅️ يفتح مباشرة على بوابة وبيانات فرع سلطنة عمان (`OmanCustmerDB`).
   - **خصوصية وعزل تام:** كل شركة تملك بوابة إدارة مستقلة ومعزولة بهويتها وشعارها الثابت مع إلغاء أي إمكانية للتبديل بين الشركات للحفاظ على سرية وخصوصية العملاء.

3. **الاستغناء الكامل عن Nginx والعمل بـ FastAPI فقط (FastAPI + Cloudflare Architecture):**
   - **هل يلزم تثبيت Nginx؟** ❌ **لا، لا يلزم إطلاقاً!** يعمل النظام بالكامل بـ **تطبيق وخدمة FastAPI واحدة فقط** بفضل التكامل السلس مع Cloudflare:
     - **Cloudflare:** يستقبل كافة الروابط الفرعية `*.vegtablity.cc` عبر سجل الـ Wildcard `*` ويوفر شهادة الـ HTTPS/SSL مجاناً ويخفي IP السيرفر ويوجه الطلبات للمنفذ `80` على الـ VPS.
     - **FastAPI:** يستقبل كافة الطلبات من المنفذ `80`، ويقوم بما يلي:
       1. خدمة تطبيق الويب والواجهات (Flutter Web) على المسار الجذري `/static/web/`.
       2. التعرف التلقائي الذكي على الشركة وقاعدة بياناتها من الـ `Host Header` (عبر دالة `extract_database`) وتوجيه استعلامات التقارير والـ Stored Procedures لقاعدة البيانات المعنية فوراً وبشكل معزول.
     - **أمر التشغيل الموحد للسيرفر:**
       ```bash
       uvicorn app.main:app --host 0.0.0.0 --port 80 --workers 4
       ```

4. **⚡ الضبط الحاسم لشهادة الأمان في Cloudflare (Flexible SSL Mode):**
   > ⚠️ **ملحوظة تشغيلية جوهرية (Crucial Configuration):**
   > - يجب ضبط وضع التشفير في Cloudflare على **`Flexible`** (مرن) عبر المسار:
   >   `Cloudflare Dashboard > SSL/TLS > Overview > Encryption Mode: Flexible`
   > - **السبب التقني:** لأن الاتصال بين المتصفح و Cloudflare يكون **مشفر وآمن 100% بـ HTTPS (Port 443)**، ثم يقوم Cloudflare بتمرير الطلب إلى سيرفر الـ VPS على المنفذ **`80` (HTTP)** الذي يستمع عليه `uvicorn`.
   > - *(في حال اختيار وضع Full سيحاول Cloudflare البحث عن منفذ 443 على السيرفر ويفشل الاتصال بخطأ 521 وتظهر الـ Logs فارغة).*

5. **📜 سكربت التشغيل التلقائي المعتمد لويندوز سيرفر (Windows Batch Script):**
   - تم إنشاء وتأكيد عمل سكربت التشغيل التالي لتشغيل السيرفر والبيئة الافتراضية وحفظ السجلات:
     ```bat
     @echo off
     Title Web Server
     chcp 65001 >nul
     cd /d "%~dp0"
     call .\.venv\Scripts\activate.bat
     echo Starting Server at %DATE% %TIME% >> logWeb.txt
     uvicorn app.main:app --host 0.0.0.0 --port 80 --workers 4 >> logWeb.txt 2>&1
     pause
     ```

6. **🛡️ إعداد الجدار الناري في ويندوز (Windows Defender Firewall):**
   - السماح بالمنفذ **`80` (TCP Inbound Rule)** لضمان استقبال حركة المرور القادمة من Cloudflare.

7. **🔄 التوافق والاستمرارية مع تطبيقات الـ POS الحالية للكاشيرات:**
   - تستمر تطبيقات الـ POS الحالية (Android APK & Windows .exe) بالعمل بكفاءة 100% على منافذها المعتادة (`8000`, `8001`...) دون أي انقطاع أو تضارب مع المنفذ `80`.

8. **تطوير محرك التقارير في السيرفر [VegtablityApi]:**
   - إنشاء [report_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/report_service.py) لاستدعاء الـ `Stored Procedures` المعتمدة في النظام.
   - إنشاء [reports.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/reports.py) وتضمينه في [main.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/main.py).
   - تركيب واستضافة تطبيق الويب المبني بـ Flutter Web في المسار الجذري `/static/web/` ليتم خدمته مباشرة مع الـ API بنجاح.

9. **إعداد التوثيق الشامل في [Plans/Manager](file:///d:/VB.NET/backup/Vegtablity/Plans/Manager):**
   - إعداد أدلة الإعداد لـ Hostinger و Cloudflare و Wildcard DNS وتشغيل FastAPI المستقل عبر خدمة Systemd على Linux أو ملف Batch على Windows Server.

10. **🔐 نظام التحقق والـ Authentication والربط الحي لشعار واسم المنشأة:**
    - **شاشة تسجيل الدخول [LoginScreen]:** واجهة زجاجية داكنة فاخرة، مع فحص اسم المستخدم وكلمة المرور عبر `/auth/login` المعزول وإصدار رمز `Bearer Token` وحفظ الجلسة في `SharedPreferences`.
    - **الربط الحي لـ `CompanySettings`:** استدعاء شعار الشركة المرمز (`Base64`) واسم الشركة التجاري المسجل من قاعدة البيانات وعرضهما في شاشة تسجيل الدخول والترويسة [CompanySelectorHeader].
    - **زر تسجيل الخروج وإدارة المستخدم:** إضافة اسم المستخدم وزر تسجيل الخروج الآمن في الشريط العلوي (AppBar).
    - **التوافق التام 100%:** دعم استقبال تسجيل الدخول بصيغة JSON و Form-Data دون أي تأثير على تطبيقات الكاشير أو النسخ السابقة.

11. **🌱 توحيد الشعار الرسمي لتطبيق الويب (Web App & PWA Logo Integration):**
    - **اعتماد الشعار الرسمي:** اعتماد شعار الخس المعتمد (`lettuce.png` / `lettuce.ico`) الخاص بتطبيق الأندرويد كشعار رسمي موحد لتطبيق الويب ولوحة الإدارة والـ PWA.
    - **أيقونات التبويب والتثبيت:** تحديث [favicon.png](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/web/favicon.png) وكافة أيقونات الـ Manifest (`Icon-192.png`, `Icon-512.png`, `Icon-maskable-*.png`).
    - **شاشة التحميل الأولية للمتصفح:** تضمين الشعار الرسمي في شاشة بدء تشغيل محرك Flutter في [web/index.html](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/web/index.html) مع تأثير نبض ضوئي فخم ومتناسق مع الثيم الداكن.
    - **واجهات التطبيق الداخلية:** إدراج الشعار في إطار شاشة تسجيل الدخول الزجاجي، وفي الشريط العلوي لـ [ManagerMainScreen](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/manager_main_screen.dart)، وفي رأس القائمة الجانبية للجوال (Mobile Drawer).

12. **⚡ معالجة وحظر الكاش القديم في المتصفح والسيرفر (Cache-Busting & Service Worker Auto-Update):**
    - **حل مشكلة كاش المتصفح:** تطبيقات Flutter Web تقوم بتسجيل Service Worker يقوم بتخزين الملفات القديمة، مما قد يمنع ظهور التحديثات فوراً بدون تفريغ يدوي للكاش.
    - **ترويسات منع الكاش في السيرفر [main.py](file:///d:/Vegtablity/VegtablityApi/app/main.py):** ضبط مسارات تسليم تطبيق الويب (`/` و `/index.html`) لترسل ترويسات `Cache-Control: no-cache, no-store, must-revalidate` و `Pragma: no-cache`.
    - **تحديث الـ Service Worker برمجياً:** إضافة سكربت مخصص في [index.html](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/web/index.html) يقوم بإلغاء تسجيل أي Service Worker قديم وتفريغ الكاش تلقائياً عند فتح الموقع لضمان تحميل أحدث إصدار فوراً.

13. **🔧 إصلاح محرك استعلامات التقارير والربط بمخطط قاعدة البيانات (Report Engine & SQL Schema Alignment):**
    - **تشخيص السبب الجذري لعدم تحميل البيانات:** كان السيرفر في [report_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/report_service.py) يستعلم عن جداول وأعمدة بأسماء غير مطابقة لقاعدة بيانات Vegtablity الفعلية (مثل `[Sales].[Invoices]` بدلاً من `[Sales].[InvoiceHeader]` وأعمدة `NetTotal, RemainingAmount` بدلاً من `NetAmount, Remainder`).
    - **تحديث استعلامات الـ SQL:** إعادة كتابة كافة استعلامات [ReportService](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/report_service.py) لتطابق بدقة جداول `[Sales].[InvoiceHeader]`, `[Sales].[InvoiceDetails]`, `[Inventory].[ProductStock]`, `[Inventory].[Products]`, `[Sales].[Partners]`, `[Accounting].[JournalDetails]`.
    - **استعلامات احتياطية مباشرة (Direct SQL Fallbacks):** تزويد محرك التقارير باستعلامات مباشرة بديلة في حال عدم توفر أو اختلاف بارامترات الإجراءات المخزنة في أي قاعدة بيانات فرعية (WashaDB, JawharaDB, VegtablityDB, zatterDB, OmanCustmerDB) لمنع حدوث أي خطأ 500 وضمان استمرار عرض البيانات اللحظية 100%.
    - **مرونة فك ترميز النماذج [report_models.dart](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/models/report_models.dart):** تحديث كافة دوال `fromJson` لتقرأ المسميات البديلة للأعمدة (PascalCase / camelCase / snake_case) بسلاسة.

14. **📱 التجاوب الكامل مع كافة أحجام شاشات الموبايل (Full Mobile Responsiveness & Adaptive UI):**
    - **شاشة تسجيل الدخول [LoginScreen](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/login_screen.dart):** تكيف الهوامش وأحجام الخطوط والشعار مع الشاشات الضيقة (< 400px)، وتأمين الواجهة بـ `SafeArea` و `SingleChildScrollView` لمنع أي RenderFlex Overflow عند ظهور لوحة المفاتيح.
    - **كروت المؤشرات [KpiCardWidget](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/kpi_card_widget.dart):** إضافة `FittedBox` التلقائي لتقليص حجم المبالغ المالية الكبيرة تلقائياً داخل البطاقة دون الخروج عن الإطار.
    - **أشرطة التصفية والتقارير:** تزويد جميع الأشرطة العلوية بالتمرير الأفقي السلس `SingleChildScrollView(scrollDirection: Axis.horizontal)`، وتنسيق بطاقات الفواتير والأصناف والديون عبر `Wrap` التلقائي لمنع تداخل النصوص.
    - **الرسوم البيانية [SalesChartWidget](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/sales_chart_widget.dart):** ضبط الترويسة ومفتاح الألوان عبر `Wrap` لتتكيف تلقائياً مع الشاشات الضيقة.

---

## 78. تطوير الداشبورد التفاعلية (Clickable Deep Drill-Down) والتوافق الصارم مع الإجراءات المخزنة (Pure Stored Procedures) وحظر الكاش

### 📌 الأهداف والتطوير المنفذ:

1. **الداشبورد التفاعلية واستكشاف التفاصيل بالضغط (Clickable Dashboard & MetricDetailSheet):**
   - **تحويل بطاقات المؤشرات (KPI Cards) إلى عناصر قابلة للنقر دائماً:**
     - ترقية [KpiCardWidget](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/kpi_card_widget.dart) لتدعم خاصية `onTap`، مع إضافة تأثير التموج (Ripple Effect)، وتغيير مؤشر الفأرة إلى يد تفاعلية (`SystemMouseCursors.click`)، وإظهار شارة نصية وأيقونة أنيقة في الركن السفلي: `تفاصيل ❯`.
     - في [DashboardOverviewTab](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/dashboard_overview_tab.dart)، تم ربط البطاقات الأربع الرئيسية بنموذج `effectiveSummary` لضمان قابليتها للنقر اللحظي 100% في جميع الأوقات حتى أثناء مراحل التحميل الأولية.
   - **نافذة التفاصيل العميقة المنبثقة [MetricDetailSheet](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/metric_detail_sheet.dart):**
     - تصميم نافذة عصرية متكيفة تظهر كـ `Modal Bottom Sheet` انسيابي على شاشات الهواتف المحمولة وكـ `Dialog` منسق على شاشات سطح المكتب والأجهزة اللوحية.
     - **تفاصيل المبيعات (`MetricType.sales`):** إجمالي المبيعات، المبيعات النقدية المعتمدة، المبيعات الآجلة، إجمالي الخصومات، ومتوسط قيمة الفاتورة.
     - **تفاصيل الأرباح (`MetricType.profit`):** مجمل الربح من المبيعات، المصروفات التشغيلية المخصومة، صافي الربح التشغيلي، وهامش الربح الصافي %.
     - **تفاصيل الفواتير (`MetricType.invoices`):** إجمالي عدد الفواتير المنفذة، متوسط الفاتورة الواحدة، القيمة الإجمالية، والمعدل التقديري لعدد الفواتير يومياً.
     - **تفاصيل الذمم والديون (`MetricType.receivables`):** إجمالي المستحقات والديون المتبقية، مبيعات الآجل، ونسبة مساهمة الآجل في المبيعات.
     - **تفاصيل كبار العملاء (`CustomerDetailSheet`):** عند النقر على أي عميل من قائمة كبار العملاء في الداشبورد، تفتح بطاقة تحليلية تتضمن (اسم العميل، إجمالي المسحوبات، عدد الفواتير، متوسط قيمة الطلب، ونسبة مساهمته المئوية في إجمالي مبيعات الفترة).
   - **التنقل السريع من الرسوم البيانية:**
     - تحويل ترويسات [SalesChartWidget](file:///d:/Vegtablity/VegtablityManagerApp/lib/widgets/sales_chart_widget.dart) و [ProfitBarChartWidget](file:///d:/Vegtablity/VegtablityManagerApp/lib/widgets/profit_bar_chart_widget.dart) إلى أزرار تنقل تفاعلية فورية تنقل المستخدم إلى تبويب حركة المبيعات (Tab 6) وتبويب أرباح الأصناف (Tab 1) بضغطة زر واحدة.
   - **إلغاء حقل ضريبة المبيعات (`totalTax`) كلياً:**
     - بناءً على التوجيه المعتمد ("لا حاجة لها")، تم حذف حقل `totalTax` و `total_tax` تماماً من:
       - كلاس [DashboardSummaryModel](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/models/dashboard_summary_model.dart).
       - خدمة [report_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/report_service.py).
       - واجهات العرض والرسوم البيانية ونافذة التفاصيل [MetricDetailSheet](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/widgets/metric_detail_sheet.dart).

2. **الاعتماد الصارم على معمارية الإجراءات المخزنة فقط (Pure Stored Procedures Architecture):**
   - **منع الاستعلامات المباشرة (No Inline SQL):** تنقيح دالتي `get_dashboard_summary` و `get_executive_pnl_summary` داخل [report_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/report_service.py) من أي جمل SQL نصية مباشرة، والاعتماد الحصري الكامل على تنفيذ الإجراءات المخزنة:
     - `EXEC [Reports].[sp_DashboardSummary]`
     - `EXEC [Reports].[sp_ExecutivePnLSummary]`
     - `EXEC [Settings].[sp_CompanySettings_Get]`
   - **توحيد وتبويب الإجراءات المخزنة:** ترتيب وتبويب الإجراءات في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) واستدعائها قياسياً عبر [db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py) لضمان أقصى سرعة وأمان وتوافق مع قواعد البيانات الفرعية.

3. **اسم وشعار المنشأة ديناميكي 100% من جدول `[Settings].[CompanySettings]`:**
   - **قراءة الاسم الحقيقي للشركة دون أي تعديل ("كما كان الأول"):**
     - تمكين جلب وعرض اسم الشركة كما هو مسجل في قاعدة البيانات دون إضافة ملحقات ثابتة أو العودة لنصوص برمجية صلبة.
     - ترقية [CompanySettingsModel.fromJson](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/models/company_settings_model.dart) للبحث المرن عن حقل اسم الشركة عبر فحص كافة التسميات المحتملة (`CompanyName`, `company_name`, `companyName`, `Name`, `name`) والتنظيف من الفراغات الزائدة.
   - **التحديث الفوري وإلغاء الكاش القديم:**
     - تعديل [auth_provider.dart](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/providers/auth_provider.dart) لقراءة قاعدة البيانات المحددة المحفوظة في `SharedPreferences` أولاً، وتمرير معامل `force: true` عند الاستدعاء الأولي لمنع الاحتفاظ ببيانات شركة سابقة في الذاكرة.
     - إضافة دورة حياة `initState` إلى [manager_main_screen.dart](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/lib/screens/manager_main_screen.dart) ومراقبة فورية لمطابقة `loadedCompanyDb` مع الشركة المحددة، مما يضمن تحديث اسم وشعار الشركة فور تبديل المنشأة أو فتح اللوحة.
   - **استدعاء الـ SP القياسي:** ضبط `SETTINGS_COMPANY_GET = "EXEC [Settings].[sp_CompanySettings_Get]"` لضمان سرعة الاستجابة والتوافق مع محرك pyodbc.

4. **حظر كاش المتصفح القديم وإلغاء Service Worker Caching نهائياً:**
   - **تشخيص سبب عدم انعكاس خاصية Clickable بعد إعادة البناء:**
     - عند بناء Flutter Web، يقوم محرك Flutter افتراضياً بإنشاء Service Worker باستراتيجية `offline-first`، مما كان يجعل المتصفحات تقرأ كود `main.dart.js` القديم من كاش الذاكرة المحلي للمتصفح (`CacheStorage`) وتتجاهل النسخة الجديدة المنقولة للسيرفر.
   - **فئة `NoCacheStaticFiles` بخادم FastAPI [main.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/main.py):**
     - تم إنشاء فئة مخصصة لحظر الكاش ترسل ترويسات منع التخزين الصارمة على كافة ملفات الواجهة (`.js`, `.html`, `.json`, `.wasm`):
       ```http
       Cache-Control: no-cache, no-store, must-revalidate
       Pragma: no-cache
       Expires: 0
       ```
   - **بناء الويب باستراتيجية إلغاء الكاش:**
     - بناء الحزمة بأمر:
       ```bash
       flutter build web --release --pwa-strategy=none
       ```
     - ترفيع مؤشر إصدار البوتستراب في [web/index.html](file:///d:/VB.NET/backup/Vegtablity/VegtablityManagerApp/web/index.html) إلى `?v=5`، وتفعيل كود الجافاسكربت لإلغاء أي Service Worker قديم ومسح `window.caches` تلقائياً عند فتح الصفحة.





5. **شاشة تسجيل الدخول WPF - مسار تعديل كلمة المرور بنمط MVVM كامل وإجراء مخزن مخصص:**
   - **الهدف والتنفيذ:** استبدال رسالة التنبيه القديمة لزر "نسيت كلمة المرور؟" (Forgot Password) بمسار تفاعلي مدمج وسلس لتعديل كلمة المرور داخل نافذة تسجيل الدخول نفسها [LoginWindow.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/LoginWindow.xaml).
   - **الإجراء المخزن المخصص `[Security].[sp_User_ChangePassword]`:**
     - تمت إضافته وتوثيقه داخل ملف [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql).
     - يتحقق بأمان من مطابقة اسم المستخدم وكلمة المرور الحالية (القديمة) المشفرة عبر Hash، ومن كون الحساب نشطاً (`IsActive = 1`).
     - يقوم بتحديث `PasswordHash` بكلمة المرور الجديدة المشفرة وإرجاع كود الحالة والرسالة التوضيحية (`StatusCode`, `Message`).
   - **تبويب وثوابت الإجراءات [StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb):**
     - إضافة الثابت `SP_USER_CHANGE_PASSWORD = "[Security].[sp_User_ChangePassword]"` في تبويب مخطط الأمان `Security Schema - Users`.
   - **طبقة الخدمات [UserService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/UserService.vb):**
     - إضافة النموذج `ChangePasswordResult` لتمثيل نتيجة التحقق والتحديث.
     - إضافة الدالة `ChangePassword(username, oldPassword, newPassword)` التي تشفر كلمات المرور بنظام التشفير القياسي للنظام وتستدعي الـ SP عبر Dapper دون أي جمل SQL نصية مباشرة.
   - **نموذج العرض [LoginViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/LoginViewModel.vb):**
     - دعم التبديل التفاعلي بين نموذج الدخول ونموذج تعديل كلمة المرور بواسطة الخاصية `IsChangePasswordMode`.
     - التحقق الدقيق من صحة كافة المدخلات لكل حقل على حدة (التحقق من الإلزام، الطول، عدم تطابق كلمة المرور الجديدة مع القديمة، وتطابق تأكيد كلمة المرور الجديدة).
     - تشغيل العملية في خلفية غير متزامنة مع ضبط رسائل التنبيه والنجاح (`ChangeSuccessMessage` / `ChangeErrorMessage`) ومؤشر التشغيل.
   - **واجهة المستخدم والتكامل [LoginWindow.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/LoginWindow.xaml) و [LoginWindow.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/LoginWindow.xaml.vb):**
     - تصميم واجهة أنيقة متوافقة مع الهوية البصرية الحالية ومجهزة بشارات إشعار للخطأ والنجاح.
     - تفريغ حقول كلمات المرور تلقائياً وبأمان فور إتمام التغيير بنجاح أو عند الرجوع إلى واجهة تسجيل الدخول.

6. **نظام الحضور والانصراف ومسير الرواتب - مراعاة الإجازات ومباشرة العمل واحتساب ساعات الدوام والغياب:**
   - **الهدف والتنفيذ:**
     - استبعاد الموظفين الذين في إجازات معتمدة وقائمة من كشف تسجيل الحضور والانصراف تلقائياً حتى تاريخ تسجيل "مباشرة العمل" (Resume Duty).
     - احتساب مسير الرواتب الشهري بدقة تامة اعتماداً على سجل الحضور والانصراف وسجل الإجازات ومباشرة العمل.
   - **قواعد احتساب الرواتب عند توليد المسير:**
     1. **الموظف في إجازة طوال الشهر (لم يباشر العمل):** تُحسب أيام العمل المستحقة = 0، والراتب والبدلات = 0، مع تدوين ملاحظة توضيحية.
     2. **الموظف الذي بدأت إجازته خلال الشهر:** يُدرج ويُحسب له الراتب حتى تاريخ بداية الإجازة (من بداية الشهر حتى اليوم السابق لبدء الإجازة).
     3. **الموظف الذي باشر العمل خلال الشهر:** يُدرج ويُحسب له الراتب من بداية تاريخ مباشرة العمل حتى نهاية الشهر.
     4. **احتساب ساعات الدوام والغياب من واقع سجل الحضور:** احتساب ساعات الإضافي، أيام الإضافي، وأيام الغياب وخصوماتها ودقائق التأخير وخصمها من الراتب تلقائياً.
   - **الإجراءات المخزنة المحدثة في [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):**
     - `[HR].[sp_Attendance_GetByDate]`: استبعاد الموظفين في إجازات حتى مباشرة العمل.
     - `[HR].[sp_Attendance_GetOnLeave]`: جلب الموظفين في إجازات حالياً لعرضهم في شريط التنبيه بالواجهة.
     - `[HR].[sp_Attendance_Save]`: منع تسجيل حضور لموظف في إجازة قبل مباشرة العمل وحفظ التعديلات بأمان.
     - `[HR].[sp_Payroll_GenerateBatch]`: خوارزمية ذكية لاحتساب وتوليد الرواتب بالتناسب الزمني (Proration) ومراعاة الحضور والغياب والإجازات والمباشرة.
   - **تبويب الثوابت [StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb):**
     - إضافة الثابت `SP_HR_ATTENDANCE_GETONLEAVE = "[HR].[sp_Attendance_GetOnLeave]"`.
   - **طبقة الخدمات [HRService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/HRService.vb):**
     - إضافة دالة `GetEmployeesOnLeaveByDate(attDate)`.
   - **واجهة الحضور والرواتب (WPF):**
     - في [HRAttendancePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAttendancePage.xaml): إضافة شريط تنبيهي ذكي يوضح الموظفين الموجودين في إجازات والمستبعدين من الحضور حتى مباشرة العمل.
     - في [AttendanceRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AttendanceRowControl.xaml): إضافة زر حفظ وتعديل فوري لكل سطر (`💾`) بجانب أزرار الحفظ الجماعي.
     - في [PayrollRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/PayrollRowControl.xaml): إضافة شارة توضيحية لبيانات الإجازة ومباشرة العمل المحسوب الراتب بناءً عليها.

7. **معالجة ثبات واسترجاع بيانات الحضور والانصراف (Attendance Data Persistence & SQL Date Normalization):**
   - **الهدف والتنفيذ:**
     - حل مشكلة عدم استرجاع أو ظهور التعديلات المحفوظة لسجلات الحضور والانصراف لموظف عند إعادة فتح وعرض اليوم لاحقاً.
   - **التحليل الفني الجذري والمعالجة:**
     1. **توحيد ومطابقة التواريخ في SQL Server:**
        - في الإجراءين `[HR].[sp_Attendance_GetByDate]` و `[HR].[sp_Attendance_Save]` داخل [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql): تم تحويل مقارنة التواريخ والـ `LEFT JOIN` والتحقق من الوجود والتحديث إلى `CAST(AttendanceDate AS DATE) = CAST(@AttendanceDate AS DATE)` منعاً لأي تعارض قد ينشأ من وجود أجزاء وقتية (Time Parts) في حقول أو معاملات قاعدة البيانات.
     2. **حظر الاستبدال التلقائي للبيانات أثناء دورة حياة أدوات WPF (Virtualization Load Lifecycle):**
        - في [AttendanceRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/AttendanceRowControl.xaml.vb): كان حدث `CmbStatus_SelectionChanged` ينفذ كود الضبط التلقائي الذكي فور إنشاء السطر وتحميله في `ListBox`، مما كان يعيد ضبط ساعات العمل إلى 8 ساعات وخصم الغياب إلى 0 تلقائياً بمجرد العرض؛ تم تقييد هذا السلوك عبر:
          ```vb
          If CmbStatus.IsDropDownOpen OrElse CmbStatus.IsKeyboardFocusWithin Then
          ```
          وبذلك لا يتم تعديل قيم السجل إلا عند قيام المستخدم بتغيير الحالة بيده فعلياً، مع إضافة دالة `SyncStatusWithRecord` للمزامنة الآمنة لعنصر القائمة المنسدلة دون تعديل السجل.
     3. **تحديد نوع المعامل الصريح في طبقة الخدمات:**
        - في [HRService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/HRService.vb): تم تمرير تاريخ الحضور بصيغة `.Date` وبنوع بيانات صريح `DbType.Date` في دوال `GetAttendanceByDate` و `GetEmployeesOnLeaveByDate` و `SaveAttendanceRecord`.

8. **تطوير وترقية أداة القائمة المنسدلة الذكية `SearchableDropdown` وحل مشكلة تحديد وحذف وتغيير الأسماء:**
   - **الهدف والتنفيذ:**
     - حل المشكلة التي كانت تواجه المستخدم عند الرغبة في تحديد اسم تم اختياره مسبقاً لحذفه أو تغييره، وتوفير تجربة مستخدم (UX) فائقة السلاسة والسرعة دون المساس بأي من الوظائف القائمة للأداة.
   - **التحليل الفني الجذري لأسباب المشكلة القديمة:**
     1. *إلغاء التحديد التلقائي:* في نظام WPF، عند النقر بالماوس على مربع البحث `SearchBox` وهو غير مركز عليه، كان الحدث `GotFocus` يستدعي `SelectAll()`، ولكن لعدم وضع `e.Handled = True` في `PreviewMouseLeftButtonDown`، كان حدث الماوس الافتراضي الداخلي للـ TextBox يلغي التحديد فوراً ويثبت المؤشر مكان النقرة، فلا يظهر النص مظللاً.
     2. *اعتراض الـ Popup للمؤشر ومنع السحب (Drag):* كان النقر يفتح القائمة فوراً لوجود نص قديم (`DropPopup.IsOpen = True`)، وبما أن القائمة تعمل بـ `StaysOpen="False"`، فإن أي نقرة أو محاولة سحب بالماوس لتحديد النص كان الـ Popup يبتلعها فوراً ويغلق القائمة، مما يعطل التحديد تماماً بالماوس.
     3. *غياب زر مسح مباشر ومسار تفريغ نظيف:* لم يكن هناك زر سريع لتفريغ الحقل، كما أن دالة `ClearSelection()` السابقة كانت تتجاهل إطلاق حدث التصفية `SearchChanged` بسبب متغير التعليق `_busy`.
   - **مزايا وتحديثات الأداة المطورة بالتفصيل (Key Features & Enhancements):**
     1. **التحديد الكلي التلقائي بنقرة واحدة (Single-Click SelectAll):**
        - في [SearchableDropdown.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml.vb): بمجرد النقر على الحقل غير النشط، يتم التركيز عليه وتحديد الاسم كاملاً مع تعيين `e.Handled = True` لمنع إلغاء التظليل؛ ويكفي أن يضغط المستخدم زر `Backspace` أو `Delete` أو يبدأ بكتابة اسم جديد ليتم التعديل والاستبدال فوراً وبنقرة زر.
     2. **دعم النقر المزدوج (Double-Click Select):**
        - إضافة معالج `SearchBox_MouseDoubleClick` لتحديد كامل النص عند النقر المزدوج حتى في حال كان الحقل يمتلك التركيز بالفعل.
     3. **زر المسح المباشر السريع ✕ (Clear Button):**
        - في [SearchableDropdown.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml): زر أنيق مدمج في نهاية الحقل يظهر تلقائياً عند وجود نص أو عنصر محدد، وبضغطة واحدة يمسح النص، يعين `SelectedItem = Nothing`، يطلق حدث `SearchChanged(Me, "")` لإعادة القائمة كاملة، ويعيد التركيز لمربع البحث.
     4. **زر السهم المنسدل التفاعلي ▼ (Dropdown Toggle Button):**
        - زر مدمج يتيح فتح وإغلاق قائمة النتائج في أي لحظة لاستعراض كامل العناصر دون إجبار المستخدم على إدخال نص.
     5. **زر الهروب الذكي (Smart Escape Key):**
        - الضغط على `Esc` يقوم بإغلاق القائمة إذا كانت مفتوحة، أو بمسح الاسم المحدد وتفريغ الحقل فوراً إذا كانت القائمة مغلقة.
     6. **هوامش أمان واتساق كامل مع اللغة العربية (RTL Safe Padding):**
        - تم تزويد الـ TextBox بهامش داخلي أمان (`Padding="10,0,52,0"`) يمنع نهائياً تداخل النصوص الطويلة مع أزرار الإجراء، مع مراعاة اتجاه القراءة من اليمين لليسار.
     7. **الارتفاع التلقائي المتكيف (Flexible Responsive Height):**
        - تحويل الارتفاع إلى مرن متكيف (`VerticalAlignment="Stretch"`) ليتناسب تلقائياً مع نماذج الإدخال الكبيرة (ارتفاع 38px مثل شاشة الإجازات وعروض الأسعار) ومع سطور الجداول والفواتير (ارتفاع 32px مثل فواتير المبيعات والمشتريات).
     8. **الحفاظ التام على المميزات السابقة:**
        - استمرار عمل ميزة الظهور التلقائي للنتائج بمجرد بدء كتابة النص، استمرار التنقل التتابعي السريع بزر `Enter`، والحفاظ على الربط الثنائي `TwoWay DataBinding` مع نمط MVVM دون أي تعارض.

9. **إضافة قسم إعدادات وضوابط احتساب الرواتب (Payroll Calculation Rules) وربطها بمسير الرواتب ونظام الصلاحيات:**
   - **الهدف والتنفيذ:**
     - توفير مرونة كاملة لإدارة المنشأة في تحديد معايير وضوابط احتساب الرواتب شهرياً وحفظها في قاعدة البيانات المركزية، وعكسها ديناميكياً وبشكل تلقائي على كافة عمليات توليد الرواتب مع توفير شريط تعريفي توضيحي بالضوابط المعتمدة في أعلى شاشة مسير الرواتب، وتقييد إمكانية تعديل الضوابط أو الوصول إليها عبر منظومة الصلاحيات الإدارية للمستخدمين.
   - **التطوير في قاعدة البيانات (SQL Server Layer):**
     1. **جدول إعدادات وضوابط الرواتب (`[HR].[PayrollSettings]`):**
        - تم إنشاء جدول مفرد (Singleton Pattern مقيد بـ `SettingID = 1`) يحتوي على:
          - `StandardMonthlyDays`: عدد أيام العمل المعيارية للشهر (الافتراضي 30 يوماً).
          - `DailyWorkHours`: عدد ساعات العمل اليومية الرسمية (الافتراضي 8.0 ساعات).
          - `OvertimeHourMultiplier`: مضاعف أجر الساعة الإضافية (الافتراضي 1.5x).
          - `OvertimeDayMultiplier`: مضاعف أجر اليوم الإضافي وعطلات الراحة (الافتراضي 1.5x).
          - `CalculationBasis`: وعاء الاحتساب (`BasicOnly` للأساسي فقط أو `GrossTotal` للإجمالي).
          - `EnableDelayDeduction`: تفعيل/تعطيل خصم التأخير (BIT).
          - `DelayGracePeriodMinutes`: فترة السماح الإجمالية للتأخير شهرياً بالدقائق (الافتراضي 0 دقيقة).
          - `AbsenceDayMultiplier`: مضاعف خصم يوم الغياب (الافتراضي 1.0x).
          - `Notes`: الملاحظات اللائحية.
          - `UpdatedAt`, `UpdatedBy`: التوثيق الزمني وهوية المستخدم.
     2. **الإجراءات المخزنة الجديدة (`sp_PayrollSettings_Get` & `sp_PayrollSettings_Save`):**
        - قراءة وحفظ وتحديث الضوابط بأمان وفق المعايير المعتمدة.
     3. **تحويل احتساب مسير الرواتب في `[HR].[sp_Payroll_GenerateBatch]` إلى ديناميكي بالكامل:**
        - قراءة الضوابط المعتمدة من `[HR].[PayrollSettings]`.
        - استبدال كافة الأرقام الثابتة (30 يوماً، 240 ساعة، 1.5x، خصم التأخير) بالقيم الديناميكية المحفوظة.
        - تطبيق وعاء الاحتساب المحدد (الأساسي فقط أو الأساسي + البدلات) على حسابات أجر الساعة وأجر اليوم والغياب والإضافي.
        - مراعاة فترة السماح المحددة للتأخير وخصم ما زاد عنها فقط في حال تفعيل الخصم.
   - **النماذج وطبقة الخدمات (Models & Services):**
     - إنشاء نموذج [PayrollSettings.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/HR/PayrollSettings.vb) في مساحة الأسماء `Models.HR` يدعم `INotifyPropertyChanged` وحساب تلقائي لـ `MonthlyWorkHours`، ونص الملخص `SummaryText`، وخصائص الربط الثنائي لوعاء الاحتساب.
     - إضافة دوال `GetPayrollSettings()` و `SavePayrollSettings()` في [HRService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/HRService.vb) مع تسجيل ثوابت الإجراءات في [StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb).
   - **شاشة إعدادات الموارد وتخصيص الحقول المحدثة (`HRSettingsPage`):**
     - ترقية [HRSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRSettingsPage.xaml) و [HRSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRSettingsViewModel.vb) بنظام تبويب تفاعلي عصري:
       - **التبويب الأول (⚙️ ضوابط وقواعد الرواتب):** 4 بطاقات ERP احترافية بتأثيرات ظلال وألوان دلالية تغطي:
         1. معايير الشهر وساعات الدوام الرسمية مع شارة حساب إجمالي ساعات الشهر.
         2. قواعد احتساب العمل الإضافي والعطلات مع صندوق توضيح معادلات الاحتساب.
         3. وعاء الاحتساب (خيارات RadioButton للأساسي والإجمالي) وضوابط خصم الغياب والتأخير وسماح الدقائق.
         4. ملاحظات اللائحة، وتوثيق آخر تحديث وتاريخه، وزر الحفظ والاعتماد المباشر.
       - **التبويب الثاني (🧩 حقول الموظفين والتنبيهات):** إدارة وتخصيص الحقول الإضافية وشبكة البطاقات والتنبيهات المسبقة.
   - **شريط الضوابط المعتمدة في شاشة مسير الرواتب (`HRPayrollPage`):**
     - في [HRPayrollPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRPayrollPage.xaml): إضافة شريط تنبيه وتعليق متميز باللون الأخضر الهادئ يعرض شارات دلالية لكافة الضوابط الحالية المطبقة بالمسير: أيام الشهر، ساعات اليوم والشهر، وعاء الاحتساب، مضاعف إضافي الساعات والأيام، مضاعف الغياب، وفترة سماح التأخير.
     - إضافة زر إجراء سريع **"⚙️ تعديل الضوابط"** ينقل المستخدم مباشرة لصفحة إعدادات الضوابط مع فتح تبويب الرواتب افتراضياً.
   - **إدارة صلاحيات المستخدمين والتحكم بظهور القوائم والأزرار (Permissions & Security):**
     - تسجيل بند الصلاحية باسم `"HRSettings"` ("إعدادات الموارد وضوابط الرواتب") في [UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb) وتعيين صلاحيات كاملة افتراضية للمدير العام في قاعدة البيانات.
     - **الشريط الجانبي (Sidebar Menu):** يظهر أو يختفي عنصر "إعدادات الموارد وضوابط الرواتب" تلقائياً بالاعتماد على صلاحية العرض `CanViewForm(roleID, "HRSettings")` في [DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb).
     - **شاشة مسير الرواتب:** يرتبط ظهور زر الإجراء السريع "⚙️ تعديل الضوابط" بخخاصية `CanModifyRules` التي تفحص صلاحيات الرول لديه؛ فإذا لم تكن لديه صلاحية العرض والتعديل لـ `HRSettings`، يختفي الزر تماماً من الشاشة (`Visibility.Collapsed`).
     - **صفحة الإعدادات:** يتم تعطيل أزرار الحفظ تلقائياً في حال عدم توفر صلاحية التعديل `CanEditSettings` لمنع أي تعديل غير مصرح به.

10. **تصحيح وضبط احتساب مسير الرواتب (تثبيت الراتب الأساسي والبدلات وتفعيل الضوابط الديناميكية للخصومات والإضافي):**
    - **الهدف والتنفيذ:**
      - معالجة الخطأ الذي كان يتسبب في تجزئة أو إنقاص الراتب الأساسي بالتناسب عند مباشرة العمل أو الإجازات خلال الشهر؛ وتصحيحه بحيث يظل **الراتب الأساسي والبدلات ثابتة تماماً** كما هي في عقد وملف الموظف دون أي إنقاص، مع ترحيل أيام عدم المباشرة أو أيام الإجازة لتُسجل في خانة **الأيام المخصومة (`DeductionDays`)** واقتطاع قيمتها المالية في خانة **مبلغ الخصم (`DeductionAmount`)**.
      - معالجة وتصحيح احتساب الخصم (بالأيام) والإضافي (بالساعات والأيام) ليعتمد ديناميكياً على **إعدادات وضوابط الرواتب المتغيرة والجديدة** المحفوظة في `[HR].[PayrollSettings]` بدلاً من أي معادلات أو نسب ثابتة، سواء أثناء التوليد التلقائي في SQL Server أو أثناء التعديل اليدوي في واجهة مسير الرواتب ببرنامج WPF.
    - **التعديلات الفنية في قاعدة البيانات (SQL Server Layer):**
      1. **إجراء التوليد المحدث `[HR].[sp_Payroll_GenerateBatch]`:**
         - قراءة معايير وضوابط الرواتب الحالية من `[HR].[PayrollSettings]`: أيام الشهر المعيارية (`@StandardMonthlyDays`)، ساعات اليوم (`@DailyWorkHours`)، ساعات الشهر (`@MonthlyWorkHours`)، مضاعف الإضافي للساعات والأيام (`@OvertimeHourMultiplier`, `@OvertimeDayMultiplier`)، وعاء الاحتساب (`@CalculationBasis`)، مضاعف الغياب (`@AbsenceDayMultiplier`)، وسماح التأخير (`@DelayGracePeriodMinutes`).
         - **تثبيت الراتب والبدلات:** إدراج `BasicSalary = e.BasicSalary`, `HousingAllowance = e.HousingAllowance`, `TransportAllowance = e.TransportAllowance`, `OtherAllowances = e.OtherAllowances`.
         - **احتساب أيام الخصم ومبلغه:** حساب `UnworkedLeaveDays` (الأيام غير المشغولة في الشهر لعدم مباشرة العمل أو بدء إجازة) وجمعها مع أيام الغياب من سجل الحضور `TotAbsence` لتكوين `DeductionDays`، واحتساب `DeductionAmount` بناءً على معدل أجر اليوم ومضاعف الغياب المعتمدين.
         - **صافي الراتب:** استخراج صافي الراتب بدقة متناهية: `(الأساسي + البدلات + الإضافي) - (الخصومات + التأخير + السلف)`.
      2. **إجراء الحفظ المحدث `[HR].[sp_Payroll_SaveDetail]`:**
         - إضافة معامل `@DeductionDays DECIMAL(5,2) = 0` وتحديث عمود `DeductionDays` في جدول `[HR].[PayrollDetails]` لضمان حفظ وتحديث أيام الخصم يدوياً عند تعديلها من الواجهة.
    - **التعديلات الفنية في طبقة النماذج والواجهات (WPF & MVVM Layer):**
      1. **نموذج مسير الرواتب [PayrollDetail.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/HR/PayrollDetail.vb):**
         - إضافة خاصية الربط العام بالضوابط النشطة: `Public Shared Property CurrentSettings As PayrollSettings`.
         - إضافة دوال برمجية مساعدة لجلب: وعاء الاحتساب (`BasicOnly` أو `GrossTotal`)، أيام الشهر، ساعات الشهر، ومضاعف أجر الساعة الإضافية واليوم الإضافي ويوم الغياب.
         - تعديل موجهات التغيير (Setters) لخصائص `OvertimeHours`, `OvertimeDays`, `DeductionDays` و `RecalculateSmart` لتعتمد كلياً على هذه الدوال الديناميكية، مما يضمن احتساب مبالغ الإضافي والخصومات فورياً وفق الضوابط المحددة ودون أي قيم أو نسب مجمدة كودياً.
         - إيقاف الاحتساب التلقائي القسري عند مجرد تعيين الراتب الأساسي أثناء استرجاع السجلات من قاعدة البيانات للحفاظ على سلامة ودقة القيم المحسوبة في السيرفر.
      2. **نموذج العرض [HRPayrollViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRPayrollViewModel.vb):**
         - مزامنة الضوابط المعتمدة تلقائياً عبر ربط `ActivePayrollSettings` بـ `PayrollDetail.CurrentSettings` عند تحميل الصفحة، عند تحديث المسير، وعند تغيير الضوابط.
      3. **طبقة الخدمات [HRService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/HRService.vb):**
         - تمرير معامل `@DeductionDays` في دالة `SavePayrollDetail(detail)` لضمان الحفظ المتبادل بين الواجهة وقاعدة البيانات.

11. **معالجة الموظفين المنتهية خدماتهم في مسير الرواتب الشهري بالتناسب الزمني الدقيق:**
    - **المتطلب والهدف:**
      - إدراج الموظفين الذين تم إنهاء خدماتهم (`Terminated` أو `Resigned` أو من لديهم تاريخ انتهاء خدمة مسجل) في مسير الشهر الذي انتهت خدماتهم خلاله، وحساب مستحقاتهم وأجورهم بدقة متناهية **حتى تاريخ انتهاء خدماتهم فقط**.
      - الالتزام التام بالقاعدة الثابتة: **الراتب الأساسي والبدلات تظل ثابتة تماماً دون تجزئة** كما هي مسجلة في ملف الموظف، ويتم احتساب الأيام المتبقية في الشهر بعد تاريخ انتهاء الخدمة كـ **أيام مخصومة (`DeductionDays`)** ويُخصم مقابلها المالي في **مبلغ الخصم (`DeductionAmount`)** وفق ضوابط الرواتب المعتمدة وسعر اليوم القياسي.
      - استبعاد الموظفين الذين انتهت خدماتهم في أشهر سابقة (`TerminationDate < @MonthStart`) نهائياً من مسير الشهر الجديد.
    - **التعديلات الفنية المنفذة:**
      1. **إضافة عمود تاريخ انتهاء الخدمة `EndDate` إلى جدول `[HR].[Employees]`:**
         - إضافة عمود `EndDate DATE NULL` ودمجه في إجراء `sp_Employee_Save`.
      2. **تحديث إجراء حفظ تصفية نهاية الخدمة `[HR].[sp_EndOfService_Save]`:**
         - عند اعتماد تصفية نهاية الخدمة للموظف، يتم تحديث حالته إلى `Terminated` أو `Resigned` وتسجيل تاريخ انتهاء الخدمة مباشرة في `[HR].[Employees].[EndDate] = @EndDate`.
      3. **تطوير إجراء توليد مسير الرواتب الشهري `[HR].[sp_Payroll_GenerateBatch]`:**
         - **تحديد تاريخ انتهاء الخدمة (`TerminationDate`):** استخراج تاريخ الانتهاء من `e.EndDate` أو من أحدث سجل معتمد في جدول تسويات نهاية الخدمة `[HR].[EndOfServiceSettlements]` أو من تاريخ تعديل الحالة `UpdatedAt`.
         - **شرط الشمول في المسير:** يُدرج الموظف إذا عُيّن في الشهر أو قبله (`HireDate <= @MonthEnd`) ولم تنتهِ خدمته قبل بداية الشهر محل المسير (`TerminationDate >= @MonthStart` أو لم تنتهِ خدمته أصلاً).
         - **احتساب أيام انتهاء الخدمة غير المشغولة (`UnworkedTerminationDays`):** إذا انتهت الخدمة خلال الشهر (`TerminationDate BETWEEN @MonthStart AND @MonthEnd`)، تحسب الأيام غير المشغولة كفارق: `@StandardMonthlyDays - DAY(TerminationDate)`.
         - **إجمالي أيام الخصم ومبلغه:** دمج `UnworkedTerminationDays` مع أيام ما قبل التعيين `UnworkedHireDays` وأيام الإجازات `UnworkedLeaveDays` وأيام الغياب `TotAbsence`؛ مما ينتج عنه صافي راتب مستحق يطابق تماماً أيام عمل الموظف حتى يوم انتهاء خدمته.
         - **شارات وملاحظات المسير:** تسجيل ملاحظة واضحة في خانة الملاحظات: `N'إنهاء خدمة في ' + CONVERT(VARCHAR(10), TerminationDate, 120) + N' (مستحق حتى تاريخ انتهاء الخدمة)'` لتظهر تلقائياً كشارة توضيحية بارزة في سطر الموظف بشاشة مسير الرواتب.

12. **مراعاة الموظفين المنتهية خدماتهم في تنبيهات انتهاء الوثائق والتجديدات (`HRAlerts`):**
    - **المتطلب والهدف:**
      - استبعاد الموظفين الذين تم إنهاء خدماتهم (`Terminated` أو `Resigned` أو من لديهم تاريخ انتهاء خدمة مسجل سابق أو حالي) من التنبيهات النشطة للوثائق والتجديدات (الإقامة، جواز السفر، رخصة القيادة، التأمين الصحي، وتجديد العقود)، لتفادي إرسال إشعارات أو تذكيرات غير لازمة لموظفين لم يعودوا على رأس العمل.
      - كذلك استبعاد التنبيه عن أي وثيقة تنتهي بعد تاريخ انتهاء خدمة الموظف (`ExpiryDate > TerminationDate`)؛ لعدم الحاجة لتجديد وثيقة تنتهي بعد مغادرة الموظف للمنشأة.
      - إتاحة خيار تحكم مرن ("تضمين المنتهية خدماتهم") بالواجهة وقاعدة البيانات لمن يرغب في استعراض أو تدقيق وثائق المنتهية خدماتهم، مع تمييزهم بشارة خاصة `🛑 خدمة منتهية` وتعطيل إرسال رسائل تذكير الواتساب لهم.
    - **التعديلات الفنية المنفذة:**
      1. **إجراء استرجاع التنبيهات المحدث `[HR].[sp_Alerts_GetActive]`:**
         - إضافة معامل `@IncludeTerminated BIT = 0` (افتراضياً 0 للاستبعاد التلقائي).
         - ربط الموظف بتاريخ انتهاء خدمته المعتمد `TerminationDate` وفحص حالته.
         - فلترة الموظفين المنتهية خدماتهم والوثائق المنتهية بعد انتهاء الخدمة عند `@IncludeTerminated = 0`.
         - إرجاع حقول `IsTerminated`, `EmployeeStatus`, `TerminationDate` لطبقة التطبيق.
      2. **نموذج البيانات [HRAlertItem.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/HR/HRAlertItem.vb):**
         - إضافة خصائص `IsTerminated`, `EmployeeStatus`, `TerminationDate`.
         - تحديث نص وشارة الحالة لتعرض `خدمة منتهية (YYYY/MM/dd) 🛑` باللون الرمادي الهادئ.
      3. **نموذج العرض [HRAlertsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/HRAlertsViewModel.vb) والخدمة [HRService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/HRService.vb):**
         - تمرير معامل `@IncludeTerminated` وتوفير خاصية `IncludeTerminated` التفاعلية.
         - عزل احتساب العدادات النشطة عن المنتهية خدماتهم ومنع إرسال رسائل تذكير واتساب للمنتهية خدماتهم.
      4. **واجهة التنبيهات [HRAlertsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/HRAlertsPage.xaml) والسطر [DocumentAlertRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DocumentAlertRowControl.xaml):**
         - إضافة مربع اختيار أنيق `☑️ تضمين المنتهية خدماتهم` بشريط الفلترة.
         - عرض شارة بارزة `🛑 منتهي الخدمة` بجانب اسم وقسم الموظف وتعديل التنسيق البصري للسطر.


---

## 79. تحسين الطباعة في الوضع التلقائي وتقليص المسافة للورقة الثانية مع حماية الورقة الأولى [InvoicePrinter]

### أ- تحديد الكود المنفذ فعلياً في تصميم الفاتورة التلقائي:
عند الطباعة في الوضع التلقائي (حيث يكون خيار `UseDetailedInvoiceDesign = False` وخيار `UseCustomInvoiceDesign = False`)، يتوجه أمر الطباعة إلى الكلاس [InvoicePrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/InvoicePrinter.vb).

الكود الذي يتم تنفيذه فعلياً على الطابعة هو فرع **`Else`** داخل حدث الرسم `OnPrintPage`:
1. **`DrawHeader`**: يرسم ترويسة الفاتورة (اسم العميل، نوع الفاتورة `cash`/`credit`، رقم الفاتورة، التاريخ، رقم الحساب، والملاحظات).
2. **`DrawItemRow` (داخل حلقة `While`)**: يرسم أسطر الأصناف سطراً بسطر (التسلسل، الاسم الإنجليزي، الاسم العربي، الوحدة، الكمية، السعر، الإجمالي) بارتفاع 5 مم لكل صف (`ROW_H_MM = 5.0F`).
3. **إجمالي الفاتورة والتفقيط (`FOOTER_TOTAL_CM = 22.5F` للورقة الأولى، و`FOOTER_TOTAL_CM_PAGE2 = 20.7F` للورقة الأخيرة)**: يُطبع في نهاية الصفحة الأخيرة فقط عند انتهاء جميع الأصناف (`If Not hasMore Then`)، مع الحفاظ على موضع الورقة الأولى كما هو في حالة الطباعة على ورقة واحدة (`22.5 سم`)، ورفعه للأعلى في الورقة الأخيرة (`20.7 سم`) بنفس مقدار رفع بداية جدول الأصناف (`5.2 + 15.5 = 20.7 سم`).
4. **تذييل الصفحة (`gt(24.7F)`)**: يطبع رقم الفاتورة وترقيم الصفحات (`صفحة X من Y`).

---

### ب- تحليل المشكلة (لماذا الورقة الأولى مظبوطة والورقة الثانية متباعدة؟):
* **الورقة الأولى:** تبدأ الأصناف عند `ITEM_START_CM = 7.0F` (7.0 سم) وتنتهي عند `ITEM_END_CM = 22.0F` (22.0 سم)، والورقة ارتفاعها 28.0 سم، فيتبقى في ذيل الورقة الأولى فراغ قدره **6.5 سم**.
* **الورقة الثانية (سابقاً):** كان الكود يطبق نفس بداية الورقة الأولى (`7.0 سم`) على الورقة الثانية أيضاً، فتصبح المسافة الفارغة الإجمالية بين آخر سطر في الورقة الأولى وأول سطر في الورقة الثانية = **13.5 سم** (6.5 سم في نهاية الأولى + 7.0 سم في بداية الثانية)، مما يسبب تباعداً كبيراً ونزول أسطر الورقة الثانية للأسفل.

---

### ج- التعديلات المنفذة (مع حماية الورقة الأولى 100%):
1. **عزل وحماية الورقة الأولى بالكامل (`_currentPageNumber = 1`):**
   * بقيت بداية جدول الأصناف في الورقة الأولى عند `ITEM_START_CM = 7.0F` (7.0 سم) دون أي تغيير.
   * بقيت إحداثيات الترويسة في الورقة الأولى كما هي تماماً (`gt(3.0F)`, `gt(4.0F)`, `gt(5.0F)`).
   * بقيت نهاية الجدول `ITEM_END_CM = 22.0F` وأبعاد الورقة المعتمدة (21×28 سم) ثابتة تماماً.
2. **تقليص المسافة في الورقة الثانية وما بعدها (`_currentPageNumber > 1`):**
   * إضافة ثابت مستقل لبداية الأصناف في الورقة الثانية:
     ```vb
     Private Const ITEM_START_CM As Single = 7.0F          ' بداية جدول الأصناف (الورقة الأولى - مظبوطة تماماً)
     Private Const ITEM_START_CM_PAGE2 As Single = 5.2F    ' بداية جدول الأصناف (الورقة الثانية: 3.2 سم لـ Account No + 2.0 سم مسافة = 5.2 سم)
     ```
   * تقليص نقطة بداية أول سطر في الورقة الثانية من **7.0 سم** إلى **5.2 سم** (بفارق **2.0 سم** بعد `Account No:` الواقع عند `3.2 سم`، وهو نفس الفارق البالغ 2.0 سم في الورقة الأولى بين `Account No:` عند 5.0 سم وأول صنف عند 7.0 سم).
   * رفع ترويسة الورقة الثانية بالكامل لتبدأ من `headerTopY = 1.2F` مع الحفاظ على كافة الحقول (`PartnerName`، `Invoice No:`، `Invoice Date:`، `Account No:`، `Payment Type`، `Notes`) وبنفس المسافات البينية الرأسية والأفقية المعتمدة في الورقة الأولى (`+ 1.0F` سم بين رقم الفاتورة والتاريخ، و`+ 1.0F` سم بين التاريخ ورقم الحساب).
   * تحديث دالة `CalculateTotalPages` لحساب إجمالي عدد الصفحات بدقة وفق السعة الجديدة للورقة الثانية.
3. **ضبط نهاية جدول الأصناف وموضع سطر الإجمالي والتفقيط في الورقة الأخيرة (`_currentPageNumber > 1`) بنفس معادلة الورقة الأولى:**
   * **في الورقة الأولى (عند الطباعة على ورقة واحدة `_currentPageNumber = 1`):**
     * يبدأ جدول الأصناف عند `ITEM_START_CM = 7.0F` سم وينتهي عند `ITEM_END_CM = 22.0F` سم (طول الجدول = **15.0 سم**).
     * يقع سطر الإجمالي والتفقيط عند `FOOTER_TOTAL_CM = 22.5F` سم (أي بعد نهاية الجدول بـ **0.5 سم**، وعلى بُعد **15.5 سم** من بداية جدول الأصناف `7.0 سم`)، ولم يتم المساس به إطلاقاً.
   * **في الورقة الأخيرة (الثانية وما بعدها `_currentPageNumber > 1`):**
     * لما كانت بداية جدول الأصناف في الورقة الثانية قد رُفعت للأعلى لتصبح `ITEM_START_CM_PAGE2 = 5.2F` سم (بفارق `-1.8 سم` عن الورقة الأولى)، فقد تم ضبط نهاية الجدول وموضع الإجمالي والتفقيط بنفس النسبة تماماً:
       * نهاية جدول الأصناف في الورقة الثانية: `ITEM_END_CM_PAGE2 = 5.2 + 15.0 = 20.2F` سم.
       * إزاحة سطر الإجمالي والتفقيط للأعلى في آخر جدول الأصناف: `FOOTER_TOTAL_CM_PAGE2 = 5.2 + 15.5 = 20.7F` سم (أي بعد نهاية جدول الورقة الثانية `20.2 سم` بـ **0.5 سم** تماماً كما في الورقة الأولى).
       * توحيد النقطة والمحاذاة الأفقية لسطر الإجمالي والتفقيط في الورقة الأخيرة لتطابق الورقة الفردية تماماً (`gl(18.0F)` للإجمالي و`gl(2.5F)` للتفقيط).

> [!TIP]
> إذا رغبت مستقبلاً في زيادة أو تقليل مسافة أول سطر في الورقة الثانية ببضعة مليمترات، يمكنك تعديل القيمة `ITEM_START_CM_PAGE2` في السطر 24 من [InvoicePrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/InvoicePrinter.vb) (مثلاً جعلها `3.0F` أو `4.0F`) دون أي خشية من التأثير على الورقة الأولى المحمية تماماً.

---

## 80. أداة البحث السريع في أصناف عروض الأسعار للعملاء والموردين وتحديد البند للتعديل الفوري مع حماية الحفظ

### أ- الهدف من التعديل:
في شاشات عروض أسعار العملاء ([QuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/QuotePage.xaml)) وعروض أسعار الموردين ([PurchaseQuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml))، قد يحتوي عرض السعر الواحد على مئات الأصناف الموزعة على عدة صفحات (`PAGE_SIZE = 20`). تم توفير أداة بحث سريعة باستخدام نفس أداة النظام القياسية [SearchableDropdown.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml.vb) لتحميل أسماء الأصناف الموجودة فعلياً داخل عرض السعر، وعند اختيار أي صنف منها يتم الانتقال فوراً إلى صفحته وتحديد السطر الخاص به وتظليله ووضع المؤشر داخل خانة السعر لتعديله مباشرة، **مع ضمان عدم تأثر أو ضياع أي صنف آخر غير معدل عند الحفظ**.

---

### ب- المعمارية الآمنة (لماذا لا تتأثر باقي الأصناف عند الحفظ؟):
1. **عدم المساس بالقائمة الرئيسية للحفظ (`_allQuoteDetails` و `_allDetails`):**
   * يحتفظ كل من [QuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/QuoteViewModel.vb) و [PurchaseQuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseQuoteViewModel.vb) بجميع أصناف العرض في القائمة الرئيسية بالذاكرة (`_allQuoteDetails` / `_allDetails`).
   * عند تنفيذ عملية الحفظ (`ExecuteSave`)، يتم حفظ كافة الأصناف من هذه القائمة الرئيسية مباشرة.
   * لذلك تم إنشاء قائمة مستقلة تماماً مخصصة للبحث فقط باسم `FilteredQuoteItems` تغذي أداة `SearchableDropdown` عبر الدالة `ApplyQuoteItemFilter(searchText)` دون حذف أو تصفية أي عنصر من `_allQuoteDetails` أو `_allDetails`.
2. **الانتقال الذكي لصفحة الصنف وتحديده (`SelectQuoteItemForEdit`):**
  - إضافة الدالتين المشتركتين [`TruncateTo3Decimals`](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/ReportModels.vb#L283-L285) (`Math.Truncate(val * 1000D) / 1000D`) و [`FormatExact3Decimals`](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/ReportModels.vb#L287-L290) في الكلاس [`AccountStatementReport`](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/ReportModels.vb#L277-L355) والكلاس [`AccountStatementItem`](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/ReportModels.vb#L357-L413).
  - توفير خصائص العرض النصية الجاهزة بدون تقريب: `DebitAmountText`, `CreditAmountText`, `BalanceText`, `OpeningBalanceText`, `TotalDebitText`, `TotalCreditText`, و `EndingBalanceText`.

* **تحديث واجهة كشف الحساب وتصدير PDF / CSV (`AccountStatementPage.xaml` & `ReportExporter.vb`):**
  - تحديث أعمدة الجدول (`مدين`، `دائن`، `الرصيد`) وشريط الإجماليات السفلي (`الرصيد الافتتاحي`، `إجمالي المدين`، `إجمالي الدائن`، `الرصيد الختامي`) في [AccountStatementPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/AccountStatementPage.xaml#L171-L243) للربط المباشر بخصائص العرض النصية ذات الـ 3 خانات عشرية بدون تقريب بدلاً من `StringFormat=N3`.
  - تحديث دوال تصدير كشف الحساب [`ExportToCsv`](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb#L472-L533) و [`ExportToPdf`](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb#L538-L685) في [ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ReportExporter.vb) لعرض جميع القيم بـ 3 أرقام عشرية بدون تقريب (بدلاً من `N2` التي كانت تقرب لأقرب رقمين عشريين في ملف الـ PDF).


---

## 84. فصل وتطوير منظومة المزامنة الشاملة (Offline Sync Center) في تطبيق الفلاتر [Vegtablity_App] بنمط MVVM مع دعم المزامنة المنفردة والجماعية ومؤشر التقدم المباشر

### أ- المعمارية المستقلة بنمط MVVM (فصل كامل عن كود الأونلاين والـ ShiftProvider):
حرصاً على عدم التأثير مطلقاً على منطق العمليات الحالية أثناء الاتصال بالإنترنت أو منطق إدارة الوردية (`ShiftProvider` / `active_shift_id`)، تم فصل كامل كود ومنطق المزامنة في ملفات مستقلة تتبع معمارية **MVVM**:
1. **طبقة النماذج (`Models`) — [sync_models.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/sync_models.dart):**
   * `SyncCategoryType`: تصنيف العمليات المعلقة (`invoice`, `voucher`, `wastage`, `stocktake`).
   * `SyncQueueItemModel`: نموذج موحد لأي عملية محفوظة محلياً في الانتظار (العنوان، الوصف/الشريك، المبلغ، التاريخ، عدد البنود، البيانات الخام `rawPayload`، وآخر رسالة خطأ إن وُجدت).
   * `SyncItemResultModel` و `SyncBatchReportModel`: نماذج نتائج المزامنة لكل عملية على حدة وللتقرير الختامي الشامل بعد انتهاء المزامنة.
2. **طبقة الخدمة والتخزين (`Service / Repository`) — [offline_sync_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/offline_sync_service.dart):**
   * قراءة وتحديث طوابير التخزين المحلي في `SharedPreferences` لجميع العمليات الأربع (`unsynced_invoices`, `unsynced_vouchers`, `unsynced_wastages`, `unsynced_stocktakes`).
   * معالجة مشكلة توقف الطابور بالكامل (`Poison Pill`) عند فشل عنصر واحد؛ حيث يتم حذف كل عنصر ينجح فوراً من التخزين المحلي وإكمال مزامنة بقية العناصر السليمة مع تسجيل السبب الدقيق لأي عنصر يتعذر حفظه.
   * دوال مساعدة ثابتة `EnqueueOfflineInvoiceStatic` و `EnqueueOfflineGeneralVoucherStatic` لدعم حفظ فواتير عروض الأسعار ([partner_billing_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_billing_screen.dart)) وسندات القبض والصرف المباشرة ([general_receipt_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_receipt_voucher_screen.dart) و [general_payment_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_payment_voucher_screen.dart)) عند انقطاع الإنترنت.
3. **طبقة نموذج العرض (`ViewModel`) — [sync_viewmodel.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/sync_viewmodel.dart):**
   * إدارة حالة الطوابير الأربعة ومؤشرات التقدم الحية لحظياً (`isSyncing`, `syncedCount`, `remainingCount`, `totalToSyncCount`, `progressFraction`, `currentStatusText`).
   * توفير أوامر المزامنة الثلاثة:
     - `syncSingleItem(item)`: مزامنة عملية واحدة منفردة على حدة.
     - `syncCategory(category)`: مزامنة قسم محدد بالكامل (مثلاً الفواتير فقط أو السندات فقط).
     - `syncAll()`: مزامنة جماعية شاملة بالترتيب المحاسبي السليم (الفواتير $\leftarrow$ السندات $\leftarrow$ الهالك $\leftarrow$ الجرد المخزني).
4. **طبقة الواجهات وعناصر العرض (`Views & Widgets`):**
   * [sync_center_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/sync_center_screen.dart): شاشة **مركز المزامنة والعمليات المعلقة** التي تعرض إحصائيات كل قسم، وتتيح فلترة العمليات، استعراض بنود أي عملية، حذف عملية معلقة، أو **مزامنة كل عملية على حدة** بجانب زر **مزامنة الكل**.
   * [sync_progress_widgets.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/sync_progress_widgets.dart):
     - `LiveSyncProgressBarCard`: شريط مؤشر تحميل مباشر يعمل لحظياً أثناء المزامنة ويعرض النسبة المئوية وعدد العمليات التي تمت مزامنتها والمتبقية والإجمالي واسم العملية الجارية.
     - `SyncResultSummaryDialog`: نافذة التقرير الختامي بعد انتهاء المزامنة لعرض كافة العمليات التي تم حفظها في قاعدة البيانات مع أرقامها المرجعية (`#InvID` / `#VoucherID` / `#WastageID` / `#StockTakeID`) وأي عمليات متبقية مع سبب تعذرها.
     - `HomeSyncBannerWidget`: شريط التنبيه الذكي في الشاشة الرئيسية ([home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)).
   * [settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart): إضافة قسم **إدارة المزامنة والعمليات المعلقة (Offline Sync)** داخل شاشة الإعدادات لفتح مركز المزامنة أو تشغيل المزامنة الفورية.

### ب- تحسينات الأمان في الواجهة الخلفية [VegtablityApi]:
* تحديث [invoice_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/invoice_service.py) و [inventory_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/inventory_service.py) لتخطي رسائل `NOCOUNT` / `Triggers` عبر `while cursor.description is None: cursor.nextset()` والتحقق الآمن من وجود `PartnerID` و `WarehouseID`.
* تحديث [vouchers.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/vouchers.py) لعدم رفض السندات المرسلة في المزامنة إذا كان `ShiftID` غير مرسل واستنتاج الوردية النشطة تلقائياً إن وُجدت.

### ج- استعراض التفاصيل الكاملة للعمليات المعلقة، الحذف المباشر، والطباعة الحرارية بعلامة "وثيقة غير معتمدة / لم تتم مزامنتها":
1. **عرض تفاصيل كل عملية بنفس تصميم شاشة الفواتير والسندات اليومية ([offline_operation_details_sheet.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/offline_operation_details_sheet.dart)):**
   * عند الضغط على أي عملية معلقة أو زر **عرض التفاصيل** في [sync_center_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/sync_center_screen.dart)، تفتح نافذة `OfflineOperationDetailsSheet` المصممة بنفس طابع `_InvoiceDetailsBottomSheet` في `DailyInvoicesScreen`:
     - **الفواتير (مبيعات / مشتريات / عروض أسعار):** تعرض حالة الفاتورة، اسم العميل/المورد، طريقة الدفع، المستودع، الوردية، بيانات التوصيل والشحن إن وُجدت، جدول الأصناف الكامل (`الصنف | السعر | الكمية | الإجمالي`)، تفاصيل الدفع المتعدد (`PaymentSplits`)، والملخص المالي الكامل (`الإجمالي قبل الخصم، الخصم، الصافي الكلي، المدفوع، المتبقي آجل`).
     - **السندات المالية (قبض عميل / صرف مورد / قبض وصرف مباشر عام):** تعرض نوع السند، العميل/المورد أو الحساب المستهدف، حساب الخزينة/الدفع، البيان، جدول الفواتير المسددة بالسند (`Allocations`)، وإجمالي مبلغ السند.
     - **عمليات الهالك والجرد المخزني:** تعرض المستودع، الملاحظات، جدول الأصناف الكامل (الكمية والتكلفة للهالك، أو الرصيد الدفتري والفعلي والفرق للجرد)، وإجمالي القيمة.
2. **زر مستقل لحذف كل عملية معلقة:**
   * إضافة زر واضح ومباشر **حذف العملية** باللون الأحمر في بطاقة كل عملية داخل [sync_center_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/sync_center_screen.dart) وكذلك داخل نافذة التفاصيل [offline_operation_details_sheet.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/offline_operation_details_sheet.dart) مع رسالة تأكيد قبل الحذف النهائي من الطابور المحلي.
3. **طباعة العمليات المعلقة بكامل تفاصيلها مع ترويسة وعلامة مميزة (غير معتمدة / لم تتم مزامنتها):**
   * إضافة الدالة `printOfflineQueueItem` في [offline_sync_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/offline_sync_service.dart) والدالة `printQueueItem` في [sync_viewmodel.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/sync_viewmodel.dart).
   * تحديث مصممات الطباعة الثلاثة ([invoice_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/invoice_print_designer.dart)، [voucher_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/voucher_print_designer.dart)، و [inventory_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/inventory_print_designer.dart)) في جميع أنماط الطباعة (`Sunmi`، `Direct Text ESC/POS`، و `Canvas Raster`) لإضافة لافتة تحذيرية بارزة في أعلى وأسفل الإيصال عند طباعة عملية أوفلاين (`is_offline_unapproved == true`):
     - `*** [ وثيقة غير معتمدة / لم تتم مزامنتها ] ***`
     - `⚠️ عملية محفوظة محلياً بدون اتصال بالإنترنت ⚠️`
     - ورقم الوثيقة يظهر كـ `غير معتمدة (لم تُزامن)` مع طباعة كافة الأصناف والأسعار والخصومات وطرق الدفع بالكامل.


---

## 85. البحث عن الفواتير برقم الهاتف + ملخص الفواتير السابقة للعميل في مبيعات نقدي عام (Phone Invoice Lookup & Customer History Summary Card)

### أ. قاعدة البيانات (`Vegtablity\SQL\SQLVegtablity.sql`)
- **`[Sales].[sp_Invoice_SearchByPhone]`**: إجراء مخزن جديد يبحث عن فواتير المبيعات المعتمدة وغير الملغاة المرتبطة برقم هاتف العميل (سواء في جدول `[Sales].[TempOrderInfo]` لطلبات نقدي عام أو في جدول `[Sales].[Partners]` للعملاء المسجلين)، ويرجع قائمة الفواتير مرتبة من الأحدث إلى الأقدم (`ORDER BY h.InvDate DESC, h.InvID DESC`) شاملاً اسم العميل، العنوان، رقم الهاتف، إجمالي الفاتورة، المدفوع، المتبقي، وعدد الأصناف (`ItemsCount`).

### ب. الواجهة البرمجية الخلفية (`VegtablityApi`)
- **`app/core/db_procedures.py`**: إضافة ثابت `INVOICE_SEARCH_BY_PHONE`.
- **`app/services/invoice_service.py`**: إضافة دالة `search_invoices_by_phone(phone)` التي تجلب قائمة الفواتير مرتبة من الأحدث إلى الأقدم، وتستخرج تلقائياً اسم العميل (`customer_name`) والعنوان (`customer_address`) من أحدث فاتورة، وتحسب إجمالي عدد الفواتير (`total_count`) وإجمالي قيمتها المالية (`total_amount`)، مع دعم استعلام SQL مباشر احتياطي (Fallback) لضمان العمل الفوري.
- **`app/routes/invoices.py`**: إضافة نقطة النهاية `GET /api/v1/invoices/by-phone?phone=...` قبل مسار `/{inv_id}`.

### ج. تطبيق نقاط البيع (`Vegtablity_App`)
1. **`lib/services/api_service.dart`**:
   - إضافة دالة `searchInvoicesByPhone(String phone)` للاتصال بنقطة النهاية `/invoices/by-phone`.
2. **صفحة البحث عن فاتورة (`lib/viewmodels/invoice_lookup_viewmodel.dart` & `lib/screens/invoice_lookup_screen.dart`)**:
   - إضافة خيار التبديل بين **بحث برقم الفاتورة** و **بحث برقم الهاتف**.
   - عند البحث برقم الهاتف، يتم عرض بيانات العميل وملخص (عدد الفواتير + إجمالي الفواتير) متبوعاً بقائمة الفواتير مرتبة من أحدث فاتورة إلى الأقدم، مع إمكانية النقر على أي فاتورة لعرض تفاصيلها الكاملة والعودة للقائمة.
   - إضافة خاصية `readOnlyPrintOnly` لعرض تفاصيل الفاتورة مع السماح **فقط بطباعة الفاتورة** وإخفاء زر التعديل وشريط البحث عند فتحها من شاشة مبيعات نقدي عام.
3. **صفحة بيانات العميل — مبيعات نقدي عام (`lib/screens/temp_order_screen.dart`)**:
   - مراقبة إدخال رقم الهاتف (`_onPhoneChanged`) بحيث يبدأ البحث تلقائياً وبشكل غير متزامن فور الوصول إلى **الرقم الثامن** (`cleanPhone.length >= 8`) دون أي تعطيل أو ثقل أثناء الكتابة.
   - تعبئة حقلي **اسم الزبون** و **العنوان** تلقائياً من بيانات العميل المسترجعة.
   - إضافة كارت جديد **ملخص الفواتير السابقة للعميل** يعرض إجمالي عدد الفواتير وإجمالي قيمتها المالية، وبداخله كروت مصغرة لكل فاتورة مرتبة حسب التاريخ من الأحدث إلى الأقدم، وعند الضغط على أي كارت فاتورة يتم فتح شاشة عرض الفاتورة (`readOnlyPrintOnly: true`) للمعاينة والطباعة فقط دون السماح بالتعديل.


---

## 86. زر تغيير حالة الوردية في WPF وصلاحية التعديل + تحليل سبب تكرار قيد عجز الوردية

### أ. قاعدة البيانات (`Vegtablity\SQL\SQLVegtablity.sql` & `36_Shifts.sql`)
- **`[Sales].[sp_Shift_UpdateStatus]`**: إجراء مخزن مخصص يقوم بتعديل عمود `[Status]` فقط في جدول `[Sales].[Shifts]` (`UPDATE [Sales].[Shifts] SET [Status] = @Status WHERE [ShiftID] = @ShiftID`) دون أي تغييرات إضافية.

### ب. تطبيق سطح المكتب WPF (`Vegtablity`)
- **`Helpers/StoredProcedures.vb`**: إضافة الثابت `SP_SHIFT_UPDATESTATUS = "[Sales].[sp_Shift_UpdateStatus]"`.
- **`Services/ShiftService.vb`**: إضافة دالة `UpdateShiftStatus(shiftID, newStatus)` لاستدعاء الإجراء المخزن.
- **`Models/Shift.vb`**: تحويل `Status` إلى خاصية تدعم `INotifyPropertyChanged` لتحديث الواجهة فوراً عند التغيير.
- **`ViewModels/ShiftsViewModel.vb`**:
  - ربط صلاحيات شاشة الورديات عبر `LoadPermissions("Shifts")` بنفس الطريقة المتبعة في النظام (`CanEditShiftStatus` يعتمد على `CurrentPermissions.CanEdit`).
  - إضافة أمر `ToggleShiftStatusCommand` لتبديل حالة الوردية بين `Open` و `Closed` بعد التأكيد.
- **`Views/ShiftsPage.xaml`**: تحويل شارة حالة الوردية (`Status`) إلى زر تفاعلي قابل للضغط يغير الحالة بين `Open` و `Closed` مع احترام صلاحية التعديل.


---

## 87. تقرير فواتير المشتريات في شاشة التقارير الشاملة (WPF Purchase Invoices Report)

### أ. قاعدة البيانات (`Vegtablity\SQL\SQLVegtablity.sql`)
- **`[Reports].[sp_Report_PurchaseInvoices]`**: إجراء مخزن لجلب فواتير المشتريات (`InvType = 'Purchase'`) خلال فترة زمنية محددة (`@StartDate` إلى `@EndDate`) مع دعم الفلترة بمورد معين (`@PartnerID`) وفرع/مخزن معين (`@WarehouseID`)، شاملاً بيانات الفاتورة، اسم المورد، الهاتف، المخزن، عدد الأصناف (`ItemsCount`)، الإجمالي، الخصم، الصافي، المدفوع، المتبقي، وحالة الترحيل.

### ب. تطبيق سطح المكتب WPF (`Vegtablity`)
- **`Helpers/StoredProcedures.vb`**: إضافة الثابت `SP_REPORT_PURCHASEINVOICES = "[Reports].[sp_Report_PurchaseInvoices]"`.
- **`Models/ReportModels.vb`**: إضافة الكلاس `ReportPurchaseInvoice`.
- **`Services/ReportService.vb`**: إضافة دالة `GetPurchaseInvoicesReport(startDate, endDate, partnerID, warehouseID)` مع استعلام SQL احتياطي مباشر (Fallback) يعمل تلقائياً في حال عدم تنفيذ ملف الـ SQL بعد.
- **`ViewModels/ReportsViewModel.vb` & `Views/ReportsPage.xaml`**:
  - إضافة التبويب رقم 15 (**`📥 تقرير فواتير المشتريات`**) في القائمة الجانبية للتقارير.
  - تفعيل فلتر الموردين (`ShowPartnerFilter`) مع تخصيص عنوانه تلقائياً ليصبح **`المورد:`** وتخصيص قائمة البحث لتعرض الموردين، بجانب فلتر الفرع/المخزن وفلاتر الفترة الزمنية والبحث الفوري وتصدير PDF / Excel.
  - إضافة شريط الإجماليات العلوي (عدد فواتير المشتريات وعدد الموردين، صافي قيمة المشتريات والخصومات المكتسبة، إجمالي المدفوع للموردين، وإجمالي المتبقي للموردين).


---

## 88. منع تعارض رقم الفاتورة (InvID) بين الأجهزة المفتوحة على نفس الوردية أثناء الحفظ والطباعة المباشرة

### أ. قاعدة البيانات (`Vegtablity\SQL\SQLVegtablity.sql`)
- **`[Sales].[sp_Invoice_Save_XML]`**:
  - تحديث آلية إدراج رأس الفاتورة الجديد (`@InvID IS NULL OR @InvID = 0`) لاستخدام `OUTPUT INSERTED.InvID INTO @InsertedHeader(InvID)` المرتبط ذرياً بعملية الإدراج الفعلية لتلك الجلسة مع الاحتفاظ بـ `SCOPE_IDENTITY()` كاحتياطي، لضمان عزل كامل 100% لرقم الفاتورة المولد لكل جهاز حتى عند الحفظ المتزامن في نفس اللحظة على نفس الوردية (`ShiftID`).
  - إرجاع رقم الفاتورة الفعلي المحفوظ عبر `@InvID OUTPUT` و `SELECT CAST(@InvID AS INT) AS InvID;` بعد إتمام `COMMIT TRANSACTION`.

### ب. الواجهة البرمجية الخلفية (`VegtablityApi`)
- **`app/core/db_procedures.py`**: إضافة `SET NOCOUNT ON;` في بداية دفعة `INVOICE_SAVE_XML` وإرجاع `SELECT CAST(@InvID AS INT) AS InvID;`.
- **`app/services/invoice_service.py`**: تحديث `save_invoice` لقراءة وتفريغ جميع مجموعات النتائج (`cursor.nextset()`) واستخلاص رقم الفاتورة الفعلي (`inv_id`) المحفوظ في قاعدة البيانات قبل حفظ `PaymentSplits` وإتمام `conn.commit()`.
- **`app/schemas/invoices.py` & `app/routes/invoices.py`**: إرجاع رقم الفاتورة الفعلي المعتمد في جميع مفاتيح الاستجابة (`InvID`, `id`, `InvoiceID`) بعد نجاح الحفظ.

### ج. تطبيق نقاط البيع (`Vegtablity_App`)
- **`lib/providers/pos_provider.dart`**: تحديث `saveInvoice` لقراءة وتحويل رقم الفاتورة الفعلي الراجع من الـ API (`InvID` / `id` / `InvoiceID`) بدقة وإرجاعه لدالة الطباعة.
- **`lib/screens/pos_screen.dart` & `lib/screens/partner_billing_screen.dart`**: انتظار انتهاء حفظ الفاتورة واستلام `newInvId` الفعلي من الخادم ثم تمريره في كافة مفاتيح الفاتورة المرسلة للطباعة (`InvID`, `id`, `InvoiceID`, `invoice_id`) قبل استدعاء `printerService.printReceipt(...)`.
- **`lib/services/printing/invoice_print_designer.dart`**: إعطاء الأولوية القصوى لحقل `invoice['InvID']` عند قراءة رقم الفاتورة المطبوع على الإيصال.


---

## 89. خطة الربط الموحدة مع المحافظ الإلكترونية ومنصات التوصيل في دولة الكويت (Integrations Master Plan)

### 📁 ملفات الخطة المعتمدة
- **[integration.html](file:///d:/VB.NET/backup/Vegtablity/Plans/integration.html)** و **[integration/integration_plan.html](file:///d:/VB.NET/backup/Vegtablity/Plans/integration/integration_plan.html)**: وثيقة الخطة التفاعلية بصيغة HTML المقسمة إلى 12 قسماً مرقماً لسهولة المراجعة والمناقشة، ومجلد `Plans/integration/` المخصص لحفظ جميع خطط وكتيبات الربط.
- **[tap_payments_manual.html](file:///d:/VB.NET/backup/Vegtablity/Plans/integration/tap_payments_manual.html)**: الكتيب الفني المفصل لربط بوابة **Tap Payments (API v2 — الكويت KWD)** المستخرج من المرجع الرسمي `developers.tap.company/reference/api-endpoint`.
- **[myfatoorah_manual.html](file:///d:/VB.NET/backup/Vegtablity/Plans/integration/myfatoorah_manual.html)**: الكتيب الفني المفصل لربط بوابة **MyFatoorah (API v2 — الكويت KWD)** المستخرج من المرجع الرسمي `docs.myfatoorah.com/docs/choose-your-payment-integration`.
- **[upayments_manual.html](file:///d:/VB.NET/backup/Vegtablity/Plans/integration/upayments_manual.html)**: الكتيب الفني المفصل لربط بوابة **UPayments (API v1 — الكويت KWD)** المستخرج من المرجع الرسمي `developers.upayments.com/reference/overview`.
- **[talabat_manual.html](file:///d:/VB.NET/backup/Vegtablity/Plans/integration/talabat_manual.html)**: الكتيب الفني المفصل لربط بوابة البيع **Talabat كعميل مبيعات (POS Plugin & Middleware API v2)** المستخرج من المرجع الرسمي `integration-middleware.stg.restaurant-partners.com/apidocs/pos-plugin-api`.

### 📑 فهرس أقسام الخطة المعمارية (MVVM + Strategy Pattern — تنفيذ بوابةً ببوابة)
1. **القسم 1 — فلسفة التصميم والتنفيذ المرحلي بوابةً ببوابة (Gateway by Gateway)**:
   - يتم الإنشاء بوابةً ببوابة بناءً على التعليمات والكتيبات المرسلة والخبرة الفنية لكل بوابة، دون أي تأثير يعطل أو يلغي أياً من العمليات الحالية.
2. **القسم 2 — المحافظ وبوابات البيع المقترحة في دولة الكويت**:
   - **بوابات الدفع والمحافظ (`PAYMENT_GATEWAY`)**: `Tap Payments`، `MyFatoorah`، `UPayments Kuwait`، `Hesabe`، `Bookeey`، `Wamd (ومض KNET)`.
   - **بوابات البيع ومنصات التوصيل (`DELIVERY_PLATFORM` — تعامل معاملة العملاء)**: `Talabat`، `Jahez`، `Deliveroo`، `Cari`.
3. **القسم 3 — هيكلة قاعدة البيانات وفصل الجداول (`CompanySettings` & `IntegrationProviders` & `InvoicePaymentLinkAllocations`)**:
   - الإبقاء **فقط** على أعمدة التفعيل وإيقاف التفعيل (`BIT`) في `[Settings].[CompanySettings]` (`EnableTapIntegration`, `EnableMyFatoorahIntegration`, `EnableUPaymentsIntegration`, `EnableTalabatIntegration`, `EnableJahezIntegration`, `PromptSendPaymentLinkOnSave`).
   - جدول مستقل بنظام الصفوف `[Settings].[IntegrationProviders]` يضم لكل بوابة (`IsEnabled`, `IsConfigured`, `AccountID`, `PartnerID`, مفاتيح الربط، وأعمدة الإضافات الـ 6 بما فيها طباعة الباركود على `58mm` و `80mm` و `WPF`).
   - جدول `[Sales].[InvoicePaymentLinks]` وجدول `[Sales].[InvoicePaymentLinkAllocations]` لدعم روابط الفواتير المنفردة والروابط المجمعة لعدة فواتير غير محصلة.
4. **القسم 4 — القاعدة الحاكمة للإنشاء المشروط للحسابات والعملاء وإظهار الشاشات (لا يتم الحفظ إلا بعد نجاح اختبار الاتصال في WPF لكل بوابة على حدة)**:
   - عند تفعيل أي بوابة من `CompanySettings`: **لا يتم إضافة أي حساب في شجرة الحسابات ولا يضاف أي عميل في صفحة العملاء ولا تظهر شاشات التشغيل**، بل تظهر فقط الصلاحية في `UserPermissions` وبطاقة البوابة في إعدادات WPF.
   - **قاعدة عامة ملزمة لكل بوابة على حدة:** **لا يتم حفظ البيانات ولا تنفيذ أمر الحفظ وما يترتب عليه إلا إذا نجح اختبار الاتصال بالبوابة (`ConnectionStatus IN ('SandboxVerified', 'LiveVerified')`)**.
   - **فقط بعد نجاح اختبار الاتصال وحفظ إعدادات البوابة في صفحة إعدادات WPF (`IsConfigured = 1`)**:
     - لبوابات الدفع (`Tap Payments`, `MyFatoorah`, `UPayments`): يُنشأ حساب حركي بالاسم الإنجليزي تحت الحساب الأب **`[AccountID] = 10`** (الكود `11`).
     - لبوابات البيع (`Talabat`, `Jahez`): تُضاف البوابة كعميل (`PartnerType = 'Customer'`) في جدول العملاء `[Sales].[Partners]`، ويتولى الـ Trigger الموجود حالياً في قاعدة البيانات **`[Sales].[trg_Partner_AfterInsert]`** إضافتها تلقائياً إلى شجرة الحسابات `[Accounting].[ChartOfAccounts]` تحت حساب العملاء (الكود `12`) وربط `AccountID` و `PartnerID`.
     - **صفحات تشغيل `Talabat` بعد نجاح الاتصال والحفظ:**
       - في **WPF**: تظهر صفحة **"🛵 طلبات Talabat" (`TalabatOrdersPage.xaml`) أسفل قسم المبيعات** وتعمل بما يتناسب مع APIs الخاصة بـ Talabat.
       - في **Flutter App**: يظهر في شاشة إعدادات التطبيق (`settings_screen.dart`) خيار خاص بطلبات Talabat (`show_talabat_orders`) ليتم إضافة صفحة طلبات Talabat (`talabat_orders_screen.dart` — استقبال الطلب وتنفيذه وطباعته وكل ما يخص Talabat) إلى الجهاز أو لا.
5. **القسم 5 — شاشة إعدادات الربط في WPF وارتباطها الديناميكي بـ `UserPermissions`**:
   - صلاحية `IntegrationSettings` تظهر ديناميكياً في `UserPermissions` عند تفعيل أي بوابة في `CompanySettings`، وتعرض شاشة الإعدادات في WPF فقط البوابات المفعلة مع زر **اختبار عملية الربط (`Test Connection`)** وإرشادات ديناميكية حسب حالة الربط.
6. **القسم 6 — الربط مع الفواتير وشاشات متابعة طلبات وفواتير بوابات الدفع في `WPF` و `Flutter`**:
   - إضافة شاشة مخصصة لمتابعة طلبات وفواتير بوابات الدفع في كل من **WPF (`PaymentGatewayInvoicesPage.xaml`)** و **Flutter (`payment_gateway_invoices_screen.dart`)**.
   - تدعم الشاشة الفلترة والبحث في الفواتير المحصلة وغير المحصلة، وإعادة إرسال اللينك للفواتير غير المحصلة **لكل فاتورة على حدة أو بشكل مجمع**.
   - إضافة خيار `show_payment_gateway_invoices` في شاشة الإعدادات العامة لتطبيق Flutter (`settings_screen.dart`) لإظهار أو إخفاء الشاشة على كل جهاز بنفس الطريقة المتبعة حالياً.
7. **القسم 7 — معمارية MVVM والكلاسات المنفصلة لكل موقع** (`TapPaymentProvider`, `MyFatoorahProvider`, `UPaymentsProvider`, `TalabatPlatformProvider`, `JahezPlatformProvider`, `PaymentQrGeneratorService`).
8. **القسم 8 — خطة الربط التفصيلية لكل محفظة وبوابة بيع** (تُنفذ بوابةً ببوابة).
9. **القسم 9 — سيناريو حفظ الفاتورة، طباعة الباركود، ومتابعة تحصيل اللينك (منفرد ومجمع)**.
10. **القسم 10 — الإضافات الـ 7 القابلة للتخصيص لكل بوابة على حدة**:
    - **الإضافة 1 (`طباعة الباركود / QR للدفع على الفواتير`)**: تفعيل رئيسي (`EnablePrintQrOnInvoice`) + **خيارات تحديد الطباعة كـ CheckBoxes مستقلة (يمكن اختيار أي خيار منها منفرداً أو أي خيارين أو اختيارها كلها معاً)**: إيصال POS مقاس `80mm` (`PrintQrOnPos80mm`)، وإيصال POS مقاس `58mm` (`PrintQrOnPos58mm`)، وفواتير المبيعات في `WPF` (`PrintQrOnWpfInvoice`).
    - **الإضافات 2 إلى 6**: الإرسال عبر WhatsApp + إشعار SMS البوابة المجاني (`EnableGatewaySmsReceipt`)، المعالجة المحاسبية الآلية لعمولة البوابة، متابعة تحصيل الرابط، دعم الدفع المقسم والروابط المجمعة، والتنبيهات الفورية للكاشير.
    - **الإضافة 7 (`صلاحية إرجاع المبالغ الإلكترونية للعميل — Refunds API وزر إرجاع المبلغ الديناميكي ↩️`)**: مفتاح صلاحية (`EnableGatewayRefunds`) مع دعم الاسترجاع الجزئي (`AllowPartialRefunds`) والقيد العكسي الآلي (`AutoPostRefundJournalEntry`)؛ بحيث **يظهر زر "↩️ إرجاع المبلغ"** في صفحة متابعة الروابط (في كل من WPF و Flutter) عند تفعيل الصلاحية، **ويختفي تماماً** عند تعطيلها.
11. **القسم 11 — هندسة الـ Triggers لتخفيف الضغط والتكامل مع `[Sales].[trg_Partner_AfterInsert]`**:
    - `[Sales].[trg_Partner_AfterInsert]` (الـ Trigger الحالي لإضافة العملاء تلقائياً لشجرة الحسابات).
    - `[Settings].[trg_CompanySettings_SyncIntegrations]` (مزامنة التفعيل وإظهار الصلاحية فقط).
    - `[Settings].[trg_IntegrationProviders_OnConfigSaved]` (إنشاء حساب بوابة الدفع تحت الأب `10` أو إدراج بوابة البيع كعميل في `Partners` فقط بعد حفظ إعداداتها في WPF).
    - `[Sales].[trg_InvoicePaymentLinks_OnInsert_Init]`
    - `[Sales].[trg_InvoicePaymentLinks_OnStatusPaid]`
    - `[Sales].[trg_InvoicePaymentLinks_OnStatusRefunded]` (توليد القيد المحاسبي العكسي تلقائياً عند إرجاع المبلغ كلياً أو جزئياً).
    - `[Sales].[trg_Shifts_OnClose_GatewayCommissions]`
12. **القسم 12 — الفهرس المرجعي الشامل للـ Triggers والإجراءات المخزنة (SPs) والكلاسات والشاشات**.


---

## 90. إصلاح مقارنة الأصناف عند استيراد ملف Excel في فواتير المبيعات والمشتريات وعروض الأسعار (WPF Excel Import Product Matching Fix)

### 🔍 تشخيص سبب ظهور أصناف موجودة فعلياً في قاعدة البيانات كأصناف غير معروفة عند استيراد Excel
1. **في فاتورة المبيعات (`SalesInvoiceViewModel.ExecuteImportExcel`)**:
   - كان الكود يعتمد حصرياً على استدعاء `_productService.GetProductPricingForInvoice(row.Barcode, partnerID)` الذي يستدعي الإجراء `[Sales].[sp_GetProductPricingForInvoice]` (وهو إجراء غير موجود في الملف الرئيسي `SQLVegtablity.sql`، وبسبب `Try...Catch Return Nothing` كان يرجع `Nothing` بصمت ويصنف الأصناف الموجودة على أنها غير معروفة `IsUnknown = True`)، كما كان يتجاهل البحث باسم الصنف أو استخدام الإجراءات المعتمدة في الإدخال اليدوي (`[Inventory].[sp_Product_GetForSales]` و `[Inventory].[sp_Product_GetByBarcode]` و `[Inventory].[sp_Product_GetAll]`).
2. **في قارئ ملفات Excel (`ExcelImporter.vb`)**:
   - دالة `GetCellValue` كانت تتحقق من `cell.CellValue Is Nothing` فقط وترجع نصاً فارغاً للخلايا المخزنة بصيغة `InlineString`، كما لم تكن تعالج تحويلات Excel الرقمية للباركود (مثل انتهاء الباركود بـ `.0` أو الصيغة العلمية).
3. **في فاتورة المشتريات (`PurchaseInvoiceViewModel.ExecuteImportExcel`) وعروض المبيعات (`QuoteViewModel.ExecuteImportFromExcel`)**:
   - في فواتير المشتريات: إذا كان `ProductionMode = 1`، فإن `sp_Product_GetForPurchase` يفلتر حسب نوع الصنف فقط دون الرجوع الاحتياطي إلى `sp_Product_GetByBarcode` و `sp_Product_GetAll`، مما قد يظهر صنفاً موجوداً في قاعدة البيانات كغير معروف.
   - في عروض أسعار المبيعات (`QuoteViewModel.vb`): كانت دالة `ExecuteImportFromExcel` تمرر القائمة المقسمة لصفحات `Products` (التي تحتوي فقط على أصناف الصفحة الأولى المعروضة بسبب `UpdateProductPagination`) بدلاً من تمرير القائمة الكاملة من `_productService.GetProductsForSales()`.

### ✅ الإصلاح المنفذ (دون أي تعديل على الإجراءات المخزنة في قاعدة البيانات)
- **[SalesInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SalesInvoiceViewModel.vb#L575-L685)**:
  - اعتماد نفس الإجراءات المخزنة المستخدمة في الإدخال اليدوي للباركود بالترتيب: البحث في `_productService.GetProductsForSales()` (`[Inventory].[sp_Product_GetForSales]`)، ثم `_productService.GetProductByBarcode` (`[Inventory].[sp_Product_GetByBarcode]`)، ثم البحث بالاسم، ثم الفحص الشامل في `_productService.GetAllProducts()` (`[Inventory].[sp_Product_GetAll]`)، مع جلب سعر العرض الخاص للعميل عبر `_quoteService.GetActiveQuotePrice` والتكلفة المرجحة عبر `_inventoryService.GetAvgCostByProduct`.
- **[PurchaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseInvoiceViewModel.vb#L612-L703)**:
  - تعزيز البحث في `ExecuteImportExcel` ليشمل `GetProductsForPurchase()` ثم `GetProductByBarcode()` ثم `GetAllProducts()` بالباركود والاسم (العربي والإنجليزي)، مع جلب سعر عرض المورد الفعال عبر `_purchaseQuoteService.GetProductPriceForPartner`.
- **[QuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/QuoteViewModel.vb#L679-L683)**:
  - تمرير القائمة الكاملة `_productService.GetProductsForSales()` إلى `ImportQuoteFromExcel` بدلاً من القائمة المقسمة بصفحات `Products`.
- **[ExcelImporter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/ExcelImporter.vb#L134-L169)**:
  - دعم قراءة خلايا `InlineString` وتنقية الباركود عبر `NormalizeBarcode` من أي كسور صفرية (`.0`) أو مسافات.


---

## 91. تقرير أعمار الديون للعملاء من واقع جدول القيود المحاسبية (`[Accounting].[JournalEntries]`) مع `UserControl` مخصص وفصل MVVM

### أ. قاعدة البيانات ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql))
- **`[Reports].[sp_Report_CustomerDebtAging_Journal]`**:
  - إجراء مخزن جديد يعمل مباشرة على جدول القيود المحاسبية `[Accounting].[JournalEntries]` المربوط بحسابات العملاء في `[Sales].[Partners]` و `[Accounting].[ChartOfAccounts]`.
  - يقبل معاملات الفلترة `@StartDate DATE` و `@EndDate DATE` و `@PartnerID INT = 0` (`0` لجميع العملاء أو `> 0` لعميل محدد).
  - يقسم حركات كل عميل حسب المدة العمرية (نسبةً إلى `@EndDate`) إلى 4 فترات عمرية، مع حساب **الفواتير (الحركات المدينة `DebitAmount`)** و **السداد في نفس الفترة (الحركات الدائنة `CreditAmount`)** وعدد القيود لكل فترة:
    1. **الفترة 1 (0 - 30 يوم):** `Debit_0_30`, `Paid_0_30`, `Count_0_30`, `PayCount_0_30`
    2. **الفترة 2 (31 - 60 يوم):** `Debit_31_60`, `Paid_31_60`, `Count_31_60`, `PayCount_31_60`
    3. **الفترة 3 (61 - 90 يوم):** `Debit_61_90`, `Paid_61_90`, `Count_61_90`, `PayCount_61_90`
    4. **الفترة 4 (+90 يوم):** `Debit_Over_90`, `Paid_Over_90`, `Count_Over_90`, `PayCount_Over_90`
  - يحسب كذلك الرصيد الافتتاحي ما قبل الفترة (`OpeningBalance`)، إجمالي فواتير الفترة (`TotalPeriodDebit`)، إجمالي السداد خلال الفترة (`TotalPeriodCredit`)، صافي حركة الفترة (`NetPeriodBalance`)، وصافي المديونية الختامية (`ClosingBalance`)، وتاريخ آخر فاتورة وآخر سداد.

### ب. فصل كود التقرير في كلاس مستقل وفق مبدأ MVVM ([CustomerJournalDebtAgingViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/CustomerJournalDebtAgingViewModel.vb))
- **`Models.ReportCustomerJournalDebtAging`**: نموذج بيانات متكامل يحوي جميع حقول الفترات العمرية للفواتير والسداد، والخصائص المحسوبة لصافي كل فترة (`Net_0_30`, `Net_31_60`, `Net_61_90`, `Net_Over_90`)، ونسبة التحصيل (`CollectionRatePercent`)، وشارات الحالة العمرية الدلالية.
- **`Services.CustomerJournalDebtAgingService`**: خدمة جلب البيانات باستدعاء `[Reports].[sp_Report_CustomerDebtAging_Journal]` مع استعلام SQL احتياطي مباشر (Fallback) يعمل فوراً حتى قبل تحديث السكربت على السيرفر.
- **`ViewModels.CustomerJournalDebtAgingViewModel`**: كلاس ViewModel مستقل يدير:
  - تحميل البيانات وفلترتها حسب العميل (`PartnerID`) والفترة الزمنية (`StartDate` / `EndDate`) وفلتر المدة العمرية (`SelectedBucketFilter`: الكل، `0-30 يوم`، `31-60 يوم`، `61-90 يوم`، `+90 يوم`، `مديونية قائمة فقط`) والبحث الفوري (`ApplyQuickSearch`).
  - التصفح بالصفحات (`Pagination`) وحساب شريط الإجماليات العلوي (`BuildSummaryMetrics`).
  - التصدير إلى **PDF** و **CSV (`ReportExporter.ExportReportRowsToCsv`)** سواء لجميع العملاء المعروضين أو لعميل واحد محدد (`ExportToPdf`, `ExportToExcel`, `ExportSingleCustomerToPdf`, `ExportSingleCustomerToExcel`).

### ج. إنشاء `UserControl` جديد لعرض البيانات بدلاً من `DataGrid` ([JournalDebtAgingControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/JournalDebtAgingControl.xaml) & [JournalDebtAgingControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/JournalDebtAgingControl.xaml.vb))
- تصميم `UserControl` مخصص يعرض:
  1. شريط فلاتر المدد العمرية (`الكل`، `0-30 يوم`، `31-60 يوم`، `61-90 يوم`، `+90 يوم`، `مديونية قائمة فقط`) مع شريط إجماليات الفترات الأربع (إجمالي الفواتير وإجمالي السداد لكل مدة).
  2. قائمة بطاقات العملاء (`VirtualizingStackPanel` داخل `ItemsControl` بدون `DataGrid`) حيث تعرض كل بطاقة عميل:
     - ترويسة العميل (الرقم التسلسلي، الاسم، الهاتف، كود الحساب، آخر فاتورة، آخر سداد، نسبة التحصيل %، شارة حالة المديونية، وأزرار تصدير سريع `📄 PDF` و `📊 Excel` للعميل).
     - شبكة من 4 أعمدة للفترات العمرية (`0-30 يوم`، `31-60 يوم`، `61-90 يوم`، `+90 يوم`) توضح في كل فترة: **الفواتير (مدين)**، **السداد بنفس الفترة (دائن)**، و **صافي الفترة**.
     - شريط سفلي لإجماليات العميل (رصيد سابق قبل الفترة، إجمالي فواتير الفترة، إجمالي السداد بالفترة، وصافي المديونية المتبقية).

### د. الربط مع شاشة التقارير الشاملة ([ReportsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ReportsViewModel.vb) & [ReportsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ReportsPage.xaml))
- إضافة التبويب رقم 16 (**`⏳ أعمار ديون العملاء (القيود)`**) في القائمة الجانبية دون المساس بالتقرير القديم الخاص بالفواتير (التبويب رقم 4).
- تفعيل فلتر العملاء (`ShowPartnerFilter`) وفلاتر الفترة الزمنية والبحث الفوري وأزرار التصدير العلوية (`تصدير PDF` و `تصدير Excel`) للتكامل الكامل مع `JournalDebtAgingVM`.


---

## 92. العزل المعماري لبوابة MyFatoorah (API v2)، شجرة حسابات البوابات (`11`/`65`)، وإصدار الروابط المجمعة من سند القبض

### أ. قاعدة البيانات ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql))
- **`[Accounting].[sp_GetPaymentAccounts]`**:
  - إجراء مخزن جديد يجلب حسابات الصندوق والبنوك (`AccountCode LIKE '11%' AND IsTransactional = 1`) مع معامل `@IncludePaymentGateways BIT = 0`:
    - عند `@IncludePaymentGateways = 0` (الافتراضي للسندات والمشتريات): يستبعد حسابات بوابات الدفع المرتبطة في `[Settings].[IntegrationProviders]` (`ProviderCategory = 'PAYMENT_GATEWAY'`) لمنع اختيارها في سندات الصرف أو المشتريات.
    - عند `@IncludePaymentGateways = 1` (فواتير المبيعات): يُدرج حسابات البوابات لإصدار روابط التحصيل.
- **`[Accounting].[sp_Integration_EnsureProviderEntityAndAccount]`**:
  - تحديث آلية إنشاء الحسابات تلقائياً للبوابات المفعلة والمتحققة (`ConnectionStatus IN ('SandboxVerified', 'LiveVerified')`):
    1. **حساب البوابة الفرعي (`LinkedAccountID`)**: يُنشأ تحت الحساب الرئيسي `'11'` بالرقم التسلسلي التالي وباسم البوابة.
    2. **حساب مصروف العمولات (`CommissionAccountID`)**: ينشئ الحساب الرئيسي التجميعي `'65'` (`مصروف عمولات بوابات الدفع الإلكتروني`، `IsTransactional = 0`) إن لم يوجد، ثم ينشئ تحته حساباً فرعياً خاصاً بكل بوابة باسم `مصروف عمولات - <اسم البوابة>` بالرقم التسلسلي التالي.
  - تطبيق ترقية تلقائية (`Migration Cursor`) على البوابات المعتمدة مسبقاً وتأكيد اسم `بوابة الدفع MyFatoorah` وعملتها الافتراضية `KWD`.
- **`[Sales].[sp_Shift_Close]`**:
  - إزالة إنشاء قيد تسوية فرق الكاش المكرر من داخل الإجراء المخزن، والاكتفاء بتحديث `Status = 'Closed'` ليقوم التريجر `[Sales].[trg_Shifts_StatusChange]` بإنشاء قيد عجز/زيادة الكاش **مرة واحدة فقط** وترحيل فواتير وسندات الوردية، مع إرجاع ملخص الإغلاق للعرض فقط.

### ب. العزل التام لبوابة MyFatoorah (API v2) في الطبقات الثلاث
1. **الخادم الخلفي (`VegtablityApi`)**:
   - إنشاء الكلاس المعزول **[myfatoorah_gateway.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/integrations/myfatoorah_gateway.py)** (`MyFatoorahGateway`) بالتطابق المعماري مع Tap Payments ليدعم:
     - `initiate_payment` (`POST /v2/InitiatePayment`), `create_payment_link` (`POST /v2/SendPayment` و `POST /v2/ExecutePayment` عند تمرير `PaymentMethodId`), `get_payment_status` (`POST /v2/GetPaymentStatus` مع فحص `InvoiceStatus` ومصفوفة `InvoiceTransactions`), `make_refund` (`POST /v2/MakeRefund`), و `get_refund_status` (`POST /v2/GetRefundStatus`).
     - استخلاص رسائل أخطاء MyFatoorah المنظمة (`ValidationErrors` و `FieldsErrors`) عبر `extract_error_details`.
     - التحقق من توقيع Webhook V2 (`MyFatoorah-Signature` via `HMAC-SHA256 Base64`) وتحليل أحداث `PAYMENT_STATUS_CHANGED` و `REFUND_STATUS_CHANGED` داخل **[integrations.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/integrations.py)** و **[integration_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/integrations/integration_service.py)**.
2. **تطبيق سطح المكتب WPF (`Vegtablity`)**:
   - تحديث **[MyFatoorahProvider.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/Integrations/MyFatoorahProvider.vb)** لدعم `SendOrExecutePaymentAsync` و `GetPaymentStatus` و `MakeRefund` و `GetRefundStatus` وتحليل `ValidationErrors` / `FieldsErrors` عبر `JavaScriptSerializer`.
   - إضافة الثابت `SP_GET_PAYMENT_ACCOUNTS` في **[StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb)** وتحديث **[AccountingService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/AccountingService.vb)** (`GetCashAccounts(Optional includePaymentGateways As Boolean = False)`) لاستدعائه دون أي Inline SQL.
   - تمرير `includePaymentGateways:=False` في **[InvoiceDashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/InvoiceDashboardViewModel.vb)** و **[PurchaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseInvoiceViewModel.vb)** و **[VouchersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/VouchersViewModel.vb)**، وتمرير `includePaymentGateways:=True` في **[SalesInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SalesInvoiceViewModel.vb)**.
   - فصل قوائم الحسابات المتاحة لكل قائمة منسدلة في **[IntegrationSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/Integrations/IntegrationSettingsViewModel.vb)** و **[IntegrationSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/Integrations/IntegrationSettingsPage.xaml)** و **[IntegrationSettingsPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/Integrations/IntegrationSettingsPage.xaml.vb)** (`AvailableDebitAccounts`, `AvailableCreditAccounts`, `AvailableCommissionAccounts`, `AvailableRefundDebitAccounts`, `AvailableRefundCreditAccounts`).
   - تحديث الكتيب المرجعي **[myfatoorah_manual.html](file:///d:/VB.NET/backup/Vegtablity/Plans/integration/myfatoorah_manual.html)** ليعكس كافة العقود ونقاط النهاية والكلاسات المعزولة.
3. **تطبيق نقاط البيع والموبايل (`Vegtablity_App`)**:
   - إنشاء الخدمة المعزولة **[myfatoorah_gateway_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/integrations/myfatoorah_gateway_service.dart)** (`MyFatoorahGatewayService`) وربطها في **[integration_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/integrations/integration_service.dart)**.
   - إضافة دوال التخزين والتصفية `cacheGatewayAccountIds` و `filterOutGatewayAccounts` في `IntegrationPosService` لتطبيق استبعاد حسابات بوابات الدفع في **[voucher_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/voucher_provider.dart)** و **[payment_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/payment_voucher_screen.dart)** و **[general_payment_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_payment_voucher_screen.dart)** و **[general_receipt_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/general_receipt_voucher_screen.dart)** و **[pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart)** (عند `widget.type != 'Sales'`).

### ج. نافذة إصدار روابط الدفع المجمعة والمنفردة والتكامل مع سند القبض
- إنشاء أداة الحوار المشتركة **[payment_link_issue_dialog.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/payment_link_issue_dialog.dart)** (`showConsolidatedPaymentLinkDialog`) لعرض الفواتير المحددة وإجماليها، اختيار بوابة الدفع المفعلة، تعديل اسم العميل وهاتفه والملاحظات، إصدار الرابط المجمع/المنفرد، مشاركته عبر WhatsApp، وعرض وطباعة رمز QR.
- تحديث **[receipt_voucher_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/receipt_voucher_screen.dart)**:
  - دمج حسابات بوابات الدفع المهيأة داخل قائمة حسابات التحصيل في شاشة سندات قبض العملاء (بشارة `(بوابة دفع)`).
  - عند اختيار بوابة دفع، يتحول زر التنفيذ إلى **«إصدار رابط دفع مجمع»** ويفتح `showConsolidatedPaymentLinkDialog` لإصدار وحفظ الرابط في شاشة روابط الدفع **دون إنشاء سند قبض** (منعاً لازدواجية القيد المحاسبي قبل التحصيل الفعلي).
  - إصلاح خطأ أقواس زائدة في بناء عناصر القائمة المنسدلة `DropdownMenuItem` داخل `_buildInvoiceList`.


---

## 93. توثيق القواعد الهندسية المعمارية (`Plans/rolles.md`) وترقية واجهات `Vegtablity_App` وطباعة السندات

- **توثيق القواعد الهندسية الإلزامية ([Plans/rolles.md](file:///d:/VB.NET/backup/Vegtablity/Plans/rolles.md))**:
  - إنشاء ملف القواعد الهندسية المرجعي الموثّق بالعربية بالتوازي مع `.agents/rules/architecture-principles.md`، شاملاً: معمارية MVVM عبر اللغات الأربع (`WPF`, `FastAPI`, `Flutter`, `T-SQL`)، اعتماد `SQLVegtablity.sql` كمصدر وحيد لقاعدة البيانات، تقسيم التريجرات إلى `Event SPs`، قوالب `Transaction / Savepoint` الإلزامية، النهج الهجين لـ `JSON` (`OPENJSON` / `FOR JSON PATH`)، وقائمة التحقق قبل التسليم.
- **الترقية البصرية لشاشات تطبيق Flutter (`Vegtablity_App`)**:
  - توحيد المظهر العصري الفاتح (Modern Light Theme `#F4F7FA`، ترويسات `AppBar` بتدرجات لونية `LinearGradient`، وبطاقات نظيفة بظلال ناعمة) عبر الشاشات: `home_screen.dart`, `pos_screen.dart`, `close_shift_screen.dart`, `payment_gateway_invoices_screen.dart`, `receipt_voucher_screen.dart`, `payment_voucher_screen.dart`, `general_receipt_voucher_screen.dart`, `general_payment_voucher_screen.dart`, `daily_orders_screen.dart`, `partner_billing_screen.dart`, `partner_offers_screen.dart`, `supplier_selection_screen.dart`, `stocktake_screen.dart`, `wastage_screen.dart` مع تحديثات `printer_base.dart` و `barcode_print_viewmodel.dart`.
- **تحسين طباعة السندات الحرارية ([voucher_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/voucher_print_designer.dart))**:
  - إضافة دالة `addTwoColumnRow` لعرض جدول الفواتير المسددة بالسند بشكل منسق في عمودين (`رقم الفاتورة` | `المبلغ المسدد`) مع توحيد استخلاص المبالغ والملاحظات والبيان.


---

## 94. الربط الذري لتوصيل الفواتير (`temp_order`) في WPF، تنظيف بيانات العميل بـ Flutter، إظهار الوردية واسم الجهاز، تأمين منع التكرار، وطباعة تقرير الطلبات اليومية

### أ. قاعدة البيانات ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql#L22465-L23029))
- **تحديث جدول الفواتير `[Sales].[InvoiceHeader]`**:
  - إضافة عمود `DeviceName NVARCHAR(120) NULL` لحفظ اسم الجهاز المنشئ للفاتورة من التطبيقين (`WPF` و `Flutter`).
  - إضافة عمود `ClientRequestId NVARCHAR(64) NULL` وإنشاء الفهرس الفريد المصفى `UX_InvoiceHeader_ClientRequestId` (`WHERE ClientRequestId IS NOT NULL`) لمنع حفظ نفس الفاتورة مرتين على مستوى قاعدة البيانات دون التأثير على الفواتير القديمة أو أداء الاستعلامات.
- **تحديث `[Sales].[sp_Invoice_Save_XML]` و `[Sales].[sp_Invoice_UpdateWithDelivery_XML]`**:
  - دعم المعاملات `@DeviceName` و `@ClientRequestId` و `@ClearDeliveryInfo BIT = 0`.
  - تطبيق فحص `Idempotency` في `[Sales].[sp_Invoice_Save_XML]`: عند قدوم نفس `@ClientRequestId` لمحالة إدراج جديدة، يُرجع الإجراء رقم الفاتورة المحفوظة مسبقاً دون تكرار القيد أو السطور.
  - تنفيذ حفظ/تحديث الفاتورة وبيانات التوصيل `[Sales].[TempOrderInfo]` ذرياً داخل معاملة واحدة (`Transaction`) مع دعم مسح بيانات التوصيل عند تفعيل `@ClearDeliveryInfo = 1`.
- **إنشاء الإجراء المخزن الموحد `[Sales].[sp_TempOrder_GetDailyDeliveriesReport]`**:
  - إجراء محسن للأداء يعيد في استدعاء واحد (Single Round-Trip) 3 مجموعات نتائج لطلبات تاريخ محدد:
    1. **ملخص الطلبات العام وملخص الأصناف المجمع:** عدد الطلبات، وأرقام الفواتير، والكمية الإجمالية وعدد الطلبات التي تحتوي كل صنف (`DISTINCT InvoiceID`).
    2. **رؤوس الطلبات وتفاصيل التوصيل:** رقم الفاتورة، نوع الفاتورة، العميل، الهاتف، العنوان، موعد ووقت التوصيل، ملاحظات التوصيل، الإجمالي، حالة الدفع، ورقم الوردية واسم الجهاز.
    3. **تفاصيل الأصناف داخل كل طلب** مربوطة برقم الفاتورة.

### ب. الخادم الخلفي (`VegtablityApi`)
- **[db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py)**: إضافة استدعاء `TEMPORDER_GETDAILYDELIVERIES_REPORT` وتحديث استدعاءات `INVOICE_SAVE_XML` و `INVOICE_UPDATE_WITH_DELIVERY_XML` لتمرير `@DeviceName` و `@ClientRequestId` و `@ClearDeliveryInfo`.
- **[schemas/invoices.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/invoices.py)**: إضافة الحقول الاختيارية `ClearDeliveryInfo`, `DeviceName`, `ClientRequestId` مع التوافق الرجعي الكامل للنسخ القديمة.
- **[services/invoice_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/invoice_service.py) & [routes/invoices.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/invoices.py)**:
  - تمرير `DeviceName` من جسم الطلب أو ترويسة `X-Device-Name` تلقائياً إلى الإجراءات المخزنة.
  - إضافة نقطة النهاية `GET /invoices/daily-orders/report` لخدمة تقرير الطلبات اليومية المجمع والتفصيلي.

### ج. نقاط البيع وبيانات التوصيل وتأمين الفواتير في `Vegtablity_App`
- **تنظيف بيانات توصيل العميل بعد الحفظ والطباعة ([pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart#L221-L234))**:
  - إضافة الدالة `_clearDeliveryInfo` لتصفير حقول التوصيل في الكارت المدمج (`DeliverySummaryCard`: اسم العميل المؤقت، الهاتف، العنوان، التاريخ، الوقت، والملاحظات) مباشرة بعد إتمام حفظ وطباعة فاتورة جديدة (بما فيها حالات الخروج المبكر للدفع الإلكتروني KNET) لمنع تسرب بيانات عميل سابق إلى الفاتورة التالية في وضع `temp_order`.
- **تعريف الجهاز ومنع تكرار الفواتير والأخطاء المالية**:
  - إضافة `"getDeviceName"` في [MainActivity.kt](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/android/app/src/main/kotlin/com/example/vegtablity_app/MainActivity.kt) على قناة `PERMISSION_CHANNEL` وإنشاء الكلاس المساعد [device_identity_helper.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/core/utils/device_identity_helper.dart) (`DeviceIdentityHelper.getDeviceName()` و `newRequestId()`).
  - تحديث [api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart) لإرسال ترويسة `X-Device-Name` ودعم `getDailyOrdersReport`.
  - تحديث [pos_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/pos_provider.dart) و [pos_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/pos_screen.dart) و [partner_billing_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/partner_billing_screen.dart) بقفل منع إعادة الإرسال (`_isSubmittingInvoice` / `_isLoading`)، وتوليد `_currentRequestId` وبصمة مسودة الفاتورة (`computeDraftFingerprint` / `isDuplicateRecentSubmission`) مع مسح السلة والطلب فقط بعد تأكيد الحفظ (`_finalizeCartAfterSave`).
- **عرض الوردية واسم الجهاز في تفاصيل الفاتورة ([invoice_lookup_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/invoice_lookup_screen.dart))**:
  - إظهار رقم الوردية (`ShiftID`) واسم الجهاز المنشئ (`DeviceName`) في ترويسة وتفاصيل الفاتورة عند توفرهما فقط، وإخفاء مؤشرهما عند عدم التوفر.

### د. طباعة تقرير الطلبات اليومية المجمع والتفصيلي في `Vegtablity_App` بنمط MVVM (80mm / 58mm)
- **فصل النماذج والمنطق وإمكانية إعادة الاستخدام في تقارير قادمة (`Summary of Delivery`)**:
  - إنشاء نموذج التقرير الموحد **[daily_orders_report_model.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/daily_orders_report_model.dart)** (`DailyOrdersReportModel`, `DailyOrderEntry`, `DailyOrderDetailEntry`, `DailyOrderProductSummary`).
  - إنشاء فئة التصميم الحراري المستقلة **[daily_orders_report_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/daily_orders_report_print_designer.dart)** (`DailyOrdersReportPrintDesigner`) لتدعم أوتوماتيكياً مقاسي الورق **`80mm`** و **`58mm`** وجميع أنماط الطابعات المحددة في إعدادات الطباعة (`Sunmi` و `Bluetooth ESC/POS` و `Network Direct` و `Network Canvas Raster`).
  - ربط التصميم في **[printer_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printer_service.dart)** عبر `printDailyOrdersReport`.
  - إنشاء **[daily_orders_viewmodel.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/daily_orders_viewmodel.dart)** وتسجيله في **[main.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/main.dart)**، وترقية **[daily_orders_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/daily_orders_screen.dart)** ليعمل بنمط MVVM مع بطاقة ملخص قابلة للطي وزر/قائمة لطباعة ملخص وتفاصيل طلبات اليوم.

### هـ. الربط الذري للتوصيل، إظهار الوردية واسم الجهاز، وتقرير الطلبات اليومية في WPF
- **كارت بيانات التوصيل والتعديل الذري في فواتير المبيعات**:
  - تحديث **[StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb)**، **[InvoiceHeader.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/InvoiceHeader.vb)** (`ShiftID`, `HasShiftID`, `DeviceName`, `HasDeviceName`, `ClientRequestId`, وحقول `TempCustomerName`..`ClearDeliveryInfo`)، و **[InvoiceService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/InvoiceService.vb)**.
  - تحديث **[BaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/BaseInvoiceViewModel.vb)** و **[SalesInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SalesInvoiceViewModel.vb)** و **[PurchaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseInvoiceViewModel.vb)** لدعم:
    - تفعيل أيقونة وكارت بيانات التوصيل عند تمكين ميزة `temp_order`، وعرض البيانات المدخلة مكان الأيقونة مع إتاحة إعادة تعديلها أو مسحها، والربط الذري مع تعديل الفواتير القديمة عبر `UpdateInvoiceWithDelivery`.
    - إظهار رقم الوردية (`HasShiftID`) واسم الجهاز (`HasDeviceName`) عند فتح فاتورة من لوحة الفواتير بشرط وجود القيمة وإخفاء الأيقونة إذا لم توجد.
    - تأمين إدخال الفواتير ضد التكرار (`_isSaving`, `ClientRequestId`, بصمة الحفظ، والتحقق المالي/الكمي قبل الإرسال) وتسجيل `Environment.MachineName` في `DeviceName`.
  - تحديث واجهات **[SalesInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml)** و **[SalesInvoicePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml.vb)** و **[PurchaseInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml)**.
- **طباعة تقرير الطلبات اليومية في WPF (A4)**:
  - إنشاء محرك الطباعة المنسق **[DailyOrdersReportPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/DailyOrdersReportPrinter.vb)** (ومسجل في **[Vegtablity.vbproj](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Vegtablity.vbproj)**) لطباعة جدول الأصناف المجمع (الصنف، إجمالي الكمية، عدد الطلبات) وجدول الطلبات والتوصيل وتفاصيل المنتجات وأرقام الفواتير.
  - تحديث **[DailyOrder.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/DailyOrder.vb)** و **[OrderService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/OrderService.vb)** و **[DailyOrdersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DailyOrdersViewModel.vb)** و **[DailyOrdersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/DailyOrdersPage.xaml)** لإضافة زر طباعة التقرير اليومي المجمع والمنسق.


---

## 95. إضافة مورد سريع (`+`) في Flutter، حل ثقل البحث في الفواتير وعروض الأسعار، تحويل المستلم بالسندات لـ `SearchableDropdown`، وتحديث `rolles.md` وخطة التحويلات المخزنية

### أ. إضافة مورد سريع (`+`) في فاتورة المشتريات بتطبيق `Vegtablity_App` و`VegtablityApi`
- **الخادم الخلفي (`VegtablityApi` — استخدام نفس SP الخاص بـ WPF)**:
  - إضافة الثوابت `PARTNER_SAVE` (`[Sales].[sp_Partner_Save]`) و`PARTNER_GET_BY_ID` (`[Sales].[sp_Partner_GetByID]`) في **[db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py#L105-L112)**.
  - إضافة نموذج `PartnerCreateRequest` في **[schemas/partners.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/partners.py#L15-L21)**، ودالة `create_partner` في **[partner_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/partner_service.py#L69-L135)** (تحفظ عبر `sp_Partner_Save` وتسترجع السجل الكامل بالـ `AccountID` و`AccountCode` المولّد من التريجر `[Sales].[trg_Partner_AfterInsert]`)، ومسار `POST /partners/` في **[routes/partners.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/partners.py#L20-L39)**.
- **تطبيق الموبايل (`Vegtablity_App`)**:
  - إضافة `createPartner` في **[api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart#L216-L231)** ومفاتيح التعريب في **[app_localizations.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/core/localization/app_localizations.dart)**.
  - إنشاء أداة الحوار المنبثقة المستقلة **[quick_add_partner_dialog.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/widgets/quick_add_partner_dialog.dart)** (`QuickAddPartnerDialog`).
  - تحديث **[supplier_selection_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/supplier_selection_screen.dart)** لإظهار زر `+` في وضع المشتريات (`!isSales`) بالشريط العلوي وبجانب البحث، وفتح النافذة المنبثقة، وعند نجاح الإضافة يتم إدراج المورد في القائمة وتحديده تلقائياً في فاتورة المشتريات.

### ب. حل مشكلة ثقل البحث في قائمة العملاء والموردين داخل WPF (In-Memory Partner Filtering)
- **التشخيص:** كانت دالة `ApplyPartnerFilter` في فواتير البيع والشراء وعروض الأسعار تفتح اتصالاً بـ `SettingsService.GetCompanyInfo()` واتصالاً ثانياً بـ `PartnerService.SearchAllPartners` / `SearchPartners` على قاعدة البيانات **مع كل حرف يتم إدخاله**.
- **الإصلاح المشترك بدون استعلامات متكررة:**
  - إضافة الدالة المشتركة **`PartnerService.FilterPartners`** في **[PartnerService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/PartnerService.vb#L70-L83)** وتحديث `SearchText` في **[Partner.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/Partner.vb#L74-L93)** لدعم تسميات الموظف والمندوب مع الحفاظ التام على `(ع)` و`(م)`.
  - تحويل `ApplyPartnerFilter` لاستخدام القائمة المحملة مسبقاً `AllPartners` في الذاكرة عبر `PartnerService.FilterPartners` داخل كل من: **[SalesInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SalesInvoiceViewModel.vb#L59-L68)**، **[PurchaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseInvoiceViewModel.vb#L57-L66)**، **[QuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/QuoteViewModel.vb#L95-L108)**، و**[PurchaseQuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseQuoteViewModel.vb#L280-L304)**.

### ج. تحويل حقل المستلم / المستلم منه في سندات القبض والصرف بـ WPF إلى `SearchableDropdown`
- تحديث **[VouchersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/VouchersViewModel.vb)** بإضافة `FilteredPartners`, `FilterPartners`, `ResolvePartnerDisplayText`, وأحداث مزامنة الاختيار `ReceiptPartnerLoaded` / `PaymentPartnerLoaded`.
- استبدال `ComboBox` الخاص بـ **المستلم منه / المستلم** بالأداة الذكية **[SearchableDropdown](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml.vb)** في الشاشات الثلاث: **[ReceiptVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ReceiptVoucherPage.xaml#L291-L302)** (و[code-behind](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ReceiptVoucherPage.xaml.vb))، **[PaymentVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PaymentVoucherPage.xaml#L291-L302)** (و[code-behind](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PaymentVoucherPage.xaml.vb))، و**[VouchersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/VouchersPage.xaml)** (و[code-behind](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/VouchersPage.xaml.vb)).

### د. ترقية القواعد الهندسية (`Plans/rolles.md`) وإعداد الخطة التفصيلية للتحويلات المخزنية
- تحديث **[rolles.md](file:///d:/VB.NET/backup/Vegtablity/Plans/rolles.md#L153-L194)** بإضافة البنود الإلزامية الثابتة: الالتزام بأدوات `Controls/` (`NumericMathBox` لجميع الحقول الرقمية، `SearchableDropdown` بالبحث المحلي، `DateBoxControl`، وأدوات السطور مثل `InvoiceItemRowControl`)، وتأمين عدم التكرار والتوافق الرجعي، والإلزام بتحديث **[Pos.md](file:///d:/VB.NET/backup/Vegtablity/Plans/Pos.md)** فور إتمام أي تعديل أو إضافة.
- إعداد الخطة المعمارية التفصيلية لنظام التحويلات المخزنية في ملف مستقل **[warehouse_transfers_plan.md](file:///d:/VB.NET/backup/Vegtablity/Plans/warehouse_transfers_plan.md)** شاملاً كامل المحادثة والقرارات المعتمدة: عمود `LastPurchasePrice` المحدّث عبر SP داخل التريجر للأصناف `0,1`، صفحة إعدادات تسعير وتكلفة المخزون مع مؤشر مراحل التحديث ومقارنة أسعار الوصفات (`قبل` مقابل `بعد`) عبر محرك التريجر الموحد دون ازدواجية، أولوية عرض السعر النشط للمورد في المشتريات، التريجر والقيود المحاسبية (`From AccountID -> To AccountID`)، بطاقة الصنف، وصلاحيات `WarehouseTransfers` في WPF وFlutter (`SettingsScreen` + `HomeScreen`).



---

## 96. التسعير المزدوج (`LastPurchasePrice` + `AvgCostPrice`)، حماية تريجر المشتريات المرتبطة بـ `@errors`، وصفحة إعدادات تكلفة المخزون ونظام الجاهزية

### أ. قاعدة البيانات ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql#L23030-L23700))
- **عمود `LastPurchasePrice` في `[Inventory].[ProductStock]`**: إضافة `LastPurchasePrice DECIMAL(18,3) NULL` وتعبئته تأسيسياً للأصناف العادية (`1`) والأولية (`0`) من أحدث فاتورة شراء مرحّلة بكل مستودع دون المساس بـ `AvgCostPrice`.
- **Event SP `[Inventory].[sp_ProductStock_UpdateLastPurchasePrice]`**:
  - يحدّث `LastPurchasePrice` عند ترحيل فاتورة المشتريات (`0 -> 1`) للأصناف `ProductType IN (0, 1)` بسعر الوحدة في الفاتورة، ويعيده إلى سعر أحدث فاتورة شراء ما زالت مرحّلة عند إلغاء الترحيل (`1 -> 0`).
  - مزود بـ `SAVE TRANSACTION sp_ProdLastPrice_SP` ورسائل `THROW 50301..50303` للتفاعل المباشر مع `UnifiedErrorTranslator` / `DatabaseErrorHelper` / `SnapMessageService`.
- **حماية التريجر المنسق `[Sales].[trg_Invoice_Post]` وترقية `[Inventory].[sp_Update_Manufactured_Costs]`**:
  - تغليف التريجر بالكامل بـ `SAVE TRANSACTION trg_InvPost_SP` و`BEGIN TRY ... BEGIN CATCH` (وتشغيل `sp_ProductStock_UpdateLastPurchasePrice` قبل `sp_Invoice_Post_Inventory` لتحديث تكلفة المصنعات بالسعر المحدث) بحيث تفشل عملية الترحيل بالكامل ذرياً عند أي خطأ في أي SP فرعي دون أي تعديل على الكمية أو السعر أو `IsPosted`.
  - ترقية `[Inventory].[sp_Update_Manufactured_Costs]` لقالب `SAVE TRANSACTION` وقراءة سياسة الوصفات `RecipeCostCalculationMode` ديناميكياً وتحديث `[Inventory].[sp_Product_GetForRecipeIngredients]`.
- **جدول وإجراءات `[Settings].[InventoryCostingSettings]` (مع Auto-Seed تلقائي)**:
  - حفظ تلقائي لإعدادات النظام الافتراضية ذات الأولوية عند النشر (`PurchaseInvoicePriceMode`, `TransferRawNormalCostMode`, `TransferManufacturedCostMode`, `WastageCostMode`, `StockTakeCostMode`, `RecipeCostCalculationMode`, `IsApproved`, `UpdatedBy`).
  - إنشاء **`[Inventory].[sp_Inventory_GetProductCostByPolicy]`** لتوحيد ترتيب أولوية التسعير في الشاشات (عرض السعر النشط للمورد أولاً إجبارياً في المشتريات ثم السياسة المختارة)، و**`[Inventory].[sp_InventoryCosting_RecalculateRecipesWithPreview]`** لتشغيل نفس محرك التريجر `sp_Update_Manufactured_Costs` دون ازدواجية واستخراج مقارنة أسعار الوصفات (`OldCost` مقابل `NewCost`).

### ب. تطبيق سطح المكتب `WPF` وإدارة الجاهزية والرسائل (`Errors` & `SetupReadiness`)
- **[InventoryCostingSettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/InventoryCostingSettingsPage.xaml)** و**[InventoryCostingSettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/InventoryCostingSettingsViewModel.vb)** و**[InventoryCostingSettings.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/InventoryCostingSettings.vb)** (مسجلة في **[Vegtablity.vbproj](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Vegtablity.vbproj)**):
  - شاشة مستقلة تحت قسم «إدارة المخزون» خاضعة لصلاحيات `InventoryCostingSettings` في **[UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb)** و**[DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb)**.
  - تحصر خيارات **`TransferManufacturedCostMode`** للمصنّع النهائي والوسيط (`2, 3`) بين **`RecipeCost`** و**`AvgCostPrice`** فقط (مع توضيح أن الوصفات تحدّث `ProductStock.AvgCostPrice` بسعر الوصفة للوحدة ويُستخدم في التحويلات وتكلفة البيع `COGS`).
  - تستخدم `SearchableDropdown` و`SetupReadinessBannerControl` وتعرض عند الحفظ **مؤشر تقدم المراحل (`0% -> 100%`) وعدد الوصفات المتأثرة وقائمة مقارنة الأسعار قبل التحديث وبعده**، إضافةً إلى **بطاقة توضيح تدرج أولوية الحساب التفاعلية (`ShowPriorityExplanation` / `PriorityExplanationItems` / `CostingPriorityExplanationItem`)** فور الحفظ بلغة عربية واضحة خالية من أي أسماء إجراءات مخزنة أو جداول أو أعمدة قاعدة البيانات.
- **الربط مع فحص الجاهزية ورسائل الإشعارات وأولوية التسعير**:
  - تحديث **[SetupReadinessHelper.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/SetupReadinessHelper.vb#L157-L164)** (`IsInventoryCostingApproved`) و**[SettingsViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/SettingsViewModel.vb#L459-L474)** و**[SystemMessages.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Errors/SystemMessages.vb#L689-L699)** و**[StoredProcedures.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/StoredProcedures.vb#L209-L214)**.
  - تحديث **[PurchaseInvoiceViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseInvoiceViewModel.vb#L587-L611)** (أولوية إجبارية لعرض السعر النشط للمورد ثم `GetProductCostByPolicy`)، و**[WastageViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/WastageViewModel.vb)**، و**[StockTakeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/StockTakeViewModel.vb)**.

### ج. التكامل مع الخادم الخلفي (`VegtablityApi`) وتطبيق الموبايل (`Vegtablity_App`)
- تحديث **[db_procedures.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/core/db_procedures.py)** و**[inventory_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/inventory_service.py)** و**[routes/inventory.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/inventory.py)** لتوجيه `/inventory/stock-cost` عبر `sp_Inventory_GetProductCostByPolicy` (مع معاملات `module` و`partner_id` والاحتفاظ بـ Fallback رجعي كامل).
- تحديث **[api_service.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/api_service.dart#L451-L465)** و**[stocktake_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/stocktake_provider.dart#L87-L90)** ليعتمد الجرد والتوالف في الجوال نفس سياسات التسعير المركزية تلقائياً.

### د. تدرج أولوية التسعير الحتمي لكل وحدة ونوع صنف في `[Inventory].[sp_Inventory_GetProductCostByPolicy]`
- **الحساب المبدئي للمتغيرات (`@WarehouseID`, `@ProductID`)**:
  - قراءة السياسات من `[Settings].[InventoryCostingSettings]` (`SettingID = 1`) مع التهيئة التلقائية إن لم توجد.
  - `@CatalogPrice` ← `Products.PurchasePrice`.
  - `@LastPurchase` ← `ProductStock.LastPurchasePrice` في `@WarehouseID` ← أحدث `LastPurchasePrice > 0` من أي مخزن ← (للأنواع `0, 1`) أحدث سعر شراء مرحّل من فواتير المشتريات.
  - `@AvgCost` ← `ProductStock.AvgCostPrice` في `@WarehouseID` ← أحدث `AvgCostPrice > 0` من أي مخزن.
  - `@RecipeCost` ← `Recipes.TotalCost` (للأنواع `2, 3`).
  - `@QuotePrice` ← سعر عرض المورد النشط (`UnitPrice`) عند `@Module = 'Purchase'` و`@PartnerID > 0` مع صلاحية التاريخ (`ExpiryDate IS NULL OR >= Today`).
- **تسلسل الأولوية حسب الوحدة (`@Module`) ونوع الصنف (`ProductType`)**:
  *(في نهاية أي مسار عند غياب أي سعر في كل المستويات، يُسجّل السعر تلقائياً كـ **`0`** بمصدر `ZeroFallback` لتفادي أي خطأ؛ وعند إدخال أو صيانة سعر أي مكوّن لاحقاً في `Products.PurchasePrice` أو المشتريات، يتشغّل التريجر الذري [`[Inventory].[trg_Products_OnPriceChange]`](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) أو تريجر الفواتير لتحديث `RecipeDetails.Cost` و`Recipes.TotalCost` و`ProductStock.AvgCostPrice` تلقائياً)*:
  1. **فاتورة المشتريات (`Purchase`)**: **عرض السعر النشط للمورد (`@QuotePrice > 0`) إجبارياً أولاً** ← ثم حسب `PurchaseInvoicePriceMode`:
     - `LastPurchasePrice`: `@LastPurchase` ← `@AvgCost` ← `@CatalogPrice` ← `0`
     - `AvgCostPrice`: `@AvgCost` ← `@LastPurchase` ← `@CatalogPrice` ← `0`
     - `ProductPurchasePrice`: `@CatalogPrice` ← `0`
  2. **التحويلات المخزنية (`Transfer`)**:
     - **العادية والأولية (`ProductType IN (0, 1)`)** حسب `TransferRawNormalCostMode`:
       - `LastPurchasePrice`: `@LastPurchase` ← `@AvgCost` ← `@CatalogPrice` ← `0`
       - `AvgCostPrice`: `@AvgCost` ← `@LastPurchase` ← `@CatalogPrice` ← `0`
     - **المصنّعة النهائية والوسيطة (`ProductType IN (2, 3)`)** حسب `TransferManufacturedCostMode` *(خياران فقط: `RecipeCost` أو `AvgCostPrice`، حيث تحدّث الوصفات `ProductStock.AvgCostPrice` بسعر الوصفة للوحدة ويُعتمد في التحويلات وتكلفة البيع `COGS`)*:
       - `RecipeCost`: `@RecipeCost` ← `@AvgCost` ← `@CatalogPrice` ← `0`
       - `AvgCostPrice`: `@AvgCost` ← `@RecipeCost` ← `@CatalogPrice` ← `0`
  3. **الهوالك والجرد (`Wastage` / `StockTake`)** حسب `WastageCostMode` / `StockTakeCostMode`:
     - `LastPurchasePrice` + `ProductType IN (0, 1)`: `@LastPurchase` ← `@AvgCost` ← `@CatalogPrice` ← `0`
     - `AvgCostPrice` أو `ProductType IN (2, 3)`: `@AvgCost` ← `@LastPurchase` ← (`@RecipeCost` إن كان `2, 3`) ← `@CatalogPrice` ← `0`
  4. **الوصفات (`Recipe` و`sp_Update_Manufactured_Costs` و`sp_Recipe_GetByProduct`)** حسب `RecipeCostCalculationMode`:
     - `LastPurchasePrice` + `ProductType IN (0, 1)`: `@LastPurchase` ← `@AvgCost` ← `@CatalogPrice` ← `0`
     - `AvgCostPrice` أو المكون الوسيط (`ProductType = 3` في التحديث التصاعدي): `@AvgCost` ← `@LastPurchase` ← `@CatalogPrice` ← `0`
- **صيانة الأسعار والتحديث التلقائي للوصفات (`trg_Products_OnPriceChange`)**:
  - ترقية `[Inventory].[sp_Update_Manufactured_Costs]` لتحديث `[Inventory].[RecipeDetails].Cost` و`[Inventory].[Recipes].TotalCost` ثم تحديث **`[Inventory].[ProductStock].AvgCostPrice`** للأصناف المصنّعة (`2, 3`).
  - ترقية `[Inventory].[sp_Recipe_GetByProduct]` لتوحيد احتساب أسعار مكونات الوصفة من `InventoryCostingSettings` مع الرجوع الآمن إلى `0`.
  - إضافة التريجر الذري `[Inventory].[trg_Products_OnPriceChange]` على `[Inventory].[Products]` (محمي بـ `TRIGGER_NESTLEVEL()` و`SAVE TRANSACTION` و`TRY...CATCH`) لتحديث الوصفات و`ProductStock.AvgCostPrice` تلقائياً فور صيانة سعر شراء أي صنف مستخدم في الوصفات، مع ضمان التحديث كذلك بعد ترحيل/إلغاء ترحيل المشتريات في `[Sales].[trg_Invoice_Post]`.

---

## 97. ترقية التنقل بالأسهم الأربعة (↑ ↓ ← →) والانتقال التلقائي بين الصفحات في الفواتير وعروض الأسعار
تم تعميم وترقية محرك التنقل بالأسهم مع الالتزام الكامل بأدوات `Controls/` وعدم تكرار الكود، وربطه ذرياً بجميع شاشات الفواتير وعروض الأسعار (عملاء وموردين):

### أ. المساعد الموحّد وأدوات التحكم (`Helpers` & `Controls`)
- **[RowNavigationHelper.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/RowNavigationHelper.vb)** (مسجل في **[Vegtablity.vbproj](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Vegtablity.vbproj#L348)**):
  - `CrossPageNavigationEventArgs` و`ResolveDirection` لتفسير الأسهم الأربعة (`Up`/`Down`/`Left`/`Right`) وفق اتجاه `FlowDirection="RightToLeft"` (`Left` للتقدم عموداً و`Right` للرجوع عموداً).
  - `HandleCrossPageNavigation` و`FocusBoundaryRow` للانتقال التلقائي إلى الصفحة التالية (الصف الأول `0`) عند النزول من آخر صف بالصفحة الحالية، وإلى الصفحة السابقة (آخر صف) عند الصعود من الصف الأول، مع التركيز في نفس العمود.
- **[NumericMathBox.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/NumericMathBox.xaml.vb#L483-L486)**:
  - إضافة `CommitPendingInput()` لتثبيت وتقييم أي معادلة رياضية أو قيمة مدخلة فوراً وإطلاق `ValueChanged` قبل مغادرة الخلية بالأسهم.
- **[InvoiceItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/InvoiceItemRowControl.xaml.vb)** و**[QuoteItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/QuoteItemRowControl.xaml)** / **[QuoteItemRowControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/QuoteItemRowControl.xaml.vb)**:
  - دعم الأسهم الأربعة `0..5` (الفواتير) و`0..3` (عروض الأسعار) عند تفعيل `IsArrowNavigationEnabled` (مع الحفاظ على تصفح القائمة المنسدلة لـ `ProductDropdown` عندما تكون مفتوحة `IsDropdownOpen`).
  - تنفيذ الإجراءات المنطقية لكل خلية عند المغادرة (`CommitCellLogicalActions`): التحقق وتعبئة بيانات الصنف بالباركود عبر `TryCommitBarcodeFromText()`، وتثبيت وتحديث الكمية والسعر وإجماليات الفاتورة/العرض عبر `CommitPendingInput()`.
  - إطلاق حدث `RequestCrossPageNavigation` عند حدود أول وآخر صف في الصفحة.

### ب. الربط الذري في شاشات المبيعات والمشتريات وعروض الأسعار
- **فواتير المبيعات والمشتريات**: تحديث **[SalesInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml)** / **[SalesInvoicePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/SalesInvoicePage.xaml.vb)** و**[PurchaseInvoicePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml)** / **[PurchaseInvoicePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseInvoicePage.xaml.vb)** بربط `RequestCrossPageNavigation` مع `RowNavigationHelper.HandleCrossPageNavigation`.
- **عروض أسعار العملاء والموردين**: إضافة خاصية `IsArrowNavigationEnabled` إلى **[QuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/QuoteViewModel.vb)** و**[PurchaseQuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PurchaseQuoteViewModel.vb)**، وإضافة خيار `التنقل بالأسهم` وربط `IsArrowNavigationEnabled` و`RequestCrossPageNavigation` في **[QuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/QuotePage.xaml)** / **[QuotePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/QuotePage.xaml.vb)** و**[PurchaseQuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml)** / **[PurchaseQuotePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml.vb)**.

---

## 98. ترقية نظام الوصفات بإضافة الكمية المنتجة للوصفة (`YieldQty`) وتحديث التكلفة والخصم النسبي (مكتمل على كافة الطبقات)
- تم تنفيذ الترقية الكاملة في قاعدة البيانات (**[SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql)**): إضافة `YieldQty` (> 0، افتراضي `1`) و`BatchTotalCost` إلى `[Inventory].[Recipes]`، وتحديث `sp_Update_Manufactured_Costs` لحساب تكلفة الوحدة الواحدة (`BatchTotalCost / YieldQty`) وحفظها في `ProductStock.AvgCostPrice` عبر 5 مستويات تصنيع، وتحديث `[Sales].[sp_Invoice_Post_Inventory]` و`trg_Transfer_Post` لخصم مكونات (`0, 1, 3`) نسبياً بالمعادلة `Qty × (RD.Qty / YieldQty)`.
- تم تنفيذ الترقية في FastAPI (**[recipe_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/recipe_service.py)**، **[recipes.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/recipes.py)**) وفي WPF (**[Recipe.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/Recipe.vb)**، **[RecipeService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/RecipeService.vb)**، **[RecipeViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/RecipeViewModel.vb)**، **[RecipePage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/RecipePage.xaml)**، **[RecipeItemRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/RecipeItemRowControl.xaml)**) وفي Flutter (**[recipe_model.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/recipe_model.dart)**، **[recipe_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/recipe_provider.dart)**، **[add_recipe_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/add_recipe_screen.dart)**، **[recipe_management_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/recipe_management_screen.dart)**، **[recipe_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/recipe_print_designer.dart)**).

## 99. إكمال المرحلة الثانية: منظومة التحويلات المخزنية بين المستودعات (`WarehouseTransfers`) عبر SQL وFastAPI وWPF وFlutter
- **قاعدة البيانات (`SQLVegtablity.sql`)**: إنشاء جدولي `[Inventory].[TransferHeader]` و`[Inventory].[TransferDetails]` مع `WasExploded` و`TotalCost` وفهارس `UX_TransferHeader_ClientRequestId`، وتريجر `trg_Transfer_Post` (`SAVE TRANSACTION` + `TRY...CATCH`) لخصم/إضافة المخزون والتفكيك التلقائي للمنتجات المصنعة عبر الوصفة (`YieldQty`) وإنشاء وعكس القيد المحاسبي المتوازن (`Dr ToWarehouse -> Cr FromWarehouse`)، وتريجر `trg_Transfer_PreventDeletePosted`، وإجراءات MVVM (`sp_Transfer_*`)، وتحديث إجراءات بطاقة الصنف (`sp_ProductCard_GetStockByWarehouse`, `GetMovements`, `GetChartData`)، ودمج صلاحية `WarehouseTransfers` في `sp_Permission_AutoAssignAdmin` و`sp_User_Login` و`sp_User_GetAll`.
- **خادم API (`VegtablityApi`)**: إضافة **[transfers.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/schemas/transfers.py)** و**[transfer_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/transfer_service.py)** و**[transfers.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/transfers.py)** وتحديث **[auth_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/auth_service.py)** و**[auth.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/routes/auth.py)** لفرض صلاحيات التحويلات المخزنية وإرجاعها في تسجيل الدخول و`/auth/me`.
- **تطبيق سطح المكتب (WPF)**: إضافة **[WarehouseTransfer.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/WarehouseTransfer.vb)** و**[WarehouseTransferService.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Services/WarehouseTransferService.vb)** و**[WarehouseTransferViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/WarehouseTransferViewModel.vb)** و**[WarehouseTransferPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/WarehouseTransferPage.xaml)** و**[WarehouseTransferPrinter.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Helpers/WarehouseTransferPrinter.vb)** وربطها في **[DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb)** و**[UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb)**.
- **تطبيق الموبايل (`Vegtablity_App`)**: إضافة **[warehouse_transfer_model.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/models/warehouse_transfer_model.dart)** و**[warehouse_transfer_viewmodel.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/viewmodels/warehouse_transfer_viewmodel.dart)** و**[warehouse_transfers_list_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/warehouse_transfers_list_screen.dart)** و**[warehouse_transfer_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/inventory/warehouse_transfer_screen.dart)** و**[warehouse_transfer_print_designer.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/services/printing/warehouse_transfer_print_designer.dart)** وربط الصلاحيات والظهور المشروط في **[auth_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/auth_provider.dart)** و**[settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart)** و**[home_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/home_screen.dart)**.

## 100. إصلاح ذري لإضافة وتعديل الشركاء (`sp_Partner_Save`) وإلغاء التريجر المكرر لشجرة الحسابات
- **قاعدة البيانات ([SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql))**: إسقاط التريجر `[Sales].[trg_Partner_AfterInsert]` لمنع ازدواج إنشاء الحسابات، وترقية `[Sales].[sp_Partner_Save]` بمعاملة ذرية (`TRANSACTION / SAVE TRANSACTION` + `SET XACT_ABORT ON` + `TRY...CATCH`) مع قفل تسلسل الأكواد (`UPDLOCK, HOLDLOCK` + `TRY_CAST`) واستخدام `OUTPUT INSERTED.AccountID` لإنشاء وربط حساب العميل/المورد قبل إدراج الشريك، والحفاظ على `AccountID` الحالي عبر `COALESCE(@AccountID, @ExistingAccountID)` عند التعديل دون المساس بالربط اليدوي للبيانات السابقة، مع تحديث `[Accounting].[sp_Integration_EnsureProviderEntityAndAccount]` و`[Sales].[sp_Partner_GetByID]`.
- **تطبيق WPF وFastAPI**: تمرير `AccountID` عند تعديل العميل/المورد في **[PartnersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/PartnersViewModel.vb)**، وتحديث قراءة السجل العائد في **[partner_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/partner_service.py)**.

## 101. ترقية شاشات سندات القبض والصرف بالتثبيت بعد الحفظ والأدوات الذكية والتنقل بـ `Enter`
- إضافة خيار **تثبيت شاشة الإدخال بعد الحفظ** (`PinReceiptAfterSave` / `PinPaymentAfterSave`) في **[VouchersViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/VouchersViewModel.vb)** لإبقاء لوحة الإدخال مفتوحة وتجهيز سند جديد فارغ مع إعادة التركيز تلقائياً لحقل التاريخ.
- استبدال قوائم `ComboBox` (طريقة الدفع ونوع الشريك) بـ `SearchableDropdown` وضمان اعتماد `DateBoxControl` و`NumericMathBox` عبر **[ReceiptVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/ReceiptVoucherPage.xaml)** و**[PaymentVoucherPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/PaymentVoucherPage.xaml)** و**[VouchersPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/VouchersPage.xaml)**.
- إصلاح إعادة التركيز في **[SearchableDropdown.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml.vb)** وتفعيل الانتقال المتسلسل بمفتاح `Enter` ولوحة المفاتيح من التاريخ ← المستلم ← الحساب ← المبلغ (`NumericMathBox`) ← طريقة الدفع ← الوصف ← زر الحفظ.

## 102. الإخفاء التلقائي للشريط الجانبي (`Sidebar`) وتوسيط إشعارات `Errors/` أسفل منتصف الشاشة
- جعل الوضع الافتراضي للشريط الجانبي مخفياً (`IsSidebarExpanded = False` في **[DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb)** والحالة الأولية لـ `FloatingSidebarHost` في **[DashboardWindow.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/DashboardWindow.xaml)**)، بحيث يظهر فقط عند الضغط على زر الفتح (`≡`) ويُخفى تلقائياً فور فتح أي صفحة منه.
- تعديل محاذاة `ToastStackPanel` في **[SnapMessageHostControl.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Errors/SnapMessageHostControl.xaml)** إلى `HorizontalAlignment="Center"` و`VerticalAlignment="Bottom"` لتظهر رسائل وإشعارات النظام في منتصف أسفل الشاشة.

## 103. لوحة سجل التحويلات المخزنية (`WarehouseTransferDashboardPage`) بنفس تصميم لوحة الفواتير
- إنشاء **[WarehouseTransferDashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/WarehouseTransferDashboardViewModel.vb)** و**[WarehouseTransferDashboardPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/WarehouseTransferDashboardPage.xaml)** و**[WarehouseTransferDashboardPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/WarehouseTransferDashboardPage.xaml.vb)** وتحديث **[WarehouseTransfer.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/WarehouseTransfer.vb)** لتكون نقطة الدخول الافتراضية من الشريط الجانبي في **[DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb)**.
- تمييز اللوحة بألوان الفيروزي/الزمردي مع أزرار تصفية **الكل / 📤 صادر / 📥 وارد** وأداة `SearchableDropdown` لاختيار المستودع وحالة **مرحّل / مسودة** وإحصائيات قابلة للطي، بالإضافة إلى بحث فوري ذكي في الذاكرة عبر كافة بيانات الجدول بدون إعادة الاتصال بقاعدة البيانات، وزر عودة للسجل في **[WarehouseTransferPage.xaml](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Views/WarehouseTransferPage.xaml)**.

## 104. لوحة سجل عروض الأسعار الموحدة (`QuoteDashboardPage`) وإلغاء النوافذ المنبثقة من صفحات العروض
- إنشاء نموذج موحد لعروض أسعار العملاء والموردين في **[QuoteDashboardItem.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Models/QuoteDashboardItem.vb)** مع خصائص العرض والتمييز (`QT-` / `PQ-`) وحالة السريان والانتهاء وصلاحية الحذف لعروض العملاء فقط (`[Sales].[sp_Quotations_Delete]`).
- إنشاء **[QuoteDashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/ViewModels/QuoteDashboardViewModel.vb)** بنمط لوحة الفواتير والتحويلات المخزنية لدعم التصفية (**الكل / عروض العملاء / عروض الموردين**، و**كل الحالات / فعال / غير فعال أو منتهي**)، والبحث الفوري في الذاكرة، والترقيم (20 صفاً)، والإحصائيات القابلة للطي، وأحداث التوجيه الذري.
- إنشاء **[QuoteDashboardPage.xaml](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/QuoteDashboardPage.xaml)** و**[QuoteDashboardPage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/QuoteDashboardPage.xaml.vb)** للفتح والتحديث التلقائي عبر `Page_Loaded`.
- إزالة زر `📜 سجل العروض` والنافذة المنبثقة `HistoryModal` والأكواد المرتبطة بها من **[QuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/QuotePage.xaml)**، **[QuotePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/QuotePage.xaml.vb)**، **[QuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/ViewModels/QuoteViewModel.vb)**، و**[PurchaseQuotePage.xaml](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml)**، **[PurchaseQuotePage.xaml.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/PurchaseQuotePage.xaml.vb)**، **[PurchaseQuoteViewModel.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/ViewModels/PurchaseQuoteViewModel.vb)**، واستبدالهما بزر `← العودة للسجل` مع الحفاظ على `LoadQuoteForEditing` و`EditQuoteCommand`.
- ربط الشاشة في القائمة الجانبية وصلاحيات النظام عبر **[DashboardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/ViewModels/DashboardViewModel.vb)** و**[UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb)** وتسجيل الملفات في **[Vegtablity.vbproj](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Vegtablity.vbproj)**.

## 105. مراجعة وتحسين الإجراءات المخزنة لعروض الأسعار وإضافة المعاملات الذرية (`Transactions & Savepoints`)
- ترقية `[Security].[sp_Permission_AutoAssignAdmin]` لتضمين **`QuoteDashboard`** مع إدارة بقية الأدوار عبر **[UserManagementViewModel.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/ViewModels/UserManagementViewModel.vb)** (`[Security].[sp_Permission_Save]`)، وإلحاق فهارس تغطية (`IX_Quotations_QuoteDate`, `IX_PurchaseQuoteHeader_Partner_Date`, `IX_PurchaseQuoteDetails_QuoteID_Product`, `IX_PurchaseQuoteDetails_Product`) والإجراءات المخزنة المحسّنة في **[SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql)** مع `SET ANSI_NULLS ON` و`SET QUOTED_IDENTIFIER ON`:
  - **حماية المعاملات الذرية (`SET XACT_ABORT ON` + `SAVE TRANSACTION` + `TRY...CATCH`):** تحديث `[Sales].[sp_Quotations_Upsert_XML]`, `[Sales].[sp_Quotations_Upsert]`, `[Sales].[sp_Quotations_Delete]`, `[Sales].[sp_QuotationDetails_Insert]`, `[Sales].[sp_QuotationDetails_DeleteByQuoteID]`, و`[Purchases].[sp_PurchaseQuote_Save]`.
  - **استكمال الإجراءات المفقودة المشار إليها في الكود:** إضافة `[Purchases].[sp_PurchaseQuote_Delete]` (بحماية `Transaction` كاملة)، و`[Purchases].[sp_PurchaseQuote_GetByID]`، و`[Sales].[sp_GetProductPricingForInvoice]`.
  - **تحسين القراءة والتواريخ والبحث:** إصلاح مقارنة `ExpiryDate` بـ `CAST(... AS DATE)` في `sp_Quotations_GetActivePrice` و`sp_Quotations_GetPaged`، وحماية معاملات `OFFSET` السالبة، والبحث بصيغة Unicode `N'%'` والترتيب الحتمي مع `OPTION (RECOMPILE)`.
