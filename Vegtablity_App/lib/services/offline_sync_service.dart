import 'dart:convert';
import 'package:dio/dio.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '../core/utils/device_identity_helper.dart';
import '../models/sync_models.dart';
import 'api_service.dart';
import 'printer_service.dart';

class OfflineSyncService {
  final ApiService _apiService;

  OfflineSyncService(this._apiService);

  // ===========================================================================
  // 1. Queue Persistence Helpers (Read / Write SharedPreferences)
  // ===========================================================================

  Future<List<Map<String, dynamic>>> getRawInvoicesQueue() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final String? encoded = prefs.getString('unsynced_invoices');
      if (encoded != null && encoded.isNotEmpty) {
        final List<dynamic> decoded = json.decode(encoded);
        return decoded.map((e) => Map<String, dynamic>.from(e as Map)).toList();
      }
    } catch (_) {}
    return [];
  }

  Future<void> saveRawInvoicesQueue(List<Map<String, dynamic>> list) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString('unsynced_invoices', json.encode(list));
  }

  Future<List<Map<String, dynamic>>> getRawVouchersQueue() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final String? encoded = prefs.getString('unsynced_vouchers');
      if (encoded != null && encoded.isNotEmpty) {
        final List<dynamic> decoded = json.decode(encoded);
        return decoded.map((e) => Map<String, dynamic>.from(e as Map)).toList();
      }
    } catch (_) {}
    return [];
  }

  Future<void> saveRawVouchersQueue(List<Map<String, dynamic>> list) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString('unsynced_vouchers', json.encode(list));
  }

  Future<List<Map<String, dynamic>>> getRawWastagesQueue() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final List<String> list = prefs.getStringList('unsynced_wastages') ?? [];
      return list
          .map((s) => Map<String, dynamic>.from(json.decode(s) as Map))
          .toList();
    } catch (_) {}
    return [];
  }

  Future<void> saveRawWastagesQueue(List<Map<String, dynamic>> list) async {
    final prefs = await SharedPreferences.getInstance();
    final List<String> encoded = list.map((m) => json.encode(m)).toList();
    await prefs.setStringList('unsynced_wastages', encoded);
  }

  Future<List<Map<String, dynamic>>> getRawStockTakesQueue() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final List<String> list =
          prefs.getStringList('unsynced_stocktakes') ?? [];
      return list
          .map((s) => Map<String, dynamic>.from(json.decode(s) as Map))
          .toList();
    } catch (_) {}
    return [];
  }

  Future<void> saveRawStockTakesQueue(List<Map<String, dynamic>> list) async {
    final prefs = await SharedPreferences.getInstance();
    final List<String> encoded = list.map((m) => json.encode(m)).toList();
    await prefs.setStringList('unsynced_stocktakes', encoded);
  }

  Future<List<Map<String, dynamic>>> getRawTransfersQueue() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final List<String> list =
          prefs.getStringList('unsynced_transfers') ?? [];
      return list
          .map((s) => Map<String, dynamic>.from(json.decode(s) as Map))
          .toList();
    } catch (_) {}
    return [];
  }

  Future<void> saveRawTransfersQueue(List<Map<String, dynamic>> list) async {
    final prefs = await SharedPreferences.getInstance();
    final List<String> encoded = list.map((m) => json.encode(m)).toList();
    await prefs.setStringList('unsynced_transfers', encoded);
  }

  static Future<void> enqueueOfflineTransferStatic(
      Map<String, dynamic> transferPayload) async {
    final prefs = await SharedPreferences.getInstance();
    final List<String> list = prefs.getStringList('unsynced_transfers') ?? [];
    list.add(json.encode(Map<String, dynamic>.from(transferPayload)));
    await prefs.setStringList('unsynced_transfers', list);
  }

  /// إضافة فاتورة إلى طابور الأوفلاين (تُستخدم مثلاً في شاشة فواتير عروض الأسعار عند انقطاع الإنترنت)
  static Future<void> EnqueueOfflineInvoiceStatic(
      Map<String, dynamic> invoicePayload) async {
    final prefs = await SharedPreferences.getInstance();
    List<Map<String, dynamic>> current = [];
    final String? encoded = prefs.getString('unsynced_invoices');
    if (encoded != null && encoded.isNotEmpty) {
      try {
        final List<dynamic> decoded = json.decode(encoded);
        current =
            decoded.map((e) => Map<String, dynamic>.from(e as Map)).toList();
      } catch (_) {}
    }
    current.add(Map<String, dynamic>.from(invoicePayload));
    await prefs.setString('unsynced_invoices', json.encode(current));
  }

  /// إضافة سند مباشر عام إلى طابور السندات الأوفلاين عند انقطاع الإنترنت
  static Future<void> EnqueueOfflineGeneralVoucherStatic(
      Map<String, dynamic> voucherPayload) async {
    final prefs = await SharedPreferences.getInstance();
    List<Map<String, dynamic>> current = [];
    final String? encoded = prefs.getString('unsynced_vouchers');
    if (encoded != null && encoded.isNotEmpty) {
      try {
        final List<dynamic> decoded = json.decode(encoded);
        current =
            decoded.map((e) => Map<String, dynamic>.from(e as Map)).toList();
      } catch (_) {}
    }
    current.add({
      ...voucherPayload,
      'IsGeneral': true,
    });
    await prefs.setString('unsynced_vouchers', json.encode(current));
  }

  // ===========================================================================
  // 2. Build Structured Queue Models for the ViewModel
  // ===========================================================================

  Future<Map<int, String>> _loadCachedPartnersMap() async {
    final Map<int, String> result = {};
    try {
      final prefs = await SharedPreferences.getInstance();
      for (final key in ['cached_customers', 'cached_vendors']) {
        final String? raw = prefs.getString(key);
        if (raw != null && raw.isNotEmpty) {
          final List<dynamic> list = json.decode(raw);
          for (final p in list) {
            if (p is Map) {
              final int? id = (p['PartnerID'] ?? p['id']) is num
                  ? ((p['PartnerID'] ?? p['id']) as num).toInt()
                  : int.tryParse((p['PartnerID'] ?? p['id'])?.toString() ?? '');
              final String name =
                  (p['PartnerName'] ?? p['name'] ?? '').toString();
              if (id != null && name.isNotEmpty) {
                result[id] = name;
              }
            }
          }
        }
      }
    } catch (_) {}
    return result;
  }

  Future<Map<int, String>> _loadCachedAccountsMap() async {
    final Map<int, String> result = {};
    try {
      final prefs = await SharedPreferences.getInstance();
      final String? raw = prefs.getString('cached_accounts');
      if (raw != null && raw.isNotEmpty) {
        final List<dynamic> list = json.decode(raw);
        for (final a in list) {
          if (a is Map) {
            final int? id = (a['AccountID'] ?? a['id']) is num
                ? ((a['AccountID'] ?? a['id']) as num).toInt()
                : int.tryParse((a['AccountID'] ?? a['id'])?.toString() ?? '');
            final String name =
                (a['AccountName'] ?? a['name'] ?? '').toString();
            if (id != null && name.isNotEmpty) {
              result[id] = name;
            }
          }
        }
      }
    } catch (_) {}
    return result;
  }

  Future<List<SyncQueueItemModel>> loadQueueItemsByCategory(
      SyncCategoryType category,
      {bool isAr = true}) async {
    final partnersMap = await _loadCachedPartnersMap();
    final accountsMap = await _loadCachedAccountsMap();

    switch (category) {
      case SyncCategoryType.invoice:
        final rawList = await getRawInvoicesQueue();
        return List.generate(rawList.length, (i) {
          final inv = Map<String, dynamic>.from(rawList[i]);
          final bool isPurchase = inv['InvType'] == 'Purchase';
          final String typeTitle = isAr
              ? (isPurchase ? 'فاتورة مشتريات' : 'فاتورة مبيعات')
              : (isPurchase ? 'Purchase Invoice' : 'Sales Invoice');
          final List<dynamic> details =
              (inv['Details'] is List) ? inv['Details'] : [];
          final double netAmount =
              ((inv['NetAmount'] ?? inv['TotalAmount'] ?? 0) as num).toDouble();

          final int? pId = (inv['PartnerID'] is num)
              ? (inv['PartnerID'] as num).toInt()
              : int.tryParse(inv['PartnerID']?.toString() ?? '');
          String partnerName = inv['_partnerName']?.toString() ??
              inv['PartnerName']?.toString() ??
              inv['TempCustomerName']?.toString() ??
              (pId != null ? (partnersMap[pId] ?? '') : '');
          if (partnerName.isNotEmpty) {
            inv['_resolvedPartnerName'] = partnerName;
          }

          final int? accId = (inv['PaymentAccountID'] is num)
              ? (inv['PaymentAccountID'] as num).toInt()
              : int.tryParse(inv['PaymentAccountID']?.toString() ?? '');
          if (accId != null && accountsMap.containsKey(accId)) {
            inv['_resolvedPaymentAccountName'] = accountsMap[accId];
          }

          final String notes = inv['Notes']?.toString() ?? '';
          final String partnerPrefix = isAr ? 'الشريك: ' : 'Partner: ';
          final String sub = [
            if (partnerName.isNotEmpty) '$partnerPrefix$partnerName',
            if (notes.isNotEmpty) notes,
          ].join(' | ');

          return SyncQueueItemModel(
            category: SyncCategoryType.invoice,
            indexInCategory: i,
            uniqueKey: 'invoice_${i}_${inv['InvDate'] ?? ''}',
            title: isAr
                ? '$typeTitle (${details.length} أصناف)'
                : '$typeTitle (${details.length} items)',
            subtitle: sub.isEmpty
                ? (isAr
                    ? 'عملية محفوظة محلياً (غير معتمدة)'
                    : 'Saved locally (Unapproved)')
                : sub,
            amount: netAmount,
            date: _formatDateString(inv['InvDate']?.toString()),
            itemsCount: details.length,
            rawPayload: inv,
            lastError: inv['_lastSyncError']?.toString(),
          );
        });

      case SyncCategoryType.voucher:
        final rawList = await getRawVouchersQueue();
        return List.generate(rawList.length, (i) {
          final v = Map<String, dynamic>.from(rawList[i]);
          final bool isReceipt = v['VoucherType'] == 'Receipt';
          final bool isGeneral = v['IsGeneral'] == true;
          final String typeTitle = isAr
              ? (isGeneral
                  ? (isReceipt ? 'سند قبض مباشر (عام)' : 'سند صرف مباشر (عام)')
                  : (isReceipt ? 'سند قبض عميل' : 'سند صرف مورد'))
              : (isGeneral
                  ? (isReceipt
                      ? 'Direct Receipt Voucher'
                      : 'Direct Payment Voucher')
                  : (isReceipt ? 'Customer Receipt' : 'Supplier Payment'));
          final double amount =
              ((v['TotalAmount'] ?? v['Amount'] ?? 0) as num).toDouble();

          final int? pId = (v['PartnerID'] is num)
              ? (v['PartnerID'] as num).toInt()
              : int.tryParse(v['PartnerID']?.toString() ?? '');
          final int? accId = (v['AccountID'] is num)
              ? (v['AccountID'] as num).toInt()
              : int.tryParse(v['AccountID']?.toString() ?? '');
          final int? cashAccId = int.tryParse(v['PaymentMethod']?.toString() ?? '');

          final String accPrefix = isAr ? 'حساب' : 'Account';
          final String partnerFallbackPrefix = isAr ? 'شريك' : 'Partner';
          final String partnerOrAcc = v['PartnerName']?.toString() ??
              v['TargetAccountName']?.toString() ??
              (isGeneral
                  ? (accId != null
                      ? (accountsMap[accId] ?? '$accPrefix #$accId')
                      : '')
                  : (pId != null
                      ? (partnersMap[pId] ?? '$partnerFallbackPrefix #$pId')
                      : ''));

          v['_resolvedTargetName'] = partnerOrAcc;
          if (isGeneral) {
            v['_resolvedCashAccountName'] =
                (cashAccId != null && accountsMap.containsKey(cashAccId))
                    ? accountsMap[cashAccId]!
                    : (v['PaymentMethod']?.toString() ??
                        (isAr ? 'الصندوق الرئيسي' : 'Main Cashbox'));
          } else {
            v['_resolvedCashAccountName'] =
                (accId != null && accountsMap.containsKey(accId))
                    ? accountsMap[accId]!
                    : (isAr
                        ? 'حساب نقدية #${accId ?? 1}'
                        : 'Cash Account #${accId ?? 1}');
          }

          final String desc = v['Description']?.toString() ?? '';
          final List<dynamic> allocs =
              (v['Allocations'] is List) ? v['Allocations'] : [];
          final String sub = [
            if (partnerOrAcc.isNotEmpty) partnerOrAcc,
            if (desc.isNotEmpty) desc,
          ].join(' - ');

          return SyncQueueItemModel(
            category: SyncCategoryType.voucher,
            indexInCategory: i,
            uniqueKey: 'voucher_${i}_${v['VoucherDate'] ?? ''}',
            title: typeTitle,
            subtitle: sub.isEmpty
                ? (isAr
                    ? 'سند محفوظ محلياً (غير معتمد)'
                    : 'Locally saved voucher (Unapproved)')
                : sub,
            amount: amount,
            date: _formatDateString(v['VoucherDate']?.toString()),
            itemsCount: allocs.length,
            rawPayload: v,
            lastError: v['_lastSyncError']?.toString(),
          );
        });

      case SyncCategoryType.wastage:
        final rawList = await getRawWastagesQueue();
        return List.generate(rawList.length, (i) {
          final w = Map<String, dynamic>.from(rawList[i]);
          final List<dynamic> details =
              (w['Details'] is List) ? w['Details'] : [];
          final double totalValue =
              ((w['TotalValue'] ?? 0) as num).toDouble();
          final String notes = w['Notes']?.toString() ?? '';
          final String whName = w['WarehouseName']?.toString().trim() ?? '';
          final String whSub = whName.isNotEmpty
              ? whName
              : (isAr
                  ? 'مستودع رقم #${w['WarehouseID'] ?? 1}'
                  : 'Warehouse #${w['WarehouseID'] ?? 1}');

          return SyncQueueItemModel(
            category: SyncCategoryType.wastage,
            indexInCategory: i,
            uniqueKey: 'wastage_${i}_${w['WastageDate'] ?? ''}',
            title: isAr
                ? 'مسودة هالك (${details.length} أصناف)'
                : 'Wastage Draft (${details.length} items)',
            subtitle: notes.isEmpty ? whSub : '$whSub | $notes',
            amount: totalValue,
            date: _formatDateString(w['WastageDate']?.toString()),
            itemsCount: details.length,
            rawPayload: w,
            lastError: w['_lastSyncError']?.toString(),
          );
        });

      case SyncCategoryType.warehouseTransfer:
        final rawList = await getRawTransfersQueue();
        return List.generate(rawList.length, (i) {
          final tr = Map<String, dynamic>.from(rawList[i]);
          final List<dynamic> details =
              (tr['Details'] is List) ? tr['Details'] : [];
          final double totalCost =
              ((tr['_totalCost'] ?? tr['TotalCost'] ?? 0) as num).toDouble();
          final String fromWh = tr['_fromWarehouseName']?.toString().trim() ??
              (isAr
                  ? 'مستودع #${tr['FromWarehouseID'] ?? 1}'
                  : 'Warehouse #${tr['FromWarehouseID'] ?? 1}');
          final String toWh = tr['_toWarehouseName']?.toString().trim() ??
              (isAr
                  ? 'مستودع #${tr['ToWarehouseID'] ?? 1}'
                  : 'Warehouse #${tr['ToWarehouseID'] ?? 1}');
          final String notes = tr['Notes']?.toString().trim() ?? '';
          final String route =
              isAr ? 'من: $fromWh ➔ إلى: $toWh' : '$fromWh -> $toWh';

          return SyncQueueItemModel(
            category: SyncCategoryType.warehouseTransfer,
            indexInCategory: i,
            uniqueKey:
                'transfer_${i}_${tr['ClientRequestId'] ?? tr['TransferDate'] ?? ''}',
            title: isAr
                ? 'تحويل مخزني (${details.length} أصناف)'
                : 'Warehouse Transfer (${details.length} items)',
            subtitle: notes.isEmpty ? route : '$route | $notes',
            amount: totalCost,
            date: _formatDateString(tr['TransferDate']?.toString()),
            itemsCount: details.length,
            rawPayload: tr,
            lastError: tr['_lastSyncError']?.toString(),
          );
        });

      case SyncCategoryType.stocktake:
        final rawList = await getRawStockTakesQueue();
        return List.generate(rawList.length, (i) {
          final st = Map<String, dynamic>.from(rawList[i]);
          final List<dynamic> details =
              (st['Details'] is List) ? st['Details'] : [];
          final double diffVal =
              ((st['TotalDifferenceValue'] ?? 0) as num).toDouble();
          final String notes = st['Notes']?.toString() ?? '';
          final String whName = st['WarehouseName']?.toString().trim() ?? '';
          final String whSub = whName.isNotEmpty
              ? whName
              : (isAr
                  ? 'مستودع رقم #${st['WarehouseID'] ?? 1}'
                  : 'Warehouse #${st['WarehouseID'] ?? 1}');

          return SyncQueueItemModel(
            category: SyncCategoryType.stocktake,
            indexInCategory: i,
            uniqueKey: 'stocktake_${i}_${st['StockTakeDate'] ?? ''}',
            title: isAr
                ? 'مسودة جرد مخزني (${details.length} أصناف)'
                : 'StockTake Draft (${details.length} items)',
            subtitle: notes.isEmpty ? whSub : '$whSub | $notes',
            amount: diffVal,
            date: _formatDateString(st['StockTakeDate']?.toString()),
            itemsCount: details.length,
            rawPayload: st,
            lastError: st['_lastSyncError']?.toString(),
          );
        });
    }
  }

  // ===========================================================================
  // 3. Offline Receipt Printing (With Prominent Unapproved / Unsynced Banner)
  // ===========================================================================

  Future<bool> printOfflineQueueItem(
    SyncQueueItemModel item,
    PrinterService printerService, {
    bool isAr = true,
  }) async {
    final raw = Map<String, dynamic>.from(item.rawPayload);
    final String itemPrefix = isAr ? 'صنف' : 'Item';
    final String unapprovedInvLabel =
        isAr ? 'غير معتمدة (لم تُزامن)' : 'Unapproved (Not Synced)';
    final String unapprovedDocLabel =
        isAr ? 'غير معتمد (لم يُزامن)' : 'Unapproved (Not Synced)';

    switch (item.category) {
      case SyncCategoryType.invoice:
        final List<dynamic> rawDetails =
            (raw['Details'] is List) ? raw['Details'] : [];
        final List<Map<String, dynamic>> formattedItems = rawDetails.map((d) {
          final m = Map<String, dynamic>.from(d as Map);
          final pid = m['ProductID'] ?? m['product_id'] ?? '';
          final pName = m['ProductName'] ??
              m['product_name'] ??
              m['name'] ??
              '$itemPrefix #$pid';
          return {
            ...m,
            'ProductName': pName,
            'product_name': pName,
            'name': pName,
            'UnitName': m['UnitName'] ?? m['unit_name'] ?? '',
            'Quantity': m['Quantity'] ?? m['quantity'] ?? 1,
            'UnitPrice': m['UnitPrice'] ?? m['Price'] ?? m['price'] ?? 0,
            'TotalPrice': m['TotalPrice'] ?? m['Total'] ?? m['total'] ?? 0,
          };
        }).toList();

        final double netAmt =
            ((raw['NetAmount'] ?? raw['TotalAmount'] ?? 0) as num).toDouble();
        final double discAmt =
            ((raw['Discount'] ?? raw['TotalDiscount'] ?? 0) as num).toDouble();
        final double paidAmt = ((raw['PaidAmount'] ?? 0) as num).toDouble();
        final double remAmt = ((raw['Remainder'] ??
                ((netAmt - paidAmt) > 0 ? (netAmt - paidAmt) : 0.0)) as num)
            .toDouble();

        final String cashCustomer = isAr ? 'عميل نقدي' : 'Cash Customer';
        final String cashLabel = isAr ? 'نقدي' : 'Cash';
        final Map<String, dynamic> printInvoice = {
          ...raw,
          'is_offline_unapproved': true,
          'id': unapprovedInvLabel,
          'InvID': unapprovedInvLabel,
          'invoice_type': raw['InvType'] ?? 'Sales',
          'InvType': raw['InvType'] ?? 'Sales',
          'partner_name': raw['_resolvedPartnerName'] ??
              raw['_partnerName'] ??
              raw['TempCustomerName'] ??
              cashCustomer,
          'PartnerName': raw['_resolvedPartnerName'] ??
              raw['_partnerName'] ??
              raw['TempCustomerName'] ??
              cashCustomer,
          'created_at': raw['InvDate'] ?? DateTime.now().toIso8601String(),
          'items': formattedItems,
          'Details': formattedItems,
          'total_amount': netAmt,
          'NetAmount': netAmt,
          'total_discount': discAmt,
          'original_total': netAmt + discAmt,
          'paid_amount': paidAmt,
          'PaidAmount': paidAmt,
          'remainder': remAmt,
          'Remainder': remAmt,
          'PaymentAccountName': raw['_resolvedPaymentAccountName'] ??
              raw['PaymentMethod'] ??
              cashLabel,
        };
        return await printerService.printReceipt(printInvoice, isReprint: true);

      case SyncCategoryType.voucher:
        final bool isGeneral = raw['IsGeneral'] == true;
        final String targetName = raw['_resolvedTargetName']?.toString() ??
            (isAr ? 'غير محدد' : 'Unspecified');
        final String cashName = raw['_resolvedCashAccountName']?.toString() ??
            (isAr ? 'الصندوق الرئيسي' : 'Main Cashbox');

        if (isGeneral) {
          final Map<String, dynamic> printGenVoucher = {
            ...raw,
            'is_offline_unapproved': true,
            'VoucherID': unapprovedDocLabel,
            'id': unapprovedDocLabel,
            'type': raw['VoucherType'] ?? 'Receipt',
            'amount': raw['TotalAmount'] ?? raw['Amount'] ?? 0.0,
            'Amount': raw['TotalAmount'] ?? raw['Amount'] ?? 0.0,
            'notes': raw['Description'] ?? '',
            'Notes': raw['Description'] ?? '',
          };
          return await printerService.printGeneralVoucher(
            printGenVoucher,
            targetName,
            cashName,
            isReprint: true,
          );
        } else {
          final List<dynamic> rawAllocs =
              (raw['Allocations'] is List) ? raw['Allocations'] : [];
          final List<Map<String, dynamic>> paidInvs = rawAllocs.map((a) {
            final m = Map<String, dynamic>.from(a as Map);
            return {
              'InvoiceID': m['InvID'] ?? m['InvoiceID'] ?? '--',
              'PaidAmount': m['AllocatedAmount'] ?? m['PaidAmount'] ?? 0.0,
            };
          }).toList();

          final Map<String, dynamic> printVoucher = {
            ...raw,
            'is_offline_unapproved': true,
            'VoucherID': unapprovedDocLabel,
            'id': unapprovedDocLabel,
            'VoucherType': raw['VoucherType'] ?? 'Receipt',
            'type': (raw['VoucherType'] == 'Payment') ? 'payment' : 'receipt',
            'PartnerName': targetName,
            'partner_name': targetName,
            'VoucherDate': item.date,
            'date': item.date,
            'Amount': raw['TotalAmount'] ?? raw['Amount'] ?? 0.0,
            'amount': raw['TotalAmount'] ?? raw['Amount'] ?? 0.0,
            'PaymentMethod': cashName,
            'payment_method': cashName,
            'Notes': raw['Description'] ?? '',
            'notes': raw['Description'] ?? '',
          };
          return await printerService.printVoucher(
            printVoucher,
            paidInvs,
            isReprint: true,
          );
        }

      case SyncCategoryType.wastage:
        final List<dynamic> rawDetails =
            (raw['Details'] is List) ? raw['Details'] : [];
        final List<Map<String, dynamic>> formattedItems = rawDetails.map((d) {
          final m = Map<String, dynamic>.from(d as Map);
          final pid = m['ProductID'] ?? '';
          final pName = m['ProductName'] ??
              m['product_name'] ??
              m['name'] ??
              '$itemPrefix #$pid';
          final double qty = ((m['Quantity'] ?? 0) as num).toDouble();
          final double costPrice = ((m['CostPrice'] ?? 0) as num).toDouble();
          return {
            ...m,
            'ProductName': pName,
            'product_name': pName,
            'name': pName,
            'Quantity': qty,
            'CostPrice': costPrice,
            'TotalCost':
                ((m['TotalCost'] ?? (qty * costPrice)) as num).toDouble(),
            'UnitName': m['UnitName'] ?? '',
          };
        }).toList();

        final Map<String, dynamic> printWastage = {
          ...raw,
          'is_offline_unapproved': true,
          'WastageID': unapprovedDocLabel,
          'id': unapprovedDocLabel,
          'TotalValue': raw['TotalValue'] ?? item.amount,
          'Reason': raw['Notes'] ??
              (isAr ? 'إتلاف محفوظ محلياً' : 'Locally saved wastage'),
          'Date': item.date,
          'date': item.date,
          'items': formattedItems,
          'details': formattedItems,
        };
        return await printerService.printWastageReceipt(
          printWastage,
          isReprint: true,
        );

      case SyncCategoryType.warehouseTransfer:
        final List<dynamic> rawDetails =
            (raw['Details'] is List) ? raw['Details'] : [];
        final List<Map<String, dynamic>> formattedItems = rawDetails.map((d) {
          final m = Map<String, dynamic>.from(d as Map);
          final pid = m['ProductID'] ?? '';
          final pName = m['ProductName'] ??
              m['product_name'] ??
              m['name'] ??
              '$itemPrefix #$pid';
          final double qty = ((m['Quantity'] ?? 0) as num).toDouble();
          final double unitCost = ((m['UnitCost'] ?? 0) as num).toDouble();
          return {
            ...m,
            'ProductName': pName,
            'Barcode': m['Barcode'] ?? '',
            'UnitName': m['UnitName'] ?? '',
            'Quantity': qty,
            'UnitCost': unitCost,
            'TotalCost':
                ((m['TotalCost'] ?? (qty * unitCost)) as num).toDouble(),
          };
        }).toList();

        final Map<String, dynamic> printTransfer = {
          'TransferID': 0,
          'TransferNumber': unapprovedDocLabel,
          'TransferDate': raw['TransferDate'] ?? item.date,
          'FromWarehouseName': raw['_fromWarehouseName'] ??
              '${isAr ? 'مستودع' : 'Warehouse'} #${raw['FromWarehouseID'] ?? 1}',
          'ToWarehouseName': raw['_toWarehouseName'] ??
              '${isAr ? 'مستودع' : 'Warehouse'} #${raw['ToWarehouseID'] ?? 1}',
          'IsPosted': false,
          'Notes': raw['Notes'] ?? '',
          'TotalQty': raw['_totalQty'] ??
              formattedItems.fold<double>(
                  0.0, (s, e) => s + ((e['Quantity'] ?? 0) as num).toDouble()),
          'TotalCost': item.amount,
          'Details': formattedItems,
          'is_offline_unapproved': true,
        };
        return await printerService.printWarehouseTransfer(printTransfer);

      case SyncCategoryType.stocktake:
        final List<dynamic> rawDetails =
            (raw['Details'] is List) ? raw['Details'] : [];
        final List<Map<String, dynamic>> formattedItems = rawDetails.map((d) {
          final m = Map<String, dynamic>.from(d as Map);
          final pid = m['ProductID'] ?? '';
          final pName = m['ProductName'] ??
              m['product_name'] ??
              m['name'] ??
              '$itemPrefix #$pid';
          final double sysQty =
              (m['SystemQuantity'] as num?)?.toDouble() ?? 0.0;
          final double actQty =
              (m['ActualQuantity'] ?? m['CountedQty'] as num?)?.toDouble() ??
                  0.0;
          final double diffQty =
              (m['DifferenceQuantity'] as num?)?.toDouble() ??
                  (actQty - sysQty);
          final double costPrice =
              (m['CostPrice'] as num?)?.toDouble() ?? 0.0;
          final double diffVal =
              (m['DifferenceValue'] as num?)?.toDouble() ??
                  (diffQty * costPrice);
          return {
            ...m,
            'ProductName': pName,
            'product_name': pName,
            'name': pName,
            'SystemQuantity': sysQty,
            'ActualQuantity': actQty,
            'CountedQty': actQty,
            'counted': actQty,
            'DifferenceQuantity': diffQty,
            'DifferenceValue': diffVal,
            'UnitName': m['UnitName'] ?? '',
          };
        }).toList();

        final Map<String, dynamic> printStockTake = {
          ...raw,
          'is_offline_unapproved': true,
          'StockTakeID': unapprovedDocLabel,
          'id': unapprovedDocLabel,
          'Date': item.date,
          'date': item.date,
          'items': formattedItems,
          'details': formattedItems,
        };
        return await printerService.printStockTakeReceipt(
          printStockTake,
          isReprint: true,
        );
    }
  }

  // ===========================================================================
  // 4. Core Sync Execution (Single Item & Batch Helper)
  // ===========================================================================

  static bool isNetworkException(Object e) {
    if (e is DioException) {
      return e.type == DioExceptionType.connectionError ||
          e.type == DioExceptionType.connectionTimeout ||
          e.type == DioExceptionType.sendTimeout ||
          e.type == DioExceptionType.receiveTimeout;
    }
    return false;
  }

  bool isNetworkConnectionError(Object e) => isNetworkException(e);

  String extractReadableError(Object e, {bool isAr = true}) {
    if (e is DioException) {
      if (isNetworkConnectionError(e)) {
        return isAr
            ? 'تعذر الاتصال بالخادم (تحقق من الاتصال بالإنترنت)'
            : 'Unable to reach the server (check internet connection)';
      }
      final data = e.response?.data;
      if (data is Map && data['detail'] != null) {
        return data['detail'].toString();
      }
      if (data != null && data.toString().isNotEmpty) {
        return data.toString();
      }
      return isAr
          ? 'خطأ من الخادم (${e.response?.statusCode ?? e.message})'
          : 'Server error (${e.response?.statusCode ?? e.message})';
    }
    return e.toString();
  }

  /// إرسال عملية واحدة للخادم دون حذفها تلقائياً من القائمة (يتم الحذف في الدالة المستدعية)
  Future<SyncItemResultModel> executeApiForItem(SyncQueueItemModel item,
      {bool isAr = true}) async {
    final String unexpectedRespPrefix =
        isAr ? 'استجابة غير متوقعة' : 'Unexpected response';
    try {
      switch (item.category) {
        case SyncCategoryType.invoice:
          final cleanPayload = Map<String, dynamic>.from(item.rawPayload);
          cleanPayload.remove('_lastSyncError');
          cleanPayload.remove('_partnerName');
          cleanPayload.remove('_resolvedPartnerName');
          cleanPayload.remove('_resolvedPaymentAccountName');

          if (cleanPayload['Details'] is List) {
            cleanPayload['Details'] = (cleanPayload['Details'] as List).map((d) {
              final m = Map<String, dynamic>.from(d as Map);
              return {
                'ProductID': m['ProductID'],
                'UnitPrice': m['UnitPrice'],
                'Quantity': m['Quantity'],
                'TotalPrice': m['TotalPrice'],
                'CostPrice': m['CostPrice'] ?? 0.0,
              };
            }).toList();
          }

          final response = await _apiService.saveInvoice(cleanPayload);
          if (response.statusCode == 200 || response.statusCode == 201) {
            final dynamic data = response.data;
            final int? invId =
                (data is Map ? (data['InvID'] ?? data['id']) : null) as int?;
            return SyncItemResultModel(
              success: true,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              serverReferenceId: invId,
              amount: item.amount,
              date: item.date,
            );
          } else {
            return SyncItemResultModel(
              success: false,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              amount: item.amount,
              date: item.date,
              errorMessage: '$unexpectedRespPrefix (${response.statusCode})',
            );
          }

        case SyncCategoryType.voucher:
          final raw = item.rawPayload;
          final bool isGeneral = raw['IsGeneral'] == true;
          final Response response;

          if (isGeneral) {
            response = await _apiService.saveGeneralVoucher(
              voucherType: raw['VoucherType']?.toString() ?? 'Receipt',
              totalAmount: ((raw['TotalAmount'] ?? 0) as num).toDouble(),
              accountId: (raw['AccountID'] as num).toInt(),
              description: raw['Description']?.toString() ?? '',
              paymentMethod: raw['PaymentMethod']?.toString() ?? '1',
              shiftId: (raw['ShiftID'] as num?)?.toInt(),
            );
          } else {
            final List<dynamic> rawAllocs =
                (raw['Allocations'] is List) ? raw['Allocations'] : [];
            final List<Map<String, dynamic>> typedAllocs = rawAllocs
                .map((a) => Map<String, dynamic>.from(a as Map))
                .toList();

            response = await _apiService.bulkPay(
              partnerId: (raw['PartnerID'] as num).toInt(),
              voucherType: raw['VoucherType']?.toString() ?? 'Receipt',
              totalAmount: ((raw['TotalAmount'] ?? 0) as num).toDouble(),
              accountId: (raw['AccountID'] as num).toInt(),
              shiftId: (raw['ShiftID'] as num?)?.toInt() ?? 0,
              allocations: typedAllocs,
              description: raw['Description']?.toString() ?? '',
            );
          }

          if (response.statusCode == 200 || response.statusCode == 201) {
            final dynamic data = response.data;
            final int? voucherId = (data is Map
                ? (data['VoucherID'] ?? data['VoucherNo'] ?? data['id'])
                : null) as int?;
            return SyncItemResultModel(
              success: true,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              serverReferenceId: voucherId,
              amount: item.amount,
              date: item.date,
            );
          } else {
            return SyncItemResultModel(
              success: false,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              amount: item.amount,
              date: item.date,
              errorMessage: '$unexpectedRespPrefix (${response.statusCode})',
            );
          }

        case SyncCategoryType.wastage:
          final cleanPayload = Map<String, dynamic>.from(item.rawPayload);
          cleanPayload.remove('_lastSyncError');
          cleanPayload.remove('WarehouseName');
          if (cleanPayload['Details'] is List) {
            cleanPayload['Details'] = (cleanPayload['Details'] as List).map((d) {
              final m = Map<String, dynamic>.from(d as Map);
              return {
                'ProductID': m['ProductID'],
                'Quantity': m['Quantity'],
                'CostPrice': m['CostPrice'] ?? 0.0,
                'StockBefore': m['StockBefore'] ?? 0.0,
              };
            }).toList();
          }

          final response = await _apiService.saveWastage(cleanPayload);
          if (response.statusCode == 200 || response.statusCode == 201) {
            final dynamic data = response.data;
            final int? wastageId =
                (data is Map ? (data['WastageID'] ?? data['id']) : null) as int?;
            return SyncItemResultModel(
              success: true,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              serverReferenceId: wastageId,
              amount: item.amount,
              date: item.date,
            );
          } else {
            return SyncItemResultModel(
              success: false,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              amount: item.amount,
              date: item.date,
              errorMessage: '$unexpectedRespPrefix (${response.statusCode})',
            );
          }

        case SyncCategoryType.warehouseTransfer:
          final cleanPayload = Map<String, dynamic>.from(item.rawPayload);
          cleanPayload.remove('_lastSyncError');
          cleanPayload.remove('_fromWarehouseName');
          cleanPayload.remove('_toWarehouseName');
          cleanPayload.remove('_totalQty');
          cleanPayload.remove('_totalCost');
          if ((cleanPayload['DeviceName']?.toString().trim() ?? '').isEmpty) {
            cleanPayload['DeviceName'] =
                await DeviceIdentityHelper.getDeviceName();
          }
          if ((cleanPayload['ClientRequestId']?.toString().trim() ?? '').isEmpty) {
            cleanPayload['ClientRequestId'] =
                DeviceIdentityHelper.newRequestId();
          }
          if (cleanPayload['Details'] is List) {
            cleanPayload['Details'] = (cleanPayload['Details'] as List).map((d) {
              final m = Map<String, dynamic>.from(d as Map);
              return {
                'ProductID': m['ProductID'],
                'Quantity': m['Quantity'],
                'UnitCost': m['UnitCost'] ?? 0.0,
              };
            }).toList();
          }
          final int? existingTransferId = (cleanPayload['TransferID'] is num &&
                  (cleanPayload['TransferID'] as num).toInt() > 0)
              ? (cleanPayload['TransferID'] as num).toInt()
              : null;

          final response = await _apiService.saveTransfer(
            cleanPayload,
            transferId: existingTransferId,
          );
          if (response.statusCode == 200 || response.statusCode == 201) {
            final dynamic data = response.data;
            final int? transferId = (data is Map
                ? (data['TransferID'] ?? data['id'])
                : null) as int?;
            return SyncItemResultModel(
              success: true,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              serverReferenceId: transferId,
              amount: item.amount,
              date: item.date,
            );
          } else {
            return SyncItemResultModel(
              success: false,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              amount: item.amount,
              date: item.date,
              errorMessage: '$unexpectedRespPrefix (${response.statusCode})',
            );
          }

        case SyncCategoryType.stocktake:
          final cleanPayload = Map<String, dynamic>.from(item.rawPayload);
          cleanPayload.remove('_lastSyncError');
          cleanPayload.remove('WarehouseName');
          if ((cleanPayload['DeviceName']?.toString().trim() ?? '').isEmpty) {
            cleanPayload['DeviceName'] =
                await DeviceIdentityHelper.getDeviceName();
          }
          if ((cleanPayload['UserName']?.toString().trim() ?? '').isEmpty) {
            final prefs = await SharedPreferences.getInstance();
            final savedUsername = prefs.getString('username')?.trim() ?? '';
            if (savedUsername.isNotEmpty) {
              cleanPayload['UserName'] = savedUsername;
            }
          }
          if (cleanPayload['Details'] is List) {
            cleanPayload['Details'] = (cleanPayload['Details'] as List).map((d) {
              final m = Map<String, dynamic>.from(d as Map);
              return {
                'ProductID': m['ProductID'],
                'SystemQuantity': m['SystemQuantity'],
                'ActualQuantity': m['ActualQuantity'],
                'CostPrice': m['CostPrice'] ?? 0.0,
              };
            }).toList();
          }

          final response = await _apiService.saveStockTake(cleanPayload);
          if (response.statusCode == 200 || response.statusCode == 201) {
            final dynamic data = response.data;
            final int? stockTakeId = (data is Map
                ? (data['StockTakeID'] ?? data['id'])
                : null) as int?;
            return SyncItemResultModel(
              success: true,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              serverReferenceId: stockTakeId,
              amount: item.amount,
              date: item.date,
            );
          } else {
            return SyncItemResultModel(
              success: false,
              category: item.category,
              title: item.title,
              subtitle: item.subtitle,
              amount: item.amount,
              date: item.date,
              errorMessage: '$unexpectedRespPrefix (${response.statusCode})',
            );
          }
      }
    } catch (e) {
      return SyncItemResultModel(
        success: false,
        category: item.category,
        title: item.title,
        subtitle: item.subtitle,
        amount: item.amount,
        date: item.date,
        errorMessage: extractReadableError(e, isAr: isAr),
      );
    }
  }

  /// حذف عنصر محدد أو تحديث رسالة الخطأ الخاصة به في التخزين المحلي
  Future<void> removeOrUpdateItemInStorage({
    required SyncCategoryType category,
    required int index,
    required bool remove,
    String? errorToSave,
  }) async {
    switch (category) {
      case SyncCategoryType.invoice:
        final list = await getRawInvoicesQueue();
        if (index >= 0 && index < list.length) {
          if (remove) {
            list.removeAt(index);
          } else if (errorToSave != null) {
            list[index]['_lastSyncError'] = errorToSave;
          }
          await saveRawInvoicesQueue(list);
        }
        break;

      case SyncCategoryType.voucher:
        final list = await getRawVouchersQueue();
        if (index >= 0 && index < list.length) {
          if (remove) {
            list.removeAt(index);
          } else if (errorToSave != null) {
            list[index]['_lastSyncError'] = errorToSave;
          }
          await saveRawVouchersQueue(list);
        }
        break;

      case SyncCategoryType.wastage:
        final list = await getRawWastagesQueue();
        if (index >= 0 && index < list.length) {
          if (remove) {
            list.removeAt(index);
          } else if (errorToSave != null) {
            list[index]['_lastSyncError'] = errorToSave;
          }
          await saveRawWastagesQueue(list);
        }
        break;

      case SyncCategoryType.warehouseTransfer:
        final list = await getRawTransfersQueue();
        if (index >= 0 && index < list.length) {
          if (remove) {
            list.removeAt(index);
          } else if (errorToSave != null) {
            list[index]['_lastSyncError'] = errorToSave;
          }
          await saveRawTransfersQueue(list);
        }
        break;

      case SyncCategoryType.stocktake:
        final list = await getRawStockTakesQueue();
        if (index >= 0 && index < list.length) {
          if (remove) {
            list.removeAt(index);
          } else if (errorToSave != null) {
            list[index]['_lastSyncError'] = errorToSave;
          }
          await saveRawStockTakesQueue(list);
        }
        break;
    }
  }

  String _formatDateString(String? rawDate) {
    if (rawDate == null || rawDate.isEmpty) return '-';
    final parsed = DateTime.tryParse(rawDate);
    if (parsed == null) return rawDate;
    final y = parsed.year.toString();
    final m = parsed.month.toString().padLeft(2, '0');
    final d = parsed.day.toString().padLeft(2, '0');
    final hh = parsed.hour.toString().padLeft(2, '0');
    final mm = parsed.minute.toString().padLeft(2, '0');
    return '$y-$m-$d  $hh:$mm';
  }
}
