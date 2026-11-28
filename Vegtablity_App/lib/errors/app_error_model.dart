import 'package:flutter/material.dart';

/// التصنيف الموحد لأنواع الأخطاء في النظام لتمييز مصدر الخطأ بصرياً وتقنياً
enum AppErrorCategory {
  databaseSql,
  apiEndpoint,
  networkTimeout,
  authorizationPermission,
  businessValidation,
  schemaOrConfig,
  deviceOrIO,
  unexpectedSystem,
}

/// مستوى رسالة الإشعار العائم (SnapMessage)
enum SnapMessageSeverity {
  success,
  warning,
  error,
  info,
}

/// النموذج الموحد لرسالة الخطأ أو الإشعار: يجمع بين الرسالة المفهومة والرسالة التقنية الأصلية
class AppErrorPayload {
  final SnapMessageSeverity severity;
  final AppErrorCategory category;
  final String categoryLabelAr;
  final String categoryLabelEn;
  final String titleAr;
  final String titleEn;
  final String friendlyMessage;
  final String originalMessage;
  final String errorCode;
  final String actionHint;
  final String source;
  final DateTime timestamp;

  AppErrorPayload({
    this.severity = SnapMessageSeverity.error,
    required this.category,
    required this.categoryLabelAr,
    required this.categoryLabelEn,
    required this.titleAr,
    required this.titleEn,
    required this.friendlyMessage,
    this.originalMessage = '',
    this.errorCode = '',
    this.actionHint = '',
    this.source = '',
    DateTime? timestamp,
  }) : timestamp = timestamp ?? DateTime.now();

  String categoryLabel(bool isArabic) =>
      isArabic ? categoryLabelAr : categoryLabelEn;

  String title(bool isArabic) => isArabic ? titleAr : titleEn;

  bool get isError => severity == SnapMessageSeverity.error;

  bool get hasTechnicalDetails =>
      originalMessage.trim().isNotEmpty ||
      errorCode.trim().isNotEmpty ||
      source.trim().isNotEmpty ||
      actionHint.trim().isNotEmpty;

  Color get cardColor {
    switch (severity) {
      case SnapMessageSeverity.success:
        return const Color(0xFF065F46);
      case SnapMessageSeverity.warning:
        return const Color(0xFF92400E);
      case SnapMessageSeverity.info:
        return const Color(0xFF1E40AF);
      case SnapMessageSeverity.error:
        switch (category) {
          case AppErrorCategory.databaseSql:
            return const Color(0xFF9A3412);
          case AppErrorCategory.apiEndpoint:
            return const Color(0xFFB91C1C);
          case AppErrorCategory.networkTimeout:
            return const Color(0xFF1E3A8A);
          case AppErrorCategory.authorizationPermission:
            return const Color(0xFF6B21A8);
          case AppErrorCategory.businessValidation:
            return const Color(0xFFB45309);
          case AppErrorCategory.schemaOrConfig:
            return const Color(0xFF9D174D);
          case AppErrorCategory.deviceOrIO:
            return const Color(0xFF334155);
          case AppErrorCategory.unexpectedSystem:
            return const Color(0xFF7F1D1D);
        }
    }
  }

  Color get accentColor {
    switch (severity) {
      case SnapMessageSeverity.success:
        return const Color(0xFF34D399);
      case SnapMessageSeverity.warning:
        return const Color(0xFFFBBF24);
      case SnapMessageSeverity.info:
        return const Color(0xFF60A5FA);
      case SnapMessageSeverity.error:
        switch (category) {
          case AppErrorCategory.databaseSql:
            return const Color(0xFFFB923C);
          case AppErrorCategory.apiEndpoint:
            return const Color(0xFFF87171);
          case AppErrorCategory.networkTimeout:
            return const Color(0xFF60A5FA);
          case AppErrorCategory.authorizationPermission:
            return const Color(0xFFC084FC);
          case AppErrorCategory.businessValidation:
            return const Color(0xFFFBBF24);
          case AppErrorCategory.schemaOrConfig:
            return const Color(0xFFF472B6);
          case AppErrorCategory.deviceOrIO:
            return const Color(0xFF94A3B8);
          case AppErrorCategory.unexpectedSystem:
            return const Color(0xFFFCA5A5);
        }
    }
  }

  IconData get iconData {
    switch (severity) {
      case SnapMessageSeverity.success:
        return Icons.check_circle_rounded;
      case SnapMessageSeverity.warning:
        return Icons.warning_amber_rounded;
      case SnapMessageSeverity.info:
        return Icons.info_rounded;
      case SnapMessageSeverity.error:
        switch (category) {
          case AppErrorCategory.databaseSql:
            return Icons.storage_rounded;
          case AppErrorCategory.apiEndpoint:
            return Icons.cloud_off_rounded;
          case AppErrorCategory.networkTimeout:
            return Icons.wifi_off_rounded;
          case AppErrorCategory.authorizationPermission:
            return Icons.lock_outline_rounded;
          case AppErrorCategory.businessValidation:
            return Icons.rule_folder_outlined;
          case AppErrorCategory.schemaOrConfig:
            return Icons.settings_suggest_rounded;
          case AppErrorCategory.deviceOrIO:
            return Icons.print_disabled_rounded;
          case AppErrorCategory.unexpectedSystem:
            return Icons.bug_report_rounded;
        }
    }
  }

  String formattedBadge(bool isArabic) {
    final label = categoryLabel(isArabic);
    if (errorCode.trim().isNotEmpty) {
      return '$label • ${errorCode.trim()}';
    }
    return label;
  }

  String toClipboardReport({bool isArabic = true}) {
    final ts = timestamp.toIso8601String().replaceFirst('T', ' ').split('.').first;
    final buf = StringBuffer();
    buf.writeln(isArabic ? '=== تقرير إشعار النظام ===' : '=== System Error Report ===');
    buf.writeln('${isArabic ? 'التصنيف' : 'Category'}: ${formattedBadge(isArabic)}');
    if (title(isArabic).trim().isNotEmpty) {
      buf.writeln('${isArabic ? 'العنوان' : 'Title'}: ${title(isArabic)}');
    }
    buf.writeln('${isArabic ? 'الرسالة' : 'Message'}: $friendlyMessage');
    if (actionHint.trim().isNotEmpty) {
      buf.writeln('${isArabic ? 'الحل المقترح' : 'Hint'}: $actionHint');
    }
    if (source.trim().isNotEmpty) {
      buf.writeln('${isArabic ? 'المصدر' : 'Source'}: $source');
    }
    buf.writeln('${isArabic ? 'الوقت' : 'Time'}: $ts');
    if (originalMessage.trim().isNotEmpty) {
      buf.writeln('--- ${isArabic ? 'الرسالة التقنية الأصلية' : 'Original Technical Details'} ---');
      buf.writeln(originalMessage.trim());
    }
    return buf.toString().trim();
  }

  factory AppErrorPayload.success(String message, {String? title, bool isArabic = true}) {
    return AppErrorPayload(
      severity: SnapMessageSeverity.success,
      category: AppErrorCategory.businessValidation,
      categoryLabelAr: 'تم بنجاح',
      categoryLabelEn: 'Success',
      titleAr: title ?? 'عملية ناجحة',
      titleEn: title ?? 'Success',
      friendlyMessage: message,
    );
  }

  factory AppErrorPayload.warning(
    String message, {
    String? title,
    String? details,
    bool isArabic = true,
  }) {
    return AppErrorPayload(
      severity: SnapMessageSeverity.warning,
      category: AppErrorCategory.businessValidation,
      categoryLabelAr: 'تنبيه',
      categoryLabelEn: 'Warning',
      titleAr: title ?? 'تنبيه هام',
      titleEn: title ?? 'Warning',
      friendlyMessage: message,
      originalMessage: details ?? '',
    );
  }

  factory AppErrorPayload.info(String message, {String? title}) {
    return AppErrorPayload(
      severity: SnapMessageSeverity.info,
      category: AppErrorCategory.businessValidation,
      categoryLabelAr: 'معلومة',
      categoryLabelEn: 'Info',
      titleAr: title ?? 'إشعار',
      titleEn: title ?? 'Information',
      friendlyMessage: message,
    );
  }
}
