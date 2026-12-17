import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../core/localization/app_localizations.dart';
import '../errors/snap_message_service.dart';
import '../models/sync_models.dart';
import '../providers/pos_provider.dart';
import '../providers/voucher_provider.dart';
import '../services/printer_service.dart';
import '../viewmodels/sync_viewmodel.dart';
import '../widgets/offline_operation_details_sheet.dart';
import '../widgets/sync_progress_widgets.dart';

class SyncCenterScreen extends StatefulWidget {
  const SyncCenterScreen({super.key});

  @override
  State<SyncCenterScreen> createState() => _SyncCenterScreenState();
}

class _SyncCenterScreenState extends State<SyncCenterScreen> {
  SyncCategoryType? _selectedCategoryFilter;

  bool get _isAr => Localizations.localeOf(context).languageCode == 'ar';

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) {
        final vm = Provider.of<SyncViewModel>(context, listen: false);
        vm.setLocaleIsAr(_isAr, reload: false);
        vm.loadAllQueues();
      }
    });
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    final isAr = _isAr;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) {
        Provider.of<SyncViewModel>(context, listen: false).setLocaleIsAr(isAr);
      }
    });
  }

  Future<void> _notifyLegacyProviders() async {
    if (!mounted) return;
    final posProv = Provider.of<PosProvider>(context, listen: false);
    final voucherProv = Provider.of<VoucherProvider>(context, listen: false);
    await posProv.reloadOfflineQueueFromPrefs();
    await voucherProv.reloadOfflineQueueFromPrefs();
  }

  Future<void> _handlePrintItem(
    BuildContext context,
    SyncViewModel syncVm,
    SyncQueueItemModel item,
  ) async {
    final printerService = Provider.of<PrinterService>(context, listen: false);
    final bool ok = await syncVm.printQueueItem(item, printerService);
    if (!context.mounted) return;
    if (ok) {
      SnapMessageService.showSuccess(context, context.tr('sync_print_sent'));
    } else {
      SnapMessageService.showErrorMessage(
        context,
        context.tr('sync_print_failed'),
        source: 'SyncCenterScreen.Print',
      );
    }
  }

  Future<void> _handleSyncSingleItem(
    BuildContext context,
    SyncViewModel syncVm,
    SyncQueueItemModel item,
  ) async {
    final report = await syncVm.syncSingleItem(
      item,
      onQueuesUpdated: _notifyLegacyProviders,
    );
    if (context.mounted) {
      await SyncResultSummaryDialog.show(context, report);
    }
  }

  void _openRichDetailsSheet(
    BuildContext context,
    SyncViewModel syncVm,
    SyncQueueItemModel item,
  ) {
    OfflineOperationDetailsSheet.show(
      context,
      item: item,
      onPrint: () => _handlePrintItem(context, syncVm, item),
      onSyncSingle: () => _handleSyncSingleItem(context, syncVm, item),
      onDelete: () async => _confirmDeleteItem(context, syncVm, item),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        elevation: 0,
        backgroundColor: Colors.transparent,
        foregroundColor: Colors.white,
        centerTitle: true,
        title: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              padding: const EdgeInsets.all(6),
              decoration: BoxDecoration(
                color: Colors.white.withValues(alpha: 0.18),
                borderRadius: BorderRadius.circular(10),
              ),
              child: const Icon(Icons.cloud_sync_rounded,
                  color: Colors.white, size: 20),
            ),
            const SizedBox(width: 10),
            Text(
              context.tr('sync_center_title'),
              style: const TextStyle(
                fontWeight: FontWeight.bold,
                fontSize: 18,
              ),
            ),
          ],
        ),
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [Color(0xFF0F766E), Color(0xFF0D9488)],
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
            ),
          ),
        ),
        actions: [
          Consumer<SyncViewModel>(
            builder: (context, syncVm, _) => IconButton(
              tooltip: context.tr('sync_refresh_list'),
              onPressed:
                  syncVm.isSyncing ? null : () => syncVm.loadAllQueues(),
              icon: const Icon(Icons.refresh_rounded),
            ),
          ),
        ],
      ),
      body: Consumer<SyncViewModel>(
          builder: (context, syncVm, _) {
            final displayedItems = _selectedCategoryFilter == null
                ? syncVm.allPendingItems
                : syncVm.itemsForCategory(_selectedCategoryFilter!);

            return Center(
              child: ConstrainedBox(
                constraints: const BoxConstraints(maxWidth: 900),
                child: ListView(
                  padding: const EdgeInsets.fromLTRB(16, 16, 16, 28),
                  children: [
                    // 1. Live Progress Indicator during Sync
                    if (syncVm.isSyncing)
                      LiveSyncProgressBarCard(syncVm: syncVm),

                    // 2. Top Summary Header & Sync All Button
                    _buildTopSummaryCard(context, syncVm),
                    const SizedBox(height: 14),

                    // 3. Category Filter Cards
                    _buildCategoryCardsRow(syncVm),
                    const SizedBox(height: 14),

                    // 4. Category-Specific Bulk Sync Bar (when a filter is selected)
                    if (_selectedCategoryFilter != null &&
                        displayedItems.isNotEmpty)
                      _buildSelectedCategoryActionHeader(
                        context,
                        syncVm,
                        _selectedCategoryFilter!,
                        displayedItems.length,
                      ),

                    // 5. Pending Operations List
                    if (displayedItems.isEmpty)
                      _buildEmptyState()
                    else
                      ...displayedItems.map(
                        (item) => _buildQueueItemCard(context, syncVm, item),
                      ),
                  ],
                ),
              ),
            );
          },
        ),
      );
  }

  Widget _buildTopSummaryCard(BuildContext context, SyncViewModel syncVm) {
    final int total = syncVm.totalPendingCount;
    final bool hasPending = total > 0;

    return Container(
      padding: const EdgeInsets.all(18),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(
          color: hasPending
              ? const Color(0xFFFED7AA)
              : const Color(0xFFA7F3D0),
        ),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.05),
            blurRadius: 14,
            offset: const Offset(0, 4),
          ),
        ],
      ),
      child: Wrap(
        alignment: WrapAlignment.spaceBetween,
        crossAxisAlignment: WrapCrossAlignment.center,
        spacing: 16,
        runSpacing: 14,
        children: [
          Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                padding: const EdgeInsets.all(13),
                decoration: BoxDecoration(
                  gradient: LinearGradient(
                    colors: hasPending
                        ? [const Color(0xFFFFF7ED), const Color(0xFFFFEDD5)]
                        : [const Color(0xFFECFDF5), const Color(0xFFD1FAE5)],
                    begin: Alignment.topLeft,
                    end: Alignment.bottomRight,
                  ),
                  borderRadius: BorderRadius.circular(16),
                ),
                child: Icon(
                  hasPending
                      ? Icons.cloud_upload_rounded
                      : Icons.cloud_done_rounded,
                  size: 30,
                  color: hasPending
                      ? const Color(0xFFD97706)
                      : const Color(0xFF059669),
                ),
              ),
              const SizedBox(width: 14),
              Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    hasPending
                        ? context
                            .tr('sync_pending_total')
                            .replaceAll('{count}', '$total')
                        : context.tr('sync_all_synced'),
                    style: const TextStyle(
                      fontSize: 16,
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF0F172A),
                    ),
                  ),
                  const SizedBox(height: 4),
                  Text(
                    context.tr('sync_summary_hint'),
                    style: const TextStyle(
                        fontSize: 12.5, color: Color(0xFF64748B)),
                  ),
                ],
              ),
            ],
          ),
          Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              if (syncVm.lastSyncReport != null &&
                  syncVm.lastSyncReport!.results.isNotEmpty)
                Padding(
                  padding: const EdgeInsetsDirectional.only(end: 8),
                  child: OutlinedButton.icon(
                    style: OutlinedButton.styleFrom(
                      foregroundColor: const Color(0xFF0F766E),
                      side: const BorderSide(color: Color(0xFF99F6E4)),
                      backgroundColor: const Color(0xFFF0FDFA),
                      padding: const EdgeInsets.symmetric(
                          horizontal: 14, vertical: 12),
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12),
                      ),
                    ),
                    onPressed: () => SyncResultSummaryDialog.show(
                      context,
                      syncVm.lastSyncReport!,
                    ),
                    icon: const Icon(Icons.assignment_turned_in_outlined,
                        size: 18),
                    label: Text(
                      context.tr('sync_last_report_btn'),
                      style: const TextStyle(fontWeight: FontWeight.w600),
                    ),
                  ),
                ),
              ElevatedButton.icon(
                style: ElevatedButton.styleFrom(
                  backgroundColor: const Color(0xFF0F766E),
                  disabledBackgroundColor: const Color(0xFFCBD5E1),
                  foregroundColor: Colors.white,
                  elevation: 0,
                  padding:
                      const EdgeInsets.symmetric(horizontal: 20, vertical: 13),
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(12),
                  ),
                ),
                onPressed: (total == 0 || syncVm.isSyncing)
                    ? null
                    : () async {
                        final report = await syncVm.syncAll(
                          onQueuesUpdated: _notifyLegacyProviders,
                        );
                        if (context.mounted) {
                          await SyncResultSummaryDialog.show(context, report);
                        }
                      },
                icon: const Icon(Icons.sync_rounded, size: 19),
                label: Text(
                  context.tr('sync_all_now_btn'),
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  Widget _buildCategoryCardsRow(SyncViewModel syncVm) {
    return Wrap(
      spacing: 10,
      runSpacing: 10,
      children: [
        _buildFilterChipCard(
          title: context.tr('sync_cat_all'),
          count: syncVm.totalPendingCount,
          icon: Icons.all_inbox_rounded,
          color: const Color(0xFF0D9488),
          isSelected: _selectedCategoryFilter == null,
          onTap: () => setState(() => _selectedCategoryFilter = null),
        ),
        _buildFilterChipCard(
          title: context.tr('sync_cat_invoices'),
          count: syncVm.invoicesCount,
          icon: Icons.receipt_long_rounded,
          color: const Color(0xFF0284C7),
          isSelected: _selectedCategoryFilter == SyncCategoryType.invoice,
          onTap: () => setState(
              () => _selectedCategoryFilter = SyncCategoryType.invoice),
        ),
        _buildFilterChipCard(
          title: context.tr('sync_cat_transfers'),
          count: syncVm.transfersCount,
          icon: Icons.swap_horiz_rounded,
          color: const Color(0xFF0F766E),
          isSelected:
              _selectedCategoryFilter == SyncCategoryType.warehouseTransfer,
          onTap: () => setState(() =>
              _selectedCategoryFilter = SyncCategoryType.warehouseTransfer),
        ),
        _buildFilterChipCard(
          title: context.tr('sync_cat_vouchers'),
          count: syncVm.vouchersCount,
          icon: Icons.payments_rounded,
          color: const Color(0xFF7C3AED),
          isSelected: _selectedCategoryFilter == SyncCategoryType.voucher,
          onTap: () => setState(
              () => _selectedCategoryFilter = SyncCategoryType.voucher),
        ),
        _buildFilterChipCard(
          title: context.tr('sync_cat_wastages'),
          count: syncVm.wastagesCount,
          icon: Icons.delete_sweep_rounded,
          color: const Color(0xFFEA580C),
          isSelected: _selectedCategoryFilter == SyncCategoryType.wastage,
          onTap: () => setState(
              () => _selectedCategoryFilter = SyncCategoryType.wastage),
        ),
        _buildFilterChipCard(
          title: context.tr('sync_cat_stocktakes'),
          count: syncVm.stockTakesCount,
          icon: Icons.inventory_2_rounded,
          color: const Color(0xFF4F46E5),
          isSelected: _selectedCategoryFilter == SyncCategoryType.stocktake,
          onTap: () => setState(
              () => _selectedCategoryFilter = SyncCategoryType.stocktake),
        ),
      ],
    );
  }

  Widget _buildFilterChipCard({
    required String title,
    required int count,
    required IconData icon,
    required Color color,
    required bool isSelected,
    required VoidCallback onTap,
  }) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(14),
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 200),
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
        decoration: BoxDecoration(
          color: isSelected ? color : Colors.white,
          borderRadius: BorderRadius.circular(14),
          border: Border.all(
            color: isSelected ? color : const Color(0xFFE2E8F0),
            width: 1.2,
          ),
          boxShadow: [
            BoxShadow(
              color: (isSelected ? color : const Color(0xFF0F172A))
                  .withValues(alpha: isSelected ? 0.22 : 0.03),
              blurRadius: isSelected ? 10 : 6,
              offset: const Offset(0, 3),
            ),
          ],
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 18, color: isSelected ? Colors.white : color),
            const SizedBox(width: 8),
            Text(
              title,
              style: TextStyle(
                fontWeight: FontWeight.bold,
                color: isSelected ? Colors.white : const Color(0xFF1E293B),
                fontSize: 13,
              ),
            ),
            const SizedBox(width: 8),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
              decoration: BoxDecoration(
                color: isSelected
                    ? Colors.white.withValues(alpha: 0.22)
                    : color.withValues(alpha: 0.1),
                borderRadius: BorderRadius.circular(10),
              ),
              child: Text(
                '$count',
                style: TextStyle(
                  fontWeight: FontWeight.bold,
                  fontSize: 12,
                  color: isSelected ? Colors.white : color,
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildSelectedCategoryActionHeader(
    BuildContext context,
    SyncViewModel syncVm,
    SyncCategoryType category,
    int count,
  ) {
    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
      decoration: BoxDecoration(
        color: const Color(0xFFF0FDFA),
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: const Color(0xFF99F6E4)),
      ),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Expanded(
            child: Row(
              children: [
                const Icon(Icons.filter_list_rounded,
                    color: Color(0xFF0F766E), size: 18),
                const SizedBox(width: 8),
                Expanded(
                  child: Text(
                    '${category.localizedTitle(_isAr)} ($count)',
                    style: const TextStyle(
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF0F766E),
                    ),
                  ),
                ),
              ],
            ),
          ),
          ElevatedButton.icon(
            style: ElevatedButton.styleFrom(
              backgroundColor: const Color(0xFF0F766E),
              foregroundColor: Colors.white,
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(10),
              ),
              padding:
                  const EdgeInsets.symmetric(horizontal: 14, vertical: 9),
            ),
            onPressed: syncVm.isSyncing
                ? null
                : () async {
                    final report = await syncVm.syncCategory(
                      category,
                      onQueuesUpdated: _notifyLegacyProviders,
                    );
                    if (context.mounted) {
                      await SyncResultSummaryDialog.show(context, report);
                    }
                  },
            icon: const Icon(Icons.sync_rounded, size: 16),
            label: Text(
              '${context.tr('sync_sync_all_cat_prefix')} ${category.localizedShortTitle(_isAr)}',
              style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 12.5),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildQueueItemCard(
    BuildContext context,
    SyncViewModel syncVm,
    SyncQueueItemModel item,
  ) {
    final bool isThisItemSyncing =
        syncVm.isSyncing && syncVm.activeSingleItemKey == item.uniqueKey;

    Color badgeColor;
    IconData badgeIcon;
    switch (item.category) {
      case SyncCategoryType.invoice:
        badgeColor = const Color(0xFF0284C7);
        badgeIcon = Icons.receipt_long_rounded;
        break;
      case SyncCategoryType.warehouseTransfer:
        badgeColor = const Color(0xFF0F766E);
        badgeIcon = Icons.swap_horiz_rounded;
        break;
      case SyncCategoryType.voucher:
        badgeColor = const Color(0xFF7C3AED);
        badgeIcon = Icons.payments_rounded;
        break;
      case SyncCategoryType.wastage:
        badgeColor = const Color(0xFFEA580C);
        badgeIcon = Icons.delete_sweep_rounded;
        break;
      case SyncCategoryType.stocktake:
        badgeColor = const Color(0xFF4F46E5);
        badgeIcon = Icons.inventory_2_rounded;
        break;
    }

    final bool hasError = item.lastError != null && item.lastError!.isNotEmpty;

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(
          color: hasError
              ? const Color(0xFFFCA5A5)
              : const Color(0xFFE2E8F0),
          width: hasError ? 1.3 : 1,
        ),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.04),
            blurRadius: 12,
            offset: const Offset(0, 4),
          ),
        ],
      ),
      child: Material(
        color: Colors.transparent,
        borderRadius: BorderRadius.circular(18),
        child: InkWell(
          borderRadius: BorderRadius.circular(18),
          onTap: () => _openRichDetailsSheet(context, syncVm, item),
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Container(
                      padding: const EdgeInsets.all(11),
                      decoration: BoxDecoration(
                        color: badgeColor.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(14),
                      ),
                      child: Icon(badgeIcon, color: badgeColor, size: 24),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Wrap(
                            spacing: 6,
                            runSpacing: 6,
                            crossAxisAlignment: WrapCrossAlignment.center,
                            children: [
                              Container(
                                padding: const EdgeInsets.symmetric(
                                    horizontal: 9, vertical: 3),
                                decoration: BoxDecoration(
                                  color: badgeColor.withValues(alpha: 0.1),
                                  borderRadius: BorderRadius.circular(8),
                                ),
                                child: Text(
                                  item.category.shortTitle,
                                  style: TextStyle(
                                    fontSize: 11,
                                    fontWeight: FontWeight.bold,
                                    color: badgeColor,
                                  ),
                                ),
                              ),
                              Container(
                                padding: const EdgeInsets.symmetric(
                                    horizontal: 8, vertical: 3),
                                decoration: BoxDecoration(
                                  color: const Color(0xFFFEF3C7),
                                  borderRadius: BorderRadius.circular(8),
                                ),
                                child: Text(
                                  context.tr('sync_badge_unapproved'),
                                  style: const TextStyle(
                                    fontSize: 10.5,
                                    fontWeight: FontWeight.bold,
                                    color: Color(0xFFB45309),
                                  ),
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 6),
                          Text(
                            item.title,
                            style: const TextStyle(
                              fontWeight: FontWeight.bold,
                              fontSize: 15,
                              color: Color(0xFF0F172A),
                            ),
                          ),
                          const SizedBox(height: 3),
                          Text(
                            item.subtitle,
                            style: const TextStyle(
                              color: Color(0xFF475569),
                              fontSize: 13,
                            ),
                          ),
                          const SizedBox(height: 4),
                          Row(
                            children: [
                              const Icon(Icons.schedule_rounded,
                                  size: 13, color: Color(0xFF94A3B8)),
                              const SizedBox(width: 4),
                              Text(
                                '${context.tr('sync_date_prefix')} ${item.date}',
                                style: const TextStyle(
                                  color: Color(0xFF64748B),
                                  fontSize: 11.5,
                                ),
                              ),
                            ],
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(width: 8),
                    Container(
                      padding: const EdgeInsets.symmetric(
                          horizontal: 10, vertical: 6),
                      decoration: BoxDecoration(
                        color: const Color(0xFFF0FDFA),
                        borderRadius: BorderRadius.circular(12),
                        border: Border.all(color: const Color(0xFFCCFBF1)),
                      ),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.end,
                        children: [
                          Text(
                            item.amount.toStringAsFixed(3),
                            style: const TextStyle(
                              fontWeight: FontWeight.bold,
                              fontSize: 16,
                              color: Color(0xFF0F766E),
                            ),
                          ),
                          Text(
                            context.tr('sync_total_word'),
                            style: const TextStyle(
                                fontSize: 10, color: Color(0xFF64748B)),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),

                // Last sync error box (if any)
                if (hasError) ...[
                  const SizedBox(height: 12),
                  Container(
                    padding: const EdgeInsets.all(10),
                    decoration: BoxDecoration(
                      color: const Color(0xFFFEF2F2),
                      borderRadius: BorderRadius.circular(10),
                      border: Border.all(color: const Color(0xFFFECACA)),
                    ),
                    child: Row(
                      children: [
                        const Icon(Icons.error_outline_rounded,
                            color: Color(0xFFDC2626), size: 18),
                        const SizedBox(width: 8),
                        Expanded(
                          child: Text(
                            '${context.tr('sync_prev_error_prefix')} ${item.lastError}',
                            style: const TextStyle(
                              fontSize: 12,
                              color: Color(0xFF991B1B),
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ],

                const Padding(
                  padding: EdgeInsets.symmetric(vertical: 10),
                  child: Divider(height: 1, color: Color(0xFFF1F5F9)),
                ),

                // Individual Item Actions Bar (Details, Print Unapproved, Delete, Single Sync)
                Wrap(
                  alignment: WrapAlignment.spaceBetween,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  spacing: 8,
                  runSpacing: 8,
                  children: [
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        // 1. View Full Details Button
                        OutlinedButton.icon(
                          style: OutlinedButton.styleFrom(
                            foregroundColor: const Color(0xFF334155),
                            backgroundColor: const Color(0xFFF8FAFC),
                            side: const BorderSide(color: Color(0xFFE2E8F0)),
                            visualDensity: VisualDensity.compact,
                            padding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 8),
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(10),
                            ),
                          ),
                          onPressed: () =>
                              _openRichDetailsSheet(context, syncVm, item),
                          icon: const Icon(Icons.visibility_outlined, size: 16),
                          label: Text(
                            context.tr('sync_btn_details'),
                            style: const TextStyle(
                                fontSize: 12, fontWeight: FontWeight.bold),
                          ),
                        ),
                        const SizedBox(width: 6),
                        // 2. Print Unapproved Receipt Button
                        OutlinedButton.icon(
                          style: OutlinedButton.styleFrom(
                            foregroundColor: const Color(0xFF0284C7),
                            backgroundColor: const Color(0xFFF0F9FF),
                            side: const BorderSide(color: Color(0xFFBAE6FD)),
                            visualDensity: VisualDensity.compact,
                            padding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 8),
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(10),
                            ),
                          ),
                          onPressed: syncVm.isSyncing
                              ? null
                              : () => _handlePrintItem(context, syncVm, item),
                          icon: const Icon(Icons.print_rounded, size: 16),
                          label: Text(
                            context.tr('sync_btn_print_unapproved'),
                            style: const TextStyle(
                                fontSize: 12, fontWeight: FontWeight.bold),
                          ),
                        ),
                      ],
                    ),
                    Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        // 3. Dedicated Delete Operation Button
                        OutlinedButton.icon(
                          style: OutlinedButton.styleFrom(
                            foregroundColor: const Color(0xFFDC2626),
                            backgroundColor: const Color(0xFFFEF2F2),
                            side: const BorderSide(color: Color(0xFFFECACA)),
                            visualDensity: VisualDensity.compact,
                            padding: const EdgeInsets.symmetric(
                                horizontal: 10, vertical: 8),
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(10),
                            ),
                          ),
                          onPressed: syncVm.isSyncing
                              ? null
                              : () => _confirmDeleteItem(context, syncVm, item),
                          icon:
                              const Icon(Icons.delete_outline_rounded, size: 16),
                          label: Text(
                            context.tr('sync_btn_delete_op'),
                            style: const TextStyle(
                                fontSize: 12, fontWeight: FontWeight.bold),
                          ),
                        ),
                        const SizedBox(width: 8),
                        // 4. Sync This Single Item Button
                        ElevatedButton.icon(
                          style: ElevatedButton.styleFrom(
                            backgroundColor: const Color(0xFF0F766E),
                            foregroundColor: Colors.white,
                            elevation: 0,
                            visualDensity: VisualDensity.compact,
                            padding: const EdgeInsets.symmetric(
                                horizontal: 14, vertical: 9),
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(10),
                            ),
                          ),
                          onPressed: syncVm.isSyncing
                              ? null
                              : () =>
                                  _handleSyncSingleItem(context, syncVm, item),
                          icon: isThisItemSyncing
                              ? const SizedBox(
                                  width: 14,
                                  height: 14,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                    color: Colors.white,
                                  ),
                                )
                              : const Icon(Icons.cloud_upload_rounded, size: 16),
                          label: Text(
                            isThisItemSyncing
                                ? context.tr('sync_btn_syncing')
                                : context.tr('sync_btn_sync_op'),
                            style: const TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Widget _buildEmptyState() {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 56, horizontal: 24),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: const Color(0xFFE2E8F0)),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.04),
            blurRadius: 12,
            offset: const Offset(0, 4),
          ),
        ],
      ),
      child: Column(
        children: [
          Container(
            padding: const EdgeInsets.all(20),
            decoration: const BoxDecoration(
              color: Color(0xFFECFDF5),
              shape: BoxShape.circle,
            ),
            child: const Icon(
              Icons.cloud_done_rounded,
              size: 52,
              color: Color(0xFF059669),
            ),
          ),
          const SizedBox(height: 14),
          Text(
            context.tr('sync_empty_title'),
            style: const TextStyle(
              fontSize: 16,
              fontWeight: FontWeight.bold,
              color: Color(0xFF0F172A),
            ),
          ),
          const SizedBox(height: 6),
          Text(
            context.tr('sync_empty_sub'),
            textAlign: TextAlign.center,
            style: const TextStyle(fontSize: 13, color: Color(0xFF64748B)),
          ),
        ],
      ),
    );
  }

  void _confirmDeleteItem(
    BuildContext context,
    SyncViewModel syncVm,
    SyncQueueItemModel item,
  ) {
    showDialog(
      context: context,
      builder: (ctx) => AlertDialog(
        backgroundColor: Colors.white,
        shape:
            RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
        title: Row(
          children: [
            Container(
              padding: const EdgeInsets.all(8),
              decoration: BoxDecoration(
                color: const Color(0xFFFEF2F2),
                borderRadius: BorderRadius.circular(10),
              ),
              child: const Icon(Icons.warning_amber_rounded,
                  color: Color(0xFFDC2626)),
            ),
            const SizedBox(width: 10),
            Expanded(
              child: Text(
                context.tr('sync_del_title'),
                style: const TextStyle(
                    color: Color(0xFF0F172A), fontWeight: FontWeight.bold),
              ),
            ),
          ],
        ),
        content: Text(
          context.tr('sync_del_msg').replaceAll('{title}', item.title),
          style: const TextStyle(color: Color(0xFF475569)),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx),
            child: Text(
              context.tr('sync_cancel_btn'),
              style: const TextStyle(color: Color(0xFF64748B)),
            ),
          ),
          ElevatedButton(
            style: ElevatedButton.styleFrom(
              backgroundColor: const Color(0xFFDC2626),
              foregroundColor: Colors.white,
              elevation: 0,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(10),
              ),
            ),
            onPressed: () async {
              Navigator.pop(ctx);
              await syncVm.deleteQueueItem(
                item,
                onQueuesUpdated: _notifyLegacyProviders,
              );
            },
            child: Text(context.tr('sync_del_confirm_btn')),
          ),
        ],
      ),
    );
  }
}
