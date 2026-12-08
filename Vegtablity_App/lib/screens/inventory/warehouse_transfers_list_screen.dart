import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../core/localization/app_localizations.dart';
import '../../providers/auth_provider.dart';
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

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthProvider>();
    final vm = context.watch<WarehouseTransferViewModel>();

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
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: _refresh,
          ),
        ],
      ),
      floatingActionButton: auth.canAddWarehouseTransfer
          ? FloatingActionButton.extended(
              onPressed: () => _openEditor(),
              backgroundColor: const Color(0xFF0F766E),
              foregroundColor: Colors.white,
              icon: const Icon(Icons.add),
              label: Text(context.tr('trf_new')),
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
                  decoration: InputDecoration(
                    hintText: 'ابحث برقم السند أو المستودع أو الملاحظات...',
                    prefixIcon: const Icon(Icons.search, color: Color(0xFF0F766E)),
                    suffixIcon: _searchController.text.isNotEmpty
                        ? IconButton(
                            icon: const Icon(Icons.clear),
                            onPressed: () {
                              _searchController.clear();
                              _refresh();
                            },
                          )
                        : null,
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
                const SizedBox(height: 10),
                Row(
                  children: [
                    _buildFilterChip('الكل', null),
                    const SizedBox(width: 8),
                    _buildFilterChip(context.tr('trf_posted'), 1),
                    const SizedBox(width: 8),
                    _buildFilterChip(context.tr('trf_draft'), 0),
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
                                  child: OutlinedButton(
                                    onPressed: vm.isLoadingList
                                        ? null
                                        : () => vm.fetchTransfers(
                                              page: vm.pageNumber + 1,
                                              append: true,
                                              statusFilter: _statusFilter,
                                              searchText: _searchController.text
                                                  .trim(),
                                            ),
                                    child: const Text('تحميل المزيد'),
                                  ),
                                ),
                              );
                            }

                            final doc = vm.transfers[index];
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
                                onTap: () =>
                                    _openEditor(transferId: doc.transferID),
                                child: Padding(
                                  padding: const EdgeInsets.all(14),
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Row(
                                        mainAxisAlignment:
                                            MainAxisAlignment.spaceBetween,
                                        children: [
                                          Text(
                                            doc.transferNumber.isNotEmpty
                                                ? doc.transferNumber
                                                : '#${doc.transferID}',
                                            style: const TextStyle(
                                              fontWeight: FontWeight.bold,
                                              fontSize: 16,
                                              color: Color(0xFF0F172A),
                                            ),
                                          ),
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
                                      Row(
                                        mainAxisAlignment:
                                            MainAxisAlignment.spaceBetween,
                                        children: [
                                          Text(
                                            doc.transferDate.split(' ').first,
                                            style: const TextStyle(
                                                fontSize: 12,
                                                color: Color(0xFF64748B)),
                                          ),
                                          Text(
                                            'الكمية: ${doc.totalQty.toStringAsFixed(2)}  |  التكلفة: ${doc.totalCost.toStringAsFixed(2)}',
                                            style: const TextStyle(
                                              fontSize: 13,
                                              fontWeight: FontWeight.bold,
                                              color: Color(0xFF0F766E),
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
