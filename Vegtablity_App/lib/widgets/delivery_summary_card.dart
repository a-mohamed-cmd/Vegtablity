import 'package:flutter/material.dart';
import '../core/localization/app_localizations.dart';

/// يتحقق مما إذا كانت الفاتورة تحتوي على أي بيانات توصيل للعميل.
bool hasAnyDeliveryFields({
  String? customerName,
  String? phone,
  String? address,
  String? deliveryDate,
  String? deliveryTime,
}) {
  return (customerName != null && customerName.trim().isNotEmpty) ||
      (phone != null && phone.trim().isNotEmpty) ||
      (address != null && address.trim().isNotEmpty) ||
      (deliveryDate != null && deliveryDate.trim().isNotEmpty) ||
      (deliveryTime != null && deliveryTime.trim().isNotEmpty);
}

/// يستخلص القيمة الابتدائية لحقل توصيل من بيانات العميل المختار (مع استبعاد عميل النقدي العام).
String? initialDeliveryPartnerValue(
  String? currentValue,
  Map<String, dynamic>? partner,
  String partnerField,
) {
  if (currentValue != null && currentValue.trim().isNotEmpty) {
    return currentValue;
  }
  if (partner == null) return null;
  final partnerName = (partner['PartnerName']?.toString() ?? '').trim();
  if (partner['PartnerID'] == null ||
      partnerName == 'نقدي عام' ||
      partnerName == 'سند مباشر') {
    return null;
  }
  final raw = (partner[partnerField]?.toString() ?? '').trim();
  return raw.isEmpty ? null : raw;
}

/// الكارت الموحد لإدخال وتعديل بيانات توصيل العميل في شاشة الفاتورة (يظهر فقط في وضع temp_order).
class DeliverySummaryCard extends StatelessWidget {
  final GlobalKey? cardKey;
  final String? customerName;
  final String? phone;
  final String? address;
  final String? deliveryDate;
  final String? deliveryTime;
  final VoidCallback onTap;
  final EdgeInsetsGeometry padding;

  const DeliverySummaryCard({
    super.key,
    this.cardKey,
    this.customerName,
    this.phone,
    this.address,
    this.deliveryDate,
    this.deliveryTime,
    required this.onTap,
    this.padding = const EdgeInsets.fromLTRB(12, 0, 12, 8),
  });

  @override
  Widget build(BuildContext context) {
    final bool hasData = hasAnyDeliveryFields(
      customerName: customerName,
      phone: phone,
      address: address,
      deliveryDate: deliveryDate,
      deliveryTime: deliveryTime,
    );

    final cName = customerName?.trim() ?? '';
    final cPhone = phone?.trim() ?? '';
    final cAddress = address?.trim() ?? '';
    final cDate = deliveryDate?.trim() ?? '';
    final cTime = deliveryTime?.trim() ?? '';

    final List<String> summaryParts = [];
    if (cName.isNotEmpty) {
      summaryParts.add(cName);
    }
    if (cPhone.isNotEmpty) {
      summaryParts.add(cPhone);
    }
    if (cAddress.isNotEmpty) {
      summaryParts.add(cAddress);
    }
    final String schedule = [
      if (cDate.isNotEmpty) cDate,
      if (cTime.isNotEmpty) cTime,
    ].join('  ');
    if (schedule.isNotEmpty) {
      summaryParts.add('${context.tr('pos_delivery_schedule_label')}: $schedule');
    }

    return Padding(
      padding: padding,
      child: InkWell(
        key: cardKey,
        borderRadius: BorderRadius.circular(14),
        onTap: onTap,
        child: Container(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
          decoration: BoxDecoration(
            color: hasData ? const Color(0xFFF0FDFA) : Colors.white,
            borderRadius: BorderRadius.circular(14),
            border: Border.all(
              color: hasData
                  ? const Color(0xFF5EEAD4)
                  : const Color(0xFFE2E8F0),
            ),
          ),
          child: Row(
            children: [
              Container(
                padding:
                    const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                decoration: BoxDecoration(
                  color: const Color(0xFF0F766E),
                  borderRadius: BorderRadius.circular(10),
                ),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      hasData
                          ? Icons.edit_location_alt_rounded
                          : Icons.add_location_alt_rounded,
                      color: Colors.white,
                      size: 16,
                    ),
                    const SizedBox(width: 4),
                    Text(
                      hasData
                          ? context.tr('pos_delivery_edit_btn')
                          : context.tr('pos_delivery_add_btn'),
                      style: const TextStyle(
                        color: Colors.white,
                        fontWeight: FontWeight.bold,
                        fontSize: 12,
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    Text(
                      context.tr('pos_delivery_card_title'),
                      style: const TextStyle(
                        color: Color(0xFF0F766E),
                        fontWeight: FontWeight.bold,
                        fontSize: 12.5,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      hasData
                          ? summaryParts.join(' • ')
                          : context.tr('pos_delivery_empty_hint'),
                      textAlign: TextAlign.right,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: TextStyle(
                        color: hasData
                            ? const Color(0xFF0F172A)
                            : const Color(0xFF64748B),
                        fontSize: 12,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
