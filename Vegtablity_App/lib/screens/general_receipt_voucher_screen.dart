import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import '../providers/account_provider.dart';
import '../providers/voucher_provider.dart';
import '../services/api_service.dart';
import '../services/integrations/integration_service.dart';
import '../services/offline_sync_service.dart';
import '../viewmodels/sync_viewmodel.dart';
import '../providers/shift_provider.dart';
import '../services/printer_service.dart';
import '../core/localization/app_localizations.dart';
import '../errors/snap_message_service.dart';

class GeneralReceiptVoucherScreen extends StatefulWidget {
  const GeneralReceiptVoucherScreen({Key? key}) : super(key: key);

  @override
  State<GeneralReceiptVoucherScreen> createState() =>
      _GeneralReceiptVoucherScreenState();
}

class _GeneralReceiptVoucherScreenState
    extends State<GeneralReceiptVoucherScreen> {
  bool _isLoading = false;

  Map<String, dynamic>? _selectedTargetAccount;

  List<Map<String, dynamic>> _cashAccounts = [];
  int? _selectedCashAccountId;

  final _amountCtrl = TextEditingController();
  final _descCtrl = TextEditingController();
  final _searchCtrl = TextEditingController();

  @override
  void initState() {
    super.initState();
    _loadCashAccounts();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      Provider.of<AccountProvider>(context, listen: false)
          .fetchRevenueAccounts();
    });
  }

  @override
  void dispose() {
    _amountCtrl.dispose();
    _descCtrl.dispose();
    _searchCtrl.dispose();
    super.dispose();
  }

  Future<void> _loadCashAccounts() async {
    final voucherProv = Provider.of<VoucherProvider>(context, listen: false);
    final filteredCached = await IntegrationPosService.filterOutGatewayAccounts(
      List<Map<String, dynamic>>.from(voucherProv.cachedAccounts),
    );
    if (mounted) {
      setState(() {
        _cashAccounts = filteredCached;
        if (_cashAccounts.isNotEmpty &&
            !_cashAccounts.any((a) => a['AccountID'] == _selectedCashAccountId)) {
          _selectedCashAccountId = _cashAccounts.first['AccountID'];
        }
      });
    }

    final api = Provider.of<ApiService>(context, listen: false);
    try {
      final resp = await api.getVoucherAccounts();
      if (resp.statusCode == 200) {
        final filtered = await IntegrationPosService.filterOutGatewayAccounts(
          List<Map<String, dynamic>>.from(resp.data),
        );
        if (mounted) {
          setState(() {
            _cashAccounts = filtered;
            if (_cashAccounts.isNotEmpty &&
                (_selectedCashAccountId == null ||
                    !_cashAccounts.any((a) => a['AccountID'] == _selectedCashAccountId))) {
              _selectedCashAccountId = _cashAccounts.first['AccountID'];
            }
          });
        }
      }
    } catch (e) {
      // Use cached
    }
  }

  void _showAccountSelectionPopup() {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.white,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
      ),
      builder: (ctx) {
        return StatefulBuilder(
          builder: (context, setModalState) {
            final accProv = Provider.of<AccountProvider>(context);
            final accounts = accProv.revenueAccounts;

            final filteredAccounts = accounts.where((acc) {
              final query = _searchCtrl.text.toLowerCase();
              return acc['AccountName']
                      .toString()
                      .toLowerCase()
                      .contains(query) ||
                  acc['AccountCode'].toString().toLowerCase().contains(query);
            }).toList();

            return Padding(
              padding: EdgeInsets.only(
                bottom: MediaQuery.of(ctx).viewInsets.bottom,
                left: 16,
                right: 16,
                top: 14,
              ),
              child: SizedBox(
                height: MediaQuery.of(ctx).size.height * 0.72,
                child: Column(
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
                    Text(
                      context.tr('grv_choose_revenue_account'),
                      style: const TextStyle(
                          fontSize: 17,
                          fontWeight: FontWeight.bold,
                          color: Color(0xFF0F172A)),
                    ),
                    const SizedBox(height: 12),
                    TextField(
                      controller: _searchCtrl,
                      decoration: InputDecoration(
                        hintText: context.tr('gpv_search_account_hint'),
                        hintStyle: const TextStyle(color: Color(0xFF94A3B8)),
                        prefixIcon: const Icon(Icons.search_rounded,
                            color: Color(0xFF0284C7)),
                        filled: true,
                        fillColor: const Color(0xFFF8FAFC),
                        border: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(14),
                            borderSide:
                                const BorderSide(color: Color(0xFFE2E8F0))),
                        enabledBorder: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(14),
                            borderSide:
                                const BorderSide(color: Color(0xFFE2E8F0))),
                        focusedBorder: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(14),
                            borderSide: const BorderSide(
                                color: Color(0xFF0284C7), width: 1.5)),
                        contentPadding: const EdgeInsets.symmetric(
                            vertical: 0, horizontal: 12),
                      ),
                      onChanged: (val) => setModalState(() {}),
                    ),
                    const SizedBox(height: 12),
                    Expanded(
                      child: accProv.isLoadingRevenues
                          ? const Center(
                              child: CircularProgressIndicator(
                                  color: Color(0xFF0284C7)))
                          : ListView.builder(
                              itemCount: filteredAccounts.length,
                              itemBuilder: (context, index) {
                                final acc = filteredAccounts[index];
                                return Container(
                                  margin: const EdgeInsets.only(bottom: 8),
                                  decoration: BoxDecoration(
                                    color: Colors.white,
                                    borderRadius: BorderRadius.circular(14),
                                    border: Border.all(
                                        color: const Color(0xFFE2E8F0)),
                                  ),
                                  child: ListTile(
                                    shape: RoundedRectangleBorder(
                                        borderRadius:
                                            BorderRadius.circular(14)),
                                    leading: CircleAvatar(
                                      backgroundColor: const Color(0xFFE0F2FE),
                                      child: const Icon(
                                          Icons.account_balance_wallet_outlined,
                                          color: Color(0xFF0284C7),
                                          size: 20),
                                    ),
                                    title: Text(acc['AccountName'] ?? '',
                                        style: const TextStyle(
                                            fontWeight: FontWeight.bold,
                                            color: Color(0xFF0F172A))),
                                    subtitle: Text(
                                      context
                                          .tr('gpv_account_code')
                                          .replaceAll('{code}',
                                              acc['AccountCode'].toString()),
                                      style: const TextStyle(
                                          color: Color(0xFF64748B),
                                          fontSize: 12),
                                    ),
                                    onTap: () {
                                      setState(() {
                                        _selectedTargetAccount = acc;
                                      });
                                      Navigator.pop(ctx);
                                      _searchCtrl.clear();
                                    },
                                  ),
                                );
                              },
                            ),
                    ),
                  ],
                ),
              ),
            );
          },
        );
      },
    );
  }

  void _saveVoucher() async {
    final amountText = _amountCtrl.text.trim();
    if (_selectedTargetAccount == null) {
      SnapMessageService.showWarning(
          context, context.tr('grv_revenue_account_required'));
      return;
    }
    if (amountText.isEmpty) {
      SnapMessageService.showWarning(
          context, context.tr('gpv_amount_required'));
      return;
    }
    final amount = double.tryParse(amountText);
    if (amount == null || amount <= 0) {
      SnapMessageService.showWarning(
          context, context.tr('gpv_invalid_amount'));
      return;
    }
    if (_selectedCashAccountId == null) {
      SnapMessageService.showWarning(
          context, context.tr('gpv_cash_account_required'));
      return;
    }

    setState(() => _isLoading = true);

    final api = Provider.of<ApiService>(context, listen: false);
    final shiftProv = Provider.of<ShiftProvider>(context, listen: false);
    final printerProv = Provider.of<PrinterService>(context, listen: false);

    try {
      final resp = await api.saveGeneralVoucher(
        voucherType: 'Receipt',
        totalAmount: amount,
        accountId: _selectedTargetAccount!['AccountID'],
        description: _descCtrl.text.trim(),
        paymentMethod: _selectedCashAccountId.toString(),
        shiftId: shiftProv.shiftId,
      );

      if (resp.statusCode == 200) {
        final voucher = resp.data;

        final targetAccountName = _selectedTargetAccount!['AccountName'] ??
            context.tr('gpv_undefined');
        final cashAccountName = _cashAccounts.firstWhere(
            (acc) =>
                acc['AccountID'].toString() ==
                _selectedCashAccountId.toString(),
            orElse: () =>
                {'AccountName': context.tr('gpv_cash')})['AccountName'];

        // طباعة السند مباشرة
        await printerProv.printGeneralVoucher(
            voucher, targetAccountName, cashAccountName);

        SnapMessageService.showSuccess(
          context,
          context.tr('grv_save_print_success').replaceAll(
              '{id}',
              (voucher['VoucherID'] ?? voucher['VoucherNo']).toString()),
        );
        setState(() {
          _selectedTargetAccount = null;
          _amountCtrl.clear();
          _descCtrl.clear();
        });
      } else {
        SnapMessageService.showError(
          context,
          resp.data,
          prefix: context.tr('gpv_save_error'),
          operationSource: 'POST /vouchers/general (Receipt)',
        );
      }
    } catch (e) {
      await OfflineSyncService.EnqueueOfflineGeneralVoucherStatic({
        'VoucherType': 'Receipt',
        'TotalAmount': amount,
        'AccountID': _selectedTargetAccount!['AccountID'],
        'TargetAccountName': _selectedTargetAccount!['AccountName'] ?? '',
        'Description': _descCtrl.text.trim(),
        'PaymentMethod': _selectedCashAccountId.toString(),
        'ShiftID': shiftProv.shiftId,
        'VoucherDate': DateTime.now().toIso8601String(),
      });
      if (mounted) {
        await Provider.of<SyncViewModel>(context, listen: false).loadAllQueues();
        SnapMessageService.showWarning(
          context,
          'تم حفظ السند محلياً بنجاح (وضع عدم الاتصال) وسيتم مزامنته عند توفر الإنترنت',
          details: e.toString(),
        );
        setState(() {
          _selectedTargetAccount = null;
          _amountCtrl.clear();
          _descCtrl.clear();
        });
      }
    } finally {
      setState(() => _isLoading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
        elevation: 0,
        backgroundColor: Colors.transparent,
        foregroundColor: Colors.white,
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [Color(0xFF0369A1), Color(0xFF0284C7)],
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
            ),
          ),
        ),
        title: Row(
          children: [
            Container(
              padding: const EdgeInsets.all(6),
              decoration: BoxDecoration(
                color: Colors.white.withValues(alpha: 0.18),
                borderRadius: BorderRadius.circular(10),
              ),
              child: const Icon(Icons.arrow_circle_down_rounded,
                  color: Colors.white, size: 20),
            ),
            const SizedBox(width: 10),
            Expanded(
              child: Text(
                context.tr('grv_screen_title'),
                style: const TextStyle(
                    color: Colors.white,
                    fontWeight: FontWeight.bold,
                    fontSize: 18),
                overflow: TextOverflow.ellipsis,
              ),
            ),
          ],
        ),
      ),
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 700),
          child: _isLoading
              ? const Center(
                  child: CircularProgressIndicator(color: Color(0xFF0284C7)))
              : SingleChildScrollView(
                  padding: const EdgeInsets.all(16.0),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      // Target Account Selection
                      Container(
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(18),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                          boxShadow: [
                            BoxShadow(
                              color: const Color(0xFF0F172A)
                                  .withValues(alpha: 0.04),
                              blurRadius: 12,
                              offset: const Offset(0, 4),
                            ),
                          ],
                        ),
                        child: Material(
                          color: Colors.transparent,
                          borderRadius: BorderRadius.circular(18),
                          child: InkWell(
                            onTap: _showAccountSelectionPopup,
                            borderRadius: BorderRadius.circular(18),
                            child: Padding(
                              padding: const EdgeInsets.all(16.0),
                              child: Row(
                                children: [
                                  Container(
                                    padding: const EdgeInsets.all(11),
                                    decoration: BoxDecoration(
                                      color: const Color(0xFFE0F2FE),
                                      borderRadius: BorderRadius.circular(14),
                                    ),
                                    child: const Icon(
                                        Icons.account_balance_wallet_rounded,
                                        color: Color(0xFF0284C7),
                                        size: 26),
                                  ),
                                  const SizedBox(width: 14),
                                  Expanded(
                                    child: Column(
                                      crossAxisAlignment:
                                          CrossAxisAlignment.start,
                                      children: [
                                        Text(
                                            context
                                                .tr('grv_target_account_label'),
                                            style: const TextStyle(
                                                color: Color(0xFF64748B),
                                                fontSize: 12)),
                                        const SizedBox(height: 3),
                                        Text(
                                          _selectedTargetAccount != null
                                              ? _selectedTargetAccount![
                                                  'AccountName']
                                              : context
                                                  .tr('gpv_click_to_choose'),
                                          style: TextStyle(
                                            fontSize: 16,
                                            color:
                                                _selectedTargetAccount != null
                                                    ? const Color(0xFF0F172A)
                                                    : const Color(0xFF94A3B8),
                                            fontWeight:
                                                _selectedTargetAccount != null
                                                    ? FontWeight.bold
                                                    : FontWeight.w500,
                                          ),
                                        ),
                                      ],
                                    ),
                                  ),
                                  const Icon(Icons.keyboard_arrow_down_rounded,
                                      color: Color(0xFF64748B)),
                                ],
                              ),
                            ),
                          ),
                        ),
                      ),
                      const SizedBox(height: 14),

                      // Amount Input
                      Container(
                        padding: const EdgeInsets.all(16.0),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(18),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                          boxShadow: [
                            BoxShadow(
                              color: const Color(0xFF0F172A)
                                  .withValues(alpha: 0.04),
                              blurRadius: 12,
                              offset: const Offset(0, 4),
                            ),
                          ],
                        ),
                        child: TextField(
                          controller: _amountCtrl,
                          keyboardType: const TextInputType.numberWithOptions(
                              decimal: true),
                          inputFormatters: [
                            FilteringTextInputFormatter.allow(
                                RegExp(r'^\d*\.?\d*'))
                          ],
                          style: const TextStyle(
                              fontSize: 24,
                              fontWeight: FontWeight.bold,
                              color: Color(0xFF059669)),
                          textAlign: TextAlign.center,
                          decoration: InputDecoration(
                            labelText: context.tr('gpv_amount_label'),
                            labelStyle:
                                const TextStyle(color: Color(0xFF64748B)),
                            filled: true,
                            fillColor: const Color(0xFFF8FAFC),
                            border: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(14),
                                borderSide: const BorderSide(
                                    color: Color(0xFFE2E8F0))),
                            enabledBorder: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(14),
                                borderSide: const BorderSide(
                                    color: Color(0xFFE2E8F0))),
                            focusedBorder: OutlineInputBorder(
                                borderRadius: BorderRadius.circular(14),
                                borderSide: const BorderSide(
                                    color: Color(0xFF0284C7), width: 1.5)),
                            prefixIcon: const Icon(Icons.payments_outlined,
                                color: Color(0xFF059669)),
                          ),
                        ),
                      ),
                      const SizedBox(height: 14),

                      // Description and Cash Account
                      Container(
                        padding: const EdgeInsets.all(16.0),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(18),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                          boxShadow: [
                            BoxShadow(
                              color: const Color(0xFF0F172A)
                                  .withValues(alpha: 0.04),
                              blurRadius: 12,
                              offset: const Offset(0, 4),
                            ),
                          ],
                        ),
                        child: Column(
                          children: [
                            TextField(
                              controller: _descCtrl,
                              style: const TextStyle(color: Color(0xFF0F172A)),
                              decoration: InputDecoration(
                                labelText: context.tr('gpv_statement_label'),
                                labelStyle:
                                    const TextStyle(color: Color(0xFF64748B)),
                                filled: true,
                                fillColor: const Color(0xFFF8FAFC),
                                border: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFFE2E8F0))),
                                enabledBorder: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFFE2E8F0))),
                                focusedBorder: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFF0284C7), width: 1.5)),
                                prefixIcon: const Icon(Icons.notes_rounded,
                                    color: Color(0xFF64748B)),
                              ),
                              maxLines: 2,
                            ),
                            const SizedBox(height: 14),
                            DropdownButtonFormField<int>(
                              isExpanded: true,
                              value: _selectedCashAccountId,
                              dropdownColor: Colors.white,
                              style: const TextStyle(
                                  color: Color(0xFF0F172A),
                                  fontWeight: FontWeight.w600),
                              decoration: InputDecoration(
                                labelText:
                                    context.tr('grv_receive_to_account'),
                                labelStyle:
                                    const TextStyle(color: Color(0xFF64748B)),
                                filled: true,
                                fillColor: const Color(0xFFF8FAFC),
                                border: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFFE2E8F0))),
                                enabledBorder: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFFE2E8F0))),
                                focusedBorder: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFF0284C7), width: 1.5)),
                                prefixIcon: const Icon(
                                    Icons.account_balance_rounded,
                                    color: Color(0xFF0284C7)),
                              ),
                              items: _cashAccounts.map((acc) {
                                return DropdownMenuItem<int>(
                                  value: acc['AccountID'],
                                  child: Text(acc['AccountName'] ?? '',
                                      style: const TextStyle(
                                          color: Color(0xFF0F172A))),
                                );
                              }).toList(),
                              onChanged: (val) {
                                setState(() {
                                  _selectedCashAccountId = val;
                                });
                              },
                            ),
                          ],
                        ),
                      ),
                      const SizedBox(height: 22),

                      // Save Button
                      ElevatedButton.icon(
                        icon: const Icon(Icons.save_rounded),
                        label: Text(context.tr('grv_save_button'),
                            style: const TextStyle(
                                fontSize: 17, fontWeight: FontWeight.bold)),
                        style: ElevatedButton.styleFrom(
                          padding: const EdgeInsets.symmetric(vertical: 16),
                          backgroundColor: const Color(0xFF0284C7),
                          foregroundColor: Colors.white,
                          elevation: 0,
                          shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(14)),
                        ),
                        onPressed: _saveVoucher,
                      ),
                    ],
                  ),
                ),
        ),
      ),
    );
  }
}
