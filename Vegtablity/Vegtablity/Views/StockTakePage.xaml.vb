Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Threading
Imports System.Windows.Media.Animation
Imports Vegtablity.Models
Imports Vegtablity.ViewModels
Imports Vegtablity.Controls

Namespace Views
    Public Class StockTakePage
        Inherits UserControl

        Private _viewModel As StockTakeViewModel
        Private _isSidebarVisible As Boolean = True
        Private _isFilterVisible As Boolean = True
        Private _isSyncingWarehouseDropdown As Boolean = False
        Private _snackbarTimer As DispatcherTimer

        Public Sub New()
            InitializeComponent()
            _viewModel = TryCast(Me.DataContext, StockTakeViewModel)
            If _viewModel IsNot Nothing Then
                AddHandler _viewModel.RequestSnackbar, AddressOf ShowSnackbar
                AddHandler _viewModel.StockTakeLoaded, AddressOf OnStockTakeLoaded
                AddHandler _viewModel.RequestFocusFirstUncounted, AddressOf FocusFirstUncountedRow
            End If

            _snackbarTimer = New DispatcherTimer()
            _snackbarTimer.Interval = TimeSpan.FromSeconds(3)
            AddHandler _snackbarTimer.Tick, AddressOf OnSnackbarTimerTick

            AddHandler Me.Loaded, AddressOf Page_Loaded
        End Sub

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler Me.Loaded, AddressOf Page_Loaded
            If HistoryListView IsNot Nothing Then
                AddHandler HistoryListView.SelectionChanged, AddressOf HistoryListView_SelectionChanged
                AddHandler HistoryListView.MouseLeftButtonUp, AddressOf HistoryListView_MouseLeftButtonUp
            End If
            SyncWarehouseDropdown()
        End Sub

        Private Sub OnStockTakeLoaded()
            SyncWarehouseDropdown()
        End Sub

        Private Sub SyncWarehouseDropdown()
            If WarehouseDropdown Is Nothing Then Return
            If _viewModel Is Nothing OrElse _viewModel.CurrentStockTake Is Nothing Then
                WarehouseDropdown.ClearSelection()
                Return
            End If

            Dispatcher.BeginInvoke(New Action(Sub()
                _isSyncingWarehouseDropdown = True
                Try
                    Dim wh = _viewModel.Warehouses?.FirstOrDefault(Function(w) w.WarehouseID = _viewModel.CurrentStockTake.WarehouseID)
                    If wh IsNot Nothing Then
                        WarehouseDropdown.SelectedItem = wh
                    Else
                        WarehouseDropdown.ClearSelection()
                    End If
                Finally
                    _isSyncingWarehouseDropdown = False
                End Try
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Sub HistoryListView_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
            If _viewModel Is Nothing Then Return
            Dim selected = TryCast(HistoryListView.SelectedItem, StockTakeHeader)
            _viewModel.ForceLoadDetails(selected)
        End Sub

        Private Sub HistoryListView_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs)
            If _viewModel Is Nothing Then Return
            If FindVisualParent(Of Button)(TryCast(e.OriginalSource, DependencyObject)) IsNot Nothing Then Return
            Dim selected = TryCast(HistoryListView.SelectedItem, StockTakeHeader)
            _viewModel.ForceLoadDetails(selected)
        End Sub

        Private Sub BtnAddNew_Click(sender As Object, e As RoutedEventArgs)
            FocusLastRowBarcode()
        End Sub

        Private Sub btnToggleHistory_Click(sender As Object, e As RoutedEventArgs)
            SetHistorySidebarVisible(Not _isSidebarVisible)
        End Sub

        Private Sub btnToggleTableFocus_Click(sender As Object, e As RoutedEventArgs)
            If _viewModel Is Nothing Then Return
            Dim enterFocusMode = _isSidebarVisible OrElse _viewModel.IsHeaderCardExpanded
            If enterFocusMode Then
                SetHistorySidebarVisible(False)
                _viewModel.IsHeaderCardExpanded = False
                If btnToggleTableFocus IsNot Nothing Then
                    btnToggleTableFocus.Content = "🗗"
                    btnToggleTableFocus.Tag = "إرجاع عرض السجل وبيانات المستودع"
                End If
            Else
                SetHistorySidebarVisible(True)
                _viewModel.IsHeaderCardExpanded = True
                If btnToggleTableFocus IsNot Nothing Then
                    btnToggleTableFocus.Content = "⛶"
                    btnToggleTableFocus.Tag = "توسيع مساحة جدول الأصناف (إخفاء السجل والرأس)"
                End If
            End If
        End Sub

        Private Sub SetHistorySidebarVisible(visible As Boolean)
            If _isSidebarVisible = visible Then Return
            _isSidebarVisible = visible

            Dim targetWidth As Double = If(_isSidebarVisible, 320, 0)
            Dim targetMargin As Thickness = If(_isSidebarVisible, New Thickness(0, 0, 10, 0), New Thickness(0))
            HistoryCardBorder.Margin = targetMargin

            Dim widthAnim As New DoubleAnimation() With {
                .To = targetWidth,
                .Duration = New Duration(TimeSpan.FromMilliseconds(260)),
                .EasingFunction = New CubicEase() With {.EasingMode = If(_isSidebarVisible, EasingMode.EaseOut, EasingMode.EaseIn)}
            }
            HistoryCardBorder.BeginAnimation(Border.MaxWidthProperty, widthAnim)

            Dim opacityAnim As New DoubleAnimation() With {
                .To = If(_isSidebarVisible, 1.0, 0.0),
                .Duration = New Duration(TimeSpan.FromMilliseconds(220)),
                .EasingFunction = New CubicEase() With {.EasingMode = EasingMode.EaseInOut}
            }
            HistoryCardBorder.BeginAnimation(UIElement.OpacityProperty, opacityAnim)

            btnToggleHistory.ToolTip = If(_isSidebarVisible, "إخفاء سجل الجرد", "إظهار سجل الجرد")
        End Sub

        Private Sub btnToggleFilter_Click(sender As Object, e As RoutedEventArgs)
            _isFilterVisible = Not _isFilterVisible

            If _isFilterVisible Then
                FilterCardBorder.Visibility = Visibility.Visible
                Dim fadeIn As New DoubleAnimation() With {
                    .From = 0.0,
                    .To = 1.0,
                    .Duration = New Duration(TimeSpan.FromMilliseconds(200)),
                    .EasingFunction = New CubicEase() With {.EasingMode = EasingMode.EaseOut}
                }
                FilterCardBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn)
                btnToggleFilter.Tag = "إخفاء أدوات تصفية السجل"
            Else
                Dim fadeOut As New DoubleAnimation() With {
                    .From = 1.0,
                    .To = 0.0,
                    .Duration = New Duration(TimeSpan.FromMilliseconds(150)),
                    .EasingFunction = New CubicEase() With {.EasingMode = EasingMode.EaseIn}
                }
                AddHandler fadeOut.Completed, Sub(s, ev)
                                                  FilterCardBorder.Visibility = Visibility.Collapsed
                                              End Sub
                FilterCardBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut)
                btnToggleFilter.Tag = "إظهار أدوات تصفية السجل"
            End If
        End Sub

        Private Sub WarehouseDropdown_SearchChanged(sender As Object, searchText As String)
            If _viewModel IsNot Nothing Then
                _viewModel.ApplyWarehouseFilter(searchText)
            End If
        End Sub

        Private Sub WarehouseDropdown_ItemSelected(sender As Object, item As Object)
            If _isSyncingWarehouseDropdown Then Return
            Dim wh = TryCast(item, Warehouse)
            If _viewModel Is Nothing OrElse _viewModel.CurrentStockTake Is Nothing Then Return
            _viewModel.HandleWarehouseSelection(wh)
        End Sub

        Private Sub BtnAddItem_Click(sender As Object, e As RoutedEventArgs)
            If _viewModel IsNot Nothing AndAlso _viewModel.CurrentStockTake IsNot Nothing Then
                Dim newDetail As New StockTakeDetails()
                _viewModel.AttachDetailHandler(newDetail)
                _viewModel.CurrentStockTake.Details.Add(newDetail)
                _viewModel.NotifyDetailsCountStats()
                FocusLastRowBarcode()
            End If
        End Sub

        ' ══════════════════════════════════════════════════════
        '  StockTakeItemRowControl Event Handlers
        ' ══════════════════════════════════════════════════════

        Private Sub StockTakeItemRow_RequestAddNewRow(sender As Object, e As EventArgs)
            If _viewModel IsNot Nothing AndAlso _viewModel.CurrentStockTake IsNot Nothing Then
                Dim newDetail As New StockTakeDetails()
                _viewModel.AttachDetailHandler(newDetail)
                _viewModel.CurrentStockTake.Details.Add(newDetail)
                _viewModel.NotifyDetailsCountStats()
                FocusLastRowBarcode()
            End If
        End Sub

        Private Sub StockTakeItemRow_RequestDeleteRow(sender As Object, e As EventArgs)
            Dim rowCtrl = TryCast(sender, StockTakeItemRowControl)
            If rowCtrl Is Nothing Then Return
            Dim detail = TryCast(rowCtrl.DataContext, StockTakeDetails)
            If detail IsNot Nothing AndAlso _viewModel IsNot Nothing AndAlso _viewModel.CurrentStockTake IsNot Nothing Then
                _viewModel.CurrentStockTake.Details.Remove(detail)
                _viewModel.CurrentStockTake.TotalDifferenceValue = _viewModel.CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
                _viewModel.SyncUsedProductsDimState()
                _viewModel.NotifyDetailsCountStats()
            End If
        End Sub

        Private Sub StockTakeItemRow_AmountChanged(sender As Object, e As EventArgs)
            If _viewModel IsNot Nothing AndAlso _viewModel.CurrentStockTake IsNot Nothing Then
                _viewModel.CurrentStockTake.TotalDifferenceValue = _viewModel.CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
                _viewModel.NotifyDetailsCountStats()
            End If
        End Sub

        Private Sub StockTakeItemRow_RequestNavigateRow(sender As Object, e As StockTakeRowNavEventArgs)
            Dim rowCtrl = TryCast(sender, StockTakeItemRowControl)
            If rowCtrl Is Nothing OrElse DetailsItemsControl Is Nothing OrElse e Is Nothing Then Return
            Dim detail = TryCast(rowCtrl.DataContext, StockTakeDetails)
            If detail Is Nothing Then Return

            Dim currentIndex = DetailsItemsControl.Items.IndexOf(detail)
            If currentIndex < 0 Then Return

            Dim targetIndex = currentIndex + e.Direction
            If targetIndex < 0 OrElse targetIndex >= DetailsItemsControl.Items.Count Then Return

            FocusRowAt(targetIndex, e.Target)
        End Sub

        Private Sub FocusFirstUncountedRow()
            If DetailsItemsControl Is Nothing OrElse DetailsItemsControl.Items.Count = 0 Then Return
            Dim targetIdx As Integer = 0
            For i As Integer = 0 To DetailsItemsControl.Items.Count - 1
                Dim det = TryCast(DetailsItemsControl.Items(i), StockTakeDetails)
                If det IsNot Nothing AndAlso Not det.IsCounted Then
                    targetIdx = i
                    Exit For
                End If
            Next
            FocusRowAt(targetIdx, StockTakeRowFocusTarget.ActualQty)
        End Sub

        Private Sub FocusRowAt(index As Integer, target As StockTakeRowFocusTarget)
            Dispatcher.BeginInvoke(New Action(Sub()
                If DetailsItemsControl Is Nothing OrElse index < 0 OrElse index >= DetailsItemsControl.Items.Count Then Return
                Dim container = DetailsItemsControl.ItemContainerGenerator.ContainerFromIndex(index)
                If container Is Nothing Then
                    DetailsItemsControl.UpdateLayout()
                    container = DetailsItemsControl.ItemContainerGenerator.ContainerFromIndex(index)
                End If
                If container IsNot Nothing Then
                    Dim targetCtrl = FindVisualChild(Of StockTakeItemRowControl)(container)
                    If targetCtrl IsNot Nothing Then
                        targetCtrl.BringIntoView()
                        Select Case target
                            Case StockTakeRowFocusTarget.ProductCode
                                targetCtrl.FocusBarcode()
                            Case StockTakeRowFocusTarget.CostPrice
                                targetCtrl.FocusCostPrice()
                            Case Else
                                targetCtrl.FocusActualQty()
                        End Select
                    End If
                End If
            End Sub), DispatcherPriority.Background)
        End Sub

        Private Sub FocusLastRowBarcode()
            Dispatcher.BeginInvoke(New Action(Sub()
                If DetailsItemsControl IsNot Nothing AndAlso DetailsItemsControl.Items.Count > 0 Then
                    Dim lastIndex = DetailsItemsControl.Items.Count - 1
                    Dim container = DetailsItemsControl.ItemContainerGenerator.ContainerFromIndex(lastIndex)
                    If container IsNot Nothing Then
                        Dim rowCtrl = FindVisualChild(Of StockTakeItemRowControl)(container)
                        If rowCtrl IsNot Nothing Then
                            rowCtrl.FocusBarcode()
                        End If
                    End If
                End If
            End Sub), DispatcherPriority.Background)
        End Sub

        Private Sub ShowSnackbar(message As String)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, Nothing, "StockTakePage")
        End Sub

        Private Sub OnSnackbarTimerTick(sender As Object, e As EventArgs)
            _snackbarTimer.Stop()
            Snackbar.Visibility = Visibility.Collapsed
        End Sub

        Private Function FindVisualParent(Of T As DependencyObject)(child As DependencyObject) As T
            Dim current = child
            While current IsNot Nothing
                If TypeOf current Is T Then Return DirectCast(current, T)
                current = System.Windows.Media.VisualTreeHelper.GetParent(current)
            End While
            Return Nothing
        End Function

        Private Function FindVisualChild(Of T As DependencyObject)(parent As DependencyObject) As T
            If parent Is Nothing Then Return Nothing
            For i As Integer = 0 To System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent) - 1
                Dim child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i)
                If child IsNot Nothing AndAlso TypeOf child Is T Then
                    Return DirectCast(child, T)
                Else
                    Dim childOfChild As T = FindVisualChild(Of T)(child)
                    If childOfChild IsNot Nothing Then Return childOfChild
                End If
            Next
            Return Nothing
        End Function

    End Class
End Namespace
