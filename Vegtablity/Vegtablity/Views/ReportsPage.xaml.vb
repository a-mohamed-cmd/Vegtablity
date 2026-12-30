Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports System.Linq
Imports Vegtablity.Helpers
Imports Vegtablity.ViewModels
Imports Vegtablity.Models

Namespace Views
    Partial Public Class ReportsPage
        Inherits UserControl

        Private _isSidebarCollapsed As Boolean = False

        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf ReportsPage_Loaded
        End Sub

        Private Sub ReportsPage_Loaded(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm IsNot Nothing Then
                vm.RefreshTempOrderVisibility()
                vm.RefreshReportPermissions()
                RemoveHandler vm.ReportLoaded, AddressOf OnReportLoaded
                AddHandler vm.ReportLoaded, AddressOf OnReportLoaded
                RemoveHandler vm.ColumnsChanged, AddressOf OnColumnsChanged
                AddHandler vm.ColumnsChanged, AddressOf OnColumnsChanged
            End If
            SyncDropdownSelectionsFromViewModel()
            RebuildTableHeaders()
        End Sub

        Private Sub OnColumnsChanged(sender As Object, e As EventArgs)
            RebuildTableHeaders()
        End Sub

        Private Sub OnReportLoaded(sender As Object, e As EventArgs)
            SyncDropdownSelectionsFromViewModel()
            RebuildTableHeaders()
            If ReportScrollViewer IsNot Nothing Then
                ReportScrollViewer.ScrollToTop()
            End If
            If JournalDebtAgingView IsNot Nothing Then
                JournalDebtAgingView.ScrollToTop()
            End If
        End Sub

        ' =======================================================
        ' Dynamic Proportional Table Header Builder (Matches ReportRowControl)
        ' =======================================================
        Private Sub RebuildTableHeaders()
            If ReportHeadersGrid Is Nothing Then Return
            ReportHeadersGrid.Children.Clear()
            ReportHeadersGrid.ColumnDefinitions.Clear()

            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm Is Nothing OrElse vm.CurrentReportHeaders Is Nothing Then Return

            ' Column 0: Sequence Number (#) - Fixed 48px matching ReportRowControl
            ReportHeadersGrid.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(48, GridUnitType.Pixel)})
            Dim seqHeader As New TextBlock() With {
                .Text = "#",
                .FontSize = 12,
                .FontWeight = FontWeights.Bold,
                .Foreground = New SolidColorBrush(CType(ColorConverter.ConvertFromString("#64748B"), Color)),
                .HorizontalAlignment = HorizontalAlignment.Center,
                .VerticalAlignment = VerticalAlignment.Center
            }
            Grid.SetColumn(seqHeader, 0)
            ReportHeadersGrid.Children.Add(seqHeader)

            For i As Integer = 0 To vm.CurrentReportHeaders.Count - 1
                Dim h = vm.CurrentReportHeaders(i)
                Dim colIdx As Integer = i + 1
                Dim weight As Double = If(h.WidthWeight > 0, h.WidthWeight, 1.0)
                ReportHeadersGrid.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(weight, GridUnitType.Star)})

                Dim fgHex As String = If(h.IsHighlight AndAlso Not String.IsNullOrEmpty(h.AccentColor), h.AccentColor, "#334155")
                Dim fgBrush As New SolidColorBrush(CType(ColorConverter.ConvertFromString(fgHex), Color))

                Dim tb As New TextBlock() With {
                    .Text = h.Title,
                    .FontSize = 12.5,
                    .FontWeight = FontWeights.Bold,
                    .Foreground = fgBrush,
                    .Margin = New Thickness(6, 0, 6, 0),
                    .VerticalAlignment = VerticalAlignment.Center,
                    .TextTrimming = TextTrimming.CharacterEllipsis
                }
                Grid.SetColumn(tb, colIdx)
                ReportHeadersGrid.Children.Add(tb)
            Next
        End Sub

        ' =======================================================
        ' Collapsible Sidebar with Smooth Animation
        ' =======================================================
        Private Sub BtnToggleSidebar_Click(sender As Object, e As RoutedEventArgs)
            _isSidebarCollapsed = Not _isSidebarCollapsed
            Dim duration As New Duration(TimeSpan.FromMilliseconds(260))
            Dim ease As New CubicEase() With {.EasingMode = EasingMode.EaseInOut}

            If _isSidebarCollapsed Then
                Dim widthAnim As New DoubleAnimation(235, 0, duration) With {.EasingFunction = ease}
                Dim opacityAnim As New DoubleAnimation(1, 0, duration) With {.EasingFunction = ease}
                AddHandler widthAnim.Completed, Sub(s, args)
                                                    SidebarBorder.Visibility = Visibility.Collapsed
                                                End Sub
                SidebarBorder.BeginAnimation(FrameworkElement.MaxWidthProperty, widthAnim)
                SidebarBorder.BeginAnimation(UIElement.OpacityProperty, opacityAnim)
                SidebarBorder.Margin = New Thickness(0)
                If TxtToggleLabel IsNot Nothing Then TxtToggleLabel.Text = "إظهار التقارير"
                If TxtToggleIcon IsNot Nothing Then TxtToggleIcon.Text = "☰"
            Else
                SidebarBorder.Visibility = Visibility.Visible
                SidebarBorder.Margin = New Thickness(0, 0, 10, 0)
                Dim widthAnim As New DoubleAnimation(0, 235, duration) With {.EasingFunction = ease}
                Dim opacityAnim As New DoubleAnimation(0, 1, duration) With {.EasingFunction = ease}
                SidebarBorder.BeginAnimation(FrameworkElement.MaxWidthProperty, widthAnim)
                SidebarBorder.BeginAnimation(UIElement.OpacityProperty, opacityAnim)
                If TxtToggleLabel IsNot Nothing Then TxtToggleLabel.Text = "طي القائمة"
                If TxtToggleIcon IsNot Nothing Then TxtToggleIcon.Text = "❯"
            End If
        End Sub

        ' =======================================================
        ' SearchableDropdown Synchronization & Event Handlers
        ' =======================================================
        Private Sub SyncDropdownSelectionsFromViewModel()
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm Is Nothing Then Return

            Dim selectedPartner = vm.Partners.FirstOrDefault(Function(p) p.PartnerID = vm.SelectedPartnerID)
            If PartnerFilterDropdown IsNot Nothing Then
                PartnerFilterDropdown.SelectedItem = selectedPartner
            End If

            Dim selectedWarehouse = vm.Warehouses.FirstOrDefault(Function(w) w.WarehouseID = vm.SelectedWarehouseID)
            If WarehouseFilterDropdown IsNot Nothing Then
                WarehouseFilterDropdown.SelectedItem = selectedWarehouse
            End If

            Dim selectedToWarehouse = vm.ToWarehouses.FirstOrDefault(Function(w) w.WarehouseID = vm.SelectedToWarehouseID)
            If ToWarehouseFilterDropdown IsNot Nothing Then
                ToWarehouseFilterDropdown.SelectedItem = selectedToWarehouse
            End If

            Dim selectedProduct = vm.Products.FirstOrDefault(Function(p) p.ProductID = vm.SelectedProductID)
            If ProductFilterDropdown IsNot Nothing Then
                ProductFilterDropdown.SelectedItem = selectedProduct
            End If
        End Sub

        Private Sub PartnerDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm IsNot Nothing Then
                vm.ApplyPartnerFilter(searchText)
            End If
        End Sub

        Private Sub PartnerDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            Dim partner = TryCast(selectedItem, Partner)
            If vm IsNot Nothing AndAlso partner IsNot Nothing Then
                vm.SelectedPartnerID = partner.PartnerID
                vm.ApplyPartnerFilter("")
                If PartnerFilterDropdown IsNot Nothing Then PartnerFilterDropdown.SelectedItem = partner
                vm.LoadReportCommand.Execute(Nothing)
            End If
        End Sub

        Private Sub WarehouseDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm IsNot Nothing Then
                vm.ApplyWarehouseFilter(searchText)
            End If
        End Sub

        Private Sub WarehouseDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            Dim wh = TryCast(selectedItem, Warehouse)
            If vm IsNot Nothing AndAlso wh IsNot Nothing Then
                vm.SelectedWarehouseID = wh.WarehouseID
                vm.ApplyWarehouseFilter("")
                If WarehouseFilterDropdown IsNot Nothing Then WarehouseFilterDropdown.SelectedItem = wh
                vm.LoadReportCommand.Execute(Nothing)
            End If
        End Sub

        Private Sub ToWarehouseDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm IsNot Nothing Then
                vm.ApplyToWarehouseFilter(searchText)
            End If
        End Sub

        Private Sub ToWarehouseDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            Dim wh = TryCast(selectedItem, Warehouse)
            If vm IsNot Nothing AndAlso wh IsNot Nothing Then
                vm.SelectedToWarehouseID = wh.WarehouseID
                vm.ApplyToWarehouseFilter("")
                If ToWarehouseFilterDropdown IsNot Nothing Then ToWarehouseFilterDropdown.SelectedItem = wh
                vm.LoadReportCommand.Execute(Nothing)
            End If
        End Sub

        Private Sub ProductDropdown_SearchChanged(sender As Object, searchText As String)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm IsNot Nothing Then
                vm.ApplyProductFilter(searchText)
            End If
        End Sub

        Private Sub ProductDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            Dim prod = TryCast(selectedItem, Product)
            If vm IsNot Nothing AndAlso prod IsNot Nothing Then
                vm.SelectedProductID = prod.ProductID
                vm.ApplyProductFilter("")
                If ProductFilterDropdown IsNot Nothing Then ProductFilterDropdown.SelectedItem = prod
                vm.LoadReportCommand.Execute(Nothing)
            End If
        End Sub

        ' ===================================================
        ' Export Logic (CSV & PDF) using Custom UserControl Rows & Summary Bar
        ' ===================================================
        Private Sub BtnExportCsv_Click(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm Is Nothing OrElse Not vm.CanShowExportButtons Then
                Helpers.SnackbarService.ShowWarning("ليس لديك صلاحية طباعة أو تصدير هذا التقرير.")
                Return
            End If
            If vm.IsJournalDebtAgingTabSelected Then
                vm.JournalDebtAgingVM.ExportToExcel(vm.CurrentReportTitle, vm.SummaryMetrics)
                Return
            End If
            ReportExporter.ExportReportRowsToCsv(vm.CurrentReportTitle, vm.CurrentReportHeaders, vm.AllFilteredRowsForExport, vm.SummaryMetrics)
        End Sub

        Private Sub BtnExportPdf_Click(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, ReportsViewModel)
            If vm Is Nothing OrElse Not vm.CanShowExportButtons Then
                Helpers.SnackbarService.ShowWarning("ليس لديك صلاحية طباعة أو تصدير هذا التقرير.")
                Return
            End If
            If vm.IsJournalDebtAgingTabSelected Then
                vm.JournalDebtAgingVM.ExportToPdf(vm.CurrentReportTitle, vm.SummaryMetrics)
                Return
            End If
            ReportExporter.ExportReportRowsToPdf(vm.CurrentReportTitle, vm.CurrentReportHeaders, vm.AllFilteredRowsForExport, vm.SummaryMetrics)
        End Sub

    End Class
End Namespace
