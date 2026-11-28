# خطة تطوير وبناء نظام الرسائل الذكي الموحد (`Unified Error Translator & SnapMessage System`)

> **النطاق:** تطبيق Flutter (`Vegtablity_App`) + تطبيق سطح المكتب WPF (`Vegtablity`) + دعم اختياري متوافق عكسياً من خادم FastAPI (`VegtablityApi`)  
> **الهدف:** فصل منطق تحليل وتصنيف الأخطاء في كلاسات مستقلة تحوّل أخطاء قاعدة البيانات (`SQL Server / ODBC`) وأخطاء الخادم والـ `API Endpoints` إلى رسائل عربية/إنجليزية مفهومة للمستخدم، مع الاحتفاظ بالرسالة التقنية الأصلية وعرضها داخل **SnapMessage** احترافي مزود بزرَّين: **«عرض التفاصيل»** و**«نسخ الرسالة»**، ودمجها ذرياً مع الوضع الحالي دون كسر أي شاشة قائمة.

---

## 1. تحليل الوضع الحالي والفجوات التقنية (Current State Audit)

بعد فحص البنية الحالية في المشروع تبيّن وجود نواة أولية متفرقة ولكنها تفتقد التوحيد وفصل الرسالة الأصلية وأزرار التفاعل:

| الطبقة | ما هو موجود حالياً | مواضع الاستدعاء | الفجوات التقنية الحالية |
| :--- | :--- | :---: | :--- |
| **WPF (`Vegtablity`)** | - `Helpers/DatabaseErrorHelper.vb`<br>- `Helpers/IntegrationErrorPresenter.vb`<br>- `Helpers/SnackbarService.vb`<br>- `DashboardWindow.xaml` (`GlobalSnackbarBorder` + `ShowGlobalSnackbar`) | ~280 موضع (`SnackbarService` / `DatabaseErrorHelper` / `MessageBox.Show`) | 1. `SnackbarService.SnackbarRequested` يمرر `(String, SnackbarSeverity)` فقط ويفقد الرسالة التقنية الأصلية.<br>2. `GlobalSnackbarBorder` لا يعرض تصنيف نوع الخطأ (DB مقابل API مقابل شبكة) ولا يضم زر **«عرض التفاصيل»** أو زر **«نسخ الرسالة»**.<br>3. استخدام `MessageBox.Show` كـ Fallback في بعض الشاشات لا يحمل التفاصيل التقنية ولا يدعم النسخ المنظم. |
| **Flutter (`Vegtablity_App`)** | - `lib/core/utils/app_snackbar.dart` (`DbErrorHelper` + `AppSnackBar`)<br>- `lib/core/utils/integration_error_handler.dart` (`IntegrationErrorHandler`) | ~130 موضع (`AppSnackBar` / `DbErrorHelper` / `showSnackBar`) | 1. `DbErrorHelper.format` يرجع `String` فقط ويمسح نص الخطأ الخام، فلا يتمكن المطور أو الدعم الفني من رؤية سبب الخطأ الحقيقي.<br>2. `AppSnackBar.showError` يعرض زر `إغلاق` فقط، ولا يوجد زر **«التفاصيل»** ولا زر **«نسخ»**.<br>3. تباين في الأسلوب بين أخطاء التكامل (`IntegrationErrorHandler`) وبقية شاشات النظام (`AppSnackBar`). |
| **FastAPI (`VegtablityApi`)** | - `app/core/db_errors.py` (`clean_db_error_message`)<br>- `app/main.py` (`pyodbc_exception_handler`, `http_exception_handler`, `unhandled_exception_handler`) | مركزي في `main.py` | عند حدوث خطأ SQL، يقوم الخادم باستبدال النص الأصلي برسالة ودّية داخل `{"detail": "..."}` فتصل الرسالة المختصرة فقط دون النص التقني الأصلي المفيد في «عرض التفاصيل». |

---

## 2. تصنيف الأخطاء والتمييز البصري الموحد (Error Taxonomy & Visual Coding)

لتحقيق **تمييز واضح وسريع لنوع الخطأ** على مستوى المنصتين (WPF وFlutter)، يُعتمد نموذج موحد من **8 فئات**:

| الفئة (`ErrorCategory`) | أمثلة الأسباب التقنية | الشارة العربية / الإنجليزية | اللون المميز (`Accent / Bg`) | الأيقونة |
| :--- | :--- | :--- | :---: | :---: |
| **`DatabaseSql`** | `SqlException` (`547`, `2627`, `515`, `1205`, `245`, `8115`), `RAISERROR`/`THROW` من التريجرات والإجراءات المخزنة، `pyodbc.Error` | قاعدة البيانات • SQL | برتقالي داكن (`#9A3412` / `#FB923C`) | `🗄️` / `storage_rounded` |
| **`ApiEndpoint`** | أخطاء FastAPI HTTP `400/422/500/502`, أخطاء بوابات الدفع (Tap / MyFatoorah / UPayments / Talabat) و`ValidationErrors` | خادم API / بوابة | أحمر قانٍ (`#B91C1C` / `#F87171`) | `☁️` / `cloud_off_rounded` |
| **`NetworkTimeout`** | انقطاع الإنترنت، رفض الاتصال، `SocketException`, `connectionTimeout`, `receiveTimeout`, SQL `-2` / `53` / `40` / `[08001]` | الشبكة / انتهاء المهلة | أزرق نيلي (`#1E3A8A` / `#60A5FA`) | `📡` / `wifi_off_rounded` |
| **`AuthorizationPermission`** | HTTP `401` انتهاء الجلسة/التوكن، HTTP `403` عدم كفاية الصلاحيات، SQL `229` / `262` | الصلاحيات / المصادقة | بنفسجي (`#6B21A8` / `#C084FC`) | `🔒` / `lock_outline_rounded` |
| **`BusinessValidation`** | قيود محاسبية/تجارية (رصيد لا يكفي، فاتورة مرحلة، وردية مغلقة، مدخلات ناقصة) | تحقق الأعمال | عنبري (`#B45309` / `#FBBF24`) | `⚠️` / `warning_amber_rounded` |
| **`SchemaOrConfig`** | نقص إجراء مخزن `2812`، جدول/عمود مفقود `208`/`207`، إعداد شركة/بوابة غير مكتمل | تهيئة وبنية النظام | وردي داكن (`#9D174D` / `#F472B6`) | `⚙️` / `settings_suggest` |
| **`DeviceOrIO`** | أخطاء الطابعات الحرارية Bluetooth/LAN، تعذر فتح ملف PDF/Excel مقفل | الطابعة / الملفات | رمادي مزرق (`#334155` / `#94A3B8`) | `🖨️` / `print_disabled` |
| **`UnexpectedSystem`** | استثناءات برمجية غير مصنفة (`NullReference`, `FormatException`, `500` غير معروف) | خطأ نظام عام | فحمي محمر (`#7F1D1D` / `#FCA5A5`) | `⛔` / `bug_report_rounded` |

---

## 3. المعمارية المستهدفة والكلاسات المنفصلة (Architecture & Class Design)

يُبنى النظام الجديد وفق مبدأ **فصل المسؤوليات (MVVM + Single Responsibility)** في كلاسات مستقلة تماماً عن كود الشاشات والـ ViewModels، مع توصيلها بجسور ذرية مع الوضع الحالي.

```mermaid
flowchart LR
    EX["استثناء / خطأ<br/>(SQL / HTTP / API / Device / Code)"] --> TR["المحوّل المصنّف المستقل<br/>UnifiedErrorTranslator"]
    TR --> PAYLOAD["كائن الخطأ الموحد<br/>UnifiedErrorPayload / AppErrorPayload<br/>(Friendly + Original + Category + Hint)"]
    PAYLOAD --> SNAP["عارض SnapMessage الموحد<br/>SnapMessageService"]
    SNAP --> UI_BAR["الشريط العائم المميز<br/>(لون + شارة النوع + الرسالة المفهومة)"]
    UI_BAR -->|زر 1| BTN_DETAILS["🔍 عرض التفاصيل<br/>(Dialog يعرض النص الأصلي + المصدر + الوقت)"]
    UI_BAR -->|زر 2| BTN_COPY["📋 نسخ الرسالة<br/>(نسخ التقرير الكامل للحافظة + تأكيد فوري)"]
```

### 3.1 طبقة FastAPI (`VegtablityApi`) — مجلد منفصل `VegtablityApi/app/errors/`
- **المسار الحالي محفوظ:** الاستمرار في إرجاع `"detail": "<الرسالة المفهومة>"` في كل استجابة خطأ حتى لا تتأثر أي شاشة قديمة (مع الإبقاء على `dict` أو `list` داخل `detail` دون كسرها إن كانت قادمة من Pydantic `422` أو بوابات الدفع).
- **بنية المجلد المنفصل (`VegtablityApi/app/errors/`):**
  - `VegtablityApi/app/errors/__init__.py`
  - `VegtablityApi/app/errors/error_models.py` (`ErrorCategory`, `ErrorMeta`)
  - `VegtablityApi/app/errors/error_translator.py` (تطوير ولف `clean_db_error_message` وإنتاج `build_error_response`)
  - إبقاء `app/core/db_errors.py` كواجهة توافق تستدعي المجلد الجديد.
- **الإضافة المتوافقة عكسياً في `app/main.py`:**
  - إضافة حقل `error_meta` اختياري داخل استجابة JSON للخطأ:
    ```json
    {
      "detail": "لا يمكن حذف هذا السجل لأنه مرتبط ببيانات أو عمليات أخرى في النظام.",
      "error_meta": {
        "category": "DatabaseSql",
        "code": "SQL_547",
        "sql_state": "23000",
        "endpoint": "/invoices/105/with-delivery",
        "raw_message": "[Microsoft][ODBC Driver 17 for SQL Server] The DELETE statement conflicted...",
        "hint": "تأكد من عدم ارتباط الفاتورة بحركات سداد أو ترحيل قبل تنفيذ العملية."
      }
    }
    ```
  - **ملاحظة أمنية:** إخفاء سلاسل الاتصال (`Connection String`) أو كلمات المرور أو التوكنات (`Bearer ...`) تلقائياً عبر Regex Scrubbing قبل إرسال `raw_message`.

---

### 3.2 طبقة تطبيق Flutter (`Vegtablity_App`) — مجلد منفصل `Vegtablity_App/lib/errors/`

تُجمع كافة كلاسات وواجهات النظام الجديد في مجلد مستقل **`lib/errors/`** لسهولة الوصول والصيانة:

- `lib/errors/app_error_model.dart` (`AppErrorCategory`, `AppErrorPayload`)
- `lib/errors/unified_error_translator.dart` (`UnifiedErrorTranslator`)
- `lib/errors/snap_message_service.dart` (`SnapMessageService` + `rootNavigatorKey`)
- `lib/errors/snap_message_overlay.dart` (`SnapMessageOverlay` العائم فوق كافة الشاشات والنوافذ)
- `lib/errors/error_details_dialog.dart` (`ErrorDetailsDialog` لعرض الرسالة الأصلية والتفاصيل)

تفاصيل الكلاسات:

1. **`lib/errors/app_error_model.dart`**
   - التعداد: `enum AppErrorCategory { databaseSql, apiEndpoint, networkTimeout, authorizationPermission, businessValidation, schemaOrConfig, deviceOrIO, unexpectedSystem }`
   - نموذج البيانات **`AppErrorPayload`**:
     - `category`: تصنيف الخطأ (`AppErrorCategory`)
     - `errorCode`: كود الخطأ إن وُجد (مثل `SQL 547` أو `HTTP 422`)
     - `titleAr` / `titleEn`: عنوان مختصر واضح
     - `friendlyMessage`: الرسالة المفهومة للمستخدم
     - `originalMessage`: الرسالة الأصلية الكاملة القادمة من الداتابيز أو السيرفر أو الـ Exception (بعد تعقيم أي أسرار/توكنات)
     - `actionHint`: نصيحة حل عملية للمستخدم (إن وجدت)
     - `source`: مصدر الخطأ (مثل `PUT /invoices/12/with-delivery` أو اسم الشاشة/العملية)
     - `timestamp`: وقت حدوث الخطأ
     - دالة `toClipboardReport({bool isArabic})`: تنسق تقريراً جاهزاً للإرسال للدعم الفني يضم: التصنيف + الكود + الوقت + الرسالة المفهومة + المصدر + النص الأصلي الكامل.

2. **`lib/errors/unified_error_translator.dart`**
   - الكلاس المستقل **`UnifiedErrorTranslator`**:
     - دالة رئيسية: `static AppErrorPayload translate(dynamic error, {String? prefix, String? operationSource, bool isArabic = true})`
     - آلية العمل:
       1. يستخرج من `DioException` (كود الحالة، المسار `requestOptions.path`، `response.data['detail']`، `error_meta['raw_message']`، أو `ValidationErrors`/`FieldsErrors`، أو الجسم الكامل للاستجابة).
       2. يفحص مؤشرات SQL/ODBC (`547`, `2627`, `515`, `1205`, `245`, `8115`, `229`, `2812`, `RAISERROR`, `تريجر`) ويُصنفها بدقة كـ `databaseSql` أو `schemaOrConfig` أو `authorizationPermission`، ويستدعي `DbErrorHelper.format` أو قواعد الترجمة لإنتاج `friendlyMessage` مع إبقاء النص الخام في `originalMessage`.
       3. يفحص أخطاء الشبكة والمهلة (`networkTimeout`)، وأخطاء البوابات/الخادم (`apiEndpoint`)، وأخطاء الأجهزة/الطابعة (`deviceOrIO`).
       4. في حالة وجود `StackTrace` أو رسالة Dart خام، يحتفظ بها في `originalMessage` لزر «عرض التفاصيل» دون إظهارها مباشرة للمستخدم في الواجهة الأولى.

3. **`lib/errors/error_details_dialog.dart`**
   - نافذة **`ErrorDetailsDialog`** لعرض التفاصيل التقنية عند الضغط على زر **«عرض التفاصيل»**:
     - رأس ملون بلون الفئة مع أيقونة التصنيف وشارة الكود (`SQL 547` / `HTTP 500`).
     - بطاقة **«الرسالة للمستخدم»** + تلميح الحل العملي (`actionHint`).
     - صندوق **«الرسالة التقنية الأصلية (Raw Error Details)»** بخلفية داكنة أنيقة (`#0F172A`) وخط `monospace` ومحاذاة `LTR` وقابل للتحديد (`SelectableText`) مع عرض المصدر (`Endpoint` / `Operation`) والطابع الزمني.
     - زر **«نسخ التقرير الكامل»** وزر **«إغلاق»**.

4. **`lib/errors/snap_message_overlay.dart` و`lib/errors/snap_message_service.dart`**
   - الكلاس **`SnapMessageService`**: يعرض الإشعار عبر طبقة `Overlay` عليا (`rootNavigatorKey.currentState?.overlay`) أو `rootScaffoldMessengerKey` بحيث يظهر حتى فوق النوافذ المنبثقة (`showDialog` / `showModalBottomSheet`):
     - يدعم: `showError(context, error, {prefix, operationSource})`, `showPayload(context, payload)`, `showSuccess(...)`, `showWarning(...)`.
     - **تصميم الـ SnapMessage العائم:**
       - شريط لوني جانبي بعرض `5px` بلون التصنيف.
       - سطر علوي يضم: شارة نوع الخطأ (`[قاعدة البيانات • SQL 547]`) + أيقونة + زر الإغلاق `✕`.
       - سطر وسطي يعرض: **الرسالة المفهومة للمستخدم** بخط واضح.
       - صف أزرار سفلي مدمج داخل الـ SnapMessage يضم زرَّين واضحين:
         1. **زر «عرض التفاصيل»** (أيقونة `Icons.article_outlined`): يفتح فوراً `ErrorDetailsDialog(payload)` ويغلق أو يوقف مؤقت الشريط.
         2. **زر «نسخ الرسالة»** (أيقونة `Icons.copy_all_rounded`): ينسخ `payload.toClipboardReport()` إلى الحافظة عبر `Clipboard.setData` ويبدّل نص الزر لحظياً إلى `تم النسخ ✓` لمدة ثانيتين.
       - مؤقت اختفاء تلقائي (`6–7 ثوانٍ` للأخطاء، مع إمكانية التثبيت إذا تفاعل المستخدم).

5. **نقطة الدمج الذري في Flutter:**
   - تمرير `navigatorKey: rootNavigatorKey` في `MaterialApp` داخل `lib/main.dart`.
   - تحديث `AppSnackBar.showError(...)` داخل `lib/core/utils/app_snackbar.dart` ليفوّض التنفيذ داخلياً إلى `SnapMessageService.showError(...)`.
   - تحديث `IntegrationErrorHandler.showError(...)` ليُنشئ `AppErrorPayload` ويستخدم `SnapMessageService.showPayload(...)` مع تمرير `endpoint` و`providerName` في `originalMessage`.
   - **النتيجة:** جميع الـ ~130 استدعاءً القائمة في التطبيق تتحول تلقائياً وبدون تعديل شاشة واحدة إلى النظام الجديد! (مع استبدال أي `ScaffoldMessenger.showSnackBar` مباشر للأخطاء تدريجياً في الشاشات الحساسة مثل `pos_screen` و`daily_invoices_screen`).

---

### 3.3 طبقة سطح المكتب WPF (`Vegtablity`) — مجلد منفصل `Vegtablity/Errors/`

تُجمع كافة ملفات وكلاسات النظام في مجلد مستقل **`Errors/`** (وتُسجل في `Vegtablity.vbproj`):

- `Errors/UnifiedErrorPayload.vb`
- `Errors/UnifiedErrorTranslator.vb`
- `Errors/SnapMessageService.vb`
- `Errors/SnapMessageHostControl.xaml` (+ `.xaml.vb`)
- `Errors/ErrorDetailsDialog.xaml` (+ `.xaml.vb`)

تفاصيل الكلاسات:

1. **`Errors/UnifiedErrorPayload.vb`**
   - `Public Enum UnifiedErrorCategory` (نفس الفئات الـ 8 المعتمدة).
   - `Public Enum SnapMessageSeverity` (`Success`, `Warning`, `[Error]`, `Info`).
   - الكلاس **`UnifiedErrorPayload`**: يحتوي على `Category`, `Severity`, `CategoryBadgeAr`, `TitleAr`, `FriendlyMessage`, `OriginalTechnicalMessage`, `HintAr`, `ErrorCode`, `SourceName`, `OccurredAt`، ودالة `BuildClipboardReport() As String`.

2. **`Errors/UnifiedErrorTranslator.vb`**
   - الكلاس المنفصل **`UnifiedErrorTranslator`**:
     - `Public Shared Function Translate(ex As Exception, Optional prefix As String = Nothing, Optional sourceName As String = Nothing) As UnifiedErrorPayload`
     - `Public Shared Function TranslateIntegration(info As IntegrationErrorInfo, Optional rawException As Exception = Nothing) As UnifiedErrorPayload`
     - آلية العمل:
       1. يستخرج `SqlException` كاملةً ويحفظ رقم الخطأ (`sqlEx.Number`) + `sqlEx.Procedure` + `sqlEx.LineNumber` + `sqlEx.Message` بالكامل في `OriginalTechnicalMessage` (بما فيها `InnerException` وتفاصيل `SqlErrorCollection`).
       2. يصنّف الخطأ بدقة إلى إحدى الفئات الثماني (`DatabaseSql`, `AuthorizationPermission`, `NetworkTimeout`, `SchemaOrConfig`, `BusinessValidation`, `ApiEndpoint`, `DeviceOrIO`, `UnexpectedSystem`).
       3. يستعين بترجمة `DatabaseErrorHelper` و`IntegrationErrorClassifier` (دون تكرار قواعد الترجيح) لإخراج `FriendlyMessage` + `HintAr`.
       4. يطبّق تعقيم الأسرار لإخفاء أي كلمة مرور أو Token في النص التقني الأصلي قبل عرضه أو نسخه، وحماية عمليات النسخ من قفل الحافظة (`COMException`).

3. **`Errors/SnapMessageService.vb`**
   - الكلاس المنفصل **`SnapMessageService`**:
     - الحدث الجديد: `Public Shared Event SnapRequested As Action(Of UnifiedErrorPayload)`
     - الدوال العامة: `ShowError(ex, prefix, sourceName)`, `ShowPayload(payload)`, `ShowSuccess(msg)`, `ShowWarning(msg)`.
     - **التكامل الذري مع الوضع الحالي:**
       - ربط `SnackbarService.ShowError(ex, prefix)` ليبني `UnifiedErrorPayload` عبر `UnifiedErrorTranslator.Translate` ويرسله إلى `SnapMessageService` عند وجود مشترك لـ `SnapRequested` (مع إبقاء `SnackbarRequested` متوافقاً عكسياً).
       - عند عدم توفر `DashboardWindow` (مثل نافذة `LoginWindow` أو `LicenseWindow`)، يُعرض حوار `ErrorDetailsDialog` أو نافذة خطأ حديثة تضم نفس زرَّي **«عرض التفاصيل»** و**«نسخ الرسالة»** بدلاً من `MessageBox` البسيط.

4. **مكوّن العرض والنافذة في XAML (`Errors/SnapMessageHostControl.xaml` + `Errors/ErrorDetailsDialog.xaml`):**
   - **`Errors/SnapMessageHostControl.xaml` (+ `.xaml.vb`):**
     - يُستضاف في `DashboardWindow.xaml` فوق المحتوى (`Panel.ZIndex="9999"`).
     - يحتوي على:
       - شريط لوني جانبي متغير حسب `UnifiedErrorCategory`.
       - شارة تصنيف الخطأ (`[قاعدة البيانات • SQL 547]`).
       - نص `FriendlyMessage` الواضح مع دعم التوجيه `FlowDirection="RightToLeft"`.
       - **الزر 1 (`BtnShowDetails`):** «عرض التفاصيل» — يوقف المؤقت ويفتح `ErrorDetailsDialog` بمحاذاة `Window.GetWindow(Me)`.
       - **الزر 2 (`BtnCopyError`):** «نسخ الرسالة» — ينفذ نسخ `payload.BuildClipboardReport()` بأمان (`Clipboard` retry/catch) مع تبديل نص الزر مؤقتاً إلى `✓ تم النسخ`.
       - زر إغلاق `✕` + إيقاف المؤقت تلقائياً عند `MouseEnter` واستئنافه عند `MouseLeave`.
   - **`Errors/ErrorDetailsDialog.xaml` (+ `.xaml.vb`):**
     - نافذة حديثة تعرض بطاقة الفئة + الكود + الوقت + المصدر + الرسالة المفهومة + صندوق `TextBox` للقراءة فقط (`Consolas`, `LTR`) يحتوي على `OriginalTechnicalMessage` كاملة + زر **«نسخ التقرير الكامل»** و**«إغلاق»**.

---

## 4. التصميم التقني المقترح لشكل الـ SnapMessage (UI Wireframe)

```text
╔═══════════════════════════════════════════════════════════════════════════════╗
║ ┃ 🗄️ [قاعدة البيانات • SQL 547]                                         [ ✕ ] ║
║ ┃ لا يمكن حذف هذا السجل لأنه مرتبط ببيانات أو عمليات أخرى في النظام.          ║
║ ┃                                                                             ║
║ ┃   [ 🔍 عرض التفاصيل ]    [ 📋 نسخ الرسالة ]                                 ║
╚═══════════════════════════════════════════════════════════════════════════════╝
  ^
  └── شريط لوني جانبي (Accent Border) يتغيّر حسب نوع الخطأ (برتقالي DB / أحمر API / أزرق شبكة / بنفسجي صلاحيات...)
```

---

## 5. خارطة التنفيذ المرحلية والربط الذري (Atomic Execution Phases)

| المرحلة | المخرجات والتعديلات | معيار التحقق (Verification) |
| :--- | :--- | :--- |
| **المرحلة 1:<br>FastAPI Error Meta** | تحديث `app/core/db_errors.py` و`app/main.py` لإرفاق `error_meta` اختيارياً (بجانب `detail`) مع تعقيم الأسرار وحفظ رقم SQL والـ `Endpoint`. | فحص `py_compile` + اختبار استجابات `400/403/500/503` والتأكد من بقاء `detail` متوافقاً مع كل الطلبات السابقة. |
| **المرحلة 2:<br>نواة الأخطاء في Flutter** | إنشاء الملفات داخل المجلد المستقل `lib/errors/` (`app_error_model.dart`, `unified_error_translator.dart`, `error_details_dialog.dart`, `snap_message_overlay.dart`, `snap_message_service.dart`). | التحقق عبر `flutter analyze` وخلوها من أي أخطاء أو تحذيرات، مع اختبار ترجمة أخطاء `DioException` + SQL + `SocketException`. |
| **المرحلة 3:<br>الدمج الذري في Flutter** | ربط `main.dart` (`rootNavigatorKey`) وتفويض `AppSnackBar.showError` و`IntegrationErrorHandler.showError` إلى `SnapMessageService`. | اختبار ظهور الـ SnapMessage بزرَّي «عرض التفاصيل» و«نسخ الرسالة» في `POS` و`الفواتير اليومية` و`بوابات الدفع`. |
| **المرحلة 4:<br>نواة الأخطاء والواجهة في WPF** | إنشاء الملفات داخل المجلد المستقل `Errors/` (`UnifiedErrorPayload.vb`, `UnifiedErrorTranslator.vb`, `SnapMessageService.vb`, `SnapMessageHostControl.xaml`, `ErrorDetailsDialog.xaml`) وتسجيلها في `Vegtablity.vbproj`. | بناء المشروع بـ `MSBuild` بدون أخطاء، واختبار تفاعل أزرار التفاصيل والنسخ وإيقاف المؤقت بالماوس. |
| **المرحلة 5:<br>الدمج الذري في WPF والاعتماد** | ربط `SnackbarService.ShowError` بـ `SnapMessageService`، وتضمين `SnapMessageHostControl` في `DashboardWindow.xaml`، وتوجيه `IntegrationSettingsViewModel` إليها. | اختبار أخطاء SQL الحقيقية (مثل `547`, `50001+`, `1205`) وأخطاء API/Gateways والتحقق من دقة التمييز اللوني والنسخ. |

---

## 6. قواعد الالتزام المعماري المعتمدة
1. **عدم تكرار المنطق (`DRY`):** استغلال قواعد الترجمة في `DatabaseErrorHelper` و`DbErrorHelper` و`IntegrationErrorClassifier` وإعادة استخدامها داخل المحوّل الموحد دون نسخ الشروط البرمجية.
2. **صفر تعديلات كاسرة (`Zero Breaking Changes`):** إبقاء التواقيع القديمة (`SnackbarService.ShowError` و`AppSnackBar.showError` و`{"detail": "..."}`) تعمل بنفس الاستدعاءات مع ترقيتها من الداخل فوراً.
3. **أمان التفاصيل التقنية:** تطبيق تعقيم تلقائي للنصوص الأصلية (`Bearer Token`, `Password`, `SecretKey`, `ConnectionString`) قبل عرضها في نافذة التفاصيل أو نسخها إلى الحافظة.
4. **مرونة `SQLVegtablity.sql`:** لا يتطلب هذا النظام تعديلاً على جداول قاعدة البيانات في مرحلته الأولى، مع إمكانية إضافة جدول سجل أخطاء مستقبلي داخل `SQLVegtablity.sql` لاحقاً إذا رُغب بأرشفة الأخطاء على الخادم.

---

## 7. تحليل الأثر والمخاطر المحتملة قبل البدء (Pre-Implementation Impact Analysis)

بناءً على فحص الكود الفعلي في المشاريع الثلاثة: **لا توجد تغييرات كاسرة في الواجهات أو المسارات القائمة**، مع ضرورة الانتباه للنقاط التالية أثناء الدمج لضمان صفر تأثيرات جانبية:

| المشروع | هل سيتأثر شيء حالي سلباً؟ | الاحتياط الواجب اتخاذه عند التنفيذ |
| :--- | :--- | :--- |
| **FastAPI (`VegtablityApi`)** | **لا** — بشرط الحفاظ على الحقل `detail`. | في `app/main.py` قد يكون `exc.detail` أحياناً `dict` أو `list` (مثل أخطاء التحقق Pydantic `422` أو رد JSON من بوابة الدفع في `routes/integrations.py`)؛ لذا يجب إبقاء `detail` كما هو وإضافة `error_meta` كحقل جانبي فقط حتى لا تتأثر أي شاشة تقرأ `response.data['detail']`. |
| **WPF (`Vegtablity`)** | **لا** — بشرط بقاء `GlobalSnackbarBorder` و`SnackbarService.SnackbarRequested` في `DashboardWindow` حتى اكتمال النقل. | 1. تسجيل جميع الملفات الجديدة في `Vegtablity.vbproj` يدوياً (لأن المشروع بصيغة `.NET Framework` القديمة وليس SDK-style).<br>2. عند إغلاق/فتح `DashboardWindow` يجب استبدال أو ربط `GlobalSnackbarBorder` دون حذف أسماء عناصر قد تكون مستدعاة داخل `DashboardWindow.xaml.vb`.<br>3. دالة النسخ `Clipboard.SetText` في Windows قد ترمي `COMException` إذا كانت الحافظة مقفولة مؤقتاً (مثل عبر Remote Desktop)؛ لذا يجب تغليفها بـ `Try...Catch` وإعادة محاولة قصيرة (`Clipboard.SetDataObject(..., False)`).<br>4. النوافذ خارج `DashboardWindow` (مثل `LoginWindow` أو نوافذ `Window` الفرعية) ستعمل بشكل أفضل عبر `Fallback` يعرض `ErrorDetailsDialog` بدل `MessageBox` الجامد. |
| **Flutter (`Vegtablity_App`)** | **لا** — بشرط دعم `Overlay` فوق النوافذ المنبثقة. | 1. إضافة `navigatorKey: rootNavigatorKey` في `MaterialApp` داخل `lib/main.dart` ضروري لأن `ScaffoldMessenger.showSnackBar` يظهر **خلف** `showDialog` و`showModalBottomSheet` عند فتحها، بينما `Overlay` عبر `rootNavigatorKey` يظهر فوقها بوضوح.<br>2. التوقيع الحالي `AppSnackBar.showError` و`IntegrationErrorHandler.showError` يظل كما هو فلا يتطلب تعديل الـ ~130 موضعاً فوراً.<br>3. داخل `PosProvider` وغيرها من الشاشات التي لا تزال تعرض `_errorMessage` نصياً أو تستدعي `ScaffoldMessenger.showSnackBar` مباشرةً، لن تتعطل ولكنها ستحتاج تحويلاً اختيارياً تدريجياً إلى `SnapMessageService` لتظهر لها أزرار التفاصيل والنسخ. |
| **SQL (`SQLVegtablity.sql`)** | **لا** | لا يتطلب هذا النظام أي تعديل على الجداول أو الإجراءات المخزنة القائمة. |
