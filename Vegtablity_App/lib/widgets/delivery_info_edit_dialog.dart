import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../core/localization/app_localizations.dart';
import '../services/api_service.dart';

/// Immutable draft returned when the user edits or clears delivery metadata in POS.
class DeliveryInfoDraft {
  final String? customerName;
  final String? phone;
  final String? address;
  final String? deliveryDate;
  final String? deliveryTime;
  final String? notes;
  final bool cleared;

  const DeliveryInfoDraft({
    this.customerName,
    this.phone,
    this.address,
    this.deliveryDate,
    this.deliveryTime,
    this.notes,
    this.cleared = false,
  });

  bool get hasAnyDeliveryField =>
      (customerName != null && customerName!.trim().isNotEmpty) ||
      (phone != null && phone!.trim().isNotEmpty) ||
      (address != null && address!.trim().isNotEmpty) ||
      (deliveryDate != null && deliveryDate!.trim().isNotEmpty) ||
      (deliveryTime != null && deliveryTime!.trim().isNotEmpty);
}

/// Opens a modal dialog to edit or add delivery info (`TempOrderInfo` + `Notes`)
/// for an invoice when `EnableDailyOrders` is enabled in CompanySettings.
Future<DeliveryInfoDraft?> showDeliveryInfoEditDialog({
  required BuildContext context,
  String? initialCustomerName,
  String? initialPhone,
  String? initialAddress,
  String? initialDeliveryDate,
  String? initialDeliveryTime,
  String? initialNotes,
}) {
  return showDialog<DeliveryInfoDraft>(
    context: context,
    barrierDismissible: false,
    builder: (ctx) => _DeliveryInfoEditDialog(
      initialCustomerName: initialCustomerName,
      initialPhone: initialPhone,
      initialAddress: initialAddress,
      initialDeliveryDate: initialDeliveryDate,
      initialDeliveryTime: initialDeliveryTime,
      initialNotes: initialNotes,
    ),
  );
}

class _DeliveryInfoEditDialog extends StatefulWidget {
  final String? initialCustomerName;
  final String? initialPhone;
  final String? initialAddress;
  final String? initialDeliveryDate;
  final String? initialDeliveryTime;
  final String? initialNotes;

  const _DeliveryInfoEditDialog({
    this.initialCustomerName,
    this.initialPhone,
    this.initialAddress,
    this.initialDeliveryDate,
    this.initialDeliveryTime,
    this.initialNotes,
  });

  @override
  State<_DeliveryInfoEditDialog> createState() =>
      _DeliveryInfoEditDialogState();
}

class _DeliveryInfoEditDialogState extends State<_DeliveryInfoEditDialog> {
  late final TextEditingController _phoneCtrl;
  late final TextEditingController _nameCtrl;
  late final TextEditingController _addressCtrl;
  late final TextEditingController _notesCtrl;

  DateTime? _selectedDate;
  TimeOfDay? _selectedTime;
  String? _rawUnparsedTime;

  bool _isSearchingPhone = false;
  String _lastSearchedPhone = '';

  @override
  void initState() {
    super.initState();
    _phoneCtrl = TextEditingController(text: (widget.initialPhone ?? '').trim());
    _nameCtrl =
        TextEditingController(text: (widget.initialCustomerName ?? '').trim());
    _addressCtrl =
        TextEditingController(text: (widget.initialAddress ?? '').trim());
    _notesCtrl = TextEditingController(text: (widget.initialNotes ?? '').trim());
    _lastSearchedPhone = _phoneCtrl.text.replaceAll(RegExp(r'[\s\-\+]'), '');

    final rawDate = (widget.initialDeliveryDate ?? '').trim();
    if (rawDate.isNotEmpty) {
      final dateOnly = rawDate.split('T').first.trim();
      _selectedDate = DateTime.tryParse(dateOnly);
    }

    final rawTime = (widget.initialDeliveryTime ?? '').trim();
    if (rawTime.isNotEmpty) {
      _selectedTime = _tryParseTimeOfDay(rawTime);
      if (_selectedTime == null) {
        _rawUnparsedTime = rawTime;
      }
    }
  }

  TimeOfDay? _tryParseTimeOfDay(String raw) {
    final clean = raw.trim();
    final match24 = RegExp(r'^(\d{1,2}):(\d{2})(?::\d{2})?$').firstMatch(clean);
    if (match24 != null) {
      final hr = int.tryParse(match24.group(1)!);
      final mn = int.tryParse(match24.group(2)!);
      if (hr != null && mn != null && hr >= 0 && hr <= 23 && mn >= 0 && mn <= 59) {
        return TimeOfDay(hour: hr, minute: mn);
      }
    }
    final match12 = RegExp(
      r'^(\d{1,2}):(\d{2})\s*(AM|PM|am|pm|ص|م)$',
    ).firstMatch(clean);
    if (match12 != null) {
      var hr = int.tryParse(match12.group(1)!) ?? 0;
      final mn = int.tryParse(match12.group(2)!) ?? 0;
      final marker = match12.group(3)!.toLowerCase();
      if ((marker == 'pm' || marker == 'م') && hr < 12) hr += 12;
      if ((marker == 'am' || marker == 'ص') && hr == 12) hr = 0;
      if (hr >= 0 && hr <= 23 && mn >= 0 && mn <= 59) {
        return TimeOfDay(hour: hr, minute: mn);
      }
    }
    return null;
  }

  @override
  void dispose() {
    _phoneCtrl.dispose();
    _nameCtrl.dispose();
    _addressCtrl.dispose();
    _notesCtrl.dispose();
    super.dispose();
  }

  String? _trimOrNull(String value) {
    final t = value.trim();
    return t.isEmpty ? null : t;
  }

  void _onPhoneChanged(String raw) {
    final clean = raw.trim().replaceAll(RegExp(r'[\s\-\+]'), '');
    if (clean.length < 8) {
      _lastSearchedPhone = '';
      return;
    }
    if (clean == _lastSearchedPhone) return;
    _lookupCustomerByPhone(clean);
  }

  Future<void> _lookupCustomerByPhone(String cleanPhone) async {
    _lastSearchedPhone = cleanPhone;
    if (!mounted) return;
    setState(() => _isSearchingPhone = true);
    try {
      final apiService = Provider.of<ApiService>(context, listen: false);
      final response = await apiService.searchInvoicesByPhone(cleanPhone);
      final currentClean =
          _phoneCtrl.text.trim().replaceAll(RegExp(r'[\s\-\+]'), '');
      if (!mounted || currentClean != cleanPhone) return;

      if (response.statusCode == 200 && response.data is Map) {
        final data = Map<String, dynamic>.from(response.data as Map);
        final fetchedName = (data['customer_name']?.toString() ?? '').trim();
        final fetchedAddress =
            (data['customer_address']?.toString() ?? '').trim();
        if (_nameCtrl.text.trim().isEmpty && fetchedName.isNotEmpty) {
          _nameCtrl.text = fetchedName;
        }
        if (_addressCtrl.text.trim().isEmpty && fetchedAddress.isNotEmpty) {
          _addressCtrl.text = fetchedAddress;
        }
      }
    } catch (_) {
    } finally {
      if (mounted) setState(() => _isSearchingPhone = false);
    }
  }

  Future<void> _pickDate() async {
    final now = DateTime.now();
    final initial = _selectedDate ?? now;
    final first = initial.isBefore(now.subtract(const Duration(days: 30)))
        ? initial.subtract(const Duration(days: 30))
        : now.subtract(const Duration(days: 365));
    final picked = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: first,
      lastDate: now.add(const Duration(days: 365)),
      builder: (context, child) => Theme(
        data: Theme.of(context).copyWith(
          colorScheme: const ColorScheme.light(
            primary: Color(0xFF0F766E),
            onPrimary: Colors.white,
            onSurface: Colors.black87,
          ),
        ),
        child: child!,
      ),
    );
    if (picked != null && mounted) {
      setState(() => _selectedDate = picked);
    }
  }

  Future<void> _pickTime() async {
    final picked = await showTimePicker(
      context: context,
      initialTime: _selectedTime ?? TimeOfDay.now(),
      builder: (context, child) => Theme(
        data: Theme.of(context).copyWith(
          colorScheme: const ColorScheme.light(
            primary: Color(0xFF0F766E),
            onPrimary: Colors.white,
            onSurface: Colors.black87,
          ),
        ),
        child: child!,
      ),
    );
    if (picked != null && mounted) {
      setState(() {
        _selectedTime = picked;
        _rawUnparsedTime = null;
      });
    }
  }

  void _apply() {
    final String? dateStr = _selectedDate == null
        ? null
        : '${_selectedDate!.year}-${_selectedDate!.month.toString().padLeft(2, '0')}-${_selectedDate!.day.toString().padLeft(2, '0')}';

    final String? timeStr = _selectedTime != null
        ? '${_selectedTime!.hour.toString().padLeft(2, '0')}:${_selectedTime!.minute.toString().padLeft(2, '0')}'
        : _trimOrNull(_rawUnparsedTime ?? '');

    final draft = DeliveryInfoDraft(
      customerName: _trimOrNull(_nameCtrl.text),
      phone: _trimOrNull(_phoneCtrl.text),
      address: _trimOrNull(_addressCtrl.text),
      deliveryDate: dateStr,
      deliveryTime: timeStr,
      notes: _trimOrNull(_notesCtrl.text),
      cleared: false,
    );

    Navigator.pop(
      context,
      DeliveryInfoDraft(
        customerName: draft.customerName,
        phone: draft.phone,
        address: draft.address,
        deliveryDate: draft.deliveryDate,
        deliveryTime: draft.deliveryTime,
        notes: draft.notes,
        cleared: !draft.hasAnyDeliveryField,
      ),
    );
  }

  void _clearAll() {
    Navigator.pop(
      context,
      DeliveryInfoDraft(
        customerName: null,
        phone: null,
        address: null,
        deliveryDate: null,
        deliveryTime: null,
        notes: _trimOrNull(_notesCtrl.text),
        cleared: true,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final String formattedDate = _selectedDate == null
        ? context.tr('temp_order_select_date')
        : '${_selectedDate!.year}-${_selectedDate!.month.toString().padLeft(2, '0')}-${_selectedDate!.day.toString().padLeft(2, '0')}';

    final String formattedTime = _selectedTime != null
        ? _selectedTime!.format(context)
        : (_rawUnparsedTime != null && _rawUnparsedTime!.isNotEmpty
            ? _rawUnparsedTime!
            : context.tr('temp_order_select_time'));

    return AlertDialog(
      backgroundColor: Colors.white,
      surfaceTintColor: Colors.white,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
      titlePadding: const EdgeInsets.fromLTRB(20, 18, 20, 8),
      contentPadding: const EdgeInsets.fromLTRB(20, 8, 20, 12),
      actionsPadding: const EdgeInsets.fromLTRB(16, 4, 16, 14),
      title: Row(
        children: [
          Container(
            padding: const EdgeInsets.all(8),
            decoration: BoxDecoration(
              color: const Color(0xFFF0FDFA),
              borderRadius: BorderRadius.circular(10),
            ),
            child: const Icon(
              Icons.local_shipping_rounded,
              color: Color(0xFF0F766E),
              size: 22,
            ),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              context.tr('pos_delivery_card_title'),
              style: const TextStyle(
                fontSize: 17,
                fontWeight: FontWeight.bold,
                color: Color(0xFF0F172A),
              ),
            ),
          ),
          IconButton(
            onPressed: () => Navigator.pop(context),
            icon: const Icon(Icons.close, color: Color(0xFF64748B)),
          ),
        ],
      ),
      content: SizedBox(
        width: 460,
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (_isSearchingPhone)
                const Padding(
                  padding: EdgeInsets.only(bottom: 8),
                  child: LinearProgressIndicator(
                    minHeight: 2,
                    color: Color(0xFF0D9488),
                  ),
                ),
              TextField(
                controller: _phoneCtrl,
                textAlign: TextAlign.right,
                keyboardType: TextInputType.phone,
                onChanged: _onPhoneChanged,
                decoration: InputDecoration(
                  labelText: context.tr('temp_order_phone_label'),
                  prefixIcon: const Icon(Icons.phone_outlined,
                      color: Color(0xFF0F766E)),
                  suffixIcon: _phoneCtrl.text.isNotEmpty
                      ? IconButton(
                          icon: const Icon(Icons.clear, size: 18),
                          onPressed: () => setState(() {
                            _phoneCtrl.clear();
                            _lastSearchedPhone = '';
                          }),
                        )
                      : null,
                  filled: true,
                  fillColor: const Color(0xFFF8FAFC),
                  border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                  ),
                ),
              ),
              const SizedBox(height: 12),
              TextField(
                controller: _nameCtrl,
                textAlign: TextAlign.right,
                decoration: InputDecoration(
                  labelText: context.tr('temp_order_cust_name_label'),
                  prefixIcon: const Icon(Icons.person_outline,
                      color: Color(0xFF0F766E)),
                  filled: true,
                  fillColor: const Color(0xFFF8FAFC),
                  border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                  ),
                ),
              ),
              const SizedBox(height: 12),
              TextField(
                controller: _addressCtrl,
                textAlign: TextAlign.right,
                maxLines: 2,
                decoration: InputDecoration(
                  labelText: context.tr('temp_order_address_label'),
                  prefixIcon: const Icon(Icons.location_on_outlined,
                      color: Color(0xFF0F766E)),
                  filled: true,
                  fillColor: const Color(0xFFF8FAFC),
                  border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                  ),
                ),
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: _pickDate,
                      icon: const Icon(Icons.calendar_today_outlined,
                          size: 18, color: Color(0xFF0F766E)),
                      label: Text(
                        formattedDate,
                        overflow: TextOverflow.ellipsis,
                        style: const TextStyle(
                            color: Color(0xFF0F172A),
                            fontWeight: FontWeight.w600),
                      ),
                      style: OutlinedButton.styleFrom(
                        side: const BorderSide(color: Color(0xFF99F6E4)),
                        backgroundColor: const Color(0xFFF0FDFA),
                        padding: const EdgeInsets.symmetric(vertical: 12),
                        shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(12)),
                      ),
                    ),
                  ),
                  if (_selectedDate != null)
                    IconButton(
                      tooltip: context.tr('pos_delivery_clear_btn'),
                      onPressed: () => setState(() => _selectedDate = null),
                      icon: const Icon(Icons.close,
                          size: 18, color: Color(0xFF64748B)),
                    ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: _pickTime,
                      icon: const Icon(Icons.access_time_rounded,
                          size: 18, color: Color(0xFF0F766E)),
                      label: Text(
                        formattedTime,
                        overflow: TextOverflow.ellipsis,
                        style: const TextStyle(
                            color: Color(0xFF0F172A),
                            fontWeight: FontWeight.w600),
                      ),
                      style: OutlinedButton.styleFrom(
                        side: const BorderSide(color: Color(0xFF99F6E4)),
                        backgroundColor: const Color(0xFFF0FDFA),
                        padding: const EdgeInsets.symmetric(vertical: 12),
                        shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(12)),
                      ),
                    ),
                  ),
                  if (_selectedTime != null || _rawUnparsedTime != null)
                    IconButton(
                      tooltip: context.tr('pos_delivery_clear_btn'),
                      onPressed: () => setState(() {
                        _selectedTime = null;
                        _rawUnparsedTime = null;
                      }),
                      icon: const Icon(Icons.close,
                          size: 18, color: Color(0xFF64748B)),
                    ),
                ],
              ),
              const SizedBox(height: 12),
              TextField(
                controller: _notesCtrl,
                textAlign: TextAlign.right,
                maxLines: 2,
                decoration: InputDecoration(
                  labelText: context.tr('temp_order_notes_label'),
                  prefixIcon: const Icon(Icons.note_alt_outlined,
                      color: Color(0xFF0F766E)),
                  filled: true,
                  fillColor: const Color(0xFFF8FAFC),
                  border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
      actions: [
        TextButton.icon(
          onPressed: _clearAll,
          icon: const Icon(Icons.delete_sweep_outlined,
              color: Color(0xFFDC2626), size: 18),
          label: Text(
            context.tr('pos_delivery_clear_btn'),
            style: const TextStyle(
                color: Color(0xFFDC2626), fontWeight: FontWeight.bold),
          ),
        ),
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: Text(context.tr('pos_cancel')),
        ),
        ElevatedButton.icon(
          onPressed: _apply,
          icon: const Icon(Icons.check_rounded, size: 18),
          label: Text(
            context.tr('pos_delivery_save_btn'),
            style: const TextStyle(fontWeight: FontWeight.bold),
          ),
          style: ElevatedButton.styleFrom(
            backgroundColor: const Color(0xFF0F766E),
            foregroundColor: Colors.white,
            shape:
                RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
          ),
        ),
      ],
    );
  }
}
