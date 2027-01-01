# القواعد الهندسية والمعمارية الإلزامية لبناء وتطوير نظام Vegtablity (`Rules`)

هذا الملف هو المرجع الإلزامي لجميع التعديلات والإضافات البرمجية وقواعد البيانات في منظومة **Vegtablity ERP & POS** عبر كافة المنصات (**WPF / VB.NET**، **FastAPI / Python**، **Flutter / Dart**، **SQL Server / T-SQL**).

---

## 0. المبادئ العامة للتواصل واتخاذ القرار (General Collaboration Principles)

1. **منع المجاملات وتقديم التقييم الفني الفعلي:**
   - يُمنع منعاً باتاً مجاملة المستخدم أو الموافقة الشكلية على أي فكرة قبل تحليل أثرها الفعلي على المعمارية والأداء والمحاسبة وتجربة المستخدم.
   - يجب تقديم التقييم الفني الحقيقي بوضوح وصراحة تامة (الإيجابيات، العيوب، الثغرات المحتملة، والتكلفة التشغيلية).

2. **طرح البديل الأفضل بصراحة عند وجوده:**
   - إذا كانت هناك فكرة أو معالجة برمجية أو محاسبية أفضل أو أدق أو أكثر أماناً واستقراراً من الفكرة المطروحة، يجب إظهار الرأي بوضوح واقتراح البديل الأفضل مع بيان سبب الأفضلية والمقارنة المباشرة بين الحلين.

3. **المناقشة التشاركية قبل التنفيذ للوصول لأدق قرار:**
   - قبل تنفيذ أي عملية أو ميزة جديدة أو تعديل مؤثر على سير العمل، تُناقَش التفاصيل والجوانب الحرجة والبدائل مع المستخدم أولاً للاتفاق على أفضل صورة وأدق قرار عملي قبل البدء بكتابة الكود.

---

## 1. تطبيق معمارية MVVM على كافة اللغات والطبقات

يجب الفصل الصارم بين المسؤوليات في جميع الوحدات والشاشات:

1. **طبقة العرض (`View` — XAML / Flutter Screens & Widgets):**
   - مسؤولة فقط عن العرض المرئي والتنسيق وتجربة المستخدم والتفاعل (`UI & Animations`).
   - ترتبط بـ `ViewModel` عبر `DataBinding` و`Commands` و`Provider` دون احتواء أي منطق أعمال أو استعلامات قاعدة بيانات أو اتصال مباشر بالشبكة.
   - عزل الحوارات والنوافذ القابلة لإعادة الاستخدام في Widgets/Views مستقلة لمنع تكرار الكود.

2. **طبقة منطق العرض (`ViewModel` — VB.NET ViewModels / Flutter Providers & ViewModels):**
   - تدير الحالة (`State`) والتحقق من صحة المدخلات (`Validation`) والأوامر (`Commands`) وإدارة الانشغال والأخطاء.
   - تتواصل **حصراً** مع طبقة الخدمات (`Services`) ولا تكتب أوامر SQL أو HTTP مباشرة.

3. **طبقة الخدمات والنماذج (`Services & Models` — VB.NET Services / Python Services & Routes / Flutter Services):**
   - تمثل النماذج (`Models`) هياكل البيانات النظيفة.
   - تتولى الخدمات استدعاء الإجراءات المخزنة (`Stored Procedures`) أو نقاط نهاية الـ API فقط، مع عزل بوابات الدفع ومنصات التوصيل في كلاسات مستقلة لكل مزود (مثل `TapPaymentProvider`، `MyFatoorahProvider`، `MyFatoorahGateway`، `MyFatoorahGatewayService`).

4. **طبقة قاعدة البيانات (`SQL MVVM Layer` — Views / Stored Procedures / Event Triggers):**
   - تُفصل فيها إجراءات القراءة والحفظ (`Stored Procedures`) عن ردود الفعل والأحداث التلقائية (`Triggers`) بحيث يتخصص كل مكون في مسؤولية واحدة واضحة.

---

## 2. المصدر الوحيد لقاعدة البيانات ومنع التعديل المباشر

- **يُمنع منعاً باتاً** تنفيذ أي تعديل مباشر على قاعدة البيانات الحية من خارج السكربت المرجعي المعتمد، أو تضمين أوامر `DDL` أو استعلامات SQL نصية (`Inline SQL`) داخل أكواد التطبيقات (`VB.NET` / `Python` / `Dart`).
- **الملف المرجعي الوحيد والكامل لقاعدة البيانات هو:**
  `d:\VB.NET\backup\Vegtablity\Vegtablity\Vegtablity\SQL\SQLVegtablity.sql`
- **قاعدة الحفاظ الكامل دون أي فقد:**
  - يجب أن يعبّر ملف `SQLVegtablity.sql` بالكامل وبشكل مستقل عن كامل بنية قاعدة البيانات (جداول، إجراءات مخزنة، تريجرات، فهارس، تسلسلات، وبيانات تأسيسية).
  - **يُمنع حذف أو اقتطاع** أي أجزاء أو كائنات قائمة من الملف عند التعديل؛ يتم التعديل بالإلحاق أو التحديث الآمن القابل لإعادة التشغيل (`Idempotent`: `IF OBJECT_ID(...) IS NOT NULL DROP ...` ثم `CREATE ...`).
  - يجب فحص الملف بعد كل تعديل عبر `TSql160Parser` ومراجعة `git diff` للتأكد من عدم فقد أي سطر أو حدوث أخطاء نحوية.

---

## 3. أفضل وأسرع طرق الاتصال بقاعدة البيانات وتنفيذ الإجراءات

1. **WPF (VB.NET):**
   - جميع الإجراءات المخزنة تُسجّل كثوابت داخل `Vegtablity\Helpers\StoredProcedures.vb`.
   - يُنفّذ الاتصال عبر `_dbHelper.GetConnection()` واستخدام **Dapper** مع تمرير `commandType:=CommandType.StoredProcedure` حصراً (أعلى سرعة في تحويل النتائج مع منع الحقن وضمان إعادة استخدام خطط التنفيذ `Execution Plans`).
   - استخدام `QueryMultiple` عند الحاجة لأكثر من نتيجة في رحلة شبكة واحدة (`Single Round-Trip`).

2. **FastAPI (Python):**
   - جميع الإجراءات المخزنة تُسجّل كثوابت داخل `VegtablityApi\app\core\db_procedures.py`.
   - التنفيذ عبر `get_db_connection()` و`pyodbc` باستخدام `EXEC [Schema].[sp_Name] ...` مع معلمات مرتبطة (`Parameterized`)، وإغلاق `cursor` و`conn` دائماً في كتلة `finally` مع `commit()` الصريح عند النجاح و`rollback()` عند الخطأ.

3. **الأداء على مستوى SQL Server:**
   - إلزامية `SET NOCOUNT ON;` في بداية كل `Stored Procedure` و`Trigger` لتقليل حزم الشبكة وتحسين السرعة.
   - دعم الترقيم من الخادم (`Server-Side Pagination` عبر `OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY`) في شاشات السجلات والفواتير الكبيرة.
   - استخدام الفهارس المناسبة (`Indexes`) والـ `CURSOR LOCAL FAST_FORWARD` فقط عند الضرورة القصوى على دفعات صغيرة، وتفضيل العمليات المجموعية (`Set-Based Operations`) دائماً.

4. **Flutter (Dart):**
   - الاتصال عبر `Dio` داخل `ApiService` والخدمات المعزولة، مع دعم الكاش المحلي الآمن (`SharedPreferences`) وتنقية البيانات الحساسة، وعرض أخطاء قاعدة البيانات بوضوح للمستخدم عبر `DbErrorHelper` و`AppSnackBar`.

---

## 4. الأولوية للـ Triggers وتقسيم التريجرات والإجراءات الكبيرة إلى SPs فرعية متخصصة (SQL MVVM)

1. **الأفضلية للـ Trigger في الأحداث التلقائية:**
   - أي عملية مترابطة ناتجة عن تغيير حالة أو إدخال أو حذف (مثل: القيود المحاسبية التلقائية، خصم/إرجاع المخزون، ترحيل الفواتير والسندات عند إغلاق الوردية، أرشفة الفواتير المحذوفة، عكس القيود عند الاسترداد أو التراجع) **تُنفّذ داخل `TRIGGER`** وليس مبعثرة في أكواد التطبيقات أو مكررة داخل الـ SP المُحدِّث، وذلك لضمان الذرية ووحدة المعالجة عبر جميع المنصات (WPF / API / Flutter).
   - **منع الازدواجية:** إذا كان الـ `Trigger` ينفذ أثراً محاسبياً أو ترحيلياً عند حدث معين (مثل تغيير `Status = 'Closed'` أو تغيير `LinkStatus = 'Paid'`)، يُمنع تكرار نفس المنطق داخل الـ `Stored Procedure` المُسبِّب للحدث.

2. **الإلزام بتقسيم أي Trigger أو Stored Procedure مركّب إلى إجراءات فرعية أحادية المسؤولية (`Single-Responsibility Sub-SPs`):**
   - **يُمنع تضخم الـ Trigger أو الـ Stored Procedure** بدمج أكثر من مسؤولية تشغيلية (مثل: إعادة التسعير + تفكيك الوصفات + تحديث الأرصدة + القيود المحاسبية + منطق إلغاء الترحيل) داخل كتلة برمجية واحدة طويلة.
   - يعمل الـ `Trigger` أو الإجراء الأعلى كـ **منسّق خفيف (`Coordinator`)** فقط:
     - يتحقق سريعاً من الشروط (`IF NOT UPDATE(...) RETURN;`).
     - ينشئ جداول مرحلية مؤقتة موحّدة لنقل نطاق الصفوف المتأثرة (مثل `#TrgInserted/#TrgDeleted` أو `#TrfInserted/#TrfDeleted` أو `#WstInserted/#WstDeleted`) داخل حماية `SAVE TRANSACTION`.
     - **يُفوّض التنفيذ** إلى إجراءات مخزنة فرعية مستقلة وواضحة الاسم، كل منها مرتبط بعملية منفصلة واحدة فقط (مع فحص `IF OBJECT_ID('tempdb..#...') IS NULL THROW` وحماية `SAVE TRANSACTION` داخل كل SP فرعي):
       - **فواتير المبيعات والمشتريات (`[Sales].[trg_Invoice_Post]`):**
         - `[Inventory].[sp_ProductStock_UpdateLastPurchasePrice]` ← تحديث آخر سعر شراء في كل المخازن واستعادته عند الإلغاء.
         - `[Sales].[sp_Invoice_Post_Inventory]` ➔ يوزّع بين `[Sales].[sp_Invoice_Post_Inventory_Apply]` (الترحيل) و`[Sales].[sp_Invoice_Unpost_Inventory_Reverse]` (إلغاء الترحيل).
         - `[Sales].[sp_Invoice_Post_InvoiceJournals]` و`[Sales].[sp_Invoice_Post_PaymentJournals]` ← القيود المحاسبية.
       - **التحويلات المخزنية (`[Inventory].[trg_Transfer_Post]`):**
         - `[Inventory].[sp_Transfer_Post_RevalueDraftCosts]` ← التحقق وإعادة تسعير بنود المسودة لحظة الترحيل.
         - `[Inventory].[sp_Transfer_Post_StockEffects]` ← التفكيك الورقي والخصم والإضافة ومزامنة الوصفات.
         - `[Inventory].[sp_Transfer_Post_Journals]` ← تحديث إجماليات الرأس والقيود المحاسبية.
         - `[Inventory].[sp_Transfer_Unpost_StockAndJournals]` ← عكس الكميات ومتوسط التكلفة وإعادة احتساب الوصفات وحذف القيود.
       - **الهوالك والتوالف (`[Inventory].[trg_Wastage_Post]`):**
         - `[Inventory].[sp_Wastage_Post_StockAndJournals]` ← الترحيل والتفكيك والقيود المحاسبية.
         - `[Inventory].[sp_Wastage_Unpost_StockAndJournals]` ← إلغاء الترحيل وإرجاع الأرصدة وحذف القيود.
       - **الجرد الآلي (`[Inventory].[trg_StockTake_Approve]`):**
         - `[Inventory].[sp_StockTake_Approve_StockEffects]` ← تسوية أرصدة `ProductStock` للمستودع المحفوظ في ورقة الجرد.
         - `[Inventory].[sp_StockTake_Approve_Journals]` ← تسجيل قيود العجز والزيادة باستخدام حساب المخزن `Warehouses.AccountID`.
       - **الوصفات والتصنيع (`[Inventory].[sp_Recipe_GetByProduct]`):**
         - `[Inventory].[sp_Recipe_ResolveDetailsCosts]` ← حلّ سياسة التكلفة وحساب تكلفة كل مكوّن مرة واحدة في `#RecipeDetailsCost`.
         - `[Inventory].[sp_Recipe_GetByProduct_Header]` ← إرجاع رأس الوصفة وإجمالي التكلفة من `#RecipeDetailsCost`.
         - `[Inventory].[sp_Recipe_GetByProduct_Details]` ← إرجاع تفاصيل المكونات وتكاليفها من `#RecipeDetailsCost`.
       - **إعدادات التسعير والتكلفة الموحدة:** يجب استدعاء `[Settings].[sp_InventoryCostingSettings_Get]` (`@ReturnResultSet = 0` + معاملات `OUTPUT`) داخل أي إجراء مخزن أو تريجر لقراءة سياسات التسعير، ويُمنع الاستعلام المباشر عن جدول `[Settings].[InventoryCostingSettings]` في الإجراءات المستهلكة؛ كما يُرجع `[Inventory].[sp_Inventory_GetProductCostByPolicy]` التنفيذ إلى `[Inventory].[sp_Inventory_ResolveCost]`.
       - **الأرشفة وبوابات الدفع:** `[Sales].[sp_CancelledInvoice_SaveSnapshot]` و`[Sales].[sp_InvoicePaymentLink_RevertToPending]`.
   - هذا التقسيم يسهّل الصيانة والتحليل والاختبار، ويحقق مبدأ **MVVM** بالكامل داخل قاعدة البيانات.

---

## 5. الاستخدام الإلزامي للمعاملات (`Transactions`) في جميع أكواد SQL

كل `Stored Procedure` أو `Trigger` يتضمن عمليات تعديل بيانات (`INSERT` / `UPDATE` / `DELETE`) **يجب** أن يكون محمياً بالكامل بمعاملة ذرية (`Transaction`) ونقاط حفظ (`Savepoints`) لمنع التعديل الجزئي أو تلف البيانات أو تجميد المعاملات:

```sql
SET NOCOUNT ON;

DECLARE @TranCounter INT = @@TRANCOUNT;
IF @TranCounter > 0
    SAVE TRANSACTION SavePoint_Name;
ELSE
    BEGIN TRANSACTION;

BEGIN TRY
    -- 1. التحقق من المدخلات والصلاحيات وقواعد العمل
    -- 2. تنفيذ العمليات الذرية أو استدعاء إجراءات الأحداث

    IF @TranCounter = 0
        COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @TranCounter = 0
    BEGIN
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    END
    ELSE IF XACT_STATE() <> -1
    BEGIN
        ROLLBACK TRANSACTION SavePoint_Name;
    END

    DECLARE @ErrMsg   NVARCHAR(4000) = ERROR_MESSAGE(),
            @ErrSev   INT            = ERROR_SEVERITY(),
            @ErrState INT            = ERROR_STATE();
    RAISERROR(@ErrMsg, @ErrSev, @ErrState);
END CATCH
```

### ضوابط المعاملات (`Transaction Rules`):
- لا يُترك أي `BEGIN TRANSACTION` بدون معالجة في `CATCH`.
- احترام المعاملة الخارجية (`@@TRANCOUNT > 0`) عبر `SAVE TRANSACTION` داخل الإجراءات الفرعية والتريجرات، مع الحذر عند استدعاء إجراءات تحتوي على `ROLLBACK TRANSACTION` كامل داخل تريجر.
- تمرير رسائل أخطاء إرشادية واضحة باللغة العربية عبر `RAISERROR(..., 16, 1)` أو `THROW` حتى تظهر للمستخدم بصورة مفهومة في WPF وFlutter.
- التحقق من عدم وجود معاملات أو Cursors مفتوحة في `CATCH` (`CURSOR_STATUS('local', ...)`).

---

## 6. الاستخدام الهجين والانتقائي لـ `JSON` في عمليات قواعد البيانات

يُعتمد **النهج الهجين (`Hybrid Relational + JSON`)** لتحقيق أقصى سرعة وأقل عدد من رحلات الاتصال دون التضحية بقوة الفهرسة والعلاقات:

1. **متى يُستخدم `JSON` (`OPENJSON` / `FOR JSON PATH`)؟**
   - **حفظ وتعديل البيانات المركّبة (`Master-Detail`):** عند إرسال رأس + تفاصيل أو قوائم متعددة (بنود الفواتير، توزيعات الدفع، تفاصيل الجرد، الروابط المجمعة)، يُمرّر المصفوف كمعامل `@ItemsJson NVARCHAR(MAX)` وفكّه دفعة واحدة داخل `Stored Procedure` عبر `OPENJSON(@ItemsJson) WITH (...)` (مع التحقق أولاً بـ `ISJSON(@ItemsJson) = 1`) داخل نفس الـ `Transaction` في **رحلة شبكة واحدة (`Single Round-Trip`)** بدلاً من التكرار (`Loop`) أو الـ `XML`، لضمان التوافق السريع والمباشر مع `Dapper` (VB.NET) و`pyodbc` (FastAPI).
   - **الأرشفة ولقطات التدقيق (`Snapshots` / `Audit`):** حفظ نسخة كاملة من السجلات المحذوفة أو الحمولات الخارجية بصيغة `FOR JSON PATH` في جداول أرشيف مستقلة (مثل `[Sales].[CancelledInvoicesArchive]`).

2. **متى يُمنع استخدام `JSON` وتُعتمد المعاملات العلائقية الصريحة؟**
   - **تخزين الجداول التشغيلية والتقارير:** تُحفظ الحقول الأساسية والمبالغ (`DECIMAL(18,3)`) والمفاتيح الأجنبية في أعمدة علائقية مفهرسة حصراً لضمان `Foreign Keys` و`Index Seek` وسرعة التقارير والقيود المحاسبية.
   - **عمليات البحث والترقيم (`Pagination` & `Search`) والعمليات المفردة (`GetByID`, `Post`, `Delete`):** تُمرر معاملات قياسية واضحة الأنواع (`Typed Parameters`) للحفاظ على كفاءة خطط التنفيذ (`Execution Plans`).

```sql
-- مثال معياري لحفظ تفاصيل مركبة بـ OPENJSON داخل Transaction
IF ISNULL(@DetailsJson, N'') <> N'' AND ISJSON(@DetailsJson) = 1
BEGIN
    INSERT INTO [Sales].[InvoiceDetails] (InvID, ProductID, Quantity, UnitPrice, TotalPrice)
    SELECT @InvID, j.ProductID, j.Quantity, j.UnitPrice, j.TotalPrice
    FROM OPENJSON(@DetailsJson)
    WITH (
        ProductID  INT            '$.ProductID',
        Quantity   DECIMAL(18, 3) '$.Quantity',
        UnitPrice  DECIMAL(18, 3) '$.UnitPrice',
        TotalPrice DECIMAL(18, 3) '$.TotalPrice'
    ) j;
END
```

---

## 7. الالتزام الصارم بأدوات مجلد `Controls` بدلاً من الأدوات العامة (UI Controls Standard)

في تطبيق **WPF** (`d:\VB.NET\backup\Vegtablity\Vegtablity\Vegtablity\Controls\`)، **يُمنع منعاً باتاً** استخدام أدوات الإدخال العامة الافتراضية (`TextBox`, `ComboBox`, `DatePicker`, `DataGrid`) في المواضع التي تتوافر لها أداة مخصصة في مجلد `Controls`:

1. **إدخال الأرقام والمبالغ والكميات — إلزامية `NumericMathBox`:**
   - **يجب استخدام [NumericMathBox.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/NumericMathBox.xaml.vb) في كل موضع يتم فيه إدخال أو تعديل أرقام** (الكميات، أسعار الشراء والبيع والتكلفة، الخصومات، المبالغ المدفوعة، إجماليات السندات والفواتير، الأعداد الصحيحة `IntValue`، الفلاتر الرقمية).
   - يُمنع كتابة `TextBox` عادي مع `PreviewTextInput` يدوي؛ لأن `NumericMathBox` توفر التحديد التلقائي عند التركيز، ودعم العمليات الحسابية المباشرة (`+`, `-`, `*`, `/`, `%`, `()`)، ودقة العملة (`DecimalPlaces="3"` لـ `KWD` أو `0` للأعداد الصحيحة)، وتوحيد الأرقام العربية/الفارسية.

2. **القوائم والبحث والاختيار — إلزامية `SearchableDropdown` والبحث في الذاكرة:**
   - **يجب استخدام [SearchableDropdown.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/SearchableDropdown.xaml.vb)** لاختيار العملاء، الموردين، المستلم/المسلم في السندات، الحسابات، المستودعات، الموظفين، والأصناف بدلاً من `ComboBox` التقليدي.
   - **منع الاستعلام عند كل حرف:** يجب تحميل القوائم المرجعية (`AllPartners`, `Accounts`, `Warehouses`, `Products`) **مرة واحدة** عند تحميل الصفحة أو عند الإضافة، وتنفيذ التصفية (`FilterPartners`, `FilterWarehouses`, ...) محلياً في الذاكرة عبر `SearchChanged` دون إرسال استعلام SQL مع كل حرف يُكتب.

3. **إدخال التواريخ — إلزامية `DateBoxControl`:**
   - **يجب استخدام [DateBoxControl.xaml.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Controls/DateBoxControl.xaml.vb)** بدلاً من `DatePicker` أو تكرار `LostFocus` في الصفحات.

4. **أدوات السطور والملخصات والبطاقات الجاهزة (إعادة الاستخدام ومنع `DataGrid` في الإدخال):**
   - في شاشات الإدخال والعرض المرتبطة، يجب إعادة استخدام أدوات `Controls/` المعتمدة وتوسيعها عند اللزوم بدلاً من بناء واجهات عامة متكررة:
     - سطور الفواتير وإجمالياتها: `InvoiceItemRowControl` و `InvoiceTotalsCardControl` (نفس تصميم وسطّر فاتورة المبيعات في الوحدات الشبيهة كالتحويلات المخزنية).
     - سطور الوحدات الأخرى: `QuoteItemRowControl`, `RecipeItemRowControl`, `WastageItemRowControl`, `StockTakeItemRowControl`, `VoucherRowControl`, `VoucherSmartFilterControl`, `JournalRowControl`, `ReportRowControl`, `PartnerCardControl`, `PaymentGatewayLinkRowControl`, `PayrollRowControl`, `AttendanceRowControl`, `LeaveRowControl`, `EndOfServiceRowControl`, `DocumentAlertRowControl`, `SalesDiscountProductRowControl`, `SetupReadinessBannerControl`, `AccountTreeControl`.

5. **تطبيق Flutter (`Vegtablity_App\lib\controls\` و`Vegtablity_App\lib\widgets\`) — إلزامية `NumericMathBox` و`CatalogScannerPickerPage`:**
   - **يجب استخدام [numeric_math_box.dart](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity_App/lib/controls/numeric_math_box.dart) (`NumericMathBox`) في أي موضع إدخال عددي أو أرقام صحيحة أو كسور عشرية (`decimal` / `int` / `double`)** داخل تطبيق Flutter (الكميات، الأسعار، التكاليف، الخصومات، المبالغ، الكمية المنتجة، الأرصدة، الأعداد الصحيحة).
   - **يُمنع** استخدام `TextField` أو `TextFormField` تقليدي مع `TextInputType.number` أو `TextInputType.numberWithOptions` لإدخال الأرقام أو المبالغ؛ لضمان التحديد التلقائي عند التركيز، وتحويل الأرقام العربية، ودعم العمليات الحسابية (`+`, `-`, `*`, `/`, `%`, `()`)، وتنسيق الدقة العشرية (`decimalPlaces`)، والخروج الآمن وإخفاء لوحة الإدخال تلقائياً عند الضغط على علامة الصح/Enter (`dismissKeyboard`).
   - **إلزامية استخدام [catalog_scanner_picker_page.dart](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity_App/lib/widgets/catalog_scanner_picker_page.dart) (`CatalogScannerPickerPage`) لأي عرض أو اختيار للأصناف في تطبيق Flutter:**
     - **يُمنع** بناء شاشات أو نوافذ منبثقة مكررة ومتفرقة لعرض الأصناف واختيارها داخل شاشات المبيعات والمشتريات والوصفات والهوالك والتحويلات أو أي شاشة جديدة؛ يجب الاعتماد على [CatalogScannerPickerPage](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity_App/lib/widgets/catalog_scanner_picker_page.dart) وتوسيعها عند الحاجة (مثل تمرير `customProductLoader` و`preferSalePrice` و`searchMode`) لضمان توحيد تجربة البحث السريع في الذاكرة، وخيار التثبيت (`تثبيت`)، وماسح الباركود بالكاميرا، والإضافة السريعة لصنف جديد، وشارة الكمية المضافة، والعودة المباشرة للعربة/المستند.

6. **الاعتماد على الرموز في الأزرار والنصوص عند الضرورة القصوى (`Icon-First Buttons & Tag/Tooltip`):**
   - في كلٍّ من **WPF** و**Flutter**، يجب الاعتماد بشكل رئيسي على **الرموز/الأيقونات** في الأزرار بدلاً من النصوص لتوفير المساحة والحفاظ على نظافة الواجهة، ويُكتفى بالنصوص داخل الأزرار في **أضيق الظروف** فقط (عندما يتعذر فهم الوظيفة بالرمز وحده أو للأزرار الرئيسية الحرجة).
   - **إلزامية إضافة وسم نصي (`Tag` / `ToolTip` / `tooltip`):** عند تصميم زر يعتمد على رمز/أيقونة، يجب تمرير النص التوضيحي في وسم الزر:
     - **في WPF:** إسناد النص التوضيحي إلى خاصيتي `Tag="..."` و`ToolTip="..."` على عنصر `Button` (مع الحفاظ على ربط `Tag="{Binding}"` إذا احتاجه معالج الحدث في جداول العرض والاعتماد على `ToolTip`).
     - **في Flutter:** إسناد النص التوضيحي إلى `tooltip: '...'` (أو تغليف الزر بـ `Tooltip(message: '...', ...)` مع `Semantics(label: '...', button: true)` للأزرار المخصصة).
   - **الرمز الرسمي المعتمد لزر الترحيل / الاعتماد (`Post` / `Approve`):**
     - يُعتمد الرمز المتجهي الأخضر المستخدم في جدول سندات الصرف ([VoucherRowControl.xaml](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Controls/VoucherRowControl.xaml#L159-L167)) كرمز قياسي موحّد لزر الترحيل المباشر في جداول العرض واللوحات وبطاقات السجل في **WPF**:
       - `Path Data="M12,2C6.48,2 2,6.48 2,12C2,17.52 6.48,22 12,22C17.52,22 22,17.52 22,12C22,6.48 17.52,2 12,2ZM10,17L5,12L6.41,10.59L10,14.17L17.59,6.58L19,8L10,17Z"`
       - اللون المعتمد: `Fill="#16A34A"` مع `Stretch="Uniform"` (مقاس `16x16` في جداول اللوحات و`15x15` في أزرار بطاقات السجل).
       - وفي **Flutter** يُستخدم ما يكافئه (`Icons.check_circle_rounded` أو `Icons.check_circle_outline_rounded` باللون الأخضر `#16A34A`).

7. **الظهور الديناميكي للأزرار وفق شروط التحقق مع الإبقاء على حراسة التنفيذ (`Dynamic Validation-Driven Button Visibility & CanExecute Guards`):**
   - في جميع شاشات المستندات والعمليات في كلٍّ من **WPF** و**Flutter** (الفواتير، التحويلات المخزنية، التوالف، الجرد، عروض الأسعار، نقطة البيع، السندات)، يجب أن يظهر كل زر إجراء **ديناميكياً فقط عند تحقق شروط الصلاحية والتحقق (`Validation`) وحالة المستند**، ويُخفى تماماً (`Visibility.Collapsed` في WPF / عدم عرض الزر أو إخفاؤه شرطياً في Flutter) عند عدم تحققها **بدلاً من إظهاره مفعّلاً قبل الجاهزية أو باهتاً معطّلاً (`IsEnabled=False` / `onPressed: null`)**.
   - **الضوابط الإلزامية للظهور حسب الإجراء:**
     - **زر الحفظ (`Save`):** يظهر فقط عندما يكون المستند قابلاً للتعديل وتتحقق كامل شروط `Validation` (مثل اختيار الشريك/المستودع، وجود صنف واحد صالح على الأقل، صحة حساب الدفع عند وجود مدفوع، وعدم ترحيل المستند مع توفر صلاحية الإضافة/التعديل)، وتُحدَّث خصائص الظهور لحظياً مع كل تعديل في الحقول أو السطور (`NotifyActionButtonStates`).
     - **زر الترحيل / الاعتماد (`Post` / `Approve`):** لا يظهر إطلاقاً قبل الحفظ، وإنما يظهر **فقط بعد الحفظ كمسودة** (`ID > 0` وغير مرحّل ومع توفر صلاحية التعديل/الاعتماد).
     - **أزرار الطباعة والتصدير والروابط (`Print` / `Export` / `SendPaymentLink`):** تظهر فقط عند توفر الصلاحية وجاهزية المستند (مثل `ID > 0` للطباعة أو إصدار رابط الدفع).
     - **أزرار إلغاء الترحيل والحذف (`Unpost` / `Delete`):** يظهر زر إلغاء الترحيل فقط للمستند المرحّل بعد الحفظ مع توفر الصلاحية، ويظهر زر الحذف فقط للمسودة المحفوظة غير المرحّلة مع توفر صلاحية الحذف.
   - **الإبقاء على حراسة التنفيذ (`Defense-in-Depth`):** إخفاء الزر لا يُلغي شرط الحماية في منطق الأمر أو المعالج؛ يجب الإبقاء على دوال `CanExecute` في **WPF** وفحوصات المنع (`isLoading` / validation guards) في **Flutter** متزامنة مع شروط الظهور نفسها كطبقة أمان ثانية تمنع أي تنفيذ عرضي أو مضاعف.

8. **التصميم القياسي المعتمد لبطاقات السجل في القوائم الجانبية (`Standard History Card Layout — المرجع: بطاقة سجل الجرد`):**
   - يُعتمد تصميم بطاقة سجل الجرد في [StockTakePage.xaml](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/StockTakePage.xaml#L197-L257) كالتصميم القياسي الإلزامي لأي بطاقة سجل مستندات يتم إنشاؤها أو تعديلها لاحقاً (في **WPF** و**Flutter** بما يلائم الشاشة)، وذلك وفق البنية الشبكية التالية:
     - **أعلى البطاقة — جهة البداية (`Grid.Row="0", Grid.Column="0"` / Top-Right RTL):**
       - السطر الأول: **رقم المستند (`#ID`)** بخط عريض ولون مميّز، يليه **التاريخ والوقت (`dd/MM/yyyy HH:mm`)**.
       - السطر الثاني (مخصّص ومستقل): **اسم المستخدم (`👤 UserName`)**، وإذا توفّر اسم الجهاز يُعرض بجانبه (`• 💻 DeviceName`).
     - **أعلى البطاقة — جهة النهاية (`Grid.Row="0", Grid.Column="1"` / Top-Left RTL):**
       - **أزرار الإجراءات الأيقونية فقط (بدون أي شارات أو نصوص حالة مثل «معتمد» أو «مرحل» أو «مسودة»)**؛ بحيث تعبّر الأزرار نفسها عن حالة المستند وفق البند **7.7** (مثل: زر الاعتماد/الترحيل بالرمز المعتمد الموحّد `Path Data="M12,2C6.48,2 2,6.48 2,12C2,17.52 6.48,22 12,22C17.52,22 22,17.52 22,12C22,6.48 17.52,2 12,2ZM10,17L5,12L6.41,10.59L10,14.17L17.59,6.58L19,8L10,17Z"` بلون `#16A34A` يظهر للمسودة غير المعتمدة ويختفي بعد الاعتماد، مع التبديل المنطقي لزر إلغاء الترحيل `↩️` عند توفره وصلاحيته، بجانب زر الطباعة `🖨️` مع `Tag` و`ToolTip`).
     - **أسفل البطاقة (`Grid.Row="1", Grid.ColumnSpan="2"`):**
       - السطر الأول: **المستودع / الجهة المرتبطة** (`WarehouseName` أو ما يكافئها).
       - السطر الثاني (يظهر فقط عند وجود نص): **الملاحظات (`Notes`)** مقصوصة بـ `TextTrimming="CharacterEllipsis"`.
       - السطر الأخير (مستقل ومخصّص): **القيمة المالية / التكلفة / الفرق المالي** بتسمية واضحة وقيمة بارزة (`N3`).
   - كما يجب استبدال أي فلتر حالة أو قائمة اختيار داخل منطقة السجل بأداة النظام المعتمدة `SearchableDropdown` بدلاً من `ComboBox`، وامتداد البطاقة بعرض القائمة كاملاً (`HorizontalAlignment="Stretch"`).

---

## 8. ضوابط ثابتة لجودة الكود والأمان ومنع التكرار والتوثيق المرجعي

1. **تأمين العمليات الحرجة ومنع التكرار (`Idempotency & Concurrency`):**
   - أي مستند حفظ رئيسي (فواتير، سندات، تحويلات) يلتزم بحماية عدم التكرار على مستوى الواجهة (`_isSaving` / `_isSubmittingInvoice`)، وبصمة التحقق من المدخلات المالية والكمية، وحفظ اسم الجهاز (`DeviceName`) ومفتاح عدم التكرار (`ClientRequestId` مع فهرس فريد مصفى في SQL).
2. **التوافق الرجعي وعدم الإضرار بالنسخ القائمة وترقية بيانات النسخ القديمة (`Backward Compatibility & Safe Data Upgrades`):**
   - أي معامل جديد يُضاف إلى `Stored Procedure` يجب أن يملك قيمة افتراضية (`= NULL` أو `= 0` أو القيمة القياسية المناسبة)، وأي تعديل يجب أن يحافظ على المسارات القائمة دون تراجع في الأداء أو تعارض مع النسخ السابقة.
   - **حماية بيانات المستخدمين عند ترقية النسخ القديمة:**
     - يُمنع منعاً باتاً افتراض وجود أعمدة جديدة معبأة في السجلات التاريخية التي أنشأتها نسخ سابقة؛ أي عمود جديد يُضاف إلى جدول قائم (مثل `Recipes.WarehouseID`, `ExplodedDetailsJson`, `WasExploded`) يجب أن يقبل `NULL` أو يحمل `DEFAULT` صريحاً مع فحص `COL_LENGTH(...) IS NULL`.
     - أي منطق في `Trigger` أو `Stored Procedure` (مثل الترحيل وإلغاء الترحيل أو التسعير) يجب أن يتضمن مسار `Fallback` صريحاً للسجلات القديمة التي تحتوي على `NULL` (مثل وصفات بدون `WarehouseID` أو تفاصيل بدون `ExplodedDetailsJson`) حتى لا يحدث تضارب في الأرصدة أو القيود المحاسبية عند ترقية قاعدة بيانات قائمة.
3. **عدم تكرار المنطق (`DRY`) وتوحيد رسائل المستخدم والإشعارات (`SnapMessageService`):**
   - الدوال المشتركة (مثل `FilterPartners`, `FilterWarehouses`, محركات الطباعة) تُوضع في خدمات/مساعدات مشتركة بدلاً من نسخها في كل ViewModel.
   - **قاعدة الرسائل والإشعارات الموحدة:** يُمنع استخدام نوافذ `MessageBox.Show` التقليدية؛ **أي رسالة للمستخدم أو تأكيد (`Confirm`) أو تنبيه أو خطأ أو إشعار** في WPF يجب أن يمر حصراً عبر النظام الجديد للرسائل [SnapMessageService.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Errors/SnapMessageService.vb) (`ShowSuccess` / `ShowWarning` / `ShowInfo` / `ShowError` / `Confirm` / `ShowJsonData`)، وفي Flutter عبر `DbErrorHelper` / `AppSnackBar`.
   - **عرض النصوص وبيانات JSON تلقائياً:** يعرض نظام `SnapMessageService` الرسائل النصية بصياغة واضحة، وإذا تضمّنت الرسالة أو التفاصيل بيانات `JSON` (مصفوفة أو كائن) يتم تحويلها تلقائياً عبر `SnapJsonTableHelper` وعرضها في شكل جدول (`DataGrid`) داخل الإشعار العائم ونافذة التفاصيل [ErrorDetailsDialog](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Errors/ErrorDetailsDialog.xaml) ونافذة التأكيد [SnapConfirmDialog](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Errors/SnapConfirmDialog.xaml) لتسهيل القراءة.
   - **إلزامية الفهرسة (`SQL Indexing Standard`) لأي جدول أو إجراء مخزن:** عند إنشاء أو تعديل أي جدول أو `Stored Procedure` أو `Trigger` داخل `SQLVegtablity.sql`، يجب تحليل أعمدة الفلترة (`WHERE`) والربط (`JOIN`) والترتيب (`ORDER BY`) وإضافة الفهارس اللازمة (`CREATE NONCLUSTERED INDEX` محمية بـ `IF NOT EXISTS (SELECT 1 FROM sys.indexes ...)` مع أعمدة التغطية `INCLUDE` عند الحاجة) لضمان استخدام `Index Seek` وأعلى أداء.
4. **الالتزام الإلزامي بتحديث خطة التطوير [Plans/Pos.md](file:///d:/VB.NET/backup/Vegtablity/Plans/Pos.md) بعد كل تعديل أو إضافة:**
    - **معيار التوقيعات الديناميكية في التقارير المُصدّرة (`Dynamic Report Signatures Standard`):** أي تقرير يتم تصديره من النظام (`PDF` أو `CSV`) عبر المحرك الموحد [ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Helpers/ReportExporter.vb) يجب أن يقرأ إعدادات التوقيعات المفعّلة من `[Settings].[CompanySettings]` (`EnableReportSignatures`, `ReportSignaturesJson` — القابلة للتخصيص والإضافة والحذف من [CompanySettingsPage.xaml](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Views/CompanySettingsPage.xaml)) ويرسمها ديناميكياً في نهاية كل تقرير مُصدّر مع ترقيم الصفحات التلقائي.
    - **معيار بطاقة التحكم القابلة للإخفاء في الأعمدة والتفاعل مع الإجماليات والتصدير (`Toggleable Report Column Control Standard`):** يجب اعتماد الأداة الموحدة [ReportColumnSelectorControl.xaml](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Controls/ReportColumnSelectorControl.xaml) لإظهار/إخفاء أعمدة التقرير عند الطلب عبر زر `🎛️ الأعمدة` (مخفية افتراضياً لإعطاء أقصى مساحة ممكنة لجدول التفاصيل)، مع ربط الأعمدة المختارة ذرياً بكلٍ من العرض، **شريط/صف الإجماليات التفاعلي**، ومخرجات **التصدير (`PDF` / `CSV`)** مع الحماية من إخفاء جميع الأعمدة.
    - **فحص الترابط مع الـ API وتطبيقات Flutter والتنبيه قبل التعديل (`Cross-Layer Impact Check & User Alert`):** بعد أي تعديل في `SQLVegtablity.sql` (أو في منطق الإجراءات المخزنة المشتركة)، يجب فحص كافة نقاط الاستدعاء المرتبطة بنفس الـ `Stored Procedure` داخل `VegtablityApi` (`db_procedures.py`, `db_procedures_controls.py`, `services/`, `routes/`) وداخل تطبيقي Flutter (`Vegtablity_App` و`VegtablityManagerApp`) للتأكد مما إذا كانت متأثرة أو تحتاج تعديلاً للحفاظ على التوافق أو لتمرير معاملات/عرض بيانات جديدة، مع **تنبيه المستخدم صراحةً** بتفاصيل المواضع المرتبطة وسؤاله عمّا إذا كان يرغب بتنفيذ التعديل عليها أم لا قبل تعديلها.
   - **قاعدة التخصيص المرن للمستخدم دون تدخل مباشر في قاعدة البيانات (`User-Driven Customization Standard`):** أي تصنيفات أو ضوابط تشغيلية قابلة للتغيير (مثل أنواع الإجازات وسياساتها، حسابات الترحيل، إعدادات الاحتساب والتقارير) يجب إتاحتها للمستخدم عبر نوافذ/شاشات تخصيص مرنة داخل الواجهة وفق الصلاحيات المعتمدة وعبر `Stored Procedures` آمنة دون إلزام المستخدم بالتعديل المباشر على جداول قاعدة البيانات.
   - **قاعدة التنقل السريع التفاعلي (`Clickable Contextual Navigation Standard`):** يجب توفير أزرار وروابط تفاعلية قابلة للنقر (`Clickable`) للانتقال السلس بين الشاشات والإجراءات المترابطة (مثل الانتقال من الإجازات إلى إدارة أنواع الإجازات أو من الإجازات/نهاية الخدمة إلى إعدادات وضوابط الرواتب والعودة مع تحديث القائمة تلقائياً) مع احترام الصلاحيات.
   - **قاعدة البطاقة الإرشادية القابلة للإظهار والإخفاء (`Collapsible Contextual Guidance Card Standard`):** في الشاشات التي تتضمن قواعد محاسبية أو قانونية أو معادلات احتساب وتدقيق (مثل نهاية الخدمة، مركز الصيانة، والمركز المالي والتقارير التحليلية)، يجب إضافة بطاقة إرشادية مدمجة **مخفية افتراضياً (`IsGuidanceVisible = False`)** يُتحكم في إظهارها وإخفائها عبر زر أيقونة موحد `ℹ️` في شريط العنوان (`ToggleGuidanceCommand`) مع زر إغلاق `✕` داخل البطاقة (`Visibility="{Binding IsGuidanceVisible, Converter={StaticResource BoolToVis}}"`), لعرض شرح المعادلات والمصطلحات وضوابط الحساب عند الحاجة دون اقتطاع مساحة دائمة من جدول أو محتوى الشاشة.
    - **الربط الإلزامي لجدول إعدادات الشركة مع [LicenseManagerApp](file:///d:/VB.NET/backup/Vegtablity_V2/LicenseManagerApp) (`CompanySettings Sync Rule`):** أي إضافة أو تعديل لأي عمود أو ميزة داخل جدول `[Settings].[CompanySettings]` يتطلب إلزامياً تحديث `[Settings].[sp_CompanySettings_Get_Ctrl]` / `[Settings].[sp_CompanySettings_Save_Ctrl]` في `SQLVegtablity.sql`، وتحديث ثوابت وخدمة التحكم في `VegtablityApi` ([db_procedures_controls.py](file:///d:/VB.NET/backup/Vegtablity_V2/VegtablityApi/app/core/db_procedures_controls.py) و[license_control_service.py](file:///d:/VB.NET/backup/Vegtablity_V2/VegtablityApi/app/services/license_control_service.py))، وعرض أداة التحكم في الميزة داخل [company_settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity_V2/LicenseManagerApp/lib/screens/company_settings_screen.dart).
   - **بمجرد الانتهاء من تنفيذ أي تعديل أو ميزة جديدة في المشروع، يجب فوراً تحديث ملف [Pos.md](file:///d:/VB.NET/backup/Vegtablity/Plans/Pos.md)**:
     - تحديث قسمي الفهرس العام (`1. الصفحات وعناصر التحكم`، `2. الكلاسات والخدمات`، `3. الإجراءات المخزنة وتعديلات SQL`) ودليل الأقسام الشامل (`4.`).
     - إضافة قسم مرقم جديد موثّق بالروابط الفعلية للملفات والكلاسات والجداول والـ Triggers و الـ Stored Procedures المنفذة.

---

## 9. قائمة التحقق قبل تسليم أي تعديل (Verification Checklist)

1. **SQL (`SQLVegtablity.sql` — فحص الاكتمال ومنع فقدان أي سطر أو إجراء مخزن):**
   يجب التأكد من أن ملف [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) كامل 100% وصالح لتهيئة قاعدة بيانات جديدة من الصفر دون فقدان أي سطر أو جدول أو `Stored Procedure` أو `Trigger` عبر تنفيذ الفحوصات التالية بعد أي تعديل:
   - **أ) فحص عدم فقدان أو حذف أي أسطر (`Zero-Deletion & Line Count Audit`):**
     ```powershell
     git diff --numstat HEAD -- "Vegtablity/Vegtablity/SQL/SQLVegtablity.sql"
     ```
     يجب أن يكون عدد الأسطر المحذوفة (`deletions`) مساوياً **`0`** (أو أن يكون أي تغيير مبرراً وموثقاً دون إزالة أي كائن)، وألا ينقص إجمالي أسطر الملف عن النسخة المرجعية في `HEAD`.
   - **ب) فحص اكتمال الكائنات والإجراءات المخزنة (`SQL Objects & SP Coverage Audit`):**
     التحقق من بقاء كافة الكائنات (`CREATE TABLE`, `CREATE PROCEDURE`, `CREATE TRIGGER`, `CREATE VIEW`, `CREATE FUNCTION`, `CREATE SEQUENCE`) مقارنةً بـ `HEAD`، ومطابقة كافة الثوابت في `StoredProcedures.vb` و`db_procedures.py` مع تعريفاتها في `SQLVegtablity.sql`:
     ```powershell
     $headSql = (git show "HEAD:Vegtablity/Vegtablity/SQL/SQLVegtablity.sql") -join "`n"
     $currSql = [System.IO.File]::ReadAllText("d:\VB.NET\backup\Vegtablity_V2\Vegtablity\Vegtablity\SQL\SQLVegtablity.sql", [System.Text.Encoding]::UTF8)
     $pattern = "(?im)^\s*CREATE\s+(?:TABLE|PROC|PROCEDURE|TRIGGER|VIEW|FUNCTION|SEQUENCE)\s+([^\s(]+)"
     $headObjs = [regex]::Matches($headSql, $pattern) | ForEach-Object { $_.Groups[1].Value.ToLower() } | Sort-Object -Unique
     $currObjs = [regex]::Matches($currSql, $pattern) | ForEach-Object { $_.Groups[1].Value.ToLower() } | Sort-Object -Unique
     $lostObjs = $headObjs | Where-Object { $currObjs -notcontains $_ }
     Write-Output "HEAD_OBJECTS=$($headObjs.Count) CURR_OBJECTS=$($currObjs.Count) LOST_OBJECTS=$($lostObjs.Count)"
     $lostObjs
     ```
     يجب أن تكون النتيجة `LOST_OBJECTS=0`.
   - **ج) فحص النحو وتوافق التهيئة الكاملة من الصفر (`TSql160Parser Batch Gate`):**
     تقسيم الملف عند فواصل `GO` وفحص كافة الدفعات عبر `TSql160Parser`:
     ```powershell
     $dll = Get-ChildItem "C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\Extensions\Microsoft" -Filter "Microsoft.SqlServer.TransactSql.ScriptDom.dll" -Recurse | Select-Object -First 1 -ExpandProperty FullName
     Add-Type -Path $dll
     $text = [System.IO.File]::ReadAllText("d:\VB.NET\backup\Vegtablity_V2\Vegtablity\Vegtablity\SQL\SQLVegtablity.sql", [System.Text.Encoding]::UTF8)
     $batches = [regex]::Split($text, "(?im)^\s*GO\s*$")
     $parser = New-Object Microsoft.SqlServer.TransactSql.ScriptDom.TSql160Parser($true)
     $errCount = 0
     foreach ($b in $batches) {
         if ([string]::IsNullOrWhiteSpace($b)) { continue }
         $errors = $null; $null = $parser.Parse((New-Object System.IO.StringReader($b)), [ref]$errors)
         if ($errors) { $errCount += $errors.Count; $errors | ForEach-Object { Write-Output "Line $($_.Line): $($_.Message)" } }
     }
     Write-Output "TOTAL_BATCHES=$($batches.Count) TSQL_ERRORS=$errCount"
     ```
     يجب أن تكون النتيجة **`TSQL_ERRORS=0`**، مع التأكد من وجود فاصل `GO` بعد أي `ALTER TABLE` قبل أي `CREATE PROCEDURE` يستخدم العمود الجديد لضمان نجاح تهيئة قاعدة البيانات الجديدة بالكامل.
2. **WPF (VB.NET):**
   - التحقق من استخدام أدوات `Controls/` (`NumericMathBox`, `SearchableDropdown`, `DateBoxControl`, `InvoiceItemRowControl`, `ReportColumnSelectorControl`...)، والتحقق في أي تقرير مُصدّر من تمرير الأعمدة الظاهرة وتفعيل التوقيعات الديناميكية عبر [ReportExporter.vb](file:///d:/VB.NET/backup/Vegtablity_V2/Vegtablity/Vegtablity/Helpers/ReportExporter.vb).
   - البناء عبر `MSBuild.exe` بدون أخطاء، والتأكد من تسجيل أي ملف `.vb` جديد داخل `Vegtablity.vbproj` وأي إجراء جديد داخل `StoredProcedures.vb`.
3. **FastAPI (Python) & Flutter (فحص الترابط المشترك):**
   - فحص كافة الـ `Stored Procedures` المعدّلة مقابل استدعاءاتها في `VegtablityApi` و`Vegtablity_App` و`VegtablityManagerApp` وتنبيه المستخدم قبل تعديلها إن وُجد ارتباط أو حاجة لتمرير ميزة جديدة.
   - التحقق عبر `py_compile` وتشغيل الاختبارات المعنية دون أي SQL نصي مضاف.
4. **Flutter (Dart):**
   - الفحص عبر `flutter analyze --no-pub` بدون أخطاء برمجية، ومراعاة الدقة العشرية (`3` خانات للعملة `KWD`) وعرض رسائل الخطأ عبر `DbErrorHelper`.
5. **التوثيق (`Plans/Pos.md`):**
   - التأكد من إضافة ملخص التعديلات والإضافات المنفذة في قسم جديد داخل [Pos.md](file:///d:/VB.NET/backup/Vegtablity/Plans/Pos.md) وتحديث الفهرس العام.

الحفظ والتعديل في storedprocedure يتبع اسلوب json,transaction