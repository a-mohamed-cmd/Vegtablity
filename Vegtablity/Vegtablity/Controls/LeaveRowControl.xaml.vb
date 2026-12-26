Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports Vegtablity.Models.HR
Imports Vegtablity.ViewModels

Namespace Controls
    Partial Public Class LeaveRowControl
        Inherits UserControl

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Function ResolveViewModel() As HRLeavesViewModel
            Dim parentPage = FindVisualParent(Of Views.HRLeavesPage)(Me)
            If parentPage IsNot Nothing Then
                Return TryCast(parentPage.DataContext, HRLeavesViewModel)
            End If
            Return Nothing
        End Function

        Private Sub ApproveLeave_Click(sender As Object, e As RoutedEventArgs)
            Dim leave = TryCast(Me.DataContext, EmployeeLeave)
            Dim vm = ResolveViewModel()
            If leave IsNot Nothing AndAlso vm IsNot Nothing AndAlso vm.ApproveLeaveCommand IsNot Nothing AndAlso vm.ApproveLeaveCommand.CanExecute(leave) Then
                vm.ApproveLeaveCommand.Execute(leave)
            End If
        End Sub

        Private Sub DeleteLeave_Click(sender As Object, e As RoutedEventArgs)
            Dim leave = TryCast(Me.DataContext, EmployeeLeave)
            Dim vm = ResolveViewModel()
            If leave IsNot Nothing AndAlso vm IsNot Nothing AndAlso vm.DeleteLeaveCommand IsNot Nothing AndAlso vm.DeleteLeaveCommand.CanExecute(leave) Then
                vm.DeleteLeaveCommand.Execute(leave)
            End If
        End Sub

        Private Sub PrintLeave_Click(sender As Object, e As RoutedEventArgs)
            Dim leave = TryCast(Me.DataContext, EmployeeLeave)
            Dim vm = ResolveViewModel()
            If leave IsNot Nothing AndAlso vm IsNot Nothing AndAlso vm.PrintLeaveCommand IsNot Nothing AndAlso vm.PrintLeaveCommand.CanExecute(leave) Then
                vm.PrintLeaveCommand.Execute(leave)
            End If
        End Sub

        Private Sub PrintCommencement_Click(sender As Object, e As RoutedEventArgs)
            Dim leave = TryCast(Me.DataContext, EmployeeLeave)
            Dim vm = ResolveViewModel()
            If leave IsNot Nothing AndAlso vm IsNot Nothing AndAlso vm.PrintCommencementCommand IsNot Nothing AndAlso vm.PrintCommencementCommand.CanExecute(leave) Then
                vm.PrintCommencementCommand.Execute(leave)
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
