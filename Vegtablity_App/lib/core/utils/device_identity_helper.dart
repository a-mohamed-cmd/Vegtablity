import 'dart:io';
import 'dart:math';
import 'package:flutter/services.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// يوفر اسم الجهاز الحقيقي ومفاتيح الطلب الفريدة (ClientRequestId) لمنع تكرار الفواتير.
class DeviceIdentityHelper {
  static const MethodChannel _channel =
      MethodChannel('com.vegtablity/app_permissions');
  static String? _cachedDeviceName;
  static final Random _rand = Random();

  static Future<String> getDeviceName() async {
    if (_cachedDeviceName != null && _cachedDeviceName!.isNotEmpty) {
      return _cachedDeviceName!;
    }

    try {
      final prefs = await SharedPreferences.getInstance();
      final customAlias = prefs.getString('device_display_name')?.trim();
      if (customAlias != null && customAlias.isNotEmpty) {
        _cachedDeviceName = customAlias;
        return _cachedDeviceName!;
      }

      if (Platform.isAndroid) {
        try {
          final String? nativeName =
              await _channel.invokeMethod<String>('getDeviceName');
          if (nativeName != null && nativeName.trim().isNotEmpty) {
            _cachedDeviceName = nativeName.trim();
            return _cachedDeviceName!;
          }
        } catch (_) {}
      }

      final host = Platform.localHostname.trim();
      if (host.isNotEmpty) {
        _cachedDeviceName = host;
        return _cachedDeviceName!;
      }

      final cachedHwid = prefs.getString('machine_hwid')?.trim();
      if (cachedHwid != null && cachedHwid.isNotEmpty) {
        _cachedDeviceName = 'POS-$cachedHwid';
        return _cachedDeviceName!;
      }
    } catch (_) {}

    _cachedDeviceName = 'POS-Device';
    return _cachedDeviceName!;
  }

  /// يولد معرف طلب فريد بطول 32 خانة لمنع التكرار عند النقر المزدوج أو إعادة الإرسال.
  static String newRequestId() {
    final micros = DateTime.now().microsecondsSinceEpoch.toRadixString(16);
    final randHex = List.generate(
      12,
      (_) => _rand.nextInt(16).toRadixString(16),
    ).join();
    return '$micros$randHex';
  }
}
