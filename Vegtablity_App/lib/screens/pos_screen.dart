import 'dart:convert';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import 'package:dio/dio.dart';
import '../providers/pos_provider.dart';
import '../providers/shift_provider.dart';
import '../providers/settings_provider.dart';
import '../models/product_discount.dart';
import '../services/api_service.dart';
import '../services/printer_service.dart';
import '../core/localization/app_localizations.dart';
import '../core/utils/app_snackbar.dart';
import '../core/utils/integration_error_handler.dart';
import '../errors/snap_message_service.dart';
import '../widgets/catalog_scanner_picker_page.dart';
import '../widgets/product_entry_scanner.dart';
import '../widgets/knet_direct_payment_dialog.dart';
import '../widgets/delivery_summary_card.dart';
import '../screens/delivery_info_page.dart';
import '../models/integration_models.dart';
import '../services/integrations/integration_service.dart';
import 'package:url_launcher/url_launcher.dart';
import 'package:qr_flutter/qr_flutter.dart';
import 'supplier_selection_screen.dart';
import '../controls/numeric_math_box.dart';
import '../controls/save_print_action_icon.dart';

class PosScreen extends StatefulWidget {
  final String type; // 'Sales' or 'Purchase'
  final Map<String, dynamic>?
      partner; // Optional selected partner (for purchases)
  final String? tempCustomerName;
  final String? tempPhone;
  final String? tempAddress;
  final String? tempDeliveryDate;
  final String? tempDeliveryTime;
  final String? tempNotes;
  final Map<String, dynamic>? editingInvoice;
  final List<Map<String, dynamic>>? initialProducts;

  const PosScreen({
    super.key,
    required this.type,
    this.partner,
    this.tempCustomerName,
    this.tempPhone,
    this.tempAddress,
    this.tempDeliveryDate,
    this.tempDeliveryTime,
    this.tempNotes,
    this.editingInvoice,
    this.initialProducts,
  });

  @override
  State<PosScreen> createState() => _PosScreenState();
}

class _PosScreenState extends State<PosScreen> {
  final _barcodeController = TextEditingController();
  final _referenceNoController = TextEditingController();
  final Map<int, TextEditingController> _qtyControllers = {};
  final Map<int, FocusNode> _qtyFocusNodes = {};
  final Map<int, TextEditingController> _priceControllers = {};
  final Map<int, FocusNode> _priceFocusNodes = {};
  final Map<int, GlobalKey> _itemCardKeys = {};
  bool _cartPruneScheduled = false;
  List<Map<String, dynamic>> _accounts = [];
  int? _selectedAccountId;
  bool _isCash = true;
  Map<String, dynamic>? _selectedPartner;
  List<IntegrationProviderModel> _configuredGateways = [];
  bool _gatewaysChecked = false;
  bool _isSubmittingInvoice = false;
  PosProvider? _posProviderRef;

  String get _cartScope {
    if (widget.editingInvoice != null) {
      final rawId = widget.editingInvoice!['InvID'] ??
          widget.editingInvoice!['inv_id'] ??
          widget.editingInvoice!['InvoiceID'];
      return 'Edit_${widget.type}_${rawId ?? identityHashCode(this)}';
    }
    return widget.type == 'Purchase' ? 'Purchase' : 'Sales';
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _posProviderRef = Provider.of<PosProvider>(context, listen: false);
  }

  // Mutable delivery info state (populated from TempOrderScreen or editingInvoice)
  String? _tempCustomerName;
  String? _tempPhone;
  String? _tempAddress;
  String? _tempDeliveryDate;
  String? _tempDeliveryTime;
  String? _tempNotes;
  bool _deliveryCleared = false;

  // Catalog Products Caching Fields for Performance Optimization
  List<Map<String, dynamic>> _allProducts = [];

  static String? _pickNonEmpty(dynamic a, [dynamic b, dynamic c]) {
    for (final raw in [a, b, c]) {
      if (raw != null) {
        final s = raw.toString().trim();
        if (s.isNotEmpty && s.toLowerCase() != 'null') {
          return s;
        }
      }
    }
    return null;
  }

  @override
  void initState() {
    super.initState();
    _selectedPartner = widget.partner;
    if (widget.initialProducts != null && widget.initialProducts!.isNotEmpty) {
      _allProducts = List<Map<String, dynamic>>.from(widget.initialProducts!);
    }
    if (widget.editingInvoice != null) {
      final inv = widget.editingInvoice!;
      final rawPartnerId = inv['PartnerID'] ?? inv['partner_id'];
      final rawPartnerName = inv['PartnerName'] ?? inv['partner_name'];
      if (_selectedPartner == null && rawPartnerId != null) {
        _selectedPartner = {
          'PartnerID': rawPartnerId is num
              ? rawPartnerId.toInt()
              : int.tryParse(rawPartnerId.toString()) ?? 1,
          'PartnerName': rawPartnerName?.toString() ?? '',
        };
      }
      final double paid = (inv['PaidAmount'] is num)
          ? (inv['PaidAmount'] as num).toDouble()
          : double.tryParse(inv['PaidAmount']?.toString() ?? '0') ?? 0.0;
      _isCash = paid > 0;
      final rawAccId = inv['PaymentAccountID'] ?? inv['payment_account_id'];
      _selectedAccountId = rawAccId is num
          ? rawAccId.toInt()
          : int.tryParse(rawAccId?.toString() ?? '');

      _tempCustomerName = _pickNonEmpty(
        widget.tempCustomerName,
        inv['TempCustomerName'],
        inv['temp_customer_name'],
      );
      _tempPhone = _pickNonEmpty(
        widget.tempPhone,
        inv['TempPhone'],
        inv['temp_phone'],
      );
      _tempAddress = _pickNonEmpty(
        widget.tempAddress,
        inv['TempAddress'],
        inv['temp_address'],
      );
      final rawDate = _pickNonEmpty(
        widget.tempDeliveryDate,
        inv['TempDeliveryDate'],
        inv['temp_delivery_date'],
      );
      _tempDeliveryDate = rawDate?.split('T').first.trim();
      _tempDeliveryTime = _pickNonEmpty(
        widget.tempDeliveryTime,
        inv['TempDeliveryTime'],
        inv['temp_delivery_time'],
      );
      _tempNotes = _pickNonEmpty(
        widget.tempNotes,
        inv['Notes'],
        inv['notes'],
      );
      _referenceNoController.text =
          _pickNonEmpty(inv['ReferenceNo'], inv['reference_no']) ?? '';

      WidgetsBinding.instance.addPostFrameCallback((_) {
        final posProv = Provider.of<PosProvider>(context, listen: false);
        posProv.loadInvoiceIntoCart(inv, cartScope: _cartScope);
      });
    } else {
      _tempCustomerName = _pickNonEmpty(widget.tempCustomerName);
      _tempPhone = _pickNonEmpty(widget.tempPhone);
      _tempAddress = _pickNonEmpty(widget.tempAddress);
      _tempDeliveryDate =
          _pickNonEmpty(widget.tempDeliveryDate)?.split('T').first.trim();
      _tempDeliveryTime = _pickNonEmpty(widget.tempDeliveryTime);
      _tempNotes = _pickNonEmpty(widget.tempNotes);
    }
    HardwareKeyboard.instance.addHandler(_handleHardwareKey);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _fetchAndProcessProducts(); // Initial pre-fetch of catalog in background
      Provider.of<SettingsProvider>(context, listen: false).fetchSettings();
    });
    _loadPaymentAccounts();
    if (widget.type == 'Sales') {
      _loadConfiguredGateways();
    } else {
      _gatewaysChecked = true;
    }
  }

  final GlobalKey _deliveryCardKey = GlobalKey();

  bool get _hasAnyDeliveryData => hasAnyDeliveryFields(
        customerName: _tempCustomerName,
        phone: _tempPhone,
        address: _tempAddress,
        deliveryDate: _tempDeliveryDate,
        deliveryTime: _tempDeliveryTime,
      );

  Future<void> _openDeliveryEditor() async {
    final result = await showDeliveryInfoPage(
      context: context,
      sourceKey: _deliveryCardKey,
      initialCustomerName: initialDeliveryPartnerValue(
          _tempCustomerName, _selectedPartner, 'PartnerName'),
      initialPhone:
          initialDeliveryPartnerValue(_tempPhone, _selectedPartner, 'Phone'),
      initialAddress: initialDeliveryPartnerValue(
          _tempAddress, _selectedPartner, 'Address'),
      initialDeliveryDate: _tempDeliveryDate,
      initialDeliveryTime: _tempDeliveryTime,
      initialNotes: _tempNotes,
    );
    if (result == null || !mounted) return;
    FocusManager.instance.primaryFocus?.unfocus();
    setState(() {
      _tempCustomerName = result.customerName;
      _tempPhone = result.phone;
      _tempAddress = result.address;
      _tempDeliveryDate = result.deliveryDate;
      _tempDeliveryTime = result.deliveryTime;
      _tempNotes = result.notes;
      _deliveryCleared = result.cleared;
    });
    if (result.cleared) {
      SnapMessageService.showWarning(
        context,
        context.tr('pos_delivery_cleared_msg'),
      );
    }
  }

  void _clearDeliveryInfo() {
    if (!mounted) return;
    setState(() {
      _tempCustomerName = null;
      _tempPhone = null;
      _tempAddress = null;
      _tempDeliveryDate = null;
      _tempDeliveryTime = null;
      _tempNotes = null;
      _deliveryCleared = false;
    });
  }

  Widget _buildDeliverySummaryCard() {
    return DeliverySummaryCard(
      cardKey: _deliveryCardKey,
      customerName: _tempCustomerName,
      phone: _tempPhone,
      address: _tempAddress,
      deliveryDate: _tempDeliveryDate,
      deliveryTime: _tempDeliveryTime,
      onTap: _openDeliveryEditor,
    );
  }

  Future<void> _loadConfiguredGateways() async {
    if (widget.type != 'Sales') {
      _gatewaysChecked = true;
      return;
    }
    try {
      final settings = Provider.of<SettingsProvider>(context, listen: false);
      if (settings.companySettings != null &&
          !settings.hasAnyPaymentGatewayEnabled) {
        if (mounted) {
          setState(() {
            _configuredGateways = [];
            _gatewaysChecked = true;
          });
        } else {
          _gatewaysChecked = true;
        }
        return;
      }

      final summary = await IntegrationPosService().fetchProvidersSummary();
      final List<IntegrationProviderModel> providers =
          (summary['providers'] as List<IntegrationProviderModel>?) ?? [];
      if (mounted) {
        setState(() {
          _configuredGateways = providers
              .where((p) =>
                  p.isPaymentGateway &&
                  p.isEnabledInCompany &&
                  (p.isConfigured || p.isConnectionVerified))
              .toList();
          _mergeConfiguredGatewayAccountsIntoDropdown();
          _gatewaysChecked = true;
        });
      }
    } catch (_) {
      _gatewaysChecked = true;
    }
  }

  /// يضمن ظهور حسابات بوابات الدفع المضافة والمفعلة ضمن قائمة طرق السداد
  void _mergeConfiguredGatewayAccountsIntoDropdown() {
    if (widget.type != 'Sales' || _configuredGateways.isEmpty) return;
    for (final gw in _configuredGateways) {
      if (gw.linkedAccountId != null && gw.linkedAccountId! > 0) {
        final exists = _accounts.any((a) {
          final id = a['AccountID'] is int
              ? a['AccountID'] as int
              : int.tryParse(a['AccountID']?.toString() ?? '');
          return id == gw.linkedAccountId;
        });
        if (!exists) {
          _accounts.add({
            'AccountID': gw.linkedAccountId,
            'AccountName': gw.linkedAccountName.isNotEmpty
                ? gw.linkedAccountName
                : gw.providerNameAr,
            'AccountCode': gw.linkedAccountCode,
          });
        }
      }
    }
  }

  /// يطابق الحساب المختار مع البوابات المضافة والمفعلة فعلياً لدى المستخدم فقط
  IntegrationProviderModel? _matchGatewayForAccount(
      int? accId, String? accName) {
    if (widget.type != 'Sales' || _configuredGateways.isEmpty) return null;
    if (accId != null) {
      for (final g in _configuredGateways) {
        if (g.linkedAccountId != null && g.linkedAccountId == accId) {
          return g;
        }
      }
    }
    final lower = (accName ?? '').toLowerCase().trim();
    if (lower.isEmpty) return null;
    for (final g in _configuredGateways) {
      final code = g.providerCode.toLowerCase();
      final nameAr = g.providerNameAr.toLowerCase();
      final nameEn = g.providerNameEn.toLowerCase();
      final linkedName = g.linkedAccountName.toLowerCase().trim();
      if ((code.isNotEmpty && lower.contains(code)) ||
          (code == 'tap_knet' && lower.contains('tapknet')) ||
          (code == 'myfatoorah_knet' && lower.contains('myfatoorahknet')) ||
          (code == 'myfatoorah' && lower.contains('my fatoorah')) ||
          (code == 'upayments' &&
              (lower.contains('u payments') || lower.contains('upay'))) ||
          (nameAr.isNotEmpty && lower.contains(nameAr)) ||
          (nameEn.isNotEmpty && lower.contains(nameEn)) ||
          (linkedName.isNotEmpty && lower == linkedName)) {
        return g;
      }
    }
    return null;
  }

  String? _getAccountNameById(int? accId) {
    if (accId == null || _accounts.isEmpty) return null;
    for (final acc in _accounts) {
      if (acc['AccountID'] == accId) {
        return acc['AccountName']?.toString();
      }
    }
    return null;
  }

  List<Widget> _buildGatewaySelectionWidgets(double total) {
    final gw = _matchGatewayForAccount(
        _selectedAccountId, _getAccountNameById(_selectedAccountId));
    if (gw == null) return const [];

    final dynamic rawEditId = widget.editingInvoice?['InvID'] ??
        widget.editingInvoice?['inv_id'] ??
        widget.editingInvoice?['InvoiceID'];
    final int? existingInvId = rawEditId is int
        ? rawEditId
        : int.tryParse(rawEditId?.toString() ?? '');

    return [
      Padding(
        padding: const EdgeInsets.only(top: 8.0),
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 220),
          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
          decoration: BoxDecoration(
            color: Colors.indigo.shade50,
            borderRadius: BorderRadius.circular(8),
            border: Border.all(color: Colors.indigo.shade200),
          ),
          child: Row(
            children: [
              Icon(Icons.link_rounded, size: 16, color: Colors.indigo.shade700),
              const SizedBox(width: 6),
              Expanded(
                child: Text(
                  '${context.tr('pos_gw_auto_link_prefix')}${Localizations.localeOf(context).languageCode == 'ar' ? gw.providerNameAr : (gw.providerNameEn.isNotEmpty ? gw.providerNameEn : gw.providerCode)}${context.tr('pos_gw_auto_link_suffix')}',
                  style: TextStyle(
                      fontSize: 11.5,
                      fontWeight: FontWeight.w600,
                      color: Colors.indigo.shade800),
                ),
              ),
            ],
          ),
        ),
      ),
      if (existingInvId != null && existingInvId > 0 && total > 0)
        Padding(
          padding: const EdgeInsets.only(top: 8.0),
          child: OutlinedButton.icon(
            onPressed: () {
              final initName = (_tempCustomerName ??
                      _selectedPartner?['PartnerName']?.toString() ??
                      '')
                  .trim();
              final initPhone = (_tempPhone ??
                      _selectedPartner?['Phone']?.toString() ??
                      _selectedPartner?['Mobile']?.toString() ??
                      '')
                  .trim();
              _showSendPaymentLinkDialog(
                invId: existingInvId,
                amount: total,
                isPaidViaGateway: true,
                preferredAccountId: _selectedAccountId,
                preferredProvider: gw,
                initialCustomerName: initName,
                initialCustomerPhone: initPhone,
              );
            },
            icon: const Icon(Icons.add_link, size: 18, color: Colors.indigo),
            label: Text(
              '${context.tr('pos_gw_send_link_prefix')}${Localizations.localeOf(context).languageCode == 'ar' ? gw.providerNameAr : (gw.providerNameEn.isNotEmpty ? gw.providerNameEn : gw.providerCode)})',
              style: const TextStyle(
                  color: Colors.indigo, fontWeight: FontWeight.bold),
            ),
            style: OutlinedButton.styleFrom(
              side: BorderSide(color: Colors.indigo.shade300),
              shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(10)),
            ),
          ),
        ),
    ];
  }

  Future<void> _fetchAndProcessProducts({bool force = false}) async {
    if (_allProducts.isNotEmpty && !force) {
      return;
    }

    try {
      final apiService = Provider.of<ApiService>(context, listen: false);
      final response = widget.type == 'Purchase'
          ? await apiService.getProductsForPurchase()
          : await apiService.getProductsForSales();
      if (response.statusCode == 200) {
        final List<dynamic> rawList = response.data ?? [];

        final List<Map<String, dynamic>> mappedList =
            rawList.map((e) => Map<String, dynamic>.from(e)).toList();

        if (!mounted) return;
        _allProducts = mappedList;
      }
    } catch (_) {}
  }

  Future<void> _loadPaymentAccounts() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final String? cachedAccJson = prefs.getString('cached_accounts');
      if (cachedAccJson != null) {
        final List<dynamic> decoded = json.decode(cachedAccJson);
        var accountsList = List<Map<String, dynamic>>.from(decoded);
        if (widget.type != 'Sales') {
          accountsList = await IntegrationPosService.filterOutGatewayAccounts(
              accountsList);
        }
        if (mounted) {
          setState(() {
            _accounts = accountsList;
            _mergeConfiguredGatewayAccountsIntoDropdown();
            _updateSelectedAccountId();
          });
        }
      }

      final apiService = Provider.of<ApiService>(context, listen: false);
      final res = await apiService.getPaymentAccounts();
      if (res.statusCode == 200 && res.data is List) {
        var fetched = List<Map<String, dynamic>>.from(res.data);
        if (widget.type != 'Sales') {
          fetched =
              await IntegrationPosService.filterOutGatewayAccounts(fetched);
        }
        if (fetched.isNotEmpty && mounted) {
          setState(() {
            _accounts = fetched;
            _mergeConfiguredGatewayAccountsIntoDropdown();
            _updateSelectedAccountId();
          });
          prefs.setString('cached_accounts', json.encode(fetched));
        }
      }
    } catch (_) {}
  }

  void _updateSelectedAccountId() {
    if (_accounts.isNotEmpty) {
      if (_selectedAccountId == null) {
        final cashAcc = _accounts.firstWhere((acc) {
          final name = (acc['AccountName']?.toString() ?? '').toLowerCase();
          final code = (acc['AccountCode']?.toString() ?? '');
          return name.contains('صندوق') ||
              name.contains('كاش') ||
              name.contains('cash') ||
              name.contains('نقدا') ||
              name.contains('نقداً') ||
              code == '110101' ||
              code.startsWith('1101');
        }, orElse: () => _accounts.first);
        _selectedAccountId = cashAcc['AccountID'];
      }
    }
  }

  @override
  void dispose() {
    HardwareKeyboard.instance.removeHandler(_handleHardwareKey);
    if (widget.editingInvoice != null) {
      _posProviderRef?.disposeCartScope(_cartScope);
    }
    _barcodeController.dispose();
    _referenceNoController.dispose();
    for (final ctrl in _qtyControllers.values) {
      ctrl.dispose();
    }
    for (final node in _qtyFocusNodes.values) {
      node.dispose();
    }
    for (final ctrl in _priceControllers.values) {
      ctrl.dispose();
    }
    for (final node in _priceFocusNodes.values) {
      node.dispose();
    }
    _qtyControllers.clear();
    _qtyFocusNodes.clear();
    _priceControllers.clear();
    _priceFocusNodes.clear();
    _itemCardKeys.clear();
    super.dispose();
  }

  bool _handleHardwareKey(KeyEvent event) {
    if (!mounted || ModalRoute.of(context)?.isCurrent != true) {
      return false;
    }
    if (event is KeyDownEvent && event.logicalKey == LogicalKeyboardKey.f12) {
      final posProv = _posProviderRef;
      if (posProv != null &&
          posProv.invoiceItemsFor(_cartScope).isNotEmpty &&
          !posProv.isLoading) {
        _handlePaymentAndPrint(posProv, posProv.totalAmountFor(_cartScope));
        return true;
      }
    }
    return false;
  }

  int _cartItemKey(Map<String, dynamic> item) => identityHashCode(item);

  FocusNode _qtyFocusNodeFor(int itemKey) {
    return _qtyFocusNodes.putIfAbsent(itemKey, () => FocusNode());
  }

  FocusNode _priceFocusNodeFor(int itemKey) {
    return _priceFocusNodes.putIfAbsent(itemKey, () => FocusNode());
  }

  GlobalKey _itemCardKeyFor(int itemKey) {
    return _itemCardKeys.putIfAbsent(itemKey, () => GlobalKey());
  }

  TextEditingController _qtyControllerFor(int itemKey, double currentQty) {
    final existing = _qtyControllers[itemKey];
    if (existing != null) return existing;
    final ctrl = TextEditingController(
      text: NumericMathBox.formatValueText(currentQty, decimalPlaces: 3),
    );
    _qtyControllers[itemKey] = ctrl;
    return ctrl;
  }

  TextEditingController _priceControllerFor(int itemKey, double currentPrice) {
    final existing = _priceControllers[itemKey];
    if (existing != null) return existing;
    final ctrl = TextEditingController(
      text: currentPrice.toStringAsFixed(3),
    );
    _priceControllers[itemKey] = ctrl;
    return ctrl;
  }

  void _schedulePruneCartFocusNodes(List<Map<String, dynamic>> items) {
    if (_cartPruneScheduled) return;
    _cartPruneScheduled = true;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _cartPruneScheduled = false;
      if (!mounted) return;
      final activeKeys = items.map(_cartItemKey).toSet();
      final staleKeys = {
        ..._qtyControllers.keys.where((k) => !activeKeys.contains(k)),
        ..._qtyFocusNodes.keys.where((k) => !activeKeys.contains(k)),
        ..._priceControllers.keys.where((k) => !activeKeys.contains(k)),
        ..._priceFocusNodes.keys.where((k) => !activeKeys.contains(k)),
        ..._itemCardKeys.keys.where((k) => !activeKeys.contains(k)),
      };
      for (final k in staleKeys) {
        _qtyControllers.remove(k)?.dispose();
        _qtyFocusNodes.remove(k)?.dispose();
        _priceControllers.remove(k)?.dispose();
        _priceFocusNodes.remove(k)?.dispose();
        _itemCardKeys.remove(k);
      }
    });
  }

  void _focusNextCartQuantity(
      List<Map<String, dynamic>> items, int currentIndex) {
    final int nextIndex = currentIndex + 1;
    if (nextIndex >= items.length) {
      NumericMathBox.dismissKeyboard(context);
      return;
    }
    final int nextKey = _cartItemKey(items[nextIndex]);
    final nextNode = _qtyFocusNodeFor(nextKey);
    final nextCardKey = _itemCardKeyFor(nextKey);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      final ctx = nextCardKey.currentContext ?? nextNode.context;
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

  int? _currentPartnerId() {
    final raw = _selectedPartner?['PartnerID'];
    if (raw is int) return raw;
    if (raw is num) return raw.toInt();
    return int.tryParse(raw?.toString() ?? '');
  }

  Future<void> _addProductWithPricing(
    PosProvider posProvider,
    Map<String, dynamic> prod,
  ) async {
    final pricingMeta = await posProvider.addProductWithPolicyPricing(
      prod,
      invoiceType: widget.type,
      partnerId: _currentPartnerId(),
      cartScope: _cartScope,
    );
    if (!mounted) return;
    final String name = (prod['ProductName'] ?? prod['name'] ?? '').toString();
    final String source = (pricingMeta?['PriceSource'] ?? '').toString();
    if (widget.type == 'Purchase' && source == 'SupplierActiveQuote') {
      SnapMessageService.showSuccess(
        context,
        'تمت إضافة: $name (وفق عرض سعر المورد النشط)',
      );
    } else {
      SnapMessageService.showSuccess(
        context,
        context.tr('pos_added_to_cart').replaceAll('{name}', name),
      );
    }
  }

  void _scanBarcode() {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (context) {
        final posProvider = Provider.of<PosProvider>(context, listen: false);
        return SizedBox(
          height: MediaQuery.of(context).size.height * 0.85,
          child: ProductEntryScanner(
            searchMode: widget.type == 'Purchase'
                ? CatalogSearchMode.purchase
                : CatalogSearchMode.sales,
            onBarcodeSubmitted: (barcode) async {
              await posProvider.searchAndAddProductByBarcode(
                barcode,
                invoiceType: widget.type,
                partnerId: _currentPartnerId(),
                cartScope: _cartScope,
              );
            },
            onProductSelected: (prod) async {
              await _addProductWithPricing(posProvider, prod);
            },
          ),
        );
      },
    ).then((_) {
      if (mounted) {
        setState(() {});
      }
    });
  }

  void _showUnrecognizedPriceDialogForSheet(
      String barcode, PosProvider posProvider, VoidCallback onSuccess) {
    final priceController = TextEditingController();
    final bool isPurchase = (widget.type == 'Purchase');
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (ctx) {
        return AlertDialog(
          backgroundColor: Colors.grey[900],
          title: Text(
            context.tr('pos_unrecognized_title'),
            style: const TextStyle(
                color: Colors.white, fontWeight: FontWeight.bold),
            textAlign: TextAlign.right,
          ),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                context
                    .tr('pos_barcode_label')
                    .replaceAll('{barcode}', barcode),
                style: const TextStyle(color: Colors.grey),
                textAlign: TextAlign.right,
              ),
              const SizedBox(height: 15),
              NumericMathBox(
                controller: priceController,
                decimalPlaces: 3,
                showMathToolbar: false,
                showCalcBadge: false,
                style: const TextStyle(color: Colors.white),
                decoration: InputDecoration(
                  labelText: isPurchase
                      ? 'سعر الشراء الافتراضي'
                      : context.tr('pos_sale_price'),
                  labelStyle: const TextStyle(color: Colors.teal),
                  enabledBorder: const OutlineInputBorder(
                    borderSide: BorderSide(color: Colors.grey),
                  ),
                  focusedBorder: const OutlineInputBorder(
                    borderSide: BorderSide(color: Colors.teal),
                  ),
                ),
                textAlign: TextAlign.center,
                onSubmitted: (_) {
                  _submitUnrecognizedProductForSheet(barcode,
                      priceController.text, posProvider, ctx, onSuccess);
                },
              ),
            ],
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: Text(context.tr('pos_cancel'),
                  style: const TextStyle(color: Colors.red)),
            ),
            ElevatedButton(
              style: ElevatedButton.styleFrom(backgroundColor: Colors.teal),
              onPressed: () => _submitUnrecognizedProductForSheet(
                  barcode, priceController.text, posProvider, ctx, onSuccess),
              child: Text(context.tr('pos_save_and_add'),
                  style: const TextStyle(color: Colors.white)),
            ),
          ],
        );
      },
    );
  }

  Future<void> _submitUnrecognizedProductForSheet(
      String barcode,
      String priceText,
      PosProvider posProvider,
      BuildContext dialogContext,
      VoidCallback onSuccess) async {
    final double? price = double.tryParse(priceText);
    if (price == null || price <= 0) {
      SnapMessageService.showWarning(
        context,
        context.tr('pos_invalid_price_error'),
      );
      return;
    }
    Navigator.pop(dialogContext);

    final bool isPurchase = (widget.type == 'Purchase');
    final product = await posProvider.quickAddUnrecognizedProduct(
      barcode,
      price,
      isPurchase: isPurchase,
      cartScope: _cartScope,
    );
    if (product != null) {
      onSuccess();
    } else {
      if (mounted) {
        SnapMessageService.showErrorMessage(
          context,
          posProvider.errorMessage ?? context.tr('pos_quick_add_error'),
          source: 'PosScreen.QuickAddProduct',
        );
      }
    }
  }

  double _cartQuantityForProduct(PosProvider posProvider, int productId) {
    double total = 0.0;
    for (final item in posProvider.invoiceItemsFor(_cartScope)) {
      final int pid = (item['ProductID'] as num?)?.toInt() ?? 0;
      if (pid == productId) {
        total += (item['quantity'] as num?)?.toDouble() ?? 0.0;
      }
    }
    return total;
  }

  Future<void> _openProductCatalog(PosProvider posProvider) async {
    final bool isPurchase = widget.type == 'Purchase';
    final Color primaryColor =
        isPurchase ? const Color(0xFFB45309) : const Color(0xFF0F766E);
    final List<Color> gradientColors = isPurchase
        ? const [Color(0xFFB45309), Color(0xFFD97706)]
        : const [Color(0xFF0F766E), Color(0xFF0D9488)];

    await Navigator.of(context).push(
      MaterialPageRoute<void>(
        builder: (_) => Consumer<PosProvider>(
          builder: (ctx, livePos, _) => CatalogScannerPickerPage(
            title: isPurchase
                ? ctx.tr('cat_picker_pos_purchase_title')
                : ctx.tr('cat_picker_pos_sales_title'),
            warehouseLabel: _selectedPartner != null
                ? (_selectedPartner!['PartnerName'] ?? '').toString()
                : null,
            searchMode:
                isPurchase ? CatalogSearchMode.purchase : CatalogSearchMode.sales,
            preferSalePrice: !isPurchase,
            useWarehouseStockFilter: false,
            primaryColor: primaryColor,
            gradientColors: gradientColors,
            allowedQuickAddTypes:
                isPurchase ? const [0, 1] : const [1, 2],
            defaultQuickAddType: 1,
            cartCountLabel: ctx.tr('cat_picker_pos_cart_label'),
            returnButtonLabel: ctx.tr('cat_picker_pos_return_btn'),
            emptyListHint: ctx.tr('cat_picker_pos_empty_hint'),
            customProductLoader: () async {
              await _fetchAndProcessProducts(force: _allProducts.isEmpty);
              return List<Map<String, dynamic>>.from(_allProducts);
            },
            getQuantityInCart: (pid) => _cartQuantityForProduct(livePos, pid),
            getCartItemsCount: () => livePos.invoiceItemsFor(_cartScope).length,
            getCartSummarySubtitle: () =>
                '${ctx.tr('cat_picker_total_label')}${livePos.totalAmountFor(_cartScope).toStringAsFixed(3)} KWD',
            onProductPicked: (prod) async {
              await livePos.addProductWithPolicyPricing(
                prod,
                invoiceType: widget.type,
                partnerId: _currentPartnerId(),
                cartScope: _cartScope,
              );
              return true;
            },
            onBarcodeFallback: (code) => livePos.searchAndAddProductByBarcode(
              code,
              invoiceType: widget.type,
              partnerId: _currentPartnerId(),
              cartScope: _cartScope,
            ),
            onQuickAddSuccess: (_) => _fetchAndProcessProducts(force: true),
          ),
        ),
      ),
    );
    if (mounted) {
      setState(() {});
    }
  }

  void _addProductFromBarcode(String barcode) async {
    final String trimmedBarcode = barcode.trim();
    if (trimmedBarcode.isEmpty) return;

    final posProvider = Provider.of<PosProvider>(context, listen: false);
    final bool success = await posProvider.searchAndAddProductByBarcode(
      trimmedBarcode,
      invoiceType: widget.type,
      partnerId: _currentPartnerId(),
      cartScope: _cartScope,
    );

    if (!success) {
      _barcodeController.clear();
      if (mounted) {
        _showUnrecognizedPriceDialog(trimmedBarcode, posProvider);
      }
    } else {
      _barcodeController.clear();
    }
  }

  void _showUnrecognizedPriceDialog(String barcode, PosProvider posProvider) {
    final priceController = TextEditingController();
    final bool isPurchase = (widget.type == 'Purchase');
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (ctx) {
        return AlertDialog(
          backgroundColor: Colors.grey[900],
          title: const Text(
            'صنف جديد غير معرف',
            style: TextStyle(color: Colors.white, fontWeight: FontWeight.bold),
            textAlign: TextAlign.right,
          ),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Text(
                'رمز الباركود: $barcode',
                style: const TextStyle(color: Colors.grey),
                textAlign: TextAlign.right,
              ),
              const SizedBox(height: 15),
              NumericMathBox(
                controller: priceController,
                decimalPlaces: 3,
                showMathToolbar: false,
                showCalcBadge: false,
                style: const TextStyle(color: Colors.white),
                decoration: InputDecoration(
                  labelText: isPurchase ? 'سعر الشراء الافتراضي' : 'سعر البيع',
                  labelStyle: const TextStyle(color: Colors.teal),
                  enabledBorder: const OutlineInputBorder(
                    borderSide: BorderSide(color: Colors.grey),
                  ),
                  focusedBorder: const OutlineInputBorder(
                    borderSide: BorderSide(color: Colors.teal),
                  ),
                ),
                textAlign: TextAlign.center,
                onSubmitted: (_) {
                  // Submit on Enter key press
                  _submitUnrecognizedProduct(
                      barcode, priceController.text, posProvider, ctx);
                },
              ),
            ],
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(ctx),
              child: const Text('إلغاء', style: TextStyle(color: Colors.red)),
            ),
            ElevatedButton(
              style: ElevatedButton.styleFrom(backgroundColor: Colors.teal),
              onPressed: () => _submitUnrecognizedProduct(
                  barcode, priceController.text, posProvider, ctx),
              child: const Text('حفظ وإضافة',
                  style: TextStyle(color: Colors.white)),
            ),
          ],
        );
      },
    );
  }

  Future<void> _submitUnrecognizedProduct(String barcode, String priceText,
      PosProvider posProvider, BuildContext dialogContext) async {
    final double? price = double.tryParse(priceText);
    if (price == null || price <= 0) {
      SnapMessageService.showWarning(
        context,
        'الرجاء إدخال سعر صحيح أكبر من الصفر',
      );
      return;
    }
    Navigator.pop(dialogContext);

    final bool isPurchase = (widget.type == 'Purchase');
    final product = await posProvider.quickAddUnrecognizedProduct(
      barcode,
      price,
      isPurchase: isPurchase,
      cartScope: _cartScope,
    );
    if (product != null) {
      if (mounted) {
        SnapMessageService.showSuccess(
          context,
          'تم تسجيل الصنف وإضافته بنجاح',
        );
      }
    } else {
      if (mounted) {
        SnapMessageService.showErrorMessage(
          context,
          posProvider.errorMessage ?? 'حدث خطأ في التسجيل',
          source: 'PosScreen.QuickAddProduct',
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Consumer<PosProvider>(
      builder: (context, posProvider, _) {
        final invoiceItems = posProvider.invoiceItemsFor(_cartScope);
        final bool isTablet = MediaQuery.of(context).size.width > 600;
        final double total = posProvider.totalAmountFor(_cartScope);
        final bool canPay = invoiceItems.isNotEmpty;

        return Scaffold(
      backgroundColor: const Color(0xFFF4F7FA),
      appBar: AppBar(
          elevation: 0,
          backgroundColor: Colors.transparent,
          foregroundColor: Colors.white,
          title: Text(
              widget.editingInvoice != null
                  ? (widget.type == 'Sales'
                      ? context.tr('pos_editing_invoice_sales').replaceAll(
                          '{id}',
                          widget.editingInvoice!['InvID']?.toString() ?? '')
                      : context.tr('pos_editing_invoice_purchase').replaceAll(
                          '{id}',
                          widget.editingInvoice!['InvID']?.toString() ?? ''))
                  : (widget.type == 'Sales'
                      ? (_selectedPartner != null
                          ? context
                              .tr('pos_sales_title_with_partner')
                              .replaceAll(
                                  '{name}',
                                  _selectedPartner!['PartnerName']
                                          ?.toString() ??
                                      '')
                          : context.tr('pos_sales_title'))
                      : (_selectedPartner != null
                          ? context
                              .tr('pos_purchase_title_with_partner')
                              .replaceAll(
                                  '{name}',
                                  _selectedPartner!['PartnerName']
                                          ?.toString() ??
                                      '')
                          : context.tr('pos_purchase_title'))),
              style:
                  const TextStyle(fontWeight: FontWeight.bold, fontSize: 17)),
          flexibleSpace: Container(
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: widget.type == 'Sales'
                    ? [const Color(0xFF0F766E), const Color(0xFF0D9488)]
                    : [const Color(0xFFB45309), const Color(0xFFD97706)],
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
              ),
            ),
          ),
          actions: [
            if (canPay)
              Semantics(
                label: widget.type == 'Sales'
                    ? context.tr('pos_finish_order')
                    : context.tr('pos_save_and_print'),
                button: true,
                child: IconButton(
                  tooltip: widget.type == 'Sales'
                      ? context.tr('pos_finish_order')
                      : context.tr('pos_save_and_print'),
                  icon: SavePrintActionIcon(
                    isBusy: posProvider.isLoading || _isSubmittingInvoice,
                    badgeBgColor: widget.type == 'Sales'
                        ? const Color(0xFF0F766E)
                        : const Color(0xFFB45309),
                  ),
                  onPressed: (posProvider.isLoading || _isSubmittingInvoice)
                      ? null
                      : () => _showCheckoutBottomSheet(posProvider),
                ),
              ),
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
                          source: 'PosScreen.PrintLastDocument',
                        );
                      }
                    }
                  },
                );
              },
            ),
            IconButton(
              icon: const Icon(Icons.qr_code_scanner_rounded),
              onPressed: _scanBarcode,
            )
          ],
        ),
        body: Row(
          children: [
            // Items Area
            Expanded(
              flex: 3,
              child: Column(
                children: [
                  Padding(
                    padding: const EdgeInsets.fromLTRB(12, 12, 12, 8),
                    child: Row(
                      children: [
                        Container(
                          decoration: BoxDecoration(
                            color: widget.type == 'Sales'
                                ? const Color(0xFFF0FDFA)
                                : const Color(0xFFFFFBEB),
                            borderRadius: BorderRadius.circular(14),
                            border: Border.all(
                              color: widget.type == 'Sales'
                                  ? const Color(0xFF99F6E4)
                                  : const Color(0xFFFDE68A),
                            ),
                          ),
                          child: IconButton(
                            icon: Icon(Icons.grid_view_rounded,
                                color: widget.type == 'Sales'
                                    ? const Color(0xFF0F766E)
                                    : const Color(0xFFB45309),
                                size: 26),
                            tooltip: context.tr('pos_catalog_tooltip'),
                            onPressed: () => _openProductCatalog(posProvider),
                          ),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Container(
                            decoration: BoxDecoration(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(14),
                              boxShadow: [
                                BoxShadow(
                                  color: const Color(0xFF0F172A)
                                      .withValues(alpha: 0.04),
                                  blurRadius: 10,
                                  offset: const Offset(0, 3),
                                ),
                              ],
                            ),
                            child: TextField(
                              controller: _barcodeController,
                              textAlign: TextAlign.right,
                              style: const TextStyle(color: Color(0xFF0F172A)),
                              decoration: InputDecoration(
                                labelText: context.tr('pos_barcode_input'),
                                labelStyle:
                                    const TextStyle(color: Color(0xFF64748B)),
                                filled: true,
                                fillColor: Colors.white,
                                border: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFFE2E8F0))),
                                enabledBorder: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: const BorderSide(
                                        color: Color(0xFFE2E8F0))),
                                focusedBorder: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(14),
                                    borderSide: BorderSide(
                                        color: widget.type == 'Sales'
                                            ? const Color(0xFF0D9488)
                                            : const Color(0xFFD97706),
                                        width: 1.5)),
                                suffixIcon: Icon(Icons.search_rounded,
                                    color: widget.type == 'Sales'
                                        ? const Color(0xFF0D9488)
                                        : const Color(0xFFD97706)),
                              ),
                              onSubmitted: _addProductFromBarcode,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                  Padding(
                    padding: const EdgeInsets.fromLTRB(12, 0, 12, 8),
                    child: InkWell(
                      borderRadius: BorderRadius.circular(14),
                      onTap: () async {
                        final selected =
                            await Navigator.push<Map<String, dynamic>>(
                          context,
                          MaterialPageRoute(
                            builder: (context) => PartnerSelectionScreen(
                                type: widget.type, isSelectionOnly: true),
                          ),
                        );
                        if (selected != null) {
                          setState(() {
                            _selectedPartner = selected;
                          });
                        }
                      },
                      child: Container(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 14, vertical: 10),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(14),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                        ),
                        child: Row(
                          mainAxisAlignment: MainAxisAlignment.end,
                          children: [
                            Expanded(
                              child: Text(
                                _selectedPartner != null
                                    ? '${widget.type == 'Sales' ? context.tr('pos_customer') : context.tr('pos_supplier')}: ${_selectedPartner!['PartnerName']}'
                                    : '${widget.type == 'Sales' ? context.tr('pos_customer') : context.tr('pos_supplier')}: ${context.tr('pos_cash_general')}',
                                textAlign: TextAlign.right,
                                overflow: TextOverflow.ellipsis,
                                style: const TextStyle(
                                    color: Color(0xFF0F172A),
                                    fontWeight: FontWeight.bold,
                                    fontSize: 14),
                              ),
                            ),
                            const SizedBox(width: 10),
                            Container(
                              padding: const EdgeInsets.all(6),
                              decoration: BoxDecoration(
                                color: widget.type == 'Sales'
                                    ? const Color(0xFFF0FDFA)
                                    : const Color(0xFFFFFBEB),
                                borderRadius: BorderRadius.circular(10),
                              ),
                              child: Icon(Icons.person_search_rounded,
                                  color: widget.type == 'Sales'
                                      ? const Color(0xFF0F766E)
                                      : const Color(0xFFB45309),
                                  size: 20),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ),
                  if (widget.type == 'Purchase')
                    Padding(
                      padding: const EdgeInsets.fromLTRB(12, 0, 12, 8),
                      child: TextField(
                        controller: _referenceNoController,
                        maxLength: 50,
                        textAlign: TextAlign.right,
                        textInputAction: TextInputAction.done,
                        style: const TextStyle(
                          color: Color(0xFF0F172A),
                          fontWeight: FontWeight.w600,
                          fontSize: 13.5,
                        ),
                        decoration: InputDecoration(
                          hintText: context.tr('pos_supplier_ref_hint'),
                          hintStyle: const TextStyle(
                            color: Color(0xFF64748B),
                            fontSize: 13.5,
                          ),
                          counterText: '',
                          isDense: true,
                          contentPadding: const EdgeInsets.symmetric(
                            horizontal: 14,
                            vertical: 10,
                          ),
                          filled: true,
                          fillColor: Colors.white,
                          border: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(14),
                            borderSide:
                                const BorderSide(color: Color(0xFFE2E8F0)),
                          ),
                          enabledBorder: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(14),
                            borderSide:
                                const BorderSide(color: Color(0xFFE2E8F0)),
                          ),
                          focusedBorder: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(14),
                            borderSide: const BorderSide(
                              color: Color(0xFFD97706),
                              width: 1.5,
                            ),
                          ),
                          suffixIcon: const Icon(
                            Icons.receipt_long_rounded,
                            color: Color(0xFFB45309),
                            size: 20,
                          ),
                        ),
                      ),
                    ),
                  if (widget.type == 'Sales' &&
                      context.watch<SettingsProvider>().isTempOrderDeliveryMode)
                    _buildDeliverySummaryCard(),
                  if (posProvider.isLoading)
                    LinearProgressIndicator(
                        color: widget.type == 'Sales'
                            ? const Color(0xFF0D9488)
                            : const Color(0xFFD97706)),
                  Expanded(
                    child: invoiceItems.isEmpty
                        ? Center(
                            child: Column(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                const Icon(Icons.shopping_cart_outlined,
                                    size: 56, color: Color(0xFFCBD5E1)),
                                const SizedBox(height: 10),
                                Text(context.tr('pos_empty_cart'),
                                    style: const TextStyle(
                                        fontSize: 16,
                                        color: Color(0xFF64748B))),
                              ],
                            ),
                          )
                        : ListView(
                            padding: const EdgeInsets.fromLTRB(12, 2, 12, 16),
                            children: invoiceItems.asMap().entries.map((entry) {
                              final int index = entry.key;
                              final item = entry.value;
                              final int itemKey = _cartItemKey(item);
                              final int productId =
                                  (item['ProductID'] as num?)?.toInt() ??
                                      int.tryParse(
                                          item['ProductID']?.toString() ??
                                              '') ??
                                      0;
                              final availableDiscounts = widget.type == 'Sales'
                                  ? (posProvider.activeDiscountsByProduct[
                                          productId] ??
                                      [])
                                  : <ProductDiscount>[];
                              final ProductDiscount? activeDiscount =
                                  item['appliedDiscount'] as ProductDiscount?;
                              final double currentPrice =
                                  ((item['price'] as num?) ?? 0).toDouble();
                              final double currentQty =
                                  ((item['quantity'] as num?) ?? 1).toDouble();
                              final double lineTotal =
                                  ((item['total'] as num?) ?? 0).toDouble();
                              final String itemName =
                                  (item['name'] ?? '').toString();
                              final priceCtrl = widget.type == 'Purchase'
                                  ? _priceControllerFor(itemKey, currentPrice)
                                  : null;
                              final priceFocus = widget.type == 'Purchase'
                                  ? _priceFocusNodeFor(itemKey)
                                  : null;
                              final qtyCtrl =
                                  _qtyControllerFor(itemKey, currentQty);
                              final qtyFocus = _qtyFocusNodeFor(itemKey);

                              return Container(
                                key: _itemCardKeyFor(itemKey),
                                margin: const EdgeInsets.only(bottom: 10),
                                decoration: BoxDecoration(
                                  color: Colors.white,
                                  borderRadius: BorderRadius.circular(16),
                                  border: Border.all(
                                      color: const Color(0xFFE2E8F0)),
                                  boxShadow: [
                                    BoxShadow(
                                      color: const Color(0xFF0F172A)
                                          .withValues(alpha: 0.04),
                                      blurRadius: 10,
                                      offset: const Offset(0, 3),
                                    ),
                                  ],
                                ),
                                child: Padding(
                                  padding: const EdgeInsets.symmetric(
                                      horizontal: 12, vertical: 10),
                                  child: Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.stretch,
                                    children: [
                                      // Row 1: Item Name (+ discount badge) + Line Total + Delete Button
                                      Row(
                                        crossAxisAlignment:
                                            CrossAxisAlignment.center,
                                        children: [
                                          Expanded(
                                            child: Row(
                                              children: [
                                                if (activeDiscount != null)
                                                  Container(
                                                    margin:
                                                        const EdgeInsets.only(
                                                            left: 6),
                                                    padding: const EdgeInsets
                                                        .symmetric(
                                                        horizontal: 7,
                                                        vertical: 3),
                                                    decoration: BoxDecoration(
                                                      color: const Color(
                                                          0xFFFFFBEB),
                                                      borderRadius:
                                                          BorderRadius.circular(
                                                              8),
                                                      border: Border.all(
                                                          color: const Color(
                                                              0xFFF59E0B)),
                                                    ),
                                                    child: Text(
                                                      '${context.tr('pos_item_discount')}: ${activeDiscount.formattedLabel}',
                                                      style: const TextStyle(
                                                          fontSize: 10,
                                                          fontWeight:
                                                              FontWeight.bold,
                                                          color: Color(
                                                              0xFFB45309)),
                                                    ),
                                                  ),
                                                Expanded(
                                                  child: Text(
                                                    itemName,
                                                    textAlign: TextAlign.right,
                                                    maxLines: 1,
                                                    overflow:
                                                        TextOverflow.ellipsis,
                                                    style: const TextStyle(
                                                        color:
                                                            Color(0xFF0F172A),
                                                        fontWeight:
                                                            FontWeight.bold,
                                                        fontSize: 15),
                                                  ),
                                                ),
                                              ],
                                            ),
                                          ),
                                          const SizedBox(width: 8),
                                          Column(
                                            mainAxisAlignment:
                                                MainAxisAlignment.center,
                                            crossAxisAlignment:
                                                CrossAxisAlignment.end,
                                            children: [
                                              if (activeDiscount != null &&
                                                  item['originalPrice'] != null)
                                                Text(
                                                  '${((item['originalPrice'] as num) * (item['quantity'] as num)).toStringAsFixed(3)}',
                                                  style: const TextStyle(
                                                    fontSize: 11,
                                                    color: Color(0xFF94A3B8),
                                                    decoration: TextDecoration
                                                        .lineThrough,
                                                  ),
                                                ),
                                              Text(
                                                '${lineTotal.toStringAsFixed(3)} KWD',
                                                style: TextStyle(
                                                    fontWeight: FontWeight.bold,
                                                    fontSize: 14.5,
                                                    color:
                                                        widget.type == 'Sales'
                                                            ? const Color(
                                                                0xFF059669)
                                                            : const Color(
                                                                0xFFB45309)),
                                              ),
                                            ],
                                          ),
                                          IconButton(
                                            tooltip: 'حذف الصنف',
                                            constraints: const BoxConstraints(),
                                            padding: const EdgeInsets.only(
                                                right: 6, top: 4, bottom: 4),
                                            icon: const Icon(
                                                Icons.delete_outline_rounded,
                                                color: Color(0xFFE11D48),
                                                size: 21),
                                            onPressed: () {
                                              final items = posProvider
                                                  .invoiceItemsFor(_cartScope);
                                              final currentIndex =
                                                  items.indexOf(item);
                                              if (currentIndex != -1) {
                                                posProvider.removeItem(
                                                  currentIndex,
                                                  cartScope: _cartScope,
                                                );
                                                _schedulePruneCartFocusNodes(
                                                  posProvider.invoiceItemsFor(
                                                      _cartScope),
                                                );
                                                if (mounted) {
                                                  setState(() {});
                                                }
                                              }
                                            },
                                          ),
                                        ],
                                      ),
                                      const SizedBox(height: 8),
                                      // Row 2: Inline Price (Purchase) / Price Badge (Sales) + Quantity NumericMathBox
                                      Wrap(
                                        crossAxisAlignment:
                                            WrapCrossAlignment.center,
                                        spacing: 8,
                                        runSpacing: 6,
                                        children: [
                                          if (widget.type == 'Purchase' &&
                                              priceCtrl != null &&
                                              priceFocus != null) ...[
                                            const Text(
                                              'السعر:',
                                              style: TextStyle(
                                                  color: Color(0xFF64748B)),
                                            ),
                                            SizedBox(
                                              width: 74,
                                              height: 35,
                                              child: NumericMathBox(
                                                key: ValueKey(
                                                    'pos_price_$itemKey'),
                                                controller: priceCtrl,
                                                focusNode: priceFocus,
                                                value: currentPrice,
                                                decimalPlaces: 3,
                                                fixedDecimals: true,
                                                minValue: 0,
                                                showMathToolbar: false,
                                                showCalcBadge: false,
                                                selectAllOnFocus: true,
                                                unfocusOnSubmit: false,
                                                textAlign: TextAlign.center,
                                                textInputAction:
                                                    TextInputAction.next,
                                                style: const TextStyle(
                                                  fontWeight: FontWeight.bold,
                                                  fontSize: 13,
                                                  color: Color(0xFFB45309),
                                                ),
                                                decoration: InputDecoration(
                                                  isDense: true,
                                                  filled: true,
                                                  fillColor:
                                                      const Color(0xFFFFFBEB),
                                                  contentPadding:
                                                      const EdgeInsets
                                                          .symmetric(
                                                          horizontal: 6,
                                                          vertical: 6),
                                                  border: OutlineInputBorder(
                                                    borderRadius:
                                                        BorderRadius.circular(
                                                            8),
                                                    borderSide:
                                                        const BorderSide(
                                                            color: Color(
                                                                0xFFFDE68A)),
                                                  ),
                                                  enabledBorder:
                                                      OutlineInputBorder(
                                                    borderRadius:
                                                        BorderRadius.circular(
                                                            8),
                                                    borderSide:
                                                        const BorderSide(
                                                            color: Color(
                                                                0xFFFDE68A)),
                                                  ),
                                                  focusedBorder:
                                                      OutlineInputBorder(
                                                    borderRadius:
                                                        BorderRadius.circular(
                                                            8),
                                                    borderSide:
                                                        const BorderSide(
                                                            color: Color(
                                                                0xFFD97706),
                                                            width: 1.5),
                                                  ),
                                                ),
                                                onValueChanged: (newPrice) {
                                                  if (newPrice < 0) return;
                                                  final items = posProvider
                                                      .invoiceItemsFor(
                                                          _cartScope);
                                                  final currentIndex =
                                                      items.indexOf(item);
                                                  if (currentIndex != -1) {
                                                    posProvider.updatePrice(
                                                      currentIndex,
                                                      newPrice,
                                                      cartScope: _cartScope,
                                                    );
                                                  }
                                                },
                                                onSubmitted: (newPrice) {
                                                  if (newPrice >= 0) {
                                                    final items = posProvider
                                                        .invoiceItemsFor(
                                                            _cartScope);
                                                    final currentIndex =
                                                        items.indexOf(item);
                                                    if (currentIndex != -1) {
                                                      posProvider.updatePrice(
                                                        currentIndex,
                                                        newPrice,
                                                        cartScope: _cartScope,
                                                      );
                                                    }
                                                  }
                                                  WidgetsBinding.instance
                                                      .addPostFrameCallback(
                                                          (_) {
                                                    if (!mounted) return;
                                                    if (qtyFocus
                                                        .canRequestFocus) {
                                                      qtyFocus.requestFocus();
                                                    }
                                                  });
                                                },
                                              ),
                                            ),
                                          ] else
                                            Container(
                                              padding:
                                                  const EdgeInsets.symmetric(
                                                      horizontal: 8,
                                                      vertical: 4),
                                              decoration: BoxDecoration(
                                                color: const Color(0xFFF0FDFA),
                                                borderRadius:
                                                    BorderRadius.circular(8),
                                              ),
                                              child: Text(
                                                '${context.tr('pos_item_price')}${currentPrice.toStringAsFixed(3)}',
                                                style: const TextStyle(
                                                    fontWeight: FontWeight.bold,
                                                    fontSize: 12.5,
                                                    color: Color(0xFF0F766E)),
                                              ),
                                            ),
                                          Text(
                                            context.tr('pos_item_quantity'),
                                            textAlign: TextAlign.right,
                                            style: const TextStyle(
                                                color: Color(0xFF64748B)),
                                          ),
                                          SizedBox(
                                            width: 68,
                                            height: 35,
                                            child: NumericMathBox(
                                              key: ValueKey('pos_qty_$itemKey'),
                                              controller: qtyCtrl,
                                              focusNode: qtyFocus,
                                              value: currentQty,
                                              decimalPlaces: 3,
                                              showMathToolbar: false,
                                              showCalcBadge: false,
                                              minValue: 0.001,
                                              textAlign: TextAlign.center,
                                              textInputAction: index <
                                                      invoiceItems.length - 1
                                                  ? TextInputAction.next
                                                  : TextInputAction.done,
                                              decoration: const InputDecoration(
                                                contentPadding: EdgeInsets.zero,
                                                border: OutlineInputBorder(),
                                              ),
                                              onValueChanged: (newQty) {
                                                if (newQty <= 0) return;
                                                final items = posProvider
                                                    .invoiceItemsFor(
                                                        _cartScope);
                                                final currentIndex =
                                                    items.indexOf(item);
                                                if (currentIndex != -1) {
                                                  posProvider.updateQuantity(
                                                    currentIndex,
                                                    newQty,
                                                    cartScope: _cartScope,
                                                  );
                                                }
                                              },
                                              onSubmitted: (newQty) {
                                                final items = posProvider
                                                    .invoiceItemsFor(
                                                        _cartScope);
                                                final currentIndex =
                                                    items.indexOf(item);
                                                if (currentIndex != -1) {
                                                  if (newQty > 0) {
                                                    posProvider.updateQuantity(
                                                      currentIndex,
                                                      newQty,
                                                      cartScope: _cartScope,
                                                    );
                                                  } else {
                                                    qtyCtrl.text =
                                                        NumericMathBox
                                                            .formatValueText(
                                                      currentQty,
                                                      decimalPlaces: 3,
                                                    );
                                                  }
                                                  _focusNextCartQuantity(
                                                    posProvider.invoiceItemsFor(
                                                        _cartScope),
                                                    currentIndex,
                                                  );
                                                }
                                              },
                                            ),
                                          ),
                                        ],
                                      ),
                                      if (availableDiscounts.isNotEmpty)
                                        Padding(
                                          padding:
                                              const EdgeInsets.only(top: 8.0),
                                          child: Wrap(
                                            spacing: 6,
                                            runSpacing: 4,
                                            children:
                                                availableDiscounts.map((disc) {
                                              final bool isSelected =
                                                  activeDiscount?.discountId ==
                                                      disc.discountId;
                                              return ChoiceChip(
                                                label: Text(
                                                  disc.formattedLabel,
                                                  style: TextStyle(
                                                    fontSize: 11,
                                                    fontWeight: isSelected
                                                        ? FontWeight.bold
                                                        : FontWeight.normal,
                                                    color: isSelected
                                                        ? Colors.white
                                                        : const Color(
                                                            0xFF0F766E),
                                                  ),
                                                ),
                                                selected: isSelected,
                                                selectedColor:
                                                    const Color(0xFF0F766E),
                                                backgroundColor:
                                                    const Color(0xFFF0FDFA),
                                                onSelected: (_) {
                                                  final items = posProvider
                                                      .invoiceItemsFor(
                                                          _cartScope);
                                                  final currentIndex =
                                                      items.indexOf(item);
                                                  if (currentIndex != -1) {
                                                    posProvider
                                                        .toggleDiscountForItem(
                                                      currentIndex,
                                                      disc,
                                                      cartScope: _cartScope,
                                                    );
                                                  }
                                                },
                                              );
                                            }).toList(),
                                          ),
                                        ),
                                    ],
                                  ),
                                ),
                              );
                            }).toList(),
                          ),
                  ),
                ],
              ),
            ),

            // Checkout Area (Only side-by-side if Tablet, else stacked or modal)
            if (isTablet) _buildCheckoutPanel(posProvider),
          ],
        ),
        // زر (+) العائم لاختيار الأصناف ومسح الباركود على نمط التحويلات المخزنية
        floatingActionButton: FloatingActionButton(
          heroTag: 'pos_catalog_picker_fab',
          onPressed: () => _openProductCatalog(posProvider),
          backgroundColor: widget.type == 'Purchase'
              ? const Color(0xFFB45309)
              : const Color(0xFF0F766E),
          foregroundColor: Colors.white,
          tooltip: context.tr('pos_catalog_tooltip'),
          child: const Icon(Icons.add_rounded, size: 30),
        ),
        // For mobile portrait, show compact checkout bar at bottom
        bottomNavigationBar:
            !isTablet ? _buildCompactBottomBar(posProvider) : null,
        );
      },
    );
  }

  Future<void> _handlePaymentAndPrint(PosProvider posProvider, double total,
      {List<Map<String, dynamic>>? paymentSplits}) async {
    if (_isSubmittingInvoice) return;
    _isSubmittingInvoice = true;
    try {
    // Capture ALL UI context objects and translation strings BEFORE any async gaps
    final printerService = Provider.of<PrinterService>(context, listen: false);
    final settingsProv = Provider.of<SettingsProvider>(context, listen: false);
    final bool enableDailyOrders = settingsProv.enableDailyOrders;
    final bool isTempOrderMode = settingsProv.isTempOrderDeliveryMode;
    final warnMsgTpl = context.tr('pos_save_success_warn');
    final okMsgTpl = context.tr('pos_save_success_ok');
    final failedMsg = posProvider.errorMessage ?? context.tr('pos_save_failed');

    // تأمين الحماية من تكرار حفظ نفس الفاتورة خلال 30 ثانية دون قصد
    final String draftFingerprint = posProvider.computeDraftFingerprint(
      invoiceType: widget.type,
      partnerId: _selectedPartner?['PartnerID'] is int
          ? _selectedPartner!['PartnerID'] as int
          : int.tryParse(_selectedPartner?['PartnerID']?.toString() ?? ''),
      tempPhone: _tempPhone,
      cartScope: _cartScope,
    );
    if (widget.editingInvoice == null &&
        posProvider.isDuplicateRecentSubmission(draftFingerprint)) {
      final confirmDup = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: const Text('تنبيه حماية من التكرار'),
          content: const Text(
            'بيانات هذه الفاتورة مطابقة تماماً لآخر فاتورة تم حفظها قبل قليل.\nهل تريد حفظها كفاتورة جديدة أم المراجعة؟',
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: const Text('مراجعة'),
            ),
            ElevatedButton(
              onPressed: () => Navigator.pop(ctx, true),
              child: const Text('نعم، حفظ جديد'),
            ),
          ],
        ),
      );
      if (confirmDup != true || !mounted) return;
    }

    double paid = _isCash ? total : 0.0;
    double remainder = _isCash ? 0.0 : total;

    if (paymentSplits != null && paymentSplits.isNotEmpty) {
      paid = paymentSplits.fold<double>(
          0.0, (sum, s) => sum + ((s['Amount'] as num?)?.toDouble() ?? 0.0));
      remainder = total > paid ? total - paid : 0.0;
    }

    String? paymentAccountName;
    if (_isCash) {
      _updateSelectedAccountId();
      if (_accounts.isNotEmpty) {
        final selected = _accounts.firstWhere(
          (a) => a['AccountID'] == _selectedAccountId,
          orElse: () => _accounts.first,
        );
        paymentAccountName = selected['AccountName']?.toString();
      }
      if (paymentAccountName == null || paymentAccountName.trim().isEmpty) {
        paymentAccountName = 'Cash';
      }
    }

    int? editId;
    String? origInvDate;
    int? origShiftId;

    if (widget.editingInvoice != null) {
      final rawId = widget.editingInvoice!['InvID'] ??
          widget.editingInvoice!['inv_id'] ??
          widget.editingInvoice!['InvoiceID'];
      if (rawId is int) {
        editId = rawId;
      } else if (rawId is num) {
        editId = rawId.toInt();
      } else if (rawId is String) {
        editId = int.tryParse(rawId);
      }

      origInvDate = widget.editingInvoice!['InvDate']?.toString() ??
          widget.editingInvoice!['created_at']?.toString();

      final rawShift = widget.editingInvoice!['ShiftID'] ??
          widget.editingInvoice!['shift_id'];
      if (rawShift is int) {
        origShiftId = rawShift;
      } else if (rawShift is num) {
        origShiftId = rawShift.toInt();
      } else if (rawShift is String) {
        origShiftId = int.tryParse(rawShift);
      }
    }

    if (widget.type == 'Sales' &&
        !_gatewaysChecked &&
        _configuredGateways.isEmpty) {
      await _loadConfiguredGateways();
    }

    bool isPaidViaGateway = false;
    IntegrationProviderModel? matchedGateway;
    int? matchedGatewayAccId;
    double gatewayAmount = 0.0;
    double savePaid = paid;
    double saveRemainder = remainder;
    List<Map<String, dynamic>>? savePaymentSplits = paymentSplits;
    int? savePaymentAccountId = _selectedAccountId;

    if (widget.type == 'Sales' && _configuredGateways.isNotEmpty) {
      if (paymentSplits != null && paymentSplits.isNotEmpty) {
        final List<Map<String, dynamic>> nonGatewaySplits = [];
        double nonGatewayPaidSum = 0.0;

        for (final split in paymentSplits) {
          final rawId = split['AccountID'] ?? split['PaymentAccountID'];
          final int? sAccId =
              rawId is int ? rawId : int.tryParse(rawId?.toString() ?? '');
          final String? sName = (split['AccountName'] ??
                  split['PaymentAccountName'] ??
                  split['PaymentMethodName'])
              ?.toString();
          final double sAmt = (split['Amount'] is num)
              ? (split['Amount'] as num).toDouble()
              : double.tryParse(split['Amount']?.toString() ?? '0') ?? 0.0;
          final gw = sAmt > 0 ? _matchGatewayForAccount(sAccId, sName) : null;
          if (gw != null) {
            isPaidViaGateway = true;
            matchedGateway ??= gw;
            matchedGatewayAccId ??= sAccId;
            gatewayAmount += sAmt;
          } else {
            nonGatewaySplits.add(split);
            nonGatewayPaidSum += sAmt;
          }
        }

        // منع ازدواجية قيد التحصيل: جزء البوابة يبقى آجل حتى يتأكد السداد عبر الرابط
        if (isPaidViaGateway) {
          savePaymentSplits =
              nonGatewaySplits.isNotEmpty ? nonGatewaySplits : null;
          savePaid = nonGatewayPaidSum;
          saveRemainder =
              total > nonGatewayPaidSum ? (total - nonGatewayPaidSum) : 0.0;
          if (matchedGatewayAccId != null && nonGatewaySplits.isEmpty) {
            savePaymentAccountId = matchedGatewayAccId;
          }
        }
      } else if (_isCash && paid > 0) {
        final gw =
            _matchGatewayForAccount(_selectedAccountId, paymentAccountName);
        if (gw != null) {
          isPaidViaGateway = true;
          matchedGateway = gw;
          matchedGatewayAccId = _selectedAccountId;
          gatewayAmount = paid;
          savePaid = 0.0;
          saveRemainder = total;
        }
      }
    }

    final bool canUseDelivery =
        widget.type == 'Sales' &&
        (isTempOrderMode || (editId != null && editId > 0 && enableDailyOrders));
    final bool isEditWithDelivery =
        editId != null && editId > 0 && canUseDelivery;

    final String? referenceNo = widget.type == 'Purchase'
        ? _pickNonEmpty(_referenceNoController.text)
        : null;

    // 1. Capture invoice elements BEFORE clearing provider state upon save
    final invoiceToPrint = {
      'type': widget.type,
      'created_at': origInvDate ?? DateTime.now().toIso8601String(),
      'InvDate': origInvDate ?? DateTime.now().toIso8601String(),
      if (referenceNo != null) 'ReferenceNo': referenceNo,
      'PartnerName': _selectedPartner != null
          ? (_selectedPartner!['PartnerName']?.toString() ?? '')
          : '',
      'partner_name': _selectedPartner != null
          ? (_selectedPartner!['PartnerName']?.toString() ?? '')
          : '',
      'total_amount': total,
      'original_total': posProvider.totalOriginalAmountFor(_cartScope),
      'discount_amount': posProvider.totalDiscountAmountFor(_cartScope),
      'paid_amount': savePaid,
      'remainder': saveRemainder,
      'items': List<Map<String, dynamic>>.from(
        posProvider.invoiceItemsFor(_cartScope),
      ),
      if (savePaymentSplits != null && savePaymentSplits.isNotEmpty)
        'PaymentSplits': savePaymentSplits,
      if (paymentAccountName != null && paymentAccountName.isNotEmpty)
        'PaymentAccountName': paymentAccountName,
      'temp_customer_name': canUseDelivery ? _tempCustomerName : null,
      'temp_phone': canUseDelivery ? _tempPhone : null,
      'temp_address': canUseDelivery ? _tempAddress : null,
      'temp_delivery_date': canUseDelivery ? _tempDeliveryDate : null,
      'temp_delivery_time': canUseDelivery ? _tempDeliveryTime : null,
      'temp_notes': _tempNotes,
    };

    // 2. Perform save:
    //    - If editing a Sales invoice AND EnableDailyOrders is enabled -> separate API (PUT /invoices/{id}/with-delivery)
    //    - Otherwise (creating or normal edit when EnableDailyOrders is disabled) -> normal API (POST /sales/invoice)
    final int? newInvId = isEditWithDelivery
        ? await posProvider.updateInvoiceWithDelivery(
            editId,
            widget.type,
            paymentAccountId: savePaymentAccountId,
            partnerId: _selectedPartner?['PartnerID'],
            isCash: _isCash,
            paymentSplits: savePaymentSplits,
            overridePaidAmount: isPaidViaGateway ? savePaid : null,
            overrideRemainder: isPaidViaGateway ? saveRemainder : null,
            tempCustomerName: _tempCustomerName,
            tempPhone: _tempPhone,
            tempAddress: _tempAddress,
            tempDeliveryDate: _tempDeliveryDate,
            tempDeliveryTime: _tempDeliveryTime,
            tempNotes: _tempNotes,
            referenceNo: referenceNo,
            clearDeliveryInfo: _deliveryCleared || !_hasAnyDeliveryData,
            invDate: origInvDate,
            shiftId: origShiftId,
            cartScope: _cartScope,
          )
        : await posProvider.saveInvoice(
            widget.type,
            paymentAccountId: savePaymentAccountId,
            partnerId: _selectedPartner?['PartnerID'],
            isCash: _isCash,
            paymentSplits: savePaymentSplits,
            overridePaidAmount: isPaidViaGateway ? savePaid : null,
            overrideRemainder: isPaidViaGateway ? saveRemainder : null,
            tempCustomerName: canUseDelivery ? _tempCustomerName : null,
            tempPhone: canUseDelivery ? _tempPhone : null,
            tempAddress: canUseDelivery ? _tempAddress : null,
            tempDeliveryDate: canUseDelivery ? _tempDeliveryDate : null,
            tempDeliveryTime: canUseDelivery ? _tempDeliveryTime : null,
            tempNotes: _tempNotes,
            referenceNo: referenceNo,
            clearDeliveryInfo: _deliveryCleared,
            existingInvId: editId,
            invDate: origInvDate,
            shiftId: origShiftId,
            cartScope: _cartScope,
          );

    if (newInvId != null) {
      FocusManager.instance.primaryFocus?.unfocus();
      _schedulePruneCartFocusNodes(posProvider.invoiceItemsFor(_cartScope));
      posProvider.markSubmittedFingerprint(draftFingerprint);
      // اعتماد رقم الفاتورة الفعلي (InvID) الراجع من الخادم بعد إتمام الحفظ قبل الطباعة
      invoiceToPrint['InvID'] = newInvId;
      invoiceToPrint['id'] = newInvId;
      invoiceToPrint['InvoiceID'] = newInvId;
      invoiceToPrint['invoice_id'] = newInvId;
      if (newInvId == 0) {
        invoiceToPrint['is_offline_unapproved'] = true;
      }

      // 2.5 الدفع المباشر KNET أو نافذة رابط الدفع حسب نوع البوابة المحددة
      if (widget.type == 'Sales' &&
          newInvId > 0 &&
          mounted &&
          isPaidViaGateway) {
        final double linkAmount = gatewayAmount > 0 ? gatewayAmount : total;
        final String initCustName = (_tempCustomerName ??
                _selectedPartner?['PartnerName']?.toString() ??
                '')
            .trim();
        final String initCustPhone = (_tempPhone ??
                _selectedPartner?['Phone']?.toString() ??
                _selectedPartner?['Mobile']?.toString() ??
                '')
            .trim();

        if (matchedGateway != null && matchedGateway.isDirectKnet) {
          final isAr = Localizations.localeOf(context).languageCode == 'ar';
          final knetRes =
              await IntegrationPosService().createPaymentLinkWithFeedback(
            invId: newInvId,
            partnerId: _selectedPartner?['PartnerID'] is int
                ? _selectedPartner!['PartnerID'] as int
                : int.tryParse(
                    _selectedPartner?['PartnerID']?.toString() ?? ''),
            providerId: matchedGateway.providerId,
            providerCode: matchedGateway.providerCode,
            providerConfig: matchedGateway,
            amount: linkAmount,
            currencyCode: 'KWD',
            customerName:
                initCustName.isEmpty ? (isAr ? 'عميل نقدي' : 'Cash Customer') : initCustName,
            customerPhone: initCustPhone,
            sendViaWhatsApp: false,
            sendViaSms: false,
            printQrMode: printerService.paperSize == 58 ? '58mm' : '80mm',
            isAr: isAr,
          );

          if (!mounted) return;
          final createdKnetLink = knetRes.data;
          if (knetRes.success &&
              createdKnetLink != null &&
              createdKnetLink.paymentUrl.isNotEmpty) {
            final paidConfirmed = await showKnetDirectPaymentDialog(
              context: context,
              provider: matchedGateway,
              linkRecord: createdKnetLink,
              isAr: isAr,
            );
            if (!mounted) return;
            if (paidConfirmed) {
              invoiceToPrint['PaymentUrl'] = createdKnetLink.paymentUrl;
              invoiceToPrint['payment_url'] = createdKnetLink.paymentUrl;
              invoiceToPrint['AllowPrintQr'] = printerService.paperSize == 58
                  ? matchedGateway.printQrOnPos58mm
                  : matchedGateway.printQrOnPos80mm;
            } else {
              IntegrationErrorHandler.showError(
                context,
                isAr
                    ? 'لم يتم تأكيد سداد KNET للفاتورة #$newInvId؛ بقيت الفاتورة مسجلة كغير مسددة في سجل بوابات الدفع لحين التحصيل.'
                    : 'KNET payment for invoice #$newInvId was not confirmed; invoice remains unpaid in Payment Gateway Logs.',
                providerName: matchedGateway.providerNameAr,
                operationAr: 'الدفع المباشر KNET',
                isArabic: isAr,
              );
              if (widget.editingInvoice != null && mounted) {
                _resetPurchaseAndExit(posProvider);
              } else {
                _resetAndRebuildSalesScreen(posProvider);
              }
              return;
            }
          } else {
            IntegrationErrorHandler.showError(
              context,
              knetRes.localizedMessage(isAr),
              providerName: matchedGateway.providerNameAr,
              endpoint: matchedGateway.baseUrl,
              operationAr: 'إصدار جلسة KNET المباشرة',
              isArabic: isAr,
            );
            if (widget.editingInvoice != null && mounted) {
              _resetPurchaseAndExit(posProvider);
            } else {
              _resetAndRebuildSalesScreen(posProvider);
            }
            return;
          }
        } else {
          final createdLink = await _showSendPaymentLinkDialog(
            invId: newInvId,
            amount: linkAmount,
            isPaidViaGateway: true,
            preferredAccountId: matchedGatewayAccId ?? _selectedAccountId,
            preferredProvider: matchedGateway,
            initialCustomerName: initCustName,
            initialCustomerPhone: initCustPhone,
          );
          if (createdLink != null && createdLink.paymentUrl.isNotEmpty) {
            IntegrationProviderModel? linkProvider = matchedGateway;
            for (final g in _configuredGateways) {
              if (g.providerId == createdLink.providerId) {
                linkProvider = g;
                break;
              }
            }
            final bool allowQr = linkProvider == null
                ? true
                : (printerService.paperSize == 58
                    ? linkProvider.printQrOnPos58mm
                    : linkProvider.printQrOnPos80mm);
            invoiceToPrint['PaymentUrl'] = createdLink.paymentUrl;
            invoiceToPrint['payment_url'] = createdLink.paymentUrl;
            invoiceToPrint['AllowPrintQr'] = allowQr;
          }
        }
      }

      final warnMsg = warnMsgTpl.replaceAll('{id}', newInvId.toString());
      final okMsg = okMsgTpl.replaceAll('{id}', newInvId.toString());

      final printSuccess = await printerService.printReceipt(invoiceToPrint);

      final isVirtual = printerService.connectionType == 'None';
      final showWarning = !printSuccess && !isVirtual;

      final BuildContext? msgCtx = mounted ? context : null;
      if (showWarning) {
        SnapMessageService.showWarning(msgCtx, warnMsg);
      } else {
        SnapMessageService.showSuccess(msgCtx, okMsg);
      }

      if (widget.editingInvoice != null) {
        _resetPurchaseAndExit(posProvider);
      } else if (widget.type == 'Purchase') {
        _resetPurchaseAndExit(posProvider);
      } else {
        _resetAndRebuildSalesScreen(posProvider);
      }
    } else {
      SnapMessageService.showErrorMessage(
        mounted ? context : null,
        failedMsg,
        source: 'PosScreen.SaveInvoice',
      );
    }
    } finally {
      _isSubmittingInvoice = false;
    }
  }

  void _resetPurchaseAndExit(PosProvider posProvider) {
    posProvider.clearInvoice(cartScope: _cartScope);
    _barcodeController.clear();
    _referenceNoController.clear();
    _selectedPartner = null;
    _clearDeliveryInfo();
    FocusManager.instance.primaryFocus?.unfocus();
    if (mounted) {
      Navigator.of(context).pop(true);
    }
  }

  void _resetAndRebuildSalesScreen(PosProvider posProvider) {
    posProvider.clearInvoice(cartScope: _cartScope);
    _barcodeController.clear();
    _clearDeliveryInfo();
    FocusManager.instance.primaryFocus?.unfocus();
    if (!mounted) return;
    Navigator.of(context).pushReplacement(
      PageRouteBuilder<void>(
        pageBuilder: (_, __, ___) => PosScreen(
          type: widget.type,
          partner: widget.partner,
          initialProducts: _allProducts,
        ),
        transitionDuration: Duration.zero,
        reverseTransitionDuration: Duration.zero,
      ),
    );
  }

  Widget _buildCheckoutPanel(PosProvider posProvider, {bool isMobile = false}) {
    final double total = posProvider.totalAmountFor(_cartScope);
    final double originalTotal = posProvider.totalOriginalAmountFor(_cartScope);
    final double totalDiscount = posProvider.totalDiscountAmountFor(_cartScope);
    final bool canPay = posProvider.invoiceItemsFor(_cartScope).isNotEmpty;

    return Container(
      width: isMobile ? double.infinity : 310,
      decoration: const BoxDecoration(
        color: Colors.white,
        border: Border(left: BorderSide(color: Color(0xFFE2E8F0))),
      ),
      padding: const EdgeInsets.all(16.0),
      child: Column(
        mainAxisSize: isMobile ? MainAxisSize.min : MainAxisSize.max,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Container(
            padding: const EdgeInsets.all(14),
            decoration: BoxDecoration(
              color: const Color(0xFFF8FAFC),
              borderRadius: BorderRadius.circular(16),
              border: Border.all(color: const Color(0xFFE2E8F0)),
            ),
            child: Column(
              children: [
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Flexible(
                      child: FittedBox(
                        fit: BoxFit.scaleDown,
                        alignment: Alignment.centerLeft,
                        child: Text('${originalTotal.toStringAsFixed(3)} KWD',
                            style: const TextStyle(
                                fontSize: 15,
                                fontWeight: FontWeight.bold,
                                color: Color(0xFF0F172A))),
                      ),
                    ),
                    const SizedBox(width: 8),
                    Text('${context.tr('pos_gross_total')}:',
                        style: const TextStyle(
                            fontSize: 14, color: Color(0xFF64748B))),
                  ],
                ),
                const SizedBox(height: 6),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Flexible(
                      child: FittedBox(
                        fit: BoxFit.scaleDown,
                        alignment: Alignment.centerLeft,
                        child: Text('- ${totalDiscount.toStringAsFixed(3)}',
                            style: TextStyle(
                                fontSize: 15,
                                fontWeight: FontWeight.bold,
                                color: totalDiscount > 0
                                    ? const Color(0xFFE11D48)
                                    : const Color(0xFF64748B))),
                      ),
                    ),
                    const SizedBox(width: 8),
                    Text('${context.tr('pos_total_discount')}:',
                        style: const TextStyle(
                            fontSize: 14, color: Color(0xFF64748B))),
                  ],
                ),
                _ExtraDiscountInputField(
                  posProvider: posProvider,
                  cartScope: _cartScope,
                ),
                const Divider(height: 18, color: Color(0xFFE2E8F0)),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Flexible(
                      child: FittedBox(
                        fit: BoxFit.scaleDown,
                        alignment: Alignment.centerLeft,
                        child: Text('${total.toStringAsFixed(3)} KWD',
                            style: TextStyle(
                                fontSize: 21,
                                fontWeight: FontWeight.bold,
                                color: widget.type == 'Sales'
                                    ? const Color(0xFF059669)
                                    : const Color(0xFFB45309))),
                      ),
                    ),
                    const SizedBox(width: 8),
                    Text('${context.tr('pos_net_total')}:',
                        style: const TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.bold,
                            color: Color(0xFF0F172A))),
                  ],
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),
          Text(
            context.tr('pos_trans_type'),
            style: const TextStyle(
                fontSize: 14,
                color: Color(0xFF0F172A),
                fontWeight: FontWeight.bold),
            textAlign: TextAlign.right,
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(
                child: ChoiceChip(
                  label: Center(
                    child: Text(context.tr('pos_credit_mode'),
                        style: TextStyle(
                            fontWeight: FontWeight.bold,
                            color: !_isCash
                                ? const Color(0xFFB45309)
                                : const Color(0xFF475569))),
                  ),
                  selected: !_isCash,
                  selectedColor: const Color(0xFFFEF3C7),
                  backgroundColor: const Color(0xFFF8FAFC),
                  onSelected: (val) {
                    setState(() {
                      _isCash = !val;
                    });
                  },
                ),
              ),
              const SizedBox(width: 8),
              Expanded(
                child: ChoiceChip(
                  label: Center(
                    child: Text(context.tr('pos_cash_mode'),
                        style: TextStyle(
                            fontWeight: FontWeight.bold,
                            color: _isCash
                                ? const Color(0xFF059669)
                                : const Color(0xFF475569))),
                  ),
                  selected: _isCash,
                  selectedColor: const Color(0xFFD1FAE5),
                  backgroundColor: const Color(0xFFF8FAFC),
                  onSelected: (val) {
                    setState(() {
                      _isCash = val;
                    });
                  },
                ),
              ),
            ],
          ),
          const SizedBox(height: 16),
          if (_isCash && _accounts.isNotEmpty) ...[
            Text(
              context.tr('pos_payment_account'),
              style: const TextStyle(
                  fontSize: 14,
                  color: Color(0xFF0F172A),
                  fontWeight: FontWeight.bold),
              textAlign: TextAlign.right,
            ),
            const SizedBox(height: 8),
            DropdownButtonFormField<int>(
              isExpanded: true,
              dropdownColor: Colors.white,
              value: _selectedAccountId,
              decoration: InputDecoration(
                contentPadding:
                    const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
                border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                    borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                enabledBorder: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                    borderSide: const BorderSide(color: Color(0xFFE2E8F0))),
                fillColor: const Color(0xFFF8FAFC),
                filled: true,
              ),
              items: _accounts.map((acc) {
                return DropdownMenuItem<int>(
                  value: acc['AccountID'],
                  child: Text(
                    acc['AccountName']?.toString() ?? '',
                    style:
                        const TextStyle(color: Color(0xFF0F172A), fontSize: 14),
                  ),
                );
              }).toList(),
              onChanged: (val) {
                setState(() {
                  _selectedAccountId = val;
                });
              },
            ),
            ..._buildGatewaySelectionWidgets(total),
            const SizedBox(height: 16),
          ],
          if (_isCash && canPay) ...[
            OutlinedButton.icon(
              onPressed: posProvider.isLoading
                  ? null
                  : () async {
                      if (_accounts.isEmpty) {
                        await _loadPaymentAccounts();
                      }
                      if (mounted) {
                        _showSplitPaymentDialog(posProvider, total);
                      }
                    },
              icon: const Icon(Icons.call_split_rounded,
                  color: Color(0xFF0D9488)),
              label: Text(context.tr('pos_split_payment'),
                  style: const TextStyle(
                      color: Color(0xFF0D9488), fontWeight: FontWeight.bold)),
              style: OutlinedButton.styleFrom(
                side: const BorderSide(color: Color(0xFF0D9488), width: 1.5),
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(12)),
                padding: const EdgeInsets.symmetric(vertical: 11),
              ),
            ),
            const SizedBox(height: 12),
          ],
          if (canPay)
            ElevatedButton.icon(
              onPressed: posProvider.isLoading
                  ? null
                  : () => _handlePaymentAndPrint(posProvider, total),
              icon: Icon(widget.type == 'Sales'
                  ? Icons.payment_rounded
                  : Icons.save_alt_rounded),
              label: Padding(
                padding: const EdgeInsets.symmetric(vertical: 13.0),
                child: posProvider.isLoading
                    ? const SizedBox(
                        width: 24,
                        height: 24,
                        child: CircularProgressIndicator(
                            color: Colors.white, strokeWidth: 2),
                      )
                    : Text(
                        widget.type == 'Sales'
                            ? context.tr('pos_pay_print')
                            : context.tr('pos_save_and_print'),
                        style: const TextStyle(
                            fontSize: 17, fontWeight: FontWeight.bold)),
              ),
              style: ElevatedButton.styleFrom(
                backgroundColor: widget.type == 'Sales'
                    ? const Color(0xFF0F766E)
                    : const Color(0xFFB45309),
                foregroundColor: Colors.white,
                disabledBackgroundColor: const Color(0xFFCBD5E1),
                elevation: 0,
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(14)),
              ),
            ),
        ],
      ),
    );
  }

  void _showSplitPaymentDialog(
      PosProvider posProvider, double totalAmount) async {
    if (_accounts.isEmpty) {
      await _loadPaymentAccounts();
      if (_accounts.isEmpty) {
        _accounts = [
          {'AccountID': 0, 'AccountName': 'نقداً'}
        ];
      }
    }

    List<Map<String, dynamic>> splits = [];
    final existingSplits = widget.editingInvoice?['PaymentSplits'] ??
        widget.editingInvoice?['payment_splits'];
    if (existingSplits is List && existingSplits.isNotEmpty) {
      for (var s in existingSplits) {
        splits.add({
          'PaymentAccountID': s['PaymentAccountID'] ??
              s['payment_account_id'] ??
              _accounts.first['AccountID'],
          'PaymentMethodName': s['PaymentMethodName'] ?? s['AccountName'] ?? '',
          'Amount': (s['Amount'] is num)
              ? (s['Amount'] as num).toDouble()
              : double.tryParse(s['Amount']?.toString() ?? '0') ?? 0.0,
        });
      }
    } else {
      splits = [
        {
          'PaymentAccountID': _accounts.first['AccountID'],
          'Amount': totalAmount
        }
      ];
    }

    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (ctx) {
        return StatefulBuilder(
          builder: (dialogCtx, setDialogState) {
            double totalPaid = splits.fold(0.0,
                (sum, s) => sum + ((s['Amount'] as num?)?.toDouble() ?? 0.0));
            double remainder =
                totalAmount > totalPaid ? totalAmount - totalPaid : 0.0;

            return AlertDialog(
              backgroundColor: Colors.grey[900],
              shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(16)),
              title: Text(
                context.tr('pos_split_payment'),
                style: const TextStyle(
                    color: Colors.white, fontWeight: FontWeight.bold),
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
                                const Text('إجمالي الفاتورة:',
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

                    _handlePaymentAndPrint(posProvider, totalAmount,
                        paymentSplits: validSplits);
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

  Widget _buildCompactBottomBar(PosProvider posProvider) {
    final double total = posProvider.totalAmountFor(_cartScope);
    final double originalTotal = posProvider.totalOriginalAmountFor(_cartScope);
    final double totalDiscount = posProvider.totalDiscountAmountFor(_cartScope);
    final bool hasItems = posProvider.invoiceItemsFor(_cartScope).isNotEmpty;

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
      decoration: BoxDecoration(
        color: Colors.white,
        border: const Border(top: BorderSide(color: Color(0xFFE2E8F0))),
        boxShadow: [
          BoxShadow(
              color: const Color(0xFF0F172A).withValues(alpha: 0.06),
              blurRadius: 12,
              offset: const Offset(0, -3)),
        ],
      ),
      child: SafeArea(
        child: Row(
          children: [
            Expanded(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  FittedBox(
                    fit: BoxFit.scaleDown,
                    alignment: Alignment.centerRight,
                    child: Row(
                      children: [
                        Text(
                          'الإجمالي: ${originalTotal.toStringAsFixed(3)}',
                          style: const TextStyle(
                              color: Color(0xFF64748B), fontSize: 11.5),
                        ),
                        if (totalDiscount > 0) ...[
                          const SizedBox(width: 8),
                          Text(
                            'الخصم: -${totalDiscount.toStringAsFixed(3)}',
                            style: const TextStyle(
                                color: Color(0xFFD97706),
                                fontSize: 11.5,
                                fontWeight: FontWeight.bold),
                          ),
                        ],
                      ],
                    ),
                  ),
                  const SizedBox(height: 2),
                  FittedBox(
                    fit: BoxFit.scaleDown,
                    alignment: Alignment.centerRight,
                    child: Row(
                      children: [
                        const Text(
                          'الصافي: ',
                          style: TextStyle(
                              color: Color(0xFF0F172A),
                              fontSize: 13,
                              fontWeight: FontWeight.bold),
                        ),
                        Text(
                          '${total.toStringAsFixed(3)} KWD',
                          style: TextStyle(
                            color: widget.type == 'Sales'
                                ? const Color(0xFF059669)
                                : const Color(0xFFB45309),
                            fontSize: 18,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
            if (hasItems)
              ElevatedButton.icon(
                onPressed: () {
                  _showCheckoutBottomSheet(posProvider);
                },
                icon: const Icon(Icons.check_circle_outline_rounded,
                    color: Colors.white),
                label: Text(
                  context.tr('pos_finish_order'),
                  style: const TextStyle(
                      fontSize: 15.5, fontWeight: FontWeight.bold),
                ),
                style: ElevatedButton.styleFrom(
                  backgroundColor: widget.type == 'Sales'
                      ? const Color(0xFF0F766E)
                      : const Color(0xFFB45309),
                  foregroundColor: Colors.white,
                  disabledBackgroundColor: const Color(0xFFCBD5E1),
                  padding:
                      const EdgeInsets.symmetric(horizontal: 22, vertical: 13),
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(14),
                  ),
                  elevation: 0,
                ),
              ),
          ],
        ),
      ),
    );
  }

  void _showCheckoutBottomSheet(PosProvider posProvider) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.white,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
      ),
      builder: (sheetCtx) {
        return StatefulBuilder(
          builder: (ctx, setSheetState) {
            return Padding(
              padding: EdgeInsets.only(
                bottom: MediaQuery.of(ctx).viewInsets.bottom,
              ),
              child: SingleChildScrollView(
                child: _buildCheckoutSheetContent(
                  posProvider,
                  setSheetState,
                  sheetCtx,
                ),
              ),
            );
          },
        );
      },
    );
  }

  Widget _buildCheckoutSheetContent(
    PosProvider posProvider,
    StateSetter setSheetState,
    BuildContext sheetContext,
  ) {
    final double total = posProvider.totalAmountFor(_cartScope);
    final double originalTotal = posProvider.totalOriginalAmountFor(_cartScope);
    final double totalDiscount = posProvider.totalDiscountAmountFor(_cartScope);
    final bool canPay = posProvider.invoiceItemsFor(_cartScope).isNotEmpty;

    return Container(
      padding: const EdgeInsets.all(20.0),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Center(
            child: Container(
              width: 50,
              height: 5,
              decoration: BoxDecoration(
                color: Colors.grey[300],
                borderRadius: BorderRadius.circular(10),
              ),
            ),
          ),
          const SizedBox(height: 16),
          Container(
            padding: const EdgeInsets.all(12),
            decoration: BoxDecoration(
              color: Colors.grey.shade100,
              borderRadius: BorderRadius.circular(12),
              border: Border.all(color: Colors.grey.shade300),
            ),
            child: Column(
              children: [
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text('${originalTotal.toStringAsFixed(3)} KWD',
                        style: const TextStyle(
                            fontSize: 15,
                            fontWeight: FontWeight.bold,
                            color: Colors.black87)),
                    const Text('الإجمالي:',
                        style: TextStyle(fontSize: 14, color: Colors.black54)),
                  ],
                ),
                const SizedBox(height: 6),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text('- ${totalDiscount.toStringAsFixed(3)}',
                        style: TextStyle(
                            fontSize: 15,
                            fontWeight: FontWeight.bold,
                            color: totalDiscount > 0
                                ? Colors.redAccent
                                : Colors.black54)),
                    Text('${context.tr('pos_total_discount')}:',
                        style: const TextStyle(
                            fontSize: 14, color: Colors.black54)),
                  ],
                ),
                _ExtraDiscountInputField(
                  posProvider: posProvider,
                  cartScope: _cartScope,
                ),
                const Divider(height: 16),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text('${total.toStringAsFixed(3)} KWD',
                        style: const TextStyle(
                            fontSize: 20,
                            fontWeight: FontWeight.bold,
                            color: Colors.teal)),
                    const Text('الصافي:',
                        style: TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.bold,
                            color: Colors.black87)),
                  ],
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),
          const Divider(),
          const SizedBox(height: 8),
          Text(
            context.tr('pos_trans_type'),
            style: const TextStyle(
                fontSize: 14,
                color: Colors.black87,
                fontWeight: FontWeight.bold),
            textAlign: TextAlign.right,
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(
                child: ChoiceChip(
                  label: Center(
                    child: Text(context.tr('pos_credit_mode'),
                        style: const TextStyle(fontWeight: FontWeight.bold)),
                  ),
                  selected: !_isCash,
                  selectedColor: Colors.orange[200],
                  onSelected: (val) {
                    setState(() {
                      _isCash = !val;
                    });
                    setSheetState(() {});
                  },
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: ChoiceChip(
                  label: Center(
                    child: Text(context.tr('pos_cash_mode'),
                        style: const TextStyle(fontWeight: FontWeight.bold)),
                  ),
                  selected: _isCash,
                  selectedColor: Colors.green[200],
                  onSelected: (val) {
                    setState(() {
                      _isCash = val;
                    });
                    setSheetState(() {});
                  },
                ),
              ),
            ],
          ),
          const SizedBox(height: 20),
          if (_isCash && _accounts.isNotEmpty) ...[
            Text(
              context.tr('pos_payment_account'),
              style: const TextStyle(
                  fontSize: 14,
                  color: Colors.black87,
                  fontWeight: FontWeight.bold),
              textAlign: TextAlign.right,
            ),
            const SizedBox(height: 8),
            DropdownButtonFormField<int>(
              isExpanded: true,
              dropdownColor: Colors.white,
              value: _selectedAccountId,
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
                    style: const TextStyle(color: Colors.black87, fontSize: 14),
                  ),
                );
              }).toList(),
              onChanged: (val) {
                setState(() {
                  _selectedAccountId = val;
                });
                setSheetState(() {});
              },
            ),
            ..._buildGatewaySelectionWidgets(total),
            const SizedBox(height: 20),
          ],
          if (_isCash && canPay) ...[
            OutlinedButton.icon(
              onPressed: posProvider.isLoading
                  ? null
                  : () async {
                      Navigator.of(sheetContext).pop(); // Close bottom sheet
                      if (_accounts.isEmpty) {
                        await _loadPaymentAccounts();
                      }
                      if (mounted) {
                        _showSplitPaymentDialog(posProvider, total);
                      }
                    },
              icon: const Icon(Icons.call_split, color: Colors.teal),
              label: Text(context.tr('pos_split_payment'),
                  style: const TextStyle(
                      color: Colors.teal, fontWeight: FontWeight.bold)),
              style: OutlinedButton.styleFrom(
                side: const BorderSide(color: Colors.teal, width: 1.5),
                padding: const EdgeInsets.symmetric(vertical: 10),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(12),
                ),
              ),
            ),
            const SizedBox(height: 12),
          ],
          if (canPay) ...[
            const SizedBox(height: 12),
            ElevatedButton.icon(
              onPressed: posProvider.isLoading
                  ? null
                  : () async {
                      Navigator.of(sheetContext).pop(); // Close bottom sheet
                      await _handlePaymentAndPrint(posProvider, total);
                    },
              icon: Icon(widget.type == 'Sales' ? Icons.payment : Icons.save_alt),
              label: Padding(
                padding: const EdgeInsets.symmetric(vertical: 12.0),
                child: posProvider.isLoading
                    ? const SizedBox(
                        width: 24,
                        height: 24,
                        child: CircularProgressIndicator(
                            color: Colors.white, strokeWidth: 2),
                      )
                    : Text(
                        widget.type == 'Sales'
                            ? context.tr('pos_pay_print')
                            : context.tr('pos_save_and_print'),
                        style: const TextStyle(
                            fontSize: 18, fontWeight: FontWeight.bold),
                      ),
              ),
              style: ElevatedButton.styleFrom(
                backgroundColor:
                    widget.type == 'Sales' ? Colors.green : Colors.deepOrange,
                foregroundColor: Colors.white,
                disabledBackgroundColor: Colors.grey,
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(12),
                ),
              ),
            ),
          ],
          const SizedBox(height: 12),
        ],
      ),
    );
  }

  Future<PaymentLinkRecordModel?> _showSendPaymentLinkDialog({
    required int invId,
    required double amount,
    required bool isPaidViaGateway,
    int? preferredAccountId,
    IntegrationProviderModel? preferredProvider,
    String initialCustomerName = '',
    String initialCustomerPhone = '',
  }) async {
    if (_configuredGateways.isEmpty) return null;

    IntegrationProviderModel selectedGateway = preferredProvider ??
        _configuredGateways.firstWhere(
          (g) =>
              preferredAccountId != null &&
              g.linkedAccountId == preferredAccountId,
          orElse: () => _configuredGateways.first,
        );

    final bool isAr = Localizations.localeOf(context).languageCode == 'ar';
    String providerLabel(IntegrationProviderModel p) {
      if (isAr) {
        return p.providerNameAr.isNotEmpty ? p.providerNameAr : p.providerCode;
      }
      if (p.providerNameEn.isNotEmpty) return p.providerNameEn;
      return p.providerCode;
    }

    final defaultCust = context.tr('pos_gw_default_customer');
    final nameCtrl = TextEditingController(
      text: initialCustomerName.isNotEmpty ? initialCustomerName : defaultCust,
    );
    final phoneCtrl = TextEditingController(text: initialCustomerPhone);
    bool sendWhatsApp = selectedGateway.autoSendWhatsApp;
    bool isCreating = false;
    String statusMsg = '';
    bool isError = false;
    PaymentLinkRecordModel? createdLink;
    bool autoTriggered = false;

    String cleanWaPhone(String raw) {
      final digits = raw.replaceAll(RegExp(r'[^0-9]'), '');
      if (digits.isEmpty) return '';
      if (digits.startsWith('00')) return digits.substring(2);
      if (digits.length == 8) return '965$digits';
      return digits;
    }

    Future<void> launchWhatsAppUrl(
        String phone, String custName, String url) async {
      final clean = cleanWaPhone(phone);
      if (clean.isEmpty) return;
      final curr = isAr ? 'د.ك' : selectedGateway.defaultCurrency;
      final text = isAr
          ? 'مرحباً $custName،\n'
              'يرجى سداد فاتورة المبيعات رقم #$invId بقيمة ${amount.toStringAsFixed(3)} $curr عبر رابط الدفع الآمن:\n'
              '$url\n'
              'شكراً لتعاملكم معنا.'
          : 'Hello $custName,\n'
              'Please pay sales invoice #$invId for ${amount.toStringAsFixed(3)} $curr via the secure payment link:\n'
              '$url\n'
              'Thank you for your business.';
      final waUri =
          Uri.parse('https://wa.me/$clean?text=${Uri.encodeComponent(text)}');
      try {
        await launchUrl(waUri, mode: LaunchMode.externalApplication);
      } catch (_) {}
    }

    return showDialog<PaymentLinkRecordModel?>(
      context: context,
      barrierDismissible: false,
      builder: (ctx) {
        return StatefulBuilder(
          builder: (ctx, setDialogState) {
            Future<void> generateLink() async {
              if (isCreating) return;
              setDialogState(() {
                isCreating = true;
                isError = false;
                statusMsg =
                    '${context.tr('pos_gw_connecting_prefix')}${providerLabel(selectedGateway)}${context.tr('pos_gw_connecting_suffix')}';
              });

              final paperMode =
                  Provider.of<PrinterService>(context, listen: false)
                              .paperSize ==
                          58
                      ? '58mm'
                      : '80mm';
              final res =
                  await IntegrationPosService().createPaymentLinkWithFeedback(
                invId: invId,
                partnerId: _selectedPartner?['PartnerID'] is int
                    ? _selectedPartner!['PartnerID'] as int
                    : int.tryParse(
                        _selectedPartner?['PartnerID']?.toString() ?? ''),
                providerId: selectedGateway.providerId,
                providerCode: selectedGateway.providerCode,
                providerConfig: selectedGateway,
                amount: amount,
                currencyCode: selectedGateway.defaultCurrency,
                customerName: nameCtrl.text.trim().isEmpty
                    ? defaultCust
                    : nameCtrl.text.trim(),
                customerPhone: phoneCtrl.text.trim(),
                sendViaWhatsApp: sendWhatsApp,
                sendViaSms: selectedGateway.autoSendSms,
                printQrMode: paperMode,
                isAr: isAr,
              );

              if (!ctx.mounted) return;
              final link = res.data;
              if (res.success && link != null && link.paymentUrl.isNotEmpty) {
                setDialogState(() {
                  isCreating = false;
                  createdLink = link;
                  isError = false;
                  statusMsg = context.tr('pos_gw_created_ok');
                });
                if (sendWhatsApp && phoneCtrl.text.trim().isNotEmpty) {
                  await launchWhatsAppUrl(
                    phoneCtrl.text.trim(),
                    nameCtrl.text.trim(),
                    link.paymentUrl,
                  );
                }
              } else {
                setDialogState(() {
                  isCreating = false;
                  isError = true;
                  final msg = res.localizedMessage(isAr);
                  statusMsg =
                      msg.isNotEmpty ? msg : context.tr('pos_gw_create_failed');
                });
              }
            }

            if (isPaidViaGateway && !autoTriggered) {
              autoTriggered = true;
              WidgetsBinding.instance.addPostFrameCallback((_) {
                generateLink();
              });
            }

            return AlertDialog(
              shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(16)),
              title: Row(
                children: [
                  const Icon(Icons.add_link, color: Colors.teal, size: 26),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      isPaidViaGateway
                          ? '${context.tr('pos_gw_dlg_title_paid')}$invId'
                          : '${context.tr('pos_gw_dlg_title_credit')}$invId',
                      style: const TextStyle(
                          fontSize: 16, fontWeight: FontWeight.bold),
                    ),
                  ),
                ],
              ),
              content: SingleChildScrollView(
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Container(
                      padding: const EdgeInsets.all(12),
                      decoration: BoxDecoration(
                        color: Colors.teal.withOpacity(0.08),
                        borderRadius: BorderRadius.circular(10),
                        border: Border.all(color: Colors.teal.withOpacity(0.3)),
                      ),
                      child: Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          Text(context.tr('pos_gw_amount_due'),
                              style:
                                  const TextStyle(fontWeight: FontWeight.bold)),
                          Text(
                            '${amount.toStringAsFixed(3)} ${isAr ? 'د.ك' : selectedGateway.defaultCurrency}',
                            style: const TextStyle(
                              fontSize: 18,
                              fontWeight: FontWeight.bold,
                              color: Colors.teal,
                            ),
                          ),
                        ],
                      ),
                    ),
                    const SizedBox(height: 12),
                    if (_configuredGateways.length > 1) ...[
                      DropdownButtonFormField<IntegrationProviderModel>(
                        value: selectedGateway,
                        decoration: InputDecoration(
                          labelText: context.tr('pos_gw_gateway_label'),
                          border: const OutlineInputBorder(),
                          isDense: true,
                        ),
                        items: _configuredGateways
                            .map((g) => DropdownMenuItem(
                                  value: g,
                                  child: Text(
                                      '${providerLabel(g)} (${g.connectionStatus.contains("Sandbox") ? "Sandbox" : "Live"})'),
                                ))
                            .toList(),
                        onChanged: createdLink != null
                            ? null
                            : (val) {
                                if (val != null) {
                                  setDialogState(() => selectedGateway = val);
                                }
                              },
                      ),
                      const SizedBox(height: 10),
                    ],
                    TextField(
                      controller: nameCtrl,
                      decoration: InputDecoration(
                        labelText: context.tr('pos_gw_customer_name'),
                        prefixIcon: const Icon(Icons.person_outline),
                        border: const OutlineInputBorder(),
                        isDense: true,
                      ),
                    ),
                    const SizedBox(height: 10),
                    TextField(
                      controller: phoneCtrl,
                      keyboardType: TextInputType.phone,
                      decoration: InputDecoration(
                        labelText: context.tr('pos_gw_customer_phone'),
                        hintText: context.tr('pos_gw_customer_phone_hint'),
                        prefixIcon: const Icon(Icons.phone_android),
                        border: const OutlineInputBorder(),
                        isDense: true,
                      ),
                    ),
                    const SizedBox(height: 6),
                    CheckboxListTile(
                      contentPadding: EdgeInsets.zero,
                      dense: true,
                      title: Text(context.tr('pos_gw_auto_whatsapp')),
                      value: sendWhatsApp,
                      onChanged: (v) =>
                          setDialogState(() => sendWhatsApp = v ?? false),
                    ),
                    if (statusMsg.isNotEmpty) ...[
                      const SizedBox(height: 8),
                      Container(
                        padding: const EdgeInsets.all(10),
                        decoration: BoxDecoration(
                          color: isError
                              ? Colors.red.withOpacity(0.1)
                              : (createdLink != null
                                  ? Colors.green.withOpacity(0.1)
                                  : Colors.blue.withOpacity(0.1)),
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: Row(
                          children: [
                            if (isCreating) ...[
                              const SizedBox(
                                width: 18,
                                height: 18,
                                child:
                                    CircularProgressIndicator(strokeWidth: 2),
                              ),
                              const SizedBox(width: 10),
                            ],
                            Expanded(
                              child: Text(
                                statusMsg,
                                style: TextStyle(
                                  fontSize: 13,
                                  fontWeight: FontWeight.w600,
                                  color: isError
                                      ? Colors.red[800]
                                      : (createdLink != null
                                          ? Colors.green[800]
                                          : Colors.blue[800]),
                                ),
                              ),
                            ),
                          ],
                        ),
                      ),
                    ],
                    if (createdLink != null &&
                        createdLink!.paymentUrl.isNotEmpty) ...[
                      const SizedBox(height: 12),
                      Container(
                        padding: const EdgeInsets.all(10),
                        decoration: BoxDecoration(
                          color: Colors.grey[100],
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(color: Colors.grey[300]!),
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            Center(
                              child: Container(
                                padding: const EdgeInsets.all(10),
                                decoration: BoxDecoration(
                                  color: Colors.white,
                                  borderRadius: BorderRadius.circular(10),
                                  border: Border.all(color: Colors.grey[300]!),
                                ),
                                child: QrImageView(
                                  data: createdLink!.paymentUrl,
                                  version: QrVersions.auto,
                                  size: 170,
                                  backgroundColor: Colors.white,
                                ),
                              ),
                            ),
                            const SizedBox(height: 6),
                            Text(
                              context.tr('pos_gw_qr_scan_hint'),
                              textAlign: TextAlign.center,
                              style: const TextStyle(
                                  fontSize: 11.5, color: Colors.black54),
                            ),
                            const SizedBox(height: 10),
                            Wrap(
                              spacing: 8,
                              runSpacing: 8,
                              children: [
                                OutlinedButton.icon(
                                  onPressed: () {
                                    Clipboard.setData(ClipboardData(
                                        text: createdLink!.paymentUrl));
                                    SnapMessageService.showSuccess(
                                      context,
                                      context.tr('pos_gw_copied'),
                                    );
                                  },
                                  icon: const Icon(Icons.copy, size: 16),
                                  label: Text(context.tr('pos_gw_copy_btn')),
                                ),
                                ElevatedButton.icon(
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: const Color(0xFF25D366),
                                    foregroundColor: Colors.white,
                                  ),
                                  onPressed: () {
                                    if (phoneCtrl.text.trim().isEmpty) {
                                      setDialogState(() {
                                        isError = true;
                                        statusMsg = context
                                            .tr('pos_gw_enter_phone_first');
                                      });
                                      return;
                                    }
                                    launchWhatsAppUrl(
                                      phoneCtrl.text.trim(),
                                      nameCtrl.text.trim(),
                                      createdLink!.paymentUrl,
                                    );
                                  },
                                  icon: const Icon(Icons.share, size: 16),
                                  label: Text(context.tr('pos_gw_send_wa_btn')),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ),
                    ],
                  ],
                ),
              ),
              actions: [
                if (createdLink == null)
                  ElevatedButton.icon(
                    style: ElevatedButton.styleFrom(
                      backgroundColor: Colors.teal,
                      foregroundColor: Colors.white,
                    ),
                    onPressed: isCreating ? null : generateLink,
                    icon: const Icon(Icons.bolt),
                    label: Text(context.tr('pos_gw_generate_now')),
                  ),
                TextButton(
                  onPressed: isCreating
                      ? null
                      : () => Navigator.of(ctx).pop(createdLink),
                  child: Text(
                    createdLink != null
                        ? context.tr('pos_gw_continue_print')
                        : context.tr('pos_gw_skip_print'),
                    style: const TextStyle(fontWeight: FontWeight.bold),
                  ),
                ),
              ],
            );
          },
        );
      },
    );
  }
}

class _ExtraDiscountInputField extends StatefulWidget {
  final PosProvider posProvider;
  final String cartScope;
  const _ExtraDiscountInputField({
    Key? key,
    required this.posProvider,
    this.cartScope = 'Sales',
  }) : super(key: key);

  @override
  State<_ExtraDiscountInputField> createState() =>
      _ExtraDiscountInputFieldState();
}

class _ExtraDiscountInputFieldState extends State<_ExtraDiscountInputField> {
  late TextEditingController _controller;

  @override
  void initState() {
    super.initState();
    final double extra =
        widget.posProvider.extraDiscountFor(widget.cartScope);
    _controller =
        TextEditingController(text: extra > 0 ? extra.toStringAsFixed(3) : '');
  }

  @override
  void didUpdateWidget(covariant _ExtraDiscountInputField oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (widget.posProvider.extraDiscountFor(widget.cartScope) == 0.0 &&
        _controller.text.isNotEmpty &&
        widget.posProvider.invoiceItemsFor(widget.cartScope).isEmpty) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted &&
            widget.posProvider.extraDiscountFor(widget.cartScope) == 0.0 &&
            widget.posProvider.invoiceItemsFor(widget.cartScope).isEmpty &&
            _controller.text.isNotEmpty) {
          _controller.clear();
        }
      });
    }
  }

  @override
  void dispose() {
    super.dispose();
    _controller.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(top: 8.0, bottom: 4.0),
      child: Row(
        children: [
          Expanded(
            child: SizedBox(
              height: 38,
              child: NumericMathBox(
                controller: _controller,
                decimalPlaces: 3,
                showMathToolbar: false,
                showCalcBadge: false,
                textAlign: TextAlign.center,
                style: const TextStyle(
                    fontSize: 13,
                    fontWeight: FontWeight.bold,
                    color: Colors.redAccent),
                decoration: InputDecoration(
                  hintText: '0.000',
                  contentPadding:
                      const EdgeInsets.symmetric(horizontal: 8, vertical: 8),
                  isDense: true,
                  prefixIcon: const Icon(Icons.local_offer,
                      size: 16, color: Colors.amber),
                  border: OutlineInputBorder(
                      borderRadius: BorderRadius.circular(8)),
                  focusedBorder: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(8),
                    borderSide:
                        const BorderSide(color: Colors.amber, width: 1.5),
                  ),
                ),
                onValueChanged: (val) {
                  widget.posProvider.setExtraDiscount(
                    val,
                    cartScope: widget.cartScope,
                  );
                },
              ),
            ),
          ),
          const SizedBox(width: 8),
          const Text(
            'خصم إضافي:',
            style: TextStyle(
                fontSize: 13,
                color: Colors.black87,
                fontWeight: FontWeight.w600),
          ),
        ],
      ),
    );
  }
}
