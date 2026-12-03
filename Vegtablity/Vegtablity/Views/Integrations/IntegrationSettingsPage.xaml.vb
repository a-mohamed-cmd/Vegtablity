Imports System
Imports System.Globalization
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports Vegtablity.Controls
Imports Vegtablity.ViewModels.Integrations

Namespace Views
    Partial Public Class IntegrationSettingsPage
        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub IntegrationSettingsPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            RemoveHandler Helpers.SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
            AddHandler Helpers.SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
            Dim vm = TryCast(Me.DataContext, IntegrationSettingsViewModel)
            If vm IsNot Nothing Then
                vm.EvaluateIntegrationReadiness()
            End If
        End Sub

        Private Sub IntegrationSettingsPage_Unloaded(sender As Object, e As RoutedEventArgs) Handles Me.Unloaded
            RemoveHandler Helpers.SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
        End Sub

        Private Sub OnReadinessInvalidated(sender As Object, source As String)
            Dispatcher.BeginInvoke(New Action(Sub()
                                                  Dim vm = TryCast(Me.DataContext, IntegrationSettingsViewModel)
                                                  If vm IsNot Nothing Then
                                                      If String.Equals(source, "CompanyInfo", StringComparison.OrdinalIgnoreCase) Then
                                                          vm.LoadEnabledProviders()
                                                      Else
                                                          vm.EvaluateIntegrationReadiness()
                                                      End If
                                                  End If
                                              End Sub))
        End Sub

        Private Sub AccountDropdown_SearchChanged(sender As Object, searchText As String)
            Dim dd = TryCast(sender, SearchableDropdown)
            Dim vm = TryCast(Me.DataContext, IntegrationSettingsViewModel)
            If dd Is Nothing OrElse vm Is Nothing Then Return

            dd.ItemsSource = vm.GetFilteredAccounts(searchText, dd.Name)
        End Sub

        Private Sub AccountDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim dd = TryCast(sender, SearchableDropdown)
            Dim vm = TryCast(Me.DataContext, IntegrationSettingsViewModel)
            If dd Is Nothing OrElse vm Is Nothing Then Return

            ' إعادة قائمة الحسابات المطابقة للقائمة المحددة بعد الاختيار
            dd.ItemsSource = vm.GetAccountsCollectionForDropdown(dd.Name)
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Decimal & Numeric Input Helpers (Aligned with JournalRowControl)
        ' ══════════════════════════════════════════════════════

        Private Sub DecimalBox_GotFocus(sender As Object, e As RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            Dim txt = tb.Text.Trim()
            If txt = "0" OrElse txt = "0.0" OrElse txt = "0.00" OrElse txt = "0.000" OrElse txt = "0.0000" Then
                tb.Text = ""
            Else
                tb.SelectAll()
            End If
        End Sub

        Private Sub DecimalBox_PreviewTextInput(sender As Object, e As TextCompositionEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return

            Dim text = e.Text
            If text = "." OrElse text = "," Then
                Dim selected = If(tb.SelectedText, "")
                Dim remaining = If(String.IsNullOrEmpty(selected), tb.Text, tb.Text.Replace(selected, ""))
                If remaining.Contains(".") OrElse remaining.Contains(",") Then
                    e.Handled = True
                    Return
                End If
                Return
            End If

            For Each ch In text
                If Not Char.IsDigit(ch) Then
                    e.Handled = True
                    Exit Sub
                End If
            Next
        End Sub

        Private Sub DecimalBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Space Then
                e.Handled = True
            ElseIf e.Key = Key.Enter Then
                Dim tb = TryCast(sender, TextBox)
                If tb IsNot Nothing Then
                    tb.MoveFocus(New TraversalRequest(FocusNavigationDirection.Next))
                    e.Handled = True
                End If
            End If
        End Sub

        Private Sub CommissionPercentBox_LostFocus(sender As Object, e As RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            Dim vm = TryCast(Me.DataContext, IntegrationSettingsViewModel)
            If tb Is Nothing OrElse vm Is Nothing OrElse vm.SelectedProvider Is Nothing Then Return

            Dim val As Decimal = 0D
            Dim txt = tb.Text.Trim().Replace(",", ".")
            If Decimal.TryParse(txt, NumberStyles.Any, CultureInfo.InvariantCulture, val) Then
                vm.SelectedProvider.CommissionPercent = val
            ElseIf String.IsNullOrWhiteSpace(txt) Then
                vm.SelectedProvider.CommissionPercent = 0D
            End If
            tb.Text = vm.SelectedProvider.CommissionPercent.ToString("0.###", CultureInfo.InvariantCulture)
        End Sub

        Private Sub FixedFeeBox_LostFocus(sender As Object, e As RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            Dim vm = TryCast(Me.DataContext, IntegrationSettingsViewModel)
            If tb Is Nothing OrElse vm Is Nothing OrElse vm.SelectedProvider Is Nothing Then Return

            Dim val As Decimal = 0D
            Dim txt = tb.Text.Trim().Replace(",", ".")
            If Decimal.TryParse(txt, NumberStyles.Any, CultureInfo.InvariantCulture, val) Then
                vm.SelectedProvider.FixedFee = val
            ElseIf String.IsNullOrWhiteSpace(txt) Then
                vm.SelectedProvider.FixedFee = 0D
            End If
            tb.Text = vm.SelectedProvider.FixedFee.ToString("0.###", CultureInfo.InvariantCulture)
        End Sub

        Private Sub IntegerBox_GotFocus(sender As Object, e As RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            If tb.Text.Trim() = "0" Then
                tb.Text = ""
            Else
                tb.SelectAll()
            End If
        End Sub

        Private Sub IntegerBox_PreviewTextInput(sender As Object, e As TextCompositionEventArgs)
            For Each ch In e.Text
                If Not Char.IsDigit(ch) Then
                    e.Handled = True
                    Exit Sub
                End If
            Next
        End Sub

        Private Sub LinkExpiryHoursBox_LostFocus(sender As Object, e As RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            Dim vm = TryCast(Me.DataContext, IntegrationSettingsViewModel)
            If tb Is Nothing OrElse vm Is Nothing OrElse vm.SelectedProvider Is Nothing Then Return

            Dim val As Integer = 24
            Dim txt = tb.Text.Trim()
            If Integer.TryParse(txt, NumberStyles.Integer, CultureInfo.InvariantCulture, val) AndAlso val > 0 Then
                vm.SelectedProvider.LinkExpiryHours = val
            ElseIf String.IsNullOrWhiteSpace(txt) Then
                vm.SelectedProvider.LinkExpiryHours = 24
            End If
            tb.Text = vm.SelectedProvider.LinkExpiryHours.ToString(CultureInfo.InvariantCulture)
        End Sub
    End Class
End Namespace

