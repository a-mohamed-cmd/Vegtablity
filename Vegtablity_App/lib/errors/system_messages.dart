/// المستودع المركزي لرسائل النظام والأخطاء في تطبيق Flutter لسهولة التعديل والصيانة.
class SystemMessages {
  SystemMessages._();

  static const String dbLabelAr = 'قاعدة البيانات';
  static const String dbLabelEn = 'Database SQL';
  static const String dbTitleAr = 'تعذر تنفيذ عملية قاعدة البيانات';
  static const String dbTitleEn = 'Database Operation Failed';
  static const String dbHintAr =
      'تأكد من سلامة البيانات المرتبطة وعدم وجود تكرار أو قيود مرجعية.';
  static const String dbHintEn =
      'Verify related records and constraints before retrying.';

  static const String apiLabelAr = 'نقطة اتصال API';
  static const String apiLabelEn = 'API Endpoint';
  static const String apiTitleAr = 'رفض أو فشل من الخادم / البوابة';
  static const String apiTitleEn = 'Server / Gateway Endpoint Error';
  static const String apiHintAr =
      'راجع حالة الخادم أو بيانات نقطة الاتصال والمحاولة مجدداً.';
  static const String apiHintEn =
      'Check the server or gateway response details.';

  static const String netLabelAr = 'الشبكة والاتصال';
  static const String netLabelEn = 'Network & Timeout';
  static const String netTitleAr = 'مشكلة اتصال أو انتهاء المهلة';
  static const String netTitleEn = 'Connection / Timeout Error';
  static const String netHintAr =
      'تحقق من اتصال الشبكة والإنترنت وتشغيل السيرفر.';
  static const String netHintEn =
      'Verify network connectivity and server availability.';

  static const String authLabelAr = 'الصلاحيات والمصادقة';
  static const String authLabelEn = 'Auth & Permissions';
  static const String authTitleAr = 'خطأ في الصلاحية أو الجلسة';
  static const String authTitleEn = 'Authorization / Permission Denied';
  static const String authHintAr =
      'تحقق من صلاحيات المستخدم أو أعد تسجيل الدخول.';
  static const String authHintEn =
      'Verify user permissions or re-authenticate.';

  static const String bizLabelAr = 'قواعد البيانات والعمل';
  static const String bizLabelEn = 'Business Validation';
  static const String bizTitleAr = 'تنبيه تحقق من البيانات';
  static const String bizTitleEn = 'Validation Notice';
  static const String bizHintAr =
      'راجع الحقول المطلوبة وضوابط العملية قبل إعادة المحاولة.';
  static const String bizHintEn =
      'Review required fields and business rules.';

  static const String schemaLabelAr = 'تهيئة وبنية النظام';
  static const String schemaLabelEn = 'Schema & Config';
  static const String schemaTitleAr = 'قاعدة البيانات أو التهيئة بحاجة لتحديث';
  static const String schemaTitleEn = 'Database Schema / Config Error';
  static const String schemaHintAr =
      'تأكد من تطبيق آخر تحديث من SQLVegtablity.sql وإعدادات الشركة.';
  static const String schemaHintEn =
      'Ensure latest SQLVegtablity.sql script and settings are applied.';

  static const String ioLabelAr = 'الطابعة والملفات';
  static const String ioLabelEn = 'Printer & I/O';
  static const String ioTitleAr = 'تعذر الاتصال بالطابعة أو الملف';
  static const String ioTitleEn = 'Device / File I/O Error';
  static const String ioHintAr =
      'تأكد من تشغيل الطابعة واتصالها وعدم قفل الملف.';
  static const String ioHintEn =
      'Verify printer connection or file accessibility.';

  static const String sysLabelAr = 'خطأ نظام';
  static const String sysLabelEn = 'System Error';
  static const String sysTitleAr = 'حدث خطأ غير متوقع';
  static const String sysTitleEn = 'Unexpected System Error';
  static const String sysHintAr =
      'انسخ تفاصيل الرسالة وراجعها مع الدعم الفني.';
  static const String sysHintEn =
      'Copy technical details and share with support.';
}
