import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../controls/numeric_math_box.dart';
import '../controls/save_print_action_icon.dart';
import '../core/localization/app_localizations.dart';
import '../errors/snap_message_service.dart';
import '../providers/auth_provider.dart';
import '../providers/recipe_provider.dart';
import '../providers/settings_provider.dart';
import '../services/api_service.dart';
import '../services/printer_service.dart';
import '../widgets/catalog_scanner_picker_page.dart';
import '../widgets/product_entry_scanner.dart';

class AddRecipeScreen extends StatefulWidget {
  final int? initialProductID;
  final String? initialProductName;

  const AddRecipeScreen({
    super.key,
    this.initialProductID,
    this.initialProductName,
  });

  @override
  State<AddRecipeScreen> createState() => _AddRecipeScreenState();
}

class _AddRecipeScreenState extends State<AddRecipeScreen> {
  static const Color _primaryTeal = Color(0xFF0F766E);
  static const Color _accentTeal = Color(0xFF0D9488);

  int? _selectedProductID;
  final TextEditingController _notesController = TextEditingController();
  final TextEditingController _yieldQtyController =
      TextEditingController(text: '1');
  final FocusNode _yieldFocusNode = FocusNode();
  final FocusNode _notesFocusNode = FocusNode();

  final Map<int, FocusNode> _qtyFocusNodes = {};
  final Map<int, GlobalKey> _itemCardKeys = {};

  int? _activeWarehouseId;
  String? _activeWarehouseName;
  List<Map<String, dynamic>> _warehouses = [];

  final List<Map<String, dynamic>> _ingredientItems = [];
  bool _isSaving = false;
  bool _isHeaderExpanded = true;

  @override
  void initState() {
    super.initState();
    _selectedProductID = widget.initialProductID;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _loadData();
    });
  }

  @override
  void dispose() {
    _notesController.dispose();
    _yieldQtyController.dispose();
    _yieldFocusNode.dispose();
    _notesFocusNode.dispose();
    for (final item in _ingredientItems) {
      if (item['QtyController'] is TextEditingController) {
        (item['QtyController'] as TextEditingController).dispose();
      }
    }
    for (final node in _qtyFocusNodes.values) {
      node.dispose();
    }
    _qtyFocusNodes.clear();
    _itemCardKeys.clear();
    super.dispose();
  }

  FocusNode _focusNodeFor(int productId) {
    return _qtyFocusNodes.putIfAbsent(productId, () => FocusNode());
  }

  GlobalKey _cardKeyFor(int productId) {
    return _itemCardKeys.putIfAbsent(productId, () => GlobalKey());
  }

  Future<void> _loadData() async {
    final apiService = Provider.of<ApiService>(context, listen: false);
    final prefs = await SharedPreferences.getInstance();
    int? whId = prefs.getInt('selected_warehouse_id');
    String? whName = prefs.getString('selected_warehouse_name');

    try {
      final whRes = await apiService.getWarehouses();
      if (whRes.statusCode == 200 && whRes.data is List) {
        _warehouses = List<Map<String, dynamic>>.from(whRes.data as List);
        if ((whId == null ||
                !_warehouses
                    .any((w) => (w['WarehouseID'] as num?)?.toInt() == whId)) &&
            _warehouses.isNotEmpty) {
          whId = (_warehouses.first['WarehouseID'] as num?)?.toInt();
          whName = (_warehouses.first['WarehouseName'] ?? '').toString();
        }
      }
    } catch (_) {}

    if (mounted) {
      setState(() {
        _activeWarehouseId = whId;
        _activeWarehouseName = whName;
      });
    }

    if (!mounted) return;
    final provider = Provider.of<RecipeProvider>(context, listen: false);
    await provider.loadTargetProducts(warehouseId: _activeWarehouseId);
    await provider.loadRecipeIngredients(warehouseId: _activeWarehouseId);

    if (_selectedProductID != null && _selectedProductID! > 0) {
      await provider.fetchRecipeByProduct(_selectedProductID!,
          warehouseId: _activeWarehouseId);
      final current = provider.currentRecipe;
      if (current != null && mounted) {
        setState(() {
          if (current.warehouseId != null && current.warehouseId! > 0) {
            _activeWarehouseId = current.warehouseId;
            _activeWarehouseName =
                current.warehouseName ?? _activeWarehouseName;
          }
          _notesController.text = current.notes ?? '';
          _yieldQtyController.text =
              current.yieldQty == current.yieldQty.roundToDouble()
                  ? current.yieldQty.toInt().toString()
                  : current.yieldQty.toString();

          for (final item in _ingredientItems) {
            if (item['QtyController'] is TextEditingController) {
              (item['QtyController'] as TextEditingController).dispose();
            }
          }
          _ingredientItems.clear();
          for (final detail in current.details) {
            final qtyCtrl = TextEditingController(
                text: NumericMathBox.formatValueText(detail.qty,
                    decimalPlaces: 3));
            _ingredientItems.add({
              'IngredientProductID': detail.ingredientProductID,
              'IngredientName': detail.ingredientName,
              'IngredientBarcode': detail.ingredientBarcode ?? '',
              'UnitName': detail.unitName ?? '',
              'UnitCost': detail.unitCost,
              'Qty': detail.qty,
              'QtyController': qtyCtrl,
            });
          }
        });
      }
    }
  }

  Future<void> _onWarehouseChanged(int? whId) async {
    if (whId == null || whId == _activeWarehouseId) return;
    final matched = _warehouses.firstWhere(
      (w) => (w['WarehouseID'] as num?)?.toInt() == whId,
      orElse: () => <String, dynamic>{},
    );
    setState(() {
      _activeWarehouseId = whId;
      _activeWarehouseName = (matched['WarehouseName'] ?? '').toString();
    });
    final provider = Provider.of<RecipeProvider>(context, listen: false);
    await provider.loadTargetProducts(warehouseId: _activeWarehouseId);
    await provider.loadRecipeIngredients(warehouseId: _activeWarehouseId);
  }

  double get _yieldQty {
    final parsed =
        NumericMathBox.tryEvaluateExpression(_yieldQtyController.text.trim()) ??
            0.0;
    return parsed > 0 ? parsed : 0.0;
  }

  double get _batchTotalCost {
    double total = 0.0;
    for (final item in _ingredientItems) {
      final double qty = (item['Qty'] as num?)?.toDouble() ?? 0.0;
      final double unitCost = (item['UnitCost'] as num?)?.toDouble() ?? 0.0;
      total += (qty * unitCost);
    }
    return total;
  }

  double get _totalRecipeCost {
    final y = _yieldQty;
    if (y <= 0) return 0.0;
    return _batchTotalCost / y;
  }

  bool get _hasValidTargetProduct =>
      _selectedProductID != null && _selectedProductID! > 0;

  bool get _hasValidYield => _yieldQty > 0;

  bool get _hasValidIngredients =>
      _ingredientItems.isNotEmpty &&
      _ingredientItems
          .every((item) => ((item['Qty'] as num?)?.toDouble() ?? 0.0) > 0);

  bool get _canSave =>
      !_isSaving &&
      _hasValidTargetProduct &&
      _hasValidYield &&
      _hasValidIngredients;

  String? get _validationMessage {
    if (!_hasValidTargetProduct) {
      return 'يرجى اختيار المنتج المصنع أو الوسيط المطلوب أولاً';
    }
    if (!_hasValidYield) {
      return 'يرجى إدخال الكمية المنتجة من الوصفة (أكبر من صفر)';
    }
    if (_ingredientItems.isEmpty) {
      return 'يرجى إضافة مادة خام واحدة على الأقل عبر زر (+) بالأسفل';
    }
    if (_ingredientItems
        .any((item) => ((item['Qty'] as num?)?.toDouble() ?? 0.0) <= 0)) {
      return 'بعض المكونات كميتها صفر — يرجى تعديل الكمية أو حذف المكون';
    }
    return null;
  }

  String _selectedProductDisplayName(RecipeProvider provider) {
    if (_selectedProductID == null) return 'لم يتم التحديد';
    final match = provider.targetProducts.cast<Map<String, dynamic>?>().firstWhere(
          (p) =>
              ((p?['ProductID'] ?? p?['product_id']) as num?)?.toInt() ==
              _selectedProductID,
          orElse: () => null,
        );
    if (match != null) {
      return (match['ProductName'] ?? match['name'] ?? 'منتج #$_selectedProductID')
          .toString();
    }
    return widget.initialProductName ??
        provider.currentRecipe?.productName ??
        'منتج #$_selectedProductID';
  }

  double _quantityInRecipeForProduct(int productId) {
    for (final item in _ingredientItems) {
      if ((item['IngredientProductID'] as num?)?.toInt() == productId) {
        return (item['Qty'] as num?)?.toDouble() ?? 0.0;
      }
    }
    return 0.0;
  }

  void _addIngredient(Map<String, dynamic> prod) {
    final int prodId =
        ((prod['ProductID'] ?? prod['product_id']) as num?)?.toInt() ?? 0;
    if (prodId <= 0) return;

    final existingIdx = _ingredientItems
        .indexWhere((i) => (i['IngredientProductID'] as num?)?.toInt() == prodId);
    if (existingIdx != -1) {
      setState(() {
        final currentQty =
            (_ingredientItems[existingIdx]['Qty'] as num).toDouble();
        final newQty = currentQty + 1.0;
        _ingredientItems[existingIdx]['Qty'] = newQty;
        (_ingredientItems[existingIdx]['QtyController'] as TextEditingController)
            .text = NumericMathBox.formatValueText(newQty, decimalPlaces: 3);
      });
    } else {
      final double cost = (prod['PurchasePrice'] as num?)?.toDouble() ??
          (prod['AvgCostPrice'] as num?)?.toDouble() ??
          0.0;
      final qtyCtrl = TextEditingController(text: '1');

      setState(() {
        _ingredientItems.add({
          'IngredientProductID': prodId,
          'IngredientName':
              (prod['ProductName'] ?? prod['name'] ?? 'مادة خام').toString(),
          'IngredientBarcode':
              (prod['Barcode'] ?? prod['barcode'] ?? '').toString(),
          'UnitName':
              (prod['UnitName'] ?? prod['unit_name'] ?? prod['unit'] ?? '')
                  .toString(),
          'UnitCost': cost,
          'Qty': 1.0,
          'QtyController': qtyCtrl,
        });
      });
    }
  }

  void _removeIngredientAt(int index) {
    final item = _ingredientItems[index];
    final prodId = (item['IngredientProductID'] as num?)?.toInt() ?? 0;
    final ctrl = item['QtyController'];
    setState(() {
      _ingredientItems.removeAt(index);
    });
    if (ctrl is TextEditingController) {
      ctrl.dispose();
    }
    if (prodId > 0) {
      _qtyFocusNodes.remove(prodId)?.dispose();
      _itemCardKeys.remove(prodId);
    }
  }

  void _focusNextQuantityBox(int currentIndex) {
    final nextIndex = currentIndex + 1;
    if (nextIndex >= _ingredientItems.length) {
      NumericMathBox.dismissKeyboard(context);
      return;
    }
    final nextId =
        (_ingredientItems[nextIndex]['IngredientProductID'] as num?)?.toInt() ??
            0;
    if (nextId <= 0) return;

    final nextFocus = _focusNodeFor(nextId);
    final nextKey = _cardKeyFor(nextId);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      if (nextKey.currentContext != null) {
        Scrollable.ensureVisible(
          nextKey.currentContext!,
          duration: const Duration(milliseconds: 220),
          curve: Curves.easeOut,
          alignment: 0.35,
        );
      }
      nextFocus.requestFocus();
    });
  }

  Future<bool> _matchBarcodeAndAdd(String barcode) async {
    final provider = Provider.of<RecipeProvider>(context, listen: false);
    final String trimmed = barcode.trim();
    if (trimmed.isEmpty) return false;

    final lower = trimmed.toLowerCase();
    final match = provider.ingredientProducts.cast<Map<String, dynamic>?>().firstWhere(
          (p) {
            final bc = (p?['Barcode'] ?? p?['barcode'] ?? '')
                .toString()
                .trim()
                .toLowerCase();
            final pid = (p?['ProductID'] ?? '').toString().trim();
            return (bc.isNotEmpty && bc == lower) || pid == trimmed;
          },
          orElse: () => null,
        );

    if (match != null) {
      _addIngredient(match);
      return true;
    }

    try {
      final apiService = Provider.of<ApiService>(context, listen: false);
      final res = await apiService.getProductByBarcode(trimmed);
      if (res.statusCode == 200 && res.data is Map<String, dynamic>) {
        _addIngredient(Map<String, dynamic>.from(res.data));
        return true;
      }
    } catch (_) {}

    return false;
  }

  void _openIngredientCatalogPage() {
    final provider = Provider.of<RecipeProvider>(context, listen: false);
    final whLabel = (_activeWarehouseName != null && _activeWarehouseName!.isNotEmpty)
        ? '${context.tr('cat_picker_wh_prefix')}$_activeWarehouseName'
        : null;

    Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (ctx) => CatalogScannerPickerPage(
          title: ctx.tr('cat_picker_rcp_ing_title'),
          warehouseLabel: whLabel,
          searchMode: CatalogSearchMode.ingredients,
          warehouseId: _activeWarehouseId,
          includeManufactured: false,
          onlyPositiveStock: false,
          primaryColor: _primaryTeal,
          gradientColors: const [_primaryTeal, _accentTeal],
          allowedQuickAddTypes: const [0, 1, 3],
          defaultQuickAddType: 0,
          cartCountLabel: ctx.tr('cat_picker_rcp_ing_cart_label'),
          returnButtonLabel: ctx.tr('cat_picker_rcp_return_btn'),
          getQuantityInCart: _quantityInRecipeForProduct,
          getCartItemsCount: () => _ingredientItems.length,
          getCartSummarySubtitle: () =>
              '${ctx.tr('cat_picker_rcp_batch_cost')}: ${_batchTotalCost.toStringAsFixed(2)} • ${ctx.tr('cat_picker_rcp_unit_cost')}: ${_totalRecipeCost.toStringAsFixed(3)}',
          onProductPicked: (prod) async {
            _addIngredient(prod);
            return true;
          },
          onBarcodeFallback: _matchBarcodeAndAdd,
          onQuickAddSuccess: (_) async {
            await provider.loadRecipeIngredients(
                warehouseId: _activeWarehouseId);
          },
        ),
      ),
    );
  }

  void _openTargetProductPickerPage() {
    final whLabel = (_activeWarehouseName != null && _activeWarehouseName!.isNotEmpty)
        ? '${context.tr('cat_picker_wh_prefix')}$_activeWarehouseName'
        : null;

    Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (ctx) => CatalogScannerPickerPage(
          title: ctx.tr('cat_picker_rcp_target_title'),
          warehouseLabel: whLabel,
          searchMode: CatalogSearchMode.targetProducts,
          warehouseId: _activeWarehouseId,
          includeAllTargetProducts: true,
          useWarehouseStockFilter: false,
          primaryColor: const Color(0xFF1E293B),
          gradientColors: const [Color(0xFF1E293B), Color(0xFF334155)],
          allowedQuickAddTypes: const [2, 3],
          defaultQuickAddType: 2,
          cartCountLabel: ctx.tr('cat_picker_rcp_target_cart_label'),
          returnButtonLabel: ctx.tr('cat_picker_rcp_return_btn'),
          singleSelectMode: true,
          getQuantityInCart: (pid) => _selectedProductID == pid ? 1.0 : 0.0,
          getCartItemsCount: () => _ingredientItems.length,
          onProductPicked: (prod) async {
            final pid = ((prod['ProductID'] ?? prod['product_id']) as num?)?.toInt();
            if (pid == null || pid <= 0) return false;
            setState(() {
              _selectedProductID = pid;
            });
            return true;
          },
          onQuickAddSuccess: (_) async {
            final provider =
                Provider.of<RecipeProvider>(context, listen: false);
            await provider.loadTargetProducts(warehouseId: _activeWarehouseId);
          },
        ),
      ),
    );
  }

  Future<void> _handleSave({bool printReceipt = false}) async {
    if (_selectedProductID == null || _selectedProductID! <= 0) {
      SnapMessageService.showWarning(
        context,
        'يرجى اختيار المنتج المصنع أولاً',
      );
      return;
    }

    final double parsedYield = _yieldQty;
    if (parsedYield <= 0) {
      SnapMessageService.showWarning(
        context,
        'يرجى إدخال الكمية المنتجة من الوصفة (أكبر من صفر)',
      );
      return;
    }

    final cleanDetails = _ingredientItems
        .map((item) => {
              'IngredientProductID': item['IngredientProductID'],
              'Qty': (item['Qty'] as num).toDouble(),
              'Cost': (item['UnitCost'] as num).toDouble(),
            })
        .where((item) =>
            (item['IngredientProductID'] as int) > 0 &&
            (item['Qty'] as double) > 0)
        .toList();

    if (cleanDetails.isEmpty) {
      SnapMessageService.showWarning(
        context,
        'يرجى إضافة مادة خام واحدة على الأقل بالوصفة',
      );
      return;
    }

    setState(() {
      _isSaving = true;
    });

    final authProvider = Provider.of<AuthProvider>(context, listen: false);
    final String currentUsername = authProvider.username?.trim() ?? '';
    final provider = Provider.of<RecipeProvider>(context, listen: false);
    final bool success = await provider.saveRecipe(
      _selectedProductID!,
      _notesController.text.trim(),
      cleanDetails,
      warehouseId: _activeWarehouseId,
      yieldQty: parsedYield,
      userId: authProvider.userId,
      userName: currentUsername,
    );

    if (!mounted) return;
    setState(() {
      _isSaving = false;
    });

    if (success) {
      SnapMessageService.showSuccess(
        context,
        '✅ تم حفظ الوصفة وتحديث تكلفة الوحدة (${_totalRecipeCost.toStringAsFixed(2)}) بنجاح 👌',
      );

      if (printReceipt) {
        final targetProd = provider.targetProducts.firstWhere(
          (p) => p['ProductID'] == _selectedProductID,
          orElse: () =>
              {'ProductName': widget.initialProductName ?? 'منتج مصنع'},
        );

        final Map<String, dynamic> recipeMap = {
          'ProductName': targetProd['ProductName'] ??
              targetProd['name'] ??
              widget.initialProductName ??
              'منتج مصنع',
          'Barcode': targetProd['Barcode'] ?? targetProd['barcode'] ?? '',
          'WarehouseName': _activeWarehouseName ?? '',
          if (currentUsername.isNotEmpty) 'UserName': currentUsername,
          'Notes': _notesController.text.trim(),
          'YieldQty': parsedYield,
          'produced_quantity': parsedYield,
          'BatchTotalCost': _batchTotalCost,
          'TotalCost': _totalRecipeCost,
          'Details': _ingredientItems
              .map((item) => {
                    'IngredientBarcode': item['IngredientBarcode'],
                    'IngredientName': item['IngredientName'],
                    'ProductName': item['IngredientName'],
                    'UnitName': item['UnitName'],
                    'Qty': item['Qty'],
                    'PerUnitQty': parsedYield > 0
                        ? ((item['Qty'] as double) / parsedYield)
                        : 0.0,
                    'UnitCost': item['UnitCost'],
                    'LineCost':
                        (item['Qty'] as double) * (item['UnitCost'] as double),
                  })
              .toList(),
        };

        try {
          final printerService =
              Provider.of<PrinterService>(context, listen: false);
          final settingsProvider =
              Provider.of<SettingsProvider>(context, listen: false);
          await printerService.printRecipe(
            recipeMap,
            companySettings:
                settingsProvider.companySettings ?? printerService.companySettings,
          );
        } catch (_) {}
      }

      if (mounted) {
        Navigator.pop(context, true);
      }
    } else {
      SnapMessageService.showErrorMessage(
        context,
        provider.errorMessage ?? 'فشل حفظ الوصفة',
        source: 'AddRecipeScreen.Save',
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final provider = Provider.of<RecipeProvider>(context);
    final canSave = _canSave;
    final validationMsg = _validationMessage;

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        elevation: 0,
        foregroundColor: Colors.white,
        centerTitle: false,
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [_primaryTeal, _accentTeal],
              begin: Alignment.topRight,
              end: Alignment.bottomLeft,
            ),
          ),
        ),
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              _selectedProductID != null
                  ? 'إعداد / تعديل وصفة منتج'
                  : 'إضافة وصفة جديدة',
              style:
                  const TextStyle(fontWeight: FontWeight.bold, fontSize: 16.5),
            ),
            if (_activeWarehouseName != null &&
                _activeWarehouseName!.isNotEmpty)
              Text(
                'المستودع: $_activeWarehouseName • المكونات: ${_ingredientItems.length}',
                style: const TextStyle(fontSize: 11, color: Colors.white70),
              ),
          ],
        ),
        actions: [
          if (canSave)
            Semantics(
              label: 'حفظ وطباعة الوصفة',
              button: true,
              child: IconButton(
                icon: SavePrintActionIcon(
                  isBusy: _isSaving,
                  badgeBgColor: _primaryTeal,
                ),
                tooltip: 'حفظ وطباعة الوصفة',
                onPressed:
                    _isSaving ? null : () => _handleSave(printReceipt: true),
              ),
            ),
        ],
      ),
      floatingActionButton: !_isSaving
          ? Semantics(
              label: 'إضافة مكونات للوصفة',
              button: true,
              child: FloatingActionButton(
                onPressed: _openIngredientCatalogPage,
                backgroundColor: _primaryTeal,
                foregroundColor: Colors.white,
                tooltip: 'تصفح المواد الخام ومسح الباركود',
                child: const Icon(Icons.add_rounded, size: 30),
              ),
            )
          : null,
      body: _isSaving
          ? const Center(
              child: CircularProgressIndicator(color: _primaryTeal),
            )
          : Center(
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 860),
                child: ListView(
                  physics: const AlwaysScrollableScrollPhysics(),
                  padding: const EdgeInsets.fromLTRB(12, 12, 12, 100),
                  children: [
                    // 1. بطاقة رأس الوصفة القابلة للطي
                    _buildHeaderCard(provider),
                    const SizedBox(height: 10),

                    // 2. شريط التحقق الإرشادي عند نقص البيانات
                    if (validationMsg != null) ...[
                      _buildValidationBanner(validationMsg),
                      const SizedBox(height: 10),
                    ],

                    // 3. بطاقة ملخص التكلفة المباشرة
                    _buildCostSummaryBar(),
                    const SizedBox(height: 10),

                    // 4. عنوان قائمة المكونات
                    Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 4),
                      child: Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          Text(
                            'مكونات الوصفة (${_ingredientItems.length})',
                            style: const TextStyle(
                              fontWeight: FontWeight.bold,
                              fontSize: 15.5,
                              color: Color(0xFF0F172A),
                            ),
                          ),
                          Text(
                            'اضغط Enter في الكمية للانتقال للمكون التالي',
                            style: TextStyle(
                              fontSize: 11,
                              color: Colors.grey.shade600,
                            ),
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(height: 8),

                    // 5. قائمة المكونات
                    if (_ingredientItems.isEmpty)
                      _buildEmptyIngredientsCard()
                    else
                      ...List.generate(
                        _ingredientItems.length,
                        (index) => _buildIngredientCard(index),
                      ),
                  ],
                ),
              ),
            ),
    );
  }

  Widget _buildHeaderCard(RecipeProvider provider) {
    return Container(
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: const Color(0xFFE2E8F0)),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.04),
            blurRadius: 10,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: Column(
        children: [
          InkWell(
            borderRadius: BorderRadius.circular(16),
            onTap: () =>
                setState(() => _isHeaderExpanded = !_isHeaderExpanded),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 11),
              child: Row(
                children: [
                  Container(
                    padding: const EdgeInsets.all(7),
                    decoration: BoxDecoration(
                      color: const Color(0xFFF0FDFA),
                      borderRadius: BorderRadius.circular(10),
                    ),
                    child: const Icon(Icons.restaurant_menu_rounded,
                        color: _primaryTeal, size: 20),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          _selectedProductDisplayName(provider),
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            fontWeight: FontWeight.bold,
                            fontSize: 14,
                            color: Color(0xFF0F172A),
                          ),
                        ),
                        Text(
                          'الإنتاج: ${NumericMathBox.formatValueText(_yieldQty, decimalPlaces: 3)} • المستودع: ${_activeWarehouseName ?? "غير محدد"}',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            fontSize: 11.5,
                            color: Color(0xFF64748B),
                          ),
                        ),
                      ],
                    ),
                  ),
                  Icon(
                    _isHeaderExpanded
                        ? Icons.keyboard_arrow_up_rounded
                        : Icons.keyboard_arrow_down_rounded,
                    color: const Color(0xFF64748B),
                  ),
                ],
              ),
            ),
          ),
          if (_isHeaderExpanded) ...[
            const Divider(height: 1, color: Color(0xFFE2E8F0)),
            Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                children: [
                  // المنتج المصنع + زر بحث سريع في الكتالوج
                  Row(
                    children: [
                      Expanded(
                        child: DropdownButtonFormField<int>(
                          isExpanded: true,
                          value: _selectedProductID,
                          decoration: InputDecoration(
                            labelText: 'المنتج المصنع أو الوسيط *',
                            prefixIcon: const Icon(Icons.inventory_2_outlined,
                                color: _primaryTeal),
                            filled: true,
                            fillColor: const Color(0xFFF8FAFC),
                            isDense: true,
                            contentPadding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 10),
                            border: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                            enabledBorder: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                          ),
                          items: () {
                            final itemsList = provider.targetProducts
                                .map<DropdownMenuItem<int>>((prod) {
                              final int id =
                                  prod['ProductID'] ?? prod['product_id'];
                              final String name =
                                  prod['ProductName'] ?? prod['name'] ?? '';
                              final String barcode =
                                  prod['Barcode'] ?? prod['barcode'] ?? '';
                              return DropdownMenuItem<int>(
                                value: id,
                                child: Text(
                                  '$name ${barcode.isNotEmpty ? "($barcode)" : ""}',
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(
                                      fontWeight: FontWeight.w600,
                                      fontSize: 13.5),
                                ),
                              );
                            }).toList();

                            if (_selectedProductID != null &&
                                !itemsList.any(
                                    (item) => item.value == _selectedProductID)) {
                              final current = provider.currentRecipe;
                              final name = widget.initialProductName ??
                                  current?.productName ??
                                  'منتج #$_selectedProductID';
                              itemsList.insert(
                                0,
                                DropdownMenuItem<int>(
                                  value: _selectedProductID,
                                  child: Text(
                                    '$name (الوصفة المسجلة)',
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      fontWeight: FontWeight.bold,
                                      color: _primaryTeal,
                                      fontSize: 13.5,
                                    ),
                                  ),
                                ),
                              );
                            }
                            return itemsList;
                          }(),
                          onChanged: (val) {
                            setState(() {
                              _selectedProductID = val;
                            });
                          },
                        ),
                      ),
                      const SizedBox(width: 8),
                      IconButton.filledTonal(
                        onPressed: _openTargetProductPickerPage,
                        tooltip: 'بحث أو مسح باركود للمنتج المصنع',
                        style: IconButton.styleFrom(
                          backgroundColor: const Color(0xFFCCFBF1),
                          foregroundColor: _primaryTeal,
                          shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(12)),
                        ),
                        icon: const Icon(Icons.qr_code_scanner_rounded),
                      ),
                    ],
                  ),
                  if (_warehouses.isNotEmpty) ...[
                    const SizedBox(height: 10),
                    DropdownButtonFormField<int>(
                      value: _warehouses.any((w) =>
                              (w['WarehouseID'] as num?)?.toInt() ==
                              _activeWarehouseId)
                          ? _activeWarehouseId
                          : null,
                      decoration: InputDecoration(
                        labelText: 'مخزن التصنيع المعتمد للوصفة',
                        prefixIcon: const Icon(Icons.factory_outlined,
                            color: Colors.indigo),
                        filled: true,
                        fillColor: const Color(0xFFF8FAFC),
                        border: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(12),
                          borderSide:
                              const BorderSide(color: Color(0xFFE2E8F0)),
                        ),
                        enabledBorder: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(12),
                          borderSide:
                              const BorderSide(color: Color(0xFFE2E8F0)),
                        ),
                        isDense: true,
                        contentPadding: const EdgeInsets.symmetric(
                            horizontal: 10, vertical: 10),
                      ),
                      items: _warehouses
                          .map((w) => DropdownMenuItem<int>(
                                value: (w['WarehouseID'] as num).toInt(),
                                child:
                                    Text((w['WarehouseName'] ?? '').toString()),
                              ))
                          .toList(),
                      onChanged: _onWarehouseChanged,
                    ),
                  ],
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        flex: 2,
                        child: NumericMathBox(
                          controller: _yieldQtyController,
                          focusNode: _yieldFocusNode,
                          decimalPlaces: 3,
                          minValue: 0,
                          selectAllOnFocus: true,
                          showMathToolbar: false,
                          showCalcBadge: false,
                          textInputAction: TextInputAction.next,
                          decoration: InputDecoration(
                            labelText: 'الكمية المنتجة *',
                            hintText: '1',
                            filled: true,
                            fillColor: const Color(0xFFF8FAFC),
                            isDense: true,
                            border: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                            enabledBorder: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                            prefixIcon: const Icon(
                                Icons.production_quantity_limits,
                                color: Colors.orange),
                            contentPadding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 10),
                          ),
                          onChanged: (_) => setState(() {}),
                          onValueChanged: (_) => setState(() {}),
                          onSubmitted: (_) {
                            if (_ingredientItems.isNotEmpty) {
                              _focusNextQuantityBox(-1);
                            } else {
                              _notesFocusNode.requestFocus();
                            }
                          },
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        flex: 3,
                        child: TextField(
                          controller: _notesController,
                          focusNode: _notesFocusNode,
                          decoration: InputDecoration(
                            labelText: 'ملاحظات (اختياري)',
                            filled: true,
                            fillColor: const Color(0xFFF8FAFC),
                            isDense: true,
                            border: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                            enabledBorder: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                            prefixIcon:
                                const Icon(Icons.note_outlined, color: _primaryTeal),
                            contentPadding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 10),
                          ),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ],
      ),
    );
  }

  Widget _buildValidationBanner(String message) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 9),
      decoration: BoxDecoration(
        color: const Color(0xFFFFFBEB),
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: const Color(0xFFFDE68A)),
      ),
      child: Row(
        children: [
          const Icon(Icons.info_outline_rounded,
              color: Color(0xFFD97706), size: 19),
          const SizedBox(width: 8),
          Expanded(
            child: Text(
              message,
              style: const TextStyle(
                fontSize: 12.5,
                fontWeight: FontWeight.w600,
                color: Color(0xFF92400E),
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildCostSummaryBar() {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: const Color(0xFFE2E8F0)),
      ),
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text(
                  'تكلفة الخلطة الكلية',
                  style: TextStyle(fontSize: 11, color: Color(0xFF64748B)),
                ),
                Text(
                  '${_batchTotalCost.toStringAsFixed(2)} د.أ',
                  style: const TextStyle(
                    fontWeight: FontWeight.bold,
                    fontSize: 15,
                    color: Color(0xFF0369A1),
                  ),
                ),
              ],
            ),
          ),
          Container(
            width: 1,
            height: 30,
            color: const Color(0xFFE2E8F0),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.end,
              children: [
                const Text(
                  'تكلفة الوحدة (متوسط التكلفة)',
                  style: TextStyle(fontSize: 11, color: Color(0xFF64748B)),
                ),
                Text(
                  '${_totalRecipeCost.toStringAsFixed(3)} د.أ',
                  style: const TextStyle(
                    fontWeight: FontWeight.bold,
                    fontSize: 15,
                    color: Color(0xFF16A34A),
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildEmptyIngredientsCard() {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 34, horizontal: 18),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: const Color(0xFFE2E8F0)),
      ),
      child: Column(
        children: [
          Icon(Icons.inventory_2_outlined,
              size: 50, color: Colors.grey.shade400),
          const SizedBox(height: 10),
          const Text(
            'لم يتم إضافة مكونات بعد',
            style: TextStyle(
              fontWeight: FontWeight.bold,
              fontSize: 15,
              color: Color(0xFF334155),
            ),
          ),
          const SizedBox(height: 4),
          const Text(
            'اضغط على زر (+) العائم بالأسفل لتصفح المواد الخام أو مسح الباركود بالكاميرا.',
            textAlign: TextAlign.center,
            style: TextStyle(color: Color(0xFF64748B), fontSize: 12.5),
          ),
        ],
      ),
    );
  }

  Widget _buildIngredientCard(int index) {
    final item = _ingredientItems[index];
    final int prodId = (item['IngredientProductID'] as num?)?.toInt() ?? 0;
    final double qty = (item['Qty'] as num?)?.toDouble() ?? 0.0;
    final double unitCost = (item['UnitCost'] as num?)?.toDouble() ?? 0.0;
    final double lineCost = qty * unitCost;
    final bool qtyInvalid = qty <= 0;

    final focusNode = _focusNodeFor(prodId);
    final cardKey = _cardKeyFor(prodId);
    final qtyCtrl = item['QtyController'] as TextEditingController;

    return Container(
      key: cardKey,
      margin: const EdgeInsets.only(bottom: 8),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(
          color: qtyInvalid
              ? const Color(0xFFFCA5A5)
              : const Color(0xFFE2E8F0),
        ),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.03),
            blurRadius: 8,
            offset: const Offset(0, 2),
          ),
        ],
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(12, 10, 12, 10),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        (item['IngredientName'] ?? '').toString(),
                        style: const TextStyle(
                          fontWeight: FontWeight.bold,
                          fontSize: 14,
                          color: Color(0xFF0F172A),
                        ),
                      ),
                      const SizedBox(height: 2),
                      Wrap(
                        spacing: 8,
                        runSpacing: 2,
                        children: [
                          if ((item['IngredientBarcode'] ?? '')
                              .toString()
                              .isNotEmpty)
                            Text(
                              '#${item['IngredientBarcode']}',
                              style: const TextStyle(
                                fontSize: 11,
                                color: Color(0xFF64748B),
                              ),
                            ),
                          Text(
                            'التكلفة: ${unitCost.toStringAsFixed(2)} / ${item['UnitName']}',
                            style: const TextStyle(
                              fontSize: 11.5,
                              color: Color(0xFF475569),
                            ),
                          ),
                          if (_yieldQty > 0)
                            Text(
                              'حصة الوحدة: ${(qty / _yieldQty).toStringAsFixed(4)}',
                              style: const TextStyle(
                                fontSize: 11,
                                color: Color(0xFF0369A1),
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                        ],
                      ),
                      if (qtyInvalid)
                        const Padding(
                          padding: EdgeInsets.only(top: 3),
                          child: Text(
                            'يجب أن تكون الكمية أكبر من صفر',
                            style: TextStyle(
                              fontSize: 10.5,
                              color: Color(0xFFDC2626),
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ),
                    ],
                  ),
                ),
                const SizedBox(width: 8),
                SizedBox(
                  width: 96,
                  child: NumericMathBox(
                    key: ValueKey('recipe_qty_$prodId'),
                    controller: qtyCtrl,
                    focusNode: focusNode,
                    value: qty,
                    decimalPlaces: 3,
                    minValue: 0,
                    selectAllOnFocus: true,
                    showMathToolbar: false,
                    showCalcBadge: false,
                    textInputAction: index < _ingredientItems.length - 1
                        ? TextInputAction.next
                        : TextInputAction.done,
                    decoration: InputDecoration(
                      isDense: true,
                      filled: true,
                      fillColor: const Color(0xFFF8FAFC),
                      contentPadding: const EdgeInsets.symmetric(
                          horizontal: 8, vertical: 8),
                      border: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(10),
                      ),
                      enabledBorder: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(10),
                        borderSide: BorderSide(
                          color: qtyInvalid
                              ? const Color(0xFFEF4444)
                              : const Color(0xFFE2E8F0),
                        ),
                      ),
                    ),
                    onValueChanged: (val) {
                      setState(() {
                        item['Qty'] = val;
                      });
                    },
                    onSubmitted: (val) {
                      setState(() {
                        item['Qty'] = val;
                      });
                      _focusNextQuantityBox(index);
                    },
                  ),
                ),
                const SizedBox(width: 4),
                Semantics(
                  label: 'حذف المكون',
                  button: true,
                  child: IconButton(
                    icon: const Icon(Icons.delete_outline_rounded,
                        color: Color(0xFFE11D48)),
                    tooltip: 'حذف المكون',
                    onPressed: () => _removeIngredientAt(index),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 6),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                const Text(
                  'إجمالي تكلفة المكون',
                  style: TextStyle(fontSize: 11.5, color: Color(0xFF64748B)),
                ),
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                  decoration: BoxDecoration(
                    color: const Color(0xFFECFDF5),
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Text(
                    '${lineCost.toStringAsFixed(2)} د.أ',
                    style: const TextStyle(
                      fontWeight: FontWeight.bold,
                      fontSize: 12.5,
                      color: Color(0xFF15803D),
                    ),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}
