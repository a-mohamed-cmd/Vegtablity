import 'package:dio/dio.dart';
import '../../models/integration_models.dart';

/// Isolated UPayments API v1 client for Flutter (mirrors Tap & MyFatoorah parity).
/// Supports: POST /charge, GET /get-payment-status (track_id / session_id / invoice_id).
class UPaymentsGatewayService {
  static const String sandboxBaseUrl = 'https://sandboxapi.upayments.com/api/v1';
  static const String liveBaseUrl = 'https://uapi.upayments.com/api/v1';

  String resolveBaseUrl(IntegrationProviderModel provider) {
    final configured = provider.baseUrl.trim().replaceAll(RegExp(r'/$'), '');
    if (configured.isNotEmpty) return configured;
    final isLive = provider.environmentMode.toLowerCase() == 'live';
    return isLive ? liveBaseUrl : sandboxBaseUrl;
  }

  Dio _buildGatewayDio(String secretKey) {
    return Dio(
      BaseOptions(
        connectTimeout: const Duration(seconds: 20),
        receiveTimeout: const Duration(seconds: 20),
        headers: {
          'Authorization': 'Bearer ${secretKey.trim()}',
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
      ),
    );
  }

  String extractErrorDetails(dynamic data) {
    if (data is! Map) return data?.toString() ?? '';
    final map = Map<String, dynamic>.from(data);
    final parts = <String>[];

    for (final key in const ['message', 'Message', 'error', 'detail']) {
      final val = (map[key] ?? '').toString().trim();
      if (val.isNotEmpty) parts.add(val);
    }

    final errs = map['errors'];
    if (errs is Map) {
      errs.forEach((k, v) {
        if (v is List) {
          for (final item in v) {
            if (item != null && item.toString().trim().isNotEmpty) {
              parts.add('$k: $item');
            }
          }
        } else if (v != null && v.toString().trim().isNotEmpty) {
          parts.add('$k: $v');
        }
      });
    } else if (errs is List) {
      for (final item in errs) {
        if (item != null && item.toString().trim().isNotEmpty) {
          parts.add(item.toString());
        }
      }
    }
    return parts.join(' | ');
  }

  String _extractSessionIdFromLink(String paymentUrl) {
    if (paymentUrl.isEmpty) return '';
    try {
      final uri = Uri.tryParse(paymentUrl);
      if (uri != null) {
        return (uri.queryParameters['session_id'] ??
                uri.queryParameters['sessionId'] ??
                '')
            .trim();
      }
    } catch (_) {}
    return '';
  }

  Future<Map<String, String>?> createPaymentLink({
    required IntegrationProviderModel provider,
    required int invId,
    required double amount,
    required String currencyCode,
    required String customerName,
    required String phoneDigits,
    required String callbackUrl,
    String? description,
    String? customerEmail,
  }) async {
    final secret = provider.secretKey.trim();
    if (secret.isEmpty) return null;

    final dio = _buildGatewayDio(secret);
    final baseUrl = resolveBaseUrl(provider);
    final orderRef = 'ORD_${invId}_${DateTime.now().millisecondsSinceEpoch}';
    final amountVal = double.parse(amount.toStringAsFixed(3));
    final descText = (description != null && description.trim().isNotEmpty)
        ? description.trim()
        : 'Invoice #$invId';
    final emailVal = (customerEmail != null && customerEmail.trim().isNotEmpty)
        ? customerEmail.trim()
        : 'customer@vegtablity.local';
    final notificationType =
        (provider.autoSendSms && phoneDigits.isNotEmpty) ? 'sms' : 'link';

    final res = await dio.post(
      '$baseUrl/charge',
      data: {
        'products': [
          {
            'name': 'Invoice #$invId',
            'description': descText,
            'price': amountVal,
            'quantity': 1,
          }
        ],
        'order': {
          'id': orderRef,
          'reference': 'INV_$invId',
          'description': descText,
          'currency': currencyCode.isEmpty ? 'KWD' : currencyCode,
          'amount': amountVal,
        },
        'language': 'ar',
        'paymentGateway': {'src': 'create-invoice'},
        'notificationType': notificationType,
        'reference': {'id': 'INV_$invId'},
        'customer': {
          'uniqueId': 'CUST_$invId',
          'name': customerName.trim().isEmpty ? 'عميل نقدي' : customerName.trim(),
          'email': emailVal,
          'mobile': '+965$phoneDigits',
        },
        'returnUrl': callbackUrl,
        'cancelUrl': callbackUrl,
        'notificationUrl': callbackUrl,
      },
    );

    if (res.data is Map) {
      final map = Map<String, dynamic>.from(res.data);
      if (map['status'] == false) {
        throw Exception(extractErrorDetails(map));
      }
      final dObj = map['data'] is Map
          ? Map<String, dynamic>.from(map['data'])
          : map;
      final payUrl = (dObj['link'] ?? '').toString().trim();
      final trackId = (dObj['trackId'] ?? dObj['track_id'] ?? '').toString().trim();
      final invoiceId = (dObj['invoice_id'] ?? dObj['invoiceId'] ?? '').toString().trim();
      final sessionId = (dObj['session_id'] ?? dObj['sessionId'] ?? '').toString().trim().isNotEmpty
          ? (dObj['session_id'] ?? dObj['sessionId'] ?? '').toString().trim()
          : _extractSessionIdFromLink(payUrl);

      final extChargeId = trackId.isNotEmpty
          ? trackId
          : (invoiceId.isNotEmpty
              ? 'invoice_id:$invoiceId'
              : (sessionId.isNotEmpty ? 'session_id:$sessionId' : orderRef));
      final extInvoiceId = (dObj['order_id'] ?? dObj['orderId'] ?? orderRef)
          .toString()
          .trim();

      if (payUrl.isNotEmpty) {
        return {
          'PaymentUrl': payUrl,
          'ExternalChargeID': extChargeId,
          'ExternalInvoiceID': extInvoiceId,
        };
      }
    }
    return null;
  }

  Future<String> checkPaymentStatus({
    required IntegrationProviderModel provider,
    required String externalId,
  }) async {
    final secret = provider.secretKey.trim();
    final trimmed = externalId.trim();
    if (secret.isEmpty || trimmed.isEmpty) return 'Pending';

    final dio = _buildGatewayDio(secret);
    final baseUrl = resolveBaseUrl(provider);
    final String url;
    final lower = trimmed.toLowerCase();
    if (lower.startsWith('session_id:')) {
      final sid = Uri.encodeQueryComponent(trimmed.split(':').sublist(1).join(':').trim());
      url = '$baseUrl/get-payment-status?session_id=$sid';
    } else if (lower.startsWith('invoice_id:')) {
      final iid = Uri.encodeQueryComponent(trimmed.split(':').sublist(1).join(':').trim());
      url = '$baseUrl/get-payment-status?invoice_id=$iid';
    } else {
      url = '$baseUrl/get-payment-status/${Uri.encodeComponent(trimmed)}';
    }

    final res = await dio.get(url);
    if (res.data is Map) {
      final map = Map<String, dynamic>.from(res.data);
      final dObj = map['data'] is Map ? Map<String, dynamic>.from(map['data']) : map;
      final txObj = dObj['transaction'] is Map ? Map<String, dynamic>.from(dObj['transaction']) : dObj;
      final raw = (txObj['result'] ?? dObj['result'] ?? map['result'] ?? '')
          .toString()
          .trim()
          .toUpperCase();
      final isTerminal = txObj['isTerminalStatus'] == true || dObj['isTerminalStatus'] == true;
      if (raw == 'CAPTURED' || raw == 'PAID' || raw == 'SUCCESS' || raw == 'APPROVED') {
        return 'Paid';
      }
      if (raw == 'REFUNDED') return 'Refunded';
      if (raw == 'CANCELED' || raw == 'CANCELLED' || raw == 'EXPIRED') return 'Expired';
      if (raw == 'NOT CAPTURED' || raw == 'FAILED' || raw == 'DECLINED') {
        return isTerminal ? 'Expired' : 'Failed';
      }
    }
    return 'Pending';
  }
}
