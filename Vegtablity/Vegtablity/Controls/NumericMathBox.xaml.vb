Imports System.Globalization
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media

Namespace Controls
    ''' <summary>
    ''' أداة إدخال رقمية عامة تدعم التحديد التلقائي عند التركيز أو النقر بالماوس
    ''' وتنفيذ العمليات الحسابية (+، -، *، /، %، والأقواس) وعرض الناتج وحفظه تلقائياً.
    ''' </summary>
    Public Class NumericMathBox
        Inherits UserControl

        ' ══════════════════════════════════════════════════════
        '  Dependency Properties
        ' ══════════════════════════════════════════════════════

        Public Shared ReadOnly ValueProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(Value), GetType(Decimal), GetType(NumericMathBox),
                New FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                              AddressOf OnValueChanged))

        Public Property Value As Decimal
            Get
                Return CDec(GetValue(ValueProperty))
            End Get
            Set(val As Decimal)
                SetValue(ValueProperty, val)
            End Set
        End Property

        Public Shared ReadOnly IntValueProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(IntValue), GetType(Integer), GetType(NumericMathBox),
                New FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                              AddressOf OnIntValueChanged))

        Public Property IntValue As Integer
            Get
                Return CInt(GetValue(IntValueProperty))
            End Get
            Set(val As Integer)
                SetValue(IntValueProperty, val)
            End Set
        End Property

        Public Shared ReadOnly NullableValueProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(NullableValue), GetType(Decimal?), GetType(NumericMathBox),
                New FrameworkPropertyMetadata(CType(Nothing, Decimal?), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                              AddressOf OnNullableValueChanged))

        Public Property NullableValue As Decimal?
            Get
                Return CType(GetValue(NullableValueProperty), Decimal?)
            End Get
            Set(val As Decimal?)
                SetValue(NullableValueProperty, val)
            End Set
        End Property

        Public Shared ReadOnly DecimalPlacesProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(DecimalPlaces), GetType(Integer), GetType(NumericMathBox),
                New PropertyMetadata(3, AddressOf OnFormatChanged))

        Public Property DecimalPlaces As Integer
            Get
                Return CInt(GetValue(DecimalPlacesProperty))
            End Get
            Set(val As Integer)
                SetValue(DecimalPlacesProperty, val)
            End Set
        End Property

        Public Shared ReadOnly DisplayFormatProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(DisplayFormat), GetType(String), GetType(NumericMathBox),
                New PropertyMetadata(String.Empty, AddressOf OnFormatChanged))

        Public Property DisplayFormat As String
            Get
                Return CStr(GetValue(DisplayFormatProperty))
            End Get
            Set(val As String)
                SetValue(DisplayFormatProperty, val)
            End Set
        End Property

        Public Shared ReadOnly AllowNegativeProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(AllowNegative), GetType(Boolean), GetType(NumericMathBox),
                New PropertyMetadata(False))

        Public Property AllowNegative As Boolean
            Get
                Return CBool(GetValue(AllowNegativeProperty))
            End Get
            Set(val As Boolean)
                SetValue(AllowNegativeProperty, val)
            End Set
        End Property

        Public Shared ReadOnly MinValueProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(MinValue), GetType(Decimal), GetType(NumericMathBox),
                New PropertyMetadata(Decimal.MinValue))

        Public Property MinValue As Decimal
            Get
                Return CDec(GetValue(MinValueProperty))
            End Get
            Set(val As Decimal)
                SetValue(MinValueProperty, val)
            End Set
        End Property

        Public Shared ReadOnly MaxValueProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(MaxValue), GetType(Decimal), GetType(NumericMathBox),
                New PropertyMetadata(Decimal.MaxValue))

        Public Property MaxValue As Decimal
            Get
                Return CDec(GetValue(MaxValueProperty))
            End Get
            Set(val As Decimal)
                SetValue(MaxValueProperty, val)
            End Set
        End Property

        Public Shared ReadOnly IsReadOnlyProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(IsReadOnly), GetType(Boolean), GetType(NumericMathBox),
                New PropertyMetadata(False, AddressOf OnIsReadOnlyChanged))

        Public Property IsReadOnly As Boolean
            Get
                Return CBool(GetValue(IsReadOnlyProperty))
            End Get
            Set(val As Boolean)
                SetValue(IsReadOnlyProperty, val)
            End Set
        End Property

        Public Shared ReadOnly TextAlignmentProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(TextAlignment), GetType(TextAlignment), GetType(NumericMathBox),
                New PropertyMetadata(TextAlignment.Center, AddressOf OnTextAlignmentChanged))

        Public Property TextAlignment As TextAlignment
            Get
                Return CType(GetValue(TextAlignmentProperty), TextAlignment)
            End Get
            Set(val As TextAlignment)
                SetValue(TextAlignmentProperty, val)
            End Set
        End Property

        Public Shared ReadOnly HorizontalTextAlignmentProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(HorizontalTextAlignment), GetType(HorizontalAlignment), GetType(NumericMathBox),
                New PropertyMetadata(HorizontalAlignment.Center))

        Public Property HorizontalTextAlignment As HorizontalAlignment
            Get
                Return CType(GetValue(HorizontalTextAlignmentProperty), HorizontalAlignment)
            End Get
            Set(val As HorizontalAlignment)
                SetValue(HorizontalTextAlignmentProperty, val)
            End Set
        End Property

        Public Shared ReadOnly BoxFontSizeProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(BoxFontSize), GetType(Double), GetType(NumericMathBox),
                New PropertyMetadata(13.0R))

        Public Property BoxFontSize As Double
            Get
                Return CDbl(GetValue(BoxFontSizeProperty))
            End Get
            Set(val As Double)
                SetValue(BoxFontSizeProperty, val)
            End Set
        End Property

        Public Shared ReadOnly BoxFontWeightProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(BoxFontWeight), GetType(FontWeight), GetType(NumericMathBox),
                New PropertyMetadata(FontWeights.SemiBold))

        Public Property BoxFontWeight As FontWeight
            Get
                Return CType(GetValue(BoxFontWeightProperty), FontWeight)
            End Get
            Set(val As FontWeight)
                SetValue(BoxFontWeightProperty, val)
            End Set
        End Property

        Public Shared ReadOnly TextForegroundProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(TextForeground), GetType(Brush), GetType(NumericMathBox),
                New PropertyMetadata(New SolidColorBrush(Color.FromRgb(15, 23, 42))))

        Public Property TextForeground As Brush
            Get
                Return TryCast(GetValue(TextForegroundProperty), Brush)
            End Get
            Set(val As Brush)
                SetValue(TextForegroundProperty, val)
            End Set
        End Property

        Public Shared ReadOnly BoxBackgroundProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(BoxBackground), GetType(Brush), GetType(NumericMathBox),
                New PropertyMetadata(Brushes.White))

        Public Property BoxBackground As Brush
            Get
                Return TryCast(GetValue(BoxBackgroundProperty), Brush)
            End Get
            Set(val As Brush)
                SetValue(BoxBackgroundProperty, val)
            End Set
        End Property

        Public Shared ReadOnly WatermarkProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(Watermark), GetType(String), GetType(NumericMathBox),
                New PropertyMetadata(String.Empty))

        Public Property Watermark As String
            Get
                Return CStr(GetValue(WatermarkProperty))
            End Get
            Set(val As String)
                SetValue(WatermarkProperty, val)
            End Set
        End Property

        Public Shared ReadOnly ShowCalcBadgeProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ShowCalcBadge), GetType(Boolean), GetType(NumericMathBox),
                New PropertyMetadata(True))

        Public Property ShowCalcBadge As Boolean
            Get
                Return CBool(GetValue(ShowCalcBadgeProperty))
            End Get
            Set(val As Boolean)
                SetValue(ShowCalcBadgeProperty, val)
            End Set
        End Property

        Public Shared ReadOnly LivePreviewTextProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(LivePreviewText), GetType(String), GetType(NumericMathBox),
                New PropertyMetadata(String.Empty))

        Public Property LivePreviewText As String
            Get
                Return CStr(GetValue(LivePreviewTextProperty))
            End Get
            Private Set(val As String)
                SetValue(LivePreviewTextProperty, val)
            End Set
        End Property

        Public Shared ReadOnly HasLivePreviewProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(HasLivePreview), GetType(Boolean), GetType(NumericMathBox),
                New PropertyMetadata(False))

        Public Property HasLivePreview As Boolean
            Get
                Return CBool(GetValue(HasLivePreviewProperty))
            End Get
            Private Set(val As Boolean)
                SetValue(HasLivePreviewProperty, val)
            End Set
        End Property

        ' ══════════════════════════════════════════════════════
        '  Events & State
        ' ══════════════════════════════════════════════════════

        Public Event ValueChanged As EventHandler
        Public Event EnterCommitted As EventHandler

        Private _suppressTextSync As Boolean = False
        Private _isUserTyping As Boolean = False
        Private _explicitBackgroundSet As Boolean = False

        Public Sub New()
            InitializeComponent()
            AddHandler Loaded, AddressOf OnControlLoaded
        End Sub

        Private Sub OnControlLoaded(sender As Object, e As RoutedEventArgs)
            SyncTextFromValue()
            UpdateReadOnlyVisual()
        End Sub

        Public Overloads Sub Focus()
            If InnerBox IsNot Nothing Then
                InnerBox.Focus()
                InnerBox.SelectAll()
            End If
        End Sub

        Public Sub FocusAndSelectAll()
            Focus()
        End Sub

        Public Sub SelectAll()
            If InnerBox IsNot Nothing Then
                InnerBox.SelectAll()
            End If
        End Sub

        Public Sub CommitCurrentText()
            CommitExpressionAndSync()
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Property Synchronization
        ' ══════════════════════════════════════════════════════

        Private Shared Sub OnValueChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, NumericMathBox)
            If ctrl Is Nothing Then Return
            Dim decVal = CDec(e.NewValue)
            Dim roundedInt = CInt(Math.Round(decVal, 0, MidpointRounding.AwayFromZero))
            If ctrl.IntValue <> roundedInt Then ctrl.SetCurrentValue(IntValueProperty, roundedInt)
            If Not ctrl.NullableValue.HasValue OrElse ctrl.NullableValue.Value <> decVal Then
                ctrl.SetCurrentValue(NullableValueProperty, CType(decVal, Decimal?))
            End If
            If Not ctrl._isUserTyping Then
                ctrl.SyncTextFromValue()
            End If
        End Sub

        Private Shared Sub OnIntValueChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, NumericMathBox)
            If ctrl Is Nothing Then Return
            Dim nextDec = CDec(CInt(e.NewValue))
            If ctrl.Value <> nextDec Then ctrl.SetCurrentValue(ValueProperty, nextDec)
        End Sub

        Private Shared Sub OnNullableValueChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, NumericMathBox)
            If ctrl Is Nothing Then Return
            Dim nv = CType(e.NewValue, Decimal?)
            Dim nextDec = If(nv.HasValue, nv.Value, 0D)
            If ctrl.Value <> nextDec Then ctrl.SetCurrentValue(ValueProperty, nextDec)
        End Sub

        Private Shared Sub OnFormatChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, NumericMathBox)
            If ctrl IsNot Nothing AndAlso Not ctrl._isUserTyping Then
                ctrl.SyncTextFromValue()
            End If
        End Sub

        Private Shared Sub OnIsReadOnlyChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, NumericMathBox)
            If ctrl IsNot Nothing Then
                ctrl.UpdateReadOnlyVisual()
            End If
        End Sub

        Private Shared Sub OnTextAlignmentChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, NumericMathBox)
            If ctrl Is Nothing Then Return
            Select Case ctrl.TextAlignment
                Case TextAlignment.Right
                    ctrl.HorizontalTextAlignment = HorizontalAlignment.Right
                Case TextAlignment.Left
                    ctrl.HorizontalTextAlignment = HorizontalAlignment.Left
                Case Else
                    ctrl.HorizontalTextAlignment = HorizontalAlignment.Center
            End Select
        End Sub

        Private Sub UpdateReadOnlyVisual()
            If InnerBox Is Nothing Then Return
            If IsReadOnly AndAlso Object.Equals(BoxBackground, Brushes.White) Then
                InnerBox.Background = New SolidColorBrush(Color.FromRgb(248, 250, 252))
            Else
                InnerBox.Background = BoxBackground
            End If
        End Sub

        Private Function GetActiveFormat() As String
            If Not String.IsNullOrWhiteSpace(DisplayFormat) Then Return DisplayFormat
            If DecimalPlaces <= 0 Then Return "0"
            Return "0." & New String("#"c, DecimalPlaces)
        End Function

        Private Function FormatValueText(val As Decimal) As String
            Dim places = Math.Max(0, Math.Min(6, DecimalPlaces))
            Dim rounded = Math.Round(val, places, MidpointRounding.AwayFromZero)
            Return rounded.ToString(GetActiveFormat(), CultureInfo.InvariantCulture)
        End Function

        Private Sub SyncTextFromValue()
            If InnerBox Is Nothing Then Return
            _suppressTextSync = True
            Try
                InnerBox.Text = FormatValueText(Value)
                LivePreviewText = String.Empty
                HasLivePreview = False
            Finally
                _suppressTextSync = False
            End Try
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Input Filtering, Evaluation & Keyboard Handling
        ' ══════════════════════════════════════════════════════

        Private Sub InnerBox_TextChanged(sender As Object, e As TextChangedEventArgs)
            If _suppressTextSync OrElse IsReadOnly Then Return
            _isUserTyping = True

            Dim raw = If(InnerBox.Text, String.Empty).Trim()
            If ShowCalcBadge AndAlso ContainsMathOperators(raw) Then
                Dim previewVal As Decimal
                If TryEvaluateExpression(raw, previewVal) Then
                    previewVal = ClampValue(previewVal)
                    LivePreviewText = "= " & FormatValueText(previewVal)
                    HasLivePreview = True
                    Return
                End If
            End If

            LivePreviewText = String.Empty
            HasLivePreview = False
        End Sub

        Private Sub InnerBox_PreviewTextInput(sender As Object, e As TextCompositionEventArgs)
            If IsReadOnly Then
                e.Handled = True
                Return
            End If

            For Each ch In e.Text
                If Not IsAllowedMathInputChar(ch) Then
                    e.Handled = True
                    Return
                End If
            Next
        End Sub

        Private Sub InnerBox_Pasting(sender As Object, e As DataObjectPastingEventArgs)
            If IsReadOnly Then
                e.CancelCommand()
                Return
            End If

            If e.DataObject.GetDataPresent(GetType(String)) Then
                Dim pasted = CStr(e.DataObject.GetData(GetType(String)))
                If String.IsNullOrWhiteSpace(pasted) Then
                    e.CancelCommand()
                    Return
                End If
                For Each ch In pasted.Trim()
                    If Not IsAllowedMathInputChar(ch) AndAlso ch <> ","c Then
                        e.CancelCommand()
                        Return
                    End If
                Next
            Else
                e.CancelCommand()
            End If
        End Sub

        Private Sub InnerBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter OrElse e.Key = Key.Return Then
                e.Handled = True
                CommitExpressionAndSync()
                RaiseEvent EnterCommitted(Me, EventArgs.Empty)
            ElseIf e.Key = Key.Escape Then
                _isUserTyping = False
                SyncTextFromValue()
                InnerBox.SelectAll()
                e.Handled = True
            End If
        End Sub

        Private Sub InnerBox_LostFocus(sender As Object, e As RoutedEventArgs)
            CommitExpressionAndSync()
        End Sub

        ''' <summary>تثبيت وتقييم أي معادلة أو رقم معلق فوراً قبل التنقل لخلية أخرى.</summary>
        Public Sub CommitPendingInput()
            CommitExpressionAndSync()
        End Sub

        Private Sub CommitExpressionAndSync()
            If IsReadOnly OrElse InnerBox Is Nothing Then
                _isUserTyping = False
                LivePreviewText = String.Empty
                HasLivePreview = False
                Return
            End If

            _isUserTyping = False
            Dim raw = If(InnerBox.Text, String.Empty).Trim()
            Dim oldVal = Value

            If String.IsNullOrWhiteSpace(raw) Then
                Dim zeroClamped = ClampValue(0D)
                Value = zeroClamped
                SyncTextFromValue()
                If oldVal <> zeroClamped Then RaiseEvent ValueChanged(Me, EventArgs.Empty)
                Return
            End If

            Dim evaluated As Decimal
            If TryEvaluateExpression(raw, evaluated) Then
                Dim nextVal = ClampValue(evaluated)
                Value = nextVal
                SyncTextFromValue()
                If oldVal <> nextVal Then
                    RaiseEvent ValueChanged(Me, EventArgs.Empty)
                End If
            Else
                ' صيغة غير مكتملة أو غير صالحة → استعادة آخر قيمة صحيحة
                SyncTextFromValue()
            End If
        End Sub

        Private Function ClampValue(val As Decimal) As Decimal
            Dim places = Math.Max(0, Math.Min(6, DecimalPlaces))
            Dim result = Math.Round(val, places, MidpointRounding.AwayFromZero)
            If Not AllowNegative AndAlso result < 0D Then result = 0D
            If result < MinValue Then result = MinValue
            If result > MaxValue Then result = MaxValue
            Return result
        End Function

        Private Shared Function IsAllowedMathInputChar(ch As Char) As Boolean
            If Char.IsDigit(ch) Then Return True
            Select Case ch
                Case "."c, ","c, ChrW(&H66B), "+"c, "-"c, "*"c, "/"c, "×"c, "÷"c, "−"c, "("c, ")"c, "%"c, " "c
                    Return True
            End Select
            Return False
        End Function

        Private Shared Function ContainsMathOperators(raw As String) As Boolean
            If String.IsNullOrWhiteSpace(raw) Then Return False
            Dim norm = NormalizeMathExpression(raw)
            For i As Integer = 0 To norm.Length - 1
                Dim c = norm(i)
                If c = "+"c OrElse c = "*"c OrElse c = "/"c OrElse c = "%"c OrElse c = "("c OrElse c = ")"c Then
                    Return True
                End If
                If c = "-"c AndAlso i > 0 Then
                    Return True
                End If
            Next
            Return False
        End Function

        ' ══════════════════════════════════════════════════════
        '  Safe Decimal Arithmetic Parser (+, -, *, /, %, ())
        ' ══════════════════════════════════════════════════════

        Public Shared Function NormalizeMathExpression(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return String.Empty

            Dim sb As New StringBuilder(raw.Length)
            For Each ch In raw
                Dim code = AscW(ch)
                If code >= &H660 AndAlso code <= &H669 Then
                    sb.Append(ChrW(AscW("0"c) + (code - &H660)))
                ElseIf code >= &H6F0 AndAlso code <= &H6F9 Then
                    sb.Append(ChrW(AscW("0"c) + (code - &H6F0)))
                ElseIf ch = "×"c OrElse ch = "✕"c Then
                    sb.Append("*"c)
                ElseIf ch = "÷"c Then
                    sb.Append("/"c)
                ElseIf ch = "−"c Then
                    sb.Append("-"c)
                ElseIf ch = ChrW(&H66B) Then
                    sb.Append("."c)
                ElseIf ch = " "c OrElse ch = vbTab(0) Then
                    ' ignore whitespace inside numbers/expressions
                Else
                    sb.Append(ch)
                End If
            Next

            Dim text = sb.ToString()
            ' معالجة الفاصلة: إزالة فواصل الآلاف عند وجود نقطة عشرية، أو تحويل الفاصلة العشرية المفردة إلى نقطة
            If text.Contains(",") Then
                If text.Contains(".") OrElse Regex.IsMatch(text, "^\d{1,3}(,\d{3})+$") Then
                    text = text.Replace(",", String.Empty)
                Else
                    text = text.Replace(",", ".")
                End If
            End If
            Return text
        End Function

        Public Shared Function TryEvaluateExpression(raw As String, ByRef result As Decimal) As Boolean
            result = 0D
            Dim expr = NormalizeMathExpression(raw)
            If String.IsNullOrWhiteSpace(expr) Then Return False

            ' إتاحة كتابة رقم بسيط مباشر سريعاً قبل المحلل الكامل
            Dim directVal As Decimal
            If Decimal.TryParse(expr, NumberStyles.Number, CultureInfo.InvariantCulture, directVal) Then
                result = directVal
                Return True
            End If

            Try
                Dim parser As New MathParser(expr)
                Dim parsedVal As Decimal = 0D
                If parser.TryParse(parsedVal) Then
                    result = parsedVal
                    Return True
                End If
            Catch
            End Try
            Return False
        End Function

        Private NotInheritable Class MathParser
            Private ReadOnly _text As String
            Private _pos As Integer = 0

            Public Sub New(text As String)
                _text = If(text, String.Empty)
            End Sub

            Public Function TryParse(ByRef value As Decimal) As Boolean
                If String.IsNullOrEmpty(_text) Then Return False
                If Not ParseAddSub(value) Then Return False
                Return _pos = _text.Length
            End Function

            Private Function ParseAddSub(ByRef value As Decimal) As Boolean
                If Not ParseMulDiv(value) Then Return False

                While _pos < _text.Length
                    Dim op = _text(_pos)
                    If op <> "+"c AndAlso op <> "-"c Then Exit While
                    _pos += 1

                    Dim rhsIsPercent As Boolean = False
                    Dim rhs As Decimal = 0D
                    If Not ParseMulDiv(rhs, rhsIsPercent) Then Return False

                    If rhsIsPercent Then
                        ' سلوك الآلة الحاسبة المحاسبية: 100 + 15% = 115، و 100 - 15% = 85
                        rhs = value * rhs
                    End If

                    If op = "+"c Then
                        value += rhs
                    Else
                        value -= rhs
                    End If
                End While
                Return True
            End Function

            Private Function ParseMulDiv(ByRef value As Decimal, Optional ByRef wasPercent As Boolean = False) As Boolean
                Dim firstPercent As Boolean = False
                If Not ParseUnary(value, firstPercent) Then Return False
                wasPercent = firstPercent

                While _pos < _text.Length
                    Dim op = _text(_pos)
                    If op <> "*"c AndAlso op <> "/"c Then Exit While
                    _pos += 1
                    wasPercent = False

                    Dim rhs As Decimal = 0D
                    Dim dummyPct As Boolean = False
                    If Not ParseUnary(rhs, dummyPct) Then Return False

                    If op = "*"c Then
                        value *= rhs
                    Else
                        If rhs = 0D Then Return False
                        value /= rhs
                    End If
                End While
                Return True
            End Function

            Private Function ParseUnary(ByRef value As Decimal, ByRef wasPercent As Boolean) As Boolean
                wasPercent = False
                If _pos >= _text.Length Then Return False

                Dim sign As Integer = 1
                While _pos < _text.Length AndAlso (_text(_pos) = "+"c OrElse _text(_pos) = "-"c)
                    If _text(_pos) = "-"c Then sign = -sign
                    _pos += 1
                End While

                If Not ParsePrimary(value) Then Return False
                value *= sign

                While _pos < _text.Length AndAlso _text(_pos) = "%"c
                    value /= 100D
                    wasPercent = True
                    _pos += 1
                End While
                Return True
            End Function

            Private Function ParsePrimary(ByRef value As Decimal) As Boolean
                If _pos >= _text.Length Then Return False

                If _text(_pos) = "("c Then
                    _pos += 1
                    If Not ParseAddSub(value) Then Return False
                    If _pos >= _text.Length OrElse _text(_pos) <> ")"c Then Return False
                    _pos += 1
                    Return True
                End If

                Dim startPos = _pos
                Dim hasDigit As Boolean = False
                Dim hasDot As Boolean = False
                While _pos < _text.Length
                    Dim c = _text(_pos)
                    If c >= "0"c AndAlso c <= "9"c Then
                        hasDigit = True
                        _pos += 1
                    ElseIf c = "."c AndAlso Not hasDot Then
                        hasDot = True
                        _pos += 1
                    Else
                        Exit While
                    End If
                End While

                If Not hasDigit Then Return False
                Dim numStr = _text.Substring(startPos, _pos - startPos)
                Return Decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, value)
            End Function
        End Class
    End Class
End Namespace
