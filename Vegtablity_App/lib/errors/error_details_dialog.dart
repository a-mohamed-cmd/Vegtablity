import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'app_error_model.dart';

/// نافذة عرض التفاصيل التقنية الكاملة للخطأ والرسالة الأصلية مع زر النسخ
Future<void> showErrorDetailsDialog(
  BuildContext context,
  AppErrorPayload payload, {
  bool? isArabic,
}) {
  final bool rtl =
      isArabic ?? (Localizations.maybeLocaleOf(context)?.languageCode != 'en');
  return showDialog<void>(
    context: context,
    builder: (ctx) => ErrorDetailsDialog(payload: payload, isArabic: rtl),
  );
}

class ErrorDetailsDialog extends StatefulWidget {
  final AppErrorPayload payload;
  final bool isArabic;

  const ErrorDetailsDialog({
    super.key,
    required this.payload,
    this.isArabic = true,
  });

  @override
  State<ErrorDetailsDialog> createState() => _ErrorDetailsDialogState();
}

class _ErrorDetailsDialogState extends State<ErrorDetailsDialog> {
  bool _copied = false;

  Future<void> _copyFullReport() async {
    await Clipboard.setData(
      ClipboardData(text: widget.payload.toClipboardReport(isArabic: widget.isArabic)),
    );
    if (!mounted) return;
    setState(() => _copied = true);
    Future.delayed(const Duration(seconds: 2), () {
      if (mounted) setState(() => _copied = false);
    });
  }

  @override
  Widget build(BuildContext context) {
    final p = widget.payload;
    final bool isAr = widget.isArabic;
    final String ts =
        p.timestamp.toIso8601String().replaceFirst('T', ' ').split('.').first;

    return Directionality(
      textDirection: isAr ? TextDirection.rtl : TextDirection.ltr,
      child: AlertDialog(
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.white,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
        titlePadding: EdgeInsets.zero,
        contentPadding: const EdgeInsets.fromLTRB(18, 14, 18, 8),
        actionsPadding: const EdgeInsets.fromLTRB(16, 6, 16, 14),
        title: Container(
          padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 14),
          decoration: BoxDecoration(
            color: p.cardColor,
            borderRadius: const BorderRadius.vertical(top: Radius.circular(18)),
          ),
          child: Row(
            children: [
              Container(
                padding: const EdgeInsets.all(8),
                decoration: BoxDecoration(
                  color: Colors.white.withValues(alpha: 0.16),
                  borderRadius: BorderRadius.circular(10),
                ),
                child: Icon(p.iconData, color: Colors.white, size: 22),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      p.formattedBadge(isAr),
                      style: TextStyle(
                        color: p.accentColor,
                        fontSize: 12,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      p.title(isAr),
                      style: const TextStyle(
                        color: Colors.white,
                        fontSize: 15.5,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                  ],
                ),
              ),
              IconButton(
                onPressed: () => Navigator.pop(context),
                icon: const Icon(Icons.close, color: Colors.white70),
              ),
            ],
          ),
        ),
        content: SizedBox(
          width: 520,
          child: SingleChildScrollView(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              mainAxisSize: MainAxisSize.min,
              children: [
                Container(
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: const Color(0xFFF8FAFC),
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: const Color(0xFFE2E8F0)),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        isAr ? 'الرسالة المفهومة للمستخدم' : 'User Message',
                        style: const TextStyle(
                          fontSize: 11.5,
                          fontWeight: FontWeight.bold,
                          color: Color(0xFF64748B),
                        ),
                      ),
                      const SizedBox(height: 4),
                      SelectableText(
                        p.friendlyMessage,
                        style: const TextStyle(
                          fontSize: 14,
                          fontWeight: FontWeight.w600,
                          color: Color(0xFF0F172A),
                          height: 1.45,
                        ),
                      ),
                      if (p.actionHint.trim().isNotEmpty) ...[
                        const SizedBox(height: 8),
                        Container(
                          padding: const EdgeInsets.symmetric(
                              horizontal: 10, vertical: 6),
                          decoration: BoxDecoration(
                            color: const Color(0xFFFFFBEB),
                            borderRadius: BorderRadius.circular(8),
                            border: Border.all(color: const Color(0xFFFDE68A)),
                          ),
                          child: Row(
                            children: [
                              const Icon(Icons.lightbulb_outline_rounded,
                                  size: 16, color: Color(0xFFD97706)),
                              const SizedBox(width: 6),
                              Expanded(
                                child: Text(
                                  p.actionHint,
                                  style: const TextStyle(
                                    fontSize: 12,
                                    color: Color(0xFF92400E),
                                    fontWeight: FontWeight.w600,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
                const SizedBox(height: 10),
                Wrap(
                  spacing: 8,
                  runSpacing: 6,
                  children: [
                    _metaChip(Icons.schedule_rounded, ts),
                    if (p.errorCode.trim().isNotEmpty)
                      _metaChip(Icons.tag_rounded, p.errorCode.trim()),
                    if (p.source.trim().isNotEmpty)
                      _metaChip(Icons.hub_outlined, p.source.trim()),
                  ],
                ),
                const SizedBox(height: 12),
                Text(
                  isAr
                      ? 'الرسالة التقنية الأصلية (Original Server / DB Error)'
                      : 'Original Technical Message',
                  style: const TextStyle(
                    fontSize: 12,
                    fontWeight: FontWeight.bold,
                    color: Color(0xFF334155),
                  ),
                ),
                const SizedBox(height: 6),
                Container(
                  constraints: const BoxConstraints(maxHeight: 210),
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: const Color(0xFF0F172A),
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: const Color(0xFF334155)),
                  ),
                  child: SingleChildScrollView(
                    child: Directionality(
                      textDirection: TextDirection.ltr,
                      child: SelectableText(
                        p.originalMessage.trim().isNotEmpty
                            ? p.originalMessage.trim()
                            : p.friendlyMessage,
                        style: const TextStyle(
                          fontFamily: 'monospace',
                          fontSize: 12,
                          color: Color(0xFFE2E8F0),
                          height: 1.45,
                        ),
                      ),
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
        actions: [
          ElevatedButton.icon(
            onPressed: _copyFullReport,
            icon: Icon(
              _copied ? Icons.check_rounded : Icons.copy_all_rounded,
              size: 18,
            ),
            label: Text(
              _copied
                  ? (isAr ? 'تم النسخ ✓' : 'Copied ✓')
                  : (isAr ? 'نسخ الرسالة كاملة' : 'Copy Full Report'),
              style: const TextStyle(fontWeight: FontWeight.bold),
            ),
            style: ElevatedButton.styleFrom(
              backgroundColor:
                  _copied ? const Color(0xFF059669) : const Color(0xFF0F766E),
              foregroundColor: Colors.white,
              shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(10)),
            ),
          ),
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: Text(
              isAr ? 'إغلاق' : 'Close',
              style: const TextStyle(fontWeight: FontWeight.bold),
            ),
          ),
        ],
      ),
    );
  }

  Widget _metaChip(IconData icon, String text) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      decoration: BoxDecoration(
        color: const Color(0xFFF1F5F9),
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: const Color(0xFFE2E8F0)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 13.5, color: const Color(0xFF475569)),
          const SizedBox(width: 4),
          Flexible(
            child: Text(
              text,
              style: const TextStyle(
                fontSize: 11,
                color: Color(0xFF334155),
                fontWeight: FontWeight.w600,
              ),
            ),
          ),
        ],
      ),
    );
  }
}
