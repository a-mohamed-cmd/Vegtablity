import 'dart:convert';
import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../services/api_service.dart';
import '../models/product_discount.dart';
import '../core/utils/device_identity_helper.dart';

class _PosCartState {
  final List<Map<String, dynamic>> items = [];
  double extraDiscountAmount = 0.0;
  String currentRequestId = DeviceIdentityHelper.newRequestId();
}

class PosProvider extends ChangeNotifier {
  final ApiService _apiService;
  final Map<String, _PosCartState> _carts = {};
  Map<int, List<ProductDiscount>> _activeDiscountsByProduct = {};
  List<Map<String, dynamic>> _offlineInvoices = [];
  bool _isLoading = false;
  String? _errorMessage;
  String? _successMessage;
  String? _lastSavedFingerprint;
  DateTime? _lastSavedAt;

  PosProvider(this._apiService) {
    _loadOfflineInvoices();
    fetchActiveDiscounts();
  }

  _PosCartState _cartFor([String cartScope = 'Sales']) {
    final normalized = cartScope.trim().isEmpty ? 'Sales' : cartScope.trim();
    return _carts.putIfAbsent(normalized, _PosCartState.new);
  }

  List<Map<String, dynamic>> invoiceItemsFor([String cartScope = 'Sales']) =>
      List<Map<String, dynamic>>.unmodifiable(_cartFor(cartScope).items);

  List<Map<String, dynamic>> get invoiceItems => invoiceItemsFor('Sales');
  Map<int, List<ProductDiscount>> get activeDiscountsByProduct => _activeDiscountsByProduct;
  List<Map<String, dynamic>> get offlineInvoices => _offlineInvoices;
  int get offlineInvoicesCount => _offlineInvoices.length;
  bool get isLoading => _isLoading;
  String? get errorMessage => _errorMessage;
  String? get successMessage => _successMessage;

  double extraDiscountFor([String cartScope = 'Sales']) =>
      _cartFor(cartScope).extraDiscountAmount;
  double get extraDiscountAmount => extraDiscountFor('Sales');

  void setExtraDiscount(double amount, {String cartScope = 'Sales'}) {
    _cartFor(cartScope).extraDiscountAmount = amount < 0 ? 0.0 : amount;
    notifyListeners();
  }

  double totalOriginalAmountFor([String cartScope = 'Sales']) {
    return _cartFor(cartScope).items.fold(0.0, (sum, item) {
      final origP =
          ((item['originalPrice'] ?? item['price']) as num?)?.toDouble() ?? 0.0;
      final qty = (item['quantity'] as num?)?.toDouble() ?? 1.0;
      return sum + (origP * qty);
    });
  }

  double get totalOriginalAmount => totalOriginalAmountFor('Sales');

  double totalItemDiscountAmountFor([String cartScope = 'Sales']) {
    return _cartFor(cartScope).items.fold(0.0, (sum, item) {
      return sum + ((item['discountAmount'] as num?)?.toDouble() ?? 0.0);
    });
  }

  double get totalItemDiscountAmount => totalItemDiscountAmountFor('Sales');

  double totalDiscountAmountFor([String cartScope = 'Sales']) {
    return totalItemDiscountAmountFor(cartScope) +
        _cartFor(cartScope).extraDiscountAmount;
  }

  double get totalDiscountAmount => totalDiscountAmountFor('Sales');

  double totalAmountFor([String cartScope = 'Sales']) {
    final double net =
        totalOriginalAmountFor(cartScope) - totalDiscountAmountFor(cartScope);
    return net < 0 ? 0.0 : net;
  }

  double get totalAmount => totalAmountFor('Sales');

  Future<void> fetchActiveDiscounts() async {
    try {
      final res = await _apiService.getActiveDiscountsForPos();
      if (res.statusCode == 200 && res.data is List) {
        final List<dynamic> list = res.data;
        final Map<int, List<ProductDiscount>> grouped = {};
        for (var item in list) {
          final disc = ProductDiscount.fromJson(item);
          grouped.putIfAbsent(disc.productId, () => []).add(disc);
        }
        _activeDiscountsByProduct = grouped;
        notifyListeners();
      }
    } catch (e) {
      // Quietly ignore network failures for discounts sync
    }
  }

  void clearInvoice({String cartScope = 'Sales'}) {
    final cart = _cartFor(cartScope);
    cart.items.clear();
    cart.extraDiscountAmount = 0.0;
    _errorMessage = null;
    _successMessage = null;
    cart.currentRequestId = DeviceIdentityHelper.newRequestId();
    notifyListeners();
  }

  void disposeCartScope(String cartScope) {
    _carts.remove(cartScope);
  }

  String computeDraftFingerprint({
    required String invoiceType,
    int? partnerId,
    String? tempPhone,
    String? cartScope,
  }) {
    final effectiveScope = cartScope ?? invoiceType;
    final sortedItems = _cartFor(effectiveScope)
        .items
        .where((i) => _parseProductId(i['ProductID']) > 0)
        .map((i) {
          final id = _parseProductId(i['ProductID']);
          final qty = ((i['quantity'] as num?)?.toDouble() ?? 0.0).toStringAsFixed(3);
          final prc = ((i['price'] as num?)?.toDouble() ?? 0.0).toStringAsFixed(3);
          return '$id:$qty:$prc';
        })
        .toList()
      ..sort();
    return '$invoiceType|${partnerId ?? 0}|${totalAmountFor(effectiveScope).toStringAsFixed(3)}|${(tempPhone ?? '').trim()}|${sortedItems.join(';')}';
  }

  bool isDuplicateRecentSubmission(String fingerprint) {
    if (_lastSavedFingerprint == null || _lastSavedAt == null) return false;
    if (_lastSavedFingerprint != fingerprint) return false;
    return DateTime.now().difference(_lastSavedAt!).inSeconds <= 30;
  }

  void markSubmittedFingerprint(String fingerprint) {
    _lastSavedFingerprint = fingerprint;
    _lastSavedAt = DateTime.now();
  }

  Future<void> reloadOfflineQueueFromPrefs() => _loadOfflineInvoices();

  Future<void> _loadOfflineInvoices() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final String? encoded = prefs.getString('unsynced_invoices');
      if (encoded != null) {
        final List<dynamic> decoded = json.decode(encoded);
        _offlineInvoices = List<Map<String, dynamic>>.from(decoded);
        notifyListeners();
      }
    } catch (e) {
      // Quietly ignore
    }
  }

  Future<void> _saveOfflineInvoices() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final String encoded = json.encode(_offlineInvoices);
      await prefs.setString('unsynced_invoices', encoded);
    } catch (e) {
      // Quietly ignore
    }
  }

  static int _parseProductId(dynamic raw) {
    if (raw is int) return raw;
    if (raw is num) return raw.toInt();
    if (raw is String) return int.tryParse(raw.trim()) ?? 0;
    return 0;
  }

  void _upsertCartProduct({
    required int productId,
    required String barcode,
    required String name,
    required double priceValue,
    required double costPrice,
    required String unitName,
    String cartScope = 'Sales',
  }) {
    final cartItems = _cartFor(cartScope).items;
    final existingIndex = cartItems.indexWhere(
      (item) =>
          item['ProductID'] == productId ||
          (barcode.isNotEmpty && item['barcode'] == barcode),
    );
    if (existingIndex != -1) {
      cartItems[existingIndex]['quantity'] += 1.0;
      _recalculateItemDiscount(cartItems[existingIndex]);
    } else {
      final item = {
        'ProductID': productId,
        'barcode': barcode,
        'name': name,
        'originalPrice': priceValue,
        'price': priceValue,
        'costPrice': costPrice,
        'quantity': 1.0,
        'total': priceValue,
        'discountAmount': 0.0,
        'appliedDiscount': null,
        'UnitName': unitName,
      };
      _recalculateItemDiscount(item);
      cartItems.add(item);
    }
  }

  static double _parseDouble(dynamic raw, [double fallback = 0.0]) {
    if (raw is num) return raw.toDouble();
    if (raw is String) return double.tryParse(raw.trim()) ?? fallback;
    return fallback;
  }

  Future<bool> searchAndAddProductByBarcode(
    String barcode, {
    String invoiceType = 'Sales',
    int? partnerId,
    int? warehouseId,
    String? cartScope,
  }) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final bool isPurchase = invoiceType.toLowerCase().contains('purchase');
      int effectiveWh = warehouseId ?? 0;
      if (effectiveWh <= 0) {
        final prefs = await SharedPreferences.getInstance();
        effectiveWh = prefs.getInt('selected_warehouse_id') ?? 1;
      }

      Map<String, dynamic>? product;
      if (isPurchase || (partnerId != null && partnerId > 0)) {
        try {
          final pricingRes = await _apiService.getProductPricingForInvoice(
            barcode: barcode,
            partnerId: partnerId,
            warehouseId: effectiveWh,
            invType: isPurchase ? 'Purchase' : 'Sales',
          );
          if (pricingRes.statusCode == 200 && pricingRes.data is Map) {
            product = Map<String, dynamic>.from(pricingRes.data as Map);
          }
        } catch (_) {}
      }

      if (product == null) {
        final response = await _apiService.getProductByBarcode(barcode);
        if (response.statusCode == 200 && response.data is Map) {
          product = Map<String, dynamic>.from(response.data as Map);
        }
      }

      if (product != null) {
        final int productId =
            _parseProductId(product['ProductID'] ?? product['product_id']);
        if (productId <= 0) {
          _errorMessage = 'تعذر التعرف على معرف الصنف (ProductID)';
          _isLoading = false;
          notifyListeners();
          return false;
        }

        final double quoted = _parseDouble(product['QuotedPrice']);
        final double resolved = _parseDouble(product['ResolvedPrice']);
        final double priceValue = quoted > 0
            ? quoted
            : (resolved > 0
                ? resolved
                : _parseDouble(isPurchase
                    ? (product['PurchasePrice'] ??
                        product['purchase_price'] ??
                        product['CostPrice'] ??
                        product['price'] ??
                        product['SalePrice'])
                    : (product['DefaultSalePrice'] ??
                        product['SalePrice'] ??
                        product['price'])));

        final double costPrice = _parseDouble(
          product['CostPrice'] ?? product['PurchasePrice'],
          priceValue,
        );

        _upsertCartProduct(
          productId: productId,
          barcode:
              (product['Barcode'] ?? product['barcode'] ?? barcode).toString(),
          name: (product['ProductName'] ?? product['name'] ?? 'منتج غير معروف')
              .toString(),
          priceValue: priceValue,
          costPrice: costPrice,
          unitName: (product['UnitName'] ??
                  product['unit_name'] ??
                  product['unit'] ??
                  '')
              .toString(),
          cartScope: cartScope ?? invoiceType,
        );

        _isLoading = false;
        notifyListeners();
        return true;
      } else {
        _errorMessage = 'المنتج غير موجود أو حدثت مشكلة في الاسترجاع';
      }
    } catch (e) {
      _errorMessage = 'فشل الاتصال بالخادم أو الصنف غير متوفر';
    }

    _isLoading = false;
    notifyListeners();
    return false;
  }

  void _recalculateItemDiscount(Map<String, dynamic> item) {
    final double origP = ((item['originalPrice'] ?? item['price']) as num).toDouble();
    final double qty = ((item['quantity'] ?? 1.0) as num).toDouble();
    final ProductDiscount? disc = item['appliedDiscount'] as ProductDiscount?;

    if (disc != null) {
      if (qty >= disc.minQuantity) {
        final double discAmt = disc.calculateDiscountAmount(origP, qty);
        item['discountAmount'] = discAmt;
        if (disc.discountType == 1) {
          // Percentage %
          item['price'] = origP * (1.0 - (disc.discountValue / 100.0));
        } else if (disc.discountType == 2) {
          // Fixed Amount per unit
          item['price'] = (origP - disc.discountValue).clamp(0.0, double.infinity);
        } else if (disc.discountType == 3) {
          // Bundle Total Discount
          item['price'] = (origP - (disc.discountValue / qty)).clamp(0.0, double.infinity);
        }
      } else {
        // Threshold not met yet
        item['price'] = origP;
        item['discountAmount'] = 0.0;
      }
    } else {
      item['price'] = origP;
      item['discountAmount'] = 0.0;
    }
    item['total'] = (item['price'] as double) * qty;
  }

  void addProductToCart(
    Map<String, dynamic> product, {
    String invoiceType = 'Sales',
    String? cartScope,
  }) {
    final int productId =
        _parseProductId(product['ProductID'] ?? product['product_id']);
    if (productId <= 0) {
      _errorMessage = 'تعذر إضافة الصنف لعدم وجود معرف صالح (ProductID)';
      notifyListeners();
      return;
    }
    final bool isPurchase = invoiceType.toLowerCase().contains('purchase');
    final double quoted = _parseDouble(product['QuotedPrice']);
    final double resolved = _parseDouble(product['ResolvedPrice']);
    final double priceValue = quoted > 0
        ? quoted
        : (resolved > 0
            ? resolved
            : _parseDouble(isPurchase
                ? (product['PurchasePrice'] ??
                    product['purchase_price'] ??
                    product['CostPrice'] ??
                    product['price'] ??
                    product['SalePrice'])
                : (product['DefaultSalePrice'] ??
                    product['SalePrice'] ??
                    product['price'])));

    _upsertCartProduct(
      productId: productId,
      barcode: (product['Barcode'] ?? product['barcode'] ?? '').toString(),
      name: (product['ProductName'] ?? product['name'] ?? 'منتج غير معروف')
          .toString(),
      priceValue: priceValue,
      costPrice: _parseDouble(
        product['CostPrice'] ?? product['PurchasePrice'],
        priceValue,
      ),
      unitName: (product['UnitName'] ??
              product['unit_name'] ??
              product['unit'] ??
              '')
          .toString(),
      cartScope: cartScope ?? invoiceType,
    );
    notifyListeners();
  }

  /// إضافة الصنف مع الاستعلام عن عرض السعر النشط أولاً ثم سياسة تسعير المخزون (للمشتريات والشركاء)
  Future<Map<String, dynamic>?> addProductWithPolicyPricing(
    Map<String, dynamic> product, {
    String invoiceType = 'Sales',
    int? partnerId,
    int? warehouseId,
    String? cartScope,
  }) async {
    final int productId =
        _parseProductId(product['ProductID'] ?? product['product_id']);
    if (productId <= 0) {
      addProductToCart(
        product,
        invoiceType: invoiceType,
        cartScope: cartScope,
      );
      return null;
    }

    final bool isPurchase = invoiceType.toLowerCase().contains('purchase');
    Map<String, dynamic> mergedProduct = Map<String, dynamic>.from(product);
    Map<String, dynamic>? pricingMeta;

    if (isPurchase || (partnerId != null && partnerId > 0)) {
      try {
        int effectiveWh = warehouseId ?? 0;
        if (effectiveWh <= 0) {
          final prefs = await SharedPreferences.getInstance();
          effectiveWh = prefs.getInt('selected_warehouse_id') ?? 1;
        }
        final res = await _apiService.getProductPricingForInvoice(
          productId: productId,
          barcode: (product['Barcode'] ?? product['barcode'])?.toString(),
          partnerId: partnerId,
          warehouseId: effectiveWh,
          invType: isPurchase ? 'Purchase' : 'Sales',
        );
        if (res.statusCode == 200 && res.data is Map) {
          pricingMeta = Map<String, dynamic>.from(res.data as Map);
          final int metaPid = _parseProductId(
              pricingMeta['ProductID'] ?? pricingMeta['product_id']);
          if (metaPid <= 0) {
            pricingMeta.remove('ProductID');
            pricingMeta.remove('product_id');
          }
          mergedProduct.addAll(pricingMeta);
        }
      } catch (_) {}
    }

    addProductToCart(
      mergedProduct,
      invoiceType: invoiceType,
      cartScope: cartScope,
    );
    return pricingMeta;
  }

  /// Toggles a single discount on a cart item (Exclusive Toggle)
  void toggleDiscountForItem(
    int index,
    ProductDiscount discount, {
    String cartScope = 'Sales',
  }) {
    final cartItems = _cartFor(cartScope).items;
    if (index < 0 || index >= cartItems.length) return;

    final item = cartItems[index];
    final ProductDiscount? currentDiscount = item['appliedDiscount'] as ProductDiscount?;

    if (currentDiscount != null && currentDiscount.discountId == discount.discountId) {
      // De-select active discount
      item['appliedDiscount'] = null;
    } else {
      // Apply new discount exclusively (overrides any existing discount!)
      item['appliedDiscount'] = discount;
    }

    _recalculateItemDiscount(item);
    notifyListeners();
  }

  void updateQuantity(int index, num newQuantity, {String cartScope = 'Sales'}) {
    final cartItems = _cartFor(cartScope).items;
    if (index >= 0 && index < cartItems.length && newQuantity > 0) {
      cartItems[index]['quantity'] = newQuantity.toDouble();
      _recalculateItemDiscount(cartItems[index]);
      notifyListeners();
    } else if (newQuantity <= 0) {
      removeItem(index, cartScope: cartScope);
    }
  }

  void updatePrice(int index, double newPrice, {String cartScope = 'Sales'}) {
    final cartItems = _cartFor(cartScope).items;
    if (index >= 0 && index < cartItems.length && newPrice >= 0) {
      cartItems[index]['price'] = newPrice;
      cartItems[index]['originalPrice'] = newPrice;
      _recalculateItemDiscount(cartItems[index]);
      notifyListeners();
    }
  }

  void removeItem(int index, {String cartScope = 'Sales'}) {
    final cartItems = _cartFor(cartScope).items;
    if (index >= 0 && index < cartItems.length) {
      cartItems.removeAt(index);
      notifyListeners();
    }
  }


  void loadInvoiceIntoCart(
    Map<String, dynamic> invoiceData, {
    String cartScope = 'Sales',
  }) {
    final cart = _cartFor(cartScope);
    cart.items.clear();
    _errorMessage = null;
    _successMessage = null;

    final double discount = (invoiceData['Discount'] is num)
        ? (invoiceData['Discount'] as num).toDouble()
        : double.tryParse(invoiceData['Discount']?.toString() ?? '0') ?? 0.0;
    cart.extraDiscountAmount = discount;

    final List<dynamic> rawDetails = invoiceData['Details'] ?? [];
    for (var d in rawDetails) {
      if (d is Map) {
        final double qty = (d['Quantity'] is num)
            ? (d['Quantity'] as num).toDouble()
            : double.tryParse(d['Quantity']?.toString() ?? '1') ?? 1.0;
        final double price = (d['UnitPrice'] is num)
            ? (d['UnitPrice'] as num).toDouble()
            : double.tryParse(d['UnitPrice']?.toString() ?? '0') ?? 0.0;
        final double total = (d['TotalPrice'] is num)
            ? (d['TotalPrice'] as num).toDouble()
            : (qty * price);

        final int productId = _parseProductId(d['ProductID'] ?? d['product_id'] ?? d['productId']);
        final double costPrice = (d['CostPrice'] is num)
            ? (d['CostPrice'] as num).toDouble()
            : double.tryParse(d['CostPrice']?.toString() ?? '') ?? price;

        cart.items.add({
          'ProductID': productId,
          'barcode': d['Barcode'] ?? d['barcode'] ?? '',
          'name': d['ProductName'] ?? d['name'] ?? 'منتج',
          'originalPrice': price,
          'price': price,
          'costPrice': costPrice,
          'quantity': qty,
          'total': total,
          'discountAmount': 0.0,
          'appliedDiscount': null,
          'UnitName': d['UnitName'] ?? d['unitName'] ?? d['unit_name'] ?? '',
        });
      }
    }
    notifyListeners();
  }

  Future<Map<String, dynamic>> _buildInvoicePayload({
    required String invoiceType,
    int? paymentAccountId,
    int? partnerId,
    bool isCash = true,
    List<Map<String, dynamic>>? paymentSplits,
    double? overridePaidAmount,
    double? overrideRemainder,
    String? tempCustomerName,
    String? tempPhone,
    String? tempAddress,
    String? tempDeliveryDate,
    String? tempDeliveryTime,
    String? tempNotes,
    String? referenceNo,
    bool clearDeliveryInfo = false,
    int? existingInvId,
    String? invDate,
    int? shiftId,
    String cartScope = 'Sales',
  }) async {
    final prefs = await SharedPreferences.getInstance();
    final warehouseId = prefs.getInt('selected_warehouse_id') ?? 1;
    final finalPartnerId = partnerId ?? prefs.getInt('general_partner_id') ?? 1;
    final activeShiftId = prefs.getInt('active_shift_id');
    final cart = _cartFor(cartScope);

    int? resolvedPaymentAccountId = paymentAccountId;
    if (resolvedPaymentAccountId == null && isCash) {
      try {
        final String? cachedAccJson = prefs.getString('cached_accounts');
        if (cachedAccJson != null) {
          final List<dynamic> decoded = json.decode(cachedAccJson);
          if (decoded.isNotEmpty) {
            final cashAcc = decoded.firstWhere(
              (acc) {
                final name = (acc['AccountName']?.toString() ?? '').toLowerCase();
                final code = (acc['AccountCode']?.toString() ?? '');
                return name.contains('صندوق') ||
                    name.contains('كاش') ||
                    name.contains('cash') ||
                    name.contains('نقدا') ||
                    name.contains('نقداً') ||
                    code == '110101' ||
                    code.startsWith('1101');
              },
              orElse: () => decoded.first,
            );
            if (cashAcc != null) {
              resolvedPaymentAccountId = cashAcc['AccountID'];
            }
          }
        }
      } catch (_) {}
    }

    final details = cart.items.map((item) {
      final int productId = _parseProductId(item['ProductID']);
      final double qty = (item['quantity'] as num).toDouble();
      final double price = (item['price'] as num).toDouble();
      final double costPrice = (item['costPrice'] as num?)?.toDouble() ?? price;
      return {
        'ProductID': productId,
        'ProductName': item['name'] ?? item['ProductName'] ?? '',
        'UnitName': item['UnitName'] ?? item['unit_name'] ?? '',
        'UnitPrice': price,
        'Quantity': qty,
        'TotalPrice': price * qty,
        'CostPrice': costPrice,
      };
    }).toList();

    final double netTotalAmount = totalAmountFor(cartScope);
    double paid = isCash ? netTotalAmount : 0.0;
    double remainder = isCash ? 0.0 : netTotalAmount;

    if (paymentSplits != null && paymentSplits.isNotEmpty) {
      paid = paymentSplits.fold<double>(
          0.0, (sum, s) => sum + ((s['Amount'] as num?)?.toDouble() ?? 0.0));
      remainder = netTotalAmount > paid ? (netTotalAmount - paid) : 0.0;
    }

    if (overridePaidAmount != null) {
      paid = overridePaidAmount;
    }
    if (overrideRemainder != null) {
      remainder = overrideRemainder;
    }

    final double grossTotal = totalOriginalAmountFor(cartScope);
    final double discountVal = totalDiscountAmountFor(cartScope);
    final double netTotal = netTotalAmount;
    final String deviceName = await DeviceIdentityHelper.getDeviceName();
    final String? cleanedReferenceNo =
        (referenceNo != null && referenceNo.trim().isNotEmpty)
            ? referenceNo.trim()
            : null;

    return {
      if (existingInvId != null && existingInvId > 0) 'InvID': existingInvId,
      'InvType': invoiceType == 'Sales' ? 'Sales' : 'Purchase',
      'InvDate': invDate ?? DateTime.now().toIso8601String(),
      'PartnerID': finalPartnerId,
      'WarehouseID': warehouseId,
      'TotalAmount': grossTotal,
      'Discount': discountVal,
      'NetAmount': netTotal,
      'PaidAmount': paid,
      'Remainder': remainder,
      'Notes': tempNotes ??
          (invoiceType == 'Sales'
              ? 'مبيعات نقطة البيع المحمولة'
              : 'مشتريات نقطة البيع المحمولة'),
      'IsPosted': false,
      'ReferenceNo': cleanedReferenceNo,
      'TempCustomerName': tempCustomerName,
      'TempPhone': tempPhone,
      'TempAddress': tempAddress,
      'TempDeliveryDate': tempDeliveryDate,
      'TempDeliveryTime': tempDeliveryTime,
      if (clearDeliveryInfo) 'ClearDeliveryInfo': true,
      'DeviceName': deviceName,
      'ClientRequestId': cart.currentRequestId,
      'Details': details,
      if (shiftId != null || activeShiftId != null)
        'ShiftID': shiftId ?? activeShiftId,
      if (resolvedPaymentAccountId != null)
        'PaymentAccountID': resolvedPaymentAccountId,
      if (paymentSplits != null && paymentSplits.isNotEmpty)
        'PaymentSplits': paymentSplits,
    };
  }

  int? _extractSavedInvId(dynamic respData, int? fallbackInvId) {
    Map<String, dynamic>? respMap;
    if (respData is Map) {
      respMap = Map<String, dynamic>.from(respData);
    } else if (respData is String && respData.trim().isNotEmpty) {
      try {
        final decoded = json.decode(respData);
        if (decoded is Map) {
          respMap = Map<String, dynamic>.from(decoded);
        }
      } catch (_) {}
    }
    final dynamic rawSavedId = respMap != null
        ? (respMap['InvID'] ??
            respMap['id'] ??
            respMap['InvoiceID'] ??
            respMap['inv_id'])
        : null;
    return (rawSavedId is int
            ? rawSavedId
            : (rawSavedId is num
                ? rawSavedId.toInt()
                : int.tryParse(rawSavedId?.toString() ?? ''))) ??
        fallbackInvId ??
        0;
  }

  Future<int?> saveInvoice(
    String invoiceType, {
    int? paymentAccountId,
    int? partnerId,
    bool isCash = true,
    List<Map<String, dynamic>>? paymentSplits,
    double? overridePaidAmount,
    double? overrideRemainder,
    String? tempCustomerName,
    String? tempPhone,
    String? tempAddress,
    String? tempDeliveryDate,
    String? tempDeliveryTime,
    String? tempNotes,
    String? referenceNo,
    bool clearDeliveryInfo = false,
    int? existingInvId,
    String? invDate,
    int? shiftId,
    String? cartScope,
  }) async {
    final String effectiveScope = cartScope ?? invoiceType;
    final cart = _cartFor(effectiveScope);
    if (cart.items.isEmpty) {
      _errorMessage = 'السلة فارغة، يرجى إضافة منتجات أولاً';
      notifyListeners();
      return null;
    }
    if (cart.items.any((item) => _parseProductId(item['ProductID']) <= 0)) {
      _errorMessage = 'يوجد صنف بدون معرف منتج صالح (ProductID)؛ يرجى حذفه وإعادة إضافته قبل الحفظ';
      notifyListeners();
      return null;
    }

    _isLoading = true;
    _errorMessage = null;
    _successMessage = null;
    notifyListeners();

    final invoiceData = await _buildInvoicePayload(
      invoiceType: invoiceType,
      paymentAccountId: paymentAccountId,
      partnerId: partnerId,
      isCash: isCash,
      paymentSplits: paymentSplits,
      overridePaidAmount: overridePaidAmount,
      overrideRemainder: overrideRemainder,
      tempCustomerName: tempCustomerName,
      tempPhone: tempPhone,
      tempAddress: tempAddress,
      tempDeliveryDate: tempDeliveryDate,
      tempDeliveryTime: tempDeliveryTime,
      tempNotes: tempNotes,
      referenceNo: referenceNo,
      clearDeliveryInfo: clearDeliveryInfo,
      existingInvId: existingInvId,
      invDate: invDate,
      shiftId: shiftId,
      cartScope: effectiveScope,
    );

    try {
      final response = await _apiService.saveInvoice(invoiceData);
      if (response.statusCode == 200 || response.statusCode == 201) {
        _successMessage = existingInvId != null && existingInvId > 0
            ? 'تم تعديل الفاتورة بنجاح!'
            : 'تم حفظ الفاتورة بنجاح!';
        final int newInvId =
            _extractSavedInvId(response.data, existingInvId) ?? 0;
        cart.items.clear();
        cart.extraDiscountAmount = 0.0;
        cart.currentRequestId = DeviceIdentityHelper.newRequestId();
        _isLoading = false;
        notifyListeners();
        return newInvId;
      } else {
        _offlineInvoices.add(invoiceData);
        await _saveOfflineInvoices();
        _successMessage =
            'تم الحفظ محلياً (حدث خطأ في استجابة الخادم: ${response.statusCode})';
        cart.items.clear();
        cart.extraDiscountAmount = 0.0;
        cart.currentRequestId = DeviceIdentityHelper.newRequestId();
        _isLoading = false;
        notifyListeners();
        return existingInvId ?? 0;
      }
    } catch (e) {
      _offlineInvoices.add(invoiceData);
      await _saveOfflineInvoices();
      _successMessage = 'تم الحفظ محلياً بنجاح (وضع العمل دون اتصال)';
      cart.items.clear();
      cart.extraDiscountAmount = 0.0;
      cart.currentRequestId = DeviceIdentityHelper.newRequestId();
      _isLoading = false;
      notifyListeners();
      return existingInvId ?? 0;
    }
  }

  void _finalizeCartAfterSave(String message, {String cartScope = 'Sales'}) {
    final cart = _cartFor(cartScope);
    _successMessage = message;
    cart.items.clear();
    cart.extraDiscountAmount = 0.0;
    cart.currentRequestId = DeviceIdentityHelper.newRequestId();
    _isLoading = false;
    notifyListeners();
  }

  /// نقطة اتصال منفصلة لتعديل الفاتورة مع بيانات التوصيل عند تفعيل EnableDailyOrders.
  Future<int?> updateInvoiceWithDelivery(
    int existingInvId,
    String invoiceType, {
    int? paymentAccountId,
    int? partnerId,
    bool isCash = true,
    List<Map<String, dynamic>>? paymentSplits,
    double? overridePaidAmount,
    double? overrideRemainder,
    String? tempCustomerName,
    String? tempPhone,
    String? tempAddress,
    String? tempDeliveryDate,
    String? tempDeliveryTime,
    String? tempNotes,
    String? referenceNo,
    bool clearDeliveryInfo = false,
    String? invDate,
    int? shiftId,
    String? cartScope,
  }) async {
    final String effectiveScope = cartScope ?? invoiceType;
    final cart = _cartFor(effectiveScope);
    if (cart.items.isEmpty) {
      _errorMessage = 'السلة فارغة، يرجى إضافة منتجات أولاً';
      notifyListeners();
      return null;
    }
    if (cart.items.any((item) => _parseProductId(item['ProductID']) <= 0)) {
      _errorMessage = 'يوجد صنف بدون معرف منتج صالح (ProductID)؛ يرجى حذفه وإعادة إضافته قبل الحفظ';
      notifyListeners();
      return null;
    }
    if (existingInvId <= 0) {
      _errorMessage = 'رقم الفاتورة غير صالح للتعديل';
      notifyListeners();
      return null;
    }

    _isLoading = true;
    _errorMessage = null;
    _successMessage = null;
    notifyListeners();

    final invoiceData = await _buildInvoicePayload(
      invoiceType: invoiceType,
      paymentAccountId: paymentAccountId,
      partnerId: partnerId,
      isCash: isCash,
      paymentSplits: paymentSplits,
      overridePaidAmount: overridePaidAmount,
      overrideRemainder: overrideRemainder,
      tempCustomerName: tempCustomerName,
      tempPhone: tempPhone,
      tempAddress: tempAddress,
      tempDeliveryDate: tempDeliveryDate,
      tempDeliveryTime: tempDeliveryTime,
      tempNotes: tempNotes,
      referenceNo: referenceNo,
      clearDeliveryInfo: clearDeliveryInfo,
      existingInvId: existingInvId,
      invDate: invDate,
      shiftId: shiftId,
      cartScope: effectiveScope,
    );

    try {
      final response =
          await _apiService.updateInvoiceWithDelivery(existingInvId, invoiceData);
      if (response.statusCode == 200 || response.statusCode == 201) {
        final int updatedId =
            _extractSavedInvId(response.data, existingInvId) ?? existingInvId;
        _finalizeCartAfterSave(
          'تم تعديل الفاتورة وبيانات التوصيل بنجاح!',
          cartScope: effectiveScope,
        );
        return updatedId;
      } else {
        final offlineRecord = Map<String, dynamic>.from(invoiceData);
        offlineRecord['__api_action'] = 'update_with_delivery';
        _offlineInvoices.add(offlineRecord);
        await _saveOfflineInvoices();
        _finalizeCartAfterSave(
          'تم الحفظ محلياً (حدث خطأ في استجابة الخادم: ${response.statusCode})',
          cartScope: effectiveScope,
        );
        return existingInvId;
      }
    } catch (e) {
      final offlineRecord = Map<String, dynamic>.from(invoiceData);
      offlineRecord['__api_action'] = 'update_with_delivery';
      _offlineInvoices.add(offlineRecord);
      await _saveOfflineInvoices();
      _finalizeCartAfterSave(
        'تم الحفظ محلياً بنجاح (وضع العمل دون اتصال)',
        cartScope: effectiveScope,
      );
      return existingInvId;
    }
  }

  Future<Map<String, dynamic>?> quickAddUnrecognizedProduct(
    String barcode,
    double price, {
    bool isPurchase = false,
    String? cartScope,
  }) async {
    _isLoading = true;
    _errorMessage = null;
    notifyListeners();

    try {
      final payload = {
        'Barcode': barcode,
        'ProductName': 'صنف عام - $barcode',
        'SalePrice': price,
        'PurchasePrice': isPurchase ? price : 0.0,
      };
      
      final response = await _apiService.quickAddProduct(payload);
      if (response.statusCode == 200 || response.statusCode == 201) {
        final int newProductId = response.data['ProductID'] ?? 0;
        final productMap = {
          'ProductID': newProductId,
          'ProductName': 'صنف عام - $barcode',
          'Barcode': barcode,
          'SalePrice': price,
          'PurchasePrice': price,
          'price': price,
          'UnitName': 'حبه',
        };
        addProductToCart(
          productMap,
          invoiceType: isPurchase ? 'Purchase' : 'Sales',
          cartScope: cartScope ?? (isPurchase ? 'Purchase' : 'Sales'),
        );
        _isLoading = false;
        notifyListeners();
        return productMap;
      } else {
        _errorMessage = 'فشل تسجيل الصنف في خادم البيانات';
      }
    } catch (e) {
      _errorMessage = 'حدث خطأ بالاتصال بالسيرفر أثناء تسجيل الصنف';
    }

    _isLoading = false;
    notifyListeners();
    return null;
  }

  Future<bool> syncOfflineInvoices() async {
    if (_offlineInvoices.isEmpty) return true;

    _isLoading = true;
    _errorMessage = null;
    _successMessage = null;
    notifyListeners();

    final List<Map<String, dynamic>> successfullySynced = [];

    for (final invoice in _offlineInvoices) {
      try {
        final action = invoice['__api_action']?.toString();
        final payload = Map<String, dynamic>.from(invoice)
          ..remove('__api_action');
        final rawInvId = payload['InvID'];
        final int invId = rawInvId is int
            ? rawInvId
            : (rawInvId is num
                ? rawInvId.toInt()
                : int.tryParse(rawInvId?.toString() ?? '') ?? 0);

        final response = (action == 'update_with_delivery' && invId > 0)
            ? await _apiService.updateInvoiceWithDelivery(invId, payload)
            : await _apiService.saveInvoice(payload);
        if (response.statusCode == 200 || response.statusCode == 201) {
          successfullySynced.add(invoice);
        }
      } catch (e) {
        // If one fails (still offline), stop syncing and keep remaining
        break;
      }
    }

    if (successfullySynced.isNotEmpty) {
      _offlineInvoices.removeWhere((inv) => successfullySynced.contains(inv));
      await _saveOfflineInvoices();
      _successMessage = 'تمت مزامنة ${successfullySynced.length} فاتورة بنجاح مع الخادم!';
      _isLoading = false;
      notifyListeners();
      return true;
    } else {
      _errorMessage = 'فشلت المزامنة. يرجى التحقق من جودة الاتصال بالإنترنت';
    }

    _isLoading = false;
    notifyListeners();
    return false;
  }
}
