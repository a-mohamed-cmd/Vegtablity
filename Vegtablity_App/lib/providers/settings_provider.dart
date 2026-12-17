import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../services/api_service.dart';

class SettingsProvider with ChangeNotifier {
  final ApiService _apiService;
  
  Map<String, dynamic>? _companySettings;
  String _currencySymbol = "د.ك";
  bool _isLoading = false;
  String? _cachedCompanyName;
  bool _cachedEnableDailyOrders = false;
  bool _cachedUseCustomInvoiceDesign = false;
  bool _cachedIsProductionMode = false;
  String? _cachedDeliverySystemMode;
  String? _cachedCashSaleMode;
  Map<String, dynamic>? _inventoryCostingSettings;
  bool _cachedFilterTransferByWarehouseStock = true;

  SettingsProvider(this._apiService) {
    _loadCachedSettings();
    fetchSettings();
  }

  Map<String, dynamic>? get companySettings => _companySettings;
  Map<String, dynamic>? get inventoryCostingSettings => _inventoryCostingSettings;
  String get currencySymbol => _currencySymbol;
  bool get isLoading => _isLoading;

  bool get filterTransferProductsByWarehouseStock {
    if (_inventoryCostingSettings != null &&
        _inventoryCostingSettings!.containsKey('FilterTransferProductsByWarehouseStock')) {
      final val = _inventoryCostingSettings!['FilterTransferProductsByWarehouseStock'];
      if (val is bool) return val;
      if (val is num) return val == 1;
      return val?.toString().toLowerCase() == 'true' || val?.toString() == '1';
    }
    return _cachedFilterTransferByWarehouseStock;
  }

  String get companyName {
    if (_companySettings != null) {
      for (final entry in _companySettings!.entries) {
        final key = entry.key.toString().toLowerCase().replaceAll('_', '');
        if (key == 'companyname' || key == 'name') {
          final val = entry.value;
          if (val != null && val.toString().trim().isNotEmpty) {
            return val.toString().trim();
          }
        }
      }
    }
    return _cachedCompanyName ?? '';
  }

  Future<void> _loadCachedSettings() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      _cachedCompanyName = prefs.getString('cached_company_name');
      _cachedEnableDailyOrders = prefs.getBool('cached_enable_daily_orders') ?? false;
      _cachedUseCustomInvoiceDesign = prefs.getBool('cached_use_custom_invoice_design') ?? false;
      _cachedIsProductionMode = prefs.getBool('cached_is_production_mode') ?? false;
      _cachedDeliverySystemMode = prefs.getString('cached_delivery_system_mode');
      _cachedCashSaleMode = prefs.getString('cash_sale_mode');
      _cachedFilterTransferByWarehouseStock =
          prefs.getBool('cached_filter_transfer_by_warehouse_stock') ?? true;
      final savedCurrency = prefs.getString('currency_symbol') ??
          prefs.getString('cached_currency_symbol');
      if (savedCurrency != null && savedCurrency.trim().isNotEmpty) {
        _currencySymbol = savedCurrency.trim();
      }
      notifyListeners();
    } catch (_) {}
  }

  bool get isProductionMode {
    if (_companySettings != null) {
      for (final entry in _companySettings!.entries) {
        final key = entry.key.toString().toLowerCase().replaceAll('_', '');
        if (key == 'productionmode') {
          final val = entry.value;
          if (val != null) {
            if (val is bool) return val;
            if (val is num) return val == 1;
            final s = val.toString().toLowerCase().trim();
            return s == '1' || s == 'true';
          }
        }
      }
    }
    return _cachedIsProductionMode;
  }

  bool get useCustomInvoiceDesign {
    if (_companySettings != null) {
      for (final entry in _companySettings!.entries) {
        final key = entry.key.toString().toLowerCase().replaceAll('_', '');
        if (key == 'usecustominvoicedesign') {
          final val = entry.value;
          if (val != null) {
            if (val is bool) return val;
            if (val is num) return val == 1;
            final s = val.toString().toLowerCase().trim();
            return s == '1' || s == 'true';
          }
        }
      }
    }
    return _cachedUseCustomInvoiceDesign;
  }

  bool get enableDailyOrders {
    if (_companySettings != null) {
      for (final entry in _companySettings!.entries) {
        final key = entry.key.toString().toLowerCase().replaceAll('_', '');
        if (key == 'enabledailyorders' || key == 'enabledeliveryorders') {
          final val = entry.value;
          if (val != null) {
            if (val is bool) return val;
            if (val is num) return val == 1;
            final s = val.toString().toLowerCase().trim();
            return s == '1' || s == 'true';
          }
        }
      }
    }
    return _cachedEnableDailyOrders;
  }

  bool _readCompanyBool(List<String> targetKeys) {
    if (_companySettings != null) {
      for (final entry in _companySettings!.entries) {
        final key = entry.key.toString().toLowerCase().replaceAll('_', '');
        if (targetKeys.contains(key)) {
          final val = entry.value;
          if (val is bool) return val;
          if (val is num) return val == 1;
          final s = val?.toString().toLowerCase().trim() ?? '';
          return s == '1' || s == 'true';
        }
      }
    }
    return false;
  }

  bool get hasAnyPaymentGatewayEnabled =>
      _readCompanyBool(['enabletapintegration']) ||
      _readCompanyBool(['enablemyfatoorahintegration']) ||
      _readCompanyBool(['enableupaymentsintegration']);

  bool get enableTalabatIntegration =>
      _readCompanyBool(['enabletalabatintegration']);

  String? get deliverySystemMode {
    if (_companySettings != null) {
      for (final entry in _companySettings!.entries) {
        final key = entry.key.toString().toLowerCase().replaceAll('_', '');
        if (key == 'deliverysystemmode' || key == 'deliveryschedulemode') {
          final val = entry.value;
          if (val != null && val.toString().trim().isNotEmpty) {
            return val.toString().trim();
          }
        }
      }
    }
    return _cachedDeliverySystemMode;
  }

  /// الوضع الموحّد لتوصيل الطلبات ('temp_order' أو 'direct')
  String get resolvedDeliveryMode {
    final dbMode = deliverySystemMode;
    if (dbMode != null && dbMode.isNotEmpty) {
      return dbMode.trim().toLowerCase();
    }
    return (_cachedCashSaleMode ?? 'direct').trim().toLowerCase();
  }

  /// يظهر كارت بيانات توصيل العميل في شاشة الفاتورة فقط عند وضع temp_order ويختفي عند وضع direct
  bool get isTempOrderDeliveryMode => resolvedDeliveryMode == 'temp_order';

  Future<void> fetchSettings() async {
    _isLoading = true;
    notifyListeners();

    try {
      final response = await _apiService.getCompanySettings();
      if (response.statusCode == 200) {
        final data = response.data;
        if (data != null) {
          _companySettings = Map<String, dynamic>.from(data);
          
          final prefs = await SharedPreferences.getInstance();
          if (companyName.isNotEmpty) {
            await prefs.setString('cached_company_name', companyName);
          }
          await prefs.setBool('cached_enable_daily_orders', enableDailyOrders);
          await prefs.setBool('cached_use_custom_invoice_design', useCustomInvoiceDesign);
          await prefs.setBool('cached_is_production_mode', isProductionMode);
          if (deliverySystemMode != null) {
            await prefs.setString('cached_delivery_system_mode', deliverySystemMode!);
          }

          if (data['CurrencySymbol'] != null) {
            String rawCurrency = data['CurrencySymbol'].toString();
            // Extract main currency (before '/')
            if (rawCurrency.contains('/')) {
              _currencySymbol = rawCurrency.split('/')[0].trim();
            } else {
              _currencySymbol = rawCurrency.trim();
            }
            if (_currencySymbol.isNotEmpty) {
              await prefs.setString('currency_symbol', _currencySymbol);
              await prefs.setString('cached_currency_symbol', _currencySymbol);
            }
          }
        }
      }
    } catch (e) {
      debugPrint("Error fetching company settings: $e");
    }

    try {
      final invRes = await _apiService.getInventoryCostingSettings();
      if (invRes.statusCode == 200 && invRes.data is Map) {
        _inventoryCostingSettings = Map<String, dynamic>.from(invRes.data as Map);
        final prefs = await SharedPreferences.getInstance();
        await prefs.setBool('cached_filter_transfer_by_warehouse_stock',
            filterTransferProductsByWarehouseStock);
      }
    } catch (_) {
      // Fallback آمن إذا لم تُحدّث نقطة النهاية في الخادم القديم
    } finally {
      _isLoading = false;
      notifyListeners();
    }
  }
}
