Imports System.Windows
Imports Vegtablity.Helpers
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class SettingsPage
        Private Sub SettingsPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            RemoveHandler SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
            AddHandler SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
            RefreshViewModelReadiness()
        End Sub

        Private Sub SettingsPage_Unloaded(sender As Object, e As RoutedEventArgs) Handles Me.Unloaded
            RemoveHandler SetupReadinessHub.ReadinessInvalidated, AddressOf OnReadinessInvalidated
        End Sub

        Private Sub OnReadinessInvalidated(sender As Object, source As String)
            Dispatcher.BeginInvoke(New Action(AddressOf RefreshViewModelReadiness))
        End Sub

        Private Sub RefreshViewModelReadiness()
            Dim vm = TryCast(Me.DataContext, SettingsViewModel)
            If vm IsNot Nothing Then
                vm.RefreshReadiness()
            End If
        End Sub
    End Class
End Namespace
