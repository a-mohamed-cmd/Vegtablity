import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../controls/numeric_math_box.dart';
import '../../controls/save_print_action_icon.dart';
import '../../core/localization/app_localizations.dart';
import '../../errors/snap_message_service.dart';
import '../../models/inventory_model.dart';
import '../../providers/auth_provider.dart';
import '../../providers/settings_provider.dart';
import '../../providers/stocktake_provider.dart';
import '../../services/printer_service.dart';
import '../../viewmodels/sync_viewmodel.dart';
import '../../widgets/product_entry_scanner.dart';

class StockTakeScreen extends StatefulWidget {
  const StockTakeScreen({super.key});

  @override
  State<StockTakeScreen> createState() => _StockTakeScreenState();
}

class _StockTakeScreenState extends State<StockTakeScreen>
    with SingleTickerProviderStateMixin {
  final TextEditingController _notesController = TextEditingController();
  final TextEditingController _barcodeController = TextEditingController();
  final TextEditingController _searchController = TextEditingController();
  final FocusNode _barcodeFocusNode = FocusNode();

  late final TabController _tabController;

  // Cache controllers & focus nodes per tab/ProductID so keys & focus stay isolated
  final Map<String, TextEditingController> _qtyControllers = {};
  final Map<String, FocusNode> _qtyFocusNodes = {};
  bool _pruneScheduled = false;

  String _searchQuery = '';
  String _selectedCategory = '';
  bool _isHeaderExpanded = true;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
  }

  @override
  void dispose() {
    _notesController.dispose();
    _barcodeController.dispose();
    _searchController.dispose();
    _barcodeFocusNode.dispose();
    _tabController.dispose();
    for (final c in _qtyControllers.values) {
      c.dispose();
    }
    for (final f in _qtyFocusNodes.values) {
      f.dispose();
    }
    _qtyControllers.clear();
    _qtyFocusNodes.clear();
    super.dispose();
  }

  String _itemKey(int productId, {required bool isCountedTab}) =>
      '${isCountedTab ? 'c' : 'u'}_$productId';

  FocusNode _focusNodeFor(int productId, {required bool isCountedTab}) {
    final key = _itemKey(productId, isCountedTab: isCountedTab);
    return _qtyFocusNodes.putIfAbsent(key, () => FocusNode());
  }

  TextEditingController _controllerForItem(
    StockTakeItem item, {
    required bool isCountedTab,
  }) {
    final key = _itemKey(item.productID, isCountedTab: isCountedTab);
    final focusNode = _focusNodeFor(item.productID, isCountedTab: isCountedTab);
    final existing = _qtyControllers[key];
    final formatted = _formatQty(item.actualQty);
    if (existing != null) {
      if (!focusNode.hasFocus) {
        final parsed = NumericMathBox.tryEvaluateExpression(existing.text);
        if (parsed == null || (parsed - item.actualQty).abs() > 0.0001) {
          existing.text = formatted;
        }
      }
      return existing;
    }
    final created = TextEditingController(text: formatted);
    _qtyControllers[key] = created;
    return created;
  }

  String _formatQty(double val) {
    if ((val - val.roundToDouble()).abs() < 0.0001) {
      return val.toInt().toString();
    }
    return val
        .toStringAsFixed(2)
        .replaceFirst(RegExp(r'0+$'), '')
        .replaceFirst(RegExp(r'\.$'), '');
  }

  void _syncControllerValue(int productId, double val) {
    final formatted = _formatQty(val);
    for (final isCounted in const [false, true]) {
      final key = _itemKey(productId, isCountedTab: isCounted);
      final ctrl = _qtyControllers[key];
      if (ctrl != null) {
        ctrl.text = formatted;
      }
    }
  }

  void _schedulePruneStaleResources() {
    if (_pruneScheduled) return;
    _pruneScheduled = true;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _pruneScheduled = false;
      if (!mounted) return;
      final provider = Provider.of<StockTakeProvider>(context, listen: false);
      final activeKeys = <String>{
        for (final item in provider.items)
          _itemKey(item.productID, isCountedTab: item.isCounted),
      };
      for (final key in _qtyControllers.keys
          .where((k) => !activeKeys.contains(k))
          .toList()) {
        _qtyControllers.remove(key)?.dispose();
      }
      for (final key in _qtyFocusNodes.keys
          .where((k) => !activeKeys.contains(k))
          .toList()) {
        _qtyFocusNodes.remove(key)?.dispose();
      }
    });
  }

  void _focusNextItemAfterSubmit(
    int? nextProductId, {
    required bool isCountedTab,
  }) {
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      if (nextProductId == null) {
        NumericMathBox.dismissKeyboard(context);
        return;
      }
      final nextFocus =
          _focusNodeFor(nextProductId, isCountedTab: isCountedTab);
      final nextCtx = nextFocus.context;
      if (nextCtx != null) {
        Scrollable.ensureVisible(
          nextCtx,
          duration: const Duration(milliseconds: 180),
          curve: Curves.easeOut,
          alignment: 0.35,
        );
      }
      if (nextFocus.canRequestFocus) {
        nextFocus.requestFocus();
      }
    });
  }

  List<StockTakeItem> _applyLocalFilters(List<StockTakeItem> source) {
    final q = _searchQuery.trim().toLowerCase();
    final cat = _selectedCategory.trim();
    if (q.isEmpty && cat.isEmpty) return source;
    return source.where((item) {
      if (cat.isNotEmpty && item.catName.trim() != cat) return false;
      if (q.isNotEmpty) {
        final nameMatch = item.productName.toLowerCase().contains(q);
        final bcMatch = item.barcode.toLowerCase().contains(q);
        if (!nameMatch && !bcMatch) return false;
      }
      return true;
    }).toList();
  }

  Future<void> _handleBulkLoad(StockTakeProvider provider) async {
    final added = await provider.loadAllWarehouseProductsIntoSheet();
    if (!mounted) return;
    if (provider.errorMessage != null && provider.errorMessage!.isNotEmpty) {
      SnapMessageService.showErrorMessage(
        context,
        provider.errorMessage!,
        source: 'StockTakeScreen.BulkLoad',
      );
      return;
    }
    if (added > 0) {
      setState(() => _isHeaderExpanded = false);
      SnapMessageService.showSuccess(
        context,
        context
            .tr('st_bulk_loaded_success')
            .replaceAll('{count}', added.toString()),
      );
    } else {
      SnapMessageService.showWarning(
        context,
        context.tr('st_bulk_all_loaded'),
      );
    }
  }

  Future<void> _onBarcodeSubmitted(
    StockTakeProvider provider,
    String rawBarcode, {
    bool fromScanner = false,
  }) async {
    final barcode = rawBarcode.trim();
    if (barcode.isEmpty) return;

    _barcodeController.clear();
    final item = await provider.resolveItemForPopup(barcode);
    if (!mounted) return;

    if (item == null) {
      SnapMessageService.showWarning(
        context,
        provider.errorMessage ??
            context
                .tr('st_barcode_not_found')
                .replaceAll('{code}', barcode),
      );
      if (!fromScanner) {
        _barcodeFocusNode.requestFocus();
      }
      return;
    }

    await _showStockTakeItemPopup(provider, item, fromScanner: fromScanner);
  }

  Future<void> _openScannerSheet(StockTakeProvider provider) async {
    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (sheetCtx) {
        return DraggableScrollableSheet(
          initialChildSize: 0.78,
          minChildSize: 0.55,
          maxChildSize: 0.94,
          expand: false,
          builder: (_, __) {
            return Container(
              decoration: const BoxDecoration(
                color: Colors.white,
                borderRadius: BorderRadius.vertical(top: Radius.circular(22)),
              ),
              child: Column(
                children: [
                  Container(
                    margin: const EdgeInsets.only(top: 10, bottom: 6),
                    width: 44,
                    height: 5,
                    decoration: BoxDecoration(
                      color: const Color(0xFFCBD5E1),
                      borderRadius: BorderRadius.circular(10),
                    ),
                  ),
                  Padding(
                    padding:
                        const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
                    child: Row(
                      children: [
                        const Icon(Icons.qr_code_scanner_rounded,
                            color: Color(0xFF0F766E)),
                        const SizedBox(width: 8),
                        Expanded(
                          child: Text(
                            context.tr('st_scanner_sheet_title'),
                            style: const TextStyle(
                              fontSize: 16,
                              fontWeight: FontWeight.bold,
                              color: Color(0xFF0F172A),
                            ),
                          ),
                        ),
                        IconButton(
                          icon: const Icon(Icons.close_rounded),
                          onPressed: () => Navigator.of(sheetCtx).pop(),
                        ),
                      ],
                    ),
                  ),
                  const Divider(height: 1),
                  Expanded(
                    child: ProductEntryScanner(
                      searchMode: CatalogSearchMode.ingredients,
                      warehouseId: provider.selectedWarehouseId,
                      includeManufactured: false,
                      onlyPositiveStock: !provider.includeZeroStock,
                      forStockTake: true,
                      onBarcodeSubmitted: (barcode) async {
                        Navigator.of(sheetCtx).pop();
                        await _onBarcodeSubmitted(
                          provider,
                          barcode,
                          fromScanner: true,
                        );
                      },
                      onProductSelected: (prod) async {
                        Navigator.of(sheetCtx).pop();
                        final item = await provider.prepareItemFromCatalogMap(
                          prod,
                          forceCostLookup: false,
                        );
                        if (!mounted) return;
                        await _showStockTakeItemPopup(
                          provider,
                          item,
                          fromScanner: true,
                        );
                      },
                    ),
                  ),
                ],
              ),
            );
          },
        );
      },
    );
  }

  Future<void> _showStockTakeItemPopup(
    StockTakeProvider provider,
    StockTakeItem item, {
    bool fromScanner = false,
  }) async {
    final currencySymbol =
        Provider.of<SettingsProvider>(context, listen: false).currencySymbol;
    final initialQty = item.actualQty;
    final popupCtrl = TextEditingController(text: _formatQty(initialQty));
    final popupFocus = FocusNode();
    double enteredQty = initialQty;

    final action = await showDialog<String>(
      context: context,
      barrierDismissible: true,
      builder: (dialogCtx) {
        return StatefulBuilder(
          builder: (ctx, setDialogState) {
            final diffQty = enteredQty - item.systemQty;
            final diffValue = diffQty * item.costPrice;
            final zeroBookWarning =
                item.systemQty > 0.0001 && enteredQty <= 0.0001;
            final diffColor = diffQty > 0.0001
                ? const Color(0xFF0284C7)
                : (diffQty < -0.0001
                    ? const Color(0xFFE11D48)
                    : const Color(0xFF059669));

            void setQty(double q) {
              final safe = q < 0 ? 0.0 : q;
              setDialogState(() {
                enteredQty = safe;
                popupCtrl.text = _formatQty(safe);
              });
            }

            return Dialog(
              shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(20)),
              insetPadding:
                  const EdgeInsets.symmetric(horizontal: 16, vertical: 20),
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 460),
                child: SingleChildScrollView(
                  padding: const EdgeInsets.all(18),
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      // Header
                      Row(
                        children: [
                          Container(
                            padding: const EdgeInsets.all(9),
                            decoration: BoxDecoration(
                              color: const Color(0xFFF0FDFA),
                              borderRadius: BorderRadius.circular(12),
                            ),
                            child: const Icon(Icons.inventory_2_rounded,
                                color: Color(0xFF0F766E), size: 22),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(
                                  item.productName,
                                  style: const TextStyle(
                                    fontSize: 16,
                                    fontWeight: FontWeight.bold,
                                    color: Color(0xFF0F172A),
                                  ),
                                ),
                                const SizedBox(height: 2),
                                Wrap(
                                  spacing: 8,
                                  runSpacing: 4,
                                  children: [
                                    if (item.barcode.isNotEmpty)
                                      Text(
                                        context
                                            .tr('st_popup_barcode')
                                            .replaceAll('{code}', item.barcode),
                                        style: const TextStyle(
                                            fontSize: 11,
                                            color: Color(0xFF64748B)),
                                      ),
                                    Text(
                                      context
                                          .tr('st_popup_unit')
                                          .replaceAll('{unit}', item.unitName),
                                      style: const TextStyle(
                                          fontSize: 11,
                                          color: Color(0xFF64748B)),
                                    ),
                                    if (item.catName.isNotEmpty)
                                      Container(
                                        padding: const EdgeInsets.symmetric(
                                            horizontal: 6, vertical: 1),
                                        decoration: BoxDecoration(
                                          color: const Color(0xFFF1F5F9),
                                          borderRadius:
                                              BorderRadius.circular(6),
                                        ),
                                        child: Text(
                                          item.catName,
                                          style: const TextStyle(
                                              fontSize: 10,
                                              color: Color(0xFF334155),
                                              fontWeight: FontWeight.w600),
                                        ),
                                      ),
                                  ],
                                ),
                              ],
                            ),
                          ),
                          IconButton(
                            onPressed: () => Navigator.of(dialogCtx).pop(),
                            icon: const Icon(Icons.close_rounded,
                                color: Color(0xFF64748B)),
                          ),
                        ],
                      ),
                      const SizedBox(height: 14),

                      // Book Stock & Cost & Diff Summary Boxes
                      Row(
                        children: [
                          Expanded(
                            child: _StatPill(
                              label: context.tr('st_system_qty'),
                              value: _formatQty(item.systemQty),
                              bg: const Color(0xFFF8FAFC),
                              fg: const Color(0xFF0F172A),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: _StatPill(
                              label: context.tr('st_item_cost'),
                              value:
                                  '${item.costPrice.toStringAsFixed(3)} $currencySymbol',
                              bg: const Color(0xFFF8FAFC),
                              fg: const Color(0xFF334155),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: _StatPill(
                              label: context.tr('st_difference'),
                              value:
                                  '${diffQty > 0 ? '+' : ''}${_formatQty(diffQty)}',
                              bg: diffColor.withValues(alpha: 0.1),
                              fg: diffColor,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 14),

                      // Quick Confirm Book Match Button
                      Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          Text(
                            context.tr('st_popup_actual_label'),
                            style: const TextStyle(
                              fontSize: 13,
                              fontWeight: FontWeight.bold,
                              color: Color(0xFF334155),
                            ),
                          ),
                          TextButton.icon(
                            onPressed: () => setQty(item.systemQty),
                            icon: const Icon(Icons.check_circle_outline_rounded,
                                size: 17),
                            label: Text(
                              context
                                  .tr('st_popup_match_book')
                                  .replaceAll('{qty}', _formatQty(item.systemQty)),
                              style: const TextStyle(
                                  fontSize: 12, fontWeight: FontWeight.bold),
                            ),
                            style: TextButton.styleFrom(
                              foregroundColor: const Color(0xFF0F766E),
                              backgroundColor: const Color(0xFFF0FDFA),
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 10, vertical: 6),
                              shape: RoundedRectangleBorder(
                                  borderRadius: BorderRadius.circular(10)),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),

                      // NumericMathBox + Stepper
                      Row(
                        children: [
                          _CircleStepBtn(
                            icon: Icons.remove_rounded,
                            color: const Color(0xFFE11D48),
                            onTap: () => setQty(enteredQty - 1),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: NumericMathBox(
                              controller: popupCtrl,
                              focusNode: popupFocus,
                              value: enteredQty,
                              decimalPlaces: 2,
                              minValue: 0,
                              selectAllOnFocus: true,
                              showMathToolbar: true,
                              showCalcBadge: true,
                              textAlign: TextAlign.center,
                              style: const TextStyle(
                                fontSize: 20,
                                fontWeight: FontWeight.bold,
                                color: Color(0xFF0F172A),
                              ),
                              decoration: InputDecoration(
                                labelText: context.tr('st_actual_qty'),
                                filled: true,
                                fillColor: const Color(0xFFF8FAFC),
                                border: OutlineInputBorder(
                                  borderRadius: BorderRadius.circular(12),
                                ),
                                contentPadding: const EdgeInsets.symmetric(
                                    horizontal: 12, vertical: 10),
                              ),
                              onValueChanged: (val) {
                                setDialogState(() => enteredQty = val < 0 ? 0 : val);
                              },
                              onSubmitted: (val) {
                                setDialogState(() => enteredQty = val < 0 ? 0 : val);
                                Navigator.of(dialogCtx)
                                    .pop(fromScanner ? 'save_scan' : 'save');
                              },
                            ),
                          ),
                          const SizedBox(width: 10),
                          _CircleStepBtn(
                            icon: Icons.add_rounded,
                            color: const Color(0xFF0D9488),
                            onTap: () => setQty(enteredQty + 1),
                          ),
                        ],
                      ),
                      const SizedBox(height: 10),

                      // Diff financial impact line
                      Container(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 12, vertical: 8),
                        decoration: BoxDecoration(
                          color: const Color(0xFFF8FAFC),
                          borderRadius: BorderRadius.circular(10),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                        ),
                        child: Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Text(
                              context.tr('st_popup_diff_impact'),
                              style: const TextStyle(
                                  fontSize: 12, color: Color(0xFF475569)),
                            ),
                            Text(
                              '${diffValue > 0 ? '+' : ''}${diffValue.toStringAsFixed(3)} $currencySymbol',
                              style: TextStyle(
                                fontSize: 13,
                                fontWeight: FontWeight.bold,
                                color: diffColor,
                              ),
                            ),
                          ],
                        ),
                      ),

                      if (zeroBookWarning) ...[
                        const SizedBox(height: 10),
                        Container(
                          padding: const EdgeInsets.all(10),
                          decoration: BoxDecoration(
                            color: const Color(0xFFFFFBEB),
                            borderRadius: BorderRadius.circular(10),
                            border: Border.all(color: const Color(0xFFFDE68A)),
                          ),
                          child: Row(
                            children: [
                              const Icon(Icons.warning_amber_rounded,
                                  color: Color(0xFFD97706), size: 20),
                              const SizedBox(width: 8),
                              Expanded(
                                child: Text(
                                  context
                                      .tr('st_popup_zero_book_warn')
                                      .replaceAll('{qty}',
                                          _formatQty(item.systemQty)),
                                  style: const TextStyle(
                                    fontSize: 11.5,
                                    color: Color(0xFF92400E),
                                    fontWeight: FontWeight.w600,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                      ],

                      const SizedBox(height: 16),

                      // Actions
                      if (fromScanner) ...[
                        ElevatedButton.icon(
                          onPressed: () =>
                              Navigator.of(dialogCtx).pop('save_scan'),
                          icon: const Icon(Icons.qr_code_scanner_rounded),
                          label: Padding(
                            padding: const EdgeInsets.symmetric(vertical: 11),
                            child: Text(
                              context.tr('st_popup_save_continue_scan'),
                              style: const TextStyle(
                                  fontSize: 15, fontWeight: FontWeight.bold),
                            ),
                          ),
                          style: ElevatedButton.styleFrom(
                            backgroundColor: const Color(0xFF0F766E),
                            foregroundColor: Colors.white,
                            shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(12)),
                          ),
                        ),
                        const SizedBox(height: 8),
                      ],
                      Row(
                        children: [
                          Expanded(
                            child: OutlinedButton(
                              onPressed: () => Navigator.of(dialogCtx).pop(),
                              style: OutlinedButton.styleFrom(
                                padding:
                                    const EdgeInsets.symmetric(vertical: 11),
                                shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(12)),
                              ),
                              child: Text(context.tr('st_cancel')),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            flex: 2,
                            child: ElevatedButton.icon(
                              onPressed: () =>
                                  Navigator.of(dialogCtx).pop('save'),
                              icon: const Icon(Icons.check_rounded),
                              label: Text(
                                context.tr('st_popup_save_qty'),
                                style: const TextStyle(
                                    fontWeight: FontWeight.bold),
                              ),
                              style: ElevatedButton.styleFrom(
                                backgroundColor: fromScanner
                                    ? const Color(0xFF0284C7)
                                    : const Color(0xFF0F766E),
                                foregroundColor: Colors.white,
                                padding:
                                    const EdgeInsets.symmetric(vertical: 11),
                                shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(12)),
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
            );
          },
        );
      },
    );

    popupCtrl.dispose();
    popupFocus.dispose();

    if (action == 'save' || action == 'save_scan') {
      provider.confirmCountedItem(item, enteredQty);
      _syncControllerValue(item.productID, enteredQty);
      _schedulePruneStaleResources();
      if (mounted && action == 'save_scan') {
        await _openScannerSheet(provider);
      } else if (mounted && !fromScanner) {
        _barcodeFocusNode.requestFocus();
      }
    }
  }

  Future<void> _handleSaveAndPrint(StockTakeProvider provider) async {
    if (provider.items.isEmpty) {
      SnapMessageService.showWarning(
        context,
        context.tr('st_empty_cart_error'),
      );
      return;
    }

    bool countedOnly = false;
    final uncountedCount = provider.uncountedCount;

    if (uncountedCount > 0) {
      final uncountedWithStock = provider.uncountedItemsWithStock;
      final uncountedZeroCount = provider.uncountedZeroStockCount;
      final countedCount = provider.countedCount;

      final choice = await showDialog<String>(
        context: context,
        builder: (ctx) {
          return AlertDialog(
            shape:
                RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
            title: Row(
              children: [
                const Icon(Icons.warning_amber_rounded,
                    color: Color(0xFFD97706), size: 26),
                const SizedBox(width: 8),
                Expanded(
                  child: Text(
                    context
                        .tr('st_uncounted_warn_title')
                        .replaceAll('{count}', '$uncountedCount'),
                    style: const TextStyle(
                        fontSize: 16, fontWeight: FontWeight.bold),
                  ),
                ),
              ],
            ),
            content: SizedBox(
              width: 440,
              child: SingleChildScrollView(
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Container(
                      padding: const EdgeInsets.all(12),
                      decoration: BoxDecoration(
                        color: const Color(0xFFFFFBEB),
                        borderRadius: BorderRadius.circular(12),
                        border: Border.all(color: const Color(0xFFFDE68A)),
                      ),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            context
                                .tr('st_uncounted_total_line')
                                .replaceAll('{count}', '$uncountedCount'),
                            style: const TextStyle(
                                fontWeight: FontWeight.bold,
                                fontSize: 13,
                                color: Color(0xFF78350F)),
                          ),
                          const SizedBox(height: 6),
                          Text(
                            context
                                .tr('st_uncounted_with_stock_line')
                                .replaceAll('{count}',
                                    '${uncountedWithStock.length}'),
                            style: const TextStyle(
                                fontWeight: FontWeight.bold,
                                fontSize: 13,
                                color: Color(0xFFB91C1C)),
                          ),
                          const SizedBox(height: 6),
                          Text(
                            context
                                .tr('st_uncounted_zero_line')
                                .replaceAll('{count}', '$uncountedZeroCount'),
                            style: const TextStyle(
                                fontSize: 12.5,
                                fontWeight: FontWeight.w600,
                                color: Color(0xFF475569)),
                          ),
                        ],
                      ),
                    ),
                    if (uncountedWithStock.isNotEmpty) ...[
                      const SizedBox(height: 12),
                      Text(
                        context.tr('st_uncounted_sample_title'),
                        style: const TextStyle(
                            fontSize: 12,
                            fontWeight: FontWeight.bold,
                            color: Color(0xFF334155)),
                      ),
                      const SizedBox(height: 6),
                      Container(
                        constraints: const BoxConstraints(maxHeight: 160),
                        decoration: BoxDecoration(
                          color: const Color(0xFFF8FAFC),
                          borderRadius: BorderRadius.circular(10),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                        ),
                        child: ListView.separated(
                          shrinkWrap: true,
                          padding: const EdgeInsets.all(8),
                          itemCount: uncountedWithStock.length > 10
                              ? 11
                              : uncountedWithStock.length,
                          separatorBuilder: (_, __) => const Divider(height: 8),
                          itemBuilder: (_, idx) {
                            if (idx == 10) {
                              return Text(
                                context
                                    .tr('st_uncounted_more_line')
                                    .replaceAll('{count}',
                                        '${uncountedWithStock.length - 10}'),
                                style: const TextStyle(
                                    fontSize: 11.5,
                                    color: Color(0xFFB91C1C),
                                    fontWeight: FontWeight.w600),
                              );
                            }
                            final item = uncountedWithStock[idx];
                            return Row(
                              mainAxisAlignment: MainAxisAlignment.spaceBetween,
                              children: [
                                Expanded(
                                  child: Text(
                                    item.productName,
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                        fontSize: 12,
                                        color: Color(0xFF0F172A)),
                                  ),
                                ),
                                const SizedBox(width: 8),
                                Text(
                                  '${_formatQty(item.systemQty)} ← 0',
                                  style: const TextStyle(
                                    fontSize: 12,
                                    fontWeight: FontWeight.bold,
                                    color: Color(0xFFB91C1C),
                                  ),
                                ),
                              ],
                            );
                          },
                        ),
                      ),
                    ],
                  ],
                ),
              ),
            ),
            actionsAlignment: MainAxisAlignment.spaceBetween,
            actions: [
              TextButton(
                onPressed: () => Navigator.of(ctx).pop('resume'),
                child: Text(
                  context.tr('st_resume_counting'),
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
              ),
              if (countedCount > 0)
                OutlinedButton(
                  onPressed: () => Navigator.of(ctx).pop('counted_only'),
                  style: OutlinedButton.styleFrom(
                    foregroundColor: const Color(0xFF0F766E),
                    side: const BorderSide(color: Color(0xFF0F766E)),
                  ),
                  child: Text(context
                      .tr('st_save_counted_only')
                      .replaceAll('{count}', '$countedCount')),
                ),
              ElevatedButton(
                onPressed: () => Navigator.of(ctx).pop('save_all'),
                style: ElevatedButton.styleFrom(
                  backgroundColor: const Color(0xFFD97706),
                  foregroundColor: Colors.white,
                ),
                child: Text(context.tr('st_save_all_zero_rest')),
              ),
            ],
          );
        },
      );

      if (!mounted || choice == null) return;
      if (choice == 'resume') {
        _tabController.animateTo(0);
        return;
      }
      countedOnly = (choice == 'counted_only');
    }

    final targetItems =
        countedOnly ? provider.countedItems : provider.items;
    if (targetItems.isEmpty) {
      SnapMessageService.showWarning(
        context,
        context.tr('st_no_counted_items'),
      );
      return;
    }

    final notes = _notesController.text.trim();
    final double totalDiffValue =
        provider.totalDifferenceFor(countedOnly: countedOnly);

    // 1. Snapshot items before they are cleared on successful save
    final itemsSnapshot = targetItems
        .map((item) => {
              'ProductID': item.productID,
              'ProductName': item.productName,
              'Barcode': item.barcode,
              'UnitName': item.unitName,
              'SystemQuantity': item.systemQty,
              'ActualQuantity': item.actualQty,
              'DifferenceQuantity': item.diffQty,
              'CostPrice': item.costPrice,
              'DifferenceValue': item.diffValue,
            })
        .toList();

    // 2. Call Save API
    final syncVm = context.read<SyncViewModel>();
    final String? currentUserName =
        Provider.of<AuthProvider>(context, listen: false).username;
    final id = await provider.submitStockTake(
      notes,
      countedOnly: countedOnly,
      userName: currentUserName,
    );

    if (id != null) {
      _schedulePruneStaleResources();

      if (provider.lastSaveWasOffline && id == 0) {
        await syncVm.loadAllQueues();
        if (mounted) {
          _notesController.clear();
          SnapMessageService.showSuccess(
            context,
            context.tr('st_offline_saved'),
          );
        }
        return;
      }

      final invoiceData = {
        'StockTakeID': id,
        'StockTakeDate': DateTime.now().toIso8601String(),
        'WarehouseName': provider.selectedWarehouseName,
        if (currentUserName != null && currentUserName.trim().isNotEmpty)
          'UserName': currentUserName.trim(),
        'TotalDifferenceValue': totalDiffValue,
        'Notes': notes,
        'items': itemsSnapshot,
      };

      // 3. Print
      if (!mounted) return;
      final printerService =
          Provider.of<PrinterService>(context, listen: false);
      final printSuccess =
          await printerService.printStockTakeReceipt(invoiceData);

      if (mounted) {
        final isVirtual = printerService.connectionType == 'None';
        final showWarning = !printSuccess && !isVirtual;

        if (showWarning) {
          SnapMessageService.showWarning(
            context,
            context
                .tr('st_save_success_print_failed')
                .replaceAll('{id}', id.toString()),
          );
        } else {
          SnapMessageService.showSuccess(
            context,
            context
                .tr('st_save_success_printing')
                .replaceAll('{id}', id.toString()),
          );
        }
        _notesController.clear();
      }
    } else {
      if (mounted) {
        SnapMessageService.showErrorMessage(
          context,
          provider.errorMessage ?? context.tr('st_save_failed'),
          source: 'StockTakeScreen.Submit',
        );
      }
    }
  }

  Future<void> _confirmClearAll(StockTakeProvider provider) async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(context.tr('st_clear_dialog_title')),
        content: Text(context.tr('st_clear_dialog_msg')),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(false),
            child: Text(context.tr('st_cancel')),
          ),
          ElevatedButton(
            onPressed: () => Navigator.of(ctx).pop(true),
            style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFFE11D48),
                foregroundColor: Colors.white),
            child: Text(context.tr('st_clear_all_btn')),
          ),
        ],
      ),
    );
    if (confirm == true) {
      setState(() {
        _searchQuery = '';
        _selectedCategory = '';
        _searchController.clear();
        _isHeaderExpanded = true;
      });
      provider.clear();
      _schedulePruneStaleResources();
    }
  }

  @override
  Widget build(BuildContext context) {
    final provider = Provider.of<StockTakeProvider>(context);
    final currencySymbol =
        Provider.of<SettingsProvider>(context).currencySymbol;
    final items = provider.items;
    final isLocked = items.isNotEmpty;
    final uncounted = _applyLocalFilters(provider.uncountedItems);
    final counted = _applyLocalFilters(provider.countedItems);
    final categories = provider.availableCategories;

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        elevation: 0,
        backgroundColor: Colors.transparent,
        foregroundColor: Colors.white,
        centerTitle: true,
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [Color(0xFF0F766E), Color(0xFF0D9488)],
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
            ),
          ),
        ),
        title: Text(context.tr('st_screen_title'),
            style: const TextStyle(
                fontWeight: FontWeight.bold,
                color: Colors.white,
                fontSize: 18)),
        actions: [
          if (items.isNotEmpty)
            Semantics(
              label: context.tr('st_save_print_btn'),
              button: true,
              child: IconButton(
                tooltip: context.tr('st_save_print_btn'),
                onPressed: provider.isLoading
                    ? null
                    : () => _handleSaveAndPrint(provider),
                icon: SavePrintActionIcon(
                  isBusy: provider.isLoading,
                  badgeBgColor: const Color(0xFF0F766E),
                ),
              ),
            ),
          if (items.isNotEmpty)
            IconButton(
              icon: const Icon(Icons.delete_sweep_rounded, color: Colors.white),
              tooltip: context.tr('st_clear_tooltip'),
              onPressed: provider.isLoading
                  ? null
                  : () => _confirmClearAll(provider),
            ),
        ],
      ),
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 860),
          child: Column(
            children: [
              Expanded(
                child: NestedScrollView(
                  headerSliverBuilder: (context, innerBoxIsScrolled) => [
                    SliverToBoxAdapter(
                      child: Column(
                        children: [
                          // 1. Warehouse + ZeroStock + Bulk Load Card (Collapsible when busy)
                          Padding(
                            padding: const EdgeInsets.fromLTRB(12, 10, 12, 4),
                            child: Container(
                              padding: const EdgeInsets.all(12),
                              decoration: BoxDecoration(
                                color: Colors.white,
                                borderRadius: BorderRadius.circular(16),
                                border:
                                    Border.all(color: const Color(0xFFE2E8F0)),
                                boxShadow: [
                                  BoxShadow(
                                    color: const Color(0xFF0F172A)
                                        .withValues(alpha: 0.04),
                                    blurRadius: 10,
                                    offset: const Offset(0, 3),
                                  ),
                                ],
                              ),
                              child: Column(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  // Row 1: Warehouse + Collapse Toggle
                                  Row(
                                    children: [
                                      Container(
                                        padding: const EdgeInsets.all(7),
                                        decoration: BoxDecoration(
                                          color: const Color(0xFFF0FDFA),
                                          borderRadius:
                                              BorderRadius.circular(10),
                                        ),
                                        child: const Icon(
                                            Icons.warehouse_rounded,
                                            color: Color(0xFF0F766E),
                                            size: 19),
                                      ),
                                      const SizedBox(width: 8),
                                      Expanded(
                                        child: Text(
                                          context.tr('st_warehouse_label'),
                                          style: const TextStyle(
                                              fontSize: 14,
                                              fontWeight: FontWeight.bold,
                                              color: Color(0xFF0F172A)),
                                        ),
                                      ),
                                      Container(
                                        padding: const EdgeInsets.symmetric(
                                            horizontal: 10, vertical: 2),
                                        decoration: BoxDecoration(
                                          color: isLocked
                                              ? const Color(0xFF94A3B8)
                                              : const Color(0xFF0D9488),
                                          borderRadius:
                                              BorderRadius.circular(12),
                                        ),
                                        child: provider.warehouses.isEmpty
                                            ? Padding(
                                                padding:
                                                    const EdgeInsets.symmetric(
                                                        vertical: 6),
                                                child: Text(
                                                  provider
                                                      .selectedWarehouseName,
                                                  style: const TextStyle(
                                                      color: Colors.white,
                                                      fontWeight:
                                                          FontWeight.bold,
                                                      fontSize: 12.5),
                                                ),
                                              )
                                            : DropdownButtonHideUnderline(
                                                child: DropdownButton<int>(
                                                  isDense: true,
                                                  value: provider.warehouses
                                                          .any((w) =>
                                                              (w['WarehouseID']
                                                                      as num?)
                                                                  ?.toInt() ==
                                                              provider
                                                                  .selectedWarehouseId)
                                                      ? provider
                                                          .selectedWarehouseId
                                                      : null,
                                                  dropdownColor:
                                                      const Color(0xFF0F766E),
                                                  iconEnabledColor:
                                                      Colors.white,
                                                  iconDisabledColor:
                                                      Colors.white70,
                                                  style: const TextStyle(
                                                    color: Colors.white,
                                                    fontWeight: FontWeight.bold,
                                                    fontSize: 12.5,
                                                  ),
                                                  items: provider.warehouses
                                                      .map((w) =>
                                                          DropdownMenuItem<int>(
                                                            value: (w['WarehouseID']
                                                                    as num)
                                                                .toInt(),
                                                            child: Text(
                                                                (w['WarehouseName'] ??
                                                                        '')
                                                                    .toString()),
                                                          ))
                                                      .toList(),
                                                  onChanged: isLocked
                                                      ? null
                                                      : (id) {
                                                          if (id == null) {
                                                            return;
                                                          }
                                                          final wh = provider
                                                              .warehouses
                                                              .firstWhere(
                                                            (w) =>
                                                                (w['WarehouseID']
                                                                        as num?)
                                                                    ?.toInt() ==
                                                                id,
                                                            orElse: () =>
                                                                <String,
                                                                    dynamic>{},
                                                          );
                                                          provider
                                                              .selectWarehouse(
                                                            id,
                                                            (wh['WarehouseName'] ??
                                                                    '')
                                                                .toString(),
                                                          );
                                                        },
                                                ),
                                              ),
                                      ),
                                      const SizedBox(width: 4),
                                      IconButton(
                                        visualDensity: VisualDensity.compact,
                                        icon: Icon(
                                          _isHeaderExpanded
                                              ? Icons.expand_less_rounded
                                              : Icons.expand_more_rounded,
                                          color: const Color(0xFF64748B),
                                        ),
                                        onPressed: () => setState(() =>
                                            _isHeaderExpanded =
                                                !_isHeaderExpanded),
                                      ),
                                    ],
                                  ),

                                  if (_isHeaderExpanded) ...[
                                    const SizedBox(height: 6),
                                    CheckboxListTile(
                                      value: provider.includeZeroStock,
                                      onChanged: (val) =>
                                          provider.setIncludeZeroStock(
                                              val ?? false),
                                      dense: true,
                                      contentPadding: EdgeInsets.zero,
                                      activeColor: const Color(0xFF0D9488),
                                      title: Text(
                                        context.tr('st_include_zero_title'),
                                        style: const TextStyle(
                                            fontSize: 12.5,
                                            fontWeight: FontWeight.w600,
                                            color: Color(0xFF334155)),
                                      ),
                                      subtitle: Text(
                                        context.tr('st_include_zero_sub'),
                                        style: const TextStyle(
                                            fontSize: 10.5,
                                            color: Color(0xFF64748B)),
                                      ),
                                    ),
                                    if (provider.isManufacturingWarehouse) ...[
                                      const SizedBox(height: 4),
                                      Container(
                                        width: double.infinity,
                                        padding: const EdgeInsets.symmetric(
                                            horizontal: 10, vertical: 6),
                                        decoration: BoxDecoration(
                                          color: const Color(0xFFECFDF5),
                                          borderRadius:
                                              BorderRadius.circular(10),
                                          border: Border.all(
                                              color: const Color(0xFFA7F3D0)),
                                        ),
                                        child: Text(
                                          context.tr('st_mfg_warehouse_note'),
                                          style: const TextStyle(
                                            fontSize: 11,
                                            color: Color(0xFF065F46),
                                            fontWeight: FontWeight.w600,
                                          ),
                                        ),
                                      ),
                                    ],
                                    const SizedBox(height: 8),
                                    SizedBox(
                                      width: double.infinity,
                                      child: ElevatedButton.icon(
                                        onPressed: provider.isBulkLoading
                                            ? null
                                            : () => _handleBulkLoad(provider),
                                        icon: provider.isBulkLoading
                                            ? const SizedBox(
                                                width: 16,
                                                height: 16,
                                                child:
                                                    CircularProgressIndicator(
                                                  strokeWidth: 2,
                                                  color: Colors.white,
                                                ),
                                              )
                                            : const Icon(Icons
                                                .playlist_add_check_rounded),
                                        label: Text(
                                          provider.isBulkLoading
                                              ? context.tr('st_bulk_loading')
                                              : context.tr('st_bulk_load_btn'),
                                          style: const TextStyle(
                                              fontWeight: FontWeight.bold),
                                        ),
                                        style: ElevatedButton.styleFrom(
                                          backgroundColor:
                                              const Color(0xFF0F766E),
                                          foregroundColor: Colors.white,
                                          padding: const EdgeInsets.symmetric(
                                              vertical: 10),
                                          shape: RoundedRectangleBorder(
                                              borderRadius:
                                                  BorderRadius.circular(12)),
                                        ),
                                      ),
                                    ),
                                  ],
                                ],
                              ),
                            ),
                          ),

                          // 2. Quick Barcode + Scanner Sheet Launcher
                          Padding(
                            padding: const EdgeInsets.fromLTRB(12, 4, 12, 6),
                            child: Row(
                              children: [
                                Expanded(
                                  child: TextField(
                                    controller: _barcodeController,
                                    focusNode: _barcodeFocusNode,
                                    textInputAction: TextInputAction.search,
                                    onSubmitted: (bc) =>
                                        _onBarcodeSubmitted(provider, bc),
                                    decoration: InputDecoration(
                                      hintText:
                                          context.tr('st_barcode_scan_hint'),
                                      hintStyle: const TextStyle(
                                          fontSize: 12.5,
                                          color: Color(0xFF94A3B8)),
                                      prefixIcon: const Icon(
                                          Icons.barcode_reader,
                                          color: Color(0xFF0F766E),
                                          size: 20),
                                      filled: true,
                                      fillColor: Colors.white,
                                      isDense: true,
                                      contentPadding:
                                          const EdgeInsets.symmetric(
                                              horizontal: 12, vertical: 10),
                                      border: OutlineInputBorder(
                                        borderRadius: BorderRadius.circular(12),
                                        borderSide: const BorderSide(
                                            color: Color(0xFFE2E8F0)),
                                      ),
                                      enabledBorder: OutlineInputBorder(
                                        borderRadius: BorderRadius.circular(12),
                                        borderSide: const BorderSide(
                                            color: Color(0xFFE2E8F0)),
                                      ),
                                      focusedBorder: OutlineInputBorder(
                                        borderRadius: BorderRadius.circular(12),
                                        borderSide: const BorderSide(
                                            color: Color(0xFF0D9488),
                                            width: 1.5),
                                      ),
                                    ),
                                  ),
                                ),
                                const SizedBox(width: 8),
                                ElevatedButton.icon(
                                  onPressed: () => _openScannerSheet(provider),
                                  icon: const Icon(
                                      Icons.qr_code_scanner_rounded,
                                      size: 20),
                                  label: Text(
                                    context.tr('st_scanner_catalog_btn'),
                                    style: const TextStyle(
                                        fontSize: 12.5,
                                        fontWeight: FontWeight.bold),
                                  ),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: const Color(0xFF0284C7),
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 12, vertical: 11),
                                    shape: RoundedRectangleBorder(
                                        borderRadius:
                                            BorderRadius.circular(12)),
                                  ),
                                ),
                              ],
                            ),
                          ),

                          // 3. Progress Bar + Search + Categories (when items exist)
                          if (items.isNotEmpty)
                            Padding(
                              padding: const EdgeInsets.fromLTRB(12, 0, 12, 6),
                              child: Container(
                                padding: const EdgeInsets.symmetric(
                                    horizontal: 12, vertical: 8),
                                decoration: BoxDecoration(
                                  color: Colors.white,
                                  borderRadius: BorderRadius.circular(12),
                                  border: Border.all(
                                      color: const Color(0xFFE2E8F0)),
                                ),
                                child: Column(
                                  children: [
                                    Row(
                                      mainAxisAlignment:
                                          MainAxisAlignment.spaceBetween,
                                      children: [
                                        Text(
                                          context
                                              .tr('st_progress_counted')
                                              .replaceAll('{counted}',
                                                  '${provider.countedCount}')
                                              .replaceAll(
                                                  '{total}', '${items.length}'),
                                          style: const TextStyle(
                                            fontSize: 12,
                                            fontWeight: FontWeight.bold,
                                            color: Color(0xFF0F766E),
                                          ),
                                        ),
                                        Row(
                                          children: [
                                            Text(
                                              context
                                                  .tr('st_progress_remaining')
                                                  .replaceAll('{count}',
                                                      '${provider.uncountedCount}'),
                                              style: TextStyle(
                                                fontSize: 12,
                                                fontWeight: FontWeight.bold,
                                                color:
                                                    provider.uncountedCount > 0
                                                        ? const Color(
                                                            0xFFD97706)
                                                        : const Color(
                                                            0xFF059669),
                                              ),
                                            ),
                                            const SizedBox(width: 8),
                                            const Icon(
                                                Icons.cloud_done_outlined,
                                                size: 14,
                                                color: Color(0xFF64748B)),
                                            const SizedBox(width: 3),
                                            Text(
                                              context.tr('st_auto_draft'),
                                              style: const TextStyle(
                                                  fontSize: 10.5,
                                                  color: Color(0xFF64748B)),
                                            ),
                                          ],
                                        ),
                                      ],
                                    ),
                                    const SizedBox(height: 6),
                                    ClipRRect(
                                      borderRadius: BorderRadius.circular(6),
                                      child: LinearProgressIndicator(
                                        value: items.isEmpty
                                            ? 0
                                            : provider.countedCount /
                                                items.length,
                                        minHeight: 6,
                                        backgroundColor:
                                            const Color(0xFFE2E8F0),
                                        valueColor:
                                            const AlwaysStoppedAnimation<Color>(
                                                Color(0xFF0D9488)),
                                      ),
                                    ),
                                    const SizedBox(height: 8),
                                    TextField(
                                      controller: _searchController,
                                      onChanged: (v) =>
                                          setState(() => _searchQuery = v),
                                      decoration: InputDecoration(
                                        hintText: context
                                            .tr('st_search_in_list_hint'),
                                        hintStyle: const TextStyle(
                                            fontSize: 12,
                                            color: Color(0xFF94A3B8)),
                                        prefixIcon: const Icon(
                                            Icons.search_rounded,
                                            size: 18,
                                            color: Color(0xFF64748B)),
                                        suffixIcon: _searchQuery.isEmpty
                                            ? null
                                            : IconButton(
                                                icon: const Icon(
                                                    Icons.clear_rounded,
                                                    size: 18),
                                                onPressed: () {
                                                  _searchController.clear();
                                                  setState(
                                                      () => _searchQuery = '');
                                                },
                                              ),
                                        filled: true,
                                        fillColor: const Color(0xFFF8FAFC),
                                        isDense: true,
                                        contentPadding:
                                            const EdgeInsets.symmetric(
                                                horizontal: 10, vertical: 8),
                                        border: OutlineInputBorder(
                                          borderRadius:
                                              BorderRadius.circular(10),
                                          borderSide: const BorderSide(
                                              color: Color(0xFFE2E8F0)),
                                        ),
                                        enabledBorder: OutlineInputBorder(
                                          borderRadius:
                                              BorderRadius.circular(10),
                                          borderSide: const BorderSide(
                                              color: Color(0xFFE2E8F0)),
                                        ),
                                      ),
                                    ),
                                    if (categories.isNotEmpty) ...[
                                      const SizedBox(height: 6),
                                      SizedBox(
                                        height: 32,
                                        child: ListView(
                                          scrollDirection: Axis.horizontal,
                                          children: [
                                            Padding(
                                              padding: const EdgeInsets.only(
                                                  left: 6),
                                              child: ChoiceChip(
                                                label: Text(
                                                    context.tr(
                                                        'st_all_categories'),
                                                    style: const TextStyle(
                                                        fontSize: 11)),
                                                selected:
                                                    _selectedCategory.isEmpty,
                                                selectedColor:
                                                    const Color(0xFFCCFBF1),
                                                onSelected: (_) => setState(() =>
                                                    _selectedCategory = ''),
                                              ),
                                            ),
                                            ...categories.map((cat) => Padding(
                                                  padding:
                                                      const EdgeInsets.only(
                                                          left: 6),
                                                  child: ChoiceChip(
                                                    label: Text(cat,
                                                        style: const TextStyle(
                                                            fontSize: 11)),
                                                    selected:
                                                        _selectedCategory ==
                                                            cat,
                                                    selectedColor:
                                                        const Color(0xFFCCFBF1),
                                                    onSelected: (_) => setState(
                                                        () =>
                                                            _selectedCategory =
                                                                cat),
                                                  ),
                                                )),
                                          ],
                                        ),
                                      ),
                                    ],
                                  ],
                                ),
                              ),
                            ),
                        ],
                      ),
                    ),
                    if (items.isNotEmpty)
                      SliverPersistentHeader(
                        pinned: true,
                        delegate: _PinnedTabBarDelegate(
                          Container(
                            color: const Color(0xFFF4F7FA),
                            padding: const EdgeInsets.fromLTRB(12, 2, 12, 6),
                            child: Container(
                              decoration: BoxDecoration(
                                color: const Color(0xFFE2E8F0),
                                borderRadius: BorderRadius.circular(12),
                              ),
                              padding: const EdgeInsets.all(3),
                              child: TabBar(
                                controller: _tabController,
                                indicator: BoxDecoration(
                                  color: Colors.white,
                                  borderRadius: BorderRadius.circular(10),
                                  boxShadow: [
                                    BoxShadow(
                                      color: Colors.black
                                          .withValues(alpha: 0.05),
                                      blurRadius: 4,
                                      offset: const Offset(0, 1),
                                    ),
                                  ],
                                ),
                                indicatorSize: TabBarIndicatorSize.tab,
                                dividerColor: Colors.transparent,
                                labelColor: const Color(0xFF0F172A),
                                unselectedLabelColor: const Color(0xFF475569),
                                labelStyle: const TextStyle(
                                    fontWeight: FontWeight.bold, fontSize: 13),
                                tabs: [
                                  Tab(
                                    child: Row(
                                      mainAxisAlignment:
                                          MainAxisAlignment.center,
                                      children: [
                                        const Icon(
                                            Icons.pending_actions_rounded,
                                            size: 16,
                                            color: Color(0xFFD97706)),
                                        const SizedBox(width: 6),
                                        Text(context
                                            .tr('st_tab_uncounted')
                                            .replaceAll('{count}',
                                                '${uncounted.length}')),
                                      ],
                                    ),
                                  ),
                                  Tab(
                                    child: Row(
                                      mainAxisAlignment:
                                          MainAxisAlignment.center,
                                      children: [
                                        const Icon(Icons.task_alt_rounded,
                                            size: 16,
                                            color: Color(0xFF059669)),
                                        const SizedBox(width: 6),
                                        Text(context
                                            .tr('st_tab_counted')
                                            .replaceAll(
                                                '{count}', '${counted.length}')),
                                      ],
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          ),
                        ),
                      ),
                  ],
                  body: items.isEmpty
                      ? Center(
                          child: Padding(
                            padding: const EdgeInsets.all(24),
                            child: Column(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                Icon(Icons.inventory_rounded,
                                    size: 64, color: Colors.grey.shade400),
                                const SizedBox(height: 12),
                                Text(
                                  context.tr('st_empty_start_hint'),
                                  textAlign: TextAlign.center,
                                  style: TextStyle(
                                    fontSize: 14,
                                    fontWeight: FontWeight.w600,
                                    color: Colors.grey.shade600,
                                  ),
                                ),
                              ],
                            ),
                          ),
                        )
                      : TabBarView(
                          controller: _tabController,
                          children: [
                            _buildItemList(
                              provider: provider,
                              list: uncounted,
                              isCountedTab: false,
                              currencySymbol: currencySymbol,
                            ),
                            _buildItemList(
                              provider: provider,
                              list: counted,
                              isCountedTab: true,
                              currencySymbol: currencySymbol,
                            ),
                          ],
                        ),
                ),
              ),

              // 6. Compact Bottom Summary & Save Bar
              Container(
                padding: const EdgeInsets.fromLTRB(14, 10, 14, 12),
                decoration: BoxDecoration(
                  color: Colors.white,
                  border: const Border(
                      top: BorderSide(color: Color(0xFFE2E8F0))),
                  boxShadow: [
                    BoxShadow(
                      color: const Color(0xFF0F172A).withValues(alpha: 0.05),
                      blurRadius: 10,
                      offset: const Offset(0, -3),
                    ),
                  ],
                ),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(
                          context.tr('st_total_diff_value'),
                          style: const TextStyle(
                              fontSize: 13.5,
                              fontWeight: FontWeight.bold,
                              color: Color(0xFF0F172A)),
                        ),
                        Text(
                          '${provider.totalDifferenceValue.toStringAsFixed(3)} $currencySymbol',
                          style: TextStyle(
                            fontSize: 18,
                            fontWeight: FontWeight.bold,
                            color: provider.totalDifferenceValue > 0
                                ? const Color(0xFF0284C7)
                                : (provider.totalDifferenceValue < 0
                                    ? const Color(0xFFE11D48)
                                    : const Color(0xFF64748B)),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 8),
                    TextField(
                      controller: _notesController,
                      minLines: 1,
                      maxLines: 2,
                      textAlign: TextAlign.right,
                      style: const TextStyle(
                          color: Color(0xFF0F172A), fontSize: 13),
                      decoration: InputDecoration(
                        hintText: context.tr('st_notes_hint'),
                        hintStyle: const TextStyle(
                            color: Color(0xFF94A3B8), fontSize: 12),
                        prefixIcon: const Icon(Icons.note_alt_outlined,
                            size: 19, color: Color(0xFF0F766E)),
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
                        focusedBorder: OutlineInputBorder(
                          borderRadius: BorderRadius.circular(12),
                          borderSide: const BorderSide(
                              color: Color(0xFF0D9488), width: 1.5),
                        ),
                        contentPadding: const EdgeInsets.symmetric(
                            horizontal: 10, vertical: 10),
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildItemList({
    required StockTakeProvider provider,
    required List<StockTakeItem> list,
    required bool isCountedTab,
    required String currencySymbol,
  }) {
    if (list.isEmpty) {
      return Center(
        child: Text(
          isCountedTab
              ? context.tr('st_empty_counted_tab')
              : context.tr('st_empty_uncounted_tab'),
          style: TextStyle(fontSize: 13.5, color: Colors.grey.shade600),
          textAlign: TextAlign.center,
        ),
      );
    }

    return ListView.builder(
      key: PageStorageKey<String>(
          isCountedTab ? 'st_counted_tab' : 'st_uncounted_tab'),
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.fromLTRB(12, 4, 12, 28),
      itemCount: list.length,
      itemBuilder: (context, index) {
        final item = list[index];
        final diffColor = item.diffQty > 0.0001
            ? const Color(0xFF0284C7)
            : (item.diffQty < -0.0001
                ? const Color(0xFFE11D48)
                : const Color(0xFF059669));
        final diffBg = diffColor.withValues(alpha: 0.1);
        final ctrl = _controllerForItem(item, isCountedTab: isCountedTab);
        final focusNode =
            _focusNodeFor(item.productID, isCountedTab: isCountedTab);
        final String cardIdentity =
            _itemKey(item.productID, isCountedTab: isCountedTab);

        return Card(
          key: ValueKey('st_card_$cardIdentity'),
          elevation: 0,
          margin: const EdgeInsets.only(bottom: 8),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(14),
            side: BorderSide(
              color: isCountedTab
                  ? const Color(0xFFA7F3D0)
                  : const Color(0xFFE2E8F0),
            ),
          ),
          color: Colors.white,
          child: InkWell(
            borderRadius: BorderRadius.circular(14),
            onTap: () => _showStockTakeItemPopup(provider, item),
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Row(
                              children: [
                                Icon(
                                  isCountedTab
                                      ? Icons.check_circle_rounded
                                      : Icons.radio_button_unchecked_rounded,
                                  size: 16,
                                  color: isCountedTab
                                      ? const Color(0xFF059669)
                                      : const Color(0xFFD97706),
                                ),
                                const SizedBox(width: 6),
                                Expanded(
                                  child: Text(
                                    item.productName,
                                    style: const TextStyle(
                                      fontWeight: FontWeight.bold,
                                      fontSize: 14.5,
                                      color: Color(0xFF0F172A),
                                    ),
                                  ),
                                ),
                              ],
                            ),
                            const SizedBox(height: 4),
                            Wrap(
                              spacing: 10,
                              runSpacing: 2,
                              children: [
                                Text(
                                  '${context.tr('st_card_book_line')}${_formatQty(item.systemQty)} ${item.unitName}',
                                  style: const TextStyle(
                                      fontSize: 12,
                                      fontWeight: FontWeight.w600,
                                      color: Color(0xFF475569)),
                                ),
                                Text(
                                  '${context.tr('st_card_cost_line')}${item.costPrice.toStringAsFixed(3)} $currencySymbol',
                                  style: const TextStyle(
                                      fontSize: 11.5, color: Color(0xFF64748B)),
                                ),
                                if (item.barcode.isNotEmpty)
                                  Text(
                                    '#${item.barcode}',
                                    style: const TextStyle(
                                        fontSize: 11, color: Color(0xFF94A3B8)),
                                  ),
                              ],
                            ),
                          ],
                        ),
                      ),
                      if (isCountedTab)
                        IconButton(
                          tooltip: context.tr('st_unmark_counted_tooltip'),
                          visualDensity: VisualDensity.compact,
                          onPressed: () {
                            provider.unmarkItemAsCounted(item.productID);
                            _schedulePruneStaleResources();
                          },
                          icon: const Icon(Icons.replay_rounded,
                              size: 18, color: Color(0xFF64748B)),
                        ),
                      IconButton(
                        tooltip: context.tr('st_remove_item_tooltip'),
                        visualDensity: VisualDensity.compact,
                        onPressed: () {
                          provider.removeItem(item.productID);
                          _schedulePruneStaleResources();
                        },
                        icon: const Icon(Icons.delete_outline_rounded,
                            size: 18, color: Color(0xFFE11D48)),
                      ),
                    ],
                  ),
                  const Divider(height: 14, color: Color(0xFFF1F5F9)),
                  Row(
                    children: [
                      if (!isCountedTab)
                        Padding(
                          padding: const EdgeInsets.only(left: 8),
                          child: InkWell(
                            borderRadius: BorderRadius.circular(10),
                            onTap: () {
                              provider.confirmCountedItem(item, item.systemQty);
                              _syncControllerValue(
                                  item.productID, item.systemQty);
                              _schedulePruneStaleResources();
                            },
                            child: Container(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 9, vertical: 7),
                              decoration: BoxDecoration(
                                color: const Color(0xFFF0FDFA),
                                borderRadius: BorderRadius.circular(10),
                                border:
                                    Border.all(color: const Color(0xFF99F6E4)),
                              ),
                              child: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  const Icon(Icons.check_rounded,
                                      size: 15, color: Color(0xFF0F766E)),
                                  const SizedBox(width: 4),
                                  Text(
                                    context.tr('st_match_btn'),
                                    style: const TextStyle(
                                      fontSize: 11.5,
                                      fontWeight: FontWeight.bold,
                                      color: Color(0xFF0F766E),
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          ),
                        ),
                      _CircleStepBtn(
                        icon: Icons.remove_rounded,
                        color: const Color(0xFFE11D48),
                        onTap: () {
                          final next = (item.actualQty - 1) < 0
                              ? 0.0
                              : (item.actualQty - 1);
                          provider.confirmCountedItem(item, next);
                          _syncControllerValue(item.productID, next);
                          _schedulePruneStaleResources();
                        },
                      ),
                      const SizedBox(width: 6),
                      Expanded(
                        child: NumericMathBox(
                          key: ValueKey('st_qty_$cardIdentity'),
                          controller: ctrl,
                          focusNode: focusNode,
                          value: item.actualQty,
                          decimalPlaces: 2,
                          minValue: 0,
                          selectAllOnFocus: true,
                          showMathToolbar: false,
                          showCalcBadge: false,
                          textAlign: TextAlign.center,
                          textInputAction: (index < list.length - 1 || !isCountedTab)
                              ? TextInputAction.next
                              : TextInputAction.done,
                          style: const TextStyle(
                            fontSize: 15,
                            fontWeight: FontWeight.bold,
                            color: Color(0xFF0F172A),
                          ),
                          decoration: InputDecoration(
                            isDense: true,
                            filled: true,
                            fillColor: const Color(0xFFF8FAFC),
                            contentPadding: const EdgeInsets.symmetric(
                                horizontal: 8, vertical: 7),
                            border: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(10),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                            enabledBorder: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(10),
                              borderSide:
                                  const BorderSide(color: Color(0xFFE2E8F0)),
                            ),
                          ),
                          onValueChanged: (val) {
                            provider.updateActualQuantity(
                              item.productID,
                              val,
                              markCounted: item.isCounted,
                            );
                          },
                          onSubmitted: (val) {
                            final int? nextProductId =
                                (index + 1 < list.length)
                                    ? list[index + 1].productID
                                    : ((!isCountedTab && index > 0)
                                        ? list[index - 1].productID
                                        : null);
                            provider.confirmCountedItem(item, val);
                            _syncControllerValue(item.productID, val);
                            _schedulePruneStaleResources();
                            _focusNextItemAfterSubmit(
                              nextProductId,
                              isCountedTab: isCountedTab,
                            );
                          },
                        ),
                      ),
                      const SizedBox(width: 6),
                      _CircleStepBtn(
                        icon: Icons.add_rounded,
                        color: const Color(0xFF0D9488),
                        onTap: () {
                          final next = item.actualQty + 1;
                          provider.confirmCountedItem(item, next);
                          _syncControllerValue(item.productID, next);
                          _schedulePruneStaleResources();
                        },
                      ),
                      const SizedBox(width: 10),
                      Container(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 10, vertical: 5),
                        decoration: BoxDecoration(
                          color: diffBg,
                          borderRadius: BorderRadius.circular(10),
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.end,
                          children: [
                            Text(
                              context.tr('st_difference'),
                              style: const TextStyle(
                                  color: Color(0xFF64748B), fontSize: 10),
                            ),
                            Text(
                              '${item.diffQty > 0 ? '+' : ''}${_formatQty(item.diffQty)}',
                              style: TextStyle(
                                fontWeight: FontWeight.bold,
                                color: diffColor,
                                fontSize: 13.5,
                              ),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}

class _StatPill extends StatelessWidget {
  final String label;
  final String value;
  final Color bg;
  final Color fg;

  const _StatPill({
    required this.label,
    required this.value,
    required this.bg,
    required this.fg,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 8),
      decoration: BoxDecoration(
        color: bg,
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: const Color(0xFFE2E8F0)),
      ),
      child: Column(
        children: [
          Text(
            label,
            style: const TextStyle(fontSize: 10.5, color: Color(0xFF64748B)),
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 3),
          Text(
            value,
            style: TextStyle(
                fontSize: 13, fontWeight: FontWeight.bold, color: fg),
            textAlign: TextAlign.center,
          ),
        ],
      ),
    );
  }
}

class _CircleStepBtn extends StatelessWidget {
  final IconData icon;
  final Color color;
  final VoidCallback onTap;

  const _CircleStepBtn({
    required this.icon,
    required this.color,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Material(
      color: color.withValues(alpha: 0.1),
      borderRadius: BorderRadius.circular(10),
      child: InkWell(
        borderRadius: BorderRadius.circular(10),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.all(7),
          child: Icon(icon, size: 19, color: color),
        ),
      ),
    );
  }
}

class _PinnedTabBarDelegate extends SliverPersistentHeaderDelegate {
  final Widget child;
  const _PinnedTabBarDelegate(this.child);

  @override
  double get minExtent => 54;

  @override
  double get maxExtent => 54;

  @override
  Widget build(
      BuildContext context, double shrinkOffset, bool overlapsContent) {
    return SizedBox(height: 54, child: child);
  }

  @override
  bool shouldRebuild(covariant _PinnedTabBarDelegate oldDelegate) => true;
}
