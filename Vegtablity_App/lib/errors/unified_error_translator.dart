import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'package:dio/dio.dart';
import '../core/utils/app_snackbar.dart';
import '../core/utils/integration_error_handler.dart';
import 'app_error_model.dart';
import 'system_messages.dart';

/// المحوّل المصنّف الموحد للأخطاء على مستوى Flutter:
/// يحوّل أخطاء قاعدة البيانات وFastAPI والشبكة والأجهزة إلى رسائل مفهومة مع حفظ النص الأصلي للتفاصيل.
class UnifiedErrorTranslator {
  UnifiedErrorTranslator._();

  static final RegExp _secretTokenRegex = RegExp(
    r'(Bearer\s+)[A-Za-z0-9\-_\.=]+',
    caseSensitive: false,
  );
  static final RegExp _secretKeyValueRegex = RegExp(
    r'((?:PWD|Password|SecretKey|WebhookSecret|ApiKey|Token)\s*[=:]\s*)[^;\s,"\}]+',
    caseSensitive: false,
  );

  static String scrubSecrets(String text) {
    if (text.isEmpty) return '';
    return text
        .replaceAll(_secretTokenRegex, r'$1***')
        .replaceAll(_secretKeyValueRegex, r'$1***');
  }

  static ({
    String labelAr,
    String labelEn,
    String defaultTitleAr,
    String defaultTitleEn,
    String defaultHintAr,
    String defaultHintEn,
  }) categoryMetadata(AppErrorCategory category) {
    switch (category) {
      case AppErrorCategory.databaseSql:
        return (
          labelAr: SystemMessages.dbLabelAr,
          labelEn: SystemMessages.dbLabelEn,
          defaultTitleAr: SystemMessages.dbTitleAr,
          defaultTitleEn: SystemMessages.dbTitleEn,
          defaultHintAr: SystemMessages.dbHintAr,
          defaultHintEn: SystemMessages.dbHintEn,
        );
      case AppErrorCategory.apiEndpoint:
        return (
          labelAr: SystemMessages.apiLabelAr,
          labelEn: SystemMessages.apiLabelEn,
          defaultTitleAr: SystemMessages.apiTitleAr,
          defaultTitleEn: SystemMessages.apiTitleEn,
          defaultHintAr: SystemMessages.apiHintAr,
          defaultHintEn: SystemMessages.apiHintEn,
        );
      case AppErrorCategory.networkTimeout:
        return (
          labelAr: SystemMessages.netLabelAr,
          labelEn: SystemMessages.netLabelEn,
          defaultTitleAr: SystemMessages.netTitleAr,
          defaultTitleEn: SystemMessages.netTitleEn,
          defaultHintAr: SystemMessages.netHintAr,
          defaultHintEn: SystemMessages.netHintEn,
        );
      case AppErrorCategory.authorizationPermission:
        return (
          labelAr: SystemMessages.authLabelAr,
          labelEn: SystemMessages.authLabelEn,
          defaultTitleAr: SystemMessages.authTitleAr,
          defaultTitleEn: SystemMessages.authTitleEn,
          defaultHintAr: SystemMessages.authHintAr,
          defaultHintEn: SystemMessages.authHintEn,
        );
      case AppErrorCategory.businessValidation:
        return (
          labelAr: SystemMessages.bizLabelAr,
          labelEn: SystemMessages.bizLabelEn,
          defaultTitleAr: SystemMessages.bizTitleAr,
          defaultTitleEn: SystemMessages.bizTitleEn,
          defaultHintAr: SystemMessages.bizHintAr,
          defaultHintEn: SystemMessages.bizHintEn,
        );
      case AppErrorCategory.schemaOrConfig:
        return (
          labelAr: SystemMessages.schemaLabelAr,
          labelEn: SystemMessages.schemaLabelEn,
          defaultTitleAr: SystemMessages.schemaTitleAr,
          defaultTitleEn: SystemMessages.schemaTitleEn,
          defaultHintAr: SystemMessages.schemaHintAr,
          defaultHintEn: SystemMessages.schemaHintEn,
        );
      case AppErrorCategory.deviceOrIO:
        return (
          labelAr: SystemMessages.ioLabelAr,
          labelEn: SystemMessages.ioLabelEn,
          defaultTitleAr: SystemMessages.ioTitleAr,
          defaultTitleEn: SystemMessages.ioTitleEn,
          defaultHintAr: SystemMessages.ioHintAr,
          defaultHintEn: SystemMessages.ioHintEn,
        );
      case AppErrorCategory.unexpectedSystem:
        return (
          labelAr: SystemMessages.sysLabelAr,
          labelEn: SystemMessages.sysLabelEn,
          defaultTitleAr: SystemMessages.sysTitleAr,
          defaultTitleEn: SystemMessages.sysTitleEn,
          defaultHintAr: SystemMessages.sysHintAr,
          defaultHintEn: SystemMessages.sysHintEn,
        );
    }
  }

  static AppErrorCategory _parseMetaCategory(String rawCat) {
    switch (rawCat.trim().toLowerCase()) {
      case 'databasesql':
        return AppErrorCategory.databaseSql;
      case 'apiendpoint':
        return AppErrorCategory.apiEndpoint;
      case 'networktimeout':
        return AppErrorCategory.networkTimeout;
      case 'authorizationpermission':
        return AppErrorCategory.authorizationPermission;
      case 'businessvalidation':
        return AppErrorCategory.businessValidation;
      case 'schemaorconfig':
        return AppErrorCategory.schemaOrConfig;
      case 'deviceorio':
        return AppErrorCategory.deviceOrIO;
      default:
        return AppErrorCategory.unexpectedSystem;
    }
  }

  static String _buildRawText(dynamic error) {
    if (error == null) return '';
    if (error is DioException) {
      final buf = StringBuffer();
      final req = error.requestOptions;
      final status = error.response?.statusCode;
      buf.writeln('${req.method} ${req.path}${status != null ? ' -> HTTP $status' : ''}');
      if (error.response?.data != null) {
        final data = error.response!.data;
        if (data is Map) {
          final meta = data['error_meta'];
          if (meta is Map && meta['raw_message'] != null && meta['raw_message'].toString().trim().isNotEmpty) {
            buf.writeln(meta['raw_message'].toString().trim());
          } else {
            try {
              buf.writeln(const JsonEncoder.withIndent('  ').convert(data));
            } catch (_) {
              buf.writeln(data.toString());
            }
          }
        } else {
          buf.writeln(data.toString());
        }
      } else if ((error.message ?? '').trim().isNotEmpty) {
        buf.writeln(error.message!.trim());
      } else {
        buf.writeln(error.toString());
      }
      return scrubSecrets(buf.toString().trim());
    }
    return scrubSecrets(error.toString().trim());
  }

  static AppErrorCategory _classifyFromSignals({
    required dynamic error,
    required String rawLower,
    int? statusCode,
    String? metaCategory,
  }) {
    if (metaCategory != null && metaCategory.isNotEmpty) {
      return _parseMetaCategory(metaCategory);
    }

    if (error is TimeoutException ||
        (error is DioException &&
            (error.type == DioExceptionType.connectionTimeout ||
                error.type == DioExceptionType.sendTimeout ||
                error.type == DioExceptionType.receiveTimeout ||
                error.type == DioExceptionType.connectionError)) ||
        error is SocketException ||
        rawLower.contains('[08001]') ||
        rawLower.contains('[08s01]') ||
        rawLower.contains('[hyt00]') ||
        rawLower.contains('socketexception') ||
        rawLower.contains('connection refused') ||
        rawLower.contains('timed out') ||
        rawLower.contains('timeout expired')) {
      return AppErrorCategory.networkTimeout;
    }

    if (statusCode == 401 ||
        statusCode == 403 ||
        rawLower.contains('(229)') ||
        rawLower.contains('(262)') ||
        rawLower.contains('permission was denied') ||
        rawLower.contains('unauthorized')) {
      return AppErrorCategory.authorizationPermission;
    }

    if (rawLower.contains('(2812)') ||
        rawLower.contains('(208)') ||
        rawLower.contains('(207)') ||
        rawLower.contains('could not find stored procedure') ||
        rawLower.contains('invalid object name')) {
      return AppErrorCategory.schemaOrConfig;
    }

    if (rawLower.contains('printer') ||
        rawLower.contains('bluetooth') ||
        rawLower.contains('الطابعة') ||
        error is FileSystemException) {
      return AppErrorCategory.deviceOrIO;
    }

    if (rawLower.contains('odbc') ||
        rawLower.contains('sql server') ||
        rawLower.contains('pyodbc') ||
        rawLower.contains('raiserror') ||
        rawLower.contains('foreign key') ||
        rawLower.contains('reference constraint') ||
        rawLower.contains('duplicate key') ||
        rawLower.contains('(547)') ||
        rawLower.contains('(2627)') ||
        rawLower.contains('(2601)') ||
        rawLower.contains('(515)') ||
        rawLower.contains('(1205)') ||
        rawLower.contains('تريجر') ||
        rawLower.contains('قاعدة البيانات')) {
      if (rawLower.contains('(50000)') || rawLower.contains('(500')) {
        return AppErrorCategory.businessValidation;
      }
      return AppErrorCategory.databaseSql;
    }

    if (statusCode == 400 || statusCode == 422 || rawLower.contains('validation')) {
      return AppErrorCategory.businessValidation;
    }

    if (error is DioException || (statusCode != null && statusCode >= 400)) {
      return AppErrorCategory.apiEndpoint;
    }

    if (error is FormatException || error is ArgumentError || error is StateError) {
      return AppErrorCategory.businessValidation;
    }

    return AppErrorCategory.unexpectedSystem;
  }

  static AppErrorPayload translate(
    dynamic error, {
    String? prefix,
    String? operationSource,
    bool isArabic = true,
  }) {
    if (error is AppErrorPayload) return error;

    int? statusCode;
    String source = operationSource?.trim() ?? '';
    String errorCode = '';
    String metaCategory = '';
    String metaHint = '';
    String friendly = '';

    if (error is DioException) {
      statusCode = error.response?.statusCode;
      if (source.isEmpty) {
        source = '${error.requestOptions.method} ${error.requestOptions.path}';
      }
      if (statusCode != null) {
        errorCode = 'HTTP $statusCode';
      }
      final data = error.response?.data;
      if (data is Map) {
        final meta = data['error_meta'];
        if (meta is Map) {
          metaCategory = (meta['category'] ?? '').toString();
          final mc = (meta['code'] ?? '').toString().trim();
          if (mc.isNotEmpty) errorCode = mc;
          metaHint = (meta['hint'] ?? '').toString().trim();
          final ep = (meta['endpoint'] ?? '').toString().trim();
          if (ep.isNotEmpty && source.isEmpty) source = ep;
        }
        final extracted = IntegrationErrorHandler.extractDetail(data);
        if (extracted.isNotEmpty &&
            !extracted.toLowerCase().contains('odbc') &&
            !extracted.toLowerCase().contains('sql server')) {
          friendly = extracted;
        }
      }
    }

    final rawText = _buildRawText(error);
    final rawLower = rawText.toLowerCase();

    if (friendly.isEmpty) {
      friendly = DbErrorHelper.format(error, isArabic: isArabic);
    }

    if (prefix != null && prefix.trim().isNotEmpty) {
      final p = prefix.trim().replaceAll(RegExp(r':+$'), '');
      if (!friendly.contains(p)) {
        friendly = '$p: $friendly';
      }
    }

    final category = _classifyFromSignals(
      error: error,
      rawLower: rawLower,
      statusCode: statusCode,
      metaCategory: metaCategory,
    );
    final metaInfo = categoryMetadata(category);

    return AppErrorPayload(
      severity: SnapMessageSeverity.error,
      category: category,
      categoryLabelAr: metaInfo.labelAr,
      categoryLabelEn: metaInfo.labelEn,
      titleAr: metaInfo.defaultTitleAr,
      titleEn: metaInfo.defaultTitleEn,
      friendlyMessage: friendly,
      originalMessage: rawText,
      errorCode: errorCode,
      actionHint: metaHint.isNotEmpty
          ? metaHint
          : (isArabic ? metaInfo.defaultHintAr : metaInfo.defaultHintEn),
      source: source,
    );
  }

  static AppErrorPayload fromIntegrationResult(
    IntegrationErrorResult res, {
    dynamic rawError,
    bool isArabic = true,
  }) {
    AppErrorCategory cat;
    switch (res.source) {
      case IntegrationErrorSource.database:
        cat = AppErrorCategory.databaseSql;
        break;
      case IntegrationErrorSource.endpoint:
        cat = AppErrorCategory.apiEndpoint;
        break;
      case IntegrationErrorSource.network:
        cat = AppErrorCategory.networkTimeout;
        break;
      case IntegrationErrorSource.auth:
        cat = AppErrorCategory.authorizationPermission;
        break;
      case IntegrationErrorSource.validation:
        cat = AppErrorCategory.businessValidation;
        break;
    }

    final code = res.statusCode != null ? 'HTTP ${res.statusCode}' : '';
    final raw = rawError != null ? _buildRawText(rawError) : '';
    final src = [
      if ((res.providerName ?? '').trim().isNotEmpty) res.providerName!.trim(),
      if ((res.endpoint ?? '').trim().isNotEmpty) res.endpoint!.trim(),
    ].join(' • ');

    return AppErrorPayload(
      severity: SnapMessageSeverity.error,
      category: cat,
      categoryLabelAr: res.sourceLabelAr,
      categoryLabelEn: res.sourceLabelEn,
      titleAr: res.titleAr,
      titleEn: res.titleEn,
      friendlyMessage: res.message(isArabic).isNotEmpty
          ? res.message(isArabic)
          : res.title(isArabic),
      originalMessage: raw.isNotEmpty ? raw : res.formatted(isArabic),
      errorCode: code,
      actionHint: res.actionHint(isArabic),
      source: src,
    );
  }
}
