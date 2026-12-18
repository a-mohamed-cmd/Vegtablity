import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../../controls/numeric_math_box.dart';
import '../../controls/save_print_action_icon.dart';
import '../../core/localization/app_localizations.dart';
import '../../errors/snap_message_service.dart';
import '../../models/inventory_model.dart';
import '../../providers/auth_provider.dart';
import '../../providers/wastage_provider.dart';
import '../../services/printer_service.dart';
import '../../viewmodels/sync_viewmodel.dart';
import '../../widgets/catalog_scanner_picker_page.dart';
import '../../widgets/product_entry_scanner.dart';

class WastageScreen extends StatefulWidget {
  const WastageScreen({super.key});

  @override
  State<WastageScreen> createState() => _WastageScreenState();
}

class _WastageScreenState extends State<WastageScreen> {
  static const Color _primaryAmber = Color(0xFFB45309);
  static const Color _accentAmber = Color(0xFFD97706);

  final TextEditingController _notesController = TextEditingController();
  final Map<int, TextEditingController> _qtyControllers = {};
  final Map<int, FocusNode> _qtyFocusNodes = {};
  final Map<int, GlobalKey> _itemCardKeys = {};

  bool _isHeaderExpanded = true;

  @override
  void dispose() {
    _notesController.dispose();
    for (final ctrl in _qtyControllers.values) {
      ctrl.dispose();
    }
    for (final node in _qtyFocusNodes.values) {
      node.dispose();
    }
    _qtyControllers.clear();
    _qtyFocusNodes.clear();
    _itemCardKeys.clear();
    super.dispose();
  }

  TextEditingController _qtyControllerFor(int productId, double currentQty) {
    final existing = _qtyControllers[productId];
    if (existing != null) return existing;
    final ctrl = TextEditingController(
      text: NumericMathBox.formatValueText(currentQty, decimalPlaces: 3),
    );
    _qtyControllers[productId] = ctrl;
    return ctrl;
  }

  FocusNode _qtyFocusNodeFor(int productId) {
    return _qtyFocusNodes.putIfAbsent(productId, () => FocusNode());
  }

  GlobalKey _cardKeyFor(int productId) {
    return _itemCardKeys.putIfAbsent(productId, () => GlobalKey());
  }

  void _pruneStaleControllers(List<WastageItem> items) {
    final activeIds = items.map((e) => e.productID).toSet();
    final staleIds =
        _qtyControllers.keys.where((id) => !activeIds.contains(id)).toList();
    for (final id in staleIds) {
      _qtyControllers.remove(id)?.dispose();
      _qtyFocusNodes.remove(id)?.dispose();
      _itemCardKeys.remove(id);
    }
  }

  void _focusNextQuantityBox(int currentIndex, List<WastageItem> items) {
    final nextIndex = currentIndex + 1;
    if (nextIndex >= items.length) {
      NumericMathBox.dismissKeyboard(context);
      return;
    }
    final nextProdId = items[nextIndex].productID;
    final nextFocus = _qtyFocusNodeFor(nextProdId);
    final nextKey = _cardKeyFor(nextProdId);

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

  bool _canSubmit(WastageProvider provider) {
    return !provider.isLoading &&
        provider.items.isNotEmpty &&
        provider.items.every((i) => i.quantity > 0);
  }

  String? _validationMessage(BuildContext context, WastageProvider provider) {
    if (provider.items.isEmpty) {
      return context.tr('wt_val_add_items');
    }
    if (provider.items.any((i) => i.quantity <= 0)) {
      return context.tr('wt_val_zero_qty');
    }
    return null;
  }

  Future<bool> _handlePickedProduct(
    WastageProvider provider,
    Map<String, dynamic> prod,
  ) async {
    final int pid =
        ((prod['ProductID'] ?? prod['product_id']) as num?)?.toInt() ?? 0;
    if (pid <= 0) return false;

    final double cost = (prod['PurchasePrice'] as num?)?.toDouble() ??
        (prod['AvgCostPrice'] as num?)?.toDouble() ??
        0.0;
    final double stockBefore =
        (prod['StockQuantity'] as num?)?.toDouble() ?? 0.0;
    provider.addProductDirectly(prod, cost, stockBefore: stockBefore);

    // تحديث نص حقل الكمية إذا كان الصنف موجوداً مسبقاً وزادت كميته
    final updatedQty = provider.quantityForProduct(pid);
    final ctrl = _qtyControllers[pid];
    if (ctrl != null) {
      ctrl.text = NumericMathBox.formatValueText(updatedQty, decimalPlaces: 3);
    }

    // تحديث التكلفة والرصيد الفعلي للمستودع بالخلفية وفق سياسة تسعير الهالك
    provider.apiService
        .getProductStockCost(pid, provider.selectedWarehouseId,
            module: 'Wastage')
        .then((res) {
      if (res.statusCode == 200) {
        final dynamic costVal = res.data['CostPrice'];
        final dynamic stockQty = res.data['StockQuantity'];
        if (costVal != null) {
          provider.updateCostPrice(pid, (costVal as num).toDouble());
        }
        if (stockQty != null) {
          provider.updateStockBefore(pid, (stockQty as num).toDouble());
        }
      }
    }).catchError((_) {});

    return true;
  }

  void _openWastageCatalogPage(WastageProvider provider) {
    Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => Consumer<WastageProvider>(
          builder: (ctx, liveProvider, _) => CatalogScannerPickerPage(
            title: ctx.tr('cat_picker_wt_title'),
            warehouseLabel:
                '${ctx.tr('cat_picker_wh_prefix')}${liveProvider.selectedWarehouseName}',
            searchMode: CatalogSearchMode.ingredients,
            warehouseId: liveProvider.selectedWarehouseId,
            includeManufactured: true,
            onlyPositiveStock: true,
            primaryColor: _primaryAmber,
            gradientColors: const [_primaryAmber, _accentAmber],
            allowedQuickAddTypes: const [0, 1, 2, 3],
            defaultQuickAddType: 1,
            cartCountLabel: ctx.tr('cat_picker_wt_cart_label'),
            returnButtonLabel: ctx.tr('cat_picker_wt_return_btn'),
            getQuantityInCart: liveProvider.quantityForProduct,
            getCartItemsCount: () => liveProvider.items.length,
            getCartSummarySubtitle: () =>
                '${ctx.tr('cat_picker_wt_total_cost')}${liveProvider.totalCost.toStringAsFixed(3)}',
            onProductPicked: (prod) => _handlePickedProduct(liveProvider, prod),
            onBarcodeFallback: (code) =>
                liveProvider.searchAndAddProductByBarcode(code),
            onQuickAddSuccess: (_) => liveProvider.loadWarehouseProducts(),
          ),
        ),
      ),
    );
  }

  Future<void> _handleSaveAndPrint(
    WastageProvider provider, {
    bool printReceipt = true,
  }) async {
    if (provider.items.isEmpty) {
      SnapMessageService.showWarning(
        context,
        context.tr('wt_empty_cart_error'),
      );
      return;
    }
    if (provider.items.any((i) => i.quantity <= 0)) {
      SnapMessageService.showWarning(
        context,
        context.tr('wt_qty_gt_zero_all'),
      );
      return;
    }

    final notes = _notesController.text.trim();

    // 1. Snapshot items before they are cleared on successful save
    final itemsSnapshot = provider.items
        .map((item) => {
              'ProductID': item.productID,
              'ProductName': item.productName,
              'Barcode': item.barcode,
              'UnitName': item.unitName,
              'Quantity': item.quantity,
              'CostPrice': item.costPrice,
              'TotalCost': item.totalCost,
            })
        .toList();

    // 2. Call Save API
    final syncVm = context.read<SyncViewModel>();
    final String? currentUsername =
        Provider.of<AuthProvider>(context, listen: false).username;
    final id = await provider.submitWastage(notes);

    if (id != null) {
      if (id == 0) {
        await syncVm.loadAllQueues();
      }
      final invoiceData = {
        'WastageID': id,
        'WastageDate': DateTime.now().toIso8601String(),
        'WarehouseName': provider.selectedWarehouseName,
        if (currentUsername != null && currentUsername.trim().isNotEmpty)
          'UserName': currentUsername.trim(),
        'TotalValue': itemsSnapshot.fold(
            0.0, (sum, i) => sum + (i['TotalCost'] as double)),
        'Notes': notes,
        'items': itemsSnapshot,
      };

      // 3. Print only when requested
      if (!mounted) return;
      if (printReceipt) {
        final printerService =
            Provider.of<PrinterService>(context, listen: false);
        final printSuccess =
            await printerService.printWastageReceipt(invoiceData);

        if (mounted) {
          final isVirtual = printerService.connectionType == 'None';
          final showWarning = !printSuccess && !isVirtual;

          if (showWarning) {
            SnapMessageService.showWarning(
              context,
              context
                  .tr('wt_save_success_print_failed')
                  .replaceAll('{id}', id.toString()),
            );
          } else {
            SnapMessageService.showSuccess(
              context,
              context
                  .tr('wt_save_success_printing')
                  .replaceAll('{id}', id.toString()),
            );
          }
          _notesController.clear();
          _pruneStaleControllers(provider.items);
        }
      } else {
        SnapMessageService.showSuccess(
          context,
          context.tr('wt_save_draft_success').replaceAll('{id}', id.toString()),
        );
        _notesController.clear();
        _pruneStaleControllers(provider.items);
      }
    } else {
      if (mounted) {
        SnapMessageService.showErrorMessage(
          context,
          provider.errorMessage ?? context.tr('wt_save_failed'),
          source: 'WastageScreen.Submit',
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final provider = Provider.of<WastageProvider>(context);
    final items = provider.items;
    _pruneStaleControllers(items);

    final isLocked = items.isNotEmpty;
    final canSubmit = _canSubmit(provider);
    final validationMsg = _validationMessage(context, provider);

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        elevation: 0,
        foregroundColor: Colors.white,
        centerTitle: false,
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [_primaryAmber, _accentAmber],
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
            ),
          ),
        ),
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              context.tr('wt_screen_title'),
              style: const TextStyle(
                  fontWeight: FontWeight.bold,
                  color: Colors.white,
                  fontSize: 16.5),
            ),
            Text(
              context
                  .tr('wt_appbar_subtitle')
                  .replaceAll('{wh}', provider.selectedWarehouseName)
                  .replaceAll('{count}', items.length.toString()),
              style: const TextStyle(fontSize: 11, color: Colors.white70),
            ),
          ],
        ),
        actions: [
          if (items.isNotEmpty && !provider.isLoading)
            Semantics(
              label: context.tr('wt_clear_tooltip'),
              button: true,
              child: IconButton(
                icon:
                    const Icon(Icons.delete_sweep_rounded, color: Colors.white),
                tooltip: context.tr('wt_clear_tooltip'),
                onPressed: () {
                  provider.clear();
                  _pruneStaleControllers(provider.items);
                },
              ),
            ),
          if (canSubmit)
            Semantics(
              label: context.tr('wt_save_print_btn'),
              button: true,
              child: IconButton(
                icon: SavePrintActionIcon(
                  isBusy: provider.isLoading,
                  badgeBgColor: _primaryAmber,
                ),
                tooltip: context.tr('wt_save_print_btn'),
                onPressed: provider.isLoading
                    ? null
                    : () => _handleSaveAndPrint(provider, printReceipt: true),
              ),
            ),
        ],
      ),
      floatingActionButton: !provider.isLoading
          ? Semantics(
              label: context.tr('wt_fab_label'),
              button: true,
              child: FloatingActionButton(
                onPressed: () => _openWastageCatalogPage(provider),
                backgroundColor: _primaryAmber,
                foregroundColor: Colors.white,
                tooltip: context.tr('wt_fab_tooltip'),
                child: const Icon(Icons.add_rounded, size: 30),
              ),
            )
          : null,
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 860),
          child: ListView(
            physics: const AlwaysScrollableScrollPhysics(),
            padding: const EdgeInsets.fromLTRB(12, 12, 12, 100),
            children: [
              // 1. بطاقة رأس المستند القابلة للطي
              _buildHeaderCard(context, provider, isLocked),
              const SizedBox(height: 10),

              if (provider.isLoading)
                const Padding(
                  padding: EdgeInsets.only(bottom: 10),
                  child: LinearProgressIndicator(color: _accentAmber),
                ),

              // 2. شريط التحقق الإرشادي
              if (validationMsg != null) ...[
                _buildValidationBanner(validationMsg),
                const SizedBox(height: 10),
              ],

              // 3. بطاقة ملخص القيمة الإجمالية
              _buildTotalSummaryCard(context, provider),
              const SizedBox(height: 10),

              // 4. عنوان قائمة الهوالك
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 4),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text(
                      context
                          .tr('wt_items_title')
                          .replaceAll('{count}', items.length.toString()),
                      style: const TextStyle(
                        fontWeight: FontWeight.bold,
                        fontSize: 15.5,
                        color: Color(0xFF0F172A),
                      ),
                    ),
                    Text(
                      context.tr('wt_enter_next_hint'),
                      style: TextStyle(
                        fontSize: 11,
                        color: Colors.grey.shade600,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 8),

              // 5. قائمة البطاقات أو الحالة الفارغة
              if (items.isEmpty)
                _buildEmptyCard(context)
              else
                ...List.generate(
                  items.length,
                  (index) => _buildWastageItemCard(
                    context,
                    provider,
                    items,
                    index,
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildHeaderCard(
    BuildContext context,
    WastageProvider provider,
    bool isLocked,
  ) {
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
            onTap: () => setState(() => _isHeaderExpanded = !_isHeaderExpanded),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 11),
              child: Row(
                children: [
                  Container(
                    padding: const EdgeInsets.all(7),
                    decoration: BoxDecoration(
                      color: const Color(0xFFFFFBEB),
                      borderRadius: BorderRadius.circular(10),
                    ),
                    child: const Icon(Icons.warehouse_rounded,
                        color: _primaryAmber, size: 20),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          '${context.tr('wt_warehouse_label')}: ${provider.selectedWarehouseName}',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            fontWeight: FontWeight.bold,
                            fontSize: 14,
                            color: Color(0xFF0F172A),
                          ),
                        ),
                        Text(
                          isLocked
                              ? context.tr('wt_header_locked_sub')
                              : context.tr('wt_header_unlocked_sub'),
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
                  DropdownButtonFormField<int>(
                    value: provider.warehouses.any((w) =>
                            (w['WarehouseID'] as num?)?.toInt() ==
                            provider.selectedWarehouseId)
                        ? provider.selectedWarehouseId
                        : null,
                    decoration: InputDecoration(
                      labelText: context.tr('wt_warehouse_label'),
                      prefixIcon: Icon(
                        isLocked
                            ? Icons.lock_outline_rounded
                            : Icons.store_rounded,
                        color:
                            isLocked ? const Color(0xFF94A3B8) : _primaryAmber,
                      ),
                      filled: true,
                      fillColor: isLocked
                          ? const Color(0xFFF1F5F9)
                          : const Color(0xFFF8FAFC),
                      isDense: true,
                      contentPadding: const EdgeInsets.symmetric(
                          horizontal: 10, vertical: 10),
                      border: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(12),
                        borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
                      ),
                      enabledBorder: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(12),
                        borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
                      ),
                    ),
                    items: provider.warehouses
                        .map((w) => DropdownMenuItem<int>(
                              value: (w['WarehouseID'] as num).toInt(),
                              child:
                                  Text((w['WarehouseName'] ?? '').toString()),
                            ))
                        .toList(),
                    onChanged: isLocked
                        ? null
                        : (id) {
                            if (id == null) return;
                            final wh = provider.warehouses.firstWhere(
                              (w) => (w['WarehouseID'] as num?)?.toInt() == id,
                              orElse: () => <String, dynamic>{},
                            );
                            provider.selectWarehouse(
                              id,
                              (wh['WarehouseName'] ?? '').toString(),
                            );
                          },
                  ),
                  const SizedBox(height: 10),
                  TextField(
                    controller: _notesController,
                    textAlign: TextAlign.right,
                    style: const TextStyle(color: Color(0xFF0F172A)),
                    decoration: InputDecoration(
                      hintText: context.tr('wt_notes_hint'),
                      hintStyle: const TextStyle(color: Color(0xFF94A3B8)),
                      prefixIcon: const Icon(Icons.note_alt_outlined,
                          color: _primaryAmber),
                      filled: true,
                      fillColor: const Color(0xFFF8FAFC),
                      isDense: true,
                      border: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(12),
                        borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
                      ),
                      enabledBorder: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(12),
                        borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
                      ),
                      focusedBorder: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(12),
                        borderSide:
                            const BorderSide(color: _accentAmber, width: 1.5),
                      ),
                      contentPadding: const EdgeInsets.symmetric(
                          horizontal: 10, vertical: 10),
                    ),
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
          const Icon(Icons.info_outline_rounded, color: _accentAmber, size: 19),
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

  Widget _buildTotalSummaryCard(
      BuildContext context, WastageProvider provider) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 11),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: const Color(0xFFE2E8F0)),
      ),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(
            context.tr('wt_total_wastage_value'),
            style: const TextStyle(
                fontSize: 14.5,
                fontWeight: FontWeight.bold,
                color: Color(0xFF0F172A)),
          ),
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 5),
            decoration: BoxDecoration(
              color: const Color(0xFFFFFBEB),
              borderRadius: BorderRadius.circular(10),
            ),
            child: Text(
              provider.totalCost.toStringAsFixed(3),
              style: const TextStyle(
                fontSize: 18,
                fontWeight: FontWeight.bold,
                color: _primaryAmber,
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildEmptyCard(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 34, horizontal: 18),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: const Color(0xFFE2E8F0)),
      ),
      child: Column(
        children: [
          const Icon(Icons.delete_outline_rounded,
              size: 50, color: Color(0xFFCBD5E1)),
          const SizedBox(height: 10),
          Text(
            context.tr('wt_cart_empty_hint'),
            textAlign: TextAlign.center,
            style: const TextStyle(
                color: Color(0xFF475569),
                fontSize: 14,
                fontWeight: FontWeight.w600),
          ),
          const SizedBox(height: 4),
          Text(
            context.tr('wt_empty_fab_hint'),
            textAlign: TextAlign.center,
            style: const TextStyle(color: Color(0xFF64748B), fontSize: 12),
          ),
        ],
      ),
    );
  }

  Widget _buildWastageItemCard(
    BuildContext context,
    WastageProvider provider,
    List<WastageItem> items,
    int index,
  ) {
    final item = items[index];
    final qtyCtrl = _qtyControllerFor(item.productID, item.quantity);
    final qtyFocus = _qtyFocusNodeFor(item.productID);
    final cardKey = _cardKeyFor(item.productID);
    final bool qtyInvalid = item.quantity <= 0;

    return Container(
      key: cardKey,
      margin: const EdgeInsets.only(bottom: 9),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(15),
        border: Border.all(
          color: qtyInvalid ? const Color(0xFFFCA5A5) : const Color(0xFFE2E8F0),
        ),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.04),
            blurRadius: 8,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: Padding(
        padding: const EdgeInsets.all(13.0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Product Name & Delete
            Row(
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        item.productName,
                        style: const TextStyle(
                          fontWeight: FontWeight.bold,
                          color: Color(0xFF0F172A),
                          fontSize: 15,
                        ),
                      ),
                      const SizedBox(height: 3),
                      Wrap(
                        spacing: 8,
                        runSpacing: 2,
                        children: [
                          if (item.barcode.isNotEmpty)
                            Text(
                              '${context.tr('wt_item_barcode')}${item.barcode}',
                              style: const TextStyle(
                                  color: Color(0xFF64748B), fontSize: 11.5),
                            ),
                          Text(
                            '${context.tr('wt_item_unit')}${item.unitName}',
                            style: const TextStyle(
                                color: Color(0xFF64748B), fontSize: 11.5),
                          ),
                          if (item.stockBefore > 0)
                            Text(
                              '${context.tr('wt_available_prefix')}${NumericMathBox.formatValueText(item.stockBefore, decimalPlaces: 3)}',
                              style: const TextStyle(
                                color: Color(0xFF0369A1),
                                fontSize: 11.5,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                        ],
                      ),
                    ],
                  ),
                ),
                Semantics(
                  label: context.tr('wt_delete_item'),
                  button: true,
                  child: IconButton(
                    icon: const Icon(Icons.delete_outline_rounded,
                        color: Color(0xFFE11D48)),
                    tooltip: context.tr('wt_delete_item'),
                    onPressed: () => provider.removeItem(item.productID),
                  ),
                ),
              ],
            ),
            if (qtyInvalid)
              Padding(
                padding: const EdgeInsets.only(top: 4),
                child: Text(
                  context.tr('wt_qty_gt_zero'),
                  style: const TextStyle(
                    fontSize: 11,
                    color: Color(0xFFDC2626),
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ),
            const SizedBox(height: 10),
            // Inputs Row: Quantity & Cost Price
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                // Quantity Input
                Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(context.tr('wt_quantity'),
                        style: const TextStyle(
                            color: Color(0xFF64748B), fontSize: 11)),
                    const SizedBox(height: 4),
                    Container(
                      padding: const EdgeInsets.symmetric(
                          horizontal: 4, vertical: 2),
                      decoration: BoxDecoration(
                        color: const Color(0xFFF8FAFC),
                        borderRadius: BorderRadius.circular(10),
                        border: Border.all(
                          color: qtyInvalid
                              ? const Color(0xFFEF4444)
                              : const Color(0xFFE2E8F0),
                        ),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          IconButton(
                            tooltip: context.tr('wt_decrease_qty'),
                            icon: const Icon(Icons.remove_rounded,
                                color: _primaryAmber, size: 18),
                            onPressed: () {
                              final nextQty = item.quantity - 1;
                              provider.updateQuantity(item.productID, nextQty,
                                  removeIfZero: true);
                              if (nextQty > 0) {
                                qtyCtrl.text = NumericMathBox.formatValueText(
                                    nextQty,
                                    decimalPlaces: 3);
                              }
                            },
                            constraints: const BoxConstraints(),
                            padding: const EdgeInsets.all(6),
                          ),
                          SizedBox(
                            width: 78,
                            height: 36,
                            child: NumericMathBox(
                              key: ValueKey('wt_qty_${item.productID}'),
                              controller: qtyCtrl,
                              focusNode: qtyFocus,
                              value: item.quantity,
                              decimalPlaces: 3,
                              minValue: 0,
                              selectAllOnFocus: true,
                              showMathToolbar: false,
                              showCalcBadge: false,
                              textInputAction: index < items.length - 1
                                  ? TextInputAction.next
                                  : TextInputAction.done,
                              style: const TextStyle(
                                  fontSize: 14,
                                  color: Color(0xFF0F172A),
                                  fontWeight: FontWeight.bold),
                              decoration: const InputDecoration(
                                contentPadding:
                                    EdgeInsets.symmetric(horizontal: 4),
                                border: InputBorder.none,
                              ),
                              onValueChanged: (qty) {
                                provider.updateQuantity(item.productID, qty);
                              },
                              onSubmitted: (qty) {
                                provider.updateQuantity(item.productID, qty);
                                _focusNextQuantityBox(index, items);
                              },
                            ),
                          ),
                          IconButton(
                            tooltip: context.tr('wt_increase_qty'),
                            icon: const Icon(Icons.add_rounded,
                                color: _primaryAmber, size: 18),
                            onPressed: () {
                              final nextQty = item.quantity + 1;
                              provider.updateQuantity(item.productID, nextQty);
                              qtyCtrl.text = NumericMathBox.formatValueText(
                                  nextQty,
                                  decimalPlaces: 3);
                            },
                            constraints: const BoxConstraints(),
                            padding: const EdgeInsets.all(6),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
                // Cost Price Input
                Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    Text(context.tr('wt_cost_price'),
                        style: const TextStyle(
                            color: Color(0xFF64748B), fontSize: 11)),
                    const SizedBox(height: 4),
                    SizedBox(
                      width: 102,
                      height: 40,
                      child: NumericMathBox(
                        key: ValueKey('wt_cost_${item.productID}'),
                        value: item.costPrice,
                        decimalPlaces: 3,
                        minValue: 0,
                        selectAllOnFocus: true,
                        showMathToolbar: false,
                        showCalcBadge: false,
                        style: const TextStyle(
                            fontSize: 14,
                            color: Color(0xFF0F172A),
                            fontWeight: FontWeight.bold),
                        decoration: InputDecoration(
                          filled: true,
                          fillColor: const Color(0xFFF8FAFC),
                          contentPadding:
                              const EdgeInsets.symmetric(horizontal: 8),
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
                          focusedBorder: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(10),
                            borderSide: const BorderSide(
                                color: _accentAmber, width: 1.5),
                          ),
                        ),
                        onValueChanged: (price) {
                          provider.updateCostPrice(item.productID, price);
                        },
                      ),
                    ),
                  ],
                ),
              ],
            ),
            const Divider(height: 18, color: Color(0xFFE2E8F0)),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(
                  context.tr('wt_total_cost'),
                  style: const TextStyle(
                    fontWeight: FontWeight.bold,
                    color: Color(0xFF475569),
                    fontSize: 13.5,
                  ),
                ),
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: const Color(0xFFFFFBEB),
                    borderRadius: BorderRadius.circular(10),
                  ),
                  child: Text(
                    item.totalCost.toStringAsFixed(3),
                    style: const TextStyle(
                      fontWeight: FontWeight.bold,
                      color: _primaryAmber,
                      fontSize: 15,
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
