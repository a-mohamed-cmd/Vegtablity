Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace ViewModels
    Public Class UserManagementViewModel
        Inherits BaseViewModel

        Private ReadOnly _userService As New Services.UserManagementService()
        Private ReadOnly _roleService As New Services.RoleService()
        Private ReadOnly _permissionService As New Services.PermissionService()

        Private _compInfoCache As CompanyInfo

        ' ===== Users =====
        Private _users As ObservableCollection(Of User)
        Private _filteredUsers As New ObservableCollection(Of User)()
        Private _userSearchText As String = String.Empty
        Private _selectedUser As User
        Private _editUserName As String
        Private _editFullName As String
        Private _editPassword As String
        Private _editIsActive As Boolean = True
        Private _editRoleID As Integer
        Private _selectedEditRole As Role
        Private _isEditingUser As Boolean
        Private _userStatusMessage As String

        ' ===== User Validation Errors =====
        Private _userNameError As String
        Private _fullNameError As String
        Private _passwordError As String
        Private _roleError As String

        ' ===== Roles =====
        Private _roles As ObservableCollection(Of Role)
        Private _filteredRoles As New ObservableCollection(Of Role)()
        Private _filteredEditRoles As New ObservableCollection(Of Role)()
        Private _filteredPermissionRoles As New ObservableCollection(Of Role)()
        Private _filteredCopySourceRoles As New ObservableCollection(Of Role)()
        Private _roleSearchText As String = String.Empty
        Private _selectedRole As Role
        Private _editRoleName As String
        Private _editRoleDescription As String
        Private _isEditingRole As Boolean

        ' ===== Role Validation Errors =====
        Private _roleNameError As String

        ' ===== Permissions =====
        Private _permissions As ObservableCollection(Of RolePermission)
        Private _permissionTreeGroups As New ObservableCollection(Of PermissionTreeGroup)()
        Private _permissionSearchText As String = String.Empty
        Private _selectedPermissionRole As Role
        Private _selectedCopySourceRole As Role
        Private _availableForms As Dictionary(Of String, String)

        Public Event RoleDropdownsSyncRequested As EventHandler

        Public Sub New()
            If DesignerProperties.GetIsInDesignMode(New System.Windows.DependencyObject()) Then
                _users = New ObservableCollection(Of User)()
                _roles = New ObservableCollection(Of Role)()
                _permissions = New ObservableCollection(Of RolePermission)()
                Return
            End If

            RefreshAvailableForms()
            LoadData()
            If Roles IsNot Nothing AndAlso Roles.Count > 0 Then
                SelectedPermissionRole = Roles(0)
            End If
        End Sub

        Public Sub RefreshAvailableForms()
            Try
                Dim settingsService As New Services.SettingsService()
                _compInfoCache = settingsService.GetCompanyInfo()
            Catch
                _compInfoCache = Nothing
            End Try
            AvailableForms = PermissionCatalog.BuildAvailableFormsMap(_compInfoCache)
        End Sub

#Region "Properties - Users"
        Public Property Users As ObservableCollection(Of User)
            Get
                Return _users
            End Get
            Set(value As ObservableCollection(Of User))
                SetProperty(_users, value)
                ApplyUsersFilter()
            End Set
        End Property

        Public ReadOnly Property FilteredUsers As ObservableCollection(Of User)
            Get
                Return _filteredUsers
            End Get
        End Property

        Public Property UserSearchText As String
            Get
                Return _userSearchText
            End Get
            Set(value As String)
                Dim clean = If(value, String.Empty)
                If SetProperty(_userSearchText, clean) Then
                    OnPropertyChanged(NameOf(HasUserSearch))
                    ApplyUsersFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasUserSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_userSearchText)
            End Get
        End Property

        Public Property SelectedUser As User
            Get
                Return _selectedUser
            End Get
            Set(value As User)
                SetProperty(_selectedUser, value)
                If value IsNot Nothing Then
                    EditUserName = value.Username
                    EditFullName = value.FullName
                    EditIsActive = value.IsActive
                    EditRoleID = value.RoleID
                    EditPassword = String.Empty
                    IsEditingUser = True
                    ClearUserErrors()
                End If
                OnPropertyChanged(NameOf(CanShowDeleteUserButton))
                RaiseEvent RoleDropdownsSyncRequested(Me, EventArgs.Empty)
            End Set
        End Property

        Public ReadOnly Property CanShowDeleteUserButton As Boolean
            Get
                Return SelectedUser IsNot Nothing
            End Get
        End Property

        Public Property EditUserName As String
            Get
                Return _editUserName
            End Get
            Set(value As String)
                SetProperty(_editUserName, value)
                If Not String.IsNullOrEmpty(value) Then UserNameError = Nothing
            End Set
        End Property

        Public Property EditFullName As String
            Get
                Return _editFullName
            End Get
            Set(value As String)
                SetProperty(_editFullName, value)
                If Not String.IsNullOrEmpty(value) Then FullNameError = Nothing
            End Set
        End Property

        Public Property EditPassword As String
            Get
                Return _editPassword
            End Get
            Set(value As String)
                SetProperty(_editPassword, value)
                If Not String.IsNullOrEmpty(value) Then PasswordError = Nothing
            End Set
        End Property

        Public Property EditIsActive As Boolean
            Get
                Return _editIsActive
            End Get
            Set(value As Boolean)
                SetProperty(_editIsActive, value)
            End Set
        End Property

        Public Property EditRoleID As Integer
            Get
                Return _editRoleID
            End Get
            Set(value As Integer)
                If SetProperty(_editRoleID, value) Then
                    If value > 0 Then RoleError = Nothing
                    _selectedEditRole = If(Roles IsNot Nothing, Roles.FirstOrDefault(Function(r) r.RoleID = value), Nothing)
                    OnPropertyChanged(NameOf(SelectedEditRole))
                End If
            End Set
        End Property

        Public Property SelectedEditRole As Role
            Get
                Return _selectedEditRole
            End Get
            Set(value As Role)
                If SetProperty(_selectedEditRole, value) Then
                    Dim newId = If(value IsNot Nothing, value.RoleID, 0)
                    If _editRoleID <> newId Then
                        _editRoleID = newId
                        OnPropertyChanged(NameOf(EditRoleID))
                        If newId > 0 Then RoleError = Nothing
                    End If
                End If
            End Set
        End Property

        Public Property IsEditingUser As Boolean
            Get
                Return _isEditingUser
            End Get
            Set(value As Boolean)
                SetProperty(_isEditingUser, value)
            End Set
        End Property

        Public Property UserStatusMessage As String
            Get
                Return _userStatusMessage
            End Get
            Set(value As String)
                SetProperty(_userStatusMessage, value)
                Errors.SnapMessageService.ShowFromStatusMessage(value, "UserManagementViewModel")
            End Set
        End Property
#End Region

#Region "Properties - User Validation Errors"
        Public Property UserNameError As String
            Get
                Return _userNameError
            End Get
            Set(value As String)
                SetProperty(_userNameError, value)
            End Set
        End Property

        Public Property FullNameError As String
            Get
                Return _fullNameError
            End Get
            Set(value As String)
                SetProperty(_fullNameError, value)
            End Set
        End Property

        Public Property PasswordError As String
            Get
                Return _passwordError
            End Get
            Set(value As String)
                SetProperty(_passwordError, value)
            End Set
        End Property

        Public Property RoleError As String
            Get
                Return _roleError
            End Get
            Set(value As String)
                SetProperty(_roleError, value)
            End Set
        End Property
#End Region

#Region "Properties - Roles"
        Public Property Roles As ObservableCollection(Of Role)
            Get
                Return _roles
            End Get
            Set(value As ObservableCollection(Of Role))
                SetProperty(_roles, value)
                ApplyRolesFilter()
                ApplyEditRoleFilter(String.Empty)
                ApplyPermissionRoleFilter(String.Empty)
                ApplyCopySourceRoleFilter(String.Empty)
            End Set
        End Property

        Public ReadOnly Property FilteredRoles As ObservableCollection(Of Role)
            Get
                Return _filteredRoles
            End Get
        End Property

        Public ReadOnly Property FilteredEditRoles As ObservableCollection(Of Role)
            Get
                Return _filteredEditRoles
            End Get
        End Property

        Public ReadOnly Property FilteredPermissionRoles As ObservableCollection(Of Role)
            Get
                Return _filteredPermissionRoles
            End Get
        End Property

        Public ReadOnly Property FilteredCopySourceRoles As ObservableCollection(Of Role)
            Get
                Return _filteredCopySourceRoles
            End Get
        End Property

        Public Property RoleSearchText As String
            Get
                Return _roleSearchText
            End Get
            Set(value As String)
                Dim clean = If(value, String.Empty)
                If SetProperty(_roleSearchText, clean) Then
                    OnPropertyChanged(NameOf(HasRoleSearch))
                    ApplyRolesFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasRoleSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_roleSearchText)
            End Get
        End Property

        Public Property SelectedRole As Role
            Get
                Return _selectedRole
            End Get
            Set(value As Role)
                SetProperty(_selectedRole, value)
                If value IsNot Nothing Then
                    EditRoleName = value.RoleName
                    EditRoleDescription = value.Description
                    IsEditingRole = True
                    ClearRoleErrors()
                End If
                OnPropertyChanged(NameOf(CanShowDeleteRoleButton))
            End Set
        End Property

        Public ReadOnly Property CanShowDeleteRoleButton As Boolean
            Get
                Return SelectedRole IsNot Nothing AndAlso
                       Not String.Equals(SelectedRole.RoleName, "Admin", StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public Property EditRoleName As String
            Get
                Return _editRoleName
            End Get
            Set(value As String)
                SetProperty(_editRoleName, value)
                If Not String.IsNullOrEmpty(value) Then RoleNameError = Nothing
            End Set
        End Property

        Public Property EditRoleDescription As String
            Get
                Return _editRoleDescription
            End Get
            Set(value As String)
                SetProperty(_editRoleDescription, value)
            End Set
        End Property

        Public Property IsEditingRole As Boolean
            Get
                Return _isEditingRole
            End Get
            Set(value As Boolean)
                SetProperty(_isEditingRole, value)
            End Set
        End Property

        Public Property RoleNameError As String
            Get
                Return _roleNameError
            End Get
            Set(value As String)
                SetProperty(_roleNameError, value)
            End Set
        End Property
#End Region

#Region "Properties - Permissions & Tree"
        Public Property Permissions As ObservableCollection(Of RolePermission)
            Get
                Return _permissions
            End Get
            Set(value As ObservableCollection(Of RolePermission))
                SetProperty(_permissions, value)
                OnPropertyChanged(NameOf(HasSelectedPermissionRole))
                OnPropertyChanged(NameOf(PermissionStatsText))
            End Set
        End Property

        Public Property PermissionTreeGroups As ObservableCollection(Of PermissionTreeGroup)
            Get
                Return _permissionTreeGroups
            End Get
            Set(value As ObservableCollection(Of PermissionTreeGroup))
                SetProperty(_permissionTreeGroups, value)
                OnPropertyChanged(NameOf(HasSelectedPermissionRole))
                OnPropertyChanged(NameOf(PermissionStatsText))
            End Set
        End Property

        Public Property PermissionSearchText As String
            Get
                Return _permissionSearchText
            End Get
            Set(value As String)
                Dim clean = If(value, String.Empty)
                If SetProperty(_permissionSearchText, clean) Then
                    OnPropertyChanged(NameOf(HasPermissionSearch))
                    ApplyPermissionTreeFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasPermissionSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_permissionSearchText)
            End Get
        End Property

        Public Property SelectedPermissionRole As Role
            Get
                Return _selectedPermissionRole
            End Get
            Set(value As Role)
                SetProperty(_selectedPermissionRole, value)
                If value IsNot Nothing Then
                    LoadPermissionsForRole(value.RoleID)
                Else
                    Permissions = New ObservableCollection(Of RolePermission)()
                    PermissionTreeGroups = New ObservableCollection(Of PermissionTreeGroup)()
                End If
                If _selectedCopySourceRole IsNot Nothing AndAlso value IsNot Nothing AndAlso _selectedCopySourceRole.RoleID = value.RoleID Then
                    SelectedCopySourceRole = Nothing
                End If
                ApplyCopySourceRoleFilter(String.Empty)
                OnPropertyChanged(NameOf(HasSelectedPermissionRole))
                OnPropertyChanged(NameOf(CanShowCopyFromRoleButton))
                OnPropertyChanged(NameOf(PermissionStatsText))
                RaiseEvent RoleDropdownsSyncRequested(Me, EventArgs.Empty)
                CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        Public Property SelectedCopySourceRole As Role
            Get
                Return _selectedCopySourceRole
            End Get
            Set(value As Role)
                If SetProperty(_selectedCopySourceRole, value) Then
                    OnPropertyChanged(NameOf(CanShowCopyFromRoleButton))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Public ReadOnly Property HasSelectedPermissionRole As Boolean
            Get
                Return SelectedPermissionRole IsNot Nothing AndAlso Permissions IsNot Nothing AndAlso Permissions.Count > 0
            End Get
        End Property

        Public ReadOnly Property CanShowCopyFromRoleButton As Boolean
            Get
                Return HasSelectedPermissionRole AndAlso
                       SelectedCopySourceRole IsNot Nothing AndAlso
                       SelectedCopySourceRole.RoleID <> SelectedPermissionRole.RoleID
            End Get
        End Property

        Public ReadOnly Property PermissionStatsText As String
            Get
                If Permissions Is Nothing OrElse Permissions.Count = 0 OrElse SelectedPermissionRole Is Nothing Then
                    Return "اختر دوراً من القائمة لعرض شجرة الصلاحيات والتقارير"
                End If
                Dim total = Permissions.Count
                Dim active = Permissions.Where(Function(p) p.CanView OrElse p.CanAdd OrElse p.CanEdit OrElse p.CanDelete OrElse p.CanPrint).Count()
                Dim reportTotal = Permissions.Where(Function(p) p.FormName.StartsWith("Report_", StringComparison.OrdinalIgnoreCase)).Count()
                Dim reportActive = Permissions.Where(Function(p) p.FormName.StartsWith("Report_", StringComparison.OrdinalIgnoreCase) AndAlso (p.CanView OrElse p.CanPrint)).Count()
                Return $"الدور: {SelectedPermissionRole.RoleName}  |  الصلاحيات المفعّلة: {active} / {total}  |  التقارير المسموحة: {reportActive} / {reportTotal}"
            End Get
        End Property

        Public Property AvailableForms As Dictionary(Of String, String)
            Get
                Return _availableForms
            End Get
            Set(value As Dictionary(Of String, String))
                SetProperty(_availableForms, value)
            End Set
        End Property
#End Region

#Region "Commands"
        Public ReadOnly Property SaveUserCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteSaveUser)
            End Get
        End Property

        Public ReadOnly Property NewUserCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteNewUser)
            End Get
        End Property

        Public ReadOnly Property DeleteUserCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteDeleteUser, Function(o) CanShowDeleteUserButton)
            End Get
        End Property

        Public ReadOnly Property ClearUserSearchCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) UserSearchText = String.Empty)
            End Get
        End Property

        Public ReadOnly Property SaveRoleCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteSaveRole)
            End Get
        End Property

        Public ReadOnly Property NewRoleCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteNewRole)
            End Get
        End Property

        Public ReadOnly Property DeleteRoleCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteDeleteRole, Function(o) CanShowDeleteRoleButton)
            End Get
        End Property

        Public ReadOnly Property ClearRoleSearchCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) RoleSearchText = String.Empty)
            End Get
        End Property

        Public ReadOnly Property SavePermissionsCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteSavePermissions, Function(o) HasSelectedPermissionRole)
            End Get
        End Property

        Public ReadOnly Property SelectAllPermissionsCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteSelectAllPermissions, Function(o) HasSelectedPermissionRole)
            End Get
        End Property

        Public ReadOnly Property DeselectAllPermissionsCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteDeselectAllPermissions, Function(o) HasSelectedPermissionRole)
            End Get
        End Property

        Public ReadOnly Property ExpandAllGroupsCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) SetAllGroupsExpanded(True), Function(o) HasSelectedPermissionRole)
            End Get
        End Property

        Public ReadOnly Property CollapseAllGroupsCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) SetAllGroupsExpanded(False), Function(o) HasSelectedPermissionRole)
            End Get
        End Property

        Public ReadOnly Property ClearPermissionSearchCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) PermissionSearchText = String.Empty)
            End Get
        End Property

        Public ReadOnly Property CopyFromRoleCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteCopyFromRole, Function(o) CanShowCopyFromRoleButton)
            End Get
        End Property

        Public ReadOnly Property ExportPermissionsPdfCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteExportPermissionsPdf, Function(o) HasSelectedPermissionRole)
            End Get
        End Property

        Public ReadOnly Property ExportPermissionsCsvCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteExportPermissionsCsv, Function(o) HasSelectedPermissionRole)
            End Get
        End Property
#End Region

#Region "Filtering Helpers"
        Private Sub ApplyUsersFilter()
            _filteredUsers.Clear()
            If Users Is Nothing Then Return
            Dim terms = SearchFilterHelper.ParseSearchTerms(_userSearchText)
            For Each u In Users
                If SearchFilterHelper.MatchesSearchTerms(terms,
                                                         u.UserID.ToString(),
                                                         u.Username,
                                                         u.FullName,
                                                         u.RoleName,
                                                         If(u.IsActive, "نشط", "موقوف")) Then
                    _filteredUsers.Add(u)
                End If
            Next
        End Sub

        Private Sub ApplyRolesFilter()
            _filteredRoles.Clear()
            If Roles Is Nothing Then Return
            Dim terms = SearchFilterHelper.ParseSearchTerms(_roleSearchText)
            For Each r In Roles
                If SearchFilterHelper.MatchesSearchTerms(terms, r.RoleID.ToString(), r.RoleName, r.Description) Then
                    _filteredRoles.Add(r)
                End If
            Next
        End Sub

        Public Sub ApplyEditRoleFilter(Optional searchText As String = "")
            FilterRoleCollection(_filteredEditRoles, searchText, excludeRoleId:=0)
        End Sub

        Public Sub ApplyPermissionRoleFilter(Optional searchText As String = "")
            FilterRoleCollection(_filteredPermissionRoles, searchText, excludeRoleId:=0)
        End Sub

        Public Sub ApplyCopySourceRoleFilter(Optional searchText As String = "")
            Dim excludeId = If(SelectedPermissionRole IsNot Nothing, SelectedPermissionRole.RoleID, 0)
            FilterRoleCollection(_filteredCopySourceRoles, searchText, excludeRoleId:=excludeId)
        End Sub

        Private Sub FilterRoleCollection(target As ObservableCollection(Of Role), searchText As String, excludeRoleId As Integer)
            target.Clear()
            If Roles Is Nothing Then Return
            Dim terms = SearchFilterHelper.ParseSearchTerms(searchText)
            For Each r In Roles
                If excludeRoleId > 0 AndAlso r.RoleID = excludeRoleId Then Continue For
                If SearchFilterHelper.MatchesSearchTerms(terms, r.RoleName, r.Description) Then
                    target.Add(r)
                End If
            Next
        End Sub

        Private Sub SetAllGroupsExpanded(expanded As Boolean)
            If PermissionTreeGroups Is Nothing Then Return
            For Each grp In PermissionTreeGroups
                grp.IsExpanded = expanded
                For Each subGrp In grp.EnumerateSubGroups()
                    subGrp.IsExpanded = expanded
                Next
            Next
        End Sub

        Private Sub ApplyPermissionTreeFilter()
            If PermissionTreeGroups Is Nothing Then Return
            Dim terms = SearchFilterHelper.ParseSearchTerms(_permissionSearchText)
            Dim hasFilter = (terms.Length > 0)

            For Each grp In PermissionTreeGroups
                FilterGroupNode(grp, terms, hasFilter)
            Next
        End Sub

        Private Function FilterGroupNode(grp As PermissionTreeGroup, terms As String(), hasFilter As Boolean) As Boolean
            Dim groupTitleMatch = hasFilter AndAlso SearchFilterHelper.MatchesSearchTerms(terms, grp.Title, grp.GroupKey)
            Dim anyChildVisible = False

            For Each child In grp.Children
                Dim leaf = TryCast(child, PermissionTreeItem)
                If leaf IsNot Nothing Then
                    Dim match = (Not hasFilter) OrElse groupTitleMatch OrElse
                                SearchFilterHelper.MatchesSearchTerms(terms, leaf.DisplayName, leaf.FormName, leaf.BadgeText, leaf.GroupTitle)
                    leaf.IsVisible = match
                    If match Then anyChildVisible = True
                Else
                    Dim subGrp = TryCast(child, PermissionTreeGroup)
                    If subGrp IsNot Nothing Then
                        Dim subMatch = If(groupTitleMatch, ForceGroupVisible(subGrp), FilterGroupNode(subGrp, terms, hasFilter))
                        If subMatch Then anyChildVisible = True
                    End If
                End If
            Next

            grp.IsVisible = (Not hasFilter) OrElse anyChildVisible
            If hasFilter AndAlso anyChildVisible Then
                grp.IsExpanded = True
            End If
            Return grp.IsVisible
        End Function

        Private Function ForceGroupVisible(grp As PermissionTreeGroup) As Boolean
            grp.IsVisible = True
            grp.IsExpanded = True
            For Each child In grp.Children
                Dim leaf = TryCast(child, PermissionTreeItem)
                If leaf IsNot Nothing Then
                    leaf.IsVisible = True
                Else
                    Dim subGrp = TryCast(child, PermissionTreeGroup)
                    If subGrp IsNot Nothing Then ForceGroupVisible(subGrp)
                End If
            Next
            Return True
        End Function
#End Region

#Region "Validation & Load Methods"
        Private Sub ClearUserErrors()
            UserNameError = Nothing
            FullNameError = Nothing
            PasswordError = Nothing
            RoleError = Nothing
        End Sub

        Private Sub ClearRoleErrors()
            RoleNameError = Nothing
        End Sub

        Private Function ValidateUser() As Boolean
            ClearUserErrors()
            Dim hasError As Boolean = False

            Dim err As String = ValidationHelper.IsRequired(EditUserName, "اسم المستخدم")
            If err IsNot Nothing Then
                UserNameError = err
                hasError = True
            Else
                err = ValidationHelper.MinLength(EditUserName, 3, "اسم المستخدم")
                If err IsNot Nothing Then
                    UserNameError = err
                    hasError = True
                Else
                    err = ValidationHelper.MaxLength(EditUserName, 50, "اسم المستخدم")
                    If err IsNot Nothing Then
                        UserNameError = err
                        hasError = True
                    End If
                End If
            End If

            err = ValidationHelper.IsRequired(EditFullName, "الاسم الكامل")
            If err IsNot Nothing Then
                FullNameError = err
                hasError = True
            Else
                err = ValidationHelper.MaxLength(EditFullName, 100, "الاسم الكامل")
                If err IsNot Nothing Then
                    FullNameError = err
                    hasError = True
                End If
            End If

            If Not IsEditingUser Then
                err = ValidationHelper.IsRequired(EditPassword, "كلمة المرور")
                If err IsNot Nothing Then
                    PasswordError = err
                    hasError = True
                Else
                    err = ValidationHelper.MinLength(EditPassword, 3, "كلمة المرور")
                    If err IsNot Nothing Then
                        PasswordError = err
                        hasError = True
                    End If
                End If
            End If

            err = ValidationHelper.IsSelected(EditRoleID, "الدور")
            If err IsNot Nothing Then
                RoleError = err
                hasError = True
            End If

            Return Not hasError
        End Function

        Private Function ValidateRole() As Boolean
            ClearRoleErrors()
            Dim hasError As Boolean = False

            Dim err As String = ValidationHelper.IsRequired(EditRoleName, "اسم الدور")
            If err IsNot Nothing Then
                RoleNameError = err
                hasError = True
            Else
                err = ValidationHelper.MaxLength(EditRoleName, 50, "اسم الدور")
                If err IsNot Nothing Then
                    RoleNameError = err
                    hasError = True
                End If
            End If

            Return Not hasError
        End Function

        Public Sub LoadData()
            Try
                Dim prevPermRoleId = If(_selectedPermissionRole IsNot Nothing, _selectedPermissionRole.RoleID, 0)
                Users = New ObservableCollection(Of User)(_userService.GetAllUsers())
                Roles = New ObservableCollection(Of Role)(_roleService.GetAllRoles())
                If prevPermRoleId > 0 Then
                    Dim matched = Roles.FirstOrDefault(Function(r) r.RoleID = prevPermRoleId)
                    If matched IsNot Nothing Then SelectedPermissionRole = matched
                End If
            Catch ex As Exception
                UserStatusMessage = "خطأ في تحميل البيانات: " & ex.Message
            End Try
        End Sub

        Private Sub LoadPermissionsForRole(roleID As Integer)
            Try
                RefreshAvailableForms()
                If Permissions IsNot Nothing Then
                    For Each p In Permissions
                        RemoveHandler p.PropertyChanged, AddressOf OnAnyPermissionChanged
                    Next
                End If

                Dim existingPerms = _roleService.GetPermissionsForRole(roleID)
                Dim flatList As List(Of RolePermission) = Nothing
                Dim groups = PermissionCatalog.BuildPermissionTree(_compInfoCache, existingPerms, roleID, flatList)

                If flatList Is Nothing Then flatList = New List(Of RolePermission)()
                For Each p In flatList
                    AddHandler p.PropertyChanged, AddressOf OnAnyPermissionChanged
                Next

                Permissions = New ObservableCollection(Of RolePermission)(flatList)
                PermissionTreeGroups = groups
                ApplyPermissionTreeFilter()
                OnPropertyChanged(NameOf(PermissionStatsText))
            Catch ex As Exception
                UserStatusMessage = "خطأ في تحميل الصلاحيات: " & ex.Message
            End Try
        End Sub

        Private Sub OnAnyPermissionChanged(sender As Object, e As PropertyChangedEventArgs)
            OnPropertyChanged(NameOf(PermissionStatsText))
        End Sub
#End Region

#Region "User & Role CRUD"
        Private Sub ExecuteNewUser(obj As Object)
            SelectedUser = Nothing
            EditUserName = String.Empty
            EditFullName = String.Empty
            EditPassword = String.Empty
            EditIsActive = True
            EditRoleID = If(Roles IsNot Nothing AndAlso Roles.Count > 0, Roles(0).RoleID, 0)
            IsEditingUser = False
            ClearUserErrors()
            RaiseEvent RoleDropdownsSyncRequested(Me, EventArgs.Empty)
        End Sub

        Private Sub ExecuteSaveUser(obj As Object)
            If Not ValidateUser() Then Return

            Try
                If IsEditingUser AndAlso SelectedUser IsNot Nothing Then
                    SelectedUser.Username = EditUserName
                    SelectedUser.FullName = EditFullName
                    SelectedUser.IsActive = EditIsActive
                    SelectedUser.RoleID = EditRoleID
                    _userService.UpdateUser(SelectedUser)

                    If Services.Session.CurrentUser IsNot Nothing AndAlso Services.Session.CurrentUser.UserID = SelectedUser.UserID Then
                        Services.Session.CurrentUser.FullName = SelectedUser.FullName
                        Services.Session.CurrentUser.IsActive = SelectedUser.IsActive
                        Services.Session.CurrentUser.RoleID = SelectedUser.RoleID
                        Dim pgwPerm = _permissionService.GetPermissionsForForm(SelectedUser.RoleID, "PaymentGatewayInvoices")
                        Services.Session.CurrentUser.CanRefundPaymentGateway = (pgwPerm IsNot Nothing AndAlso pgwPerm.CanDelete)
                    End If

                    If Not String.IsNullOrWhiteSpace(EditPassword) Then
                        _userService.ResetPassword(SelectedUser.UserID, EditPassword)
                    End If
                    Helpers.SnackbarService.ShowSuccess(Errors.SystemMessages.UsersAndRoles.UserUpdatedSuccess)
                Else
                    Dim newUser As New User With {
                        .Username = EditUserName,
                        .FullName = EditFullName,
                        .IsActive = EditIsActive,
                        .RoleID = EditRoleID
                    }
                    _userService.AddUser(newUser, EditPassword)
                    Helpers.SnackbarService.ShowSuccess(Errors.SystemMessages.UsersAndRoles.UserAddedSuccess)
                End If

                LoadData()
                ExecuteNewUser(Nothing)
            Catch ex As Exception
                UserStatusMessage = "خطأ: " & ex.Message
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.UsersAndRoles.SaveUserError, "UserManagementViewModel")
            End Try
        End Sub

        Private Sub ExecuteDeleteUser(obj As Object)
            If SelectedUser Is Nothing Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.UsersAndRoles.ConfirmDeleteUser, Errors.SystemMessages.UsersAndRoles.ConfirmDeleteTitle, Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _userService.DeleteUser(SelectedUser.UserID)
                    Helpers.SnackbarService.ShowSuccess(Errors.SystemMessages.UsersAndRoles.UserDeletedSuccess)
                    LoadData()
                    ExecuteNewUser(Nothing)
                Catch ex As Exception
                    UserStatusMessage = "خطأ في الحذف: " & ex.Message
                    Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.UsersAndRoles.DeleteUserError, "UserManagementViewModel")
                End Try
            End If
        End Sub

        Private Sub ExecuteNewRole(obj As Object)
            SelectedRole = Nothing
            EditRoleName = String.Empty
            EditRoleDescription = String.Empty
            IsEditingRole = False
            ClearRoleErrors()
        End Sub

        Private Sub ExecuteSaveRole(obj As Object)
            If Not ValidateRole() Then Return

            Try
                If IsEditingRole AndAlso SelectedRole IsNot Nothing Then
                    SelectedRole.RoleName = EditRoleName
                    SelectedRole.Description = EditRoleDescription
                    _roleService.UpdateRole(SelectedRole)
                    Helpers.SnackbarService.ShowSuccess(Errors.SystemMessages.UsersAndRoles.RoleUpdatedSuccess)
                Else
                    Dim newRole As New Role With {.RoleName = EditRoleName, .Description = EditRoleDescription}
                    _roleService.AddRole(newRole)
                    Helpers.SnackbarService.ShowSuccess(Errors.SystemMessages.UsersAndRoles.RoleAddedSuccess)
                End If

                LoadData()
                ExecuteNewRole(Nothing)
            Catch ex As Exception
                UserStatusMessage = "خطأ: " & ex.Message
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.UsersAndRoles.SaveRoleError, "UserManagementViewModel")
            End Try
        End Sub

        Private Sub ExecuteDeleteRole(obj As Object)
            If SelectedRole Is Nothing Then Return
            If String.Equals(SelectedRole.RoleName, "Admin", StringComparison.OrdinalIgnoreCase) Then
                Helpers.SnackbarService.ShowWarning(Errors.SystemMessages.UsersAndRoles.CannotDeleteAdminRole)
                Return
            End If
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.UsersAndRoles.ConfirmDeleteRole, Errors.SystemMessages.UsersAndRoles.ConfirmDeleteTitle, Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _roleService.DeleteRole(SelectedRole.RoleID)
                    Helpers.SnackbarService.ShowSuccess(Errors.SystemMessages.UsersAndRoles.RoleDeletedSuccess)
                    LoadData()
                    ExecuteNewRole(Nothing)
                Catch ex As Exception
                    UserStatusMessage = "خطأ في الحذف: " & ex.Message
                    Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.UsersAndRoles.DeleteRoleError, "UserManagementViewModel")
                End Try
            End If
        End Sub
#End Region

#Region "Permissions Actions & Export"
        Private Sub ExecuteSelectAllPermissions(obj As Object)
            If PermissionTreeGroups Is Nothing Then Return
            For Each grp In PermissionTreeGroups
                grp.GroupAllState = True
            Next
            OnPropertyChanged(NameOf(PermissionStatsText))
            Errors.SnapMessageService.ShowInfo(Errors.SystemMessages.UsersAndRoles.AllPermissionsSelected)
        End Sub

        Private Sub ExecuteDeselectAllPermissions(obj As Object)
            If PermissionTreeGroups Is Nothing OrElse SelectedPermissionRole Is Nothing Then Return
            If Not Errors.SnapMessageService.Confirm(
                    $"هل تريد إلغاء جميع الصلاحيات المحددة حالياً للدور «{SelectedPermissionRole.RoleName}»؟" & vbCrLf & "لن يتم التعديل فعلياً في قاعدة البيانات حتى تضغط على زر الحفظ.",
                    "تأكيد إلغاء كافة الصلاحيات",
                    Errors.SnapConfirmIntent.WarningAction,
                    "✓ نعم، إلغاء الكل",
                    "✕ تراجع") Then
                Return
            End If

            For Each grp In PermissionTreeGroups
                grp.GroupAllState = False
            Next
            OnPropertyChanged(NameOf(PermissionStatsText))
            Helpers.SnackbarService.ShowWarning("تم إلغاء جميع الصلاحيات في العرض الحالي — اضغط حفظ للاعتماد.")
        End Sub

        Private Sub ExecuteCopyFromRole(obj As Object)
            If Not CanShowCopyFromRoleButton Then Return
            Dim srcRole = SelectedCopySourceRole
            Dim dstRole = SelectedPermissionRole

            If Not Errors.SnapMessageService.Confirm(
                    $"سيتم استنساخ كافة صلاحيات الدور «{srcRole.RoleName}» وتطبيقها على الدور «{dstRole.RoleName}» في الشاشة الحالية." & vbCrLf & vbCrLf &
                    "هل تريد المتابعة؟",
                    "نسخ صلاحيات من دور آخر",
                    Errors.SnapConfirmIntent.Question,
                    "✓ نعم، استنساخ الصلاحيات",
                    "✕ إلغاء") Then
                Return
            End If

            Try
                Dim sourcePerms = _roleService.GetPermissionsForRole(srcRole.RoleID)
                Dim srcLookup = sourcePerms.Where(Function(p) p IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(p.FormName)).
                                            GroupBy(Function(p) p.FormName, StringComparer.OrdinalIgnoreCase).
                                            ToDictionary(Function(g) g.Key, Function(g) g.First(), StringComparer.OrdinalIgnoreCase)

                For Each perm In Permissions
                    Dim srcPerm As RolePermission = Nothing
                    If srcLookup.TryGetValue(perm.FormName, srcPerm) Then
                        perm.CanView = srcPerm.CanView
                        perm.CanAdd = srcPerm.CanAdd
                        perm.CanEdit = srcPerm.CanEdit
                        perm.CanDelete = srcPerm.CanDelete
                        perm.CanPrint = srcPerm.CanPrint
                    Else
                        perm.CanView = False
                        perm.CanAdd = False
                        perm.CanEdit = False
                        perm.CanDelete = False
                        perm.CanPrint = False
                    End If
                Next

                For Each grp In PermissionTreeGroups
                    grp.RefreshStatesRecursiveDown()
                Next
                OnPropertyChanged(NameOf(PermissionStatsText))
                Helpers.SnackbarService.ShowSuccess($"تم نسخ صلاحيات «{srcRole.RoleName}» إلى «{dstRole.RoleName}» — اضغط «حفظ الصلاحيات» للاعتماد النهائي.")
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر استنساخ صلاحيات الدور المصدر")
            End Try
        End Sub

        Private Sub ExecuteSavePermissions(obj As Object)
            If SelectedPermissionRole Is Nothing OrElse Permissions Is Nothing Then
                Helpers.SnackbarService.ShowWarning(Errors.SystemMessages.UsersAndRoles.SelectRoleFirst)
                Return
            End If

            Try
                _roleService.SavePermissionsBatch(SelectedPermissionRole.RoleID, Permissions)
                If Services.Session.CurrentUser IsNot Nothing AndAlso Services.Session.CurrentUser.RoleID = SelectedPermissionRole.RoleID Then
                    Dim pgwPerm = Permissions.FirstOrDefault(Function(p) String.Equals(p.FormName, "PaymentGatewayInvoices", StringComparison.OrdinalIgnoreCase))
                    Services.Session.CurrentUser.CanRefundPaymentGateway = (pgwPerm IsNot Nothing AndAlso pgwPerm.CanDelete)
                End If
                LoadPermissionsForRole(SelectedPermissionRole.RoleID)
                Helpers.SnackbarService.ShowSuccess(Errors.SystemMessages.UsersAndRoles.PermissionsSavedSuccess)
            Catch ex As Exception
                UserStatusMessage = "خطأ في حفظ الصلاحيات: " & ex.Message
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.UsersAndRoles.SavePermissionsError, "UserManagementViewModel")
            End Try
        End Sub

        Private Sub BuildPermissionExportData(ByRef outHeaders As List(Of ReportColumnHeader),
                                              ByRef outRows As List(Of ReportRowItem),
                                              ByRef outSummary As List(Of ReportSummaryMetric))
            outHeaders = New List(Of ReportColumnHeader) From {
                New ReportColumnHeader With {.Title = "القسم الرئيسي / التصنيف", .WidthWeight = 1.6},
                New ReportColumnHeader With {.Title = "الشاشة / التقرير", .WidthWeight = 1.9, .IsHighlight = True, .AccentColor = "#1E293B"},
                New ReportColumnHeader With {.Title = "عرض", .WidthWeight = 0.55},
                New ReportColumnHeader With {.Title = "إضافة", .WidthWeight = 0.55},
                New ReportColumnHeader With {.Title = "تعديل", .WidthWeight = 0.55},
                New ReportColumnHeader With {.Title = "حذف", .WidthWeight = 0.55},
                New ReportColumnHeader With {.Title = "طباعة", .WidthWeight = 0.55}
            }

            outRows = New List(Of ReportRowItem)()
            Dim rowNum = 1
            Dim activeCount = 0

            If PermissionTreeGroups IsNot Nothing Then
                For Each grp In PermissionTreeGroups
                    For Each leaf In grp.EnumerateDescendantItems()
                        If Not leaf.IsVisible Then Continue For
                        If leaf.IsAnyEnabled Then activeCount += 1

                        Dim cells As New List(Of ReportCellInfo) From {
                            New ReportCellInfo With {.Text = leaf.GroupTitle, .WidthWeight = 1.6, .ForegroundColor = "#475569"},
                            New ReportCellInfo With {.Text = leaf.DisplayName, .SubText = If(leaf.HasBadge, leaf.BadgeText, ""), .WidthWeight = 1.9, .IsBold = True, .ForegroundColor = "#0F172A"},
                            BuildPermBoolCell(leaf.CanView, "#0284C7"),
                            BuildPermBoolCell(leaf.CanAdd, "#059669"),
                            BuildPermBoolCell(leaf.CanEdit, "#D97706"),
                            BuildPermBoolCell(leaf.CanDelete, "#DC2626"),
                            BuildPermBoolCell(leaf.CanPrint, "#6D28D9")
                        }

                        outRows.Add(New ReportRowItem With {
                            .RowNumber = rowNum,
                            .IsEvenRow = (rowNum Mod 2 = 0),
                            .Cells = cells,
                            .AllCells = cells
                        })
                        rowNum += 1
                    Next
                Next
            End If

            outSummary = New List(Of ReportSummaryMetric) From {
                New ReportSummaryMetric With {.Title = "الدور", .ValueText = If(SelectedPermissionRole IsNot Nothing, SelectedPermissionRole.RoleName, "-")},
                New ReportSummaryMetric With {.Title = "إجمالي البنود المعروضة", .ValueText = outRows.Count.ToString()},
                New ReportSummaryMetric With {.Title = "الصلاحيات المفعّلة", .ValueText = activeCount.ToString(), .AccentColor = "#16A34A", .BgColor = "#F0FDF4", .BorderColor = "#BBF7D0"}
            }
        End Sub

        Private Shared Function BuildPermBoolCell(enabled As Boolean, activeColor As String) As ReportCellInfo
            Return New ReportCellInfo With {
                .Text = If(enabled, "✓", "—"),
                .WidthWeight = 0.55,
                .HorizontalAlign = "Center",
                .IsBold = enabled,
                .ForegroundColor = If(enabled, activeColor, "#CBD5E1")
            }
        End Function

        Private Sub ExecuteExportPermissionsPdf(obj As Object)
            If Not HasSelectedPermissionRole Then Return
            Dim headers As List(Of ReportColumnHeader) = Nothing
            Dim rows As List(Of ReportRowItem) = Nothing
            Dim summary As List(Of ReportSummaryMetric) = Nothing
            BuildPermissionExportData(headers, rows, summary)
            ReportExporter.ExportReportRowsToPdf($"مصفوفة صلاحيات دور - {SelectedPermissionRole.RoleName}", headers, rows, summary)
        End Sub

        Private Sub ExecuteExportPermissionsCsv(obj As Object)
            If Not HasSelectedPermissionRole Then Return
            Dim headers As List(Of ReportColumnHeader) = Nothing
            Dim rows As List(Of ReportRowItem) = Nothing
            Dim summary As List(Of ReportSummaryMetric) = Nothing
            BuildPermissionExportData(headers, rows, summary)
            ReportExporter.ExportReportRowsToCsv($"مصفوفة صلاحيات دور - {SelectedPermissionRole.RoleName}", headers, rows, summary)
        End Sub
#End Region
    End Class
End Namespace
