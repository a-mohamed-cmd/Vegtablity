Imports System.Windows
Imports System.Windows.Controls
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class InventoryCostingSettingsPage
        Inherits UserControl

        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf Page_Loaded
        End Sub

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm Is Nothing Then Return
            RemoveHandler vm.PoliciesSynced, AddressOf SyncDropdownDisplayTexts
            AddHandler vm.PoliciesSynced, AddressOf SyncDropdownDisplayTexts
            SyncDropdownDisplayTexts()
        End Sub

        Private Sub SyncDropdownDisplayTexts()
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                SetDropdownText(PurchaseModeDropdown, vm.SelectedPurchaseInvoiceOption)
                SetDropdownText(TransferRawDropdown, vm.SelectedRawTransferOption)
                SetDropdownText(TransferMfgDropdown, vm.SelectedManufacturedTransferOption)
                SetDropdownText(WastageModeDropdown, vm.SelectedWastageOption)
                SetDropdownText(StockTakeModeDropdown, vm.SelectedStockTakeOption)
                SetDropdownText(RecipeModeDropdown, vm.SelectedRecipeCalcOption)
                SetDropdownText(ManufPriorityDropdown, vm.SelectedManufacturedCostPriorityOption)
            End Sub), System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        Private Shared Sub SetDropdownText(ctrl As Controls.SearchableDropdown, opt As CostingOptionItem)
            If ctrl Is Nothing Then Return
            If opt IsNot Nothing AndAlso Not String.IsNullOrEmpty(opt.DisplayText) Then
                ctrl.SetDisplayText(opt.DisplayText)
            Else
                ctrl.ClearSelection()
            End If
        End Sub

        Private Sub PurchaseModeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm IsNot Nothing Then vm.FilteredPurchaseInvoiceOptions = InventoryCostingSettingsViewModel.FilterOptions(vm.AllPurchaseInvoiceOptions, e)
        End Sub

        Private Sub PurchaseModeDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            Dim opt = TryCast(e, CostingOptionItem)
            If vm IsNot Nothing AndAlso opt IsNot Nothing Then vm.SelectedPurchaseInvoiceOption = opt
        End Sub

        Private Sub TransferRawDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm IsNot Nothing Then vm.FilteredRawTransferOptions = InventoryCostingSettingsViewModel.FilterOptions(vm.AllRawTransferOptions, e)
        End Sub

        Private Sub TransferRawDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            Dim opt = TryCast(e, CostingOptionItem)
            If vm IsNot Nothing AndAlso opt IsNot Nothing Then vm.SelectedRawTransferOption = opt
        End Sub

        Private Sub TransferMfgDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm IsNot Nothing Then vm.FilteredManufacturedTransferOptions = InventoryCostingSettingsViewModel.FilterOptions(vm.AllManufacturedTransferOptions, e)
        End Sub

        Private Sub TransferMfgDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            Dim opt = TryCast(e, CostingOptionItem)
            If vm IsNot Nothing AndAlso opt IsNot Nothing Then vm.SelectedManufacturedTransferOption = opt
        End Sub

        Private Sub WastageModeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm IsNot Nothing Then vm.FilteredWastageOptions = InventoryCostingSettingsViewModel.FilterOptions(vm.AllCostBasisOptions, e)
        End Sub

        Private Sub WastageModeDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            Dim opt = TryCast(e, CostingOptionItem)
            If vm IsNot Nothing AndAlso opt IsNot Nothing Then vm.SelectedWastageOption = opt
        End Sub

        Private Sub StockTakeModeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm IsNot Nothing Then vm.FilteredStockTakeOptions = InventoryCostingSettingsViewModel.FilterOptions(vm.AllCostBasisOptions, e)
        End Sub

        Private Sub StockTakeModeDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            Dim opt = TryCast(e, CostingOptionItem)
            If vm IsNot Nothing AndAlso opt IsNot Nothing Then vm.SelectedStockTakeOption = opt
        End Sub

        Private Sub RecipeModeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm IsNot Nothing Then vm.FilteredRecipeCalcOptions = InventoryCostingSettingsViewModel.FilterOptions(vm.AllCostBasisOptions, e)
        End Sub

        Private Sub RecipeModeDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            Dim opt = TryCast(e, CostingOptionItem)
            If vm IsNot Nothing AndAlso opt IsNot Nothing Then vm.SelectedRecipeCalcOption = opt
        End Sub

        Private Sub ManufPriorityDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            If vm IsNot Nothing Then vm.FilteredManufacturedCostPriorityOptions = InventoryCostingSettingsViewModel.FilterOptions(vm.AllManufacturedCostPriorityOptions, e)
        End Sub

        Private Sub ManufPriorityDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryCostingSettingsViewModel)
            Dim opt = TryCast(e, CostingOptionItem)
            If vm IsNot Nothing AndAlso opt IsNot Nothing Then vm.SelectedManufacturedCostPriorityOption = opt
        End Sub
    End Class
End Namespace
