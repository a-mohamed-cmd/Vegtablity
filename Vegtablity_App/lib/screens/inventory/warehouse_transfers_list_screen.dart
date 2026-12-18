import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../core/localization/app_localizations.dart';
import '../../errors/snap_message_service.dart';
import '../../models/warehouse_transfer_model.dart';
import '../../providers/auth_provider.dart';
import '../../services/printer_service.dart';
import '../../viewmodels/warehouse_transfer_viewmodel.dart';
import 'warehouse_transfer_screen.dart';

class WarehouseTransfersListScreen extends StatefulWidget {
  const WarehouseTransfersListScreen({super.key});

  @override
  State<WarehouseTransfersListScreen> createState() =>
      _WarehouseTransfersListScreenState();
}

class _WarehouseTransfersListScreenState
    extends State<WarehouseTransfersListScreen> {
  final TextEditingController _searchController = TextEditingController();
  int? _statusFilter; // null = all, 1 = posted, 0 = draft

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _refresh();
    });
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _refresh() async {
    final vm = context.read<WarehouseTransferViewModel>();
    await vm.loadWarehouses();
    await vm.fetchTransfers(
      page: 1,
      statusFilter: _statusFilter,
      searchText: _searchController.text.trim(),
    );
  }

  Future<void> _openEditor({int? transferId}) async {
    final vm = context.read<WarehouseTransferViewModel>();
    if (transferId != null && transferId > 0) {
      await vm.loadTransferById(transferId);
    } else {
      await vm.startNewTransfer();
    }
    if (!mounted) return;
    await Navigator.push(
      context,
      MaterialPageRoute(
        builder: (_) => const WarehouseTransferScreen(),
      ),
    );
    if (mounted) {
      _refresh();
    }
  }

  Future<void> _confirmDirectPost(
    WarehouseTransferViewModel vm,
    int transferId,
    String displayNumber,
  ) async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(context.tr('trf_post_dialog_title')),
        content: Text(
          context
              .tr('trf_post_dialog_msg')
              .replaceAll('{no}', displayNumber),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: Text(context.tr('st_cancel')),
          ),
          ElevatedButton.icon(
            style: ElevatedButton.styleFrom(
              backgroundColor: const Color(0xFF0F766E),
              foregroundColor: Colors.white,
            ),
            onPressed: () => Navigator.pop(ctx, true),
            icon: const Icon(Icons.check_circle_outline_rounded, size: 18),
            label: Text(context.tr('trf_post')),
          ),
        ],
      ),
    );
    if (confirm != true || !mounted) return;

    final ok = await vm.postTransferById(transferId);
    if (!mounted) return;
    if (ok) {
      SnapMessageService.showSuccess(
        context,
        context.tr('trf_post_success').replaceAll('{no}', displayNumber),
      );
      await _refresh();
    } else if (vm.errorMessage != null) {
      SnapMessageService.showErrorMessage(context, vm.errorMessage!);
    }
  }

  Future<void> _printLoadedTransfer(WarehouseTransferViewModel vm) async {
    final printer = context.read<PrinterService>();
    final ok = await printer.printWarehouseTransfer(vm.buildPrintPayload());
    if (!mounted) return;
    if (ok) {
      SnapMessageService.showSuccess(
        context,
        context.tr('trf_print_sent'),
      );
    } else {
      SnapMessageService.showWarning(
        context,
        context.tr('trf_print_failed'),
      );
    }
  }

  Future<void> _printTransferDirect(
    WarehouseTransferViewModel vm,
    int transferId,
  ) async {
    final loaded = await vm.loadTransferById(transferId);
    if (!mounted) return;
    if (!loaded) {
      if (vm.errorMessage != null) {
        SnapMessageService.showErrorMessage(context, vm.errorMessage!);
      }
      return;
    }
    await _printLoadedTransfer(vm);
  }

  Future<void> _openTransferDetails(WarehouseTransferHeader summaryDoc) async {
    final vm = context.read<WarehouseTransferViewModel>();
    final loaded = await vm.loadTransferById(summaryDoc.transferID);
    if (!mounted) return;
    if (!loaded) {
      if (vm.errorMessage != null) {
        SnapMessageService.showErrorMessage(context, vm.errorMessage!);
      }
      return;
    }

    final auth = context.read<AuthProvider>();
    final String displayNo = vm.transferNumber.isNotEmpty
        ? vm.transferNumber
        : '#${vm.transferID}';
    final bool canEdit =
        !vm.isPosted && (auth.isAdmin || auth.canEditWarehouseTransfer);
    final bool canPrint = auth.isAdmin || auth.canPrintWarehouseTransfer;

    await showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (sheetCtx) {
        return DraggableScrollableSheet(
          initialChildSize: 0.78,
          minChildSize: 0.45,
          maxChildSize: 0.94,
          expand: false,
          builder: (_, scrollController) {
            return Container(
              decoration: const BoxDecoration(
                color: Color(0xFFF8FAFC),
                borderRadius: BorderRadius.vertical(top: Radius.circular(22)),
              ),
              child: Column(
                children: [
                  Container(
                    padding: const EdgeInsets.fromLTRB(16, 12, 16, 14),
                    decoration: const BoxDecoration(
                      gradient: LinearGradient(
                        colors: [Color(0xFF0F766E), Color(0xFF0D9488)],
                        begin: Alignment.topRight,
                        end: Alignment.bottomLeft,
                      ),
                      borderRadius:
                          BorderRadius.vertical(top: Radius.circular(22)),
                    ),
                    child: Column(
                      children: [
                        Container(
                          width: 42,
                          height: 4,
                          margin: const EdgeInsets.only(bottom: 10),
                          decoration: BoxDecoration(
                            color: Colors.white54,
                            borderRadius: BorderRadius.circular(10),
                          ),
                        ),
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Expanded(
                              child: Text(
                                context
                                    .tr('trf_details_title')
                                    .replaceAll('{no}', displayNo),
                                style: const TextStyle(
                                  color: Colors.white,
                                  fontWeight: FontWeight.bold,
                                  fontSize: 16,
                                ),
                              ),
                            ),
                            Container(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 10, vertical: 4),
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
                                  fontSize: 12,
                                  fontWeight: FontWeight.bold,
                                  color: vm.isPosted
                                      ? const Color(0xFF065F46)
                                      : const Color(0xFF92400E),
                                ),
                              ),
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                  Expanded(
                    child: ListView(
                      controller: scrollController,
                      padding: const EdgeInsets.all(14),
                      children: [
                        Container(
                          padding: const EdgeInsets.all(14),
                          decoration: BoxDecoration(
                            color: Colors.white,
                            borderRadius: BorderRadius.circular(14),
                            border: Border.all(color: const Color(0xFFE2E8F0)),
                          ),
                          child: Column(
                            children: [
                              _detailRow(
                                Icons.calendar_today_rounded,
                                context.tr('trf_date_label'),
                                vm.transferDate
                                    .toIso8601String()
                                    .split('T')
                                    .first,
                              ),
                              const Divider(height: 16),
                              _detailRow(
                                Icons.outbox_rounded,
                                context.tr('trf_from_wh_short'),
                                vm.fromWarehouseName,
                              ),
                              const Divider(height: 16),
                              _detailRow(
                                Icons.move_to_inbox_rounded,
                                context.tr('trf_to_wh_short'),
                                vm.toWarehouseName,
                              ),
                              if ((vm.createdByName ?? '').isNotEmpty) ...[
                                const Divider(height: 16),
                                _detailRow(
                                  Icons.person_outline_rounded,
                                  context.tr('trf_created_by'),
                                  vm.createdByName!,
                                ),
                              ],
                              if (vm.shiftID != null && vm.shiftID! > 0) ...[
                                const Divider(height: 16),
                                _detailRow(
                                  Icons.schedule_rounded,
                                  context.tr('trf_shift_no'),
                                  '#${vm.shiftID}',
                                ),
                              ],
                              if ((vm.deviceName ?? '').isNotEmpty) ...[
                                const Divider(height: 16),
                                _detailRow(
                                  Icons.devices_rounded,
                                  context.tr('trf_device_name'),
                                  vm.deviceName!,
                                ),
                              ],
                              if (vm.notes.trim().isNotEmpty) ...[
                                const Divider(height: 16),
                                _detailRow(
                                  Icons.notes_rounded,
                                  context.tr('trf_notes_label'),
                                  vm.notes.trim(),
                                ),
                              ],
                            ],
                          ),
                        ),
                        const SizedBox(height: 12),
                        Container(
                          padding: const EdgeInsets.all(14),
                          decoration: BoxDecoration(
                            color: Colors.white,
                            borderRadius: BorderRadius.circular(14),
                            border: Border.all(color: const Color(0xFFE2E8F0)),
                          ),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              Row(
                                mainAxisAlignment:
                                    MainAxisAlignment.spaceBetween,
                                children: [
                                  Text(
                                    context
                                        .tr('trf_transferred_items')
                                        .replaceAll(
                                            '{count}', '${vm.items.length}'),
                                    style: const TextStyle(
                                      fontWeight: FontWeight.bold,
                                      fontSize: 15,
                                      color: Color(0xFF0F172A),
                                    ),
                                  ),
                                  Text(
                                    context
                                        .tr('trf_qty_cost_summary')
                                        .replaceAll('{qty}',
                                            vm.totalQty.toStringAsFixed(2))
                                        .replaceAll('{cost}',
                                            vm.totalCost.toStringAsFixed(3)),
                                    style: const TextStyle(
                                      fontWeight: FontWeight.bold,
                                      fontSize: 12.5,
                                      color: Color(0xFF0F766E),
                                    ),
                                  ),
                                ],
                              ),
                              const SizedBox(height: 10),
                              ...vm.items.map((item) {
                                return Container(
                                  margin: const EdgeInsets.only(bottom: 8),
                                  padding: const EdgeInsets.all(10),
                                  decoration: BoxDecoration(
                                    color: const Color(0xFFF8FAFC),
                                    borderRadius: BorderRadius.circular(10),
                                    border: Border.all(
                                        color: const Color(0xFFE2E8F0)),
                                  ),
                                  child: Row(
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
                                                fontSize: 14,
                                                color: Color(0xFF0F172A),
                                              ),
                                            ),
                                            const SizedBox(height: 2),
                                            Text(
                                              '${item.barcode.isNotEmpty ? '${item.barcode} | ' : ''}${item.unitName} × ${item.quantity.toStringAsFixed(2)} @ ${item.unitCost.toStringAsFixed(3)}',
                                              style: const TextStyle(
                                                fontSize: 12,
                                                color: Color(0xFF64748B),
                                              ),
                                            ),
                                          ],
                                        ),
                                      ),
                                      Text(
                                        item.totalCost.toStringAsFixed(3),
                                        style: const TextStyle(
                                          fontWeight: FontWeight.bold,
                                          color: Color(0xFF0F766E),
                                        ),
                                      ),
                                    ],
                                  ),
                                );
                              }),
                            ],
                          ),
                        ),
                      ],
                    ),
                  ),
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
                          if (canEdit)
                            Expanded(
                              child: ElevatedButton.icon(
                                onPressed: () async {
                                  Navigator.pop(sheetCtx);
                                  await _confirmDirectPost(
                                      vm, vm.transferID, displayNo);
                                },
                                icon: const Icon(
                                    Icons.check_circle_outline_rounded),
                                label: Text(context.tr('trf_post')),
                                style: ElevatedButton.styleFrom(
                                  backgroundColor: const Color(0xFF0F766E),
                                  foregroundColor: Colors.white,
                                  padding:
                                      const EdgeInsets.symmetric(vertical: 12),
                                ),
                              ),
                            ),
                          if (canEdit && canPrint) const SizedBox(width: 10),
                          if (canPrint)
                            Expanded(
                              child: OutlinedButton.icon(
                                onPressed: () => _printLoadedTransfer(vm),
                                icon: const Icon(Icons.print_rounded),
                                label: Text(context.tr('trf_print')),
                                style: OutlinedButton.styleFrom(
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
          },
        );
      },
    );
  }

  Widget _detailRow(IconData icon, String label, String value) {
    return Row(
      children: [
        Icon(icon, size: 17, color: const Color(0xFF0F766E)),
        const SizedBox(width: 8),
        Text(
          '$label:',
          style: const TextStyle(
            fontSize: 13,
            color: Color(0xFF64748B),
            fontWeight: FontWeight.w600,
          ),
        ),
        const SizedBox(width: 8),
        Expanded(
          child: Text(
            value,
            textAlign: TextAlign.end,
            style: const TextStyle(
              fontSize: 13.5,
              color: Color(0xFF0F172A),
              fontWeight: FontWeight.bold,
            ),
          ),
        ),
      ],
    );
  }

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthProvider>();
    final vm = context.watch<WarehouseTransferViewModel>();
    final bool hasSearch = _searchController.text.trim().isNotEmpty;
    final bool canDirectPost = auth.isAdmin || auth.canEditWarehouseTransfer;
    final bool canPrintCard = auth.isAdmin || auth.canPrintWarehouseTransfer;

    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        title: Text(
          context.tr('trf_title'),
          style: const TextStyle(fontWeight: FontWeight.bold),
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
          if (!vm.isLoadingList)
            IconButton(
              tooltip: context.tr('trf_refresh_tooltip'),
              icon: const Icon(Icons.refresh),
              onPressed: _refresh,
            ),
        ],
      ),
      floatingActionButton: (auth.isAdmin || auth.canAddWarehouseTransfer)
          ? FloatingActionButton(
              tooltip: context.tr('trf_new'),
              onPressed: () => _openEditor(),
              backgroundColor: const Color(0xFF0F766E),
              foregroundColor: Colors.white,
              child: const Icon(Icons.add),
            )
          : null,
      body: Column(
        children: [
          Container(
            color: Colors.white,
            padding: const EdgeInsets.fromLTRB(14, 12, 14, 10),
            child: Column(
              children: [
                TextField(
                  controller: _searchController,
                  onChanged: (_) => setState(() {}),
                  decoration: InputDecoration(
                    hintText: context.tr('trf_search_hint'),
                    prefixIcon: const Icon(Icons.search, color: Color(0xFF0F766E)),
                    suffixIcon: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        if (hasSearch)
                          IconButton(
                            icon: const Icon(Icons.clear),
                            onPressed: () {
                              _searchController.clear();
                              setState(() {});
                              _refresh();
                            },
                          ),
                        IconButton(
                          tooltip: context.tr('trf_search_btn'),
                          icon: const Icon(Icons.arrow_circle_left_outlined,
                              color: Color(0xFF0F766E)),
                          onPressed: _refresh,
                        ),
                      ],
                    ),
                    filled: true,
                    fillColor: const Color(0xFFF8FAFC),
                    contentPadding: const EdgeInsets.symmetric(
                        horizontal: 12, vertical: 10),
                    border: OutlineInputBorder(
                      borderRadius: BorderRadius.circular(12),
                      borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
                    ),
                  ),
                  onSubmitted: (_) => _refresh(),
                ),
                const SizedBox(height: 8),
                Row(
                  children: [
                    _buildFilterChip(context.tr('trf_filter_all'), null),
                    const SizedBox(width: 8),
                    _buildFilterChip(context.tr('trf_posted'), 1),
                    const SizedBox(width: 8),
                    _buildFilterChip(context.tr('trf_draft'), 0),
                    const Spacer(),
                    Container(
                      padding: const EdgeInsets.symmetric(
                          horizontal: 8, vertical: 4),
                      decoration: BoxDecoration(
                        color: hasSearch
                            ? const Color(0xFFEFF6FF)
                            : const Color(0xFFF0FDFA),
                        borderRadius: BorderRadius.circular(10),
                      ),
                      child: Text(
                        hasSearch
                            ? context.tr('trf_period_all')
                            : context.tr('trf_period_month'),
                        style: TextStyle(
                          fontSize: 11,
                          fontWeight: FontWeight.bold,
                          color: hasSearch
                              ? const Color(0xFF1D4ED8)
                              : const Color(0xFF0F766E),
                        ),
                      ),
                    ),
                  ],
                ),
              ],
            ),
          ),
          Expanded(
            child: vm.isLoadingList && vm.transfers.isEmpty
                ? const Center(child: CircularProgressIndicator())
                : vm.transfers.isEmpty
                    ? Center(
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            Icon(Icons.compare_arrows_rounded,
                                size: 64, color: Colors.grey[400]),
                            const SizedBox(height: 10),
                            Text(
                              context.tr('trf_empty_list'),
                              style: TextStyle(
                                  fontSize: 16, color: Colors.grey[600]),
                            ),
                          ],
                        ),
                      )
                    : RefreshIndicator(
                        onRefresh: _refresh,
                        child: ListView.builder(
                          padding: const EdgeInsets.fromLTRB(14, 12, 14, 90),
                          itemCount:
                              vm.transfers.length + (vm.hasMore ? 1 : 0),
                          itemBuilder: (context, index) {
                            if (index == vm.transfers.length) {
                              return Padding(
                                padding: const EdgeInsets.symmetric(vertical: 12),
                                child: Center(
                                  child: vm.isLoadingList
                                      ? const SizedBox(
                                          width: 24,
                                          height: 24,
                                          child: CircularProgressIndicator(
                                              strokeWidth: 2.2),
                                        )
                                      : IconButton.outlined(
                                          tooltip:
                                              context.tr('trf_load_more'),
                                          onPressed: () => vm.fetchTransfers(
                                            page: vm.pageNumber + 1,
                                            append: true,
                                            statusFilter: _statusFilter,
                                            searchText:
                                                _searchController.text.trim(),
                                          ),
                                          icon: const Icon(
                                              Icons.expand_more_rounded),
                                        ),
                                ),
                              );
                            }

                            final doc = vm.transfers[index];
                            final String displayNo = doc.transferNumber.isNotEmpty
                                ? doc.transferNumber
                                : '#${doc.transferID}';
                            return Card(
                              margin: const EdgeInsets.only(bottom: 10),
                              elevation: 1.5,
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(14),
                                side: BorderSide(
                                  color: doc.isPosted
                                      ? const Color(0xFFCCFBF1)
                                      : const Color(0xFFFEF3C7),
                                ),
                              ),
                              child: InkWell(
                                borderRadius: BorderRadius.circular(14),
                                onTap: () => _openTransferDetails(doc),
                                child: Padding(
                                  padding: const EdgeInsets.all(14),
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Row(
                                        children: [
                                          Expanded(
                                            child: Text(
                                              displayNo,
                                              style: const TextStyle(
                                                fontWeight: FontWeight.bold,
                                                fontSize: 16,
                                                color: Color(0xFF0F172A),
                                              ),
                                            ),
                                          ),
                                          if (canPrintCard)
                                            IconButton(
                                              tooltip: context.tr('trf_print'),
                                              padding: EdgeInsets.zero,
                                              constraints: const BoxConstraints(
                                                minWidth: 34,
                                                minHeight: 34,
                                              ),
                                              icon: const Icon(
                                                Icons.print_rounded,
                                                color: Color(0xFF475569),
                                                size: 21,
                                              ),
                                              onPressed: vm.isSaving
                                                  ? null
                                                  : () => _printTransferDirect(
                                                        vm,
                                                        doc.transferID,
                                                      ),
                                            ),
                                          if (!doc.isPosted && canDirectPost) ...[
                                            IconButton(
                                              tooltip:
                                                  context.tr('trf_edit_tooltip'),
                                              padding: EdgeInsets.zero,
                                              constraints: const BoxConstraints(
                                                minWidth: 34,
                                                minHeight: 34,
                                              ),
                                              icon: const Icon(
                                                Icons.edit_outlined,
                                                color: Color(0xFFD97706),
                                                size: 22,
                                              ),
                                              onPressed: vm.isSaving
                                                  ? null
                                                  : () => _openEditor(
                                                        transferId:
                                                            doc.transferID,
                                                      ),
                                            ),
                                            IconButton(
                                              tooltip: context.tr(
                                                  'trf_post_direct_tooltip'),
                                              padding: EdgeInsets.zero,
                                              constraints: const BoxConstraints(
                                                minWidth: 34,
                                                minHeight: 34,
                                              ),
                                              icon: const Icon(
                                                Icons.check_circle_outline_rounded,
                                                color: Color(0xFF0F766E),
                                                size: 24,
                                              ),
                                              onPressed: vm.isSaving
                                                  ? null
                                                  : () => _confirmDirectPost(
                                                        vm,
                                                        doc.transferID,
                                                        displayNo,
                                                      ),
                                            ),
                                          ],
                                          const SizedBox(width: 4),
                                          Container(
                                            padding: const EdgeInsets.symmetric(
                                                horizontal: 10, vertical: 4),
                                            decoration: BoxDecoration(
                                              color: doc.isPosted
                                                  ? const Color(0xFFD1FAE5)
                                                  : const Color(0xFFFEF3C7),
                                              borderRadius:
                                                  BorderRadius.circular(20),
                                            ),
                                            child: Text(
                                              doc.isPosted
                                                  ? context.tr('trf_posted')
                                                  : context.tr('trf_draft'),
                                              style: TextStyle(
                                                fontSize: 12,
                                                fontWeight: FontWeight.bold,
                                                color: doc.isPosted
                                                    ? const Color(0xFF065F46)
                                                    : const Color(0xFF92400E),
                                              ),
                                            ),
                                          ),
                                        ],
                                      ),
                                      const SizedBox(height: 8),
                                      Row(
                                        children: [
                                          const Icon(Icons.warehouse_outlined,
                                              size: 16,
                                              color: Color(0xFF64748B)),
                                          const SizedBox(width: 6),
                                          Expanded(
                                            child: Text(
                                              '${doc.fromWarehouseName}  ←  ${doc.toWarehouseName}',
                                              style: const TextStyle(
                                                fontWeight: FontWeight.w600,
                                                fontSize: 14,
                                                color: Color(0xFF334155),
                                              ),
                                            ),
                                          ),
                                        ],
                                      ),
                                      const SizedBox(height: 8),
                                      Wrap(
                                        spacing: 8,
                                        runSpacing: 4,
                                        crossAxisAlignment:
                                            WrapCrossAlignment.center,
                                        children: [
                                          Text(
                                            doc.transferDate.split(' ').first,
                                            style: const TextStyle(
                                                fontSize: 12,
                                                color: Color(0xFF64748B)),
                                          ),
                                          if (doc.shiftID != null &&
                                              doc.shiftID! > 0)
                                            Text(
                                              context
                                                  .tr('trf_card_shift')
                                                  .replaceAll('{id}',
                                                      '${doc.shiftID}'),
                                              style: const TextStyle(
                                                  fontSize: 11.5,
                                                  color: Color(0xFF64748B)),
                                            ),
                                        ],
                                      ),
                                      if ((doc.createdByName ?? '')
                                              .trim()
                                              .isNotEmpty ||
                                          (doc.deviceName ?? '')
                                              .trim()
                                              .isNotEmpty) ...[
                                        const SizedBox(height: 6),
                                        Wrap(
                                          spacing: 12,
                                          runSpacing: 4,
                                          crossAxisAlignment:
                                              WrapCrossAlignment.center,
                                          children: [
                                            if ((doc.createdByName ?? '')
                                                .trim()
                                                .isNotEmpty)
                                              Row(
                                                mainAxisSize: MainAxisSize.min,
                                                children: [
                                                  const Icon(
                                                    Icons
                                                        .person_outline_rounded,
                                                    size: 14.5,
                                                    color: Color(0xFF475569),
                                                  ),
                                                  const SizedBox(width: 4),
                                                  Text(
                                                    doc.createdByName!.trim(),
                                                    style: const TextStyle(
                                                      fontSize: 12,
                                                      fontWeight:
                                                          FontWeight.w600,
                                                      color: Color(0xFF334155),
                                                    ),
                                                  ),
                                                ],
                                              ),
                                            if ((doc.deviceName ?? '')
                                                .trim()
                                                .isNotEmpty)
                                              Row(
                                                mainAxisSize: MainAxisSize.min,
                                                children: [
                                                  const Icon(
                                                    Icons.devices_rounded,
                                                    size: 14.5,
                                                    color: Color(0xFF0369A1),
                                                  ),
                                                  const SizedBox(width: 4),
                                                  Text(
                                                    doc.deviceName!.trim(),
                                                    style: const TextStyle(
                                                      fontSize: 12,
                                                      fontWeight:
                                                          FontWeight.w500,
                                                      color: Color(0xFF0369A1),
                                                    ),
                                                  ),
                                                ],
                                              ),
                                          ],
                                        ),
                                      ],
                                      if ((doc.notes ?? '')
                                          .trim()
                                          .isNotEmpty) ...[
                                        const SizedBox(height: 4),
                                        Text(
                                          doc.notes!.trim(),
                                          maxLines: 1,
                                          overflow: TextOverflow.ellipsis,
                                          style: const TextStyle(
                                            fontSize: 11.5,
                                            color: Color(0xFF64748B),
                                          ),
                                        ),
                                      ],
                                      const SizedBox(height: 6),
                                      Text(
                                        context
                                            .tr('trf_card_qty_cost')
                                            .replaceAll('{qty}',
                                                doc.totalQty.toStringAsFixed(2))
                                            .replaceAll(
                                                '{cost}',
                                                doc.totalCost
                                                    .toStringAsFixed(2)),
                                        style: const TextStyle(
                                          fontSize: 13,
                                          fontWeight: FontWeight.bold,
                                          color: Color(0xFF0F766E),
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                            );
                          },
                        ),
                      ),
          ),
        ],
      ),
    );
  }

  Widget _buildFilterChip(String label, int? value) {
    final selected = _statusFilter == value;
    return ChoiceChip(
      label: Text(label),
      selected: selected,
      selectedColor: const Color(0xFF0F766E),
      labelStyle: TextStyle(
        color: selected ? Colors.white : const Color(0xFF334155),
        fontWeight: FontWeight.bold,
      ),
      onSelected: (_) {
        setState(() => _statusFilter = value);
        _refresh();
      },
    );
  }
}
