Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports Vegtablity.Models.HR
Imports Vegtablity.ViewModels

Namespace Controls
    Partial Public Class EndOfServiceRowControl
        Inherits UserControl

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Function ResolveViewModel() As HREndOfServiceViewModel
            Dim parentPage = FindVisualParent(Of Views.HREndOfServicePage)(Me)
            If parentPage IsNot Nothing Then
                Return TryCast(parentPage.DataContext, HREndOfServiceViewModel)
            End If
            Return Nothing
        End Function

        Private Sub ApproveSettlement_Click(sender As Object, e As RoutedEventArgs)
            Dim s = TryCast(Me.DataContext, EndOfServiceSettlement)
            Dim vm = ResolveViewModel()
            If s IsNot Nothing AndAlso vm IsNot Nothing AndAlso vm.ApproveSettlementCommand IsNot Nothing AndAlso vm.ApproveSettlementCommand.CanExecute(s) Then
                vm.ApproveSettlementCommand.Execute(s)
            End If
        End Sub

        Private Sub DeleteSettlement_Click(sender As Object, e As RoutedEventArgs)
            Dim s = TryCast(Me.DataContext, EndOfServiceSettlement)
            Dim vm = ResolveViewModel()
            If s IsNot Nothing AndAlso vm IsNot Nothing AndAlso vm.DeleteSettlementCommand IsNot Nothing AndAlso vm.DeleteSettlementCommand.CanExecute(s) Then
                vm.DeleteSettlementCommand.Execute(s)
            End If
        End Sub

        Private Sub PrintSettlement_Click(sender As Object, e As RoutedEventArgs)
            Dim s = TryCast(Me.DataContext, EndOfServiceSettlement)
            Dim vm = ResolveViewModel()
            If s IsNot Nothing AndAlso vm IsNot Nothing AndAlso vm.PrintSettlementCommand IsNot Nothing AndAlso vm.PrintSettlementCommand.CanExecute(s) Then
                vm.PrintSettlementCommand.Execute(s)
            End If
        End Sub

        Private Function FindVisualParent(Of T As DependencyObject)(child As DependencyObject) As T
            Dim parentObject As DependencyObject = VisualTreeHelper.GetParent(child)
            If parentObject Is Nothing Then Return Nothing
            Dim parent As T = TryCast(parentObject, T)
            If parent IsNot Nothing Then Return parent
            Return FindVisualParent(Of T)(parentObject)
        End Function
    End Class
End Namespace
