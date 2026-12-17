class WarehouseTransferItem {
  int? transferDetailID;
  final int productID;
  final String productName;
  final String barcode;
  final String unitName;
  final int productType;
  double quantity;
  double unitCost;
  double availableQtyInFromWarehouse;
  bool wasExploded;

  WarehouseTransferItem({
    this.transferDetailID,
    required this.productID,
    required this.productName,
    this.barcode = '',
    this.unitName = 'حبة',
    this.productType = 1,
    required this.quantity,
    required this.unitCost,
    this.availableQtyInFromWarehouse = 0.0,
    this.wasExploded = false,
  });

  double get totalCost => quantity * unitCost;

  factory WarehouseTransferItem.fromJson(Map<String, dynamic> json) {
    return WarehouseTransferItem(
      transferDetailID: json['TransferDetailID'] as int?,
      productID: (json['ProductID'] as num?)?.toInt() ?? 0,
      productName: (json['ProductName'] ?? '').toString(),
      barcode: (json['Barcode'] ?? '').toString(),
      unitName: (json['UnitName'] ?? 'حبة').toString(),
      productType: (json['ProductType'] as num?)?.toInt() ?? 1,
      quantity: (json['Quantity'] as num?)?.toDouble() ?? 1.0,
      unitCost: (json['UnitCost'] as num?)?.toDouble() ?? 0.0,
      availableQtyInFromWarehouse:
          (json['AvailableQtyInFromWarehouse'] as num?)?.toDouble() ?? 0.0,
      wasExploded: json['WasExploded'] == true,
    );
  }

  Map<String, dynamic> toApiJson() {
    return {
      'ProductID': productID,
      'Quantity': quantity,
      'UnitCost': unitCost,
    };
  }

  Map<String, dynamic> toPrintJson() {
    return {
      'ProductID': productID,
      'ProductName': productName,
      'Barcode': barcode,
      'UnitName': unitName,
      'Quantity': quantity,
      'UnitCost': unitCost,
      'TotalCost': totalCost,
      'WasExploded': wasExploded,
    };
  }
}

class WarehouseTransferHeader {
  final int transferID;
  final String transferNumber;
  final String transferDate;
  final int fromWarehouseID;
  final String fromWarehouseName;
  final int toWarehouseID;
  final String toWarehouseName;
  final double totalQty;
  final double totalCost;
  final bool isPosted;
  final int? shiftID;
  final String? deviceName;
  final String? notes;
  final String? createdByName;
  final String? createdAt;
  final List<WarehouseTransferItem> details;

  WarehouseTransferHeader({
    required this.transferID,
    required this.transferNumber,
    required this.transferDate,
    required this.fromWarehouseID,
    required this.fromWarehouseName,
    required this.toWarehouseID,
    required this.toWarehouseName,
    required this.totalQty,
    required this.totalCost,
    required this.isPosted,
    this.shiftID,
    this.deviceName,
    this.notes,
    this.createdByName,
    this.createdAt,
    this.details = const [],
  });

  static String? _firstNonEmpty(List<dynamic> candidates) {
    for (final c in candidates) {
      final text = (c ?? '').toString().trim();
      if (text.isNotEmpty && text != 'null') return text;
    }
    return null;
  }

  factory WarehouseTransferHeader.fromJson(Map<String, dynamic> json) {
    return WarehouseTransferHeader(
      transferID: (json['TransferID'] as num?)?.toInt() ?? 0,
      transferNumber: (json['TransferNumber'] ?? '').toString(),
      transferDate: (json['TransferDate'] ?? '').toString(),
      fromWarehouseID: (json['FromWarehouseID'] as num?)?.toInt() ?? 0,
      fromWarehouseName: (json['FromWarehouseName'] ?? '').toString(),
      toWarehouseID: (json['ToWarehouseID'] as num?)?.toInt() ?? 0,
      toWarehouseName: (json['ToWarehouseName'] ?? '').toString(),
      totalQty: (json['TotalQty'] as num?)?.toDouble() ?? 0.0,
      totalCost: (json['TotalCost'] as num?)?.toDouble() ?? 0.0,
      isPosted: json['IsPosted'] == true,
      shiftID: (json['ShiftID'] as num?)?.toInt(),
      deviceName: _firstNonEmpty([json['DeviceName'], json['deviceName']]),
      notes: json['Notes']?.toString(),
      createdByName: _firstNonEmpty([
        json['CreatedByName'],
        json['UserName'],
        json['Username'],
      ]),
      createdAt: json['CreatedAt']?.toString(),
      details: (json['Details'] as List<dynamic>?)
              ?.map((d) =>
                  WarehouseTransferItem.fromJson(Map<String, dynamic>.from(d)))
              .toList() ??
          [],
    );
  }
}

class UnpostImpactResult {
  final bool hasImpact;
  final int downstreamSalesCount;
  final int downstreamOtherCount;
  final int negativeStockItemsCount;
  final String affectedProductNames;

  UnpostImpactResult({
    this.hasImpact = false,
    this.downstreamSalesCount = 0,
    this.downstreamOtherCount = 0,
    this.negativeStockItemsCount = 0,
    this.affectedProductNames = '',
  });

  factory UnpostImpactResult.fromJson(Map<String, dynamic> json) {
    return UnpostImpactResult(
      hasImpact: json['HasImpact'] == true || json['HasImpact'] == 1,
      downstreamSalesCount:
          (json['DownstreamSalesCount'] as num?)?.toInt() ?? 0,
      downstreamOtherCount:
          (json['DownstreamOtherCount'] as num?)?.toInt() ?? 0,
      negativeStockItemsCount:
          (json['NegativeStockItemsCount'] as num?)?.toInt() ?? 0,
      affectedProductNames: (json['AffectedProductNames'] ?? '').toString(),
    );
  }
}
