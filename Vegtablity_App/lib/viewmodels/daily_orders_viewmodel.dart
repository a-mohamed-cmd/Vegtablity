import 'package:flutter/foundation.dart';
import '../models/daily_orders_report_model.dart';
import '../services/api_service.dart';
import '../services/printer_service.dart';

/// ViewModel لشاشة الطلبات اليومية وفق معمارية MVVM.
/// يدير حالة الجلب والتجميع والطباعة الفردية والمجمعة عبر ApiService وPrinterService فقط.
class DailyOrdersViewModel extends ChangeNotifier {
  final ApiService _apiService;
  final PrinterService _printerService;

  DateTime _selectedDate = DateTime.now();
  bool _isLoading = false;
  bool _isPrinting = false;
  String _errorMessage = '';
  DailyOrdersReportModel? _report;

  DailyOrdersViewModel(this._apiService, this._printerService);

  DateTime get selectedDate => _selectedDate;
  String get formattedDate =>
      '${_selectedDate.year}-${_selectedDate.month.toString().padLeft(2, '0')}-${_selectedDate.day.toString().padLeft(2, '0')}';
  bool get isLoading => _isLoading;
  bool get isPrinting => _isPrinting;
  String get errorMessage => _errorMessage;
  DailyOrdersReportModel? get report => _report;

  List<DailyOrderEntry> get orders => _report?.orders ?? const [];
  List<DailyOrderProductSummary> get itemsSummary =>
      _report?.itemsSummary ?? const [];
  int get totalOrders => _report?.totalOrders ?? 0;
  double get totalAmount => _report?.totalAmount ?? 0.0;
  List<int> get orderNumbers => _report?.orderNumbers ?? const [];
  bool get canPrintFullReport =>
      !_isLoading && !_isPrinting && orders.isNotEmpty;

  Future<void> setSelectedDate(DateTime newDate) async {
    if (newDate.year == _selectedDate.year &&
        newDate.month == _selectedDate.month &&
        newDate.day == _selectedDate.day) {
      return;
    }
    _selectedDate = newDate;
    notifyListeners();
    await fetchDailyOrders();
  }

  Future<void> fetchDailyOrders() async {
    _isLoading = true;
    _errorMessage = '';
    notifyListeners();

    final dateStr = formattedDate;
    try {
      try {
        final response = await _apiService.getDailyOrdersReport(dateStr);
        if (response.statusCode == 200 && response.data is Map) {
          _report = DailyOrdersReportModel.fromJson(
            Map<String, dynamic>.from(response.data as Map),
          );
          _isLoading = false;
          notifyListeners();
          return;
        }
      } catch (_) {
        // Fallback to legacy endpoint if server does not expose /daily-orders/report yet
      }

      final fallbackRes = await _apiService.getDailyOrders(dateStr);
      if (fallbackRes.statusCode == 200) {
        final rawList = (fallbackRes.data as List?) ?? const [];
        _report = DailyOrdersReportModel.fromRawOrders(dateStr, rawList);
      } else {
        _errorMessage = 'فشل جلب الطلبات اليومية: ${fallbackRes.statusCode}';
      }
    } catch (e) {
      _errorMessage = e.toString();
    } finally {
      _isLoading = false;
      notifyListeners();
    }
  }

  Future<bool> printSingleOrder(DailyOrderEntry order) async {
    if (_isPrinting) return false;
    _isPrinting = true;
    notifyListeners();
    try {
      return await _printerService.printReceipt(order.toSingleReceiptMap());
    } finally {
      _isPrinting = false;
      notifyListeners();
    }
  }

  Future<bool> printFullDailyReport({
    bool includeSummary = true,
    bool includeIndividualOrders = true,
  }) async {
    if (_report == null || _report!.orders.isEmpty || _isPrinting) return false;
    _isPrinting = true;
    notifyListeners();
    try {
      return await _printerService.printDailyOrdersReport(
        _report!,
        includeSummary: includeSummary,
        includeIndividualOrders: includeIndividualOrders,
      );
    } finally {
      _isPrinting = false;
      notifyListeners();
    }
  }
}
