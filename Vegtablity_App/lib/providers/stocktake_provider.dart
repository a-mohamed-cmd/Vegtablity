import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../core/utils/app_snackbar.dart';
import '../core/utils/device_identity_helper.dart';
import '../services/api_service.dart';
import '../services/offline_sync_service.dart';
import '../models/inventory_model.dart';

class StockTakeProvider extends ChangeNotifier {
  final ApiService _apiService;
  final List<StockTakeItem> _items = [];
  final Map<String, StockTakeItem> _barcodeIndex = {};
  final Map<int, StockTakeItem> _productIdIndex = {};
  final Map<String, Map<String, dynamic>> _catalogBarcodeIndex = {};

  List<Map<String, dynamic>> _warehouses = [];
  List<Map<String, dynamic>> _availableProducts = [];
  bool _includeZeroStock = false;
  bool _isManufacturingWarehouse = false;
  bool _isBulkLoading = false;
  bool _hasLoadedAllWarehouseItems = false;
  int _selectedWarehouseId = 1;
  String _selectedWarehouseName = 'المستودع الرئيسي';
  bool _isLoading = false;
  bool _lastSaveWasOffline = false;
  String? _errorMessage;
  String? _successMessage;

  StockTakeProvider(this._apiService) {
    loadWarehouses();
  }

  List<StockTakeItem> get items => _items;
  List<StockTakeItem> get countedItems =>
      _items.where((i) => i.isCounted).toList();
  List<StockTakeItem> get uncountedItems =>
      _items.where((i) => !i.isCounted).toList();
  List<StockTakeItem> get uncountedItemsWithStock =>
      _items.where((i) => !i.isCounted && i.systemQty.abs() > 0.0001).toList();
  int get uncountedZeroStockCount =>
      _items.where((i) => !i.isCounted && i.systemQty.abs() <= 0.0001).length;

  int get countedCount => _items.where((i) => i.isCounted).length;
  int get uncountedCount => _items.where((i) => !i.isCounted).length;
  bool get isBulkLoading => _isBulkLoading;
  bool get hasLoadedAllWarehouseItems => _hasLoadedAllWarehouseItems;

  ApiService get apiService => _apiService;
  List<Map<String, dynamic>> get warehouses => _warehouses;
  List<Map<String, dynamic>> get availableProducts => _availableProducts;
  bool get includeZeroStock => _includeZeroStock;
  bool get isManufacturingWarehouse => _isManufacturingWarehouse;
  int get selectedWarehouseId => _selectedWarehouseId;
  String get selectedWarehouseName => _selectedWarehouseName;
  bool get isLoading => _isLoading;
  bool get lastSaveWasOffline => _lastSaveWasOffline;
  String? get errorMessage => _errorMessage;
  String? get successMessage => _successMessage;

  List<String> get availableCategories {
    final cats = <String>{};
    for (final item in _items) {
      final c = item.catName.trim();
      if (c.isNotEmpty) cats.add(c);
    }
    final sorted = cats.toList()..sort();
    return sorted;
  }

  double get totalDifferenceValue =>
      _items.fold(0.0, (sum, item) => sum + item.diffValue);

  double totalDifferenceFor({bool countedOnly = false}) {
    final list = countedOnly ? countedItems : _items;
    return list.fold(0.0, (sum, item) => sum + item.diffValue);
  }

  String get _draftPrefsKey => 'stocktake_draft_wh_$_selectedWarehouseId';

  void _rebuildIndexes() {
    _barcodeIndex.clear();
    _productIdIndex.clear();
    for (final item in _items) {
      _productIdIndex[item.productID] = item;
      final bc = item.barcode.trim().toLowerCase();
      if (bc.isNotEmpty) {
        _barcodeIndex[bc] = item;
      }
    }
  }

  void _rebuildCatalogIndex() {
    _catalogBarcodeIndex.clear();
    for (final p in _availableProducts) {
      final bc = (p['Barcode'] ?? '').toString().trim().toLowerCase();
      if (bc.isNotEmpty) {
        _catalogBarcodeIndex[bc] = p;
      }
    }
  }

  Future<void> _saveDraft() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      if (_items.isEmpty) {
        await prefs.remove(_draftPrefsKey);
        return;
      }
      final payload = _items.map((e) => e.toDraftJson()).toList();
      await prefs.setString(_draftPrefsKey, json.encode(payload));
    } catch (_) {}
  }

  Future<void> _clearDraft() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.remove(_draftPrefsKey);
    } catch (_) {}
  }

  Future<void> _restoreDraftForWarehouse() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final raw = prefs.getString(_draftPrefsKey);
      if (raw == null || raw.isEmpty) return;
      final decoded = json.decode(raw);
      if (decoded is List && decoded.isNotEmpty) {
        _items
          ..clear()
          ..addAll(decoded.map((e) =>
              StockTakeItem.fromJson(Map<String, dynamic>.from(e as Map))));
        _rebuildIndexes();
        _hasLoadedAllWarehouseItems = _items.any((i) => !i.isCounted);
        notifyListeners();
      }
    } catch (_) {}
  }

  Future<void> selectWarehouse(int id, String name) async {
    _selectedWarehouseId = id;
    _selectedWarehouseName = name;
    _items.clear();
    _rebuildIndexes();
    _hasLoadedAllWarehouseItems = false;
    notifyListeners();
    await _restoreDraftForWarehouse();
    await loadWarehouseProducts();
  }

  void setIncludeZeroStock(bool value) {
    if (_includeZeroStock == value) return;
    _includeZeroStock = value;
    loadWarehouseProducts();
    notifyListeners();
  }

  Future<void> loadWarehouseProducts() async {
    try {
      final res = await _apiService.getProductsForRecipeIngredients(
        warehouseId: _selectedWarehouseId,
        includeManufactured: false,
        onlyPositiveStock: !_includeZeroStock,
        forStockTake: true,
      );
      if (res.statusCode == 200 && res.data is List) {
        _availableProducts = List<Map<String, dynamic>>.from(res.data as List);
        _rebuildCatalogIndex();

        // التحقق إن كان هذا المستودع مرتبطاً بوصفات تصنيع لعرض التنبيه الإرشادي
        try {
          final recipesRes = await _apiService.getAllRecipes();
          if (recipesRes.statusCode == 200 && recipesRes.data is List) {
            _isManufacturingWarehouse = (recipesRes.data as List).any(
              (r) =>
                  (r['WarehouseID'] as num?)?.toInt() == _selectedWarehouseId,
            );
          } else {
            _isManufacturingWarehouse = false;
          }
        } catch (_) {
          _isManufacturingWarehouse = false;
        }
        notifyListeners();
      }
    } catch (_) {}
  }

  /// تحميل جميع أصناف المستودع في الذاكرة داخل قائمة الجرد (مع الحفاظ على الأصناف المجرودة مسبقاً)
  Future<int> loadAllWarehouseProductsIntoSheet() async {
    _isBulkLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      await loadWarehouseProducts();

      for (final prod in _availableProducts) {
        final int pid = (prod['ProductID'] as num?)?.toInt() ?? 0;
        if (pid <= 0) continue;

        final double stockQty =
            (prod['StockQuantity'] as num?)?.toDouble() ?? 0.0;
        final double costPrice =
            (prod['PurchasePrice'] as num?)?.toDouble() ?? 0.0;
        final String catName = (prod['CatName'] ?? '').toString();

        final existing = _productIdIndex[pid];
        if (existing != null) {
          existing.systemQty = stockQty;
          if (costPrice > 0) existing.costPrice = costPrice;
        } else {
          _items.add(StockTakeItem(
            productID: pid,
            productName: (prod['ProductName'] ?? 'صنف غير معروف').toString(),
            barcode: (prod['Barcode'] ?? '').toString(),
            unitName: (prod['UnitName'] ?? 'حبة').toString(),
            catName: catName,
            systemQty: stockQty,
            actualQty: 0.0,
            costPrice: costPrice,
            isCounted: false,
          ));
        }
      }

      _hasLoadedAllWarehouseItems = true;
      _rebuildIndexes();
      await _saveDraft();
      return _items.length;
    } catch (e) {
      _errorMessage = 'تعذر تحميل أصناف المستودع';
      return 0;
    } finally {
      _isBulkLoading = false;
      notifyListeners();
    }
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
          if (cachedWhId != null &&
              _warehouses.any((w) => w['WarehouseID'] == cachedWhId)) {
            _selectedWarehouseId = cachedWhId;
            _selectedWarehouseName = cachedWhName ?? 'المستودع الرئيسي';
          } else {
            final defaultWh = _warehouses.first;
            _selectedWarehouseId = defaultWh['WarehouseID'] ?? 1;
            _selectedWarehouseName =
                defaultWh['WarehouseName'] ?? 'المستودع الرئيسي';
          }
        }
        notifyListeners();
        await _restoreDraftForWarehouse();
        await loadWarehouseProducts();
      }
    } catch (e) {
      _warehouses = [
        {'WarehouseID': 1, 'WarehouseName': 'المستودع الرئيسي'},
        {'WarehouseID': 2, 'WarehouseName': 'مستودع الخضار'},
      ];
      notifyListeners();
    }
  }

  /// استرجاع بيانات الصنف لفتح Popup بطاقة الصنف (من الذاكرة أولاً ثم الخادم عند الحاجة)
  Future<StockTakeItem?> resolveItemForPopup(String barcode) async {
    final trimmed = barcode.trim();
    if (trimmed.isEmpty) return null;
    final lower = trimmed.toLowerCase();

    // 1. بحث فوري في القائمة الحالية بالذاكرة
    final existing = _barcodeIndex[lower];
    if (existing != null) return existing;

    // 2. بحث فوري في كتالوج المستودع المحمّل بالذاكرة
    final cachedProd = _catalogBarcodeIndex[lower];
    if (cachedProd != null) {
      return await prepareItemFromCatalogMap(cachedProd);
    }

    // 3. احتياطي من الخادم عند مسح صنف غير موجود في القائمة المحملة (مثلاً رصيد صفر)
    _isLoading = true;
    notifyListeners();
    try {
      final prodRes = await _apiService.getProductByBarcode(trimmed);
      if (prodRes.statusCode == 200 && prodRes.data is Map) {
        final product = Map<String, dynamic>.from(prodRes.data as Map);
        return await prepareItemFromCatalogMap(product, forceCostLookup: true);
      }
    } catch (_) {
    } finally {
      _isLoading = false;
      notifyListeners();
    }
    return null;
  }

  Future<StockTakeItem> prepareItemFromCatalogMap(
    Map<String, dynamic> product, {
    bool forceCostLookup = false,
  }) async {
    final int productId = (product['ProductID'] as num?)?.toInt() ?? 0;
    final existing = _productIdIndex[productId];
    if (existing != null) return existing;

    double systemQty = (product['StockQuantity'] as num?)?.toDouble() ?? 0.0;
    double costPrice = (product['PurchasePrice'] as num?)?.toDouble() ?? 0.0;

    if (forceCostLookup || !product.containsKey('StockQuantity')) {
      try {
        final stockRes = await _apiService.getProductStockCost(
          productId,
          _selectedWarehouseId,
          module: 'StockTake',
        );
        if (stockRes.statusCode == 200 && stockRes.data is Map) {
          systemQty =
              (stockRes.data['StockQuantity'] as num?)?.toDouble() ?? systemQty;
          costPrice =
              (stockRes.data['CostPrice'] as num?)?.toDouble() ?? costPrice;
        }
      } catch (_) {}
    }

    return StockTakeItem(
      productID: productId,
      productName: (product['ProductName'] ?? 'صنف غير معروف').toString(),
      barcode: (product['Barcode'] ?? '').toString(),
      unitName: (product['UnitName'] ?? 'حبة').toString(),
      catName: (product['CatName'] ?? '').toString(),
      systemQty: systemQty,
      actualQty: 0.0,
      costPrice: costPrice,
      isCounted: false,
    );
  }

  /// اعتماد كمية الصنف ونقله فوراً إلى قائمة الأصناف المجرودة
  void confirmCountedItem(StockTakeItem item, double actualQty) {
    final double sanitizedQty = actualQty < 0 ? 0.0 : actualQty;
    final existing = _productIdIndex[item.productID];
    if (existing != null) {
      final bool wasCounted = existing.isCounted;
      existing.systemQty = item.systemQty;
      existing.costPrice = item.costPrice;
      existing.actualQty = sanitizedQty;
      existing.isCounted = true;
      if (!wasCounted || existing.countedAt == null) {
        existing.countedAt = DateTime.now();
      }
    } else {
      item.actualQty = sanitizedQty;
      item.isCounted = true;
      item.countedAt ??= DateTime.now();
      _items.insert(0, item);
    }
    _rebuildIndexes();
    _saveDraft();
    notifyListeners();
  }

  void unmarkItemAsCounted(int productID) {
    final existing = _productIdIndex[productID];
    if (existing != null) {
      existing.isCounted = false;
      existing.actualQty = 0.0;
      existing.countedAt = null;
      _saveDraft();
      notifyListeners();
    }
  }

  Future<bool> searchAndAddProductByBarcode(String barcode) async {
    final item = await resolveItemForPopup(barcode);
    if (item == null) return false;
    confirmCountedItem(item, item.isCounted ? item.actualQty + 1 : 1.0);
    return true;
  }

  void addProductDirectly(
    Map<String, dynamic> product,
    double systemQty,
    double costPrice,
  ) {
    final int productId = (product['ProductID'] as num?)?.toInt() ?? 0;
    final existing = _productIdIndex[productId];
    if (existing != null) {
      existing.systemQty = systemQty;
      existing.costPrice = costPrice;
      existing.actualQty += 1;
      existing.isCounted = true;
      existing.countedAt = DateTime.now();
    } else {
      _items.add(StockTakeItem(
        productID: productId,
        productName: (product['ProductName'] ?? 'صنف غير معروف').toString(),
        barcode: (product['Barcode'] ?? '').toString(),
        unitName: (product['UnitName'] ?? 'حبة').toString(),
        catName: (product['CatName'] ?? '').toString(),
        systemQty: systemQty,
        actualQty: 1.0,
        costPrice: costPrice,
        isCounted: true,
        countedAt: DateTime.now(),
      ));
    }
    _rebuildIndexes();
    _saveDraft();
    notifyListeners();
  }

  void updateActualQuantity(
    int productID,
    double qty, {
    bool markCounted = true,
  }) {
    final item = _productIdIndex[productID];
    if (item != null) {
      item.actualQty = qty < 0 ? 0.0 : qty;
      if (markCounted) {
        item.isCounted = true;
        item.countedAt = DateTime.now();
      }
      _saveDraft();
      notifyListeners();
    }
  }

  void removeItem(int productID) {
    _items.removeWhere((item) => item.productID == productID);
    _rebuildIndexes();
    _saveDraft();
    notifyListeners();
  }

  void clear() {
    _items.clear();
    _rebuildIndexes();
    _hasLoadedAllWarehouseItems = false;
    _errorMessage = null;
    _successMessage = null;
    _clearDraft();
    notifyListeners();
  }

  Future<int?> submitStockTake(
    String notes, {
    bool countedOnly = false,
    String? userName,
  }) async {
    final List<StockTakeItem> targetItems =
        countedOnly ? countedItems : List<StockTakeItem>.from(_items);

    if (targetItems.isEmpty) {
      _errorMessage = countedOnly
          ? 'لا توجد أصناف مجرودة للحفظ'
          : 'سلة الجرد فارغة';
      notifyListeners();
      return null;
    }

    _isLoading = true;
    _lastSaveWasOffline = false;
    _errorMessage = null;
    _successMessage = null;
    notifyListeners();

    final prefs = await SharedPreferences.getInstance();
    final String effectiveUserName = (userName != null && userName.trim().isNotEmpty)
        ? userName.trim()
        : (prefs.getString('username')?.trim() ?? '');
    final String deviceName = await DeviceIdentityHelper.getDeviceName();

    final double totalDiff =
        targetItems.fold(0.0, (sum, item) => sum + item.diffValue);

    final payload = {
      'StockTakeID': 0,
      'StockTakeDate': DateTime.now().toIso8601String(),
      'WarehouseID': _selectedWarehouseId,
      'WarehouseName': _selectedWarehouseName,
      'TotalDifferenceValue': totalDiff,
      'Notes': notes,
      if (effectiveUserName.isNotEmpty) 'UserName': effectiveUserName,
      'DeviceName': deviceName,
      'Details': targetItems.map((e) => e.toJson()).toList(),
    };

    try {
      final apiPayload = Map<String, dynamic>.from(payload)..remove('WarehouseName');
      final response = await _apiService.saveStockTake(apiPayload);
      if (response.statusCode == 200 || response.statusCode == 201) {
        _successMessage = 'تم حفظ الجرد كمسودة بنجاح!';
        final int id = (response.data['StockTakeID'] as num?)?.toInt() ?? 0;
        _items.clear();
        _rebuildIndexes();
        _hasLoadedAllWarehouseItems = false;
        await _clearDraft();
        _isLoading = false;
        notifyListeners();
        return id;
      } else {
        _errorMessage = 'تعذر حفظ الجرد (${response.statusCode})';
        _isLoading = false;
        notifyListeners();
        return null;
      }
    } catch (e) {
      if (OfflineSyncService.isNetworkException(e)) {
        await _saveOffline(payload);
        _lastSaveWasOffline = true;
        _successMessage = 'تم الحفظ محلياً بنجاح (وضع عدم الاتصال)';
        _items.clear();
        _rebuildIndexes();
        _hasLoadedAllWarehouseItems = false;
        await _clearDraft();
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
      final List<String> list = prefs.getStringList('unsynced_stocktakes') ?? [];
      list.add(json.encode(data));
      await prefs.setStringList('unsynced_stocktakes', list);
    } catch (_) {}
  }
}
