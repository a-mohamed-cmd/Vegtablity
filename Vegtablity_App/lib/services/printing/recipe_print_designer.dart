import 'dart:ui' as ui;
import 'package:flutter/foundation.dart';
import 'package:sunmi_printer_plus/sunmi_printer_plus.dart';
import 'printer_base.dart';

/// Dedicated Print Designer for Production Recipes (بطاقات الوصفات والتصنيع)
class RecipePrintDesigner {
  static double _parseNum(dynamic val, [double fallback = 0.0]) {
    if (val == null) return fallback;
    if (val is num) return val.toDouble();
    if (val is String) return double.tryParse(val.trim()) ?? fallback;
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

  static String _resolveWarehouseName(
    Map<String, dynamic> recipe,
    String? openWarehouseName,
  ) {
    return (recipe['WarehouseName'] ??
            recipe['warehouse_name'] ??
            openWarehouseName ??
            '')
        .toString()
        .trim();
  }

  static String _resolveUserName(
    Map<String, dynamic> recipe,
    String? fallbackUserName,
  ) {
    final fromFallback = (fallbackUserName ?? '').trim();
    if (fromFallback.isNotEmpty) return fromFallback;
    return (recipe['UserName'] ?? recipe['user_name'] ?? '').toString().trim();
  }

  static String _formatTodayDate() {
    final now = DateTime.now();
    final y = now.year.toString().padLeft(4, '0');
    final m = now.month.toString().padLeft(2, '0');
    final d = now.day.toString().padLeft(2, '0');
    return '$y-$m-$d';
  }

  static List<Map<String, dynamic>> _normalizeIngredients(
    Map<String, dynamic> recipe, {
    required bool isArabic,
  }) {
    final List rawList = (recipe['Details'] ??
        recipe['items'] ??
        recipe['ingredients'] ??
        recipe['Ingredients'] ??
        []) as List;
    return rawList.map<Map<String, dynamic>>((item) {
      final Map<String, dynamic> m =
          item is Map ? Map<String, dynamic>.from(item) : <String, dynamic>{};
      final String name = PrinterBase.getProductName(m, isArabic: isArabic);
      final String unit = (m['UnitName'] ?? m['unit_name'] ?? m['unit'] ?? '')
          .toString()
          .trim();
      final double qty = _parseNum(m['Qty'] ?? m['quantity'] ?? m['Quantity']);
      final double unitCost = _parseNum(
          m['UnitCost'] ?? m['unit_cost'] ?? m['Cost'] ?? m['cost']);
      final double lineCost =
          _parseNum(m['LineCost'] ?? m['line_cost'], qty * unitCost);
      return {
        'name': name,
        'unit': unit,
        'qty': qty,
        'unitCost': unitCost,
        'lineCost': lineCost,
      };
    }).toList();
  }

  // =========================================================================
  // SECTION 1: DEFAULT & BLUETOOTH MODE (النص المباشر والبلوتوث - الوضع التلقائي)
  // =========================================================================

  static Future<void> printSunmiRecipe({
    required Map<String, dynamic> recipe,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String? currencySymbol,
    String? userName,
  }) async {
    try {
      await SunmiPrinter.initPrinter();
      await SunmiPrinter.startTransactionPrint(true);

      final String sep = PrinterBase.getSeparator(paperSize);
      final String dSep = PrinterBase.getDashedSeparator(paperSize);
      final String cSymbol =
          await _resolveCurrency(currencySymbol, companySettings, isArabic);
      final String warehouseName =
          _resolveWarehouseName(recipe, openWarehouseName);
      final String resolvedUser = _resolveUserName(recipe, userName);
      final String todayDate = _formatTodayDate();

      final String companyName = companySettings?['CompanyName'] ??
          (isArabic
              ? 'شركه الضحي للمنتجات الزراعيه'
              : 'Al-Doha Agricultural Products');
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(companyName,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(
          isArabic ? '*** بطاقة وصفة تصنيع ***' : '*** PRODUCTION RECIPE CARD ***',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final String name = PrinterBase.getProductName(recipe, isArabic: isArabic);
      final String code =
          (recipe['Barcode'] ?? recipe['code'] ?? recipe['RecipeCode'] ?? '--')
              .toString()
              .trim();
      final double qty = _parseNum(
          recipe['YieldQty'] ?? recipe['produced_quantity'] ?? recipe['Quantity'],
          1.0);
      final double batchCost = _parseNum(recipe['BatchTotalCost']);
      final double unitCost = _parseNum(recipe['TotalCost']);

      if (warehouseName.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic
                ? 'مخزن الوصفة: $warehouseName'
                : 'Recipe Warehouse: $warehouseName',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      }
      await SunmiPrinter.printText(
          isArabic ? 'اسم الوصفة: $name' : 'Recipe Name: $name',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      if (code.isNotEmpty && code != '--') {
        await SunmiPrinter.printText(
            isArabic ? 'كود الوصفة: $code' : 'Recipe Code: $code',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      }
      await SunmiPrinter.printText(
          isArabic
              ? 'الكمية المنتجة: ${PrinterBase.formatQuantity(qty, '').trim()}'
              : 'Produced Quantity: ${PrinterBase.formatQuantity(qty, '').trim()}',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      if (batchCost > 0) {
        await SunmiPrinter.printText(
            isArabic
                ? 'تكلفة الخلطة: ${PrinterBase.formatCurrency(batchCost)} $cSymbol'
                : 'Batch Cost: ${PrinterBase.formatCurrency(batchCost)} $cSymbol',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      }
      if (unitCost > 0) {
        await SunmiPrinter.printText(
            isArabic
                ? 'تكلفة الوحدة: ${PrinterBase.formatCurrency(unitCost)} $cSymbol'
                : 'Unit Cost: ${PrinterBase.formatCurrency(unitCost)} $cSymbol',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      }
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final ingredients = _normalizeIngredients(recipe, isArabic: isArabic);
      if (ingredients.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'المكونات والمواد الخام:' : 'Ingredients & Materials:',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
        for (final item in ingredients) {
          final String iName = item['name'] as String;
          final String iUnit = item['unit'] as String;
          final double iQty = item['qty'] as double;
          final double iUnitCost = item['unitCost'] as double;
          final double iLineCost = item['lineCost'] as double;

          final String headerLine =
              iUnit.isNotEmpty ? '$iName   ($iUnit)' : iName;
          await SunmiPrinter.printText(headerLine,
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
          final String qtyOnly = PrinterBase.formatQuantity(iQty, '').trim();
          await SunmiPrinter.printText(
              '  $qtyOnly * ${PrinterBase.formatCurrency(iUnitCost)} = ${PrinterBase.formatCurrency(iLineCost)}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
        }
        await SunmiPrinter.printText(sep,
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }

      if (resolvedUser.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'المستخدم: $resolvedUser' : 'User: $resolvedUser',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }
      await SunmiPrinter.printText(
          isArabic ? 'التاريخ: $todayDate' : 'Date: $todayDate',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(
          isArabic ? 'طُبعت عبر نظام POS' : 'Printed via POS System',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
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
      if (kDebugMode) print('Error printing Sunmi recipe: $e');
    }
  }

  static Future<List<int>> buildDirectTextRecipeBytes({
    required Map<String, dynamic> recipe,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String? currencySymbol,
    String? userName,
  }) async {
    final List<int> bytes = [];
    final String sep = PrinterBase.getSeparator(paperSize);
    final String dSep = PrinterBase.getDashedSeparator(paperSize);
    final String cSymbol =
        await _resolveCurrency(currencySymbol, companySettings, isArabic);
    final String warehouseName =
        _resolveWarehouseName(recipe, openWarehouseName);
    final String resolvedUser = _resolveUserName(recipe, userName);
    final String todayDate = _formatTodayDate();

    final String companyName = companySettings?['CompanyName'] ??
        (isArabic
            ? 'شركه الضحي للمنتجات الزراعيه'
            : 'Al-Doha Agricultural Products');
    final String name = PrinterBase.getProductName(recipe, isArabic: isArabic);
    final String code =
        (recipe['Barcode'] ?? recipe['code'] ?? recipe['RecipeCode'] ?? '--')
            .toString()
            .trim();
    final double qty = _parseNum(
        recipe['YieldQty'] ?? recipe['produced_quantity'] ?? recipe['Quantity'],
        1.0);
    final double batchCost = _parseNum(recipe['BatchTotalCost']);
    final double unitCost = _parseNum(recipe['TotalCost']);

    bytes.addAll([0x1B, 0x40]);
    bytes.addAll([0x1B, 0x61, 0x01]);
    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll('$companyName\n'.codeUnits);
    bytes.addAll((isArabic
            ? '*** بطاقة وصفة تصنيع ***\n'
            : '*** PRODUCTION RECIPE CARD ***\n')
        .codeUnits);
    bytes.addAll('$dSep\n'.codeUnits);

    bytes.addAll([0x1B, 0x61, 0x02]);
    if (warehouseName.isNotEmpty) {
      bytes.addAll((isArabic
              ? 'مخزن الوصفة: $warehouseName\n'
              : 'Recipe Warehouse: $warehouseName\n')
          .codeUnits);
    }
    bytes.addAll(
        (isArabic ? 'اسم الوصفة: $name\n' : 'Recipe Name: $name\n').codeUnits);
    if (code.isNotEmpty && code != '--') {
      bytes.addAll(
          (isArabic ? 'كود الوصفة: $code\n' : 'Recipe Code: $code\n')
              .codeUnits);
    }
    bytes.addAll((isArabic
            ? 'الكمية المنتجة: ${PrinterBase.formatQuantity(qty, '').trim()}\n'
            : 'Produced Quantity: ${PrinterBase.formatQuantity(qty, '').trim()}\n')
        .codeUnits);
    if (batchCost > 0) {
      bytes.addAll((isArabic
              ? 'تكلفة الخلطة: ${PrinterBase.formatCurrency(batchCost)} $cSymbol\n'
              : 'Batch Cost: ${PrinterBase.formatCurrency(batchCost)} $cSymbol\n')
          .codeUnits);
    }
    if (unitCost > 0) {
      bytes.addAll((isArabic
              ? 'تكلفة الوحدة: ${PrinterBase.formatCurrency(unitCost)} $cSymbol\n'
              : 'Unit Cost: ${PrinterBase.formatCurrency(unitCost)} $cSymbol\n')
          .codeUnits);
    }
    bytes.addAll('$dSep\n'.codeUnits);

    final ingredients = _normalizeIngredients(recipe, isArabic: isArabic);
    if (ingredients.isNotEmpty) {
      bytes.addAll((isArabic
              ? 'المكونات والمواد الخام:\n'
              : 'Ingredients & Materials:\n')
          .codeUnits);
      for (final item in ingredients) {
        final String iName = item['name'] as String;
        final String iUnit = item['unit'] as String;
        final double iQty = item['qty'] as double;
        final double iUnitCost = item['unitCost'] as double;
        final double iLineCost = item['lineCost'] as double;

        final String headerLine =
            iUnit.isNotEmpty ? '$iName   ($iUnit)' : iName;
        bytes.addAll('$headerLine\n'.codeUnits);
        final String qtyOnly = PrinterBase.formatQuantity(iQty, '').trim();
        bytes.addAll(
            '  $qtyOnly * ${PrinterBase.formatCurrency(iUnitCost)} = ${PrinterBase.formatCurrency(iLineCost)}\n'
                .codeUnits);
      }
      bytes.addAll('$sep\n'.codeUnits);
    }

    bytes.addAll([0x1B, 0x61, 0x01]);
    if (resolvedUser.isNotEmpty) {
      bytes.addAll(
          (isArabic ? 'المستخدم: $resolvedUser\n' : 'User: $resolvedUser\n')
              .codeUnits);
    }
    bytes.addAll(
        (isArabic ? 'التاريخ: $todayDate\n' : 'Date: $todayDate\n').codeUnits);
    bytes.addAll(
        (isArabic ? 'طُبعت عبر نظام POS\n' : 'Printed via POS System\n')
            .codeUnits);
    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll([0x1B, 0x64, 0x04]);
    bytes.addAll([0x1D, 0x56, 0x42, 0x00]);
    return bytes;
  }

  // =========================================================================
  // SECTION 2: CANVA & RASTER NETWORK MODE (إعدادات CANVA والنص المباشر Network)
  // =========================================================================

  static Future<List<int>> renderRecipeToCanvasEscPos({
    required Map<String, dynamic> recipe,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String? currencySymbol,
    String? userName,
  }) async {
    final int canvasWidth = paperSize == 80 ? 576 : 384;
    final double textWidth = canvasWidth.toDouble() - 20.0;

    final double titleSize = paperSize == 80 ? 28.0 : 22.0;
    final double headerSize = paperSize == 80 ? 22.0 : 18.0;
    final double bodySize = paperSize == 80 ? 20.0 : 16.0;
    final double smallSize = paperSize == 80 ? 18.5 : 15.0;

    final String cSymbol =
        await _resolveCurrency(currencySymbol, companySettings, isArabic);
    final String warehouseName =
        _resolveWarehouseName(recipe, openWarehouseName);
    final String resolvedUser = _resolveUserName(recipe, userName);
    final String todayDate = _formatTodayDate();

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
          fontWeight: bold ? ui.FontWeight.bold : ui.FontWeight.normal));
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
          align: ui.TextAlign.center);
    }

    final String companyName = companySettings?['CompanyName'] ??
        (isArabic
            ? 'شركه الضحي للمنتجات الزراعيه'
            : 'Al-Doha Agricultural Products');
    addDivider();
    addText(companyName,
        bold: true, fontSize: titleSize, align: ui.TextAlign.center);
    addDivider();

    addText(
        isArabic
            ? '*** بطاقة وصفة تصنيع ***'
            : '*** PRODUCTION RECIPE CARD ***',
        bold: true,
        fontSize: headerSize,
        align: ui.TextAlign.center);
    addDivider(dashed: true);

    if (warehouseName.isNotEmpty) {
      addText(
          isArabic
              ? 'مخزن الوصفة: $warehouseName'
              : 'Recipe Warehouse: $warehouseName',
          bold: true,
          fontSize: bodySize);
    }

    final String name = PrinterBase.getProductName(recipe, isArabic: isArabic);
    final String code =
        (recipe['Barcode'] ?? recipe['code'] ?? recipe['RecipeCode'] ?? '--')
            .toString()
            .trim();
    final double qty = _parseNum(
        recipe['YieldQty'] ?? recipe['produced_quantity'] ?? recipe['Quantity'],
        1.0);
    final double batchCost = _parseNum(recipe['BatchTotalCost']);
    final double unitCost = _parseNum(recipe['TotalCost']);

    addText(isArabic ? 'اسم الوصفة: $name' : 'Recipe Name: $name',
        bold: true, fontSize: headerSize);
    if (code.isNotEmpty && code != '--') {
      addText(isArabic ? 'كود الوصفة: $code' : 'Recipe Code: $code',
          fontSize: bodySize);
    }
    addText(
        isArabic
            ? 'الكمية المنتجة: ${PrinterBase.formatQuantity(qty, '').trim()}'
            : 'Produced Quantity: ${PrinterBase.formatQuantity(qty, '').trim()}',
        fontSize: bodySize);
    if (batchCost > 0) {
      addText(
          isArabic
              ? 'تكلفة الخلطة: ${PrinterBase.formatCurrency(batchCost)} $cSymbol'
              : 'Batch Cost: ${PrinterBase.formatCurrency(batchCost)} $cSymbol',
          fontSize: bodySize);
    }
    if (unitCost > 0) {
      addText(
          isArabic
              ? 'تكلفة الوحدة: ${PrinterBase.formatCurrency(unitCost)} $cSymbol'
              : 'Unit Cost: ${PrinterBase.formatCurrency(unitCost)} $cSymbol',
          bold: true,
          fontSize: bodySize);
    }
    addDivider(dashed: true);

    final ingredients = _normalizeIngredients(recipe, isArabic: isArabic);
    if (ingredients.isNotEmpty) {
      addText(
          isArabic ? 'المكونات والمواد الخام:' : 'Ingredients & Materials:',
          bold: true,
          fontSize: headerSize);
      for (final item in ingredients) {
        final String iName = item['name'] as String;
        final String iUnit = item['unit'] as String;
        final double iQty = item['qty'] as double;
        final double iUnitCost = item['unitCost'] as double;
        final double iLineCost = item['lineCost'] as double;

        final String headerLine =
            iUnit.isNotEmpty ? '$iName   ($iUnit)' : iName;
        addText(headerLine, bold: true, fontSize: bodySize);
        final String qtyOnly = PrinterBase.formatQuantity(iQty, '').trim();
        addText(
            '  $qtyOnly * ${PrinterBase.formatCurrency(iUnitCost)} = ${PrinterBase.formatCurrency(iLineCost)}',
            fontSize: smallSize);
      }
      addDivider();
    }

    if (resolvedUser.isNotEmpty) {
      addText(
          isArabic ? 'المستخدم: $resolvedUser' : 'User: $resolvedUser',
          fontSize: bodySize,
          align: ui.TextAlign.center);
    }
    addText(isArabic ? 'التاريخ: $todayDate' : 'Date: $todayDate',
        fontSize: bodySize, align: ui.TextAlign.center);
    addText(isArabic ? 'طُبعت عبر نظام POS' : 'Printed via POS System',
        fontSize: bodySize, align: ui.TextAlign.center);
    addDivider();
    currentY += 15.0;

    final int finalHeight = currentY.ceil();
    final ui.PictureRecorder recorder = ui.PictureRecorder();
    final ui.Canvas canvas = ui.Canvas(recorder);

    canvas.drawRect(
        ui.Rect.fromLTWH(0, 0, canvasWidth.toDouble(), finalHeight.toDouble()),
        ui.Paint()..color = const ui.Color(0xFFFFFFFF));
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
        byteData.buffer.asUint8List(), canvasWidth, finalHeight);
  }

  // =========================================================================
  // MAIN ENTRY DISPATCHER
  // =========================================================================

  static Future<List<int>> buildRecipeBytes({
    required Map<String, dynamic> recipe,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String networkPrintMode = 'direct',
    String? currencySymbol,
    String? userName,
  }) async {
    if (networkPrintMode == 'raster') {
      return await renderRecipeToCanvasEscPos(
        recipe: recipe,
        companySettings: companySettings,
        paperSize: paperSize,
        openWarehouseName: openWarehouseName,
        isArabic: isArabic,
        currencySymbol: currencySymbol,
        userName: userName,
      );
    }
    return await buildDirectTextRecipeBytes(
      recipe: recipe,
      companySettings: companySettings,
      paperSize: paperSize,
      openWarehouseName: openWarehouseName,
      isArabic: isArabic,
      currencySymbol: currencySymbol,
      userName: userName,
    );
  }
}
