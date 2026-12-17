import 'dart:math';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../providers/auth_provider.dart';
import '../providers/recipe_provider.dart';
import '../providers/settings_provider.dart';
import '../models/recipe_model.dart';
import '../services/printer_service.dart';
import '../services/api_service.dart';
import '../controls/numeric_math_box.dart';
import '../core/utils/app_snackbar.dart';
import '../errors/snap_message_service.dart';
import '../widgets/product_entry_scanner.dart';
import 'add_recipe_screen.dart';

class RecipeManagementScreen extends StatefulWidget {
  const RecipeManagementScreen({Key? key}) : super(key: key);

  @override
  State<RecipeManagementScreen> createState() => _RecipeManagementScreenState();
}

class _RecipeManagementScreenState extends State<RecipeManagementScreen> {
  int? _activeWarehouseId;
  String? _activeWarehouseName;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _loadActiveWarehouseAndData();
    });
  }

  Future<void> _loadActiveWarehouseAndData() async {
    final prefs = await SharedPreferences.getInstance();
    setState(() {
      _activeWarehouseId = prefs.getInt('selected_warehouse_id');
      _activeWarehouseName = prefs.getString('selected_warehouse_name');
    });

    final recipeProvider = Provider.of<RecipeProvider>(context, listen: false);
    await recipeProvider.fetchAllRecipes();
    await recipeProvider.loadTargetProducts(warehouseId: _activeWarehouseId);
    await recipeProvider.loadRecipeIngredients(warehouseId: _activeWarehouseId);
  }

  void _openCameraScanner(BuildContext context, Function(String) onBarcodeScanned) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (_) => SizedBox(
        height: MediaQuery.of(context).size.height * 0.85,
        child: ProductEntryScanner(
          searchMode: CatalogSearchMode.targetProducts,
          onBarcodeSubmitted: onBarcodeScanned,
          onProductSelected: (prod) {
            final int prodID = prod['ProductID'] ?? prod['product_id'] ?? 0;
            final String prodName = prod['ProductName'] ?? prod['name'] ?? '';

            if (prodID > 0) {
              Navigator.pop(context); // Close bottom sheet modal

              final recipeProvider = Provider.of<RecipeProvider>(context, listen: false);
              final recipeMatch = recipeProvider.recipes.firstWhere(
                (r) => r.productID == prodID,
                orElse: () => RecipeHeader(
                  recipeID: 0,
                  productID: 0,
                  productName: '',
                  ingredientsCount: 0,
                  totalCost: 0,
                ),
              );

              if (recipeMatch.productID > 0) {
                _navigateToCreateRecipe(prodID, prodName);
              } else {
                SnapMessageService.showInfo(
                  context,
                  'المنتج ($prodName) ليس له وصفة مسجلة بعد، يمكنك إعداد الوصفة الآن 👌',
                );
                _navigateToCreateRecipe(prodID, prodName);
              }
            } else {
              final String code = prod['Barcode'] ?? prod['barcode'] ?? '';
              if (code.isNotEmpty) {
                onBarcodeScanned(code);
              }
            }
          },
        ),
      ),
    );
  }

  Future<void> _navigateToCreateRecipe([int? initialProductID, String? initialProductName]) async {
    final result = await Navigator.push(
      context,
      MaterialPageRoute(
        builder: (context) => AddRecipeScreen(
          initialProductID: initialProductID,
          initialProductName: initialProductName,
        ),
      ),
    );
    if (result == true) {
      _loadActiveWarehouseAndData();
    }
  }

  void _openBarcodeSearchScanner(BuildContext context) {
    _openCameraScanner(context, (scannedCode) async {
      final recipeProvider = Provider.of<RecipeProvider>(context, listen: false);
      final apiService = Provider.of<ApiService>(context, listen: false);
      final String trimmed = scannedCode.trim();
      if (trimmed.isEmpty) return;

      // 1. Search in existing loaded recipes list (Manufactured/Semi-Finished only)
      final recipeMatch = recipeProvider.recipes.firstWhere(
        (r) => r.barcode == trimmed || (r.barcode != null && r.barcode!.trim() == trimmed),
        orElse: () => RecipeHeader(
          recipeID: 0,
          productID: 0,
          productName: '',
          ingredientsCount: 0,
          totalCost: 0,
        ),
      );

      if (recipeMatch.productID > 0) {
        Navigator.pop(context); // Close camera sheet
        _navigateToCreateRecipe(recipeMatch.productID, recipeMatch.productName);
        return;
      }

      // 2. Fetch product by barcode via API
      try {
        final response = await apiService.getProductByBarcode(trimmed);
        if (response.statusCode == 200 && response.data != null) {
          final int prodID = response.data['ProductID'] ?? response.data['product_id'] ?? 0;
          final String prodName = response.data['ProductName'] ?? response.data['name'] ?? '';
          final int prodType = (response.data['ProductType'] as num?)?.toInt() ?? 1;

          // Check if product is Manufactured (2) or Semi-Finished (3)
          if (prodID > 0 && (prodType == 2 || prodType == 3)) {
            Navigator.pop(context); // Close camera sheet

            SnapMessageService.showInfo(
              context,
              'المنتج ($prodName) ليس له وصفة مسجلة بعد، يمكنك إعداد الوصفة الآن 👌',
            );

            _navigateToCreateRecipe(prodID, prodName);
            return;
          }
        }
      } catch (_) {}

      // 3. Product not found in DB at all: Prompt for quick add with ProductType selector (Manufactured / Semi-finished)
      Navigator.pop(context);
      _showQuickAddForRecipeTargetDialog(trimmed, apiService);
    });
  }

  String _generateUniqueBarcode(List<dynamic> existingProducts) {
    final Set<String> existingBarcodes = existingProducts
        .map((p) => (p['Barcode'] ?? p['barcode'] ?? '').toString().trim())
        .where((b) => b.isNotEmpty)
        .toSet();

    final random = Random();
    String code;
    do {
      final numStr = (10000000 + random.nextInt(89999999)).toString();
      code = '29$numStr';
    } while (existingBarcodes.contains(code));

    return code;
  }

  void _showQuickAddForRecipeTargetDialog(String scannedBarcode, ApiService apiService) {
    final bool isManualEntry = scannedBarcode.trim().isEmpty;
    final recipeProvider = Provider.of<RecipeProvider>(context, listen: false);

    final String initialBarcode = isManualEntry
        ? _generateUniqueBarcode(recipeProvider.targetProducts)
        : scannedBarcode.trim();

    final barcodeController = TextEditingController(text: initialBarcode);
    final nameController = TextEditingController(text: !isManualEntry ? 'منتج مصنع - $scannedBarcode' : '');
    final purchasePriceController = TextEditingController(text: '0.00');
    final salePriceController = TextEditingController(text: '0.00');
    int selectedProductType = 2; // Default to Manufactured Product

    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (ctx) {
        return StatefulBuilder(
          builder: (context, setDialogState) {
            return AlertDialog(
              backgroundColor: Colors.grey[900],
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
              title: Row(
                children: const [
                  Icon(Icons.add_business, color: Colors.amberAccent),
                  SizedBox(width: 8),
                  Text(
                    'إضافة منتج جديد (حفظ سريع)',
                    style: TextStyle(color: Colors.white, fontWeight: FontWeight.bold, fontSize: 16),
                  ),
                ],
              ),
              content: SingleChildScrollView(
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (!isManualEntry)
                      Padding(
                        padding: const EdgeInsets.only(bottom: 8.0),
                        child: Text(
                          'رمز الباركود الممسوح: $scannedBarcode',
                          style: const TextStyle(color: Colors.tealAccent, fontWeight: FontWeight.bold, fontSize: 13),
                        ),
                      )
                    else ...[
                      TextFormField(
                        controller: barcodeController,
                        style: const TextStyle(color: Colors.white),
                        decoration: InputDecoration(
                          labelText: 'رمز الباركود (يدوي / تلقائي فريد) *',
                          labelStyle: const TextStyle(color: Colors.teal),
                          suffixIcon: IconButton(
                            icon: const Icon(Icons.autorenew, color: Colors.amberAccent),
                            tooltip: 'توليد باركود فريد جديد',
                            onPressed: () {
                              barcodeController.text = _generateUniqueBarcode(recipeProvider.targetProducts);
                            },
                          ),
                          enabledBorder: const OutlineInputBorder(borderSide: BorderSide(color: Colors.grey)),
                          focusedBorder: const OutlineInputBorder(borderSide: BorderSide(color: Colors.teal)),
                          contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                        ),
                      ),
                      const SizedBox(height: 10),
                    ],

                    const Text('تصنيف المنتج المستهدف:', style: TextStyle(color: Colors.white70, fontSize: 12)),
                    const SizedBox(height: 4),
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 10),
                      decoration: BoxDecoration(
                        color: Colors.grey[800],
                        borderRadius: BorderRadius.circular(8),
                        border: Border.all(color: Colors.teal),
                      ),
                      child: DropdownButtonHideUnderline(
                        child: DropdownButton<int>(
                          value: selectedProductType,
                          dropdownColor: Colors.grey[850],
                          isExpanded: true,
                          style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold),
                          items: const [
                            DropdownMenuItem(value: 2, child: Text('🏭 منتج مصنع (نهائي)')),
                            DropdownMenuItem(value: 3, child: Text('⚙️ منتج وسيط (نصف تصنيع)')),
                          ],
                          onChanged: (val) {
                            if (val != null) {
                              setDialogState(() {
                                selectedProductType = val;
                              });
                            }
                          },
                        ),
                      ),
                    ),
                    const SizedBox(height: 12),

                    TextFormField(
                      controller: nameController,
                      autofocus: true,
                      style: const TextStyle(color: Colors.white),
                      decoration: const InputDecoration(
                        labelText: 'اسم المنتج *',
                        labelStyle: TextStyle(color: Colors.teal),
                        enabledBorder: OutlineInputBorder(borderSide: BorderSide(color: Colors.grey)),
                        focusedBorder: OutlineInputBorder(borderSide: BorderSide(color: Colors.teal)),
                        contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                      ),
                    ),
                    const SizedBox(height: 10),

                    NumericMathBox(
                      controller: purchasePriceController,
                      decimalPlaces: 3,
                      textAlign: TextAlign.right,
                      style: const TextStyle(color: Colors.white),
                      decoration: const InputDecoration(
                        labelText: 'سعر التكلفة المبدئي',
                        labelStyle: TextStyle(color: Colors.teal),
                        enabledBorder: OutlineInputBorder(borderSide: BorderSide(color: Colors.grey)),
                        focusedBorder: OutlineInputBorder(borderSide: BorderSide(color: Colors.teal)),
                        contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                      ),
                    ),
                    const SizedBox(height: 10),

                    NumericMathBox(
                      controller: salePriceController,
                      decimalPlaces: 3,
                      textAlign: TextAlign.right,
                      style: const TextStyle(color: Colors.white),
                      decoration: const InputDecoration(
                        labelText: 'سعر البيع',
                        labelStyle: TextStyle(color: Colors.teal),
                        enabledBorder: OutlineInputBorder(borderSide: BorderSide(color: Colors.grey)),
                        focusedBorder: OutlineInputBorder(borderSide: BorderSide(color: Colors.teal)),
                        contentPadding: EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                      ),
                    ),
                  ],
                ),
              ),
              actions: [
                TextButton(
                  onPressed: () => Navigator.pop(ctx),
                  child: const Text('إلغاء', style: TextStyle(color: Colors.redAccent)),
                ),
                ElevatedButton.icon(
                  style: ElevatedButton.styleFrom(backgroundColor: const Color(0xFF2ECC71)),
                  icon: const Icon(Icons.bolt, color: Colors.white),
                  label: const Text('حفظ وفتح الوصفة ⚡', style: TextStyle(color: Colors.white, fontWeight: FontWeight.bold)),
                  onPressed: () async {
                    final String name = nameController.text.trim();
                    final String targetBarcode = isManualEntry
                        ? (barcodeController.text.trim().isNotEmpty
                            ? barcodeController.text.trim()
                            : _generateUniqueBarcode(recipeProvider.targetProducts))
                        : scannedBarcode.trim();

                    final double purchasePrice = NumericMathBox.tryEvaluateExpression(purchasePriceController.text.trim()) ?? 0.0;
                    final double salePrice = NumericMathBox.tryEvaluateExpression(salePriceController.text.trim()) ?? 0.0;

                    if (name.isEmpty) {
                      SnapMessageService.showWarning(
                        context,
                        'يرجى إدخال اسم المنتج',
                      );
                      return;
                    }

                    Navigator.pop(ctx);

                    try {
                      final payload = {
                        'Barcode': targetBarcode,
                        'ProductName': name,
                        'PurchasePrice': purchasePrice,
                        'SalePrice': salePrice,
                        'ProductType': selectedProductType,
                      };

                      final resp = await apiService.quickAddProduct(payload);
                      if (resp.statusCode == 200 || resp.statusCode == 201) {
                        final int newProdId = (resp.data != null && resp.data['ProductID'] != null)
                            ? (resp.data['ProductID'] as num).toInt()
                            : 0;
                        await _loadActiveWarehouseAndData();

                        if (mounted) {
                          SnapMessageService.showSuccess(
                            context,
                            '✅ تم حفظ المنتج ($name) بنجاح 👌',
                          );
                        }

                        if (newProdId > 0 && mounted) {
                          _navigateToCreateRecipe(newProdId, name);
                        }
                      }
                    } catch (e) {
                      if (mounted) {
                        AppSnackBar.showError(context, e, prefix: 'خطأ أثناء الحفظ السريع');
                      }
                    }
                  },
                ),
              ],
            );
          },
        );
      },
    );
  }

  String _formatDateLabel(String? rawDate) {
    final s = (rawDate ?? '').trim();
    if (s.isEmpty) return '';
    final parsed = DateTime.tryParse(s);
    if (parsed != null) {
      final d = parsed.day.toString().padLeft(2, '0');
      final m = parsed.month.toString().padLeft(2, '0');
      final y = parsed.year.toString();
      return '$d/$m/$y';
    }
    return s.split('T').first.split(' ').first;
  }

  String _formatNumClean(double val) {
    if ((val - val.roundToDouble()).abs() < 0.0001) {
      return val.toInt().toString();
    }
    return val
        .toStringAsFixed(2)
        .replaceFirst(RegExp(r'0+$'), '')
        .replaceFirst(RegExp(r'\.$'), '');
  }

  @override
  Widget build(BuildContext context) {
    final recipeProvider = Provider.of<RecipeProvider>(context);
    final currencySymbol =
        Provider.of<SettingsProvider>(context).currencySymbol;

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        title: Column(
          children: [
            const Text('إدارة وصفات المنتجات',
                style: TextStyle(fontWeight: FontWeight.bold, fontSize: 18)),
            if (_activeWarehouseName != null && _activeWarehouseName!.isNotEmpty)
              Text(
                'المستودع النشط: $_activeWarehouseName',
                style: const TextStyle(fontSize: 12, color: Colors.white70),
              ),
          ],
        ),
        backgroundColor: const Color(0xFF2C3E50),
        foregroundColor: Colors.white,
        centerTitle: true,
        actions: [
          IconButton(
            icon: const Icon(Icons.qr_code_scanner, color: Colors.amberAccent),
            tooltip: 'مسح باركود لبحث الوصفات المسجلة',
            onPressed: () => _openBarcodeSearchScanner(context),
          ),
          IconButton(
            icon: const Icon(Icons.refresh),
            tooltip: 'تحديث البيانات',
            onPressed: _loadActiveWarehouseAndData,
          ),
        ],
      ),
      floatingActionButton: Semantics(
        label: 'إضافة وصفة جديدة',
        button: true,
        child: FloatingActionButton(
          onPressed: () => _navigateToCreateRecipe(),
          backgroundColor: const Color(0xFF2ECC71),
          foregroundColor: Colors.white,
          tooltip: 'إضافة وصفة جديدة',
          child: const Icon(Icons.add_rounded, size: 30),
        ),
      ),
      body: recipeProvider.isLoading
          ? const Center(child: CircularProgressIndicator())
          : recipeProvider.recipes.isEmpty
              ? Center(
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      const Icon(Icons.receipt_long,
                          size: 64, color: Colors.grey),
                      const SizedBox(height: 16),
                      const Text(
                        'لا توجد وصفات منتجات مسجلة',
                        style: TextStyle(fontSize: 16, color: Colors.grey),
                      ),
                      const SizedBox(height: 16),
                      Tooltip(
                        message: 'إضافة وصفة جديدة',
                        child: Semantics(
                          label: 'إضافة وصفة جديدة',
                          button: true,
                          child: IconButton.filled(
                            onPressed: () => _navigateToCreateRecipe(),
                            icon: const Icon(Icons.add_rounded, size: 28),
                            style: IconButton.styleFrom(
                              backgroundColor: const Color(0xFF2ECC71),
                              foregroundColor: Colors.white,
                              padding: const EdgeInsets.all(14),
                            ),
                          ),
                        ),
                      ),
                    ],
                  ),
                )
              : RefreshIndicator(
                  onRefresh: _loadActiveWarehouseAndData,
                  child: ListView.builder(
                    padding: const EdgeInsets.fromLTRB(12, 12, 12, 90),
                    itemCount: recipeProvider.recipes.length,
                    itemBuilder: (context, index) {
                      final recipe = recipeProvider.recipes[index];
                      final String barcodeStr =
                          (recipe.barcode ?? '').trim();
                      final String dateStr =
                          _formatDateLabel(recipe.createdDate);
                      final String userStr =
                          (recipe.userName ?? '').trim();
                      final String warehouseStr =
                          (recipe.warehouseName ?? '').trim();
                      final String notesStr = (recipe.notes ?? '').trim();

                      return Card(
                        elevation: 0,
                        margin: const EdgeInsets.only(bottom: 10),
                        color: Colors.white,
                        shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(14),
                          side: const BorderSide(color: Color(0xFFE2E8F0)),
                        ),
                        child: InkWell(
                          borderRadius: BorderRadius.circular(14),
                          onTap: () => _navigateToCreateRecipe(
                              recipe.productID, recipe.productName),
                          child: Padding(
                            padding: const EdgeInsets.all(12),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.stretch,
                              children: [
                                // Top Row (Standard History Card Layout - Rule 7.8):
                                // Start: #ID + Barcode + Date, Recipe Name, UserName
                                // End: Action Icon Buttons at top
                                Row(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Expanded(
                                      child: Column(
                                        crossAxisAlignment:
                                            CrossAxisAlignment.start,
                                        children: [
                                          Wrap(
                                            spacing: 8,
                                            runSpacing: 2,
                                            crossAxisAlignment:
                                                WrapCrossAlignment.center,
                                            children: [
                                              Text(
                                                '#${recipe.recipeID}',
                                                style: const TextStyle(
                                                  fontWeight: FontWeight.bold,
                                                  fontSize: 12.5,
                                                  color: Color(0xFF0284C7),
                                                ),
                                              ),
                                              if (barcodeStr.isNotEmpty)
                                                Text(
                                                  'كود: $barcodeStr',
                                                  style: const TextStyle(
                                                    fontSize: 11.5,
                                                    fontWeight: FontWeight.w600,
                                                    color: Color(0xFF475569),
                                                  ),
                                                ),
                                              if (dateStr.isNotEmpty)
                                                Text(
                                                  dateStr,
                                                  style: const TextStyle(
                                                    fontSize: 11,
                                                    color: Color(0xFF64748B),
                                                  ),
                                                ),
                                            ],
                                          ),
                                          const SizedBox(height: 4),
                                          Text(
                                            recipe.productName,
                                            maxLines: 1,
                                            overflow: TextOverflow.ellipsis,
                                            style: const TextStyle(
                                              fontWeight: FontWeight.bold,
                                              fontSize: 15,
                                              color: Color(0xFF0F172A),
                                            ),
                                          ),
                                          if (userStr.isNotEmpty) ...[
                                            const SizedBox(height: 4),
                                            Row(
                                              mainAxisSize: MainAxisSize.min,
                                              children: [
                                                const Icon(
                                                  Icons.person_outline_rounded,
                                                  size: 14,
                                                  color: Color(0xFF64748B),
                                                ),
                                                const SizedBox(width: 4),
                                                Flexible(
                                                  child: Text(
                                                    userStr,
                                                    maxLines: 1,
                                                    overflow:
                                                        TextOverflow.ellipsis,
                                                    style: const TextStyle(
                                                      fontSize: 11.5,
                                                      fontWeight:
                                                          FontWeight.w600,
                                                      color: Color(0xFF64748B),
                                                    ),
                                                  ),
                                                ),
                                              ],
                                            ),
                                          ],
                                        ],
                                      ),
                                    ),
                                    const SizedBox(width: 6),
                                    // Top-End Action Icons ONLY (No status text badges)
                                    Row(
                                      mainAxisSize: MainAxisSize.min,
                                      children: [
                                        Tooltip(
                                          message: 'تعديل الوصفة',
                                          child: Material(
                                            color: const Color(0xFFE0F2FE),
                                            borderRadius:
                                                BorderRadius.circular(8),
                                            child: InkWell(
                                              borderRadius:
                                                  BorderRadius.circular(8),
                                              onTap: () =>
                                                  _navigateToCreateRecipe(
                                                      recipe.productID,
                                                      recipe.productName),
                                              child: const Padding(
                                                padding: EdgeInsets.all(7),
                                                child: Icon(
                                                  Icons.edit_outlined,
                                                  size: 18,
                                                  color: Color(0xFF0284C7),
                                                ),
                                              ),
                                            ),
                                          ),
                                        ),
                                        const SizedBox(width: 6),
                                        Tooltip(
                                          message: 'طباعة الإيصال الحراري للوصفة',
                                          child: Material(
                                            color: const Color(0xFFF3E8FF),
                                            borderRadius:
                                                BorderRadius.circular(8),
                                            child: InkWell(
                                              borderRadius:
                                                  BorderRadius.circular(8),
                                              onTap: () => _printRecipeReceipt(
                                                  context, recipe),
                                              child: const Padding(
                                                padding: EdgeInsets.all(7),
                                                child: Icon(
                                                  Icons.print_rounded,
                                                  size: 18,
                                                  color: Color(0xFF7E22CE),
                                                ),
                                              ),
                                            ),
                                          ),
                                        ),
                                      ],
                                    ),
                                  ],
                                ),
                                const SizedBox(height: 8),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                const SizedBox(height: 8),
                                // Bottom Details: Warehouse, Ingredients & Yield, Notes, Dedicated Cost Row
                                if (warehouseStr.isNotEmpty) ...[
                                  Row(
                                    children: [
                                      const Icon(
                                        Icons.warehouse_outlined,
                                        size: 14.5,
                                        color: Color(0xFF475569),
                                      ),
                                      const SizedBox(width: 5),
                                      Expanded(
                                        child: Text(
                                          warehouseStr,
                                          maxLines: 1,
                                          overflow: TextOverflow.ellipsis,
                                          style: const TextStyle(
                                            fontSize: 12,
                                            fontWeight: FontWeight.w600,
                                            color: Color(0xFF475569),
                                          ),
                                        ),
                                      ),
                                    ],
                                  ),
                                  const SizedBox(height: 5),
                                ],
                                Row(
                                  mainAxisAlignment:
                                      MainAxisAlignment.spaceBetween,
                                  children: [
                                    Text(
                                      '🧪 المكونات: ${recipe.ingredientsCount}',
                                      style: const TextStyle(
                                        fontSize: 12,
                                        color: Color(0xFF475569),
                                      ),
                                    ),
                                    Text(
                                      '⚖ المنتجة: ${_formatNumClean(recipe.yieldQty)}',
                                      style: const TextStyle(
                                        fontSize: 12,
                                        fontWeight: FontWeight.bold,
                                        color: Color(0xFF0369A1),
                                      ),
                                    ),
                                  ],
                                ),
                                if (notesStr.isNotEmpty) ...[
                                  const SizedBox(height: 5),
                                  Text(
                                    '📝 $notesStr',
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      fontSize: 11.5,
                                      color: Color(0xFF64748B),
                                    ),
                                  ),
                                ],
                                const SizedBox(height: 6),
                                Row(
                                  children: [
                                    const Text(
                                      'تكلفة الوصفة: ',
                                      style: TextStyle(
                                        fontSize: 12,
                                        color: Color(0xFF64748B),
                                      ),
                                    ),
                                    Text(
                                      '${recipe.totalCost.toStringAsFixed(3)} $currencySymbol',
                                      style: const TextStyle(
                                        fontSize: 13,
                                        fontWeight: FontWeight.bold,
                                        color: Color(0xFF16A34A),
                                      ),
                                    ),
                                    if ((recipe.yieldQty - 1.0).abs() > 0.0001) ...[
                                      const SizedBox(width: 8),
                                      Text(
                                        '• الخلطة: ${recipe.batchTotalCost.toStringAsFixed(3)} $currencySymbol',
                                        style: const TextStyle(
                                          fontSize: 11.5,
                                          fontWeight: FontWeight.w600,
                                          color: Color(0xFF475569),
                                        ),
                                      ),
                                    ],
                                  ],
                                ),
                              ],
                            ),
                          ),
                        ),
                      );
                    },
                  ),
                ),
    );
  }

  void _printRecipeReceipt(BuildContext context, RecipeHeader recipe) async {
    final recipeProvider = Provider.of<RecipeProvider>(context, listen: false);
    final printerService = Provider.of<PrinterService>(context, listen: false);
    final settingsProvider =
        Provider.of<SettingsProvider>(context, listen: false);
    final String? authUsername =
        Provider.of<AuthProvider>(context, listen: false).username;

    RecipeHeader current = recipe;
    if (recipe.details.isEmpty) {
      await recipeProvider.fetchRecipeByProduct(
        recipe.productID,
        warehouseId: recipe.warehouseId ?? _activeWarehouseId,
      );
      if (recipeProvider.currentRecipe != null) {
        current = recipeProvider.currentRecipe!;
      }
    }

    try {
      final String effectiveWarehouse =
          (current.warehouseName?.trim().isNotEmpty == true)
              ? current.warehouseName!.trim()
              : (recipe.warehouseName?.trim().isNotEmpty == true
                  ? recipe.warehouseName!.trim()
                  : (_activeWarehouseName ?? ''));
      final Map<String, dynamic> recipeMap = {
        'ProductName': current.productName,
        'Barcode': current.barcode ?? recipe.barcode ?? '',
        'WarehouseName': effectiveWarehouse,
        'UserName': authUsername ?? current.userName ?? recipe.userName ?? '',
        'Notes': current.notes ?? '',
        'YieldQty': current.yieldQty,
        'produced_quantity': current.yieldQty,
        'BatchTotalCost': current.batchTotalCost,
        'TotalCost': current.totalCost,
        'Details': current.details.map((d) => {
          'IngredientBarcode': d.ingredientBarcode,
          'IngredientName': d.ingredientName,
          'ProductName': d.ingredientName,
          'UnitName': d.unitName,
          'Qty': d.qty,
          'PerUnitQty': d.perUnitQty,
          'UnitCost': d.unitCost,
          'LineCost': d.lineCost,
        }).toList(),
      };

      final bool success = await printerService.printRecipe(
        recipeMap,
        companySettings: settingsProvider.companySettings ?? printerService.companySettings,
      );

      if (mounted) {
        if (success) {
          SnapMessageService.showSuccess(
            context,
            'تم إرسال بطاقة الوصفة للطابعة الحرارية بنجاح 👌',
          );
        } else {
          SnapMessageService.showWarning(
            context,
            'فشلت طباعة الوصفة، يرجى التحقق من إعدادات الطابعة',
          );
        }
      }
    } catch (e) {
      if (mounted) {
        AppSnackBar.showError(context, e, prefix: 'خطأ أثناء الطباعة');
      }
    }
  }
}
