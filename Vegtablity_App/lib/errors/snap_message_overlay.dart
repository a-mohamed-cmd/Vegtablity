import 'dart:async';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'app_error_model.dart';

/// شريط SnapMessage عائم وتفاعلي يميز نوع الخطأ ويوفر زرَي (عرض التفاصيل) و(نسخ الرسالة)
class SnapMessageOverlayCard extends StatefulWidget {
  final AppErrorPayload payload;
  final bool isArabic;
  final Duration duration;
  final VoidCallback onDismiss;
  final VoidCallback onShowDetails;

  const SnapMessageOverlayCard({
    super.key,
    required this.payload,
    required this.isArabic,
    required this.duration,
    required this.onDismiss,
    required this.onShowDetails,
  });

  @override
  State<SnapMessageOverlayCard> createState() => _SnapMessageOverlayCardState();
}

class _SnapMessageOverlayCardState extends State<SnapMessageOverlayCard>
    with SingleTickerProviderStateMixin {
  late final AnimationController _animController;
  late final Animation<Offset> _slideAnim;
  late final Animation<double> _fadeAnim;
  Timer? _autoTimer;
  bool _copied = false;

  @override
  void initState() {
    super.initState();
    _animController = AnimationController(
      vsync: this,
      duration: const Duration(milliseconds: 240),
    );
    _slideAnim = Tween<Offset>(
      begin: const Offset(0, 0.35),
      end: Offset.zero,
    ).animate(CurvedAnimation(parent: _animController, curve: Curves.easeOutCubic));
    _fadeAnim = CurvedAnimation(parent: _animController, curve: Curves.easeOut);

    _animController.forward();
    _startTimer();
  }

  void _startTimer() {
    _autoTimer?.cancel();
    _autoTimer = Timer(widget.duration, _handleClose);
  }

  void _pauseTimer() {
    _autoTimer?.cancel();
  }

  Future<void> _handleClose() async {
    _autoTimer?.cancel();
    if (!mounted) return;
    await _animController.reverse();
    if (mounted) widget.onDismiss();
  }

  Future<void> _handleCopy() async {
    _pauseTimer();
    await Clipboard.setData(
      ClipboardData(text: widget.payload.toClipboardReport(isArabic: widget.isArabic)),
    );
    if (!mounted) return;
    setState(() => _copied = true);
    _autoTimer = Timer(const Duration(milliseconds: 1500), _handleClose);
  }

  @override
  void dispose() {
    _autoTimer?.cancel();
    _animController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final p = widget.payload;
    final bool isAr = widget.isArabic;
    final bool showActionButtons = p.isError || p.hasTechnicalDetails;

    return SafeArea(
      child: Align(
        alignment: Alignment.bottomCenter,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(14, 0, 14, 18),
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 680),
            child: MouseRegion(
              onEnter: (_) => _pauseTimer(),
              onExit: (_) => _startTimer(),
              child: FadeTransition(
                opacity: _fadeAnim,
                child: SlideTransition(
                  position: _slideAnim,
                  child: Material(
                    color: Colors.transparent,
                    child: Directionality(
                      textDirection: isAr ? TextDirection.rtl : TextDirection.ltr,
                      child: Container(
                        decoration: BoxDecoration(
                          color: p.cardColor,
                          borderRadius: BorderRadius.circular(16),
                          border: Border.all(
                            color: p.accentColor.withValues(alpha: 0.75),
                            width: 1.4,
                          ),
                          boxShadow: [
                            BoxShadow(
                              color: Colors.black.withValues(alpha: 0.28),
                              blurRadius: 18,
                              offset: const Offset(0, 6),
                            ),
                          ],
                        ),
                        child: ClipRRect(
                          borderRadius: BorderRadius.circular(15),
                          child: IntrinsicHeight(
                            child: Row(
                              crossAxisAlignment: CrossAxisAlignment.stretch,
                              children: [
                                Container(width: 6, color: p.accentColor),
                                Expanded(
                                  child: Padding(
                                    padding: const EdgeInsets.fromLTRB(14, 11, 14, 11),
                                    child: Column(
                                      mainAxisSize: MainAxisSize.min,
                                      crossAxisAlignment: CrossAxisAlignment.start,
                                      children: [
                                        Row(
                                          children: [
                                            Container(
                                              padding: const EdgeInsets.symmetric(
                                                  horizontal: 8, vertical: 3),
                                              decoration: BoxDecoration(
                                                color: Colors.black.withValues(alpha: 0.24),
                                                borderRadius: BorderRadius.circular(7),
                                                border: Border.all(
                                                    color: Colors.white.withValues(alpha: 0.22)),
                                              ),
                                              child: Row(
                                                mainAxisSize: MainAxisSize.min,
                                                children: [
                                                  Icon(p.iconData,
                                                      color: p.accentColor, size: 14.5),
                                                  const SizedBox(width: 5),
                                                  Text(
                                                    p.formattedBadge(isAr),
                                                    style: const TextStyle(
                                                      color: Colors.white,
                                                      fontSize: 11,
                                                      fontWeight: FontWeight.bold,
                                                    ),
                                                  ),
                                                ],
                                              ),
                                            ),
                                            const Spacer(),
                                            InkWell(
                                              borderRadius: BorderRadius.circular(8),
                                              onTap: _handleClose,
                                              child: const Padding(
                                                padding: EdgeInsets.all(4),
                                                child: Icon(Icons.close_rounded,
                                                    color: Colors.white70, size: 18),
                                              ),
                                            ),
                                          ],
                                        ),
                                        const SizedBox(height: 7),
                                        Text(
                                          p.friendlyMessage,
                                          maxLines: 4,
                                          overflow: TextOverflow.ellipsis,
                                          style: const TextStyle(
                                            color: Colors.white,
                                            fontSize: 13.5,
                                            fontWeight: FontWeight.w600,
                                            height: 1.38,
                                          ),
                                        ),
                                        if (showActionButtons) ...[
                                          const SizedBox(height: 9),
                                          Wrap(
                                            spacing: 8,
                                            runSpacing: 6,
                                            children: [
                                              _actionChipButton(
                                                icon: Icons.article_outlined,
                                                label: isAr ? 'عرض التفاصيل' : 'Show Details',
                                                onTap: () {
                                                  _pauseTimer();
                                                  widget.onShowDetails();
                                                },
                                              ),
                                              _actionChipButton(
                                                icon: _copied
                                                    ? Icons.check_rounded
                                                    : Icons.copy_all_rounded,
                                                label: _copied
                                                    ? (isAr ? 'تم النسخ ✓' : 'Copied ✓')
                                                    : (isAr ? 'نسخ الرسالة' : 'Copy Message'),
                                                highlighted: _copied,
                                                onTap: _handleCopy,
                                              ),
                                            ],
                                          ),
                                        ],
                                      ],
                                    ),
                                  ),
                                ),
                              ],
                            ),
                          ),
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _actionChipButton({
    required IconData icon,
    required String label,
    required VoidCallback onTap,
    bool highlighted = false,
  }) {
    return InkWell(
      borderRadius: BorderRadius.circular(8),
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5.5),
        decoration: BoxDecoration(
          color: highlighted
              ? const Color(0xFF059669)
              : Colors.white.withValues(alpha: 0.16),
          borderRadius: BorderRadius.circular(8),
          border: Border.all(color: Colors.white.withValues(alpha: 0.28)),
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, color: Colors.white, size: 14.5),
            const SizedBox(width: 5),
            Text(
              label,
              style: const TextStyle(
                color: Colors.white,
                fontSize: 12,
                fontWeight: FontWeight.bold,
              ),
            ),
          ],
        ),
      ),
    );
  }
}
