Imports System.Windows
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports Vegtablity.Helpers
Imports Vegtablity.Services

Namespace Views
    Public Class DashboardWindow
        Inherits Window

        Private _globalSnackbarTimer As System.Windows.Threading.DispatcherTimer

        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf OnLoaded
            AddHandler Me.Closed, AddressOf OnWindowClosed
        End Sub

        Private Sub OnLoaded(sender As Object, e As RoutedEventArgs)
            Dim vm = TryCast(Me.DataContext, ViewModels.DashboardViewModel)
            If vm IsNot Nothing Then
                AddHandler vm.PropertyChanged, AddressOf OnViewModelPropertyChanged
            End If
            RemoveHandler SnackbarService.SnackbarRequested, AddressOf ShowGlobalSnackbar
            AddHandler SnackbarService.SnackbarRequested, AddressOf ShowGlobalSnackbar
            RemoveHandler Errors.SnapMessageService.SnapRequested, AddressOf OnSnapMessageRequested
            AddHandler Errors.SnapMessageService.SnapRequested, AddressOf OnSnapMessageRequested
            Services.LicenseMonitorService.Instance.FlushPendingExpiryWarning()
            CheckUpdatesAsync()
        End Sub

        Private Sub OnWindowClosed(sender As Object, e As EventArgs)
            RemoveHandler SnackbarService.SnackbarRequested, AddressOf ShowGlobalSnackbar
            RemoveHandler Errors.SnapMessageService.SnapRequested, AddressOf OnSnapMessageRequested
        End Sub

        Private Async Sub CheckUpdatesAsync()
            Try
                Dim updateService As New AutoUpdateService()
                Dim updateInfo = Await updateService.CheckForUpdateAsync()
                If updateInfo IsNot Nothing AndAlso updateInfo.HasUpdate Then
                    Dim dialog As New UpdateAvailableDialog(updateInfo, updateService)
                    dialog.Owner = Me
                    dialog.ShowDialog()
                End If
            Catch ex As Exception
                System.Diagnostics.Debug.WriteLine("Dashboard update check error: " & ex.Message)
            End Try
        End Sub

        Private Sub OnViewModelPropertyChanged(sender As Object, e As System.ComponentModel.PropertyChangedEventArgs)
            If e.PropertyName = "IsSidebarExpanded" Then
                Dim vm = TryCast(Me.DataContext, ViewModels.DashboardViewModel)
                If vm IsNot Nothing Then
                    If vm.IsSidebarExpanded Then
                        Dim sb = TryCast(Me.Resources("ExpandSidebar"), System.Windows.Media.Animation.Storyboard)
                        If sb IsNot Nothing Then sb.Begin(Me)
                    Else
                        vm.ExpandedParentItem = Nothing
                        Dim sb = TryCast(Me.Resources("CollapseSidebar"), System.Windows.Media.Animation.Storyboard)
                        If sb IsNot Nothing Then sb.Begin(Me)
                    End If
                End If
            ElseIf e.PropertyName = "CurrentPage" AndAlso Not _isInternalStackNav Then
                _backStack.Clear()
            ElseIf e.PropertyName = "ExpandedParentItem" Then
                Dim vm = TryCast(Me.DataContext, ViewModels.DashboardViewModel)
                If vm IsNot Nothing AndAlso vm.ExpandedParentItem IsNot Nothing Then
                    PlaySubMenuEntranceAnimation()
                End If
            End If
        End Sub

        Private Sub PlaySubMenuEntranceAnimation()
            If FloatingSubMenuCard Is Nothing OrElse FloatingSubMenuTranslate Is Nothing Then Return
            Dim dur As New Duration(TimeSpan.FromMilliseconds(200))
            Dim ease As New CubicEase() With {.EasingMode = EasingMode.EaseOut}
            If ease.CanFreeze Then ease.Freeze()

            FloatingSubMenuCard.BeginAnimation(UIElement.OpacityProperty, New DoubleAnimation(0, 1, dur) With {.EasingFunction = ease})
            FloatingSubMenuTranslate.BeginAnimation(TranslateTransform.XProperty, New DoubleAnimation(-22, 0, dur) With {.EasingFunction = ease})
        End Sub

        Private Sub SubMenuBackdrop_MouseDown(sender As Object, e As MouseButtonEventArgs)
            e.Handled = True
            Dim vm = TryCast(Me.DataContext, ViewModels.DashboardViewModel)
            If vm IsNot Nothing Then
                vm.ExpandedParentItem = Nothing
            End If
        End Sub

        ''' <summary>Navigation stack for back-button support</summary>
        Private ReadOnly _backStack As New Stack(Of System.Windows.Controls.UserControl)()
        Private _isInternalStackNav As Boolean = False

        ''' <summary>Allows child pages to push a new page into the content area</summary>
        ''' <param name="page">Page to navigate to</param>
        ''' <param name="keepCurrentInStack">If True, current page is pushed onto the back stack</param>
        Public Sub NavigateTo(page As System.Windows.Controls.UserControl,
                              Optional keepCurrentInStack As Boolean = False)
            Dim vm = TryCast(Me.DataContext, ViewModels.DashboardViewModel)
            If vm IsNot Nothing Then
                _isInternalStackNav = True
                Try
                    If keepCurrentInStack AndAlso vm.CurrentPage IsNot Nothing Then
                        _backStack.Push(vm.CurrentPage)
                    End If
                    vm.CurrentPage = page
                    vm.IsHomePage = False
                Finally
                    _isInternalStackNav = False
                End Try
            End If
        End Sub

        ''' <summary>Navigate back to the previous page in the stack</summary>
        Public Sub GoBack()
            Dim vm = TryCast(Me.DataContext, ViewModels.DashboardViewModel)
            If vm IsNot Nothing AndAlso _backStack.Count > 0 Then
                _isInternalStackNav = True
                Try
                    vm.CurrentPage = _backStack.Pop()
                    vm.IsHomePage = False
                Finally
                    _isInternalStackNav = False
                End Try
            End If
        End Sub

        ''' <summary>Returns True if back navigation is possible</summary>
        Public ReadOnly Property CanGoBack As Boolean
            Get
                Return _backStack.Count > 0
            End Get
        End Property

        ''' <summary>Returns the top page on the back stack without removing it</summary>
        Public ReadOnly Property PeekBackPage As System.Windows.Controls.UserControl
            Get
                Return If(_backStack.Count > 0, _backStack.Peek(), Nothing)
            End Get
        End Property

        Private Sub Window_MouseDown(sender As Object, e As MouseButtonEventArgs) Handles Me.MouseDown
            If e.ChangedButton = MouseButton.Left Then
                Me.DragMove()
            End If
        End Sub

        Private Sub MinimizeBtn_Click(sender As Object, e As RoutedEventArgs)
            Me.WindowState = WindowState.Minimized
        End Sub

        Private Sub MaximizeBtn_Click(sender As Object, e As RoutedEventArgs)
            If Me.WindowState = WindowState.Maximized Then
                Me.WindowState = WindowState.Normal
            Else
                Me.WindowState = WindowState.Maximized
            End If
        End Sub

        Private Sub CloseBtn_Click(sender As Object, e As RoutedEventArgs)
            Application.Current.Shutdown()
        End Sub

        ' ══════════════════════════════════════════════════
        '  Stats Cards Toggle (إخفاء / إظهار الإحصائيات)
        ' ══════════════════════════════════════════════════
        Private _statsVisible As Boolean = False

        Private Sub ToggleStatsBtn_Click(sender As Object, e As RoutedEventArgs)
            If _statsVisible Then
                ' Collapse
                Dim sb = TryCast(Me.Resources("CollapseStats"), System.Windows.Media.Animation.Storyboard)
                If sb IsNot Nothing Then sb.Begin(Me)
            Else
                ' Expand
                StatsPanel.Visibility = Visibility.Visible
                Dim sb = TryCast(Me.Resources("ExpandStats"), System.Windows.Media.Animation.Storyboard)
                If sb IsNot Nothing Then sb.Begin(Me)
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
            Dim lbl = TryCast(ToggleStatsBtn.Template.FindName("StatsBtnLabel", ToggleStatsBtn), System.Windows.Controls.TextBlock)
            If lbl IsNot Nothing Then
                lbl.Text = If(_statsVisible, "إخفاء الإحصائيات", "إظهار الإحصائيات")
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  Global SnapMessage / Snackbar Overlay
        ' ══════════════════════════════════════════════════

        Public Sub OnSnapMessageRequested(payload As Errors.UnifiedErrorPayload)
            If GlobalSnapHost Is Nothing OrElse payload Is Nothing Then Return
            GlobalSnapHost.ShowPayload(payload)
        End Sub

        Public Sub ShowGlobalSnackbar(message As String, severity As SnackbarSeverity)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, severity = SnackbarSeverity.[Error], "DashboardWindow")
        End Sub

        Private Sub HideGlobalSnackbar()
            If GlobalSnackbarBorder Is Nothing Then Return
            Dim dur As New Duration(TimeSpan.FromMilliseconds(180))
            Dim fadeOut As New DoubleAnimation(0, dur)
            AddHandler fadeOut.Completed, Sub(s, e)
                                              If GlobalSnackbarBorder.Opacity <= 0.05 Then
                                                  GlobalSnackbarBorder.Visibility = Visibility.Collapsed
                                              End If
                                          End Sub
            GlobalSnackbarBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut)
        End Sub

        Private Sub BtnCloseGlobalSnackbar_Click(sender As Object, e As RoutedEventArgs)
            If _globalSnackbarTimer IsNot Nothing Then _globalSnackbarTimer.Stop()
            HideGlobalSnackbar()
        End Sub

    End Class
End Namespace
