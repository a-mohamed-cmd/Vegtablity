import 'dart:math' as math;
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

/// أداة إدخال رقمية عامة لتطبيق Flutter تحاكي أداة WPF `NumericMathBox`:
/// - تحديد النص تلقائياً عند التركيز أو النقر لتسهيل الكتابة الفورية.
/// - دعم الأرقام العربية/الفارسية وعلامات العمليات الحسابية (`×`, `÷`, `−`, `٫`).
/// - محلّل عمليات حسابية آمن يدعم (`+`, `-`, `*`, `/`, `%`, والأقواس `()`).
/// - سلوك النسبة المئوية المحاسبي (`100 + 15% = 115` و `100 - 15% = 85`).
/// - شارة معاينة فورية للناتج (`= ...`) أثناء كتابة المعادلة وتثبيت الناتج عند Enter أو فقدان التركيز.
class NumericMathBox extends StatefulWidget {
  final TextEditingController? controller;
  final FocusNode? focusNode;
  final double? value;
  final int decimalPlaces;
  final bool fixedDecimals;
  final bool allowNegative;
  final double minValue;
  final double maxValue;
  final bool isReadOnly;
  final bool enabled;
  final bool showCalcBadge;
  final bool showMathToolbar;
  final bool selectAllOnFocus;
  final bool evaluateWhileTyping;
  final bool unfocusOnSubmit;
  final TextAlign textAlign;
  final TextStyle? style;
  final InputDecoration? decoration;
  final String? labelText;
  final String? hintText;
  final Widget? prefixIcon;
  final Color? fillColor;
  final double borderRadius;
  final EdgeInsetsGeometry? contentPadding;
  final TextInputAction? textInputAction;
  final ValueChanged<double>? onValueChanged;
  final ValueChanged<String>? onChanged;
  final ValueChanged<double>? onSubmitted;
  final VoidCallback? onEditingComplete;

  const NumericMathBox({
    super.key,
    this.controller,
    this.focusNode,
    this.value,
    this.decimalPlaces = 3,
    this.fixedDecimals = false,
    this.allowNegative = false,
    this.minValue = -double.infinity,
    this.maxValue = double.infinity,
    this.isReadOnly = false,
    this.enabled = true,
    this.showCalcBadge = true,
    this.showMathToolbar = true,
    this.selectAllOnFocus = true,
    this.evaluateWhileTyping = true,
    this.unfocusOnSubmit = true,
    this.textAlign = TextAlign.center,
    this.style,
    this.decoration,
    this.labelText,
    this.hintText,
    this.prefixIcon,
    this.fillColor,
    this.borderRadius = 10,
    this.contentPadding,
    this.textInputAction,
    this.onValueChanged,
    this.onChanged,
    this.onSubmitted,
    this.onEditingComplete,
  });

  @override
  State<NumericMathBox> createState() => _NumericMathBoxState();

  /// إخراج التركيز بأمان وإخفاء لوحة الإدخال الرقمية.
  static void dismissKeyboard(BuildContext context) {
    FocusManager.instance.primaryFocus?.unfocus();
    FocusScope.of(context).unfocus();
    SystemChannels.textInput.invokeMethod('TextInput.hide');
  }

  /// توحيد الأرقام العربية/الفارسية وعلامات العمليات الحسابية والفاصلة العشرية.
  static String normalizeMathExpression(String raw) {
    if (raw.trim().isEmpty) return '';
    final sb = StringBuffer();
    for (int i = 0; i < raw.length; i++) {
      final int code = raw.codeUnitAt(i);
      final String ch = raw[i];
      if (code >= 0x0660 && code <= 0x0669) {
        sb.writeCharCode(0x30 + (code - 0x0660));
      } else if (code >= 0x06F0 && code <= 0x06F9) {
        sb.writeCharCode(0x30 + (code - 0x06F0));
      } else if (ch == '×' || ch == '✕') {
        sb.write('*');
      } else if (ch == '÷') {
        sb.write('/');
      } else if (ch == '−') {
        sb.write('-');
      } else if (ch == '\u066B') {
        sb.write('.');
      } else if (ch == ' ' || ch == '\t') {
        // تجاهل المسافات داخل الأرقام والمعادلات
      } else {
        sb.write(ch);
      }
    }

    String text = sb.toString();
    if (text.contains(',')) {
      if (text.contains('.') || RegExp(r'^\d{1,3}(,\d{3})+$').hasMatch(text)) {
        text = text.replaceAll(',', '');
      } else {
        text = text.replaceAll(',', '.');
      }
    }
    return text;
  }

  /// التحقق مما إذا كان النص يحتوي على معاملات حسابية (غير السالب في البداية).
  static bool containsMathOperators(String raw) {
    if (raw.trim().isEmpty) return false;
    final norm = normalizeMathExpression(raw);
    for (int i = 0; i < norm.length; i++) {
      final c = norm[i];
      if (c == '+' || c == '*' || c == '/' || c == '%' || c == '(' || c == ')') {
        return true;
      }
      if (c == '-' && i > 0) {
        return true;
      }
    }
    return false;
  }

  /// محلّل تعابير حسابية آمن يدعم (+، -، *، /، %، والأقواس).
  static double? tryEvaluateExpression(String raw) {
    final expr = normalizeMathExpression(raw);
    if (expr.isEmpty) return null;

    final direct = double.tryParse(expr);
    if (direct != null && direct.isFinite) {
      return direct;
    }

    try {
      final parser = _MathParser(expr);
      final val = parser.parse();
      if (val != null && val.isFinite) {
        return val;
      }
    } catch (_) {}
    return null;
  }

  /// تنسيق الرقم بدقة الخانات العشرية المحددة بدون تقريب زائد أو أصفار زائدة.
  static String formatValueText(
    double val, {
    int decimalPlaces = 3,
    bool fixedDecimals = false,
  }) {
    final places = decimalPlaces.clamp(0, 6);
    final factor = math.pow(10, places).toDouble();
    double rounded = (val * factor).roundToDouble() / factor;
    if (rounded == -0.0) rounded = 0.0;

    if (places == 0) {
      return rounded.round().toString();
    }
    String fixed = rounded.toStringAsFixed(places);
    if (fixedDecimals) return fixed;
    if (fixed.contains('.')) {
      fixed = fixed.replaceFirst(RegExp(r'0+$'), '');
      fixed = fixed.replaceFirst(RegExp(r'\.$'), '');
    }
    return fixed;
  }
}

class _NumericMathBoxState extends State<NumericMathBox> {
  TextEditingController? _internalController;
  FocusNode? _internalFocusNode;
  final LayerLink _layerLink = LayerLink();
  OverlayEntry? _toolbarOverlay;

  bool _suppressTextSync = false;
  bool _isUserTyping = false;
  bool _didSubmitThisFrame = false;
  double _lastCommittedValue = 0.0;
  String _livePreviewText = '';

  TextEditingController get _effectiveController =>
      widget.controller ?? _internalController!;

  FocusNode get _effectiveFocusNode => widget.focusNode ?? _internalFocusNode!;

  bool get _isLocked => widget.isReadOnly || !widget.enabled;

  @override
  void initState() {
    super.initState();
    if (widget.controller == null) {
      _internalController = TextEditingController();
    }
    if (widget.focusNode == null) {
      _internalFocusNode = FocusNode();
    }

    _initInitialValue();
    _effectiveController.addListener(_onControllerTextChanged);
    _effectiveFocusNode.addListener(_onFocusChanged);
  }

  void _initInitialValue() {
    if (widget.value != null) {
      _lastCommittedValue = _clampValue(widget.value!);
      if (widget.controller == null || _effectiveController.text.isEmpty) {
        _setControllerTextSilently(_format(_lastCommittedValue));
      }
    } else if (_effectiveController.text.trim().isNotEmpty) {
      final parsed =
          NumericMathBox.tryEvaluateExpression(_effectiveController.text);
      _lastCommittedValue = _clampValue(parsed ?? 0.0);
    } else {
      _lastCommittedValue = _clampValue(0.0);
    }
  }

  @override
  void didUpdateWidget(covariant NumericMathBox oldWidget) {
    super.didUpdateWidget(oldWidget);

    if (widget.controller != oldWidget.controller) {
      oldWidget.controller?.removeListener(_onControllerTextChanged);
      _internalController?.removeListener(_onControllerTextChanged);
      if (widget.controller != null) {
        _internalController?.dispose();
        _internalController = null;
      } else {
        _internalController ??= TextEditingController();
      }
      _effectiveController.addListener(_onControllerTextChanged);
    }

    if (widget.focusNode != oldWidget.focusNode) {
      oldWidget.focusNode?.removeListener(_onFocusChanged);
      _internalFocusNode?.removeListener(_onFocusChanged);
      if (widget.focusNode != null) {
        _internalFocusNode?.dispose();
        _internalFocusNode = null;
      } else {
        _internalFocusNode ??= FocusNode();
      }
      _effectiveFocusNode.addListener(_onFocusChanged);
    }

    if (widget.value != null &&
        (!_isUserTyping || !_effectiveFocusNode.hasFocus)) {
      final clamped = _clampValue(widget.value!);
      if ((clamped - _lastCommittedValue).abs() > 1e-9 ||
          widget.decimalPlaces != oldWidget.decimalPlaces ||
          widget.fixedDecimals != oldWidget.fixedDecimals) {
        _lastCommittedValue = clamped;
        _setControllerTextSilently(_format(clamped));
      }
    }
  }

  @override
  void dispose() {
    _removeToolbarOverlay();
    try {
      _effectiveController.removeListener(_onControllerTextChanged);
    } catch (_) {}
    try {
      _effectiveFocusNode.removeListener(_onFocusChanged);
    } catch (_) {}
    super.dispose();
    _internalController?.dispose();
    _internalFocusNode?.dispose();
  }

  double _clampValue(double val) {
    final places = widget.decimalPlaces.clamp(0, 6);
    final factor = math.pow(10, places).toDouble();
    double res = (val * factor).roundToDouble() / factor;
    if (res == -0.0) res = 0.0;
    if (!widget.allowNegative && res < 0) res = 0.0;
    if (widget.minValue.isFinite && res < widget.minValue) {
      res = widget.minValue;
    }
    if (widget.maxValue.isFinite && res > widget.maxValue) {
      res = widget.maxValue;
    }
    return res;
  }

  String _format(double val) {
    return NumericMathBox.formatValueText(
      val,
      decimalPlaces: widget.decimalPlaces,
      fixedDecimals: widget.fixedDecimals,
    );
  }

  void _setControllerTextSilently(String text) {
    _suppressTextSync = true;
    try {
      _effectiveController.value = TextEditingValue(
        text: text,
        selection: TextSelection.collapsed(offset: text.length),
      );
      if (mounted && _livePreviewText.isNotEmpty) {
        setState(() => _livePreviewText = '');
      } else {
        _livePreviewText = '';
      }
    } finally {
      _suppressTextSync = false;
    }
  }

  void _onFocusChanged() {
    if (!mounted) return;
    if (_effectiveFocusNode.hasFocus) {
      if (widget.selectAllOnFocus && !_isLocked) {
        WidgetsBinding.instance.addPostFrameCallback((_) {
          if (!mounted || !_effectiveFocusNode.hasFocus) return;
          final len = _effectiveController.text.length;
          _effectiveController.selection =
              TextSelection(baseOffset: 0, extentOffset: len);
        });
      }
      if (widget.showMathToolbar && !_isLocked) {
        _showToolbarOverlay();
      }
    } else {
      _removeToolbarOverlay();
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (!mounted || _effectiveFocusNode.hasFocus) return;
        _commitExpressionAndSync();
      });
    }
  }

  void _onControllerTextChanged() {
    if (_suppressTextSync || _isLocked) return;
    _isUserTyping = true;

    final raw = _effectiveController.text.trim();
    if (widget.showCalcBadge && NumericMathBox.containsMathOperators(raw)) {
      final preview = NumericMathBox.tryEvaluateExpression(raw);
      if (preview != null) {
        final clamped = _clampValue(preview);
        final formatted = _format(clamped);
        if (mounted) {
          setState(() => _livePreviewText = '= $formatted');
        }
        if (widget.evaluateWhileTyping) {
          widget.onChanged?.call(formatted);
        }
        return;
      }
    }

    if (mounted && _livePreviewText.isNotEmpty) {
      setState(() => _livePreviewText = '');
    }

    if (widget.evaluateWhileTyping) {
      final norm = NumericMathBox.normalizeMathExpression(raw);
      final parsed = double.tryParse(norm);
      if (parsed != null && parsed.isFinite) {
        final clamped = _clampValue(parsed);
        widget.onValueChanged?.call(clamped);
        widget.onChanged?.call(_format(clamped));
      } else if (raw.isEmpty) {
        widget.onChanged?.call('');
      }
    }
  }

  void _safeExitInput() {
    if (!mounted) return;
    _removeToolbarOverlay();
    _effectiveFocusNode.unfocus();
    NumericMathBox.dismissKeyboard(context);
  }

  void _commitExpressionAndSync({
    bool notifySubmit = false,
    bool fromImeAction = false,
  }) {
    if (!mounted) return;
    if (_isLocked) {
      _isUserTyping = false;
      if (mounted && _livePreviewText.isNotEmpty) {
        setState(() => _livePreviewText = '');
      }
      if (fromImeAction && widget.unfocusOnSubmit) {
        _safeExitInput();
      }
      return;
    }

    _isUserTyping = false;
    final raw = _effectiveController.text.trim();
    final oldVal = _lastCommittedValue;

    double targetVal;
    if (raw.isEmpty) {
      targetVal = _clampValue(0.0);
    } else {
      final evaluated = NumericMathBox.tryEvaluateExpression(raw);
      targetVal =
          evaluated != null ? _clampValue(evaluated) : _lastCommittedValue;
    }

    _lastCommittedValue = targetVal;
    final formatted = _format(targetVal);
    _setControllerTextSilently(formatted);

    if ((targetVal - oldVal).abs() > 1e-9 || raw != formatted) {
      widget.onValueChanged?.call(targetVal);
      widget.onChanged?.call(formatted);
    }
    if (notifySubmit) {
      if (_didSubmitThisFrame) return;
      _didSubmitThisFrame = true;
      Future.microtask(() => _didSubmitThisFrame = false);

      final effectiveAction = widget.textInputAction ?? TextInputAction.done;
      final bool shouldMoveNext =
          fromImeAction && effectiveAction == TextInputAction.next;

      // فكّ التركيز وإغلاق لوحة المفاتيح قبل تنفيذ رد الاستدعاء عندما يكون الحقل داخل نافذة قد تُغلق فورياً.
      if (fromImeAction && widget.unfocusOnSubmit && !shouldMoveNext && mounted) {
        _safeExitInput();
      }

      widget.onSubmitted?.call(targetVal);
      widget.onEditingComplete?.call();

      if (shouldMoveNext &&
          widget.unfocusOnSubmit &&
          mounted &&
          widget.onSubmitted == null &&
          widget.onEditingComplete == null) {
        final moved = FocusScope.of(context).nextFocus();
        if (!moved) {
          _safeExitInput();
        }
      }
    }
  }

  void _insertToken(String token) {
    if (_isLocked) return;
    if (token == '=') {
      _commitExpressionAndSync(notifySubmit: true);
      return;
    }
    final ctrl = _effectiveController;
    final sel = ctrl.selection;
    final text = ctrl.text;
    final int start = sel.isValid ? sel.start : text.length;
    final int end = sel.isValid ? sel.end : text.length;
    final newText = text.replaceRange(start, end, token);
    ctrl.value = TextEditingValue(
      text: newText,
      selection: TextSelection.collapsed(offset: start + token.length),
    );
  }

  void _showToolbarOverlay() {
    if (_toolbarOverlay != null) return;
    final overlay = Overlay.maybeOf(context);
    if (overlay == null) return;

    _toolbarOverlay = OverlayEntry(
      builder: (ctx) => Positioned(
        width: 248,
        child: CompositedTransformFollower(
          link: _layerLink,
          showWhenUnlinked: false,
          targetAnchor: Alignment.bottomCenter,
          followerAnchor: Alignment.topCenter,
          offset: const Offset(0, 4),
          child: Material(
            elevation: 6,
            borderRadius: BorderRadius.circular(10),
            color: const Color(0xFF1E293B),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 4),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                children: ['+', '-', '×', '÷', '(', ')', '%', '=']
                    .map((op) => InkWell(
                          borderRadius: BorderRadius.circular(6),
                          onTap: () => _insertToken(op),
                          child: Container(
                            width: 26,
                            height: 28,
                            alignment: Alignment.center,
                            decoration: BoxDecoration(
                              color: op == '='
                                  ? const Color(0xFF0EA5E9)
                                  : Colors.white.withValues(alpha: 0.10),
                              borderRadius: BorderRadius.circular(6),
                            ),
                            child: Text(
                              op,
                              style: const TextStyle(
                                color: Colors.white,
                                fontWeight: FontWeight.bold,
                                fontSize: 13,
                              ),
                            ),
                          ),
                        ))
                    .toList(),
              ),
            ),
          ),
        ),
      ),
    );
    overlay.insert(_toolbarOverlay!);
  }

  void _removeToolbarOverlay() {
    final entry = _toolbarOverlay;
    _toolbarOverlay = null;
    if (entry != null) {
      try {
        entry.remove();
      } catch (_) {}
    }
  }

  InputDecoration _buildDecoration() {
    if (widget.decoration != null) {
      return widget.decoration!;
    }
    return InputDecoration(
      labelText: widget.labelText,
      hintText: widget.hintText,
      prefixIcon: widget.prefixIcon,
      isDense: true,
      filled: widget.fillColor != null || _isLocked,
      fillColor: widget.fillColor ??
          (_isLocked ? const Color(0xFFF8FAFC) : Colors.white),
      contentPadding: widget.contentPadding ??
          const EdgeInsets.symmetric(horizontal: 10, vertical: 10),
      border: OutlineInputBorder(
        borderRadius: BorderRadius.circular(widget.borderRadius),
      ),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(widget.borderRadius),
        borderSide: const BorderSide(color: Color(0xFFE2E8F0)),
      ),
      focusedBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(widget.borderRadius),
        borderSide: const BorderSide(color: Color(0xFF0D9488), width: 1.5),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return CompositedTransformTarget(
      link: _layerLink,
      child: Stack(
        clipBehavior: Clip.none,
        children: [
          TextField(
            controller: _effectiveController,
            focusNode: _effectiveFocusNode,
            enabled: widget.enabled,
            readOnly: widget.isReadOnly,
            textAlign: widget.textAlign,
            textDirection: TextDirection.ltr,
            keyboardType: TextInputType.numberWithOptions(
              decimal: widget.decimalPlaces > 0,
              signed: widget.allowNegative,
            ),
            textInputAction: widget.textInputAction ?? TextInputAction.done,
            style: widget.style ??
                const TextStyle(
                  fontSize: 14,
                  fontWeight: FontWeight.bold,
                  color: Color(0xFF0F172A),
                ),
            inputFormatters: [
              _MathInputFormatter(),
            ],
            decoration: _buildDecoration(),
            onSubmitted: (_) =>
                _commitExpressionAndSync(notifySubmit: true, fromImeAction: true),
            onEditingComplete: () =>
                _commitExpressionAndSync(notifySubmit: true, fromImeAction: true),
          ),
          if (widget.showCalcBadge && _livePreviewText.isNotEmpty)
            Positioned(
              top: -10,
              right: 6,
              child: IgnorePointer(
                child: Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                  decoration: BoxDecoration(
                    color: const Color(0xFF1E293B),
                    borderRadius: BorderRadius.circular(6),
                    boxShadow: [
                      BoxShadow(
                        color: Colors.black.withValues(alpha: 0.18),
                        blurRadius: 4,
                        offset: const Offset(0, 2),
                      ),
                    ],
                  ),
                  child: Text(
                    _livePreviewText,
                    style: const TextStyle(
                      fontSize: 10,
                      fontWeight: FontWeight.bold,
                      color: Color(0xFF38BDF8),
                    ),
                  ),
                ),
              ),
            ),
        ],
      ),
    );
  }
}

class _MathInputFormatter extends TextInputFormatter {
  static final RegExp _allowedChar = RegExp(
    r'[0-9\u0660-\u0669\u06F0-\u06F9\.,\u066B+\-*/×✕÷−()% ]',
  );

  @override
  TextEditingValue formatEditUpdate(
    TextEditingValue oldValue,
    TextEditingValue newValue,
  ) {
    final text = newValue.text;
    for (int i = 0; i < text.length; i++) {
      if (!_allowedChar.hasMatch(text[i])) {
        return oldValue;
      }
    }
    return newValue;
  }
}

class _MathParser {
  final String _text;
  int _pos = 0;

  _MathParser(this._text);

  double? parse() {
    if (_text.isEmpty) return null;
    final val = _parseAddSub();
    if (val == null || _pos != _text.length) return null;
    return val;
  }

  double? _parseAddSub() {
    final double? firstLeft = _parseMulDiv();
    if (firstLeft == null) return null;
    double left = firstLeft;

    while (_pos < _text.length) {
      final op = _text[_pos];
      if (op != '+' && op != '-') break;
      _pos++;

      final rhs = _parseMulDivWithPercentFlag();
      if (rhs == null) return null;

      double rhsVal = rhs.value;
      if (rhs.isPercent) {
        // سلوك الآلة الحاسبة المحاسبية: 100 + 15% = 115، و 100 - 15% = 85
        rhsVal = left * rhsVal;
      }

      left = (op == '+') ? (left + rhsVal) : (left - rhsVal);
    }
    return left;
  }

  double? _parseMulDiv() {
    return _parseMulDivWithPercentFlag()?.value;
  }

  _ParsedTerm? _parseMulDivWithPercentFlag() {
    final first = _parseUnary();
    if (first == null) return null;
    double value = first.value;
    bool wasPercent = first.isPercent;

    while (_pos < _text.length) {
      final op = _text[_pos];
      if (op != '*' && op != '/') break;
      _pos++;
      wasPercent = false;

      final rhs = _parseUnary();
      if (rhs == null) return null;

      if (op == '*') {
        value *= rhs.value;
      } else {
        if (rhs.value == 0) return null;
        value /= rhs.value;
      }
    }
    return _ParsedTerm(value, wasPercent);
  }

  _ParsedTerm? _parseUnary() {
    if (_pos >= _text.length) return null;
    int sign = 1;
    while (_pos < _text.length && (_text[_pos] == '+' || _text[_pos] == '-')) {
      if (_text[_pos] == '-') sign = -sign;
      _pos++;
    }

    double? val = _parsePrimary();
    if (val == null) return null;
    val *= sign;

    bool isPercent = false;
    while (_pos < _text.length && _text[_pos] == '%') {
      val = val! / 100.0;
      isPercent = true;
      _pos++;
    }
    return _ParsedTerm(val!, isPercent);
  }

  double? _parsePrimary() {
    if (_pos >= _text.length) return null;
    if (_text[_pos] == '(') {
      _pos++;
      final inner = _parseAddSub();
      if (inner == null) return null;
      if (_pos >= _text.length || _text[_pos] != ')') return null;
      _pos++;
      return inner;
    }

    final int start = _pos;
    bool hasDigit = false;
    bool hasDot = false;
    while (_pos < _text.length) {
      final c = _text[_pos];
      final code = c.codeUnitAt(0);
      if (code >= 0x30 && code <= 0x39) {
        hasDigit = true;
        _pos++;
      } else if (c == '.' && !hasDot) {
        hasDot = true;
        _pos++;
      } else {
        break;
      }
    }

    if (!hasDigit) return null;
    return double.tryParse(_text.substring(start, _pos));
  }
}

class _ParsedTerm {
  final double value;
  final bool isPercent;
  _ParsedTerm(this.value, this.isPercent);
}
