import 'package:flutter/material.dart';
import '../services/app_permission_service.dart';
import '../services/update_service.dart';
import '../core/localization/app_localizations.dart';
import '../errors/snap_message_service.dart';

class UpdateDialog extends StatefulWidget {
  final UpdateInfoModel updateInfo;

  const UpdateDialog({super.key, required this.updateInfo});

  static Future<void> showIfAvailable(BuildContext context, {bool showNoUpdateToast = false}) async {
    final updateService = UpdateService();
    final info = await updateService.checkForUpdate();

    if (info.hasUpdate && context.mounted) {
      showDialog(
        context: context,
        barrierDismissible: !info.isMandatory,
        builder: (ctx) => UpdateDialog(updateInfo: info),
      );
    } else if (showNoUpdateToast && context.mounted) {
      SnapMessageService.showInfo(
        context,
        context.tr('update_already_latest'),
      );
    }
  }

  @override
  State<UpdateDialog> createState() => _UpdateDialogState();
}

class _UpdateDialogState extends State<UpdateDialog> with WidgetsBindingObserver {
  final UpdateService _updateService = UpdateService();
  final AppPermissionService _permissionService = AppPermissionService();
  bool _isDownloading = false;
  double _downloadProgress = 0.0;
  String _statusText = '';
  AppInstallPermissionStatus _permStatus = AppInstallPermissionStatus.readyFallback();

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _refreshPermissions();
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) {
      _refreshPermissions();
    }
  }

  Future<void> _refreshPermissions() async {
    final status = await _permissionService.getStatus();
    if (mounted) {
      setState(() => _permStatus = status);
    }
  }

  Future<void> _grantInstallPermission() async {
    await _permissionService.requestInstallPackagesPermission();
    await _refreshPermissions();
  }

  Future<void> _grantRuntimePermissions() async {
    final updated = await _permissionService.requestSupportAndCheckInstall();
    if (mounted) {
      setState(() => _permStatus = updated);
    }
  }

  Future<void> _startDownload() async {
    // التحقق من الصلاحيات وطلبها داخل التطبيق قبل تحميل الحزمة
    if (_permissionService.isAndroid) {
      final checked = await _permissionService.requestSupportAndCheckInstall();
      if (mounted) {
        setState(() => _permStatus = checked);
      }
      if (!checked.canRequestPackageInstalls) {
        await _permissionService.requestInstallPackagesPermission();
        if (mounted) {
          SnapMessageService.showWarning(
            context,
            context.tr('update_install_permission_warn'),
          );
        }
        return;
      }
    }

    setState(() {
      _isDownloading = true;
      _downloadProgress = 0.0;
      _statusText = context.tr('update_downloading_connecting');
    });

    final result = await _updateService.downloadAndInstall(
      updateInfo: widget.updateInfo,
      onProgress: (progress) {
        if (mounted) {
          setState(() {
            _downloadProgress = progress;
            if (progress >= 1.0) {
              _statusText = context.tr('update_download_completed');
            } else {
              _statusText = '${context.tr('update_downloading_progress')} ${(progress * 100).toInt()}%';
            }
          });
        }
      },
    );

    if (!mounted) return;

    if (result == UpdateInstallResult.success) {
      setState(() {
        _isDownloading = false;
        _statusText = context.tr('update_installer_opened');
      });
      Future.delayed(const Duration(milliseconds: 1500), () {
        if (mounted) {
          Navigator.of(context).pop();
        }
      });
    } else if (result == UpdateInstallResult.missingInstallPermission) {
      await _refreshPermissions();
      if (!mounted) return;
      setState(() {
        _isDownloading = false;
        _statusText = context.tr('update_install_permission_warn');
      });
      SnapMessageService.showWarning(
        context,
        context.tr('update_install_permission_warn'),
      );
    } else {
      setState(() {
        _isDownloading = false;
        _statusText = context.tr('update_install_failed');
      });
      SnapMessageService.showWarning(
        context,
        context.tr('update_install_permission_warn'),
      );
    }
  }

  Widget _buildPermissionsTrustCard(BuildContext context) {
    if (!_permissionService.isAndroid) return const SizedBox.shrink();

    final installGranted = _permStatus.canRequestPackageInstalls;
    final runtimeReady = !_permStatus.needsRuntimePermissions;

    return Container(
      padding: const EdgeInsets.all(12),
      margin: const EdgeInsets.only(bottom: 14),
      decoration: BoxDecoration(
        color: installGranted
            ? const Color(0xFF064E3B).withValues(alpha: 0.35)
            : const Color(0xFF78350F).withValues(alpha: 0.4),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(
          color: installGranted ? const Color(0xFF10B981) : const Color(0xFFF59E0B),
          width: 1.2,
        ),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(
                installGranted ? Icons.verified_user_rounded : Icons.security_rounded,
                color: installGranted ? const Color(0xFF34D399) : const Color(0xFFFBBF24),
                size: 18,
              ),
              const SizedBox(width: 8),
              Expanded(
                child: Text(
                  context.tr('update_perm_card_title'),
                  style: const TextStyle(
                    color: Colors.white,
                    fontSize: 12.5,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              Icon(
                installGranted ? Icons.check_circle_rounded : Icons.warning_amber_rounded,
                color: installGranted ? const Color(0xFF34D399) : const Color(0xFFFBBF24),
                size: 16,
              ),
              const SizedBox(width: 6),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      context.tr('update_perm_install_source'),
                      style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.w600),
                    ),
                    Text(
                      installGranted ? context.tr('update_perm_granted') : context.tr('update_perm_required'),
                      style: TextStyle(
                        color: installGranted ? const Color(0xFFA7F3D0) : const Color(0xFFFDE68A),
                        fontSize: 11,
                      ),
                    ),
                  ],
                ),
              ),
              if (!installGranted)
                TextButton(
                  onPressed: _grantInstallPermission,
                  style: TextButton.styleFrom(
                    backgroundColor: const Color(0xFFF59E0B),
                    foregroundColor: Colors.black87,
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                    minimumSize: Size.zero,
                    tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                  ),
                  child: Text(
                    context.tr('update_perm_grant_btn'),
                    style: const TextStyle(fontSize: 11, fontWeight: FontWeight.bold),
                  ),
                ),
            ],
          ),
          if (!runtimeReady) ...[
            const SizedBox(height: 8),
            Row(
              children: [
                const Icon(Icons.notifications_active_rounded, color: Color(0xFFFBBF24), size: 16),
                const SizedBox(width: 6),
                Expanded(
                  child: Text(
                    context.tr('update_perm_runtime'),
                    style: const TextStyle(color: Colors.white70, fontSize: 11.5),
                  ),
                ),
                TextButton(
                  onPressed: _grantRuntimePermissions,
                  style: TextButton.styleFrom(
                    backgroundColor: Colors.white12,
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                    minimumSize: Size.zero,
                    tapTargetSize: MaterialTapTargetSize.shrinkWrap,
                  ),
                  child: Text(
                    context.tr('update_perm_runtime_grant'),
                    style: const TextStyle(fontSize: 11, fontWeight: FontWeight.bold),
                  ),
                ),
              ],
            ),
          ],
          if (_permStatus.isDebugSigned) ...[
            const SizedBox(height: 8),
            Text(
              context.tr('update_perm_debug_sign_note'),
              style: const TextStyle(color: Colors.white70, fontSize: 10.5, height: 1.35),
            ),
          ],
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Dialog(
      backgroundColor: const Color(0xFF1E293B),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(20),
        side: const BorderSide(color: Color(0xFF0EA5E9), width: 1.5),
      ),
      child: Container(
        padding: const EdgeInsets.all(22),
        constraints: const BoxConstraints(maxWidth: 460),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Header icon and title
            Row(
              children: [
                Container(
                  padding: const EdgeInsets.all(10),
                  decoration: BoxDecoration(
                    color: const Color(0xFF0EA5E9).withValues(alpha: 0.2),
                    borderRadius: BorderRadius.circular(12),
                  ),
                  child: const Icon(Icons.system_update_rounded, color: Color(0xFF38BDF8), size: 28),
                ),
                const SizedBox(width: 14),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        context.tr('update_title'),
                        style: const TextStyle(
                          color: Colors.white,
                          fontSize: 18,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      const SizedBox(height: 2),
                      Text(
                        '${context.tr('update_version_label')} ${widget.updateInfo.latestVersion} (${context.tr('update_current_label')} ${widget.updateInfo.currentVersion})',
                        style: const TextStyle(color: Colors.white60, fontSize: 12),
                      ),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: 16),

            // Permissions & Install Trust Readiness Card (Android)
            _buildPermissionsTrustCard(context),

            // Release Notes
            Text(
              context.tr('update_whats_new'),
              style: const TextStyle(color: Color(0xFF38BDF8), fontSize: 13, fontWeight: FontWeight.bold),
            ),
            const SizedBox(height: 8),
            Container(
              constraints: const BoxConstraints(maxHeight: 130),
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: const Color(0xFF0F172A),
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: Colors.white10),
              ),
              child: SingleChildScrollView(
                child: Text(
                  widget.updateInfo.releaseNotes.isNotEmpty
                      ? widget.updateInfo.releaseNotes
                      : context.tr('update_default_notes'),
                  style: const TextStyle(color: Colors.white70, fontSize: 13, height: 1.5),
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Progress bar
            if (_isDownloading) ...[
              LinearProgressIndicator(
                value: _downloadProgress > 0 ? _downloadProgress : null,
                backgroundColor: Colors.white12,
                valueColor: const AlwaysStoppedAnimation<Color>(Color(0xFF0EA5E9)),
                borderRadius: BorderRadius.circular(6),
                minHeight: 8,
              ),
              const SizedBox(height: 8),
              Text(
                _statusText,
                textAlign: TextAlign.center,
                style: const TextStyle(color: Color(0xFF38BDF8), fontSize: 12, fontWeight: FontWeight.w600),
              ),
              const SizedBox(height: 16),
            ],

            // Action Buttons
            if (!_isDownloading)
              Row(
                children: [
                  Expanded(
                    child: ElevatedButton.icon(
                      onPressed: _startDownload,
                      icon: const Icon(Icons.cloud_download_rounded),
                      label: Text(context.tr('update_now_btn'), style: const TextStyle(fontWeight: FontWeight.bold)),
                      style: ElevatedButton.styleFrom(
                        backgroundColor: const Color(0xFF0284C7),
                        foregroundColor: Colors.white,
                        padding: const EdgeInsets.symmetric(vertical: 12),
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                      ),
                    ),
                  ),
                  if (!widget.updateInfo.isMandatory) ...[
                    const SizedBox(width: 10),
                    TextButton(
                      onPressed: () => Navigator.of(context).pop(),
                      child: Text(context.tr('update_later_btn'), style: const TextStyle(color: Colors.white54)),
                    ),
                  ],
                ],
              ),
          ],
        ),
      ),
    );
  }
}
