import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../controls/numeric_math_box.dart';
import '../../controls/save_print_action_icon.dart';
import '../../core/localization/app_localizations.dart';
import '../../errors/snap_message_service.dart';
import '../../models/warehouse_transfer_model.dart';
import '../../providers/auth_provider.dart';
import '../../providers/shift_provider.dart';
import '../../services/printer_service.dart';
import '../../viewmodels/sync_viewmodel.dart';
import '../../viewmodels/warehouse_transfer_viewmodel.dart';
import '../../widgets/catalog_scanner_picker_page.dart';
import '../../widgets/product_entry_scanner.dart';

class WarehouseTransferScreen extends StatefulWidget {
  const WarehouseTransferScreen({super.key});

  @override
  State<WarehouseTransferScreen> createState() =>
      _WarehouseTransferScreenState();
}

class _WarehouseTransferScreenState extends State<WarehouseTransferScreen> {
  final TextEditingController _notesController = TextEditingController();
  final Map<int, FocusNode> _qtyFocusNodes = {};
  bool _pruneScheduled = false;

  bool _showGuideCard = false;
  bool _isHeaderExpanded = true;

  @override
  void initState() {
    super.initState();
    _notesController.text = context.read<WarehouseTransferViewModel>().notes;
  }

  @override
  void dispose() {
    _notesController.dispose();
    for (final fn in _qtyFocusNodes.values) {
      fn.dispose();
    }
    _qtyFocusNodes.clear();
    super.dispose();
  }

  FocusNode _focusNodeFor(int productId) {
    return _qtyFocusNodes.putIfAbsent(productId, () => FocusNode());
  }

  void _schedulePruneQtyFocusNodes(List<WarehouseTransferItem> items) {
    if (_pruneScheduled) return;
    _pruneScheduled = true;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _pruneScheduled = false;
      if (!mounted) return;
      final activeIds = items.map((e) => e.productID).toSet();
      for (final id in _qtyFocusNodes.keys
          .where((k) => !activeIds.contains(k))
          .toList()) {
        final node = _qtyFocusNodes[id];
        if (node != null && node.context == null && !node.hasFocus) {
          _qtyFocusNodes.remove(id)?.dispose();
        }
      }
    });
  }

  static String _formatQty(double val) {
    if ((val - val.roundToDouble()).abs() < 0.0001) {
      return val.toInt().toString();
    }
    return val
        .toStringAsFixed(3)
        .replaceFirst(RegExp(r'0+$'), '')
        .replaceFirst(RegExp(r'\.$'), '');
  }

  void _focusNextQuantityBox(WarehouseTransferViewModel vm, int currentIndex) {
    if (currentIndex + 1 >= vm.items.length) {
      NumericMathBox.dismissKeyboard(context);
      return;
    }
    final nextItem = vm.items[currentIndex + 1];
    final nextNode = _focusNodeFor(nextItem.productID);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      final cardCtx = nextNode.context;
      if (cardCtx != null) {
        Scrollable.ensureVisible(
          cardCtx,
          duration: const Duration(milliseconds: 220),
          alignment: 0.35,
        );
      }
      if (nextNode.canRequestFocus) {
        nextNode.requestFocus();
      }
    });
  }

  Future<void> _openCatalogPicker(WarehouseTransferViewModel vm) async {
    if (!vm.hasSourceWarehouse) {
      SnapMessageService.showWarning(
        context,
        context.tr('trf_select_from_first_warn'),
      );
      return;
    }
    await Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => Consumer<WarehouseTransferViewModel>(
          builder: (ctx, liveVm, _) => CatalogScannerPickerPage(
            title: ctx.tr('cat_picker_trf_title'),
            warehouseLabel:
                '${ctx.tr('cat_picker_trf_from_prefix')}${liveVm.fromWarehouseName.isEmpty ? '#${liveVm.fromWarehouseID}' : liveVm.fromWarehouseName}',
            searchMode: CatalogSearchMode.all,
            warehouseId: liveVm.fromWarehouseID,
            includeManufactured: true,
            onlyPositiveStock: true,
            useWarehouseStockFilter: liveVm.filterProductsByWarehouseStock,
            showProductTypeFilter: true,
            initialSelectedProductTypes: const {1, 2, 3},
            primaryColor: const Color(0xFF0F766E),
            gradientColors: const [Color(0xFF0F766E), Color(0xFF0D9488)],
            allowedQuickAddTypes: const [0, 1, 2, 3],
            defaultQuickAddType: 1,
            cartCountLabel: ctx.tr('cat_picker_trf_cart_label'),
            returnButtonLabel: ctx.tr('cat_picker_trf_return_btn'),
            getQuantityInCart: (pid) => liveVm.quantityInCartForProduct(pid),
            getCartItemsCount: () => liveVm.items.length,
            getCartSummarySubtitle: () =>
                '${ctx.tr('cat_picker_trf_total_cost')}${liveVm.totalCost.toStringAsFixed(2)}',
            onProductPicked: (prod) async {
              await liveVm.addProductDirectly(prod);
              return true;
            },
            onBarcodeFallback: (code) =>
                liveVm.searchAndAddProductByBarcode(code),
          ),
        ),
      ),
    );
    if (mounted) {
      setState(() {});
    }
  }

  Future<void> _handleSaveAndPrint(
    WarehouseTransferViewModel vm, {
    required bool shouldPrint,
  }) async {
    vm.setNotes(_notesController.text);
    final shiftProvider = context.read<ShiftProvider>();
    final int? activeShiftId = (shiftProvider.isShiftOpen &&
            shiftProvider.shiftId != null &&
            shiftProvider.shiftId! > 0)
        ? shiftProvider.shiftId
        : null;
    if (activeShiftId == null && (vm.shiftID == null || vm.shiftID! <= 0)) {
      SnapMessageService.showWarning(
        context,
        context.tr('trf_no_shift_warn'),
      );
      return;
    }

    final syncVm = context.read<SyncViewModel>();
    final printer = context.read<PrinterService>();
    final bool wasEditingExisting = vm.transferID > 0;
    final preSavePayload = vm.buildPrintPayload();
    final savedId = await vm.saveTransfer(
      postImmediately: false,
      shiftId: activeShiftId,
    );
    if (!mounted) return;
    if (savedId != null) {
      FocusManager.instance.primaryFocus?.unfocus();
      _schedulePruneQtyFocusNodes(vm.items);
      final bool wasOffline = savedId == 0 && vm.lastSaveWasOffline;
      if (wasOffline) {
        await syncVm.loadAllQueues();
      }

      bool printFailed = false;
      if (shouldPrint) {
        if (!mounted) return;
        final printPayload = wasOffline
            ? (Map<String, dynamic>.from(preSavePayload)
              ..['is_offline_unapproved'] = true)
            : vm.buildPrintPayload();
        final ok = await printer.printWarehouseTransfer(printPayload);
        if (!mounted) return;
        final isVirtual = printer.connectionType == 'None';
        if (!ok && !isVirtual) {
          printFailed = true;
        }
      }

      if (!mounted) return;
      if (printFailed) {
        SnapMessageService.showWarning(
          context,
          wasOffline
              ? context.tr('trf_saved_offline_print_fail')
              : context.tr('trf_saved_print_fail'),
        );
      } else {
        SnapMessageService.showSuccess(
          context,
          wasOffline
              ? context.tr('trf_saved_offline_success')
              : context.tr('trf_saved_success'),
        );
      }

      if (!wasOffline && !wasEditingExisting) {
        await vm.startNewTransfer();
      }
      if (!mounted) return;
      Navigator.of(context).pushReplacement(
        PageRouteBuilder<void>(
          pageBuilder: (_, __, ___) => const WarehouseTransferScreen(),
          transitionDuration: Duration.zero,
          reverseTransitionDuration: Duration.zero,
        ),
      );
    } else if (vm.errorMessage != null) {
      SnapMessageService.showErrorMessage(context, vm.errorMessage!);
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthProvider>();
    final vm = context.watch<WarehouseTransferViewModel>();

    final bool canEditDoc = vm.isEditable &&
        (auth.isAdmin ||
            (vm.transferID == 0
                ? auth.canAddWarehouseTransfer
                : auth.canEditWarehouseTransfer));
    final bool canPrintDoc = auth.isAdmin || auth.canPrintWarehouseTransfer;
    final String displayNo =
        vm.transferNumber.isNotEmpty ? vm.transferNumber : '#${vm.transferID}';
    final bool canOpenCatalog = canEditDoc && vm.hasSourceWarehouse;
    final String? validationKey = canEditDoc ? vm.validationMessageKey : null;
    final String? validationMsg =
        validationKey != null ? context.tr(validationKey) : null;

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        title: Text(
          vm.transferID > 0
              ? '${context.tr('trf_edit')} ($displayNo)'
              : context.tr('trf_new'),
          style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 17),
        ),
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [Color(0xFF0F766E), Color(0xFF0D9488)],
              begin: Alignment.topRight,
              end: Alignment.bottomLeft,
            ),
          ),
        ),
        foregroundColor: Colors.white,
        elevation: 0,
        actions: [
          IconButton(
            icon: Icon(
              _showGuideCard ? Icons.info : Icons.info_outline,
              color: Colors.amberAccent,
            ),
            tooltip: context.tr('trf_guide_tooltip'),
            onPressed: () => setState(() => _showGuideCard = !_showGuideCard),
          ),
          if (canEditDoc && vm.canSave)
            Semantics(
              label: canPrintDoc
                  ? context.tr('trf_save_print')
                  : (vm.transferID > 0
                      ? context.tr('trf_save_changes')
                      : context.tr('trf_save_draft')),
              button: true,
              child: IconButton(
                icon: canPrintDoc
                    ? SavePrintActionIcon(
                        isBusy: vm.isSaving,
                        badgeBgColor: const Color(0xFF0F766E),
                      )
                    : (vm.isSaving
                        ? const SizedBox(
                            width: 18,
                            height: 18,
                            child: CircularProgressIndicator(
                              strokeWidth: 2,
                              color: Colors.white,
                            ),
                          )
                        : const Icon(Icons.save_rounded)),
                tooltip: canPrintDoc
                    ? context.tr('trf_save_print')
                    : (vm.transferID > 0
                        ? context.tr('trf_save_changes')
                        : context.tr('trf_save_draft')),
                onPressed: vm.isSaving
                    ? null
                    : () => _handleSaveAndPrint(vm, shouldPrint: canPrintDoc),
              ),
            ),
        ],
      ),
      floatingActionButton: canOpenCatalog
          ? FloatingActionButton(
              heroTag: 'trf_add_items_fab',
              onPressed: vm.isSaving ? null : () => _openCatalogPicker(vm),
              backgroundColor: const Color(0xFF0F766E),
              foregroundColor: Colors.white,
              tooltip: context.tr('trf_fab_add_tooltip'),
              child: const Icon(Icons.add_rounded, size: 30),
            )
          : null,
      body: Column(
        children: [
          // Main Scrollable Workspace (Header + Transfer Cart maximized)
          Expanded(
            child: ListView(
              physics: const AlwaysScrollableScrollPhysics(),
              padding: EdgeInsets.fromLTRB(
                12,
                10,
                12,
                canOpenCatalog ? 84 : 18,
              ),
              children: [
                // 1. Compact Collapsible Warehouses & Notes Card
                Container(
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(14),
                    border: Border.all(
                      color: !vm.hasValidWarehouses && canEditDoc
                          ? const Color(0xFFFCD34D)
                          : const Color(0xFFE2E8F0),
                    ),
                  ),
                  child: Column(
                    children: [
                      Row(
                        children: [
                          InkWell(
                            onTap: canEditDoc
                                ? () async {
                                    final picked = await showDatePicker(
                                      context: context,
                                      initialDate: vm.transferDate,
                                      firstDate: DateTime(2020),
                                      lastDate: DateTime(2100),
                                    );
                                    if (picked != null) {
                                      vm.setTransferDate(picked);
                                    }
                                  }
                                : null,
                            child: Row(
                              children: [
                                const Icon(Icons.calendar_today,
                                    size: 15, color: Color(0xFF0F766E)),
                                const SizedBox(width: 6),
                                Text(
                                  vm.transferDate
                                      .toIso8601String()
                                      .split('T')
                                      .first,
                                  style: const TextStyle(
                                      fontWeight: FontWeight.bold,
                                      fontSize: 13),
                                ),
                              ],
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: !_isHeaderExpanded
                                ? Text(
                                    context
                                        .tr('trf_route_summary')
                                        .replaceAll(
                                            '{from}',
                                            vm.fromWarehouseName.isEmpty
                                                ? '؟'
                                                : vm.fromWarehouseName)
                                        .replaceAll(
                                            '{to}',
                                            vm.toWarehouseName.isEmpty
                                                ? '؟'
                                                : vm.toWarehouseName),
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      fontSize: 12,
                                      fontWeight: FontWeight.w600,
                                      color: Color(0xFF0F766E),
                                    ),
                                  )
                                : const SizedBox.shrink(),
                          ),
                          Container(
                            padding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 3),
                            decoration: BoxDecoration(
                              color: vm.isPosted
                                  ? const Color(0xFFD1FAE5)
                                  : const Color(0xFFFEF3C7),
                              borderRadius: BorderRadius.circular(20),
                            ),
                            child: Text(
                              vm.isPosted
                                  ? context.tr('trf_posted')
                                  : context.tr('trf_draft'),
                              style: TextStyle(
                                fontWeight: FontWeight.bold,
                                fontSize: 11.5,
                                color: vm.isPosted
                                    ? const Color(0xFF065F46)
                                    : const Color(0xFF92400E),
                              ),
                            ),
                          ),
                          const SizedBox(width: 4),
                          IconButton(
                            visualDensity: VisualDensity.compact,
                            tooltip: _isHeaderExpanded
                                ? context.tr('trf_collapse_header')
                                : context.tr('trf_expand_header'),
                            icon: Icon(
                              _isHeaderExpanded
                                  ? Icons.expand_less_rounded
                                  : Icons.expand_more_rounded,
                              color: const Color(0xFF64748B),
                            ),
                            onPressed: () => setState(
                                () => _isHeaderExpanded = !_isHeaderExpanded),
                          ),
                        ],
                      ),
                      if (_isHeaderExpanded) ...[
                        const SizedBox(height: 8),
                        DropdownButtonFormField<int>(
                          isExpanded: true,
                          value: vm.warehouses.any((w) =>
                                  (w['WarehouseID'] as num?)?.toInt() ==
                                  vm.fromWarehouseID)
                              ? vm.fromWarehouseID
                              : null,
                          hint: Text(context.tr('trf_from_warehouse')),
                          decoration: InputDecoration(
                            hintText: context.tr('trf_from_warehouse'),
                            prefixIcon: const Icon(Icons.outbox_rounded,
                                color: Color(0xFFB45309), size: 20),
                            contentPadding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 8),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(12)),
                            enabledBorder: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide: BorderSide(
                                color: !vm.hasSourceWarehouse && canEditDoc
                                    ? const Color(0xFFF59E0B)
                                    : const Color(0xFFCBD5E1),
                              ),
                            ),
                            isDense: true,
                          ),
                          items: vm.warehouses
                              .map((w) => DropdownMenuItem<int>(
                                    value: (w['WarehouseID'] as num).toInt(),
                                    child: Text(
                                        (w['WarehouseName'] ?? '').toString()),
                                  ))
                              .toList(),
                          onChanged: canEditDoc
                              ? (val) => vm.setFromWarehouse(val)
                              : null,
                        ),
                        const SizedBox(height: 8),
                        DropdownButtonFormField<int>(
                          isExpanded: true,
                          value: vm.warehouses.any((w) =>
                                  (w['WarehouseID'] as num?)?.toInt() ==
                                      vm.toWarehouseID &&
                                  (w['WarehouseID'] as num?)?.toInt() !=
                                      vm.fromWarehouseID)
                              ? vm.toWarehouseID
                              : null,
                          hint: Text(context.tr('trf_to_warehouse')),
                          decoration: InputDecoration(
                            hintText: context.tr('trf_to_warehouse'),
                            prefixIcon: const Icon(Icons.move_to_inbox_rounded,
                                color: Color(0xFF0F766E), size: 20),
                            contentPadding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 8),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(12)),
                            enabledBorder: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(12),
                              borderSide: BorderSide(
                                color: !vm.hasValidWarehouses &&
                                        vm.hasSourceWarehouse &&
                                        canEditDoc
                                    ? const Color(0xFFF59E0B)
                                    : const Color(0xFFCBD5E1),
                              ),
                            ),
                            isDense: true,
                          ),
                          items: vm.warehouses
                              .where((w) =>
                                  (w['WarehouseID'] as num?)?.toInt() !=
                                  vm.fromWarehouseID)
                              .map((w) => DropdownMenuItem<int>(
                                    value: (w['WarehouseID'] as num).toInt(),
                                    child: Text(
                                        (w['WarehouseName'] ?? '').toString()),
                                  ))
                              .toList(),
                          onChanged: canEditDoc
                              ? (val) => vm.setToWarehouse(val)
                              : null,
                        ),
                        const SizedBox(height: 8),
                        TextField(
                          controller: _notesController,
                          enabled: canEditDoc,
                          onChanged: vm.setNotes,
                          decoration: InputDecoration(
                            hintText: context.tr('trf_notes'),
                            prefixIcon: const Icon(Icons.notes_rounded, size: 20),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(12)),
                            contentPadding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 8),
                            isDense: true,
                          ),
                        ),
                      ],
                    ],
                  ),
                ),

                // 2. Collapsible Floating Manufacturing Guide Card
                if (_showGuideCard) ...[
                  const SizedBox(height: 10),
                  Container(
                    padding: const EdgeInsets.all(12),
                    decoration: BoxDecoration(
                      color: const Color(0xFFFFFBEB),
                      borderRadius: BorderRadius.circular(14),
                      border: Border.all(color: const Color(0xFFFDE68A)),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Expanded(
                              child: Text(
                                context.tr('trf_guide_title'),
                                style: const TextStyle(
                                  fontWeight: FontWeight.bold,
                                  fontSize: 13,
                                  color: Color(0xFF92400E),
                                ),
                              ),
                            ),
                            InkWell(
                              onTap: () =>
                                  setState(() => _showGuideCard = false),
                              child: const Icon(Icons.close,
                                  size: 18, color: Color(0xFF92400E)),
                            ),
                          ],
                        ),
                        const SizedBox(height: 6),
                        Text(
                          context.tr('trf_guide_body'),
                          style: const TextStyle(
                            fontSize: 12,
                            color: Color(0xFF78350F),
                            height: 1.45,
                          ),
                        ),
                      ],
                    ),
                  ),
                ],

                // 3. Validation Helper Banner
                if (validationMsg != null) ...[
                  const SizedBox(height: 8),
                  Container(
                    padding:
                        const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                    decoration: BoxDecoration(
                      color: const Color(0xFFFFFBEB),
                      borderRadius: BorderRadius.circular(10),
                      border: Border.all(color: const Color(0xFFFDE68A)),
                    ),
                    child: Row(
                      children: [
                        const Icon(Icons.info_outline_rounded,
                            color: Color(0xFFD97706), size: 18),
                        const SizedBox(width: 8),
                        Expanded(
                          child: Text(
                            validationMsg,
                            style: const TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.w600,
                              color: Color(0xFF92400E),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ],

                const SizedBox(height: 10),
                // 4. Cart Summary Header
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Flexible(
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Flexible(
                            child: Text(
                              context
                                  .tr('trf_cart_title')
                                  .replaceAll('{count}', '${vm.items.length}'),
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(
                                  fontWeight: FontWeight.bold, fontSize: 15.5),
                            ),
                          ),
                          if (vm.items.isNotEmpty) ...[
                            const SizedBox(width: 8),
                            Container(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 8, vertical: 2),
                              decoration: BoxDecoration(
                                color: const Color(0xFFE0F2FE),
                                borderRadius: BorderRadius.circular(10),
                              ),
                              child: Text(
                                context
                                    .tr('trf_cart_qty_badge')
                                    .replaceAll('{qty}', _formatQty(vm.totalQty)),
                                style: const TextStyle(
                                  fontSize: 11.5,
                                  fontWeight: FontWeight.bold,
                                  color: Color(0xFF0369A1),
                                ),
                              ),
                            ),
                          ],
                        ],
                      ),
                    ),
                    const SizedBox(width: 8),
                    Flexible(
                      child: Text(
                        '${context.tr('trf_total_cost')}: ${vm.totalCost.toStringAsFixed(2)}',
                        textAlign: TextAlign.end,
                        overflow: TextOverflow.ellipsis,
                        style: const TextStyle(
                          fontWeight: FontWeight.bold,
                          fontSize: 14.5,
                          color: Color(0xFF0F766E),
                        ),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 8),

                // 5. Cart Items List or Empty Prompt
                if (vm.items.isEmpty)
                  Container(
                    padding: const EdgeInsets.symmetric(
                        horizontal: 20, vertical: 34),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(14),
                      border: Border.all(color: const Color(0xFFE2E8F0)),
                    ),
                    child: Column(
                      children: [
                        Icon(Icons.shopping_cart_outlined,
                            size: 52, color: Colors.grey.shade400),
                        const SizedBox(height: 10),
                        Text(
                          context.tr('trf_cart_empty_title'),
                          style: const TextStyle(
                            fontSize: 15,
                            fontWeight: FontWeight.bold,
                            color: Color(0xFF334155),
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          canOpenCatalog
                              ? context.tr('trf_cart_empty_with_wh')
                              : context.tr('trf_cart_empty_no_wh'),
                          textAlign: TextAlign.center,
                          style: TextStyle(
                            fontSize: 12.5,
                            color: Colors.grey.shade600,
                          ),
                        ),
                      ],
                    ),
                  )
                else
                  ...List.generate(vm.items.length, (index) {
                    final item = vm.items[index];
                    final bool qtyInvalid = item.quantity <= 0;
                    final focusNode = _focusNodeFor(item.productID);

                    return Card(
                      key: ObjectKey(item),
                      elevation: 0,
                      margin: const EdgeInsets.only(bottom: 8),
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(14),
                        side: BorderSide(
                          color: qtyInvalid
                              ? const Color(0xFFFCA5A5)
                              : const Color(0xFFE2E8F0),
                          width: qtyInvalid ? 1.3 : 1,
                        ),
                      ),
                      child: Padding(
                        padding: const EdgeInsets.all(11),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            // 1. Top Row: Product Name + Code + Available Stock underneath, Delete Icon at Top-Left (RTL End)
                            Row(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        item.productName,
                                        style: const TextStyle(
                                          fontWeight: FontWeight.bold,
                                          fontSize: 14.5,
                                          color: Color(0xFF0F172A),
                                        ),
                                      ),
                                      if (item.barcode.isNotEmpty) ...[
                                        const SizedBox(height: 3),
                                        Text(
                                          '#${item.barcode}',
                                          style: const TextStyle(
                                            fontSize: 11.5,
                                            color: Color(0xFF64748B),
                                            fontWeight: FontWeight.w600,
                                          ),
                                        ),
                                      ],
                                      const SizedBox(height: 3),
                                      Text(
                                        '${context.tr('trf_available_stock')}: ${_formatQty(item.availableQtyInFromWarehouse)} ${item.unitName}',
                                        style: const TextStyle(
                                          fontSize: 11.5,
                                          color: Color(0xFF0369A1),
                                          fontWeight: FontWeight.w600,
                                        ),
                                      ),
                                      if (item.wasExploded)
                                        Padding(
                                          padding:
                                              const EdgeInsets.only(top: 3),
                                          child: Text(
                                            context.tr('trf_auto_exploded'),
                                            style: const TextStyle(
                                              fontSize: 11,
                                              color: Colors.deepOrange,
                                              fontWeight: FontWeight.w600,
                                            ),
                                          ),
                                        ),
                                    ],
                                  ),
                                ),
                                if (canEditDoc)
                                  Tooltip(
                                    message: context.tr('trf_delete_item'),
                                    child: Semantics(
                                      label: context.tr('trf_delete_item'),
                                      button: true,
                                      child: InkWell(
                                        onTap: () {
                                          final currentIdx =
                                              vm.items.indexOf(item);
                                          if (currentIdx != -1) {
                                            vm.removeItem(currentIdx);
                                            _schedulePruneQtyFocusNodes(
                                                vm.items);
                                          }
                                        },
                                        borderRadius: BorderRadius.circular(8),
                                        child: const Padding(
                                          padding: EdgeInsets.all(4),
                                          child: Icon(
                                            Icons.delete_outline_rounded,
                                            color: Colors.redAccent,
                                            size: 21,
                                          ),
                                        ),
                                      ),
                                    ),
                                  ),
                              ],
                            ),

                            const SizedBox(height: 8),

                            // 2. Separate Fixed-Alignment Quantity Row (never shifts regardless of text sizes)
                            Row(
                              children: [
                                Expanded(
                                  child: Text(
                                    item.unitName.isNotEmpty
                                        ? context
                                            .tr('trf_qty_with_unit')
                                            .replaceAll(
                                                '{unit}', item.unitName)
                                        : context.tr('trf_qty_label'),
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      fontSize: 12.5,
                                      fontWeight: FontWeight.w600,
                                      color: Color(0xFF475569),
                                    ),
                                  ),
                                ),
                                const SizedBox(width: 10),
                                SizedBox(
                                  width: 132,
                                  child: _TransferQuantityEditor(
                                    key: ValueKey(
                                        'trf_qty_${item.productID}_${identityHashCode(item)}'),
                                    initialQuantity: item.quantity,
                                    enabled: canEditDoc,
                                    qtyInvalid: qtyInvalid,
                                    focusNode: focusNode,
                                    textInputAction: index < vm.items.length - 1
                                        ? TextInputAction.next
                                        : TextInputAction.done,
                                    onChanged: (q) {
                                      final currentIdx = vm.items.indexOf(item);
                                      if (currentIdx != -1) {
                                        vm.updateItemQty(currentIdx, q);
                                      }
                                    },
                                    onSubmitted: (q) {
                                      final currentIdx = vm.items.indexOf(item);
                                      if (currentIdx != -1) {
                                        vm.updateItemQty(currentIdx, q);
                                        _focusNextQuantityBox(vm, currentIdx);
                                      }
                                    },
                                  ),
                                ),
                              ],
                            ),

                            if (qtyInvalid)
                              Padding(
                                padding: const EdgeInsets.only(top: 4),
                                child: Text(
                                  context.tr('trf_qty_gt_zero'),
                                  style: const TextStyle(
                                    fontSize: 10.5,
                                    color: Color(0xFFDC2626),
                                    fontWeight: FontWeight.w600,
                                  ),
                                ),
                              ),

                            const Divider(height: 14, color: Color(0xFFF1F5F9)),

                            // 3. Bottom Total Cost Row
                            Row(
                              mainAxisAlignment: MainAxisAlignment.spaceBetween,
                              children: [
                                Flexible(
                                  child: Text(
                                    '${context.tr('trf_unit_cost')}: ${item.unitCost.toStringAsFixed(3)}',
                                    maxLines: 1,
                                    overflow: TextOverflow.ellipsis,
                                    style: const TextStyle(
                                      fontSize: 11.5,
                                      color: Color(0xFF64748B),
                                    ),
                                  ),
                                ),
                                const SizedBox(width: 8),
                                Flexible(
                                  child: Container(
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 10, vertical: 4),
                                    decoration: BoxDecoration(
                                      color: const Color(0xFFF0FDFA),
                                      borderRadius: BorderRadius.circular(8),
                                    ),
                                    child: Text(
                                      '${context.tr('trf_total_cost')}: ${item.totalCost.toStringAsFixed(3)}',
                                      maxLines: 1,
                                      overflow: TextOverflow.ellipsis,
                                      style: const TextStyle(
                                        fontWeight: FontWeight.bold,
                                        fontSize: 13.5,
                                        color: Color(0xFF0F766E),
                                      ),
                                    ),
                                  ),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ),
                    );
                  }),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _TransferQuantityEditor extends StatefulWidget {
  final double initialQuantity;
  final bool enabled;
  final bool qtyInvalid;
  final FocusNode focusNode;
  final TextInputAction textInputAction;
  final ValueChanged<double> onChanged;
  final ValueChanged<double> onSubmitted;

  const _TransferQuantityEditor({
    super.key,
    required this.initialQuantity,
    required this.enabled,
    required this.qtyInvalid,
    required this.focusNode,
    required this.textInputAction,
    required this.onChanged,
    required this.onSubmitted,
  });

  @override
  State<_TransferQuantityEditor> createState() =>
      _TransferQuantityEditorState();
}

class _TransferQuantityEditorState extends State<_TransferQuantityEditor> {
  late final TextEditingController _controller;

  @override
  void initState() {
    super.initState();
    _controller = TextEditingController(
      text: _WarehouseTransferScreenState._formatQty(widget.initialQuantity),
    );
  }

  @override
  void didUpdateWidget(covariant _TransferQuantityEditor oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (!widget.focusNode.hasFocus &&
        (oldWidget.initialQuantity - widget.initialQuantity).abs() > 0.0001) {
      final parsed =
          NumericMathBox.tryEvaluateExpression(_controller.text.trim());
      if (parsed == null || (parsed - widget.initialQuantity).abs() > 0.0001) {
        _controller.text =
            _WarehouseTransferScreenState._formatQty(widget.initialQuantity);
      }
    }
  }

  @override
  void dispose() {
    super.dispose();
    _controller.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return NumericMathBox(
      controller: _controller,
      focusNode: widget.focusNode,
      enabled: widget.enabled,
      decimalPlaces: 3,
      minValue: 0,
      selectAllOnFocus: true,
      showMathToolbar: false,
      showCalcBadge: false,
      textAlign: TextAlign.center,
      textInputAction: widget.textInputAction,
      decoration: InputDecoration(
        isDense: true,
        filled: true,
        fillColor: const Color(0xFFF8FAFC),
        contentPadding: const EdgeInsets.symmetric(horizontal: 8, vertical: 8),
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(10),
          borderSide: BorderSide(
            color: widget.qtyInvalid
                ? const Color(0xFFEF4444)
                : const Color(0xFFCBD5E1),
          ),
        ),
      ),
      onValueChanged: widget.onChanged,
      onSubmitted: widget.onSubmitted,
    );
  }
}

