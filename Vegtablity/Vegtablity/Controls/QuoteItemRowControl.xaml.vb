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

        ' ══════════════════════════════════════════════════════
        '  Events
        ' ══════════════════════════════════════════════════════

        Public Event RequestAddNewRow As EventHandler
        Public Event RequestDeleteRow As EventHandler
        Public Event AmountChanged As EventHandler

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

        Private Sub BarcodeBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter Then
                Dim code = BarcodeBox.Text.Trim()
                If Not String.IsNullOrEmpty(code) AndAlso ProductsList IsNot Nothing Then
                    Dim lower = code.ToLower()
                    Dim matched = ProductsList.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.ToLower() = lower)
                    If matched IsNot Nothing Then
                        SetProductOnDetail(matched)
                        ProductDropdown.SelectedItem = matched
                        e.Handled = True
                        FocusQuotedPrice()
                        Return
                    End If
                End If

                ' إذا لم يُعثر على الصنف بالباركود، انتقل لخانة البحث عن الصنف
                e.Handled = True
                FocusProduct()
            End If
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
