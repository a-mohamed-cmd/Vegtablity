import 'dart:async';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:url_launcher/url_launcher.dart';
import '../core/utils/integration_error_handler.dart';
import '../models/integration_models.dart';
import '../services/integrations/integration_service.dart';

/// نافذة الدفع المباشر KNET (TapKnet / MyFatoorahKnet):
/// - تدعم خيار تفعيل NFC (اختياري حسب إعدادات البوابة في WPF)
/// - تفتح صفحة KNET مباشرة داخل التطبيق أو المتصفح
/// - تنتظر رد النجاح الفعلي (Paid / CAPTURED) وتفعّل التريجر المحاسبي قبل اعتماد السداد
Future<bool> showKnetDirectPaymentDialog({
  required BuildContext context,
  required IntegrationProviderModel provider,
  required PaymentLinkRecordModel linkRecord,
  bool isAr = true,
}) async {
  final result = await showDialog<bool>(
    context: context,
    barrierDismissible: false,
    builder: (_) => _KnetDirectPaymentDialog(
      provider: provider,
      linkRecord: linkRecord,
      isAr: isAr,
    ),
  );
  return result == true;
}

class _KnetDirectPaymentDialog extends StatefulWidget {
  final IntegrationProviderModel provider;
  final PaymentLinkRecordModel linkRecord;
  final bool isAr;

  const _KnetDirectPaymentDialog({
    required this.provider,
    required this.linkRecord,
    required this.isAr,
  });

  @override
  State<_KnetDirectPaymentDialog> createState() =>
      _KnetDirectPaymentDialogState();
}

class _KnetDirectPaymentDialogState extends State<_KnetDirectPaymentDialog>
    with WidgetsBindingObserver {
  static const MethodChannel _nfcChannel = MethodChannel('vegtablity/nfc');

  Timer? _pollTimer;
  bool _isChecking = false;
  bool _isLaunching = false;
  bool _paidConfirmed = false;
  String _currentStatus = 'Pending';
  String _statusNote = '';
  String _nfcNote = '';

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _statusNote = widget.isAr
        ? 'بانتظار إتمام العميل للسداد عبر صفحة KNET المباشرة...'
        : 'Waiting for customer to complete KNET payment...';

    if (widget.provider.enableNfcMode) {
      _probeNfcCapability();
    }

    WidgetsBinding.instance.addPostFrameCallback((_) {
      _launchKnetCheckout();
      _startPolling();
    });
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _pollTimer?.cancel();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed && !_paidConfirmed && mounted) {
      _verifyStatusNow(silent: true);
    }
  }

  Future<void> _probeNfcCapability() async {
    try {
      final res = await _nfcChannel.invokeMethod<dynamic>('checkNfc');
      if (!mounted) return;
      setState(() {
        _nfcNote = res?.toString() ??
            (widget.isAr
                ? '📱 وضع NFC مفعّل: جاهز لقراءة بطاقات SoftPOS المدعومة أو المتابعة عبر صفحة KNET.'
                : '📱 NFC Mode enabled: ready for supported SoftPOS or hosted KNET page.');
      });
    } catch (_) {
      if (!mounted) return;
      setState(() {
        _nfcNote = widget.isAr
            ? '📱 خيار NFC مفعّل في الإعدادات — في حال عدم توفر قارئ SoftPOS بنكي مدمج، يتم الدفع مباشرة عبر صفحة KNET أدناه.'
            : '📱 NFC enabled in settings — without certified SoftPOS SDK, payment completes directly on KNET page below.';
      });
    }
  }

  void _startPolling() {
    _pollTimer?.cancel();
    _pollTimer = Timer.periodic(const Duration(seconds: 3), (_) {
      if (!_paidConfirmed && !_isChecking && mounted) {
        _verifyStatusNow(silent: true);
      }
    });
  }

  Future<void> _launchKnetCheckout() async {
    final rawUrl = widget.linkRecord.paymentUrl.trim();
    final uri = Uri.tryParse(rawUrl);
    if (uri == null || _isLaunching) return;

    setState(() => _isLaunching = true);
    try {
      final opened = await launchUrl(
        uri,
        mode: LaunchMode.inAppBrowserView,
      );
      if (!opened) {
        await launchUrl(uri, mode: LaunchMode.externalApplication);
      }
    } catch (e) {
      if (mounted) {
        IntegrationErrorHandler.showError(
          context,
          e,
          providerName: widget.provider.providerNameAr,
          endpoint: widget.provider.baseUrl,
          operationAr: 'فتح صفحة KNET المباشرة',
          operationEn: 'Opening Direct KNET page',
          isArabic: widget.isAr,
        );
      }
    } finally {
      if (mounted) setState(() => _isLaunching = false);
    }
  }

  Future<void> _verifyStatusNow({bool silent = false}) async {
    if (_isChecking || _paidConfirmed) return;
    setState(() => _isChecking = true);
    try {
      final res = await IntegrationPosService()
          .refreshPaymentLinkStatusWithFeedback(widget.linkRecord.linkId);
      if (!mounted) return;
      final st = (res.data ?? '').trim();
      final lower = st.toLowerCase();

      if (lower == 'paid' || lower == 'captured') {
        _paidConfirmed = true;
        _pollTimer?.cancel();
        setState(() {
          _currentStatus = 'Paid';
          _statusNote = widget.isAr
              ? '✅ تم تأكيد سداد KNET وترحيل القيد المحاسبي بنجاح!'
              : '✅ KNET payment confirmed and posted successfully!';
        });
        await Future.delayed(const Duration(milliseconds: 500));
        if (mounted) Navigator.of(context).pop(true);
        return;
      }

      if (lower == 'failed' || lower == 'expired' || lower == 'cancelled') {
        _pollTimer?.cancel();
        setState(() {
          _currentStatus = st;
          _statusNote = widget.isAr
              ? '❌ لم تكتمل عملية KNET (الحالة: $st). لم يتم اعتماد السداد.'
              : '❌ KNET payment failed/cancelled ($st). Payment not confirmed.';
        });
        if (!silent) {
          IntegrationErrorHandler.showError(
            context,
            _statusNote,
            providerName: widget.provider.providerNameAr,
            endpoint: '/integrations/payment-links/${widget.linkRecord.linkId}/refresh',
            operationAr: 'التحقق من سداد KNET',
            operationEn: 'Verifying KNET payment',
            isArabic: widget.isAr,
          );
        }
        return;
      }

      if (!silent) {
        setState(() {
          _statusNote = widget.isAr
              ? '⏳ ما زالت عملية KNET قيد الانتظار لدى البوابة (${st.isEmpty ? "Pending" : st})...'
              : '⏳ KNET transaction still pending (${st.isEmpty ? "Pending" : st})...';
        });
      }
    } catch (e) {
      if (!silent && mounted) {
        IntegrationErrorHandler.showError(
          context,
          e,
          providerName: widget.provider.providerNameAr,
          endpoint: '/integrations/payment-links/${widget.linkRecord.linkId}/refresh',
          operationAr: 'التحقق من سداد KNET',
          operationEn: 'Verifying KNET payment',
          isArabic: widget.isAr,
        );
      }
    } finally {
      if (mounted) setState(() => _isChecking = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final isAr = widget.isAr;
    final gwName = isAr
        ? widget.provider.providerNameAr
        : (widget.provider.providerNameEn.isNotEmpty
            ? widget.provider.providerNameEn
            : widget.provider.providerCode);
    final isFailed = _currentStatus.toLowerCase() == 'failed' ||
        _currentStatus.toLowerCase() == 'expired';

    return AlertDialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
      titlePadding: const EdgeInsets.fromLTRB(18, 16, 18, 8),
      title: Row(
        children: [
          Container(
            padding: const EdgeInsets.all(8),
            decoration: BoxDecoration(
              color: const Color(0xFF0F766E).withValues(alpha: 0.12),
              borderRadius: BorderRadius.circular(10),
            ),
            child: const Icon(Icons.credit_card_rounded,
                color: Color(0xFF0F766E), size: 24),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  isAr ? 'الدفع المباشر عبر KNET' : 'Direct KNET Checkout',
                  style: const TextStyle(
                      fontSize: 16, fontWeight: FontWeight.bold),
                ),
                Text(
                  gwName,
                  style:
                      const TextStyle(fontSize: 12, color: Color(0xFF64748B)),
                ),
              ],
            ),
          ),
        ],
      ),
      content: SizedBox(
        width: 420,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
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
                  Text(
                    isAr
                        ? 'فاتورة #${widget.linkRecord.invId}'
                        : 'Invoice #${widget.linkRecord.invId}',
                    style: const TextStyle(
                        fontWeight: FontWeight.w600, color: Color(0xFF134E4A)),
                  ),
                  Text(
                    '${widget.linkRecord.amount.toStringAsFixed(3)} KWD',
                    style: const TextStyle(
                        fontSize: 18,
                        fontWeight: FontWeight.bold,
                        color: Color(0xFF0F766E)),
                  ),
                ],
              ),
            ),
            if (widget.provider.enableNfcMode && _nfcNote.isNotEmpty) ...[
              const SizedBox(height: 10),
              Container(
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: const Color(0xFFEFF6FF),
                  borderRadius: BorderRadius.circular(10),
                  border: Border.all(color: const Color(0xFFBFDBFE)),
                ),
                child: Row(
                  children: [
                    const Icon(Icons.nfc_rounded,
                        color: Color(0xFF1D4ED8), size: 22),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        _nfcNote,
                        style: const TextStyle(
                            fontSize: 12,
                            color: Color(0xFF1E3A8A),
                            fontWeight: FontWeight.w500),
                      ),
                    ),
                  ],
                ),
              ),
            ],
            const SizedBox(height: 12),
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: isFailed
                    ? const Color(0xFFFEF2F2)
                    : (_paidConfirmed
                        ? const Color(0xFFF0FDF4)
                        : const Color(0xFFFFFBEB)),
                borderRadius: BorderRadius.circular(10),
                border: Border.all(
                  color: isFailed
                      ? const Color(0xFFFCA5A5)
                      : (_paidConfirmed
                          ? const Color(0xFF86EFAC)
                          : const Color(0xFFFDE68A)),
                ),
              ),
              child: Row(
                children: [
                  if (!_paidConfirmed && !isFailed)
                    const SizedBox(
                      width: 18,
                      height: 18,
                      child: CircularProgressIndicator(strokeWidth: 2.2),
                    )
                  else
                    Icon(
                      _paidConfirmed
                          ? Icons.check_circle_rounded
                          : Icons.error_outline_rounded,
                      color: _paidConfirmed
                          ? const Color(0xFF16A34A)
                          : const Color(0xFFDC2626),
                    ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Text(
                      _statusNote,
                      style: TextStyle(
                        fontSize: 12.5,
                        fontWeight: FontWeight.w600,
                        color: isFailed
                            ? const Color(0xFF991B1B)
                            : const Color(0xFF334155),
                      ),
                    ),
                  ),
                ],
              ),
            ),
            const SizedBox(height: 14),
            ElevatedButton.icon(
              onPressed: _isLaunching ? null : _launchKnetCheckout,
              icon: const Icon(Icons.open_in_browser_rounded),
              label: Text(
                isAr
                    ? '🌐 فتح / إعادة فتح صفحة KNET للدفع'
                    : '🌐 Open / Reopen KNET Payment Page',
                style: const TextStyle(fontWeight: FontWeight.bold),
              ),
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFF0F766E),
                foregroundColor: Colors.white,
                padding: const EdgeInsets.symmetric(vertical: 12),
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(10)),
              ),
            ),
            const SizedBox(height: 8),
            OutlinedButton.icon(
              onPressed:
                  _isChecking ? null : () => _verifyStatusNow(silent: false),
              icon: const Icon(Icons.sync_rounded),
              label: Text(
                _isChecking
                    ? (isAr ? 'جاري التحقق...' : 'Verifying...')
                    : (isAr
                        ? '🔄 تحقق من إتمام السداد الآن'
                        : '🔄 Check Payment Status Now'),
              ),
              style: OutlinedButton.styleFrom(
                padding: const EdgeInsets.symmetric(vertical: 11),
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(10)),
              ),
            ),
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: _paidConfirmed
              ? null
              : () => Navigator.of(context).pop(false),
          child: Text(
            isAr
                ? 'إغلاق (إبقاء العملية بدون تأكيد سداد)'
                : 'Close (Leave payment unconfirmed)',
            style: const TextStyle(color: Color(0xFFDC2626)),
          ),
        ),
      ],
    );
  }
}
