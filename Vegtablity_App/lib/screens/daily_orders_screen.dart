import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../core/localization/app_localizations.dart';
import '../core/utils/app_snackbar.dart';
import '../errors/snap_message_service.dart';
import '../models/daily_orders_report_model.dart';
import '../viewmodels/daily_orders_viewmodel.dart';

class DailyOrdersScreen extends StatefulWidget {
  const DailyOrdersScreen({super.key});

  @override
  State<DailyOrdersScreen> createState() => _DailyOrdersScreenState();
}

class _DailyOrdersScreenState extends State<DailyOrdersScreen> {
  bool _isSummaryExpanded = true;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) {
        Provider.of<DailyOrdersViewModel>(context, listen: false)
            .fetchDailyOrders();
      }
    });
  }

  Future<void> _selectDate(
      BuildContext context, DailyOrdersViewModel vm) async {
    final DateTime? picked = await showDatePicker(
      context: context,
      initialDate: vm.selectedDate,
      firstDate: DateTime(2020),
      lastDate: DateTime(2030),
      builder: (context, child) {
        return Theme(
          data: Theme.of(context).copyWith(
            colorScheme: const ColorScheme.light(
              primary: Colors.teal,
              onPrimary: Colors.white,
              onSurface: Colors.black87,
            ),
          ),
          child: child!,
        );
      },
    );
    if (picked != null) {
      await vm.setSelectedDate(picked);
    }
  }

  Future<void> _handlePrintSingleOrder(
    DailyOrdersViewModel vm,
    DailyOrderEntry order,
  ) async {
    try {
      final success = await vm.printSingleOrder(order);
      if (!mounted) return;
      if (success) {
        SnapMessageService.showSuccess(context, 'تمت عملية الطباعة بنجاح');
      } else {
        SnapMessageService.showErrorMessage(
          context,
          'خطأ أثناء الطباعة الحرارية',
          source: 'DailyOrdersScreen.PrintOrder',
        );
      }
    } catch (e) {
      if (mounted) {
        AppSnackBar.showError(context, e, prefix: 'فشلت الطباعة');
      }
    }
  }

  Future<void> _handlePrintFullReport(
    DailyOrdersViewModel vm, {
    bool includeSummary = true,
    bool includeIndividualOrders = true,
  }) async {
    try {
      final success = await vm.printFullDailyReport(
        includeSummary: includeSummary,
        includeIndividualOrders: includeIndividualOrders,
      );
      if (!mounted) return;
      if (success) {
        SnapMessageService.showSuccess(
          context,
          'تمت طباعة تقرير الطلبات اليومية المجمع بنجاح',
        );
      } else {
        SnapMessageService.showErrorMessage(
          context,
          'تعذر طباعة تقرير الطلبات اليومية — يرجى التحقق من إعدادات الطابعة',
          source: 'DailyOrdersScreen.PrintFullReport',
        );
      }
    } catch (e) {
      if (mounted) {
        AppSnackBar.showError(context, e, prefix: 'فشلت طباعة التقرير');
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<DailyOrdersViewModel>();
    final formattedDate = vm.formattedDate;

    return Scaffold(
      appBar: AppBar(
        title: Text(context.tr('home_daily_orders')),
        centerTitle: true,
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [Colors.green, Colors.teal],
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
            ),
          ),
        ),
        actions: [
          if (vm.canPrintFullReport)
            PopupMenuButton<String>(
              icon: const Icon(Icons.print_rounded, color: Colors.white),
              tooltip: 'طباعة تقرير الطلبات اليومية',
              onSelected: (choice) {
                if (choice == 'full') {
                  _handlePrintFullReport(
                    vm,
                    includeSummary: true,
                    includeIndividualOrders: true,
                  );
                } else if (choice == 'summary') {
                  _handlePrintFullReport(
                    vm,
                    includeSummary: true,
                    includeIndividualOrders: false,
                  );
                } else if (choice == 'orders') {
                  _handlePrintFullReport(
                    vm,
                    includeSummary: false,
                    includeIndividualOrders: true,
                  );
                }
              },
              itemBuilder: (_) => const [
                PopupMenuItem(
                  value: 'full',
                  child: Text('طباعة التقرير الشامل (الملخص + كل الفواتير)'),
                ),
                PopupMenuItem(
                  value: 'summary',
                  child: Text('طباعة ملخص الأصناف والطلبات فقط (Summary)'),
                ),
                PopupMenuItem(
                  value: 'orders',
                  child: Text('طباعة كل فواتير الطلبات فقط'),
                ),
              ],
            ),
        ],
      ),
      body: Directionality(
        textDirection: TextDirection.rtl,
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 800),
            child: Column(
              children: [
                // Date Filter Header + Report Print Button
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                  color: Colors.white,
                  child: Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Row(
                        children: [
                          const Icon(Icons.date_range, color: Colors.teal),
                          const SizedBox(width: 8),
                          Text(
                            formattedDate,
                            style: const TextStyle(
                              fontSize: 16,
                              fontWeight: FontWeight.bold,
                              color: Colors.black87,
                            ),
                          ),
                        ],
                      ),
                      Row(
                        children: [
                          if (vm.canPrintFullReport)
                            Padding(
                              padding: const EdgeInsets.only(left: 6),
                              child: Tooltip(
                                message: 'طباعة اليوم',
                                child: Semantics(
                                  label: 'طباعة اليوم',
                                  button: true,
                                  child: ElevatedButton(
                                    onPressed: () =>
                                        _handlePrintFullReport(vm),
                                    style: ElevatedButton.styleFrom(
                                      backgroundColor: const Color(0xFF0F766E),
                                      foregroundColor: Colors.white,
                                      minimumSize: const Size(40, 36),
                                      padding: const EdgeInsets.symmetric(
                                          horizontal: 10, vertical: 8),
                                      shape: RoundedRectangleBorder(
                                        borderRadius: BorderRadius.circular(10),
                                      ),
                                    ),
                                    child: const Icon(Icons.print, size: 19),
                                  ),
                                ),
                              ),
                            ),
                          TextButton.icon(
                            onPressed: () => _selectDate(context, vm),
                            icon: const Icon(Icons.calendar_month,
                                color: Colors.teal),
                            label: const Text(
                              'التاريخ',
                              style: TextStyle(
                                  color: Colors.teal,
                                  fontWeight: FontWeight.bold),
                            ),
                          ),
                          IconButton(
                            onPressed: vm.fetchDailyOrders,
                            icon: const Icon(Icons.refresh, color: Colors.teal),
                          ),
                        ],
                      )
                    ],
                  ),
                ),
                if (vm.isPrinting)
                  const LinearProgressIndicator(
                      minHeight: 2.5, color: Colors.teal),
                const Divider(height: 1),

                // Content Area
                Expanded(
                  child: vm.isLoading
                      ? const Center(
                          child: CircularProgressIndicator(color: Colors.teal))
                      : vm.errorMessage.isNotEmpty
                          ? Center(
                              child: Text(
                                'حدث خطأ: ${vm.errorMessage}',
                                style: const TextStyle(
                                    color: Colors.red, fontSize: 16),
                              ),
                            )
                          : vm.orders.isEmpty
                              ? const Center(
                                  child: Text(
                                    'لا توجد طلبات توصيل مجدولة لهذا التاريخ.',
                                    style: TextStyle(
                                        color: Colors.grey, fontSize: 16),
                                  ),
                                )
                              : ListView.builder(
                                  padding: const EdgeInsets.all(12),
                                  itemCount: vm.orders.length + 1,
                                  itemBuilder: (context, index) {
                                    if (index == 0) {
                                      return _buildSummaryCard(vm);
                                    }
                                    final order = vm.orders[index - 1];
                                    return _buildOrderCard(vm, order);
                                  },
                                ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Widget _buildSummaryCard(DailyOrdersViewModel vm) {
    final orderIdsText = vm.orderNumbers.isEmpty
        ? '--'
        : vm.orderNumbers.map((id) => '#$id').join(' ، ');

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      elevation: 1.5,
      color: const Color(0xFFF0FDFA),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(14),
        side: const BorderSide(color: Color(0xFF99F6E4)),
      ),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            InkWell(
              onTap: () =>
                  setState(() => _isSummaryExpanded = !_isSummaryExpanded),
              child: Row(
                children: [
                  const Icon(Icons.summarize_outlined,
                      color: Color(0xFF0F766E)),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      'ملخص اليوم: ${vm.totalOrders} طلب  •  ${vm.totalAmount.toStringAsFixed(3)} د.ك',
                      style: const TextStyle(
                        fontWeight: FontWeight.bold,
                        fontSize: 14,
                        color: Color(0xFF0F766E),
                      ),
                    ),
                  ),
                  Icon(
                    _isSummaryExpanded
                        ? Icons.keyboard_arrow_up_rounded
                        : Icons.keyboard_arrow_down_rounded,
                    color: const Color(0xFF0F766E),
                  ),
                ],
              ),
            ),
            if (_isSummaryExpanded) ...[
              const SizedBox(height: 8),
              Text(
                'أرقام الفواتير: $orderIdsText',
                style: const TextStyle(
                    fontSize: 12.5,
                    fontWeight: FontWeight.w600,
                    color: Color(0xFF334155)),
              ),
              if (vm.itemsSummary.isNotEmpty) ...[
                const Divider(height: 14, color: Color(0xFFCCFBF1)),
                const Text(
                  'الأصناف المجمّعة لطلبات اليوم:',
                  style: TextStyle(
                    fontSize: 12.5,
                    fontWeight: FontWeight.bold,
                    color: Color(0xFF0F172A),
                  ),
                ),
                const SizedBox(height: 6),
                ...vm.itemsSummary.map((agg) {
                  final qtyStr = agg.totalQuantity ==
                          agg.totalQuantity.roundToDouble()
                      ? agg.totalQuantity.toInt().toString()
                      : agg.totalQuantity.toStringAsFixed(3);
                  return Padding(
                    padding: const EdgeInsets.symmetric(vertical: 2.5),
                    child: Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Expanded(
                          child: Text(
                            '• ${agg.productName}',
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(
                                fontSize: 12.5, color: Color(0xFF1E293B)),
                          ),
                        ),
                        Text(
                          '$qtyStr ${agg.unitName}  (${agg.ordersCount} طلب)',
                          style: const TextStyle(
                            fontSize: 12.5,
                            fontWeight: FontWeight.bold,
                            color: Color(0xFF0F766E),
                          ),
                        ),
                      ],
                    ),
                  );
                }),
              ],
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildOrderCard(DailyOrdersViewModel vm, DailyOrderEntry order) {
    final bool isPaid = order.isPaid;
    final bool isPast = order.isPastDue;

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      elevation: 2,
      color: isPast ? Colors.red.shade50 : Colors.white,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(12),
        side: BorderSide(
          color: isPast ? Colors.red.shade200 : Colors.grey.shade200,
          width: 1,
        ),
      ),
      child: ExpansionTile(
        leading: Container(
          padding: const EdgeInsets.all(8),
          decoration: BoxDecoration(
            color: isPast ? Colors.red.shade100 : Colors.teal.shade50,
            shape: BoxShape.circle,
          ),
          child: Text(
            order.deliveryTime.isNotEmpty ? order.deliveryTime : '--',
            style: TextStyle(
              fontWeight: FontWeight.bold,
              color: isPast ? Colors.red.shade800 : Colors.teal.shade800,
            ),
          ),
        ),
        title: Row(
          children: [
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 2),
              margin: const EdgeInsets.only(left: 8),
              decoration: BoxDecoration(
                color: Colors.indigo.shade50,
                borderRadius: BorderRadius.circular(6),
              ),
              child: Text(
                '#${order.invId}',
                style: TextStyle(
                  fontSize: 12,
                  fontWeight: FontWeight.bold,
                  color: Colors.indigo.shade700,
                ),
              ),
            ),
            Expanded(
              child: Text(
                order.phone.isNotEmpty ? order.phone : '--',
                style: const TextStyle(fontWeight: FontWeight.bold),
                overflow: TextOverflow.ellipsis,
              ),
            ),
          ],
        ),
        subtitle: Padding(
          padding: const EdgeInsets.only(top: 4.0),
          child: Row(
            children: [
              Text(
                '💰 ${order.netAmount.toStringAsFixed(3)} د.ك',
                style: const TextStyle(
                    fontWeight: FontWeight.w600, color: Colors.blueGrey),
              ),
              const SizedBox(width: 16),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                decoration: BoxDecoration(
                  color: isPaid ? Colors.green.shade50 : Colors.orange.shade50,
                  borderRadius: BorderRadius.circular(6),
                ),
                child: Text(
                  isPaid ? 'مسدد' : 'آجل',
                  style: TextStyle(
                    fontSize: 11,
                    fontWeight: FontWeight.bold,
                    color:
                        isPaid ? Colors.green.shade800 : Colors.orange.shade800,
                  ),
                ),
              ),
            ],
          ),
        ),
        children: [
          Padding(
            padding: const EdgeInsets.all(16.0),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Divider(),
                const SizedBox(height: 8),
                Text(
                  'اسم المستلم: ${order.customerName.isNotEmpty ? order.customerName : '--'}',
                  style: const TextStyle(
                      fontWeight: FontWeight.bold, fontSize: 14),
                ),
                const SizedBox(height: 4),
                Text(
                  'العنوان: ${order.address.isNotEmpty ? order.address : '--'}',
                  style: const TextStyle(color: Colors.black87),
                ),
                const SizedBox(height: 4),
                Text(
                  'الملاحظات: ${order.notes.isNotEmpty ? order.notes : '--'}',
                  style: const TextStyle(color: Colors.black54),
                ),
                const SizedBox(height: 12),
                const Text(
                  'الأصناف:',
                  style: TextStyle(
                      fontWeight: FontWeight.bold, color: Colors.teal),
                ),
                const SizedBox(height: 6),
                ...order.details.map((item) {
                  final qtyStr = item.quantity == item.quantity.roundToDouble()
                      ? item.quantity.toInt().toString()
                      : item.quantity.toStringAsFixed(3);
                  return Padding(
                    padding: const EdgeInsets.symmetric(vertical: 4.0),
                    child: Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(item.productName),
                        Text(
                          '$qtyStr ${item.unitName}',
                          style: const TextStyle(fontWeight: FontWeight.bold),
                        ),
                      ],
                    ),
                  );
                }),
                const SizedBox(height: 16),
                SizedBox(
                  width: double.infinity,
                  child: ElevatedButton.icon(
                    onPressed: vm.isPrinting
                        ? null
                        : () => _handlePrintSingleOrder(vm, order),
                    icon: const Icon(Icons.print, color: Colors.white),
                    label: const Text('طباعة إيصال التوصيل',
                        style: TextStyle(color: Colors.white)),
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.teal,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(8),
                      ),
                    ),
                  ),
                )
              ],
            ),
          )
        ],
      ),
    );
  }
}
