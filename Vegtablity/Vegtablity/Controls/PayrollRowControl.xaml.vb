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
            New PropertyMetadata(False, AddressOf OnIsLockedChanged))

        Public Property IsLocked As Boolean
            Get
                Return CBool(GetValue(IsLockedProperty))
            End Get
            Set(value As Boolean)
                SetValue(IsLockedProperty, value)
            End Set
        End Property

        Private Shared Sub OnIsLockedChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, PayrollRowControl)
            If ctrl IsNot Nothing Then
                ctrl.ApplyLockState(CBool(e.NewValue))
            End If
        End Sub

        Public Sub New()
            InitializeComponent()
            AddHandler Loaded, Sub(s, e) ApplyLockState(IsLocked)
        End Sub

        Public Sub ApplyLockState(locked As Boolean)
            If TxtBasicSalary Is Nothing Then Return

            Dim numBoxes = New NumericMathBox() {
                TxtBasicSalary, TxtOvertimeHours, TxtOvertimeAmount,
                TxtDeductionDays, TxtDeductionAmount, TxtAdvancesDeductions
            }
            Dim readOnlyBg As New SolidColorBrush(Color.FromRgb(248, 250, 252))
            Dim currentBg As Brush = If(locked, readOnlyBg, Brushes.White)

            For Each nb In numBoxes
                nb.IsReadOnly = locked
                nb.BoxBackground = currentBg
            Next

            If TxtNotes IsNot Nothing Then
                TxtNotes.IsReadOnly = locked
                TxtNotes.Background = currentBg
            End If

            CmbPaymentStatus.IsEnabled = Not locked
            BtnSaveRow.IsEnabled = Not locked
            BtnSaveRow.Opacity = If(locked, 0.35, 1.0)
            BtnSaveRow.ToolTip = If(locked, "المسير معتمد - لا يمكن تعديل هذا السطر", "حفظ تعديلات هذا الموظف (Enter)")

            If BtnRegenerateRow IsNot Nothing Then
                BtnRegenerateRow.IsEnabled = Not locked
                BtnRegenerateRow.Opacity = If(locked, 0.35, 1.0)
                BtnRegenerateRow.ToolTip = If(locked, "المسير معتمد - لا يمكن إعادة الاحتساب", "إعادة احتساب وتوليد راتب هذا الموظف فقط")
            End If
        End Sub

        Private Sub RegenerateRow_Click(sender As Object, e As RoutedEventArgs)
            If IsLocked Then Return
            Dim detail = TryCast(Me.DataContext, PayrollDetail)
            If detail Is Nothing Then Return

            Dim vm = FindParentViewModel()
            If vm IsNot Nothing AndAlso vm.RegenerateEmployeeCommand IsNot Nothing Then
                vm.RegenerateEmployeeCommand.Execute(detail)
            End If
        End Sub

        Private Sub SaveRow_Click(sender As Object, e As RoutedEventArgs)
            If IsLocked Then Return

            CommitActiveInputs()
            Dim detail = TryCast(Me.DataContext, PayrollDetail)
            If detail Is Nothing Then Return

            Dim vm = FindParentViewModel()
            If vm IsNot Nothing AndAlso vm.SaveDetailCommand IsNot Nothing Then
                vm.SaveDetailCommand.Execute(detail)
            End If
        End Sub

        Private Sub PrintPayslip_Click(sender As Object, e As RoutedEventArgs)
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
            If IsLocked Then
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

                If IsLocked Then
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

        Private Sub CommitActiveInputs()
            For Each nb In New NumericMathBox() {
                TxtBasicSalary, TxtOvertimeHours, TxtOvertimeAmount,
                TxtDeductionDays, TxtDeductionAmount, TxtAdvancesDeductions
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
