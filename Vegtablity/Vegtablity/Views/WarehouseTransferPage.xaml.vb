Imports System
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Public Class WarehouseTransferPage
        Inherits UserControl

        Public Sub New()
            InitializeComponent()
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm IsNot Nothing Then
                AddHandler vm.TransferLoaded, AddressOf OnTransferLoaded
            End If
            AddHandler Me.Loaded, AddressOf Page_Loaded
        End Sub

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler Me.Loaded, AddressOf Page_Loaded
            SyncWarehouseDropdowns()
        End Sub

        Private Sub OnTransferLoaded()
            SyncWarehouseDropdowns()
        End Sub

        Private Sub SyncWarehouseDropdowns()
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm Is Nothing OrElse vm.CurrentTransfer Is Nothing Then Return

            Dim syncAction As Action = Sub()
                                           If vm.CurrentTransfer.FromWarehouseID.HasValue Then
                                               Dim fromWh = vm.AllWarehouses.FirstOrDefault(Function(w) w.WarehouseID = vm.CurrentTransfer.FromWarehouseID.Value)
                                               If fromWh IsNot Nothing Then
                                                   FromWarehouseDropdown.SelectedItem = fromWh
                                               Else
                                                   FromWarehouseDropdown.ClearSelection()
                                               End If
                                           Else
                                               FromWarehouseDropdown.ClearSelection()
                                           End If

                                           If vm.CurrentTransfer.ToWarehouseID.HasValue Then
                                               Dim toWh = vm.AllWarehouses.FirstOrDefault(Function(w) w.WarehouseID = vm.CurrentTransfer.ToWarehouseID.Value)
                                               If toWh IsNot Nothing Then
                                                   ToWarehouseDropdown.SelectedItem = toWh
                                               Else
                                                   ToWarehouseDropdown.ClearSelection()
                                               End If
                                           Else
                                               ToWarehouseDropdown.ClearSelection()
                                           End If

                                           If vm.SelectedProductTypeFilter IsNot Nothing Then
                                               ProductTypeFilterDropdown.SelectedItem = vm.SelectedProductTypeFilter
                                           End If
                                       End Sub

            Dispatcher.BeginInvoke(syncAction, System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Sub FromWarehouseDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm IsNot Nothing Then vm.ApplyFromWarehouseFilter(searchText)
        End Sub

        Private Sub FromWarehouseDropdown_ItemSelected(sender As Object, item As Object)
            Dim wh = TryCast(item, Warehouse)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm Is Nothing OrElse vm.CurrentTransfer Is Nothing Then Return
            If wh IsNot Nothing Then
                vm.CurrentTransfer.FromWarehouseID = wh.WarehouseID
                vm.CurrentTransfer.FromWarehouseName = wh.WarehouseName
            Else
                vm.CurrentTransfer.FromWarehouseID = Nothing
                vm.CurrentTransfer.FromWarehouseName = String.Empty
            End If
        End Sub

        Private Sub ToWarehouseDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm IsNot Nothing Then vm.ApplyToWarehouseFilter(searchText)
        End Sub

        Private Sub ToWarehouseDropdown_ItemSelected(sender As Object, item As Object)
            Dim wh = TryCast(item, Warehouse)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm Is Nothing OrElse vm.CurrentTransfer Is Nothing Then Return
            If wh IsNot Nothing Then
                vm.CurrentTransfer.ToWarehouseID = wh.WarehouseID
                vm.CurrentTransfer.ToWarehouseName = wh.WarehouseName
            Else
                vm.CurrentTransfer.ToWarehouseID = Nothing
                vm.CurrentTransfer.ToWarehouseName = String.Empty
            End If
        End Sub

        Private Sub ProductTypeFilterDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            vm?.ApplyProductTypeFilterSearch(searchText)
        End Sub

        Private Sub ProductTypeFilterDropdown_ItemSelected(sender As Object, item As Object)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm Is Nothing Then Return
            Dim opt = TryCast(item, WarehouseTransferViewModel.TransferProductTypeFilterOption)
            If opt IsNot Nothing Then
                vm.SelectedProductTypeFilter = opt
            End If
        End Sub

        Private Sub FocusLastRowBarcode()
            RowNavigationHelper.FocusBoundaryRow(Of Controls.InvoiceItemRowControl)(
                DetailsItemsControl,
                False,
                Sub(row) row.FocusBarcode())
        End Sub

        Private Sub NewTransferButton_Click(sender As Object, e As RoutedEventArgs)
            FocusLastRowBarcode()
        End Sub

        Private Sub AddItemButton_Click(sender As Object, e As RoutedEventArgs)
            FocusLastRowBarcode()
        End Sub

        Private Sub TransferItemRow_RequestAddNewRow(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm IsNot Nothing AndAlso vm.AddItemCommand.CanExecute(Nothing) Then
                vm.AddItemCommand.Execute(Nothing)
                FocusLastRowBarcode()
            End If
        End Sub

        Private Sub TransferItemRow_RequestDeleteRow(sender As Object, e As EventArgs)
            Dim rowCtrl = TryCast(sender, Controls.InvoiceItemRowControl)
            If rowCtrl Is Nothing Then Return
            Dim detail = TryCast(rowCtrl.DataContext, InvoiceDetail)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm IsNot Nothing AndAlso detail IsNot Nothing Then
                vm.RemoveItemCommand.Execute(detail)
            End If
        End Sub

        Private Sub TransferItemRow_AmountChanged(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm IsNot Nothing Then
                vm.RecalculateTotals()
            End If
        End Sub

        Private Sub TransferItemRow_RequestCrossPageNavigation(sender As Object, e As CrossPageNavigationEventArgs)
            Dim vm = TryCast(Me.DataContext, WarehouseTransferViewModel)
            If vm Is Nothing Then Return
            RowNavigationHelper.HandleCrossPageNavigation(Of Controls.InvoiceItemRowControl)(
                DetailsItemsControl,
                Function() vm.CanGoPrevDetails,
                Function() vm.CanGoNextDetails,
                Function() vm.DetailsPage,
                Sub(page) vm.DetailsPage = page,
                e,
                Sub(row) row.FocusColumn(e.ColumnIndex))
        End Sub

        Private Sub BackToDashboardButton_Click(sender As Object, e As RoutedEventArgs)
            Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parent Is Nothing Then Return
            If parent.CanGoBack Then
                parent.GoBack()
            Else
                parent.NavigateTo(New WarehouseTransferDashboardPage(), keepCurrentInStack:=False)
            End If
        End Sub
    End Class
End Namespace
