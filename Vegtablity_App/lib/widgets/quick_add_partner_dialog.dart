import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../core/localization/app_localizations.dart';
import '../core/utils/app_snackbar.dart';
import '../services/api_service.dart';

/// حوار منبثق مستقل لإضافة مورد/شريك جديد عبر نفس الإجراء المخزن المستخدم في WPF
class QuickAddPartnerDialog extends StatefulWidget {
  final String partnerType;

  const QuickAddPartnerDialog({
    super.key,
    this.partnerType = 'Supplier',
  });

  @override
  State<QuickAddPartnerDialog> createState() => _QuickAddPartnerDialogState();
}

class _QuickAddPartnerDialogState extends State<QuickAddPartnerDialog> {
  final _formKey = GlobalKey<FormState>();
  final _nameController = TextEditingController();
  final _phoneController = TextEditingController();
  final _addressController = TextEditingController();
  bool _isSaving = false;

  @override
  void dispose() {
    _nameController.dispose();
    _phoneController.dispose();
    _addressController.dispose();
    super.dispose();
  }

  Future<void> _savePartner() async {
    if (_isSaving) return;
    if (!(_formKey.currentState?.validate() ?? false)) return;

    setState(() => _isSaving = true);
    try {
      final apiService = Provider.of<ApiService>(context, listen: false);
      final response = await apiService.createPartner(
        partnerName: _nameController.text.trim(),
        partnerType: widget.partnerType,
        phone: _phoneController.text.trim().isEmpty
            ? null
            : _phoneController.text.trim(),
        address: _addressController.text.trim().isEmpty
            ? null
            : _addressController.text.trim(),
      );

      if (!mounted) return;
      if ((response.statusCode == 200 || response.statusCode == 201) &&
          response.data is Map) {
        final created = Map<String, dynamic>.from(response.data as Map);
        Navigator.pop(context, created);
      } else {
        setState(() => _isSaving = false);
        AppSnackBar.showError(context, context.tr('ps_add_partner_failed'));
      }
    } catch (e) {
      if (!mounted) return;
      setState(() => _isSaving = false);
      AppSnackBar.showError(context, DbErrorHelper.format(e));
    }
  }

  @override
  Widget build(BuildContext context) {
    final bool isSupplier = widget.partnerType == 'Supplier';
    final Color accent =
        isSupplier ? const Color(0xFFD97706) : const Color(0xFF0F766E);

    return AlertDialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
      titlePadding: const EdgeInsets.fromLTRB(20, 18, 20, 8),
      contentPadding: const EdgeInsets.fromLTRB(20, 8, 20, 16),
      title: Row(
        children: [
          Container(
            padding: const EdgeInsets.all(8),
            decoration: BoxDecoration(
              color: accent.withValues(alpha: 0.12),
              borderRadius: BorderRadius.circular(10),
            ),
            child: Icon(Icons.person_add_alt_1_rounded, color: accent, size: 22),
          ),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              isSupplier
                  ? context.tr('ps_add_supplier_title')
                  : context.tr('ps_add_customer_title'),
              style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 17),
            ),
          ),
        ],
      ),
      content: SingleChildScrollView(
        child: Form(
          key: _formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextFormField(
                controller: _nameController,
                autofocus: true,
                textInputAction: TextInputAction.next,
                decoration: InputDecoration(
                  labelText: context.tr('ps_partner_name_label'),
                  prefixIcon: Icon(Icons.business_rounded, color: accent),
                  border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                  ),
                ),
                validator: (val) {
                  if (val == null || val.trim().isEmpty) {
                    return context.tr('ps_partner_name_required');
                  }
                  return null;
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _phoneController,
                keyboardType: TextInputType.phone,
                textInputAction: TextInputAction.next,
                decoration: InputDecoration(
                  labelText: context.tr('ps_partner_phone_label'),
                  prefixIcon: Icon(Icons.phone_outlined, color: accent),
                  border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                  ),
                ),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _addressController,
                textInputAction: TextInputAction.done,
                onFieldSubmitted: (_) => _savePartner(),
                decoration: InputDecoration(
                  labelText: context.tr('ps_partner_address_label'),
                  prefixIcon: Icon(Icons.location_on_outlined, color: accent),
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
        TextButton(
          onPressed: _isSaving ? null : () => Navigator.pop(context),
          child: Text(context.tr('cancel')),
        ),
        ElevatedButton.icon(
          onPressed: _isSaving ? null : _savePartner,
          icon: _isSaving
              ? const SizedBox(
                  width: 16,
                  height: 16,
                  child: CircularProgressIndicator(
                      strokeWidth: 2, color: Colors.white),
                )
              : const Icon(Icons.check_rounded, size: 18),
          label: Text(_isSaving ? context.tr('saving') : context.tr('save')),
          style: ElevatedButton.styleFrom(
            backgroundColor: accent,
            foregroundColor: Colors.white,
            shape:
                RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
          ),
        ),
      ],
    );
  }
}
