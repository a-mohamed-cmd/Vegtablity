Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Public Class WarehouseTransferDashboardPage
        Inherits UserControl

        Private _statsVisible As Boolean = False
        Private _isFirstLoad As Boolean = True

        Private ReadOnly Property VM As WarehouseTransferDashboardViewModel
            Get
                Return TryCast(Me.DataContext, WarehouseTransferDashboardViewModel)
            End Get
        End Property

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            If VM Is Nothing Then Return

            RemoveHandler VM.RequestOpenTransfer, AddressOf OnRequestOpenTransfer
            AddHandler VM.RequestOpenTransfer, AddressOf OnRequestOpenTransfer

            RemoveHandler VM.RequestOpenCancelledTransfer, AddressOf OnRequestOpenCancelledTransfer
            AddHandler VM.RequestOpenCancelledTransfer, AddressOf OnRequestOpenCancelledTransfer

            RemoveHandler VM.RequestCopyTransfer, AddressOf OnRequestCopyTransfer
            AddHandler VM.RequestCopyTransfer, AddressOf OnRequestCopyTransfer

            RemoveHandler VM.RequestNewTransfer, AddressOf OnRequestNewTransfer
            AddHandler VM.RequestNewTransfer, AddressOf OnRequestNewTransfer

            RemoveHandler VM.RequestWarehouseSelectionSync, AddressOf OnRequestWarehouseSelectionSync
            AddHandler VM.RequestWarehouseSelectionSync, AddressOf OnRequestWarehouseSelectionSync

            If _isFirstLoad Then
                _isFirstLoad = False
                WarehouseFilterDropdown.SetDisplayText("كل المستودعات")
            Else
                ' تحديث القائمة تلقائياً عند العودة من شاشة إضافة/تعديل التحويل
                VM.LoadTransfers()
            End If
        End Sub

        Private Sub OnRequestWarehouseSelectionSync(warehouseName As String)
            Dispatcher.BeginInvoke(Sub()
                                       WarehouseFilterDropdown.SetDisplayText(warehouseName)
                                   End Sub)
        End Sub

        Private Sub OnRequestOpenTransfer(transferID As Integer)
            Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parent Is Nothing Then Return
            Dim page As New WarehouseTransferPage()
            Dim transferVm = TryCast(page.DataContext, WarehouseTransferViewModel)
            transferVm?.LoadTransferById(transferID)
            parent.NavigateTo(page, keepCurrentInStack:=True)
        End Sub

        Private Sub OnRequestOpenCancelledTransfer(archiveID As Integer?, originalTransferID As Integer)
            Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parent Is Nothing Then Return
            Dim page As New WarehouseTransferPage()
            Dim transferVm = TryCast(page.DataContext, WarehouseTransferViewModel)
            transferVm?.LoadCancelledTransfer(archiveID, originalTransferID)
            parent.NavigateTo(page, keepCurrentInStack:=True)
        End Sub

        Private Sub OnRequestCopyTransfer(transferID As Integer)
            Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parent Is Nothing Then Return
            Dim page As New WarehouseTransferPage()
            Dim transferVm = TryCast(page.DataContext, WarehouseTransferViewModel)
            If transferVm IsNot Nothing Then
                transferVm.LoadTransferById(transferID)
                transferVm.CopyCurrentTransferAsNew()
            End If
            parent.NavigateTo(page, keepCurrentInStack:=True)
        End Sub

        Private Sub OnRequestNewTransfer()
            Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parent Is Nothing Then Return
            parent.NavigateTo(New WarehouseTransferPage(), keepCurrentInStack:=True)
        End Sub

        Private Sub FilterDirection_Click(sender As Object, e As RoutedEventArgs)
            Dim btn = TryCast(sender, Button)
            If btn Is Nothing OrElse VM Is Nothing Then Return

            VM.FilterDirection = CStr(btn.Tag)

            BtnAll.Background = New SolidColorBrush(CType(ColorConverter.ConvertFromString(If(VM.FilterDirection = "All", "#0D9488", "#94A3B8")), Color))
            BtnOutgoing.Background = New SolidColorBrush(CType(ColorConverter.ConvertFromString(If(VM.FilterDirection = "Outgoing", "#EA580C", "#94A3B8")), Color))
            BtnIncoming.Background = New SolidColorBrush(CType(ColorConverter.ConvertFromString(If(VM.FilterDirection = "Incoming", "#059669", "#94A3B8")), Color))
        End Sub

        Private Sub FilterStatus_Click(sender As Object, e As RoutedEventArgs)
            Dim btn = TryCast(sender, Button)
            If btn Is Nothing OrElse VM Is Nothing Then Return

            VM.FilterStatus = If(VM.FilterStatus = CStr(btn.Tag), "All", CStr(btn.Tag))

            BtnStatusPosted.Background = New SolidColorBrush(CType(ColorConverter.ConvertFromString(If(VM.FilterStatus = "Posted", "#10B981", "#94A3B8")), Color))
            BtnStatusDraft.Background = New SolidColorBrush(CType(ColorConverter.ConvertFromString(If(VM.FilterStatus = "Draft", "#F59E0B", "#94A3B8")), Color))
            BtnStatusCancelled.Background = New SolidColorBrush(CType(ColorConverter.ConvertFromString(If(VM.FilterStatus = "Cancelled", "#DC2626", "#94A3B8")), Color))
        End Sub

        Private Sub WarehouseFilterDropdown_SearchChanged(sender As Object, searchText As String)
            If VM Is Nothing Then Return
            If String.IsNullOrWhiteSpace(searchText) AndAlso VM.SelectedWarehouseID <> 0 Then
                VM.SelectedWarehouseID = 0
            End If
            VM.ApplyWarehouseFilter(searchText)
        End Sub

        Private Sub WarehouseFilterDropdown_ItemSelected(sender As Object, item As Object)
            Dim wh = TryCast(item, Warehouse)
            If VM Is Nothing Then Return
            If wh IsNot Nothing Then
                VM.SelectedWarehouseID = wh.WarehouseID
            Else
                VM.SelectedWarehouseID = 0
            End If
        End Sub

        Private Sub ToggleStatsBtn_Click(sender As Object, e As RoutedEventArgs)
            If _statsVisible Then
                Dim sb = TryCast(Me.Resources("CollapseStats"), Storyboard)
                sb?.Begin(Me)
            Else
                StatsPanel.Visibility = Visibility.Visible
                Dim sb = TryCast(Me.Resources("ExpandStats"), Storyboard)
                sb?.Begin(Me)
                _statsVisible = True
                UpdateStatsBtnLabel()
            End If
        End Sub

        Private Sub CollapseStats_Completed(sender As Object, e As EventArgs)
            StatsPanel.Visibility = Visibility.Collapsed
            _statsVisible = False
            UpdateStatsBtnLabel()
        End Sub

        Private Sub UpdateStatsBtnLabel()
            ToggleStatsBtn.ToolTip = If(_statsVisible, "إخفاء ملخص الإحصائيات", "إظهار ملخص الإحصائيات")
        End Sub

        Private Sub DgTransfers_LoadingRow(sender As Object, e As DataGridRowEventArgs)
            e.Row.Opacity = 0
            Dim delay = Math.Min(e.Row.GetIndex() * 22, 300)
            Dim anim As New DoubleAnimation(0, 1, New Duration(TimeSpan.FromMilliseconds(220))) With {
                .BeginTime = TimeSpan.FromMilliseconds(delay)
            }
            e.Row.BeginAnimation(UIElement.OpacityProperty, anim)
        End Sub

        Private Sub DgTransfers_MouseDoubleClick(sender As Object, e As MouseButtonEventArgs)
            If VM IsNot Nothing AndAlso VM.SelectedTransfer IsNot Nothing Then
                If VM.OpenTransferCommand.CanExecute(VM.SelectedTransfer) Then
                    VM.OpenTransferCommand.Execute(VM.SelectedTransfer)
                End If
            End If
        End Sub

        Private Shared Sub ExecuteRowCommand(sender As Object, command As ICommand)
            Dim btn = TryCast(sender, Button)
            If btn IsNot Nothing AndAlso command IsNot Nothing AndAlso command.CanExecute(btn.Tag) Then
                command.Execute(btn.Tag)
            End If
        End Sub

        Private Sub OpenTransferBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.OpenTransferCommand)
        End Sub

        Private Sub CopyTransferBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.CopyTransferCommand)
        End Sub

        Private Sub PostTransferBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.PostTransferCommand)
        End Sub

        Private Sub UnpostTransferBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.UnpostTransferCommand)
        End Sub

        Private Sub PrintTransferBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.PrintTransferCommand)
        End Sub

        Private Sub DeleteTransferBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.DeleteTransferCommand)
        End Sub
    End Class
End Namespace
