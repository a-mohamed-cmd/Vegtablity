import 'package:flutter/material.dart';
import '../core/utils/app_snackbar.dart';
import 'app_error_model.dart';
import 'error_details_dialog.dart';
import 'snap_message_overlay.dart';
import 'unified_error_translator.dart';

/// مفتاح ملاحة عالمي لتمكين عرض الـ SnapMessage فوق كافة النوافذ والحوارات
final GlobalKey<NavigatorState> rootNavigatorKey = GlobalKey<NavigatorState>();

/// خدمة العرض المركزية لرسائل النجاح والتحذير والأخطاء عبر نظام SnapMessage
class SnapMessageService {
  SnapMessageService._();

  static OverlayEntry? _activeEntry;

  static void dismissCurrent() {
    try {
      _activeEntry?.remove();
    } catch (_) {}
    _activeEntry = null;
  }

  static bool _resolveArabic(BuildContext? context, bool? isArabic) {
    if (isArabic != null) return isArabic;
    if (context != null && context.mounted) {
      return Localizations.maybeLocaleOf(context)?.languageCode != 'en';
    }
    final navCtx = rootNavigatorKey.currentContext;
    if (navCtx != null && navCtx.mounted) {
      return Localizations.maybeLocaleOf(navCtx)?.languageCode != 'en';
    }
    return true;
  }

  static OverlayState? _resolveOverlay(BuildContext? context) {
    if (context != null && context.mounted) {
      final ov = Overlay.maybeOf(context, rootOverlay: true);
      if (ov != null) return ov;
    }
    return rootNavigatorKey.currentState?.overlay;
  }

  static Duration _defaultDurationFor(AppErrorPayload payload) {
    if (payload.severity == SnapMessageSeverity.error) {
      return const Duration(seconds: 7);
    }
    if (payload.severity == SnapMessageSeverity.warning) {
      return const Duration(milliseconds: 2500);
    }
    return const Duration(milliseconds: 1500);
  }

  static void showPayload(
    BuildContext? context,
    AppErrorPayload payload, {
    bool? isArabic,
    Duration? duration,
  }) {
    final bool rtl = _resolveArabic(context, isArabic);
    final overlay = _resolveOverlay(context);
    final Duration displayDuration = duration ?? _defaultDurationFor(payload);

    if (overlay == null) {
      // Fallback آمن عبر ScaffoldMessenger إذا لم تتوفر طبقة Overlay بعد
      final messenger = (context != null && context.mounted)
          ? ScaffoldMessenger.maybeOf(context)
          : rootScaffoldMessengerKey.currentState;
      final target = messenger ?? rootScaffoldMessengerKey.currentState;
      if (target == null) return;
      target
        ..hideCurrentSnackBar()
        ..showSnackBar(
          SnackBar(
            behavior: SnackBarBehavior.floating,
            backgroundColor: payload.cardColor,
            duration: displayDuration,
            content: Text(payload.friendlyMessage),
          ),
        );
      return;
    }

    dismissCurrent();

    late final OverlayEntry entry;
    entry = OverlayEntry(
      builder: (overlayCtx) => SnapMessageOverlayCard(
        payload: payload,
        isArabic: rtl,
        duration: displayDuration,
        onDismiss: () {
          if (_activeEntry == entry) {
            dismissCurrent();
          } else {
            try {
              entry.remove();
            } catch (_) {}
          }
        },
        onShowDetails: () {
          if (_activeEntry == entry) {
            dismissCurrent();
          }
          final dialogCtx = rootNavigatorKey.currentContext ??
              ((context != null && context.mounted) ? context : overlayCtx);
          if (dialogCtx.mounted) {
            showErrorDetailsDialog(dialogCtx, payload, isArabic: rtl);
          }
        },
      ),
    );

    _activeEntry = entry;
    overlay.insert(entry);
  }

  static void showError(
    BuildContext? context,
    dynamic error, {
    String? prefix,
    String? operationSource,
    bool? isArabic,
  }) {
    final bool rtl = _resolveArabic(context, isArabic);
    final payload = UnifiedErrorTranslator.translate(
      error,
      prefix: prefix,
      operationSource: operationSource,
      isArabic: rtl,
    );
    showPayload(context, payload, isArabic: rtl);
  }

  static void showErrorMessage(
    BuildContext? context,
    String message, {
    String? originalMessage,
    AppErrorCategory category = AppErrorCategory.businessValidation,
    String? errorCode,
    String? source,
    String? hint,
    bool? isArabic,
  }) {
    final bool rtl = _resolveArabic(context, isArabic);
    final meta = UnifiedErrorTranslator.categoryMetadata(category);
    final payload = AppErrorPayload(
      severity: SnapMessageSeverity.error,
      category: category,
      categoryLabelAr: meta.labelAr,
      categoryLabelEn: meta.labelEn,
      titleAr: meta.defaultTitleAr,
      titleEn: meta.defaultTitleEn,
      friendlyMessage: message,
      originalMessage: originalMessage ?? message,
      errorCode: errorCode ?? '',
      actionHint: hint ?? '',
      source: source ?? '',
    );
    showPayload(context, payload, isArabic: rtl);
  }

  static void showSuccess(
    BuildContext? context,
    String message, {
    String? title,
    bool? isArabic,
  }) {
    final bool rtl = _resolveArabic(context, isArabic);
    showPayload(
      context,
      AppErrorPayload.success(message, title: title, isArabic: rtl),
      isArabic: rtl,
    );
  }

  static void showWarning(
    BuildContext? context,
    String message, {
    String? title,
    String? details,
    bool? isArabic,
  }) {
    final bool rtl = _resolveArabic(context, isArabic);
    showPayload(
      context,
      AppErrorPayload.warning(message, title: title, details: details, isArabic: rtl),
      isArabic: rtl,
    );
  }

  static void showInfo(
    BuildContext? context,
    String message, {
    String? title,
    bool? isArabic,
  }) {
    final bool rtl = _resolveArabic(context, isArabic);
    showPayload(
      context,
      AppErrorPayload.info(message, title: title),
      isArabic: rtl,
    );
  }
}
