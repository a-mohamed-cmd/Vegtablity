import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../core/localization/app_localizations.dart';
import '../../errors/snap_message_service.dart';
import '../../providers/auth_provider.dart';
import '../../providers/shift_provider.dart';
import '../../services/printer_service.dart';
import '../../viewmodels/warehouse_transfer_viewmodel.dart';
import '../../widgets/product_entry_scanner.dart';

class WarehouseTransferScreen extends StatefulWidget {
  const WarehouseTransferScreen({super.key});

  @override
  State<WarehouseTransferScreen> createState() =>
      _WarehouseTransferScreenState();
}

class _WarehouseTransferScreenState extends State<WarehouseTransferScreen> {
  final TextEditingController _notesController = TextEditingController();

  @override
  void initState() {
    super.initState();
    _notesController.text = context.read<WarehouseTransferViewModel>().notes;
  }

  @override
  void dispose() {
    _notesController.dispose();
    super.dispose();
  }

  Future<void> _handleSave(
    WarehouseTransferViewModel vm, {
    required bool postImmediately,
  }) async {
    vm.setNotes(_notesController.text);
    final shiftProvider = context.read<ShiftProvider>();
    final int? activeShiftId =
        (shiftProvider.isShiftOpen && shiftProvider.shiftId != null && shiftProvider.shiftId! > 0)
            ? shiftProvider.shiftId
            : null;
    final savedId = await vm.saveTransfer(
      postImmediately: postImmediately,
      shiftId: activeShiftId,
    );
    if (!mounted) return;
    if (savedId != null) {
      SnapMessageService.showSuccess(
        context,
        postImmediately
            ? 'تم حفظ وترحيل سند التحويل المخزني بنجاح.'
            : 'تم حفظ سند التحويل كمسودة بنجاح.',
      );
    } else if (vm.errorMessage != null) {
      SnapMessageService.showErrorMessage(context, vm.errorMessage!);
    }
  }

  Future<void> _handlePost(WarehouseTransferViewModel vm) async {
    final ok = await vm.postCurrentTransfer();
    if (!mounted) return;
    if (ok) {
      SnapMessageService.showSuccess(context, 'تم ترحيل سند التحويل بنجاح.');
    } else if (vm.errorMessage != null) {
      SnapMessageService.showErrorMessage(context, vm.errorMessage!);
    }
  }

  Future<void> _handleUnpost(WarehouseTransferViewModel vm) async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(context.tr('trf_unpost')),
        content: const Text(
            'هل أنت متأكد من فك ترحيل السند وعكس الأثر المخزني والمحاسبي؟'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: const Text('إلغاء'),
          ),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: Colors.orange),
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(context.tr('trf_unpost')),
          ),
        ],
      ),
    );
    if (confirm != true) return;

    final ok = await vm.unpostCurrentTransfer();
    if (!mounted) return;
    if (ok) {
      SnapMessageService.showSuccess(context, 'تم فك ترحيل السند بنجاح.');
    } else if (vm.errorMessage != null) {
      SnapMessageService.showErrorMessage(context, vm.errorMessage!);
    }
  }

  Future<void> _handleDelete(WarehouseTransferViewModel vm) async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(context.tr('trf_delete')),
        content: const Text('هل تريد حذف مسودة سند التحويل نهائياً؟'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: const Text('إلغاء'),
          ),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: Colors.red),
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(context.tr('trf_delete')),
          ),
        ],
      ),
    );
    if (confirm != true) return;

    final ok = await vm.deleteCurrentTransfer();
    if (!mounted) return;
    if (ok) {
      SnapMessageService.showSuccess(context, 'تم حذف المسودة بنجاح.');
      Navigator.pop(context, true);
    } else if (vm.errorMessage != null) {
      SnapMessageService.showErrorMessage(context, vm.errorMessage!);
    }
  }

  Future<void> _handlePrint(WarehouseTransferViewModel vm) async {
    final printer = context.read<PrinterService>();
    final ok = await printer.printWarehouseTransfer(vm.buildPrintPayload());
    if (!mounted) return;
    if (ok) {
      SnapMessageService.showSuccess(context, 'تم إرسال السند للطابعة بنجاح.');
    } else {
      SnapMessageService.showWarning(
          context, 'تعذر طباعة السند، يرجى التحقق من إعدادات الطابعة.');
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthProvider>();
    final vm = context.watch<WarehouseTransferViewModel>();

    final bool canEditDoc = vm.isEditable &&
        (vm.transferID == 0
            ? auth.canAddWarehouseTransfer
            : auth.canEditWarehouseTransfer);

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        title: Text(
          vm.transferID > 0
              ? '${context.tr('trf_edit')} (${vm.transferNumber})'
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
          if (vm.transferID > 0 && auth.canPrintWarehouseTransfer)
            IconButton(
              icon: const Icon(Icons.print_rounded),
              tooltip: context.tr('trf_print'),
              onPressed: vm.isSaving ? null : () => _handlePrint(vm),
            ),
          if (vm.transferID > 0 && !vm.isPosted && auth.canDeleteWarehouseTransfer)
            IconButton(
              icon: const Icon(Icons.delete_outline),
              tooltip: context.tr('trf_delete'),
              onPressed: vm.isSaving ? null : () => _handleDelete(vm),
            ),
        ],
      ),
      body: Column(
        children: [
          Expanded(
            child: SingleChildScrollView(
              padding: const EdgeInsets.all(14),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  // Header Warehouses & Status Card
                  Container(
                    padding: const EdgeInsets.all(14),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(16),
                      border: Border.all(color: const Color(0xFFE2E8F0)),
                    ),
                    child: Column(
                      children: [
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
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
                                      size: 16, color: Color(0xFF0F766E)),
                                  const SizedBox(width: 6),
                                  Text(
                                    vm.transferDate
                                        .toIso8601String()
                                        .split('T')
                                        .first,
                                    style: const TextStyle(
                                        fontWeight: FontWeight.bold),
                                  ),
                                ],
                              ),
                            ),
                            Container(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 12, vertical: 4),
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
                                  fontSize: 12,
                                  color: vm.isPosted
                                      ? const Color(0xFF065F46)
                                      : const Color(0xFF92400E),
                                ),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 12),
                        DropdownButtonFormField<int>(
                          value: vm.warehouses.any((w) =>
                                  (w['WarehouseID'] as num?)?.toInt() ==
                                  vm.fromWarehouseID)
                              ? vm.fromWarehouseID
                              : null,
                          decoration: InputDecoration(
                            labelText: context.tr('trf_from_warehouse'),
                            prefixIcon: const Icon(Icons.outbox_rounded,
                                color: Color(0xFFB45309)),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(12)),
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
                        const SizedBox(height: 10),
                        DropdownButtonFormField<int>(
                          value: vm.warehouses.any((w) =>
                                  (w['WarehouseID'] as num?)?.toInt() ==
                                      vm.toWarehouseID &&
                                  (w['WarehouseID'] as num?)?.toInt() !=
                                      vm.fromWarehouseID)
                              ? vm.toWarehouseID
                              : null,
                          decoration: InputDecoration(
                            labelText: context.tr('trf_to_warehouse'),
                            prefixIcon: const Icon(Icons.move_to_inbox_rounded,
                                color: Color(0xFF0F766E)),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(12)),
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
                        const SizedBox(height: 10),
                        TextField(
                          controller: _notesController,
                          enabled: canEditDoc,
                          decoration: InputDecoration(
                            labelText: context.tr('trf_notes'),
                            prefixIcon: const Icon(Icons.notes_rounded),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(12)),
                            isDense: true,
                          ),
                        ),
                      ],
                    ),
                  ),

                  if (canEditDoc) ...[
                    const SizedBox(height: 12),
                    Container(
                      height: 350,
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(16),
                        border: Border.all(color: const Color(0xFFE2E8F0)),
                      ),
                      child: ClipRRect(
                        borderRadius: BorderRadius.circular(16),
                        child: ProductEntryScanner(
                          searchMode: CatalogSearchMode.all,
                          onBarcodeSubmitted: (barcode) =>
                              vm.searchAndAddProductByBarcode(barcode),
                          onProductSelected: (prod) {
                            vm.addProductDirectly(prod);
                          },
                        ),
                      ),
                    ),
                  ],

                  const SizedBox(height: 14),
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Text(
                        'الأصناف (${vm.items.length})',
                        style: const TextStyle(
                            fontWeight: FontWeight.bold, fontSize: 16),
                      ),
                      Text(
                        '${context.tr('trf_total_cost')}: ${vm.totalCost.toStringAsFixed(2)}',
                        style: const TextStyle(
                          fontWeight: FontWeight.bold,
                          fontSize: 15,
                          color: Color(0xFF0F766E),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 8),

                  if (vm.items.isEmpty)
                    Container(
                      padding: const EdgeInsets.all(24),
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(14),
                        border: Border.all(color: const Color(0xFFE2E8F0)),
                      ),
                      child: const Center(
                        child: Text(
                          'امسح الباركود أو اختر الأصناف لإضافتها إلى سند التحويل',
                          style: TextStyle(color: Colors.grey),
                        ),
                      ),
                    )
                  else
                    ListView.builder(
                      shrinkWrap: true,
                      physics: const NeverScrollableScrollPhysics(),
                      itemCount: vm.items.length,
                      itemBuilder: (context, index) {
                        final item = vm.items[index];
                        return Card(
                          margin: const EdgeInsets.only(bottom: 8),
                          shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(12)),
                          child: Padding(
                            padding: const EdgeInsets.all(10),
                            child: Row(
                              children: [
                                Expanded(
                                  flex: 5,
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        item.productName,
                                        style: const TextStyle(
                                            fontWeight: FontWeight.bold,
                                            fontSize: 14),
                                      ),
                                      const SizedBox(height: 2),
                                      Text(
                                        '${context.tr('trf_available_stock')}: ${item.availableQtyInFromWarehouse.toStringAsFixed(2)} | ${context.tr('trf_unit_cost')}: ${item.unitCost.toStringAsFixed(2)}',
                                        style: const TextStyle(
                                            fontSize: 11, color: Colors.grey),
                                      ),
                                      if (item.wasExploded)
                                        const Text(
                                          'تفكيك تلقائي عبر الوصفة',
                                          style: TextStyle(
                                              fontSize: 11,
                                              color: Colors.deepOrange),
                                        ),
                                    ],
                                  ),
                                ),
                                Expanded(
                                  flex: 2,
                                  child: TextFormField(
                                    key: ValueKey(
                                        'qty_${item.productID}_${vm.transferID}'),
                                    initialValue: item.quantity.toString(),
                                    enabled: canEditDoc,
                                    keyboardType:
                                        const TextInputType.numberWithOptions(
                                            decimal: true),
                                    textAlign: TextAlign.center,
                                    decoration: const InputDecoration(
                                      isDense: true,
                                      contentPadding: EdgeInsets.symmetric(
                                          horizontal: 6, vertical: 8),
                                      border: OutlineInputBorder(),
                                    ),
                                    onChanged: (val) {
                                      final q = double.tryParse(val) ?? 0.0;
                                      vm.updateItemQty(index, q);
                                    },
                                  ),
                                ),
                                const SizedBox(width: 8),
                                Column(
                                  crossAxisAlignment: CrossAxisAlignment.end,
                                  children: [
                                    Text(
                                      item.totalCost.toStringAsFixed(2),
                                      style: const TextStyle(
                                        fontWeight: FontWeight.bold,
                                        color: Color(0xFF0F766E),
                                      ),
                                    ),
                                    if (canEditDoc)
                                      InkWell(
                                        onTap: () => vm.removeItem(index),
                                        child: const Icon(
                                          Icons.delete_outline,
                                          color: Colors.redAccent,
                                          size: 20,
                                        ),
                                      ),
                                  ],
                                ),
                              ],
                            ),
                          ),
                        );
                      },
                    ),
                ],
              ),
            ),
          ),

          // Bottom Action Bar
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
              child: vm.isPosted
                  ? Row(
                      children: [
                        if (auth.canEditWarehouseTransfer)
                          Expanded(
                            child: ElevatedButton.icon(
                              onPressed:
                                  vm.isSaving ? null : () => _handleUnpost(vm),
                              icon: const Icon(Icons.undo_rounded),
                              label: Text(context.tr('trf_unpost')),
                              style: ElevatedButton.styleFrom(
                                backgroundColor: Colors.orange[700],
                                foregroundColor: Colors.white,
                                padding:
                                    const EdgeInsets.symmetric(vertical: 12),
                              ),
                            ),
                          ),
                        if (auth.canEditWarehouseTransfer &&
                            auth.canPrintWarehouseTransfer)
                          const SizedBox(width: 10),
                        if (auth.canPrintWarehouseTransfer)
                          Expanded(
                            child: OutlinedButton.icon(
                              onPressed:
                                  vm.isSaving ? null : () => _handlePrint(vm),
                              icon: const Icon(Icons.print_rounded),
                              label: Text(context.tr('trf_print')),
                              style: OutlinedButton.styleFrom(
                                padding:
                                    const EdgeInsets.symmetric(vertical: 12),
                              ),
                            ),
                          ),
                      ],
                    )
                  : Row(
                      children: [
                        if (canEditDoc)
                          Expanded(
                            child: OutlinedButton.icon(
                              onPressed: vm.isSaving
                                  ? null
                                  : () =>
                                      _handleSave(vm, postImmediately: false),
                              icon: const Icon(Icons.save_outlined),
                              label: Text(context.tr('trf_save_draft')),
                              style: OutlinedButton.styleFrom(
                                padding:
                                    const EdgeInsets.symmetric(vertical: 12),
                              ),
                            ),
                          ),
                        if (canEditDoc) const SizedBox(width: 10),
                        if (canEditDoc)
                          Expanded(
                            child: ElevatedButton.icon(
                              onPressed: vm.isSaving
                                  ? null
                                  : () {
                                      if (vm.transferID > 0 && vm.items.isNotEmpty) {
                                        // Save any pending edits then post immediately
                                        _handleSave(vm, postImmediately: true);
                                      } else {
                                        _handleSave(vm, postImmediately: true);
                                      }
                                    },
                              icon: const Icon(Icons.check_circle_outline),
                              label: Text(context.tr('trf_post')),
                              style: ElevatedButton.styleFrom(
                                backgroundColor: const Color(0xFF0F766E),
                                foregroundColor: Colors.white,
                                padding:
                                    const EdgeInsets.symmetric(vertical: 12),
                              ),
                            ),
                          ),
                        if (!canEditDoc && vm.transferID > 0 && auth.canEditWarehouseTransfer)
                          Expanded(
                            child: ElevatedButton.icon(
                              onPressed:
                                  vm.isSaving ? null : () => _handlePost(vm),
                              icon: const Icon(Icons.check_circle_outline),
                              label: Text(context.tr('trf_post')),
                              style: ElevatedButton.styleFrom(
                                backgroundColor: const Color(0xFF0F766E),
                                foregroundColor: Colors.white,
                                padding:
                                    const EdgeInsets.symmetric(vertical: 12),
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
