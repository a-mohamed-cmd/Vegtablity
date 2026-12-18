import 'dart:convert';
import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:vegtablity_app/controls/numeric_math_box.dart';
import 'package:vegtablity_app/controls/save_print_action_icon.dart';
import 'package:vegtablity_app/core/localization/app_localizations.dart';
import 'package:vegtablity_app/providers/auth_provider.dart';
import 'package:vegtablity_app/providers/pos_provider.dart';
import 'package:vegtablity_app/providers/settings_provider.dart';
import 'package:vegtablity_app/providers/shift_provider.dart';
import 'package:vegtablity_app/screens/inventory/warehouse_transfer_screen.dart';
import 'package:vegtablity_app/screens/pos_screen.dart';
import 'package:vegtablity_app/services/api_service.dart';
import 'package:vegtablity_app/services/printer_service.dart';
import 'package:vegtablity_app/viewmodels/language_viewmodel.dart';
import 'package:vegtablity_app/viewmodels/sync_viewmodel.dart';
import 'package:vegtablity_app/viewmodels/warehouse_transfer_viewmodel.dart';

class _MockAdapter implements HttpClientAdapter {
  final List<Map<String, dynamic>> products = [
    {
      'ProductID': 10,
      'ProductName': 'طماطم',
      'Barcode': '1001',
      'SalePrice': 1.250,
      'PurchasePrice': 0.800,
      'UnitName': 'كيلو',
      'StockQuantity': 10.0,
      'CatName': 'خضار',
      'ProductType': 1,
    },
    {
      'ProductID': 20,
      'ProductName': 'خيار',
      'Barcode': '1002',
      'SalePrice': 0.900,
      'PurchasePrice': 0.500,
      'UnitName': 'كيلو',
      'StockQuantity': 15.0,
      'CatName': 'خضار',
      'ProductType': 1,
    },
    {
      'ProductID': 30,
      'ProductName': 'تفاح',
      'Barcode': '1003',
      'SalePrice': 1.500,
      'PurchasePrice': 1.000,
      'UnitName': 'كيلو',
      'StockQuantity': 8.0,
      'CatName': 'فواكه',
      'ProductType': 2,
    },
    {
      'ProductID': 40,
      'ProductName': 'دقيق خام',
      'Barcode': '1004',
      'SalePrice': 0.000,
      'PurchasePrice': 0.400,
      'UnitName': 'كيلو',
      'StockQuantity': 12.0,
      'CatName': 'مواد خام',
      'ProductType': 0,
    },
  ];
  int nextId = 100;
  Map<String, dynamic>? lastSavedInvoicePayload;

  @override
  void close({bool force = false}) {}

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    dynamic data;
    int status = 200;
    final path = options.path;
    if (path.contains('/products/quick-add')) {
      final rawBody = options.data as Map;
      final pid = nextId++;
      products.add({
        'ProductID': pid,
        'ProductName': rawBody['ProductName'],
        'Barcode': rawBody['Barcode'],
        'SalePrice': rawBody['SalePrice'],
        'PurchasePrice': rawBody['PurchasePrice'],
        'UnitName': 'حبة',
        'StockQuantity': 0.0,
        'CatName': null,
        'ProductType': rawBody['ProductType'] ?? 1,
      });
      data = {'ProductID': pid, 'message': 'ok'};
    } else if (path.contains('/products/for-sales') ||
        path.contains('/products/for-purchase') ||
        path.contains('/products/for-recipe-ingredients') ||
        path == '/products') {
      data = products;
    } else if (path.contains('/products/pricing-for-invoice')) {
      final pid = int.tryParse(options.queryParameters['product_id']?.toString() ?? '') ?? 10;
      final found = products.firstWhere(
        (p) => p['ProductID'] == pid,
        orElse: () => products.first,
      );
      data = {
        'ProductID': found['ProductID'],
        'Barcode': found['Barcode'],
        'ProductName': found['ProductName'],
        'UnitName': found['UnitName'],
        'DefaultSalePrice': found['SalePrice'],
        'CostPrice': found['PurchasePrice'],
        'QuotedPrice': null,
        'ResolvedPrice': options.queryParameters['inv_type'] == 'Purchase'
            ? found['PurchasePrice']
            : found['SalePrice'],
        'PriceSource': 'Products',
        'PolicyApplied': options.queryParameters['inv_type'] ?? 'Sales',
      };
    } else if (path.contains('/discounts/pos/active')) {
      data = [];
    } else if (path.contains('/settings/payment-accounts')) {
      data = [
        {'AccountID': 1, 'AccountName': 'الصندوق الرئيسي', 'AccountCode': '110101'}
      ];
    } else if (path.contains('/settings/company')) {
      data = {
        'CompanyName': 'Test',
        'CurrencySymbol': 'KWD',
        'DeliverySystemMode': 'temp_order',
      };
    } else if (path.contains('/inventory-costing-settings')) {
      data = {};
    } else if (path.contains('/sales/invoice')) {
      if (options.data is Map) {
        lastSavedInvoicePayload =
            Map<String, dynamic>.from(options.data as Map);
      }
      data = {'InvID': 555, 'message': 'saved'};
    } else if (path.contains('/warehouses')) {
      data = [
        {'WarehouseID': 1, 'WarehouseName': 'المستودع الرئيسي'},
        {'WarehouseID': 2, 'WarehouseName': 'مستودع الفرع'},
      ];
    } else if (path.contains('/transfers/product-cost')) {
      data = {'ResolvedCost': 0.800, 'UnitCost': 0.800, 'StockQuantity': 10.0};
    } else if (path.endsWith('/transfers') || path.endsWith('/transfers/')) {
      data = {'TransferID': 77, 'message': 'saved'};
    } else if (path.contains('/transfers/77')) {
      data = {
        'TransferID': 77,
        'TransferNumber': 'TRF-0077',
        'TransferDate': '2026-12-17',
        'FromWarehouseID': 1,
        'ToWarehouseID': 2,
        'IsPosted': false,
        'Notes': '',
        'Details': [
          {
            'ProductID': 20,
            'ProductName': 'خيار',
            'Barcode': '1002',
            'UnitName': 'كيلو',
            'ProductType': 1,
            'Quantity': 2.0,
            'UnitCost': 0.800,
            'AvailableQtyInFromWarehouse': 15.0,
          },
        ],
      };
    } else if (path.contains('/shifts/active')) {
      data = {'ShiftID': 1, 'IsOpen': true};
    } else {
      data = {};
    }
    final bytes = utf8.encode(json.encode(data));
    return ResponseBody.fromBytes(
      bytes,
      status,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }
}

Widget _wrapWithProviders(Widget child, ApiService api) {
  return MultiProvider(
    providers: [
      Provider<ApiService>.value(value: api),
      ChangeNotifierProvider<AuthProvider>(create: (_) => AuthProvider(api)),
      ChangeNotifierProvider<PrinterService>(create: (_) => PrinterService(api)),
      ChangeNotifierProvider<PosProvider>(create: (_) => PosProvider(api)),
      ChangeNotifierProvider<SettingsProvider>(create: (_) => SettingsProvider(api)),
      ChangeNotifierProvider<ShiftProvider>(create: (_) => ShiftProvider(api)),
      ChangeNotifierProvider<SyncViewModel>(create: (_) => SyncViewModel(api)),
      ChangeNotifierProvider<WarehouseTransferViewModel>(
          create: (_) => WarehouseTransferViewModel(api)),
      ChangeNotifierProvider<LanguageViewModel>(create: (_) => LanguageViewModel()),
    ],
    child: MaterialApp(
      locale: const Locale('ar'),
      localizationsDelegates: const [
        AppLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      supportedLocales: const [Locale('ar'), Locale('en')],
      home: child,
    ),
  );
}

Future<void> _pumpUntil(
  WidgetTester tester,
  bool Function() condition, {
  int maxSteps = 30,
}) async {
  for (int i = 0; i < maxSteps; i++) {
    if (condition()) break;
    await tester.runAsync(
        () => Future<void>.delayed(const Duration(milliseconds: 50)));
    await tester.pump();
  }
  await tester.pumpAndSettle();
}

void main() {
  setUpAll(() {
    TestWidgetsFlutterBinding.ensureInitialized();
    const sunmiChannel = MethodChannel('sunmi_printer_plus');
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(sunmiChannel, (call) async => null);
    const permChannel = MethodChannel('com.vegtablity/app_permissions');
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(permChannel, (call) async => 'TestDevice');
  });
  testWidgets('POS Sales: quick add -> add another item -> delete item updates UI',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({});
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(const PosScreen(type: 'Sales'), api));
    await tester.pumpAndSettle();

    // Open catalog
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();

    // Quick-add new product
    await tester.tap(find.byIcon(Icons.add_circle_outline_rounded));
    await tester.pumpAndSettle();

    await tester.enterText(find.widgetWithText(TextField, 'اسم الصنف *'), 'صنف جديد اختبار');
    await tester.tap(find.text('حفظ وإضافة'));
    await tester.pumpAndSettle();

    // Add another existing item in catalog
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();

    // Return to PosScreen
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('صنف جديد اختبار'), findsOneWidget);
    expect(find.text('طماطم'), findsOneWidget);

    // Delete first item
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();

    expect(find.text('صنف جديد اختبار'), findsNothing);
    expect(find.text('طماطم'), findsOneWidget);

    // Re-open catalog and add another item to confirm UI still updates cleanly
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('خيار'), findsOneWidget);
    expect(find.text('طماطم'), findsOneWidget);

    // Focus qty editor of first item then delete it
    await tester.tap(find.byType(TextField).at(1));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsOneWidget);

    // Edit quantity & submit Enter before finishing order
    await tester.enterText(find.byType(TextField).at(1), '3');
    await tester.testTextInput.receiveAction(TextInputAction.done);
    await tester.pumpAndSettle();

    // Now FINISH ORDER (إنهاء الطلب) -> Pay & Print
    await tester.tap(find.byIcon(Icons.check_circle_outline_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.payment));
    await _pumpUntil(
      tester,
      () => find.text('خيار').evaluate().isEmpty,
    );
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();

    // Cart should be cleared after finishing invoice
    expect(find.text('خيار'), findsNothing);

    // New invoice: open catalog scanner and add items (including previously focused item)
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('خيار'), findsOneWidget);

    // Delete first item in the new invoice
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsOneWidget);
  });

  testWidgets('POS Purchase: quick add -> add another item -> delete item updates UI',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({});
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(
      Scaffold(
        body: Builder(
          builder: (hostCtx) => Center(
            child: ElevatedButton(
              onPressed: () {
                Navigator.of(hostCtx).push(
                  MaterialPageRoute<void>(
                    builder: (_) => const PosScreen(type: 'Purchase'),
                  ),
                );
              },
              child: const Text('شاشة الموردين - فاتورة شراء'),
            ),
          ),
        ),
      ),
      api,
    ));
    await tester.pumpAndSettle();
    await tester.tap(find.text('شاشة الموردين - فاتورة شراء'));
    await tester.pumpAndSettle();

    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();

    await tester.tap(find.byIcon(Icons.add_circle_outline_rounded));
    await tester.pumpAndSettle();

    await tester.enterText(find.widgetWithText(TextField, 'اسم الصنف *'), 'مادة خام جديدة');
    await tester.tap(find.text('حفظ وإضافة'));
    await tester.pumpAndSettle();

    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();

    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('مادة خام جديدة'), findsOneWidget);
    expect(find.text('طماطم'), findsOneWidget);

    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();

    expect(find.text('مادة خام جديدة'), findsNothing);
    expect(find.text('طماطم'), findsOneWidget);

    // AppBar Save button -> opens Payment Sheet -> tap Save & Print -> clears cart & returns to Suppliers screen
    await tester.tap(find.byType(SavePrintActionIcon));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.save_alt));
    await _pumpUntil(
      tester,
      () => find.text('شاشة الموردين - فاتورة شراء').evaluate().isNotEmpty,
    );

    expect(find.text('شاشة الموردين - فاتورة شراء'), findsOneWidget);
    expect(find.text('طماطم'), findsNothing);

    // Re-enter Purchase from Suppliers -> Add from catalog -> Delete updates UI
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();
    await tester.tap(find.text('شاشة الموردين - فاتورة شراء'));
    await tester.pumpAndSettle();

    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('خيار'), findsOneWidget);

    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsOneWidget);
  });

  testWidgets('POS Tablet Sales: finish order -> extra discount reset -> new invoice catalog add & delete',
      (tester) async {
    tester.view.physicalSize = const Size(1100, 800);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({});
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(const PosScreen(type: 'Sales'), api));
    await tester.pumpAndSettle();

    // Add item from catalog
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsOneWidget);

    // Finish order on tablet side panel
    await tester.tap(find.byIcon(Icons.payment_rounded));
    await _pumpUntil(
      tester,
      () => find.text('طماطم').evaluate().isEmpty,
    );
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);

    // Add new items for new invoice & delete
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();
    expect(find.text('خيار'), findsOneWidget);

    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('خيار'), findsNothing);
  });

  testWidgets('WarehouseTransferScreen: catalog picker shows ChoiceChip categories',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({
      'selected_warehouse_id': 1,
      'token': 'test-token',
      'username': 'admin',
      'role_name': 'admin',
      'can_add_warehouse_transfer': true,
    });
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(
      _wrapWithProviders(const WarehouseTransferScreen(), api),
    );
    await tester.pumpAndSettle();
    final ctx = tester.element(find.byType(WarehouseTransferScreen));
    ctx.read<ShiftProvider>();
    await tester.runAsync(
        () => ctx.read<WarehouseTransferViewModel>().loadWarehouses());
    await tester.runAsync(
        () => Future<void>.delayed(const Duration(milliseconds: 100)));
    await tester.pumpAndSettle();

    // Open catalog picker in WarehouseTransferScreen
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();

    expect(find.byType(ChoiceChip), findsWidgets);
    expect(find.text('خضار'), findsWidgets);
    expect(find.text('فواكه'), findsWidgets);

    // Filter by category ChoiceChip 'فواكه'
    await tester.tap(find.widgetWithText(ChoiceChip, 'فواكه'));
    await tester.pumpAndSettle();
    expect(find.text('تفاح'), findsOneWidget);
    expect(find.text('طماطم'), findsNothing);
  });

  testWidgets(
      'POS Sales & Purchase with Partner: math overlay active -> finish order -> new order catalog add & delete updates UI immediately',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({'selected_warehouse_id': 1});
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(
      const PosScreen(
        type: 'Sales',
        partner: {'PartnerID': 1, 'PartnerName': 'عميل اختبار'},
      ),
      api,
    ));
    await tester.pumpAndSettle();

    // Order #1: add item via CatalogScannerPickerPage
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsOneWidget);

    // Focus qty NumericMathBox (triggers toolbar overlay) and keep focus before Checkout
    await tester.tap(find.byType(TextField).at(1));
    await tester.enterText(find.byType(TextField).at(1), '2');
    await tester.pumpAndSettle();

    // Finish Order #1
    await tester.tap(find.byIcon(Icons.check_circle_outline_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.payment));
    await _pumpUntil(
      tester,
      () => find.text('طماطم').evaluate().isEmpty,
    );
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);

    // Order #2 on the SAME PosScreen: add items via CatalogScannerPickerPage
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('تفاح'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('تفاح'), findsOneWidget);

    // Delete item in Order #2 -> UI updates immediately
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('تفاح'), findsOneWidget);
  });

  testWidgets(
      'POS Purchase with Partner: edit price & qty -> finish order -> new order catalog add & delete updates UI immediately',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({'selected_warehouse_id': 1});
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(
      Scaffold(
        body: Builder(
          builder: (hostCtx) => Center(
            child: ElevatedButton(
              onPressed: () {
                Navigator.of(hostCtx).push(
                  MaterialPageRoute<void>(
                    builder: (_) => const PosScreen(
                      type: 'Purchase',
                      partner: {'PartnerID': 5, 'PartnerName': 'مورد اختبار'},
                    ),
                  ),
                );
              },
              child: const Text('اختيار المورد'),
            ),
          ),
        ),
      ),
      api,
    ));
    await tester.pumpAndSettle();
    await tester.tap(find.text('اختيار المورد'));
    await tester.pumpAndSettle();

    // Order #1: add item via CatalogScannerPickerPage
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsOneWidget);

    // Edit price inline via Purchase _InlinePriceEditor (at(0)) and quantity (at(1))
    await tester.tap(find.byType(NumericMathBox).at(0));
    await tester.enterText(find.byType(NumericMathBox).at(0), '1.250');
    await tester.testTextInput.receiveAction(TextInputAction.next);
    await tester.pumpAndSettle();

    // Focus qty NumericMathBox and edit quantity
    await tester.tap(find.byType(NumericMathBox).at(1));
    await tester.enterText(find.byType(NumericMathBox).at(1), '3');
    await tester.pumpAndSettle();

    // AppBar Save button -> opens Payment Sheet -> Save & Print Purchase Order #1 -> pops back to Suppliers screen & clears cart
    await tester.tap(find.byType(SavePrintActionIcon));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.save_alt));
    await _pumpUntil(
      tester,
      () => find.text('اختيار المورد').evaluate().isNotEmpty,
    );
    expect(find.text('اختيار المورد'), findsOneWidget);
    expect(find.text('طماطم'), findsNothing);

    // Re-enter Purchase for Order #2: add items via CatalogScannerPickerPage
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();
    await tester.tap(find.text('اختيار المورد'));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('تفاح'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('تفاح'), findsOneWidget);

    // Delete item in Purchase Order #2 -> UI updates immediately
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('تفاح'), findsOneWidget);
  });

  testWidgets(
      'WarehouseTransferScreen: catalog add -> edit qty -> delete -> save -> catalog add & delete updates UI immediately',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({
      'selected_warehouse_id': 1,
      'active_shift_id': 1,
      'token': 'test-token',
      'username': 'admin',
      'role_name': 'admin',
      'can_add_warehouse_transfer': true,
      'can_edit_warehouse_transfer': true,
      'can_print_warehouse_transfer': false,
    });
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(
      _wrapWithProviders(const WarehouseTransferScreen(), api),
    );
    await tester.pumpAndSettle();
    final ctx = tester.element(find.byType(WarehouseTransferScreen));
    ctx.read<ShiftProvider>();
    await tester.runAsync(
        () => ctx.read<WarehouseTransferViewModel>().loadWarehouses());
    await tester.runAsync(
        () => Future<void>.delayed(const Duration(milliseconds: 100)));
    await tester.pumpAndSettle();

    // Add 2 items via CatalogScannerPickerPage
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة للعربة'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('خيار'), findsOneWidget);

    // Delete first item while qty field may be interacted with
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsOneWidget);

    // Re-open catalog and add item again, then edit quantity and save
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('تفاح'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة للعربة'));
    await tester.pumpAndSettle();
    expect(find.text('تفاح'), findsOneWidget);

    // Save draft transfer -> cleans & rebuilds screen for next transfer
    await tester.tap(find.byIcon(Icons.save_rounded));
    await _pumpUntil(
      tester,
      () => find.text('خيار').evaluate().isEmpty,
    );
    await tester.pump(const Duration(seconds: 5));
    await tester.pumpAndSettle();
    expect(find.text('خيار'), findsNothing);

    // Add 2 items & delete after save+rebuild -> UI must still update immediately
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('تفاح'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة للعربة'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('تفاح'), findsOneWidget);

    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('تفاح'), findsOneWidget);
  });

  testWidgets(
      'POS Sales with Delivery Card: open DeliveryInfoPage -> save -> return -> add & finish -> new order updates UI immediately',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({
      'selected_warehouse_id': 1,
      'cached_delivery_system_mode': 'temp_order',
    });
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(
      const PosScreen(type: 'Sales'),
      api,
    ));
    await tester.pumpAndSettle();

    // Open Delivery Card -> DeliveryInfoPage
    await tester.tap(find.byIcon(Icons.add_location_alt_rounded));
    await tester.pumpAndSettle();

    // Enter customer name & phone, then save and return to Sales
    await tester.enterText(
      find.byType(TextField).at(1),
      'عميل توصيل اختبار',
    );
    await tester.tap(find.byIcon(Icons.check_rounded));
    await tester.pumpAndSettle();

    expect(find.textContaining('عميل توصيل اختبار'), findsOneWidget);

    // Add item from catalog -> delete -> add again -> finish order
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('خيار'), findsOneWidget);

    // Delete one item right after returning from Delivery Card
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsOneWidget);

    // Finish Order #1 (rebuilds Sales screen cleanly)
    await tester.tap(find.byIcon(Icons.check_circle_outline_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.payment));
    await _pumpUntil(
      tester,
      () => find.textContaining('عميل توصيل اختبار').evaluate().isEmpty,
    );

    expect(find.text('خيار'), findsNothing);
    expect(find.textContaining('عميل توصيل اختبار'), findsNothing);
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();

    // Order #2: add items & delete -> UI updates immediately
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('تفاح'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('تفاح'), findsOneWidget);

    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('تفاح'), findsOneWidget);
  });

  testWidgets(
      'CatalogScannerPickerPage displays dynamic ProductType badges from API',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({
      'selected_warehouse_id': 1,
      'active_shift_id': 1,
      'token': 'test-token',
      'username': 'admin',
      'role_name': 'admin',
      'can_add_warehouse_transfer': true,
    });
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(
      _wrapWithProviders(const WarehouseTransferScreen(), api),
    );
    await tester.pumpAndSettle();
    final ctx = tester.element(find.byType(WarehouseTransferScreen));
    await tester.runAsync(
        () => ctx.read<WarehouseTransferViewModel>().loadWarehouses());
    await tester.runAsync(
        () => Future<void>.delayed(const Duration(milliseconds: 100)));
    await tester.pumpAndSettle();

    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();

    expect(find.text('عادي'), findsWidgets);
    expect(find.text('منتج مصنّع'), findsOneWidget);
    expect(find.text('مادة خام'), findsNothing);

    final rawChip = find.widgetWithText(FilterChip, 'مادة خام (1)');
    await tester.ensureVisible(rawChip);
    await tester.tap(rawChip);
    await tester.pumpAndSettle();
    expect(find.text('مادة خام'), findsOneWidget);
  });

  testWidgets(
      'POS Purchase: supplier invoice ReferenceNo uses hint only and sends ReferenceNo in save payload & pre-fills on edit',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({'selected_warehouse_id': 1});
    final api = ApiService();
    final mockAdapter = _MockAdapter();
    api.dio.httpClientAdapter = mockAdapter;

    await tester.pumpWidget(_wrapWithProviders(
      Scaffold(
        body: Builder(
          builder: (hostCtx) => Center(
            child: ElevatedButton(
              onPressed: () {
                Navigator.of(hostCtx).push(
                  MaterialPageRoute<void>(
                    builder: (_) => const PosScreen(
                      type: 'Purchase',
                      partner: {'PartnerID': 5, 'PartnerName': 'مورد اختبار'},
                    ),
                  ),
                );
              },
              child: const Text('فتح المشتريات'),
            ),
          ),
        ),
      ),
      api,
    ));
    await tester.pumpAndSettle();
    await tester.tap(find.text('فتح المشتريات'));
    await tester.pumpAndSettle();

    final refFieldFinder = find.byWidgetPredicate(
      (w) =>
          w is TextField &&
          w.decoration?.hintText == 'رقم فاتورة المورد' &&
          w.decoration?.labelText == null &&
          w.decoration?.label == null,
    );
    expect(refFieldFinder, findsOneWidget);

    await tester.enterText(refFieldFinder, 'SUP-2026-99');
    await tester.pumpAndSettle();

    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();

    await tester.tap(find.byType(SavePrintActionIcon));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.save_alt));
    await _pumpUntil(
      tester,
      () =>
          mockAdapter.lastSavedInvoicePayload != null &&
          find.text('فتح المشتريات').evaluate().isNotEmpty,
    );
    expect(mockAdapter.lastSavedInvoicePayload?['ReferenceNo'], 'SUP-2026-99');

    // Verify editingInvoice pre-fills ReferenceNo
    await tester.pumpWidget(
      KeyedSubtree(
        key: const ValueKey('edit_purchase_ref_test'),
        child: _wrapWithProviders(
          const PosScreen(
            type: 'Purchase',
            editingInvoice: {
              'InvID': 555,
              'PartnerID': 5,
              'PartnerName': 'مورد اختبار',
              'ReferenceNo': 'OLD-REF-77',
              'PaidAmount': 0,
              'Details': [],
            },
          ),
          api,
        ),
      ),
    );
    await tester.pumpAndSettle();
    final editRefField = tester.widget<TextField>(refFieldFinder);
    expect(editRefField.controller?.text, 'OLD-REF-77');
  });

  testWidgets(
      'POS Sales & Purchase carts are completely isolated across navigation',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({'selected_warehouse_id': 1});
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(
      Scaffold(
        body: Builder(
          builder: (hostCtx) => Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              ElevatedButton(
                onPressed: () {
                  Navigator.of(hostCtx).push(
                    MaterialPageRoute<void>(
                      builder: (_) => const PosScreen(type: 'Purchase'),
                    ),
                  );
                },
                child: const Text('فتح المشتريات'),
              ),
              ElevatedButton(
                onPressed: () {
                  Navigator.of(hostCtx).push(
                    MaterialPageRoute<void>(
                      builder: (_) => const PosScreen(type: 'Sales'),
                    ),
                  );
                },
                child: const Text('فتح المبيعات'),
              ),
            ],
          ),
        ),
      ),
      api,
    ));
    await tester.pumpAndSettle();

    // Open Purchase and add items
    await tester.tap(find.text('فتح المشتريات'));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('خيار'), findsOneWidget);

    // Return to host and open Sales -> must NOT display Purchase items
    Navigator.of(tester.element(find.byType(PosScreen))).pop();
    await tester.pumpAndSettle();
    await tester.tap(find.text('فتح المبيعات'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsNothing);

    // Add item in Sales -> return and reopen Purchase -> Sales item must NOT leak
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('تفاح'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();
    expect(find.text('تفاح'), findsOneWidget);

    Navigator.of(tester.element(find.byType(PosScreen))).pop();
    await tester.pumpAndSettle();
    await tester.tap(find.text('فتح المشتريات'));
    await tester.pumpAndSettle();
    expect(find.text('تفاح'), findsNothing);
    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('خيار'), findsOneWidget);
  });

  testWidgets(
      'POS Purchase: inline price edit without popup updates price and immediate delete updates UI',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({'selected_warehouse_id': 1});
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(
      const PosScreen(
        type: 'Purchase',
        partner: {'PartnerID': 5, 'PartnerName': 'مورد اختبار'},
      ),
      api,
    ));
    await tester.pumpAndSettle();

    // Add 2 items
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();
    await tester.tap(find.text('طماطم'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('خيار'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('العودة لعربة الفاتورة'));
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('خيار'), findsOneWidget);

    // No popup edit button exists on Purchase card
    expect(find.byIcon(Icons.edit), findsNothing);

    // Edit price inline on first item and press Enter (next -> moves to qty)
    await tester.tap(find.byType(NumericMathBox).at(0));
    await tester.enterText(find.byType(NumericMathBox).at(0), '2.500');
    await tester.testTextInput.receiveAction(TextInputAction.next);
    await tester.pumpAndSettle();
    expect(find.text('2.500 KWD'), findsOneWidget);

    // Delete first item immediately while qty has focus -> UI updates immediately
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsOneWidget);

    // Focus ReferenceNo (without pressing Enter) and delete remaining item -> UI updates immediately
    final refFinder = find.byWidgetPredicate(
      (w) => w is TextField && w.decoration?.hintText == 'رقم فاتورة المورد',
    );
    await tester.enterText(refFinder, 'REF-88');
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.delete_outline_rounded).first);
    await tester.pumpAndSettle();
    expect(find.text('خيار'), findsNothing);
  });

  testWidgets(
      'Warehouse Transfer: CatalogScannerPickerPage multi-select product type chips hide raw by default and preserve multi-type filtering',
      (tester) async {
    tester.view.physicalSize = const Size(430, 900);
    tester.view.devicePixelRatio = 1.0;
    addTearDown(() => tester.view.resetPhysicalSize());
    SharedPreferences.setMockInitialValues({
      'selected_warehouse_id': 1,
      'active_shift_id': 1,
      'token': 'test-token',
      'username': 'admin',
      'role_name': 'admin',
      'can_add_warehouse_transfer': true,
    });
    final api = ApiService();
    api.dio.httpClientAdapter = _MockAdapter();

    await tester.pumpWidget(_wrapWithProviders(const WarehouseTransferScreen(), api));
    await tester.pumpAndSettle();
    final ctx = tester.element(find.byType(WarehouseTransferScreen));
    await tester.runAsync(
        () => ctx.read<WarehouseTransferViewModel>().loadWarehouses());
    await tester.runAsync(
        () => Future<void>.delayed(const Duration(milliseconds: 100)));
    await tester.pumpAndSettle();

    // Open CatalogScannerPickerPage
    await tester.tap(find.byIcon(Icons.add_rounded));
    await tester.pumpAndSettle();

    // Default {1, 2, 3}: regular (1) and manufactured (2) visible, raw (0) hidden
    expect(find.text('منتج مصنّع (1)'), findsOneWidget);
    expect(find.text('منتج وسيط (0)'), findsOneWidget);
    expect(find.text('عادي (2)'), findsOneWidget);
    expect(find.text('مادة خام (1)'), findsOneWidget);
    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('تفاح'), findsOneWidget);
    expect(find.text('دقيق خام'), findsNothing);
    expect(find.widgetWithText(ChoiceChip, 'مواد خام (1)'), findsNothing);

    // Toggle 'مادة خام (1)' on -> raw item appears alongside others
    final rawChip = find.widgetWithText(FilterChip, 'مادة خام (1)');
    await tester.ensureVisible(rawChip);
    await tester.tap(rawChip);
    await tester.pumpAndSettle();
    expect(find.text('دقيق خام'), findsOneWidget);
    expect(find.text('طماطم'), findsOneWidget);
    expect(find.text('تفاح'), findsOneWidget);

    // Deselect 'عادي (2)' -> leaves {0, 2, 3}: طماطم & خيار disappear, تفاح & دقيق خام remain
    final regChip = find.widgetWithText(FilterChip, 'عادي (2)');
    await tester.ensureVisible(regChip);
    await tester.tap(regChip);
    await tester.pumpAndSettle();
    expect(find.text('طماطم'), findsNothing);
    expect(find.text('خيار'), findsNothing);
    expect(find.text('تفاح'), findsOneWidget);
    expect(find.text('دقيق خام'), findsOneWidget);

    // Select an item and return to transfer cart
    await tester.tap(find.text('تفاح'));
    await tester.pumpAndSettle();
    await tester.tap(find.byIcon(Icons.shopping_cart_checkout_rounded));
    await tester.pumpAndSettle();
    expect(find.text('تفاح'), findsOneWidget);
  });
}
