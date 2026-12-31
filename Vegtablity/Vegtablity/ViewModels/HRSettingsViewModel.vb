Imports System
Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Models.HR
Imports Vegtablity.Services

Namespace ViewModels
    Public Class HRSettingsViewModel
        Inherits BaseViewModel

        Private ReadOnly _hrService As New HRService()
        Private ReadOnly _settingsService As New SettingsService()
        Private ReadOnly _accountingService As New AccountingService()

        Private _allTransactionalAccounts As New List(Of Account)()

        Public Property CustomFields As ObservableCollection(Of CustomFieldDefinition)
        Public Property LeaveTypesList As ObservableCollection(Of LeaveType)
        Public Property FieldTypesList As ObservableCollection(Of String)

        ' === Filtered Accounts Collections (In-Memory SearchableDropdown Sources) ===
        Public Property FilteredBasicExpAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredAllowExpAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredOvertimeExpAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredPayableAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredAdvancesAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredLeaveAllowAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredLeavePayableAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredEosIndemnityAccounts As New ObservableCollection(Of Account)()
        Public Property FilteredEosPayableAccounts As New ObservableCollection(Of Account)()

        ' === Tab Navigation (0 = Payroll Rules, 1 = Custom Fields) ===
        Private _selectedTabIndex As Integer = 0
        Public Property SelectedTabIndex As Integer
            Get
                Return _selectedTabIndex
            End Get
            Set(value As Integer)
                If SetProperty(_selectedTabIndex, value) Then
                    OnPropertyChanged(NameOf(IsPayrollTab))
                    OnPropertyChanged(NameOf(IsCustomFieldsTab))
                End If
            End Set
        End Property

        Public ReadOnly Property IsPayrollTab As Boolean
            Get
                Return SelectedTabIndex = 0
            End Get
        End Property

        Public ReadOnly Property IsCustomFieldsTab As Boolean
            Get
                Return SelectedTabIndex = 1
            End Get
        End Property

        ' === Payroll Rules Settings & Readiness ===
        Private _payrollRules As PayrollSettings
        Private _payrollReadinessReport As SetupReadinessReport
        Private _hasSavedPayrollInSession As Boolean = False

        Public Property PayrollRules As PayrollSettings
            Get
                Return _payrollRules
            End Get
            Set(value As PayrollSettings)
                If Object.ReferenceEquals(_payrollRules, value) Then Return
                If _payrollRules IsNot Nothing Then
                    RemoveHandler _payrollRules.PropertyChanged, AddressOf OnPayrollRulesPropertyChanged
                End If
                If SetProperty(_payrollRules, value) Then
                    If _payrollRules IsNot Nothing Then
                        AddHandler _payrollRules.PropertyChanged, AddressOf OnPayrollRulesPropertyChanged
                    End If
                    EvaluatePayrollReadiness()
                End If
            End Set
        End Property

        Public Property PayrollReadinessReport As SetupReadinessReport
            Get
                Return _payrollReadinessReport
            End Get
            Set(value As SetupReadinessReport)
                SetProperty(_payrollReadinessReport, value)
            End Set
        End Property

        Public ReadOnly Property CanEditSettings As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit OrElse CurrentPermissions.CanAdd
            End Get
        End Property

        Private _selectedBasicExpAccount As Account
        Public Property SelectedBasicExpAccount As Account
            Get
                Return _selectedBasicExpAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedBasicExpAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.BasicSalaryExpenseAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedAllowExpAccount As Account
        Public Property SelectedAllowExpAccount As Account
            Get
                Return _selectedAllowExpAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedAllowExpAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.AllowancesExpenseAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedOvertimeExpAccount As Account
        Public Property SelectedOvertimeExpAccount As Account
            Get
                Return _selectedOvertimeExpAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedOvertimeExpAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.OvertimeExpenseAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedPayableAccount As Account
        Public Property SelectedPayableAccount As Account
            Get
                Return _selectedPayableAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedPayableAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.SalariesPayableAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedAdvancesAccount As Account
        Public Property SelectedAdvancesAccount As Account
            Get
                Return _selectedAdvancesAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedAdvancesAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.EmployeeAdvancesAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedLeaveAllowAccount As Account
        Public Property SelectedLeaveAllowAccount As Account
            Get
                Return _selectedLeaveAllowAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedLeaveAllowAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.LeaveAllowanceAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedLeavePayableAccount As Account
        Public Property SelectedLeavePayableAccount As Account
            Get
                Return _selectedLeavePayableAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedLeavePayableAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.LeavePayableAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedEosIndemnityAccount As Account
        Public Property SelectedEosIndemnityAccount As Account
            Get
                Return _selectedEosIndemnityAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedEosIndemnityAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.EOSIndemnityAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedEosPayableAccount As Account
        Public Property SelectedEosPayableAccount As Account
            Get
                Return _selectedEosPayableAccount
            End Get
            Set(value As Account)
                If SetProperty(_selectedEosPayableAccount, value) AndAlso PayrollRules IsNot Nothing Then
                    PayrollRules.EOSPayableAccountID = If(value IsNot Nothing, CType(value.AccountID, Integer?), Nothing)
                End If
            End Set
        End Property

        Private _selectedField As CustomFieldDefinition
        Public Property SelectedField As CustomFieldDefinition
            Get
                Return _selectedField
            End Get
            Set(value As CustomFieldDefinition)
                If SetProperty(_selectedField, value) AndAlso value IsNot Nothing Then
                    EditField = New CustomFieldDefinition With {
                        .FieldID = value.FieldID,
                        .FieldKey = value.FieldKey,
                        .FieldNameAr = value.FieldNameAr,
                        .FieldType = value.FieldType,
                        .IsAlertable = value.IsAlertable,
                        .AlertDaysBefore = value.AlertDaysBefore,
                        .IsRequired = value.IsRequired,
                        .SortOrder = value.SortOrder,
                        .IsActive = value.IsActive
                    }
                End If
            End Set
        End Property

        Private _editField As CustomFieldDefinition
        Public Property EditField As CustomFieldDefinition
            Get
                Return _editField
            End Get
            Set(value As CustomFieldDefinition)
                SetProperty(_editField, value)
            End Set
        End Property

        Public Property SaveCustomFieldCommand As ICommand
        Public Property NewCustomFieldCommand As ICommand
        Public Property DeleteCustomFieldCommand As ICommand
        Public Property RefreshCommand As ICommand
        Public Property SelectPayrollTabCommand As ICommand
        Public Property SelectCustomFieldsTabCommand As ICommand
        Public Property SavePayrollSettingsCommand As ICommand
        Public Property ResetPayrollSettingsCommand As ICommand
        Public Property RefreshPayrollReadinessCommand As ICommand
        Public Property NavigateToMissingPayrollCommand As ICommand
        Public Property ManageLeaveTypesCommand As ICommand

        Public Sub New()
            CustomFields = New ObservableCollection(Of CustomFieldDefinition)()
            LeaveTypesList = New ObservableCollection(Of LeaveType)()
            FieldTypesList = New ObservableCollection(Of String) From {"Text", "Date", "Number"}

            SaveCustomFieldCommand = New RelayCommand(AddressOf SaveCustomField)
            NewCustomFieldCommand = New RelayCommand(AddressOf NewCustomField)
            DeleteCustomFieldCommand = New RelayCommand(AddressOf DeleteCustomField)
            RefreshCommand = New RelayCommand(Sub() LoadData())
            SelectPayrollTabCommand = New RelayCommand(Sub() SelectedTabIndex = 0)
            SelectCustomFieldsTabCommand = New RelayCommand(Sub() SelectedTabIndex = 1)
            SavePayrollSettingsCommand = New RelayCommand(AddressOf SavePayrollSettings)
            ResetPayrollSettingsCommand = New RelayCommand(Sub()
                                                               LoadData()
                                                               RaiseEvent RequestSnackbar("🔄 تم التراجع واستعادة الضوابط الحالية من قاعدة البيانات")
                                                           End Sub)
            RefreshPayrollReadinessCommand = New RelayCommand(Sub() LoadData())
            NavigateToMissingPayrollCommand = New RelayCommand(Sub(param)
                                                                   Dim item = TryCast(param, SetupReadinessItem)
                                                                   If item Is Nothing Then Return
                                                                   If Not String.IsNullOrWhiteSpace(item.TargetFormName) Then
                                                                       SetupReadinessHub.RequestNavigation(item.TargetFormName, item.TargetTabIndex)
                                                                   ElseIf item.TargetTabIndex >= 0 Then
                                                                       SelectedTabIndex = item.TargetTabIndex
                                                                   End If
                                                               End Sub)
            ManageLeaveTypesCommand = New RelayCommand(AddressOf OpenLeaveTypesManager)

            LoadPermissions("HRSettings")
            NewCustomField(Nothing)
            LoadData()
        End Sub

        Private Sub LoadData()
            Try
                PayrollRules = _hrService.GetPayrollSettings()
                If PayrollRules Is Nothing Then
                    PayrollRules = New PayrollSettings()
                End If

                Dim fields = _hrService.GetCustomFields()
                CustomFields.Clear()
                For Each f In fields
                    CustomFields.Add(f)
                Next

                Dim lTypes = _hrService.GetLeaveTypes()
                LeaveTypesList.Clear()
                For Each lt In lTypes
                    LeaveTypesList.Add(lt)
                Next

                LoadAccountsReferenceList()
                SyncSelectedAccountsFromRules()
                EvaluatePayrollReadiness()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.SettingsLoadError, "HRSettingsViewModel")
                EvaluatePayrollReadiness()
            End Try
        End Sub

        Private Sub LoadAccountsReferenceList()
            Try
                Dim allAccs = _accountingService.GetAllAccounts()
                _allTransactionalAccounts = If(allAccs, New List(Of Account)()).
                    Where(Function(a) a IsNot Nothing AndAlso a.IsTransactional).
                    OrderBy(Function(a) a.AccountCode).
                    ToList()
            Catch
                _allTransactionalAccounts = New List(Of Account)()
            End Try

            FilterAccountSlot("BasicExp", String.Empty)
            FilterAccountSlot("AllowExp", String.Empty)
            FilterAccountSlot("OvertimeExp", String.Empty)
            FilterAccountSlot("Payable", String.Empty)
            FilterAccountSlot("Advances", String.Empty)
            FilterAccountSlot("LeaveAllow", String.Empty)
            FilterAccountSlot("LeavePayable", String.Empty)
            FilterAccountSlot("EosIndemnity", String.Empty)
            FilterAccountSlot("EosPayable", String.Empty)
        End Sub

        Private Function GetAccountCollectionForSlot(slot As String) As ObservableCollection(Of Account)
            Select Case slot
                Case "BasicExp" : Return FilteredBasicExpAccounts
                Case "AllowExp" : Return FilteredAllowExpAccounts
                Case "OvertimeExp" : Return FilteredOvertimeExpAccounts
                Case "Payable" : Return FilteredPayableAccounts
                Case "Advances" : Return FilteredAdvancesAccounts
                Case "LeaveAllow" : Return FilteredLeaveAllowAccounts
                Case "LeavePayable" : Return FilteredLeavePayableAccounts
                Case "EosIndemnity" : Return FilteredEosIndemnityAccounts
                Case "EosPayable" : Return FilteredEosPayableAccounts
                Case Else : Return Nothing
            End Select
        End Function

        Public Sub FilterAccountSlot(slot As String, query As String)
            Dim target = GetAccountCollectionForSlot(slot)
            If target Is Nothing Then Return

            Dim terms = SearchFilterHelper.ParseSearchTerms(query)
            target.Clear()
            For Each acc In _allTransactionalAccounts
                If SearchFilterHelper.MatchesSearchTerms(terms, acc.AccountCode, acc.AccountName, acc.ParentAccountName) Then
                    target.Add(acc)
                End If
            Next
        End Sub

        Private Sub SyncSelectedAccountsFromRules()
            Dim r = PayrollRules
            If r Is Nothing Then Return

            _selectedBasicExpAccount = FindAccountById(r.BasicSalaryExpenseAccountID)
            OnPropertyChanged(NameOf(SelectedBasicExpAccount))

            _selectedAllowExpAccount = FindAccountById(r.AllowancesExpenseAccountID)
            OnPropertyChanged(NameOf(SelectedAllowExpAccount))

            _selectedOvertimeExpAccount = FindAccountById(r.OvertimeExpenseAccountID)
            OnPropertyChanged(NameOf(SelectedOvertimeExpAccount))

            _selectedPayableAccount = FindAccountById(r.SalariesPayableAccountID)
            OnPropertyChanged(NameOf(SelectedPayableAccount))

            _selectedAdvancesAccount = FindAccountById(r.EmployeeAdvancesAccountID)
            OnPropertyChanged(NameOf(SelectedAdvancesAccount))

            _selectedLeaveAllowAccount = FindAccountById(r.LeaveAllowanceAccountID)
            OnPropertyChanged(NameOf(SelectedLeaveAllowAccount))

            _selectedLeavePayableAccount = FindAccountById(r.LeavePayableAccountID)
            OnPropertyChanged(NameOf(SelectedLeavePayableAccount))

            _selectedEosIndemnityAccount = FindAccountById(r.EOSIndemnityAccountID)
            OnPropertyChanged(NameOf(SelectedEosIndemnityAccount))

            _selectedEosPayableAccount = FindAccountById(r.EOSPayableAccountID)
            OnPropertyChanged(NameOf(SelectedEosPayableAccount))
        End Sub

        Private Function FindAccountById(accountId As Integer?) As Account
            If Not accountId.HasValue OrElse accountId.Value <= 0 Then Return Nothing
            Return _allTransactionalAccounts.FirstOrDefault(Function(a) a.AccountID = accountId.Value)
        End Function

        Public Sub ClearAllowancesExpenseAccount()
            SelectedAllowExpAccount = Nothing
        End Sub

        Public Sub ClearOptionalAccountSlot(slot As String)
            Select Case slot
                Case "AllowExp" : SelectedAllowExpAccount = Nothing
                Case "LeavePayable" : SelectedLeavePayableAccount = Nothing
                Case "EosPayable" : SelectedEosPayableAccount = Nothing
            End Select
        End Sub

        Private Sub OpenLeaveTypesManager(parameter As Object)
            Try
                Dim ownerWin = Application.Current.Windows.OfType(Of Window)().FirstOrDefault(Function(w) w.IsActive)
                Dim win As New Views.HRLeaveTypesWindow()
                If ownerWin IsNot Nothing Then win.Owner = ownerWin
                win.ShowDialog()
                If win.HasChanges Then
                    LoadData()
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر فتح شاشة تخصيص أنواع الإجازات", "HRSettingsViewModel")
            End Try
        End Sub

        Private Sub OnPayrollRulesPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            EvaluatePayrollReadiness()
        End Sub

        ''' <summary>
        ''' فحص جاهزية ضوابط ومعايير احتساب الرواتب وإصدار نسبة الجاهزية والإرشادات.
        ''' </summary>
        Public Sub EvaluatePayrollReadiness()
            Dim rules = If(PayrollRules, New PayrollSettings())

            Dim isHrEnabledInCompany As Boolean = False
            Try
                Dim comp = _settingsService.GetCompanyInfo()
                isHrEnabledInCompany = (comp IsNot Nothing AndAlso comp.EnableHR)
            Catch
                isHrEnabledInCompany = False
            End Try

            Dim hasWorkSchedule As Boolean = SetupReadinessEvaluator.IsWorkScheduleValid(rules)
            Dim hasOvertimeMultipliers As Boolean = SetupReadinessEvaluator.AreOvertimeMultipliersValid(rules)
            Dim hasCalcAndAbsence As Boolean = SetupReadinessEvaluator.IsCalculationAndAbsenceValid(rules)
            Dim isApproved As Boolean = SetupReadinessEvaluator.IsPayrollApproved(rules, _hasSavedPayrollInSession)
            Dim hasLeaveTypes As Boolean = LeaveTypesList IsNot Nothing AndAlso LeaveTypesList.Count > 0

            Dim checks As New List(Of SetupReadinessItem) From {
                New SetupReadinessItem With {
                    .Key = "HREnabledInCompany",
                    .Title = "تفعيل الموارد البشرية في بيانات الشركة",
                    .Hint = "فعّل خيار نظام الموارد البشرية في شاشة بيانات الشركة لتظهر شاشات الرواتب والحضور للجميع.",
                    .Weight = 15,
                    .IsCompleted = isHrEnabledInCompany,
                    .TargetFormName = "Settings",
                    .TargetTabIndex = 3
                },
                New SetupReadinessItem With {
                    .Key = "WorkSchedule",
                    .Title = "أيام وساعات العمل الرسمية",
                    .Hint = "حدّد عدد أيام العمل الشهرية (1–31 يوم) وساعات العمل اليومية (1–24 ساعة).",
                    .Weight = 25,
                    .IsCompleted = hasWorkSchedule,
                    .TargetTabIndex = 0
                },
                New SetupReadinessItem With {
                    .Key = "OvertimeMultipliers",
                    .Title = "معاملات العمل الإضافي",
                    .Hint = "تحقق من مضاعف ساعة ويوم العمل الإضافي بحيث لا يقل عن 1.0x.",
                    .Weight = 15,
                    .IsCompleted = hasOvertimeMultipliers,
                    .TargetTabIndex = 0
                },
                New SetupReadinessItem With {
                    .Key = "CalcAndAbsence",
                    .Title = "وعاء الاحتساب وسياسة الغياب والتأخير",
                    .Hint = "اختر وعاء الاحتساب (الأساسي أو الإجمالي) وتأكد من صحة معامل الغياب وفترة السماح.",
                    .Weight = 15,
                    .IsCompleted = hasCalcAndAbsence,
                    .TargetTabIndex = 0
                },
                New SetupReadinessItem With {
                    .Key = "PayrollApproval",
                    .Title = "مراجعة واعتماد الضوابط",
                    .Hint = "الضوابط ما زالت على الإعداد الافتراضي — راجع القيم واضغط «حفظ واعتماد الضوابط» لتفعيلها رسمياً.",
                    .Weight = 20,
                    .IsCompleted = isApproved,
                    .TargetTabIndex = 0
                },
                New SetupReadinessItem With {
                    .Key = "LeaveTypesReady",
                    .Title = "أنواع الإجازات المرتبطة بالرواتب",
                    .Hint = "تأكد من وجود أنواع إجازات معرّفة بالنظام لربط الإجازات والخصومات بمسير الرواتب.",
                    .Weight = 10,
                    .IsCompleted = hasLeaveTypes,
                    .TargetTabIndex = 0
                }
            }

            If rules.EnableAutoJournal Then
                Dim autoJournalReady As Boolean =
                    rules.BasicSalaryExpenseAccountID.GetValueOrDefault() > 0 AndAlso
                    rules.OvertimeExpenseAccountID.GetValueOrDefault() > 0 AndAlso
                    rules.SalariesPayableAccountID.GetValueOrDefault() > 0 AndAlso
                    rules.EmployeeAdvancesAccountID.GetValueOrDefault() > 0
                checks.Add(New SetupReadinessItem With {
                    .Key = "AutoJournalAccountsReady",
                    .Title = "حسابات القيد المحاسبي التلقائي للرواتب",
                    .Hint = "القيد التلقائي مفعّل — اختر حسابات الرواتب الأساسية، الإضافية، الرواتب المستحقة، وسلف الموظفين.",
                    .Weight = 15,
                    .IsCompleted = autoJournalReady,
                    .TargetTabIndex = 0
                })
            End If

            If rules.EnableLeaveAutoJournal Then
                Dim leaveAccountsReady As Boolean =
                    rules.LeaveAllowanceAccountID.GetValueOrDefault() > 0 AndAlso
                    (rules.LeavePayableAccountID.GetValueOrDefault() > 0 OrElse rules.SalariesPayableAccountID.GetValueOrDefault() > 0)
                checks.Add(New SetupReadinessItem With {
                    .Key = "LeaveAutoJournalReady",
                    .Title = "حسابات القيد المحاسبي التلقائي لتصفية الإجازات",
                    .Hint = "قيد الإجازات مفعّل — اختر حساب مصروف/مخصص بدل الإجازة وحساب التسوية الدائن.",
                    .Weight = 10,
                    .IsCompleted = leaveAccountsReady,
                    .TargetTabIndex = 0
                })
            End If

            If rules.EnableEOSAutoJournal Then
                Dim eosAccountsReady As Boolean =
                    rules.EOSIndemnityAccountID.GetValueOrDefault() > 0 AndAlso
                    (rules.EOSPayableAccountID.GetValueOrDefault() > 0 OrElse rules.SalariesPayableAccountID.GetValueOrDefault() > 0)
                checks.Add(New SetupReadinessItem With {
                    .Key = "EosAutoJournalReady",
                    .Title = "حسابات القيد المحاسبي التلقائي لنهاية الخدمة",
                    .Hint = "قيد نهاية الخدمة مفعّل — اختر حساب مخصص مكافأة نهاية الخدمة وحساب التسوية الدائن.",
                    .Weight = 10,
                    .IsCompleted = eosAccountsReady,
                    .TargetTabIndex = 0
                })
            End If

            PayrollReadinessReport = SetupReadinessEvaluator.Evaluate(
                checks,
                "ضوابط ومعايير احتساب الرواتب مكتملة وجاهزة للعمل",
                "ضوابط احتساب الرواتب تحتاج إلى مراجعة أو اعتماد",
                "إعدادات وضوابط الرواتب غير جاهزة بعد",
                "أكمل أو عدّل الضوابط الناقصة أدناه ثم اضغط حفظ؛ سيختفي هذا التنبيه تلقائياً فور اتمام الجاهزية."
            )
        End Sub

        Private Sub SavePayrollSettings(parameter As Object)
            If Not CanEditSettings Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.SettingsNoEditPerm, "تنبيه الصلاحيات", "HRSettingsViewModel")
                Return
            End If

            If PayrollRules Is Nothing Then Return

            If PayrollRules.EnableAutoJournal Then
                Dim missingAccounts =
                    PayrollRules.BasicSalaryExpenseAccountID.GetValueOrDefault() <= 0 OrElse
                    PayrollRules.OvertimeExpenseAccountID.GetValueOrDefault() <= 0 OrElse
                    PayrollRules.SalariesPayableAccountID.GetValueOrDefault() <= 0 OrElse
                    PayrollRules.EmployeeAdvancesAccountID.GetValueOrDefault() <= 0

                If missingAccounts Then
                    Errors.SnapMessageService.ShowWarning(
                        Errors.SystemMessages.HR.PayrollAutoJournalMissingAccounts,
                        "بيانات الحسابات المحاسبية ناقصة",
                        "HRSettingsViewModel")
                    Return
                End If
            End If

            If PayrollRules.EnableLeaveAutoJournal Then
                Dim missingLeaveAccounts =
                    PayrollRules.LeaveAllowanceAccountID.GetValueOrDefault() <= 0 OrElse
                    (PayrollRules.LeavePayableAccountID.GetValueOrDefault() <= 0 AndAlso PayrollRules.SalariesPayableAccountID.GetValueOrDefault() <= 0)
                If missingLeaveAccounts Then
                    Errors.SnapMessageService.ShowWarning(
                        Errors.SystemMessages.HR.LeaveAutoJournalMissingAccounts,
                        "بيانات حسابات قيد الإجازات ناقصة",
                        "HRSettingsViewModel")
                    Return
                End If
            End If

            If PayrollRules.EnableEOSAutoJournal Then
                Dim missingEosAccounts =
                    PayrollRules.EOSIndemnityAccountID.GetValueOrDefault() <= 0 OrElse
                    (PayrollRules.EOSPayableAccountID.GetValueOrDefault() <= 0 AndAlso PayrollRules.SalariesPayableAccountID.GetValueOrDefault() <= 0)
                If missingEosAccounts Then
                    Errors.SnapMessageService.ShowWarning(
                        Errors.SystemMessages.HR.EosAutoJournalMissingAccounts,
                        "بيانات حسابات قيد نهاية الخدمة ناقصة",
                        "HRSettingsViewModel")
                    Return
                End If
            End If

            Try
                Dim user As String = Nothing
                If Services.Session.CurrentUser IsNot Nothing Then
                    user = If(Not String.IsNullOrWhiteSpace(Services.Session.CurrentUser.Username),
                              Services.Session.CurrentUser.Username,
                              Services.Session.CurrentUser.FullName)
                End If
                If String.IsNullOrWhiteSpace(user) OrElse user.Equals("System", StringComparison.OrdinalIgnoreCase) Then
                    user = "Admin"
                End If
                _hrService.SavePayrollSettings(PayrollRules, user.Trim())
                _hasSavedPayrollInSession = True
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.SettingsSavedSuccess, "HRSettingsViewModel")
                LoadData()
                Helpers.SetupReadinessHub.NotifySettingsChanged("HRSettings")
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.SettingsSaveError, "HRSettingsViewModel")
            End Try
        End Sub

        ' === Events ===
        Public Event RequestSnackbar As Action(Of String)

        Private Sub NewCustomField(parameter As Object)
            EditField = New CustomFieldDefinition With {
                .FieldKey = "Custom_" & DateTime.Now.Ticks.ToString().Substring(12),
                .FieldNameAr = String.Empty,
                .FieldType = "Date",
                .IsAlertable = True,
                .AlertDaysBefore = 30,
                .SortOrder = CustomFields.Count + 1,
                .IsActive = True
            }
            SelectedField = Nothing
            RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.FieldNewOpened)
        End Sub

        Private Sub SaveCustomField(parameter As Object)
            If EditField Is Nothing Then Return
            If String.IsNullOrWhiteSpace(EditField.FieldNameAr) Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.FieldArabicNameRequired)
                Return
            End If
            If String.IsNullOrWhiteSpace(EditField.FieldKey) Then
                EditField.FieldKey = "Custom_" & DateTime.Now.Ticks.ToString().Substring(12)
            End If

            Try
                Dim id = _hrService.SaveCustomField(EditField)
                EditField.FieldID = id
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.FieldSavedSuccess(EditField.FieldNameAr))
                LoadData()
                SelectedField = CustomFields.FirstOrDefault(Function(f) f.FieldID = id)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.FieldSaveError)
            End Try
        End Sub

        Public Sub DeleteCustomField(parameter As Object)
            Dim target = If(TryCast(parameter, CustomFieldDefinition), EditField)
            If target Is Nothing OrElse target.FieldID <= 0 Then
                RaiseEvent RequestSnackbar("⚠️ يرجى اختيار حقل مخصص لحذفه")
                Return
            End If

            If Errors.SnapMessageService.Confirm($"هل أنت متأكد من حذف الحقل '{target.FieldNameAr}' وكافة القيم المسجلة له في ملفات الموظفين؟", "تأكيد الحذف", Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _hrService.DeleteCustomField(target.FieldID)
                    RaiseEvent RequestSnackbar($"🗑️ تم حذف الحقل المخصص ({target.FieldNameAr}) بنجاح!")
                    NewCustomField(Nothing)
                    LoadData()
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, "تعذر حذف الحقل")
                End Try
            End If
        End Sub
    End Class
End Namespace
