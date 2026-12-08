Imports System.Windows
Imports System.Windows.Input
Imports System.Windows.Controls

Namespace Views
    Partial Public Class ReceiptVoucherPage
        Private Sub Amount_PreviewTextInput(sender As Object, e As TextCompositionEventArgs)
            Dim regex As New System.Text.RegularExpressions.Regex("[^0-9.]+")
            If regex.IsMatch(e.Text) Then
                e.Handled = True
                Return
            End If
            
            Dim txt As TextBox = TryCast(sender, TextBox)
            If txt IsNot Nothing AndAlso e.Text = "." AndAlso txt.Text.Contains(".") Then
                e.Handled = True
            End If
        End Sub

        ''' <summary>زر الرجوع — يعود للصفحة السابقة في النافيجاشن ستاك</summary>
        Private Sub BtnGoBack_Click(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim parent = TryCast(System.Windows.Window.GetWindow(Me), DashboardWindow)
            If parent IsNot Nothing AndAlso parent.CanGoBack Then
                parent.GoBack()
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  Sidebar / Edit Panel Collapse & Expand Animation
        ' ══════════════════════════════════════════════════
        Private Sub OnReceiptViewModelPropertyChanged(sender As Object, e As System.ComponentModel.PropertyChangedEventArgs)
            If e.PropertyName = NameOf(ViewModels.VouchersViewModel.IsReceiptEditorExpanded) Then
                Dim vm = TryCast(sender, ViewModels.VouchersViewModel)
                If vm IsNot Nothing Then Controls.VoucherRowControl.AnimateSidebarColumn(EditColumn, EditPanelBorder, vm.IsReceiptEditorExpanded, 395)
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  Date TextBox Handlers
        ' ══════════════════════════════════════════════════
        Private Sub Date_LostFocus(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            Dim raw = tb.Text.Trim().Replace("-", "/").Replace(".", "/")
            If raw.Length = 8 AndAlso Not raw.Contains("/") Then
                raw = raw.Substring(0, 2) & "/" & raw.Substring(2, 2) & "/" & raw.Substring(4, 4)
            End If
            Dim parsed As DateTime
            If DateTime.TryParseExact(raw, {"dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy"},
                                      System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.None, parsed) Then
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

        Private Sub Date_GotFocus(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb IsNot Nothing Then tb.SelectAll()
        End Sub
    
        Private Sub Date_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
            If e.Key = System.Windows.Input.Key.Enter Then
                e.Handled = True
                Dim tb = TryCast(sender, System.Windows.Controls.TextBox)
                If tb IsNot Nothing Then
                    Date_LostFocus(tb, Nothing)
                    Dim request As New System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)
                    tb.MoveFocus(request)
                End If
            End If
        End Sub

        Private Sub ShowSnackbar(message As String)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, Nothing, "ReceiptVoucherPage")
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Partner & Account SearchableDropdown — سند القبض
        ' ══════════════════════════════════════════════════════

        Private Sub PartnerDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm Is Nothing Then Return
            If String.IsNullOrWhiteSpace(e) Then vm.EditReceiptPartnerID = Nothing
            vm.FilterPartners(e)
        End Sub

        Private Sub PartnerDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Partner)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditReceiptPartnerID = selected.PartnerID
        End Sub

        Private Sub AccountDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.FilterAccounts(e)
        End Sub

        Private Sub AccountDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Account)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditReceiptAccountID = selected.AccountID
        End Sub

        Private Sub PartnerDropdown_MoveNext(sender As Object, e As EventArgs)
            AccountDropdown.FocusSearchBox()
        End Sub

        Private Sub AccountDropdown_MoveNext(sender As Object, e As EventArgs)
            ReceiptAmountBox.Focus()
        End Sub

        Private Sub AmountBox_EnterCommitted(sender As Object, e As EventArgs)
            ReceiptPaymentMethodDropdown.FocusSearchBox()
        End Sub

        Private Sub PaymentMethodDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm Is Nothing Then Return
            If String.IsNullOrWhiteSpace(e) Then vm.EditReceiptPaymentMethod = ""
            vm.FilterPaymentMethods(e)
        End Sub

        Private Sub PaymentMethodDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Account)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.VouchersViewModel)
            If vm IsNot Nothing Then vm.EditReceiptPaymentMethod = selected.AccountID.ToString()
        End Sub

        Private Sub PaymentMethodDropdown_MoveNext(sender As Object, e As EventArgs)
            ReceiptDescriptionBox.Focus()
            ReceiptDescriptionBox.SelectAll()
        End Sub

        Private Sub DescriptionBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter AndAlso Keyboard.Modifiers = ModifierKeys.None Then
                e.Handled = True
                If BtnSaveReceipt.IsVisible AndAlso BtnSaveReceipt.IsEnabled Then
                    BtnSaveReceipt.Focus()
                End If
            End If
        End Sub

        Private Sub NewPartnerNameBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter Then
                e.Handled = True
                NewPartnerTypeDropdown.FocusSearchBox()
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

        Private Sub NewPartnerTypeDropdown_MoveNext(sender As Object, e As EventArgs)
            BtnSaveNewPartner.Focus()
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Voucher Synchronization
        ' ══════════════════════════════════════════════════════

        Private Sub ReceiptVoucherPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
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
                RemoveHandler vm.PropertyChanged, AddressOf OnReceiptViewModelPropertyChanged
                AddHandler vm.PropertyChanged, AddressOf OnReceiptViewModelPropertyChanged
                
                ' تهيئة الحالة الأولية (مطوية عند الدخول وتفتح عند الإضافة أو التعديل)
                Dim targetWidth As Double = If(vm.IsReceiptEditorExpanded, 395, 0)
                EditColumn.Width = New GridLength(targetWidth)
                EditPanelBorder.Width = targetWidth
                If Not vm.IsEditingReceipt Then
                    AccountDropdown.ClearSelection()
                    ReceiptPartnerDropdown.ClearSelection()
                    Dim pmText = vm.ResolvePaymentMethodDisplayText(vm.EditReceiptPaymentMethod)
                    ReceiptPaymentMethodDropdown.SetDisplayText(pmText)
                End If
            End If
        End Sub

        Private Sub OnReceiptLoaded(accountID As Integer?, accountName As String)
            Dispatcher.BeginInvoke(Sub()
                If accountID.HasValue AndAlso Not String.IsNullOrEmpty(accountName) Then
                    AccountDropdown.SetDisplayText(accountName)
                Else
                    AccountDropdown.ClearSelection()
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

        Private Sub OnReceiptPaymentMethodLoaded(paymentMethodID As String, paymentMethodName As String)
            Dispatcher.BeginInvoke(Sub()
                If Not String.IsNullOrEmpty(paymentMethodName) Then
                    ReceiptPaymentMethodDropdown.SetDisplayText(paymentMethodName)
                Else
                    ReceiptPaymentMethodDropdown.ClearSelection()
                End If
            End Sub, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub OnReceiptNewReady()
            Dispatcher.BeginInvoke(Sub()
                ReceiptDateBox.Focus()
            End Sub, System.Windows.Threading.DispatcherPriority.Input)
        End Sub

    End Class
End Namespace
