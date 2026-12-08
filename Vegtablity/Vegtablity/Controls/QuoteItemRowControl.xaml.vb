Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Linq
Imports Vegtablity.Models

Namespace Controls
    Public Class QuoteItemRowControl
        Inherits UserControl

        ' ══════════════════════════════════════════════════════
        '  Dependency Properties
        ' ══════════════════════════════════════════════════════

        Public Shared ReadOnly ProductsListProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ProductsList), GetType(IEnumerable(Of Product)),
                GetType(QuoteItemRowControl),
                New PropertyMetadata(Nothing, AddressOf OnProductsListChanged))

        Public Property ProductsList As IEnumerable(Of Product)
            Get
                Return CType(GetValue(ProductsListProperty), IEnumerable(Of Product))
            End Get
            Set(value As IEnumerable(Of Product))
                SetValue(ProductsListProperty, value)
            End Set
        End Property

        Public Shared ReadOnly IsArrowNavigationEnabledProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(IsArrowNavigationEnabled), GetType(Boolean),
                GetType(QuoteItemRowControl),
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
            Dim ctrl = TryCast(d, QuoteItemRowControl)
            If ctrl Is Nothing Then Return
            Dim list = TryCast(e.NewValue, IEnumerable(Of Product))
            ctrl.ProductDropdown.ItemsSource = list
            ctrl.SyncProductFromDataContext()
        End Sub

        Private Sub OnDataContextChangedHandler(sender As Object, e As DependencyPropertyChangedEventArgs)
            SyncProductFromDataContext()
        End Sub

        Private Sub SyncProductFromDataContext()
            Dim qDetail = TryCast(Me.DataContext, QuoteDetail)
            Dim pqDetail = TryCast(Me.DataContext, PurchaseQuoteDetail)

            Dim prodId = 0
            Dim prodName = ""
            Dim barcode = ""

            If qDetail IsNot Nothing Then
                prodId = qDetail.ProductID
                prodName = qDetail.ProductName
                barcode = qDetail.Barcode
            ElseIf pqDetail IsNot Nothing Then
                prodId = pqDetail.ProductID
                prodName = pqDetail.ProductName
                barcode = pqDetail.Barcode
            Else
                ProductDropdown.ClearSelection()
                Return
            End If

            If prodId > 0 Then
                If ProductsList IsNot Nothing Then
                    Dim matched = ProductsList.FirstOrDefault(Function(p) p.ProductID = prodId)
                    If matched IsNot Nothing Then
                        ProductDropdown.SelectedItem = matched
                        Return
                    End If
                End If

                Dim txt = If(Not String.IsNullOrEmpty(prodName), prodName, barcode)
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
            If prod Is Nothing Then Return
            SetProductOnDetail(prod)
        End Sub

        Private Sub SetProductOnDetail(prod As Product)
            Dim qDetail = TryCast(Me.DataContext, QuoteDetail)
            If qDetail IsNot Nothing Then
                qDetail.ProductID = prod.ProductID
                qDetail.Barcode = prod.Barcode
                qDetail.ProductName = prod.ProductName
                qDetail.UnitName = prod.UnitName
                If qDetail.QuotedPrice = 0 Then
                    qDetail.QuotedPrice = prod.SalePrice
                End If
                Return
            End If

            Dim pqDetail = TryCast(Me.DataContext, PurchaseQuoteDetail)
            If pqDetail IsNot Nothing Then
                pqDetail.ProductID = prod.ProductID
                pqDetail.Barcode = prod.Barcode
                pqDetail.ProductName = prod.ProductName
                pqDetail.UnitName = prod.UnitName
                If pqDetail.UnitPrice = 0 Then
                    pqDetail.UnitPrice = prod.PurchasePrice
                End If
                Return
            End If
        End Sub

        Private Sub ProductDropdown_ConfirmedAndMoveNext(sender As Object, e As EventArgs)
            FocusQuotedPrice()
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

            Dim qDetail = TryCast(Me.DataContext, QuoteDetail)
            Dim pqDetail = TryCast(Me.DataContext, PurchaseQuoteDetail)
            Dim currentProdId = If(qDetail IsNot Nothing, qDetail.ProductID, If(pqDetail IsNot Nothing, pqDetail.ProductID, 0))
            If currentProdId <> matched.ProductID Then
                SetProductOnDetail(matched)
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
                    FocusQuotedPrice()
                    Return
                End If

                ' إذا لم يُعثر على الصنف بالباركود، انتقل لخانة البحث عن الصنف
                e.Handled = True
                FocusProduct()
            End If
        End Sub

        Private Sub ProductDropdown_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If ProductDropdown IsNot Nothing AndAlso Not ProductDropdown.IsDropdownOpen Then
                TryHandleArrowKey(1, e)
            End If
        End Sub

        Private Sub UnitBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            TryHandleArrowKey(2, e)
        End Sub

        ' ══════════════════════════════════════════════════════
        '  Quoted Price Handling & Navigation
        ' ══════════════════════════════════════════════════════

        Private Sub QuotedPriceBox_ValueChanged(sender As Object, e As EventArgs)
            Dim val = QuotedPriceBox.Value
            Dim qDetail = TryCast(Me.DataContext, QuoteDetail)
            If qDetail IsNot Nothing AndAlso qDetail.QuotedPrice <> val Then
                qDetail.QuotedPrice = val
            End If
            Dim pqDetail = TryCast(Me.DataContext, PurchaseQuoteDetail)
            If pqDetail IsNot Nothing AndAlso pqDetail.UnitPrice <> val Then
                pqDetail.UnitPrice = val
            End If
            RaiseEvent AmountChanged(Me, EventArgs.Empty)
        End Sub

        Private Sub QuotedPriceBox_EnterCommitted(sender As Object, e As EventArgs)
            QuotedPriceBox_ValueChanged(sender, e)
            RaiseEvent RequestAddNewRow(Me, EventArgs.Empty)
        End Sub

        Private Sub QuotedPriceBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            TryHandleArrowKey(3, e)
        End Sub

        ' ══════════════════════════════════════════════════════
        '  4-Way Arrow-Key Navigation & Logical Cell Commit
        ' ══════════════════════════════════════════════════════

        Private Sub CommitCellLogicalActions(columnIndex As Integer)
            Select Case columnIndex
                Case 0
                    TryCommitBarcodeFromText()
                Case 3
                    If QuotedPriceBox IsNot Nothing Then
                        QuotedPriceBox.CommitPendingInput()
                        QuotedPriceBox_ValueChanged(QuotedPriceBox, EventArgs.Empty)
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
                If targetCol >= 0 AndAlso targetCol <= 3 Then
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

            Dim targetRow = Helpers.RowNavigationHelper.FindChildVisual(Of QuoteItemRowControl)(targetContainer)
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
                        QuotedPriceBox.Focus()
                        QuotedPriceBox.SelectAll()
                End Select
            End Sub), Windows.Threading.DispatcherPriority.Input)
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

        Public Sub FocusQuotedPrice()
            Dispatcher.BeginInvoke(New Action(Sub()
                QuotedPriceBox.Focus()
                QuotedPriceBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

        ''' <summary>
        ''' تحديد وتمييز السطر بصرياً والتمرير إليه والتركيز مباشرة على خانة السعر للتعديل السريع
        ''' </summary>
        Public Sub HighlightAndFocusPrice()
            Dispatcher.BeginInvoke(New Action(Sub()
                Me.BringIntoView()
                If RowBorder IsNot Nothing Then
                    RowBorder.Background = New System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(&HDB, &HEA, &HFE)) ' #DBEAFE
                    RowBorder.BorderBrush = New System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(&H3B, &H82, &HF6)) ' #3B82F6
                    RowBorder.BorderThickness = New Thickness(1.5)

                    Dim highlightTimer As New System.Windows.Threading.DispatcherTimer()
                    highlightTimer.Interval = TimeSpan.FromSeconds(2.5)
                    AddHandler highlightTimer.Tick, Sub(s, ev)
                                                        highlightTimer.Stop()
                                                        If RowBorder IsNot Nothing Then
                                                            RowBorder.Background = System.Windows.Media.Brushes.White
                                                            RowBorder.BorderBrush = New System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(&HF1, &HF5, &HF9))
                                                            RowBorder.BorderThickness = New Thickness(0, 0, 0, 1)
                                                        End If
                                                    End Sub
                    highlightTimer.Start()
                End If
                QuotedPriceBox.Focus()
                QuotedPriceBox.SelectAll()
            End Sub), Windows.Threading.DispatcherPriority.Input)
        End Sub

    End Class
End Namespace
