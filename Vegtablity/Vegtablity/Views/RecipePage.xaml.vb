Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media.Animation
Imports Vegtablity.ViewModels
Imports Vegtablity.Models
Imports Vegtablity.Controls

Namespace Views
    Public Class RecipePage
        Inherits UserControl

        Private _isSidebarVisible As Boolean = True

        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf Page_Loaded
        End Sub

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler Me.Loaded, AddressOf Page_Loaded
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm Is Nothing Then Return
            AddHandler vm.RecipeLoaded, AddressOf OnRecipeLoaded
            AddHandler vm.RequestSnackbar, AddressOf ShowSnackbar

            If RecipesListView IsNot Nothing Then
                AddHandler RecipesListView.MouseLeftButtonUp, AddressOf RecipesListView_MouseLeftButtonUp
            End If

            If vm.SelectedTargetProduct IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(vm.SelectedTargetProduct.ProductName) Then
                Dispatcher.BeginInvoke(New Action(Sub()
                    ProductTargetDropdown.SetDisplayText(vm.SelectedTargetProduct.ProductName)
                End Sub), System.Windows.Threading.DispatcherPriority.Loaded)
            End If

            If vm.SelectedWarehouseID.HasValue AndAlso vm.Warehouses IsNot Nothing Then
                Dim wh = vm.Warehouses.FirstOrDefault(Function(w) w.WarehouseID = vm.SelectedWarehouseID.Value)
                If wh IsNot Nothing Then
                    Dispatcher.BeginInvoke(New Action(Sub()
                        WarehouseDropdown.SetDisplayText(wh.WarehouseName)
                    End Sub), System.Windows.Threading.DispatcherPriority.Loaded)
                End If
            End If
        End Sub

        Private Sub RecipesListView_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm Is Nothing OrElse RecipesListView Is Nothing Then Return
            If FindVisualParent(Of Button)(TryCast(e.OriginalSource, DependencyObject)) IsNot Nothing Then Return
            Dim selected = TryCast(RecipesListView.SelectedItem, Recipe)
            vm.ForceLoadRecipe(selected)
        End Sub

        Private Sub ShowSnackbar(message As String)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, Nothing, "RecipePage")
        End Sub

        ''' <summary>Sync SearchableDropdown text when a recipe is loaded from sidebar</summary>
        Private Sub OnRecipeLoaded(sender As Object, e As (productID As Integer, productName As String))
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            Dispatcher.BeginInvoke(New Action(Sub()
                ProductTargetDropdown.CloseDropdown()
                Dim currentProd = TryCast(ProductTargetDropdown.SelectedItem, Models.Product)
                If currentProd IsNot Nothing AndAlso currentProd.ProductID <> e.productID Then
                    ProductTargetDropdown.SelectedItem = Nothing
                End If
                ProductTargetDropdown.SetDisplayText(If(e.productName, String.Empty))

                If vm IsNot Nothing AndAlso vm.SelectedWarehouseID.HasValue AndAlso vm.Warehouses IsNot Nothing Then
                    Dim wh = vm.Warehouses.FirstOrDefault(Function(w) w.WarehouseID = vm.SelectedWarehouseID.Value)
                    If wh IsNot Nothing Then
                        WarehouseDropdown.SetDisplayText(wh.WarehouseName)
                    End If
                End If
            End Sub), System.Windows.Threading.DispatcherPriority.Loaded)
        End Sub

        ' ── ☰ Hamburger & ⛶ Focus Table Toggle ───────────────────────────────
        Private Sub BtnToggleSidebar_Click(sender As Object, e As RoutedEventArgs)
            SetSidebarVisible(Not _isSidebarVisible)
        End Sub

        Private Sub BtnToggleTableFocus_Click(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm Is Nothing Then Return
            Dim enterFocusMode = _isSidebarVisible OrElse vm.IsHeaderCardExpanded
            If enterFocusMode Then
                SetSidebarVisible(False)
                vm.IsHeaderCardExpanded = False
                If BtnToggleTableFocus IsNot Nothing Then
                    BtnToggleTableFocus.Content = "🗗"
                    BtnToggleTableFocus.Tag = "إرجاع عرض السجل وبيانات الوصفة"
                End If
            Else
                SetSidebarVisible(True)
                vm.IsHeaderCardExpanded = True
                If BtnToggleTableFocus IsNot Nothing Then
                    BtnToggleTableFocus.Content = "⛶"
                    BtnToggleTableFocus.Tag = "توسيع مساحة جدول المكونات (إخفاء السجل والرأس)"
                End If
            End If
        End Sub

        Private Sub SetSidebarVisible(visible As Boolean)
            If _isSidebarVisible = visible Then Return
            _isSidebarVisible = visible

            Dim targetWidth As Double = If(_isSidebarVisible, 320, 0)
            Dim targetMargin As Thickness = If(_isSidebarVisible, New Thickness(0, 0, 10, 0), New Thickness(0))
            SidebarBorder.Margin = targetMargin

            Dim widthAnim As New DoubleAnimation() With {
                .To = targetWidth,
                .Duration = New Duration(TimeSpan.FromMilliseconds(260)),
                .EasingFunction = New CubicEase() With {.EasingMode = If(_isSidebarVisible, EasingMode.EaseOut, EasingMode.EaseIn)}
            }
            SidebarBorder.BeginAnimation(Border.MaxWidthProperty, widthAnim)

            Dim opacityAnim As New DoubleAnimation() With {
                .To = If(_isSidebarVisible, 1.0, 0.0),
                .Duration = New Duration(TimeSpan.FromMilliseconds(220)),
                .EasingFunction = New CubicEase() With {.EasingMode = EasingMode.EaseInOut}
            }
            SidebarBorder.BeginAnimation(UIElement.OpacityProperty, opacityAnim)

            BtnToggleSidebar.ToolTip = If(_isSidebarVisible, "إخفاء قائمة الوصفات", "إظهار قائمة الوصفات")
        End Sub

        ' ── SearchableDropdown: Target Product search & selection ─────────────
        Private Sub ProductTargetDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm IsNot Nothing Then
                vm.ApplyManufacturedFilter(e)
                ProductTargetDropdown.OpenDropdown()
            End If
        End Sub

        Private Sub ProductTargetDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Product)
            If selected Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm IsNot Nothing Then
                vm.SelectedTargetProduct = selected
            End If
        End Sub

        Private Sub ProductTargetDropdown_MoveNext(sender As Object, e As EventArgs)
            WarehouseDropdown.FocusSearchBox()
        End Sub

        Private Sub WarehouseDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm IsNot Nothing Then
                vm.ApplyWarehouseFilter(e)
            End If
        End Sub

        Private Sub WarehouseDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Models.Warehouse)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm IsNot Nothing Then
                vm.SelectedWarehouseID = If(selected IsNot Nothing, selected.WarehouseID, CType(Nothing, Integer?))
            End If
        End Sub

        Private Sub WarehouseDropdown_MoveNext(sender As Object, e As EventArgs)
            YieldQtyBox.Focus()
        End Sub

        ' ── Add Row & Focus Handlers ──────────────────────────────────────────
        Private Sub AddRowButton_Click(sender As Object, e As RoutedEventArgs)
            FocusLastRowBarcode()
        End Sub

        Private Sub FocusLastRowBarcode()
            Dispatcher.BeginInvoke(New Action(Sub()
                If DetailsItemsControl IsNot Nothing AndAlso DetailsItemsControl.Items.Count > 0 Then
                    Dim lastIndex = DetailsItemsControl.Items.Count - 1
                    Dim container = DetailsItemsControl.ItemContainerGenerator.ContainerFromIndex(lastIndex)
                    If container IsNot Nothing Then
                        Dim rowCtrl = FindVisualChild(Of Controls.RecipeItemRowControl)(container)
                        If rowCtrl IsNot Nothing Then
                            rowCtrl.FocusBarcode()
                        End If
                    End If
                End If
            End Sub), System.Windows.Threading.DispatcherPriority.Background)
        End Sub

        ' ══════════════════════════════════════════════════════
        '  RecipeItemRowControl Event Handlers
        ' ══════════════════════════════════════════════════════

        Private Sub RecipeItemRow_RequestAddNewRow(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm IsNot Nothing AndAlso vm.AddIngredientCommand.CanExecute(Nothing) Then
                vm.AddIngredientCommand.Execute(Nothing)
                FocusLastRowBarcode()
            End If
        End Sub

        Private Sub RecipeItemRow_RequestDeleteRow(sender As Object, e As EventArgs)
            Dim rowCtrl = TryCast(sender, Controls.RecipeItemRowControl)
            If rowCtrl Is Nothing Then Return
            Dim detail = TryCast(rowCtrl.DataContext, Models.RecipeDetail)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm IsNot Nothing AndAlso detail IsNot Nothing Then
                vm.RemoveIngredientCommand.Execute(detail)
            End If
        End Sub

        Private Sub RecipeItemRow_AmountChanged(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, RecipeViewModel)
            If vm IsNot Nothing Then
                vm.CalculateTotalCost()
            End If
        End Sub

        ' ── Visual Tree helpers ───────────────────────────────────────────────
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
                    If childOfChild IsNot Nothing Then
                        Return childOfChild
                    End If
                End If
            Next
            Return Nothing
        End Function

    End Class
End Namespace
