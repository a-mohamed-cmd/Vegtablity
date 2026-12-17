import 'dart:convert';
import '../providers/settings_provider.dart';
import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import '../services/api_service.dart';
import '../services/integrations/integration_service.dart';
import '../services/offline_sync_service.dart';
import '../viewmodels/sync_viewmodel.dart';
import '../services/printer_service.dart';
import '../widgets/product_entry_scanner.dart';
import '../widgets/delivery_summary_card.dart';
import '../screens/delivery_info_page.dart';
import '../core/localization/app_localizations.dart';
import '../core/utils/device_identity_helper.dart';
import '../errors/snap_message_service.dart';
import '../controls/numeric_math_box.dart';

class PartnerBillingScreen extends StatefulWidget {
  final Map<String, dynamic> partner;
  final String type; // 'Sales' or 'Purchases'
  final int quoteId;
  final List<Map<String, dynamic>> allowedItems;
  final String? tempCustomerName;
  final String? tempPhone;
  final String? tempAddress;
  final String? tempDeliveryDate;
  final String? tempDeliveryTime;
  final String? tempNotes;

  const PartnerBillingScreen({
    super.key,
    required this.partner,
    required this.type,
    required this.quoteId,
    required this.allowedItems,
    this.tempCustomerName,
    this.tempPhone,
    this.tempAddress,
    this.tempDeliveryDate,
    this.tempDeliveryTime,
    this.tempNotes,
  });

  @override
  State<PartnerBillingScreen> createState() => _PartnerBillingScreenState();
}

class _PartnerBillingScreenState extends State<PartnerBillingScreen> {
  final List<Map<String, dynamic>> _cartItems = [];
  final _searchController = TextEditingController();
  final _barcodeInputController = TextEditingController();
  final _focusNode = FocusNode();
  final _discountController = TextEditingController(text: '0.0');
  final Map<String, FocusNode> _qtyFocusNodes = {};
  bool _pruneQtyFocusScheduled = false;

  List<Map<String, dynamic>> _filteredAllowedItems = [];
  bool _isLoading = false;
  List<Map<String, dynamic>> _accounts = [];
  int? _selectedAccountId;

  final GlobalKey _deliveryCardKey = GlobalKey();
  String? _tempCustomerName;
  String? _tempPhone;
  String? _tempAddress;
  String? _tempDeliveryDate;
  String? _tempDeliveryTime;
  String? _tempNotes;
  final String _clientRequestId = DeviceIdentityHelper.newRequestId();

  @override
  void initState() {
    super.initState();
    _filteredAllowedItems = widget.allowedItems;
    _tempCustomerName = widget.tempCustomerName;
    _tempPhone = widget.tempPhone;
    _tempAddress = widget.tempAddress;
    _tempDeliveryDate = widget.tempDeliveryDate;
    _tempDeliveryTime = widget.tempDeliveryTime;
    _tempNotes = widget.tempNotes;
    _focusNode.requestFocus();
    _loadPaymentAccounts();
  }

  Future<void> _openDeliveryEditor() async {
    final result = await showDeliveryInfoPage(
      context: context,
      sourceKey: _deliveryCardKey,
      initialCustomerName: initialDeliveryPartnerValue(
          _tempCustomerName, widget.partner, 'PartnerName'),
      initialPhone:
          initialDeliveryPartnerValue(_tempPhone, widget.partner, 'Phone'),
      initialAddress:
          initialDeliveryPartnerValue(_tempAddress, widget.partner, 'Address'),
      initialDeliveryDate: _tempDeliveryDate,
      initialDeliveryTime: _tempDeliveryTime,
      initialNotes: _tempNotes,
    );
    if (result == null || !mounted) return;
    setState(() {
      _tempCustomerName = result.customerName;
      _tempPhone = result.phone;
      _tempAddress = result.address;
      _tempDeliveryDate = result.deliveryDate;
      _tempDeliveryTime = result.deliveryTime;
      _tempNotes = result.notes;
    });
    if (result.cleared) {
      SnapMessageService.showWarning(
        context,
        context.tr('pos_delivery_cleared_msg'),
      );
    }
  }

  Future<void> _loadPaymentAccounts() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final String? cachedAccJson = prefs.getString('cached_accounts');
      if (cachedAccJson != null) {
        final List<dynamic> decoded = json.decode(cachedAccJson);
        final filtered = await IntegrationPosService.filterOutGatewayAccounts(
          List<Map<String, dynamic>>.from(decoded),
        );
        if (mounted) {
          setState(() {
            _accounts = filtered;
            _updateSelectedAccountId();
          });
        }
      }

      final apiService = Provider.of<ApiService>(context, listen: false);
      final res = await apiService.getPaymentAccounts();
      if (res.statusCode == 200 && res.data is List) {
        final fetched = await IntegrationPosService.filterOutGatewayAccounts(
          List<Map<String, dynamic>>.from(res.data),
        );
        if (fetched.isNotEmpty && mounted) {
          setState(() {
            _accounts = fetched;
            _updateSelectedAccountId();
          });
          prefs.setString('cached_accounts', json.encode(fetched));
        }
      }
    } catch (_) {}
  }

  void _updateSelectedAccountId() {
    if (_accounts.isNotEmpty && _selectedAccountId == null) {
      final cashAcc = _accounts.firstWhere(
        (acc) =>
            (acc['AccountName']?.toString() ?? '').contains('صندوق') ||
            (acc['AccountName']?.toString() ?? '').contains('كاش'),
        orElse: () => _accounts.first,
      );
      _selectedAccountId = cashAcc['AccountID'];
    }
  }

  @override
  void dispose() {
    _searchController.dispose();
    _barcodeInputController.dispose();
    _focusNode.dispose();
    _discountController.dispose();
    for (final node in _qtyFocusNodes.values) {
      node.dispose();
    }
    _qtyFocusNodes.clear();
    super.dispose();
  }

  FocusNode _qtyFocusNodeFor(String scope, int productId) {
    return _qtyFocusNodes.putIfAbsent('${scope}_$productId', () => FocusNode());
  }

  void _schedulePruneQtyFocusNodes() {
    if (_pruneQtyFocusScheduled) return;
    _pruneQtyFocusScheduled = true;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _pruneQtyFocusScheduled = false;
      if (!mounted) return;
      final cartIds = _cartItems
          .map((e) => (e['ProductID'] as num?)?.toInt() ?? 0)
          .where((id) => id > 0)
          .toSet();
      for (final key in _qtyFocusNodes.keys.toList()) {
        final parts = key.split('_');
        final pid = parts.length == 2 ? int.tryParse(parts[1]) ?? 0 : 0;
        if (!cartIds.contains(pid)) {
          _qtyFocusNodes.remove(key)?.dispose();
        }
      }
    });
  }

  void _requestQtyFocus(String scope, int nextProductId) {
    final nextNode = _qtyFocusNodeFor(scope, nextProductId);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      final ctx = nextNode.context;
      if (ctx != null) {
        Scrollable.ensureVisible(
          ctx,
          duration: const Duration(milliseconds: 180),
          curve: Curves.easeOut,
          alignment: 0.35,
        );
      }
      if (nextNode.canRequestFocus) {
        nextNode.requestFocus();
      }
    });
  }

  void _focusNextCartQty(String scope, int currentIndex) {
    final int nextIndex = currentIndex + 1;
    if (nextIndex >= _cartItems.length) {
      NumericMathBox.dismissKeyboard(context);
      return;
    }
    final int nextPid =
        (_cartItems[nextIndex]['ProductID'] as num?)?.toInt() ?? 0;
    if (nextPid <= 0) {
      NumericMathBox.dismissKeyboard(context);
      return;
    }
    _requestQtyFocus(scope, nextPid);
  }

  bool _hasNextInCatalog(int currentIndex) {
    final cartIds = _cartItems
        .map((c) => (c['ProductID'] as num?)?.toInt() ?? 0)
        .toSet();
    for (int i = currentIndex + 1; i < _filteredAllowedItems.length; i++) {
      final pid =
          (_filteredAllowedItems[i]['ProductID'] as num?)?.toInt() ?? 0;
      if (pid > 0 && cartIds.contains(pid)) return true;
    }
    return false;
  }

  void _focusNextCatalogQty(int currentIndex) {
    final cartIds = _cartItems
        .map((c) => (c['ProductID'] as num?)?.toInt() ?? 0)
        .toSet();
    for (int i = currentIndex + 1; i < _filteredAllowedItems.length; i++) {
      final pid =
          (_filteredAllowedItems[i]['ProductID'] as num?)?.toInt() ?? 0;
      if (pid > 0 && cartIds.contains(pid)) {
        _requestQtyFocus('catalog', pid);
        return;
      }
    }
    NumericMathBox.dismissKeyboard(context);
  }

  double get _subtotal {
    return _cartItems.fold(0.0, (sum, item) => sum + (item['total'] ?? 0.0));
  }

  double get _discount {
    return double.tryParse(_discountController.text) ?? 0.0;
  }

  double get _netAmount {
    final net = _subtotal - _discount;
    return net < 0 ? 0.0 : net;
  }

  void _filterAllowedItems(String query) {
    if (query.trim().isEmpty) {
      setState(() {
        _filteredAllowedItems = widget.allowedItems;
      });
      return;
    }

    final lowercaseQuery = query.toLowerCase();
    setState(() {
      _filteredAllowedItems = widget.allowedItems.where((item) {
        final name = (item['ProductName'] ?? '').toString().toLowerCase();
        final barcode = (item['Barcode'] ?? '').toString().toLowerCase();
        return name.contains(lowercaseQuery) ||
            barcode.contains(lowercaseQuery);
      }).toList();
    });
  }

  void _addOrIncrementProduct(Map<String, dynamic> allowedItem) {
    final productId = allowedItem['ProductID'];
    final price =
        (allowedItem['UnitPrice'] ?? allowedItem['QuotedPrice'] ?? 0.0)
            .toDouble();
    final name = allowedItem['ProductName'] ?? context.tr('pb_unknown_item');
    final barcode = allowedItem['Barcode'] ?? '';
    final unitName = allowedItem['UnitName'] ?? context.tr('pb_item_piece');

    final existingIndex =
        _cartItems.indexWhere((item) => item['ProductID'] == productId);

    setState(() {
      if (existingIndex != -1) {
        _cartItems[existingIndex]['quantity'] += 1.0;
        _cartItems[existingIndex]['total'] = _cartItems[existingIndex]
                ['quantity'] *
            _cartItems[existingIndex]['price'];
      } else {
        _cartItems.add({
          'ProductID': productId,
          'name': name,
          'barcode': barcode,
          'price': price,
          'quantity': 1.0,
          'total': price,
          'unitName': unitName,
        });
      }
    });

    HapticFeedback.lightImpact();
  }

  void _decrementOrRemoveProduct(int productId) {
    final existingIndex =
        _cartItems.indexWhere((item) => item['ProductID'] == productId);
    if (existingIndex == -1) return;

    setState(() {
      if (_cartItems[existingIndex]['quantity'] > 1.0) {
        _cartItems[existingIndex]['quantity'] -= 1.0;
        _cartItems[existingIndex]['total'] = _cartItems[existingIndex]
                ['quantity'] *
            _cartItems[existingIndex]['price'];
      } else {
        _cartItems.removeAt(existingIndex);
      }
    });

    HapticFeedback.lightImpact();
  }

  void _updateCartQuantity(int productId, num newQty) {
    final existingIndex =
        _cartItems.indexWhere((item) => item['ProductID'] == productId);
    if (existingIndex == -1) return;

    setState(() {
      if (newQty > 0) {
        _cartItems[existingIndex]['quantity'] = newQty.toDouble();
        _cartItems[existingIndex]['total'] = _cartItems[existingIndex]
                ['quantity'] *
            _cartItems[existingIndex]['price'];
      } else {
        _cartItems.removeAt(existingIndex);
      }
    });
  }

  void _handleBarcodeScanned(String barcode) {
    final trimmedBarcode = barcode.trim();
    if (trimmedBarcode.isEmpty) return;

    // Find barcode in allowedItems
    final allowedItem = widget.allowedItems.firstWhere(
      (item) => (item['Barcode'] ?? '').toString().trim() == trimmedBarcode,
      orElse: () => {},
    );

    if (allowedItem.isNotEmpty) {
      _addOrIncrementProduct(allowedItem);
      SnapMessageService.showSuccess(
        context,
        '${context.tr('pb_item_added')}${allowedItem['ProductName']}',
      );
    } else {
      HapticFeedback.heavyImpact();
      _showBarcodeWarning(trimmedBarcode);
    }
  }

  void _showBarcodeWarning(String barcode) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: Row(
          children: [
            const Icon(Icons.warning_amber_rounded,
                color: Colors.red, size: 28),
            const SizedBox(width: 8),
            Text(context.tr('pb_alert_unapproved'),
                style: const TextStyle(fontWeight: FontWeight.bold)),
          ],
        ),
        content: Text(
          context
              .tr('pb_alert_unapproved_desc')
              .replaceAll('{barcode}', barcode),
          textAlign: TextAlign.right,
          style: const TextStyle(fontSize: 15),
        ),
        actions: [
          ElevatedButton(
            onPressed: () => Navigator.pop(context),
            style: ElevatedButton.styleFrom(
                backgroundColor: Colors.red, foregroundColor: Colors.white),
            child: Text(context.tr('pb_ok')),
          )
        ],
      ),
    );
  }

  void _openCameraScanner() {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (context) {
        return SizedBox(
          height: MediaQuery.of(context).size.height * 0.85,
          child: ProductEntryScanner(
            searchMode: widget.type.toLowerCase().contains('purchase')
                ? CatalogSearchMode.purchase
                : CatalogSearchMode.sales,
            onBarcodeSubmitted: (barcode) {
              _handleBarcodeScanned(barcode);
            },
            onProductSelected: (prod) {
              _addOrIncrementProduct(prod);
              SnapMessageService.showSuccess(
                context,
                'تمت إضافة: ${prod['ProductName'] ?? prod['name']}',
              );
            },
          ),
        );
      },
    ).then((_) {
      if (mounted) {
        _focusNode.requestFocus();
        setState(() {});
      }
    });
  }

  void _showCashPaymentDialog() {
    int? dialogSelectedAccountId = _selectedAccountId;
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (ctx) {
        return StatefulBuilder(
          builder: (context, setState) {
            return AlertDialog(
              backgroundColor: Colors.grey[900],
              title: const Text(
                'تأكيد السداد النقدي',
                style:
                    TextStyle(color: Colors.white, fontWeight: FontWeight.bold),
                textAlign: TextAlign.right,
              ),
              content: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    'المبلغ المطلوب: ${_netAmount.toStringAsFixed(3)} د.ك',
                    style: const TextStyle(
                        color: Colors.tealAccent,
                        fontSize: 16,
                        fontWeight: FontWeight.bold),
                    textAlign: TextAlign.right,
                  ),
                  const SizedBox(height: 15),
                  if (_accounts.isNotEmpty) ...[
                    const Text(
                      'طريقة الدفع / حساب السداد:',
                      style: TextStyle(color: Colors.grey, fontSize: 13),
                      textAlign: TextAlign.right,
                    ),
                    const SizedBox(height: 8),
                    DropdownButtonFormField<int>(
                      isExpanded: true,
                      dropdownColor: Colors.grey[850],
                      value: dialogSelectedAccountId,
                      decoration: const InputDecoration(
                        contentPadding:
                            EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                        border: OutlineInputBorder(),
                        fillColor: Colors.white,
                        filled: true,
                      ),
                      items: _accounts.map((acc) {
                        return DropdownMenuItem<int>(
                          value: acc['AccountID'],
                          child: Text(
                            acc['AccountName']?.toString() ?? '',
                            style: const TextStyle(
                                color: Colors.black, fontSize: 14),
                          ),
                        );
                      }).toList(),
                      onChanged: (val) {
                        setState(() {
                          dialogSelectedAccountId = val;
                        });
                      },
                    ),
                  ],
                ],
              ),
              actions: [
                TextButton(
                  onPressed: () => Navigator.pop(ctx),
                  child:
                      const Text('إلغاء', style: TextStyle(color: Colors.red)),
                ),
                ElevatedButton(
                  style: ElevatedButton.styleFrom(backgroundColor: Colors.teal),
                  onPressed: () {
                    Navigator.pop(ctx);
                    _submitInvoice(true,
                        paymentAccountId: dialogSelectedAccountId);
                  },
                  child: const Text('تأكيد وحفظ',
                      style: TextStyle(color: Colors.white)),
                ),
              ],
            );
          },
        );
      },
    );
  }

  void _showSplitPaymentDialog() {
    if (_accounts.isEmpty) return;

    List<Map<String, dynamic>> splits = [
      {'PaymentAccountID': _accounts.first['AccountID'], 'Amount': _netAmount}
    ];

    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (ctx) {
        return StatefulBuilder(
          builder: (dialogCtx, setDialogState) {
            final double totalAmount = _netAmount;
            final double totalPaid = splits.fold(0.0,
                (sum, s) => sum + ((s['Amount'] as num?)?.toDouble() ?? 0.0));
            final double remainder =
                totalAmount > totalPaid ? totalAmount - totalPaid : 0.0;

            return AlertDialog(
              backgroundColor: Colors.grey[900],
              shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(16)),
              title: const Text(
                'تقسيم وسائل الدفع (Split Payment)',
                style:
                    TextStyle(color: Colors.white, fontWeight: FontWeight.bold),
                textAlign: TextAlign.right,
              ),
              content: SizedBox(
                width: 400,
                child: SingleChildScrollView(
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Container(
                        padding: const EdgeInsets.all(12),
                        decoration: BoxDecoration(
                          color: Colors.teal.withValues(alpha: 0.15),
                          borderRadius: BorderRadius.circular(10),
                          border: Border.all(
                              color: Colors.teal.withValues(alpha: 0.3)),
                        ),
                        child: Column(
                          children: [
                            Row(
                              mainAxisAlignment: MainAxisAlignment.spaceBetween,
                              children: [
                                Text('${totalAmount.toStringAsFixed(3)} د.ك',
                                    style: const TextStyle(
                                        color: Colors.tealAccent,
                                        fontWeight: FontWeight.bold,
                                        fontSize: 16)),
                                const Text('إجمالي الصافي:',
                                    style: TextStyle(color: Colors.white70)),
                              ],
                            ),
                            const SizedBox(height: 4),
                            Row(
                              mainAxisAlignment: MainAxisAlignment.spaceBetween,
                              children: [
                                Text('${totalPaid.toStringAsFixed(3)} د.ك',
                                    style: const TextStyle(
                                        color: Colors.greenAccent,
                                        fontWeight: FontWeight.bold,
                                        fontSize: 14)),
                                Text(context.tr('split_paid_now'),
                                    style:
                                        const TextStyle(color: Colors.white70)),
                              ],
                            ),
                            if (remainder > 0) ...[
                              const SizedBox(height: 4),
                              Row(
                                mainAxisAlignment:
                                    MainAxisAlignment.spaceBetween,
                                children: [
                                  Text('${remainder.toStringAsFixed(3)} د.ك',
                                      style: const TextStyle(
                                          color: Colors.orangeAccent,
                                          fontWeight: FontWeight.bold,
                                          fontSize: 14)),
                                  Text(context.tr('split_remainder_credit'),
                                      style: const TextStyle(
                                          color: Colors.white70)),
                                ],
                              ),
                            ],
                          ],
                        ),
                      ),
                      const SizedBox(height: 16),
                      ...splits.asMap().entries.map((entry) {
                        final index = entry.key;
                        final split = entry.value;
                        if (split['controller'] == null) {
                          final initialAmt =
                              (split['Amount'] as num?)?.toDouble() ?? 0.0;
                          split['controller'] = TextEditingController(
                              text: initialAmt > 0
                                  ? initialAmt.toStringAsFixed(3)
                                  : '');
                        }
                        final controller =
                            split['controller'] as TextEditingController;

                        return Container(
                          margin: const EdgeInsets.only(bottom: 12),
                          padding: const EdgeInsets.all(8),
                          decoration: BoxDecoration(
                            color: Colors.grey[850],
                            borderRadius: BorderRadius.circular(10),
                            border: Border.all(color: Colors.white24),
                          ),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              Row(
                                children: [
                                  if (splits.length > 1)
                                    IconButton(
                                      icon: const Icon(Icons.remove_circle,
                                          color: Colors.redAccent),
                                      onPressed: () {
                                        setDialogState(() {
                                          final removed =
                                              splits.removeAt(index);
                                          (removed['controller']
                                                  as TextEditingController?)
                                              ?.dispose();
                                        });
                                      },
                                    ),
                                  Expanded(
                                    child: DropdownButtonFormField<int>(
                                      isExpanded: true,
                                      value: split['PaymentAccountID'],
                                      dropdownColor: Colors.grey[800],
                                      style: const TextStyle(
                                          color: Colors.white,
                                          fontWeight: FontWeight.bold),
                                      decoration: InputDecoration(
                                        labelText:
                                            context.tr('split_payment_account'),
                                        labelStyle: const TextStyle(
                                            color: Colors.white54),
                                        contentPadding:
                                            const EdgeInsets.symmetric(
                                                horizontal: 10, vertical: 4),
                                        enabledBorder: const OutlineInputBorder(
                                            borderSide: BorderSide(
                                                color: Colors.white24)),
                                        focusedBorder: const OutlineInputBorder(
                                            borderSide:
                                                BorderSide(color: Colors.teal)),
                                      ),
                                      items: _accounts.map((acc) {
                                        return DropdownMenuItem<int>(
                                          value: acc['AccountID'],
                                          child: Text(acc['AccountName'] ?? '',
                                              textDirection: TextDirection.rtl),
                                        );
                                      }).toList(),
                                      onChanged: (val) {
                                        if (val != null) {
                                          setDialogState(() {
                                            split['PaymentAccountID'] = val;
                                            final matchedAcc =
                                                _accounts.firstWhere(
                                                    (a) =>
                                                        a['AccountID'] == val,
                                                    orElse: () => {});
                                            split['PaymentMethodName'] =
                                                matchedAcc['AccountName'] ?? '';
                                          });
                                        }
                                      },
                                    ),
                                  ),
                                ],
                              ),
                              const SizedBox(height: 8),
                              NumericMathBox(
                                controller: controller,
                                decimalPlaces: 3,
                                showMathToolbar: false,
                                showCalcBadge: false,
                                style: const TextStyle(
                                    color: Colors.tealAccent,
                                    fontWeight: FontWeight.bold,
                                    fontSize: 16),
                                decoration: InputDecoration(
                                  labelText: context.tr('split_amount_paid'),
                                  labelStyle:
                                      const TextStyle(color: Colors.white54),
                                  contentPadding: const EdgeInsets.symmetric(
                                      horizontal: 10, vertical: 4),
                                  enabledBorder: const OutlineInputBorder(
                                      borderSide:
                                          BorderSide(color: Colors.white24)),
                                  focusedBorder: const OutlineInputBorder(
                                      borderSide:
                                          BorderSide(color: Colors.teal)),
                                ),
                                onValueChanged: (val) {
                                  split['Amount'] = val;
                                  setDialogState(() {});
                                },
                              ),
                            ],
                          ),
                        );
                      }),
                      ElevatedButton.icon(
                        onPressed: () {
                          setDialogState(() {
                            final nextAcc = _accounts.length > splits.length
                                ? _accounts[splits.length]['AccountID']
                                : _accounts.first['AccountID'];
                            final nextName = _accounts.length > splits.length
                                ? _accounts[splits.length]['AccountName']
                                : _accounts.first['AccountName'];
                            splits.add({
                              'PaymentAccountID': nextAcc,
                              'PaymentMethodName': nextName,
                              'Amount': remainder > 0 ? remainder : 0.0
                            });
                          });
                        },
                        icon: const Icon(Icons.add_circle, size: 18),
                        label: Text(context.tr('split_add_another_method')),
                        style: ElevatedButton.styleFrom(
                          backgroundColor: Colors.teal[800],
                          foregroundColor: Colors.white,
                          padding: const EdgeInsets.symmetric(vertical: 10),
                          shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(8)),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              actions: [
                TextButton(
                  onPressed: () {
                    final controllers = splits
                        .map((s) => s['controller'] as TextEditingController?)
                        .whereType<TextEditingController>()
                        .toList();
                    Navigator.pop(ctx);
                    WidgetsBinding.instance.addPostFrameCallback((_) {
                      for (var c in controllers) {
                        try {
                          c.dispose();
                        } catch (_) {}
                      }
                    });
                  },
                  child: Text(context.tr('split_cancel'),
                      style: const TextStyle(color: Colors.white54)),
                ),
                ElevatedButton(
                  onPressed: () {
                    final validSplits = splits
                        .where((s) =>
                            ((s['Amount'] as num?)?.toDouble() ?? 0.0) > 0)
                        .map((s) => {
                              'PaymentAccountID': s['PaymentAccountID'],
                              'PaymentMethodName': s['PaymentMethodName'],
                              'Amount': (s['Amount'] as num).toDouble(),
                            })
                        .toList();

                    if (validSplits.isEmpty) {
                      SnapMessageService.showWarning(
                        context,
                        context.tr('split_valid_amounts_warn'),
                      );
                      return;
                    }

                    final controllers = splits
                        .map((s) => s['controller'] as TextEditingController?)
                        .whereType<TextEditingController>()
                        .toList();

                    Navigator.pop(ctx);

                    WidgetsBinding.instance.addPostFrameCallback((_) {
                      for (var c in controllers) {
                        try {
                          c.dispose();
                        } catch (_) {}
                      }
                    });

                    _submitInvoice(true, paymentSplits: validSplits);
                  },
                  style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.green[700],
                      foregroundColor: Colors.white),
                  child: Text(context.tr('split_confirm_and_save'),
                      style: const TextStyle(fontWeight: FontWeight.bold)),
                ),
              ],
            );
          },
        );
      },
    );
  }

  Future<void> _submitInvoice(bool isCash,
      {int? paymentAccountId,
      List<Map<String, dynamic>>? paymentSplits}) async {
    if (_isLoading) return;
    if (_cartItems.isEmpty) {
      SnapMessageService.showWarning(
        context,
        context.tr('pb_cart_empty_error'),
      );
      return;
    }

    setState(() {
      _isLoading = true;
    });

    final nav = Navigator.of(context);
    final pbSaveSuccessTpl = context.tr('pb_save_success');
    final pbSaveErrorTpl = context.tr('pb_save_error');
    final offerNotesPrefix = context.tr('pb_offer_notes');
    final bool isTempOrderMode =
        Provider.of<SettingsProvider>(context, listen: false)
            .isTempOrderDeliveryMode;

    final prefs = await SharedPreferences.getInstance();
    final warehouseId = prefs.getInt('selected_warehouse_id') ?? 1;

    final double total = _subtotal;
    final double discount = _discount;
    final double net = _netAmount;
    double paid = isCash ? net : 0.0;
    double remainder = isCash ? 0.0 : net;

    if (paymentSplits != null && paymentSplits.isNotEmpty) {
      paid = paymentSplits.fold<double>(
          0.0, (sum, s) => sum + ((s['Amount'] as num?)?.toDouble() ?? 0.0));
      remainder = net > paid ? net - paid : 0.0;
    }

    // Build details list matching InvoiceDetail schema
    final details = _cartItems.map((item) {
      return {
        'ProductID': item['ProductID'],
        'ProductName': item['name'] ?? item['ProductName'] ?? '',
        'UnitName':
            item['UnitName'] ?? item['unitName'] ?? item['unit_name'] ?? '',
        'UnitPrice': item['price'],
        'Quantity': item['quantity'],
        'TotalPrice': item['total'],
        'CostPrice':
            item['price'], // Default cost price to sale price if unknown
      };
    }).toList();

    // Build payload matching InvoiceCreate schema
    final bool canUseDelivery = widget.type == 'Sales' && isTempOrderMode;
    final String? outNotes = canUseDelivery ? _tempNotes : null;

    final payload = {
      'InvType': widget.type == 'Sales' ? 'Sales' : 'Purchase',
      'InvDate': DateTime.now().toIso8601String(),
      'PartnerID': widget.partner['PartnerID'],
      'WarehouseID': warehouseId,
      'TotalAmount': total,
      'Discount': discount,
      'NetAmount': net,
      'PaidAmount': paid,
      'Remainder': remainder,
      'Notes':
          '$offerNotesPrefix${widget.quoteId}${outNotes != null && outNotes.isNotEmpty ? " | $outNotes" : ""}',
      'IsPosted': false,
      'Details': details,
      if ((paymentAccountId ?? _selectedAccountId) != null)
        'PaymentAccountID': paymentAccountId ?? _selectedAccountId,
      if (paymentSplits != null && paymentSplits.isNotEmpty)
        'PaymentSplits': paymentSplits,
      'TempCustomerName': canUseDelivery ? _tempCustomerName : null,
      'TempPhone': canUseDelivery ? _tempPhone : null,
      'TempAddress': canUseDelivery ? _tempAddress : null,
      'TempDeliveryDate': canUseDelivery ? _tempDeliveryDate : null,
      'TempDeliveryTime': canUseDelivery ? _tempDeliveryTime : null,
      'DeviceName': await DeviceIdentityHelper.getDeviceName(),
      'ClientRequestId': _clientRequestId,
    };

    try {
      final apiService = Provider.of<ApiService>(context, listen: false);
      final printerService =
          Provider.of<PrinterService>(context, listen: false);
      final response = await apiService.savePartnerInvoice(payload);

      if (response.statusCode == 200 || response.statusCode == 201) {
        final dynamic respData = response.data;
        final dynamic rawSavedId = respData is Map
            ? (respData['InvID'] ??
                respData['id'] ??
                respData['InvoiceID'] ??
                respData['inv_id'])
            : null;
        final int newInvId = (rawSavedId is int
                ? rawSavedId
                : (rawSavedId is num
                    ? rawSavedId.toInt()
                    : int.tryParse(rawSavedId?.toString() ?? ''))) ??
            0;

        String? paymentAccountName;
        if (isCash) {
          if (_accounts.isNotEmpty) {
            final selectedId = paymentAccountId ?? _selectedAccountId;
            final selected = _accounts.firstWhere(
              (a) => a['AccountID'] == selectedId,
              orElse: () => _accounts.first,
            );
            paymentAccountName = selected['AccountName']?.toString();
          }
          if (paymentAccountName == null || paymentAccountName.trim().isEmpty) {
            paymentAccountName = 'نقداً';
          }
        }

        final printInvoiceData = {
          'InvID': newInvId,
          'id': newInvId,
          'InvoiceID': newInvId,
          'invoice_id': newInvId,
          'PartnerName': widget.partner['PartnerName'],
          'type': widget.type == 'Sales' ? 'Sales' : 'Purchase',
          'created_at': DateTime.now().toIso8601String(),
          'total_amount': net,
          'paid_amount': paid,
          'remainder': remainder,
          if (paymentSplits != null && paymentSplits.isNotEmpty)
            'PaymentSplits': paymentSplits,
          if (paymentAccountName != null && paymentAccountName.isNotEmpty)
            'PaymentAccountName': paymentAccountName,
          'temp_customer_name': canUseDelivery ? _tempCustomerName : null,
          'temp_phone': canUseDelivery ? _tempPhone : null,
          'temp_address': canUseDelivery ? _tempAddress : null,
          'temp_delivery_date': canUseDelivery ? _tempDeliveryDate : null,
          'temp_delivery_time': canUseDelivery ? _tempDeliveryTime : null,
          'items': _cartItems
              .map((c) => {
                    'name': c['name'],
                    'price': c['price'],
                    'quantity': (c['quantity'] as num).toDouble(),
                    'total': c['total'],
                    'UnitName': c['UnitName'] ??
                        c['unitName'] ??
                        c['unit_name'] ??
                        c['unit'] ??
                        '',
                  })
              .toList(),
        };

        final successMsg =
            pbSaveSuccessTpl.replaceAll('{id}', newInvId.toString());

        await printerService.printReceipt(printInvoiceData);

        if (mounted) {
          SnapMessageService.showSuccess(context, successMsg);
          nav.pop(); // Return to offers screen
        }
      } else {
        if (mounted) {
          SnapMessageService.showErrorMessage(
            context,
            pbSaveErrorTpl,
            source: 'PartnerBillingScreen.Save',
          );
        }
      }
    } catch (e) {
      if (mounted) {
        SnapMessageService.showWarning(
          context,
          'تم حفظ الفاتورة محلياً بنجاح (وضع عدم الاتصال) وسيتم مزامنتها عند توفر الإنترنت',
          details: e.toString(),
        );
        await OfflineSyncService.EnqueueOfflineInvoiceStatic({
          ...payload,
          '_partnerName': widget.partner['PartnerName']?.toString() ?? '',
        });
        if (mounted) {
          await Provider.of<SyncViewModel>(context, listen: false)
              .loadAllQueues();
          nav.pop();
        }
      }
    } finally {
      if (mounted) {
        setState(() {
          _isLoading = false;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final bool isTablet = MediaQuery.of(context).size.width > 700;
    final primaryColor =
        widget.type == 'Sales' ? Colors.blue[700]! : Colors.orange[800]!;

    return KeyboardListener(
      focusNode: _focusNode,
      autofocus: true,
      onKeyEvent: (KeyEvent event) {
        if (event is KeyDownEvent) {
          if (event.logicalKey == LogicalKeyboardKey.f12 && !_isLoading) {
            _showCashPaymentDialog();
          }
        }
      },
      child: Scaffold(
        backgroundColor: const Color(0xFFF4F7FA),
        appBar: AppBar(
          elevation: 0,
          backgroundColor: Colors.transparent,
          foregroundColor: Colors.white,
          title: Column(
            children: [
              Text(
                widget.type == 'Sales'
                    ? context.tr('pb_sales_offer_invoice')
                    : context.tr('pb_purchase_offer_invoice'),
                style:
                    const TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
              ),
              Text(
                '${context.tr('pb_partner_name')}${widget.partner['PartnerName']}',
                style: const TextStyle(
                    fontSize: 12,
                    fontWeight: FontWeight.normal,
                    color: Colors.white70),
              )
            ],
          ),
          centerTitle: true,
          flexibleSpace: Container(
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: widget.type == 'Sales'
                    ? [const Color(0xFF1D4ED8), const Color(0xFF0D9488)]
                    : [const Color(0xFFB45309), const Color(0xFFD97706)],
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
              ),
            ),
          ),
          actions: [
            Consumer<PrinterService>(
              builder: (context, printerService, child) {
                return IconButton(
                  icon: const Icon(Icons.print_rounded),
                  tooltip: 'طباعة أحدث إضافة بالنظام',
                  onPressed: () async {
                    if (printerService.lastAddedDocument == null) {
                      SnapMessageService.showWarning(
                        context,
                        'لا يوجد مستند سابق مضاف حالياً لطباعته',
                      );
                      return;
                    }
                    final success =
                        await printerService.printLastAddedDocument();
                    if (context.mounted) {
                      if (success) {
                        SnapMessageService.showSuccess(
                          context,
                          'تمت طباعة أحدث إضافة بنجاح',
                        );
                      } else {
                        SnapMessageService.showErrorMessage(
                          context,
                          'فشلت عملية طباعة أحدث إضافة',
                          source: 'PartnerBillingScreen.PrintLastDocument',
                        );
                      }
                    }
                  },
                );
              },
            ),
            IconButton(
              icon: const Icon(Icons.qr_code_scanner_rounded, size: 26),
              tooltip: context.tr('pb_scan_tooltip'),
              onPressed: _openCameraScanner,
            )
          ],
        ),
        body: Directionality(
          textDirection: TextDirection.rtl,
          child: _isLoading
              ? Center(
                  child: CircularProgressIndicator(
                      color: widget.type == 'Sales'
                          ? const Color(0xFF0D9488)
                          : const Color(0xFFD97706)))
              : isTablet
                  ? Row(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        // Left: Cart items list and invoice summery checkout
                        Expanded(
                          flex: 5,
                          child: _buildCartPanel(primaryColor),
                        ),
                        // Right: Allowed items catalog
                        Expanded(
                          flex: 6,
                          child: _buildCatalogPanel(primaryColor),
                        ),
                      ],
                    )
                  : CustomScrollView(
                      physics: const AlwaysScrollableScrollPhysics(),
                      slivers: [
                        SliverToBoxAdapter(
                          child: Column(
                            children: [
                              // Search bar in mobile
                              _buildSearchBar(primaryColor),
                              // Small stats
                              Container(
                                margin:
                                    const EdgeInsets.symmetric(horizontal: 12),
                                padding: const EdgeInsets.symmetric(
                                    horizontal: 14, vertical: 10),
                                decoration: BoxDecoration(
                                  color: Colors.white,
                                  borderRadius: BorderRadius.circular(14),
                                  border: Border.all(
                                      color: const Color(0xFFE2E8F0)),
                                ),
                                child: Row(
                                  mainAxisAlignment:
                                      MainAxisAlignment.spaceBetween,
                                  children: [
                                    Text(
                                        '${context.tr('pb_items_in_cart')}${_cartItems.length}',
                                        style: const TextStyle(
                                            color: Color(0xFF0F172A),
                                            fontWeight: FontWeight.bold)),
                                    Text(
                                        context
                                            .tr('pb_total_kd')
                                            .replaceAll('{total}',
                                                _subtotal.toStringAsFixed(3)),
                                        style: TextStyle(
                                            color: widget.type == 'Sales'
                                                ? const Color(0xFF059669)
                                                : const Color(0xFFB45309),
                                            fontWeight: FontWeight.bold)),
                                  ],
                                ),
                              ),
                              const SizedBox(height: 6),
                              if (widget.type == 'Sales' &&
                                  context
                                      .watch<SettingsProvider>()
                                      .isTempOrderDeliveryMode)
                                DeliverySummaryCard(
                                  cardKey: _deliveryCardKey,
                                  customerName: _tempCustomerName,
                                  phone: _tempPhone,
                                  address: _tempAddress,
                                  deliveryDate: _tempDeliveryDate,
                                  deliveryTime: _tempDeliveryTime,
                                  onTap: _openDeliveryEditor,
                                ),
                            ],
                          ),
                        ),
                        // Allowed Items List (Full-Page Scrollable)
                        ..._buildMobileCatalogSlivers(),
                        // Checkout bar inside full-page scroll
                        SliverToBoxAdapter(
                          child: _buildMobileCheckoutBar(primaryColor),
                        ),
                      ],
                    ),
        ),
      ),
    );
  }

  // === UI Panels for Tablet Layout ===

  Widget _buildSearchBar(Color primaryColor) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(12, 12, 12, 8),
      child: Row(
        children: [
          Expanded(
            child: TextField(
              controller: _searchController,
              onChanged: _filterAllowedItems,
              style: const TextStyle(color: Color(0xFF0F172A)),
              decoration: InputDecoration(
                hintText: context.tr('pb_search_hint'),
                hintStyle: const TextStyle(color: Color(0xFF94A3B8)),
                prefixIcon: Icon(Icons.search_rounded, color: primaryColor),
                filled: true,
                fillColor: Colors.white,
                border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(14),
                    borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                enabledBorder: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(14),
                    borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                focusedBorder: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(14),
                    borderSide: BorderSide(color: primaryColor, width: 1.5)),
                contentPadding:
                    const EdgeInsets.symmetric(vertical: 10, horizontal: 12),
              ),
            ),
          ),
          const SizedBox(width: 8),
          // Quick Barcode Manual Field
          SizedBox(
            width: 155,
            child: TextField(
              controller: _barcodeInputController,
              style: const TextStyle(color: Color(0xFF0F172A)),
              decoration: InputDecoration(
                hintText: context.tr('pb_barcode_hint'),
                hintStyle: const TextStyle(color: Color(0xFF94A3B8)),
                filled: true,
                fillColor: Colors.white,
                border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(14),
                    borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                enabledBorder: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(14),
                    borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                focusedBorder: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(14),
                    borderSide: BorderSide(color: primaryColor, width: 1.5)),
                contentPadding:
                    const EdgeInsets.symmetric(vertical: 10, horizontal: 12),
              ),
              onSubmitted: (val) {
                _handleBarcodeScanned(val);
                _barcodeInputController.clear();
              },
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildCatalogPanel(Color primaryColor) {
    return Container(
      color: const Color(0xFFF4F7FA),
      padding: const EdgeInsets.all(12),
      child: CustomScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        slivers: [
          SliverToBoxAdapter(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                _buildSearchBar(primaryColor),
                const SizedBox(height: 6),
                Text(
                  context.tr('pb_approved_items_title'),
                  style: const TextStyle(
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF475569),
                      fontSize: 13),
                ),
                const SizedBox(height: 8),
              ],
            ),
          ),
          SliverGrid(
            gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 3,
              crossAxisSpacing: 10,
              mainAxisSpacing: 10,
              childAspectRatio: 1.08,
            ),
            delegate: SliverChildBuilderDelegate(
              (context, index) {
                final item = _filteredAllowedItems[index];
                final price = (item['UnitPrice'] ?? item['QuotedPrice'] ?? 0.0)
                    .toDouble();
                final name = item['ProductName'] ?? 'صنف غير معروف';
                final barcode = item['Barcode'] ?? context.tr('pb_no_barcode');
                final unitName =
                    item['UnitName'] ?? context.tr('pb_item_piece');

                return Material(
                  color: Colors.white,
                  borderRadius: BorderRadius.circular(16),
                  child: InkWell(
                    onTap: () => _addOrIncrementProduct(item),
                    borderRadius: BorderRadius.circular(16),
                    child: Container(
                      padding: const EdgeInsets.all(10.0),
                      decoration: BoxDecoration(
                        borderRadius: BorderRadius.circular(16),
                        border: Border.all(color: const Color(0xFFE2E8F0)),
                        boxShadow: [
                          BoxShadow(
                            color:
                                const Color(0xFF0F172A).withValues(alpha: 0.04),
                            blurRadius: 8,
                            offset: const Offset(0, 3),
                          ),
                        ],
                      ),
                      child: Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Container(
                            padding: const EdgeInsets.all(8),
                            decoration: BoxDecoration(
                              color: primaryColor.withValues(alpha: 0.1),
                              borderRadius: BorderRadius.circular(12),
                            ),
                            child: Icon(Icons.shopping_bag_outlined,
                                color: primaryColor, size: 24),
                          ),
                          const SizedBox(height: 8),
                          Text(
                            name,
                            style: const TextStyle(
                                color: Color(0xFF0F172A),
                                fontWeight: FontWeight.bold,
                                fontSize: 13),
                            textAlign: TextAlign.center,
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                          ),
                          const SizedBox(height: 4),
                          Text(
                            '${price.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol} / $unitName',
                            style: const TextStyle(
                                color: Color(0xFF059669),
                                fontWeight: FontWeight.bold,
                                fontSize: 12),
                          ),
                          const SizedBox(height: 2),
                          Text(
                            barcode,
                            style: const TextStyle(
                                color: Color(0xFF94A3B8), fontSize: 10),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                          )
                        ],
                      ),
                    ),
                  ),
                );
              },
              childCount: _filteredAllowedItems.length,
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildCartPanel(Color primaryColor) {
    return Container(
      decoration: const BoxDecoration(
        color: Colors.white,
        border: Border(left: BorderSide(color: Color(0xFFE2E8F0))),
      ),
      child: CustomScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        slivers: [
          SliverToBoxAdapter(
            child: Column(
              children: [
                Container(
                  padding: const EdgeInsets.all(14),
                  decoration: BoxDecoration(
                    color: primaryColor.withValues(alpha: 0.06),
                    border: const Border(
                        bottom: BorderSide(color: Color(0xFFE2E8F0))),
                  ),
                  child: Row(
                    children: [
                      Icon(Icons.shopping_cart_rounded, color: primaryColor),
                      const SizedBox(width: 8),
                      Text(context.tr('pb_cart_title'),
                          style: const TextStyle(
                              color: Color(0xFF0F172A),
                              fontWeight: FontWeight.bold,
                              fontSize: 16)),
                    ],
                  ),
                ),
                if (widget.type == 'Sales' &&
                    context.watch<SettingsProvider>().isTempOrderDeliveryMode)
                  DeliverySummaryCard(
                    cardKey: _deliveryCardKey,
                    customerName: _tempCustomerName,
                    phone: _tempPhone,
                    address: _tempAddress,
                    deliveryDate: _tempDeliveryDate,
                    deliveryTime: _tempDeliveryTime,
                    onTap: _openDeliveryEditor,
                    padding: const EdgeInsets.fromLTRB(12, 8, 12, 0),
                  ),
              ],
            ),
          ),
          if (_cartItems.isEmpty)
            SliverToBoxAdapter(
              child: Padding(
                padding: const EdgeInsets.symmetric(vertical: 36),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    const Icon(Icons.remove_shopping_cart_outlined,
                        size: 48, color: Color(0xFFCBD5E1)),
                    const SizedBox(height: 8),
                    Text(context.tr('pb_cart_empty'),
                        style: const TextStyle(color: Color(0xFF64748B)),
                        textAlign: TextAlign.center),
                  ],
                ),
              ),
            )
          else
            SliverPadding(
              padding: const EdgeInsets.symmetric(vertical: 6),
              sliver: SliverList.separated(
                itemCount: _cartItems.length,
                separatorBuilder: (_, __) =>
                    const Divider(height: 1, color: Color(0xFFF1F5F9)),
                itemBuilder: (context, index) {
                  final item = _cartItems[index];
                  final int pid = (item['ProductID'] as num?)?.toInt() ?? 0;
                  return ListTile(
                    key: ValueKey('pb_cart_row_$pid'),
                    title: Text(item['name'],
                        style: const TextStyle(
                            color: Color(0xFF0F172A),
                            fontWeight: FontWeight.bold)),
                    subtitle: Wrap(
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        Text(
                            '${context.tr('pb_item_price')}${item['price'].toStringAsFixed(3)}${context.tr('pb_item_quantity')}',
                            style: const TextStyle(color: Color(0xFF64748B))),
                        _QuantityEditor(
                          key: ValueKey('pb_cart_qty_$pid'),
                          initialQuantity: item['quantity'],
                          focusNode:
                              pid > 0 ? _qtyFocusNodeFor('cart', pid) : null,
                          textInputAction: index < _cartItems.length - 1
                              ? TextInputAction.next
                              : TextInputAction.done,
                          onChanged: (newQty) =>
                              _updateCartQuantity(item['ProductID'], newQty),
                          onSubmitNext: () => _focusNextCartQty('cart', index),
                        ),
                      ],
                    ),
                    trailing: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(
                          '${item['total'].toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                          style: const TextStyle(
                              fontWeight: FontWeight.bold,
                              color: Color(0xFF059669),
                              fontSize: 15),
                        ),
                        const SizedBox(width: 8),
                        IconButton(
                          icon: const Icon(Icons.delete_outline_rounded,
                              color: Color(0xFFE11D48)),
                          onPressed: () {
                            _updateCartQuantity(item['ProductID'], 0);
                            _schedulePruneQtyFocusNodes();
                          },
                        ),
                      ],
                    ),
                  );
                },
              ),
            ),
          SliverToBoxAdapter(
            child: _buildCheckoutSummaryPanel(primaryColor),
          ),
        ],
      ),
    );
  }

  Widget _buildCheckoutSummaryPanel(Color primaryColor) {
    return Container(
      decoration: BoxDecoration(
        color: const Color(0xFFF8FAFC),
        border: const Border(top: BorderSide(color: Color(0xFFE2E8F0))),
      ),
      padding: const EdgeInsets.all(16.0),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(context.tr('pb_subtotal'),
                  style:
                      const TextStyle(fontSize: 14, color: Color(0xFF475569))),
              Text(
                  '${_subtotal.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                  style: const TextStyle(
                      fontSize: 15,
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF0F172A))),
            ],
          ),
          const SizedBox(height: 8),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(context.tr('pb_discount_value'),
                  style:
                      const TextStyle(fontSize: 14, color: Color(0xFF475569))),
              SizedBox(
                width: 100,
                height: 36,
                child: NumericMathBox(
                  controller: _discountController,
                  decimalPlaces: 3,
                  showMathToolbar: false,
                  showCalcBadge: false,
                  textAlign: TextAlign.center,
                  style: const TextStyle(
                      color: Color(0xFF0F172A), fontWeight: FontWeight.bold),
                  decoration: InputDecoration(
                    contentPadding: EdgeInsets.zero,
                    border: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(10),
                        borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                    enabledBorder: OutlineInputBorder(
                        borderRadius: BorderRadius.circular(10),
                        borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                    fillColor: Colors.white,
                    filled: true,
                  ),
                  onValueChanged: (_) {
                    setState(() {});
                  },
                ),
              ),
            ],
          ),
          const Divider(height: 20, color: Color(0xFFE2E8F0)),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(context.tr('pb_net_amount'),
                  style: const TextStyle(
                      fontSize: 17,
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF0F172A))),
              Text(
                  '${_netAmount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                  style: TextStyle(
                      fontSize: 22,
                      fontWeight: FontWeight.bold,
                      color: primaryColor)),
            ],
          ),
          const SizedBox(height: 16),
          // Pay Buttons
          Row(
            children: [
              Expanded(
                child: ElevatedButton.icon(
                  onPressed: _cartItems.isEmpty
                      ? null
                      : () => _showCashPaymentDialog(),
                  icon: const Icon(Icons.payment_rounded, size: 18),
                  label: Padding(
                    padding: const EdgeInsets.symmetric(vertical: 12.0),
                    child: Text(context.tr('pb_pay_cash'),
                        style: const TextStyle(
                            fontSize: 13.5, fontWeight: FontWeight.bold)),
                  ),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFF059669),
                    foregroundColor: Colors.white,
                    elevation: 0,
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12)),
                  ),
                ),
              ),
              const SizedBox(width: 8),
              Expanded(
                child: OutlinedButton.icon(
                  onPressed: _cartItems.isEmpty
                      ? null
                      : () async {
                          if (_accounts.isEmpty) {
                            await _loadPaymentAccounts();
                          }
                          if (mounted) {
                            _showSplitPaymentDialog();
                          }
                        },
                  icon: const Icon(Icons.call_split_rounded,
                      color: Color(0xFF0D9488), size: 18),
                  label: Padding(
                    padding: const EdgeInsets.symmetric(vertical: 12.0),
                    child: Text(context.tr('pos_split_payment'),
                        style: const TextStyle(
                            fontSize: 13,
                            fontWeight: FontWeight.bold,
                            color: Color(0xFF0D9488))),
                  ),
                  style: OutlinedButton.styleFrom(
                    side:
                        const BorderSide(color: Color(0xFF0D9488), width: 1.5),
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12)),
                  ),
                ),
              ),
              const SizedBox(width: 8),
              Expanded(
                child: ElevatedButton.icon(
                  onPressed:
                      _cartItems.isEmpty ? null : () => _submitInvoice(false),
                  icon: const Icon(Icons.timer_outlined, size: 18),
                  label: Padding(
                    padding: const EdgeInsets.symmetric(vertical: 12.0),
                    child: Text(context.tr('pb_pay_credit'),
                        style: const TextStyle(
                            fontSize: 13.5, fontWeight: FontWeight.bold)),
                  ),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFFD97706),
                    foregroundColor: Colors.white,
                    elevation: 0,
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12)),
                  ),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  // === UI Panels for Mobile Layout ===

  List<Widget> _buildMobileCatalogSlivers() {
    if (_filteredAllowedItems.isEmpty) {
      return [
        SliverToBoxAdapter(
          child: Padding(
            padding: const EdgeInsets.symmetric(vertical: 48),
            child: Center(
              child: Text(context.tr('pb_no_results'),
                  style: const TextStyle(color: Color(0xFF64748B))),
            ),
          ),
        ),
      ];
    }

    return [
      SliverPadding(
        padding: const EdgeInsets.fromLTRB(12, 6, 12, 16),
        sliver: SliverList.separated(
          itemCount: _filteredAllowedItems.length,
          separatorBuilder: (_, __) => const SizedBox(height: 8),
          itemBuilder: (context, index) {
            final item = _filteredAllowedItems[index];
            final price =
                (item['UnitPrice'] ?? item['QuotedPrice'] ?? 0.0).toDouble();
            final name = item['ProductName'] ?? '';
            final barcode = item['Barcode'] ?? '';
            final unitName = item['UnitName'] ?? '';

            final cartIndex =
                _cartItems.indexWhere((c) => c['ProductID'] == item['ProductID']);
            final cartQty =
                cartIndex != -1 ? _cartItems[cartIndex]['quantity'] : 0.0;

            return Container(
              decoration: BoxDecoration(
                color: cartQty > 0 ? const Color(0xFFF0FDFA) : Colors.white,
                borderRadius: BorderRadius.circular(14),
                border: Border.all(
                    color: cartQty > 0
                        ? const Color(0xFF0D9488)
                        : const Color(0xFFE2E8F0)),
                boxShadow: [
                  BoxShadow(
                    color: const Color(0xFF0F172A).withValues(alpha: 0.03),
                    blurRadius: 8,
                    offset: const Offset(0, 3),
                  ),
                ],
              ),
              child: ListTile(
                contentPadding:
                    const EdgeInsets.symmetric(horizontal: 14, vertical: 4),
                title: Text(name,
                    style: const TextStyle(
                        color: Color(0xFF0F172A),
                        fontWeight: FontWeight.bold,
                        fontSize: 15)),
                subtitle: Text(
                    '$barcode | السعر: ${price.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol} / $unitName',
                    style: const TextStyle(
                        color: Color(0xFF64748B), fontSize: 12)),
                trailing: cartQty > 0
                    ? Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          IconButton(
                            icon: const Icon(Icons.remove_circle_rounded,
                                color: Color(0xFFE11D48)),
                            onPressed: () =>
                                _decrementOrRemoveProduct(item['ProductID']),
                          ),
                          _QuantityEditor(
                            key: ValueKey('pb_cat_qty_${item['ProductID']}'),
                            initialQuantity: cartQty,
                            focusNode: _qtyFocusNodeFor('catalog',
                                (item['ProductID'] as num?)?.toInt() ?? 0),
                            textInputAction: _hasNextInCatalog(index)
                                ? TextInputAction.next
                                : TextInputAction.done,
                            onChanged: (newQty) =>
                                _updateCartQuantity(item['ProductID'], newQty),
                            onSubmitNext: () => _focusNextCatalogQty(index),
                          ),
                          IconButton(
                            icon: const Icon(Icons.add_circle_rounded,
                                color: Color(0xFF059669)),
                            onPressed: () => _addOrIncrementProduct(item),
                          ),
                        ],
                      )
                    : ElevatedButton(
                        onPressed: () => _addOrIncrementProduct(item),
                        style: ElevatedButton.styleFrom(
                          backgroundColor: const Color(0xFF0D9488),
                          foregroundColor: Colors.white,
                          elevation: 0,
                          shape: RoundedRectangleBorder(
                              borderRadius: BorderRadius.circular(10)),
                        ),
                        child: Text(context.tr('pb_add_btn'),
                            style: const TextStyle(
                                color: Colors.white,
                                fontWeight: FontWeight.bold)),
                      ),
              ),
            );
          },
        ),
      ),
    ];
  }

  Widget _buildMobileCheckoutBar(Color primaryColor) {
    return Container(
      padding: const EdgeInsets.fromLTRB(14, 12, 14, 14),
      decoration: BoxDecoration(
        color: Colors.white,
        border: const Border(top: BorderSide(color: Color(0xFFE2E8F0))),
        boxShadow: [
          BoxShadow(
            color: const Color(0xFF0F172A).withValues(alpha: 0.06),
            blurRadius: 12,
            offset: const Offset(0, -3),
          )
        ],
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(
                  'الإجمالي: ${_netAmount.toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                  style: const TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF0F172A))),
              TextButton.icon(
                icon: Icon(Icons.shopping_cart_rounded, color: primaryColor),
                label: Text(
                    context
                        .tr('pb_view_cart')
                        .replaceAll('{count}', _cartItems.length.toString()),
                    style: TextStyle(
                        color: primaryColor, fontWeight: FontWeight.bold)),
                onPressed: _showCartDetailsBottomSheet,
              )
            ],
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(
                child: OutlinedButton.icon(
                  onPressed: _cartItems.isEmpty
                      ? null
                      : () async {
                          if (_accounts.isEmpty) {
                            await _loadPaymentAccounts();
                          }
                          if (mounted) {
                            _showSplitPaymentDialog();
                          }
                        },
                  icon: const Icon(Icons.call_split_rounded,
                      color: Color(0xFF0D9488), size: 16),
                  label: Text(context.tr('pos_split_payment'),
                      style: const TextStyle(
                          fontSize: 12,
                          fontWeight: FontWeight.bold,
                          color: Color(0xFF0D9488))),
                  style: OutlinedButton.styleFrom(
                    side:
                        const BorderSide(color: Color(0xFF0D9488), width: 1.5),
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(12)),
                    padding: const EdgeInsets.symmetric(vertical: 10),
                  ),
                ),
              ),
              const SizedBox(width: 6),
              Expanded(
                child: ElevatedButton(
                  onPressed: _cartItems.isEmpty
                      ? null
                      : () => _showCashPaymentDialog(),
                  style: ElevatedButton.styleFrom(
                      backgroundColor: const Color(0xFF059669),
                      foregroundColor: Colors.white,
                      elevation: 0,
                      shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(12)),
                      padding: const EdgeInsets.symmetric(vertical: 10)),
                  child: Text(context.tr('pb_pay_cash'),
                      style: const TextStyle(
                          fontWeight: FontWeight.bold, fontSize: 12)),
                ),
              ),
              const SizedBox(width: 6),
              Expanded(
                child: ElevatedButton(
                  onPressed:
                      _cartItems.isEmpty ? null : () => _submitInvoice(false),
                  style: ElevatedButton.styleFrom(
                      backgroundColor: const Color(0xFFD97706),
                      foregroundColor: Colors.white,
                      elevation: 0,
                      shape: RoundedRectangleBorder(
                          borderRadius: BorderRadius.circular(12)),
                      padding: const EdgeInsets.symmetric(vertical: 10)),
                  child: Text(context.tr('pb_pay_credit'),
                      style: const TextStyle(
                          fontWeight: FontWeight.bold, fontSize: 12)),
                ),
              ),
            ],
          )
        ],
      ),
    );
  }

  void _showCartDetailsBottomSheet() {
    showModalBottomSheet(
      context: context,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(20))),
      builder: (context) {
        return StatefulBuilder(
          builder: (context, setSheetState) {
            return Directionality(
              textDirection: TextDirection.rtl,
              child: Container(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(context.tr('pb_current_cart'),
                        style: const TextStyle(
                            fontSize: 18, fontWeight: FontWeight.bold)),
                    const SizedBox(height: 12),
                    Expanded(
                      child: _cartItems.isEmpty
                          ? Center(
                              child: Text(context.tr('pb_empty_cart_short')))
                          : ListView.builder(
                              itemCount: _cartItems.length,
                              itemBuilder: (context, index) {
                                final item = _cartItems[index];
                                return Card(
                                  child: ListTile(
                                    title: Text(item['name'],
                                        style: const TextStyle(
                                            fontWeight: FontWeight.bold)),
                                    subtitle: Wrap(
                                      crossAxisAlignment:
                                          WrapCrossAlignment.center,
                                      children: [
                                        Text(
                                            '${context.tr('pb_item_price')}${item['price'].toStringAsFixed(3)}${context.tr('pb_item_quantity')}'),
                                        _QuantityEditor(
                                          key: ValueKey(
                                              'pb_sheet_qty_${item['ProductID']}'),
                                          initialQuantity: item['quantity'],
                                          focusNode: _qtyFocusNodeFor(
                                              'sheet',
                                              (item['ProductID'] as num?)
                                                      ?.toInt() ??
                                                  0),
                                          textInputAction:
                                              index < _cartItems.length - 1
                                                  ? TextInputAction.next
                                                  : TextInputAction.done,
                                          onChanged: (newQty) {
                                            _updateCartQuantity(
                                                item['ProductID'], newQty);
                                            setSheetState(() {});
                                            setState(() {});
                                          },
                                          onSubmitNext: () =>
                                              _focusNextCartQty('sheet', index),
                                        ),
                                      ],
                                    ),
                                    trailing: Row(
                                      mainAxisSize: MainAxisSize.min,
                                      children: [
                                        Text(
                                            '${item['total'].toStringAsFixed(3)} ${Provider.of<SettingsProvider>(context, listen: false).currencySymbol}',
                                            style: const TextStyle(
                                                fontWeight: FontWeight.bold,
                                                color: Colors.green)),
                                        IconButton(
                                          icon: const Icon(Icons.delete,
                                              color: Colors.red),
                                          onPressed: () {
                                            _updateCartQuantity(
                                                item['ProductID'], 0);
                                            setSheetState(() {});
                                            setState(() {});
                                          },
                                        ),
                                      ],
                                    ),
                                  ),
                                );
                              },
                            ),
                    ),
                    const Divider(),
                    Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        Text(context.tr('pb_discount_value'),
                            style: const TextStyle(fontSize: 16)),
                        Container(
                          width: 100,
                          height: 35,
                          child: NumericMathBox(
                            controller: _discountController,
                            decimalPlaces: 3,
                            showMathToolbar: false,
                            showCalcBadge: false,
                            textAlign: TextAlign.center,
                            decoration: const InputDecoration(
                              contentPadding: EdgeInsets.zero,
                              border: OutlineInputBorder(),
                            ),
                            onValueChanged: (_) {
                              setSheetState(() {});
                              setState(() {});
                            },
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 12),
                    Text(
                      context
                          .tr('pb_final_net')
                          .replaceAll('{total}', _netAmount.toStringAsFixed(3)),
                      style: const TextStyle(
                          fontSize: 18,
                          fontWeight: FontWeight.bold,
                          color: Colors.teal),
                    ),
                    const SizedBox(height: 8),
                  ],
                ),
              ),
            );
          },
        );
      },
    );
  }
}

class _QuantityEditor extends StatefulWidget {
  final num initialQuantity;
  final Function(num) onChanged;
  final FocusNode? focusNode;
  final TextInputAction? textInputAction;
  final VoidCallback? onSubmitNext;

  const _QuantityEditor({
    super.key,
    required this.initialQuantity,
    required this.onChanged,
    this.focusNode,
    this.textInputAction,
    this.onSubmitNext,
  });

  @override
  _QuantityEditorState createState() => _QuantityEditorState();
}

class _QuantityEditorState extends State<_QuantityEditor> {
  late TextEditingController _controller;
  FocusNode? _internalFocusNode;

  FocusNode get _effectiveFocusNode => widget.focusNode ?? _internalFocusNode!;

  @override
  void initState() {
    super.initState();
    _controller =
        TextEditingController(text: widget.initialQuantity.toString());
    if (widget.focusNode == null) {
      _internalFocusNode = FocusNode();
    }
  }

  @override
  void didUpdateWidget(covariant _QuantityEditor oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (widget.focusNode != oldWidget.focusNode) {
      if (widget.focusNode != null) {
        _internalFocusNode?.dispose();
        _internalFocusNode = null;
      } else {
        _internalFocusNode ??= FocusNode();
      }
    }
    if (!_effectiveFocusNode.hasFocus &&
        oldWidget.initialQuantity != widget.initialQuantity) {
      if (num.tryParse(_controller.text) != widget.initialQuantity) {
        _controller.text = widget.initialQuantity.toString();
      }
    }
  }

  @override
  void dispose() {
    super.dispose();
    _internalFocusNode?.dispose();
    _controller.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 60,
      height: 35,
      child: NumericMathBox(
        controller: _controller,
        focusNode: _effectiveFocusNode,
        decimalPlaces: 3,
        showMathToolbar: false,
        showCalcBadge: false,
        minValue: 0.001,
        textAlign: TextAlign.center,
        textInputAction: widget.textInputAction,
        decoration: const InputDecoration(
          contentPadding: EdgeInsets.zero,
          border: OutlineInputBorder(),
        ),
        onSubmitted: (val) {
          if (val > 0) {
            widget.onChanged(val);
          } else {
            _controller.text = widget.initialQuantity.toString();
          }
          widget.onSubmitNext?.call();
        },
        onValueChanged: (val) {
          if (val > 0) {
            widget.onChanged(val);
          }
        },
      ),
    );
  }
}
