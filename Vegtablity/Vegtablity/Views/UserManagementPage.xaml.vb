Imports System.Linq
Imports System.Windows
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Partial Public Class UserManagementPage
        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf Page_Loaded
        End Sub

        Private ReadOnly Property VM As UserManagementViewModel
            Get
                Return TryCast(Me.DataContext, UserManagementViewModel)
            End Get
        End Property

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            If VM IsNot Nothing Then
                RemoveHandler VM.RoleDropdownsSyncRequested, AddressOf OnRoleDropdownsSyncRequested
                AddHandler VM.RoleDropdownsSyncRequested, AddressOf OnRoleDropdownsSyncRequested
            End If
            SyncAllDropdownTexts()
        End Sub

        Private Sub OnRoleDropdownsSyncRequested(sender As Object, e As EventArgs)
            SyncAllDropdownTexts()
        End Sub

        Private Sub SyncAllDropdownTexts()
            If VM Is Nothing Then Return

            If EditRoleDropdown IsNot Nothing Then
                If VM.SelectedEditRole IsNot Nothing Then
                    EditRoleDropdown.SetDisplayText(VM.SelectedEditRole.RoleName)
                Else
                    EditRoleDropdown.ClearSelection()
                End If
            End If

            If PermissionRoleDropdown IsNot Nothing Then
                If VM.SelectedPermissionRole IsNot Nothing Then
                    PermissionRoleDropdown.SetDisplayText(VM.SelectedPermissionRole.RoleName)
                Else
                    PermissionRoleDropdown.ClearSelection()
                End If
            End If

            If CopySourceRoleDropdown IsNot Nothing Then
                If VM.SelectedCopySourceRole IsNot Nothing Then
                    CopySourceRoleDropdown.SetDisplayText(VM.SelectedCopySourceRole.RoleName)
                Else
                    CopySourceRoleDropdown.ClearSelection()
                End If
            End If
        End Sub

        Private Sub EditRoleDropdown_SearchChanged(sender As Object, searchText As String)
            VM?.ApplyEditRoleFilter(searchText)
        End Sub

        Private Sub EditRoleDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim r = TryCast(selectedItem, Role)
            If VM IsNot Nothing AndAlso r IsNot Nothing Then
                VM.SelectedEditRole = r
                VM.ApplyEditRoleFilter(String.Empty)
            End If
        End Sub

        Private Sub PermissionRoleDropdown_SearchChanged(sender As Object, searchText As String)
            VM?.ApplyPermissionRoleFilter(searchText)
        End Sub

        Private Sub PermissionRoleDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim r = TryCast(selectedItem, Role)
            If VM IsNot Nothing AndAlso r IsNot Nothing Then
                VM.SelectedPermissionRole = r
                VM.ApplyPermissionRoleFilter(String.Empty)
            End If
        End Sub

        Private Sub CopySourceRoleDropdown_SearchChanged(sender As Object, searchText As String)
            VM?.ApplyCopySourceRoleFilter(searchText)
        End Sub

        Private Sub CopySourceRoleDropdown_ItemSelected(sender As Object, selectedItem As Object)
            Dim r = TryCast(selectedItem, Role)
            If VM IsNot Nothing AndAlso r IsNot Nothing Then
                VM.SelectedCopySourceRole = r
                VM.ApplyCopySourceRoleFilter(String.Empty)
            End If
        End Sub
    End Class
End Namespace
