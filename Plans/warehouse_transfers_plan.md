# خطة التحليل المعماري والتنفيذ التفصيلي لنظام التحويلات المخزنية (Warehouse Transfers System)

> **الحالة:** وثيقة تحليل وخطة تنفيذ تفصيلية متوافقة بالكامل مع القواعد الهندسية في [rolles.md](file:///d:/VB.NET/backup/Vegtablity/Plans/rolles.md) ومع البنية الفعلية لملف قاعدة البيانات المرجعي [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql).

---

## 📋 نص المحادثة والمتطلبات الكاملة المرجعية

```text
في app flutter في فاتوره المشتريات عند فتح قائمه الموردين لاختيار المورد ضيف علامه + بحيث عند الضغط عليها يظهر popup لاضافه مورد من خلال نفس sp المستخدم في wpf واضافه api المناسب 
وبعد الاضافه بنجاح يتم اختيار المورد الذي تم اضافته 
ـ قم بعمل خطه بناءا علي النظام لانشاء نظام التحويلات المخزنيه والربط الذري مع النظام بسعر التكلفه ـ سعر اخر فاتوره شراء ـ للصنف 
وقم بانشاء sp المناسب بطريقه mvvm وتقسيم العمليات بداخله 
استخدام transaction,triger 
وربطها مع userpermission واضافه الايكون اللازمه في قسم المخازن تظهر عند اعطاء المستخدم صلاحيه وتختفي عندما يكون المستخدم ليس لديه صلاحيه 
والخضوع ل rols المسجله 


ثم قد بانشاء صفحه خاصه بالتحويلات المخزنيه في appflutter بحيث تخضع ايضا لصلاحيات المستخدم ويتم اضافه اختيار ليها في صفحه الاعدادات العامه تكون مسؤله عن اظهارها واخفاءها من الصفحه الرئيسيه وتختفي من الاعدادات العامه ـ الخيار الخاص باظهارها ـ عندما يكون المستخدم لا يملك صلاحيه للدخول عليها 
ـ تصميم التحويلات المخزنيه مثل تصميم فاتوره البيع واستخدام الادوات الجديده من @controls
واستخدام نفس row الخاص بفاتوره المبيعات في ادخال البيانات وعرضها 
والربط الذري مع بطاقه الصنف حتي تظهر في الداخل والخارج 
واي مكان اخر اذا لزم الامر 
انشاء trigger لانشاء قيد محاسبي بالتحويلات المخزنيه عند الترحيل 
من / المخزن المحول له إلي/ المخزن المحول منه 
باجمالي قيمه سند التحويلات للتكلفه 
التعديل للتحويلات المخزنيه يتم في وضع عدم الترحيل 
عند الغاء ترحيل سند التحويلات المخزنيه يتم في trigger حذف القيد المحاسبي وارجاع الكميات التي تم تقليلها من جدول ProductStock 
وعند الترحيل يتم زياده ونقص كميات الاصناف في جدول ProductStock الموجوده في سند التحويل بناءا علي المخزن 
قم بتحليل العمليه كامله وقراءه النظام قراءه عميقه لعمليه الربط الذري واهم شئ هو trigger فهو قلب العمليه لانه هو الذي سيقوم بتغير الكميات و انشاء قيد المحاسبه 
انشاء خطه تفصيليله 
قم بانشاء ملف جديد منفصل في @[d:\VB.NET\backup\Vegtablity\Plans] وانسخ فيه كامل المحادثه 
ضيف علي rols ماتراه مناسب وثابت عند كتابه الكود 
ضيف له الالتزام بالادوات من ملف control بدلا من الادوات العامه 
وخصوصا اداه ادخال الارقام بحيث يتم اضافتها في اي مكان سيتم كتابه ارقام فيه 
وايضا قم باضافه الالتزام بتحديث ملف @[d:\VB.NET\backup\Vegtablity\Plans\Pos.md] عند الانتهاء من تنفيذ التعديلات او الاضافات 
ـ في سند القبض وسند الصرف اسم المستلم او المسلم قم بتحويلها الي الاداه الذكيه @[d:\VB.NET\backup\Vegtablity\Vegtablity\Vegtablity\Controls\SearchableDropdown.xaml.vb] 
ـ في فاتوره المشتريات والمبيعات وعروض الاسعار القائمه الاداه الخاصه بعرض العملاء والموردين لماذا في ثقل في تحميل اسم العميل او المورد مع كل حرف يتم ادخاله قم بحل المشكله دون التاثير علي العمليات القائمه مثلا قم بتحميل كامل البيانات عند تحميل الصفحه ثم يتم البحث من داخل البيانات المخزنه في القائمه بدلا من الاتصال بقاعده البيانات كل مره 

---
[إضافات وتأكيدات لاحقة مدمجة بالخطة]:
1. أصناف النظام 3 أنواع في التشغيل (`ProductType`): عادية (`1`) وتأخذ آخر سعر شراء، أولية (`0`) وتأخذ آخر سعر شراء، ومصنعة (`2,3` نهائية ووسيطة) وتأخذ سعر الوصفة الخاصة بها وإذا لم يوجد فمن جدول `ProductStock` وإذا لم يوجد فمن سعر الشراء في `Products`.
2. إضافة عمود `LastPurchasePrice` في `ProductStock` مع SP داخل trigger ترحيل فاتورة المشتريات لتعديل آخر سعر شراء للوحدة للأصناف `ProductType = 0,1` فيصبح لدينا سعران محدّثان (`AvgCostPrice` و`LastPurchasePrice`).
3. إضافة صفحة إعدادات في قسم المخازن مسؤولة عن تحديد:
   - طريقة عرض السعر في فاتورة المشتريات (مع إبقاء الأولوية إجبارياً لعرض السعر النشط للمورد).
   - سعر الصنف في التحويلات للمواد الأولية والعادية (`0,1`): `AvgCostPrice` أم `LastPurchasePrice`.
   - سعر الهوالك وجرد المخزون: `AvgCostPrice` أم `LastPurchasePrice`.
   - تسعير الوصفات للمنتجات النهائية والوسيطة (`2,3`): السعر النهائي/الأخير أم السعر المتوسط.
4. عند حفظ تغيير الإعدادات يتم تشغيل تحديث تكلفة الوصفات مباشرة عبر استدعاء نفس مكونات التريجر من SP دون أي ازدواجية، مع إضافة مؤشر على واجهة المستخدم يوضح العمليات القائمة، ومعدل/نسبة الانتهاء من خطوات التحديث، وعدد الوصفات المتأثرة، وسعر التكلفة للوصفات المتأثرة قبل التحديث وبعد تحديث طريقة الحساب.
```

---

## 🔍 القسم 1: التحليل العميق للنظام الحالي ونقاط الربط الذري

بناءً على قراءة ومراجعة قاعدة البيانات [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql) وطبقات WPF وFastAPI وFlutter:

### 1.1 الحسابات المحاسبية للمخازن (`[Settings].[Warehouses]`)
- جدول `[Settings].[Warehouses]` يمتلك بالفعل العمود **`AccountID INT NULL`**.
- عند إضافة أي مخزن جديد، يقوم التريجر الموجود **`[Settings].[trg_Warehouse_AfterInsert]`** تلقائياً بإنشاء حساب مخزون فرعي تحليلي تحت الحساب الأب **`AccountCode = '13'`** في `[Accounting].[ChartOfAccounts]` (مثل `1301`، `1302` باسم `مخزون - <اسم المخزن>`) ويربطه مباشرة بحقل `AccountID` في `[Settings].[Warehouses]`.
- **الاستنتاج المعماري:** القيد المحاسبي للتحويلات المخزنية لا يحتاج جداول أو حسابات وسيطة معقدة؛ فكل مخزن له `AccountID` فعلي جاهز تحت الأصول (`13`). ويجب فقط وضع تحقق دفاعي داخل التريجر للتأكد من أن `FromWarehouse.AccountID IS NOT NULL` و`ToWarehouse.AccountID IS NOT NULL` (أو إنشاء/إرجاع رسالة خطأ إرشادية واضحة عند نقصه).

### 1.2 نموذج التسعير بالتكلفة حسب نوع الصنف (`ProductType`) وتحليل تريجر المشتريات الفعلي

#### أ. نتيجة فحص تريجر ترحيل المشتريات الحالي (`[Sales].[trg_Invoice_Post]` -> `[Sales].[sp_Invoice_Post_Inventory]`):
بعد التحليل الكامل للأسطر `12852–12875` و`12972–12998` و`11803–11854` من [SQLVegtablity.sql](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/SQL/SQLVegtablity.sql):
1. **في النظام الحالي، عند ترحيل فاتورة المشتريات:** التريجر يحدث عمود `ProductStock.AvgCostPrice` بـ **المتوسط المرجح (`Weighted Average Cost`)** وليس بسعر آخر فاتورة شراء؛ وذلك وفق المعادلة:
   $$\text{S.AvgCostPrice} = \frac{(\text{CurrentQty} \times \text{AvgCostPrice}) + \text{TotalSum}}{\text{CurrentQty} + \text{TotalQty}}$$
   ولا يستخدم سعر الفاتورة الجديدة منفرداً (`WeightedPrice`) إلا إذا كان رصيد الصنف بعد الإضافة `<= 0`.
2. **للمنتجات المصنّعة (`ProductType IN (2, 3)`):** عند ترحيل فاتورة شراء وتفعيل `@ProductionMode = 1`، يُستدعى `[Inventory].[sp_Update_Manufactured_Costs]` ليحدّث `ProductStock.AvgCostPrice` لمكونات الوصفات من جدول `ProductStock` في نفس المستودع.
- **بنية الإعدادات والتسعير المدمجة (المرحلة التمهيدية قبل تنفيذ التحويلات):**
  1. **عمود `LastPurchasePrice DECIMAL(18,3) NULL` في `[Inventory].[ProductStock]` + Event SP داخل تريجر المشتريات (بحماية كاملة وتفاعل مع `@errors`):**
     - إضافة العمود على `[Inventory].[ProductStock]` مع تعبئة تأسيسية آمنة للسجلات القديمة (`WHERE LastPurchasePrice IS NULL`).
     - إنشاء إجراء حدث مستقل **`[Inventory].[sp_ProductStock_UpdateLastPurchasePrice]`** (بمشاركة الجداول المؤقتة `#TrgInserted` / `#TrgDeleted` داخل `SAVE TRANSACTION` و`TRY...CATCH`) يُستدعى داخل **`[Sales].[trg_Invoice_Post]`** قبل حساب المخزون/تكاليف المصنّع:
       - **عند ترحيل فاتورة شراء (`0 -> 1`) لـ `ProductType IN (0, 1)`:** يتحقق من صحة سعر الوحدة والبيانات؛ وعند أي خلل يطلق رمز خطأ مخصص (`50301..50310`) لتفشل المعاملة بالكامل وتتراجع ذرياً دون تغيير أي كمية أو سعر أو ترحيل، ويصل الخطأ مصنفاً إلى `UnifiedErrorTranslator` / `SnapMessageService` في مجلد `Errors/`.
       - **عند إلغاء ترحيل فاتورة شراء (`1 -> 0`) لـ `ProductType IN (0, 1)`:** يعيد ضبط `S.LastPurchasePrice` تلقائياً إلى سعر أحدث فاتورة شراء ما زالت مرحّلة (`IsPosted = 1`) لنفس الصنف والمستودع (أو `NULL` إن لم توجد).
     - ترقية **`[Sales].[trg_Invoice_Post]`** نفسه بـ `SAVE TRANSACTION trg_InvPost_SP` و`TRY...CATCH` شاملة لضمان التراجع الذري الكامل (`ProductStock`, `LastPurchasePrice`, `AvgCostPrice`, `JournalEntries`, `IsPosted`) عند فشل أي SP داخله وإرسال رقم الخطأ المخصص (`>= 50300`) إلى نظام الإشعارات `@errors`.
  2. **ترقية `[Inventory].[sp_Update_Manufactured_Costs]` لقراءة سياسة الوصفات ديناميكياً بأمان تام:**
     - ترقية `[Inventory].[sp_Update_Manufactured_Costs]` من `BEGIN TRANSACTION / ROLLBACK` المباشرة إلى قالب `SAVE TRANSACTION sp_UpdManufCost_SP` الآمن عند الاستدعاء المتداخل (`@@TRANCOUNT > 0`) من التريجر أو شاشة الوصفات أو شاشة الإعدادات، مع رموز أخطاء `50311..50315`.
     - قراءة **`RecipeCostCalculationMode`** من جدول إعدادات تسعير المخزون (`AvgCostPrice` أو `LastPurchasePrice`) وحساب مكونات الوصفة (`2, 3`) من المصدر المختار مع التدرج الاحتياطي وتحديث `[Inventory].[sp_Product_GetForRecipeIngredients]` و`[Inventory].[sp_Product_GetForRecipeTarget]` و`[Inventory].[sp_Inventory_GetProductCostByPolicy]` للالتزام بنفس أولوية التسعير.
  3. **جدول وصفحة «إعدادات تسعير وتكلفة المخزون» (`[Settings].[InventoryCostingSettings]`) + الحفظ التلقائي + نظام فحص الجاهزية:**
     - إنشاء جدول `[Settings].[InventoryCostingSettings]` (بصف واحد `SettingID = 1`) مع **حفظ تلقائي بذري (`Auto-Seed`) للإعدادات الافتراضية** فور التشغيل، متضمناً `IsApproved BIT` و`UpdatedBy` لربطه مع **`SetupReadinessEvaluator` و`SetupReadinessHub` و`SettingsViewModel.EvaluateReadiness`** وعرض `<controls:SetupReadinessBannerControl>` حتى اعتمادها وحفظها رسمياً.
     - **ترتيب أولوية التسعير الحتمي (`[Inventory].[sp_Inventory_GetProductCostByPolicy]`):**
       - **فاتورة المشتريات (`Purchase`, `0,1`):** 1) عرض السعر النشط للمورد إجبارياً أولاً ← 2) `PurchaseInvoicePriceMode` (`LastPurchasePrice` | `AvgCostPrice` | `ProductPurchasePrice`) مع احتياطي التدرج الآمن.
       - **التحويلات المخزنية (`0,1`):** `TransferRawNormalCostMode` (`LastPurchasePrice` | `AvgCostPrice`) ← البديل ← `Products.PurchasePrice`.
       - **التحويلات المخزنية (`2,3`):** `TransferManufacturedCostMode` (`RecipeCost` | `AvgCostPrice` فقط — حيث أن الوصفات تحدّث `ProductStock.AvgCostPrice` تلقائياً بسعر الوصفة للوحدة ويُعتمد في التحويلات وتكلفة البيع `COGS`) ← البديل الآمن ← `Products.PurchasePrice`.
       - **الهوالك (`Wastage`) والجرد (`StockTake`):** `WastageCostMode` / `StockTakeCostMode` (`AvgCostPrice` | `LastPurchasePrice`) ← البديل ← `Products.PurchasePrice`.
       - **الوصفات (`2,3`):** `RecipeCostCalculationMode` (`AvgCostPrice` | `LastPurchasePrice`) مع تشغيل `sp_Update_Manufactured_Costs` مباشرة دون ازدواجية وعرض مؤشر التقدم (`0% -> 100%`) وعدد الوصفات المتأثرة ومقارنة `OldCost` مقابل `NewCost`.

#### ب. مصفوفة تسعير التحويلات المخزنية المعتمدة حسب نوع الصنف (`[Inventory].[Products].ProductType`):
يعتمد الإجراء المخزن `[Inventory].[sp_Transfer_GetProductLastCost]` (وكذلك التحقق الذري داخل `sp_Transfer_Save_JSON`) القاعدة الصريحة التالية:

1. **الأصناف العادية (`ProductType = 1`) والأصناف الأولية / المواد الخام (`ProductType = 0`):**
   - **المصدر الأساسي:** **سعر آخر فاتورة شراء مرحّلة** للصنف (`TOP 1 d.UnitPrice` من `[Sales].[InvoiceDetails]` المنضم مع `[Sales].[InvoiceHeader]` حيث `InvType = 'Purchase' AND IsPosted = 1 ORDER BY InvDate DESC, InvID DESC` — أو من عمود `LastPurchasePrice` إن تم اعتماده).
   - **الاحتياطي عند عدم وجود فاتورة شراء مرحّلة:**
     1) `ProductStock.AvgCostPrice` في المخزن المحول منه (`@FromWarehouseID`) إن كان `> 0`.
     2) ثم `Products.PurchasePrice` من جدول `[Inventory].[Products]`.

2. **الأصناف المصنّعة (`ProductType IN (2, 3)` — المصنّع النهائي والوسيط):**
   - **خيارات الإعداد (`TransferManufacturedCostMode`):** محصورة فقط بين **سعر الوصفة (`RecipeCost`)** و**متوسط تكلفة الصنف في المخزون (`ProductStock.AvgCostPrice`)** (حيث تم إعداد الوصفات مسبقاً لتحديث `ProductStock.AvgCostPrice` بسعر الوصفة للوحدة ليُعتمد في التحويلات وتكلفة البيع `COGS`).
   - **تسلسل الأولوية والاحتياطي:**
     - عند اختيار **`RecipeCost`**: 1) `Recipes.TotalCost` ← 2) `ProductStock.AvgCostPrice` (في `@FromWarehouseID` أولاً ثم أي مخزن) ← 3) `Products.PurchasePrice`.
     - عند اختيار **`AvgCostPrice`**: 1) `ProductStock.AvgCostPrice` (في `@FromWarehouseID` أولاً ثم أي مخزن) ← 2) `Recipes.TotalCost` ← 3) `Products.PurchasePrice`.

- **حماية الرصيد والتكلفة في `ProductStock` عند الترحيل وإلغاء الترحيل:**
  - في المخزن المحول منه (`FromWarehouseID`): ينقص `CurrentQty` بمقدار `@Quantity` (مع إدراج سجل `ProductStock` صفري قبل الخصم إن لم يكن موجوداً).
  - في المخزن المحول إليه (`ToWarehouseID`): يزيد `CurrentQty` بمقدار `@Quantity`؛ وإذا كان السجل جديداً أو رصيده السابق `<= 0` يُثبّت `AvgCostPrice = @UnitCost`، وإلا يُحدّث بالمتوسط المرجح للمخزن المستلم (مع تمرير `LastPurchasePrice` أيضاً إذا استُخدم العمود المستقل):
    $$\text{NewAvgCost} = \frac{(\text{CurrentQty} \times \text{AvgCostPrice}) + (\text{TransferQty} \times \text{UnitCost})}{\text{CurrentQty} + \text{TransferQty}}$$
  - عند إلغاء الترحيل (`Unpost`): تُعكس الكميات بدقة (`+TransferQty` في `FromWarehouseID`، و`-TransferQty` في `ToWarehouseID`) ويُعكس أثر التكلفة في المخزن المستلم ويُحذف القيد المحاسبي.
  - إذا كان نظام التصنيع (`ProductionMode = 1`) مفعلاً، يُستدعى `[Inventory].[sp_Update_Manufactured_Costs] @ToWarehouseID` بعد الترحيل لتحديث تكلفة المنتجات المصنّعة المعتمدة على الصنف المنقول.

### 1.3 خريطة الربط الذري في بطاقة الصنف والتقارير (كامل النقاط المتأثرة)
أثبت فحص الكود أن تجاهل تحديث بطاقة الصنف أو الاكتفاء بتعديل `ProductStock` يخلق تبايناً بين الرصيد الفعلي وملخص الحركات. لذلك يشمل الربط الذري **5 إجراءات مخزنة + كود بطاقة الصنف** لضمان ظهور التحويل في **الداخل (`IN`) والخارج (`OUT`)**:
1. **`[Inventory].[sp_ProductCard_GetStockByWarehouse]`**: عرض عمودي الوارد والصادر لكل مخزن بحيث يشمل الوارد التحويلات المستلمة (`ToWarehouseID`) والصادر يشمل التحويلات المرسلة (`FromWarehouseID`)، مع إظهار `TransferInQty` و`TransferOutQty` لتطابق المعادلة: `الوارد - الصادر = CurrentQty`.
2. **`[Inventory].[sp_ProductCard_GetMovements]`**: إدراج صفين في `UNION ALL` لسندات التحويل المرحّلة (`IsPosted = 1`):
   - **حركة صادر (`OUT`):** مرجع `TR-<TransferID>`، نوع `TransferOut` (`تحويل مخزني صادر إلى: <ToWarehouseName>`)، الكمية، التكلفة (`UnitCost`)، والإجمالي (`TotalCost`).
   - **حركة وارد (`IN`):** مرجع `TR-<TransferID>`، نوع `TransferIn` (`تحويل مخزني وارد من: <FromWarehouseName>`)، الكمية، التكلفة (`UnitCost`)، والإجمالي (`TotalCost`).
   - وتُحدّث شاشة [ProductCardViewModel.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/ViewModels/ProductCardViewModel.vb) لفتح سند التحويل عند النقر على حركة التحويل (`typeCode = 5`).
3. **`[Inventory].[sp_ProductCard_GetSummary]`**: احتساب مساهمة التحويلات أو عرض صافي حركات المخازن بدقة (ملاحظة هندسية: على مستوى إجمالي الشركة ككل، تحويل +10 من مخزن أ إلى مخزن ب محايد لصافي كمية الشركة؛ بينما عند عرض تفصيل الداخل/الخارج أو حسب المخزن يظهر في الوارد والصادر).
4. **`[Inventory].[sp_ProductCard_GetChartData]`**: إدراج حركات التحويل في سلاسل الرسم البياني اليومي/الشهري للصنف (الداخل والخارج).
5. **`[Reports].[sp_Report_StockMovement]`**: إضافة حركات التحويلات المرحّلة (`Purchase + TransferIn + StockTake(+)` في `QtyIn`، و`Sales + Wastage + TransferOut + StockTake(-)` في `QtyOut`) خاصة عند التصفية حسب `@WarehouseID`.

### 1.4 اكتشاف فجوة الصلاحيات في Flutter (`RolePermissions` vs `SharedPreferences`)
- في **WPF**: يعمل `[Security].[RolePermissions]` مع `PermissionService.CanViewForm(RoleID, FormName)` و`DashboardViewModel.LoadMenuItems()` و`UserManagementViewModel.RefreshAvailableForms()` مباشرة لكل شاشة تحت قسم المخازن (`InventoryParent`).
- في **FastAPI & Flutter**: حالياً `/auth/login` و `/auth/me` ([auth_service.py](file:///d:/VB.NET/backup/Vegtablity/VegtablityApi/app/services/auth_service.py) و[auth_provider.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/providers/auth_provider.dart)) لا يُرجعان سوى `can_refund_payment_gateway`, `can_delete_sales_invoice`, `can_delete_purchase_invoice`، بينما شاشات الجوال تعتمد على مفاتيح `SharedPreferences` المحلية (`show_*`) في [settings_screen.dart](file:///d:/VB.NET/backup/Vegtablity/Vegtablity_App/lib/screens/settings_screen.dart).
- **الحل المعماري المطلوب:** توسيع استجابة `/auth/login` و `/auth/me` (وإجراءات `[Security].[sp_User_Login]` / `[Security].[sp_User_GetAll]` أو استعلام `[Security].[sp_Permission_GetByRole]`) لإرجاع مصفوفة/كائن صلاحيات شاشة التحويلات المخزنية **`WarehouseTransfers`** (`can_view`, `can_add`, `can_edit`, `can_delete`, `can_print`) إلى Flutter `AuthProvider` لتطبيق التحكم المزدوج المطلوب بدقة في كل من `GeneralSettingsScreen` و`HomeScreen`.

---

## 🏗️ القسم 2: التصميم الهندسي الكامل على الطبقات الأربع

### أولاً: طبقة قاعدة البيانات (`Vegtablity\Vegtablity\SQL\SQLVegtablity.sql`) — SQL MVVM & Trigger Heart

#### 1) الجداول والفهارس (`Tables & Indexes`)
- **`[Inventory].[TransferHeader]`**:
  - `TransferID INT IDENTITY(1,1) PRIMARY KEY`
  - `ReferenceNo NVARCHAR(50) NULL` (أو رقم تسلسلي مثل `TR-0001`)
  - `TransferDate DATETIME NOT NULL DEFAULT GETDATE()`
  - `FromWarehouseID INT NOT NULL` (`FK -> [Settings].[Warehouses](WarehouseID)`)
  - `ToWarehouseID INT NOT NULL` (`FK -> [Settings].[Warehouses](WarehouseID)`)
  - `TotalQty DECIMAL(18, 3) NOT NULL DEFAULT 0`
  - `TotalCost DECIMAL(18, 3) NOT NULL DEFAULT 0`
  - `Notes NVARCHAR(500) NULL`
  - `IsPosted BIT NOT NULL DEFAULT 0`
  - `UserID INT NOT NULL`
  - `ShiftID INT NULL`
  - `PostedBy INT NULL`, `PostedAt DATETIME NULL`
  - `DeviceName NVARCHAR(120) NULL`
  - `ClientRequestId NVARCHAR(64) NULL`
  - `CreatedAt DATETIME NOT NULL DEFAULT GETDATE()`
  - قيد تحقق ذري: `CONSTRAINT [CK_TransferHeader_DiffWarehouses] CHECK ([FromWarehouseID] <> [ToWarehouseID])`
  - فهرس فريد مصفّى لمنع التكرار: `UX_TransferHeader_ClientRequestId` (`WHERE [ClientRequestId] IS NOT NULL`)
  - فهارس مساعدة للأداء: `(IsPosted, TransferDate DESC)` و `(FromWarehouseID, ToWarehouseID)`

- **`[Inventory].[TransferDetails]`**:
  - `DetailID INT IDENTITY(1,1) PRIMARY KEY`
  - `TransferID INT NOT NULL` (`FK -> [Inventory].[TransferHeader](TransferID) ON DELETE CASCADE`)
  - `ProductID INT NOT NULL` (`FK -> [Inventory].[Products](ProductID)`)
  - `Quantity DECIMAL(18, 3) NOT NULL` (`CHECK (Quantity > 0)`)
  - `UnitCost DECIMAL(18, 3) NOT NULL` (سعر التكلفة: آخر فاتورة شراء وقت الإنشاء/الترحيل)
  - `TotalCost AS (CAST(Quantity * UnitCost AS DECIMAL(18, 3))) PERSISTED`
  - `StockBeforeFrom DECIMAL(18, 3) NOT NULL DEFAULT 0` (لقطة رصيد المخزن المحول منه للتدقيق)
  - `StockBeforeTo DECIMAL(18, 3) NOT NULL DEFAULT 0` (لقطة رصيد المخزن المحول إليه للتدقيق)

#### 2) قلب المنظومة — التريجر المنسق وإجراءات الأحداث (`Coordinator Trigger + Event SPs`)
تطبيقاً صارماً للقاعدة 4 و5 في [rolles.md](file:///d:/VB.NET/backup/Vegtablity/Plans/rolles.md) (تقسيم التريجر إلى `Event SPs` محمية بـ `Transaction / Savepoint` و`SET NOCOUNT ON;`):

```mermaid
flowchart TD
    A["UPDATE TransferHeader SET IsPosted = 1 / 0"] --> B["TRIGGER [Inventory].[trg_Transfer_Post] (Coordinator)"]
    B --> C{"تحويل حالة IsPosted"}
    C -- "0 -> 1 (ترحيل)" --> D["[Inventory].[sp_Transfer_Post_Stock]\n1. التحقق من المخازن والأرصدة\n2. خصم من FromWarehouse في ProductStock\n3. زيادة + تحديث AvgCost في ToWarehouse\n4. تحديث تكلفة المصنّع إن لزم"]
    D --> E["[Inventory].[sp_Transfer_Post_Journals]\nإنشاء قيد Accounting.JournalEntries:\nمن/ حـ المخزن المحول له (مدين)\nإلى/ حـ المخزن المحول منه (دائن)\nبإجمالي قيمة التكلفة"]
    C -- "1 -> 0 (إلغاء ترحيل)" --> F["[Inventory].[sp_Transfer_Unpost_Execute]\n1. حذف القيد المحاسبي ReferenceType='Transfer'\n2. إرجاع الكميات (+Qty) في FromWarehouse\n3. خصم الكميات (-Qty) من ToWarehouse\n4. تصفير PostedBy / PostedAt"]
```

- **تفاصيل القيد المحاسبي داخل `[Inventory].[sp_Transfer_Post_Journals]`:**
  - استخدام تسلسل النظام الموحد: `NEXT VALUE FOR [Accounting].[seq_EntryNo]`.
  - `ReferenceType = N'Transfer'`، `ReferenceID = TransferID`.
  - التحقق من تساوي المدين والدائن (`TotalCost > 0`):
    - **سطر مدين (`DebitAmount = TotalCost, CreditAmount = 0`)**: `AccountID = ToWarehouse.AccountID` (المخزن المحول له).
    - **سطر دائن (`DebitAmount = 0, CreditAmount = TotalCost`)**: `AccountID = FromWarehouse.AccountID` (المخزن المحول منه).
  - البيان (`Description`): `N'قيد تحويل مخزني رقم ' + CAST(@TransferID AS NVARCHAR(20)) + N' من مخزن (' + @FromWhName + N') إلى مخزن (' + @ToWhName + N')'`.
- **تريجر حماية السندات المرحلة من الحذف (`[Inventory].[trg_TransferHeader_PreventDeletePosted]`):**
  - يمنع `DELETE` على أي سجل `IsPosted = 1` برسالة `RAISERROR(N'لا يمكن حذف سند تحويل مخزني مرحّل؛ يرجى إلغاء الترحيل أولاً.', 16, 1)`.

#### 3) الإجراءات المخزنة (`Stored Procedures` — الهجين `JSON OPENJSON` + `Typed Parameters`)
تُسجل جميعها في `SQLVegtablity.sql` وتُعرف كثوابت في `Helpers/StoredProcedures.vb` و`app/core/db_procedures.py`:
1. `[Inventory].[sp_Transfer_GetProductLastCost]` (`@ProductID`, `@WarehouseID`): يرجع في استعلام واحد سعر التكلفة المعتمد حسب `ProductType` (`1` عادي / `0` أولي ← آخر فاتورة شراء مرحّلة ثم `ProductStock.AvgCostPrice` ثم `Products.PurchasePrice`؛ و`2`/`3` مصنّع ← سعر الوصفة من `[Inventory].[Recipes]` ثم `ProductStock.AvgCostPrice` ثم `Products.PurchasePrice`)، مع `StockQty` بالمخزن المحول منه، و`ProductName`، و`Barcode`، و`UnitName`.
2. `[Inventory].[sp_Transfer_Save_JSON]` (`@TransferID OUTPUT`, `@TransferDate`, `@FromWarehouseID`, `@ToWarehouseID`, `@UserID`, `@ShiftID`, `@Notes`, `@IsPosted`, `@DeviceName`, `@ClientRequestId`, `@DetailsJson NVARCHAR(MAX)`):
   - يفك التفاصيل دفعة واحدة بـ `OPENJSON(@DetailsJson)` داخل `Transaction / Savepoint`.
   - **قاعدة التعديل:** إذا كان `@TransferID > 0` يتحقق أن `IsPosted = 0` (يرفض التعديل على المرحّل: `THROW 50201, N'لا يمكن تعديل سند تحويل مخزني مرحّل؛ يرجى إلغاء الترحيل أولاً.', 1;`).
   - يحقق من عدم تكرار `@ClientRequestId` (Idempotency) ومن اختلاف المخزنين (`FromWarehouseID <> ToWarehouseID`) وصلاحية جميع `ProductID` الموجودة.
   - يحسب ويعيد تثبيت `UnitCost` حسب نوع الصنف (`ProductType`: آخر سعر شراء للعادي/الأولي، وسعر الوصفة ثم `ProductStock` ثم `Products.PurchasePrice` للمصنّع)، ويُخزّن إجمالي الكمية والتكلفة.
   - إذا مرّ `@IsPosted = 1` عند الإنشاء، يتم الحفظ أولاً ثم تحديث `IsPosted = 1` ليُطلق التريجر `[Inventory].[trg_Transfer_Post]` في نفس المعاملة الذرية!
3. `[Inventory].[sp_Transfer_Post]` (`@TransferID`, `@UserID`): يحدث `IsPosted = 1` لتنفيذ الترحيل عبر التريجر فقط (دون تكرار منطق التريجر داخل الـ SP).
4. `[Inventory].[sp_Transfer_Unpost]` (`@TransferID`, `@UserID`): يحدث `IsPosted = 0` لتنفيذ إلغاء الترحيل وحذف القيد وإرجاع الكميات عبر التريجر فقط.
5. `[Inventory].[sp_Transfer_Delete]` (`@TransferID`): يحذف فقط السند غير المرحّل (`IsPosted = 0`).
6. `[Inventory].[sp_Transfer_GetByID]` (`@TransferID`): يرجع `Header` و `Details` في مجموعتي نتائج (`QueryMultiple` في رحلة شبكة واحدة) مع أسماء المخازن والمنشئ والجهاز والوردية.
7. `[Inventory].[sp_Transfer_GetPaged]` (`@PageNumber`, `@PageSize`, `@FromDate`, `@ToDate`, `@WarehouseID`, `@StatusFilter`, `@SearchText`): ترقيم صفحات من الخادم (`OFFSET / FETCH`) مع دعم البحث.

#### 4) ربط الصلاحيات في SQL (`[Security].[RolePermissions]`)
- إضافة FormName موحد: **`WarehouseTransfers`** (`التحويلات المخزنية`) إلى `[Security].[sp_Permission_AutoAssignAdmin]`.
- تحديث `[Security].[sp_User_Login]` و `[Security].[sp_User_GetAll]` لحساب وإرجاع صلاحية `WarehouseTransfers` (أو استدعاء `[Security].[sp_Permission_GetByRole]` في API).

---

### ثانياً: طبقة الخادم الخلفي (`VegtablityApi` — FastAPI)
1. **`app/core/db_procedures.py`**: تسجيل كافة ثوابت `TRANSFER_*`.
2. **`app/schemas/inventory.py`** (أو ملف مستقل `app/schemas/transfers.py`): نماذج `TransferItemRequest`, `TransferSaveRequest`, `TransferResponse`, `TransferListResponse`.
3. **`app/services/transfer_service.py`**: فصل الخدمة في كلاس مستقل `TransferService` يستدعي الإجراءات المخزنة فقط (بمشاركة `X-Device-Name` و `ShiftService.get_active_shift_id`).
4. **`app/routes/transfers.py`** (تسجيله في `app/main.py` تحت `/transfers`):
   - `GET /transfers/` (قائمة مرقمة بالصفحات مع الفلاتر)
   - `GET /transfers/{transfer_id}` (تفاصيل السند)
   - `GET /transfers/product-cost?product_id=&warehouse_id=` (جلب آخر سعر شراء + الرصيد)
   - `POST /transfers/` (حفظ مسودة أو حفظ وترحيل مباشر)
   - `PUT /transfers/{transfer_id}` (تعديل سند غير مرحل فقط)
   - `POST /transfers/{transfer_id}/post` (ترحيل السند)
   - `POST /transfers/{transfer_id}/unpost` (إلغاء ترحيل السند)
   - `DELETE /transfers/{transfer_id}` (حذف سند غير مرحل)
   - تطبيق التحقق من صلاحية المستخدم (`RolePermissions` لـ `WarehouseTransfers`: `CanView` / `CanAdd` / `CanEdit` / `CanDelete` / `CanPrint`) داخل المسارات عبر Dependency من `SecurityService`.
5. **تحديث `app/services/auth_service.py` و `app/schemas/auth.py`:** إضافة صلاحيات `WarehouseTransfers` (`can_view_warehouse_transfers` + تفاصيل `CanAdd/CanEdit/CanDelete/CanPrint`) إلى استجابة `/auth/login` و `/auth/me`.

---

### ثالثاً: طبقة سطح المكتب (`WPF / VB.NET`) — صفحة إعدادات تسعير المخزون + صفحة التحويلات المخزنية

#### أ. المرحلة 1 (WPF): صفحة «إعدادات تسعير وتكلفة المخزون» ومؤشر إعادة احتساب الوصفات (`InventoryCostingSettingsPage`)
- **النموذج والخدمة والمخزن (`StoredProcedures.vb`, `Models/InventoryCostingSettings.vb`, `Services/InventoryCostingService.vb`):**
  - استدعاء `[Settings].[sp_InventoryCostingSettings_Get]`، `[Settings].[sp_InventoryCostingSettings_Save]`، وإجراء التشغيل والمقارنة **`[Inventory].[sp_InventoryCosting_RecalculateRecipesWithPreview]`** (الذي يلتقط لقطة التكاليف القبلية للوصفات المتأثرة `ProductType IN (2, 3)` ثم يشغّل **نفس الإجراء المستخدم في التريجر `[Inventory].[sp_Update_Manufactured_Costs]`** دون أي ازدواجية، ثم يعيد جدول المقارنة النهائي).
- **الواجهة والمتحكم (`Views/InventoryCostingSettingsPage.xaml` & `ViewModels/InventoryCostingSettingsViewModel.vb`):**
  - التسجيل في `AvailableForms` (`InventoryCostingSettings` ← `"⚙️ إعدادات تكلفة وتسعير المخزون"`) وضمن قسم `InventoryParent` في `DashboardViewModel` بالربط مع `RolePermissions`.
  - الالتزام بأدوات `Controls/` (`SearchableDropdown` / بطاقات اختيار سياسة كل عملية: فاتورة المشتريات، التحويلات `0,1` و`2,3`، الهوالك، الجرد، والوصفات).
  - **مؤشر العمليات الحي ولوحة نتائج الوصفات المتأثرة عند الحفظ:**
    - شريط تقدم (`ProgressBar` + نسبة مئوية `0% -> 100%`) يوضح المرحلة الحالية لحظياً (`1. التحقق من المدخلات` ← `2. حفظ سياسات التسعير` ← `3. أخذ لقطة أسعار الوصفات قبل التحديث` ← `4. تشغيل محرك التريجر الموحّد sp_Update_Manufactured_Costs` ← `5. استخراج تقرير المقارنة`).
    - بطاقة إحصائية تعرض **إجمالي عدد الوصفات المتأثرة (`AffectedRecipesCount`)** وعدد التي زادت/انخفضت تكلفتها.
    - قائمة مقارنة تفصيلية (بدون `DataGrid` ثقيلة — ببطاقات/سطور نظيفة) تعرض لكل وصفة متأثرة: اسم الصنف/الوصفة (`ProductType 2/3`)، المستودع، **سعر التكلفة قبل التحديث (`OldCost`)**، **سعر التكلفة بعد تحديث طريقة الحساب (`NewCost`)**، والفرق (`CostDelta`).
- **ربط الشاشات القائمة بالإعدادات الجديدة (في WPF وAPI/Flutter):**
  - **`PurchaseInvoiceViewModel.vb`**: إبقاء **الأولوية الإجبارية الأولى لعرض السعر النشط للمورد** (`GetProductPriceForPartner`)، وفي حال عدم وجوده اختيار السعر وفق `PurchaseInvoicePriceMode` (`LastPurchasePrice` ← `AvgCostPrice` ← `Products.PurchasePrice`).
  - **`WastageViewModel.vb` & `StockTakeViewModel.vb`** (ومقابلها في FastAPI `inventory_service.py`): قراءة التكلفة وفق `WastageCostMode` و`StockTakeCostMode`.

#### ب. المرحلة 2 (WPF): شاشة التحويلات المخزنية ومحاكتها لفاتورة البيع والالتزام بـ `@Controls`
1. **النماذج والخدمات:**
   - `Models/WarehouseTransfer.vb` (`TransferHeader`, `TransferDetail` مطابقة/متوافقة مع واجهة الربط في `InvoiceItemRowControl` وخصائص `HasShiftID`, `HasDeviceName`, `ClientRequestId`).
   - `Services/WarehouseTransferService.vb` يستدعي ثوابت `StoredProcedures.vb` عبر `Dapper` و`QueryMultiple`.
2. **المتحكم (`ViewModels/WarehouseTransferViewModel.vb`):**
   - يرث بنية التحقق والحفظ المطبقة في `BaseInvoiceViewModel` / `SalesInvoiceViewModel` (حماية `_isSaving`, `ClientRequestId`, `DeviceName`, فحص الرصيد في المخزن المحول منه، ترقيم صفحات السطور `10/صفحة`، وفحص `RolePermissions` لصلاحيات `WarehouseTransfers`).
   - عند اختيار الصنف أو مسح الباركود: يجلب تلقائياً **سعر آخر فاتورة شراء** عبر `sp_Transfer_GetProductLastCost(ProductID, FromWarehouseID)` ويملأ `UnitCost` (مع قفله أو حمايته حسب السياسة).
   - تفعيل التعديل فقط عندما `Not IsTransferPosted` (`IsEditAllowed = Not IsTransferPosted`).
3. **الواجهة (`Views/WarehouseTransferPage.xaml` & `.xaml.vb`) — إعادة استخدام نفس أدوات `Controls/`:**
   - نفس تخطيط `SalesInvoicePage.xaml` (ترويسة مرنة قابلة للطي + شريط أدوات علوي: جديد، حفظ مسودة، حفظ وترحيل، إلغاء الترحيل، حذف، طباعة، سجل التحويلات).
   - **إعادة استخدام نفس أداة السطر `InvoiceItemRowControl.xaml`**: توسيع `InvoiceDetail` أو دعم `IsTransferMode` / نفس أسماء الربط (`ProductID`, `ProductName`, `Barcode`, `UnitName`, `Quantity`, `UnitPrice` يعرض `UnitCost`, `TotalPrice` يعرض `TotalCost`) بحيث تستخدم التحويلات المخزنية **نفس `InvoiceItemRowControl` (بما فيها البحث بالباركود، `SearchableDropdown` للأصناف، `NumericMathBox` للكمية والتكلفة، والتنقل بـ `Enter` والأسهم)** دون تكرار بناء صفوف جديدة!
   - **الالتزام الكامل بـ `Controls/` في باقي الشاشة:**
     - `controls:DateBoxControl` لتاريخ السند.
     - `controls:SearchableDropdown` للمخزن المحول منه (`FromWarehouseDropdown`) والمخزن المحول إليه (`ToWarehouseDropdown`) مع الفلترة المحلية في الذاكرة عبر `WarehouseService.FilterWarehouses`.
     - `controls:NumericMathBox` لأي حقول/فلاتر رقمية، و`controls:InvoiceTotalsCardControl` (أو بطاقة إجماليات بنفس الشكل لعرض إجمالي الكميات وإجمالي تكلفة التحويل فقط بدون مدفوع/متبقي).
4. **الربط مع الصلاحيات والقائمة الجانبية:**
   - تحديث `ViewModels/UserManagementViewModel.vb` بإضافة `{"WarehouseTransfers", "🔄 التحويلات المخزنية"}` إلى `AvailableForms`.
   - تحديث `ViewModels/DashboardViewModel.vb`:
     - إضافة `{ .Title = "التحويلات المخزنية", .Icon = "🔄", .FormName = "WarehouseTransfers" }` داخل قائمة `inventoryChildren` تحت قسم `InventoryParent` ("إدارة المخزون").
     - تخضع تلقائياً لدالة `ProcessItem` التي تفحص `_permissionService.CanViewForm(roleID, "WarehouseTransfers")` فتظهر الأيقونة عند منح الصلاحية وتختفي تماماً عند عدم وجودها، وتفتح `New Views.WarehouseTransferPage()` في `ExecuteNavigate`.
   - طباعة سند التحويل A4 عبر محرك طباعة مخصص `Helpers/WarehouseTransferPrinter.vb`.

---

### رابعاً: طبقة تطبيق الموبايل ونقاط البيع (`Vegtablity_App` — Flutter MVVM)
1. **الصلاحيات والتحكم في الظهور (`AuthProvider` + `GeneralSettingsScreen` + `HomeScreen`):**
   - تحديث **`AuthProvider`** (`lib/providers/auth_provider.dart`): حفظ ومزامنة `warehouseTransferPerms` (`canViewWarehouseTransfers`, `canAddWarehouseTransfer`, `canEditWarehouseTransfer`, `canDeleteWarehouseTransfer`, `canPrintWarehouseTransfer`) عند تسجيل الدخول والتشغيل التلقائي و`refreshCurrentUserPermissions()`.
   - تحديث **`GeneralSettingsScreen`** (`lib/screens/settings_screen.dart`):
     - إضافة مفتاح التفضيل المحلي `show_warehouse_transfers` (`SwitchListTile`: إظهار بطاقة التحويلات المخزنية في الصفحة الرئيسية).
     - **قاعدة الإخفاء الإلزامية:** لا يظهر خيار `show_warehouse_transfers` في صفحة الإعدادات العامة إلا إذا كان لدى المستخدم صلاحية الدخول (`if (authProvider.canViewWarehouseTransfers)`).
   - تحديث **`HomeScreen`** (`lib/screens/home_screen.dart`):
     - تحميل `_showWarehouseTransfers` من `SharedPreferences`.
     - إظهار بطاقة/أيقونة «التحويلات المخزنية» في قسم المخازن والـ Drawer **فقط عند تحقق الشرطين معاً:** `authProvider.canViewWarehouseTransfers && _showWarehouseTransfers`. وتختفي تماماً إذا سُحبت الصلاحية أو أُخفيت من الإعدادات.
2. **شاشة التحويلات المخزنية بنمط MVVM (`WarehouseTransferScreen` + `WarehouseTransferViewModel`):**
   - **النموذج والمحرك (`Models & Services & ViewModel`):**
     - `lib/models/warehouse_transfer_model.dart`
     - `lib/viewmodels/warehouse_transfer_viewmodel.dart` (يدير المخزن المحول منه/إليه، السلة، جلب آخر سعر شراء تلقائياً عند إضافة الصنف، فحص التعديل فقط عند عدم الترحيل، أقفال الحماية `ClientRequestId` + `DeviceIdentityHelper.getDeviceName()`، وطلبات الحفظ/الترحيل/فك الترحيل/السجل).
     - `lib/services/api_service.dart`: دوال `getTransfers`, `getTransferById`, `getTransferProductCost`, `saveTransfer`, `postTransfer`, `unpostTransfer`, `deleteTransfer`.
   - **التصميم (`lib/screens/warehouse_transfer_screen.dart` & `warehouse_transfers_list_screen.dart`):**
     - يحاكي تصميم `PosScreen` بالثيم الفاتح (`#F4F7FA`, ترويسة `Gradient AppBar`) مع:
       - بطاقة اختيار المخزن المحول منه والمخزن المحول إليه (مع منع التطابق وإظهار تحذير فوري).
       - شريط بحث ومسح الباركود بالكاميرا أو البحث بالاسم لإضافة الأصناف سريعاً مع إظهار الرصيد المتاح في المخزن المحول منه وسعر التكلفة (آخر سعر شراء) تلقائياً.
       - سجل التحويلات مع فلاتر الحالة (`الكل` / `مسودة` / `مرحّل`) وإتاحة التعديل في وضع المسودة فقط، وزر الترحيل / فك الترحيل وفق الصلاحيات.
   - **الطباعة الحرارية (`80mm` & `58mm`):**
     - إنشاء مصمم مستقل `lib/services/printing/warehouse_transfer_print_designer.dart` متكامل مع `PrinterService` يدعم طابعات Sunmi وBluetooth وNetwork (Direct/Raster) بمقاسي `80mm` و`58mm`.

---

### خامساً: ترقية منظومة الوصفات بالكمية المنتجة الديناميكية (`YieldQty`) — إضافة مُخططة بعد فحص البنية الحالية

#### 1) نتائج فحص الوضع الحالي للوصفات والمكونات (`As-Is Inspection`)
1. **ثبات الإنتاج الافتراضي (`YieldQty = 1`):** الجدول `[Inventory].[Recipes]` يحتوي حالياً على `RecipeID, ProductID, TotalCost, Notes, CreatedDate` فقط، ويفترض أن مقادير `[Inventory].[RecipeDetails].Qty` تمثل دوماً إنتاج **وحدة واحدة** فقط من المنتج المصنّع، مما يجبر المستخدم على قسمة مقادير الخلطة/التشغيلة الكبيرة يدوياً قبل الإدخال.
2. **معادلة التكلفة الحالية (`[Inventory].[sp_Update_Manufactured_Costs]` و`sp_Recipe_Save_XML`):** تحسب `SUM(RD.Qty * IngredientUnitCost)` وتخزّنه مباشرة في `Recipes.TotalCost` وفي **`[Inventory].[ProductStock].AvgCostPrice`** دون قسمة على الكمية المنتجة للوصفة.
3. **تفجير المكونات في الحركة المخزنية (`ExplodedPost` و`ExplodedUnpost` في `[Sales].[sp_Invoice_Post_Inventory]`):** يضرب الكمية المباعة مباشرة في `RD.Qty` على مستويات التكرار (المستوى الأول ثم الوسيط).
4. **ملاحظة مهمة حول رموز أنواع الأصناف (`ProductType`):** في [Product.vb](file:///d:/VB.NET/backup/Vegtablity/Vegtablity/Vegtablity/Models/Product.vb#L17-L32) و`[Inventory].[sp_Product_GetForRecipeIngredients]`، القيم المعرّفة فعلياً هي: `0 = مادة خام/أولية`، `1 = صنف عادي`، `2 = منتج مصنّع نهائي`، `3 = منتج وسيط` (ولا يوجد نوع `4` مفعّل حالياً في الجدول؛ وفي حال تفعيل أي نوع مكونات إضافي مثل `4` مستقبلاً يُعامل ضمن المكونات بنفس المعادلة المعممة `ProductType IN (0, 1, 3)` أو حسب تصنيفه).

#### 2) تعديلات قاعدة البيانات المخططة في `[SQLVegtablity.sql]`
1. **ترقية جدول `[Inventory].[Recipes]` بإضافة أعمدة بالصيغة الآمنة (`IF NOT EXISTS`):**
   - `YieldQty DECIMAL(18, 4) NOT NULL CONSTRAINT DF_Recipes_YieldQty DEFAULT 1` مع قيد `CHECK (YieldQty > 0)`: يمثل **الكمية المنتجة من هذه الوصفة** (مثلاً `10` كجم أو `24` قطعة).
   - `BatchTotalCost DECIMAL(18, 3) NOT NULL CONSTRAINT DF_Recipes_BatchTotalCost DEFAULT 0`: يخزّن **إجمالي تكلفة التشغيلة/الخلطة الكاملة** (`SUM(RD.Qty * IngredientUnitCost)`).
   - الإبقاء على `Recipes.TotalCost` ممثلاً لـ **تكلفة الوحدة الواحدة الموحّدة**:
     $$\text{Recipes.TotalCost} = \frac{\text{BatchTotalCost}}{\text{YieldQty}}$$
     (وملء القيم الحالية عبر Backfill: `YieldQty = 1`, `BatchTotalCost = TotalCost` لضمان التوافق الرجعي 100%).
2. **تحديث محرك التكاليف التصاعدي (`[Inventory].[sp_Update_Manufactured_Costs]`):**
   - حساب `BatchTotalCost = SUM(RD.Qty * IngredientUnitCost)` باستخدام أولوية `RecipeCostCalculationMode` (من المواد الأولية `0` والعادية `1` ← ثم الوسطاء `3` في الدورة التصاعدية ذات الـ 5 مستويات).
   - احتساب **تكلفة الوحدة الواحدة (`UnitCost`)** وتخزينها ذرياً في:
     - **`[Inventory].[ProductStock].AvgCostPrice`** لكل مستودع = `BatchTotalCost / NULLIF(R.YieldQty, 0)` (مع حماية `ZeroFallback` إلى `0` إذا لم يوجد سعر).
     - مزامنة **`[Inventory].[Recipes].BatchTotalCost`** و**`[Inventory].[Recipes].TotalCost = UnitCost`** و**`[Inventory].[RecipeDetails].Cost`**.
   - بذلك إذا استُخدم منتج وسيط (`ProductType = 3`) وصفةً لإنتاج `10` وحدات بتكلفة خلطة `100`، تصبح تكلفة الوحدة المخزنة في `ProductStock.AvgCostPrice = 10`، وتُحتسب تلقائياً داخل أي وصفة نهائية تستهلك جزءاً من هذا الوسيط دون أي خطأ مضاعفة!
3. **تحديث `[Inventory].[sp_Recipe_Save_XML]` و`[Inventory].[sp_Recipe_GetByProduct]` و`[Inventory].[sp_Recipe_GetAll]`:**
   - إضافة معامل `@YieldQty DECIMAL(18, 4) = 1` لـ `sp_Recipe_Save_XML` مع التحقق `@YieldQty > 0` (`THROW 50320` عند القيمة الصفرية أو السالبة داخل `SAVE TRANSACTION` و`TRY...CATCH`).
   - إرجاع `YieldQty`, `BatchTotalCost`, `TotalCost` (تكلفة الوحدة)، ولكل سطر مكوّن إرجاع `PerUnitQty = CAST(RD.Qty / NULLIF(R.YieldQty, 0) AS DECIMAL(18, 6))` في `sp_Recipe_GetByProduct`.
4. **تحديث تفجير الكميات عند البيع والتحويلات والهوالك (`ExplodedPost` / `ExplodedUnpost` / `trg_Transfer_Post`):**
   - **قاعدة حساب استهلاك المكونات لكل وحدة منتجة (`0, 1, 3` وأي مكون مضاف):**
     $$\text{ConsumedIngredientQty} = \frac{\text{DocumentQty} \times \text{RD.Qty}}{\text{NULLIF(R.YieldQty, 0)}}$$
     *(يُنفّذ الضرب بـ `DECIMAL(18, 6)` قبل القسمة على `R.YieldQty` ثم التحويل إلى `DECIMAL(18, 4)` لتفادي أخطاء التقريب المتراكمة عند الكسور العشرية).*
   - **في فواتير المبيعات (`sp_Invoice_Post_Inventory` — `ExplodedPost` / `ExplodedUnpost`):**
     - المستوى 1: استبدال `D.Quantity * RD.Qty` بالصيغة الديناميكية `D.Quantity * RD.Qty / NULLIF(R.YieldQty, 0)`.
     - المستوى التكراري للمنتج الوسيط (`ProductType = 3` عند عدم وجود رصيد جاهز في المستودع): `EP.TargetQty * RD_Sub.Qty / NULLIF(R_Sub.YieldQty, 0)`.
     - عند تسجيل تكلفة البضاعة المباعة (`D.CostPrice` في `InvoiceDetails`): تُؤخذ مباشرة من `ProductStock.AvgCostPrice` (التي أصبحت تساوي بدقة تكلفة **الوحدة الواحدة** `BatchTotalCost / YieldQty`).
   - **في التحويلات المخزنية (`[Inventory].[trg_Transfer_Post]`):**
     - التحويل الاعتيادي لمنتج مصنّع (`2, 3`) ذي رصيد جاهز في المستودع المحوَّل منه: يُنقل رصيده مباشرة (`From -= Qty`, `To += Qty`) بتكلفة الوحدة (`ProductStock.AvgCostPrice` المحدّثة عبر `YieldQty`).
     - وفي حال تحويل مصنّع بنمط التفجير (عند عدم توفر رصيد جاهز من المنتج النهائي في المستودع المحوَّل منه أو عند تفعيل سياسة تفجير التصنيع)، تُسحب من المستودع المحوَّل منه كميات المكونات الأولية (`0`) والعادية (`1`) والوسيطة (`3` وأي نوع مكوّن مرتبط) حسب **معامل الوحدة الواحدة (`TransferQty × RD.Qty / R.YieldQty`)** وتُقيّم بنفس قيمة التحويل المتوازنة ذرياً.
   - *(وحدة الهوالك `trg_Wastage_Post` والجرد)*: تبقى القيمة للوحدة متوافقة تلقائياً مع `ProductStock.AvgCostPrice` (`BatchTotalCost / YieldQty`)، وإن فُعّل التفجير للهوالك يُطبّق نفس معامل `RD.Qty / R.YieldQty`.

#### 3) تعديلات واجهة سطح المكتب (`WPF MVVM`) و`FastAPI`
1. **النموذج والخدمة (`Models/Recipe.vb` & `Services/RecipeService.vb`):**
   - إضافة `YieldQty As Decimal = 1D` و`BatchTotalCost As Decimal` في `Recipe`، وإضافة `PerUnitQty As Decimal` في `RecipeDetail`.
   - تمرير `@YieldQty` في `RecipeService.SaveRecipe`.
2. **المتحكم والواجهة (`ViewModels/RecipeViewModel.vb` & `Views/RecipePage.xaml` & `RecipeItemRowControl`):**
   - في `RecipePage.xaml`: إضافة حقل **`الكمية المنتجة من الوصفة`** باستخدام **`controls:NumericMathBox`** (`DecimalPlaces="4"`, القيمة الافتراضية `1`) في ترويسة الوصفة، وإلزام `YieldQty > 0` قبل الحفظ.
   - في دالة الحساب اللحظي `RecipeViewModel.CalculateTotalCost()`:
     - `BatchTotalCost = SUM(d.Qty * d.UnitCost)`
     - `TotalRecipeCost = If(YieldQty > 0D, Math.Round(BatchTotalCost / YieldQty, 3, MidpointRounding.AwayFromZero), 0D)` *(وهو السعر الصافي للوحدة الواحدة المخزّن في `ProductStock.AvgCostPrice`)*.
     - حساب وعرض `d.PerUnitQty = If(YieldQty > 0D, d.Qty / YieldQty, 0D)` لكل سطر مكوّن.
   - تحديث فوتر `RecipePage.xaml` لعرض بطاقتين بوضوح: **إجمالي تكلفة الخلطة (`BatchTotalCost`)** + **التكلفة الصافية للوحدة الواحدة (`TotalRecipeCost` المعتمدة في تكلفة المخزون)**.
3. **توافق `VegtablityApi` (`app/core/db_procedures.py`, `app/schemas/recipes.py`, `app/services/recipe_service.py`, `app/routes/recipes.py`):**
   - تحديث `RECIPE_SAVE_XML` لدعم `@YieldQty` (بقيمة افتراضية `1.0`) وقراءة/إرجاع `YieldQty` و`BatchTotalCost` في نقاط `/recipes`.

---

## ✅ خطوات التحقق والاختبار عند التنفيذ

1. **اختبار المرحلة 1 (بنية `LastPurchasePrice` وإعدادات تسعير المخزون):**
   - فحص `LastPurchasePrice` بعد ترحيل فاتورة شراء (تحديثه بالسعر الجديد للأصناف `0,1` مع بقاء `AvgCostPrice` بالمتوسط المرجح) وبعد إلغاء ترحيل الفاتورة (العودة لأحدث فاتورة شراء ما زالت مرحّلة).
   - اختبار أولوية عرض السعر النشط للمورد في `PurchaseInvoiceViewModel` قبل اللجوء لإعدادات التسعير.
   - اختبار حفظ تغيير `RecipeCostCalculationMode` والتحقق من استدعاء `sp_Update_Manufactured_Costs` دون ازدواجية، وظهور مؤشر التقدم (`0% -> 100%`) وعدد الوصفات المتأثرة وجدول المقارنة (`OldCost` مقابل `NewCost`).
2. **اختبار المرحلة 2 — SQL (`SQLVegtablity.sql`):**
   - فحص الملف كاملاً بـ `TSql160Parser` -> `TSQL_ERRORS=0`.
   - اختبار سيناريو متكامل للتحويلات (حفظ مسودة -> تعديل مسودة -> منع التعديل بعد الترحيل -> ترحيل والتحقق من نقص المخزن المحول منه وزيادة المخزن المحول إليه في `ProductStock` وإنشاء قيد محاسبي متوازن `From -> To` -> التحقق من ظهور الحركة في `sp_ProductCard_GetMovements` و`sp_ProductCard_GetStockByWarehouse` -> إلغاء الترحيل والتحقق من حذف القيد وإرجاع الكميات كما كانت).
3. **اختبار FastAPI**: `py_compile` + اختبار نقاط النهاية مع صلاحيات المستخدم و`ClientRequestId`.
4. **اختبار WPF**: البناء عبر `MSBuild.exe` والتأكد من `Controls/` واختفاء/ظهور الأيقونة بتغير صلاحيات `WarehouseTransfers` و`InventoryCostingSettings` في `UserPermissions`.
5. **اختبار ترقية الوصفات بالكمية المنتجة (`YieldQty`)**:
   - تعريف وصفة لمنتج وسيط (`ProductType = 3`) ينتج `10` وحدات، والربط داخل وصفة منتج نهائي (`ProductType = 2`) ينتج `4` وحدات بمكوّنات (`0, 1, 3`)، والتحقق من أن `Recipes.TotalCost` و`ProductStock.AvgCostPrice` تساوي `BatchTotalCost / YieldQty` بدقة، ثم بيع `2` وحدة وترحيل الفاتورة والتحقق من خصم `2 * (RD.Qty / YieldQty)` بدقة من `ProductStock` للمكونات وعند إلغاء الترحيل رجوع نفس الكمية تماماً.
5. **اختبار Flutter**: `flutter analyze --no-pub` والتحقق من إخفاء خيار الإعدادات العامة وأيقونة الرئيسية عند غياب الصلاحية، وتوافق الطباعة `80mm`/`58mm`.
6. **تحديث الوثائق**: تحديث [Pos.md](file:///d:/VB.NET/backup/Vegtablity/Plans/Pos.md) فور الانتهاء من تنفيذ كل مرحلة تطبيقاً للبند 8 من [rolles.md](file:///d:/VB.NET/backup/Vegtablity/Plans/rolles.md).
