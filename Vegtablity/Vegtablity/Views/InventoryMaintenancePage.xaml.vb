Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Threading
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class InventoryMaintenancePage
        Inherits UserControl

        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf Page_Loaded
        End Sub

        Private _hasLoadedOnce As Boolean = False
        Private ReadOnly _syncAllHandler As EventHandler = Sub(s, ev) SyncAllDropdownTexts()
        Private ReadOnly _syncOldHandler As EventHandler = Sub(s, ev) SyncOldSwapDropdownText()
        Private ReadOnly _syncStockTransferHandler As EventHandler = Sub(s, ev) SyncStockTransferDropdownText()
        Private ReadOnly _openProductCardHandler As EventHandler(Of (ProductID As Integer, ProductName As String, Barcode As String)) = Sub(s, info) OpenProductCardForItem(info.ProductID, info.ProductName, info.Barcode)
        Private ReadOnly _navRecipeHandler As EventHandler(Of (ProductID As Integer, ProductName As String)) = Sub(s, info) OpenRecipePageForProduct(info.ProductID, info.ProductName)
        Private ReadOnly _exportGridHandler As EventHandler(Of (TableKey As String, Format As String, Title As String)) = Sub(s, req) ExportMaintenanceGrid(req.TableKey, req.Format, req.Title)

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm Is Nothing Then Return
            RemoveHandler vm.SyncDropdownsRequested, _syncAllHandler
            AddHandler vm.SyncDropdownsRequested, _syncAllHandler
            RemoveHandler vm.SyncOldSwapDropdownRequested, _syncOldHandler
            AddHandler vm.SyncOldSwapDropdownRequested, _syncOldHandler
            RemoveHandler vm.SyncStockTransferDropdownRequested, _syncStockTransferHandler
            AddHandler vm.SyncStockTransferDropdownRequested, _syncStockTransferHandler
            RemoveHandler vm.OpenProductCardRequested, _openProductCardHandler
            AddHandler vm.OpenProductCardRequested, _openProductCardHandler
            RemoveHandler vm.NavigateToRecipeForProductRequested, _navRecipeHandler
            AddHandler vm.NavigateToRecipeForProductRequested, _navRecipeHandler
            RemoveHandler vm.ExportGridRequested, _exportGridHandler
            AddHandler vm.ExportGridRequested, _exportGridHandler

            If _hasLoadedOnce Then
                vm.RefreshAfterReturnFromRecipe()
            Else
                _hasLoadedOnce = True
                SyncAllDropdownTexts()
            End If
        End Sub

        Private Sub ExportMaintenanceGrid(tableKey As String, format As String, title As String)
            Dim targetGrid As DataGrid = Nothing
            Select Case tableKey
                Case "Unassigned" : targetGrid = UnassignedDataGrid
                Case "Negative" : targetGrid = NegativeStockDataGrid
                Case "SwapPreview" : targetGrid = SwapPreviewDataGrid
                Case "Integrity" : targetGrid = IntegrityIssuesDataGrid
                Case "Audit" : targetGrid = AuditLogsDataGrid
            End Select

            If targetGrid Is Nothing Then Return
            If String.Equals(format, "PDF", StringComparison.OrdinalIgnoreCase) Then
                Helpers.ReportExporter.ExportDataGridToPdf(targetGrid, title)
            Else
                Helpers.ReportExporter.ExportDataGridToCsv(targetGrid, title)
            End If
        End Sub

        Private Sub OpenRecipePageForProduct(productId As Integer, productName As String)
            If productId <= 0 Then Return
            Dim parentWin = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parentWin Is Nothing Then Return
            Dim page As New RecipePage()
            page.OpenProductForRecipeCreation(productId, productName)
            parentWin.NavigateTo(page, keepCurrentInStack:=True)
        End Sub

        Private Sub SyncAllDropdownTexts()
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                SetDropdownText(WarehouseDropdown, If(vm.SelectedWarehouse IsNot Nothing, vm.SelectedWarehouse.WarehouseName, Nothing))
                SetDropdownText(ProductTypeFilterDropdown, If(vm.SelectedProductTypeFilter IsNot Nothing, vm.SelectedProductTypeFilter.DisplayText, Nothing))
                SetDropdownText(TargetRecipeDropdown, If(vm.SelectedTargetRecipe IsNot Nothing, vm.SelectedTargetRecipe.DisplayText, Nothing))
                SetDropdownText(OldIngredientDropdown, If(vm.SelectedOldIngredient IsNot Nothing, vm.SelectedOldIngredient.DisplayText, Nothing))
                SetDropdownText(ReplacementIngredientDropdown, If(vm.SelectedReplacementIngredient IsNot Nothing, vm.SelectedReplacementIngredient.DisplayText, Nothing))
                SetDropdownText(IssueFilterDropdown, If(vm.SelectedIssueFilter IsNot Nothing, vm.SelectedIssueFilter.DisplayText, Nothing))
                SetDropdownText(AuditActionFilterDropdown, If(vm.SelectedAuditActionFilter IsNot Nothing, vm.SelectedAuditActionFilter.DisplayText, Nothing))
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Sub SyncOldSwapDropdownText()
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                SetDropdownText(OldIngredientDropdown, If(vm.SelectedOldIngredient IsNot Nothing, vm.SelectedOldIngredient.DisplayText, Nothing))
                SetDropdownText(ReplacementIngredientDropdown, If(vm.SelectedReplacementIngredient IsNot Nothing, vm.SelectedReplacementIngredient.DisplayText, Nothing))
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Sub SyncStockTransferDropdownText()
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                SetDropdownText(StockTransferReplacementDropdown, If(vm.SelectedStockTransferReplacement IsNot Nothing, vm.SelectedStockTransferReplacement.DisplayText, Nothing))
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Sub OpenProductCardForItem(productId As Integer, productName As String, barcode As String)
            If productId <= 0 Then Return
            Dim cardControl As New ProductCardControl()
            Dim cardVM As New ProductCardViewModel()
            cardVM.ProductID = productId
            cardVM.ProductName = productName
            cardVM.Barcode = If(barcode, String.Empty)

            cardVM.RequestNavigateToInvoiceAction = Sub(invID, invTypeCode)
                                                        CloseProductCardOverlay()
                                                        Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
                                                        If parent Is Nothing Then Return

                                                        If invTypeCode = 1 Then
                                                            Dim page = New SalesInvoicePage()
                                                            Dim vm = TryCast(page.DataContext, SalesInvoiceViewModel)
                                                            vm?.LoadInvoice(invID)
                                                            parent.NavigateTo(page, keepCurrentInStack:=True)
                                                        ElseIf invTypeCode = 2 Then
                                                            Dim page = New PurchaseInvoicePage()
                                                            Dim vm = TryCast(page.DataContext, PurchaseInvoiceViewModel)
                                                            vm?.LoadInvoice(invID)
                                                            parent.NavigateTo(page, keepCurrentInStack:=True)
                                                        ElseIf invTypeCode = 3 Then
                                                            Dim page = New WastagePage()
                                                            Dim vm = TryCast(page.DataContext, WastageViewModel)
                                                            If vm IsNot Nothing Then
                                                                vm.SelectedWastage = New WastageHeader() With {.WastageID = invID}
                                                            End If
                                                            parent.NavigateTo(page, keepCurrentInStack:=True)
                                                        ElseIf invTypeCode = 4 Then
                                                            Dim page = New StockTakePage()
                                                            Dim vm = TryCast(page.DataContext, StockTakeViewModel)
                                                            If vm IsNot Nothing Then
                                                                vm.SelectedStockTake = New StockTakeHeader() With {.StockTakeID = invID}
                                                            End If
                                                            parent.NavigateTo(page, keepCurrentInStack:=True)
                                                        ElseIf invTypeCode = 5 Then
                                                            Dim page = New WarehouseTransferPage()
                                                            Dim vm = TryCast(page.DataContext, WarehouseTransferViewModel)
                                                            vm?.LoadTransferById(invID)
                                                            parent.NavigateTo(page, keepCurrentInStack:=True)
                                                        End If
                                                    End Sub

            cardControl.DataContext = cardVM
            AddHandler cardControl.OnCloseRequested, Sub(s, args) CloseProductCardOverlay()

            ProductCardContainer.Child = cardControl
            ProductCardOverlay.Visibility = Visibility.Visible
        End Sub

        Private Sub CloseProductCardOverlay_Click(sender As Object, e As RoutedEventArgs)
            CloseProductCardOverlay()
        End Sub

        Private Sub CloseProductCardOverlay()
            If ProductCardOverlay IsNot Nothing Then
                ProductCardOverlay.Visibility = Visibility.Collapsed
            End If
            If ProductCardContainer IsNot Nothing Then
                ProductCardContainer.Child = Nothing
            End If
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            vm?.RefreshAfterReturnFromRecipe()
        End Sub

        Private Shared Sub SetDropdownText(ctrl As Controls.SearchableDropdown, text As String)
            If ctrl Is Nothing Then Return
            If Not String.IsNullOrWhiteSpace(text) Then
                ctrl.SetDisplayText(text)
            Else
                ctrl.ClearSelection()
            End If
        End Sub

        Private Sub WarehouseDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterWarehouses(e)
        End Sub

        Private Sub WarehouseDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, Warehouse)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedWarehouse = item
        End Sub

        Private Sub ProductTypeFilterDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterProductTypeFilters(e)
        End Sub

        Private Sub ProductTypeFilterDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, MaintenanceFilterOption)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedProductTypeFilter = item
        End Sub

        Private Sub TargetRecipeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterRecipeTargets(e)
        End Sub

        Private Sub TargetRecipeDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, MaintenanceProductOption)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedTargetRecipe = item
        End Sub

        Private Sub OldIngredientDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterOldIngredients(e)
        End Sub

        Private Sub OldIngredientDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, MaintenanceProductOption)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedOldIngredient = item
        End Sub

        Private Sub ReplacementIngredientDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterReplacementIngredients(e)
        End Sub

        Private Sub ReplacementIngredientDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, MaintenanceProductOption)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedReplacementIngredient = item
        End Sub

        Private Sub StockTransferReplacementDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterStockTransferReplacements(e)
        End Sub

        Private Sub StockTransferReplacementDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, MaintenanceProductOption)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedStockTransferReplacement = item
        End Sub

        Private Sub IssueFilterDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterIssueOptions(e)
        End Sub

        Private Sub IssueFilterDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, MaintenanceFilterOption)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedIssueFilter = item
        End Sub

        Private Sub AuditActionFilterDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            If vm IsNot Nothing Then vm.FilterAuditActionOptions(e)
        End Sub

        Private Sub AuditActionFilterDropdown_ItemSelected(sender As Object, e As Object)
            Dim vm = TryCast(Me.DataContext, InventoryMaintenanceViewModel)
            Dim item = TryCast(e, MaintenanceFilterOption)
            If vm IsNot Nothing AndAlso item IsNot Nothing Then vm.SelectedAuditActionFilter = item
        End Sub
    End Class
End Namespace
