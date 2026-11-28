import '../providers/settings_provider.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../services/api_service.dart';
import '../providers/auth_provider.dart';
import '../services/printer_service.dart';
import '../providers/shift_provider.dart';
import '../providers/pos_provider.dart';
import '../providers/voucher_provider.dart';
import '../core/localization/app_localizations.dart';
import '../core/utils/app_snackbar.dart';
import '../errors/snap_message_service.dart';
import 'pos_screen.dart';

double _parseDouble(dynamic value) {
  if (value == null) return 0.0;
  if (value is num) return value.toDouble();
  if (value is String) return double.tryParse(value) ?? 0.0;
  return 0.0;
}

String _formatTime(String? dateStr) {
  if (dateStr == null || dateStr.isEmpty) return '--:--';
  try {
    final parsed = DateTime.parse(dateStr).toLocal();
    final hour = parsed.hour;
    final minute = parsed.minute.toString().padLeft(2, '0');
    final ampm = hour >= 12 ? 'PM' : 'AM';
    final displayHour = hour > 12 ? hour - 12 : (hour == 0 ? 12 : hour);
    return '${displayHour.toString().padLeft(2, '0')}:$minute $ampm';
  } catch (_) {
    return dateStr.split('T').last.substring(0, 5);
  }
}

class DailyInvoicesScreen extends StatefulWidget {
  const DailyInvoicesScreen({super.key});

  @override
  State<DailyInvoicesScreen> createState() => _DailyInvoicesScreenState();
}

class _DailyInvoicesScreenState extends State<DailyInvoicesScreen> {
  bool _isLoading = true;
  String _errorMessage = '';
  List<dynamic> _salesInvoices = [];
  List<dynamic> _purchaseInvoices = [];
  List<dynamic> _receiptVouchers = [];
  List<dynamic> _paymentVouchers = [];

  double _totalSalesAmount = 0.0;
  double _totalPurchasesAmount = 0.0;
  double _totalReceiptAmount = 0.0;
  double _totalPaymentAmount = 0.0;

  @override
  void initState() {
    super.initState();
    _fetchDailyData();
  }

  Future<void> _fetchDailyData() async {
    setState(() {
      _isLoading = true;
      _errorMessage = '';
    });

    try {
      final apiService = Provider.of<ApiService>(context, listen: false);
      final shiftProvider = Provider.of<ShiftProvider>(context, listen: false);

      final shiftId = shiftProvider.shiftId;

      // Fetch Sales and Purchase invoices filtered by the shift ID
      final results = await Future.wait([
        apiService.getInvoices(type: 'Sales', shiftId: shiftId),
        apiService.getInvoices(type: 'Purchase', shiftId: shiftId),
      ]);

      final shiftSummary = await shiftProvider.fetchShiftSummary();
      final List<dynamic> allVouchers =
          shiftSummary != null && shiftSummary['Vouchers'] != null
              ? List<dynamic>.from(shiftSummary['Vouchers'])
              : [];

      final salesRes = results[0];
      final purchaseRes = results[1];

      if (salesRes.statusCode == 200 && purchaseRes.statusCode == 200) {
        final List<dynamic> allSales = salesRes.data ?? [];
        final List<dynamic> allPurchases = purchaseRes.data ?? [];

        List<dynamic> todaySales;
        List<dynamic> todayPurchases;

        if (shiftId != null) {
          // Stored procedure sp_Invoice_GetAll_Pos already filtered by shift ID!
          todaySales = allSales;
          todayPurchases = allPurchases;
        } else {
          // Fallback: Filter for today's invoices only if no active shift exists
          final now = DateTime.now();
          final todayStr =
              '${now.year}-${now.month.toString().padLeft(2, '0')}-${now.day.toString().padLeft(2, '0')}';

          todaySales = allSales.where((inv) {
            final dateStr = inv['InvDate']?.toString() ?? '';
            return dateStr.startsWith(todayStr);
          }).toList();

          todayPurchases = allPurchases.where((inv) {
            final dateStr = inv['InvDate']?.toString() ?? '';
            return dateStr.startsWith(todayStr);
          }).toList();
        }

        // Calculate Sums
        double salesSum = 0.0;
        for (var inv in todaySales) {
          salesSum += _parseDouble(inv['NetAmount']);
        }

        double purchasesSum = 0.0;
        for (var inv in todayPurchases) {
          purchasesSum += _parseDouble(inv['NetAmount']);
        }

        // Process Vouchers
        List<dynamic> receiptVouchers =
            allVouchers.where((v) => v['VoucherType'] == 'Receipt').toList();
        List<dynamic> paymentVouchers =
            allVouchers.where((v) => v['VoucherType'] == 'Payment').toList();

        double receiptSum = 0.0;
        for (var v in receiptVouchers) {
          receiptSum += _parseDouble(v['Amount']);
        }

        double paymentSum = 0.0;
        for (var v in paymentVouchers) {
          paymentSum += _parseDouble(v['Amount']);
        }

        if (!mounted) return;
        setState(() {
          _salesInvoices = todaySales;
          _purchaseInvoices = todayPurchases;
          _receiptVouchers = receiptVouchers;
          _paymentVouchers = paymentVouchers;

          _totalSalesAmount = salesSum;
          _totalPurchasesAmount = purchasesSum;
          _totalReceiptAmount = receiptSum;
          _totalPaymentAmount = paymentSum;
          _isLoading = false;
        });
      } else {
        if (!mounted) return;
        setState(() {
          _errorMessage = context.tr('di_fetch_error');
          _isLoading = false;
        });
      }
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _errorMessage =
            context.tr('di_error_loading').replaceAll('{error}', e.toString());
        _isLoading = false;
      });
    }
  }



  void _showInvoiceDetails(int invId) async {
    await showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (context) {
        return _InvoiceDetailsBottomSheet(invId: invId);
      },
    );
    _fetchDailyData(); // Refresh daily report totals and lists on sheet dismissal
  }

  @override
  Widget build(BuildContext context) {
    final authProvider = Provider.of<AuthProvider>(context);
    final posProvider = Provider.of<PosProvider>(context);
    final voucherProvider = Provider.of<VoucherProvider>(context);

    final offlineInvoices = posProvider.offlineInvoices;
    final offlineVouchers = voucherProvider.offlineVouchers;
    final bool hasOfflineData =
        offlineInvoices.isNotEmpty || offlineVouchers.isNotEmpty;

    final now = DateTime.now();
    final todayFormatted =
        '${now.year}/${now.month.toString().padLeft(2, '0')}/${now.day.toString().padLeft(2, '0')}';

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
              child: const Icon(Icons.assessment_rounded,
                  color: Colors.white, size: 20),
            ),
            const SizedBox(width: 10),
            Text(
              context.tr('di_screen_title'),
              style: const TextStyle(
                  fontWeight: FontWeight.bold, fontSize: 18),
            ),
          ],
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh_rounded),
            onPressed: _fetchDailyData,
          ),
        ],
      ),
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 850),
          child: _isLoading
              ? const Center(
                  child: CircularProgressIndicator(color: Color(0xFF0D9488)))
              : _errorMessage.isNotEmpty
                  ? Center(
                      child: Padding(
                        padding: const EdgeInsets.all(24.0),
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
                        Text(
                          _errorMessage,
                          style: const TextStyle(
                              color: Color(0xFF334155), fontSize: 15),
                          textAlign: TextAlign.center,
                        ),
                        const SizedBox(height: 20),
                        ElevatedButton.icon(
                          onPressed: _fetchDailyData,
                          icon: const Icon(Icons.refresh_rounded),
                          label: Text(context.tr('di_print_button')),
                          style: ElevatedButton.styleFrom(
                            backgroundColor: const Color(0xFF0F766E),
                            foregroundColor: Colors.white,
                            elevation: 0,
                            shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(12),
                            ),
                          ),
                        )
                      ],
                    ),
                  ),
                )
              : Column(
                  children: [
                    Expanded(
                      child: SingleChildScrollView(
                        child: Column(
                          children: [
                            // Cashier Info Header Banner
                            Container(
                              width: double.infinity,
                              margin: const EdgeInsets.fromLTRB(16, 16, 16, 10),
                              padding: const EdgeInsets.all(16),
                              decoration: BoxDecoration(
                                color: Colors.white,
                                borderRadius: BorderRadius.circular(18),
                                border:
                                    Border.all(color: const Color(0xFFE2E8F0)),
                                boxShadow: [
                                  BoxShadow(
                                    color: const Color(0xFF0F172A)
                                        .withValues(alpha: 0.04),
                                    blurRadius: 12,
                                    offset: const Offset(0, 4),
                                  )
                                ],
                              ),
                              child: Row(
                                mainAxisAlignment:
                                    MainAxisAlignment.spaceBetween,
                                children: [
                                  Row(
                                    children: [
                                      Container(
                                        padding: const EdgeInsets.all(10),
                                        decoration: BoxDecoration(
                                          color: const Color(0xFFF0FDFA),
                                          borderRadius:
                                              BorderRadius.circular(12),
                                        ),
                                        child: const Icon(Icons.person_rounded,
                                            color: Color(0xFF0F766E), size: 22),
                                      ),
                                      const SizedBox(width: 12),
                                      Column(
                                        crossAxisAlignment:
                                            CrossAxisAlignment.start,
                                        children: [
                                          const Text(
                                            'المستخدم الحالي',
                                            style: TextStyle(
                                                color: Color(0xFF64748B),
                                                fontSize: 12),
                                          ),
                                          Text(
                                            authProvider.username ??
                                                'غير معروف',
                                            style: const TextStyle(
                                              color: Color(0xFF0F172A),
                                              fontSize: 16,
                                              fontWeight: FontWeight.bold,
                                            ),
                                          ),
                                        ],
                                      ),
                                    ],
                                  ),
                                  Container(
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 12, vertical: 8),
                                    decoration: BoxDecoration(
                                      color: const Color(0xFFF0FDFA),
                                      borderRadius: BorderRadius.circular(12),
                                      border: Border.all(
                                          color: const Color(0xFFCCFBF1)),
                                    ),
                                    child: Column(
                                      crossAxisAlignment:
                                          CrossAxisAlignment.end,
                                      children: [
                                        const Text(
                                          'تاريخ التقرير',
                                          style: TextStyle(
                                              color: Color(0xFF64748B),
                                              fontSize: 11),
                                        ),
                                        Text(
                                          todayFormatted,
                                          style: const TextStyle(
                                            color: Color(0xFF0F766E),
                                            fontSize: 15,
                                            fontWeight: FontWeight.bold,
                                            letterSpacing: 1.0,
                                          ),
                                        ),
                                      ],
                                    ),
                                  )
                                ],
                              ),
                            ),

                            if (hasOfflineData)
                              _buildOfflineDataSection(
                                  offlineInvoices, offlineVouchers),

                            // 1. Purchases Section (TOP)
                            _buildCategorySection(
                              title: context.tr('di_purchase_invoices'),
                              icon: Icons.shopping_basket_rounded,
                              accentColor: const Color(0xFFD97706),
                              invoices: _purchaseInvoices,
                              totalAmount: _totalPurchasesAmount,
                            ),

                            // Decorative Split Divider with Label
                            Padding(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 16, vertical: 8),
                              child: Row(
                                children: [
                                  const Expanded(
                                      child: Divider(
                                          color: Color(0xFFCBD5E1),
                                          thickness: 1)),
                                  Padding(
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 12.0),
                                    child: Container(
                                      padding: const EdgeInsets.symmetric(
                                          horizontal: 14, vertical: 5),
                                      decoration: BoxDecoration(
                                        color: Colors.white,
                                        borderRadius: BorderRadius.circular(20),
                                        border: Border.all(
                                            color: const Color(0xFFE2E8F0)),
                                      ),
                                      child: FittedBox(
                                        fit: BoxFit.scaleDown,
                                        child: Text(
                                          context.tr('di_daily_financial_split'),
                                          style: const TextStyle(
                                              color: Color(0xFF475569),
                                              fontSize: 11,
                                              fontWeight: FontWeight.bold),
                                        ),
                                      ),
                                    ),
                                  ),
                                  const Expanded(
                                      child: Divider(
                                          color: Color(0xFFCBD5E1),
                                          thickness: 1)),
                                ],
                              ),
                            ),

                            // 2. Sales Section
                            _buildCategorySection(
                              title: context.tr('di_sales_invoices'),
                              icon: Icons.point_of_sale_rounded,
                              accentColor: const Color(0xFF0284C7),
                              invoices: _salesInvoices,
                              totalAmount: _totalSalesAmount,
                            ),

                            // Decorative Split Divider with Label
                            Padding(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 16, vertical: 8),
                              child: Row(
                                children: [
                                  const Expanded(
                                      child: Divider(
                                          color: Color(0xFFCBD5E1),
                                          thickness: 1)),
                                  Padding(
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 12.0),
                                    child: Container(
                                      padding: const EdgeInsets.symmetric(
                                          horizontal: 14, vertical: 5),
                                      decoration: BoxDecoration(
                                        color: Colors.white,
                                        borderRadius: BorderRadius.circular(20),
                                        border: Border.all(
                                            color: const Color(0xFFE2E8F0)),
                                      ),
                                      child: FittedBox(
                                        fit: BoxFit.scaleDown,
                                        child: Text(
                                          context.tr('di_shift_financial_vouchers'),
                                          style: const TextStyle(
                                              color: Color(0xFF475569),
                                              fontSize: 11,
                                              fontWeight: FontWeight.bold),
                                        ),
                                      ),
                                    ),
                                  ),
                                  const Expanded(
                                      child: Divider(
                                          color: Color(0xFFCBD5E1),
                                          thickness: 1)),
                                ],
                              ),
                            ),

                            // 3. Receipt Vouchers
                            _buildVoucherSection(
                              title: context.tr('di_receipt_vouchers'),
                              icon: Icons.download_rounded,
                              accentColor: const Color(0xFF059669),
                              vouchers: _receiptVouchers,
                              totalAmount: _totalReceiptAmount,
                            ),

                            // 4. Payment Vouchers
                            _buildVoucherSection(
                              title: context.tr('di_payment_vouchers'),
                              icon: Icons.upload_rounded,
                              accentColor: const Color(0xFFBE123C),
                              vouchers: _paymentVouchers,
                              totalAmount: _totalPaymentAmount,
                            ),
                            const SizedBox(height: 12),
                          ],
                        ),
                      ),
                    ),

                    // Net cash flow footer Summary (Pinned to the bottom)
                    _buildSummaryFooter(),
                  ],
                ),
          ),
        ),
    );
  }

  Widget _buildOfflineDataSection(List<Map<String, dynamic>> invoices,
      List<Map<String, dynamic>> vouchers) {
    return Container(
      margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: const Color(0xFFFCA5A5)),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFFDC2626).withValues(alpha: 0.06),
            blurRadius: 10,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
            decoration: const BoxDecoration(
              color: Color(0xFFFEF2F2),
              borderRadius: BorderRadius.only(
                topLeft: Radius.circular(17),
                topRight: Radius.circular(17),
              ),
              border: Border(bottom: BorderSide(color: Color(0xFFFECACA))),
            ),
            child: Row(
              children: [
                const Icon(Icons.sync_problem_rounded,
                    color: Color(0xFFDC2626), size: 20),
                const SizedBox(width: 8),
                const Text(
                  'بيانات معلقة (غير متزامنة)',
                  style: TextStyle(
                    color: Color(0xFFB91C1C),
                    fontSize: 14.5,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                const Spacer(),
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 10, vertical: 3),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(10),
                    border: Border.all(color: const Color(0xFFFECACA)),
                  ),
                  child: Text(
                    '${invoices.length} فاتورة | ${vouchers.length} سند',
                    style: const TextStyle(
                        color: Color(0xFFB91C1C),
                        fontSize: 12,
                        fontWeight: FontWeight.w600),
                  ),
                ),
              ],
            ),
          ),
          if (invoices.isNotEmpty)
            ...invoices.map((inv) => ListTile(
                  leading: const CircleAvatar(
                    backgroundColor: Color(0xFFFFF7ED),
                    child: Icon(Icons.receipt_long_rounded,
                        color: Color(0xFFD97706), size: 20),
                  ),
                  title: Text(
                      'فاتورة (${inv['type'] == 'Sales' ? 'مبيعات' : 'مشتريات'})',
                      style: const TextStyle(
                          color: Color(0xFF0F172A),
                          fontSize: 13.5,
                          fontWeight: FontWeight.w600)),
                  subtitle: Text(
                      'الصافي: ${_parseDouble(inv['total_amount']).toStringAsFixed(3)}',
                      style: const TextStyle(
                          color: Color(0xFF64748B), fontSize: 12)),
                  trailing: const Icon(Icons.cloud_off_rounded,
                      color: Color(0xFFDC2626), size: 18),
                )),
          if (vouchers.isNotEmpty)
            ...vouchers.map((v) => ListTile(
                  leading: const CircleAvatar(
                    backgroundColor: Color(0xFFF3E8FF),
                    child: Icon(Icons.receipt_rounded,
                        color: Color(0xFF7C3AED), size: 20),
                  ),
                  title: Text(
                      'سند (${v['VoucherType'] == 'Receipt' ? 'قبض' : 'صرف'})',
                      style: const TextStyle(
                          color: Color(0xFF0F172A),
                          fontSize: 13.5,
                          fontWeight: FontWeight.w600)),
                  subtitle: Text(
                      'المبلغ: ${_parseDouble(v['TotalAmount']).toStringAsFixed(3)}',
                      style: const TextStyle(
                          color: Color(0xFF64748B), fontSize: 12)),
                  trailing: const Icon(Icons.cloud_off_rounded,
                      color: Color(0xFFDC2626), size: 18),
                )),
        ],
      ),
    );
  }

  Widget _buildCategorySection({
    required String title,
    required IconData icon,
    required Color accentColor,
    required List<dynamic> invoices,
    required double totalAmount,
  }) {
    return Container(
      margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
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
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // Section header banner
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 13),
            decoration: BoxDecoration(
              color: accentColor.withValues(alpha: 0.08),
              borderRadius: const BorderRadius.only(
                topLeft: Radius.circular(17),
                topRight: Radius.circular(17),
              ),
              border: Border(
                  bottom:
                      BorderSide(color: accentColor.withValues(alpha: 0.2))),
            ),
            child: Row(
              children: [
                Icon(icon, color: accentColor, size: 20),
                const SizedBox(width: 8),
                Expanded(
                  child: Text(
                    title,
                    style: TextStyle(
                      color: accentColor,
                      fontSize: 15,
                      fontWeight: FontWeight.bold,
                    ),
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
                const SizedBox(width: 8),
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 10, vertical: 3),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(10),
                    border:
                        Border.all(color: accentColor.withValues(alpha: 0.25)),
                  ),
                  child: Text(
                    '${invoices.length} فواتير',
                    style: TextStyle(
                        color: accentColor,
                        fontSize: 12,
                        fontWeight: FontWeight.bold),
                  ),
                ),
              ],
            ),
          ),

          // Invoices List - Expands dynamically down based on contents
          invoices.isEmpty
              ? Container(
                  padding: const EdgeInsets.symmetric(vertical: 34),
                  width: double.infinity,
                  child: Center(
                      child: Text(context.tr('di_no_invoices'),
                          style: const TextStyle(
                              color: Color(0xFF94A3B8), fontSize: 15))))
              : ListView.separated(
                  shrinkWrap: true,
                  physics: const NeverScrollableScrollPhysics(),
                  padding: const EdgeInsets.all(10),
                  itemCount: invoices.length,
                  separatorBuilder: (context, index) =>
                      const Divider(color: Color(0xFFF1F5F9), height: 1),
                  itemBuilder: (context, index) {
                    final inv = invoices[index];
                    final int invId = inv['InvID'] ?? 0;
                    final String partnerName =
                        inv['PartnerName'] ?? 'عميل افتراضي';
                    final double netAmount = _parseDouble(inv['NetAmount']);
                    final double paidAmount = _parseDouble(inv['PaidAmount']);
                    final String timeFormatted = _formatTime(inv['InvDate']);
                    final bool isCredit = paidAmount < netAmount;

                    return InkWell(
                      onTap: () => _showInvoiceDetails(invId),
                      borderRadius: BorderRadius.circular(12),
                      child: Padding(
                        padding: const EdgeInsets.symmetric(
                            vertical: 10, horizontal: 8),
                        child: Row(
                          children: [
                            // Time indicator
                            Container(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 8, vertical: 5),
                              decoration: BoxDecoration(
                                color: const Color(0xFFF1F5F9),
                                borderRadius: BorderRadius.circular(8),
                              ),
                              child: Text(
                                timeFormatted,
                                style: const TextStyle(
                                    color: Color(0xFF64748B),
                                    fontSize: 11,
                                    fontWeight: FontWeight.w600),
                              ),
                            ),
                            const SizedBox(width: 12),

                            // Inv ID and partner
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Row(
                                    children: [
                                      Expanded(
                                        child: Text(
                                          context.tr('di_invoice_no').replaceAll(
                                              '{id}', invId.toString()),
                                          style: const TextStyle(
                                            color: Color(0xFF0F172A),
                                            fontWeight: FontWeight.bold,
                                            fontSize: 14,
                                          ),
                                          overflow: TextOverflow.ellipsis,
                                        ),
                                      ),
                                      if (isCredit) ...[
                                        const SizedBox(width: 8),
                                        Container(
                                          padding: const EdgeInsets.symmetric(
                                              horizontal: 7, vertical: 2),
                                          decoration: BoxDecoration(
                                            color: const Color(0xFFFEF2F2),
                                            borderRadius:
                                                BorderRadius.circular(6),
                                            border: Border.all(
                                                color: const Color(0xFFFECACA),
                                                width: 0.8),
                                          ),
                                          child: const Text(
                                            'آجل',
                                            style: TextStyle(
                                                color: Color(0xFFDC2626),
                                                fontSize: 10,
                                                fontWeight: FontWeight.bold),
                                          ),
                                        )
                                      ] else ...[
                                        const SizedBox(width: 8),
                                        Container(
                                          padding: const EdgeInsets.symmetric(
                                              horizontal: 7, vertical: 2),
                                          decoration: BoxDecoration(
                                            color: const Color(0xFFECFDF5),
                                            borderRadius:
                                                BorderRadius.circular(6),
                                            border: Border.all(
                                                color: const Color(0xFFA7F3D0),
                                                width: 0.8),
                                          ),
                                          child: const Text(
                                            'نقدي / مدفوع',
                                            style: TextStyle(
                                                color: Color(0xFF059669),
                                                fontSize: 10,
                                                fontWeight: FontWeight.bold),
                                          ),
                                        )
                                      ]
                                    ],
                                  ),
                                  const SizedBox(height: 4),
                                  Text(
                                    partnerName,
                                    style: const TextStyle(
                                        color: Color(0xFF64748B), fontSize: 12),
                                    overflow: TextOverflow.ellipsis,
                                  ),
                                ],
                              ),
                            ),

                            // Amount column
                            Column(
                              crossAxisAlignment: CrossAxisAlignment.end,
                              children: [
                                Text(
                                  netAmount.toStringAsFixed(3),
                                  style: TextStyle(
                                    color: isCredit
                                        ? const Color(0xFFD97706)
                                        : const Color(0xFF059669),
                                    fontWeight: FontWeight.bold,
                                    fontSize: 14.5,
                                  ),
                                ),
                                const SizedBox(height: 3),
                                Text(
                                  paidAmount == netAmount
                                      ? 'مدفوع بالكامل'
                                      : 'متبقي آجل: ${(netAmount - paidAmount).toStringAsFixed(3)}',
                                  style: TextStyle(
                                    color: paidAmount == netAmount
                                        ? const Color(0xFF059669)
                                        : const Color(0xFFDC2626),
                                    fontSize: 10.5,
                                    fontWeight: paidAmount == netAmount
                                        ? FontWeight.w500
                                        : FontWeight.bold,
                                  ),
                                )
                              ],
                            ),
                          ],
                        ),
                      ),
                    );
                  },
                ),

          // Total glow box footer inside category
          Container(
            width: double.infinity,
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
            decoration: const BoxDecoration(
              color: Color(0xFFF8FAFC),
              borderRadius: BorderRadius.only(
                bottomLeft: Radius.circular(17),
                bottomRight: Radius.circular(17),
              ),
              border: Border(top: BorderSide(color: Color(0xFFE2E8F0))),
            ),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                const Text(
                  'المجموع المالي للمعاملات',
                  style: TextStyle(
                      color: Color(0xFF64748B),
                      fontSize: 12.5,
                      fontWeight: FontWeight.w600),
                ),
                Text(
                  '${totalAmount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                  style: TextStyle(
                    color: accentColor,
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ],
            ),
          )
        ],
      ),
    );
  }

  Widget _buildVoucherSection({
    required String title,
    required IconData icon,
    required Color accentColor,
    required List<dynamic> vouchers,
    required double totalAmount,
  }) {
    return Container(
      margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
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
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 13),
            decoration: BoxDecoration(
              color: accentColor.withValues(alpha: 0.08),
              borderRadius: const BorderRadius.only(
                topLeft: Radius.circular(17),
                topRight: Radius.circular(17),
              ),
              border: Border(
                  bottom:
                      BorderSide(color: accentColor.withValues(alpha: 0.2))),
            ),
            child: Row(
              children: [
                Icon(icon, color: accentColor, size: 20),
                const SizedBox(width: 8),
                Expanded(
                  child: Text(
                    title,
                    style: TextStyle(
                        color: accentColor,
                        fontSize: 15,
                        fontWeight: FontWeight.bold),
                    overflow: TextOverflow.ellipsis,
                  ),
                ),
                const SizedBox(width: 8),
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 10, vertical: 3),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(10),
                    border:
                        Border.all(color: accentColor.withValues(alpha: 0.25)),
                  ),
                  child: Text('${vouchers.length} سندات',
                      style: TextStyle(
                          color: accentColor,
                          fontSize: 12,
                          fontWeight: FontWeight.bold)),
                ),
              ],
            ),
          ),
          vouchers.isEmpty
              ? Container(
                  padding: const EdgeInsets.symmetric(vertical: 24),
                  width: double.infinity,
                  child: Center(
                      child: Text(context.tr('di_no_invoices'),
                          style: const TextStyle(
                              color: Color(0xFF94A3B8), fontSize: 15))))
              : ListView.separated(
                  shrinkWrap: true,
                  physics: const NeverScrollableScrollPhysics(),
                  itemCount: vouchers.length,
                  separatorBuilder: (ctx, idx) =>
                      const Divider(color: Color(0xFFF1F5F9), height: 1),
                  itemBuilder: (ctx, idx) {
                    final v = vouchers[idx];
                    final amount = _parseDouble(v['Amount']);
                    return ListTile(
                      contentPadding: const EdgeInsets.symmetric(
                          horizontal: 16, vertical: 4),
                      onTap: () => _showVoucherDetails(v),
                      title: Text(
                        context
                            .tr('di_voucher_no')
                            .replaceAll('{id}', v['VoucherID'].toString()),
                        style: const TextStyle(
                            color: Color(0xFF0F172A),
                            fontWeight: FontWeight.bold,
                            fontSize: 14),
                      ),
                      subtitle: Text(
                        '${_formatTime(v['VoucherDate'])} | ${v['AccountName'] ?? '-'}',
                        style: const TextStyle(
                            color: Color(0xFF64748B), fontSize: 12),
                      ),
                      trailing: Text(
                        amount.toStringAsFixed(3),
                        style: TextStyle(
                            color: accentColor,
                            fontWeight: FontWeight.bold,
                            fontSize: 14.5),
                      ),
                    );
                  },
                ),
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
            decoration: const BoxDecoration(
              color: Color(0xFFF8FAFC),
              borderRadius: BorderRadius.only(
                bottomLeft: Radius.circular(17),
                bottomRight: Radius.circular(17),
              ),
              border: Border(top: BorderSide(color: Color(0xFFE2E8F0))),
            ),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                const Text('إجمالي السندات:',
                    style: TextStyle(
                        color: Color(0xFF64748B),
                        fontSize: 13,
                        fontWeight: FontWeight.w600)),
                Text(
                  '${totalAmount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                  style: TextStyle(
                      color: accentColor,
                      fontWeight: FontWeight.bold,
                      fontSize: 16),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  void _showVoucherDetails(Map<String, dynamic> voucher) {
    final amount = _parseDouble(voucher['Amount']);
    final vType = voucher['VoucherType'] == 'Receipt' ? 'سند قبض' : 'سند صرف';
    final accountName = voucher['AccountName'] ?? '-';
    final partnerName = voucher['PartnerName'] ?? 'بدون شريك';
    final date = _formatTime(voucher['VoucherDate']);
    final desc = voucher['Description']?.toString() ?? '';

    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.white,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
      ),
      builder: (ctx) => Padding(
        padding: EdgeInsets.only(
          bottom: MediaQuery.of(ctx).viewInsets.bottom + 24.0,
          left: 24.0,
          right: 24.0,
          top: 16.0,
        ),
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Center(
                child: Container(
                  width: 44,
                  height: 4,
                  decoration: BoxDecoration(
                    color: const Color(0xFFCBD5E1),
                    borderRadius: BorderRadius.circular(8),
                  ),
                ),
              ),
              const SizedBox(height: 12),
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Text(
                    'تفاصيل $vType #${voucher['VoucherID']}',
                    style: const TextStyle(
                        color: Color(0xFF0F172A),
                        fontSize: 18,
                        fontWeight: FontWeight.bold),
                  ),
                  IconButton(
                    icon: const Icon(Icons.close_rounded,
                        color: Color(0xFF64748B)),
                    onPressed: () => Navigator.pop(ctx),
                  ),
                ],
              ),
              const Divider(color: Color(0xFFE2E8F0)),
              const SizedBox(height: 8),
              _buildDetailRow('تاريخ السند', date),
              _buildDetailRow('الاسم (الشريك)', partnerName),
              _buildDetailRow('طريقة السداد', accountName),
              _buildDetailRow('ملاحظات', desc.isEmpty ? 'لا يوجد' : desc),
              const SizedBox(height: 16),
              Container(
                padding: const EdgeInsets.all(14),
                decoration: BoxDecoration(
                  color: const Color(0xFFF0FDFA),
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(color: const Color(0xFF99F6E4)),
                ),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    const Text('المبلغ الإجمالي',
                        style: TextStyle(
                            color: Color(0xFF0F766E),
                            fontSize: 15,
                            fontWeight: FontWeight.w600)),
                    Text(
                        '${amount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                        style: const TextStyle(
                            color: Color(0xFF0F766E),
                            fontSize: 18,
                            fontWeight: FontWeight.bold)),
                  ],
                ),
              ),
              const SizedBox(height: 20),
              SizedBox(
                width: double.infinity,
                height: 50,
                child: ElevatedButton.icon(
                  icon: const Icon(Icons.print_rounded),
                  label: const Text('إعادة طباعة السند',
                      style:
                          TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFF0F766E),
                    foregroundColor: Colors.white,
                    elevation: 0,
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(14)),
                  ),
                  onPressed: () async {
                    try {
                      final apiService =
                          Provider.of<ApiService>(context, listen: false);
                      final printer =
                          Provider.of<PrinterService>(context, listen: false);

                      final res = await apiService
                          .getVoucherAllocations(voucher['VoucherID']);
                      List<Map<String, dynamic>> allocs = [];
                      if (res.statusCode == 200 && res.data != null) {
                        allocs = List<Map<String, dynamic>>.from(res.data);
                      }

                      await printer.printVoucher(voucher, allocs);
                    } catch (e) {
                      print("Error fetching allocations: $e");
                      final printer =
                          Provider.of<PrinterService>(context, listen: false);
                      await printer.printVoucher(voucher, []);
                    }
                    if (ctx.mounted) Navigator.pop(ctx);
                  },
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildDetailRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 6),
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          Text(label,
              style: const TextStyle(color: Color(0xFF64748B), fontSize: 14)),
          Text(value,
              style: const TextStyle(
                  color: Color(0xFF0F172A),
                  fontSize: 14,
                  fontWeight: FontWeight.bold)),
        ],
      ),
    );
  }

  Widget _buildSummaryFooter() {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 14),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: const BorderRadius.only(
          topLeft: Radius.circular(24),
          topRight: Radius.circular(24),
        ),
        border: const Border(top: BorderSide(color: Color(0xFFE2E8F0))),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.06),
            blurRadius: 16,
            offset: const Offset(0, -4),
          )
        ],
      ),
      child: SafeArea(
        top: false,
        child: Column(
          children: [
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                _buildSummaryCard(context.tr('di_total_sales'),
                    _totalSalesAmount, const Color(0xFF0284C7)),
                const SizedBox(width: 8),
                _buildSummaryCard(context.tr('di_total_purchases'),
                    _totalPurchasesAmount, const Color(0xFFD97706)),
                const SizedBox(width: 8),
                _buildSummaryCard(
                    context.tr('di_net_income'),
                    _totalSalesAmount - _totalPurchasesAmount,
                    const Color(0xFF059669)),
              ],
            ),
            const SizedBox(height: 8),
            Row(
              children: [
                _buildSummaryCard(context.tr('di_total_receipts'),
                    _totalReceiptAmount, const Color(0xFF0D9488)),
                const SizedBox(width: 8),
                _buildSummaryCard(context.tr('di_total_payments'),
                    _totalPaymentAmount, const Color(0xFFDC2626)),
                const SizedBox(width: 8),
                _buildSummaryCard(
                    context.tr('di_net_cash'),
                    (_totalSalesAmount + _totalReceiptAmount) -
                        (_totalPurchasesAmount + _totalPaymentAmount),
                    const Color(0xFF7C3AED)),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildSummaryCard(String title, double value, Color color) {
    return Expanded(
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 8),
        decoration: BoxDecoration(
          color: color.withValues(alpha: 0.07),
          borderRadius: BorderRadius.circular(12),
          border: Border.all(color: color.withValues(alpha: 0.16)),
        ),
        child: Column(
          children: [
            FittedBox(
              fit: BoxFit.scaleDown,
              child: Text(title,
                  style: const TextStyle(
                      color: Color(0xFF64748B),
                      fontSize: 10.5,
                      fontWeight: FontWeight.w600)),
            ),
            const SizedBox(height: 3),
            FittedBox(
              fit: BoxFit.scaleDown,
              child: Text(
                value.toStringAsFixed(3),
                style: TextStyle(
                    color: color, fontWeight: FontWeight.bold, fontSize: 14),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _InvoiceDetailsBottomSheet extends StatefulWidget {
  final int invId;
  const _InvoiceDetailsBottomSheet({required this.invId});

  @override
  State<_InvoiceDetailsBottomSheet> createState() =>
      _InvoiceDetailsBottomSheetState();
}

class _InvoiceDetailsBottomSheetState
    extends State<_InvoiceDetailsBottomSheet> {
  bool _isLoading = true;
  String _error = '';
  Map<String, dynamic>? _invoiceData;
  bool _allowEditUnposted = false;

  @override
  void initState() {
    super.initState();
    _loadEditPref();
    _fetchDetails();
  }

  Future<void> _loadEditPref() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      if (mounted) {
        setState(() {
          _allowEditUnposted = prefs.getBool('pref_allow_edit_unposted_invoices') ?? false;
        });
      }
    } catch (_) {}
  }

  Future<void> _fetchDetails() async {
    try {
      final apiService = Provider.of<ApiService>(context, listen: false);
      final response = await apiService.getInvoiceDetails(widget.invId);

      if (response.statusCode == 200) {
        setState(() {
          _invoiceData = response.data;
          _isLoading = false;
        });
      } else {
        setState(() {
          _error = context.tr('di_fetch_fail');
          _isLoading = false;
        });
      }
    } catch (e) {
      setState(() {
        _error = context.tr('di_network_error').replaceAll('{error}', e.toString());
        _isLoading = false;
      });
    }
  }

  Future<void> _reprintInvoice(Map<String, dynamic> data) async {
    final List<dynamic> dbDetails = data['Details'] ?? [];

    final printData = {
      'InvID': data['InvID'],
      'PartnerName': data['PartnerName'],
      'type': data['InvType'],
      'created_at': data['InvDate'] ??
          data['CreatedAt'] ??
          DateTime.now().toIso8601String(),
      'total_amount':        _parseDouble(data['NetAmount']),
      'paid_amount':         _parseDouble(data['PaidAmount']),
      'voucher_paid_amount': _parseDouble(data['VoucherPaidAmount']),
      'remainder':           _parseDouble(data['Remainder']),
      
      // Payment Splits & Account Name
      'PaymentSplits': data['PaymentSplits'] ?? data['payment_splits'] ?? [],
      'PaymentAccountName': data['PaymentAccountName'] ?? data['payment_account_name'] ?? data['AccountName'],

      // Temporary Customer / Delivery details
      'temp_customer_name': data['TempCustomerName'] ?? data['temp_customer_name'],
      'temp_phone':        data['TempPhone'] ?? data['temp_phone'],
      'temp_address':      data['TempAddress'] ?? data['temp_address'],
      'temp_delivery_date': data['TempDeliveryDate'] ?? data['temp_delivery_date'],
      'temp_delivery_time': data['TempDeliveryTime'] ?? data['temp_delivery_time'],

      'items': dbDetails
          .map((item) => {
                'name': item['ProductName'] ?? '',
                'price': _parseDouble(item['UnitPrice']),
                'quantity': _parseDouble(item['Quantity']),
                'total': _parseDouble(item['TotalPrice']),
                'UnitName': item['UnitName'] ?? item['unitName'] ?? item['unit_name'] ?? item['unit'] ?? item['Unit'] ?? '',
              })
          .toList(),
    };

    final printSuccessText = context.tr('di_print_success');
    final printErrorText = context.tr('di_print_error');
    final printerService = Provider.of<PrinterService>(context, listen: false);

    try {
      final success = await printerService.printReceipt(printData);
      if (mounted) {
        if (success) {
          SnapMessageService.showSuccess(context, printSuccessText);
        } else {
          SnapMessageService.showErrorMessage(
            context,
            printErrorText,
            source: 'DailyInvoicesScreen.Reprint',
          );
        }
      }
    } catch (e) {
      if (mounted) {
        SnapMessageService.showError(context, e, prefix: printErrorText);
      }
    }
  }

  void _showPaymentDialog(Map<String, dynamic> invoiceData) {
    final double remainder = _parseDouble(invoiceData['Remainder']);
    final int invId = invoiceData['InvID'] ?? 0;
    final controller = TextEditingController(text: remainder.toStringAsFixed(3));

    List<Map<String, dynamic>> paymentAccounts = [];
    int? selectedAccountId;
    bool isLoadingAccounts = true;

    bool isSplitMode = false;
    List<Map<String, dynamic>> splits = [];

    showDialog(
      context: context,
      builder: (ctx) {
        return StatefulBuilder(
          builder: (dialogCtx, setDialogState) {
            if (isLoadingAccounts && paymentAccounts.isEmpty) {
              final apiService = Provider.of<ApiService>(context, listen: false);
              apiService.getPaymentAccounts().then((res) {
                if (res.statusCode == 200 && res.data is List) {
                  final list = List<Map<String, dynamic>>.from(res.data);
                  setDialogState(() {
                    paymentAccounts = list;
                    isLoadingAccounts = false;
                    if (paymentAccounts.isNotEmpty) {
                      selectedAccountId = paymentAccounts.first['AccountID'];
                      splits = [
                        {'PaymentAccountID': paymentAccounts.first['AccountID'], 'Amount': remainder}
                      ];
                    }
                  });
                } else {
                  setDialogState(() => isLoadingAccounts = false);
                }
              }).catchError((_) {
                setDialogState(() => isLoadingAccounts = false);
              });
            }

            final double totalSplitPaid = splits.fold(0.0, (sum, s) => sum + ((s['Amount'] as num?)?.toDouble() ?? 0.0));

            return AlertDialog(
              backgroundColor: Colors.white,
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
              title: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Expanded(
                        child: Text(
                          context.tr('di_payment_dialog_title'),
                          textAlign: TextAlign.right,
                          style: const TextStyle(color: Color(0xFF0F172A), fontWeight: FontWeight.bold, fontSize: 16),
                        ),
                      ),
                      IconButton(
                        icon: const Icon(Icons.close_rounded, color: Color(0xFF64748B), size: 20),
                        onPressed: () => Navigator.pop(ctx),
                      ),
                    ],
                  ),
                  Align(
                    alignment: Alignment.centerLeft,
                    child: TextButton.icon(
                      onPressed: () {
                        setDialogState(() {
                          isSplitMode = !isSplitMode;
                          if (isSplitMode && splits.isEmpty && paymentAccounts.isNotEmpty) {
                            splits = [
                              {'PaymentAccountID': paymentAccounts.first['AccountID'], 'Amount': remainder}
                            ];
                          }
                        });
                      },
                      icon: Icon(isSplitMode ? Icons.payment_rounded : Icons.call_split_rounded, color: const Color(0xFF0F766E), size: 18),
                      label: Text(
                        isSplitMode ? context.tr('di_single_payment_mode') : context.tr('pos_split_payment'),
                        style: const TextStyle(color: Color(0xFF0F766E), fontSize: 12, fontWeight: FontWeight.bold),
                      ),
                    ),
                  ),
                ],
              ),
              content: SizedBox(
                width: isSplitMode ? 400 : null,
                child: SingleChildScrollView(
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Text(
                        context.tr('di_payment_remaining').replaceAll('{amount}', remainder.toStringAsFixed(3)),
                        style: const TextStyle(color: Color(0xFF475569), fontSize: 14, fontWeight: FontWeight.w600),
                        textAlign: TextAlign.right,
                      ),
                      const SizedBox(height: 16),
                      if (isLoadingAccounts)
                        const Center(child: Padding(padding: EdgeInsets.all(8), child: CircularProgressIndicator(color: Color(0xFF0D9488))))
                      else if (!isSplitMode) ...[
                        if (paymentAccounts.isNotEmpty) ...[
                          DropdownButtonFormField<int>(
                            isExpanded: true,
                            value: selectedAccountId,
                            dropdownColor: Colors.white,
                            style: const TextStyle(color: Color(0xFF0F172A), fontWeight: FontWeight.bold),
                            decoration: InputDecoration(
                              labelText: context.tr('di_payment_account_label'),
                              labelStyle: const TextStyle(color: Color(0xFF64748B)),
                              filled: true,
                              fillColor: const Color(0xFFF8FAFC),
                              enabledBorder: OutlineInputBorder(
                                  borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
                                  borderRadius: BorderRadius.circular(12)),
                              focusedBorder: OutlineInputBorder(
                                  borderSide: const BorderSide(color: Color(0xFF0D9488), width: 1.5),
                                  borderRadius: BorderRadius.circular(12)),
                            ),
                            items: paymentAccounts.map((acc) {
                              return DropdownMenuItem<int>(
                                value: acc['AccountID'],
                                child: Text(acc['AccountName'] ?? '', textDirection: TextDirection.rtl),
                              );
                            }).toList(),
                            onChanged: (val) {
                              setDialogState(() => selectedAccountId = val);
                            },
                          ),
                          const SizedBox(height: 16),
                        ],
                        TextField(
                          controller: controller,
                          keyboardType: const TextInputType.numberWithOptions(decimal: true),
                          textAlign: TextAlign.center,
                          style: const TextStyle(
                              color: Color(0xFF0F766E),
                              fontSize: 20,
                              fontWeight: FontWeight.bold),
                          decoration: InputDecoration(
                            labelText: context.tr('di_payment_amount_label'),
                            labelStyle: const TextStyle(color: Color(0xFF64748B)),
                            filled: true,
                            fillColor: const Color(0xFFF8FAFC),
                            enabledBorder: OutlineInputBorder(
                                borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
                                borderRadius: BorderRadius.circular(12)),
                            focusedBorder: OutlineInputBorder(
                                borderSide: const BorderSide(color: Color(0xFF0D9488), width: 1.5),
                                borderRadius: BorderRadius.circular(12)),
                          ),
                        ),
                      ] else ...[
                        // SPLIT MODE UI
                        Container(
                          padding: const EdgeInsets.all(10),
                          decoration: BoxDecoration(
                            color: const Color(0xFFF0FDFA),
                            borderRadius: BorderRadius.circular(10),
                            border: Border.all(color: const Color(0xFF99F6E4)),
                          ),
                          child: Row(
                            mainAxisAlignment: MainAxisAlignment.spaceBetween,
                            children: [
                              Text('${totalSplitPaid.toStringAsFixed(3)} / ${remainder.toStringAsFixed(3)} KWD',
                                  style: TextStyle(
                                      color: (totalSplitPaid > remainder) ? const Color(0xFFD97706) : const Color(0xFF0F766E),
                                      fontWeight: FontWeight.bold,
                                      fontSize: 14)),
                              Text(context.tr('di_split_total_paid'), style: const TextStyle(color: Color(0xFF475569), fontSize: 13)),
                            ],
                          ),
                        ),
                        const SizedBox(height: 12),
                        ...splits.asMap().entries.map((entry) {
                          final idx = entry.key;
                          final s = entry.value;
                          if (s['controller'] == null) {
                            final initialAmt = (s['Amount'] as num?)?.toDouble() ?? 0.0;
                            s['controller'] = TextEditingController(text: initialAmt > 0 ? initialAmt.toStringAsFixed(3) : '');
                          }
                          final sController = s['controller'] as TextEditingController;

                          return Container(
                            margin: const EdgeInsets.only(bottom: 10),
                            padding: const EdgeInsets.all(10),
                            decoration: BoxDecoration(
                              color: const Color(0xFFF8FAFC),
                              borderRadius: BorderRadius.circular(12),
                              border: Border.all(color: const Color(0xFFE2E8F0)),
                            ),
                            child: Column(
                              children: [
                                Row(
                                  children: [
                                    if (splits.length > 1)
                                      IconButton(
                                        icon: const Icon(Icons.remove_circle_outline_rounded, color: Color(0xFFDC2626), size: 20),
                                        onPressed: () {
                                          setDialogState(() {
                                            final removed = splits.removeAt(idx);
                                            (removed['controller'] as TextEditingController?)?.dispose();
                                          });
                                        },
                                      ),
                                    Expanded(
                                      child: DropdownButtonFormField<int>(
                                        isExpanded: true,
                                        value: s['PaymentAccountID'],
                                        dropdownColor: Colors.white,
                                        style: const TextStyle(color: Color(0xFF0F172A), fontWeight: FontWeight.bold),
                                        decoration: InputDecoration(
                                          labelText: context.tr('di_payment_method_label'),
                                          labelStyle: const TextStyle(color: Color(0xFF64748B), fontSize: 12),
                                          contentPadding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                                        ),
                                        items: paymentAccounts.map((acc) {
                                          return DropdownMenuItem<int>(
                                            value: acc['AccountID'],
                                            child: Text(acc['AccountName'] ?? '', textDirection: TextDirection.rtl),
                                          );
                                        }).toList(),
                                        onChanged: (val) {
                                          if (val != null) {
                                            setDialogState(() => s['PaymentAccountID'] = val);
                                          }
                                        },
                                      ),
                                    ),
                                  ],
                                ),
                                const SizedBox(height: 6),
                                TextField(
                                  controller: sController,
                                  keyboardType: const TextInputType.numberWithOptions(decimal: true),
                                  style: const TextStyle(color: Color(0xFF0F766E), fontWeight: FontWeight.bold),
                                  decoration: InputDecoration(
                                    labelText: context.tr('di_payment_amount_single'),
                                    labelStyle: const TextStyle(color: Color(0xFF64748B), fontSize: 12),
                                    contentPadding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                                  ),
                                  onChanged: (val) {
                                    final double parsed = double.tryParse(val) ?? 0.0;
                                    s['Amount'] = parsed;
                                    setDialogState(() {});
                                  },
                                ),
                              ],
                            ),
                          );
                        }),
                        ElevatedButton.icon(
                          onPressed: () {
                            setDialogState(() {
                              final double currentPaid = splits.fold(0.0, (sum, item) => sum + ((item['Amount'] as num?)?.toDouble() ?? 0.0));
                              final double left = remainder > currentPaid ? remainder - currentPaid : 0.0;
                              final nextAcc = paymentAccounts.length > splits.length ? paymentAccounts[splits.length]['AccountID'] : paymentAccounts.first['AccountID'];
                              splits.add({'PaymentAccountID': nextAcc, 'Amount': left});
                            });
                          },
                          icon: const Icon(Icons.add, size: 18),
                          label: Text(context.tr('di_add_payment_method_btn'), style: const TextStyle(fontSize: 12)),
                          style: ElevatedButton.styleFrom(
                            backgroundColor: const Color(0xFF0F766E),
                            foregroundColor: Colors.white,
                            elevation: 0,
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
              ),
              actions: [
                TextButton(
                  onPressed: () {
                    for (var s in splits) {
                      (s['controller'] as TextEditingController?)?.dispose();
                    }
                    Navigator.pop(ctx);
                  },
                  child: Text(context.tr('di_cancel'), style: const TextStyle(color: Color(0xFF64748B))),
                ),
                ElevatedButton(
                  onPressed: () async {
                    final apiService = Provider.of<ApiService>(context, listen: false);

                    if (!isSplitMode) {
                      final double? payAmount = double.tryParse(controller.text);
                      if (payAmount == null || payAmount <= 0 || payAmount > remainder) {
                        SnapMessageService.showWarning(
                          context,
                          context.tr('di_invalid_payment'),
                        );
                        return;
                      }

                      for (var s in splits) {
                        (s['controller'] as TextEditingController?)?.dispose();
                      }
                      Navigator.pop(ctx);
                      setState(() => _isLoading = true);

                      try {
                        final response = await apiService.payInvoice(invId, payAmount, accountId: selectedAccountId);
                        if (response.statusCode == 200) {
                          await _fetchDetails();
                          if (mounted) {
                            SnapMessageService.showSuccess(
                              context,
                              context.tr('di_payment_success'),
                            );
                          }
                        } else {
                          setState(() => _isLoading = false);
                        }
                      } catch (e) {
                        setState(() => _isLoading = false);
                        if (mounted) {
                          AppSnackBar.showError(context, e);
                        }
                      }
                    } else {
                      // SPLIT MODE SUBMISSION
                      final validSplits = splits.where((s) => ((s['Amount'] as num?)?.toDouble() ?? 0.0) > 0).toList();
                      if (validSplits.isEmpty) {
                        SnapMessageService.showWarning(
                          context,
                          context.tr('di_invalid_split_amounts'),
                        );
                        return;
                      }
                      for (var s in splits) {
                        (s['controller'] as TextEditingController?)?.dispose();
                      }

                      Navigator.pop(ctx);
                      setState(() => _isLoading = true);

                      try {
                        bool allSuccess = true;
                        for (var sp in validSplits) {
                          final amt = (sp['Amount'] as num).toDouble();
                          final accId = sp['PaymentAccountID'] as int;
                          final resp = await apiService.payInvoice(invId, amt, accountId: accId);
                          if (resp.statusCode != 200) {
                            allSuccess = false;
                          }
                        }

                        await _fetchDetails();
                        if (mounted) {
                          if (allSuccess) {
                            SnapMessageService.showSuccess(
                              context,
                              context.tr('di_payment_success'),
                            );
                          } else {
                            SnapMessageService.showWarning(
                              context,
                              'تم تسجيل الدفعات الجزئية',
                            );
                          }
                        }
                      } catch (e) {
                        setState(() => _isLoading = false);
                        if (mounted) {
                          AppSnackBar.showError(context, e);
                        }
                      }
                    }
                  },
                  style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.green[700],
                      foregroundColor: Colors.white,
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8))),
                  child: Text(context.tr('di_confirm'), style: const TextStyle(fontWeight: FontWeight.bold)),
                ),
              ],
            );
          },
        );
      },
    );
  }



  @override
  Widget build(BuildContext context) {
    return Container(
      decoration: const BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.only(
          topLeft: Radius.circular(24),
          topRight: Radius.circular(24),
        ),
        border: Border(top: BorderSide(color: Color(0xFFE2E8F0))),
      ),
      padding: EdgeInsets.only(
        top: 14,
        left: 20,
        right: 20,
        bottom: MediaQuery.of(context).viewInsets.bottom + 24,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          // ── Drag handle ─────────────────────────────────────────────────
          Center(
            child: Container(
              width: 46,
              height: 4,
              decoration: BoxDecoration(
                color: const Color(0xFFCBD5E1),
                borderRadius: BorderRadius.circular(10),
              ),
            ),
          ),
          const SizedBox(height: 12),

          // ── Title ────────────────────────────────────────────────────────
          Text(
            context.tr('di_invoice_details'),
            textAlign: TextAlign.center,
            style: const TextStyle(
                color: Color(0xFF0F172A),
                fontWeight: FontWeight.bold,
                fontSize: 17),
          ),
          const SizedBox(height: 10),

          // ── Scrollable content ───────────────────────────────────────────
          Flexible(
            child: SingleChildScrollView(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  if (_isLoading) ...[
                    const SizedBox(
                        height: 100,
                        child: Center(
                            child: CircularProgressIndicator(
                                color: Color(0xFF0D9488)))),
                  ] else if (_error.isNotEmpty) ...[
                    Padding(
                      padding: const EdgeInsets.symmetric(vertical: 40.0),
                      child: Column(
                        children: [
                          const Icon(Icons.error_outline_rounded,
                              size: 48, color: Color(0xFFDC2626)),
                          const SizedBox(height: 14),
                          Text(_error,
                              style: const TextStyle(color: Color(0xFF475569)),
                              textAlign: TextAlign.center),
                        ],
                      ),
                    ),
                  ] else if (_invoiceData != null) ...[
                    // Invoice header
                    _buildHeaderWidget(),
                    const SizedBox(height: 12),
                    const Divider(color: Color(0xFFE2E8F0)),

                    // Products table header
                    Container(
                      padding: const EdgeInsets.symmetric(
                          vertical: 8.0, horizontal: 8),
                      decoration: BoxDecoration(
                        color: const Color(0xFFF8FAFC),
                        borderRadius: BorderRadius.circular(8),
                      ),
                      child: Row(
                        children: [
                          Expanded(
                              flex: 3,
                              child: Text(context.tr('di_item_col'),
                                  style: const TextStyle(
                                      color: Color(0xFF64748B),
                                      fontSize: 12.5,
                                      fontWeight: FontWeight.bold))),
                          Expanded(
                              flex: 1,
                              child: Text(context.tr('di_price_col'),
                                  textAlign: TextAlign.center,
                                  style: const TextStyle(
                                      color: Color(0xFF64748B),
                                      fontSize: 12.5,
                                      fontWeight: FontWeight.bold))),
                          Expanded(
                              flex: 1,
                              child: Text(context.tr('di_qty_col'),
                                  textAlign: TextAlign.center,
                                  style: const TextStyle(
                                      color: Color(0xFF64748B),
                                      fontSize: 12.5,
                                      fontWeight: FontWeight.bold))),
                          Expanded(
                              flex: 2,
                              child: Text(context.tr('di_total_col'),
                                  textAlign: TextAlign.end,
                                  style: const TextStyle(
                                      color: Color(0xFF64748B),
                                      fontSize: 12.5,
                                      fontWeight: FontWeight.bold))),
                        ],
                      ),
                    ),
                    const SizedBox(height: 4),

                    // Products rows (spread inline to avoid nested scroll)
                    ...(_invoiceData!['Details'] as List? ?? []).map((item) {
                      final double qty = _parseDouble(item['Quantity']);
                      final double price = _parseDouble(item['UnitPrice']);
                      final double total = _parseDouble(item['TotalPrice']);
                      final String unitName = (item['UnitName'] ?? '').toString();
                      final String qtyStr = qty == qty.toInt()
                          ? '${unitName.isNotEmpty ? '$unitName ' : ''}${qty.toInt()}'
                          : '${unitName.isNotEmpty ? '$unitName ' : ''}${qty.toStringAsFixed(3)}';

                      return Padding(
                        padding: const EdgeInsets.symmetric(
                            vertical: 7.0, horizontal: 8),
                        child: Row(
                          children: [
                            Expanded(
                                flex: 3,
                                child: Text(
                                    (item['ProductName'] ?? '').toString(),
                                    style: const TextStyle(
                                        color: Color(0xFF0F172A),
                                        fontWeight: FontWeight.w600,
                                        fontSize: 13))),
                            Expanded(
                                flex: 1,
                                child: Text(price.toStringAsFixed(3),
                                    textAlign: TextAlign.center,
                                    style: const TextStyle(
                                        color: Color(0xFF475569), fontSize: 13))),
                            Expanded(
                                flex: 1,
                                child: Text(qtyStr,
                                    textAlign: TextAlign.center,
                                    style: const TextStyle(
                                        color: Color(0xFF475569), fontSize: 13))),
                            Expanded(
                                flex: 2,
                                child: Text(total.toStringAsFixed(3),
                                    textAlign: TextAlign.end,
                                    style: const TextStyle(
                                        color: Color(0xFF0F766E),
                                        fontWeight: FontWeight.bold,
                                        fontSize: 13))),
                          ],
                        ),
                      );
                    }),

                    const Divider(color: Color(0xFFE2E8F0)),
                    _buildFinancialSummaryWidget(),
                    const SizedBox(height: 16),
                  ],
                ],
              ),
            ),
          ),

          // ── Action Buttons ────────────────────────────────────────────────
          const SizedBox(height: 10),

          // Payment button (only for credit invoices)
          if (_invoiceData != null)
            Builder(builder: (ctx) {
              final double remainder =
                  _parseDouble(_invoiceData!['Remainder']);
              if (remainder > 0) {
                return Padding(
                  padding: const EdgeInsets.only(bottom: 10.0),
                  child: SizedBox(
                    width: double.infinity,
                    child: ElevatedButton.icon(
                      onPressed: () => _showPaymentDialog(_invoiceData!),
                      icon: const Icon(Icons.payment_rounded),
                      label: Text(context.tr('di_register_payment'),
                          style: const TextStyle(
                              fontWeight: FontWeight.bold, fontSize: 15)),
                      style: ElevatedButton.styleFrom(
                        backgroundColor: const Color(0xFF059669),
                        foregroundColor: Colors.white,
                        elevation: 0,
                        padding: const EdgeInsets.symmetric(vertical: 14),
                        shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(14)),
                      ),
                    ),
                  ),
                );
              }
              return const SizedBox.shrink();
            }),

          // Edit Invoice Button
          if (_allowEditUnposted && _invoiceData != null && _invoiceData!['IsPosted'] != true) ...[
            ElevatedButton.icon(
              onPressed: () async {
                Navigator.pop(context); // Close bottom sheet
                await Navigator.push<bool>(
                  context,
                  MaterialPageRoute(
                    builder: (context) => PosScreen(
                      type: _invoiceData!['InvType']?.toString() == 'Purchase' ? 'Purchase' : 'Sales',
                      editingInvoice: _invoiceData,
                    ),
                  ),
                );
              },
              icon: const Icon(Icons.edit_note_rounded),
              label: Text(context.tr('di_edit_invoice_btn'),
                  style: const TextStyle(fontWeight: FontWeight.bold)),
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFFD97706),
                foregroundColor: Colors.white,
                elevation: 0,
                padding: const EdgeInsets.symmetric(vertical: 14),
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(14)),
              ),
            ),
            const SizedBox(height: 10),
          ],

          // Print + Close
          Row(
            children: [
              Expanded(
                child: ElevatedButton.icon(
                  onPressed: _invoiceData == null
                      ? null
                      : () => _reprintInvoice(_invoiceData!),
                  icon: const Icon(Icons.print_rounded),
                  label: Text(context.tr('di_reprint'),
                      style:
                          const TextStyle(fontWeight: FontWeight.bold)),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFF0F766E),
                    foregroundColor: Colors.white,
                    elevation: 0,
                    padding: const EdgeInsets.symmetric(vertical: 14),
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(14)),
                  ),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: OutlinedButton(
                  onPressed: () => Navigator.pop(context),
                  style: OutlinedButton.styleFrom(
                    foregroundColor: const Color(0xFF475569),
                    backgroundColor: const Color(0xFFF8FAFC),
                    side: const BorderSide(color: Color(0xFFE2E8F0)),
                    padding: const EdgeInsets.symmetric(vertical: 14),
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(14)),
                  ),
                  child: Text(context.tr('di_close_popup'),
                      style:
                          const TextStyle(fontWeight: FontWeight.bold)),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  Widget _buildHeaderWidget() {
    final invoiceData = _invoiceData!;

    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: const Color(0xFFF8FAFC),
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: const Color(0xFFE2E8F0)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
              context
                  .tr('di_invoice_no')
                  .replaceAll('{id}', invoiceData['InvID'].toString()),
              style: const TextStyle(
                  color: Color(0xFF0F172A),
                  fontWeight: FontWeight.bold,
                  fontSize: 16)),
          const SizedBox(height: 4),
          Text(
              '${context.tr('di_date').replaceAll('{date}', (invoiceData['InvDate'] ?? '').split('T').first)} | ${context.tr('di_time').replaceAll('{time}', _formatTime(invoiceData['InvDate']))}',
              style: const TextStyle(color: Color(0xFF64748B), fontSize: 12.5)),
          const SizedBox(height: 6),
          Text(
              context
                  .tr('di_partner_name')
                  .replaceAll('{name}', invoiceData['PartnerName'] ?? ''),
              style: const TextStyle(
                  color: Color(0xFF334155), fontWeight: FontWeight.w600)),
        ],
      ),
    );
  }

  Widget _buildFinancialSummaryWidget() {
    final invoiceData = _invoiceData!;
    final double totalAmount = _parseDouble(invoiceData['TotalAmount']);
    final double discount = _parseDouble(invoiceData['Discount']);
    final double netAmount = _parseDouble(invoiceData['NetAmount']);
    final double paidAmount = _parseDouble(invoiceData['PaidAmount']);
    final double remainder = _parseDouble(invoiceData['Remainder']);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Padding(
          padding: const EdgeInsets.symmetric(vertical: 4.0),
          child: _buildSummaryRow(
              'الإجمالي الكلي', '${totalAmount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}', false),
        ),
        if (discount > 0)
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 4.0),
            child: _buildSummaryRow(context.tr('di_discount').split(':').first,
                '-${discount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}', false,
                textColor: const Color(0xFFDC2626)),
          ),
        Padding(
          padding: const EdgeInsets.symmetric(vertical: 4.0),
          child: _buildSummaryRow(
              'الصافي الكلي', '${netAmount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}', true),
        ),
        const SizedBox(height: 10),
        Row(
          children: [
            Expanded(
              child: Container(
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: const Color(0xFFECFDF5),
                  borderRadius: BorderRadius.circular(12),
                  border:
                      Border.all(color: const Color(0xFFA7F3D0)),
                ),
                child: Column(
                  children: [
                    Text(context.tr('di_paid').split(':').first,
                        style: const TextStyle(
                            color: Color(0xFF475569), fontSize: 11)),
                    const SizedBox(height: 4),
                    Text(
                      '${paidAmount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                      style: const TextStyle(
                          color: Color(0xFF059669),
                          fontSize: 15,
                          fontWeight: FontWeight.bold),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Container(
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: const Color(0xFFFEF2F2),
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(color: const Color(0xFFFECACA)),
                ),
                child: Column(
                  children: [
                    Text(context.tr('di_remainder').split(':').first,
                        style: const TextStyle(
                            color: Color(0xFF475569), fontSize: 11)),
                    const SizedBox(height: 4),
                    Text(
                      '${remainder.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                      style: const TextStyle(
                          color: Color(0xFFDC2626),
                          fontSize: 15,
                          fontWeight: FontWeight.bold),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
        if (invoiceData['PaymentSplits'] != null &&
            (invoiceData['PaymentSplits'] as List).isNotEmpty) ...[
          const SizedBox(height: 10),
          const Text('تفاصيل طرق الدفع:',
              style: TextStyle(color: Color(0xFF334155), fontSize: 12, fontWeight: FontWeight.bold)),
          const SizedBox(height: 4),
          Wrap(
            spacing: 6,
            runSpacing: 4,
            children: (invoiceData['PaymentSplits'] as List).map<Widget>((s) {
              final name = s['PaymentMethodName'] ?? 'طريقة دفع';
              final amt = _parseDouble(s['Amount']);
              final symbol = Provider.of<SettingsProvider>(context, listen: false).currencySymbol;
              return Container(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
                decoration: BoxDecoration(
                  color: const Color(0xFFF0FDFA),
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: const Color(0xFF99F6E4)),
                ),
                child: Text(
                  '$name: ${amt.toStringAsFixed(3)} $symbol',
                  style: const TextStyle(color: Color(0xFF0F766E), fontSize: 11.5, fontWeight: FontWeight.bold),
                ),
              );
            }).toList(),
          ),
        ],
      ],
    );
  }

  Widget _buildSummaryRow(String label, String value, bool isBold,
      {Color? textColor}) {
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Text(
          label,
          style: TextStyle(
            color: const Color(0xFF64748B),
            fontSize: isBold ? 14 : 13,
            fontWeight: isBold ? FontWeight.bold : FontWeight.normal,
          ),
        ),
        Text(
          value,
          style: TextStyle(
            color: textColor ?? (isBold ? const Color(0xFF0F766E) : const Color(0xFF0F172A)),
            fontSize: isBold ? 16 : 13,
            fontWeight: isBold ? FontWeight.bold : FontWeight.w600,
          ),
        ),
      ],
    );
  }
}
