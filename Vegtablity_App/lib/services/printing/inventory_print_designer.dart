import 'dart:math' as math;
import 'dart:ui' as ui;
import 'package:flutter/foundation.dart';
import 'package:sunmi_printer_plus/sunmi_printer_plus.dart';
import 'printer_base.dart';

/// Dedicated Print Designer for Wastage & Stock Take Receipts (الهالك وجرد المخزون)
class InventoryPrintDesigner {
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
    Map<String, dynamic> data,
    String? openWarehouseName,
  ) {
    return (data['WarehouseName'] ??
            data['warehouse_name'] ??
            openWarehouseName ??
            '')
        .toString()
        .trim();
  }

  static String _formatDocDate(Map<String, dynamic> data, List<String> keys) {
    String raw = '';
    for (final k in keys) {
      final candidate = (data[k] ?? '').toString().trim();
      if (candidate.isNotEmpty) {
        raw = candidate;
        break;
      }
    }
    if (raw.isEmpty) {
      return DateTime.now().toString().substring(0, 16);
    }
    if (raw.contains('T') && raw.length >= 16) {
      return raw.replaceFirst('T', ' ').substring(0, 16);
    }
    return raw.length > 16 ? raw.substring(0, 16) : raw;
  }

  static String _formatStockTakeDate(Map<String, dynamic> data) =>
      _formatDocDate(data, const ['StockTakeDate', 'stock_take_date', 'date', 'Date']);

  static String _formatWastageDate(Map<String, dynamic> data) =>
      _formatDocDate(data, const ['WastageDate', 'wastage_date', 'date', 'Date']);

  static String _resolveUserName(
    Map<String, dynamic> data,
    String? fallbackUserName,
  ) {
    final fromFallback = (fallbackUserName ?? '').trim();
    if (fromFallback.isNotEmpty) return fromFallback;
    return (data['UserName'] ?? data['user_name'] ?? '').toString().trim();
  }

  static String _formatTodayDate() {
    final now = DateTime.now();
    final y = now.year.toString().padLeft(4, '0');
    final m = now.month.toString().padLeft(2, '0');
    final d = now.day.toString().padLeft(2, '0');
    return '$y-$m-$d';
  }

  static List<Map<String, dynamic>> _normalizeWastageItems(
    Map<String, dynamic> data, {
    required bool isArabic,
  }) {
    final List rawList =
        (data['items'] ?? data['details'] ?? data['Details'] ?? []) as List;
    return rawList.map<Map<String, dynamic>>((item) {
      final Map<String, dynamic> m =
          item is Map ? Map<String, dynamic>.from(item) : <String, dynamic>{};
      final String name = PrinterBase.getProductName(m, isArabic: isArabic);
      final String unit = (m['UnitName'] ?? m['unit_name'] ?? m['unit'] ?? '')
          .toString()
          .trim();
      final double qty = _parseNum(m['Quantity'] ?? m['quantity']);
      final double unitCost = _parseNum(
          m['CostPrice'] ?? m['cost_price'] ?? m['UnitCost'] ?? m['unit_cost']);
      final double lineTotal = _parseNum(
          m['TotalCost'] ?? m['total_cost'] ?? m['LineTotal'], qty * unitCost);
      return {
        'name': name,
        'unit': unit,
        'qty': qty,
        'unitCost': unitCost,
        'lineTotal': lineTotal,
      };
    }).toList();
  }

  static String _formatSignedDiffQty(double diffQty, String unit) {
    if (diffQty.abs() < 1e-6) {
      return PrinterBase.formatQuantity(0, unit).trim();
    }
    final prefix = diffQty > 0 ? '+' : '';
    return '$prefix${PrinterBase.formatQuantity(diffQty, unit).trim()}';
  }

  static String _formatDiffMoney(double amount, String cSymbol) {
    if (amount.abs() < 1e-6) {
      return '0.000 $cSymbol'.trim();
    }
    final prefix = amount > 0 ? '+' : '';
    return '$prefix${PrinterBase.formatCurrency(amount)} $cSymbol'.trim();
  }

  static List<Map<String, dynamic>> _normalizeStockTakeItems(
    Map<String, dynamic> data, {
    required bool isArabic,
  }) {
    final List rawList =
        (data['items'] ?? data['details'] ?? data['Details'] ?? []) as List;
    return rawList.map<Map<String, dynamic>>((item) {
      final Map<String, dynamic> m =
          item is Map ? Map<String, dynamic>.from(item) : <String, dynamic>{};
      final String name = PrinterBase.getProductName(m, isArabic: isArabic);
      final String unit = (m['UnitName'] ?? m['unit_name'] ?? m['unit'] ?? '')
          .toString()
          .trim();
      final double systemQty =
          _parseNum(m['SystemQuantity'] ?? m['system_qty'] ?? m['SystemQty']);
      final double actualQty = _parseNum(m['ActualQuantity'] ??
          m['CountedQty'] ??
          m['counted'] ??
          m['actual_qty']);
      final double diffQty = _parseNum(
          m['DifferenceQuantity'] ?? m['diff_qty'], actualQty - systemQty);
      final double costPrice = _parseNum(m['CostPrice'] ?? m['cost_price']);
      final double diffValue = _parseNum(
          m['DifferenceValue'] ?? m['diff_value'], diffQty * costPrice);
      return {
        'name': name,
        'unit': unit,
        'systemQty': systemQty,
        'actualQty': actualQty,
        'diffQty': diffQty,
        'costPrice': costPrice,
        'diffValue': diffValue,
      };
    }).toList();
  }

  // =========================================================================
  // SECTION 1: DEFAULT & BLUETOOTH MODE (النص المباشر والبلوتوث - الوضع التلقائي)
  // =========================================================================

  static Future<void> printSunmiWastage({
    required Map<String, dynamic> data,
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
          _resolveWarehouseName(data, openWarehouseName);
      final String resolvedUser = _resolveUserName(data, userName);
      final String todayDate = _formatTodayDate();

      final String companyName = companySettings?['CompanyName'] ??
          (isArabic
              ? 'شركه الضحي للمنتجات الزراعيه'
              : 'Al-Doha Agricultural Products');
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(companyName,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      if (data['is_offline_unapproved'] == true) {
        await SunmiPrinter.printText(
            isArabic
                ? '*** [ وثيقة غير معتمدة / لم تتم مزامنتها ] ***'
                : '*** [ UNAPPROVED / UNSYNCED DOCUMENT ] ***',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
        await SunmiPrinter.printText(
            isArabic
                ? '⚠️ عملية محفوظة محلياً بدون اتصال بالإنترنت ⚠️'
                : '⚠️ SAVED OFFLINE - NOT SYNCED YET ⚠️',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
        await SunmiPrinter.printText(sep,
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }
      await SunmiPrinter.printText(
          isArabic ? '*** إيصال إتلاف مواد ***' : '*** WASTAGE RECEIPT ***',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final dynamic id = data['WastageID'] ?? data['id'] ?? '--';
      final String notesOrReason = (data['Notes'] ??
              data['notes'] ??
              data['Reason'] ??
              data['reason'] ??
              '')
          .toString()
          .trim();
      final String date = _formatWastageDate(data);

      await SunmiPrinter.printText(
          isArabic ? 'رقم الإيصال: #$id' : 'Receipt ID: #$id',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      if (warehouseName.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'المخزن: $warehouseName' : 'Warehouse: $warehouseName',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      }
      await SunmiPrinter.printText(
          isArabic ? 'التاريخ: $date' : 'Date: $date',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      if (notesOrReason.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'الملاحظات / السبب: $notesOrReason' : 'Reason / Notes: $notesOrReason',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      }
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final items = _normalizeWastageItems(data, isArabic: isArabic);
      double calculatedTotal = 0.0;
      if (items.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'المواد التالفة:' : 'Wasted Items:',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
        for (final item in items) {
          final String name = item['name'] as String;
          final String unit = item['unit'] as String;
          final double qty = item['qty'] as double;
          final double unitCost = item['unitCost'] as double;
          final double lineTotal = item['lineTotal'] as double;
          calculatedTotal += lineTotal;

          final String headerLine = unit.isNotEmpty ? '$name   ($unit)' : name;
          await SunmiPrinter.printText(headerLine,
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
          final String qtyOnly = PrinterBase.formatQuantity(qty, '').trim();
          await SunmiPrinter.printText(
              '  $qtyOnly * ${PrinterBase.formatCurrency(unitCost)} = ${PrinterBase.formatCurrency(lineTotal)}',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
        }
      }

      final double totalValue =
          _parseNum(data['TotalValue'] ?? data['total_value'], calculatedTotal);
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(
          isArabic
              ? 'إجمالي قيمة الهالك بسعر التكلفة:'
              : 'Total Wastage Cost:',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      await SunmiPrinter.printText(
          '${PrinterBase.formatCurrency(totalValue)} $cSymbol',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      if (data['is_offline_unapproved'] == true) {
        await SunmiPrinter.printText(
            isArabic
                ? '*** تنبيه: هذه الوثيقة غير معتمدة ولم تتم مزامنتها ***'
                : '*** NOTICE: UNAPPROVED & UNSYNCED DOCUMENT ***',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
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
      if (kDebugMode) print('Error printing Sunmi wastage: $e');
    }
  }

  static Future<void> printSunmiStockTake({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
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
      final String warehouseName =
          _resolveWarehouseName(data, openWarehouseName);

      final String companyName = companySettings?['CompanyName'] ??
          (isArabic
              ? 'شركه الضحي للمنتجات الزراعيه'
              : 'Al-Doha Agricultural Products');
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(companyName,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      if (data['is_offline_unapproved'] == true) {
        await SunmiPrinter.printText(
            isArabic
                ? '*** [ وثيقة غير معتمدة / لم تتم مزامنتها ] ***'
                : '*** [ UNAPPROVED / UNSYNCED DOCUMENT ] ***',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
        await SunmiPrinter.printText(
            isArabic
                ? '⚠️ عملية محفوظة محلياً بدون اتصال بالإنترنت ⚠️'
                : '⚠️ SAVED OFFLINE - NOT SYNCED YET ⚠️',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
        await SunmiPrinter.printText(sep,
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }
      await SunmiPrinter.printText(
          isArabic ? '*** ورقة جرد المخزون ***' : '*** STOCK TAKE RECEIPT ***',
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final dynamic id = data['StockTakeID'] ?? data['id'] ?? '--';
      final String date = _formatStockTakeDate(data);
      final String userName = (data['UserName'] ?? '').toString().trim();
      final String notes =
          (data['Notes'] ?? data['notes'] ?? '').toString().trim();

      await SunmiPrinter.printText(
          isArabic ? 'رقم الجرد: #$id' : 'Stock Take ID: #$id',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      if (warehouseName.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'المخزن: $warehouseName' : 'Warehouse: $warehouseName',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      }
      await SunmiPrinter.printText(
          isArabic ? 'التاريخ: $date' : 'Date: $date',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      if (userName.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'المستخدم: $userName' : 'User: $userName',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      }
      if (notes.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic ? 'ملاحظات: $notes' : 'Notes: $notes',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      }
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      final items = _normalizeStockTakeItems(data, isArabic: isArabic);
      final diffItems = items
          .where((item) => (item['diffQty'] as double).abs() > 1e-6)
          .toList();
      final double computedDiffVal = items.fold<double>(
          0.0, (sum, item) => sum + (item['diffValue'] as double));
      final double totalDiffValue =
          _parseNum(data['TotalDifferenceValue'], computedDiffVal);

      // القسم الأول: فروق الجرد
      await SunmiPrinter.printText(
          isArabic ? 'فروق الجرد:' : 'Inventory Differences:',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      if (diffItems.isEmpty) {
        await SunmiPrinter.printText(
            isArabic
                ? '  لا توجد فروقات كمية (مطابق للرصيد الدفتري)'
                : '  No quantity variances (matches book stock)',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      } else {
        for (final item in diffItems) {
          final String name = item['name'] as String;
          final String diffStr = _formatSignedDiffQty(
              item['diffQty'] as double, item['unit'] as String);
          await SunmiPrinter.printText('• $name   $diffStr',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
        }
      }
      await SunmiPrinter.printText(dSep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      await SunmiPrinter.printText(
          isArabic
              ? 'إجمالي قيمة الفرق: ${_formatDiffMoney(totalDiffValue, cSymbol)}'
              : 'Total Difference Value: ${_formatDiffMoney(totalDiffValue, cSymbol)}',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));

      // القسم الثاني: الأرصدة الدفترية بعد الجرد لكل الأصناف
      if (items.isNotEmpty) {
        await SunmiPrinter.printText(
            isArabic
                ? 'الأرصدة الدفترية بعد الجرد (لكل الأصناف):'
                : 'Post-Stocktake Book Balances (All Items):',
            style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT, bold: true));
        for (final item in items) {
          final String name = item['name'] as String;
          final String qtyAfterStr = PrinterBase.formatQuantity(
                  item['actualQty'] as double, item['unit'] as String)
              .trim();
          await SunmiPrinter.printText('• $name   $qtyAfterStr',
              style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
        }
        await SunmiPrinter.printText(sep,
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      }

      await SunmiPrinter.printText(
          isArabic
              ? 'توقيع المسؤول: ___________________'
              : 'Auditor Signature: ___________________',
          style: SunmiTextStyle(align: SunmiPrintAlign.RIGHT));
      await SunmiPrinter.printText(sep,
          style: SunmiTextStyle(align: SunmiPrintAlign.CENTER));
      if (data['is_offline_unapproved'] == true) {
        await SunmiPrinter.printText(
            isArabic
                ? '*** تنبيه: هذه الوثيقة غير معتمدة ولم تتم مزامنتها ***'
                : '*** NOTICE: UNAPPROVED & UNSYNCED DOCUMENT ***',
            style: SunmiTextStyle(align: SunmiPrintAlign.CENTER, bold: true));
      }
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
      if (kDebugMode) print('Error printing Sunmi stock take: $e');
    }
  }

  static Future<List<int>> buildDirectTextWastageBytes({
    required Map<String, dynamic> data,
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
        _resolveWarehouseName(data, openWarehouseName);
    final String resolvedUser = _resolveUserName(data, userName);
    final String todayDate = _formatTodayDate();
    final String companyName = companySettings?['CompanyName'] ??
        (isArabic
            ? 'شركه الضحي للمنتجات الزراعيه'
            : 'Al-Doha Agricultural Products');
    final dynamic id = data['WastageID'] ?? data['id'] ?? '--';
    final String notesOrReason = (data['Notes'] ??
            data['notes'] ??
            data['Reason'] ??
            data['reason'] ??
            '')
        .toString()
        .trim();
    final String date = _formatWastageDate(data);

    bytes.addAll([0x1B, 0x40]);
    bytes.addAll([0x1B, 0x61, 0x01]);
    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll('$companyName\n'.codeUnits);
    bytes.addAll((isArabic
            ? '*** إيصال إتلاف مواد ***\n'
            : '*** WASTAGE RECEIPT ***\n')
        .codeUnits);
    bytes.addAll('$dSep\n'.codeUnits);

    bytes.addAll([0x1B, 0x61, 0x02]);
    bytes.addAll(
        (isArabic ? 'رقم الإيصال: #$id\n' : 'Receipt ID: #$id\n').codeUnits);
    if (warehouseName.isNotEmpty) {
      bytes.addAll((isArabic
              ? 'المخزن: $warehouseName\n'
              : 'Warehouse: $warehouseName\n')
          .codeUnits);
    }
    bytes.addAll((isArabic ? 'التاريخ: $date\n' : 'Date: $date\n').codeUnits);
    if (notesOrReason.isNotEmpty) {
      bytes.addAll((isArabic
              ? 'الملاحظات / السبب: $notesOrReason\n'
              : 'Reason / Notes: $notesOrReason\n')
          .codeUnits);
    }
    bytes.addAll('$dSep\n'.codeUnits);

    final items = _normalizeWastageItems(data, isArabic: isArabic);
    double calculatedTotal = 0.0;
    if (items.isNotEmpty) {
      bytes.addAll((isArabic ? 'المواد التالفة:\n' : 'Wasted Items:\n')
          .codeUnits);
      for (final item in items) {
        final String name = item['name'] as String;
        final String unit = item['unit'] as String;
        final double qty = item['qty'] as double;
        final double unitCost = item['unitCost'] as double;
        final double lineTotal = item['lineTotal'] as double;
        calculatedTotal += lineTotal;

        final String headerLine = unit.isNotEmpty ? '$name   ($unit)' : name;
        bytes.addAll('$headerLine\n'.codeUnits);
        final String qtyOnly = PrinterBase.formatQuantity(qty, '').trim();
        bytes.addAll(
            '  $qtyOnly * ${PrinterBase.formatCurrency(unitCost)} = ${PrinterBase.formatCurrency(lineTotal)}\n'
                .codeUnits);
      }
    }

    final double totalValue =
        _parseNum(data['TotalValue'] ?? data['total_value'], calculatedTotal);
    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll((isArabic
            ? 'إجمالي قيمة الهالك بسعر التكلفة:\n'
            : 'Total Wastage Cost:\n')
        .codeUnits);
    bytes.addAll([0x1B, 0x61, 0x01]);
    bytes.addAll('${PrinterBase.formatCurrency(totalValue)} $cSymbol\n'.codeUnits);
    bytes.addAll('$sep\n'.codeUnits);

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

  static Future<List<int>> buildDirectTextStockTakeBytes({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String? currencySymbol,
  }) async {
    final List<int> bytes = [];
    final String sep = PrinterBase.getSeparator(paperSize);
    final String dSep = PrinterBase.getDashedSeparator(paperSize);
    final String cSymbol =
        await _resolveCurrency(currencySymbol, companySettings, isArabic);
    final String warehouseName =
        _resolveWarehouseName(data, openWarehouseName);
    final String companyName = companySettings?['CompanyName'] ??
        (isArabic
            ? 'شركه الضحي للمنتجات الزراعيه'
            : 'Al-Doha Agricultural Products');
    final dynamic id = data['StockTakeID'] ?? data['id'] ?? '--';
    final String date = _formatStockTakeDate(data);

    bytes.addAll([0x1B, 0x40]);
    bytes.addAll([0x1B, 0x61, 0x01]);
    bytes.addAll('$sep\n'.codeUnits);
    bytes.addAll('$companyName\n'.codeUnits);
    bytes.addAll((isArabic
            ? '*** ورقة جرد المخزون ***\n'
            : '*** STOCK TAKE RECEIPT ***\n')
        .codeUnits);
    bytes.addAll('$dSep\n'.codeUnits);

    bytes.addAll([0x1B, 0x61, 0x02]);
    bytes.addAll(
        (isArabic ? 'رقم الجرد: #$id\n' : 'Stock Take ID: #$id\n').codeUnits);
    if (warehouseName.isNotEmpty) {
      bytes.addAll((isArabic
              ? 'المخزن: $warehouseName\n'
              : 'Warehouse: $warehouseName\n')
          .codeUnits);
    }
    bytes.addAll((isArabic ? 'التاريخ: $date\n' : 'Date: $date\n').codeUnits);
    bytes.addAll('$dSep\n'.codeUnits);

    final items = _normalizeStockTakeItems(data, isArabic: isArabic);
    final diffItems = items
        .where((item) => (item['diffQty'] as double).abs() > 1e-6)
        .toList();
    final double computedDiffVal = items.fold<double>(
        0.0, (sum, item) => sum + (item['diffValue'] as double));
    final double totalDiffValue =
        _parseNum(data['TotalDifferenceValue'], computedDiffVal);

    bytes.addAll(
        (isArabic ? 'فروق الجرد:\n' : 'Inventory Differences:\n').codeUnits);
    if (diffItems.isEmpty) {
      bytes.addAll((isArabic
              ? '  لا توجد فروقات كمية (مطابق للدفتر)\n'
              : '  No quantity variances\n')
          .codeUnits);
    } else {
      for (final item in diffItems) {
        final String name = item['name'] as String;
        final String diffStr = _formatSignedDiffQty(
            item['diffQty'] as double, item['unit'] as String);
        bytes.addAll('• $name   $diffStr\n'.codeUnits);
      }
    }
    bytes.addAll('$dSep\n'.codeUnits);
    bytes.addAll((isArabic
            ? 'إجمالي قيمة الفرق: ${_formatDiffMoney(totalDiffValue, cSymbol)}\n'
            : 'Total Difference Value: ${_formatDiffMoney(totalDiffValue, cSymbol)}\n')
        .codeUnits);
    bytes.addAll('$sep\n'.codeUnits);

    if (items.isNotEmpty) {
      bytes.addAll((isArabic
              ? 'الأرصدة الدفترية بعد الجرد (لكل الأصناف):\n'
              : 'Post-Stocktake Book Balances (All Items):\n')
          .codeUnits);
      for (final item in items) {
        final String name = item['name'] as String;
        final String qtyAfterStr = PrinterBase.formatQuantity(
                item['actualQty'] as double, item['unit'] as String)
            .trim();
        bytes.addAll('• $name   $qtyAfterStr\n'.codeUnits);
      }
      bytes.addAll('$sep\n'.codeUnits);
    }

    bytes.addAll([0x1B, 0x61, 0x01]);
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

  static Future<List<int>> renderWastageToCanvasEscPos({
    required Map<String, dynamic> data,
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
        _resolveWarehouseName(data, openWarehouseName);
    final String resolvedUser = _resolveUserName(data, userName);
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
          textAlign:
              align ?? (isArabic ? ui.TextAlign.right : ui.TextAlign.left),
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

    void addPairRow(
      String primaryLabel,
      String secondaryValue, {
      double? fontSize,
      bool boldPrimary = false,
      bool boldSecondary = false,
    }) {
      final double primaryWidth = textWidth * 0.68;
      final double secondaryWidth = textWidth * 0.30;
      final ui.TextDirection dir =
          isArabic ? ui.TextDirection.rtl : ui.TextDirection.ltr;

      final pPrimary = (ui.ParagraphBuilder(
        ui.ParagraphStyle(
          textAlign: isArabic ? ui.TextAlign.right : ui.TextAlign.left,
          textDirection: dir,
          maxLines: 3,
        ),
      )
            ..pushStyle(ui.TextStyle(
              color: const ui.Color(0xFF000000),
              fontSize: fontSize ?? bodySize,
              fontWeight:
                  boldPrimary ? ui.FontWeight.bold : ui.FontWeight.normal,
            ))
            ..addText(primaryLabel))
          .build()
        ..layout(ui.ParagraphConstraints(width: primaryWidth));

      final pSecondary = (ui.ParagraphBuilder(
        ui.ParagraphStyle(
          textAlign: isArabic ? ui.TextAlign.left : ui.TextAlign.right,
          textDirection: dir,
          maxLines: 2,
        ),
      )
            ..pushStyle(ui.TextStyle(
              color: const ui.Color(0xFF000000),
              fontSize: fontSize ?? bodySize,
              fontWeight:
                  boldSecondary ? ui.FontWeight.bold : ui.FontWeight.normal,
            ))
            ..addText(secondaryValue))
          .build()
        ..layout(ui.ParagraphConstraints(width: secondaryWidth));

      final double primaryX =
          isArabic ? (10.0 + textWidth - primaryWidth) : 10.0;
      final double secondaryX =
          isArabic ? 10.0 : (10.0 + textWidth - secondaryWidth);

      paragraphs.add(pPrimary);
      offsets.add(ui.Offset(primaryX, currentY));
      paragraphs.add(pSecondary);
      offsets.add(ui.Offset(secondaryX, currentY));

      currentY += math.max(pPrimary.height, pSecondary.height) + 2.0;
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

    if (data['is_offline_unapproved'] == true) {
      addText(
          isArabic
              ? '*** [ وثيقة غير معتمدة / لم تتم مزامنتها ] ***'
              : '*** [ UNAPPROVED / UNSYNCED DOCUMENT ] ***',
          bold: true,
          fontSize: headerSize,
          align: ui.TextAlign.center);
      addText(
          isArabic
              ? '⚠️ عملية محفوظة محلياً بدون اتصال بالإنترنت ⚠️'
              : '⚠️ SAVED OFFLINE - NOT SYNCED YET ⚠️',
          bold: true,
          fontSize: bodySize,
          align: ui.TextAlign.center);
      addDivider();
    }
    addText(isArabic ? '*** إيصال إتلاف مواد ***' : '*** WASTAGE RECEIPT ***',
        bold: true, fontSize: headerSize, align: ui.TextAlign.center);
    addDivider(dashed: true);

    final dynamic id = data['WastageID'] ?? data['id'] ?? '--';
    final String notesOrReason = (data['Notes'] ??
            data['notes'] ??
            data['Reason'] ??
            data['reason'] ??
            '')
        .toString()
        .trim();
    final String date = _formatWastageDate(data);

    addText(isArabic ? 'رقم الإيصال: #$id' : 'Receipt ID: #$id',
        fontSize: bodySize);
    if (warehouseName.isNotEmpty) {
      addText(
          isArabic ? 'المخزن: $warehouseName' : 'Warehouse: $warehouseName',
          bold: true,
          fontSize: bodySize);
    }
    addText(isArabic ? 'التاريخ: $date' : 'Date: $date', fontSize: bodySize);
    if (notesOrReason.isNotEmpty) {
      addText(
          isArabic
              ? 'الملاحظات / السبب: $notesOrReason'
              : 'Reason / Notes: $notesOrReason',
          fontSize: bodySize);
    }
    addDivider(dashed: true);

    final items = _normalizeWastageItems(data, isArabic: isArabic);
    double calculatedTotal = 0.0;
    if (items.isNotEmpty) {
      addText(isArabic ? 'المواد التالفة:' : 'Wasted Items:',
          bold: true, fontSize: headerSize);
      for (final item in items) {
        final String name = item['name'] as String;
        final String unit = item['unit'] as String;
        final double qty = item['qty'] as double;
        final double unitCost = item['unitCost'] as double;
        final double lineTotal = item['lineTotal'] as double;
        calculatedTotal += lineTotal;

        if (unit.isNotEmpty) {
          addPairRow(name, unit, fontSize: bodySize, boldPrimary: true);
        } else {
          addText(name, bold: true, fontSize: bodySize);
        }
        final String qtyOnly = PrinterBase.formatQuantity(qty, '').trim();
        addText(
          '  $qtyOnly × ${PrinterBase.formatCurrency(unitCost)} = ${PrinterBase.formatCurrency(lineTotal)}',
          fontSize: smallSize,
        );
      }
    }

    final double totalValue =
        _parseNum(data['TotalValue'] ?? data['total_value'], calculatedTotal);
    addDivider();
    addText(
      isArabic
          ? 'إجمالي قيمة الهالك بسعر التكلفة:'
          : 'Total Wastage Cost:',
      bold: true,
      fontSize: headerSize,
    );
    addText(
      '${PrinterBase.formatCurrency(totalValue)} $cSymbol',
      bold: true,
      fontSize: titleSize,
      align: ui.TextAlign.center,
    );
    addDivider();

    if (data['is_offline_unapproved'] == true) {
      addText(
          isArabic
              ? '*** تنبيه: هذه الوثيقة غير معتمدة ولم تتم مزامنتها ***'
              : '*** NOTICE: UNAPPROVED & UNSYNCED DOCUMENT ***',
          bold: true,
          fontSize: bodySize,
          align: ui.TextAlign.center);
    }
    if (resolvedUser.isNotEmpty) {
      addText(isArabic ? 'المستخدم: $resolvedUser' : 'User: $resolvedUser',
          fontSize: bodySize, align: ui.TextAlign.center);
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

  static Future<List<int>> renderStockTakeToCanvasEscPos({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String? currencySymbol,
  }) async {
    final int canvasWidth = paperSize == 80 ? 576 : 384;
    final double textWidth = canvasWidth.toDouble() - 20.0;

    final double titleSize = paperSize == 80 ? 28.0 : 22.0;
    final double headerSize = paperSize == 80 ? 22.0 : 18.0;
    final double bodySize = paperSize == 80 ? 20.0 : 16.0;
    final double smallSize = paperSize == 80 ? 18.0 : 14.5;

    final String cSymbol =
        await _resolveCurrency(currencySymbol, companySettings, isArabic);
    final String warehouseName =
        _resolveWarehouseName(data, openWarehouseName);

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
          textAlign:
              align ?? (isArabic ? ui.TextAlign.right : ui.TextAlign.left),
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

    void addPairRow(
      String primaryLabel,
      String secondaryValue, {
      double? fontSize,
      bool boldPrimary = false,
      bool boldSecondary = true,
    }) {
      final double primaryWidth = textWidth * 0.60;
      final double secondaryWidth = textWidth * 0.38;
      final ui.TextDirection dir =
          isArabic ? ui.TextDirection.rtl : ui.TextDirection.ltr;

      final pPrimary = (ui.ParagraphBuilder(
        ui.ParagraphStyle(
          textAlign: isArabic ? ui.TextAlign.right : ui.TextAlign.left,
          textDirection: dir,
          maxLines: 3,
        ),
      )
            ..pushStyle(ui.TextStyle(
              color: const ui.Color(0xFF000000),
              fontSize: fontSize ?? bodySize,
              fontWeight:
                  boldPrimary ? ui.FontWeight.bold : ui.FontWeight.normal,
            ))
            ..addText(primaryLabel))
          .build()
        ..layout(ui.ParagraphConstraints(width: primaryWidth));

      final pSecondary = (ui.ParagraphBuilder(
        ui.ParagraphStyle(
          textAlign: isArabic ? ui.TextAlign.left : ui.TextAlign.right,
          textDirection: dir,
          maxLines: 2,
        ),
      )
            ..pushStyle(ui.TextStyle(
              color: const ui.Color(0xFF000000),
              fontSize: fontSize ?? bodySize,
              fontWeight:
                  boldSecondary ? ui.FontWeight.bold : ui.FontWeight.normal,
            ))
            ..addText(secondaryValue))
          .build()
        ..layout(ui.ParagraphConstraints(width: secondaryWidth));

      final double primaryX =
          isArabic ? (10.0 + textWidth - primaryWidth) : 10.0;
      final double secondaryX =
          isArabic ? 10.0 : (10.0 + textWidth - secondaryWidth);

      paragraphs.add(pPrimary);
      offsets.add(ui.Offset(primaryX, currentY));
      paragraphs.add(pSecondary);
      offsets.add(ui.Offset(secondaryX, currentY));

      currentY += math.max(pPrimary.height, pSecondary.height) + 5.0;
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
    addDivider();
    addText(companyName,
        bold: true, fontSize: titleSize, align: ui.TextAlign.center);
    addDivider();

    if (data['is_offline_unapproved'] == true) {
      addText(
          isArabic
              ? '*** [ وثيقة غير معتمدة / لم تتم مزامنتها ] ***'
              : '*** [ UNAPPROVED / UNSYNCED DOCUMENT ] ***',
          bold: true,
          fontSize: headerSize,
          align: ui.TextAlign.center);
      addText(
          isArabic
              ? '⚠️ عملية محفوظة محلياً بدون اتصال بالإنترنت ⚠️'
              : '⚠️ SAVED OFFLINE - NOT SYNCED YET ⚠️',
          bold: true,
          fontSize: bodySize,
          align: ui.TextAlign.center);
      addDivider();
    }
    addText(
        isArabic ? '*** ورقة جرد المخزون ***' : '*** STOCK TAKE RECEIPT ***',
        bold: true,
        fontSize: headerSize,
        align: ui.TextAlign.center);
    addDivider(dashed: true);

    final dynamic id = data['StockTakeID'] ?? data['id'] ?? '--';
    final String date = _formatStockTakeDate(data);
    final String userName = (data['UserName'] ?? '').toString().trim();
    final String notes =
        (data['Notes'] ?? data['notes'] ?? '').toString().trim();

    addText(isArabic ? 'رقم الجرد: #$id' : 'Stock Take ID: #$id',
        fontSize: bodySize);
    if (warehouseName.isNotEmpty) {
      addText(
          isArabic ? 'المخزن: $warehouseName' : 'Warehouse: $warehouseName',
          bold: true,
          fontSize: bodySize);
    }
    addText(isArabic ? 'التاريخ: $date' : 'Date: $date', fontSize: bodySize);
    if (userName.isNotEmpty) {
      addText(isArabic ? 'المستخدم: $userName' : 'User: $userName',
          fontSize: bodySize);
    }
    if (notes.isNotEmpty) {
      addText(isArabic ? 'ملاحظات: $notes' : 'Notes: $notes',
          fontSize: bodySize);
    }
    addDivider(dashed: true);

    final items = _normalizeStockTakeItems(data, isArabic: isArabic);
    final diffItems = items
        .where((item) => (item['diffQty'] as double).abs() > 1e-6)
        .toList();
    final double computedDiffVal = items.fold<double>(
        0.0, (sum, item) => sum + (item['diffValue'] as double));
    final double totalDiffValue =
        _parseNum(data['TotalDifferenceValue'], computedDiffVal);

    // القسم الأول: فروق الجرد
    addText(isArabic ? 'فروق الجرد:' : 'Inventory Differences:',
        bold: true, fontSize: headerSize);
    addPairRow(
      isArabic ? 'اسم الصنف' : 'Item',
      isArabic ? 'فرق الكمية / الوحدة' : 'Variance',
      fontSize: smallSize,
      boldPrimary: true,
      boldSecondary: true,
    );
    if (diffItems.isEmpty) {
      addText(
        isArabic
            ? 'لا توجد فروقات كمية (مطابق للرصيد الدفتري)'
            : 'No quantity variances (matches book stock)',
        fontSize: bodySize,
      );
    } else {
      for (final item in diffItems) {
        final String name = item['name'] as String;
        final String diffStr = _formatSignedDiffQty(
            item['diffQty'] as double, item['unit'] as String);
        addPairRow(name, diffStr, fontSize: bodySize);
      }
    }
    addDivider(dashed: true);
    addPairRow(
      isArabic ? 'إجمالي قيمة الفرق:' : 'Total Difference Value:',
      _formatDiffMoney(totalDiffValue, cSymbol),
      fontSize: headerSize,
      boldPrimary: true,
      boldSecondary: true,
    );
    addDivider();

    // القسم الثاني: الأرصدة الدفترية بعد الجرد لكل الأصناف
    if (items.isNotEmpty) {
      addText(
        isArabic
            ? 'الأرصدة الدفترية بعد الجرد (لكل الأصناف):'
            : 'Post-Stocktake Book Balances (All Items):',
        bold: true,
        fontSize: headerSize,
      );
      addPairRow(
        isArabic ? 'اسم الصنف' : 'Item',
        isArabic ? 'الكمية الدفترية / الوحدة' : 'Book Qty / Unit',
        fontSize: smallSize,
        boldPrimary: true,
        boldSecondary: true,
      );
      for (final item in items) {
        final String name = item['name'] as String;
        final String qtyAfterStr = PrinterBase.formatQuantity(
                item['actualQty'] as double, item['unit'] as String)
            .trim();
        addPairRow(name, qtyAfterStr, fontSize: bodySize);
      }
      addDivider();
    }

    addText(
        isArabic
            ? 'توقيع المسؤول: ___________________'
            : 'Auditor Signature: ___________________',
        fontSize: bodySize);
    addDivider();
    if (data['is_offline_unapproved'] == true) {
      addText(
          isArabic
              ? '*** تنبيه: هذه الوثيقة غير معتمدة ولم تتم مزامنتها ***'
              : '*** NOTICE: UNAPPROVED & UNSYNCED DOCUMENT ***',
          bold: true,
          fontSize: bodySize,
          align: ui.TextAlign.center);
    }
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
  // MAIN ENTRY DISPATCHERS
  // =========================================================================

  static Future<List<int>> buildWastageBytes({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String networkPrintMode = 'direct',
    String? currencySymbol,
    String? userName,
  }) async {
    if (networkPrintMode == 'raster') {
      return await renderWastageToCanvasEscPos(
        data: data,
        companySettings: companySettings,
        paperSize: paperSize,
        openWarehouseName: openWarehouseName,
        isArabic: isArabic,
        currencySymbol: currencySymbol,
        userName: userName,
      );
    }
    return await buildDirectTextWastageBytes(
      data: data,
      companySettings: companySettings,
      paperSize: paperSize,
      openWarehouseName: openWarehouseName,
      isArabic: isArabic,
      currencySymbol: currencySymbol,
      userName: userName,
    );
  }

  static Future<List<int>> buildStockTakeBytes({
    required Map<String, dynamic> data,
    Map<String, dynamic>? companySettings,
    int paperSize = 80,
    String? openWarehouseName,
    bool isArabic = true,
    String networkPrintMode = 'direct',
    String? currencySymbol,
  }) async {
    if (networkPrintMode == 'raster') {
      return await renderStockTakeToCanvasEscPos(
        data: data,
        companySettings: companySettings,
        paperSize: paperSize,
        openWarehouseName: openWarehouseName,
        isArabic: isArabic,
        currencySymbol: currencySymbol,
      );
    }
    return await buildDirectTextStockTakeBytes(
      data: data,
      companySettings: companySettings,
      paperSize: paperSize,
      openWarehouseName: openWarehouseName,
      isArabic: isArabic,
      currencySymbol: currencySymbol,
    );
  }
}
