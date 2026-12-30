Imports System.Collections.ObjectModel
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.ViewModels

Namespace Models

    ''' <summary>
    ''' عقدة ورقة داخل شجرة الصلاحيات تمثل شاشة أو تقريراً مستقلاً أو إجراءً مخصّصاً.
    ''' </summary>
    Public Class PermissionTreeItem
        Inherits BaseViewModel

        Private ReadOnly _permission As RolePermission
        Private _isVisible As Boolean = True

        Public Sub New(permission As RolePermission, groupTitle As String, Optional badgeText As String = "")
            _permission = permission
            Me.GroupTitle = If(groupTitle, String.Empty)
            Me.BadgeText = If(badgeText, String.Empty)
            AddHandler _permission.PropertyChanged, AddressOf OnUnderlyingPermissionChanged
            ToggleRowAllCommand = New RelayCommand(AddressOf ExecuteToggleRowAll)
        End Sub

        Public ReadOnly Property Permission As RolePermission
            Get
                Return _permission
            End Get
        End Property

        Public ReadOnly Property FormName As String
            Get
                Return _permission.FormName
            End Get
        End Property

        Public ReadOnly Property DisplayName As String
            Get
                Return _permission.DisplayName
            End Get
        End Property

        Public Property GroupTitle As String
        Public Property BadgeText As String

        Public ReadOnly Property HasBadge As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(BadgeText)
            End Get
        End Property

        Public Property ParentGroup As PermissionTreeGroup

        Public Property IsExpanded As Boolean = False

        Public Property IsVisible As Boolean
            Get
                Return _isVisible
            End Get
            Set(value As Boolean)
                SetProperty(_isVisible, value)
            End Set
        End Property

        Public Property CanView As Boolean
            Get
                Return _permission.CanView
            End Get
            Set(value As Boolean)
                If _permission.CanView <> value Then
                    _permission.CanView = value
                End If
            End Set
        End Property

        Public Property CanAdd As Boolean
            Get
                Return _permission.CanAdd
            End Get
            Set(value As Boolean)
                If _permission.CanAdd <> value Then
                    _permission.CanAdd = value
                End If
            End Set
        End Property

        Public Property CanEdit As Boolean
            Get
                Return _permission.CanEdit
            End Get
            Set(value As Boolean)
                If _permission.CanEdit <> value Then
                    _permission.CanEdit = value
                End If
            End Set
        End Property

        Public Property CanDelete As Boolean
            Get
                Return _permission.CanDelete
            End Get
            Set(value As Boolean)
                If _permission.CanDelete <> value Then
                    _permission.CanDelete = value
                End If
            End Set
        End Property

        Public Property CanPrint As Boolean
            Get
                Return _permission.CanPrint
            End Get
            Set(value As Boolean)
                If _permission.CanPrint <> value Then
                    _permission.CanPrint = value
                End If
            End Set
        End Property

        Public Property IsRowAllChecked As Boolean?
            Get
                Dim vals = New Boolean() {CanView, CanAdd, CanEdit, CanDelete, CanPrint}
                If vals.All(Function(v) v) Then Return True
                If vals.All(Function(v) Not v) Then Return False
                Return Nothing
            End Get
            Set(value As Boolean?)
                Dim target = (value.HasValue AndAlso value.Value)
                SetAllColumns(target)
            End Set
        End Property

        Public Property ToggleRowAllCommand As ICommand

        Private Sub ExecuteToggleRowAll(parameter As Object)
            Dim allOn = (CanView AndAlso CanAdd AndAlso CanEdit AndAlso CanDelete AndAlso CanPrint)
            SetAllColumns(Not allOn)
        End Sub

        Public Sub SetAllColumns(enabled As Boolean)
            _permission.CanView = enabled
            _permission.CanAdd = enabled
            _permission.CanEdit = enabled
            _permission.CanDelete = enabled
            _permission.CanPrint = enabled
            OnPropertyChanged(NameOf(IsRowAllChecked))
            ParentGroup?.RefreshStatesFromChildren()
        End Sub

        Public ReadOnly Property IsAnyEnabled As Boolean
            Get
                Return CanView OrElse CanAdd OrElse CanEdit OrElse CanDelete OrElse CanPrint
            End Get
        End Property

        Private Sub OnUnderlyingPermissionChanged(sender As Object, e As Global.System.ComponentModel.PropertyChangedEventArgs)
            Select Case e.PropertyName
                Case NameOf(RolePermission.CanView)
                    OnPropertyChanged(NameOf(CanView))
                Case NameOf(RolePermission.CanAdd)
                    OnPropertyChanged(NameOf(CanAdd))
                Case NameOf(RolePermission.CanEdit)
                    OnPropertyChanged(NameOf(CanEdit))
                Case NameOf(RolePermission.CanDelete)
                    OnPropertyChanged(NameOf(CanDelete))
                Case NameOf(RolePermission.CanPrint)
                    OnPropertyChanged(NameOf(CanPrint))
            End Select
            OnPropertyChanged(NameOf(IsRowAllChecked))
            OnPropertyChanged(NameOf(IsAnyEnabled))
            ParentGroup?.RefreshStatesFromChildren()
        End Sub
    End Class

    ''' <summary>
    ''' عقدة قسم/مجموعة في شجرة الصلاحيات تدعم التجميع الهرمي (أقسام رئيسية وأقسام فرعية للتقارير)
    ''' مع مربعات تحديد ثلاثية الحالة على مستوى القسم بالكامل.
    ''' </summary>
    Public Class PermissionTreeGroup
        Inherits BaseViewModel

        Private _isExpanded As Boolean = True
        Private _isVisible As Boolean = True
        Private _isSyncing As Boolean = False

        Public Sub New(groupKey As String, title As String, icon As String, accentColor As String)
            Me.GroupKey = groupKey
            Me.Title = title
            Me.Icon = icon
            Me.AccentColor = If(String.IsNullOrWhiteSpace(accentColor), "#2563EB", accentColor)
        End Sub

        Public Property GroupKey As String
        Public Property Title As String
        Public Property Icon As String
        Public Property AccentColor As String
        Public Property ParentGroup As PermissionTreeGroup
        Public Property Children As New ObservableCollection(Of Object)()

        Public Property IsExpanded As Boolean
            Get
                Return _isExpanded
            End Get
            Set(value As Boolean)
                SetProperty(_isExpanded, value)
            End Set
        End Property

        Public Property IsVisible As Boolean
            Get
                Return _isVisible
            End Get
            Set(value As Boolean)
                SetProperty(_isVisible, value)
            End Set
        End Property

        Public Sub AddSubGroup(subGroup As PermissionTreeGroup)
            If subGroup Is Nothing Then Return
            subGroup.ParentGroup = Me
            Children.Add(subGroup)
        End Sub

        Public Sub AddItem(item As PermissionTreeItem)
            If item Is Nothing Then Return
            item.ParentGroup = Me
            Children.Add(item)
        End Sub

        Public Iterator Function EnumerateDescendantItems() As IEnumerable(Of PermissionTreeItem)
            For Each child In Children
                Dim leaf = TryCast(child, PermissionTreeItem)
                If leaf IsNot Nothing Then
                    Yield leaf
                Else
                    Dim grp = TryCast(child, PermissionTreeGroup)
                    If grp IsNot Nothing Then
                        For Each subLeaf In grp.EnumerateDescendantItems()
                            Yield subLeaf
                        Next
                    End If
                End If
            Next
        End Function

        Public Iterator Function EnumerateSubGroups() As IEnumerable(Of PermissionTreeGroup)
            For Each child In Children
                Dim grp = TryCast(child, PermissionTreeGroup)
                If grp IsNot Nothing Then
                    Yield grp
                End If
            Next
        End Function

        Public ReadOnly Property SummaryText As String
            Get
                Dim items = EnumerateDescendantItems().ToList()
                Dim activeCnt = items.Where(Function(i) i.IsAnyEnabled).Count()
                Return $"{activeCnt} / {items.Count}"
            End Get
        End Property

        Private Shared Function ResolveTriState(items As IList(Of PermissionTreeItem), selector As Func(Of PermissionTreeItem, Boolean)) As Boolean?
            If items Is Nothing OrElse items.Count = 0 Then Return False
            Dim allTrue = True
            Dim allFalse = True
            For Each it In items
                If selector(it) Then
                    allFalse = False
                Else
                    allTrue = False
                End If
                If Not allTrue AndAlso Not allFalse Then Return Nothing
            Next
            If allTrue Then Return True
            Return False
        End Function

        Public Property GroupAllState As Boolean?
            Get
                Dim items = EnumerateDescendantItems().ToList()
                If items.Count = 0 Then Return False
                If items.All(Function(i) i.CanView AndAlso i.CanAdd AndAlso i.CanEdit AndAlso i.CanDelete AndAlso i.CanPrint) Then Return True
                If items.All(Function(i) Not i.IsAnyEnabled) Then Return False
                Return Nothing
            End Get
            Set(value As Boolean?)
                If _isSyncing Then Return
                Dim target = (value.HasValue AndAlso value.Value)
                SetDescendantColumn(Sub(i) i.SetAllColumns(target))
            End Set
        End Property

        Public Property GroupViewState As Boolean?
            Get
                Return ResolveTriState(EnumerateDescendantItems().ToList(), Function(i) i.CanView)
            End Get
            Set(value As Boolean?)
                If _isSyncing Then Return
                Dim target = (value.HasValue AndAlso value.Value)
                SetDescendantColumn(Sub(i) i.CanView = target)
            End Set
        End Property

        Public Property GroupAddState As Boolean?
            Get
                Return ResolveTriState(EnumerateDescendantItems().ToList(), Function(i) i.CanAdd)
            End Get
            Set(value As Boolean?)
                If _isSyncing Then Return
                Dim target = (value.HasValue AndAlso value.Value)
                SetDescendantColumn(Sub(i) i.CanAdd = target)
            End Set
        End Property

        Public Property GroupEditState As Boolean?
            Get
                Return ResolveTriState(EnumerateDescendantItems().ToList(), Function(i) i.CanEdit)
            End Get
            Set(value As Boolean?)
                If _isSyncing Then Return
                Dim target = (value.HasValue AndAlso value.Value)
                SetDescendantColumn(Sub(i) i.CanEdit = target)
            End Set
        End Property

        Public Property GroupDeleteState As Boolean?
            Get
                Return ResolveTriState(EnumerateDescendantItems().ToList(), Function(i) i.CanDelete)
            End Get
            Set(value As Boolean?)
                If _isSyncing Then Return
                Dim target = (value.HasValue AndAlso value.Value)
                SetDescendantColumn(Sub(i) i.CanDelete = target)
            End Set
        End Property

        Public Property GroupPrintState As Boolean?
            Get
                Return ResolveTriState(EnumerateDescendantItems().ToList(), Function(i) i.CanPrint)
            End Get
            Set(value As Boolean?)
                If _isSyncing Then Return
                Dim target = (value.HasValue AndAlso value.Value)
                SetDescendantColumn(Sub(i) i.CanPrint = target)
            End Set
        End Property

        Private Sub SetDescendantColumn(applyAction As Action(Of PermissionTreeItem))
            _isSyncing = True
            Try
                For Each item In EnumerateDescendantItems().ToList()
                    applyAction(item)
                Next
            Finally
                _isSyncing = False
            End Try
            RefreshStatesRecursiveDown()
            RefreshStatesFromChildren()
        End Sub

        Public Sub RefreshStatesRecursiveDown()
            For Each subGrp In EnumerateSubGroups()
                subGrp.RefreshStatesRecursiveDown()
                subGrp.NotifyGroupStateProperties()
            Next
            NotifyGroupStateProperties()
        End Sub

        Public Sub RefreshStatesFromChildren()
            If _isSyncing Then Return
            NotifyGroupStateProperties()
            ParentGroup?.RefreshStatesFromChildren()
        End Sub

        Private Sub NotifyGroupStateProperties()
            OnPropertyChanged(NameOf(SummaryText))
            OnPropertyChanged(NameOf(GroupAllState))
            OnPropertyChanged(NameOf(GroupViewState))
            OnPropertyChanged(NameOf(GroupAddState))
            OnPropertyChanged(NameOf(GroupEditState))
            OnPropertyChanged(NameOf(GroupDeleteState))
            OnPropertyChanged(NameOf(GroupPrintState))
        End Sub
    End Class

End Namespace
