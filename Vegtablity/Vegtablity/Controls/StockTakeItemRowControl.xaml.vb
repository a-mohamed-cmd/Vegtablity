Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Linq
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace Controls
    Public Enum StockTakeRowFocusTarget
        ProductCode = 0
        ActualQty = 1
        CostPrice = 2
    End Enum

    Public Class StockTakeRowNavEventArgs
        Inherits EventArgs
        Public ReadOnly Property Direction As Integer
        Public ReadOnly Property Target As StockTakeRowFocusTarget

        Public Sub New(direction As Integer, target As StockTakeRowFocusTarget)
            Me.Direction = direction
            Me.Target = target
        End Sub
    End Class

    Public Class StockTakeItemRowControl
        Inherits UserControl

        Private ReadOnly _inventoryService As New InventoryService()

        ' ══════════════════════════════════════════════════════
        '  Dependency Properties
        ' ══════════════════════════════════════════════════════

        Public Shared ReadOnly ProductsListProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ProductsList), GetType(IEnumerable(Of Product)),
                GetType(StockTakeItemRowControl),
                New PropertyMetadata(Nothing, AddressOf OnProductsListChanged))

        Public Property ProductsList As IEnumerable(Of Product)
            Get
                Return CType(GetValue(ProductsListProperty), IEnumerable(Of Product))
            End Get
            Set(value As IEnumerable(Of Product))
                SetValue(ProductsListProperty, value)
            End Set
        End Property

        Public Shared ReadOnly WarehouseIDProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(WarehouseID), GetType(Integer),
                GetType(StockTakeItemRowControl),
                New PropertyMetadata(1, AddressOf OnWarehouseIDChanged))

        Public Property WarehouseID As Integer
            Get
                Return CInt(GetValue(WarehouseIDProperty))
            End Get
            Set(value As Integer)
                SetValue(WarehouseIDProperty, value)
            End Set
        End Property

        Public Shared ReadOnly IsLockedProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(IsLocked), GetType(Boolean),
                GetType(StockTakeItemRowControl),
                New PropertyMetadata(False))

        Public Property IsLocked As Boolean
            Get
                Return CBool(GetValue(IsLockedProperty))
            End Get
            Set(value As Boolean)
                SetValue(IsLockedProperty, value)
            End Set
        End Property

        ' ══════════════════════════════════════════════════════
        '  Events
        ' ══════════════════════════════════════════════════════

        Public Event RequestAddNewRow As EventHandler
        Public Event RequestDeleteRow As EventHandler
        Public Event AmountChanged As EventHandler
        Public Event RequestNavigateRow As EventHandler(Of StockTakeRowNavEventArgs)

        ' ══════════════════════════════════════════════════════
        '  Initialization & DataContext Sync
        ' ══════════════════════════════════════════════════════

        Public Sub New()
            InitializeComponent()
            AddHandler DataContextChanged, AddressOf OnDataContextChangedHandler
            AddHandler Loaded, AddressOf OnLoadedHandler
        End Sub

        Private Sub OnLoadedHandler(sender As Object, e As RoutedEventArgs)
            If ProductDropdown.ItemsSource Is Nothing AndAlso ProductsList IsNot Nothing Then
                ProductDropdown.ItemsSource = ProductsList
            End If
            SyncProductFromDataContext()
        End Sub

        Private Shared Sub OnProductsListChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, StockTakeItemRowControl)
            If ctrl Is Nothing Then Return
            Dim list = TryCast(e.NewValue, IEnumerable(Of Product))
            ctrl.ProductDropdown.ItemsSource = list
            ctrl.SyncProductFromDataContext()
        End Sub

        Private Shared Sub OnWarehouseIDChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, StockTakeItemRowControl)
            If ctrl Is Nothing OrElse Not ctrl.IsLoaded Then Return
            ctrl.RefreshSystemStock()
        End Sub

        Private Sub OnDataContextChangedHandler(sender As Object, e As DependencyPropertyChangedEventArgs)
            SyncProductFromDataContext()
        End Sub

        Private Sub SyncProductFromDataContext()
            Dim detail = TryCast(Me.DataContext, StockTakeDetails)
            If detail Is Nothing Then
                ProductDropdown.ClearSelection()
                Return
            End If

            If detail.ProductID > 0 Then
                If ProductsList IsNot Nothing Then
                    Dim matched = ProductsList.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)
                    If matched IsNot Nothing Then
                        ProductDropdown.SelectedItem = matched
                        Return
                    End If
                End If

                Dim txt = If(Not String.IsNullOrEmpty(detail.ProductName), detail.ProductName, detail.ProductCode)
                ProductDropdown.SetDisplayText(txt)
            Else
                ProductDropdown.ClearSelection()
            End If
        End Sub

        Private Function ResolveCost(productID As Integer, fallbackPrice As Decimal) As Decimal
            Try
                Dim costRes = _inventoryService.GetProductCostByPolicy(productID, WarehouseID, "StockTake")
                If costRes IsNot Nothing AndAlso costRes.ResolvedCost > 0D Then
                    Return costRes.ResolvedCost
                End If
                Dim avgCost = _inventoryService.GetAvgCostByProduct(productID, WarehouseID)
                If avgCost > 0D Then Return avgCost
            Catch
            End Try
            Return fallbackPrice
        End Function

        Private Sub ApplySelectedProduct(prod As Product, detail As StockTakeDetails)
            If prod Is Nothing OrElse detail Is Nothing Then Return
            detail.ProductID = prod.ProductID
            detail.ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString())
            detail.ProductName = prod.ProductName

            Try
                detail.SystemQuantity = _inventoryService.GetStockByProduct(prod.ProductID, WarehouseID)
            Catch
                detail.SystemQuantity = 0
            End Try

            detail.CostPrice = ResolveCost(prod.ProductID, prod.PurchasePrice)

            If detail.ActualQuantity = 0 Then
                detail.ActualQuantity = detail.SystemQuantity
            End If
            detail.IsCounted = True

            RaiseEvent AmountChanged(Me, EventArgs.Empty)
        End Sub

        Public Sub RefreshSystemStock()
            Dim detail = TryCast(Me.DataContext, StockTakeDetails)
            If detail IsNot Nothing AndAlso detail.ProductID > 0 Then
                Try
                    detail.SystemQuantity = _inventoryService.GetStockByProduct(detail.ProductID, WarehouseID)
                Catch
                    detail.SystemQuantity = 0
                End Try

                Dim fallback = detail.CostPrice
                If fallback <= 0 AndAlso ProductsList IsNot Nothing Then
                    Dim prod = ProductsList.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)
                    If prod IsNot Nothing Then fallback = prod.PurchasePrice
                End If
                detail.CostPrice = ResolveCost(detail.ProductID, fallback)

                RaiseEvent AmountChanged(Me, EventArgs.Empty)
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Product SearchableDropdown Handlers
        ' ══════════════════════════════════════════════════════

        Private Sub ProductDropdown_SearchChanged(sender As Object, searchText As String)
            If ProductsList Is Nothing Then Return
            If String.IsNullOrWhiteSpace(searchText) Then
                ProductDropdown.ItemsSource = ProductsList
            Else
                Dim lower = searchText.Trim().ToLower()
                Dim filtered = ProductsList.Where(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.ToLower().Contains(lower)) OrElse
                                                              (p.Barcode IsNot Nothing AndAlso p.Barcode.ToLower().Contains(lower))).ToList()
                ProductDropdown.ItemsSource = filtered
            End If
        End Sub

        Private Sub ProductDropdown_ItemSelected(sender As Object, item As Object)
            Dim prod = TryCast(item, Product)
            Dim detail = TryCast(Me.DataContext, StockTakeDetails)
            ApplySelectedProduct(prod, detail)
        End Sub

        Private Sub ProductDropdown_ConfirmedAndMoveNext(sender As Object, e As EventArgs)
            FocusActualQty()
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Barcode / Code Search & Navigation
        ' ══════════════════════════════════════════════════════

        Private Sub ProductCodeBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Down Then
                e.Handled = True
                RaiseEvent RequestNavigateRow(Me, New StockTakeRowNavEventArgs(1, StockTakeRowFocusTarget.ProductCode))
                Return
            ElseIf e.Key = Key.Up Then
                e.Handled = True
                RaiseEvent RequestNavigateRow(Me, New StockTakeRowNavEventArgs(-1, StockTakeRowFocusTarget.ProductCode))
                Return
            End If

            If e.Key = Key.Enter Then
                Dim code = ProductCodeBox.Text.Trim()
                If Not String.IsNullOrEmpty(code) AndAlso ProductsList IsNot Nothing Then
                    Dim lower = code.ToLower()
                    Dim matched = ProductsList.FirstOrDefault(Function(p) (p.Barcode IsNot Nothing AndAlso p.Barcode.ToLower() = lower) OrElse
                                                                          p.ProductID.ToString() = lower)
                    If matched IsNot Nothing Then
                        If matched.IsAlreadyInStockTake Then
                            Dim curDetail = TryCast(Me.DataContext, StockTakeDetails)
                            If curDetail Is Nothing OrElse curDetail.ProductID <> matched.ProductID Then
                                Errors.SnapMessageService.ShowWarning($"الصنف «{matched.ProductName}» مُدرج مسبقاً في ورقة الجرد.", "تنبيه التكرار")
                                e.Handled = True
                                Return
                            End If
                        End If
                        Dim detail = TryCast(Me.DataContext, StockTakeDetails)
                        ApplySelectedProduct(matched, detail)
                        ProductDropdown.SelectedItem = matched
                        e.Handled = True
                        FocusActualQty()
                        Return
                    End If
                End If

                ' إذا لم يُعثر على الصنف بالكود، انتقل لخانة البحث عن الصنف
                e.Handled = True
                FocusProduct()
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Quantity & Cost Handling & Navigation
        ' ══════════════════════════════════════════════════════

        Private Sub RefreshStockBtn_Click(sender As Object, e As RoutedEventArgs)
            RefreshSystemStock()
        End Sub

        Private Sub ConfirmMatchBtn_Click(sender As Object, e As RoutedEventArgs)
            Dim detail = TryCast(Me.DataContext, StockTakeDetails)
            If detail Is Nothing Then Return
            detail.ActualQuantity = detail.SystemQuantity
            detail.IsCounted = True
            RaiseEvent AmountChanged(Me, EventArgs.Empty)
            RaiseEvent RequestNavigateRow(Me, New StockTakeRowNavEventArgs(1, StockTakeRowFocusTarget.ActualQty))
        End Sub

        Private Sub AmountBox_ValueChanged(sender As Object, e As EventArgs)
            If sender Is ActualQtyBox Then
                Dim detail = TryCast(Me.DataContext, StockTakeDetails)
                If detail IsNot Nothing Then
                    detail.IsCounted = True
                End If
            End If
            RaiseEvent AmountChanged(Me, EventArgs.Empty)
        End Sub

        Private Sub ActualQtyBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Down OrElse e.Key = Key.Up Then
                ActualQtyBox.CommitPendingInput()
                Dim detail = TryCast(Me.DataContext, StockTakeDetails)
                If detail IsNot Nothing Then detail.IsCounted = True
                e.Handled = True
                RaiseEvent RequestNavigateRow(Me, New StockTakeRowNavEventArgs(If(e.Key = Key.Down, 1, -1), StockTakeRowFocusTarget.ActualQty))
            End If
        End Sub

        Private Sub CostPriceBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Down OrElse e.Key = Key.Up Then
                CostPriceBox.CommitPendingInput()
                e.Handled = True
                RaiseEvent RequestNavigateRow(Me, New StockTakeRowNavEventArgs(If(e.Key = Key.Down, 1, -1), StockTakeRowFocusTarget.CostPrice))
            End If
        End Sub

        Private Sub ActualQtyBox_EnterCommitted(sender As Object, e As EventArgs)
            Dim detail = TryCast(Me.DataContext, StockTakeDetails)
            If detail IsNot Nothing Then detail.IsCounted = True
            RaiseEvent RequestNavigateRow(Me, New StockTakeRowNavEventArgs(1, StockTakeRowFocusTarget.ActualQty))
        End Sub

        Private Sub CostPriceBox_EnterCommitted(sender As Object, e As EventArgs)
            DiffValueBox.Focus()
        End Sub

        Private Sub DiffValueBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter Then
                e.Handled = True
                RaiseEvent RequestAddNewRow(Me, EventArgs.Empty)
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Delete Action
        ' ══════════════════════════════════════════════════════

        Private Sub DeleteButton_Click(sender As Object, e As RoutedEventArgs)
            RaiseEvent RequestDeleteRow(Me, EventArgs.Empty)
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Focus Helpers
        ' ══════════════════════════════════════════════════════

        Public Sub FocusBarcode()
            Dispatcher.BeginInvoke(New Action(Sub()
                ProductCodeBox.Focus()
                ProductCodeBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        Public Sub FocusProduct()
            Dispatcher.BeginInvoke(New Action(Sub()
                ProductDropdown.FocusSearchBox()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        Public Sub FocusActualQty()
            Dispatcher.BeginInvoke(New Action(Sub()
                ActualQtyBox.Focus()
                ActualQtyBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        Public Sub FocusCostPrice()
            Dispatcher.BeginInvoke(New Action(Sub()
                CostPriceBox.Focus()
                CostPriceBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

    End Class
End Namespace
