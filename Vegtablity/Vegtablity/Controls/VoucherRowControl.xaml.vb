Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports Vegtablity.Models

Namespace Controls
    Public Class VoucherRowControl
        Inherits UserControl

        Public Event RequestPrint As EventHandler(Of Voucher)
        Public Event RequestEdit As EventHandler(Of Voucher)
        Public Event RequestPost As EventHandler(Of Voucher)

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Function GetParentViewModel() As ViewModels.VouchersViewModel
            Dim parentListBox = FindVisualParent(Of ListBox)(Me)
            If parentListBox IsNot Nothing Then
                Return TryCast(parentListBox.DataContext, ViewModels.VouchersViewModel)
            End If
            Return Nothing
        End Function

        Private Sub PostButton_Click(sender As Object, e As RoutedEventArgs)
            e.Handled = True
            Dim voucher = TryCast(Me.DataContext, Voucher)
            If voucher Is Nothing Then Return

            Dim vm = GetParentViewModel()
            Dim isPayment = String.Equals(voucher.VoucherType, "Payment", StringComparison.OrdinalIgnoreCase)

            If vm IsNot Nothing Then
                Dim cmd = If(isPayment, vm.PostPaymentCommand, vm.PostReceiptCommand)
                If cmd IsNot Nothing AndAlso cmd.CanExecute(voucher) Then
                    cmd.Execute(voucher)
                End If
            End If

            RaiseEvent RequestPost(Me, voucher)
        End Sub

        Private Sub EditButton_Click(sender As Object, e As RoutedEventArgs)
            e.Handled = True
            Dim voucher = TryCast(Me.DataContext, Voucher)
            If voucher Is Nothing Then Return

            Dim vm = GetParentViewModel()
            Dim isPayment = String.Equals(voucher.VoucherType, "Payment", StringComparison.OrdinalIgnoreCase)

            If vm IsNot Nothing Then
                If isPayment Then
                    If vm.EditPaymentCommand IsNot Nothing Then vm.EditPaymentCommand.Execute(voucher)
                Else
                    If vm.EditReceiptCommand IsNot Nothing Then vm.EditReceiptCommand.Execute(voucher)
                End If
            End If

            RaiseEvent RequestEdit(Me, voucher)
        End Sub

        Private Sub PrintButton_Click(sender As Object, e As RoutedEventArgs)
            e.Handled = True
            Dim voucher = TryCast(Me.DataContext, Voucher)
            If voucher Is Nothing Then Return

            Dim vm = GetParentViewModel()
            Dim isPayment = String.Equals(voucher.VoucherType, "Payment", StringComparison.OrdinalIgnoreCase)

            If vm IsNot Nothing Then
                If isPayment Then
                    If vm.PrintPaymentCommand IsNot Nothing Then
                        vm.PrintPaymentCommand.Execute(voucher)
                    Else
                        Helpers.ReportExporter.ExportPaymentVoucherToPdf(voucher)
                    End If
                Else
                    If vm.PrintReceiptCommand IsNot Nothing Then
                        vm.PrintReceiptCommand.Execute(voucher)
                    Else
                        Helpers.ReportExporter.ExportReceiptVoucherToPdf(voucher)
                    End If
                End If
            Else
                ' Fallback
                If isPayment Then
                    Helpers.ReportExporter.ExportPaymentVoucherToPdf(voucher)
                Else
                    Helpers.ReportExporter.ExportReceiptVoucherToPdf(voucher)
                End If
            End If

            RaiseEvent RequestPrint(Me, voucher)
        End Sub

        Public Shared Sub AnimateSidebarColumn(column As ColumnDefinition, panel As FrameworkElement, expand As Boolean, Optional expandedWidth As Double = 380)
            If column Is Nothing OrElse panel Is Nothing Then Return
            Dim startVal As Double = If(Double.IsNaN(panel.Width), column.Width.Value, panel.Width)
            Dim endVal As Double = If(expand, expandedWidth, 0)
            If Math.Abs(column.Width.Value - endVal) < 1 AndAlso Math.Abs(startVal - endVal) < 1 Then Return

            Dim anim As New System.Windows.Media.Animation.DoubleAnimation() With {
                .From = If(startVal <= 0 AndAlso Not expand, 0, startVal),
                .To = endVal,
                .Duration = TimeSpan.FromMilliseconds(220),
                .EasingFunction = New System.Windows.Media.Animation.CubicEase() With {.EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut}
            }

            AddHandler anim.Completed, Sub(s, args)
                                           column.Width = New GridLength(endVal)
                                       End Sub
            panel.BeginAnimation(FrameworkElement.WidthProperty, anim)
            column.Width = New GridLength(endVal)
        End Sub

        Private Function FindVisualParent(Of T As DependencyObject)(child As DependencyObject) As T
            Dim parentObject As DependencyObject = VisualTreeHelper.GetParent(child)
            If parentObject Is Nothing Then Return Nothing
            Dim parent As T = TryCast(parentObject, T)
            If parent IsNot Nothing Then
                Return parent
            Else
                Return FindVisualParent(Of T)(parentObject)
            End If
        End Function
    End Class
End Namespace
