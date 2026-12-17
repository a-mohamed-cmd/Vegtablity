class RecipeHeader {
  final int recipeID;
  final int productID;
  final String productName;
  final String? barcode;
  final int? productType;
  final int? warehouseId;
  final String? warehouseName;
  final int? userId;
  final String? userName;
  final double yieldQty;
  final double batchTotalCost;
  final double totalCost;
  final String? notes;
  final String? createdDate;
  final int ingredientsCount;
  final List<RecipeDetailItem> details;

  RecipeHeader({
    required this.recipeID,
    required this.productID,
    required this.productName,
    this.barcode,
    this.productType,
    this.warehouseId,
    this.warehouseName,
    this.userId,
    this.userName,
    this.yieldQty = 1.0,
    this.batchTotalCost = 0.0,
    required this.totalCost,
    this.notes,
    this.createdDate,
    required this.ingredientsCount,
    this.details = const [],
  });

  factory RecipeHeader.fromJson(Map<String, dynamic> json) {
    final double parsedYield = (json['YieldQty'] as num?)?.toDouble() ?? 1.0;
    final double safeYield = parsedYield > 0 ? parsedYield : 1.0;
    final double parsedUnitCost = (json['TotalCost'] as num?)?.toDouble() ?? 0.0;
    final double parsedBatchCost =
        (json['BatchTotalCost'] as num?)?.toDouble() ?? (parsedUnitCost * safeYield);
    return RecipeHeader(
      recipeID: json['RecipeID'] ?? 0,
      productID: json['ProductID'] ?? 0,
      productName: json['ProductName'] ?? '',
      barcode: json['Barcode'],
      productType: json['ProductType'],
      warehouseId: (json['WarehouseID'] as num?)?.toInt() ??
          (json['warehouse_id'] as num?)?.toInt(),
      warehouseName: (json['WarehouseName'] ?? json['warehouse_name'])?.toString(),
      userId: (json['UserID'] as num?)?.toInt() ??
          (json['user_id'] as num?)?.toInt(),
      userName: (json['UserName'] ?? json['user_name'])?.toString(),
      yieldQty: safeYield,
      batchTotalCost: parsedBatchCost,
      totalCost: parsedUnitCost,
      notes: json['Notes'],
      createdDate: (json['CreatedDate'] ?? json['created_date'])?.toString(),
      ingredientsCount: json['IngredientsCount'] ?? 0,
      details: (json['Details'] as List<dynamic>?)
              ?.map((d) => RecipeDetailItem.fromJson(d))
              .toList() ??
          [],
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'RecipeID': recipeID,
      'ProductID': productID,
      'ProductName': productName,
      'Barcode': barcode,
      'ProductType': productType,
      'WarehouseID': warehouseId,
      'WarehouseName': warehouseName,
      'UserID': userId,
      'UserName': userName,
      'YieldQty': yieldQty,
      'BatchTotalCost': batchTotalCost,
      'TotalCost': totalCost,
      'Notes': notes,
      'CreatedDate': createdDate,
      'IngredientsCount': ingredientsCount,
      'Details': details.map((d) => d.toJson()).toList(),
    };
  }
}

class RecipeDetailItem {
  final int? recipeDetailID;
  final int? recipeID;
  final int ingredientProductID;
  final String ingredientName;
  final String? ingredientBarcode;
  final String? unitName;
  double qty;
  double perUnitQty;
  double unitCost;
  double lineCost;

  RecipeDetailItem({
    this.recipeDetailID,
    this.recipeID,
    required this.ingredientProductID,
    required this.ingredientName,
    this.ingredientBarcode,
    this.unitName,
    required this.qty,
    this.perUnitQty = 0.0,
    required this.unitCost,
    required this.lineCost,
  });

  factory RecipeDetailItem.fromJson(Map<String, dynamic> json) {
    return RecipeDetailItem(
      recipeDetailID: json['RecipeDetailID'],
      recipeID: json['RecipeID'],
      ingredientProductID: json['IngredientProductID'] ?? 0,
      ingredientName: json['IngredientName'] ?? '',
      ingredientBarcode: json['IngredientBarcode'],
      unitName: json['UnitName'],
      qty: (json['Qty'] as num?)?.toDouble() ?? 0.0,
      perUnitQty: (json['PerUnitQty'] as num?)?.toDouble() ?? 0.0,
      unitCost: (json['UnitCost'] as num?)?.toDouble() ?? 0.0,
      lineCost: (json['LineCost'] as num?)?.toDouble() ?? 0.0,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'RecipeDetailID': recipeDetailID,
      'RecipeID': recipeID,
      'IngredientProductID': ingredientProductID,
      'IngredientName': ingredientName,
      'IngredientBarcode': ingredientBarcode,
      'UnitName': unitName,
      'Qty': qty,
      'PerUnitQty': perUnitQty,
      'Cost': unitCost,
      'LineCost': lineCost,
    };
  }
}
