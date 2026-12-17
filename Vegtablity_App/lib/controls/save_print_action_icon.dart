import 'package:flutter/material.dart';

/// أيقونة موحّدة لزر الحفظ والطباعة المدمج في الشريط العلوي (`AppBar.actions`).
class SavePrintActionIcon extends StatelessWidget {
  final bool isBusy;
  final Color badgeBgColor;
  final Color badgeIconColor;

  const SavePrintActionIcon({
    super.key,
    this.isBusy = false,
    this.badgeBgColor = const Color(0xFF0F766E),
    this.badgeIconColor = Colors.amberAccent,
  });

  @override
  Widget build(BuildContext context) {
    if (isBusy) {
      return const SizedBox(
        width: 18,
        height: 18,
        child: CircularProgressIndicator(
          strokeWidth: 2,
          color: Colors.white,
        ),
      );
    }
    return SizedBox(
      width: 26,
      height: 26,
      child: Stack(
        clipBehavior: Clip.none,
        children: [
          const Center(
            child: Icon(
              Icons.save_rounded,
              size: 22,
              color: Colors.white,
            ),
          ),
          Positioned(
            right: -2,
            bottom: -2,
            child: Container(
              padding: const EdgeInsets.all(1.5),
              decoration: BoxDecoration(
                color: badgeBgColor,
                shape: BoxShape.circle,
              ),
              child: Icon(
                Icons.print_rounded,
                size: 11,
                color: badgeIconColor,
              ),
            ),
          ),
        ],
      ),
    );
  }
}
