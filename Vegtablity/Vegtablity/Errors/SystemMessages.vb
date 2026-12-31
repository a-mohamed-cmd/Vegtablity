Imports System

Namespace Errors

    ''' <summary>
    ''' المستودع المركزي لجميع رسائل النظام في تطبيق WPF لسهولة تعديلها وصيانتها من مكان واحد.
    ''' </summary>
    Public NotInheritable Class SystemMessages
        Private Sub New()
        End Sub

        Public NotInheritable Class Common
            Public Const DefaultSuccessTitle As String = "تم بنجاح"
            Public Const DefaultWarningTitle As String = "تنبيه"
            Public Const DefaultInfoTitle As String = "معلومة"
            Public Const DefaultErrorTitle As String = "حدث خطأ غير متوقع"
            Public Const DefaultConfirmTitle As String = "تأكيد العملية"
            Public Const InsufficientPermissionsTitle As String = "صلاحيات غير كافية"
            Public Const LoadErrorTitle As String = "خطأ في التحميل"

            Public Const BtnConfirmYes As String = "✓ نعم، تأكيد"
            Public Const BtnCancel As String = "✕ إلغاء"
            Public Const BtnReview As String = "مراجعة"
            Public Const BtnBack As String = "تراجع"
            Public Const BtnCopyMessage As String = "📋 نسخ الرسالة"
            Public Const BtnCopied As String = "✓ تم النسخ"
        End Class

        Public NotInheritable Class Translator
            Public Const DbBadgeAr As String = "قاعدة البيانات"
            Public Const DbTitleAr As String = "تعذر تنفيذ عملية قاعدة البيانات"
            Public Const DbHintAr As String = "راجع البيانات المرتبطة وتأكد من عدم وجود تكرار أو قيود مرجعية."

            Public Const ApiBadgeAr As String = "نقطة اتصال API"
            Public Const ApiTitleAr As String = "رفض أو خطأ من الخادم / البوابة"
            Public Const ApiHintAr As String = "راجع استجابة الخادم أو إعدادات الربط وأعد المحاولة."

            Public Const NetBadgeAr As String = "الشبكة والاتصال"
            Public Const NetTitleAr As String = "مشكلة اتصال أو انتهاء المهلة"
            Public Const NetHintAr As String = "تأكد من الشبكة وتوافر خادم قاعدة البيانات والإنترنت."

            Public Const AuthBadgeAr As String = "الصلاحيات والمصادقة"
            Public Const AuthTitleAr As String = "صلاحيات غير كافية أو رفض وصول"
            Public Const AuthHintAr As String = "تأكد من صلاحيات المستخدم أو صحة التوكن."

            Public Const BizBadgeAr As String = "قواعد العمل والتحقق"
            Public Const BizTitleAr As String = "تنبيه قواعد البيانات والعمل"
            Public Const BizHintAr As String = "راجع القيم المدخلة وشروط العملية قبل إعادة المحاولة."

            Public Const SchemaBadgeAr As String = "تهيئة وبنية النظام"
            Public Const SchemaTitleAr As String = "قاعدة البيانات بحاجة لتحديث السكربت"
            Public Const SchemaHintAr As String = "قم بتشغيل آخر تحديث من ملف SQLVegtablity.sql."

            Public Const IoBadgeAr As String = "الطابعة والملفات"
            Public Const IoTitleAr As String = "تعذر الوصول للطابعة أو الملف"
            Public Const IoHintAr As String = "تأكد من عدم فتح الملف في برنامج آخر ومن توصيل الطابعة."

            Public Const SysBadgeAr As String = "خطأ نظام"
            Public Const SysTitleAr As String = "حدث خطأ غير متوقع"
            Public Const SysHintAr As String = "انسخ التفاصيل التقنية وراجعها مع الدعم الفني."
        End Class

        Public NotInheritable Class SystemAndNavigation
            Public Const NoViewFormPermission As String = "عفواً، ليس لديك صلاحية لعرض هذه الشاشة."
            Public Const SystemMessageTitle As String = "رسالة نظام"
            Public Const AccessPermissionTitle As String = "صلاحيات الوصول"
            Public Const NoReceiptVoucherPermission As String = "عفواً، لا توجد لديك صلاحية لفتح سندات القبض."
            Public Const NoPaymentVoucherPermission As String = "عفواً، لا توجد لديك صلاحية لفتح سندات الصرف."
            Public Const DashboardLoadError As String = "تعذر تحميل بيانات لوحة المعلومات"
            Public Const UpdateDownloadFailed As String = "فشل تنزيل ملف التحديث. يرجى التحقق من اتصال الإنترنت والمحاولة لاحقاً."

            Public Const DbSelectSqlFirst As String = "الرجاء اختيار ملف SQL صحيح أولاً"
            Public Const DbExecuteTitle As String = "تأكيد التنفيذ"
            Public Const DbExecuteConfirmBtn As String = "نعم، تنفيذ السكربت"
            Public Const DbExecutingStatus As String = "جاري تطبيق التحديثات على قاعدة البيانات، يرجى الانتظار..."
            Public Const DbExecuteSuccess As String = "تم تنفيذ السكربت وتحديث قاعدة البيانات بنجاح! 🎉"

            Public Shared Function ConfirmExecuteDbScript(fileName As String) As String
                Return $"هل أنت متأكد من تنفيذ السكربت المسمى '{fileName}'؟" & vbCrLf & "هذا الإجراء قد يؤثر على هيكل البيانات ولا يمكن التراجع عنه بسهولة."
            End Function

            Public Const CancelledLoadError As String = "تعذر تحميل تفاصيل الفاتورة الملغاة"
            Public Const CancelledNoItemsPrint As String = "لا توجد أصناف في الفاتورة للطباعة."
            Public Const CancelledPrintError As String = "تعذر طباعة الفاتورة الملغاة"
            Public Const CancelledNoItemsExport As String = "لا توجد أصناف في الفاتورة لتصديرها."
            Public Const CancelledExportError As String = "تعذر تصدير الفاتورة الملغاة إلى PDF"
            Public Const ReportLoadError As String = "تعذر تحميل التقرير"

            Public Shared Function CancelledNotFound(invId As Integer) As String
                Return $"لم يتم العثور على سجل الفاتورة الملغاة رقم #{invId}."
            End Function
        End Class

        Public NotInheritable Class Invoices
            Public Const SalesAtLeastOneItemRequired As String = "يجب إضافة صنف واحد على الأقل (يحتوي على كود صنف) لحفظ الفاتورة."
            Public Const PurchaseAtLeastOneItemRequired As String = "يجب إضافة صنف واحد على الأقل لحفظ الفاتورة."
            Public Const OverStockDraftConfirm As String = "بعض الأصناف تتجاوز المخزون المتاح، هل تريد الحفظ كمسودة؟"
            Public Const OverStockTitle As String = "تحذير المخزون"
            Public Const OverStockDraftBtn As String = "نعم، حفظ كمسودة"
            Public Const SaveSuccess As String = "✅ تم حفظ الفاتورة بنجاح"
            Public Const SaveError As String = "تعذر حفظ الفاتورة"
            Public Const LoadSalesError As String = "خطأ أثناء تحميل الفاتورة"
            Public Const LoadPurchaseError As String = "تعذر تحميل فاتورة المشتريات"

            Public Const SelectGatewayFirst As String = "يرجى اختيار إحدى بوابات الدفع الإلكتروني المضافة في طريقة الدفع أولاً."
            Public Const SaveBeforePaymentLink As String = "يرجى حفظ الفاتورة أولاً قبل إصدار رابط الدفع الإلكتروني."
            Public Const OpenPaymentLinkError As String = "تعذر فتح نافذة رابط الدفع الإلكتروني"

            Public Const PostOverStockNotice As String = "⚠️ تنبيه: توجد أصناف تتجاوز المخزون المتاح، سيتم الترحيل مع الفارق"
            Public Const PostConfirmTitle As String = "تأكيد الترحيل"
            Public Const PostConfirmBtn As String = "نعم، ترحيل الآن"
            Public Const SalesPostConfirmMessage As String = "هل أنت متأكد من ترحيل فاتورة المبيعات؟ سيتم خصم المخزون وتوليد القيود بشكل نهائي."
            Public Const PurchasePostConfirmMessage As String = "هل أنت متأكد من ترحيل الفاتورة؟ لن يمكنك التعديل عليها أو حذفها بعد الترحيل، وسيتم تحديث المخزون وتوليد القيود المحاسبية الآلية."
            Public Const PostSuccess As String = "✅ تم ترحيل الفاتورة بنجاح"
            Public Const PostError As String = "تعذر ترحيل الفاتورة"

            Public Const UnpostConfirmTitle As String = "إلغاء الترحيل"
            Public Const UnpostConfirmBtn As String = "نعم، إلغاء الترحيل"
            Public Const SalesUnpostConfirmMessage As String = "تحذير: إلغاء الترحيل سيعكس جميع حركات المخزون ويحذف جميع القيود المحاسبية." & vbCrLf &
                                                              "ستعود الفاتورة لوضع مسودة حيث يمكنك تعديلها ثم إعادة الترحيل من جديد." & vbCrLf & vbCrLf &
                                                              "هل أنت متأكد؟"
            Public Const PurchaseUnpostConfirmMessage As String = "تحذير: إلغاء الترحيل سيعكس المخزون ويحذف القيود." & vbCrLf &
                                                                 "ستعود الفاتورة لوضع مسودة حيث يمكنك تعديلها ثم إعادة الترحيل." & vbCrLf & vbCrLf &
                                                                 "هل أنت متأكد؟"
            Public Const UnpostSuccess As String = "✅ تم إلغاء الترحيل — الفاتورة مفتوحة للتعديل"
            Public Const UnpostError As String = "تعذر إلغاء الترحيل"

            Public Const DeleteConfirmTitle As String = "تأكيد حذف الفاتورة"
            Public Const DeleteConfirmBtn As String = "نعم، حذف الفاتورة"
            Public Const DeleteSuccess As String = "✅ تم حذف الفاتورة بنجاح"
            Public Const DeleteError As String = "تعذر حذف الفاتورة"

            Public Const BeforeSaveWarningTitle As String = "تنبيه قبل حفظ الفاتورة"
            Public Const BeforeSaveContinueBtn As String = "نعم، استمرار وحفظ"

            Public Const ImportError As String = "خطأ أثناء الاستيراد"
            Public Const SaveBeforePrint As String = "⚠️ لا يمكن تحميل بيانات الطباعة، تأكد من حفظ الفاتورة أولاً"
            Public Const SaveBeforeExport As String = "⚠️ لا يمكن تحميل بيانات التصدير، تأكد من حفظ الفاتورة أولاً"
            Public Const PrintPrepError As String = "خطأ أثناء تحضير الطباعة"
            Public Const ExportPrepError As String = "خطأ أثناء تحضير التصدير"

            Public Const DashboardLoadError As String = "تعذر تحميل الفواتير"
            Public Const PaymentRecordedSuccess As String = "✅ تم تسجيل السداد بنجاح"
            Public Const PaymentRecordFailed As String = "❌ فشل تسجيل السداد"

            Public Shared Function SalesInvoiceNotFound(invId As Integer) As String
                Return $"عذراً، تعذر العثور على الفاتورة رقم {invId} أو بياناتها ناقصة."
            End Function

            Public Shared Function PurchaseInvoiceNotFound(invId As Integer) As String
                Return $"عذراً، تعذر العثور على فاتورة المشتريات رقم {invId} أو بياناتها ناقصة."
            End Function

            Public Shared Function ConfirmDeleteSalesInvoice(invId As Integer) As String
                Return $"هل أنت متأكد من حذف فاتورة المبيعات رقم #{invId} نهائياً؟"
            End Function

            Public Shared Function ConfirmDeletePurchaseInvoice(invId As Integer) As String
                Return $"هل أنت متأكد من حذف فاتورة المشتريات رقم #{invId} نهائياً؟"
            End Function

            Public Shared Function ConfirmDeleteDashboardInvoice(invId As Integer) As String
                Return $"هل أنت متأكد من حذف الفاتورة رقم #{invId} نهائياً؟"
            End Function

            Public Shared Function DashboardDeletedSuccess(invId As Integer) As String
                Return $"✅ تم حذف الفاتورة رقم #{invId} بنجاح"
            End Function

            Public Shared Function QuotePriceApplied(price As Decimal, productName As String) As String
                Return $"تم تطبيق سعر عرض خاص ({price:N3}) للصنف: {productName}"
            End Function

            Public Shared Function QuotePriceMissingFallback(productName As String) As String
                Return $"تنبيه: لا يوجد سعر مخصص في عروض الأسعار للصنف {productName}. تم إدراج السعر الافتراضي."
            End Function

            Public Shared Function SupplierQuotePriceMissing(productName As String) As String
                Return $"⚠️ الصنف [{productName}] غير موجود في عرض أسعار المورد — تم استخدام سعر الشراء الافتراضي"
            End Function

            Public Shared Function StockExceededNotice(productName As String, requestedQty As Decimal, availableQty As Decimal) As String
                Return $"⚠️ تنبيه: الكمية المطلوبة للصنف [{productName}] ({requestedQty:0.###}) تتجاوز الرصيد المتاح بالمخزن ({availableQty:0.###})."
            End Function
        End Class

        Public NotInheritable Class Quotes
            Public Const PaginationError As String = "خطأ في تحديث صفحات العرض"
            Public Const LoadDetailsError As String = "تعذر تحميل تفاصيل العرض"
            Public Const AtLeastOneSalesItem As String = "يجب إضافة صنف واحد على الأقل لحفظ عرض السعر."
            Public Const SalesQuoteSaved As String = "✅ تم حفظ عرض السعر بنجاح واعتماده للعميل!"
            Public Const SalesQuoteSaveError As String = "تعذر حفظ عرض السعر"
            Public Const EmptyImportFile As String = "لم يتم العثور على أي أصناف قابلة للاستيراد في الملف."

            Public Const AtLeastOnePurchaseItem As String = "يجب إضافة صنف واحد على الأقل"
            Public Const PurchaseQuoteSaved As String = "✅ تم حفظ عرض المشتريات بنجاح واعتماده!"
            Public Const PurchaseQuoteSaveTitle As String = "حفظ عرض المشتريات"
            Public Const PurchaseQuoteSaveError As String = "خطأ في الحفظ"

            Public Shared Function ItemAlreadyExists(productName As String) As String
                Return $"⚠️ الصنف ({productName}) مضاف بالفعل في جدول العرض"
            End Function

            Public Shared Function ItemAdded(productName As String) As String
                Return $"✅ تمت إضافة الصنف: {productName}"
            End Function

            Public Shared Function BarcodeNotFound(code As String) As String
                Return $"❌ لم يُعثر على صنف بهذا الكود: {code}"
            End Function

            Public Shared Function PurchaseBarcodeAdded(productName As String) As String
                Return $"✅ تمت إضافة: {productName}"
            End Function

            Public Shared Function PurchaseBarcodeNotFound(code As String) As String
                Return $"❌ لم يتم العثور على الصنف: {code}"
            End Function

            Public Shared Function ImportedCountSuccess(count As Integer) As String
                Return $"✅ تم استيراد {count} صنف بنجاح!"
            End Function
        End Class

        Public NotInheritable Class Vouchers
            Public Const PartnerNameRequired As String = "يرجى إدخال اسم المستلم / الشريك."
            Public Const SaveNewPartnerError As String = "تعذر حفظ الشريك الجديد"
            Public Const NoAddReceiptPerm As String = "ليس لديك صلاحية لإضافة سند قبض جديد."
            Public Const NoEditReceiptPerm As String = "ليس لديك صلاحية لتعديل سند القبض."
            Public Const ReceiptAddedSuccess As String = "تم إضافة سند القبض بنجاح. ✅"
            Public Const ReceiptUpdatedSuccess As String = "تم تحديث سند القبض بنجاح. ✅"
            Public Const SaveReceiptError As String = "تعذر حفظ سند القبض"
            Public Const DeleteReceiptError As String = "تعذر حذف سند القبض"
            Public Const PostReceiptError As String = "تعذر ترحيل سند القبض"
            Public Const ReceiptUnpostedSuccess As String = "تم إلغاء ترحيل سند القبض وحذف قيوده بنجاح. ✅"
            Public Const UnpostReceiptError As String = "تعذر إلغاء ترحيل سند القبض"
            Public Const PrintReceiptError As String = "تعذر طباعة سند القبض"

            Public Const NoAddPaymentPerm As String = "ليس لديك صلاحية لإضافة سند صرف جديد."
            Public Const NoEditPaymentPerm As String = "ليس لديك صلاحية لتعديل سند الصرف."
            Public Const PaymentAddedSuccess As String = "تم إضافة سند الصرف بنجاح. ✅"
            Public Const PaymentUpdatedSuccess As String = "تم تحديث سند الصرف بنجاح. ✅"
            Public Const SavePaymentError As String = "تعذر حفظ سند الصرف"
            Public Const DeletePaymentError As String = "تعذر حذف سند الصرف"
            Public Const PostPaymentError As String = "تعذر ترحيل سند الصرف"
            Public Const PaymentUnpostedSuccess As String = "تم إلغاء ترحيل سند الصرف وحذف قيوده بنجاح. ✅"
            Public Const UnpostPaymentError As String = "تعذر إلغاء ترحيل سند الصرف"
            Public Const PrintPaymentError As String = "تعذر طباعة سند الصرف"

            Public Const DeletedSuccess As String = "تم حذف السند. ✅"
            Public Const PostedSuccess As String = "تم ترحيل السند وإنشاء القيد بنجاح. ✅"

            Public Const ConfirmDeleteTitle As String = "تأكيد الحذف"
            Public Const ConfirmDeleteMessage As String = "هل أنت متأكد من حذف هذا السند؟"
            Public Const ConfirmPostTitle As String = "تأكيد الترحيل"
            Public Const ConfirmPostBtn As String = "نعم، ترحيل"
            Public Const ConfirmPostMessage As String = "هل أنت متأكد من ترحيل هذا السند؟" & vbCrLf & "سيتم إنشاء قيد محاسبي تلقائياً."
            Public Const ConfirmUnpostTitle As String = "تأكيد إلغاء الترحيل"
            Public Const ConfirmUnpostBtn As String = "نعم، إلغاء الترحيل"
            Public Const ConfirmUnpostReceiptMessage As String = "هل أنت متأكد من إلغاء ترحيل سند القبض هذا؟ سيتم حذف القيود المحاسبية المرتبطة به من الدفتر العام وإرجاع السند كغير مرحّل."
            Public Const ConfirmUnpostPaymentMessage As String = "هل أنت متأكد من إلغاء ترحيل سند الصرف هذا؟ سيتم حذف القيود المحاسبية المرتبطة به من الدفتر العام وإرجاع السند كغير مرحّل."
        End Class

        Public NotInheritable Class Inventory
            Public Const LoadLookupsError As String = "تعذر تحميل البيانات المرجعية"
            Public Const LoadProductsError As String = "تعذر تحميل الأصناف"
            Public Const SearchProductsError As String = "تعذر البحث في الأصناف"
            Public Const FetchProductsError As String = "تعذر جلب بيانات الأصناف"
            Public Const NoAddPermission As String = "ليس لديك صلاحية لإضافة صنف جديد."
            Public Const NoEditPermission As String = "ليس لديك صلاحية لتعديل هذا الصنف."
            Public Const ProductAddedSuccess As String = "تم إضافة الصنف بنجاح. ✅"
            Public Const ProductUpdatedSuccess As String = "تم تحديث الصنف بنجاح. ✅"
            Public Const SaveProductError As String = "تعذر حفظ بيانات الصنف"
            Public Const ConfirmDeactivateTitle As String = "تأكيد التعطيل"
            Public Const ConfirmDeactivateProduct As String = "هل أنت متأكد من تعطيل هذا الصنف؟"
            Public Const ProductDeactivatedSuccess As String = "تم تعطيل الصنف. ✅"
            Public Const DeactivateProductError As String = "تعذر تعطيل الصنف"

            Public Const CardLoadError As String = "تعذر تحميل بيانات بطاقة الصنف"
            Public Const CardMovementError As String = "تعذر تحميل حركة الصنف"
            Public Const QuickEditNameRequired As String = "الرجاء إدخال اسم الصنف"
            Public Const CardSaveSuccess As String = "تم حفظ التعديلات بنجاح"
            Public Const CardSaveError As String = "تعذر حفظ التعديلات"
        End Class

        Public NotInheritable Class StockTake
            Public Const LoadHistoryError As String = "تعذر تحميل سجل الجرد"
            Public Const DraftSavedSuccess As String = "✅ تم حفظ مسودة الجرد بنجاح"
            Public Const SaveError As String = "تعذر حفظ الجرد"
            Public Const ConfirmApproveTitle As String = "تأكيد الاعتماد"
            Public Const ConfirmApproveBtn As String = "نعم، اعتماد الجرد"
            Public Const ConfirmApproveMessage As String = "هل أنت متأكد من اعتماد الجرد وتعديل الكميات في النظام لتطابق الكميات الفعلية؟ لا يمكن التراجع عن هذه العملية."
            Public Const ApprovedSuccess As String = "✅ تم اعتماد الجرد وتعديل الكميات بنجاح"
            Public Const ApproveError As String = "تعذر اعتماد الجرد"
            Public Const TemplateCreatedSuccess As String = "✅ تم إنشاء القالب — افتحه وأدخل البيانات ثم استورد"
            Public Const TemplateError As String = "تعذر إنشاء القالب"
            Public Const SelectSavedDocFirst As String = "⚠️ اختر مستند جرد محفوظ من القائمة أولاً"
            Public Const PrintError As String = "تعذر طباعة سند الجرد"
            Public Const EmptyImportFile As String = "⚠️ الملف فارغ أو لا يحتوي على بيانات"
            Public Const ImportResultTitle As String = "نتيجة الاستيراد"
            Public Const ImportExcelError As String = "تعذر الاستيراد من Excel"

            Public Shared Function ImportPartialSummary(matchedCount As Integer) As String
                Return $"تم استيراد {matchedCount} صنف مع وجود أصناف لم يتم العثور عليها."
            End Function

            Public Shared Function ImportPartialDetails(unmatchedList As String) As String
                Return $"الأصناف غير الموجودة:{vbCrLf}{unmatchedList}"
            End Function
        End Class

        Public NotInheritable Class Wastage
            Public Const LoadHistoryError As String = "تعذر تحميل سجل التوالف"
            Public Const ProductFetchError As String = "خطأ أثناء جلب بيانات الصنف"
            Public Const SavedSuccess As String = "تم حفظ سجل الهالك بنجاح"
            Public Const OperationFailed As String = "تعذر تنفيذ العملية"
            Public Const ConfirmPostTitle As String = "تأكيد الاعتماد"
            Public Const ConfirmPostBtn As String = "نعم، اعتماد وخصم"
            Public Const ConfirmPostMessage As String = "هل أنت متأكد من اعتماد هذا الهالك وخصم الكميات من المخزون؟ لا يمكن التراجع عن هذه العملية."
            Public Const PostedSuccess As String = "تم الاعتماد وخصم الكميات بنجاح"
            Public Const ConfirmUnpostTitle As String = "تأكيد إلغاء الترحيل"
            Public Const ConfirmUnpostBtn As String = "نعم، إلغاء الترحيل"
            Public Const ConfirmUnpostMessage As String = "هل أنت متأكد من إلغاء ترحيل هذا الهالك؟ سيتم إعادة الكميات للمخزون وحذف القيد المحاسبي."
            Public Const UnpostedSuccess As String = "✅ تم إلغاء الترحيل — الرصيد أُعيد وحُذف القيد"
            Public Const SaveBeforePrint As String = "⚠️ احفظ المستند أولاً قبل الطباعة"
            Public Const PrintError As String = "خطأ أثناء الطباعة"
            Public Const EmptyImportFile As String = "⚠️ الملف فارغ أو لا يحتوي على بيانات"
            Public Const ImportResultTitle As String = "نتيجة الاستيراد"
            Public Const ImportExcelError As String = "تعذر الاستيراد من Excel"
            Public Const TemplateCreatedSuccess As String = "✅ تم إنشاء القالب — افتحه وأدخل البيانات ثم استورد"
            Public Const TemplateError As String = "تعذر إنشاء القالب"

            Public Shared Function QuantityExceedsAvailable(qty As Decimal, availableQty As Decimal, productName As String) As String
                Return $"⚠️ تنبيه: الكمية المدخلة ({qty}) تتجاوز الرصيد المتاح ({availableQty}) للصنف: {productName}"
            End Function
        End Class

        Public NotInheritable Class Recipe
            Public Const LoadAllError As String = "تعذر تحميل بيانات الأصناف والوصفات"
            Public Const FetchListError As String = "تعذر جلب الوصفات"
            Public Const FetchDetailsError As String = "تعذر جلب تفاصيل الوصفة"
            Public Const SelectProductForSave As String = "يرجى اختيار المنتج المصنع المراد حفظ وصفته"
            Public Const SelectRawMaterial As String = "يرجى إضافة مادة خام واحدة على الأقل في الوصفة"
            Public Const SavedSuccess As String = "✅ تم حفظ الوصفة وتحديث أسعار تكلفة المخزون بنجاح 👌"
            Public Const SaveTitle As String = "حفظ الوصفة"
            Public Const SaveError As String = "تعذر حفظ الوصفة"
            Public Const SelectToDelete As String = "يرجى اختيار وصفة لحذفها"
            Public Const ConfirmDeleteTitle As String = "تأكيد الحذف"
            Public Const ConfirmDeleteMessage As String = "هل أنت متأكد من حذف هذه الوصفة؟"
            Public Const DeletedSuccess As String = "تم حذف الوصفة بنجاح"
            Public Const DeleteError As String = "تعذر حذف الوصفة"
            Public Const SelectProductBeforeExport As String = "يرجى اختيار صنف لعرض وصفته قبل التصدير"
            Public Const ExportPdfError As String = "تعذر تصدير الوصفة إلى PDF"
            Public Const ExportExcelError As String = "تعذر تصدير الوصفة إلى Excel"
        End Class

        Public NotInheritable Class Accounting
            Public Const NoAddPermission As String = "ليس لديك صلاحية لإضافة حساب جديد."
            Public Const NoEditPermission As String = "ليس لديك صلاحية لتعديل هذا الحساب."
            Public Const ConfirmSaveTitle As String = "تأكيد التعديل"
            Public Const AccountAddedSuccess As String = "تم إضافة الحساب بنجاح. ✅"
            Public Const AccountUpdatedSuccess As String = "تم تحديث الحساب بنجاح. ✅"
            Public Const SaveAccountError As String = "تعذر حفظ الحساب"
            Public Const CannotDeleteParentAccount As String = "لا يمكن حذف حساب رئيسي يحتوي على حسابات فرعية تابعة له. يرجى حذف الحسابات الفرعية أولاً."
            Public Const ConfirmDeleteTitle As String = "تأكيد الحذف"
            Public Const AccountDeletedSuccess As String = "تم حذف الحساب بنجاح. ✅"
            Public Const DeleteAccountError As String = "تعذر حذف الحساب"

            Public Shared Function ConfirmSaveAccount(accountName As String) As String
                Return "هل أنت متأكد من حفظ التعديلات على حساب: " & accountName & "؟"
            End Function

            Public Shared Function ConfirmDeleteAccount(accountName As String) As String
                Return "هل أنت متأكد من حذف الحساب: " & accountName & "؟" & vbCrLf & "ملاحظة: لا يمكن حذف حساب عليه قيود محاسبية مسجلة."
            End Function

            Public Const JournalBalanceTitle As String = "خطأ في الاتزان"
            Public Const JournalZeroValue As String = "لا يمكن حفظ قيد بقيمة صفر."
            Public Const JournalMissingAccountTitle As String = "بيانات ناقصة"
            Public Const JournalMissingAccounts As String = "يجب اختيار حساب لجميع الأسطر الموجودة في القيد."
            Public Const JournalMinTwoRows As String = "يجب أن يحتوي القيد على سطرين على الأقل (مدين ودائن)."
            Public Const JournalSavedSuccess As String = "تم حفظ القيد بنجاح"
            Public Const JournalSaveError As String = "تعذر حفظ القيد"
            Public Const JournalPostTitle As String = "تأكيد الترحيل"
            Public Const JournalPostBtn As String = "نعم، ترحيل"
            Public Const ConfirmPostJournal As String = "هل أنت متأكد من ترحيل القيد؟ لا يمكن التعديل بعد الترحيل"
            Public Const JournalPostedSuccess As String = "تم ترحيل القيد بنجاح"
            Public Const JournalPostError As String = "تعذر ترحيل القيد"
            Public Const JournalUnpostTitle As String = "تأكيد إلغاء الترحيل"
            Public Const JournalUnpostBtn As String = "نعم، إلغاء الترحيل"
            Public Const ConfirmUnpostJournal As String = "هل أنت متأكد من إلغاء ترحيل هذا القيد؟ سيتم حذف القيود المرتبطة من الدفتر العام وإرجاع القيد كغير مرحّل."
            Public Const JournalUnpostedSuccess As String = "تم إلغاء ترحيل القيد وحذف مفرداته من الدفتر العام بنجاح"
            Public Const JournalUnpostError As String = "تعذر إلغاء ترحيل القيد"
            Public Const NothingToPrint As String = "لا توجد بيانات للطباعة."
            Public Const PrintError As String = "خطأ أثناء الطباعة"
            Public Const NothingToExport As String = "لا توجد بيانات لتصديرها."
            Public Const ExportPdfError As String = "خطأ أثناء تصدير PDF"

            Public Shared Function JournalUnbalanced(differenceFormatted As String) As String
                Return "القيد غير متزن! يجب أن يتساوى إجمالي المدين مع إجمالي الدائن." & vbCrLf & differenceFormatted
            End Function

            Public Const YearEndConfirmTitle As String = "تأكيد الإقفال السنوي"
            Public Const YearEndConfirmBtn As String = "نعم، إقفال السنة"
            Public Const YearEndSuccessTitle As String = "نجاح عملية الإقفال"
            Public Const YearEndStatusDone As String = "تم إقفال السنة بنجاح."
            Public Const YearEndResultTitle As String = "نتيجة الإقفال"
            Public Const YearEndError As String = "تعذر إتمام عملية الإقفال"

            Public Shared Function ConfirmYearEndClose(closingDate As Date) As String
                Return "تحذير: هذه العملية ستقوم بإقفال حسابات الإيرادات والمصروفات حتى تاريخ " & closingDate.ToString("yyyy/MM/dd") & " ولن يمكنك التراجع عن هذا السند! هل تريد الاستمرار؟"
            End Function

            Public Shared Function YearEndSuccessMessage(resultMsg As String, entryNo As Object, resultId As Integer) As String
                Return resultMsg & vbCrLf & "رقم القيد العام: " & CStr(entryNo) & vbCrLf & "رقم قيد الإقفال: " & resultId
            End Function
        End Class

        Public NotInheritable Class Partners
            Public Const NoAddCustomerPerm As String = "ليس لديك صلاحية لإضافة عميل جديد."
            Public Const NoEditCustomerPerm As String = "ليس لديك صلاحية لتعديل هذا العميل."
            Public Const CustomerAddedSuccess As String = "تم إضافة العميل بنجاح. ✅"
            Public Const CustomerUpdatedSuccess As String = "تم تحديث العميل بنجاح. ✅"
            Public Const SaveCustomerError As String = "تعذر حفظ بيانات العميل"
            Public Const ConfirmDeactivateCustomer As String = "هل أنت متأكد من تعطيل هذا العميل؟"
            Public Const CustomerDeactivatedSuccess As String = "تم تعطيل العميل. ✅"
            Public Const DeactivateCustomerError As String = "تعذر تعطيل العميل"

            Public Const NoAddSupplierPerm As String = "ليس لديك صلاحية لإضافة مورد جديد."
            Public Const NoEditSupplierPerm As String = "ليس لديك صلاحية لتعديل هذا المورد."
            Public Const SupplierAddedSuccess As String = "تم إضافة المورد بنجاح. ✅"
            Public Const SupplierUpdatedSuccess As String = "تم تحديث المورد بنجاح. ✅"
            Public Const SaveSupplierError As String = "تعذر حفظ بيانات المورد"
            Public Const ConfirmDeactivateSupplier As String = "هل أنت متأكد من تعطيل هذا المورد؟"
            Public Const SupplierDeactivatedSuccess As String = "تم تعطيل المورد. ✅"
            Public Const DeactivateSupplierError As String = "تعذر تعطيل المورد"
            Public Const ConfirmDeactivateTitle As String = "تأكيد التعطيل"
        End Class

        Public NotInheritable Class Settings
            Public Const LoadError As String = "تعذر تحميل الإعدادات"
            Public Const ConfirmDeactivateTitle As String = "تأكيد التعطيل"

            Public Const UnitAddedSuccess As String = "تم إضافة الوحدة. ✅"
            Public Const UnitUpdatedSuccess As String = "تم تحديث الوحدة. ✅"
            Public Const SaveUnitError As String = "تعذر حفظ الوحدة"
            Public Const ConfirmDeactivateUnit As String = "هل أنت متأكد من تعطيل هذه الوحدة؟"
            Public Const UnitDeactivatedSuccess As String = "تم تعطيل الوحدة. ✅"
            Public Const DeactivateUnitError As String = "تعذر تعطيل الوحدة"

            Public Const CategoryAddedSuccess As String = "تم إضافة التصنيف. ✅"
            Public Const CategoryUpdatedSuccess As String = "تم تحديث التصنيف. ✅"
            Public Const SaveCategoryError As String = "تعذر حفظ التصنيف"
            Public Const ConfirmDeactivateCategory As String = "هل أنت متأكد من تعطيل هذا التصنيف؟"
            Public Const CategoryDeactivatedSuccess As String = "تم تعطيل التصنيف. ✅"
            Public Const DeactivateCategoryError As String = "تعذر تعطيل التصنيف"

            Public Const WarehouseAddedSuccess As String = "تم إضافة المخزن. ✅"
            Public Const WarehouseUpdatedSuccess As String = "تم تحديث المخزن. ✅"
            Public Const SaveWarehouseError As String = "تعذر حفظ المخزن"
            Public Const ConfirmDeactivateWarehouse As String = "هل أنت متأكد من تعطيل هذا المخزن؟"
            Public Const WarehouseDeactivatedSuccess As String = "تم تعطيل المخزن. ✅"
            Public Const DeactivateWarehouseError As String = "تعذر تعطيل المخزن"

            Public Const CompanySettingsSaved As String = "تم حفظ الإعدادات بنجاح"
            Public Const CompanySettingsError As String = "تعذر حفظ الإعدادات"
        End Class

        Public NotInheritable Class UsersAndRoles
            Public Const UserUpdatedSuccess As String = "تم تحديث المستخدم بنجاح. ✅"
            Public Const UserAddedSuccess As String = "تم إضافة المستخدم بنجاح. ✅"
            Public Const SaveUserError As String = "تعذر حفظ بيانات المستخدم"
            Public Const ConfirmDeleteTitle As String = "تأكيد الحذف"
            Public Const ConfirmDeleteUser As String = "هل أنت متأكد من حذف هذا المستخدم؟"
            Public Const UserDeletedSuccess As String = "تم حذف المستخدم. ✅"
            Public Const DeleteUserError As String = "تعذر حذف المستخدم"

            Public Const RoleUpdatedSuccess As String = "تم تحديث الدور. ✅"
            Public Const RoleAddedSuccess As String = "تم إضافة الدور. ✅"
            Public Const SaveRoleError As String = "تعذر حفظ الدور"
            Public Const CannotDeleteAdminRole As String = "لا يمكن حذف دور المسؤول."
            Public Const ConfirmDeleteRole As String = "هل أنت متأكد من حذف هذا الدور وجميع صلاحياته؟"
            Public Const RoleDeletedSuccess As String = "تم حذف الدور. ✅"
            Public Const DeleteRoleError As String = "تعذر حذف الدور"

            Public Const AllPermissionsSelected As String = "تم تحديد جميع الصلاحيات. يرجى الحفظ."
            Public Const SelectRoleFirst As String = "يرجى اختيار الدور أولاً."
            Public Const PermissionsSavedSuccess As String = "تم حفظ الصلاحيات بنجاح. ✅"
            Public Const SavePermissionsError As String = "تعذر حفظ الصلاحيات"
        End Class

        Public NotInheritable Class HR
            Public Const AlertsScanError As String = "تعذر فحص تنبيهات الوثائق"
            Public Const AlertTerminatedTitle As String = "موظف منتهي الخدمة"
            Public Const AlertCopiedTitle As String = "إشعار وتذكير"
            Public Const AlertWhatsappError As String = "خطأ أثناء تجهيز إشعار واتساب"

            Public Shared Function AlertEmployeeTerminated(empName As String) As String
                Return $"الموظف '{empName}' تم إنهاء خدماته؛ ولا يتطلب إرسال إشعار تجديد وثائق له."
            End Function

            Public Shared Function AlertCopiedSuccess(empName As String) As String
                Return $"تم نسخ رسالة التذكير للموظف '{empName}' إلى الحافظة بنجاح."
            End Function

            Public Const AttendanceLoadError As String = "تعذر جلب سجل الحضور"
            Public Const AttendanceSaveAllSuccess As String = "💾 تم حفظ وتحديث سجل الحضور والغياب وساعات الإضافي بنجاح 👌"
            Public Const AttendanceSaveError As String = "تعذر حفظ الحضور"
            Public Const AttendanceMarkAllPresentSuccess As String = "⚡ تم تعيين جميع الموظفين حاضرين (8 ساعات عمل) بنجاح"

            Public Shared Function AttendanceSavedOneSuccess(empName As String) As String
                Return $"💾 تم حفظ وتعديل حضور الموظف {empName} بنجاح!"
            End Function

            Public Const EmpLoadError As String = "تعذر تحميل بيانات الموظفين"
            Public Const EmpDetailsError As String = "تعذر جلب تفاصيل الموظف"
            Public Const EmpFullNameRequired As String = "يرجى إدخال اسم الموظف الكامل"
            Public Const EmpCodeRequired As String = "يرجى إدخال كود أو رقم الموظف"
            Public Const EmpSalaryNegative As String = "لا يمكن أن تكون قيمة الراتب الأساسي أقل من الصفر"
            Public Const EmpAllowanceNegative As String = "لا يمكن أن تكون قيمة أي من البدلات سالبة"
            Public Const EmpUpdatedSuccess As String = "💾 تم تعديل وحفظ بيانات الموظف بنجاح 👌"
            Public Const EmpAddedSuccess As String = "✅ تم إضافة الموظف الجديد وحفظ بياناته بنجاح 👌"
            Public Const EmpSaveError As String = "تعذر حفظ بيانات الموظف"
            Public Const EmpSelectToDelete As String = "يرجى اختيار موظف مسجل لحذفه"
            Public Const EmpDeletedSuccess As String = "🗑️ تم حذف بيانات الموظف بنجاح من قاعدة البيانات"
            Public Const EmpDeleteError As String = "تعذر حذف الموظف"
            Public Const EmpSelectForPrint As String = "يرجى اختيار موظف أولاً لطباعة نموذج المباشرة"

            Public Shared Function ConfirmDeleteEmployee(empName As String) As String
                Return $"هل أنت متأكد من حذف بيانات الموظف '{empName}' وكافة سجلاته وحقوله؟"
            End Function

            Public Const EosNewOpened As String = "➕ تم فتح نموذج تصفية نهاية خدمة جديد"
            Public Const EosLoadError As String = "تعذر جلب تصفيات نهاية الخدمة"
            Public Const EosSelectEmployee As String = "⚠️ يرجى اختيار الموظف أولاً"
            Public Const EosSaveError As String = "تعذر حفظ التصفية"
            Public Const EosSelectToPrint As String = "⚠️ يرجى اختيار تصفية لطباعتها"
            Public Const EosPrintError As String = "خطأ أثناء الطباعة"

            Public Shared Function EosSavedSuccess(empName As String) As String
                Return $"💾 تم حفظ واعتماد تصفية نهاية الخدمة للموظف ({empName}) بنجاح!"
            End Function

            Public Shared Function EosPrintingMessage(empName As String) As String
                Return $"🖨️ جاري طباعة مخالصة نهاية الخدمة للموظف ({empName})..."
            End Function

            Public Const LeaveLoadError As String = "تعذر جلب سجل الإجازات"
            Public Const LeaveNewCleared As String = "📄 تم تفريغ الحقول لإضافة سجل جديد"
            Public Const LeaveSelectEmployee As String = "يرجى اختيار الموظف أولاً"
            Public Const LeaveEndBeforeStart As String = "تاريخ انتهاء الإجازة يجب أن يكون بعد تاريخ البدء"
            Public Const LeaveNoEditPerm As String = "ليس لديك صلاحية لتعديل سجلات الإجازات"
            Public Const LeaveNoAddPerm As String = "ليس لديك صلاحية لإضافة إجازات جديدة"
            Public Const LeaveUpdatedSuccess As String = "💾 تم تعديل وحفظ مسودة طلب الإجازة بنجاح 👌"
            Public Const LeaveCreatedSuccess As String = "💾 تم حفظ مسودة طلب الإجازة بنجاح — يمكنك تعديلها أو اعتمادها نهائياً."
            Public Const LeaveSaveError As String = "تعذر حفظ الإجازة"
            Public Const LeaveApproveSuccess As String = "✅ تم اعتماد الإجازة نهائياً بنجاح، وأصبحت مفعّلة في الحضور والرواتب ولا يمكن تعديلها أو حذفها."
            Public Const LeaveApproveError As String = "تعذر اعتماد الإجازة"
            Public Const LeaveDeleteSuccess As String = "🗑️ تم حذف مسودة الإجازة بنجاح"
            Public Const LeaveDeleteError As String = "تعذر حذف مسودة الإجازة"
            Public Const LeaveAlreadyLocked As String = "تم اعتماد هذه الإجازة نهائياً ولا يمكن تعديلها أو حذفها (يُسمح فقط بتسجيل مباشرة العمل إن لم تُسجّل بعد)."
            Public Const LeaveSelectRecord As String = "يرجى اختيار سجل إجازة معتمدة أولاً لتسجيل مباشرة العمل"
            Public Const LeaveNoResumptionPerm As String = "ليس لديك صلاحية لتسجيل أو تعديل مباشرة العمل"
            Public Const LeaveResumptionNotApproved As String = "لا يمكن تسجيل مباشرة العمل إلا لإجازة معتمدة نهائياً"
            Public Const LeaveResumptionSuccess As String = "🏢 تم اعتماد مباشرة العمل وإغلاق الإجازة وتحديث حالة الموظف بنجاح 👌"
            Public Const LeaveResumptionError As String = "تعذر تسجيل المباشرة"
            Public Const LeaveSelectToPrint As String = "يرجى اختيار إجازة لطباعتها"
            Public Const LeaveSelectForCommencement As String = "يرجى اختيار إجازة لطباعة نموذج مباشرتها"

            Public Const PayrollLoadBatchesError As String = "تعذر جلب مسيرات الرواتب"
            Public Const PayrollLoadDetailsError As String = "تعذر جلب تفاصيل المسير"
            Public Const PayrollLockedTitle As String = "مسير رواتب معتمد ومقفل"
            Public Const PayrollGenerateError As String = "تعذر توليد مسير الرواتب"
            Public Const PayrollDetailLocked As String = "⚠️ مسير الرواتب معتمد ومقفل. يرجى إلغاء الاعتماد أولاً لإجراء أي تعديل."
            Public Const PayrollDetailSaveError As String = "تعذر حفظ التعديل"
            Public Const PayrollSelectBatchFirst As String = "⚠️ يرجى اختيار مسير أولاً"
            Public Const PayrollUnapproveTitle As String = "تأكيد إلغاء الاعتماد"
            Public Const PayrollUnapproveBtn As String = "نعم، إلغاء الاعتماد"
            Public Const PayrollUnapprovedSuccess As String = "🔓 تم إلغاء اعتماد مسير الرواتب وفتحه للتعديل بنجاح!"
            Public Const PayrollUnapproveError As String = "تعذر إلغاء اعتماد المسير"
            Public Const PayrollApproveTitle As String = "تأكيد الاعتماد النهائي"
            Public Const PayrollApproveBtn As String = "نعم، اعتماد وترحيل"
            Public Const PayrollApprovedSuccess As String = "✔ تم اعتماد مسير الرواتب وترحيل القيد المحاسبي بنجاح!"
            Public Const PayrollApproveError As String = "تعذر اعتماد المسير"
            Public Const PayrollSelectEmpSlip As String = "⚠️ يرجى اختيار موظف لطباعة قسيمة راتبه"
            Public Const PayrollNoDataToPrint As String = "⚠️ لا يوجد بيانات مسير حالية للطباعة"
            Public Const PayrollNoAddPerm As String = "⚠️ ليس لديك صلاحية توليد أو إعادة احتساب مسير الرواتب!"
            Public Const PayrollNoEditPerm As String = "⚠️ ليس لديك صلاحية تعديل أو حفظ أو اعتماد مسير الرواتب!"
            Public Const PayrollNoPrintPerm As String = "⚠️ ليس لديك صلاحية طباعة أو تصدير مسير الرواتب!"
            Public Const PayrollSaveAllNoChanges As String = "ℹ️ لا توجد تعديلات جديدة غير محفوظة في مسير الرواتب الحالي"
            Public Const PayrollSaveAllError As String = "تعذر حفظ تعديلات مسير الرواتب"
            Public Const PayrollUnsavedBeforeApproveTitle As String = "تعديلات غير محفوظة قبل الاعتماد"
            Public Const PayrollUnsavedBeforeApproveBtn As String = "نعم، حفظ الكل والمتابعة"
            Public Const PayrollAutoJournalMissingAccounts As String = "⚠️ عند تفعيل القيد المحاسبي التلقائي للرواتب يجب اختيار حسابات: الرواتب الأساسية، الإضافية، الرواتب المستحقة، وسلف الموظفين."

            Public Shared Function PayrollSaveAllSuccess(savedCount As Integer) As String
                Return $"💾 تم حفظ جميع تعديلات مسير الرواتب ({savedCount} موظف) بنجاح في قاعدة البيانات 👌"
            End Function

            Public Shared Function PayrollUnsavedBeforeApproveMsg(dirtyCount As Integer) As String
                Return $"توجد تعديلات غير محفوظة على ({dirtyCount}) موظف في المسير الحالي. هل تريد حفظ جميع التعديلات أولاً ثم المتابعة للاعتماد؟"
            End Function

            Public Shared Function PayrollGenerateLocked(monthNum As Integer, yearNum As Integer) As String
                Return $"لا يمكن توليد مسير رواتب جديد لشهر {monthNum:D2} / {yearNum} لأنه معتمد ومقفل! يجب إلغاء الاعتماد أولاً."
            End Function

            Public Shared Function PayrollLockedShort(monthNum As Integer, yearNum As Integer) As String
                Return $"مسير رواتب شهر {monthNum:D2} / {yearNum} معتمد ومقفل! يجب إلغاء الاعتماد أولاً."
            End Function

            Public Shared Function PayrollGeneratedSuccess(monthNum As Integer, yearNum As Integer) As String
                Return $"⚡ تم توليد واحتساب مسير رواتب شهر {monthNum:D2} / {yearNum} بمراعاة سجل الحضور والغياب والإجازات ومباشرة العمل بنجاح!"
            End Function

            Public Shared Function PayrollDetailSaved(empName As String, netSalary As Decimal) As String
                Return $"💾 تم حفظ تعديلات راتب ({empName}) والصافي: {netSalary:N3} 👌"
            End Function

            Public Shared Function ConfirmUnapprovePayroll(monthNum As Integer, yearNum As Integer) As String
                Return $"هل أنت متأكد من إلغاء اعتماد مسير رواتب شهر {monthNum:D2} / {yearNum} وفتحه للتعديل مجدداً؟"
            End Function

            Public Shared Function ConfirmApprovePayroll(monthNum As Integer, yearNum As Integer) As String
                Return $"هل أنت متأكد من اعتماد مسير رواتب شهر {monthNum:D2} / {yearNum} نهائياً وترحيل القيد المحاسبي؟"
            End Function

            Public Const SettingsReverted As String = "🔄 تم التراجع واستعادة الضوابط الحالية من قاعدة البيانات"
            Public Const SettingsLoadError As String = "تعذر جلب إعدادات الموارد"
            Public Const SettingsNoEditPerm As String = "⚠️ ليس لديك صلاحية تعديل ضوابط الرواتب!"
            Public Const SettingsSavedSuccess As String = "💾 تم حفظ واعتماد ضوابط احتساب الرواتب بنجاح!"
            Public Const SettingsSaveError As String = "تعذر حفظ ضوابط الرواتب"
            Public Const LeaveTypeSavedSuccess As String = "💾 تم حفظ نوع الإجازة وتحديث الضوابط بنجاح!"
            Public Const LeaveTypeDeletedSuccess As String = "🗑️ تم حذف نوع الإجازة بنجاح"
            Public Const LeaveAutoJournalMissingAccounts As String = "⚠️ عند تفعيل القيد التلقائي للإجازات المستحقة يجب تحديد حساب بدل الإجازات (وحسابات الرواتب المستحقة والسلف)."
            Public Const EosAutoJournalMissingAccounts As String = "⚠️ عند تفعيل القيد التلقائي لنهاية الخدمة يجب تحديد حساب مكافأة نهاية الخدمة (وحسابات الرواتب المستحقة والسلف)."
            Public Const FieldNewOpened As String = "➕ تم فتح نموذج تعريف حقل مخصص جديد"
            Public Const FieldArabicNameRequired As String = "⚠️ يرجى إدخال اسم الحقل بالعربية"
            Public Const FieldSaveError As String = "تعذر حفظ الحقل المخصص"
            Public Const FieldSelectToDelete As String = "⚠️ يرجى اختيار حقل مخصص لحذفه"
            Public Const FieldDeleteError As String = "تعذر حذف الحقل"

            Public Shared Function FieldSavedSuccess(fieldNameAr As String) As String
                Return $"💾 تم حفظ تعريف الحقل المخصص ({fieldNameAr}) بنجاح!"
            End Function

            Public Shared Function ConfirmDeleteCustomField(fieldNameAr As String) As String
                Return $"هل أنت متأكد من حذف الحقل '{fieldNameAr}' وكافة القيم المسجلة له في ملفات الموظفين؟"
            End Function

            Public Shared Function FieldDeletedSuccess(fieldNameAr As String) As String
                Return $"🗑️ تم حذف الحقل المخصص ({fieldNameAr}) بنجاح!"
            End Function
        End Class

        Public NotInheritable Class DiscountsAndShifts
            Public Const DiscountNameRequired As String = "يرجى إدخال اسم الخصم / الباقة."
            Public Const DiscountValuePositive As String = "يرجى إدخال قيمة خصم أكبر من الصفر."
            Public Const DiscountSavedSuccess As String = "تم حفظ الخصم والباقة بنجاح! 💾"
            Public Const DiscountSaveError As String = "تعذر حفظ الخصم"
            Public Const ConfirmDeleteDiscount As String = "هل أنت متأكد من حذف هذا الخصم / الباقة نهائياً؟"
            Public Const DiscountDeletedSuccess As String = "تم حذف الخصم بنجاح."
            Public Const DiscountDeleteError As String = "تعذر حذف الخصم"

            Public Const ShiftNoEditPerm As String = "ليس لديك صلاحية تعديل حالة الوردية."
            Public Const ShiftPermissionTitle As String = "تنبيه الصلاحيات"
            Public Const ShiftConfirmTitle As String = "تأكيد تغيير حالة الوردية"
            Public Const ShiftUpdateFailed As String = "تعذر تحديث حالة الوردية في قاعدة البيانات."

            Public Shared Function ConfirmToggleShift(shiftId As Integer, currentStatus As String, actionAr As String) As String
                Return $"هل أنت متأكد من تغيير حالة الوردية رقم ({shiftId}) من [{currentStatus}] إلى [{actionAr}]؟"
            End Function
        End Class

        Public NotInheritable Class Integrations
            Public Const DisconnectTitle As String = "تأكيد فصل الاتصال بالبوابة"
            Public Const DisconnectBtn As String = "نعم، فصل الاتصال"
            Public Const DisconnectDoneTitle As String = "تم فصل الاتصال"
            Public Const SaveAndEnableDoneTitle As String = "تم الحفظ والتفعيل بنجاح"

            Public Const GatewayAddSubInvoiceRequired As String = "⚠️ يرجى إدخال رقم الفاتورة الفرعية ومبلغها لإضافتها للرابط المجمّع."
            Public Const GatewayNoActiveGateway As String = "⚠️ يرجى إعداد وتفعيل بوابة دفع واحدة على الأقل (واختبار اتصالها) من شاشة إعدادات الربط أولاً."
            Public Const GatewayInvoiceAndAmountRequired As String = "⚠️ يرجى إدخال رقم الفاتورة والمبلغ المطلوب تحصيله قبل إصدار الرابط."
            Public Const GatewayNoRefundPermission As String = "⚠️ عذراً، لا تملك صلاحية استرداد مبالغ بوابات الدفع الإلكتروني."
            Public Const GatewayLinkNotRefundable As String = "⚠️ لا يمكن استرداد هذا الرابط (إما أن صلاحية الإرجاع معطلة في إعدادات البوابة أو أن الرابط غير مدفوع)."
            Public Const GatewayPartialRefundDisabled As String = "⚠️ الاسترداد الجزئي غير مفعل لهذه البوابة؛ يجب استرداد كامل المبلغ المتبقي."

            Public Const TalabatAcceptedTitle As String = "تم قبول الطلب وإصدار الفاتورة"
            Public Const TalabatRejectTitle As String = "تأكيد رفض الطلب"
            Public Const TalabatRejectBtn As String = "نعم، رفض الطلب"
            Public Const TalabatRejectedTitle As String = "رفض الطلب"
            Public Const TalabatReadyTitle As String = "جاهزية الطلب"
            Public Const TalabatBranchStatusTitle As String = "حالة الفرع على Talabat"
            Public Const TalabatSimulateError As String = "تعذر محاكاة الطلب"

            Public Shared Function ConfirmDisconnectProvider(providerNameAr As String) As String
                Return $"هل أنت متأكد من فصل الاتصال ببوابة ({providerNameAr}) وإيقاف تفعيلها حالياً؟" & Environment.NewLine &
                       "لن يتمكن النظام من إصدار روابط دفع أو استقبال طلبات عبر هذه البوابة حتى يتم اختبار الاتصال وحفظ الإعدادات مجدداً."
            End Function

            Public Shared Function ProviderDisconnected(providerNameAr As String) As String
                Return $"⚪ تم فصل الاتصال ببوابة ({providerNameAr}) وإيقاف تفعيلها بنجاح."
            End Function

            Public Shared Function GatewayRefundExceedsRemaining(remaining As Decimal) As String
                Return $"⚠️ يرجى إدخال مبلغ استرداد صحيح لا يتجاوز المبلغ القابل للاسترداد ({remaining:N3})."
            End Function

            Public Shared Function ConfirmRejectTalabatOrder(orderCode As String) As String
                Return $"هل أنت متأكد من رفض طلب Talabat رقم #{orderCode}؟"
            End Function
        End Class

        Public NotInheritable Class InventoryCosting
            Public Const NoPermission As String = "عفواً، ليس لديك صلاحية تعديل إعدادات تكلفة وتسعير المخزون."
            Public Const LoadError As String = "تعذر تحميل إعدادات تكلفة وتسعير المخزون"
            Public Const SaveSuccess As String = "✅ تم حفظ واعتماد إعدادات تسعير وتكلفة المخزون وتحديث الوصفات بنجاح."
            Public Const SaveError As String = "تعذر حفظ إعدادات تكلفة المخزون أو إعادة احتساب الوصفات"
            Public Const RecalcStarted As String = "جاري إعادة احتساب تكلفة الوصفات وتحديث أسعار المخزون..."
            Public Const TriggerLastPriceRollbackTitle As String = "فشل ترحيل فاتورة المشتريات — تم التراجع الذري الكامل"
            Public Const PurchaseQuotePriorityNotice As String = "ℹ️ تم استخدام سعر عرض الأسعار النشط للمورد (أولوية إجبارية)."
        End Class

        Public NotInheritable Class WarehouseTransfers
            Public Const NoPermissionView As String = "عفواً، ليس لديك صلاحية عرض شاشة التحويلات المخزنية."
            Public Const NoPermissionAdd As String = "عفواً، ليس لديك صلاحية إنشاء سند تحويل مخزني جديد."
            Public Const NoPermissionEdit As String = "عفواً، ليس لديك صلاحية تعديل أو ترحيل التحويلات المخزنية."
            Public Const NoPermissionDelete As String = "عفواً، ليس لديك صلاحية حذف سندات التحويل المخزنية."
            Public Const SelectDifferentWarehouses As String = "يرجى اختيار المخزن المحوَّل منه والمخزن المحوَّل إليه بحيث يكونان مختلفين."
            Public Const AddAtLeastOneItem As String = "يرجى إضافة صنف واحد على الأقل بكمية أكبر من صفر في سند التحويل."
            Public Const PostedCannotEdit As String = "لا يمكن تعديل سند تحويل مخزني مرحّل؛ يرجى إلغاء الترحيل أولاً."
            Public Const SaveSuccess As String = "✅ تم حفظ سند التحويل المخزني بنجاح."
            Public Const PostSuccess As String = "🚀 تم ترحيل سند التحويل المخزني وتحديث أرصدة المخازن والقيد المحاسبي بنجاح."
            Public Const UnpostSuccess As String = "↩️ تم إلغاء ترحيل سند التحويل وإرجاع الكميات وحذف القيد المحاسبي."
            Public Const DeleteSuccess As String = "✅ تم حذف سند التحويل المخزني بنجاح."
            Public Const ConfirmDelete As String = "هل أنت متأكد من حذف سند التحويل المخزني غير المرحّل نهائياً؟"
            Public Const ConfirmPost As String = "هل تريد ترحيل سند التحويل الآن؟ سيتم خصم الكميات من المخزن المحوَّل منه وإضافتها للمخزن المحوَّل إليه وإنشاء القيد المحاسبي."
            Public Const ConfirmUnpost As String = "هل تريد إلغاء ترحيل سند التحويل؟ سيتم إرجاع الكميات في المخازن وحذف القيد المحاسبي."
        End Class
    End Class

End Namespace
