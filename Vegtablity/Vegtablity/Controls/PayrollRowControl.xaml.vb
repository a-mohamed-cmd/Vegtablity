Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Data
Imports System.Windows.Input
Imports System.Windows.Media
Imports Vegtablity.Models.HR
Imports Vegtablity.ViewModels

Namespace Controls
    Partial Public Class PayrollRowControl
        Inherits UserControl

        Public Shared ReadOnly IsLockedProperty As DependencyProperty = DependencyProperty.Register(
            "IsLocked", GetType(Boolean), GetType(PayrollRowControl),
            New PropertyMetadata(False, AddressOf OnRowPermissionsOrLockChanged))

        Public Shared ReadOnly CanAddProperty As DependencyProperty = DependencyProperty.Register(
            "CanAdd", GetType(Boolean), GetType(PayrollRowControl),
            New PropertyMetadata(True, AddressOf OnRowPermissionsOrLockChanged))

        Public Shared ReadOnly CanEditProperty As DependencyProperty = DependencyProperty.Register(
            "CanEdit", GetType(Boolean), GetType(PayrollRowControl),
            New PropertyMetadata(True, AddressOf OnRowPermissionsOrLockChanged))

        Public Shared ReadOnly CanPrintProperty As DependencyProperty = DependencyProperty.Register(
            "CanPrint", GetType(Boolean), GetType(PayrollRowControl),
            New PropertyMetadata(True, AddressOf OnRowPermissionsOrLockChanged))

        Public Property IsLocked As Boolean
            Get
                Return CBool(GetValue(IsLockedProperty))
            End Get
            Set(value As Boolean)
                SetValue(IsLockedProperty, value)
            End Set
        End Property

        Public Property CanAdd As Boolean
            Get
                Return CBool(GetValue(CanAddProperty))
            End Get
            Set(value As Boolean)
                SetValue(CanAddProperty, value)
            End Set
        End Property

        Public Property CanEdit As Boolean
            Get
                Return CBool(GetValue(CanEditProperty))
            End Get
            Set(value As Boolean)
                SetValue(CanEditProperty, value)
            End Set
        End Property

        Public Property CanPrint As Boolean
            Get
                Return CBool(GetValue(CanPrintProperty))
            End Get
            Set(value As Boolean)
                SetValue(CanPrintProperty, value)
            End Set
        End Property

        Private Shared Sub OnRowPermissionsOrLockChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, PayrollRowControl)
            If ctrl IsNot Nothing Then
                ctrl.ApplyLockState(ctrl.IsLocked)
            End If
        End Sub

        Public Sub New()
            InitializeComponent()
            AddHandler Loaded, Sub(s, e) ApplyLockState(IsLocked)
        End Sub

        Public Sub ApplyLockState(locked As Boolean)
            If TxtBasicSalary Is Nothing Then Return

            Dim effectiveReadOnly As Boolean = locked OrElse Not CanEdit
            Dim numBoxes = New NumericMathBox() {
                TxtBasicSalary, TxtOvertimeHours, TxtOvertimeAmount,
                TxtDeductionDays, TxtDeductionAmount, TxtDelayDeductions, TxtAdvancesDeductions
            }
            Dim readOnlyBg As New SolidColorBrush(Color.FromRgb(248, 250, 252))
            Dim currentBg As Brush = If(effectiveReadOnly, readOnlyBg, Brushes.White)

            For Each nb In numBoxes
                If nb IsNot Nothing Then
                    nb.IsReadOnly = effectiveReadOnly
                    nb.BoxBackground = currentBg
                End If
            Next

            If TxtNotes IsNot Nothing Then
                TxtNotes.IsReadOnly = effectiveReadOnly
                TxtNotes.Background = currentBg
            End If

            CmbPaymentStatus.IsEnabled = Not effectiveReadOnly
            BtnSaveRow.Visibility = If(effectiveReadOnly, Visibility.Collapsed, Visibility.Visible)
            BtnSaveRow.IsEnabled = Not effectiveReadOnly

            If BtnRegenerateRow IsNot Nothing Then
                Dim showRegen As Boolean = (Not locked) AndAlso CanAdd
                BtnRegenerateRow.Visibility = If(showRegen, Visibility.Visible, Visibility.Collapsed)
                BtnRegenerateRow.IsEnabled = showRegen
            End If

            If BtnPrintPayslip IsNot Nothing Then
                BtnPrintPayslip.Visibility = If(CanPrint, Visibility.Visible, Visibility.Collapsed)
                BtnPrintPayslip.IsEnabled = CanPrint
            End If
        End Sub

        Private Sub RegenerateRow_Click(sender As Object, e As RoutedEventArgs)
            If IsLocked OrElse Not CanAdd Then Return
            Dim detail = TryCast(Me.DataContext, PayrollDetail)
            If detail Is Nothing Then Return

            Dim vm = FindParentViewModel()
            If vm IsNot Nothing AndAlso vm.RegenerateEmployeeCommand IsNot Nothing Then
                vm.RegenerateEmployeeCommand.Execute(detail)
            End If
        End Sub

        Private Sub SaveRow_Click(sender As Object, e As RoutedEventArgs)
            If IsLocked OrElse Not CanEdit Then Return

            CommitActiveInputs()
            Dim detail = TryCast(Me.DataContext, PayrollDetail)
            If detail Is Nothing Then Return

            Dim vm = FindParentViewModel()
            If vm IsNot Nothing AndAlso vm.SaveDetailCommand IsNot Nothing Then
                vm.SaveDetailCommand.Execute(detail)
            End If
        End Sub

        Private Sub PrintPayslip_Click(sender As Object, e As RoutedEventArgs)
            If Not CanPrint Then Return
            Dim detail = TryCast(Me.DataContext, PayrollDetail)
            If detail Is Nothing Then Return

            Dim vm = FindParentViewModel()
            If vm IsNot Nothing AndAlso vm.PrintPayslipCommand IsNot Nothing Then
                vm.PrintPayslipCommand.Execute(detail)
            End If
        End Sub

        Private Function FindParentViewModel() As HRPayrollViewModel
            Dim current As DependencyObject = Me
            While current IsNot Nothing
                If TypeOf current Is FrameworkElement Then
                    Dim fe = DirectCast(current, FrameworkElement)
                    Dim vm = TryCast(fe.DataContext, HRPayrollViewModel)
                    If vm IsNot Nothing Then Return vm
                End If
                current = VisualTreeHelper.GetParent(current)
            End While
            Return Nothing
        End Function

        ' ══════════════════════════════════════════════════════
        '  Enter Key Navigation
        ' ══════════════════════════════════════════════════════

        Private Sub InputBox_EnterCommitted(sender As Object, e As EventArgs)
            If IsLocked OrElse Not CanEdit Then
                Dim currentEl = TryCast(sender, UIElement)
                If currentEl IsNot Nothing Then
                    currentEl.MoveFocus(New TraversalRequest(FocusNavigationDirection.Next))
                End If
                Return
            End If

            If sender Is TxtBasicSalary Then
                TxtOvertimeHours.Focus()
            ElseIf sender Is TxtOvertimeHours Then
                TxtOvertimeAmount.Focus()
            ElseIf sender Is TxtOvertimeAmount Then
                TxtDeductionDays.Focus()
            ElseIf sender Is TxtDeductionDays Then
                TxtDeductionAmount.Focus()
            ElseIf sender Is TxtDeductionAmount Then
                TxtDelayDeductions.Focus()
            ElseIf sender Is TxtDelayDeductions Then
                TxtAdvancesDeductions.Focus()
            ElseIf sender Is TxtAdvancesDeductions Then
                CmbPaymentStatus.Focus()
            End If
        End Sub

        Private Sub InputBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter OrElse e.Key = Key.Return Then
                e.Handled = True

                If sender Is TxtNotes Then
                    Dim be = BindingOperations.GetBindingExpression(TxtNotes, TextBox.TextProperty)
                    If be IsNot Nothing Then be.UpdateSource()
                End If

                If IsLocked OrElse Not CanEdit Then
                    Dim currentEl = TryCast(sender, UIElement)
                    If currentEl IsNot Nothing Then
                        currentEl.MoveFocus(New TraversalRequest(FocusNavigationDirection.Next))
                    End If
                    Return
                End If

                If sender Is CmbPaymentStatus Then
                    TxtNotes.Focus()
                ElseIf sender Is TxtNotes OrElse sender Is BtnSaveRow Then
                    SaveRow_Click(sender, New RoutedEventArgs())
                End If
            End If
        End Sub

        Public Sub CommitActiveInputs()
            For Each nb In New NumericMathBox() {
                TxtBasicSalary, TxtOvertimeHours, TxtOvertimeAmount,
                TxtDeductionDays, TxtDeductionAmount, TxtDelayDeductions, TxtAdvancesDeductions
            }
                If nb IsNot Nothing Then nb.CommitCurrentText()
            Next
            If TxtNotes IsNot Nothing Then
                Dim be = BindingOperations.GetBindingExpression(TxtNotes, TextBox.TextProperty)
                If be IsNot Nothing Then be.UpdateSource()
            End If
        End Sub
    End Class
End Namespace
