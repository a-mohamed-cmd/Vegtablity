import 'dart:ui' as ui;
import 'package:flutter/foundation.dart';
import 'package:sunmi_printer_plus/sunmi_printer_plus.dart';
import 'printer_base.dart';

/// Thermal Print Designer for Warehouse Transfers (نموذج طباعة سندات التحويل المخزني)
class WarehouseTransferPrintDesigner {
  static double _parseNum(dynamic val, [double fallback = 0.0]) {
    if (val == null) return fallback;
    if (val is num) return val.toDouble();
    if (val is String) return double.tryParse(val) ?? fallback;
    return fallback;
  }

  static Future<String> _resolveCurrency(
    String? currencySymbol,
    Map<String, dynamic>? companySettings,
    bool isArabic,
  ) async {
    final passed = (currencySymbol ?? '').trim();
    if (passed.isNotEmpty) return passed;
    return PrinterBase.getSavedCurrencySymbol(
      companySettings,
      isArabic: isArabic,
    );
  }

  // =========================================================================
  // SECTION 1: SUNMI / BLUETOOTH MODE (الطباعة المباشرة عبر أجهزة Sunmi)
  // =========================================================================

  static Future<void> printSunmiTransfer({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    bool isArabic = true,
    String? currencySymbol,
  }) async {
    try {
      await SunmiPrinter.initPrinter();
      await SunmiPrinter.startTransactionPrint(true);

      final String sep = PrinterBase.getSeparator(paperSize);
      final String dSep = PrinterBase.getDashedSeparator(paperSize);
      final String cSymbol =
          await _resolveCurrency(currencySymbol, companySettings, isArabic);

      final String companyName = companySettings?['CompanyName'] ??
          (isArabic
              ? 'شركه الضحي للمنتجات الزراعيه'
              : 'Al-Doha Agricultural Products');
      final String address = (companySettings?['Address'] ?? '').toString().trim();
      final String phone = (companySettings?['Phone'] ?? '').toString().trim();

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
      await SunmiPrinter.printText(
          isArabic ? '*** سند تحويل مخزني ***' : '*** WAREHOUSE TRANSFER ***',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final String rawNum = (data['TransferNumber'] ?? '').toString().trim();
      final String number =
          rawNum.isNotEmpty ? rawNum : '#${data['TransferID'] ?? '--'}';
      final String date =
          (data['TransferDate'] ?? DateTime.now().toString().split(' ').first)
              .toString();
      final String fromWh = (data['FromWarehouseName'] ?? '--').toString();
      final String toWh = (data['ToWarehouseName'] ?? '--').toString();
      final String shiftId = (data['ShiftID'] ?? '').toString().trim();
      final String deviceName = (data['DeviceName'] ?? '').toString().trim();
      final String userName =
          (data['UserName'] ?? data['CreatedByName'] ?? '').toString().trim();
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
      if (shiftId.isNotEmpty && shiftId != 'null' && shiftId != '0') {
        await SunmiPrinter.printText(
            isArabic ? 'الوردية: #$shiftId' : 'Shift: #$shiftId',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      }
      if (deviceName.isNotEmpty && deviceName != 'null') {
        await SunmiPrinter.printText(
            isArabic ? 'الجهاز: $deviceName' : 'Device: $deviceName',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      }
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final List items = (data['items'] ?? data['Details'] ?? []) as List;
      double calculatedTotal = 0.0;
      double calculatedQty = 0.0;
      if (items.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'الأصناف المحوّلة:' : 'Transferred Items:',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
        for (final item in items) {
          final String name =
              PrinterBase.getProductName(item, isArabic: isArabic);
          final double qty = _parseNum(item['Quantity'] ?? item['quantity']);
          final double unitCost =
              _parseNum(item['UnitCost'] ?? item['unitCost']);
          final double itemTotal = _parseNum(
              item['TotalCost'] ?? item['totalCost'], qty * unitCost);
          final String unit = (item['UnitName'] ?? item['unitName'] ?? '').toString();
          calculatedTotal += itemTotal;
          calculatedQty += qty;

          await SunmiPrinter.printText(
            name,
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
          );
          await SunmiPrinter.printText(
            '  ${PrinterBase.formatQuantity(qty, unit)} * ${PrinterBase.formatCurrency(unitCost)} = ${PrinterBase.formatCurrency(itemTotal)}',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
          );
        }
        await SunmiPrinter.printText(sep,
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }

      final double totalQty = _parseNum(data['TotalQty'], calculatedQty);
      final double totalCost = _parseNum(data['TotalCost'], calculatedTotal);

      await SunmiPrinter.printText(
        isArabic
            ? 'إجمالي الكمية: ${PrinterBase.formatQuantity(totalQty, '')}'
            : 'Total Qty: ${PrinterBase.formatQuantity(totalQty, '')}',
        style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
      );
      await SunmiPrinter.printText(
        isArabic
            ? 'إجمالي تكلفة التحويل: ${PrinterBase.formatCurrency(totalCost)} $cSymbol'
            : 'Total Transfer Cost: ${PrinterBase.formatCurrency(totalCost)} $cSymbol',
        style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true),
      );

      final String notes = (data['Notes'] ?? '').toString().trim();
      if (notes.isNotEmpty) {
        await SunmiPrinter.printText(
          isArabic ? 'ملاحظات: $notes' : 'Notes: $notes',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT),
        );
      }

      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(
          isArabic
              ? 'توقيع المستلم: ___________________'
              : 'Receiver Signature: ___________________',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      if (userName.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'المستخدم: $userName' : 'User: $userName',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }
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

  // =========================================================================
  // SECTION 2: DIRECT TEXT ESC/POS MODE (النص المباشر Network Direct)
  // =========================================================================

  static Future<List<int>> buildDirectTextTransferBytes({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    bool isArabic = true,
    String? currencySymbol,
  }) async {
    final List<int> bytes = [];
    final String sep = PrinterBase.getSeparator(paperSize);
    final String dSep = PrinterBase.getDashedSeparator(paperSize);
    final String cSymbol =
        await _resolveCurrency(currencySymbol, companySettings, isArabic);

    final String companyName = companySettings?['CompanyName'] ??
        (isArabic
            ? 'شركه الضحي للمنتجات الزراعيه'
            : 'Al-Doha Agricultural Products');

    bytes.addAll([0x1B, 0x40]);
    bytes.addAll([0x1B, 0x61, 0x01]);
    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll('$companyName\n'.codeUnits);
    bytes.addAll((isArabic
            ? '*** سند تحويل مخزني ***\n'
            : '*** WAREHOUSE TRANSFER ***\n')
        .codeUnits);
    bytes.addAll('$dSep\n'.codeUnits);

    final String rawNum = (data['TransferNumber'] ?? '').toString().trim();
    final String number =
        rawNum.isNotEmpty ? rawNum : '#${data['TransferID'] ?? '--'}';
    final String date =
        (data['TransferDate'] ?? DateTime.now().toString().split(' ').first)
            .toString();
    final String fromWh = (data['FromWarehouseName'] ?? '--').toString();
    final String toWh = (data['ToWarehouseName'] ?? '--').toString();
    final String shiftId = (data['ShiftID'] ?? '').toString().trim();
    final String deviceName = (data['DeviceName'] ?? '').toString().trim();
    final String userName =
        (data['UserName'] ?? data['CreatedByName'] ?? '').toString().trim();
    final bool isPosted = data['IsPosted'] == true;
    final String statusLabel = isArabic
        ? (isPosted ? 'مرحّل ومعتمد' : 'مسودة (غير مرحّل)')
        : (isPosted ? 'Posted' : 'Draft');

    bytes.addAll([0x1B, 0x61, 0x02]);
    bytes.addAll(
        (isArabic ? 'رقم السند: $number\n' : 'Transfer #: $number\n').codeUnits);
    bytes.addAll((isArabic ? 'التاريخ: $date\n' : 'Date: $date\n').codeUnits);
    bytes.addAll(
        (isArabic ? 'الحالة: $statusLabel\n' : 'Status: $statusLabel\n')
            .codeUnits);
    bytes.addAll(
        (isArabic ? 'من مستودع: $fromWh\n' : 'From Warehouse: $fromWh\n')
            .codeUnits);
    bytes.addAll(
        (isArabic ? 'إلى مستودع: $toWh\n' : 'To Warehouse: $toWh\n').codeUnits);
    if (shiftId.isNotEmpty && shiftId != 'null' && shiftId != '0') {
      bytes.addAll(
          (isArabic ? 'الوردية: #$shiftId\n' : 'Shift: #$shiftId\n').codeUnits);
    }
    if (deviceName.isNotEmpty && deviceName != 'null') {
      bytes.addAll(
          (isArabic ? 'الجهاز: $deviceName\n' : 'Device: $deviceName\n')
              .codeUnits);
    }
    bytes.addAll('$dSep\n'.codeUnits);

    final List items = (data['items'] ?? data['Details'] ?? []) as List;
    double calculatedTotal = 0.0;
    double calculatedQty = 0.0;
    if (items.isNotEmpty) {
      bytes.addAll((isArabic ? 'الأصناف المحوّلة:\n' : 'Transferred Items:\n')
          .codeUnits);
      for (final item in items) {
        final String name =
            PrinterBase.getProductName(item, isArabic: isArabic);
        final double qty = _parseNum(item['Quantity'] ?? item['quantity']);
        final double unitCost =
            _parseNum(item['UnitCost'] ?? item['unitCost']);
        final double itemTotal = _parseNum(
            item['TotalCost'] ?? item['totalCost'], qty * unitCost);
        final String unit = (item['UnitName'] ?? item['unitName'] ?? '').toString();
        calculatedTotal += itemTotal;
        calculatedQty += qty;

        bytes.addAll('$name\n'.codeUnits);
        bytes.addAll(
            '  ${PrinterBase.formatQuantity(qty, unit)} * ${PrinterBase.formatCurrency(unitCost)} = ${PrinterBase.formatCurrency(itemTotal)}\n'
                .codeUnits);
      }
      bytes.addAll('$dSep\n'.codeUnits);
    }

    final double totalQty = _parseNum(data['TotalQty'], calculatedQty);
    final double totalCost = _parseNum(data['TotalCost'], calculatedTotal);
    bytes.addAll((isArabic
            ? 'إجمالي الكمية: ${PrinterBase.formatQuantity(totalQty, '')}\n'
            : 'Total Qty: ${PrinterBase.formatQuantity(totalQty, '')}\n')
        .codeUnits);
    bytes.addAll((isArabic
            ? 'إجمالي تكلفة التحويل: ${PrinterBase.formatCurrency(totalCost)} $cSymbol\n'
            : 'Total Transfer Cost: ${PrinterBase.formatCurrency(totalCost)} $cSymbol\n')
        .codeUnits);

    final String notes = (data['Notes'] ?? '').toString().trim();
    if (notes.isNotEmpty) {
      bytes.addAll((isArabic ? 'ملاحظات: $notes\n' : 'Notes: $notes\n').codeUnits);
    }

    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll([0x1B, 0x61, 0x01]);
    if (userName.isNotEmpty) {
      bytes.addAll(
          (isArabic ? 'المستخدم: $userName\n' : 'User: $userName\n')
              .codeUnits);
    }
    bytes.addAll(
        (isArabic ? 'طُبعت عبر نظام POS\n' : 'Printed via POS System\n')
            .codeUnits);
    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll([0x1B, 0x64, 0x04]);
    bytes.addAll([0x1D, 0x56, 0x42, 0x00]);
    return bytes;
  }

  // =========================================================================
  // SECTION 3: CANVAS & RASTER NETWORK MODE (طباعة الشبكة HD Raster)
  // =========================================================================

  static Future<List<int>> renderTransferToCanvasEscPos({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    bool isArabic = true,
    String? currencySymbol,
  }) async {
    final int canvasWidth = paperSize == 80 ? 576 : 384;
    final double textWidth = canvasWidth.toDouble() - 20.0;

    final double titleSize = paperSize == 80 ? 28.0 : 22.0;
    final double headerSize = paperSize == 80 ? 22.0 : 18.0;
    final double bodySize = paperSize == 80 ? 20.0 : 16.0;
    final String cSymbol =
        await _resolveCurrency(currencySymbol, companySettings, isArabic);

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
        dashed
            ? PrinterBase.getDashedSeparator(paperSize)
            : PrinterBase.getSeparator(paperSize),
        fontSize: 16.0,
        align: ui.TextAlign.center,
      );
    }

    final String companyName = companySettings?['CompanyName'] ??
        (isArabic
            ? 'شركه الضحي للمنتجات الزراعيه'
            : 'Al-Doha Agricultural Products');
    final String address = (companySettings?['Address'] ?? '').toString().trim();
    final String phone = (companySettings?['Phone'] ?? '').toString().trim();

    addDivider();
    addText(companyName,
        bold: true, fontSize: titleSize, align: ui.TextAlign.center);
    if (address.isNotEmpty) {
      addText(isArabic ? 'العنوان: $address' : 'Address: $address',
          fontSize: bodySize, align: ui.TextAlign.center);
    }
    if (phone.isNotEmpty) {
      addText(isArabic ? 'الهاتف: $phone' : 'Phone: $phone',
          fontSize: bodySize, align: ui.TextAlign.center);
    }
    addDivider();
    addText(
      isArabic ? '*** سند تحويل مخزني ***' : '*** WAREHOUSE TRANSFER ***',
      bold: true,
      fontSize: headerSize,
      align: ui.TextAlign.center,
    );
    addDivider(dashed: true);

    final String rawNum = (data['TransferNumber'] ?? '').toString().trim();
    final String number =
        rawNum.isNotEmpty ? rawNum : '#${data['TransferID'] ?? '--'}';
    final String date =
        (data['TransferDate'] ?? DateTime.now().toString().split(' ').first)
            .toString();
    final String fromWh = (data['FromWarehouseName'] ?? '--').toString();
    final String toWh = (data['ToWarehouseName'] ?? '--').toString();
    final String shiftId = (data['ShiftID'] ?? '').toString().trim();
    final String deviceName = (data['DeviceName'] ?? '').toString().trim();
    final String userName =
        (data['UserName'] ?? data['CreatedByName'] ?? '').toString().trim();
    final bool isPosted = data['IsPosted'] == true;
    final String statusLabel = isArabic
        ? (isPosted ? 'مرحّل ومعتمد' : 'مسودة (غير مرحّل)')
        : (isPosted ? 'Posted' : 'Draft');

    addText(isArabic ? 'رقم السند: $number' : 'Transfer #: $number',
        bold: true, fontSize: bodySize);
    addText(isArabic ? 'التاريخ: $date' : 'Date: $date', fontSize: bodySize);
    addText(isArabic ? 'الحالة: $statusLabel' : 'Status: $statusLabel',
        fontSize: bodySize);
    addText(isArabic ? 'من مستودع: $fromWh' : 'From Warehouse: $fromWh',
        fontSize: bodySize);
    addText(isArabic ? 'إلى مستودع: $toWh' : 'To Warehouse: $toWh',
        fontSize: bodySize);
    if (shiftId.isNotEmpty && shiftId != 'null' && shiftId != '0') {
      addText(isArabic ? 'الوردية: #$shiftId' : 'Shift: #$shiftId',
          fontSize: bodySize);
    }
    if (deviceName.isNotEmpty && deviceName != 'null') {
      addText(isArabic ? 'الجهاز: $deviceName' : 'Device: $deviceName',
          fontSize: bodySize);
    }
    addDivider(dashed: true);

    final List items = (data['items'] ?? data['Details'] ?? []) as List;
    double calculatedTotal = 0.0;
    double calculatedQty = 0.0;
    if (items.isNotEmpty) {
      addText(isArabic ? 'الأصناف المحوّلة:' : 'Transferred Items:',
          bold: true, fontSize: headerSize);
      for (final item in items) {
        final String name =
            PrinterBase.getProductName(item, isArabic: isArabic);
        final double qty = _parseNum(item['Quantity'] ?? item['quantity']);
        final double unitCost =
            _parseNum(item['UnitCost'] ?? item['unitCost']);
        final double itemTotal = _parseNum(
            item['TotalCost'] ?? item['totalCost'], qty * unitCost);
        final String unit = (item['UnitName'] ?? item['unitName'] ?? '').toString();
        calculatedTotal += itemTotal;
        calculatedQty += qty;

        addText(name, bold: true, fontSize: headerSize);
        addText(
          '  ${PrinterBase.formatQuantity(qty, unit)} * ${PrinterBase.formatCurrency(unitCost)} = ${PrinterBase.formatCurrency(itemTotal)}',
          fontSize: bodySize,
        );
      }
      addDivider();
    }

    final double totalQty = _parseNum(data['TotalQty'], calculatedQty);
    final double totalCost = _parseNum(data['TotalCost'], calculatedTotal);

    addText(
      isArabic
          ? 'إجمالي الكمية: ${PrinterBase.formatQuantity(totalQty, '')}'
          : 'Total Qty: ${PrinterBase.formatQuantity(totalQty, '')}',
      fontSize: bodySize,
    );
    addText(
      isArabic
          ? 'إجمالي تكلفة التحويل: ${PrinterBase.formatCurrency(totalCost)} $cSymbol'
          : 'Total Transfer Cost: ${PrinterBase.formatCurrency(totalCost)} $cSymbol',
      bold: true,
      fontSize: headerSize,
    );

    final String notes = (data['Notes'] ?? '').toString().trim();
    if (notes.isNotEmpty) {
      addText(isArabic ? 'ملاحظات: $notes' : 'Notes: $notes', fontSize: bodySize);
    }

    addDivider();
    addText(
      isArabic
          ? 'توقيع المستلم: ___________________'
          : 'Receiver Signature: ___________________',
      fontSize: bodySize,
    );
    if (userName.isNotEmpty) {
      addText(
        isArabic ? 'المستخدم: $userName' : 'User: $userName',
        fontSize: bodySize,
        align: ui.TextAlign.center,
      );
    }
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
    final ui.Image renderedImage =
        await picture.toImage(canvasWidth, finalHeight);
    final ByteData? byteData =
        await renderedImage.toByteData(format: ui.ImageByteFormat.rawRgba);
    if (byteData == null) return [];

    return PrinterBase.convertRgbaToRasterBytes(
      byteData.buffer.asUint8List(),
      canvasWidth,
      finalHeight,
    );
  }

  // =========================================================================
  // MAIN ENTRY DISPATCHER
  // =========================================================================

  static Future<List<int>> buildTransferPrintBytes({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    bool isArabic = true,
    String networkPrintMode = 'direct',
    String? currencySymbol,
  }) async {
    if (networkPrintMode == 'raster') {
      return await renderTransferToCanvasEscPos(
        data: data,
        companySettings: companySettings,
        paperSize: paperSize,
        isArabic: isArabic,
        currencySymbol: currencySymbol,
      );
    }
    return await buildDirectTextTransferBytes(
      data: data,
      companySettings: companySettings,
      paperSize: paperSize,
      isArabic: isArabic,
      currencySymbol: currencySymbol,
    );
  }
}
