import 'dart:math';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import 'package:provider/provider.dart';

import '../controls/numeric_math_box.dart';
import '../core/localization/app_localizations.dart';
import '../core/utils/app_snackbar.dart';
import '../errors/snap_message_service.dart';
import '../services/api_service.dart';
import 'product_entry_scanner.dart';

/// صفحة اختيار الأصناف ومسح الباركود الموحدة:
/// تدعم التثبيت التلقائي (`تثبيت`) بجانب زر إضافة صنف جديد، البحث السريع،
/// ماسح الكاميرا القابل للطي، والعودة المباشرة للعربة/المستند.
class CatalogScannerPickerPage extends StatefulWidget {
  final String title;
  final String? warehouseLabel;
  final CatalogSearchMode searchMode;
  final int? warehouseId;
  final bool includeManufactured;
  final bool onlyPositiveStock;
  final bool forStockTake;
  final bool includeAllTargetProducts;
  final bool useWarehouseStockFilter;

  final Color primaryColor;
  final List<Color> gradientColors;

  final double Function(int productId) getQuantityInCart;
  final int Function() getCartItemsCount;
  final String Function()? getCartSummarySubtitle;

  final Future<bool> Function(Map<String, dynamic> product) onProductPicked;
  final Future<bool> Function(String barcode)? onBarcodeFallback;
  final Future<void> Function(Map<String, dynamic> createdProduct)?
      onQuickAddSuccess;

  final List<int> allowedQuickAddTypes;
  final int defaultQuickAddType;
  final String? returnButtonLabel;
  final String? cartCountLabel;
  final String? emptyListHint;
  final bool initialPinOpen;
  final bool singleSelectMode;
  final bool preferSalePrice;
  final bool showProductTypeFilter;
  final Set<int> initialSelectedProductTypes;
  final Future<List<Map<String, dynamic>>> Function()? customProductLoader;

  const CatalogScannerPickerPage({
    super.key,
    required this.title,
    this.warehouseLabel,
    required this.searchMode,
    this.warehouseId,
    this.includeManufactured = true,
    this.onlyPositiveStock = false,
    this.forStockTake = false,
    this.includeAllTargetProducts = true,
    this.useWarehouseStockFilter = true,
    this.primaryColor = const Color(0xFF0F766E),
    this.gradientColors = const [Color(0xFF0F766E), Color(0xFF0D9488)],
    required this.getQuantityInCart,
    required this.getCartItemsCount,
    this.getCartSummarySubtitle,
    required this.onProductPicked,
    this.onBarcodeFallback,
    this.onQuickAddSuccess,
    this.allowedQuickAddTypes = const [0, 1, 2, 3],
    this.defaultQuickAddType = 1,
    this.returnButtonLabel,
    this.cartCountLabel,
    this.emptyListHint,
    this.initialPinOpen = true,
    this.singleSelectMode = false,
    this.preferSalePrice = false,
    this.showProductTypeFilter = false,
    this.initialSelectedProductTypes = const {0, 1, 2, 3},
    this.customProductLoader,
  });

  @override
  State<CatalogScannerPickerPage> createState() =>
      _CatalogScannerPickerPageState();
}

class _CatalogScannerPickerPageState extends State<CatalogScannerPickerPage> {
  final TextEditingController _searchController = TextEditingController();
  final FocusNode _searchFocusNode = FocusNode();
  final Map<String, DateTime> _lastScanned = {};

  MobileScannerController? _scannerController;
  List<Map<String, dynamic>> _allProducts = [];
  List<Map<String, dynamic>> _filteredProducts = [];
  List<String> _categories = [];
  String _selectedCategory = '';
  late Set<int> _selectedProductTypes;
  int _typeFilteredCount = 0;
  bool _isLoading = true;
  late bool _pinCatalogOpen;
  bool _showScanner = false;
  bool _torchOn = false;
  bool _isSinglePickInFlight = false;
  String? _lastAddedBanner;

  @override
  void initState() {
    super.initState();
    _pinCatalogOpen = widget.singleSelectMode ? false : widget.initialPinOpen;
    _selectedProductTypes = Set<int>.from(widget.initialSelectedProductTypes);
    _loadCatalog();
  }

  @override
  void dispose() {
    _searchController.dispose();
    _searchFocusNode.dispose();
    _scannerController?.dispose();
    super.dispose();
  }

  int _productTypeOf(Map<String, dynamic> p) {
    return ((p['ProductType'] ?? p['product_type']) as num?)?.toInt() ?? 1;
  }

  bool _matchesProductType(Map<String, dynamic> p) {
    if (!widget.showProductTypeFilter) return true;
    return _selectedProductTypes.contains(_productTypeOf(p));
  }

  void _extractCategoriesAndRefreshFilter() {
    final cats = <String>{};
    int typeCount = 0;
    for (final p in _allProducts) {
      if (!_matchesProductType(p)) continue;
      typeCount++;
      final c = (p['CatName'] ?? p['cat_name'] ?? '').toString().trim();
      if (c.isNotEmpty) cats.add(c);
    }
    _typeFilteredCount = typeCount;
    _categories = cats.toList()..sort();
    if (_selectedCategory.isNotEmpty && !_categories.contains(_selectedCategory)) {
      _selectedCategory = '';
    }
    _applySearchFilter(_searchController.text);
  }

  Future<void> _loadCatalog() async {
    setState(() => _isLoading = true);
    try {
      if (widget.customProductLoader != null) {
        final list = await widget.customProductLoader!();
        if (mounted) {
          setState(() {
            _allProducts = list;
            _extractCategoriesAndRefreshFilter();
            _isLoading = false;
          });
        }
        return;
      }

      final apiService = context.read<ApiService>();
      final response = await () {
        if (widget.searchMode == CatalogSearchMode.targetProducts) {
          return apiService.getProductsForRecipeTarget(
            warehouseId: widget.warehouseId,
            includeAll: widget.includeAllTargetProducts,
          );
        }
        if (widget.useWarehouseStockFilter ||
            widget.searchMode == CatalogSearchMode.ingredients) {
          return apiService.getProductsForRecipeIngredients(
            warehouseId: widget.warehouseId,
            includeManufactured: widget.includeManufactured,
            onlyPositiveStock: widget.onlyPositiveStock,
            forStockTake: widget.forStockTake,
          );
        }
        return apiService.getProducts();
      }();

      if (response.statusCode == 200) {
        final rawData = response.data;
        final List<Map<String, dynamic>> list = rawData is List
            ? List<Map<String, dynamic>>.from(rawData)
            : (rawData is Map && rawData['items'] is List)
                ? List<Map<String, dynamic>>.from(rawData['items'])
                : <Map<String, dynamic>>[];

        if (mounted) {
          setState(() {
            _allProducts = list;
            _extractCategoriesAndRefreshFilter();
            _isLoading = false;
          });
        }
        return;
      }
    } catch (_) {}
    if (mounted) {
      setState(() => _isLoading = false);
    }
  }

  void _applySearchFilter(String rawQuery) {
    final normalized = NumericMathBox.normalizeMathExpression(rawQuery)
        .trim()
        .toLowerCase();
    final terms =
        normalized.split(RegExp(r'\s+')).where((t) => t.isNotEmpty).toList();
    final activeCat = _selectedCategory.trim();

    _filteredProducts = _allProducts.where((p) {
      if (!_matchesProductType(p)) return false;
      if (activeCat.isNotEmpty) {
        final pCat = (p['CatName'] ?? p['cat_name'] ?? '').toString().trim();
        if (pCat != activeCat) return false;
      }
      if (terms.isEmpty) return true;

      final haystack = [
        p['ProductID']?.toString() ?? '',
        p['ItemCode']?.toString() ?? '',
        p['ProductName']?.toString() ?? '',
        p['ProductNameEn']?.toString() ?? '',
        p['name']?.toString() ?? '',
        p['Barcode']?.toString() ?? '',
        p['barcode']?.toString() ?? '',
        p['UnitName']?.toString() ?? '',
        p['CatName']?.toString() ?? '',
      ].join(' ').toLowerCase();

      return terms.every((t) => haystack.contains(t));
    }).toList();
  }

  void _toggleScanner() {
    setState(() {
      _showScanner = !_showScanner;
      if (_showScanner && _scannerController == null) {
        _scannerController = MobileScannerController(
          detectionSpeed: DetectionSpeed.normal,
          facing: CameraFacing.back,
          torchEnabled: false,
        );
      } else if (!_showScanner) {
        _scannerController?.dispose();
        _scannerController = null;
        _torchOn = false;
      }
    });
  }

  Future<void> _pickProductAndHandlePin(
    Map<String, dynamic> product, {
    bool viaScanner = false,
  }) async {
    final bool shouldAutoPop = !_pinCatalogOpen || widget.singleSelectMode;
    if (shouldAutoPop && _isSinglePickInFlight) return;
    if (shouldAutoPop) {
      _isSinglePickInFlight = true;
    }
    try {
      final ok = await widget.onProductPicked(product);
      if (!mounted || !ok) return;

      final String name =
          (product['ProductName'] ?? product['name'] ?? '').toString();
      if (!_pinCatalogOpen || widget.singleSelectMode) {
        Navigator.of(context).pop();
        return;
      }

      setState(() {
        _lastAddedBanner = '${context.tr('cat_picker_added_prefix')}$name';
      });
      if (viaScanner) {
        SystemSound.play(SystemSoundType.click);
        HapticFeedback.mediumImpact();
      }
    } finally {
      _isSinglePickInFlight = false;
    }
  }

  Future<void> _handleBarcodeInput(
    String rawBarcode, {
    bool fromCamera = false,
  }) async {
    final code = NumericMathBox.normalizeMathExpression(rawBarcode).trim();
    if (code.isEmpty) return;

    // 1. مطابقة فورية من القائمة المحملة بالذاكرة وفق الفلتر المفعّل للأنواع
    final lower = code.toLowerCase();
    Map<String, dynamic>? localMatch;
    Map<String, dynamic>? excludedMatch;
    for (final p in _allProducts) {
      final bc =
          (p['Barcode'] ?? p['barcode'] ?? '').toString().trim().toLowerCase();
      final itemCode = (p['ItemCode'] ?? '').toString().trim().toLowerCase();
      final pid = (p['ProductID'] ?? '').toString().trim();
      if ((bc.isNotEmpty && bc == lower) ||
          (itemCode.isNotEmpty && itemCode == lower) ||
          pid == code) {
        if (_matchesProductType(p)) {
          localMatch = p;
          break;
        } else {
          excludedMatch ??= p;
        }
      }
    }

    if (localMatch != null) {
      await _pickProductAndHandlePin(localMatch, viaScanner: fromCamera);
      if (!fromCamera && mounted) {
        _searchController.clear();
        setState(() => _applySearchFilter(''));
        _searchFocusNode.requestFocus();
      }
      return;
    }

    if (excludedMatch != null && widget.showProductTypeFilter) {
      if (mounted) {
        final String name = (excludedMatch['ProductName'] ??
                excludedMatch['name'] ??
                context.tr('cat_picker_unknown_product'))
            .toString();
        final int pType = _productTypeOf(excludedMatch);
        SnapMessageService.showWarning(
          context,
          context
              .tr('cat_picker_type_excluded_barcode')
              .replaceAll('{name}', name)
              .replaceAll('{type}', _productTypeBadge(context, pType)),
        );
      }
      return;
    }

    // 2. احتياطي من الخادم عند مسح باركود غير ظاهر في القائمة
    if (widget.onBarcodeFallback != null) {
      final ok = await widget.onBarcodeFallback!(code);
      if (!mounted) return;

      if (ok) {
        if (!_pinCatalogOpen || widget.singleSelectMode) {
          Navigator.of(context).pop();
          return;
        }
        setState(() {
          _lastAddedBanner =
              '${context.tr('cat_picker_added_barcode_prefix')}$code';
        });
        if (!fromCamera) {
          _searchController.clear();
          setState(() => _applySearchFilter(''));
          _searchFocusNode.requestFocus();
        } else {
          SystemSound.play(SystemSoundType.click);
          HapticFeedback.mediumImpact();
        }
        return;
      }
    }

    if (mounted) {
      SnapMessageService.showWarning(
        context,
        context.tr('cat_picker_barcode_not_found').replaceAll('{code}', code),
      );
    }
  }

  void _onCameraDetect(BarcodeCapture capture) {
    for (final barcode in capture.barcodes) {
      final code = (barcode.rawValue ?? '').trim();
      if (code.isEmpty) continue;

      final now = DateTime.now();
      if (_lastScanned.containsKey(code) &&
          now.difference(_lastScanned[code]!).inSeconds < 2) {
        continue;
      }
      _lastScanned[code] = now;
      _handleBarcodeInput(code, fromCamera: true);
      break;
    }
  }

  String _generateUniqueBarcode() {
    final existingBarcodes = _allProducts
        .map((p) => (p['Barcode'] ?? p['barcode'] ?? '').toString().trim())
        .where((b) => b.isNotEmpty)
        .toSet();
    final random = Random();
    String code;
    do {
      code = '29${10000000 + random.nextInt(89999999)}';
    } while (existingBarcodes.contains(code));
    return code;
  }

  String _productTypeFullLabel(BuildContext context, int type) {
    switch (type) {
      case 0:
        return context.tr('cat_picker_type_full_raw');
      case 2:
        return context.tr('cat_picker_type_full_mfg');
      case 3:
        return context.tr('cat_picker_type_full_inter');
      default:
        return context.tr('cat_picker_type_full_reg');
    }
  }

  String _productTypeBadge(BuildContext context, int type) {
    switch (type) {
      case 0:
        return context.tr('cat_picker_type_badge_raw');
      case 2:
        return context.tr('cat_picker_type_badge_mfg');
      case 3:
        return context.tr('cat_picker_type_badge_inter');
      default:
        return context.tr('cat_picker_type_badge_reg');
    }
  }

  Color _productTypeBadgeBg(int type) {
    switch (type) {
      case 0:
        return const Color(0xFFFEF3C7);
      case 2:
        return const Color(0xFFDCFCE7);
      case 3:
        return const Color(0xFFEDE9FE);
      default:
        return const Color(0xFFF1F5F9);
    }
  }

  Color _productTypeBadgeFg(int type) {
    switch (type) {
      case 0:
        return const Color(0xFF92400E);
      case 2:
        return const Color(0xFF166534);
      case 3:
        return const Color(0xFF5B21B6);
      default:
        return const Color(0xFF475569);
    }
  }

  Future<void> _showQuickAddProductDialog({String initialBarcode = ''}) async {
    final types = widget.allowedQuickAddTypes.isNotEmpty
        ? widget.allowedQuickAddTypes
        : const [0, 1, 2, 3];
    final int initialType = types.contains(widget.defaultQuickAddType)
        ? widget.defaultQuickAddType
        : types.first;

    final created = await showDialog<Map<String, dynamic>>(
      context: context,
      barrierDismissible: false,
      builder: (_) => _QuickAddProductDialog(
        initialBarcode:
            initialBarcode.isEmpty ? _generateUniqueBarcode() : initialBarcode,
        generateBarcode: _generateUniqueBarcode,
        allowedTypes: types,
        initialType: initialType,
        primaryColor: widget.primaryColor,
        typeLabelBuilder: (t) => _productTypeFullLabel(context, t),
      ),
    );

    if (created == null || !mounted) return;
    final int newId = (created['ProductID'] as num?)?.toInt() ?? 0;
    if (widget.onQuickAddSuccess != null && newId > 0) {
      await widget.onQuickAddSuccess!(created);
    }
    await _loadCatalog();
    if (!mounted) return;
    if (newId > 0) {
      await _pickProductAndHandlePin(created);
    }
  }

  @override
  Widget build(BuildContext context) {
    final cartCount = widget.getCartItemsCount();
    final summarySubtitle = widget.getCartSummarySubtitle?.call();
    final String cartCountLabel =
        widget.cartCountLabel ?? context.tr('cat_picker_cart_label_default');
    final String returnButtonLabel =
        widget.returnButtonLabel ?? context.tr('cat_picker_return_default');
    final String emptyListHint =
        widget.emptyListHint ?? context.tr('cat_picker_empty_default');

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        leading: IconButton(
          icon: const Icon(Icons.close_rounded),
          tooltip: context.tr('cat_picker_close_tooltip'),
          onPressed: () => Navigator.of(context).pop(),
        ),
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              widget.title,
              style:
                  const TextStyle(fontSize: 15.5, fontWeight: FontWeight.bold),
            ),
            Text(
              [
                if (widget.warehouseLabel != null &&
                    widget.warehouseLabel!.trim().isNotEmpty)
                  widget.warehouseLabel!,
                '$cartCountLabel: $cartCount',
              ].join(' • '),
              style: const TextStyle(fontSize: 11, color: Colors.white70),
            ),
          ],
        ),
        flexibleSpace: Container(
          decoration: BoxDecoration(
            gradient: LinearGradient(
              colors: widget.gradientColors,
              begin: Alignment.topRight,
              end: Alignment.bottomLeft,
            ),
          ),
        ),
        foregroundColor: Colors.white,
        elevation: 0,
        actions: [
          if (!widget.singleSelectMode)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 8),
              child: InkWell(
                onTap: () =>
                    setState(() => _pinCatalogOpen = !_pinCatalogOpen),
                borderRadius: BorderRadius.circular(20),
                child: Tooltip(
                  message: _pinCatalogOpen
                      ? context.tr('cat_picker_pin_on_tooltip')
                      : context.tr('cat_picker_pin_off_tooltip'),
                  child: AnimatedContainer(
                    duration: const Duration(milliseconds: 180),
                    padding:
                        const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                    decoration: BoxDecoration(
                      color: _pinCatalogOpen
                          ? Colors.white
                          : Colors.white.withValues(alpha: 0.16),
                      borderRadius: BorderRadius.circular(20),
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(
                          _pinCatalogOpen
                              ? Icons.push_pin_rounded
                              : Icons.push_pin_outlined,
                          size: 16,
                          color: _pinCatalogOpen
                              ? widget.primaryColor
                              : Colors.white,
                        ),
                        const SizedBox(width: 4),
                        Text(
                          context.tr('cat_picker_pin_label'),
                          style: TextStyle(
                            fontSize: 12,
                            fontWeight: FontWeight.bold,
                            color: _pinCatalogOpen
                                ? widget.primaryColor
                                : Colors.white,
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ),
          IconButton(
            icon: const Icon(Icons.add_circle_outline_rounded),
            tooltip: context.tr('cat_picker_quick_add_tooltip'),
            onPressed: () => _showQuickAddProductDialog(),
          ),
        ],
      ),
      body: Column(
        children: [
          // 1. شريط البحث وماسح الباركود
          Container(
            color: Colors.white,
            padding: const EdgeInsets.fromLTRB(12, 10, 12, 10),
            child: Column(
              children: [
                Row(
                  children: [
                    Expanded(
                      child: TextField(
                        controller: _searchController,
                        focusNode: _searchFocusNode,
                        textInputAction: TextInputAction.search,
                        onChanged: (v) =>
                            setState(() => _applySearchFilter(v)),
                        onSubmitted: (v) => _handleBarcodeInput(v),
                        decoration: InputDecoration(
                          hintText: context.tr('cat_picker_search_hint'),
                          hintStyle: const TextStyle(
                              fontSize: 12.5, color: Color(0xFF94A3B8)),
                          prefixIcon: Icon(Icons.search_rounded,
                              color: widget.primaryColor, size: 20),
                          suffixIcon: _searchController.text.isNotEmpty
                              ? IconButton(
                                  tooltip:
                                      context.tr('cat_picker_clear_search'),
                                  icon: const Icon(Icons.clear_rounded,
                                      size: 18),
                                  onPressed: () {
                                    _searchController.clear();
                                    setState(() => _applySearchFilter(''));
                                  },
                                )
                              : null,
                          isDense: true,
                          filled: true,
                          fillColor: const Color(0xFFF8FAFC),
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
                      ),
                    ),
                    const SizedBox(width: 8),
                    IconButton.filled(
                      onPressed: _toggleScanner,
                      tooltip: _showScanner
                          ? context.tr('cat_picker_hide_scanner')
                          : context.tr('cat_picker_show_scanner'),
                      style: IconButton.styleFrom(
                        backgroundColor: _showScanner
                            ? const Color(0xFFDC2626)
                            : const Color(0xFF0284C7),
                        foregroundColor: Colors.white,
                        shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(12)),
                      ),
                      icon: Icon(_showScanner
                          ? Icons.close_rounded
                          : Icons.qr_code_scanner_rounded),
                    ),
                  ],
                ),
                if (widget.showProductTypeFilter) ...[
                  const SizedBox(height: 8),
                  SizedBox(
                    height: 36,
                    child: SingleChildScrollView(
                      scrollDirection: Axis.horizontal,
                      child: Row(
                        children: [2, 3, 1, 0].map((typeCode) {
                          final bool selected =
                              _selectedProductTypes.contains(typeCode);
                          final int countForType = _allProducts
                              .where((p) => _productTypeOf(p) == typeCode)
                              .length;
                          final Color badgeBg = _productTypeBadgeBg(typeCode);
                          final Color badgeFg = _productTypeBadgeFg(typeCode);
                          return Padding(
                            padding: const EdgeInsets.only(left: 6),
                            child: FilterChip(
                              label: Text(
                                '${_productTypeBadge(context, typeCode)} ($countForType)',
                                style: TextStyle(
                                  fontSize: 12,
                                  fontWeight: selected
                                      ? FontWeight.bold
                                      : FontWeight.w500,
                                  color: selected
                                      ? badgeFg
                                      : const Color(0xFF475569),
                                ),
                              ),
                              labelPadding:
                                  const EdgeInsets.symmetric(horizontal: 4),
                              padding:
                                  const EdgeInsets.symmetric(horizontal: 6),
                              selected: selected,
                              selectedColor: badgeBg,
                              backgroundColor: const Color(0xFFF1F5F9),
                              checkmarkColor: badgeFg,
                              side: BorderSide(
                                color: selected
                                    ? badgeFg.withValues(alpha: 0.45)
                                    : const Color(0xFFE2E8F0),
                              ),
                              visualDensity: VisualDensity.compact,
                              onSelected: (isOn) {
                                setState(() {
                                  if (isOn) {
                                    _selectedProductTypes.add(typeCode);
                                  } else {
                                    _selectedProductTypes.remove(typeCode);
                                  }
                                  _extractCategoriesAndRefreshFilter();
                                });
                              },
                            ),
                          );
                        }).toList(),
                      ),
                    ),
                  ),
                ],
                if (_categories.isNotEmpty) ...[
                  const SizedBox(height: 8),
                  SizedBox(
                    height: 36,
                    child: ListView(
                      scrollDirection: Axis.horizontal,
                      children: [
                        Padding(
                          padding: const EdgeInsets.only(left: 6),
                          child: ChoiceChip(
                            label: Text(
                              '${context.tr('cat_picker_all_categories')} ($_typeFilteredCount)',
                              style: TextStyle(
                                fontSize: 12,
                                fontWeight: _selectedCategory.isEmpty
                                    ? FontWeight.bold
                                    : FontWeight.w500,
                                color: _selectedCategory.isEmpty
                                    ? Colors.white
                                    : const Color(0xFF334155),
                              ),
                            ),
                            selected: _selectedCategory.isEmpty,
                            selectedColor: widget.primaryColor,
                            backgroundColor: const Color(0xFFF1F5F9),
                            checkmarkColor: Colors.white,
                            visualDensity: VisualDensity.compact,
                            onSelected: (_) => setState(() {
                              _selectedCategory = '';
                              _applySearchFilter(_searchController.text);
                            }),
                          ),
                        ),
                        ..._categories.map((cat) {
                          final bool isSelected = _selectedCategory == cat;
                          return Padding(
                            padding: const EdgeInsets.only(left: 6),
                            child: ChoiceChip(
                              label: Text(
                                cat,
                                style: TextStyle(
                                  fontSize: 12,
                                  fontWeight: isSelected
                                      ? FontWeight.bold
                                      : FontWeight.w500,
                                  color: isSelected
                                      ? Colors.white
                                      : const Color(0xFF334155),
                                ),
                              ),
                              selected: isSelected,
                              selectedColor: widget.primaryColor,
                              backgroundColor: const Color(0xFFF1F5F9),
                              checkmarkColor: Colors.white,
                              visualDensity: VisualDensity.compact,
                              onSelected: (_) => setState(() {
                                _selectedCategory = isSelected ? '' : cat;
                                _applySearchFilter(_searchController.text);
                              }),
                            ),
                          );
                        }),
                      ],
                    ),
                  ),
                ],
                if (_showScanner && _scannerController != null) ...[
                  const SizedBox(height: 10),
                  ClipRRect(
                    borderRadius: BorderRadius.circular(14),
                    child: SizedBox(
                      height: 195,
                      width: double.infinity,
                      child: Stack(
                        children: [
                          MobileScanner(
                            controller: _scannerController!,
                            onDetect: _onCameraDetect,
                          ),
                          Positioned(
                            top: 8,
                            left: 8,
                            child: CircleAvatar(
                              backgroundColor: Colors.black54,
                              child: IconButton(
                                tooltip: _torchOn
                                    ? context.tr('cat_picker_torch_off')
                                    : context.tr('cat_picker_torch_on'),
                                icon: Icon(
                                  _torchOn ? Icons.flash_on : Icons.flash_off,
                                  color: _torchOn ? Colors.amber : Colors.white,
                                  size: 20,
                                ),
                                onPressed: () {
                                  _scannerController?.toggleTorch();
                                  setState(() => _torchOn = !_torchOn);
                                },
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ],
                if (_lastAddedBanner != null) ...[
                  const SizedBox(height: 8),
                  Container(
                    width: double.infinity,
                    padding:
                        const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                    decoration: BoxDecoration(
                      color: const Color(0xFFECFDF5),
                      borderRadius: BorderRadius.circular(8),
                      border: Border.all(color: const Color(0xFFA7F3D0)),
                    ),
                    child: Row(
                      children: [
                        const Icon(Icons.check_circle_rounded,
                            color: Color(0xFF16A34A), size: 17),
                        const SizedBox(width: 6),
                        Expanded(
                          child: Text(
                            _lastAddedBanner!,
                            style: const TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.bold,
                              color: Color(0xFF065F46),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ],
              ],
            ),
          ),

          // 2. شريط عدد النتائج وتحديث القائمة
          Padding(
            padding: const EdgeInsets.fromLTRB(14, 8, 14, 4),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Expanded(
                  child: Text(
                    context
                        .tr('cat_picker_available_count')
                        .replaceAll(
                            '{filtered}', _filteredProducts.length.toString())
                        .replaceAll('{total}', _typeFilteredCount.toString()),
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(
                      fontSize: 12,
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF64748B),
                    ),
                  ),
                ),
                InkWell(
                  onTap: _loadCatalog,
                  borderRadius: BorderRadius.circular(8),
                  child: Padding(
                    padding:
                        const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                    child: Row(
                      children: [
                        Icon(Icons.refresh_rounded,
                            size: 16, color: widget.primaryColor),
                        const SizedBox(width: 4),
                        Text(
                          context.tr('cat_picker_refresh_list'),
                          style: TextStyle(
                            fontSize: 12,
                            fontWeight: FontWeight.bold,
                            color: widget.primaryColor,
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ),
          ),

          // 3. قائمة الأصناف القابلة للتمرير
          Expanded(
            child: _isLoading
                ? Center(
                    child:
                        CircularProgressIndicator(color: widget.primaryColor),
                  )
                : _filteredProducts.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            Icon(Icons.search_off_rounded,
                                size: 48, color: Colors.grey.shade400),
                            const SizedBox(height: 8),
                            Text(
                              emptyListHint,
                              style:
                                  const TextStyle(color: Color(0xFF64748B)),
                            ),
                          ],
                        ),
                      )
                    : ListView.builder(
                        physics: const AlwaysScrollableScrollPhysics(),
                        padding: const EdgeInsets.fromLTRB(12, 4, 12, 16),
                        itemCount: _filteredProducts.length,
                        itemBuilder: (context, index) {
                          final prod = _filteredProducts[index];
                          final int pid =
                              (prod['ProductID'] as num?)?.toInt() ?? 0;
                          final String name = (prod['ProductName'] ??
                                  prod['name'] ??
                                  context.tr('cat_picker_unknown_product'))
                              .toString();
                          final String barcode =
                              (prod['Barcode'] ?? prod['barcode'] ?? '')
                                  .toString();
                          final String unitName = (prod['UnitName'] ??
                                  context.tr('cat_picker_default_unit'))
                              .toString();
                          final int pType =
                              ((prod['ProductType'] ?? prod['product_type'])
                                      as num?)
                                  ?.toInt() ??
                                  1;
                          final double? stockQty =
                              (prod['StockQuantity'] as num?)?.toDouble();
                          final double cost =
                              (prod['AvgCostPrice'] as num?)?.toDouble() ??
                                  (prod['PurchasePrice'] as num?)?.toDouble() ??
                                  0.0;
                          final double salePrice =
                              (prod['SalePrice'] as num?)?.toDouble() ?? cost;
                          final double qtyInCart =
                              widget.getQuantityInCart(pid);

                          return Card(
                            elevation: 0,
                            margin: const EdgeInsets.only(bottom: 7),
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(12),
                              side: BorderSide(
                                color: qtyInCart > 0
                                    ? widget.primaryColor
                                        .withValues(alpha: 0.45)
                                    : const Color(0xFFE2E8F0),
                              ),
                            ),
                            child: ListTile(
                              onTap: () => _pickProductAndHandlePin(prod),
                              contentPadding: const EdgeInsets.symmetric(
                                  horizontal: 12, vertical: 4),
                              title: Row(
                                children: [
                                  Expanded(
                                    child: Text(
                                      name,
                                      style: const TextStyle(
                                        fontWeight: FontWeight.bold,
                                        fontSize: 13.5,
                                      ),
                                    ),
                                  ),
                                  Container(
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 7, vertical: 2),
                                    decoration: BoxDecoration(
                                      color: _productTypeBadgeBg(pType),
                                      borderRadius: BorderRadius.circular(6),
                                    ),
                                    child: Text(
                                      _productTypeBadge(context, pType),
                                      style: TextStyle(
                                        fontSize: 10.5,
                                        fontWeight: FontWeight.w600,
                                        color: _productTypeBadgeFg(pType),
                                      ),
                                    ),
                                  ),
                                ],
                              ),
                              subtitle: Wrap(
                                spacing: 8,
                                runSpacing: 2,
                                children: [
                                  if (barcode.isNotEmpty)
                                    Text(
                                      '${context.tr('cat_picker_barcode_prefix')}$barcode',
                                      style: const TextStyle(fontSize: 11.5),
                                    ),
                                  if (stockQty != null)
                                    Text(
                                      '${context.tr('cat_picker_stock_prefix')}${stockQty.toStringAsFixed(2)} $unitName',
                                      style: const TextStyle(
                                        fontSize: 11.5,
                                        color: Color(0xFF0369A1),
                                        fontWeight: FontWeight.w600,
                                      ),
                                    ),
                                  Text(
                                    widget.preferSalePrice
                                        ? '${context.tr('cat_picker_price_prefix')}${salePrice.toStringAsFixed(3)}'
                                        : '${context.tr('cat_picker_cost_prefix')}${cost.toStringAsFixed(2)}',
                                    style: const TextStyle(fontSize: 11.5),
                                  ),
                                ],
                              ),
                              trailing: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  if (qtyInCart > 0)
                                    Container(
                                      margin: const EdgeInsets.only(left: 6),
                                      padding: const EdgeInsets.symmetric(
                                          horizontal: 8, vertical: 3),
                                      decoration: BoxDecoration(
                                        color: widget.primaryColor
                                            .withValues(alpha: 0.12),
                                        borderRadius: BorderRadius.circular(10),
                                      ),
                                      child: Text(
                                        qtyInCart % 1 == 0
                                            ? '${qtyInCart.toInt()}'
                                            : qtyInCart.toStringAsFixed(2),
                                        style: TextStyle(
                                          fontWeight: FontWeight.bold,
                                          fontSize: 12,
                                          color: widget.primaryColor,
                                        ),
                                      ),
                                    ),
                                  Icon(
                                    widget.singleSelectMode
                                        ? Icons.check_circle_outline_rounded
                                        : Icons.add_circle_rounded,
                                    color: widget.primaryColor,
                                    size: 28,
                                  ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
          ),

          // 4. الشريط السفلي للعودة للمستند/العربة
          Container(
            padding: const EdgeInsets.fromLTRB(14, 10, 14, 14),
            decoration: BoxDecoration(
              color: Colors.white,
              boxShadow: [
                BoxShadow(
                  color: Colors.black.withValues(alpha: 0.06),
                  blurRadius: 8,
                  offset: const Offset(0, -2),
                ),
              ],
            ),
            child: SafeArea(
              top: false,
              child: Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(
                          '$cartCountLabel: $cartCount ${context.tr('cat_picker_item_unit')}',
                          style: const TextStyle(
                            fontWeight: FontWeight.bold,
                            fontSize: 13.5,
                            color: Color(0xFF0F172A),
                          ),
                        ),
                        if (summarySubtitle != null &&
                            summarySubtitle.isNotEmpty)
                          Text(
                            summarySubtitle,
                            style: TextStyle(
                              fontSize: 12,
                              color: widget.primaryColor,
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                      ],
                    ),
                  ),
                  ElevatedButton.icon(
                    onPressed: () => Navigator.of(context).pop(),
                    icon: const Icon(Icons.shopping_cart_checkout_rounded),
                    label: Text(
                      returnButtonLabel,
                      style: const TextStyle(fontWeight: FontWeight.bold),
                    ),
                    style: ElevatedButton.styleFrom(
                      backgroundColor: widget.primaryColor,
                      foregroundColor: Colors.white,
                      padding: const EdgeInsets.symmetric(
                          horizontal: 18, vertical: 12),
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12),
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

/// نافذة إضافة صنف سريع مستقلة تدير دورة حياة المتحكمات (TextEditingController)
/// حتى اكتمال إغلاق النافذة لتفادي التخلص من المتحكمات أثناء أنيميشن الإغلاق.
class _QuickAddProductDialog extends StatefulWidget {
  final String initialBarcode;
  final String Function() generateBarcode;
  final List<int> allowedTypes;
  final int initialType;
  final Color primaryColor;
  final String Function(int type) typeLabelBuilder;

  const _QuickAddProductDialog({
    required this.initialBarcode,
    required this.generateBarcode,
    required this.allowedTypes,
    required this.initialType,
    required this.primaryColor,
    required this.typeLabelBuilder,
  });

  @override
  State<_QuickAddProductDialog> createState() => _QuickAddProductDialogState();
}

class _QuickAddProductDialogState extends State<_QuickAddProductDialog> {
  late final TextEditingController _barcodeCtrl;
  late final TextEditingController _nameCtrl;
  late final TextEditingController _purchasePriceCtrl;
  late final TextEditingController _salePriceCtrl;
  late int _selectedType;
  bool _isSubmitting = false;

  @override
  void initState() {
    super.initState();
    _barcodeCtrl = TextEditingController(text: widget.initialBarcode);
    _nameCtrl = TextEditingController();
    _purchasePriceCtrl = TextEditingController(text: '0');
    _salePriceCtrl = TextEditingController(text: '0');
    _selectedType = widget.initialType;
  }

  @override
  void dispose() {
    _barcodeCtrl.dispose();
    _nameCtrl.dispose();
    _purchasePriceCtrl.dispose();
    _salePriceCtrl.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final name = _nameCtrl.text.trim();
    final barcode = _barcodeCtrl.text.trim();
    if (name.isEmpty) {
      SnapMessageService.showWarning(
          context, context.tr('cat_picker_qa_name_required'));
      return;
    }
    setState(() => _isSubmitting = true);
    try {
      final apiService = context.read<ApiService>();
      final purchase =
          NumericMathBox.tryEvaluateExpression(_purchasePriceCtrl.text) ?? 0.0;
      final sale =
          NumericMathBox.tryEvaluateExpression(_salePriceCtrl.text) ?? 0.0;
      final resp = await apiService.quickAddProduct({
        'Barcode': barcode,
        'ProductName': name,
        'PurchasePrice': purchase,
        'SalePrice': sale,
        'ProductType': _selectedType,
      });
      if (resp.statusCode == 200 || resp.statusCode == 201) {
        final newId = (resp.data is Map && resp.data['ProductID'] != null)
            ? (resp.data['ProductID'] as num).toInt()
            : 0;
        final created = <String, dynamic>{
          'ProductID': newId,
          'ProductName': name,
          'Barcode': barcode,
          'ProductType': _selectedType,
          'PurchasePrice': purchase,
          'AvgCostPrice': purchase,
          'SalePrice': sale,
        };
        if (!mounted) return;
        Navigator.of(context).pop(created);
        return;
      }
    } catch (e) {
      if (mounted) {
        AppSnackBar.showError(context, e,
            prefix: context.tr('cat_picker_qa_add_error'));
      }
    }
    if (mounted) {
      setState(() => _isSubmitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
      title: Row(
        children: [
          Icon(Icons.add_box_rounded, color: widget.primaryColor),
          const SizedBox(width: 8),
          Text(
            context.tr('cat_picker_qa_title'),
            style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 16),
          ),
        ],
      ),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: _barcodeCtrl,
              decoration: InputDecoration(
                labelText: context.tr('cat_picker_qa_barcode_label'),
                isDense: true,
                border:
                    OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                suffixIcon: IconButton(
                  tooltip: context.tr('cat_picker_qa_gen_barcode'),
                  icon: Icon(Icons.autorenew_rounded,
                      color: widget.primaryColor),
                  onPressed: () =>
                      _barcodeCtrl.text = widget.generateBarcode(),
                ),
              ),
            ),
            const SizedBox(height: 10),
            TextField(
              controller: _nameCtrl,
              autofocus: true,
              decoration: InputDecoration(
                labelText: context.tr('cat_picker_qa_name_label'),
                isDense: true,
                border:
                    OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
              ),
            ),
            const SizedBox(height: 10),
            DropdownButtonFormField<int>(
              isExpanded: true,
              value: _selectedType,
              decoration: InputDecoration(
                labelText: context.tr('cat_picker_qa_type_label'),
                isDense: true,
                border:
                    OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
              ),
              items: widget.allowedTypes
                  .map((t) => DropdownMenuItem<int>(
                        value: t,
                        child: Text(widget.typeLabelBuilder(t)),
                      ))
                  .toList(),
              onChanged: (v) {
                if (v != null) {
                  setState(() => _selectedType = v);
                }
              },
            ),
            const SizedBox(height: 10),
            Row(
              children: [
                Expanded(
                  child: NumericMathBox(
                    controller: _purchasePriceCtrl,
                    value: 0,
                    decimalPlaces: 3,
                    minValue: 0,
                    showMathToolbar: false,
                    showCalcBadge: false,
                    labelText: context.tr('cat_picker_qa_purchase_price'),
                  ),
                ),
                const SizedBox(width: 8),
                Expanded(
                  child: NumericMathBox(
                    controller: _salePriceCtrl,
                    value: 0,
                    decimalPlaces: 3,
                    minValue: 0,
                    showMathToolbar: false,
                    showCalcBadge: false,
                    labelText: context.tr('cat_picker_qa_sale_price'),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: _isSubmitting ? null : () => Navigator.of(context).pop(),
          child: Text(context.tr('cat_picker_qa_cancel')),
        ),
        ElevatedButton.icon(
          style: ElevatedButton.styleFrom(
            backgroundColor: widget.primaryColor,
            foregroundColor: Colors.white,
          ),
          icon: _isSubmitting
              ? const SizedBox(
                  width: 16,
                  height: 16,
                  child: CircularProgressIndicator(
                      strokeWidth: 2, color: Colors.white),
                )
              : const Icon(Icons.check_rounded, size: 18),
          label: Text(context.tr('cat_picker_qa_save_add')),
          onPressed: _isSubmitting ? null : _submit,
        ),
      ],
    );
  }
}
