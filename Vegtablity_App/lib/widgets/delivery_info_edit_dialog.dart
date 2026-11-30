import 'package:flutter/material.dart';
import '../screens/delivery_info_page.dart';

export '../screens/delivery_info_page.dart' show DeliveryInfoDraft, DeliveryInfoPage, showDeliveryInfoPage;

/// Delegates to the full-screen [showDeliveryInfoPage] transition.
Future<DeliveryInfoDraft?> showDeliveryInfoEditDialog({
  required BuildContext context,
  GlobalKey? sourceKey,
  String? initialCustomerName,
  String? initialPhone,
  String? initialAddress,
  String? initialDeliveryDate,
  String? initialDeliveryTime,
  String? initialNotes,
}) {
  return showDeliveryInfoPage(
    context: context,
    sourceKey: sourceKey,
    initialCustomerName: initialCustomerName,
    initialPhone: initialPhone,
    initialAddress: initialAddress,
    initialDeliveryDate: initialDeliveryDate,
    initialDeliveryTime: initialDeliveryTime,
    initialNotes: initialNotes,
  );
}
