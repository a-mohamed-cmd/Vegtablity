Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media.Animation
Imports System.Windows.Threading
Imports Vegtablity.Models.HR
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class HRLeavesPage
        Inherits UserControl

        Private _isSidePanelCollapsed As Boolean = False
        Private ReadOnly _clearDropdownHandler As Action = AddressOf OnRequestClearDropdown
        Private ReadOnly _expandPanelHandler As Action = AddressOf ExpandSidePanel
        Private ReadOnly _syncDropdownsHandler As EventHandler = Sub(s, ev) SyncDropdownDisplayTexts()

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub HRLeavesPage_DataContextChanged(sender As Object, e As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
            Dim oldVm = TryCast(e.OldValue, HRLeavesViewModel)
            If oldVm IsNot Nothing Then
                RemoveHandler oldVm.RequestClearDropdown, _clearDropdownHandler
                RemoveHandler oldVm.RequestExpandSidePanel, _expandPanelHandler
                RemoveHandler oldVm.SyncDropdownsRequested, _syncDropdownsHandler
            End If

            Dim newVm = TryCast(e.NewValue, HRLeavesViewModel)
            If newVm IsNot Nothing Then
                AddHandler newVm.RequestClearDropdown, _clearDropdownHandler
                AddHandler newVm.RequestExpandSidePanel, _expandPanelHandler
                AddHandler newVm.SyncDropdownsRequested, _syncDropdownsHandler
            End If
        End Sub

        Private Sub HRLeavesPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm IsNot Nothing Then
                RemoveHandler vm.RequestClearDropdown, _clearDropdownHandler
                RemoveHandler vm.RequestExpandSidePanel, _expandPanelHandler
                RemoveHandler vm.SyncDropdownsRequested, _syncDropdownsHandler

                AddHandler vm.RequestClearDropdown, _clearDropdownHandler
                AddHandler vm.RequestExpandSidePanel, _expandPanelHandler
                AddHandler vm.SyncDropdownsRequested, _syncDropdownsHandler
                SyncDropdownDisplayTexts()
            End If
        End Sub

        Private Sub OnRequestClearDropdown()
            If EmployeeDropdown IsNot Nothing Then
                EmployeeDropdown.ClearSelection()
            End If
        End Sub

        Private Sub SyncDropdownDisplayTexts()
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                SetDropdownText(EmployeeDropdown, If(vm.SelectedEmployeeForLeave IsNot Nothing, vm.SelectedEmployeeForLeave.DisplayText, Nothing))
                SetDropdownText(LeaveTypeDropdown, If(vm.SelectedLeaveType IsNot Nothing, vm.SelectedLeaveType.TypeName, Nothing))
                SetDropdownText(StatusFilterDropdown, If(vm.SelectedStatusFilter IsNot Nothing, vm.SelectedStatusFilter.DisplayText, Nothing))
            End Sub), DispatcherPriority.Loaded)
        End Sub

        Private Shared Sub SetDropdownText(ctrl As Controls.SearchableDropdown, text As String)
            If ctrl Is Nothing Then Return
            If Not String.IsNullOrWhiteSpace(text) Then
                ctrl.SetDisplayText(text)
            Else
                ctrl.ClearSelection()
            End If
        End Sub

        Private Sub ToggleSidePanel_Click(sender As Object, e As RoutedEventArgs)
            Dim targetWidth As Double = If(_isSidePanelCollapsed, 415, 0)
            Dim anim As New DoubleAnimation With {
                .To = targetWidth,
                .Duration = TimeSpan.FromSeconds(0.32),
                .EasingFunction = New CubicEase With {.EasingMode = EasingMode.EaseInOut}
            }

            SidePanelBorder.Margin = If(Not _isSidePanelCollapsed, New Thickness(0), New Thickness(0, 0, 12, 0))
            SidePanelBorder.BeginAnimation(FrameworkElement.WidthProperty, anim)
            _isSidePanelCollapsed = Not _isSidePanelCollapsed
            BtnToggleSidePanel.Content = If(_isSidePanelCollapsed, "▶", "◀")
        End Sub

        Public Sub ExpandSidePanel()
            If _isSidePanelCollapsed Then
                Dim anim As New DoubleAnimation With {
                    .To = 415,
                    .Duration = TimeSpan.FromSeconds(0.32),
                    .EasingFunction = New CubicEase With {.EasingMode = EasingMode.EaseInOut}
                }
                SidePanelBorder.Margin = New Thickness(0, 0, 12, 0)
                SidePanelBorder.BeginAnimation(FrameworkElement.WidthProperty, anim)
                _isSidePanelCollapsed = False
                BtnToggleSidePanel.Content = "◀"
            End If
        End Sub

        Private Sub EmployeeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm IsNot Nothing Then vm.FilterEmployees(e)
        End Sub

        Private Sub EmployeeDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Employee)
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm IsNot Nothing AndAlso selected IsNot Nothing Then
                vm.SelectedEmployeeForLeave = selected
            End If
        End Sub

        Private Sub LeaveTypeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm IsNot Nothing Then vm.FilterLeaveTypes(e)
        End Sub

        Private Sub LeaveTypeDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, LeaveType)
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm IsNot Nothing AndAlso selected IsNot Nothing Then
                vm.SelectedLeaveType = selected
            End If
        End Sub

        Private Sub StatusFilterDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm IsNot Nothing Then vm.FilterStatusOptions(e)
        End Sub

        Private Sub StatusFilterDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, LeaveLookupOption)
            Dim vm = TryCast(Me.DataContext, HRLeavesViewModel)
            If vm IsNot Nothing AndAlso selected IsNot Nothing Then
                vm.SelectedStatusFilter = selected
            End If
        End Sub

        Private Sub Dropdown_MoveNext(sender As Object, e As EventArgs)
            Dim req As New TraversalRequest(FocusNavigationDirection.Next)
            Dim ctrl = TryCast(sender, Vegtablity.Controls.SearchableDropdown)
            If ctrl IsNot Nothing Then
                ctrl.MoveFocus(req)
            End If
        End Sub
    End Class
End Namespace
