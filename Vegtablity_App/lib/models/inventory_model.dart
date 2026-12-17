class WastageItem {
  final int productID;
  final String productName;
  final String barcode;
  final String unitName;
  double quantity;
  double costPrice;
  double stockBefore;

  WastageItem({
    required this.productID,
    required this.productName,
    required this.barcode,
    required this.unitName,
    required this.quantity,
    required this.costPrice,
    this.stockBefore = 0.0,
  });

  double get totalCost => quantity * costPrice;

  Map<String, dynamic> toJson() {
    return {
      'ProductID': productID,
      'ProductName': productName,
      'UnitName': unitName,
      'Barcode': barcode,
      'Quantity': quantity,
      'CostPrice': costPrice,
      'StockBefore': stockBefore,
    };
  }

  factory WastageItem.fromJson(Map<String, dynamic> json) {
    return WastageItem(
      productID: json['product_id'] ?? json['ProductID'] as int,
      productName: json['product_name'] ?? json['ProductName'] ?? '',
      barcode: json['barcode'] ?? json['Barcode'] ?? '',
      unitName: json['unit_name'] ?? json['UnitName'] ?? '',
      quantity: (json['quantity'] ?? json['Quantity'] as num).toDouble(),
      costPrice: (json['cost_price'] ?? json['CostPrice'] as num).toDouble(),
      stockBefore: (json['stock_before'] ?? json['StockBefore'] as num?)?.toDouble() ?? 0.0,
    );
  }
}

class StockTakeItem {
  final int productID;
  final String productName;
  final String barcode;
  final String unitName;
  final String catName;
  double systemQty;
  double actualQty;
  double costPrice;
  bool isCounted;
  DateTime? countedAt;

  StockTakeItem({
    required this.productID,
    required this.productName,
    required this.barcode,
    required this.unitName,
    this.catName = '',
    required this.systemQty,
    required this.actualQty,
    required this.costPrice,
    this.isCounted = false,
    this.countedAt,
  });

  double get diffQty => actualQty - systemQty;
  double get diffValue => diffQty * costPrice;

  Map<String, dynamic> toJson() {
    return {
      'ProductID': productID,
      'ProductName': productName,
      'UnitName': unitName,
      'Barcode': barcode,
      'SystemQuantity': systemQty,
      'ActualQuantity': actualQty,
      'CostPrice': costPrice,
    };
  }

  Map<String, dynamic> toDraftJson() {
    return {
      ...toJson(),
      'CatName': catName,
      'IsCounted': isCounted,
      'CountedAt': countedAt?.toIso8601String(),
    };
  }

  factory StockTakeItem.fromJson(Map<String, dynamic> json) {
    return StockTakeItem(
      productID: (json['product_id'] ?? json['ProductID'] as num).toInt(),
      productName: (json['product_name'] ?? json['ProductName'] ?? '').toString(),
      barcode: (json['barcode'] ?? json['Barcode'] ?? '').toString(),
      unitName: (json['unit_name'] ?? json['UnitName'] ?? '').toString(),
      catName: (json['cat_name'] ?? json['CatName'] ?? '').toString(),
      systemQty: ((json['system_qty'] ?? json['SystemQuantity']) as num?)?.toDouble() ?? 0.0,
      actualQty: ((json['actual_qty'] ?? json['ActualQuantity']) as num?)?.toDouble() ?? 0.0,
      costPrice: ((json['cost_price'] ?? json['CostPrice']) as num?)?.toDouble() ?? 0.0,
      isCounted: json['IsCounted'] == true || json['is_counted'] == true,
      countedAt: json['CountedAt'] != null
          ? DateTime.tryParse(json['CountedAt'].toString())
          : null,
    );
  }
}
