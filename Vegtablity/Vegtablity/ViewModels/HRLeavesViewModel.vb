Imports System
Imports System.Collections.ObjectModel
Imports System.Linq
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models.HR
Imports Vegtablity.Services

Namespace ViewModels
    Public Class LeaveLookupOption
        Public Property Key As String
        Public Property DisplayText As String
    End Class

    Public Class HRLeavesViewModel
        Inherits BaseViewModel

        Private ReadOnly _hrService As New HRService()
        Private ReadOnly _printer As New HRDocumentPrinter()
        Private _isSelectingFromHistory As Boolean = False

        Private _activeSettings As New PayrollSettings()
        Public Property ActiveSettings As PayrollSettings
            Get
                Return _activeSettings
            End Get
            Set(value As PayrollSettings)
                SetProperty(_activeSettings, If(value, New PayrollSettings()))
            End Set
        End Property

        Private _canCustomizeLeaveTypes As Boolean = False
        Public ReadOnly Property CanCustomizeLeaveTypes As Boolean
            Get
                Return _canCustomizeLeaveTypes
            End Get
        End Property

        ' === Pagination Properties ===
        Private _currentPage As Integer = 1
        Public Property CurrentPage As Integer
            Get
                Return _currentPage
            End Get
            Set(value As Integer)
                SetProperty(_currentPage, value)
            End Set
        End Property

        Public Const PageSize As Integer = 10

        Private _totalRecords As Integer = 0
        Public Property TotalRecords As Integer
            Get
                Return _totalRecords
            End Get
            Set(value As Integer)
                SetProperty(_totalRecords, value)
            End Set
        End Property

        Public ReadOnly Property TotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(TotalRecords / CDbl(PageSize))))
            End Get
        End Property

        Public ReadOnly Property HasPreviousPage As Boolean
            Get
                Return CurrentPage > 1
            End Get
        End Property

        Public ReadOnly Property HasNextPage As Boolean
            Get
                Return CurrentPage < TotalPages
            End Get
        End Property

        Public ReadOnly Property PageInfo As String
            Get
                Return $"صفحة {CurrentPage} من {TotalPages} (إجمالي: {TotalRecords})"
            End Get
        End Property

        ' === Collections ===
        Public Property Leaves As ObservableCollection(Of EmployeeLeave)
        Public Property EmployeesList As ObservableCollection(Of Employee)
        Public Property FilteredEmployees As ObservableCollection(Of Employee)
        Public Property LeaveTypesList As ObservableCollection(Of LeaveType)
        Public Property FilteredLeaveTypes As ObservableCollection(Of LeaveType)
        Public Property StatusFiltersList As ObservableCollection(Of LeaveLookupOption)
        Public Property FilteredStatusFilters As ObservableCollection(Of LeaveLookupOption)

        ' === Search & Status Filter (Unified History Filter) ===
        Private _historySearchText As String = String.Empty
        Public Property HistorySearchText As String
            Get
                Return _historySearchText
            End Get
            Set(value As String)
                If SetProperty(_historySearchText, value) Then
                    OnPropertyChanged(NameOf(HasHistorySearch))
                    CurrentPage = 1
                    LoadLeaves()
                End If
            End Set
        End Property

        Public ReadOnly Property HasHistorySearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(HistorySearchText)
            End Get
        End Property

        Private _selectedStatusFilter As LeaveLookupOption
        Public Property SelectedStatusFilter As LeaveLookupOption
            Get
                Return _selectedStatusFilter
            End Get
            Set(value As LeaveLookupOption)
                If SetProperty(_selectedStatusFilter, value) Then
                    CurrentPage = 1
                    LoadLeaves()
                End If
            End Set
        End Property

        ' === Mode & Separation State ===
        Private _isEditMode As Boolean = False
        Public Property IsEditMode As Boolean
            Get
                Return _isEditMode
            End Get
            Set(value As Boolean)
                If SetProperty(_isEditMode, value) Then
                    NotifyStateChanged()
                End If
            End Set
        End Property

        Public ReadOnly Property ShowLeaveFormView As Boolean
            Get
                Return NewLeave Is Nothing OrElse NewLeave.LeaveID <= 0 OrElse NewLeave.IsDraft
            End Get
        End Property

        Public ReadOnly Property ShowResumptionView As Boolean
            Get
                Return NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 AndAlso Not NewLeave.IsDraft
            End Get
        End Property

        Public ReadOnly Property IsLeaveFieldsEditable As Boolean
            Get
                Return ShowLeaveFormView AndAlso ((NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 AndAlso CanEdit) OrElse ((NewLeave Is Nothing OrElse NewLeave.LeaveID <= 0) AndAlso CanAdd))
            End Get
        End Property

        Public ReadOnly Property IsResumptionEditable As Boolean
            Get
                Return SelectedLeave IsNot Nothing AndAlso SelectedLeave.IsApprovedOnly AndAlso CanEdit
            End Get
        End Property

        Public ReadOnly Property IsResumptionCompletedReadOnly As Boolean
            Get
                Return SelectedLeave IsNot Nothing AndAlso SelectedLeave.IsCompleted
            End Get
        End Property

        Public ReadOnly Property EditorStageSummary As String
            Get
                If NewLeave Is Nothing OrElse NewLeave.LeaveID <= 0 Then
                    Return "المرحلة 1: إنشاء طلب إجازة جديد (سيُحفظ كمسودة قابلة للتعديل والحذف قبل الاعتماد)"
                ElseIf NewLeave.IsDraft Then
                    Return $"المرحلة 1: تعديل مسودة الإجازة #{NewLeave.LeaveID} — يمكنك الحفظ أو الاعتماد النهائي أو الحذف"
                ElseIf NewLeave.IsApprovedOnly Then
                    Return $"المرحلة 2: إجازة معتمدة #{NewLeave.LeaveID} (مقفلة) — شاشة تسجيل مباشرة العمل للموظف"
                End If
                Return $"مغلقة نهائياً #{NewLeave.LeaveID}: تم اعتماد الإجازة ومباشرة العمل (قراءة وطباعة فقط)"
            End Get
        End Property

        Public ReadOnly Property ResumptionHeaderBadge As String
            Get
                If IsResumptionEditable Then
                    Return "⏳ إجازة معتمدة نهائياً — بانتظار تسجيل مباشرة العمل"
                End If
                Return "✅ تمت مباشرة العمل وإغلاق الإجازة نهائياً (قراءة فقط)"
            End Get
        End Property

        Public ReadOnly Property FormTitle As String
            Get
                If IsEditMode AndAlso NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 Then
                    Return $"✏️ تعديل مسودة الإجازة (#{NewLeave.LeaveID})"
                End If
                Return "🏖️ تسجيل طلب إجازة جديدة (مسودة)"
            End Get
        End Property

        Public ReadOnly Property SaveButtonTag As String
            Get
                If NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 Then
                    Return "حفظ تعديلات مسودة الإجازة"
                End If
                Return "حفظ طلب الإجازة كمسودة (المرحلة الأولى)"
            End Get
        End Property

        ' === Permissions & Validation-Driven Button Visibility (Rule 7.7) ===
        Public ReadOnly Property CanAdd As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd
            End Get
        End Property

        Public ReadOnly Property CanEdit As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit
            End Get
        End Property

        Public ReadOnly Property CanDelete As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanDelete
            End Get
        End Property

        Public ReadOnly Property CanPrint As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint
            End Get
        End Property

        Public ReadOnly Property CanNewVisible As Boolean
            Get
                Return CanAdd
            End Get
        End Property

        Public ReadOnly Property CanSaveDraftVisible As Boolean
            Get
                Return ShowLeaveFormView AndAlso IsLeaveFieldsEditable
            End Get
        End Property

        Public ReadOnly Property CanApproveVisible As Boolean
            Get
                Return NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 AndAlso NewLeave.IsDraft AndAlso CanEdit
            End Get
        End Property

        Public ReadOnly Property CanDeleteDraftVisible As Boolean
            Get
                Return NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 AndAlso NewLeave.IsDraft AndAlso CanDelete
            End Get
        End Property

        Public ReadOnly Property CanPrintLeaveVisible As Boolean
            Get
                Return NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 AndAlso CanPrint
            End Get
        End Property

        Public ReadOnly Property CanPrintCommencementVisible As Boolean
            Get
                Return NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 AndAlso NewLeave.IsCompleted AndAlso CanPrint
            End Get
        End Property

        Public ReadOnly Property CanRecordResumptionVisible As Boolean
            Get
                Return SelectedLeave IsNot Nothing AndAlso SelectedLeave.IsApprovedOnly AndAlso CanEdit
            End Get
        End Property

        Public ReadOnly Property CanSaveLeave As Boolean
            Get
                Return CanSaveDraftVisible
            End Get
        End Property

        Public ReadOnly Property CanRecordResumption As Boolean
            Get
                Return CanRecordResumptionVisible
            End Get
        End Property

        ' === Employee & Leave Type Searchable Selections ===
        Private _selectedEmployeeForLeave As Employee
        Public Property SelectedEmployeeForLeave As Employee
            Get
                Return _selectedEmployeeForLeave
            End Get
            Set(value As Employee)
                If SetProperty(_selectedEmployeeForLeave, value) Then
                    If value IsNot Nothing Then
                        If NewLeave IsNot Nothing AndAlso ShowLeaveFormView Then
                            NewLeave.EmployeeID = value.EmployeeID
                            NewLeave.EmployeeName = value.FullName
                            NewLeave.EmployeeCode = value.EmployeeCode
                            NewLeave.Department = value.Department
                        End If
                        LoadLeaveBalance(value.EmployeeID)
                        If ShowLeaveFormView AndAlso Not _isSelectingFromHistory Then
                            RecalculateSettlementContext()
                        End If
                    Else
                        If NewLeave IsNot Nothing AndAlso ShowLeaveFormView Then
                            NewLeave.EmployeeID = 0
                            NewLeave.SettlementLeaveBalanceDays = 0
                            ClearSettlementAmounts(NewLeave)
                        End If
                        AccruedDays = 0
                        UsedDays = 0
                        RemainingBalance = 0
                    End If
                End If
            End Set
        End Property

        Private _selectedLeaveType As LeaveType
        Public Property SelectedLeaveType As LeaveType
            Get
                Return _selectedLeaveType
            End Get
            Set(value As LeaveType)
                If SetProperty(_selectedLeaveType, value) Then
                    If value IsNot Nothing AndAlso NewLeave IsNot Nothing AndAlso ShowLeaveFormView Then
                        NewLeave.LeaveTypeID = value.LeaveTypeID
                        NewLeave.LeaveTypeName = value.TypeName
                        NewLeave.RequiresSettlement = value.RequiresSettlement
                        NewLeave.IsPaid = value.IsPaid
                        NewLeave.ActiveSettings = ActiveSettings
                        If Not _isSelectingFromHistory Then
                            RecalculateSettlementContext()
                        End If
                    End If
                End If
            End Set
        End Property

        Private _selectedLeave As EmployeeLeave
        Public Property SelectedLeave As EmployeeLeave
            Get
                Return _selectedLeave
            End Get
            Set(value As EmployeeLeave)
                If SetProperty(_selectedLeave, value) Then
                    If value IsNot Nothing Then
                        LoadSelectedLeaveDetails(value)
                    End If
                End If
            End Set
        End Property

        Private _newLeave As EmployeeLeave
        Public Property NewLeave As EmployeeLeave
            Get
                Return _newLeave
            End Get
            Set(value As EmployeeLeave)
                Dim prev = _newLeave
                If SetProperty(_newLeave, value) Then
                    If prev IsNot Nothing Then
                        RemoveHandler prev.PropertyChanged, AddressOf OnNewLeavePropertyChanged
                    End If
                    If _newLeave IsNot Nothing Then
                        _newLeave.ActiveSettings = ActiveSettings
                        AddHandler _newLeave.PropertyChanged, AddressOf OnNewLeavePropertyChanged
                    End If
                    NotifyStateChanged()
                End If
            End Set
        End Property

        Private Sub OnNewLeavePropertyChanged(sender As Object, e As System.ComponentModel.PropertyChangedEventArgs)
            If _isSelectingFromHistory OrElse Not ShowLeaveFormView Then Return
            If e.PropertyName = NameOf(EmployeeLeave.StartDate) OrElse e.PropertyName = NameOf(EmployeeLeave.EndDate) Then
                RecalculateSettlementContext()
            End If
        End Sub

        ' === Resumption Properties ===
        Private _resumptionActualDate As DateTime = DateTime.Today
        Public Property ResumptionActualDate As DateTime
            Get
                Return _resumptionActualDate
            End Get
            Set(value As DateTime)
                If SetProperty(_resumptionActualDate, value) Then
                    CalculateResumptionDelay()
                End If
            End Set
        End Property

        Private _resumptionNotes As String
        Public Property ResumptionNotes As String
            Get
                Return _resumptionNotes
            End Get
            Set(value As String)
                SetProperty(_resumptionNotes, value)
            End Set
        End Property

        Private _delayDaysCount As Integer = 0
        Public Property DelayDaysCount As Integer
            Get
                Return _delayDaysCount
            End Get
            Set(value As Integer)
                SetProperty(_delayDaysCount, Math.Max(0, value))
            End Set
        End Property

        ' === Employee Leave Balance Properties ===
        Private _accruedDays As Decimal = 0
        Public Property AccruedDays As Decimal
            Get
                Return _accruedDays
            End Get
            Set(value As Decimal)
                SetProperty(_accruedDays, value)
            End Set
        End Property

        Private _usedDays As Integer = 0
        Public Property UsedDays As Integer
            Get
                Return _usedDays
            End Get
            Set(value As Integer)
                SetProperty(_usedDays, value)
            End Set
        End Property

        Private _remainingBalance As Decimal = 0
        Public Property RemainingBalance As Decimal
            Get
                Return _remainingBalance
            End Get
            Set(value As Decimal)
                SetProperty(_remainingBalance, value)
            End Set
        End Property

        ' === Commands ===
        Public Property NextPageCommand As ICommand
        Public Property PreviousPageCommand As ICommand
        Public Property NewLeaveCommand As ICommand
        Public Property SaveLeaveCommand As ICommand
        Public Property ApproveLeaveCommand As ICommand
        Public Property DeleteLeaveCommand As ICommand
        Public Property RecordResumptionCommand As ICommand
        Public Property PrintLeaveCommand As ICommand
        Public Property PrintCommencementCommand As ICommand
        Public Property RefreshCommand As ICommand
        Public Property ClearSearchCommand As ICommand
        Public Property ManageLeaveTypesCommand As ICommand
        Public Property RecalculateSettlementCommand As ICommand
        Public Property OpenPayrollSettingsCommand As ICommand

        ' === Events ===
        Public Event RequestClearDropdown As Action
        Public Event RequestExpandSidePanel As Action
        Public Event SyncDropdownsRequested As EventHandler

        Public Sub New()
            Leaves = New ObservableCollection(Of EmployeeLeave)()
            EmployeesList = New ObservableCollection(Of Employee)()
            FilteredEmployees = New ObservableCollection(Of Employee)()
            LeaveTypesList = New ObservableCollection(Of LeaveType)()
            FilteredLeaveTypes = New ObservableCollection(Of LeaveType)()
            StatusFiltersList = New ObservableCollection(Of LeaveLookupOption) From {
                New LeaveLookupOption With {.Key = "ALL", .DisplayText = "الكل (جميع الحالات)"},
                New LeaveLookupOption With {.Key = "Draft", .DisplayText = "🕒 مسودات غير معتمدة"},
                New LeaveLookupOption With {.Key = "Approved", .DisplayText = "⏳ معتمدة (بانتظار المباشرة)"},
                New LeaveLookupOption With {.Key = "Completed", .DisplayText = "✓ تمت المباشرة وأُغلقت"}
            }
            FilteredStatusFilters = New ObservableCollection(Of LeaveLookupOption)(StatusFiltersList)
            _selectedStatusFilter = StatusFiltersList.First()

            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            NewLeaveCommand = New RelayCommand(AddressOf ExecuteNewLeave, Function() CanNewVisible)
            SaveLeaveCommand = New RelayCommand(AddressOf SaveLeave, Function() CanSaveDraftVisible)
            ApproveLeaveCommand = New RelayCommand(AddressOf ApproveLeave, AddressOf CanExecuteApprove)
            DeleteLeaveCommand = New RelayCommand(AddressOf DeleteLeave, AddressOf CanExecuteDelete)
            RecordResumptionCommand = New RelayCommand(AddressOf RecordResumption, Function() CanRecordResumptionVisible)
            PrintLeaveCommand = New RelayCommand(AddressOf PrintLeave, AddressOf CanExecutePrintLeave)
            PrintCommencementCommand = New RelayCommand(AddressOf PrintCommencement, AddressOf CanExecutePrintCommencement)
            RefreshCommand = New RelayCommand(Sub()
                                                  LoadEmployeesForDropdown()
                                                  LoadLeaves()
                                              End Sub)
            ClearSearchCommand = New RelayCommand(Sub() HistorySearchText = String.Empty, Function() HasHistorySearch)
            ManageLeaveTypesCommand = New RelayCommand(AddressOf OpenLeaveTypesManager, Function() CanCustomizeLeaveTypes)
            RecalculateSettlementCommand = New RelayCommand(Sub() RecalculateSettlementContext(), Function() IsLeaveFieldsEditable AndAlso NewLeave IsNot Nothing AndAlso NewLeave.RequiresSettlement)
            OpenPayrollSettingsCommand = New RelayCommand(Sub() Helpers.SetupReadinessHub.RequestNavigation("HRSettings", 0), Function() CanCustomizeLeaveTypes)

            LoadPermissions("HRLeaves")
            ResetNewLeave()
            LoadInitialData()
            LoadLeaves()
        End Sub

        Public Shadows Sub LoadPermissions(formName As String)
            MyBase.LoadPermissions(formName)
            If Services.Session.CurrentUser Is Nothing Then
                _canCustomizeLeaveTypes = True
            Else
                Dim permService As New Services.PermissionService()
                Dim p = permService.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "HRSettings")
                _canCustomizeLeaveTypes = (p Is Nothing OrElse p.CanEdit)
            End If
            OnPropertyChanged(NameOf(CanCustomizeLeaveTypes))
            NotifyStateChanged()
        End Sub

        Public Sub FilterEmployees(searchText As String)
            If EmployeesList Is Nothing Then Return
            Dim terms = SearchFilterHelper.ParseSearchTerms(searchText)
            FilteredEmployees.Clear()
            For Each emp In EmployeesList
                If SearchFilterHelper.MatchesSearchTerms(terms, emp.FullName, emp.EmployeeCode, emp.DisplayText, emp.Department) Then
                    FilteredEmployees.Add(emp)
                End If
            Next
        End Sub

        Public Sub FilterLeaveTypes(searchText As String)
            If LeaveTypesList Is Nothing Then Return
            Dim q = If(searchText, String.Empty).Trim().ToLower()
            FilteredLeaveTypes.Clear()
            For Each lt In LeaveTypesList
                If String.IsNullOrEmpty(q) OrElse (lt.TypeName IsNot Nothing AndAlso lt.TypeName.ToLower().Contains(q)) Then
                    FilteredLeaveTypes.Add(lt)
                End If
            Next
        End Sub

        Public Sub FilterStatusOptions(searchText As String)
            If StatusFiltersList Is Nothing Then Return
            Dim q = If(searchText, String.Empty).Trim().ToLower()
            FilteredStatusFilters.Clear()
            For Each opt In StatusFiltersList
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.ToLower().Contains(q) Then
                    FilteredStatusFilters.Add(opt)
                End If
            Next
        End Sub

        Private Sub LoadEmployeesForDropdown()
            Try
                Dim res = _hrService.GetEmployeesPaged(1, 2000, Nothing, Nothing, Nothing)
                Dim emps = If(res.Data, New List(Of Employee)()).
                    Where(Function(e) e IsNot Nothing AndAlso
                                      Not String.Equals(e.Status, "Terminated", StringComparison.OrdinalIgnoreCase) AndAlso
                                      Not String.Equals(e.Status, "Resigned", StringComparison.OrdinalIgnoreCase)).
                    OrderBy(Function(e) e.FullName).
                    ToList()

                EmployeesList.Clear()
                FilteredEmployees.Clear()
                For Each e In emps
                    EmployeesList.Add(e)
                    FilteredEmployees.Add(e)
                Next
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.EmpLoadError, "HRLeavesViewModel")
            End Try
        End Sub

        Private Sub LoadInitialData()
            Try
                ActiveSettings = If(_hrService.GetPayrollSettings(), New PayrollSettings())
                If NewLeave IsNot Nothing Then NewLeave.ActiveSettings = ActiveSettings
            Catch
                ActiveSettings = New PayrollSettings()
            End Try

            LoadEmployeesForDropdown()
            Try
                Dim types = _hrService.GetLeaveTypes()
                LeaveTypesList.Clear()
                FilteredLeaveTypes.Clear()
                For Each t In types
                    LeaveTypesList.Add(t)
                    FilteredLeaveTypes.Add(t)
                Next

                If LeaveTypesList.Any() Then
                    If NewLeave IsNot Nothing AndAlso NewLeave.LeaveTypeID <= 0 Then
                        Dim defType = LeaveTypesList.First()
                        NewLeave.LeaveTypeID = defType.LeaveTypeID
                        NewLeave.LeaveTypeName = defType.TypeName
                        NewLeave.RequiresSettlement = defType.RequiresSettlement
                        NewLeave.IsPaid = defType.IsPaid
                    End If
                    _selectedLeaveType = LeaveTypesList.FirstOrDefault(Function(x) NewLeave IsNot Nothing AndAlso x.LeaveTypeID = NewLeave.LeaveTypeID)
                    OnPropertyChanged(NameOf(SelectedLeaveType))
                End If
                RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
            Catch
            End Try
        End Sub

        Private Sub OpenLeaveTypesManager(parameter As Object)
            Try
                Dim prevTypeId = If(SelectedLeaveType IsNot Nothing, SelectedLeaveType.LeaveTypeID, 0)
                Dim ownerWin = Application.Current.Windows.OfType(Of Window)().FirstOrDefault(Function(w) w.IsActive)
                Dim win As New Views.HRLeaveTypesWindow()
                If ownerWin IsNot Nothing Then win.Owner = ownerWin
                win.ShowDialog()
                If win.HasChanges Then
                    Dim types = _hrService.GetLeaveTypes()
                    LeaveTypesList.Clear()
                    FilteredLeaveTypes.Clear()
                    For Each t In types
                        LeaveTypesList.Add(t)
                        FilteredLeaveTypes.Add(t)
                    Next
                    Dim matched = LeaveTypesList.FirstOrDefault(Function(t) t.LeaveTypeID = prevTypeId)
                    If matched Is Nothing Then matched = LeaveTypesList.FirstOrDefault()
                    SelectedLeaveType = matched
                    RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر فتح شاشة تخصيص أنواع الإجازات", NameOf(HRLeavesViewModel))
            End Try
        End Sub

        Public Sub RecalculateSettlementContext()
            If NewLeave Is Nothing OrElse Not ShowLeaveFormView Then Return
            NewLeave.ActiveSettings = ActiveSettings
            NewLeave.SettlementLeaveBalanceDays = RemainingBalance

            If NewLeave.EmployeeID <= 0 OrElse NewLeave.LeaveTypeID <= 0 OrElse NewLeave.EndDate < NewLeave.StartDate Then
                ClearSettlementAmounts(NewLeave)
                Return
            End If

            Try
                Dim ctx = _hrService.GetLeaveSettlementContext(NewLeave.EmployeeID, NewLeave.LeaveTypeID, NewLeave.StartDate, NewLeave.EndDate)
                If ctx Is Nothing Then Return

                RemainingBalance = ctx.RemainingBalanceDays

                NewLeave.BeginSettlementHydration()
                NewLeave.RequiresSettlement = ctx.RequiresSettlement
                NewLeave.IsPaid = ctx.IsPaid
                NewLeave.SettlementLeaveBalanceDays = ctx.RemainingBalanceDays

                If ctx.RequiresSettlement Then
                    NewLeave.SettlementBasicSalary = ctx.BasicSalary
                    NewLeave.SettlementAllowances = ctx.Allowances
                    NewLeave.SettlementGrossWorkDays = ctx.GrossWorkDays
                    NewLeave.SettlementAbsenceDays = ctx.AbsenceDays
                    NewLeave.SettlementAbsenceAmount = ctx.AbsenceAmount
                    NewLeave.SettlementOvertimeHours = ctx.OvertimeHours
                    NewLeave.SettlementOvertimeAmount = ctx.OvertimeAmount
                    NewLeave.SettlementDelayDeductions = ctx.DelayDeductions
                    NewLeave.SettlementWorkedBasicAmount = ctx.WorkedBasicAmount
                    NewLeave.SettlementWorkedAllowancesAmount = ctx.WorkedAllowancesAmount
                    NewLeave.SettlementPaidLeaveDays = ctx.PaidLeaveDays
                    NewLeave.SettlementLeaveAllowanceAmount = ctx.LeaveAllowanceAmount
                Else
                    ClearSettlementAmounts(NewLeave)
                End If
                NewLeave.EndSettlementHydration()
            Catch ex As Exception
                Errors.SnapMessageService.ShowWarning("تعذر احتساب بيانات تصفية الإجازة: " & ex.Message, Errors.SystemMessages.Common.DefaultWarningTitle, NameOf(HRLeavesViewModel))
            End Try
        End Sub

        Private Shared Sub ClearSettlementAmounts(target As EmployeeLeave)
            If target Is Nothing Then Return
            target.BeginSettlementHydration()
            target.SettlementBasicSalary = 0
            target.SettlementAllowances = 0
            target.SettlementGrossWorkDays = 0
            target.SettlementAbsenceDays = 0
            target.SettlementAbsenceAmount = 0
            target.SettlementOvertimeHours = 0
            target.SettlementOvertimeAmount = 0
            target.SettlementDelayDeductions = 0
            target.SettlementWorkedBasicAmount = 0
            target.SettlementWorkedAllowancesAmount = 0
            target.SettlementAdvancesDeductions = 0
            target.SettlementPaidLeaveDays = 0
            target.SettlementLeaveAllowanceAmount = 0
            target.SettlementNetAmount = 0
            target.EndSettlementHydration()
        End Sub

        Private Sub LoadLeaves()
            Try
                Dim statusKey As String = If(SelectedStatusFilter IsNot Nothing, SelectedStatusFilter.Key, "ALL")
                Dim result = _hrService.GetLeavesPaged(CurrentPage, PageSize, Nothing, statusKey, HistorySearchText)
                Leaves.Clear()
                For Each l In result.Data
                    l.CanApprovePermission = CanEdit
                    l.CanDeletePermission = CanDelete
                    l.CanPrintPermission = CanPrint
                    Leaves.Add(l)
                Next
                TotalRecords = result.TotalCount
                NotifyPaginationChanged()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.LeaveLoadError)
            End Try
        End Sub

        Public Sub LoadLeaveBalance(employeeID As Integer)
            If employeeID <= 0 Then Return
            Try
                Dim bal = _hrService.GetLeaveBalance(employeeID)
                AccruedDays = bal.AccruedDays
                UsedDays = bal.UsedDays
                RemainingBalance = bal.RemainingBalance
            Catch
            End Try
        End Sub

        Private Sub ResetNewLeave()
            Dim defaultType = LeaveTypesList?.FirstOrDefault()
            NewLeave = New EmployeeLeave With {
                .LeaveID = 0,
                .StartDate = DateTime.Today.AddDays(1),
                .EndDate = DateTime.Today.AddDays(7),
                .ExpectedReturnDate = DateTime.Today.AddDays(8),
                .DaysCount = 7,
                .Status = "Draft",
                .Reason = String.Empty,
                .LeaveTypeID = If(defaultType IsNot Nothing, defaultType.LeaveTypeID, 0),
                .LeaveTypeName = If(defaultType IsNot Nothing, defaultType.TypeName, String.Empty),
                .RequiresSettlement = If(defaultType IsNot Nothing, defaultType.RequiresSettlement, False),
                .IsPaid = If(defaultType IsNot Nothing, defaultType.IsPaid, True),
                .ActiveSettings = ActiveSettings
            }
            _selectedLeaveType = defaultType
            OnPropertyChanged(NameOf(SelectedLeaveType))
        End Sub

        Public Sub ExecuteNewLeave(parameter As Object)
            _selectedLeave = Nothing
            OnPropertyChanged(NameOf(SelectedLeave))

            IsEditMode = False
            ResetNewLeave()

            _selectedEmployeeForLeave = Nothing
            OnPropertyChanged(NameOf(SelectedEmployeeForLeave))
            If parameter IsNot Nothing OrElse EmployeesList.Count = 0 Then
                LoadEmployeesForDropdown()
            Else
                FilterEmployees(String.Empty)
            End If
            FilterLeaveTypes(String.Empty)

            AccruedDays = 0
            UsedDays = 0
            RemainingBalance = 0

            ResumptionActualDate = DateTime.Today
            ResumptionNotes = String.Empty
            DelayDaysCount = 0

            NotifyStateChanged()
            RaiseEvent RequestClearDropdown()
            RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
            RaiseEvent RequestExpandSidePanel()
            If parameter IsNot Nothing Then
                Errors.SnapMessageService.ShowInfo(Errors.SystemMessages.HR.LeaveNewCleared, "طلب إجازة جديد")
            End If
        End Sub

        Private Sub LoadSelectedLeaveDetails(leave As EmployeeLeave)
            If leave Is Nothing OrElse _isSelectingFromHistory Then Return
            _isSelectingFromHistory = True
            Try
                IsEditMode = True

                ' 1. Sync Employee in Dropdown
                FilterEmployees(String.Empty)
                Dim emp = EmployeesList.FirstOrDefault(Function(e) e.EmployeeID = leave.EmployeeID)
                If emp Is Nothing AndAlso leave.EmployeeID > 0 Then
                    emp = _hrService.GetEmployeeById(leave.EmployeeID)
                    If emp IsNot Nothing Then
                        EmployeesList.Add(emp)
                        FilteredEmployees.Add(emp)
                    End If
                End If
                _selectedEmployeeForLeave = emp
                OnPropertyChanged(NameOf(SelectedEmployeeForLeave))

                ' 2. Sync Leave Type
                FilterLeaveTypes(String.Empty)
                _selectedLeaveType = LeaveTypesList.FirstOrDefault(Function(lt) lt.LeaveTypeID = leave.LeaveTypeID)
                OnPropertyChanged(NameOf(SelectedLeaveType))

                ' 3. Populate Leave Model (Triggers ShowLeaveFormView vs ShowResumptionView separation)
                Dim model As New EmployeeLeave With {
                    .ActiveSettings = ActiveSettings,
                    .LeaveID = leave.LeaveID,
                    .EmployeeID = leave.EmployeeID,
                    .EmployeeCode = leave.EmployeeCode,
                    .EmployeeName = leave.EmployeeName,
                    .Department = leave.Department,
                    .LeaveTypeID = leave.LeaveTypeID,
                    .LeaveTypeName = leave.LeaveTypeName,
                    .StartDate = leave.StartDate,
                    .EndDate = leave.EndDate,
                    .DaysCount = leave.DaysCount,
                    .Reason = leave.Reason,
                    .Status = leave.Status,
                    .ExpectedReturnDate = leave.ExpectedReturnDate,
                    .ActualReturnDate = leave.ActualReturnDate,
                    .ResumptionDate = leave.ResumptionDate,
                    .DelayDays = leave.DelayDays,
                    .ResumptionNotes = leave.ResumptionNotes,
                    .ApprovedBy = leave.ApprovedBy,
                    .CreatedAt = leave.CreatedAt,
                    .UserID = leave.UserID,
                    .UserName = leave.UserName,
                    .DeviceName = leave.DeviceName,
                    .ApprovedAt = leave.ApprovedAt,
                    .UpdatedAt = leave.UpdatedAt,
                    .JournalID = leave.JournalID
                }
                model.BeginSettlementHydration()
                model.RequiresSettlement = leave.RequiresSettlement
                model.IsPaid = leave.IsPaid
                model.SettlementBasicSalary = leave.SettlementBasicSalary
                model.SettlementAllowances = leave.SettlementAllowances
                model.SettlementGrossWorkDays = leave.SettlementGrossWorkDays
                model.SettlementAbsenceDays = leave.SettlementAbsenceDays
                model.SettlementAbsenceAmount = leave.SettlementAbsenceAmount
                model.SettlementOvertimeHours = leave.SettlementOvertimeHours
                model.SettlementOvertimeAmount = leave.SettlementOvertimeAmount
                model.SettlementDelayDeductions = leave.SettlementDelayDeductions
                model.SettlementWorkedBasicAmount = leave.SettlementWorkedBasicAmount
                model.SettlementWorkedAllowancesAmount = leave.SettlementWorkedAllowancesAmount
                model.SettlementAdvancesDeductions = leave.SettlementAdvancesDeductions
                model.SettlementLeaveBalanceDays = leave.SettlementLeaveBalanceDays
                model.SettlementPaidLeaveDays = leave.SettlementPaidLeaveDays
                model.SettlementLeaveAllowanceAmount = leave.SettlementLeaveAllowanceAmount
                model.EndSettlementHydration()
                NewLeave = model

                ' 4. Populate Resumption Fields (only visible when Approved/Completed)
                _resumptionActualDate = If(leave.ActualReturnDate.HasValue, leave.ActualReturnDate.Value, If(leave.ResumptionDate.HasValue, leave.ResumptionDate.Value, DateTime.Today))
                OnPropertyChanged(NameOf(ResumptionActualDate))
                ResumptionNotes = If(leave.ResumptionNotes, String.Empty)
                If leave.IsCompleted Then
                    DelayDaysCount = leave.DelayDays
                Else
                    CalculateResumptionDelay()
                End If

                ' 5. Load Balance
                LoadLeaveBalance(leave.EmployeeID)

                ' 6. Notify UI, sync SearchableDropdown display texts & expand panel
                NotifyStateChanged()
                RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
                RaiseEvent RequestExpandSidePanel()
            Finally
                _isSelectingFromHistory = False
            End Try
        End Sub

        Private Sub SaveLeave(parameter As Object)
            If NewLeave Is Nothing OrElse NewLeave.EmployeeID <= 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveSelectEmployee, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            If NewLeave.LeaveTypeID <= 0 Then
                Errors.SnapMessageService.ShowWarning("يرجى اختيار نوع الإجازة أولاً.", Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            If NewLeave.EndDate < NewLeave.StartDate Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveEndBeforeStart, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            Dim isUpdate = (NewLeave.LeaveID > 0)
            If isUpdate AndAlso Not NewLeave.IsDraft Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveAlreadyLocked, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If
            If isUpdate AndAlso Not CanEdit Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveNoEditPerm, Errors.SystemMessages.Common.InsufficientPermissionsTitle, "HRLeavesViewModel")
                Return
            End If
            If Not isUpdate AndAlso Not CanAdd Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveNoAddPerm, Errors.SystemMessages.Common.InsufficientPermissionsTitle, "HRLeavesViewModel")
                Return
            End If

            NewLeave.DaysCount = Math.Max(1, CInt((NewLeave.EndDate.Date - NewLeave.StartDate.Date).TotalDays) + 1)
            NewLeave.ExpectedReturnDate = NewLeave.EndDate.Date.AddDays(1)
            NewLeave.Status = "Draft"
            NewLeave.UserID = Session.CurrentUser?.UserID
            NewLeave.UserName = If(Session.CurrentUser?.Username, "Admin")
            NewLeave.DeviceName = Environment.MachineName

            Try
                Dim savedId = _hrService.SaveLeave(NewLeave)
                NewLeave.LeaveID = savedId

                If isUpdate Then
                    Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.LeaveUpdatedSuccess, "حفظ مسودة الإجازة")
                Else
                    Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.LeaveCreatedSuccess, "حفظ مسودة الإجازة")
                End If

                LoadLeaves()
                LoadLeaveBalance(NewLeave.EmployeeID)

                Dim savedItem = Leaves.FirstOrDefault(Function(l) l.LeaveID = savedId)
                If savedItem IsNot Nothing Then
                    SelectedLeave = savedItem
                Else
                    NotifyStateChanged()
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.LeaveSaveError)
            End Try
        End Sub

        Private Function CanExecuteApprove(parameter As Object) As Boolean
            Dim target = ResolveTargetLeave(parameter)
            Return target IsNot Nothing AndAlso target.LeaveID > 0 AndAlso target.IsDraft AndAlso CanEdit
        End Function

        Private Sub ApproveLeave(parameter As Object)
            Dim target = ResolveTargetLeave(parameter)
            If target Is Nothing OrElse target.LeaveID <= 0 Then Return

            If Not target.IsDraft Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveAlreadyLocked, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            If Not CanEdit Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveNoEditPerm, Errors.SystemMessages.Common.InsufficientPermissionsTitle, "HRLeavesViewModel")
                Return
            End If

            Dim msg = $"هل أنت متأكد من الاعتماد النهائي لطلب الإجازة رقم #{target.LeaveID} للموظف ({target.EmployeeName})؟" & Environment.NewLine &
                      "• مدة الإجازة: " & $"{target.StartDate:yyyy/MM/dd} إلى {target.EndDate:yyyy/MM/dd} ({target.DaysCount} يوم)." & Environment.NewLine &
                      If(target.RequiresSettlement,
                         $"• إجمالي التصفية المالية المستحقة: {target.SettlementNetAmount:N3} (بدل إجازة {target.SettlementPaidLeaveDays:N1} يوم + صافي راتب الفترة {target.SettlementWorkedNetSalary:N3} - السلف {target.SettlementAdvancesDeductions:N3})." & Environment.NewLine,
                         String.Empty) &
                      "• تنبيه: بعد الاعتماد النهائي لن يمكن تعديل بيانات الإجازة أو حذفها، وستُفعّل مباشرة في الحضور والرواتب والربط المحاسبي وتظهر شاشة مباشرة العمل."
            If Not Errors.SnapMessageService.Confirm(msg, "تأكيد الاعتماد النهائي للإجازة") Then Return

            Try
                _hrService.ApproveLeave(
                    target.LeaveID,
                    If(Session.CurrentUser?.Username, "Admin"),
                    Session.CurrentUser?.UserID,
                    Environment.MachineName)

                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.LeaveApproveSuccess, "اعتماد الإجازة نهائياً")

                Dim curId = target.LeaveID
                LoadInitialData()
                LoadLeaves()

                Dim updated = Leaves.FirstOrDefault(Function(l) l.LeaveID = curId)
                If updated IsNot Nothing Then
                    SelectedLeave = updated
                ElseIf NewLeave IsNot Nothing AndAlso NewLeave.LeaveID = curId Then
                    NewLeave.Status = "Approved"
                    NotifyStateChanged()
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.LeaveApproveError)
            End Try
        End Sub

        Private Function CanExecuteDelete(parameter As Object) As Boolean
            Dim target = ResolveTargetLeave(parameter)
            Return target IsNot Nothing AndAlso target.LeaveID > 0 AndAlso target.IsDraft AndAlso CanDelete
        End Function

        Private Sub DeleteLeave(parameter As Object)
            Dim target = ResolveTargetLeave(parameter)
            If target Is Nothing OrElse target.LeaveID <= 0 Then Return

            If Not target.IsDraft Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveAlreadyLocked, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            If Not CanDelete Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Common.InsufficientPermissionsTitle, Errors.SystemMessages.Common.InsufficientPermissionsTitle, "HRLeavesViewModel")
                Return
            End If

            If Not Errors.SnapMessageService.Confirm($"هل تريد حذف مسودة طلب الإجازة رقم #{target.LeaveID} للموظف ({target.EmployeeName}) نهائياً؟", "تأكيد حذف المسودة") Then
                Return
            End If

            Try
                Dim deletedId = target.LeaveID
                _hrService.DeleteLeave(deletedId)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.LeaveDeleteSuccess, "حذف المسودة")
                LoadLeaves()
                If NewLeave IsNot Nothing AndAlso NewLeave.LeaveID = deletedId Then
                    ExecuteNewLeave(Nothing)
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.LeaveDeleteError)
            End Try
        End Sub

        Private Sub CalculateResumptionDelay()
            If SelectedLeave Is Nothing Then Return
            Dim diff = CInt((ResumptionActualDate.Date - SelectedLeave.ExpectedReturnDate.Date).TotalDays)
            DelayDaysCount = Math.Max(0, diff)
        End Sub

        Private Sub RecordResumption(parameter As Object)
            If SelectedLeave Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveSelectRecord, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            If Not SelectedLeave.IsApprovedOnly Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveResumptionNotApproved, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            If Not CanEdit Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveNoResumptionPerm, Errors.SystemMessages.Common.InsufficientPermissionsTitle, "HRLeavesViewModel")
                Return
            End If

            If ResumptionActualDate.Date < SelectedLeave.StartDate.Date Then
                Errors.SnapMessageService.ShowWarning("تاريخ مباشرة العمل لا يمكن أن يسبق تاريخ بداية الإجازة.", Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If

            Dim confirmMsg = $"هل تريد اعتماد مباشرة العمل للموظف ({SelectedLeave.EmployeeName}) عن الإجازة رقم #{SelectedLeave.LeaveID}؟" & Environment.NewLine &
                             $"• تاريخ المباشرة الفعلي: {ResumptionActualDate:yyyy/MM/dd} | أيام التأخير: {DelayDaysCount} يوم" & Environment.NewLine &
                             "• بعد تسجيل المباشرة ستُغلق الإجازة نهائياً وتعود حالة الموظف إلى نشط."
            If Not Errors.SnapMessageService.Confirm(confirmMsg, "تأكيد اعتماد مباشرة العمل") Then Return

            Try
                _hrService.RecordResumption(
                    SelectedLeave.LeaveID,
                    ResumptionActualDate,
                    ResumptionActualDate,
                    ResumptionNotes,
                    DelayDaysCount,
                    Session.CurrentUser?.UserID,
                    If(Session.CurrentUser?.Username, "Admin"),
                    Environment.MachineName)

                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.LeaveResumptionSuccess, "مباشرة العمل")
                Dim curId = SelectedLeave.LeaveID
                LoadInitialData()
                LoadLeaves()
                SelectedLeave = Leaves.FirstOrDefault(Function(l) l.LeaveID = curId)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.LeaveResumptionError)
            End Try
        End Sub

        Private Function CanExecutePrintLeave(parameter As Object) As Boolean
            Dim target = ResolveTargetLeave(parameter)
            Return target IsNot Nothing AndAlso target.LeaveID > 0 AndAlso CanPrint
        End Function

        Private Sub PrintLeave(parameter As Object)
            Dim l = ResolveTargetLeave(parameter)
            If l Is Nothing OrElse l.LeaveID <= 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveSelectToPrint, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If
            Dim emp = _hrService.GetEmployeeById(l.EmployeeID)
            Dim bal = _hrService.GetLeaveBalance(l.EmployeeID)
            _printer.PrintLeaveApplication(emp, l, bal.RemainingBalance)
        End Sub

        Private Function CanExecutePrintCommencement(parameter As Object) As Boolean
            Dim target = ResolveTargetLeave(parameter)
            Return target IsNot Nothing AndAlso target.LeaveID > 0 AndAlso target.IsCompleted AndAlso CanPrint
        End Function

        Private Sub PrintCommencement(parameter As Object)
            Dim l = ResolveTargetLeave(parameter)
            If l Is Nothing OrElse l.LeaveID <= 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.LeaveSelectForCommencement, Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If
            If Not l.IsCompleted Then
                Errors.SnapMessageService.ShowWarning("لم يتم تسجيل مباشرة العمل لهذه الإجازة بعد.", Errors.SystemMessages.Common.DefaultWarningTitle, "HRLeavesViewModel")
                Return
            End If
            Dim emp = _hrService.GetEmployeeById(l.EmployeeID)
            _printer.PrintJobCommencement(emp, l, l.ResumptionNotes)
        End Sub

        Private Function ResolveTargetLeave(parameter As Object) As EmployeeLeave
            Dim passed = TryCast(parameter, EmployeeLeave)
            If passed IsNot Nothing Then Return passed
            If NewLeave IsNot Nothing AndAlso NewLeave.LeaveID > 0 Then Return NewLeave
            Return SelectedLeave
        End Function

        Private Sub NotifyStateChanged()
            OnPropertyChanged(NameOf(IsEditMode))
            OnPropertyChanged(NameOf(ShowLeaveFormView))
            OnPropertyChanged(NameOf(ShowResumptionView))
            OnPropertyChanged(NameOf(IsLeaveFieldsEditable))
            OnPropertyChanged(NameOf(IsResumptionEditable))
            OnPropertyChanged(NameOf(IsResumptionCompletedReadOnly))
            OnPropertyChanged(NameOf(EditorStageSummary))
            OnPropertyChanged(NameOf(ResumptionHeaderBadge))
            OnPropertyChanged(NameOf(FormTitle))
            OnPropertyChanged(NameOf(SaveButtonTag))
            OnPropertyChanged(NameOf(CanAdd))
            OnPropertyChanged(NameOf(CanEdit))
            OnPropertyChanged(NameOf(CanDelete))
            OnPropertyChanged(NameOf(CanPrint))
            OnPropertyChanged(NameOf(CanNewVisible))
            OnPropertyChanged(NameOf(CanSaveDraftVisible))
            OnPropertyChanged(NameOf(CanApproveVisible))
            OnPropertyChanged(NameOf(CanDeleteDraftVisible))
            OnPropertyChanged(NameOf(CanPrintLeaveVisible))
            OnPropertyChanged(NameOf(CanPrintCommencementVisible))
            OnPropertyChanged(NameOf(CanRecordResumptionVisible))
            OnPropertyChanged(NameOf(CanSaveLeave))
            OnPropertyChanged(NameOf(CanRecordResumption))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub NotifyPaginationChanged()
            OnPropertyChanged(NameOf(CurrentPage))
            OnPropertyChanged(NameOf(TotalRecords))
            OnPropertyChanged(NameOf(TotalPages))
            OnPropertyChanged(NameOf(HasPreviousPage))
            OnPropertyChanged(NameOf(HasNextPage))
            OnPropertyChanged(NameOf(PageInfo))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Public Sub GoToNextPage()
            If HasNextPage Then
                CurrentPage += 1
                LoadLeaves()
            End If
        End Sub

        Public Sub GoToPreviousPage()
            If HasPreviousPage Then
                CurrentPage -= 1
                LoadLeaves()
            End If
        End Sub
    End Class
End Namespace
