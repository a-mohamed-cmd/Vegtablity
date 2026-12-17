// ignore_for_file: unused_import
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vegtablity_app/controls/numeric_math_box.dart';
import 'package:vegtablity_app/main.dart';
import 'package:vegtablity_app/models/recipe_model.dart';
import 'package:vegtablity_app/models/warehouse_transfer_model.dart';
import 'package:vegtablity_app/providers/settings_provider.dart';
import 'package:vegtablity_app/providers/wastage_provider.dart';
import 'package:vegtablity_app/providers/stocktake_provider.dart';
import 'package:vegtablity_app/viewmodels/warehouse_transfer_viewmodel.dart';
import 'package:vegtablity_app/widgets/product_entry_scanner.dart';
import 'package:vegtablity_app/screens/add_recipe_screen.dart';
import 'package:vegtablity_app/screens/recipe_management_screen.dart';
import 'package:vegtablity_app/screens/inventory/warehouse_transfer_screen.dart';
import 'package:vegtablity_app/screens/inventory/wastage_screen.dart';
import 'package:vegtablity_app/screens/inventory/stocktake_screen.dart';
import 'package:vegtablity_app/screens/close_shift_screen.dart';
import 'package:vegtablity_app/screens/daily_invoices_screen.dart';
import 'package:vegtablity_app/screens/general_payment_voucher_screen.dart';
import 'package:vegtablity_app/screens/general_receipt_voucher_screen.dart';
import 'package:vegtablity_app/screens/shift_screen.dart';
import 'package:vegtablity_app/screens/printer_settings_screen.dart';
import 'package:vegtablity_app/screens/partner_billing_screen.dart';
import 'package:vegtablity_app/screens/payment_gateway_invoices_screen.dart';
import 'package:vegtablity_app/screens/payment_voucher_screen.dart';
import 'package:vegtablity_app/screens/receipt_voucher_screen.dart';
import 'package:vegtablity_app/screens/pos_screen.dart';

void main() {
  group('NumericMathBox expression evaluation', () {
    test('normalizes Arabic/Persian numerals and operators', () {
      expect(NumericMathBox.normalizeMathExpression('١٢٫٥ + ٢×٣'), '12.5+2*3');
      expect(NumericMathBox.normalizeMathExpression('١٠÷٢ − ١'), '10/2-1');
    });

    test('evaluates arithmetic expressions with precedence and parentheses', () {
      expect(NumericMathBox.tryEvaluateExpression('2 + 3 * 4'), 14.0);
      expect(NumericMathBox.tryEvaluateExpression('(2 + 3) * 4'), 20.0);
      expect(NumericMathBox.tryEvaluateExpression('15 / 2'), 7.5);
    });

    test('evaluates accounting percentage rules', () {
      expect(NumericMathBox.tryEvaluateExpression('100 + 15%'), 115.0);
      expect(NumericMathBox.tryEvaluateExpression('100 - 15%'), 85.0);
      expect(NumericMathBox.tryEvaluateExpression('50%'), 0.5);
    });

    test('returns null on invalid or division by zero', () {
      expect(NumericMathBox.tryEvaluateExpression('10 / 0'), isNull);
      expect(NumericMathBox.tryEvaluateExpression('abc'), isNull);
      expect(NumericMathBox.tryEvaluateExpression(''), isNull);
    });
  });

  testWidgets('NumericMathBox commits evaluated expression on submit', (tester) async {
    final controller = TextEditingController();
    double? lastValue;

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: NumericMathBox(
            controller: controller,
            decimalPlaces: 3,
            showMathToolbar: false,
            onValueChanged: (v) => lastValue = v,
          ),
        ),
      ),
    );

    await tester.enterText(find.byType(TextField), '2.5 * 4');
    await tester.testTextInput.receiveAction(TextInputAction.done);
    await tester.pump();

    expect(lastValue, 10.0);
    expect(controller.text, '10');
    controller.dispose();
  });
}
