import 'dart:io';
import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';

/// حالة صلاحيات تثبيت التحديثات والثقة على أجهزة أندرويد.
class AppInstallPermissionStatus {
  final bool canRequestPackageInstalls;
  final bool hasNotificationPermission;
  final bool hasStoragePermission;
  final bool isDebugSigned;
  final int sdkInt;

  const AppInstallPermissionStatus({
    required this.canRequestPackageInstalls,
    required this.hasNotificationPermission,
    required this.hasStoragePermission,
    required this.isDebugSigned,
    required this.sdkInt,
  });

  factory AppInstallPermissionStatus.readyFallback() {
    return const AppInstallPermissionStatus(
      canRequestPackageInstalls: true,
      hasNotificationPermission: true,
      hasStoragePermission: true,
      isDebugSigned: false,
      sdkInt: 0,
    );
  }

  bool get isReadyToInstall => canRequestPackageInstalls && hasStoragePermission;

  bool get needsRuntimePermissions => !hasNotificationPermission || !hasStoragePermission;
}

/// خدمة فحص وطلب صلاحيات الوصول وتثبيت التحديثات على نظام أندرويد من داخل التطبيق.
class AppPermissionService {
  static const MethodChannel _channel = MethodChannel('com.vegtablity/app_permissions');

  bool get isAndroid => !kIsWeb && Platform.isAndroid;

  Future<AppInstallPermissionStatus> getStatus() async {
    if (!isAndroid) return AppInstallPermissionStatus.readyFallback();
    try {
      final raw = await _channel.invokeMapMethod<String, dynamic>('getPermissionStatus');
      if (raw == null) return AppInstallPermissionStatus.readyFallback();
      return AppInstallPermissionStatus(
        canRequestPackageInstalls: raw['canRequestPackageInstalls'] == true,
        hasNotificationPermission: raw['hasNotificationPermission'] != false,
        hasStoragePermission: raw['hasStoragePermission'] != false,
        isDebugSigned: raw['isDebugSigned'] == true,
        sdkInt: (raw['sdkInt'] is num) ? (raw['sdkInt'] as num).toInt() : 0,
      );
    } catch (e) {
      debugPrint('AppPermissionService.getStatus error: $e');
      return AppInstallPermissionStatus.readyFallback();
    }
  }

  Future<bool> requestInstallPackagesPermission() async {
    if (!isAndroid) return true;
    try {
      final ok = await _channel.invokeMethod<bool>('requestInstallPackagesPermission');
      return ok == true;
    } catch (e) {
      debugPrint('requestInstallPackagesPermission error: $e');
      return false;
    }
  }

  Future<bool> requestNotificationPermission() async {
    if (!isAndroid) return true;
    try {
      final ok = await _channel.invokeMethod<bool>('requestNotificationPermission');
      return ok == true;
    } catch (e) {
      debugPrint('requestNotificationPermission error: $e');
      return false;
    }
  }

  Future<bool> requestStoragePermission() async {
    if (!isAndroid) return true;
    try {
      final ok = await _channel.invokeMethod<bool>('requestStoragePermission');
      return ok == true;
    } catch (e) {
      debugPrint('requestStoragePermission error: $e');
      return false;
    }
  }

  Future<bool> openAppSettings() async {
    if (!isAndroid) return false;
    try {
      final ok = await _channel.invokeMethod<bool>('openAppSettings');
      return ok == true;
    } catch (e) {
      debugPrint('openAppSettings error: $e');
      return false;
    }
  }

  /// يطلب الأذونات الداعمة (التنبيهات والتخزين إن لزم) ثم يتحقق من صلاحية تثبيت الحزم.
  Future<AppInstallPermissionStatus> requestSupportAndCheckInstall() async {
    if (!isAndroid) return AppInstallPermissionStatus.readyFallback();
    var status = await getStatus();
    if (!status.hasNotificationPermission) {
      await requestNotificationPermission();
    }
    if (!status.hasStoragePermission) {
      await requestStoragePermission();
    }
    status = await getStatus();
    return status;
  }
}
