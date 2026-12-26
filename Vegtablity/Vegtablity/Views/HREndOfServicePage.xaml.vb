Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media.Animation
Imports System.Windows.Threading
Imports Vegtablity.Models.HR
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class HREndOfServicePage
        Inherits UserControl

        Private _isSidePanelCollapsed As Boolean = False
        Private ReadOnly _syncDropdownsHandler As EventHandler = Sub(s, ev) SyncDropdownDisplayTexts()

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub HREndOfServicePage_DataContextChanged(sender As Object, e As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
            Dim oldVm = TryCast(e.OldValue, HREndOfServiceViewModel)
            If oldVm IsNot Nothing Then
                RemoveHandler oldVm.SyncDropdownsRequested, _syncDropdownsHandler
            End If

            Dim newVm = TryCast(e.NewValue, HREndOfServiceViewModel)
            If newVm IsNot Nothing Then
                AddHandler newVm.SyncDropdownsRequested, _syncDropdownsHandler
            End If
        End Sub

        Private Sub HREndOfServicePage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm IsNot Nothing Then
                RemoveHandler vm.SyncDropdownsRequested, _syncDropdownsHandler
                AddHandler vm.SyncDropdownsRequested, _syncDropdownsHandler
                SyncDropdownDisplayTexts()
            End If
        End Sub

        Private Sub SyncDropdownDisplayTexts()
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm Is Nothing Then Return
            Dispatcher.BeginInvoke(New Action(Sub()
                SetDropdownText(EmployeeDropdown, If(vm.SelectedEmployee IsNot Nothing, vm.SelectedEmployee.DisplayText, Nothing))
                SetDropdownText(DepartureReasonDropdown, If(vm.SelectedDepartureReason IsNot Nothing, vm.SelectedDepartureReason.DisplayText, Nothing))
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
            Dim targetWidth As Double = If(_isSidePanelCollapsed, 455, 0)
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

        Private Sub EmployeeDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm IsNot Nothing Then vm.FilterEmployees(e)
        End Sub

        Private Sub EmployeeDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Employee)
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm IsNot Nothing AndAlso selected IsNot Nothing Then vm.SelectedEmployee = selected
        End Sub

        Private Sub EmployeeDropdown_MoveNext(sender As Object, e As EventArgs)
            Dim ctrl = TryCast(sender, Controls.SearchableDropdown)
            If ctrl IsNot Nothing Then ctrl.MoveFocus(New TraversalRequest(FocusNavigationDirection.Next))
        End Sub

        Private Sub DepartureReasonDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm IsNot Nothing Then vm.FilterDepartureReasons(e)
        End Sub

        Private Sub DepartureReasonDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, EosLookupOption)
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm IsNot Nothing AndAlso selected IsNot Nothing Then vm.SelectedDepartureReason = selected
        End Sub

        Private Sub StatusFilterDropdown_SearchChanged(sender As Object, e As String)
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm IsNot Nothing Then vm.FilterStatusFilters(e)
        End Sub

        Private Sub StatusFilterDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, EosLookupOption)
            Dim vm = TryCast(Me.DataContext, HREndOfServiceViewModel)
            If vm IsNot Nothing AndAlso selected IsNot Nothing Then vm.SelectedStatusFilter = selected
        End Sub
    End Class
End Namespace
