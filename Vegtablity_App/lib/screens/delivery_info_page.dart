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

/// Computes the normalized Alignment (-1..1) of [sourceKey] relative to the screen
/// so the DeliveryInfoPage expands directly from the tapped button and shrinks back into it.
Alignment _resolveOriginAlignment(BuildContext context, GlobalKey? sourceKey) {
  final renderObject = sourceKey?.currentContext?.findRenderObject();
  if (renderObject is RenderBox && renderObject.hasSize) {
    final Size screen = MediaQuery.sizeOf(context);
    if (screen.width > 0 && screen.height > 0) {
      final Offset topLeft = renderObject.localToGlobal(Offset.zero);
      final Offset center = Offset(
        topLeft.dx + renderObject.size.width / 2,
        topLeft.dy + renderObject.size.height / 2,
      );
      final double ax = ((center.dx / screen.width) * 2 - 1).clamp(-1.0, 1.0);
      final double ay = ((center.dy / screen.height) * 2 - 1).clamp(-1.0, 1.0);
      return Alignment(ax, ay);
    }
  }
  return const Alignment(0, -0.45);
}

/// Opens the full-screen Delivery Info page with a button-origin expand animation
/// and returns [DeliveryInfoDraft] back to the Cart screen on confirmation or clear.
Future<DeliveryInfoDraft?> showDeliveryInfoPage({
  required BuildContext context,
  GlobalKey? sourceKey,
  String? initialCustomerName,
  String? initialPhone,
  String? initialAddress,
  String? initialDeliveryDate,
  String? initialDeliveryTime,
  String? initialNotes,
}) {
  final Alignment originAlignment = _resolveOriginAlignment(context, sourceKey);

  return Navigator.of(context).push<DeliveryInfoDraft>(
    PageRouteBuilder<DeliveryInfoDraft>(
      transitionDuration: const Duration(milliseconds: 360),
      reverseTransitionDuration: const Duration(milliseconds: 280),
      pageBuilder: (_, __, ___) => DeliveryInfoPage(
        initialCustomerName: initialCustomerName,
        initialPhone: initialPhone,
        initialAddress: initialAddress,
        initialDeliveryDate: initialDeliveryDate,
        initialDeliveryTime: initialDeliveryTime,
        initialNotes: initialNotes,
      ),
      transitionsBuilder: (_, animation, __, child) {
        final CurvedAnimation curved = CurvedAnimation(
          parent: animation,
          curve: Curves.easeOutCubic,
          reverseCurve: Curves.easeInCubic,
        );
        final Animation<double> scaleAnim =
            Tween<double>(begin: 0.16, end: 1.0).animate(curved);
        final Animation<double> fadeAnim = Tween<double>(begin: 0.0, end: 1.0)
            .animate(
          CurvedAnimation(
            parent: animation,
            curve: const Interval(0.0, 0.45, curve: Curves.easeOut),
            reverseCurve: const Interval(0.4, 1.0, curve: Curves.easeIn),
          ),
        );
        final BorderRadius radius = BorderRadius.lerp(
              BorderRadius.circular(20),
              BorderRadius.zero,
              curved.value,
            ) ??
            BorderRadius.zero;

        return FadeTransition(
          opacity: fadeAnim,
          child: ScaleTransition(
            scale: scaleAnim,
            alignment: originAlignment,
            child: ClipRRect(
              borderRadius: radius,
              child: child,
            ),
          ),
        );
      },
    ),
  );
}

class DeliveryInfoPage extends StatefulWidget {
  final String? initialCustomerName;
  final String? initialPhone;
  final String? initialAddress;
  final String? initialDeliveryDate;
  final String? initialDeliveryTime;
  final String? initialNotes;

  const DeliveryInfoPage({
    super.key,
    this.initialCustomerName,
    this.initialPhone,
    this.initialAddress,
    this.initialDeliveryDate,
    this.initialDeliveryTime,
    this.initialNotes,
  });

  @override
  State<DeliveryInfoPage> createState() => _DeliveryInfoPageState();
}

class _DeliveryInfoPageState extends State<DeliveryInfoPage> {
  static const Color _primaryTeal = Color(0xFF0F766E);
  static const Color _softTeal = Color(0xFFF0FDFA);
  static const Color _borderTeal = Color(0xFF99F6E4);
  static const Color _fieldFill = Color(0xFFF8FAFC);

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
    _phoneCtrl =
        TextEditingController(text: (widget.initialPhone ?? '').trim());
    _nameCtrl =
        TextEditingController(text: (widget.initialCustomerName ?? '').trim());
    _addressCtrl =
        TextEditingController(text: (widget.initialAddress ?? '').trim());
    _notesCtrl =
        TextEditingController(text: (widget.initialNotes ?? '').trim());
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
    FocusScope.of(context).unfocus();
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
            primary: _primaryTeal,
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
    FocusScope.of(context).unfocus();
    final picked = await showTimePicker(
      context: context,
      initialTime: _selectedTime ?? TimeOfDay.now(),
      builder: (context, child) => Theme(
        data: Theme.of(context).copyWith(
          colorScheme: const ColorScheme.light(
            primary: _primaryTeal,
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
    FocusScope.of(context).unfocus();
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
    FocusScope.of(context).unfocus();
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

  InputDecoration _fieldDecoration({
    required String label,
    required IconData icon,
    Widget? suffixIcon,
  }) {
    return InputDecoration(
      labelText: label,
      prefixIcon: Icon(icon, color: _primaryTeal),
      suffixIcon: suffixIcon,
      filled: true,
      fillColor: _fieldFill,
      border: OutlineInputBorder(
        borderRadius: BorderRadius.circular(12),
        borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
      ),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(12),
        borderSide: const BorderSide(color: Color(0xFFCBD5E1)),
      ),
      focusedBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(12),
        borderSide: const BorderSide(color: _primaryTeal, width: 1.6),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final double keyboardInset = MediaQuery.viewInsetsOf(context).bottom;
    final String formattedDate = _selectedDate == null
        ? context.tr('temp_order_select_date')
        : '${_selectedDate!.year}-${_selectedDate!.month.toString().padLeft(2, '0')}-${_selectedDate!.day.toString().padLeft(2, '0')}';

    final String formattedTime = _selectedTime != null
        ? _selectedTime!.format(context)
        : (_rawUnparsedTime != null && _rawUnparsedTime!.isNotEmpty
            ? _rawUnparsedTime!
            : context.tr('temp_order_select_time'));

    return Scaffold(
      backgroundColor: const Color(0xFFF8FAFC),
      // Keep the page layout fixed when the keyboard opens and handle viewInsets inside SingleChildScrollView.
      resizeToAvoidBottomInset: false,
      appBar: AppBar(
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.white,
        elevation: 0.5,
        foregroundColor: const Color(0xFF0F172A),
        titleSpacing: 8,
        title: Row(
          children: [
            Container(
              padding: const EdgeInsets.all(7),
              decoration: BoxDecoration(
                color: _softTeal,
                borderRadius: BorderRadius.circular(10),
              ),
              child: const Icon(
                Icons.local_shipping_rounded,
                color: _primaryTeal,
                size: 20,
              ),
            ),
            const SizedBox(width: 10),
            Expanded(
              child: Text(
                context.tr('pos_delivery_card_title'),
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(
                  fontSize: 16.5,
                  fontWeight: FontWeight.bold,
                  color: Color(0xFF0F172A),
                ),
              ),
            ),
          ],
        ),
        actions: [
          TextButton.icon(
            onPressed: _clearAll,
            icon: const Icon(Icons.delete_sweep_outlined,
                color: Color(0xFFDC2626), size: 18),
            label: Text(
              context.tr('pos_delivery_clear_btn'),
              style: const TextStyle(
                color: Color(0xFFDC2626),
                fontWeight: FontWeight.bold,
              ),
            ),
          ),
          const SizedBox(width: 4),
        ],
      ),
      body: SafeArea(
        child: GestureDetector(
          behavior: HitTestBehavior.translucent,
          onTap: () => FocusScope.of(context).unfocus(),
          child: Column(
            children: [
              if (_isSearchingPhone)
                const LinearProgressIndicator(
                  minHeight: 2.5,
                  color: Color(0xFF0D9488),
                ),
              Expanded(
                child: SingleChildScrollView(
                  keyboardDismissBehavior:
                      ScrollViewKeyboardDismissBehavior.onDrag,
                  padding: EdgeInsets.fromLTRB(
                    16,
                    16,
                    16,
                    24 + keyboardInset,
                  ),
                  child: Center(
                    child: ConstrainedBox(
                      constraints: const BoxConstraints(maxWidth: 640),
                      child: Container(
                        padding: const EdgeInsets.all(16),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(16),
                          border: Border.all(color: const Color(0xFFE2E8F0)),
                          boxShadow: [
                            BoxShadow(
                              color: Colors.black.withValues(alpha: 0.03),
                              blurRadius: 12,
                              offset: const Offset(0, 4),
                            ),
                          ],
                        ),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            TextField(
                              controller: _phoneCtrl,
                              textAlign: TextAlign.right,
                              keyboardType: TextInputType.phone,
                              textInputAction: TextInputAction.next,
                              scrollPadding: const EdgeInsets.only(bottom: 120),
                              onChanged: _onPhoneChanged,
                              decoration: _fieldDecoration(
                                label: context.tr('temp_order_phone_label'),
                                icon: Icons.phone_outlined,
                                suffixIcon: _phoneCtrl.text.isNotEmpty
                                    ? IconButton(
                                        icon: const Icon(Icons.clear, size: 18),
                                        onPressed: () => setState(() {
                                          _phoneCtrl.clear();
                                          _lastSearchedPhone = '';
                                        }),
                                      )
                                    : null,
                              ),
                            ),
                            const SizedBox(height: 14),
                            TextField(
                              controller: _nameCtrl,
                              textAlign: TextAlign.right,
                              textInputAction: TextInputAction.next,
                              scrollPadding: const EdgeInsets.only(bottom: 120),
                              decoration: _fieldDecoration(
                                label: context.tr('temp_order_cust_name_label'),
                                icon: Icons.person_outline,
                              ),
                            ),
                            const SizedBox(height: 14),
                            TextField(
                              controller: _addressCtrl,
                              textAlign: TextAlign.right,
                              maxLines: 2,
                              textInputAction: TextInputAction.next,
                              scrollPadding: const EdgeInsets.only(bottom: 120),
                              decoration: _fieldDecoration(
                                label: context.tr('temp_order_address_label'),
                                icon: Icons.location_on_outlined,
                              ),
                            ),
                            const SizedBox(height: 14),
                            Row(
                              children: [
                                Expanded(
                                  child: OutlinedButton.icon(
                                    onPressed: _pickDate,
                                    icon: const Icon(
                                      Icons.calendar_today_outlined,
                                      size: 18,
                                      color: _primaryTeal,
                                    ),
                                    label: Text(
                                      formattedDate,
                                      overflow: TextOverflow.ellipsis,
                                      style: const TextStyle(
                                        color: Color(0xFF0F172A),
                                        fontWeight: FontWeight.w600,
                                      ),
                                    ),
                                    style: OutlinedButton.styleFrom(
                                      side: const BorderSide(
                                          color: _borderTeal),
                                      backgroundColor: _softTeal,
                                      padding: const EdgeInsets.symmetric(
                                          vertical: 13),
                                      shape: RoundedRectangleBorder(
                                        borderRadius: BorderRadius.circular(12),
                                      ),
                                    ),
                                  ),
                                ),
                                if (_selectedDate != null)
                                  IconButton(
                                    tooltip: context.tr('pos_delivery_clear_btn'),
                                    onPressed: () =>
                                        setState(() => _selectedDate = null),
                                    icon: const Icon(Icons.close,
                                        size: 18, color: Color(0xFF64748B)),
                                  ),
                                const SizedBox(width: 8),
                                Expanded(
                                  child: OutlinedButton.icon(
                                    onPressed: _pickTime,
                                    icon: const Icon(
                                      Icons.access_time_rounded,
                                      size: 18,
                                      color: _primaryTeal,
                                    ),
                                    label: Text(
                                      formattedTime,
                                      overflow: TextOverflow.ellipsis,
                                      style: const TextStyle(
                                        color: Color(0xFF0F172A),
                                        fontWeight: FontWeight.w600,
                                      ),
                                    ),
                                    style: OutlinedButton.styleFrom(
                                      side: const BorderSide(
                                          color: _borderTeal),
                                      backgroundColor: _softTeal,
                                      padding: const EdgeInsets.symmetric(
                                          vertical: 13),
                                      shape: RoundedRectangleBorder(
                                        borderRadius: BorderRadius.circular(12),
                                      ),
                                    ),
                                  ),
                                ),
                                if (_selectedTime != null ||
                                    _rawUnparsedTime != null)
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
                            const SizedBox(height: 14),
                            TextField(
                              controller: _notesCtrl,
                              textAlign: TextAlign.right,
                              maxLines: 3,
                              textInputAction: TextInputAction.done,
                              onSubmitted: (_) => _apply(),
                              scrollPadding: const EdgeInsets.only(bottom: 120),
                              decoration: _fieldDecoration(
                                label: context.tr('temp_order_notes_label'),
                                icon: Icons.note_alt_outlined,
                              ),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
              ),
              Container(
                width: double.infinity,
                padding: const EdgeInsets.fromLTRB(16, 10, 16, 14),
                decoration: const BoxDecoration(
                  color: Colors.white,
                  border: Border(top: BorderSide(color: Color(0xFFE2E8F0))),
                ),
                child: Center(
                  child: ConstrainedBox(
                    constraints: const BoxConstraints(maxWidth: 640),
                    child: Row(
                      children: [
                        Expanded(
                          flex: 2,
                          child: OutlinedButton(
                            onPressed: () => Navigator.pop(context),
                            style: OutlinedButton.styleFrom(
                              padding: const EdgeInsets.symmetric(vertical: 13),
                              side: const BorderSide(color: Color(0xFFCBD5E1)),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(12),
                              ),
                            ),
                            child: Text(
                              context.tr('pos_cancel'),
                              style: const TextStyle(
                                color: Color(0xFF475569),
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          flex: 5,
                          child: ElevatedButton.icon(
                            onPressed: _apply,
                            icon: const Icon(Icons.check_rounded, size: 20),
                            label: Text(
                              context.tr('pos_delivery_save_btn'),
                              style: const TextStyle(
                                fontWeight: FontWeight.bold,
                                fontSize: 14.5,
                              ),
                            ),
                            style: ElevatedButton.styleFrom(
                              backgroundColor: _primaryTeal,
                              foregroundColor: Colors.white,
                              elevation: 0,
                              padding: const EdgeInsets.symmetric(vertical: 13),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(12),
                              ),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
