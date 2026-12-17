Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Threading
Imports System.Windows.Media.Animation
Imports Vegtablity.ViewModels
Imports Vegtablity.Models
Imports Vegtablity.Controls

Namespace Views
    Public Class WastagePage
        Inherits UserControl

        Private _isSidebarVisible As Boolean = True
        Private _isFilterVisible As Boolean = True

        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf Page_Loaded
        End Sub

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler Me.Loaded, AddressOf Page_Loaded
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm IsNot Nothing Then
                RemoveHandler vm.RequestSnackbar, AddressOf ShowSnackbar
                AddHandler vm.RequestSnackbar, AddressOf ShowSnackbar
                RemoveHandler vm.WastageLoaded, AddressOf OnWastageLoaded
                AddHandler vm.WastageLoaded, AddressOf OnWastageLoaded
                RemoveHandler vm.HistoryFilterCleared, AddressOf SyncStatusFilterDropdown
                AddHandler vm.HistoryFilterCleared, AddressOf SyncStatusFilterDropdown
            End If
            SyncWarehouseDropdown()
            SyncStatusFilterDropdown()
        End Sub

        Private Sub SyncStatusFilterDropdown()
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm Is Nothing OrElse StatusFilterDropdown Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                Dim opt = vm.GetCurrentStatusFilterOption()
                If opt IsNot Nothing Then
                    StatusFilterDropdown.SelectedItem = opt
                End If
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Sub StatusFilterDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm IsNot Nothing Then vm.ApplyStatusFilterSearch(searchText)
        End Sub

        Private Sub StatusFilterDropdown_ItemSelected(sender As Object, item As Object)
            Dim opt = TryCast(item, WastageStatusFilterOption)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm Is Nothing Then Return
            vm.HistoryStatusFilter = If(opt IsNot Nothing, opt.Value, 0)
        End Sub

        Private Sub OnWastageLoaded()
            SyncWarehouseDropdown()
        End Sub

        Private Sub SyncWarehouseDropdown()
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm Is Nothing OrElse vm.CurrentWastage Is Nothing Then
                WarehouseDropdown.ClearSelection()
                Return
            End If

            Dispatcher.BeginInvoke(New Action(Sub()
                Dim wh = vm.Warehouses.FirstOrDefault(Function(w) w.WarehouseID = vm.CurrentWastage.WarehouseID)
                If wh IsNot Nothing Then
                    WarehouseDropdown.SelectedItem = wh
                Else
                    WarehouseDropdown.ClearSelection()
                End If
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Sub WarehouseDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm IsNot Nothing Then vm.ApplyWarehouseFilter(searchText)
        End Sub

        Private Sub WarehouseDropdown_ItemSelected(sender As Object, item As Object)
            Dim wh = TryCast(item, Warehouse)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm Is Nothing OrElse vm.CurrentWastage Is Nothing Then Return
            vm.CurrentWastage.WarehouseID = If(wh IsNot Nothing, wh.WarehouseID, 0)
        End Sub

        ' =====================================================
        ' Snackbar Notification
        ' =====================================================
        Private Sub ShowSnackbar(message As String)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, Nothing, "WastagePage")
        End Sub

        ' =====================================================
        ' Sidebar & Filter Toggle with Animations
        ' =====================================================
        Private Sub btnToggleHistory_Click(sender As Object, e As RoutedEventArgs)
            SetHistorySidebarVisible(Not _isSidebarVisible)
        End Sub

        Private Sub btnToggleTableFocus_Click(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm Is Nothing Then Return
            Dim enterFocusMode = _isSidebarVisible OrElse vm.IsHeaderCardExpanded
            If enterFocusMode Then
                SetHistorySidebarVisible(False)
                vm.IsHeaderCardExpanded = False
                If btnToggleTableFocus IsNot Nothing Then
                    btnToggleTableFocus.Content = "🗗"
                    btnToggleTableFocus.Tag = "إرجاع عرض السجل وبيانات المستودع"
                End If
            Else
                SetHistorySidebarVisible(True)
                vm.IsHeaderCardExpanded = True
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
            HistoryCardBorder.Margin = If(_isSidebarVisible, New Thickness(0, 0, 10, 0), New Thickness(0))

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

            btnToggleHistory.ToolTip = If(_isSidebarVisible, "إخفاء سجل التوالف", "إظهار سجل التوالف")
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

        ' =====================================================
        ' Focus Last Row Barcode
        ' =====================================================
        Private Sub FocusLastRowBarcode()
            Dispatcher.BeginInvoke(New Action(Sub()
                If DetailsItemsControl IsNot Nothing AndAlso DetailsItemsControl.Items.Count > 0 Then
                    Dim lastIndex = DetailsItemsControl.Items.Count - 1
                    Dim container = DetailsItemsControl.ItemContainerGenerator.ContainerFromIndex(lastIndex)
                    If container IsNot Nothing Then
                        Dim rowCtrl = FindVisualChild(Of Controls.WastageItemRowControl)(container)
                        If rowCtrl IsNot Nothing Then
                            rowCtrl.FocusBarcode()
                        End If
                    End If
                End If
            End Sub), DispatcherPriority.Background)
        End Sub

        Private Sub BtnAddItem_Click(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm IsNot Nothing Then
                vm.AddItem()
            End If
            FocusLastRowBarcode()
        End Sub

        ' =====================================================
        ' WastageItemRowControl Event Handlers
        ' =====================================================

        Private Sub WastageItemRow_RequestAddNewRow(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm IsNot Nothing Then
                vm.AddItem()
                FocusLastRowBarcode()
            End If
        End Sub

        Private Sub WastageItemRow_RequestDeleteRow(sender As Object, e As EventArgs)
            Dim rowCtrl = TryCast(sender, Controls.WastageItemRowControl)
            If rowCtrl Is Nothing Then Return
            Dim detail = TryCast(rowCtrl.DataContext, Models.WastageDetails)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm IsNot Nothing AndAlso detail IsNot Nothing AndAlso vm.CurrentWastage IsNot Nothing AndAlso vm.CurrentWastage.Details IsNot Nothing Then
                vm.CurrentWastage.Details.Remove(detail)
                vm.CurrentWastage.TotalValue = vm.CurrentWastage.Details.Sum(Function(d) d.TotalCost)
            End If
        End Sub

        Private Sub WastageItemRow_AmountChanged(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, WastageViewModel)
            If vm IsNot Nothing AndAlso vm.CurrentWastage IsNot Nothing AndAlso vm.CurrentWastage.Details IsNot Nothing Then
                vm.CurrentWastage.TotalValue = vm.CurrentWastage.Details.Sum(Function(d) d.TotalCost)
            End If
        End Sub

        ' =====================================================
        ' Visual Tree Helpers
        ' =====================================================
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
