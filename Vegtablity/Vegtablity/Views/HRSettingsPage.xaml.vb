Imports System
Imports System.Text.RegularExpressions
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media.Animation
Imports Vegtablity.Controls
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class HRSettingsPage
        Inherits UserControl

        Private _isSidePanelCollapsed As Boolean = False

        Public Sub New()
            Me.New(0)
        End Sub

        Public Sub New(initialTab As Integer)
            InitializeComponent()
            Dim vm = TryCast(Me.DataContext, HRSettingsViewModel)
            If vm IsNot Nothing Then
                vm.SelectedTabIndex = initialTab
            End If
        End Sub

        Private Sub HRSettingsPage_DataContextChanged(sender As Object, e As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
            Dim oldVm = TryCast(e.OldValue, HRSettingsViewModel)
            If oldVm IsNot Nothing Then
                RemoveHandler oldVm.RequestSnackbar, AddressOf ShowSnackbar
            End If

            Dim newVm = TryCast(e.NewValue, HRSettingsViewModel)
            If newVm IsNot Nothing Then
                AddHandler newVm.RequestSnackbar, AddressOf ShowSnackbar
            End If
        End Sub

        Private Sub HRSettingsPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            RemoveHandler Helpers.SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
            AddHandler Helpers.SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
            Dim vm = TryCast(Me.DataContext, HRSettingsViewModel)
            If vm IsNot Nothing Then
                RemoveHandler vm.RequestSnackbar, AddressOf ShowSnackbar
                AddHandler vm.RequestSnackbar, AddressOf ShowSnackbar
                vm.EvaluatePayrollReadiness()
            End If
        End Sub

        Private Sub HRSettingsPage_Unloaded(sender As Object, e As RoutedEventArgs) Handles Me.Unloaded
            RemoveHandler Helpers.SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
        End Sub

        Private Sub OnReadinessInvalidated(sender As Object, source As String)
            Dispatcher.BeginInvoke(New Action(Sub()
                                                  Dim vm = TryCast(Me.DataContext, HRSettingsViewModel)
                                                  If vm IsNot Nothing Then
                                                      vm.EvaluatePayrollReadiness()
                                                  End If
                                              End Sub))
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Snackbar Notification System
        ' ══════════════════════════════════════════════════════

        Private Sub ShowSnackbar(message As String)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, Nothing, "HRSettingsPage")
        End Sub

        Private Sub AccountDropdown_SearchChanged(sender As Object, query As String)
            Dim vm = TryCast(Me.DataContext, HRSettingsViewModel)
            Dim dd = TryCast(sender, SearchableDropdown)
            If vm Is Nothing OrElse dd Is Nothing Then Return
            Dim slot = TryCast(dd.Tag, String)
            If Not String.IsNullOrEmpty(slot) Then
                vm.FilterAccountSlot(slot, query)
            End If
        End Sub

        Private Sub ClearAllowancesAccount_Click(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, HRSettingsViewModel)
            If vm IsNot Nothing Then
                vm.ClearAllowancesExpenseAccount()
            End If
        End Sub

        Private Sub ClearOptionalAccount_Click(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, HRSettingsViewModel)
            Dim btn = TryCast(sender, Button)
            If vm Is Nothing OrElse btn Is Nothing Then Return
            Dim slot = TryCast(btn.Tag, String)
            If Not String.IsNullOrEmpty(slot) Then
                vm.ClearOptionalAccountSlot(slot)
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Side Panel Toggle Animation
        ' ══════════════════════════════════════════════════════

        Private Sub ToggleSidePanel_Click(sender As Object, e As RoutedEventArgs)
            Dim targetWidth As Double = If(_isSidePanelCollapsed, 400, 0)
            Dim anim As New DoubleAnimation With {
                .To = targetWidth,
                .Duration = TimeSpan.FromSeconds(0.35),
                .EasingFunction = New CubicEase With {.EasingMode = EasingMode.EaseInOut}
            }

            If Not _isSidePanelCollapsed Then
                SidePanelBorder.Margin = New Thickness(0)
            Else
                SidePanelBorder.Margin = New Thickness(0, 0, 15, 0)
            End If

            SidePanelBorder.BeginAnimation(FrameworkElement.WidthProperty, anim)
            _isSidePanelCollapsed = Not _isSidePanelCollapsed
            BtnToggleSidePanel.Content = If(_isSidePanelCollapsed, "▶ فتح المحرر", "◀ طي المحرر")
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Number Box Handlers
        ' ══════════════════════════════════════════════════════

        Private Sub NumberBox_GotFocus(sender As Object, e As RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb IsNot Nothing Then
                tb.SelectAll()
            End If
        End Sub

        Private Sub NumberBox_PreviewTextInput(sender As Object, e As TextCompositionEventArgs)
            e.Handled = Not Regex.IsMatch(e.Text, "^\d+$")
        End Sub

        Private Sub DecimalBox_PreviewTextInput(sender As Object, e As TextCompositionEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            Dim fullText = tb.Text.Insert(tb.SelectionStart, e.Text)
            e.Handled = Not Regex.IsMatch(fullText, "^[0-9]*\.?[0-9]*$")
        End Sub

        Private Sub NumberBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return

            If e.Key = Key.Enter Then
                e.Handled = True
                Dim req As New TraversalRequest(FocusNavigationDirection.Next)
                tb.MoveFocus(req)
            End If
        End Sub
    End Class
End Namespace
