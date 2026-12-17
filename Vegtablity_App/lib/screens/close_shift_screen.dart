import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:dio/dio.dart';
import '../providers/shift_provider.dart';
import '../providers/auth_provider.dart';
import '../providers/pos_provider.dart';
import '../providers/voucher_provider.dart';
import '../viewmodels/sync_viewmodel.dart';
import '../services/api_service.dart';
import '../services/printer_service.dart';
import 'shift_screen.dart';
import '../core/localization/app_localizations.dart';
import '../core/utils/app_snackbar.dart';
import '../errors/snap_message_service.dart';
import '../controls/numeric_math_box.dart';

double _parseD(dynamic v) {
  if (v == null) return 0.0;
  if (v is num) return v.toDouble();
  if (v is String) return double.tryParse(v) ?? 0.0;
  return 0.0;
}

class CloseShiftScreen extends StatefulWidget {
  const CloseShiftScreen({super.key});

  @override
  State<CloseShiftScreen> createState() => _CloseShiftScreenState();
}

class _CloseShiftScreenState extends State<CloseShiftScreen> {
  final _cashController = TextEditingController();
  bool _isLoadingSummary = true;
  bool _isClosing = false;
  bool _isPrinting = false;
  String _errorMessage = '';
  Map<String, dynamic>? _summary;
  List<dynamic> _salesInvoices = [];
  List<dynamic> _purchaseInvoices = [];

  double get _endingCash => double.tryParse(_cashController.text.trim()) ?? 0.0;
  double get _startingCash => _parseD(_summary?['StartingCash']);
  double get _totalSales => _parseD(_summary?['TotalSales']);
  double get _totalCashSales => _parseD(_summary?['TotalCashSales'] ??
      _summary?['CashSales'] ??
      _summary?['TotalPaidSales']);
  double get _totalKnetSales => _parseD(_summary?['TotalKnetSales'] ??
      _summary?['KnetSales'] ??
      _summary?['TotalNonCashSales']);
  double get _totalRemainder => _parseD(_summary?['TotalRemainder']);
  double get _totalPurchases => _parseD(_summary?['TotalPurchases']);
  double get _totalCashPurchases => _parseD(_summary?['TotalCashPurchases'] ??
      _summary?['CashPurchases'] ??
      _summary?['TotalPaidPurchases']);
  double get _totalNonCashPurchases =>
      _parseD(_summary?['TotalNonCashPurchases']);
  double get _totalPurchasesRemainder =>
      _parseD(_summary?['TotalPurchasesRemainder']);
  double get _totalReceiptVouchers =>
      _parseD(_summary?['TotalReceiptVouchers']);
  double get _totalPaymentVouchers =>
      _parseD(_summary?['TotalPaymentVouchers']);
  // معادلة الكاش النقدية الفعلية بالدرج: عهدة الافتتاح + مبيعات كاش محصلة - مشتريات كاش مدفوعة + سندات قبض كاش - سندات صرف كاش
  double get _expectedCash =>
      _startingCash +
      _totalCashSales -
      _totalCashPurchases +
      _totalReceiptVouchers -
      _totalPaymentVouchers;
  double get _difference => _endingCash - _expectedCash;

  @override
  void initState() {
    super.initState();
    _loadSummary();
  }

  @override
  void dispose() {
    _cashController.dispose();
    super.dispose();
  }

  Future<void> _loadSummary() async {
    setState(() {
      _isLoadingSummary = true;
      _errorMessage = '';
    });
    try {
      final shiftProvider = Provider.of<ShiftProvider>(context, listen: false);
      final apiService = Provider.of<ApiService>(context, listen: false);

      // جلب ملخص الوردية
      final summaryData = await shiftProvider.fetchShiftSummary();
      if (summaryData == null) {
        setState(() {
          _errorMessage = context.tr('cs_summary_fetch_error');
          _isLoadingSummary = false;
        });
        return;
      }

      // جلب قوائم الفواتير للطباعة
      final shiftId = shiftProvider.shiftId;

      final results = await Future.wait<Response>([
        apiService.getInvoices(type: 'Sales', shiftId: shiftId),
        apiService.getInvoices(type: 'Purchase', shiftId: shiftId),
      ]);

      setState(() {
        _summary = summaryData;
        _salesInvoices =
            (results[0].statusCode == 200) ? (results[0].data ?? []) : [];
        _purchaseInvoices =
            (results[1].statusCode == 200) ? (results[1].data ?? []) : [];
        _isLoadingSummary = false;
      });
    } catch (e) {
      setState(() {
        _errorMessage = DbErrorHelper.format(e);
        _isLoadingSummary = false;
      });
    }
  }

  Future<void> _confirmAndClose() async {
    final endingCash = _endingCash;
    final shiftProvider = Provider.of<ShiftProvider>(context, listen: false);
    final shiftId = shiftProvider.shiftId;

    if (shiftId == null) {
      SnapMessageService.showWarning(
        context,
        context.tr('cs_no_open_shift'),
      );
      return;
    }

    final posProvider = Provider.of<PosProvider>(context, listen: false);
    final voucherProvider =
        Provider.of<VoucherProvider>(context, listen: false);
    final syncVm = Provider.of<SyncViewModel>(context, listen: false);
    await syncVm.loadAllQueues();

    final offlineInvoices = posProvider.offlineInvoicesCount;
    final offlineVouchers = voucherProvider.offlineVouchersCount;
    final offlineTransfers = syncVm.transfersCount;
    final offlineOther = syncVm.wastagesCount + syncVm.stockTakesCount;

    if (offlineInvoices > 0 ||
        offlineVouchers > 0 ||
        offlineTransfers > 0 ||
        offlineOther > 0) {
      final syncConfirmed = await showDialog<bool>(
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
                  color: const Color(0xFFFFF7ED),
                  borderRadius: BorderRadius.circular(10),
                ),
                child: const Icon(Icons.cloud_off_rounded,
                    color: Color(0xFFD97706)),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Text(
                  context.tr('cs_unsynced_data_title'),
                  style: const TextStyle(
                      color: Color(0xFF0F172A), fontWeight: FontWeight.bold),
                  textAlign: TextAlign.right,
                ),
              ),
            ],
          ),
          content: Text(
            [
              context
                  .tr('cs_unsynced_data_msg')
                  .replaceAll('{invoices}', offlineInvoices.toString())
                  .replaceAll('{vouchers}', offlineVouchers.toString()),
              if (offlineTransfers > 0)
                '• تحويلات مخزنية معلقة: $offlineTransfers (يجب مزامنتها ليتم ترحيلها مع إغلاق الوردية)',
              if (offlineOther > 0)
                '• عمليات جرد/هالك معلقة: $offlineOther',
            ].join('\n'),
            style: const TextStyle(color: Color(0xFF475569)),
            textAlign: TextAlign.right,
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: Text(context.tr('cs_cancel'),
                  style: const TextStyle(color: Color(0xFF64748B))),
            ),
            ElevatedButton(
              onPressed: () => Navigator.pop(ctx, true),
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFF0F766E),
                foregroundColor: Colors.white,
                elevation: 0,
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(10)),
              ),
              child: Text(context.tr('cs_sync_now')),
            ),
          ],
        ),
      );

      if (syncConfirmed == true) {
        setState(() => _isClosing = true);

        final report = await syncVm.syncAll(
          onQueuesUpdated: () async {
            await posProvider.reloadOfflineQueueFromPrefs();
            await voucherProvider.reloadOfflineQueueFromPrefs();
          },
        );

        setState(() => _isClosing = false);

        if (!report.isAllSuccess ||
            posProvider.offlineInvoicesCount > 0 ||
            voucherProvider.offlineVouchersCount > 0 ||
            syncVm.transfersCount > 0) {
          SnapMessageService.showErrorMessage(
            context,
            context.tr('cs_sync_failed'),
            source: 'CloseShiftScreen.Sync',
          );
          return; // Abort closure
        } else {
          SnapMessageService.showSuccess(
            context,
            context.tr('cs_sync_success'),
          );
        }
      } else {
        return; // Abort closure if they don't want to sync
      }
    }

    // Dialog تأكيد
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        backgroundColor: Colors.white,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
        title: Row(
          children: [
            Container(
              padding: const EdgeInsets.all(8),
              decoration: BoxDecoration(
                color: const Color(0xFFFEF2F2),
                borderRadius: BorderRadius.circular(10),
              ),
              child: const Icon(Icons.lock_outline_rounded,
                  color: Color(0xFFDC2626)),
            ),
            const SizedBox(width: 10),
            Expanded(
              child: Text(
                context.tr('cs_confirm_close_title'),
                style: const TextStyle(
                    color: Color(0xFF0F172A), fontWeight: FontWeight.bold),
                textAlign: TextAlign.right,
              ),
            ),
          ],
        ),
        content: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: const Color(0xFFF8FAFC),
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(color: const Color(0xFFE2E8F0)),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    Text(
                      context
                          .tr('cs_entered_cash')
                          .replaceAll('{amount}', endingCash.toStringAsFixed(3)),
                      style: const TextStyle(
                          color: Color(0xFF0F172A),
                          fontWeight: FontWeight.w600),
                    ),
                    const SizedBox(height: 6),
                    Text(
                      context
                          .tr('cs_expected_cash_msg')
                          .replaceAll(
                              '{amount}', _expectedCash.toStringAsFixed(3)),
                      style: const TextStyle(color: Color(0xFF475569)),
                    ),
                    const SizedBox(height: 6),
                    Text(
                      context
                          .tr('cs_difference_msg')
                          .replaceAll(
                              '{amount}', _difference.toStringAsFixed(3)),
                      style: TextStyle(
                        color: _difference.abs() < 0.001
                            ? const Color(0xFF059669)
                            : const Color(0xFFD97706),
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 14),
              Text(
                context.tr('cs_confirm_close_with_print_msg'),
                style: const TextStyle(color: Color(0xFF64748B), fontSize: 13),
                textAlign: TextAlign.right,
              ),
              const SizedBox(height: 8),
              Container(
                width: double.infinity,
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: const Color(0xFFF0FDFA),
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: const Color(0xFF99F6E4)),
                ),
                child: const Text(
                  'سيتم ترحيل الفواتير والسندات والتحويلات المخزنية غير المرحلة التابعة لهذه الوردية تلقائياً عند الإغلاق.',
                  style: TextStyle(
                    color: Color(0xFF0F766E),
                    fontSize: 12,
                    fontWeight: FontWeight.w600,
                  ),
                  textAlign: TextAlign.right,
                ),
              ),
            ],
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: Text(context.tr('cs_cancel'),
                style: const TextStyle(color: Color(0xFF64748B))),
          ),
          ElevatedButton(
            onPressed: () => Navigator.pop(ctx, true),
            style: ElevatedButton.styleFrom(
              backgroundColor: const Color(0xFFDC2626),
              foregroundColor: Colors.white,
              elevation: 0,
              shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(10)),
            ),
            child: Text(context.tr('cs_yes_close_shift'),
                style: const TextStyle(fontWeight: FontWeight.bold)),
          ),
        ],
      ),
    );

    if (confirmed != true) return;

    // 1. طباعة تقرير اليومية
    setState(() => _isPrinting = true);
    try {
      final printerService =
          Provider.of<PrinterService>(context, listen: false);
      await printerService.printDailyReport(
        summary: _summary!,
        salesInvoices: _salesInvoices,
        purchaseInvoices: _purchaseInvoices,
        endingCash: endingCash,
      );
    } catch (e) {
      // لا نوقف الإغلاق إذا فشلت الطباعة
      debugPrint('فشل طباعة التقرير: $e');
    }
    setState(() => _isPrinting = false);

    // 2. إغلاق الوردية
    setState(() => _isClosing = true);
    try {
      await shiftProvider.closeShift(shiftId, endingCash);
      if (mounted) {
        AppSnackBar.showSuccess(
            context, '${context.tr('cs_close_success_msg')} ✓');
        // الانتقال لشاشة فتح وردية جديدة
        Navigator.pushAndRemoveUntil(
          context,
          MaterialPageRoute(builder: (context) => const ShiftScreen()),
          (route) => false,
        );
      }
    } catch (e) {
      setState(() => _isClosing = false);
      if (mounted) {
        AppSnackBar.showError(context, e);
      }
    }
  }

  String _formatDateTime(dynamic dt) {
    if (dt == null) return '--';
    try {
      final parsed = DateTime.parse(dt.toString()).toLocal();
      return '${parsed.year}-${parsed.month.toString().padLeft(2, '0')}-${parsed.day.toString().padLeft(2, '0')}  '
          '${parsed.hour.toString().padLeft(2, '0')}:${parsed.minute.toString().padLeft(2, '0')}';
    } catch (_) {
      return dt.toString();
    }
  }

  Widget _buildInfoRow(String label, String value, {Color? valueColor}) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 7),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Expanded(
            flex: 2,
            child: Text(value,
                style: TextStyle(
                  fontSize: 15,
                  fontWeight: FontWeight.bold,
                  color: valueColor ?? const Color(0xFF0F172A),
                )),
          ),
          const SizedBox(width: 8),
          Expanded(
            flex: 3,
            child: Text(label,
                textAlign: TextAlign.right,
                style: const TextStyle(
                    fontSize: 13.5, color: Color(0xFF64748B))),
          ),
        ],
      ),
    );
  }

  Widget _buildCard(
      {required String title, required Widget child, Color? titleColor}) {
    final accent = titleColor ?? const Color(0xFF0F766E);
    return Container(
      margin: const EdgeInsets.symmetric(vertical: 7),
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
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 13),
            decoration: BoxDecoration(
              color: accent.withValues(alpha: 0.07),
              borderRadius:
                  const BorderRadius.vertical(top: Radius.circular(17)),
              border: Border(
                bottom: BorderSide(color: accent.withValues(alpha: 0.16)),
              ),
            ),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.end,
              children: [
                Expanded(
                  child: Text(
                    title,
                    textAlign: TextAlign.right,
                    style: TextStyle(
                      color: accent,
                      fontWeight: FontWeight.bold,
                      fontSize: 15,
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                Container(
                  width: 8,
                  height: 8,
                  decoration: BoxDecoration(
                    color: accent,
                    shape: BoxShape.circle,
                  ),
                ),
              ],
            ),
          ),
          Padding(
            padding: const EdgeInsets.all(16),
            child: child,
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final bool isBusy = _isClosing || _isPrinting;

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
        title: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              padding: const EdgeInsets.all(6),
              decoration: BoxDecoration(
                color: Colors.white.withValues(alpha: 0.18),
                borderRadius: BorderRadius.circular(10),
              ),
              child: const Icon(Icons.lock_clock_rounded,
                  color: Colors.white, size: 20),
            ),
            const SizedBox(width: 10),
            Text(
              context.tr('cs_screen_title'),
              style: const TextStyle(
                  fontWeight: FontWeight.bold, fontSize: 18),
            ),
          ],
        ),
      ),
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 800),
          child: _isLoadingSummary
              ? Center(
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      const CircularProgressIndicator(
                          color: Color(0xFF0D9488)),
                      const SizedBox(height: 16),
                      Text(context.tr('cs_loading_summary'),
                          style: const TextStyle(color: Color(0xFF64748B))),
                    ],
                  ),
                )
              : _errorMessage.isNotEmpty
                  ? Center(
                      child: Padding(
                        padding: const EdgeInsets.all(24),
                        child: Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            Container(
                              padding: const EdgeInsets.all(18),
                              decoration: const BoxDecoration(
                                color: Color(0xFFFEF2F2),
                                shape: BoxShape.circle,
                              ),
                              child: const Icon(Icons.error_outline_rounded,
                                  size: 54, color: Color(0xFFDC2626)),
                            ),
                            const SizedBox(height: 16),
                            Text(_errorMessage,
                                style: const TextStyle(
                                    color: Color(0xFF334155), fontSize: 15),
                                textAlign: TextAlign.center),
                            const SizedBox(height: 20),
                            ElevatedButton.icon(
                              onPressed: _loadSummary,
                              icon: const Icon(Icons.refresh_rounded),
                              label: Text(context.tr('cs_retry')),
                              style: ElevatedButton.styleFrom(
                                  backgroundColor: const Color(0xFF0F766E),
                                  foregroundColor: Colors.white,
                                  elevation: 0,
                                  shape: RoundedRectangleBorder(
                                      borderRadius:
                                          BorderRadius.circular(12))),
                            ),
                          ],
                        ),
                      ),
                    )
                  : SingleChildScrollView(
                      padding: const EdgeInsets.fromLTRB(16, 14, 16, 28),
                      child: Column(
                        children: [
                          // بطاقة معلومات الوردية
                          _buildCard(
                            title: context.tr('cs_shift_info'),
                            titleColor: const Color(0xFF0F766E),
                            child: Column(
                              children: [
                                _buildInfoRow(context.tr('cs_cashier'),
                                    _summary?['UserName'] ?? '-'),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(context.tr('cs_open_time'),
                                    _formatDateTime(_summary?['StartTime'])),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(context.tr('cs_status'),
                                    _summary?['Status'] ?? '-',
                                    valueColor: const Color(0xFF059669)),
                              ],
                            ),
                          ),

                          // بطاقة المبيعات
                          _buildCard(
                            title: context.tr('cs_sales_summary'),
                            titleColor: const Color(0xFF0284C7),
                            child: Column(
                              children: [
                                _buildInfoRow(
                                    context.tr('cs_invoices_count'),
                                    context.tr('cs_invoice_count').replaceAll(
                                        '{count}',
                                        (_summary?['SalesCount'] ?? 0)
                                            .toString())),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_total_sales_label'),
                                    '${_totalSales.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFF0284C7)),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_cash_sales_label'),
                                    '${_totalCashSales.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFF059669)),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_knet_sales_label'),
                                    '${_totalKnetSales.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFF0D9488)),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_credit_sales_label'),
                                    '${_totalRemainder.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFFD97706)),
                              ],
                            ),
                          ),

                          // بطاقة المشتريات
                          _buildCard(
                            title: context.tr('cs_purchases_summary'),
                            titleColor: const Color(0xFFD97706),
                            child: Column(
                              children: [
                                _buildInfoRow(
                                    context.tr('cs_invoices_count'),
                                    context.tr('cs_invoice_count').replaceAll(
                                        '{count}',
                                        (_summary?['PurchasesCount'] ?? 0)
                                            .toString())),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_total_purchases_label'),
                                    '${_totalPurchases.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFFD97706)),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_cash_purchases_label'),
                                    '${_totalCashPurchases.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFFDC2626)),
                                if (_totalNonCashPurchases > 0) ...[
                                  const Divider(
                                      height: 1, color: Color(0xFFF1F5F9)),
                                  _buildInfoRow(
                                      context.tr('cs_non_cash_purchases_label'),
                                      '${_totalNonCashPurchases.toStringAsFixed(3)} KWD',
                                      valueColor: const Color(0xFFB45309)),
                                ],
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_credit_purchases_label'),
                                    '${_totalPurchasesRemainder.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFFD97706)),
                              ],
                            ),
                          ),

                          // بطاقة السندات
                          _buildCard(
                            title: context.tr('cs_vouchers_summary'),
                            titleColor: const Color(0xFF7C3AED),
                            child: Column(
                              children: [
                                _buildInfoRow(
                                    context.tr('cs_total_receipts'),
                                    '${_totalReceiptVouchers.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFF059669)),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_total_payments'),
                                    '${_totalPaymentVouchers.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFFD97706)),
                              ],
                            ),
                          ),

                          // بطاقة تفاصيل طرق الدفع
                          if (_summary?['PaymentTotals'] != null &&
                              (_summary!['PaymentTotals'] as List).isNotEmpty)
                            _buildCard(
                              title: 'تفاصيل طرق الدفع في الوردية',
                              titleColor: const Color(0xFF0F766E),
                              child: Column(
                                children: (_summary!['PaymentTotals'] as List)
                                    .map<Widget>((pt) {
                                  final name =
                                      pt['PaymentMethodName'] ?? 'طريقة دفع';
                                  final amt = _parseD(pt['TotalAmount']);
                                  final isIncome = pt['InvType'] == 'Sales' ||
                                      pt['InvType'] == 'Receipt';
                                  final labelType = isIncome
                                      ? 'تحصيل / مبيعات'
                                      : 'سداد / مشتريات';
                                  final color = isIncome
                                      ? const Color(0xFF059669)
                                      : const Color(0xFFD97706);
                                  return _buildInfoRow('$name ($labelType)',
                                      '${amt.toStringAsFixed(3)} KWD',
                                      valueColor: color);
                                }).toList(),
                              ),
                            ),

                          // بطاقة تسوية وجرد الكاش بالدرج
                          _buildCard(
                            title: context.tr('cs_cash_drawer_calc'),
                            titleColor: const Color(0xFF059669),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.end,
                              children: [
                                _buildInfoRow(context.tr('cs_starting_cash'),
                                    '${_startingCash.toStringAsFixed(3)} KWD'),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(context.tr('cs_add_cash_sales'),
                                    '${_totalCashSales.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFF059669)),
                                const Divider(
                                    height: 1, color: Color(0xFFF1F5F9)),
                                _buildInfoRow(
                                    context.tr('cs_sub_cash_purchases'),
                                    '${_totalCashPurchases.toStringAsFixed(3)} KWD',
                                    valueColor: const Color(0xFFDC2626)),
                                if (_totalReceiptVouchers > 0) ...[
                                  const Divider(
                                      height: 1, color: Color(0xFFF1F5F9)),
                                  _buildInfoRow(context.tr('cs_add_receipts'),
                                      '${_totalReceiptVouchers.toStringAsFixed(3)} KWD',
                                      valueColor: const Color(0xFF059669)),
                                ],
                                if (_totalPaymentVouchers > 0) ...[
                                  const Divider(
                                      height: 1, color: Color(0xFFF1F5F9)),
                                  _buildInfoRow(
                                      context.tr('cs_subtract_payments'),
                                      '${_totalPaymentVouchers.toStringAsFixed(3)} KWD',
                                      valueColor: const Color(0xFFD97706)),
                                ],
                                Container(
                                  margin:
                                      const EdgeInsets.symmetric(vertical: 10),
                                  padding: const EdgeInsets.symmetric(
                                      horizontal: 14, vertical: 11),
                                  decoration: BoxDecoration(
                                    color: const Color(0xFFF0FDFA),
                                    borderRadius: BorderRadius.circular(12),
                                    border: Border.all(
                                        color: const Color(0xFF99F6E4)),
                                  ),
                                  child: Row(
                                    mainAxisAlignment:
                                        MainAxisAlignment.spaceBetween,
                                    children: [
                                      Text(
                                        '${_expectedCash.toStringAsFixed(3)} KWD',
                                        style: const TextStyle(
                                          color: Color(0xFF0F766E),
                                          fontWeight: FontWeight.bold,
                                          fontSize: 16,
                                        ),
                                      ),
                                      const SizedBox(width: 8),
                                      Expanded(
                                        child: Text(
                                            '= ${context.tr('cs_expected_cash')}',
                                            textAlign: TextAlign.right,
                                            style: const TextStyle(
                                                color: Color(0xFF0F766E),
                                                fontWeight: FontWeight.w600,
                                                fontSize: 14)),
                                      ),
                                    ],
                                  ),
                                ),
                                Text(
                                  context.tr('cs_enter_actual_cash_hint'),
                                  textAlign: TextAlign.right,
                                  style: const TextStyle(
                                      color: Color(0xFF475569),
                                      fontSize: 13,
                                      fontWeight: FontWeight.w600),
                                ),
                                const SizedBox(height: 8),
                                NumericMathBox(
                                  controller: _cashController,
                                  decimalPlaces: 3,
                                  textAlign: TextAlign.right,
                                  style: const TextStyle(
                                      color: Color(0xFF0F172A),
                                      fontSize: 20,
                                      fontWeight: FontWeight.bold),
                                  decoration: InputDecoration(
                                    hintText: '0.000',
                                    hintStyle: const TextStyle(
                                        color: Color(0xFF94A3B8)),
                                    prefixText: 'KWD  ',
                                    prefixStyle: const TextStyle(
                                        color: Color(0xFF64748B),
                                        fontWeight: FontWeight.w600),
                                    filled: true,
                                    fillColor: const Color(0xFFF8FAFC),
                                    border: OutlineInputBorder(
                                      borderRadius: BorderRadius.circular(14),
                                      borderSide: const BorderSide(
                                          color: Color(0xFFE2E8F0)),
                                    ),
                                    enabledBorder: OutlineInputBorder(
                                      borderRadius: BorderRadius.circular(14),
                                      borderSide: const BorderSide(
                                          color: Color(0xFFE2E8F0)),
                                    ),
                                    focusedBorder: OutlineInputBorder(
                                      borderRadius: BorderRadius.circular(14),
                                      borderSide: const BorderSide(
                                          color: Color(0xFF0D9488), width: 1.5),
                                    ),
                                  ),
                                  onValueChanged: (_) => setState(() {}),
                                ),
                                const SizedBox(height: 12),
                                // الفرق
                                AnimatedContainer(
                                  duration: const Duration(milliseconds: 300),
                                  padding: const EdgeInsets.symmetric(
                                      horizontal: 14, vertical: 11),
                                  decoration: BoxDecoration(
                                    color: _difference.abs() < 0.001
                                        ? const Color(0xFFECFDF5)
                                        : const Color(0xFFFFF7ED),
                                    borderRadius: BorderRadius.circular(12),
                                    border: Border.all(
                                      color: _difference.abs() < 0.001
                                          ? const Color(0xFFA7F3D0)
                                          : const Color(0xFFFED7AA),
                                    ),
                                  ),
                                  child: Row(
                                    mainAxisAlignment:
                                        MainAxisAlignment.spaceBetween,
                                    children: [
                                      Text(
                                        '${_difference >= 0 ? '+' : ''}${_difference.toStringAsFixed(3)} KWD',
                                        style: TextStyle(
                                          color: _difference.abs() < 0.001
                                              ? const Color(0xFF059669)
                                              : const Color(0xFFD97706),
                                          fontWeight: FontWeight.bold,
                                          fontSize: 16,
                                        ),
                                      ),
                                      const SizedBox(width: 8),
                                      Expanded(
                                        child: Text(
                                            context.tr('cs_difference'),
                                            textAlign: TextAlign.right,
                                            style: const TextStyle(
                                                color: Color(0xFF475569),
                                                fontWeight: FontWeight.w600,
                                                fontSize: 14)),
                                      ),
                                    ],
                                  ),
                                ),
                              ],
                            ),
                          ),

                          const SizedBox(height: 14),

                          // زر الإغلاق
                          SizedBox(
                            width: double.infinity,
                            height: 54,
                            child: ElevatedButton.icon(
                              onPressed: isBusy ? null : _confirmAndClose,
                              icon: isBusy
                                  ? const SizedBox(
                                      width: 20,
                                      height: 20,
                                      child: CircularProgressIndicator(
                                          strokeWidth: 2, color: Colors.white),
                                    )
                                  : const Icon(Icons.lock_outline_rounded),
                              label: Text(
                                _isPrinting
                                    ? context.tr('cs_printing')
                                    : _isClosing
                                        ? context.tr('cs_closing')
                                        : context.tr('cs_close_print_btn'),
                                style: const TextStyle(
                                    fontSize: 16.5,
                                    fontWeight: FontWeight.bold),
                              ),
                              style: ElevatedButton.styleFrom(
                                backgroundColor: const Color(0xFFDC2626),
                                foregroundColor: Colors.white,
                                elevation: 0,
                                shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(14)),
                              ),
                            ),
                          ),
                          const SizedBox(height: 20),
                        ],
                      ),
                    ),
        ),
      ),
    );
  }
}
