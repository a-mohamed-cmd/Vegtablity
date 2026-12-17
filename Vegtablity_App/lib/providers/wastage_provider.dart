import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../core/utils/app_snackbar.dart';
import '../services/api_service.dart';
import '../services/offline_sync_service.dart';
import '../models/inventory_model.dart';

class WastageProvider extends ChangeNotifier {
  final ApiService _apiService;
  final List<WastageItem> _items = [];
  List<Map<String, dynamic>> _warehouses = [];
  List<Map<String, dynamic>> _availableProducts = [];
  int _selectedWarehouseId = 1;
  String _selectedWarehouseName = 'المستودع الرئيسي';
  bool _isLoading = false;
  String? _errorMessage;
  String? _successMessage;

  WastageProvider(this._apiService) {
    loadWarehouses();
  }

  List<WastageItem> get items => _items;
  ApiService get apiService => _apiService;
  List<Map<String, dynamic>> get warehouses => _warehouses;
  List<Map<String, dynamic>> get availableProducts => _availableProducts;
  int get selectedWarehouseId => _selectedWarehouseId;
  String get selectedWarehouseName => _selectedWarehouseName;
  bool get isLoading => _isLoading;
  String? get errorMessage => _errorMessage;
  String? get successMessage => _successMessage;

  double get totalCost => _items.fold(0.0, (sum, item) => sum + item.totalCost);

  void selectWarehouse(int id, String name) {
    _selectedWarehouseId = id;
    _selectedWarehouseName = name;
    // Clear items when warehouse changes to prevent inconsistent cost/stock mappings
    _items.clear();
    loadWarehouseProducts();
    notifyListeners();
  }

  Future<void> loadWarehouseProducts() async {
    try {
      final res = await _apiService.getProductsForRecipeIngredients(
        warehouseId: _selectedWarehouseId,
        includeManufactured: true,
        onlyPositiveStock: true,
      );
      if (res.statusCode == 200 && res.data is List) {
        _availableProducts = List<Map<String, dynamic>>.from(res.data as List);
        notifyListeners();
      }
    } catch (_) {}
  }

  Future<void> loadWarehouses() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final int? cachedWhId = prefs.getInt('selected_warehouse_id');
      final String? cachedWhName = prefs.getString('selected_warehouse_name');

      final response = await _apiService.getWarehouses();
      if (response.statusCode == 200) {
        _warehouses = List<Map<String, dynamic>>.from(response.data);
        if (_warehouses.isNotEmpty) {
          if (cachedWhId != null && _warehouses.any((w) => w['WarehouseID'] == cachedWhId)) {
            _selectedWarehouseId = cachedWhId;
            _selectedWarehouseName = cachedWhName ?? 'المستودع الرئيسي';
          } else {
            final defaultWh = _warehouses.first;
            _selectedWarehouseId = defaultWh['WarehouseID'] ?? 1;
            _selectedWarehouseName = defaultWh['WarehouseName'] ?? 'المستودع الرئيسي';
          }
        }
        notifyListeners();
        loadWarehouseProducts();
      }
    } catch (e) {
      // Fallback local defaults
      _warehouses = [
        {'WarehouseID': 1, 'WarehouseName': 'المستودع الرئيسي'},
        {'WarehouseID': 2, 'WarehouseName': 'مستودع الخضار'},
      ];
      notifyListeners();
    }
  }

  Future<bool> searchAndAddProductByBarcode(String barcode) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final prodRes = await _apiService.getProductByBarcode(barcode);
      if (prodRes.statusCode == 200) {
        final product = prodRes.data;
        final productId = product['ProductID'] as int;
        
        // Fetch current cost and stock for warehouse
        double costPrice = (product['PurchasePrice'] as num?)?.toDouble() ?? 0.0;
        double stockQty = 0.0;
        try {
          final stockRes = await _apiService.getProductStockCost(productId, _selectedWarehouseId);
          if (stockRes.statusCode == 200) {
            costPrice = (stockRes.data['CostPrice'] as num?)?.toDouble() ?? costPrice;
            stockQty = (stockRes.data['StockQuantity'] as num?)?.toDouble() ?? 0.0;
          }
        } catch (_) {}

        addProductDirectly(product, costPrice, stockBefore: stockQty);
        _isLoading = false;
        notifyListeners();
        return true;
      }
    } catch (e) {
      // Offline fallback
      _addMockupProduct(barcode);
    }

    _isLoading = false;
    notifyListeners();
    return false;
  }

  double quantityForProduct(int productID) {
    for (final item in _items) {
      if (item.productID == productID) return item.quantity;
    }
    return 0.0;
  }

  void addProductDirectly(Map<String, dynamic> product, double costPrice, {double stockBefore = 0.0}) {
    final int productId = product['ProductID'] as int;
    final existingIndex = _items.indexWhere((item) => item.productID == productId);
    
    if (existingIndex != -1) {
      _items[existingIndex].quantity += 1;
    } else {
      _items.add(WastageItem(
        productID: productId,
        productName: product['ProductName'] ?? 'صنف غير معروف',
        barcode: product['Barcode'] ?? '',
        unitName: product['UnitName'] ?? 'حبه',
        quantity: 1.0,
        costPrice: costPrice,
        stockBefore: stockBefore,
      ));
    }
    notifyListeners();
  }

  void _addMockupProduct(String barcode) {
    final existingIndex = _items.indexWhere((item) => item.barcode == barcode);
    if (existingIndex != -1) {
      _items[existingIndex].quantity += 1;
    } else {
      _items.add(WastageItem(
        productID: DateTime.now().millisecondsSinceEpoch % 100000,
        productName: 'صنف تجريبي ($barcode)',
        barcode: barcode,
        unitName: 'حبه',
        quantity: 1.0,
        costPrice: 10.0,
      ));
    }
  }

  void updateQuantity(int productID, double qty, {bool removeIfZero = false}) {
    final index = _items.indexWhere((item) => item.productID == productID);
    if (index != -1) {
      if (qty <= 0 && removeIfZero) {
        _items.removeAt(index);
      } else {
        _items[index].quantity = qty < 0 ? 0.0 : qty;
      }
      notifyListeners();
    }
  }

  void updateCostPrice(int productID, double price) {
    final index = _items.indexWhere((item) => item.productID == productID);
    if (index != -1 && price >= 0) {
      _items[index].costPrice = price;
      notifyListeners();
    }
  }

  void updateStockBefore(int productID, double stock) {
    final index = _items.indexWhere((item) => item.productID == productID);
    if (index != -1) {
      _items[index].stockBefore = stock;
      notifyListeners();
    }
  }

  void removeItem(int productID) {
    _items.removeWhere((item) => item.productID == productID);
    notifyListeners();
  }

  void clear() {
    _items.clear();
    _errorMessage = null;
    _successMessage = null;
    notifyListeners();
  }

  Future<int?> submitWastage(String notes) async {
    if (_items.isEmpty) {
      _errorMessage = 'سلة الهوالك فارغة';
      notifyListeners();
      return null;
    }
    if (_items.any((i) => i.quantity <= 0)) {
      _errorMessage = 'يجب أن تكون الكمية أكبر من صفر لجميع الأصناف';
      notifyListeners();
      return null;
    }

    _isLoading = true;
    _errorMessage = null;
    _successMessage = null;
    notifyListeners();

    final payload = {
      'WastageID': 0,
      'WastageDate': DateTime.now().toIso8601String(),
      'WarehouseID': _selectedWarehouseId,
      'WarehouseName': _selectedWarehouseName,
      'TotalValue': totalCost,
      'Notes': notes,
      'Details': _items.map((e) => e.toJson()).toList(),
    };

    try {
      final apiPayload = Map<String, dynamic>.from(payload)..remove('WarehouseName');
      final response = await _apiService.saveWastage(apiPayload);
      if (response.statusCode == 200 || response.statusCode == 201) {
        _successMessage = 'تم حفظ الهالك كمسودة بنجاح!';
        final int id = response.data['WastageID'] ?? 0;
        _items.clear();
        _isLoading = false;
        notifyListeners();
        return id;
      } else {
        _errorMessage = 'تعذر حفظ الهالك (${response.statusCode})';
        _isLoading = false;
        notifyListeners();
        return null;
      }
    } catch (e) {
      if (OfflineSyncService.isNetworkException(e)) {
        await _saveOffline(payload);
        _successMessage = 'تم الحفظ محلياً بنجاح (وضع عدم الاتصال)';
        _items.clear();
        _isLoading = false;
        notifyListeners();
        return 0;
      }
      _errorMessage = DbErrorHelper.format(e);
      _isLoading = false;
      notifyListeners();
      return null;
    }
  }

  Future<void> _saveOffline(Map<String, dynamic> data) async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final List<String> list = prefs.getStringList('unsynced_wastages') ?? [];
      list.add(json.encode(data));
      await prefs.setStringList('unsynced_wastages', list);
    } catch (_) {}
  }
}
