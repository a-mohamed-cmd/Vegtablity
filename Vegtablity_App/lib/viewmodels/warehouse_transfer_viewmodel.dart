import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../core/utils/app_snackbar.dart';
import '../core/utils/device_identity_helper.dart';
import '../models/warehouse_transfer_model.dart';
import '../services/api_service.dart';
import '../services/offline_sync_service.dart';

class WarehouseTransferViewModel extends ChangeNotifier {
  final ApiService _apiService;

  WarehouseTransferViewModel(this._apiService);

  List<Map<String, dynamic>> _warehouses = [];
  List<WarehouseTransferHeader> _transfers = [];
  int _totalCount = 0;
  int _pageNumber = 1;
  final int _pageSize = 20;

  bool _isLoadingList = false;
  bool _isSaving = false;
  bool _lastSaveWasOffline = false;
  String? _errorMessage;

  // Active editor document state
  int _transferID = 0;
  String _transferNumber = '';
  DateTime _transferDate = DateTime.now();
  int? _fromWarehouseID;
  int? _toWarehouseID;
  int? _shiftID;
  String? _deviceName;
  String? _createdByName;
  bool _isPosted = false;
  bool _filterProductsByWarehouseStock = true;
  String _notes = '';
  String _clientRequestId = DeviceIdentityHelper.newRequestId();
  final List<WarehouseTransferItem> _items = [];

  List<Map<String, dynamic>> get warehouses => _warehouses;
  List<WarehouseTransferHeader> get transfers => _transfers;
  int get totalCount => _totalCount;
  int get pageNumber => _pageNumber;
  int get pageSize => _pageSize;
  bool get hasMore => _transfers.length < _totalCount;

  bool get isLoadingList => _isLoadingList;
  bool get isSaving => _isSaving;
  bool get lastSaveWasOffline => _lastSaveWasOffline;
  String? get errorMessage => _errorMessage;

  int get transferID => _transferID;
  String get transferNumber => _transferNumber;
  DateTime get transferDate => _transferDate;
  int? get fromWarehouseID => _fromWarehouseID;
  int? get toWarehouseID => _toWarehouseID;
  int? get shiftID => _shiftID;
  String? get deviceName => _deviceName;
  String? get createdByName => _createdByName;
  bool get isPosted => _isPosted;
  bool get isEditable => !_isPosted;
  bool get hasSourceWarehouse =>
      _fromWarehouseID != null && _fromWarehouseID! > 0;
  bool get hasValidWarehouses =>
      hasSourceWarehouse &&
      _toWarehouseID != null &&
      _toWarehouseID! > 0 &&
      _fromWarehouseID != _toWarehouseID;
  bool get canSave =>
      isEditable &&
      hasValidWarehouses &&
      _items.isNotEmpty &&
      _items.every((i) => i.productID > 0 && i.quantity > 0);
  String? get validationMessage {
    if (!isEditable) return null;
    if (!hasSourceWarehouse) {
      return 'يرجى اختيار المستودع المُرسل (المصدر) أولاً.';
    }
    if (_toWarehouseID == null || _toWarehouseID! <= 0) {
      return 'يرجى اختيار المستودع المستلم (الوجهة).';
    }
    if (_fromWarehouseID == _toWarehouseID) {
      return 'يجب أن يختلف المستودع المستلم عن المستودع المُرسل.';
    }
    if (_items.isEmpty) {
      return 'أضف صنفاً واحداً على الأقل من زر + بأسفل الشاشة.';
    }
    if (_items.any((i) => i.productID <= 0 || i.quantity <= 0)) {
      return 'تأكد من إدخال كمية أكبر من صفر لجميع الأصناف.';
    }
    return null;
  }

  String? get validationMessageKey {
    if (!isEditable) return null;
    if (!hasSourceWarehouse) return 'trf_val_select_from';
    if (_toWarehouseID == null || _toWarehouseID! <= 0) {
      return 'trf_val_select_to';
    }
    if (_fromWarehouseID == _toWarehouseID) return 'trf_val_diff_wh';
    if (_items.isEmpty) return 'trf_val_add_item';
    if (_items.any((i) => i.productID <= 0 || i.quantity <= 0)) {
      return 'trf_val_qty_gt_zero';
    }
    return null;
  }

  double quantityInCartForProduct(int productId) {
    for (final item in _items) {
      if (item.productID == productId) return item.quantity;
    }
    return 0.0;
  }
  bool get canShowPostButton => _transferID > 0 && !_isPosted;
  bool get filterProductsByWarehouseStock => _filterProductsByWarehouseStock;
  String get notes => _notes;
  List<WarehouseTransferItem> get items => List.unmodifiable(_items);

  double get totalQty => _items.fold(0.0, (s, e) => s + e.quantity);
  double get totalCost => _items.fold(0.0, (s, e) => s + e.totalCost);

  String get fromWarehouseName => _findWarehouseName(_fromWarehouseID);
  String get toWarehouseName => _findWarehouseName(_toWarehouseID);

  String _findWarehouseName(int? id) {
    if (id == null) return '';
    for (final w in _warehouses) {
      if ((w['WarehouseID'] as num?)?.toInt() == id) {
        return (w['WarehouseName'] ?? '').toString();
      }
    }
    return '';
  }

  Future<void> loadWarehouses() async {
    try {
      final response = await _apiService.getWarehouses();
      if (response.statusCode == 200 && response.data is List) {
        _warehouses = List<Map<String, dynamic>>.from(response.data);
      }
    } catch (_) {}

    try {
      final invCfg = await _apiService.getInventoryCostingSettings();
      if (invCfg.statusCode == 200 && invCfg.data is Map) {
        final val = invCfg.data['FilterTransferProductsByWarehouseStock'];
        _filterProductsByWarehouseStock =
            val == null ? true : (val == true || val == 1 || val.toString().toLowerCase() == 'true');
      }
    } catch (_) {
      final prefs = await SharedPreferences.getInstance();
      _filterProductsByWarehouseStock =
          prefs.getBool('cached_filter_transfer_by_warehouse_stock') ?? true;
    }

    if (_fromWarehouseID == null && _warehouses.isNotEmpty) {
      final prefs = await SharedPreferences.getInstance();
      final cachedId = prefs.getInt('selected_warehouse_id');
      if (cachedId != null &&
          _warehouses.any((w) => (w['WarehouseID'] as num?)?.toInt() == cachedId)) {
        _fromWarehouseID = cachedId;
      } else {
        _fromWarehouseID = (_warehouses.first['WarehouseID'] as num?)?.toInt();
      }
      if (_toWarehouseID == null || _toWarehouseID == _fromWarehouseID) {
        for (final w in _warehouses) {
          final id = (w['WarehouseID'] as num?)?.toInt();
          if (id != null && id != _fromWarehouseID) {
            _toWarehouseID = id;
            break;
          }
        }
      }
    }
    notifyListeners();
  }

  Future<void> fetchTransfers({
    int page = 1,
    bool append = false,
    String? fromDate,
    String? toDate,
    int? warehouseId,
    int? statusFilter,
    String? searchText,
  }) async {
    _isLoadingList = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final cleanSearch = (searchText ?? '').trim();
      String? effectiveFrom = fromDate;
      String? effectiveTo = toDate;

      // عند عدم البحث برقم التحويل، تُعرض تحويلات الشهر الحالي فقط؛ وعند البحث يُبحث لأي مدة
      if (cleanSearch.isEmpty && effectiveFrom == null && effectiveTo == null) {
        final now = DateTime.now();
        final lastDay = DateTime(now.year, now.month + 1, 0);
        effectiveFrom =
            '${now.year.toString().padLeft(4, '0')}-${now.month.toString().padLeft(2, '0')}-01';
        effectiveTo =
            '${lastDay.year.toString().padLeft(4, '0')}-${lastDay.month.toString().padLeft(2, '0')}-${lastDay.day.toString().padLeft(2, '0')}';
      }

      final res = await _apiService.getTransfers(
        pageNumber: page,
        pageSize: _pageSize,
        fromDate: effectiveFrom,
        toDate: effectiveTo,
        warehouseId: warehouseId,
        statusFilter: statusFilter,
        searchText: cleanSearch.isNotEmpty ? cleanSearch : null,
      );
      if (res.statusCode == 200 && res.data is Map) {
        final data = Map<String, dynamic>.from(res.data as Map);
        final list = (data['items'] as List<dynamic>? ?? [])
            .map((e) => WarehouseTransferHeader.fromJson(
                Map<String, dynamic>.from(e as Map)))
            .toList();
        _totalCount = (data['total_count'] as num?)?.toInt() ?? list.length;
        _pageNumber = page;
        if (append) {
          _transfers.addAll(list);
        } else {
          _transfers = list;
        }
      }
    } catch (e) {
      _errorMessage = 'تعذر تحميل التحويلات المخزنية: ${DbErrorHelper.format(e)}';
    } finally {
      _isLoadingList = false;
      notifyListeners();
    }
  }

  Future<void> startNewTransfer() async {
    await loadWarehouses();
    _transferID = 0;
    _transferNumber = '';
    _transferDate = DateTime.now();
    _shiftID = null;
    _deviceName = null;
    _createdByName = null;
    _isPosted = false;
    _notes = '';
    _clientRequestId = DeviceIdentityHelper.newRequestId();
    _items.clear();
    _errorMessage = null;
    notifyListeners();
  }

  Future<bool> loadTransferById(int id) async {
    _isSaving = true;
    _errorMessage = null;
    notifyListeners();
    try {
      await loadWarehouses();
      final res = await _apiService.getTransferById(id);
      if (res.statusCode == 200 && res.data is Map) {
        final doc = WarehouseTransferHeader.fromJson(
            Map<String, dynamic>.from(res.data as Map));
        _transferID = doc.transferID;
        _transferNumber = doc.transferNumber;
        _transferDate = DateTime.tryParse(doc.transferDate) ?? DateTime.now();
        _fromWarehouseID = doc.fromWarehouseID;
        _toWarehouseID = doc.toWarehouseID;
        _shiftID = doc.shiftID;
        _deviceName = doc.deviceName;
        _createdByName = doc.createdByName;
        _isPosted = doc.isPosted;
        _notes = doc.notes ?? '';
        _clientRequestId = DeviceIdentityHelper.newRequestId();
        _items
          ..clear()
          ..addAll(doc.details);
        notifyListeners();
        return true;
      }
      _errorMessage = 'لم يتم العثور على السند.';
      return false;
    } catch (e) {
      _errorMessage = 'تعذر تحميل التحويل: ${DbErrorHelper.format(e)}';
      return false;
    } finally {
      _isSaving = false;
      notifyListeners();
    }
  }

  void setFromWarehouse(int? id) {
    if (!isEditable || id == null || id == _fromWarehouseID) return;
    _fromWarehouseID = id;
    if (_toWarehouseID == id) {
      _toWarehouseID = null;
    }
    _refreshItemCostsForFromWarehouse();
    notifyListeners();
  }

  void setToWarehouse(int? id) {
    if (!isEditable) return;
    _toWarehouseID = id;
    notifyListeners();
  }

  void setTransferDate(DateTime date) {
    if (!isEditable) return;
    _transferDate = date;
    notifyListeners();
  }

  void setNotes(String val) {
    if (!isEditable) return;
    _notes = val;
  }

  Future<void> _refreshItemCostsForFromWarehouse() async {
    final whId = _fromWarehouseID;
    if (whId == null || _items.isEmpty) return;
    for (final item in _items) {
      try {
        final res =
            await _apiService.getTransferProductCost(item.productID, whId);
        if (res.statusCode == 200 && res.data is Map) {
          final data = Map<String, dynamic>.from(res.data as Map);
          item.unitCost =
              (data['ResolvedCost'] as num?)?.toDouble() ?? item.unitCost;
          item.availableQtyInFromWarehouse =
              (data['StockQuantity'] as num?)?.toDouble() ?? 0.0;
        }
      } catch (_) {}
    }
    notifyListeners();
  }

  Future<bool> searchAndAddProductByBarcode(String barcode) async {
    if (!isEditable) return false;
    final trimmed = barcode.trim();
    if (trimmed.isEmpty) return false;

    _errorMessage = null;
    try {
      final res = await _apiService.getProductByBarcode(trimmed);
      if (res.statusCode == 200 && res.data is Map) {
        await addProductDirectly(Map<String, dynamic>.from(res.data as Map));
        return true;
      }
    } catch (e) {
      _errorMessage = 'لم يتم العثور على الصنف ($trimmed)';
      notifyListeners();
    }
    return false;
  }

  Future<void> addProductDirectly(Map<String, dynamic> product) async {
    if (!isEditable) return;
    final int productId = (product['ProductID'] as num?)?.toInt() ?? 0;
    if (productId <= 0) return;

    final existingIdx = _items.indexWhere((i) => i.productID == productId);
    if (existingIdx != -1) {
      _items[existingIdx].quantity += 1;
      notifyListeners();
      return;
    }

    double unitCost = (product['AvgCostPrice'] as num?)?.toDouble() ??
        (product['PurchasePrice'] as num?)?.toDouble() ??
        0.0;
    double availableQty = 0.0;

    if (_fromWarehouseID != null && _fromWarehouseID! > 0) {
      try {
        final costRes = await _apiService.getTransferProductCost(
            productId, _fromWarehouseID!);
        if (costRes.statusCode == 200 && costRes.data is Map) {
          final data = Map<String, dynamic>.from(costRes.data as Map);
          unitCost = (data['ResolvedCost'] as num?)?.toDouble() ?? unitCost;
          availableQty = (data['StockQuantity'] as num?)?.toDouble() ?? 0.0;
        }
      } catch (_) {}
    }

    _items.add(
      WarehouseTransferItem(
        productID: productId,
        productName: (product['ProductName'] ?? product['name'] ?? '').toString(),
        barcode: (product['Barcode'] ?? product['barcode'] ?? '').toString(),
        unitName: (product['UnitName'] ?? 'حبة').toString(),
        productType: (product['ProductType'] as num?)?.toInt() ?? 1,
        quantity: 1.0,
        unitCost: unitCost,
        availableQtyInFromWarehouse: availableQty,
      ),
    );
    notifyListeners();
  }

  void updateItemQty(int index, double qty) {
    if (!isEditable || index < 0 || index >= _items.length) return;
    _items[index].quantity = qty > 0 ? qty : 0.0;
    notifyListeners();
  }

  void removeItem(int index) {
    if (!isEditable || index < 0 || index >= _items.length) return;
    _items.removeAt(index);
    notifyListeners();
  }

  Future<int?> saveTransfer({required bool postImmediately, int? shiftId}) async {
    if (_fromWarehouseID == null || _fromWarehouseID! <= 0) {
      _errorMessage = 'يرجى اختيار المستودع المُرسل.';
      notifyListeners();
      return null;
    }
    if (_toWarehouseID == null || _toWarehouseID! <= 0) {
      _errorMessage = 'يرجى اختيار المستودع المستلم.';
      notifyListeners();
      return null;
    }
    if (_fromWarehouseID == _toWarehouseID) {
      _errorMessage = 'يجب أن يختلف المستودع المستلم عن المستودع المُرسل.';
      notifyListeners();
      return null;
    }

    final validItems = _items.where((i) => i.productID > 0 && i.quantity > 0).toList();
    if (validItems.isEmpty) {
      _errorMessage = 'يرجى إضافة صنف واحد على الأقل بكمية أكبر من صفر.';
      notifyListeners();
      return null;
    }

    _isSaving = true;
    _lastSaveWasOffline = false;
    _errorMessage = null;
    notifyListeners();

    try {
      int? validPassedShiftId =
          (shiftId != null && shiftId > 0) ? shiftId : null;
      if (validPassedShiftId == null) {
        final prefs = await SharedPreferences.getInstance();
        final cachedShift = prefs.getInt('active_shift_id');
        if (cachedShift != null && cachedShift > 0) {
          validPassedShiftId = cachedShift;
        }
      }
      final int? effectiveShiftId =
          _transferID > 0 ? (_shiftID ?? validPassedShiftId) : validPassedShiftId;
      final String deviceName = await DeviceIdentityHelper.getDeviceName();

      final payload = {
        'TransferID': _transferID,
        'TransferDate': _transferDate.toIso8601String(),
        'FromWarehouseID': _fromWarehouseID,
        'ToWarehouseID': _toWarehouseID,
        'Notes': _notes.trim(),
        'IsPosted': postImmediately,
        if (effectiveShiftId != null) 'ShiftID': effectiveShiftId,
        'DeviceName': deviceName,
        'ClientRequestId': _clientRequestId,
        'Details': validItems.map((e) => e.toApiJson()).toList(),
      };

      try {
        final res = await _apiService.saveTransfer(
          payload,
          transferId: _transferID > 0 ? _transferID : null,
        );

        if (res.statusCode == 200 && res.data is Map) {
          final int savedId = (res.data['TransferID'] as num?)?.toInt() ?? 0;
          if (savedId > 0) {
            await loadTransferById(savedId);
            return savedId;
          }
        }
        _errorMessage = 'تعذر حفظ سند التحويل.';
        return null;
      } catch (e) {
        if (OfflineSyncService.isNetworkException(e)) {
          final offlinePayload = {
            ...payload,
            '_fromWarehouseName': fromWarehouseName,
            '_toWarehouseName': toWarehouseName,
            '_totalQty': totalQty,
            '_totalCost': totalCost,
            'Details': validItems.map((item) => item.toPrintJson()).toList(),
          };
          await OfflineSyncService.enqueueOfflineTransferStatic(offlinePayload);
          _lastSaveWasOffline = true;
          _transferID = 0;
          _transferNumber = '';
          _notes = '';
          _items.clear();
          _clientRequestId = DeviceIdentityHelper.newRequestId();
          notifyListeners();
          return 0;
        }
        _errorMessage = DbErrorHelper.format(e);
        return null;
      }
    } finally {
      _isSaving = false;
      notifyListeners();
    }
  }

  Future<bool> postTransferById(int transferId) async {
    if (transferId <= 0) return false;
    _isSaving = true;
    _errorMessage = null;
    notifyListeners();
    try {
      final res = await _apiService.postTransfer(transferId);
      if (res.statusCode == 200) {
        if (_transferID == transferId) {
          await loadTransferById(transferId);
        }
        return true;
      }
      _errorMessage = 'تعذر ترحيل سند التحويل.';
      return false;
    } catch (e) {
      _errorMessage = DbErrorHelper.format(e);
      return false;
    } finally {
      _isSaving = false;
      notifyListeners();
    }
  }

  Future<bool> postCurrentTransfer() async {
    if (_transferID <= 0) return false;
    _isSaving = true;
    _errorMessage = null;
    notifyListeners();
    try {
      final res = await _apiService.postTransfer(_transferID);
      if (res.statusCode == 200) {
        await loadTransferById(_transferID);
        return true;
      }
      return false;
    } catch (e) {
      _errorMessage = DbErrorHelper.format(e);
      return false;
    } finally {
      _isSaving = false;
      notifyListeners();
    }
  }

  Future<UnpostImpactResult> checkUnpostImpact() async {
    if (_transferID <= 0) return UnpostImpactResult();
    try {
      final res = await _apiService.checkTransferUnpostImpact(_transferID);
      if (res.statusCode == 200 && res.data is Map) {
        return UnpostImpactResult.fromJson(
            Map<String, dynamic>.from(res.data as Map));
      }
    } catch (_) {}
    return UnpostImpactResult();
  }

  Future<bool> unpostCurrentTransfer() async {
    if (_transferID <= 0) return false;
    _isSaving = true;
    _errorMessage = null;
    notifyListeners();
    try {
      final res = await _apiService.unpostTransfer(_transferID);
      if (res.statusCode == 200) {
        await loadTransferById(_transferID);
        return true;
      }
      return false;
    } catch (e) {
      _errorMessage = DbErrorHelper.format(e);
      return false;
    } finally {
      _isSaving = false;
      notifyListeners();
    }
  }

  Future<bool> deleteCurrentTransfer() async {
    if (_transferID <= 0 || _isPosted) return false;
    _isSaving = true;
    _errorMessage = null;
    notifyListeners();
    try {
      final res = await _apiService.deleteTransfer(_transferID);
      if (res.statusCode == 200) {
        return true;
      }
      return false;
    } catch (e) {
      _errorMessage = DbErrorHelper.format(e);
      return false;
    } finally {
      _isSaving = false;
      notifyListeners();
    }
  }

  Map<String, dynamic> buildPrintPayload() {
    return {
      'TransferID': _transferID,
      'TransferNumber': _transferNumber,
      'TransferDate': _transferDate.toIso8601String().split('T').first,
      'FromWarehouseName': fromWarehouseName,
      'ToWarehouseName': toWarehouseName,
      'ShiftID': _shiftID,
      'DeviceName': _deviceName,
      'UserName': _createdByName,
      'IsPosted': _isPosted,
      'TotalQty': totalQty,
      'TotalCost': totalCost,
      'Notes': _notes.trim(),
      'items': _items.map((e) => e.toPrintJson()).toList(),
    };
  }
}
