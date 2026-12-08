import 'dart:ui' as ui;
import 'package:flutter/foundation.dart';
import 'package:sunmi_printer_plus/sunmi_printer_plus.dart';
import 'printer_base.dart';

/// Thermal Print Designer for Warehouse Transfers (إيصالات التحويل المخزني بين المستودعات)
class WarehouseTransferPrintDesigner {
  static Future<void> printSunmiTransfer({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    bool isArabic = true,
  }) async {
    try {
      await SunmiPrinter.initPrinter();
      await SunmiPrinter.startTransactionPrint(true);

      final String sep = PrinterBase.getSeparator(paperSize);
      final String dSep = PrinterBase.getDashedSeparator(paperSize);

      final String companyName = companySettings?['CompanyName'] ??
          (isArabic ? 'شركه الضحي للمنتجات الزراعيه' : 'Al-Doha Agricultural Products');
      await SunmiPrinter.printText(sep, style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(companyName,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(
          isArabic ? '*** سند تحويل مخزني ***' : '*** WAREHOUSE TRANSFER ***',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(dSep, style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final String number = (data['TransferNumber'] ?? data['TransferID'] ?? '--').toString();
      final String date = (data['TransferDate'] ?? DateTime.now().toString().split(' ').first).toString();
      final String fromWh = (data['FromWarehouseName'] ?? '--').toString();
      final String toWh = (data['ToWarehouseName'] ?? '--').toString();
      final bool isPosted = data['IsPosted'] == true;
      final String statusLabel = isArabic
          ? (isPosted ? 'مرحّل ومعتمد' : 'مسودة (غير مرحّل)')
          : (isPosted ? 'Posted' : 'Draft (Unposted)');

      await SunmiPrinter.printText(
          isArabic ? 'رقم السند: $number' : 'Transfer #: $number',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      await SunmiPrinter.printText(
          isArabic ? 'التاريخ: $date' : 'Date: $date',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      await SunmiPrinter.printText(
          isArabic ? 'الحالة: $statusLabel' : 'Status: $statusLabel',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      await SunmiPrinter.printText(
          isArabic ? 'من مستودع: $fromWh' : 'From Warehouse: $fromWh',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      await SunmiPrinter.printText(
          isArabic ? 'إلى مستودع: $toWh' : 'To Warehouse: $toWh',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      await SunmiPrinter.printText(dSep, style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final List items = (data['items'] ?? data['Details'] ?? []) as List;
      if (items.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'الأصناف المحوّلة:' : 'Transferred Items:',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
        for (final item in items) {
          final String name = PrinterBase.getProductName(item, isArabic: isArabic);
          final double qty =
              double.tryParse(item['Quantity']?.toString() ?? '0') ?? 0.0;
          final double cost =
              double.tryParse(item['UnitCost']?.toString() ?? '0') ?? 0.0;
          final String unit = (item['UnitName'] ?? '').toString();
          await SunmiPrinter.printText(
            '• $name: ${PrinterBase.formatQuantity(qty, unit)} (${cost.toStringAsFixed(2)})',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
          );
        }
        await SunmiPrinter.printText(sep, style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }

      final double totalCost =
          double.tryParse(data['TotalCost']?.toString() ?? '0') ?? 0.0;
      await SunmiPrinter.printText(
        isArabic
            ? 'إجمالي تكلفة التحويل: ${totalCost.toStringAsFixed(2)}'
            : 'Total Transfer Cost: ${totalCost.toStringAsFixed(2)}',
        style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
      );

      final String notes = (data['Notes'] ?? '').toString().trim();
      if (notes.isNotEmpty) {
        await SunmiPrinter.printText(
          isArabic ? 'ملاحظات: $notes' : 'Notes: $notes',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
        );
      }

      await SunmiPrinter.printText(sep, style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(
          isArabic ? 'توقيع المستلم: ___________________' : 'Receiver Signature: ___________________',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      await SunmiPrinter.printText(
          isArabic ? 'طُبعت عبر نظام POS' : 'Printed via POS System',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      await SunmiPrinter.lineWrap(3);
      try {
        await SunmiPrinter.cutPaper();
      } catch (_) {
        await SunmiPrinter.cut();
      }
      await SunmiPrinter.exitTransactionPrint(true);
    } catch (e) {
      if (kDebugMode) print('Error printing Sunmi warehouse transfer: $e');
    }
  }

  static Future<List<int>> renderTransferToCanvasEscPos({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    bool isArabic = true,
  }) async {
    final int canvasWidth = paperSize == 80 ? 576 : 384;
    final double textWidth = canvasWidth.toDouble() - 20.0;

    final double titleSize = paperSize == 80 ? 28.0 : 22.0;
    final double headerSize = paperSize == 80 ? 22.0 : 18.0;
    final double bodySize = paperSize == 80 ? 20.0 : 16.0;

    final List<ui.Paragraph> paragraphs = [];
    final List<ui.Offset> offsets = [];
    double currentY = 10.0;

    void addText(
      String text, {
      double? fontSize,
      bool bold = false,
      ui.TextAlign? align,
    }) {
      final ui.ParagraphBuilder builder = ui.ParagraphBuilder(
        ui.ParagraphStyle(
          textAlign: align ?? (isArabic ? ui.TextAlign.right : ui.TextAlign.left),
          textDirection: isArabic ? ui.TextDirection.rtl : ui.TextDirection.ltr,
          maxLines: 10,
        ),
      );
      builder.pushStyle(ui.TextStyle(
        color: const ui.Color(0xFF000000),
        fontSize: fontSize ?? bodySize,
        fontWeight: bold ? ui.FontWeight.bold : ui.FontWeight.normal,
      ));
      builder.addText(text);
      final ui.Paragraph paragraph = builder.build();
      paragraph.layout(ui.ParagraphConstraints(width: textWidth));
      paragraphs.add(paragraph);
      offsets.add(ui.Offset(10.0, currentY));
      currentY += paragraph.height + 4.0;
    }

    void addDivider({bool dashed = false}) {
      addText(
        dashed ? PrinterBase.getDashedSeparator(paperSize) : PrinterBase.getSeparator(paperSize),
        fontSize: 16.0,
        align: ui.TextAlign.center,
      );
    }

    final String companyName = companySettings?['CompanyName'] ??
        (isArabic ? 'شركه الضحي للمنتجات الزراعيه' : 'Al-Doha Agricultural Products');
    addDivider();
    addText(companyName, bold: true, fontSize: titleSize, align: ui.TextAlign.center);
    addDivider();
    addText(
      isArabic ? '*** سند تحويل مخزني ***' : '*** WAREHOUSE TRANSFER ***',
      bold: true,
      fontSize: headerSize,
      align: ui.TextAlign.center,
    );
    addDivider(dashed: true);

    final String number = (data['TransferNumber'] ?? data['TransferID'] ?? '--').toString();
    final String date = (data['TransferDate'] ?? DateTime.now().toString().split(' ').first).toString();
    final String fromWh = (data['FromWarehouseName'] ?? '--').toString();
    final String toWh = (data['ToWarehouseName'] ?? '--').toString();
    final bool isPosted = data['IsPosted'] == true;
    final String statusLabel = isArabic
        ? (isPosted ? 'مرحّل ومعتمد' : 'مسودة (غير مرحّل)')
        : (isPosted ? 'Posted' : 'Draft');

    addText(isArabic ? 'رقم السند: $number' : 'Transfer #: $number', bold: true, fontSize: bodySize);
    addText(isArabic ? 'التاريخ: $date' : 'Date: $date', fontSize: bodySize);
    addText(isArabic ? 'الحالة: $statusLabel' : 'Status: $statusLabel', fontSize: bodySize);
    addText(isArabic ? 'من مستودع: $fromWh' : 'From Warehouse: $fromWh', fontSize: bodySize);
    addText(isArabic ? 'إلى مستودع: $toWh' : 'To Warehouse: $toWh', fontSize: bodySize);
    addDivider(dashed: true);

    final List items = (data['items'] ?? data['Details'] ?? []) as List;
    if (items.isNotEmpty) {
      addText(isArabic ? 'الأصناف المحوّلة:' : 'Transferred Items:', bold: true, fontSize: headerSize);
      for (final item in items) {
        final String name = PrinterBase.getProductName(item, isArabic: isArabic);
        final double qty =
            double.tryParse(item['Quantity']?.toString() ?? '0') ?? 0.0;
        final double cost =
            double.tryParse(item['UnitCost']?.toString() ?? '0') ?? 0.0;
        final String unit = (item['UnitName'] ?? '').toString();
        addText(
          '• $name: ${PrinterBase.formatQuantity(qty, unit)} (${cost.toStringAsFixed(2)})',
          fontSize: bodySize,
        );
      }
      addDivider();
    }

    final double totalCost =
        double.tryParse(data['TotalCost']?.toString() ?? '0') ?? 0.0;
    addText(
      isArabic
          ? 'إجمالي التكلفة: ${totalCost.toStringAsFixed(2)}'
          : 'Total Cost: ${totalCost.toStringAsFixed(2)}',
      bold: true,
      fontSize: headerSize,
    );

    final String notes = (data['Notes'] ?? '').toString().trim();
    if (notes.isNotEmpty) {
      addText(isArabic ? 'ملاحظات: $notes' : 'Notes: $notes', fontSize: bodySize);
    }

    addDivider();
    addText(
      isArabic ? 'توقيع المستلم: ___________________' : 'Receiver Signature: ___________________',
      fontSize: bodySize,
    );
    addText(
      isArabic ? 'طُبعت عبر نظام POS' : 'Printed via POS System',
      fontSize: bodySize,
      align: ui.TextAlign.center,
    );
    addDivider();
    currentY += 15.0;

    final int finalHeight = currentY.ceil();
    final ui.PictureRecorder recorder = ui.PictureRecorder();
    final ui.Canvas canvas = ui.Canvas(recorder);
    canvas.drawRect(
      ui.Rect.fromLTWH(0, 0, canvasWidth.toDouble(), finalHeight.toDouble()),
      ui.Paint()..color = const ui.Color(0xFFFFFFFF),
    );
    for (int i = 0; i < paragraphs.length; i++) {
      canvas.drawParagraph(paragraphs[i], offsets[i]);
    }

    final ui.Picture picture = recorder.endRecording();
    final ui.Image renderedImage = await picture.toImage(canvasWidth, finalHeight);
    final ByteData? byteData =
        await renderedImage.toByteData(format: ui.ImageByteFormat.rawRgba);
    if (byteData == null) return [];

    return PrinterBase.convertRgbaToRasterBytes(
      byteData.buffer.asUint8List(),
      canvasWidth,
      finalHeight,
    );
  }
}
