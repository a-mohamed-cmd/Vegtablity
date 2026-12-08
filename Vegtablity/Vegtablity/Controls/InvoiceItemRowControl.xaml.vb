Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Linq
Imports Vegtablity.Models

Namespace Controls
    Public Class InvoiceItemRowControl
        Inherits UserControl

        ' ══════════════════════════════════════════════════════
        '  Dependency Properties
        ' ══════════════════════════════════════════════════════

        Public Shared ReadOnly ProductsListProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ProductsList), GetType(IEnumerable(Of Product)),
                GetType(InvoiceItemRowControl),
                New PropertyMetadata(Nothing, AddressOf OnProductsListChanged))

        Public Property ProductsList As IEnumerable(Of Product)
            Get
                Return CType(GetValue(ProductsListProperty), IEnumerable(Of Product))
            End Get
            Set(value As IEnumerable(Of Product))
                SetValue(ProductsListProperty, value)
            End Set
        End Property

        Public Shared ReadOnly IsLockedProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(IsLocked), GetType(Boolean),
                GetType(InvoiceItemRowControl),
                New PropertyMetadata(False))

        Public Property IsLocked As Boolean
            Get
                Return CBool(GetValue(IsLockedProperty))
            End Get
            Set(value As Boolean)
                SetValue(IsLockedProperty, value)
            End Set
        End Property

        Public Shared ReadOnly IsArrowNavigationEnabledProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(IsArrowNavigationEnabled), GetType(Boolean),
                GetType(InvoiceItemRowControl),
                New PropertyMetadata(False))

        Public Property IsArrowNavigationEnabled As Boolean
            Get
                Return CBool(GetValue(IsArrowNavigationEnabledProperty))
            End Get
            Set(value As Boolean)
                SetValue(IsArrowNavigationEnabledProperty, value)
            End Set
        End Property

        ' ══════════════════════════════════════════════════════
        '  Events
        ' ══════════════════════════════════════════════════════

        Public Event RequestAddNewRow As EventHandler
        Public Event RequestDeleteRow As EventHandler
        Public Event AmountChanged As EventHandler
        Public Event RequestCrossPageNavigation As EventHandler(Of Helpers.CrossPageNavigationEventArgs)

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
            Dim ctrl = TryCast(d, InvoiceItemRowControl)
            If ctrl Is Nothing Then Return
            Dim list = TryCast(e.NewValue, IEnumerable(Of Product))
            ctrl.ProductDropdown.ItemsSource = list
            ctrl.SyncProductFromDataContext()
        End Sub

        Private Sub OnDataContextChangedHandler(sender As Object, e As DependencyPropertyChangedEventArgs)
            SyncProductFromDataContext()
        End Sub

        Private Sub SyncProductFromDataContext()
            Dim detail = TryCast(Me.DataContext, InvoiceDetail)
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

                Dim txt = If(Not String.IsNullOrEmpty(detail.ProductName), detail.ProductName, detail.Barcode)
                ProductDropdown.SetDisplayText(txt)
            Else
                ProductDropdown.ClearSelection()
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
            Dim detail = TryCast(Me.DataContext, InvoiceDetail)
            If prod IsNot Nothing AndAlso detail IsNot Nothing Then
                detail.ProductID = prod.ProductID
                detail.Barcode = prod.Barcode
                detail.ProductName = prod.ProductName
                detail.ProductNameEn = prod.ProductNameEn
                detail.UnitName = prod.UnitName
            End If
        End Sub

        Private Sub ProductDropdown_ConfirmedAndMoveNext(sender As Object, e As EventArgs)
            FocusQuantity()
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Barcode Search & Navigation
        ' ══════════════════════════════════════════════════════

        Private Function TryCommitBarcodeFromText() As Boolean
            Dim code = BarcodeBox.Text.Trim()
            If String.IsNullOrEmpty(code) OrElse ProductsList Is Nothing Then Return False
            Dim lower = code.ToLower()
            Dim matched = ProductsList.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.ToLower() = lower)
            If matched Is Nothing Then Return False

            Dim detail = TryCast(Me.DataContext, InvoiceDetail)
            If detail IsNot Nothing AndAlso detail.ProductID <> matched.ProductID Then
                detail.ProductID = matched.ProductID
                detail.Barcode = matched.Barcode
                detail.ProductName = matched.ProductName
                detail.ProductNameEn = matched.ProductNameEn
                detail.UnitName = matched.UnitName
            End If
            If ProductDropdown IsNot Nothing Then
                ProductDropdown.SelectedItem = matched
            End If
            Return True
        End Function

        Private Sub BarcodeBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If TryHandleArrowKey(0, e) Then Return
            If e.Key = Key.Enter Then
                If TryCommitBarcodeFromText() Then
                    e.Handled = True
                    FocusQuantity()
                    Return
                End If

                ' إذا لم يُعثر على الصنف بالباركود، انتقل لخانة البحث عن الصنف
                e.Handled = True
                FocusProduct()
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Quantity & Price Handling & Navigation
        ' ══════════════════════════════════════════════════════

        Private Sub AmountBox_ValueChanged(sender As Object, e As EventArgs)
            RaiseEvent AmountChanged(Me, EventArgs.Empty)
        End Sub

        Private Sub ProductDropdown_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If ProductDropdown IsNot Nothing AndAlso Not ProductDropdown.IsDropdownOpen Then
                TryHandleArrowKey(1, e)
            End If
        End Sub

        Private Sub UnitBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            TryHandleArrowKey(2, e)
        End Sub

        Private Sub QuantityBox_EnterCommitted(sender As Object, e As EventArgs)
            FocusUnitPrice()
        End Sub

        Private Sub QuantityBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            TryHandleArrowKey(3, e)
        End Sub

        Private Sub UnitPriceBox_EnterCommitted(sender As Object, e As EventArgs)
            TotalPriceBox.Focus()
        End Sub

        Private Sub UnitPriceBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            TryHandleArrowKey(4, e)
        End Sub

        Private Sub TotalPriceBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If TryHandleArrowKey(5, e) Then Return
            If e.Key = Key.Enter Then
                e.Handled = True
                RaiseEvent RequestAddNewRow(Me, EventArgs.Empty)
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  4-Way Arrow-Key Navigation & Logical Cell Commit
        ' ══════════════════════════════════════════════════════

        Private Sub CommitCellLogicalActions(columnIndex As Integer)
            Select Case columnIndex
                Case 0
                    TryCommitBarcodeFromText()
                Case 3
                    If QuantityBox IsNot Nothing Then
                        QuantityBox.CommitPendingInput()
                    End If
                Case 4
                    If UnitPriceBox IsNot Nothing Then
                        UnitPriceBox.CommitPendingInput()
                    End If
            End Select
        End Sub

        Private Function TryHandleArrowKey(columnIndex As Integer, e As KeyEventArgs) As Boolean
            If Not IsArrowNavigationEnabled Then Return False

            Dim colDelta As Integer = 0
            Dim rowDelta As Integer = 0
            If Not Helpers.RowNavigationHelper.ResolveDirection(e.Key, Me, colDelta, rowDelta) Then Return False

            e.Handled = True
            CommitCellLogicalActions(columnIndex)

            If colDelta <> 0 Then
                Dim targetCol = columnIndex + colDelta
                If targetCol >= 0 AndAlso targetCol <= 5 Then
                    FocusColumn(targetCol)
                End If
                Return True
            End If

            If rowDelta <> 0 Then
                NavigateToAdjacentRow(columnIndex, rowDelta)
            End If
            Return True
        End Function

        Private Sub NavigateToAdjacentRow(columnIndex As Integer, delta As Integer)
            Dim itemsCtrl = Helpers.RowNavigationHelper.FindParentVisual(Of ItemsControl)(Me)
            If itemsCtrl Is Nothing OrElse itemsCtrl.Items.Count = 0 Then Return

            Dim myContainer = TryCast(itemsCtrl.ItemContainerGenerator.ContainerFromItem(Me.DataContext), FrameworkElement)
            If myContainer Is Nothing Then Return

            Dim currentIndex = itemsCtrl.ItemContainerGenerator.IndexFromContainer(myContainer)
            Dim targetIndex = currentIndex + delta

            If targetIndex < 0 OrElse targetIndex >= itemsCtrl.Items.Count Then
                RaiseEvent RequestCrossPageNavigation(Me, New Helpers.CrossPageNavigationEventArgs(columnIndex, If(targetIndex < 0, -1, 1)))
                Return
            End If

            Dim targetContainer = TryCast(itemsCtrl.ItemContainerGenerator.ContainerFromIndex(targetIndex), FrameworkElement)
            If targetContainer Is Nothing Then Return

            Dim targetRow = Helpers.RowNavigationHelper.FindChildVisual(Of InvoiceItemRowControl)(targetContainer)
            If targetRow Is Nothing Then Return

            targetRow.BringIntoView()
            targetRow.FocusColumn(columnIndex)
        End Sub

        Public Sub FocusColumn(columnIndex As Integer)
            Dispatcher.BeginInvoke(New Action(Sub()
                Select Case columnIndex
                    Case 0
                        BarcodeBox.Focus()
                        BarcodeBox.SelectAll()
                    Case 1
                        ProductDropdown.FocusSearchBox()
                    Case 2
                        UnitBox.Focus()
                        UnitBox.SelectAll()
                    Case 3
                        QuantityBox.Focus()
                        QuantityBox.SelectAll()
                    Case 4
                        UnitPriceBox.Focus()
                        UnitPriceBox.SelectAll()
                    Case 5
                        TotalPriceBox.Focus()
                        TotalPriceBox.SelectAll()
                End Select
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        Private Sub AmountBox_PreviewTextInput(sender As Object, e As TextCompositionEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return

            Dim text = e.Text
            If text = "." OrElse text = "," Then
                If tb.Text.Contains(".") OrElse tb.Text.Contains(",") Then
                    e.Handled = True
                    Return
                End If
                Return
            End If

            For Each ch In text
                If Not Char.IsDigit(ch) Then
                    e.Handled = True
                    Exit Sub
                End If
            Next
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
                BarcodeBox.Focus()
                BarcodeBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        Public Sub FocusProduct()
            Dispatcher.BeginInvoke(New Action(Sub()
                ProductDropdown.FocusSearchBox()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        Public Sub FocusQuantity()
            Dispatcher.BeginInvoke(New Action(Sub()
                QuantityBox.Focus()
                QuantityBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        Public Sub FocusUnitPrice()
            Dispatcher.BeginInvoke(New Action(Sub()
                UnitPriceBox.Focus()
                UnitPriceBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

    End Class
End Namespace
