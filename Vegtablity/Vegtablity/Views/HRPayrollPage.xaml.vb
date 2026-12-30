Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class HRPayrollPage
        Inherits UserControl

        Private _isSidePanelCollapsed As Boolean = False

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub HRPayrollPage_DataContextChanged(sender As Object, e As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
            Dim oldVm = TryCast(e.OldValue, HRPayrollViewModel)
            If oldVm IsNot Nothing Then
                RemoveHandler oldVm.RequestSnackbar, AddressOf ShowSnackbar
            End If

            Dim newVm = TryCast(e.NewValue, HRPayrollViewModel)
            If newVm IsNot Nothing Then
                AddHandler newVm.RequestSnackbar, AddressOf ShowSnackbar
            End If
        End Sub

        Private Sub HRPayrollPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            Dim vm = TryCast(Me.DataContext, HRPayrollViewModel)
            If vm IsNot Nothing Then
                RemoveHandler vm.RequestSnackbar, AddressOf ShowSnackbar
                AddHandler vm.RequestSnackbar, AddressOf ShowSnackbar
                vm.CheckRulesPermissions()
                vm.LoadPayrollSettings()
            End If
        End Sub

        Private Sub BtnModifyRules_Click(sender As Object, e As RoutedEventArgs)
            Dim parentWindow = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parentWindow IsNot Nothing Then
                Dim settingsPage As New HRSettingsPage(initialTab:=0)
                parentWindow.NavigateTo(settingsPage, True)
            End If
        End Sub

        Private Sub ToggleSidePanel_Click(sender As Object, e As RoutedEventArgs)
            Dim targetWidth As Double = If(_isSidePanelCollapsed, 250, 0)
            Dim anim As New DoubleAnimation With {
                .To = targetWidth,
                .Duration = TimeSpan.FromSeconds(0.35),
                .EasingFunction = New CubicEase With {.EasingMode = EasingMode.EaseInOut}
            }

            If Not _isSidePanelCollapsed Then
                SidePanelBorder.Margin = New Thickness(0)
            Else
                SidePanelBorder.Margin = New Thickness(0, 0, 10, 0)
            End If

            SidePanelBorder.BeginAnimation(FrameworkElement.WidthProperty, anim)
            _isSidePanelCollapsed = Not _isSidePanelCollapsed
            BtnToggleSidePanel.Content = If(_isSidePanelCollapsed, "▶", "◀")
        End Sub

        Private Sub CommitInputsBeforeBatchAction_Click(sender As Object, e As RoutedEventArgs)
            If PayrollDetailsListBox Is Nothing Then Return
            CommitVisualTreeRowInputs(PayrollDetailsListBox)
        End Sub

        Private Sub CommitVisualTreeRowInputs(parent As DependencyObject)
            If parent Is Nothing Then Return
            Dim count = VisualTreeHelper.GetChildrenCount(parent)
            For i As Integer = 0 To count - 1
                Dim child = VisualTreeHelper.GetChild(parent, i)
                Dim rowCtrl = TryCast(child, Controls.PayrollRowControl)
                If rowCtrl IsNot Nothing Then
                    rowCtrl.CommitActiveInputs()
                Else
                    CommitVisualTreeRowInputs(child)
                End If
            Next
        End Sub

        Private Sub ShowSnackbar(message As String)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, Nothing, "HRPayrollPage")
        End Sub
    End Class
End Namespace
