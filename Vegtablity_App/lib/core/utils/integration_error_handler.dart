import 'dart:async';
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import '../../errors/snap_message_service.dart';
import '../../errors/unified_error_translator.dart';
import 'app_snackbar.dart';

/// تصنيف مصدر الخطأ لتمييز أخطاء قاعدة البيانات والقيود المحاسبية عن أخطاء نقاط الاتصال (Endpoints) وبوابات الدفع
enum IntegrationErrorSource {
  database,
  endpoint,
  network,
  auth,
  validation,
}

/// نتيجة مهيكلة لعرض الخطأ بشكل احترافي ومميز في شاشات التكامل وعمليات الدفع
class IntegrationErrorResult {
  final IntegrationErrorSource source;
  final String sourceLabelAr;
  final String sourceLabelEn;
  final String titleAr;
  final String titleEn;
  final String messageAr;
  final String messageEn;
  final String actionHintAr;
  final String actionHintEn;
  final int? statusCode;
  final String? endpoint;
  final String? providerName;

  const IntegrationErrorResult({
    required this.source,
    required this.sourceLabelAr,
    required this.sourceLabelEn,
    required this.titleAr,
    required this.titleEn,
    required this.messageAr,
    required this.messageEn,
    this.actionHintAr = '',
    this.actionHintEn = '',
    this.statusCode,
    this.endpoint,
    this.providerName,
  });

  String sourceLabel(bool isAr) => isAr ? sourceLabelAr : sourceLabelEn;
  String title(bool isAr) => isAr ? titleAr : titleEn;
  String message(bool isAr) => isAr ? messageAr : messageEn;
  String actionHint(bool isAr) => isAr ? actionHintAr : actionHintEn;

  String formatted(bool isAr) {
    final badge = sourceLabel(isAr);
    final codeTag = statusCode != null ? ' (HTTP $statusCode)' : '';
    final epTag = (endpoint != null && endpoint!.trim().isNotEmpty)
        ? ' • ${endpoint!.trim()}'
        : '';
    final header = '[$badge$codeTag$epTag] ${title(isAr)}';
    final msg = message(isAr);
    final hint = actionHint(isAr);
    final buffer = StringBuffer()..write(header);
    if (msg.isNotEmpty) buffer.write('\n$msg');
    if (hint.isNotEmpty) {
      buffer.write(isAr ? '\n💡 الحل: $hint' : '\n💡 Hint: $hint');
    }
    return buffer.toString();
  }
}

/// معالج احترافي موحد لرسائل الخطأ في صفحات التكامل (Integration) وعمليات الدفع على Flutter
class IntegrationErrorHandler {
  IntegrationErrorHandler._();

  static String extractDetail(dynamic data) {
    if (data == null) return '';
    if (data is String) return data.trim();
    if (data is! Map) return data.toString().trim();

    final map = Map<String, dynamic>.from(data);
    final parts = <String>[];

    for (final key in const [
      'detail',
      'Message',
      'message',
      'description',
      'error_description',
      'error',
    ]) {
      final v = (map[key] ?? '').toString().trim();
      if (v.isNotEmpty &&
          v.toLowerCase() != 'validation errors' &&
          v.toLowerCase() != 'bad request') {
        parts.add(v);
      }
    }

    for (final arrKey in const ['ValidationErrors', 'FieldsErrors']) {
      final list = map[arrKey];
      if (list is List) {
        for (final item in list) {
          if (item is Map) {
            final nm = (item['Name'] ?? '').toString().trim();
            final err = (item['Error'] ?? '').toString().trim();
            if (err.isNotEmpty) {
              parts.add(nm.isEmpty ? err : '$nm: $err');
            }
          }
        }
      }
    }

    final errs = map['errors'];
    if (errs is Map) {
      errs.forEach((k, v) {
        if (v is List) {
          for (final item in v) {
            if (item != null && item.toString().trim().isNotEmpty) {
              parts.add('$k: $item');
            }
          }
        } else if (v != null && v.toString().trim().isNotEmpty) {
          parts.add('$k: $v');
        }
      });
    } else if (errs is List) {
      for (final item in errs) {
        if (item is Map) {
          final desc = (item['description'] ?? item['message'] ?? '').toString().trim();
          if (desc.isNotEmpty) parts.add(desc);
        } else if (item != null && item.toString().trim().isNotEmpty) {
          parts.add(item.toString().trim());
        }
      }
    }

    return parts.toSet().join(' | ');
  }

  static bool _looksLikeDatabaseError(String lower) {
    return lower.contains('odbc') ||
        lower.contains('sql server') ||
        lower.contains('pyodbc') ||
        lower.contains('raiserror') ||
        lower.contains('stored procedure') ||
        lower.contains('تريجر') ||
        lower.contains('القيد المحاسبي') ||
        lower.contains('شجرة الحسابات') ||
        lower.contains('قاعدة البيانات') ||
        lower.contains('foreign key') ||
        lower.contains('reference constraint') ||
        lower.contains('unique key') ||
        lower.contains('primary key') ||
        lower.contains('deadlock') ||
        lower.contains('الوردية') ||
        lower.contains('cannot insert the value null');
  }

  static IntegrationErrorResult classify(
    dynamic error, {
    bool isAr = true,
    String? providerName,
    String? endpoint,
    String? operationAr,
    String? operationEn,
    int? statusCodeOverride,
  }) {
    final gw = (providerName ?? '').trim().isNotEmpty
        ? providerName!.trim()
        : (isAr ? 'خادم النظام / البوابة' : 'Server / Gateway');
    final opAr = (operationAr ?? 'تنفيذ العملية').trim();
    final opEn = (operationEn ?? 'Executing operation').trim();

    int? statusCode = statusCodeOverride;
    String? reqEndpoint = endpoint;
    String raw = '';

    if (error is DioException) {
      statusCode ??= error.response?.statusCode;
      reqEndpoint ??= error.requestOptions.path;

      if (error.type == DioExceptionType.connectionTimeout ||
          error.type == DioExceptionType.sendTimeout ||
          error.type == DioExceptionType.receiveTimeout) {
        return IntegrationErrorResult(
          source: IntegrationErrorSource.network,
          sourceLabelAr: '📡 مهلة اتصال Endpoint',
          sourceLabelEn: '📡 Endpoint Timeout',
          titleAr: 'انتهت مهلة الاستجابة ($gw)',
          titleEn: 'Response Timeout ($gw)',
          messageAr: 'لم يستجب الخادم أو بوابة الدفع في الوقت المحدد أثناء $opAr.',
          messageEn: 'Server or gateway timed out during $opEn.',
          actionHintAr: 'افحص حالة الرابط أولاً قبل إعادة الإرسال لتجنب التكرار.',
          actionHintEn: 'Check link status first before retrying to avoid duplicates.',
          statusCode: statusCode,
          endpoint: reqEndpoint,
          providerName: gw,
        );
      }

      if (error.type == DioExceptionType.connectionError) {
        return IntegrationErrorResult(
          source: IntegrationErrorSource.network,
          sourceLabelAr: '🌐 تعذر الوصول للخادم',
          sourceLabelEn: '🌐 Server Unreachable',
          titleAr: 'انقطع الاتصال بالشبكة أو الخادم ($gw)',
          titleEn: 'Network / Server Connection Error ($gw)',
          messageAr: 'تعذر الوصول إلى نقطة الاتصال المحددة.',
          messageEn: 'Unable to reach the configured endpoint.',
          actionHintAr: 'تأكد من تشغيل الخادم المحلي واتصال الإنترنت ثم أعد المحاولة.',
          actionHintEn: 'Verify backend server availability and internet connection.',
          statusCode: statusCode,
          endpoint: reqEndpoint,
          providerName: gw,
        );
      }

      raw = extractDetail(error.response?.data);
      if (raw.isEmpty) raw = (error.message ?? '').trim();
    } else if (error is TimeoutException) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.network,
        sourceLabelAr: '📡 مهلة اتصال Endpoint',
        sourceLabelEn: '📡 Endpoint Timeout',
        titleAr: 'انتهت مهلة التنفيذ ($gw)',
        titleEn: 'Execution Timed Out ($gw)',
        messageAr: 'تأخر الرد من الخادم أثناء $opAr.',
        messageEn: 'Timed out waiting for response during $opEn.',
        endpoint: reqEndpoint,
        providerName: gw,
      );
    } else {
      raw = extractDetail(error);
      if (raw.isEmpty) raw = error?.toString().trim() ?? '';
    }

    final lower = raw.toLowerCase();

    // 1. أخطاء قاعدة البيانات أو التريجر المحاسبي في SQL Server
    if (_looksLikeDatabaseError(lower) || statusCode == 503 || statusCode == 409) {
      final dbClean = DbErrorHelper.format(error, isArabic: isAr);
      return IntegrationErrorResult(
        source: IntegrationErrorSource.database,
        sourceLabelAr: '🗄️ خطأ قاعدة البيانات / القيد المحاسبي',
        sourceLabelEn: '🗄️ Database / Accounting Trigger Error',
        titleAr: 'توقف $opAr في قاعدة البيانات',
        titleEn: '$opEn halted at database level',
        messageAr: dbClean,
        messageEn: dbClean,
        actionHintAr: 'راجع حسابات الربط في شجرة الحسابات (11 و 65) أو حالة الوردية والفاتورة.',
        actionHintEn: 'Verify linked Chart of Accounts (11 & 65), open shift, or invoice state.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    // 2. أخطاء المصادقة والصلاحيات من البوابة أو الـ Backend
    if (statusCode == 401 ||
        lower.contains('unauthorized') ||
        lower.contains('invalid token') ||
        lower.contains('invalid key') ||
        lower.contains('authentication') ||
        lower.contains('مفتاح الربط') ||
        lower.contains('session expired')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.auth,
        sourceLabelAr: '🔐 خطأ مصادقة Endpoint ($gw)',
        sourceLabelEn: '🔐 Endpoint Auth Error ($gw)',
        titleAr: 'فشل التحقق من التوكن أو الجلسة',
        titleEn: 'Token or Session Authentication Failed',
        messageAr: raw.isNotEmpty ? raw : 'المفتاح السري أو رمز الجلسة مرفوض من $gw.',
        messageEn: raw.isNotEmpty ? raw : 'Bearer token or session rejected by $gw.',
        actionHintAr: 'تحقق من Secret Key وتطابق بيئة Sandbox / Live أو أعد تسجيل الدخول.',
        actionHintEn: 'Verify Secret Key, Sandbox/Live mode, or sign in again.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    if (statusCode == 403 ||
        lower.contains('permission') ||
        lower.contains('forbidden') ||
        lower.contains('not authorized') ||
        lower.contains('not allowed') ||
        lower.contains('not enabled') ||
        lower.contains('لا تملك صلاحية')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.auth,
        sourceLabelAr: '⛔ صلاحية مرفوضة ($gw)',
        sourceLabelEn: '⛔ Permission Denied ($gw)',
        titleAr: 'العملية غير مسموحة للمستخدم أو حساب التاجر',
        titleEn: 'Action not permitted for user or merchant account',
        messageAr: raw.isNotEmpty ? raw : 'لا تملك صلاحية تنفيذ $opAr أو أن الميزة معطلة لدى البوابة.',
        messageEn: raw.isNotEmpty ? raw : 'You lack permission for $opEn or gateway disabled it.',
        actionHintAr: 'راجع صلاحيات الدور الوظيفي أو إعدادات التاجر في لوحة تحكم البوابة.',
        actionHintEn: 'Check role permissions or merchant gateway dashboard settings.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    // 3. أخطاء الـ Endpoint الخاصة بحالات الدفع والاسترداد
    if (lower.contains('already refunded') ||
        lower.contains('fully refunded') ||
        lower.contains('تم استرداد كامل')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.validation,
        sourceLabelAr: '🌐 رد بوابة الدفع ($gw)',
        sourceLabelEn: '🌐 Gateway Response ($gw)',
        titleAr: 'المبلغ مسترد مسبقاً',
        titleEn: 'Already Fully Refunded',
        messageAr: 'تم استرداد كامل مبلغ هذا الرابط مسبقاً لدى بوابة الدفع.',
        messageEn: 'This payment has already been fully refunded at the gateway.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    if (lower.contains('exceed') ||
        lower.contains('greater than') ||
        lower.contains('remaining amount') ||
        lower.contains('refundable amount') ||
        lower.contains('يتجاوز الرصيد المتاح')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.validation,
        sourceLabelAr: '⚠️ تحقق البوابة ($gw)',
        sourceLabelEn: '⚠️ Gateway Validation ($gw)',
        titleAr: 'المبلغ يتجاوز القابل للاسترداد',
        titleEn: 'Exceeds Refundable Amount',
        messageAr: 'مبلغ الاسترداد المطلوب يتجاوز الرصيد المتاح في العملية.',
        messageEn: 'Requested refund exceeds remaining refundable amount.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    if (lower.contains('insufficient') ||
        lower.contains('enough balance') ||
        lower.contains('wallet balance') ||
        lower.contains('غير كاف')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.endpoint,
        sourceLabelAr: '🌐 رصيد محفظة البوابة ($gw)',
        sourceLabelEn: '🌐 Gateway Wallet ($gw)',
        titleAr: 'رصيد التاجر غير كافٍ',
        titleEn: 'Insufficient Merchant Balance',
        messageAr: 'الرصيد المتاح في حساب التاجر لدى البوابة غير كافٍ لتغطية الاسترداد.',
        messageEn: 'Insufficient merchant gateway balance for refund.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    if (lower.contains('not captured') ||
        lower.contains('not paid') ||
        lower.contains('cannot be refunded') ||
        lower.contains('unpaid') ||
        lower.contains('غير محصلة') ||
        lower.contains('غير مدفوعة')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.validation,
        sourceLabelAr: '⚠️ حالة العملية ($gw)',
        sourceLabelEn: '⚠️ Transaction State ($gw)',
        titleAr: 'عملية الدفع غير محصلة بعد',
        titleEn: 'Transaction Not Captured Yet',
        messageAr: 'لا يمكن الاسترداد لأن الدفع غير محصل لدى البوابة.',
        messageEn: 'Cannot refund because payment is not captured at the gateway.',
        actionHintAr: 'اضغط (فحص الحالة) للتأكد من السداد أولاً.',
        actionHintEn: 'Run Check Status first to verify payment settlement.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    if (statusCode == 429 || lower.contains('rate limit') || lower.contains('too many requests')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.endpoint,
        sourceLabelAr: '⏳ حد طلبات Endpoint ($gw)',
        sourceLabelEn: '⏳ Endpoint Rate Limit ($gw)',
        titleAr: 'تم تجاوز الحد المؤقت للطلبات',
        titleEn: 'Gateway Rate Limit Reached',
        messageAr: 'طلبات متكررة تجاوزت حد الخادم المؤقت.',
        messageEn: 'Too many requests sent to gateway endpoint.',
        actionHintAr: 'انتظر دقيقة واحدة ثم أعد المحاولة.',
        actionHintEn: 'Wait one minute and try again.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    if (statusCode == 404 ||
        lower.contains('not found') ||
        lower.contains('invalid charge') ||
        lower.contains('invalid invoice') ||
        lower.contains('invalid order')) {
      return IntegrationErrorResult(
        source: IntegrationErrorSource.endpoint,
        sourceLabelAr: '🌐 Endpoint / سجل غير موجود ($gw)',
        sourceLabelEn: '🌐 Endpoint / Record Not Found ($gw)',
        titleAr: 'لم يتم العثور على المعاملة أو المسار',
        titleEn: 'Endpoint or Transaction Not Found',
        messageAr: raw.isNotEmpty ? raw : 'المرجع الخارجي أو مسار الـ Endpoint غير موجود.',
        messageEn: raw.isNotEmpty ? raw : 'External transaction or endpoint was not found.',
        actionHintAr: 'تأكد من تطابق وضع Sandbox/Live وأن الرابط لم يُنشأ في بيئة مختلفة.',
        actionHintEn: 'Verify Sandbox/Live alignment and external transaction ID.',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    if (statusCode != null && statusCode >= 400) {
      final hasArabic = RegExp(r'[\u0600-\u06FF]').hasMatch(raw);
      return IntegrationErrorResult(
        source: IntegrationErrorSource.endpoint,
        sourceLabelAr: '🌐 خطأ Endpoint ($gw)',
        sourceLabelEn: '🌐 Endpoint Error ($gw)',
        titleAr: statusCode >= 500
            ? 'خطأ خادم البوابة / الـ API'
            : 'رفض الطلب من Endpoint',
        titleEn: statusCode >= 500
            ? 'Gateway / API Server Error'
            : 'Endpoint Rejected Request',
        messageAr: (hasArabic && raw.isNotEmpty)
            ? raw
            : (raw.isNotEmpty ? raw : 'فشل تنفيذ $opAr (رمز الحالة $statusCode).'),
        messageEn: raw.isNotEmpty ? raw : 'Failed $opEn (HTTP $statusCode).',
        actionHintAr: 'تحقق من الحقول المرسلة (المبلغ، العملة، الهاتف، Callback URL).',
        actionHintEn: 'Review request parameters (amount, currency, phone, callback URL).',
        statusCode: statusCode,
        endpoint: reqEndpoint,
        providerName: gw,
      );
    }

    final fallbackClean = DbErrorHelper.format(raw.isEmpty ? error : raw, isArabic: isAr);
    return IntegrationErrorResult(
      source: IntegrationErrorSource.validation,
      sourceLabelAr: '⚠️ تنبيه $gw',
      sourceLabelEn: '⚠️ $gw Notice',
      titleAr: 'تعذر $opAr',
      titleEn: 'Could not complete $opEn',
      messageAr: fallbackClean,
      messageEn: fallbackClean,
      endpoint: reqEndpoint,
      providerName: gw,
    );
  }

  static void showError(
    BuildContext? context,
    dynamic error, {
    String? providerName,
    String? endpoint,
    String? operationAr,
    String? operationEn,
    bool? isArabic,
    int? statusCodeOverride,
  }) {
    bool isAr = isArabic ?? true;
    if (isArabic == null && context != null && context.mounted) {
      isAr = Localizations.localeOf(context).languageCode == 'ar';
    }

    final result = classify(
      error,
      isAr: isAr,
      providerName: providerName,
      endpoint: endpoint,
      operationAr: operationAr,
      operationEn: operationEn,
      statusCodeOverride: statusCodeOverride,
    );

    final payload = UnifiedErrorTranslator.fromIntegrationResult(
      result,
      rawError: error,
      isArabic: isAr,
    );
    SnapMessageService.showPayload(context, payload, isArabic: isAr);
  }
}
