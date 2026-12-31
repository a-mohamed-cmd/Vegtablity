Imports System
Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models.HR
Imports Vegtablity.Services

Namespace ViewModels
    Public Class EosLookupOption
        Public Property Key As String
        Public Property DisplayText As String
    End Class

    Public Class HREndOfServiceViewModel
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

        Private _isLawGuidanceVisible As Boolean = False
        Public Property IsLawGuidanceVisible As Boolean
            Get
                Return _isLawGuidanceVisible
            End Get
            Set(value As Boolean)
                If SetProperty(_isLawGuidanceVisible, value) Then
                    OnPropertyChanged(NameOf(LawGuidanceButtonTag))
                End If
            End Set
        End Property

        Public ReadOnly Property LawGuidanceButtonTag As String
            Get
                Return If(IsLawGuidanceVisible, "إخفاء البطاقة الإرشادية لقانون العمل الكويتي رقم (6) لسنة 2010", "إظهار البطاقة الإرشادية لقانون العمل الكويتي رقم (6) لسنة 2010 وشرائح الاستقالة")
            End Get
        End Property

        Private _canOpenPayrollSettings As Boolean = False
        Public ReadOnly Property CanOpenPayrollSettings As Boolean
            Get
                Return _canOpenPayrollSettings
            End Get
        End Property

        ' === Pagination Properties (10 per page) ===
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

        ' === Events ===
        Public Event SyncDropdownsRequested As EventHandler

        ' === Collections & Lookup Options (SearchableDropdown) ===
        Public Property Settlements As ObservableCollection(Of EndOfServiceSettlement)
        Public Property EmployeesList As ObservableCollection(Of Employee)
        Public Property FilteredEmployees As ObservableCollection(Of Employee)

        Public Property DepartureReasonsList As ObservableCollection(Of EosLookupOption)
        Public Property FilteredDepartureReasons As ObservableCollection(Of EosLookupOption)

        Public Property StatusFiltersList As ObservableCollection(Of EosLookupOption)
        Public Property FilteredStatusFilters As ObservableCollection(Of EosLookupOption)

        Private _selectedStatusFilter As EosLookupOption
        Public Property SelectedStatusFilter As EosLookupOption
            Get
                Return _selectedStatusFilter
            End Get
            Set(value As EosLookupOption)
                If SetProperty(_selectedStatusFilter, value) Then
                    CurrentPage = 1
                    LoadSettlements()
                End If
            End Set
        End Property

        Private _historySearchText As String
        Public Property HistorySearchText As String
            Get
                Return _historySearchText
            End Get
            Set(value As String)
                If SetProperty(_historySearchText, value) Then
                    OnPropertyChanged(NameOf(HasHistorySearch))
                    CurrentPage = 1
                    LoadSettlements()
                End If
            End Set
        End Property

        Public ReadOnly Property HasHistorySearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(HistorySearchText)
            End Get
        End Property

        Private _selectedDepartureReason As EosLookupOption
        Public Property SelectedDepartureReason As EosLookupOption
            Get
                Return _selectedDepartureReason
            End Get
            Set(value As EosLookupOption)
                If SetProperty(_selectedDepartureReason, value) AndAlso value IsNot Nothing AndAlso CurrentSettlement IsNot Nothing Then
                    If Not CurrentSettlement.IsApproved Then
                        CurrentSettlement.DepartureReason = value.Key
                        NotifyActionButtonStates()
                    End If
                End If
            End Set
        End Property

        Private _selectedEmployee As Employee
        Public Property SelectedEmployee As Employee
            Get
                Return _selectedEmployee
            End Get
            Set(value As Employee)
                If SetProperty(_selectedEmployee, value) Then
                    If value IsNot Nothing AndAlso Not _isSelectingFromHistory AndAlso CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.IsEditable Then
                        OnEmployeeSelected(value)
                    End If
                    NotifyActionButtonStates()
                End If
            End Set
        End Property

        Private _selectedSettlement As EndOfServiceSettlement
        Public Property SelectedSettlement As EndOfServiceSettlement
            Get
                Return _selectedSettlement
            End Get
            Set(value As EndOfServiceSettlement)
                If SetProperty(_selectedSettlement, value) AndAlso value IsNot Nothing Then
                    LoadSettlementIntoEditor(value)
                End If
            End Set
        End Property

        Private _currentSettlement As EndOfServiceSettlement
        Public Property CurrentSettlement As EndOfServiceSettlement
            Get
                Return _currentSettlement
            End Get
            Set(value As EndOfServiceSettlement)
                If _currentSettlement IsNot Nothing Then
                    RemoveHandler _currentSettlement.PropertyChanged, AddressOf CurrentSettlement_PropertyChanged
                End If
                If SetProperty(_currentSettlement, value) Then
                    If _currentSettlement IsNot Nothing Then
                        AddHandler _currentSettlement.PropertyChanged, AddressOf CurrentSettlement_PropertyChanged
                    End If
                    NotifyActionButtonStates()
                End If
            End Set
        End Property

        ' === Permissions & Dynamic Button Visibility (Rule 7.7) ===
        Private ReadOnly Property CanAddPerm As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit
            End Get
        End Property

        Private ReadOnly Property CanEditPerm As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit
            End Get
        End Property

        Private ReadOnly Property CanDeletePerm As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanDelete
            End Get
        End Property

        Private ReadOnly Property CanPrintPerm As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint
            End Get
        End Property

        Public ReadOnly Property CanSaveDraftVisible As Boolean
            Get
                If CurrentSettlement Is Nothing OrElse CurrentSettlement.IsApproved Then Return False
                If CurrentSettlement.EmployeeID <= 0 Then Return False
                If CurrentSettlement.EndDate < CurrentSettlement.HireDate Then Return False
                Return If(CurrentSettlement.SettlementID > 0, CanEditPerm, CanAddPerm)
            End Get
        End Property

        Public ReadOnly Property CanApproveVisible As Boolean
            Get
                Return CurrentSettlement IsNot Nothing AndAlso
                       CurrentSettlement.SettlementID > 0 AndAlso
                       Not CurrentSettlement.IsApproved AndAlso
                       CanEditPerm
            End Get
        End Property

        Public ReadOnly Property CanDeleteDraftVisible As Boolean
            Get
                Return CurrentSettlement IsNot Nothing AndAlso
                       CurrentSettlement.SettlementID > 0 AndAlso
                       Not CurrentSettlement.IsApproved AndAlso
                       CanDeletePerm
            End Get
        End Property

        Public ReadOnly Property CanPrintVisible As Boolean
            Get
                Return CurrentSettlement IsNot Nothing AndAlso
                       CurrentSettlement.SettlementID > 0 AndAlso
                       CanPrintPerm
            End Get
        End Property

        Public ReadOnly Property CanNewVisible As Boolean
            Get
                Return CanAddPerm
            End Get
        End Property

        Public ReadOnly Property SaveDraftButtonTag As String
            Get
                If CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.SettlementID > 0 Then
                    Return "حفظ تعديلات مسودة نهاية الخدمة (المرحلة الأولى)"
                End If
                Return "حفظ تصفية نهاية الخدمة كمسودة (المرحلة الأولى — قابلة للتعديل والحذف قبل الاعتماد)"
            End Get
        End Property

        Public ReadOnly Property EditorStageSummary As String
            Get
                If CurrentSettlement Is Nothing Then Return String.Empty
                If CurrentSettlement.IsApproved Then
                    Dim approver = If(String.IsNullOrWhiteSpace(CurrentSettlement.ApprovedBy), CurrentSettlement.CardUserDeviceText, CurrentSettlement.ApprovedBy)
                    Return $"🔒 معتمد نهائياً (#{CurrentSettlement.SettlementID}) بواسطة: {approver} — لا يمكن التعديل أو الحذف ويُحتسب في مسير الرواتب"
                End If
                If CurrentSettlement.SettlementID > 0 Then
                    Return $"📝 مسودة محفوظة (#{CurrentSettlement.SettlementID}) — المرحلة الأولى: يمكنك التعديل أو الحذف أو الانتقال للاعتماد النهائي"
                End If
                Return "🆕 تصفية جديدة (مسودة) — المرحلة الأولى: احفظ أولاً كمسودة ثم اعتمدها نهائياً عند الجاهزية"
            End Get
        End Property

        ' === Commands ===
        Public Property NextPageCommand As ICommand
        Public Property PreviousPageCommand As ICommand
        Public Property SaveSettlementCommand As ICommand
        Public Property ApproveSettlementCommand As ICommand
        Public Property DeleteSettlementCommand As ICommand
        Public Property CalculateCommand As ICommand
        Public Property PrintSettlementCommand As ICommand
        Public Property NewSettlementCommand As ICommand
        Public Property RefreshCommand As ICommand
        Public Property ClearSearchCommand As ICommand
        Public Property ToggleLawGuidanceCommand As ICommand
        Public Property OpenPayrollSettingsCommand As ICommand
        Public Property RefreshLastMonthContextCommand As ICommand

        Public Sub New()
            Settlements = New ObservableCollection(Of EndOfServiceSettlement)()
            EmployeesList = New ObservableCollection(Of Employee)()
            FilteredEmployees = New ObservableCollection(Of Employee)()

            DepartureReasonsList = New ObservableCollection(Of EosLookupOption) From {
                New EosLookupOption With {.Key = "Termination", .DisplayText = "إنهاء خدمة (Termination)"},
                New EosLookupOption With {.Key = "Resignation", .DisplayText = "استقالة (Resignation)"},
                New EosLookupOption With {.Key = "ContractExpiry", .DisplayText = "انتهاء عقد (ContractExpiry)"},
                New EosLookupOption With {.Key = "Retirement", .DisplayText = "تقاعد (Retirement)"}
            }
            FilteredDepartureReasons = New ObservableCollection(Of EosLookupOption)(DepartureReasonsList)

            StatusFiltersList = New ObservableCollection(Of EosLookupOption) From {
                New EosLookupOption With {.Key = "ALL", .DisplayText = "كافة الحالات"},
                New EosLookupOption With {.Key = "Draft", .DisplayText = "مسودات قيد المراجعة"},
                New EosLookupOption With {.Key = "Approved", .DisplayText = "معتمدة نهائياً"}
            }
            FilteredStatusFilters = New ObservableCollection(Of EosLookupOption)(StatusFiltersList)

            _selectedStatusFilter = StatusFiltersList.First()
            _selectedDepartureReason = DepartureReasonsList.First()

            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            SaveSettlementCommand = New RelayCommand(AddressOf SaveSettlement, Function(o) CanSaveDraftVisible)
            ApproveSettlementCommand = New RelayCommand(AddressOf ApproveSettlement, Function(o) CanApproveCommandExecute(o))
            DeleteSettlementCommand = New RelayCommand(AddressOf DeleteSettlement, Function(o) CanDeleteCommandExecute(o))
            CalculateCommand = New RelayCommand(AddressOf Recalculate, Function(o) CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.IsEditable)
            PrintSettlementCommand = New RelayCommand(AddressOf PrintSettlement, Function(o) CanPrintCommandExecute(o))
            NewSettlementCommand = New RelayCommand(AddressOf ResetNewSettlement, Function(o) CanNewVisible)
            RefreshCommand = New RelayCommand(Sub(o) LoadSettlements())
            ClearSearchCommand = New RelayCommand(Sub(o) HistorySearchText = String.Empty, Function(o) HasHistorySearch)
            ToggleLawGuidanceCommand = New RelayCommand(Sub(o) IsLawGuidanceVisible = Not IsLawGuidanceVisible)
            OpenPayrollSettingsCommand = New RelayCommand(Sub(o) Helpers.SetupReadinessHub.RequestNavigation("HRSettings", 0), Function(o) CanOpenPayrollSettings)
            RefreshLastMonthContextCommand = New RelayCommand(Sub(o) RefreshLastMonthSalaryContext(), Function(o) CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.IsEditable AndAlso CurrentSettlement.EmployeeID > 0)

            LoadPermissions("HREndOfService")
            If Services.Session.CurrentUser Is Nothing Then
                _canOpenPayrollSettings = True
            Else
                Dim permSvc As New PermissionService()
                Dim hrPerm = permSvc.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "HRSettings")
                _canOpenPayrollSettings = (hrPerm Is Nothing OrElse hrPerm.CanEdit)
            End If
            OnPropertyChanged(NameOf(CanOpenPayrollSettings))

            Try
                ActiveSettings = If(_hrService.GetPayrollSettings(), New PayrollSettings())
            Catch
                ActiveSettings = New PayrollSettings()
            End Try

            ResetNewSettlement(Nothing)
            LoadEmployees()
            LoadSettlements()
        End Sub

        Private Shared Function ResolveActorAndDevice() As (UserId As Integer?, UserName As String, DeviceName As String)
            Dim uid As Integer? = Nothing
            Dim uname As String = "النظام"
            If Session.CurrentUser IsNot Nothing Then
                If Session.CurrentUser.UserID > 0 Then uid = Session.CurrentUser.UserID
                If Not String.IsNullOrWhiteSpace(Session.CurrentUser.FullName) Then
                    uname = Session.CurrentUser.FullName.Trim()
                ElseIf Not String.IsNullOrWhiteSpace(Session.CurrentUser.Username) Then
                    uname = Session.CurrentUser.Username.Trim()
                End If
            End If
            Dim dev = Environment.MachineName
            If String.IsNullOrWhiteSpace(dev) Then dev = "Desktop"
            Return (uid, uname, dev)
        End Function

        Private Sub CurrentSettlement_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If Not _isSelectingFromHistory AndAlso CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.IsEditable AndAlso CurrentSettlement.EmployeeID > 0 Then
                If e.PropertyName = NameOf(EndOfServiceSettlement.EndDate) Then
                    RefreshLastMonthSalaryContext()
                End If
            End If
            NotifyActionButtonStates()
        End Sub

        Private Sub NotifyActionButtonStates()
            OnPropertyChanged(NameOf(CanSaveDraftVisible))
            OnPropertyChanged(NameOf(CanApproveVisible))
            OnPropertyChanged(NameOf(CanDeleteDraftVisible))
            OnPropertyChanged(NameOf(CanPrintVisible))
            OnPropertyChanged(NameOf(CanNewVisible))
            OnPropertyChanged(NameOf(SaveDraftButtonTag))
            OnPropertyChanged(NameOf(EditorStageSummary))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub LoadEmployees()
            Try
                Dim res = _hrService.GetEmployeesPaged(1, 1000)
                EmployeesList.Clear()
                FilteredEmployees.Clear()
                For Each emp In res.Data
                    EmployeesList.Add(emp)
                    FilteredEmployees.Add(emp)
                Next

                If EmployeesList.Any() AndAlso SelectedEmployee Is Nothing AndAlso CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.SettlementID = 0 Then
                    SelectedEmployee = EmployeesList.First()
                    RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
                End If
            Catch
            End Try
        End Sub

        Public Sub FilterEmployees(query As String)
            FilteredEmployees.Clear()
            Dim q = If(query, "").Trim().ToLower()
            For Each emp In EmployeesList
                If String.IsNullOrEmpty(q) OrElse
                   (emp.FullName IsNot Nothing AndAlso emp.FullName.ToLower().Contains(q)) OrElse
                   (emp.EmployeeCode IsNot Nothing AndAlso emp.EmployeeCode.ToLower().Contains(q)) OrElse
                   (emp.JobTitle IsNot Nothing AndAlso emp.JobTitle.ToLower().Contains(q)) OrElse
                   (emp.Department IsNot Nothing AndAlso emp.Department.ToLower().Contains(q)) Then
                    FilteredEmployees.Add(emp)
                End If
            Next
        End Sub

        Public Sub FilterDepartureReasons(query As String)
            FilteredDepartureReasons.Clear()
            Dim q = If(query, "").Trim()
            For Each opt In DepartureReasonsList
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredDepartureReasons.Add(opt)
                End If
            Next
        End Sub

        Public Sub FilterStatusFilters(query As String)
            FilteredStatusFilters.Clear()
            Dim q = If(query, "").Trim()
            For Each opt In StatusFiltersList
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredStatusFilters.Add(opt)
                End If
            Next
        End Sub

        Public Sub OnEmployeeSelected(emp As Employee)
            If emp Is Nothing OrElse CurrentSettlement Is Nothing OrElse CurrentSettlement.IsApproved Then Return
            CurrentSettlement.EmployeeID = emp.EmployeeID
            CurrentSettlement.EmployeeCode = emp.EmployeeCode
            CurrentSettlement.EmployeeName = emp.FullName
            CurrentSettlement.Department = emp.Department
            CurrentSettlement.HireDate = emp.HireDate
            CurrentSettlement.LastBasicSalary = emp.BasicSalary
            CurrentSettlement.LastAllowances = emp.HousingAllowance + emp.TransportAllowance + emp.OtherAllowances

            Try
                Dim bal = _hrService.GetLeaveBalance(emp.EmployeeID)
                CurrentSettlement.UnpaidLeaveBalanceDays = bal.RemainingBalance
            Catch
            End Try

            CurrentSettlement.RecalculateTotalsOnly()
        End Sub

        Private Sub LoadSettlementIntoEditor(item As EndOfServiceSettlement)
            If item Is Nothing Then Return
            _isSelectingFromHistory = True
            Try
                Dim clone As New EndOfServiceSettlement()
                clone.BeginLastMonthHydration()
                clone.ActiveSettings = ActiveSettings
                clone.SettlementID = item.SettlementID
                clone.EmployeeID = item.EmployeeID
                clone.EmployeeCode = item.EmployeeCode
                clone.EmployeeName = item.EmployeeName
                clone.Department = item.Department
                clone.HireDate = item.HireDate
                clone.EndDate = item.EndDate
                clone.ServiceYears = item.ServiceYears
                clone.ServiceMonths = item.ServiceMonths
                clone.ServiceDays = item.ServiceDays
                clone.DepartureReason = item.DepartureReason
                clone.LastBasicSalary = item.LastBasicSalary
                clone.LastAllowances = item.LastAllowances
                clone.IndemnityAmount = item.IndemnityAmount
                clone.UnpaidLeaveBalanceDays = item.UnpaidLeaveBalanceDays
                clone.UnpaidLeaveCompensation = item.UnpaidLeaveCompensation
                clone.OtherEntitlements = item.OtherEntitlements
                clone.DeductionsLoans = item.DeductionsLoans
                clone.LastMonthGrossDays = item.LastMonthGrossDays
                clone.LastMonthAbsenceDays = item.LastMonthAbsenceDays
                clone.LastMonthAbsenceAmount = item.LastMonthAbsenceAmount
                clone.LastMonthOvertimeHours = item.LastMonthOvertimeHours
                clone.LastMonthOvertimeAmount = item.LastMonthOvertimeAmount
                clone.LastMonthDelayDeductions = item.LastMonthDelayDeductions
                clone.LastMonthBasicAmount = item.LastMonthBasicAmount
                clone.LastMonthAllowancesAmount = item.LastMonthAllowancesAmount
                clone.LastMonthNetSalary = item.LastMonthNetSalary
                clone.NetSettlementAmount = item.NetSettlementAmount
                clone.JournalID = item.JournalID
                clone.Status = item.Status
                clone.Notes = item.Notes
                clone.ApprovedBy = item.ApprovedBy
                clone.UserID = item.UserID
                clone.UserName = item.UserName
                clone.DeviceName = item.DeviceName
                clone.DisplayUserName = item.DisplayUserName
                clone.ApprovedAt = item.ApprovedAt
                clone.CreatedAt = item.CreatedAt
                clone.EndLastMonthHydration()

                CurrentSettlement = clone
                _selectedEmployee = EmployeesList.FirstOrDefault(Function(e) e.EmployeeID = item.EmployeeID)
                OnPropertyChanged(NameOf(SelectedEmployee))
                _selectedDepartureReason = DepartureReasonsList.FirstOrDefault(Function(r) r.Key = item.DepartureReason)
                OnPropertyChanged(NameOf(SelectedDepartureReason))
                RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
            Finally
                _isSelectingFromHistory = False
            End Try
            NotifyActionButtonStates()
        End Sub

        Private Sub ResetNewSettlement(parameter As Object)
            SetProperty(_selectedSettlement, Nothing, NameOf(SelectedSettlement))
            Dim firstReason = DepartureReasonsList.FirstOrDefault()
            _selectedDepartureReason = firstReason
            OnPropertyChanged(NameOf(SelectedDepartureReason))

            CurrentSettlement = New EndOfServiceSettlement With {
                .ActiveSettings = ActiveSettings,
                .EndDate = DateTime.Today,
                .DepartureReason = If(firstReason IsNot Nothing, firstReason.Key, "Termination"),
                .Status = "Draft"
            }

            If EmployeesList.Any() Then
                _isSelectingFromHistory = False
                SelectedEmployee = EmployeesList.First()
            End If

            RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
            NotifyActionButtonStates()
        End Sub

        Public Sub RefreshLastMonthSalaryContext()
            If CurrentSettlement Is Nothing OrElse Not CurrentSettlement.IsEditable OrElse CurrentSettlement.EmployeeID <= 0 Then Return
            Try
                CurrentSettlement.ActiveSettings = ActiveSettings
                Dim ctx = _hrService.GetEndOfServiceSettlementContext(CurrentSettlement.EmployeeID, CurrentSettlement.EndDate)
                If ctx Is Nothing Then Return
                CurrentSettlement.BeginLastMonthHydration()
                CurrentSettlement.LastMonthGrossDays = ctx.GrossWorkDays
                CurrentSettlement.LastMonthAbsenceDays = ctx.AbsenceDays
                CurrentSettlement.LastMonthAbsenceAmount = ctx.AbsenceAmount
                CurrentSettlement.LastMonthOvertimeHours = ctx.OvertimeHours
                CurrentSettlement.LastMonthOvertimeAmount = ctx.OvertimeAmount
                CurrentSettlement.LastMonthDelayDeductions = ctx.DelayDeductions
                CurrentSettlement.LastMonthBasicAmount = ctx.WorkedBasicAmount
                CurrentSettlement.LastMonthAllowancesAmount = ctx.WorkedAllowancesAmount
                CurrentSettlement.LastMonthNetSalary = ctx.LastMonthNetSalary
                CurrentSettlement.EndLastMonthHydration()
            Catch
            End Try
        End Sub

        Public Sub Recalculate(parameter As Object)
            If CurrentSettlement Is Nothing Then Return
            If CurrentSettlement.IsEditable Then
                CurrentSettlement.ActiveSettings = ActiveSettings
                CurrentSettlement.Calculate()
                RefreshLastMonthSalaryContext()
            End If
            OnPropertyChanged(NameOf(CurrentSettlement))
            NotifyActionButtonStates()
        End Sub

        Private Sub LoadSettlements()
            Try
                Dim statusKey = If(SelectedStatusFilter IsNot Nothing, SelectedStatusFilter.Key, "ALL")
                Dim res = _hrService.GetEndOfServiceSettlementsPaged(CurrentPage, PageSize, statusKey, HistorySearchText)
                Settlements.Clear()
                For Each s In res.Data
                    s.CanApprovePermission = CanEditPerm
                    s.CanDeletePermission = CanDeletePerm
                    s.CanPrintPermission = CanPrintPerm
                    Settlements.Add(s)
                Next
                TotalRecords = res.TotalCount
                NotifyPaginationChanged()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.EosLoadError, NameOf(HREndOfServiceViewModel))
            End Try
        End Sub

        Private Sub SaveSettlement(parameter As Object)
            If CurrentSettlement Is Nothing OrElse CurrentSettlement.EmployeeID <= 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.EosSelectEmployee)
                Return
            End If

            If CurrentSettlement.IsApproved Then
                Errors.SnapMessageService.ShowWarning("هذه التصفية معتمدة نهائياً ولا يمكن تعديلها.")
                Return
            End If

            CurrentSettlement.RecalculateTotalsOnly()

            Try
                Dim actor = ResolveActorAndDevice()
                Dim savedId = _hrService.SaveEndOfServiceSettlement(CurrentSettlement, actor.UserName, actor.UserId, actor.DeviceName)
                Errors.SnapMessageService.ShowSuccess($"تم حفظ مسودة تصفية نهاية الخدمة (#{savedId}) للموظف ({CurrentSettlement.EmployeeName}) — يمكنك الآن مراجعتها أو تعديلها أو اعتمادها نهائياً.")
                LoadSettlements()
                Dim refreshed = Settlements.FirstOrDefault(Function(x) x.SettlementID = savedId)
                If refreshed IsNot Nothing Then
                    SetProperty(_selectedSettlement, refreshed, NameOf(SelectedSettlement))
                    LoadSettlementIntoEditor(refreshed)
                Else
                    NotifyActionButtonStates()
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.EosSaveError, NameOf(HREndOfServiceViewModel))
            End Try
        End Sub

        Private Function CanApproveCommandExecute(parameter As Object) As Boolean
            Dim target = If(TryCast(parameter, EndOfServiceSettlement), CurrentSettlement)
            Return target IsNot Nothing AndAlso target.SettlementID > 0 AndAlso Not target.IsApproved AndAlso CanEditPerm
        End Function

        Private Sub ApproveSettlement(parameter As Object)
            Dim target = If(TryCast(parameter, EndOfServiceSettlement), CurrentSettlement)
            If target Is Nothing OrElse target.SettlementID <= 0 OrElse target.IsApproved OrElse Not CanEditPerm Then Return

            Dim confirmMsg = $"تحذير: الاعتماد النهائي لتصفية نهاية الخدمة (#{target.SettlementID}) للموظف ""{target.EmployeeName}"" لا يمكن التراجع عنه بعد تنفيذه!" & vbCrLf &
                             $"• الصافي المستحق للصرف: {target.NetSettlementAmount:N3} (يشمل راتب آخر شهر: {target.LastMonthNetSalary:N3})" & vbCrLf &
                             "• سيتم تحويل حالة الموظف إلى منتهية خدمته / مستقيل، واعتماد هذا التاريخ في حساب مسير الرواتب والقيد المحاسبي التلقائي." & vbCrLf & vbCrLf &
                             "هل تريد المتابعة واعتماد التصفية نهائياً؟"

            If Not Errors.SnapMessageService.Confirm(
                    confirmMsg,
                    "تأكيد الاعتماد النهائي لتصفية نهاية الخدمة",
                    Errors.SnapConfirmIntent.WarningAction,
                    "✓ نعم، اعتماد نهائي",
                    "✕ تراجع") Then
                Return
            End If

            Try
                Dim actor = ResolveActorAndDevice()
                _hrService.ApproveEndOfServiceSettlement(target.SettlementID, actor.UserName, actor.UserId, actor.DeviceName)
                Errors.SnapMessageService.ShowSuccess($"تم اعتماد تصفية نهاية الخدمة (#{target.SettlementID}) للموظف ({target.EmployeeName}) نهائياً بنجاح.")

                Dim approvedId = target.SettlementID
                LoadEmployees()
                LoadSettlements()
                Dim refreshed = Settlements.FirstOrDefault(Function(x) x.SettlementID = approvedId)
                If refreshed IsNot Nothing Then
                    SetProperty(_selectedSettlement, refreshed, NameOf(SelectedSettlement))
                    LoadSettlementIntoEditor(refreshed)
                Else
                    If CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.SettlementID = approvedId Then
                        CurrentSettlement.Status = "Approved"
                    End If
                    NotifyActionButtonStates()
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر اعتماد تصفية نهاية الخدمة", NameOf(HREndOfServiceViewModel))
            End Try
        End Sub

        Private Function CanDeleteCommandExecute(parameter As Object) As Boolean
            Dim target = If(TryCast(parameter, EndOfServiceSettlement), CurrentSettlement)
            Return target IsNot Nothing AndAlso target.SettlementID > 0 AndAlso Not target.IsApproved AndAlso CanDeletePerm
        End Function

        Private Sub DeleteSettlement(parameter As Object)
            Dim target = If(TryCast(parameter, EndOfServiceSettlement), CurrentSettlement)
            If target Is Nothing OrElse target.SettlementID <= 0 OrElse target.IsApproved OrElse Not CanDeletePerm Then Return

            Dim confirmMsg = $"هل أنت متأكد من حذف مسودة تصفية نهاية الخدمة (#{target.SettlementID}) للموظف ""{target.EmployeeName}""؟"
            If Not Errors.SnapMessageService.Confirm(
                    confirmMsg,
                    "تأكيد حذف المسودة",
                    Errors.SnapConfirmIntent.DangerDelete,
                    "🗑️ نعم، حذف المسودة",
                    "✕ إلغاء") Then
                Return
            End If

            Try
                Dim deletedId = target.SettlementID
                _hrService.DeleteEndOfServiceSettlement(deletedId)
                Errors.SnapMessageService.ShowSuccess($"تم حذف مسودة التصفية (#{deletedId}) بنجاح.")
                LoadSettlements()
                If CurrentSettlement IsNot Nothing AndAlso CurrentSettlement.SettlementID = deletedId Then
                    ResetNewSettlement(Nothing)
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حذف مسودة نهاية الخدمة", NameOf(HREndOfServiceViewModel))
            End Try
        End Sub

        Private Function CanPrintCommandExecute(parameter As Object) As Boolean
            Dim s = If(TryCast(parameter, EndOfServiceSettlement), CurrentSettlement)
            Return s IsNot Nothing AndAlso s.SettlementID > 0 AndAlso CanPrintPerm
        End Function

        Public Sub PrintSettlement(parameter As Object)
            Dim s = If(TryCast(parameter, EndOfServiceSettlement), CurrentSettlement)
            If s Is Nothing OrElse s.EmployeeID <= 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.EosSelectToPrint)
                Return
            End If

            Try
                Dim emp = _hrService.GetEmployeeById(s.EmployeeID)
                _printer.PrintEndOfServiceSettlement(emp, s)
                Errors.SnapMessageService.ShowInfo(Errors.SystemMessages.HR.EosPrintingMessage(s.EmployeeName), "طباعة المخالصة")
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.EosPrintError, NameOf(HREndOfServiceViewModel))
            End Try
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
                LoadSettlements()
            End If
        End Sub

        Public Sub GoToPreviousPage()
            If HasPreviousPage Then
                CurrentPage -= 1
                LoadSettlements()
            End If
        End Sub
    End Class
End Namespace
