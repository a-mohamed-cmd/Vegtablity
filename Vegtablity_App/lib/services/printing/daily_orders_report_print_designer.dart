import 'dart:convert';
import 'dart:ui' as ui;
import 'package:flutter/foundation.dart';
import 'package:sunmi_printer_plus/sunmi_printer_plus.dart';
import '../../models/daily_orders_report_model.dart';
import 'printer_base.dart';

/// كلاس مستقل وقابل لإعادة الاستخدام لطباعة تقرير الطلبات اليومية المجمع
/// (Summary of Delivery + تفاصيل كل طلب وفاتورة) مع دعم مقاسي 80mm و 58mm وكافة أنواع الطابعات.
class DailyOrdersReportPrintDesigner {
  static String _formatCompanyHeaderLine(
      Map<String, dynamic>? companySettings, bool isArabic) {
    final name = companySettings?['CompanyName']?.toString().trim() ?? '';
    if (name.isNotEmpty) return name;
    return isArabic
        ? 'تقرير الطلبات اليومية'
        : 'Daily Delivery Orders Report';
  }

  static List<int> _encodeUtf8WithLine(String text) =>
      utf8.encode('$text\n');

  static String _formatOrderNumbersLine(List<int> orderNumbers) {
    if (orderNumbers.isEmpty) return '--';
    return orderNumbers.map((id) => '#$id').join(', ');
  }

  // =========================================================================
  // 1. SUNMI / BLUETOOTH / DEFAULT MODE
  // =========================================================================

  static Future<void> printSunmiDailyOrdersReport({
    required DailyOrdersReportModel report,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    bool includeSummary = true,
    bool includeIndividualOrders = true,
  }) async {
    try {
      await SunmiPrinter.initPrinter();
      await SunmiPrinter.startTransactionPrint(true);

      final String sep = PrinterBase.getSeparator(paperSize);
      final String dSep = PrinterBase.getDashedSeparator(paperSize);
      final String cSymbol =
          PrinterBase.getCurrencySymbol(companySettings, isArabic: isArabic);

      final String companyName =
          _formatCompanyHeaderLine(companySettings, isArabic);
      final String address =
          companySettings?['Address']?.toString().trim() ?? '';
      final String phone = companySettings?['Phone']?.toString().trim() ?? '';

      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(companyName,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      if (address.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'العنوان: $address' : 'Address: $address',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }
      if (phone.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'الهاتف: $phone' : 'Phone: $phone',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      await SunmiPrinter.printText(
        isArabic
            ? '*** تقرير الطلبات اليومية المجمع ***'
            : '*** DAILY DELIVERY ORDERS REPORT ***',
        style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true),
      );
      await SunmiPrinter.printText(
        isArabic ? 'التاريخ: ${report.date}' : 'Date: ${report.date}',
        style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true),
      );
      if (openWarehouseName != null && openWarehouseName.isNotEmpty) {
        await SunmiPrinter.printText(
          isArabic
              ? 'المستودع: $openWarehouseName'
              : 'Warehouse: $openWarehouseName',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER),
        );
      }
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      if (includeSummary) {
        await SunmiPrinter.printText(
          isArabic
              ? '=== ملخص الطلبات (SUMMARY OF DELIVERY) ==='
              : '=== SUMMARY OF DELIVERY ===',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true),
        );
        await SunmiPrinter.printText(
          isArabic
              ? 'عدد الطلبات: ${report.totalOrders}'
              : 'Total Orders: ${report.totalOrders}',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
        );
        await SunmiPrinter.printText(
          isArabic
              ? 'إجمالي المبالغ: ${PrinterBase.formatCurrency(report.totalAmount)} $cSymbol'
              : 'Total Amount: ${PrinterBase.formatCurrency(report.totalAmount)} $cSymbol',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
        );
        await SunmiPrinter.printText(
          isArabic
              ? 'المدفوع: ${PrinterBase.formatCurrency(report.totalPaid)} | المتبقي: ${PrinterBase.formatCurrency(report.totalRemainder)} $cSymbol'
              : 'Paid: ${PrinterBase.formatCurrency(report.totalPaid)} | Due: ${PrinterBase.formatCurrency(report.totalRemainder)} $cSymbol',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
        );
        await SunmiPrinter.printText(
          isArabic
              ? 'أرقام الطلبات: ${_formatOrderNumbersLine(report.orderNumbers)}'
              : 'Order IDs: ${_formatOrderNumbersLine(report.orderNumbers)}',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
        );

        await SunmiPrinter.printText(dSep,
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
        await SunmiPrinter.printText(
          isArabic
              ? 'الأصناف المجمعة وكمياتها:'
              : 'Aggregated Items & Quantities:',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
        );

        for (final agg in report.itemsSummary) {
          final qtyLabel =
              PrinterBase.formatQuantity(agg.totalQuantity, agg.unitName).trim();
          final line = isArabic
              ? '• ${agg.productName} : $qtyLabel (${agg.ordersCount} طلب)'
              : '• ${agg.productName} : $qtyLabel (${agg.ordersCount} orders)';
          await SunmiPrinter.printText(line,
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
        }
        await SunmiPrinter.printText(sep,
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }

      if (includeIndividualOrders && report.orders.isNotEmpty) {
        await SunmiPrinter.printText(
          isArabic
              ? '=== تفاصيل طلبات وفواتير اليوم ==='
              : '=== INDIVIDUAL ORDERS & INVOICES ===',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true),
        );
        for (int idx = 0; idx < report.orders.length; idx++) {
          final ord = report.orders[idx];
          await SunmiPrinter.printText(dSep,
              style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
          await SunmiPrinter.printText(
            isArabic
                ? 'طلب ${idx + 1}/${report.orders.length} — فاتورة #${ord.invId}'
                : 'Order ${idx + 1}/${report.orders.length} — Inv #${ord.invId}',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
          );
          if (ord.deliveryTime.isNotEmpty) {
            await SunmiPrinter.printText(
              isArabic
                  ? 'وقت التوصيل: ${ord.deliveryTime}'
                  : 'Time: ${ord.deliveryTime}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
            );
          }
          if (ord.customerName.isNotEmpty) {
            await SunmiPrinter.printText(
              isArabic
                  ? 'المستلم: ${ord.customerName}'
                  : 'Customer: ${ord.customerName}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
            );
          }
          if (ord.phone.isNotEmpty) {
            await SunmiPrinter.printText(
              isArabic ? 'الهاتف: ${ord.phone}' : 'Phone: ${ord.phone}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
            );
          }
          if (ord.address.isNotEmpty) {
            await SunmiPrinter.printText(
              isArabic ? 'العنوان: ${ord.address}' : 'Address: ${ord.address}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
            );
          }
          if (ord.notes.isNotEmpty) {
            await SunmiPrinter.printText(
              isArabic ? 'ملاحظات: ${ord.notes}' : 'Notes: ${ord.notes}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
            );
          }
          for (final item in ord.details) {
            final qStr =
                PrinterBase.formatQuantity(item.quantity, item.unitName).trim();
            await SunmiPrinter.printText(
              '  - ${item.productName}: $qStr = ${PrinterBase.formatCurrency(item.totalPrice)}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
            );
          }
          await SunmiPrinter.printText(
            isArabic
                ? 'الصافي: ${PrinterBase.formatCurrency(ord.netAmount)} $cSymbol (${ord.paymentStatus})'
                : 'Net: ${PrinterBase.formatCurrency(ord.netAmount)} $cSymbol (${ord.paymentStatus})',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
          );
        }
      }

      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.lineWrap(3);
      try {
        await SunmiPrinter.cutPaper();
      } catch (_) {
        await SunmiPrinter.cut();
      }
      await SunmiPrinter.exitTransactionPrint(true);
    } catch (e) {
      if (kDebugMode) print('Error printing Sunmi daily orders report: $e');
    }
  }

  // =========================================================================
  // 2. ESC/POS DIRECT TEXT MODE (80mm / 58mm)
  // =========================================================================

  static List<int> buildDirectTextDailyOrdersReportBytes({
    required DailyOrdersReportModel report,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    bool includeSummary = true,
    bool includeIndividualOrders = true,
  }) {
    final List<int> bytes = [];
    final String sep = PrinterBase.getSeparator(paperSize);
    final String dSep = PrinterBase.getDashedSeparator(paperSize);
    final String cSymbol =
        PrinterBase.getCurrencySymbol(companySettings, isArabic: isArabic);
    final String companyName =
        _formatCompanyHeaderLine(companySettings, isArabic);

    bytes.addAll([0x1B, 0x40]);
    bytes.addAll([0x1B, 0x61, 0x01]);
    bytes.addAll(_encodeUtf8WithLine(sep));
    bytes.addAll(_encodeUtf8WithLine(companyName));
    bytes.addAll(_encodeUtf8WithLine(isArabic
        ? 'تقرير الطلبات اليومية - ${report.date}'
        : 'Daily Delivery Report - ${report.date}'));
    if (openWarehouseName != null && openWarehouseName.isNotEmpty) {
      bytes.addAll(_encodeUtf8WithLine(openWarehouseName));
    }
    bytes.addAll(_encodeUtf8WithLine(sep));

    bytes.addAll([0x1B, 0x61, 0x02]);
    if (includeSummary) {
      bytes.addAll(_encodeUtf8WithLine(isArabic
          ? 'ملخص التوصيل (Summary):'
          : 'Summary of Delivery:'));
      bytes.addAll(_encodeUtf8WithLine(isArabic
          ? 'عدد الطلبات: ${report.totalOrders} | الإجمالي: ${PrinterBase.formatCurrency(report.totalAmount)} $cSymbol'
          : 'Orders: ${report.totalOrders} | Total: ${PrinterBase.formatCurrency(report.totalAmount)} $cSymbol'));
      bytes.addAll(_encodeUtf8WithLine(isArabic
          ? 'أرقام الفواتير: ${_formatOrderNumbersLine(report.orderNumbers)}'
          : 'Invoices: ${_formatOrderNumbersLine(report.orderNumbers)}'));
      bytes.addAll(_encodeUtf8WithLine(dSep));
      for (final agg in report.itemsSummary) {
        final qtyStr =
            PrinterBase.formatQuantity(agg.totalQuantity, agg.unitName).trim();
        bytes.addAll(_encodeUtf8WithLine(
            '• ${agg.productName} : $qtyStr (${agg.ordersCount})'));
      }
      bytes.addAll(_encodeUtf8WithLine(sep));
    }

    if (includeIndividualOrders) {
      for (final ord in report.orders) {
        bytes.addAll(_encodeUtf8WithLine(
            '#${ord.invId} | ${ord.deliveryTime} | ${ord.customerName} | ${ord.phone}'));
        if (ord.address.isNotEmpty) {
          bytes.addAll(_encodeUtf8WithLine(ord.address));
        }
        for (final item in ord.details) {
          final qtyStr =
              PrinterBase.formatQuantity(item.quantity, item.unitName).trim();
          bytes.addAll(_encodeUtf8WithLine(
              '  - ${item.productName}: $qtyStr = ${PrinterBase.formatCurrency(item.totalPrice)}'));
        }
        bytes.addAll(_encodeUtf8WithLine(
            '${ord.paymentStatus} | ${PrinterBase.formatCurrency(ord.netAmount)} $cSymbol'));
        bytes.addAll(_encodeUtf8WithLine(dSep));
      }
    }

    bytes.addAll([0x1B, 0x64, 0x04]);
    bytes.addAll([0x1D, 0x56, 0x42, 0x00]);
    return bytes;
  }

  // =========================================================================
  // 3. CANVAS RASTER MODE (CRISP ARABIC RTL TABLES FOR 80mm / 58mm)
  // =========================================================================

  static Future<List<int>> renderDailyOrdersReportToCanvasEscPos({
    required DailyOrdersReportModel report,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    bool includeSummary = true,
    bool includeIndividualOrders = true,
  }) async {
    final List<int> allBytes = [];

    final List<Future<List<int>> Function(bool isLast)> sections = [];

    if (includeSummary) {
      sections.add((isLast) => _renderSummaryCanvasSection(
            report: report,
            companySettings: companySettings,
            paperSize: paperSize,
            openWarehouseName: openWarehouseName,
            isArabic: isArabic,
            cutPaper: isLast,
          ));
    }

    if (includeIndividualOrders && report.orders.isNotEmpty) {
      // Chunk orders (up to 4 orders per canvas chunk) so printer RAM never overflows
      const int chunkSize = 4;
      for (int start = 0; start < report.orders.length; start += chunkSize) {
        final int end = (start + chunkSize > report.orders.length)
            ? report.orders.length
            : start + chunkSize;
        final subOrders = report.orders.sublist(start, end);
        final bool isFirstOrderChunk = start == 0;
        sections.add((isLast) => _renderOrdersChunkCanvasSection(
              report: report,
              ordersChunk: subOrders,
              startIndex: start,
              showSectionTitle: isFirstOrderChunk,
              showCompanyHeader: !includeSummary && isFirstOrderChunk,
              companySettings: companySettings,
              paperSize: paperSize,
              isArabic: isArabic,
              cutPaper: isLast,
            ));
      }
    }

    for (int i = 0; i < sections.length; i++) {
      final bool isLast = (i == sections.length - 1);
      final chunkBytes = await sections[i](isLast);
      allBytes.addAll(chunkBytes);
    }

    return allBytes;
  }

  static Future<List<int>> _renderSummaryCanvasSection({
    required DailyOrdersReportModel report,
    Map<String, dynamic>? companySettings,
    required int paperSize,
    String? openWarehouseName,
    required bool isArabic,
    required bool cutPaper,
  }) async {
    final int canvasWidth = paperSize == 80 ? 576 : 384;
    final double textWidth = canvasWidth.toDouble() - 20.0;
    final double titleSize = paperSize == 80 ? 27.0 : 21.0;
    final double headerSize = paperSize == 80 ? 22.0 : 17.5;
    final double bodySize = paperSize == 80 ? 19.5 : 15.5;
    final double smallSize = paperSize == 80 ? 17.5 : 14.0;
    final String cSymbol =
        PrinterBase.getCurrencySymbol(companySettings, isArabic: isArabic);

    final _CanvasBuilder cb = _CanvasBuilder(
      canvasWidth: canvasWidth,
      textWidth: textWidth,
      isArabic: isArabic,
      bodySize: bodySize,
      smallSize: smallSize,
      paperSize: paperSize,
    );

    // Logo if present
    final ui.Image? logoImage = await _decodeLogo(companySettings);
    if (logoImage != null) {
      cb.addCenteredImage(logoImage, maxWidthFactor: 0.42);
    }

    final String companyName =
        _formatCompanyHeaderLine(companySettings, isArabic);
    final String address =
        companySettings?['Address']?.toString().trim() ?? '';
    final String phone = companySettings?['Phone']?.toString().trim() ?? '';

    cb.addDivider();
    cb.addText(companyName,
        bold: true, fontSize: titleSize, align: ui.TextAlign.center);
    if (address.isNotEmpty) {
      cb.addText(isArabic ? 'العنوان: $address' : 'Address: $address',
          fontSize: smallSize, align: ui.TextAlign.center);
    }
    if (phone.isNotEmpty) {
      cb.addText(isArabic ? 'الهاتف: $phone' : 'Phone: $phone',
          fontSize: smallSize, align: ui.TextAlign.center);
    }
    cb.addDivider();

    cb.addText(
      isArabic
          ? '*** تقرير الطلبات اليومية المجمع ***'
          : '*** DAILY DELIVERY SUMMARY REPORT ***',
      bold: true,
      fontSize: headerSize,
      align: ui.TextAlign.center,
    );
    cb.addText(
      isArabic
          ? 'تاريخ التوصيل: ${report.date}'
          : 'Delivery Date: ${report.date}',
      bold: true,
      fontSize: bodySize,
      align: ui.TextAlign.center,
    );
    if (openWarehouseName != null && openWarehouseName.isNotEmpty) {
      cb.addText(
        isArabic
            ? 'المستودع: $openWarehouseName'
            : 'Warehouse: $openWarehouseName',
        fontSize: smallSize,
        align: ui.TextAlign.center,
      );
    }
    cb.addDivider(dashed: true);

    // Summary Box
    cb.addText(
      isArabic
          ? 'ملخص الطلبات (Summary of Delivery)'
          : 'Summary of Delivery',
      bold: true,
      fontSize: headerSize,
    );
    cb.addText(
      isArabic
          ? '• إجمالي عدد الطلبات: ${report.totalOrders}'
          : '• Total Orders: ${report.totalOrders}',
      bold: true,
      fontSize: bodySize,
    );
    cb.addText(
      isArabic
          ? '• إجمالي المبيعات: ${PrinterBase.formatCurrency(report.totalAmount)} $cSymbol'
          : '• Total Sales: ${PrinterBase.formatCurrency(report.totalAmount)} $cSymbol',
      bold: true,
      fontSize: bodySize,
    );
    cb.addText(
      isArabic
          ? '• المدفوع: ${PrinterBase.formatCurrency(report.totalPaid)} | المتبقي: ${PrinterBase.formatCurrency(report.totalRemainder)} $cSymbol'
          : '• Paid: ${PrinterBase.formatCurrency(report.totalPaid)} | Due: ${PrinterBase.formatCurrency(report.totalRemainder)} $cSymbol',
      fontSize: smallSize,
    );
    cb.addText(
      isArabic
          ? '• أرقام الفواتير: ${_formatOrderNumbersLine(report.orderNumbers)}'
          : '• Order Numbers: ${_formatOrderNumbersLine(report.orderNumbers)}',
      fontSize: smallSize,
      maxLines: 15,
    );
    cb.addDivider(dashed: true);

    // Aggregated Products Table Header
    cb.addText(
      isArabic
          ? 'جدول الأصناف المجمعة (${report.itemsSummary.length} صنف):'
          : 'Aggregated Products (${report.itemsSummary.length}):',
      bold: true,
      fontSize: headerSize,
    );
    cb.addDivider(dashed: true);

    for (int i = 0; i < report.itemsSummary.length; i++) {
      final agg = report.itemsSummary[i];
      final qtyStr =
          PrinterBase.formatQuantity(agg.totalQuantity, agg.unitName).trim();
      cb.addText(
        '${i + 1}. ${agg.productName}',
        bold: true,
        fontSize: bodySize,
      );
      cb.addText(
        isArabic
            ? '   الكمية: $qtyStr   |   الطلبات: ${agg.ordersCount}   |   ${PrinterBase.formatCurrency(agg.totalAmount)} $cSymbol'
            : '   Qty: $qtyStr   |   Orders: ${agg.ordersCount}   |   ${PrinterBase.formatCurrency(agg.totalAmount)} $cSymbol',
        fontSize: smallSize,
      );
    }

    cb.addDivider();
    return await cb.renderToRasterBytes(cutPaper: cutPaper);
  }

  static Future<List<int>> _renderOrdersChunkCanvasSection({
    required DailyOrdersReportModel report,
    required List<DailyOrderEntry> ordersChunk,
    required int startIndex,
    required bool showSectionTitle,
    required bool showCompanyHeader,
    Map<String, dynamic>? companySettings,
    required int paperSize,
    required bool isArabic,
    required bool cutPaper,
  }) async {
    final int canvasWidth = paperSize == 80 ? 576 : 384;
    final double textWidth = canvasWidth.toDouble() - 20.0;
    final double titleSize = paperSize == 80 ? 25.0 : 20.0;
    final double headerSize = paperSize == 80 ? 21.5 : 17.0;
    final double bodySize = paperSize == 80 ? 19.0 : 15.0;
    final double smallSize = paperSize == 80 ? 17.0 : 13.5;
    final String cSymbol =
        PrinterBase.getCurrencySymbol(companySettings, isArabic: isArabic);

    final _CanvasBuilder cb = _CanvasBuilder(
      canvasWidth: canvasWidth,
      textWidth: textWidth,
      isArabic: isArabic,
      bodySize: bodySize,
      smallSize: smallSize,
      paperSize: paperSize,
    );

    if (showCompanyHeader) {
      final String companyName =
          _formatCompanyHeaderLine(companySettings, isArabic);
      cb.addText(companyName,
          bold: true, fontSize: titleSize, align: ui.TextAlign.center);
      cb.addDivider();
    }

    if (showSectionTitle) {
      cb.addText(
        isArabic
            ? '*** تفاصيل طلبات وفواتير اليوم (${report.date}) ***'
            : '*** DAILY ORDERS & INVOICES (${report.date}) ***',
        bold: true,
        fontSize: headerSize,
        align: ui.TextAlign.center,
      );
      cb.addDivider(dashed: true);
    }

    for (int i = 0; i < ordersChunk.length; i++) {
      final ord = ordersChunk[i];
      final globalIdx = startIndex + i + 1;

      cb.addText(
        isArabic
            ? 'طلب #$globalIdx/${report.totalOrders}  —  فاتورة #${ord.invId}'
            : 'Order #$globalIdx/${report.totalOrders}  —  Inv #${ord.invId}',
        bold: true,
        fontSize: headerSize,
      );
      if (ord.deliveryTime.isNotEmpty) {
        cb.addText(
          isArabic
              ? 'الوقت: ${ord.deliveryTime}  |  الحالة: ${ord.paymentStatus}'
              : 'Time: ${ord.deliveryTime}  |  Status: ${ord.paymentStatus}',
          bold: true,
          fontSize: smallSize,
        );
      } else {
        cb.addText(
          isArabic
              ? 'الحالة: ${ord.paymentStatus}'
              : 'Status: ${ord.paymentStatus}',
          bold: true,
          fontSize: smallSize,
        );
      }
      if (ord.customerName.isNotEmpty) {
        cb.addText(
          isArabic
              ? 'المستلم: ${ord.customerName}'
              : 'Recipient: ${ord.customerName}',
          fontSize: bodySize,
        );
      }
      if (ord.phone.isNotEmpty) {
        cb.addText(
          isArabic ? 'الهاتف: ${ord.phone}' : 'Phone: ${ord.phone}',
          fontSize: bodySize,
        );
      }
      if (ord.address.isNotEmpty) {
        cb.addText(
          isArabic ? 'العنوان: ${ord.address}' : 'Address: ${ord.address}',
          fontSize: bodySize,
          maxLines: 6,
        );
      }
      if (ord.notes.isNotEmpty) {
        cb.addText(
          isArabic ? 'ملاحظات: ${ord.notes}' : 'Notes: ${ord.notes}',
          fontSize: smallSize,
          maxLines: 6,
        );
      }

      for (final det in ord.details) {
        final qStr =
            PrinterBase.formatQuantity(det.quantity, det.unitName).trim();
        cb.addText(
          '  • ${det.productName}: $qStr = ${PrinterBase.formatCurrency(det.totalPrice)}',
          fontSize: smallSize,
        );
      }

      cb.addText(
        isArabic
            ? 'الصافي: ${PrinterBase.formatCurrency(ord.netAmount)} $cSymbol (مدفوع: ${PrinterBase.formatCurrency(ord.paidAmount)} | متبقي: ${PrinterBase.formatCurrency(ord.remainder)})'
            : 'Net: ${PrinterBase.formatCurrency(ord.netAmount)} $cSymbol (Paid: ${PrinterBase.formatCurrency(ord.paidAmount)} | Due: ${PrinterBase.formatCurrency(ord.remainder)})',
        bold: true,
        fontSize: smallSize,
      );
      cb.addDivider(dashed: true);
    }

    if (cutPaper) {
      cb.addText(
        isArabic
            ? 'نهاية تقرير الطلبات اليومية — ${report.date}'
            : 'End of Daily Delivery Report — ${report.date}',
        fontSize: smallSize,
        align: ui.TextAlign.center,
      );
      cb.addDivider();
    }

    return await cb.renderToRasterBytes(cutPaper: cutPaper);
  }

  static Future<ui.Image?> _decodeLogo(
      Map<String, dynamic>? companySettings) async {
    if (companySettings == null || companySettings['Logo'] == null) return null;
    try {
      final String rawLogo = companySettings['Logo'].toString();
      final String base64Str =
          rawLogo.contains(',') ? rawLogo.split(',').last : rawLogo;
      final Uint8List logoBytes = base64Decode(base64Str);
      final ui.Codec codec = await ui.instantiateImageCodec(logoBytes);
      final ui.FrameInfo fi = await codec.getNextFrame();
      return fi.image;
    } catch (_) {
      return null;
    }
  }

  // =========================================================================
  // 4. MAIN ENTRY DISPATCHER FOR NETWORK PRINTERS
  // =========================================================================

  static Future<List<int>> buildDailyOrdersReportBytes({
    required DailyOrdersReportModel report,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String networkPrintMode = 'direct',
    bool includeSummary = true,
    bool includeIndividualOrders = true,
  }) async {
    if (networkPrintMode == 'raster') {
      return await renderDailyOrdersReportToCanvasEscPos(
        report: report,
        companySettings: companySettings,
        paperSize: paperSize,
        openWarehouseName: openWarehouseName,
        isArabic: isArabic,
        includeSummary: includeSummary,
        includeIndividualOrders: includeIndividualOrders,
      );
    }
    return buildDirectTextDailyOrdersReportBytes(
      report: report,
      companySettings: companySettings,
      paperSize: paperSize,
      openWarehouseName: openWarehouseName,
      isArabic: isArabic,
      includeSummary: includeSummary,
      includeIndividualOrders: includeIndividualOrders,
    );
  }
}

class _CanvasBuilder {
  final int canvasWidth;
  final double textWidth;
  final bool isArabic;
  final double bodySize;
  final double smallSize;
  final int paperSize;

  final List<ui.Paragraph> paragraphs = [];
  final List<ui.Offset> offsets = [];
  final List<ui.Image> images = [];
  final List<ui.Offset> imageOffsets = [];
  final List<ui.Size> imageSizes = [];
  double currentY = 10.0;

  _CanvasBuilder({
    required this.canvasWidth,
    required this.textWidth,
    required this.isArabic,
    required this.bodySize,
    required this.smallSize,
    required this.paperSize,
  });

  void addCenteredImage(ui.Image img, {double maxWidthFactor = 0.45}) {
    final double maxW = canvasWidth * maxWidthFactor;
    final double logoW = img.width > maxW ? maxW : img.width.toDouble();
    final double logoH = logoW * (img.height / img.width);
    images.add(img);
    imageOffsets.add(ui.Offset((canvasWidth - logoW) / 2, currentY));
    imageSizes.add(ui.Size(logoW, logoH));
    currentY += logoH + 10.0;
  }

  void addText(
    String text, {
    double? fontSize,
    bool bold = false,
    ui.TextAlign? align,
    int maxLines = 10,
  }) {
    final ui.TextAlign resolvedAlign =
        align ?? (isArabic ? ui.TextAlign.right : ui.TextAlign.left);
    final ui.TextDirection dir =
        isArabic ? ui.TextDirection.rtl : ui.TextDirection.ltr;

    final builder = ui.ParagraphBuilder(
      ui.ParagraphStyle(
        textAlign: resolvedAlign,
        textDirection: dir,
        maxLines: maxLines,
      ),
    );
    builder.pushStyle(
      ui.TextStyle(
        color: const ui.Color(0xFF000000),
        fontSize: fontSize ?? bodySize,
        fontWeight: bold ? ui.FontWeight.bold : ui.FontWeight.normal,
      ),
    );
    builder.addText(text);
    final paragraph = builder.build();
    paragraph.layout(ui.ParagraphConstraints(width: textWidth));

    paragraphs.add(paragraph);
    offsets.add(ui.Offset(10.0, currentY));
    currentY += paragraph.height + 4.0;
  }

  void addDivider({bool dashed = false}) {
    final String lineStr = dashed
        ? PrinterBase.getDashedSeparator(paperSize)
        : PrinterBase.getSeparator(paperSize);
    addText(lineStr, fontSize: smallSize, align: ui.TextAlign.center);
  }

  Future<List<int>> renderToRasterBytes({required bool cutPaper}) async {
    currentY += 12.0;
    final int finalHeight = currentY.ceil();
    final ui.PictureRecorder recorder = ui.PictureRecorder();
    final ui.Canvas canvas = ui.Canvas(recorder);

    canvas.drawRect(
      ui.Rect.fromLTWH(0, 0, canvasWidth.toDouble(), finalHeight.toDouble()),
      ui.Paint()..color = const ui.Color(0xFFFFFFFF),
    );

    for (int i = 0; i < images.length; i++) {
      canvas.drawImageRect(
        images[i],
        ui.Rect.fromLTWH(
            0, 0, images[i].width.toDouble(), images[i].height.toDouble()),
        ui.Rect.fromLTWH(imageOffsets[i].dx, imageOffsets[i].dy,
            imageSizes[i].width, imageSizes[i].height),
        ui.Paint()..filterQuality = ui.FilterQuality.high,
      );
    }

    for (int i = 0; i < paragraphs.length; i++) {
      canvas.drawParagraph(paragraphs[i], offsets[i]);
    }

    final ui.Picture picture = recorder.endRecording();
    final ui.Image renderedImage =
        await picture.toImage(canvasWidth, finalHeight);
    final ByteData? byteData =
        await renderedImage.toByteData(format: ui.ImageByteFormat.rawRgba);
    if (byteData == null) return [];

    return PrinterBase.convertRgbaToRasterBytes(
      byteData.buffer.asUint8List(),
      canvasWidth,
      finalHeight,
      cutPaper: cutPaper,
    );
  }
}
