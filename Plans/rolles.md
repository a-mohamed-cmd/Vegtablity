# القواعد الهندسية والمعمارية الإلزامية لبناء وتطوير نظام Vegtablity (`Rules`)

هذا الملف هو المرجع الإلزامي لجميع التعديلات والإضافات البرمجية وقواعد البيانات في منظومة **Vegtablity ERP & POS** عبر كافة المنصات (**WPF / VB.NET**، **FastAPI / Python**، **Flutter / Dart**، **SQL Server / T-SQL**).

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

---

## 8. ضوابط ثابتة لجودة الكود والأمان ومنع التكرار والتوثيق المرجعي

1. **تأمين العمليات الحرجة ومنع التكرار (`Idempotency & Concurrency`):**
   - أي مستند حفظ رئيسي (فواتير، سندات، تحويلات) يلتزم بحماية عدم التكرار على مستوى الواجهة (`_isSaving` / `_isSubmittingInvoice`)، وبصمة التحقق من المدخلات المالية والكمية، وحفظ اسم الجهاز (`DeviceName`) ومفتاح عدم التكرار (`ClientRequestId` مع فهرس فريد مصفى في SQL).
2. **التوافق الرجعي وعدم الإضرار بالنسخ القائمة وترقية بيانات النسخ القديمة (`Backward Compatibility & Safe Data Upgrades`):**
   - أي معامل جديد يُضاف إلى `Stored Procedure` يجب أن يملك قيمة افتراضية (`= NULL` أو `= 0` أو القيمة القياسية المناسبة)، وأي تعديل يجب أن يحافظ على المسارات القائمة دون تراجع في الأداء أو تعارض مع النسخ السابقة.
   - **حماية بيانات المستخدمين عند ترقية النسخ القديمة:**
     - يُمنع منعاً باتاً افتراض وجود أعمدة جديدة معبأة في السجلات التاريخية التي أنشأتها نسخ سابقة؛ أي عمود جديد يُضاف إلى جدول قائم (مثل `Recipes.WarehouseID`, `ExplodedDetailsJson`, `WasExploded`) يجب أن يقبل `NULL` أو يحمل `DEFAULT` صريحاً مع فحص `COL_LENGTH(...) IS NULL`.
     - أي منطق في `Trigger` أو `Stored Procedure` (مثل الترحيل وإلغاء الترحيل أو التسعير) يجب أن يتضمن مسار `Fallback` صريحاً للسجلات القديمة التي تحتوي على `NULL` (مثل وصفات بدون `WarehouseID` أو تفاصيل بدون `ExplodedDetailsJson`) حتى لا يحدث تضارب في الأرصدة أو القيود المحاسبية عند ترقية قاعدة بيانات قائمة.
3. **عدم تكرار المنطق (`DRY`) وتوحيد رسائل الخطأ:**
   - الدوال المشتركة (مثل `FilterPartners`, `FilterWarehouses`, محركات الطباعة) تُوضع في خدمات/مساعدات مشتركة بدلاً من نسخها في كل ViewModel.
   - عرض الأخطاء والرسائل الإرشادية يتم حصراً عبر `SnapMessageService` (WPF) و `DbErrorHelper` / `AppSnackBar` (Flutter).
4. **الالتزام الإلزامي بتحديث خطة التطوير [Plans/Pos.md](file:///d:/VB.NET/backup/Vegtablity/Plans/Pos.md) بعد كل تعديل أو إضافة:**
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
   - التحقق من استخدام أدوات `Controls/` (`NumericMathBox`, `SearchableDropdown`, `DateBoxControl`, `InvoiceItemRowControl`...).
   - البناء عبر `MSBuild.exe` بدون أخطاء، والتأكد من تسجيل أي ملف `.vb` جديد داخل `Vegtablity.vbproj` وأي إجراء جديد داخل `StoredProcedures.vb`.
3. **FastAPI (Python):**
   - التحقق عبر `py_compile` وتشغيل الاختبارات المعنية دون أي SQL نصي مضاف.
4. **Flutter (Dart):**
   - الفحص عبر `flutter analyze --no-pub` بدون أخطاء برمجية، ومراعاة الدقة العشرية (`3` خانات للعملة `KWD`) وعرض رسائل الخطأ عبر `DbErrorHelper`.
5. **التوثيق (`Plans/Pos.md`):**
   - التأكد من إضافة ملخص التعديلات والإضافات المنفذة في قسم جديد داخل [Pos.md](file:///d:/VB.NET/backup/Vegtablity/Plans/Pos.md) وتحديث الفهرس العام.

الحفظ والتعديل في storedprocedure يتبع اسلوب json,transaction