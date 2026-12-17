import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:provider/provider.dart';
import '../viewmodels/language_viewmodel.dart';
import '../providers/settings_provider.dart';
import '../providers/auth_provider.dart';
import '../core/localization/app_localizations.dart';
import '../models/language_model.dart';
import '../services/integrations/integration_service.dart';
import '../services/app_permission_service.dart';

class GeneralSettingsScreen extends StatefulWidget {
  const GeneralSettingsScreen({super.key});

  @override
  State<GeneralSettingsScreen> createState() => _GeneralSettingsScreenState();
}

class _GeneralSettingsScreenState extends State<GeneralSettingsScreen> with WidgetsBindingObserver {
  final AppPermissionService _permissionService = AppPermissionService();
  AppInstallPermissionStatus _installPermStatus = AppInstallPermissionStatus.readyFallback();
  bool _isLoading = true;

  bool _showNewInvoice = true;
  bool _showNewPurchase = true;
  bool _showCustomerSales = true;
  bool _showSupplierPurchases = true;
  bool _showCustomerReceipts = true;
  bool _showSupplierPayments = true;
  bool _showStockTake = true;
  bool _showWastage = true;
  bool _showWarehouseTransfers = true;
  bool _showNewWarehouseTransfer = true;
  bool _showDailyOrders = true;
  bool _showRecipes = true;
  bool _showBarcodePrinting = true;
  bool _showPaymentGatewayInvoices = true;
  bool _showTalabatOrders = true;
  bool _isTalabatConfiguredOnServer = false;
  bool _allowEditUnpostedInvoices = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _loadSettings();
    _refreshInstallPermissions();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      Provider.of<SettingsProvider>(context, listen: false).fetchSettings();
    });
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) {
      _refreshInstallPermissions();
    }
  }

  Future<void> _refreshInstallPermissions() async {
    final status = await _permissionService.getStatus();
    if (mounted) {
      setState(() => _installPermStatus = status);
    }
  }

  Future<void> _requestInstallTrustPermissions() async {
    final status = await _permissionService.requestSupportAndCheckInstall();
    if (!status.canRequestPackageInstalls) {
      await _permissionService.requestInstallPackagesPermission();
    }
    await _refreshInstallPermissions();
  }

  Future<void> _loadSettings() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      setState(() {
        _showNewInvoice = prefs.getBool('show_new_invoice') ?? true;
        _showNewPurchase = prefs.getBool('show_new_purchase') ?? true;
        _showCustomerSales = prefs.getBool('show_customer_sales') ?? true;
        _showSupplierPurchases = prefs.getBool('show_supplier_purchases') ?? true;
        _showCustomerReceipts = prefs.getBool('show_customer_receipts') ?? true;
        _showSupplierPayments = prefs.getBool('show_supplier_payments') ?? true;
        _showStockTake = prefs.getBool('show_stocktake') ?? true;
        _showWastage = prefs.getBool('show_wastage') ?? true;
        _showWarehouseTransfers = prefs.getBool('show_warehouse_transfers') ?? true;
        _showNewWarehouseTransfer =
            prefs.getBool('show_new_warehouse_transfer') ?? true;
        _showDailyOrders = prefs.getBool('show_daily_orders') ?? true;
        _showRecipes = prefs.getBool('show_recipes') ?? true;
        _showBarcodePrinting = prefs.getBool('show_barcode_printing') ?? true;
        _showPaymentGatewayInvoices = prefs.getBool('show_payment_gateway_invoices') ?? true;
        _showTalabatOrders = prefs.getBool('show_talabat_orders') ?? true;
        _allowEditUnpostedInvoices = prefs.getBool('pref_allow_edit_unposted_invoices') ?? false;
        _isLoading = false;
      });
      final summary = await IntegrationPosService().fetchProvidersSummary();
      if (mounted) {
        setState(() {
          _isTalabatConfiguredOnServer = summary['isTalabatConfigured'] == true;
        });
      }
    } catch (e) {
      setState(() {
        _isLoading = false;
      });
    }
  }

  Future<void> _saveBoolSetting(String key, bool value) async {
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setBool(key, value);
      setState(() {
        switch (key) {
          case 'show_new_invoice':
            _showNewInvoice = value;
            break;
          case 'show_new_purchase':
            _showNewPurchase = value;
            break;
          case 'show_customer_sales':
            _showCustomerSales = value;
            break;
          case 'show_supplier_purchases':
            _showSupplierPurchases = value;
            break;
          case 'show_customer_receipts':
            _showCustomerReceipts = value;
            break;
          case 'show_supplier_payments':
            _showSupplierPayments = value;
            break;
          case 'show_stocktake':
            _showStockTake = value;
            break;
          case 'show_wastage':
            _showWastage = value;
            break;
          case 'show_warehouse_transfers':
            _showWarehouseTransfers = value;
            break;
          case 'show_new_warehouse_transfer':
            _showNewWarehouseTransfer = value;
            break;
          case 'show_daily_orders':
            _showDailyOrders = value;
            break;
          case 'show_recipes':
            _showRecipes = value;
            break;
          case 'show_barcode_printing':
            _showBarcodePrinting = value;
            break;
          case 'show_payment_gateway_invoices':
            _showPaymentGatewayInvoices = value;
            break;
          case 'show_talabat_orders':
            _showTalabatOrders = value;
            break;
          case 'pref_allow_edit_unposted_invoices':
            _allowEditUnpostedInvoices = value;
            break;
        }
      });
    } catch (e) {
      // Ignore
    }
  }

  @override
  Widget build(BuildContext context) {
    final authProvider = Provider.of<AuthProvider>(context);
    if (!authProvider.isAdmin) {
      return Scaffold(
        appBar: AppBar(title: Text(context.tr('settings'))),
        body: Center(
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              const Icon(Icons.admin_panel_settings_outlined, size: 72, color: Colors.redAccent),
              const SizedBox(height: 16),
              const Text('غير مسموح بالوصول: هذه الشاشة مخصصة للمدير (Admin) فقط',
                  style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold, color: Colors.black87)),
              const SizedBox(height: 16),
              ElevatedButton(
                onPressed: () => Navigator.pop(context),
                child: const Text('الرجوع'),
              ),
            ],
          ),
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(context.tr('settings')),
        centerTitle: true,
        flexibleSpace: Container(
          decoration: const BoxDecoration(
            gradient: LinearGradient(
              colors: [Colors.green, Colors.teal],
              begin: Alignment.topLeft,
              end: Alignment.bottomRight,
            ),
          ),
        ),
      ),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator(color: Colors.green))
          : Directionality(
              textDirection: TextDirection.rtl,
              child: Center(
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 700),
                  child: ListView(
                    padding: const EdgeInsets.all(20.0),
                    children: [
                      Text(
                    context.tr('language'),
                    style: const TextStyle(
                      fontSize: 20,
                      fontWeight: FontWeight.bold,
                      color: Colors.teal,
                    ),
                  ),
                  const SizedBox(height: 16),
                  Consumer<LanguageViewModel>(
                    builder: (context, langVm, child) {
                      return Row(
                        mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                        children: LanguageModel.supportedLanguages.map((lang) {
                          final isSelected = langVm.appLocale.languageCode == lang.languageCode;
                          return ChoiceChip(
                            label: Text(
                              lang.languageCode == 'ar' ? context.tr('arabic') : context.tr('english'),
                              style: TextStyle(
                                color: isSelected ? Colors.white : Colors.black87,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                            selected: isSelected,
                            selectedColor: Colors.teal,
                            onSelected: (selected) {
                              if (selected) {
                                langVm.changeLanguage(lang.languageCode);
                              }
                            },
                          );
                        }).toList(),
                      );
                    },
                  ),
                  const SizedBox(height: 32),
                  const Divider(),
                  const SizedBox(height: 16),
                  Text(
                    context.tr('settings_home_modules_title'),
                    style: const TextStyle(
                      fontSize: 20,
                      fontWeight: FontWeight.bold,
                      color: Colors.teal,
                    ),
                  ),
                  const SizedBox(height: 8),
                  Text(
                    context.tr('settings_home_modules_desc'),
                    style: const TextStyle(
                      fontSize: 14,
                      color: Colors.grey,
                    ),
                  ),
                  const SizedBox(height: 16),
                  SwitchListTile(
                    title: Text(context.tr('home_classic_new_invoice')),
                    value: _showNewInvoice,
                    onChanged: (val) => _saveBoolSetting('show_new_invoice', val),
                    activeColor: Colors.teal,
                  ),
                  SwitchListTile(
                    title: Text(context.tr('home_premium_customer_sales')),
                    value: _showCustomerSales,
                    onChanged: (val) => _saveBoolSetting('show_customer_sales', val),
                    activeColor: Colors.teal,
                  ),
                  SwitchListTile(
                    title: Text(context.tr('home_classic_new_purchase')),
                    value: _showNewPurchase,
                    onChanged: (val) => _saveBoolSetting('show_new_purchase', val),
                    activeColor: Colors.teal,
                  ),
                  SwitchListTile(
                    title: Text(context.tr('home_premium_supplier_purchases')),
                    value: _showSupplierPurchases,
                    onChanged: (val) => _saveBoolSetting('show_supplier_purchases', val),
                    activeColor: Colors.teal,
                  ),
                  SwitchListTile(
                    title: Text(context.tr('home_premium_customer_receipts')),
                    value: _showCustomerReceipts,
                    onChanged: (val) => _saveBoolSetting('show_customer_receipts', val),
                    activeColor: Colors.teal,
                  ),
                  SwitchListTile(
                    title: Text(context.tr('home_premium_supplier_payments')),
                    value: _showSupplierPayments,
                    onChanged: (val) => _saveBoolSetting('show_supplier_payments', val),
                    activeColor: Colors.teal,
                  ),
                  SwitchListTile(
                    title: Text(context.tr('home_classic_stocktake')),
                    value: _showStockTake,
                    onChanged: (val) => _saveBoolSetting('show_stocktake', val),
                    activeColor: Colors.teal,
                  ),
                  SwitchListTile(
                    title: Text(context.tr('home_classic_wastage')),
                    value: _showWastage,
                    onChanged: (val) => _saveBoolSetting('show_wastage', val),
                    activeColor: Colors.teal,
                  ),
                  if (Provider.of<AuthProvider>(context).isAdmin ||
                      Provider.of<AuthProvider>(context).canViewWarehouseTransfers)
                    SwitchListTile(
                      title: Text(context.tr('settings_show_warehouse_transfers')),
                      value: _showWarehouseTransfers,
                      onChanged: (val) => _saveBoolSetting('show_warehouse_transfers', val),
                      activeColor: Colors.teal,
                    ),
                  if (Provider.of<AuthProvider>(context).isAdmin ||
                      Provider.of<AuthProvider>(context).canAddWarehouseTransfer)
                    SwitchListTile(
                      title: Text(context.tr('settings_show_new_warehouse_transfer')),
                      value: _showNewWarehouseTransfer,
                      onChanged: (val) => _saveBoolSetting('show_new_warehouse_transfer', val),
                      activeColor: Colors.teal,
                    ),
                  if (Provider.of<SettingsProvider>(context).enableDailyOrders)
                    SwitchListTile(
                      title: Text(context.tr('home_daily_orders')),
                      value: _showDailyOrders,
                      onChanged: (val) => _saveBoolSetting('show_daily_orders', val),
                      activeColor: Colors.teal,
                    ),
                  if (Provider.of<SettingsProvider>(context).isProductionMode)
                    SwitchListTile(
                      title: Text(context.tr('home_recipes')),
                      value: _showRecipes,
                      onChanged: (val) => _saveBoolSetting('show_recipes', val),
                      activeColor: Colors.teal,
                    ),
                  SwitchListTile(
                    title: Text(context.tr('settings_show_barcode_print')),
                    value: _showBarcodePrinting,
                    onChanged: (val) => _saveBoolSetting('show_barcode_printing', val),
                    activeColor: Colors.teal,
                  ),
                  if (Provider.of<SettingsProvider>(context).hasAnyPaymentGatewayEnabled)
                    SwitchListTile(
                      secondary: const Icon(Icons.payment_rounded, color: Colors.indigo),
                      title: Text(context.tr('settings_payment_gateways_title')),
                      subtitle: Text(context.tr('settings_payment_gateways_desc')),
                      value: _showPaymentGatewayInvoices,
                      onChanged: (val) => _saveBoolSetting('show_payment_gateway_invoices', val),
                      activeColor: Colors.indigo,
                    ),
                  if (Provider.of<SettingsProvider>(context).enableTalabatIntegration && _isTalabatConfiguredOnServer)
                    SwitchListTile(
                      secondary: const Icon(Icons.delivery_dining_rounded, color: Colors.deepOrange),
                      title: Text(context.tr('settings_talabat_orders_title')),
                      subtitle: Text(context.tr('settings_talabat_orders_desc')),
                      value: _showTalabatOrders,
                      onChanged: (val) => _saveBoolSetting('show_talabat_orders', val),
                      activeColor: Colors.deepOrange,
                    ),
                  const SizedBox(height: 16),
                  const Divider(),
                  const SizedBox(height: 8),
                  SwitchListTile(
                    secondary: const Icon(Icons.edit_document, color: Colors.teal),
                    title: Text(
                      context.tr('settings_allow_edit_unposted_invoices'),
                      style: const TextStyle(fontWeight: FontWeight.bold),
                    ),
                    subtitle: Text(
                      context.tr('settings_allow_edit_unposted_invoices_desc'),
                      style: const TextStyle(fontSize: 12, color: Colors.grey),
                    ),
                    value: _allowEditUnpostedInvoices,
                    onChanged: (val) => _saveBoolSetting('pref_allow_edit_unposted_invoices', val),
                    activeColor: Colors.teal,
                  ),
                  if (_permissionService.isAndroid) ...[
                    const SizedBox(height: 12),
                    const Divider(),
                    const SizedBox(height: 8),
                    ListTile(
                      leading: Icon(
                        _installPermStatus.isReadyToInstall
                            ? Icons.verified_user_rounded
                            : Icons.security_update_warning_rounded,
                        color: _installPermStatus.isReadyToInstall ? Colors.green : Colors.orange,
                      ),
                      title: Text(
                        context.tr('settings_install_trust_title'),
                        style: const TextStyle(fontWeight: FontWeight.bold),
                      ),
                      subtitle: Text(
                        _installPermStatus.isReadyToInstall
                            ? context.tr('settings_install_trust_ready')
                            : context.tr('settings_install_trust_needed'),
                        style: TextStyle(
                          fontSize: 12,
                          color: _installPermStatus.isReadyToInstall ? Colors.green.shade700 : Colors.orange.shade800,
                        ),
                      ),
                      trailing: _installPermStatus.isReadyToInstall
                          ? const Icon(Icons.check_circle, color: Colors.green)
                          : ElevatedButton(
                              onPressed: _requestInstallTrustPermissions,
                              style: ElevatedButton.styleFrom(
                                backgroundColor: Colors.orange.shade700,
                                foregroundColor: Colors.white,
                              ),
                              child: Text(context.tr('update_perm_grant_btn')),
                            ),
                      onTap: _requestInstallTrustPermissions,
                    ),
                  ],
                ],
              ),
            ),
          ),
        ),
    );
  }
}
