import 'package:dio/dio.dart';
import '../../models/integration_models.dart';
import 'myfatoorah_gateway_service.dart';

/// Isolated Direct KNET Payment client for Flutter (TAP_KNET & MYFATOORAH_KNET).
/// Routes directly to KNET (Tap: src_kw.knet, MyFatoorah: InitiatePayment kn -> ExecutePayment)
/// without showing intermediate card/wallet selection screens.
class KnetDirectGatewayService {
  Dio _buildDio(String secret) {
    return Dio(
      BaseOptions(
        connectTimeout: const Duration(seconds: 20),
        receiveTimeout: const Duration(seconds: 20),
        headers: {
          'Authorization': 'Bearer ${secret.trim()}',
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
      ),
    );
  }

  Future<Map<String, String>?> createDirectKnetSession({
    required IntegrationProviderModel provider,
    required int invId,
    required double amount,
    required String customerName,
    required String phoneDigits,
    required String callbackUrl,
    String? description,
  }) async {
    final code = provider.providerCode.toUpperCase();
    final secret = provider.secretKey.trim();
    if (secret.isEmpty) return null;

    if (code == 'TAP_KNET') {
      final baseUrl = provider.baseUrl.trim().isNotEmpty
          ? provider.baseUrl.trim().replaceAll(RegExp(r'/$'), '')
          : 'https://api.tap.company/v2';
      final dio = _buildDio(secret);
      final res = await dio.post(
        '$baseUrl/charges',
        data: {
          'amount': double.parse(amount.toStringAsFixed(3)),
          'currency': 'KWD',
          'customer_initiated': true,
          'threeDSecure': true,
          'save_card': false,
          'description': (description != null && description.trim().isNotEmpty)
              ? description.trim()
              : 'سداد KNET مباشر - فاتورة #$invId',
          'statement_descriptor': 'KNET Payment',
          'metadata': {'invoice_id': '$invId'},
          'reference': {'transaction': 'txn_knet_$invId', 'order': 'ORD_$invId'},
          'customer': {
            'first_name': customerName.trim().isEmpty ? 'عميل نقدي' : customerName.trim(),
            'email': 'customer@vegtablity.local',
            'phone': {'country_code': '965', 'number': phoneDigits},
          },
          'source': {'id': 'src_kw.knet'},
          'post': {'url': callbackUrl},
          'redirect': {'url': callbackUrl},
        },
      );

      if (res.data is Map) {
        final map = Map<String, dynamic>.from(res.data);
        final tx = map['transaction'] is Map
            ? Map<String, dynamic>.from(map['transaction'])
            : <String, dynamic>{};
        final payUrl = (tx['url'] ?? map['url'] ?? '').toString().trim();
        final extId = (map['id'] ?? '').toString().trim();
        if (payUrl.isNotEmpty) {
          return {
            'PaymentUrl': payUrl,
            'ExternalChargeID': extId,
            'ExternalInvoiceID': extId,
          };
        }
      }
      return null;
    } else if (code == 'MYFATOORAH_KNET') {
      final mf = MyFatoorahGatewayService();
      final methods = await mf.initiatePayment(
        provider: provider,
        invoiceAmount: amount,
        currencyIso: 'KWD',
      );
      int knetMethodId = 1;
      for (final m in methods) {
        final mCode = (m['PaymentMethodCode'] ?? '').toString().trim().toLowerCase();
        final mName = (m['PaymentMethodEn'] ?? '').toString().trim().toLowerCase();
        if (mCode == 'kn' || mCode == 'knet' || mName.contains('knet')) {
          final parsed = int.tryParse((m['PaymentMethodId'] ?? '').toString());
          if (parsed != null && parsed > 0) {
            knetMethodId = parsed;
            break;
          }
        }
      }
      return await mf.createPaymentLink(
        provider: provider,
        invId: invId,
        amount: amount,
        currencyCode: 'KWD',
        customerName: customerName,
        phoneDigits: phoneDigits,
        callbackUrl: callbackUrl,
        description: description ?? 'Direct KNET Invoice #$invId',
        paymentMethodId: knetMethodId,
      );
    }
    return null;
  }
}
