Imports System.Windows.Controls

Namespace Views
    Partial Public Class VouchersPage
        Private _voucherType As String

        Public Sub New()
            InitializeComponent()
        End Sub

        Public Sub New(voucherType As String)
            InitializeComponent()
            _voucherType = voucherType

            ' اختيار التبويب المناسب تلقائياً
            If voucherType = "Payment" Then
                VoucherTabControl.SelectedIndex = 1
            Else
                VoucherTabControl.SelectedIndex = 0
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  Date TextBox Handlers
        ' ══════════════════════════════════════════════════
        Private Sub ReceiptDate_LostFocus(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            Dim parsed As DateTime
            If ParseDateInput(tb.Text, parsed) Then
                Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
                If vm IsNot Nothing Then
                    vm.EditReceiptDate = parsed
                    tb.Text = parsed.ToString("dd/MM/yyyy")
                    tb.Foreground = System.Windows.Media.Brushes.Black
                    tb.ToolTip = "أدخل التاريخ: dd/MM/yyyy أو ddMMyyyy"
                End If
            Else
                tb.Foreground = System.Windows.Media.Brushes.Red
                tb.ToolTip = "صيغة تاريخ غير صحيحة — استخدم: dd/MM/yyyy"
            End If
        End Sub

        Private Sub PaymentDate_LostFocus(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            Dim parsed As DateTime
            If ParseDateInput(tb.Text, parsed) Then
                Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
                If vm IsNot Nothing Then
                    vm.EditPaymentDate = parsed
                    tb.Text = parsed.ToString("dd/MM/yyyy")
                    tb.Foreground = System.Windows.Media.Brushes.Black
                    tb.ToolTip = "أدخل التاريخ: dd/MM/yyyy أو ddMMyyyy"
                End If
            Else
                tb.Foreground = System.Windows.Media.Brushes.Red
                tb.ToolTip = "صيغة تاريخ غير صحيحة — استخدم: dd/MM/yyyy"
            End If
        End Sub

        Private Sub Date_GotFocus(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb IsNot Nothing Then tb.SelectAll()
        End Sub

        Private Function ParseDateInput(raw As String, ByRef parsed As DateTime) As Boolean
            raw = raw.Trim().Replace("-", "/").Replace(".", "/")
            If raw.Length = 8 AndAlso Not raw.Contains("/") Then
                raw = raw.Substring(0, 2) & "/" & raw.Substring(2, 2) & "/" & raw.Substring(4, 4)
            End If
            Return DateTime.TryParseExact(raw, {"dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy"},
                                          System.Globalization.CultureInfo.InvariantCulture,
                                          System.Globalization.DateTimeStyles.None, parsed)
        End Function
    
        Private Sub Date_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
            If e.Key = System.Windows.Input.Key.Enter Then
                e.Handled = True
                Dim tb = TryCast(sender, System.Windows.Controls.TextBox)
                If tb IsNot Nothing Then
                    Dim request As New System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)
                    tb.MoveFocus(request)
                End If
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Partner & Account SearchableDropdown — سندات القبض والصرف
        ' ══════════════════════════════════════════════════════

        Private Sub ReceiptPartnerDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm Is Nothing Then Return
            If String.IsNullOrWhiteSpace(e) Then vm.EditReceiptPartnerID = Nothing
            vm.FilterPartners(e)
        End Sub

        Private Sub ReceiptPartnerDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Partner)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditReceiptPartnerID = selected.PartnerID
        End Sub

        Private Sub PaymentPartnerDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm Is Nothing Then Return
            If String.IsNullOrWhiteSpace(e) Then vm.EditPaymentPartnerID = Nothing
            vm.FilterPartners(e)
        End Sub

        Private Sub PaymentPartnerDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Partner)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditPaymentPartnerID = selected.PartnerID
        End Sub

        Private Sub ReceiptAccountDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.FilterAccounts(e)
        End Sub

        Private Sub ReceiptAccountDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Account)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditReceiptAccountID = selected.AccountID
        End Sub

        Private Sub PaymentAccountDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.FilterAccounts(e)
        End Sub

        Private Sub PaymentAccountDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Account)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditPaymentAccountID = selected.AccountID
        End Sub

        Private Sub ReceiptPartnerDropdown_MoveNext(sender As Object, e As EventArgs)
            ReceiptAccountDropdown.FocusSearchBox()
        End Sub

        Private Sub ReceiptAccountDropdown_MoveNext(sender As Object, e As EventArgs)
            ReceiptAmountBox.Focus()
        End Sub

        Private Sub ReceiptAmountBox_EnterCommitted(sender As Object, e As EventArgs)
            ReceiptPaymentMethodDropdown.FocusSearchBox()
        End Sub

        Private Sub ReceiptPaymentMethodDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm Is Nothing Then Return
            If String.IsNullOrWhiteSpace(e) Then vm.EditReceiptPaymentMethod = ""
            vm.FilterPaymentMethods(e)
        End Sub

        Private Sub ReceiptPaymentMethodDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Account)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditReceiptPaymentMethod = selected.AccountID.ToString()
        End Sub

        Private Sub ReceiptPaymentMethodDropdown_MoveNext(sender As Object, e As EventArgs)
            ReceiptDescriptionBox.Focus()
            ReceiptDescriptionBox.SelectAll()
        End Sub

        Private Sub ReceiptDescriptionBox_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
            If e.Key = System.Windows.Input.Key.Enter AndAlso System.Windows.Input.Keyboard.Modifiers = System.Windows.Input.ModifierKeys.None Then
                e.Handled = True
                If BtnSaveReceipt.IsEnabled Then BtnSaveReceipt.Focus()
            End If
        End Sub

        Private Sub PaymentPartnerDropdown_MoveNext(sender As Object, e As EventArgs)
            PaymentAccountDropdown.FocusSearchBox()
        End Sub

        Private Sub PaymentAccountDropdown_MoveNext(sender As Object, e As EventArgs)
            PaymentAmountBox.Focus()
        End Sub

        Private Sub PaymentAmountBox_EnterCommitted(sender As Object, e As EventArgs)
            PaymentPaymentMethodDropdown.FocusSearchBox()
        End Sub

        Private Sub PaymentPaymentMethodDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm Is Nothing Then Return
            If String.IsNullOrWhiteSpace(e) Then vm.EditPaymentPaymentMethod = ""
            vm.FilterPaymentMethods(e)
        End Sub

        Private Sub PaymentPaymentMethodDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Account)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditPaymentPaymentMethod = selected.AccountID.ToString()
        End Sub

        Private Sub PaymentPaymentMethodDropdown_MoveNext(sender As Object, e As EventArgs)
            PaymentDescriptionBox.Focus()
            PaymentDescriptionBox.SelectAll()
        End Sub

        Private Sub PaymentDescriptionBox_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
            If e.Key = System.Windows.Input.Key.Enter AndAlso System.Windows.Input.Keyboard.Modifiers = System.Windows.Input.ModifierKeys.None Then
                e.Handled = True
                If BtnSavePayment.IsEnabled Then BtnSavePayment.Focus()
            End If
        End Sub

        Private Sub ReceiptNewPartnerNameBox_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
            If e.Key = System.Windows.Input.Key.Enter Then
                e.Handled = True
                ReceiptNewPartnerTypeDropdown.FocusSearchBox()
            End If
        End Sub

        Private Sub PaymentNewPartnerNameBox_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
            If e.Key = System.Windows.Input.Key.Enter Then
                e.Handled = True
                PaymentNewPartnerTypeDropdown.FocusSearchBox()
            End If
        End Sub

        Private Sub NewPartnerTypeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.FilterPartnerTypes(e)
        End Sub

        Private Sub NewPartnerTypeDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, String)
            If String.IsNullOrEmpty(selected) Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.NewPartnerType = selected
        End Sub

        Private Sub ReceiptNewPartnerTypeDropdown_MoveNext(sender As Object, e As EventArgs)
            BtnSaveReceiptNewPartner.Focus()
        End Sub

        Private Sub PaymentNewPartnerTypeDropdown_MoveNext(sender As Object, e As EventArgs)
            BtnSavePaymentNewPartner.Focus()
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Voucher Synchronization
        ' ══════════════════════════════════════════════════════

        Private Sub VouchersPage_Loaded(sender As Object, e As System.Windows.RoutedEventArgs) Handles Me.Loaded
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then
                RemoveHandler vm.ReceiptLoaded, AddressOf OnReceiptLoaded
                AddHandler vm.ReceiptLoaded, AddressOf OnReceiptLoaded
                RemoveHandler vm.ReceiptPartnerLoaded, AddressOf OnReceiptPartnerLoaded
                AddHandler vm.ReceiptPartnerLoaded, AddressOf OnReceiptPartnerLoaded
                RemoveHandler vm.ReceiptPaymentMethodLoaded, AddressOf OnReceiptPaymentMethodLoaded
                AddHandler vm.ReceiptPaymentMethodLoaded, AddressOf OnReceiptPaymentMethodLoaded
                RemoveHandler vm.ReceiptNewReady, AddressOf OnReceiptNewReady
                AddHandler vm.ReceiptNewReady, AddressOf OnReceiptNewReady
                
                RemoveHandler vm.PaymentLoaded, AddressOf OnPaymentLoaded
                AddHandler vm.PaymentLoaded, AddressOf OnPaymentLoaded
                RemoveHandler vm.PaymentPartnerLoaded, AddressOf OnPaymentPartnerLoaded
                AddHandler vm.PaymentPartnerLoaded, AddressOf OnPaymentPartnerLoaded
                RemoveHandler vm.PaymentPaymentMethodLoaded, AddressOf OnPaymentPaymentMethodLoaded
                AddHandler vm.PaymentPaymentMethodLoaded, AddressOf OnPaymentPaymentMethodLoaded
                RemoveHandler vm.PaymentNewReady, AddressOf OnPaymentNewReady
                AddHandler vm.PaymentNewReady, AddressOf OnPaymentNewReady

                ' تهيئة الحالة الأولية
                If Not vm.IsEditingReceipt Then
                    ReceiptAccountDropdown.ClearSelection()
                    ReceiptPartnerDropdown.ClearSelection()
                    ReceiptPaymentMethodDropdown.SetDisplayText(vm.ResolvePaymentMethodDisplayText(vm.EditReceiptPaymentMethod))
                End If
                If Not vm.IsEditingPayment Then
                    PaymentAccountDropdown.ClearSelection()
                    PaymentPartnerDropdown.ClearSelection()
                    PaymentPaymentMethodDropdown.SetDisplayText(vm.ResolvePaymentMethodDisplayText(vm.EditPaymentPaymentMethod))
                End If
            End If
        End Sub

        Private Sub OnReceiptLoaded(accountID As Integer?, accountName As String)
            Dispatcher.BeginInvoke(Sub()
                If accountID.HasValue AndAlso Not String.IsNullOrEmpty(accountName) Then
                    ReceiptAccountDropdown.SetDisplayText(accountName)
                Else
                    ReceiptAccountDropdown.ClearSelection()
                End If
            End Sub, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub OnReceiptPartnerLoaded(partnerID As Integer?, partnerName As String)
            Dispatcher.BeginInvoke(Sub()
                If partnerID.HasValue AndAlso partnerID.Value > 0 AndAlso Not String.IsNullOrEmpty(partnerName) Then
                    ReceiptPartnerDropdown.SetDisplayText(partnerName)
                Else
                    ReceiptPartnerDropdown.ClearSelection()
                End If
            End Sub, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub OnPaymentLoaded(accountID As Integer?, accountName As String)
            Dispatcher.BeginInvoke(Sub()
                If accountID.HasValue AndAlso Not String.IsNullOrEmpty(accountName) Then
                    PaymentAccountDropdown.SetDisplayText(accountName)
                Else
                    PaymentAccountDropdown.ClearSelection()
                End If
            End Sub, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub OnPaymentPartnerLoaded(partnerID As Integer?, partnerName As String)
            Dispatcher.BeginInvoke(Sub()
                If partnerID.HasValue AndAlso partnerID.Value > 0 AndAlso Not String.IsNullOrEmpty(partnerName) Then
                    PaymentPartnerDropdown.SetDisplayText(partnerName)
                Else
                    PaymentPartnerDropdown.ClearSelection()
                End If
            End Sub, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub OnReceiptPaymentMethodLoaded(paymentMethodID As String, paymentMethodName As String)
            Dispatcher.BeginInvoke(Sub()
                If Not String.IsNullOrEmpty(paymentMethodName) Then
                    ReceiptPaymentMethodDropdown.SetDisplayText(paymentMethodName)
                Else
                    ReceiptPaymentMethodDropdown.ClearSelection()
                End If
            End Sub, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub OnPaymentPaymentMethodLoaded(paymentMethodID As String, paymentMethodName As String)
            Dispatcher.BeginInvoke(Sub()
                If Not String.IsNullOrEmpty(paymentMethodName) Then
                    PaymentPaymentMethodDropdown.SetDisplayText(paymentMethodName)
                Else
                    PaymentPaymentMethodDropdown.ClearSelection()
                End If
            End Sub, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub OnReceiptNewReady()
            Dispatcher.BeginInvoke(Sub()
                ReceiptDateBox.Focus()
            End Sub, System.Windows.Threading.DispatcherPriority.Input)
        End Sub

        Private Sub OnPaymentNewReady()
            Dispatcher.BeginInvoke(Sub()
                PaymentDateBox.Focus()
            End Sub, System.Windows.Threading.DispatcherPriority.Input)
        End Sub

    End Class
End Namespace
