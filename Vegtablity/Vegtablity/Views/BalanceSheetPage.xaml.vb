Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Threading
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class BalanceSheetPage
        Inherits UserControl

        Private ReadOnly _syncHandler As EventHandler = Sub(s, ev) SyncLevelDropdownText()

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub BalanceSheetPage_DataContextChanged(sender As Object, e As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
            Dim oldVm = TryCast(e.OldValue, BalanceSheetViewModel)
            If oldVm IsNot Nothing Then RemoveHandler oldVm.SyncDropdownsRequested, _syncHandler

            Dim newVm = TryCast(e.NewValue, BalanceSheetViewModel)
            If newVm IsNot Nothing Then AddHandler newVm.SyncDropdownsRequested, _syncHandler
        End Sub

        Private Sub BalanceSheetPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            Dim vm = TryCast(Me.DataContext, BalanceSheetViewModel)
            If vm IsNot Nothing Then
                RemoveHandler vm.SyncDropdownsRequested, _syncHandler
                AddHandler vm.SyncDropdownsRequested, _syncHandler
                SyncLevelDropdownText()
            End If
        End Sub

        Private Sub SyncLevelDropdownText()
            Dim vm = TryCast(Me.DataContext, BalanceSheetViewModel)
            If vm Is Nothing OrElse LevelDropdown Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                If vm.SelectedLevelOption IsNot Nothing Then
                    LevelDropdown.SetDisplayText(vm.SelectedLevelOption.DisplayText)
                End If
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Sub LevelDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, BalanceSheetViewModel)
            If vm IsNot Nothing Then vm.FilterLevels(e)
        End Sub

        Private Sub LevelDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, BalanceSheetLevelOption)
            Dim vm = TryCast(Me.DataContext, BalanceSheetViewModel)
            If vm IsNot Nothing AndAlso selected IsNot Nothing Then
                vm.SelectedLevelOption = selected
            End If
        End Sub

        Private Sub DataGrid_MouseDoubleClick(sender As Object, e As MouseButtonEventArgs)
            Dim dg = TryCast(sender, DataGrid)
            Dim item = TryCast(dg?.SelectedItem, FinancialReportItem)
            Dim vm = TryCast(Me.DataContext, BalanceSheetViewModel)
            If vm IsNot Nothing AndAlso item IsNot Nothing AndAlso vm.InspectItemCommand IsNot Nothing Then
                vm.InspectItemCommand.Execute(item)
            End If
        End Sub
    End Class
End Namespace
