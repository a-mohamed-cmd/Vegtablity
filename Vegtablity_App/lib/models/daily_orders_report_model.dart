double _parseNum(dynamic value) {
  if (value == null) return 0.0;
  if (value is num) return value.toDouble();
  if (value is String) return double.tryParse(value.trim()) ?? 0.0;
  return 0.0;
}

int _parseInt(dynamic value) {
  if (value == null) return 0;
  if (value is int) return value;
  if (value is num) return value.toInt();
  if (value is String) return int.tryParse(value.trim()) ?? 0;
  return 0;
}

int? _parseNullableInt(dynamic value) {
  final parsed = _parseInt(value);
  return parsed > 0 ? parsed : null;
}

/// بند منتج داخل طلب توصيل يومي
class DailyOrderDetailEntry {
  final int productId;
  final String barcode;
  final String productName;
  final String productNameEn;
  final String unitName;
  final double quantity;
  final double unitPrice;
  final double totalPrice;

  const DailyOrderDetailEntry({
    required this.productId,
    required this.barcode,
    required this.productName,
    required this.productNameEn,
    required this.unitName,
    required this.quantity,
    required this.unitPrice,
    required this.totalPrice,
  });

  factory DailyOrderDetailEntry.fromJson(Map<String, dynamic> json) {
    final double qty = _parseNum(json['Quantity'] ?? json['quantity']);
    final double price = _parseNum(json['UnitPrice'] ?? json['unit_price']);
    final double total = json['TotalPrice'] != null || json['total_price'] != null
        ? _parseNum(json['TotalPrice'] ?? json['total_price'])
        : (qty * price);
    return DailyOrderDetailEntry(
      productId: _parseInt(json['ProductID'] ?? json['product_id']),
      barcode: (json['Barcode'] ?? json['barcode'] ?? '').toString().trim(),
      productName:
          (json['ProductName'] ?? json['product_name'] ?? '').toString().trim(),
      productNameEn: (json['ProductNameEn'] ?? json['product_name_en'] ?? '')
          .toString()
          .trim(),
      unitName: (json['UnitName'] ??
              json['unitName'] ??
              json['unit_name'] ??
              json['unit'] ??
              json['Unit'] ??
              '')
          .toString()
          .trim(),
      quantity: qty,
      unitPrice: price,
      totalPrice: total,
    );
  }

  Map<String, dynamic> toReceiptItemMap() => {
        'ProductID': productId,
        'name': productName,
        'ProductName': productName,
        'ProductNameEn': productNameEn,
        'price': unitPrice,
        'UnitPrice': unitPrice,
        'quantity': quantity,
        'Quantity': quantity,
        'total': totalPrice,
        'TotalPrice': totalPrice,
        'UnitName': unitName,
      };
}

/// صف منتج مجمّع على مستوى جميع طلبات اليوم (ملخص التوصيل)
class DailyOrderProductSummary {
  final int productId;
  final String barcode;
  final String productName;
  final String productNameEn;
  final String unitName;
  final double totalQuantity;
  final int ordersCount;
  final double totalAmount;

  const DailyOrderProductSummary({
    required this.productId,
    required this.barcode,
    required this.productName,
    required this.productNameEn,
    required this.unitName,
    required this.totalQuantity,
    required this.ordersCount,
    required this.totalAmount,
  });

  factory DailyOrderProductSummary.fromJson(Map<String, dynamic> json) {
    return DailyOrderProductSummary(
      productId: _parseInt(json['ProductID'] ?? json['product_id']),
      barcode: (json['Barcode'] ?? json['barcode'] ?? '').toString().trim(),
      productName:
          (json['ProductName'] ?? json['product_name'] ?? '').toString().trim(),
      productNameEn: (json['ProductNameEn'] ?? json['product_name_en'] ?? '')
          .toString()
          .trim(),
      unitName: (json['UnitName'] ??
              json['unitName'] ??
              json['unit_name'] ??
              json['unit'] ??
              '')
          .toString()
          .trim(),
      totalQuantity: _parseNum(json['TotalQuantity'] ?? json['total_quantity']),
      ordersCount: _parseInt(json['OrdersCount'] ?? json['orders_count']),
      totalAmount: _parseNum(json['TotalAmount'] ?? json['total_amount']),
    );
  }
}

/// كيان طلب توصيل يومي واحد مع تفاصيله وبيانات المستلم
class DailyOrderEntry {
  final int invId;
  final String customerName;
  final String phone;
  final String address;
  final String deliveryDate;
  final String deliveryTime;
  final String notes;
  final double totalAmount;
  final double discount;
  final double netAmount;
  final double paidAmount;
  final double remainder;
  final String invType;
  final int? shiftId;
  final String? deviceName;
  final String? partnerName;
  final String paymentStatus;
  final List<DailyOrderDetailEntry> details;
  final Map<String, dynamic> rawMap;

  const DailyOrderEntry({
    required this.invId,
    required this.customerName,
    required this.phone,
    required this.address,
    required this.deliveryDate,
    required this.deliveryTime,
    required this.notes,
    required this.totalAmount,
    required this.discount,
    required this.netAmount,
    required this.paidAmount,
    required this.remainder,
    required this.invType,
    this.shiftId,
    this.deviceName,
    this.partnerName,
    required this.paymentStatus,
    required this.details,
    required this.rawMap,
  });

  bool get isPaid => remainder <= 0.0;

  bool get isPastDue {
    try {
      final now = DateTime.now();
      final deliveryDt = DateTime.parse(deliveryDate);

      if (deliveryDt.year < now.year ||
          (deliveryDt.year == now.year && deliveryDt.month < now.month) ||
          (deliveryDt.year == now.year &&
              deliveryDt.month == now.month &&
              deliveryDt.day < now.day)) {
        return true;
      }

      if (deliveryDt.year == now.year &&
          deliveryDt.month == now.month &&
          deliveryDt.day == now.day &&
          deliveryTime.isNotEmpty) {
        final parts = deliveryTime.split(':');
        if (parts.length >= 2) {
          final hr = int.parse(parts[0]);
          final mn = int.parse(parts[1]);
          final target = DateTime(now.year, now.month, now.day, hr, mn);
          return now.isAfter(target);
        }
      }
    } catch (_) {}
    return false;
  }

  factory DailyOrderEntry.fromJson(Map<String, dynamic> json) {
    final rawDetails = (json['Details'] as List?) ?? const [];
    final parsedDetails = rawDetails
        .whereType<Map>()
        .map((e) => DailyOrderDetailEntry.fromJson(Map<String, dynamic>.from(e)))
        .toList();

    final double netAmt = _parseNum(json['NetAmount'] ?? json['net_amount']);
    final double paidAmt = _parseNum(json['PaidAmount'] ?? json['paid_amount']);
    final double remAmt = _parseNum(json['Remainder'] ?? json['remainder']);

    return DailyOrderEntry(
      invId: _parseInt(json['InvID'] ?? json['inv_id']),
      customerName:
          (json['CustomerName'] ?? json['customer_name'] ?? '').toString().trim(),
      phone: (json['Phone'] ?? json['phone'] ?? '').toString().trim(),
      address: (json['Address'] ?? json['address'] ?? '').toString().trim(),
      deliveryDate: (json['DeliveryDate'] ?? json['delivery_date'] ?? '')
          .toString()
          .split('T')
          .first
          .trim(),
      deliveryTime:
          (json['DeliveryTime'] ?? json['delivery_time'] ?? '').toString().trim(),
      notes: (json['Notes'] ?? json['notes'] ?? '').toString().trim(),
      totalAmount: _parseNum(json['TotalAmount'] ?? json['total_amount']),
      discount: _parseNum(json['Discount'] ?? json['discount']),
      netAmount: netAmt,
      paidAmount: paidAmt,
      remainder: remAmt,
      invType: (json['InvType'] ?? json['inv_type'] ?? 'Sales').toString(),
      shiftId: _parseNullableInt(json['ShiftID'] ?? json['shift_id']),
      deviceName: (json['DeviceName'] ?? json['device_name'])?.toString().trim(),
      partnerName:
          (json['PartnerName'] ?? json['partner_name'])?.toString().trim(),
      paymentStatus: (json['PaymentStatus'] ??
              (remAmt <= 0 ? 'مسدد' : 'آجل'))
          .toString(),
      details: parsedDetails,
      rawMap: Map<String, dynamic>.from(json),
    );
  }

  /// يحول الطلب إلى صيغة الإيصال القياسية المتوافقة مع InvoicePrintDesigner
  Map<String, dynamic> toSingleReceiptMap() {
    return {
      'InvID': invId,
      'id': invId,
      'InvoiceID': invId,
      'PartnerName': customerName.isNotEmpty
          ? customerName
          : (partnerName != null && partnerName!.isNotEmpty
              ? partnerName
              : 'زبون مؤقت'),
      'type': invType.isNotEmpty ? invType : 'Sales',
      'created_at':
          deliveryDate.isNotEmpty ? deliveryDate : DateTime.now().toIso8601String(),
      'total_amount': netAmount,
      'original_total': totalAmount > 0 ? totalAmount : netAmount,
      'discount_amount': discount,
      'paid_amount': paidAmount,
      'voucher_paid_amount': 0.0,
      'remainder': remainder,
      'PaymentSplits': rawMap['PaymentSplits'] ?? rawMap['payment_splits'] ?? [],
      'PaymentAccountName': rawMap['PaymentAccountName'] ??
          rawMap['payment_account_name'] ??
          rawMap['AccountName'],
      'temp_customer_name': customerName,
      'temp_phone': phone,
      'temp_address': address,
      'temp_delivery_date': deliveryDate,
      'temp_delivery_time': deliveryTime,
      'temp_notes': notes,
      'items': details.map((d) => d.toReceiptItemMap()).toList(),
    };
  }
}

/// نموذج التقرير المجمّع القابل لإعادة الاستخدام للطلبات اليومية (Summary of Delivery + Orders)
class DailyOrdersReportModel {
  final String date;
  final int totalOrders;
  final double totalAmount;
  final double totalPaid;
  final double totalRemainder;
  final List<int> orderNumbers;
  final List<DailyOrderEntry> orders;
  final List<DailyOrderProductSummary> itemsSummary;

  const DailyOrdersReportModel({
    required this.date,
    required this.totalOrders,
    required this.totalAmount,
    required this.totalPaid,
    required this.totalRemainder,
    required this.orderNumbers,
    required this.orders,
    required this.itemsSummary,
  });

  factory DailyOrdersReportModel.fromJson(Map<String, dynamic> json) {
    final rawOrders = (json['orders'] as List?) ?? const [];
    final orders = rawOrders
        .whereType<Map>()
        .map((o) => DailyOrderEntry.fromJson(Map<String, dynamic>.from(o)))
        .toList();

    final rawSummary = (json['items_summary'] as List?) ?? const [];
    final itemsSummary = rawSummary
        .whereType<Map>()
        .map((s) =>
            DailyOrderProductSummary.fromJson(Map<String, dynamic>.from(s)))
        .toList();

    final rawNums = (json['order_numbers'] as List?) ?? const [];
    final orderNums = rawNums
        .map(_parseInt)
        .where((id) => id > 0)
        .toList();

    return DailyOrdersReportModel(
      date: (json['date'] ?? '').toString(),
      totalOrders: _parseInt(json['total_orders']) > 0
          ? _parseInt(json['total_orders'])
          : orders.length,
      totalAmount: json['total_amount'] != null
          ? _parseNum(json['total_amount'])
          : orders.fold(0.0, (sum, o) => sum + o.netAmount),
      totalPaid: json['total_paid'] != null
          ? _parseNum(json['total_paid'])
          : orders.fold(0.0, (sum, o) => sum + o.paidAmount),
      totalRemainder: json['total_remainder'] != null
          ? _parseNum(json['total_remainder'])
          : orders.fold(0.0, (sum, o) => sum + o.remainder),
      orderNumbers: orderNums.isNotEmpty
          ? orderNums
          : orders.map((o) => o.invId).where((id) => id > 0).toList(),
      orders: orders,
      itemsSummary: itemsSummary.isNotEmpty
          ? itemsSummary
          : aggregateProductsFromOrders(orders),
    );
  }

  /// يبني نموذج التقرير من قائمة طلبات خام (للتوافق مع API القديم أو البيانات المخزنة مؤقتاً)
  factory DailyOrdersReportModel.fromRawOrders(
    String date,
    List<dynamic> rawOrders,
  ) {
    final orders = rawOrders
        .whereType<Map>()
        .map((o) => DailyOrderEntry.fromJson(Map<String, dynamic>.from(o)))
        .toList();

    return DailyOrdersReportModel(
      date: date,
      totalOrders: orders.length,
      totalAmount: orders.fold(0.0, (sum, o) => sum + o.netAmount),
      totalPaid: orders.fold(0.0, (sum, o) => sum + o.paidAmount),
      totalRemainder: orders.fold(0.0, (sum, o) => sum + o.remainder),
      orderNumbers: orders.map((o) => o.invId).where((id) => id > 0).toList(),
      orders: orders,
      itemsSummary: aggregateProductsFromOrders(orders),
    );
  }

  /// دالة مساعدة مستقلة لتجميع الأصناف وكمياتها وعدد الطلبات من قائمة طلبات
  static List<DailyOrderProductSummary> aggregateProductsFromOrders(
    List<DailyOrderEntry> orders,
  ) {
    final Map<String, _AggAcc> grouped = {};
    for (final ord in orders) {
      for (final d in ord.details) {
        final key = d.productId > 0
            ? 'id:${d.productId}:${d.unitName}'
            : 'name:${d.productName}:${d.unitName}';
        final acc = grouped.putIfAbsent(
          key,
          () => _AggAcc(
            productId: d.productId,
            barcode: d.barcode,
            productName: d.productName,
            productNameEn: d.productNameEn,
            unitName: d.unitName,
          ),
        );
        acc.totalQuantity += d.quantity;
        acc.totalAmount += d.totalPrice;
        if (ord.invId > 0) acc.orderIds.add(ord.invId);
      }
    }

    final result = grouped.values
        .map((a) => DailyOrderProductSummary(
              productId: a.productId,
              barcode: a.barcode,
              productName: a.productName,
              productNameEn: a.productNameEn,
              unitName: a.unitName,
              totalQuantity: a.totalQuantity,
              ordersCount: a.orderIds.length,
              totalAmount: a.totalAmount,
            ))
        .toList();

    result.sort((a, b) => b.totalQuantity.compareTo(a.totalQuantity));
    return result;
  }
}

class _AggAcc {
  final int productId;
  final String barcode;
  final String productName;
  final String productNameEn;
  final String unitName;
  double totalQuantity = 0.0;
  double totalAmount = 0.0;
  final Set<int> orderIds = <int>{};

  _AggAcc({
    required this.productId,
    required this.barcode,
    required this.productName,
    required this.productNameEn,
    required this.unitName,
  });
}
