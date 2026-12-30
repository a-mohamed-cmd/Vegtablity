Imports System
Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models.HR
Imports Vegtablity.Services

Namespace ViewModels
    Public Class HRPayrollViewModel
        Inherits BaseViewModel

        Private ReadOnly _hrService As New HRService()
        Private ReadOnly _printer As New HRDocumentPrinter()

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

        ' === Month & Year Generator Selection ===
        Private _selectedMonth As Integer = DateTime.Today.Month
        Public Property SelectedMonth As Integer
            Get
                Return _selectedMonth
            End Get
            Set(value As Integer)
                If SetProperty(_selectedMonth, value) Then
                    SyncSelectedBatchWithMonthYear()
                    NotifyBatchStatusChanged()
                End If
            End Set
        End Property

        Private _selectedYear As Integer = DateTime.Today.Year
        Public Property SelectedYear As Integer
            Get
                Return _selectedYear
            End Get
            Set(value As Integer)
                If SetProperty(_selectedYear, value) Then
                    SyncSelectedBatchWithMonthYear()
                    NotifyBatchStatusChanged()
                End If
            End Set
        End Property

        Public Property MonthsList As ObservableCollection(Of Integer)
        Public Property YearsList As ObservableCollection(Of Integer)

        ' === Collections & Models ===
        Public Property Batches As ObservableCollection(Of PayrollBatch)

        Private _isSyncing As Boolean = False
        Private _selectedBatch As PayrollBatch
        Public Property SelectedBatch As PayrollBatch
            Get
                Return _selectedBatch
            End Get
            Set(value As PayrollBatch)
                If SetProperty(_selectedBatch, value) Then
                    If value IsNot Nothing Then
                        If Not _isSyncing Then
                            _selectedMonth = value.Month
                            OnPropertyChanged(NameOf(SelectedMonth))
                            _selectedYear = value.Year
                            OnPropertyChanged(NameOf(SelectedYear))
                        End If
                        LoadBatchDetails(value.BatchID)
                    Else
                        PayrollDetailsList.Clear()
                        ApplyEmployeeSearchFilter()
                    End If
                    NotifyBatchStatusChanged()
                End If
            End Set
        End Property

        Public Property PayrollDetailsList As ObservableCollection(Of PayrollDetail)
        Public Property FilteredPayrollDetails As ObservableCollection(Of PayrollDetail)

        Private _searchText As String = String.Empty
        Public Property SearchText As String
            Get
                Return _searchText
            End Get
            Set(value As String)
                If SetProperty(_searchText, value) Then
                    ApplyEmployeeSearchFilter()
                End If
            End Set
        End Property

        Private _isRulesBannerVisible As Boolean = False
        Public Property IsRulesBannerVisible As Boolean
            Get
                Return _isRulesBannerVisible
            End Get
            Set(value As Boolean)
                If SetProperty(_isRulesBannerVisible, value) Then
                    OnPropertyChanged(NameOf(RulesToggleToolTip))
                End If
            End Set
        End Property

        Public ReadOnly Property RulesToggleToolTip As String
            Get
                Return If(IsRulesBannerVisible, "إخفاء شريط ضوابط الرواتب لتكبير الجدول", "إظهار شريط ضوابط احتساب الرواتب المعتمدة")
            End Get
        End Property

        ' === Permissions & Dynamic Button Visibility (rolles.md §7.7) ===
        Public ReadOnly Property CanAddPayroll As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd
            End Get
        End Property

        Public ReadOnly Property CanEditPayroll As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit
            End Get
        End Property

        Public ReadOnly Property CanPrintPayroll As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint
            End Get
        End Property

        Public ReadOnly Property UnsavedChangesCount As Integer
            Get
                If PayrollDetailsList Is Nothing Then Return 0
                Return PayrollDetailsList.Where(Function(d) d.IsDirty).Count()
            End Get
        End Property

        Public ReadOnly Property HasUnsavedChanges As Boolean
            Get
                Return UnsavedChangesCount > 0
            End Get
        End Property

        Public ReadOnly Property SaveAllBadgeText As String
            Get
                Dim cnt = UnsavedChangesCount
                Return If(cnt > 0, $"حفظ الكل ({cnt})", "حفظ الكل")
            End Get
        End Property

        ' === Batch Approval State Properties ===
        Public ReadOnly Property IsBatchApproved As Boolean
            Get
                Return SelectedBatch IsNot Nothing AndAlso SelectedBatch.IsApproved
            End Get
        End Property

        Public ReadOnly Property IsBatchEditable As Boolean
            Get
                Return SelectedBatch IsNot Nothing AndAlso SelectedBatch.IsEditable
            End Get
        End Property

        Public ReadOnly Property CanGenerateBatchVisible As Boolean
            Get
                If Not CanAddPayroll Then Return False
                If SelectedBatch IsNot Nothing AndAlso SelectedBatch.Month = SelectedMonth AndAlso SelectedBatch.Year = SelectedYear AndAlso SelectedBatch.IsApproved Then
                    Return False
                End If
                Return True
            End Get
        End Property

        Public ReadOnly Property CanSaveAllVisible As Boolean
            Get
                Return IsBatchEditable AndAlso CanEditPayroll AndAlso HasUnsavedChanges
            End Get
        End Property

        Public ReadOnly Property CanApproveOrUnapproveVisible As Boolean
            Get
                If Not CanEditPayroll OrElse SelectedBatch Is Nothing Then Return False
                Return IsBatchApproved OrElse (PayrollDetailsList IsNot Nothing AndAlso PayrollDetailsList.Count > 0)
            End Get
        End Property

        Public ReadOnly Property CanPrintBatchVisible As Boolean
            Get
                Return CanPrintPayroll AndAlso SelectedBatch IsNot Nothing AndAlso PayrollDetailsList IsNot Nothing AndAlso PayrollDetailsList.Count > 0
            End Get
        End Property

        Public ReadOnly Property HasJournalLinked As Boolean
            Get
                Return SelectedBatch IsNot Nothing AndAlso SelectedBatch.JournalID.HasValue AndAlso SelectedBatch.JournalID.Value > 0
            End Get
        End Property

        Public ReadOnly Property JournalDisplayText As String
            Get
                If HasJournalLinked Then
                    Return $"📒 قيد #{SelectedBatch.JournalID.Value}"
                End If
                Return String.Empty
            End Get
        End Property

        Public ReadOnly Property ApproveButtonText As String
            Get
                If IsBatchApproved Then
                    Return "فك الاعتماد"
                Else
                    Return "اعتماد"
                End If
            End Get
        End Property

        Public ReadOnly Property ApproveButtonToolTip As String
            Get
                If IsBatchApproved Then
                    Return "إلغاء اعتماد المسير وحذف القيد التلقائي (إن وجد) لإعادة التعديل"
                Else
                    Return "اعتماد مسير الرواتب نهائياً وترحيل القيد المحاسبي التلقائي"
                End If
            End Get
        End Property

        Public ReadOnly Property ApproveButtonBackground As String
            Get
                If IsBatchApproved Then
                    Return "#E11D48" ' Bold Red for Unapprove
                Else
                    Return "#10B981" ' Emerald Green for Approve
                End If
            End Get
        End Property

        ' === Events & Commands ===
        Public Event RequestSnackbar As Action(Of String)

        Public Property NextPageCommand As ICommand
        Public Property PreviousPageCommand As ICommand
        Public Property GenerateBatchCommand As ICommand
        Public Property RegenerateEmployeeCommand As ICommand
        Public Property SaveDetailCommand As ICommand
        Public Property SaveAllCommand As ICommand
        Public Property ApproveBatchCommand As ICommand
        Public Property PrintPayslipCommand As ICommand
        Public Property PrintFullBatchCommand As ICommand
        Public Property ExportPdfCommand As ICommand
        Public Property ExportCsvCommand As ICommand
        Public Property ToggleRulesBannerCommand As ICommand
        Public Property ClearSearchCommand As ICommand
        Public Property RefreshCommand As ICommand

        ' === Active Payroll Settings & Rules Permissions ===
        Private _activePayrollSettings As PayrollSettings
        Public Property ActivePayrollSettings As PayrollSettings
            Get
                Return _activePayrollSettings
            End Get
            Set(value As PayrollSettings)
                If SetProperty(_activePayrollSettings, value) Then
                    PayrollDetail.CurrentSettings = value
                End If
            End Set
        End Property

        Private _canModifyRules As Boolean = False
        Public Property CanModifyRules As Boolean
            Get
                Return _canModifyRules
            End Get
            Set(value As Boolean)
                SetProperty(_canModifyRules, value)
            End Set
        End Property

        Public Sub New()
            Batches = New ObservableCollection(Of PayrollBatch)()
            PayrollDetailsList = New ObservableCollection(Of PayrollDetail)()
            FilteredPayrollDetails = New ObservableCollection(Of PayrollDetail)()

            MonthsList = New ObservableCollection(Of Integer) From {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12}
            YearsList = New ObservableCollection(Of Integer) From {DateTime.Today.Year - 1, DateTime.Today.Year, DateTime.Today.Year + 1}

            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            GenerateBatchCommand = New RelayCommand(AddressOf GenerateBatch, Function() CanAddPayroll)
            RegenerateEmployeeCommand = New RelayCommand(AddressOf RegenerateSingleEmployee, Function() CanAddPayroll AndAlso IsBatchEditable)
            SaveDetailCommand = New RelayCommand(AddressOf SaveDetail, Function() CanEditPayroll AndAlso IsBatchEditable)
            SaveAllCommand = New RelayCommand(AddressOf SaveAllPayroll, Function() CanEditPayroll AndAlso IsBatchEditable AndAlso HasUnsavedChanges)
            ApproveBatchCommand = New RelayCommand(AddressOf ApproveBatch, Function() CanApproveOrUnapproveVisible)
            PrintPayslipCommand = New RelayCommand(AddressOf PrintPayslip, Function() CanPrintPayroll)
            PrintFullBatchCommand = New RelayCommand(AddressOf PrintFullBatch, Function() CanPrintBatchVisible)
            ExportPdfCommand = New RelayCommand(AddressOf ExportBatchPdf, Function() CanPrintBatchVisible)
            ExportCsvCommand = New RelayCommand(AddressOf ExportBatchCsv, Function() CanPrintBatchVisible)
            ToggleRulesBannerCommand = New RelayCommand(Sub() IsRulesBannerVisible = Not IsRulesBannerVisible)
            ClearSearchCommand = New RelayCommand(Sub() SearchText = String.Empty)
            RefreshCommand = New RelayCommand(Sub()
                                                  LoadPayrollSettings()
                                                  LoadBatches()
                                              End Sub)

            LoadPermissions("HRPayroll")
            NotifyBatchStatusChanged()
            CheckRulesPermissions()
            LoadPayrollSettings()
            LoadBatches()
        End Sub

        Public Sub CheckRulesPermissions()
            Try
                Dim permService As New Services.PermissionService()
                If Services.Session.CurrentUser IsNot Nothing Then
                    Dim roleID = Services.Session.CurrentUser.RoleID
                    Dim canViewSettings = permService.CanViewForm(roleID, "HRSettings")
                    Dim hrSettingsPerm = permService.GetPermissionsForForm(roleID, "HRSettings")
                    CanModifyRules = canViewSettings AndAlso (hrSettingsPerm.CanEdit OrElse hrSettingsPerm.CanAdd)
                Else
                    CanModifyRules = True
                End If
            Catch ex As Exception
                CanModifyRules = False
            End Try
        End Sub

        Public Sub LoadPayrollSettings()
            Try
                ActivePayrollSettings = _hrService.GetPayrollSettings()
            Catch ex As Exception
                ActivePayrollSettings = New PayrollSettings()
            End Try
            PayrollDetail.CurrentSettings = ActivePayrollSettings
        End Sub

        Private Sub LoadBatches()
            Try
                Dim res = _hrService.GetPayrollBatchesPaged(CurrentPage, PageSize)
                Batches.Clear()
                For Each b In res.Data
                    Batches.Add(b)
                Next
                TotalRecords = res.TotalCount
                NotifyPaginationChanged()

                If Batches.Any() AndAlso SelectedBatch Is Nothing Then
                    SelectedBatch = Batches.First()
                ElseIf SelectedBatch IsNot Nothing Then
                    Dim matching = Batches.FirstOrDefault(Function(b) b.BatchID = SelectedBatch.BatchID)
                    If matching IsNot Nothing Then
                        SyncBatchHeaderValues(SelectedBatch, matching)
                    End If
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollLoadBatchesError, "HRPayrollViewModel")
            End Try
        End Sub

        Private Sub LoadBatchDetails(batchID As Integer)
            Try
                Dim batch = _hrService.GetPayrollBatchDetails(batchID)
                If batch IsNot Nothing Then
                    For Each existing In PayrollDetailsList
                        RemoveHandler existing.PropertyChanged, AddressOf OnDetailPropertyChanged
                    Next
                    PayrollDetailsList.Clear()
                    For Each d In batch.Details
                        AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                        PayrollDetailsList.Add(d)
                    Next
                    If SelectedBatch IsNot Nothing Then
                        SyncBatchHeaderValues(SelectedBatch, batch)
                        SelectedBatch.Details = PayrollDetailsList
                        SelectedBatch.RecalculateTotals()
                    End If
                    ApplyEmployeeSearchFilter()
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollLoadDetailsError, "HRPayrollViewModel")
            End Try
        End Sub

        Private Sub SyncBatchHeaderValues(target As PayrollBatch, source As PayrollBatch)
            If target Is Nothing OrElse source Is Nothing Then Return
            target.TotalBasic = source.TotalBasic
            target.TotalAllowances = source.TotalAllowances
            target.TotalOvertime = source.TotalOvertime
            target.TotalDeductions = source.TotalDeductions
            target.TotalNetSalary = source.TotalNetSalary
            target.Status = source.Status
            target.ApprovedBy = source.ApprovedBy
            target.ApprovedAt = source.ApprovedAt
            target.JournalID = source.JournalID
        End Sub

        Public Sub ApplyEmployeeSearchFilter()
            FilteredPayrollDetails.Clear()
            If PayrollDetailsList Is Nothing Then Return

            Dim terms = SearchFilterHelper.ParseSearchTerms(SearchText)
            For Each d In PayrollDetailsList
                If terms.Length = 0 Then
                    FilteredPayrollDetails.Add(d)
                Else
                    Dim statusText = If(String.Equals(d.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase), "مدفوع Paid", "غير مدفوع Unpaid")
                    Dim values As New List(Of String) From {
                        If(d.EmployeeCode, String.Empty),
                        If(d.EmployeeName, String.Empty),
                        If(d.Department, String.Empty),
                        If(d.JobTitle, String.Empty),
                        statusText,
                        If(d.Notes, String.Empty)
                    }
                    SearchFilterHelper.AppendSearchableAmount(values, d.NetSalary)
                    SearchFilterHelper.AppendSearchableAmount(values, d.BasicSalary)
                    If SearchFilterHelper.MatchesSearchTerms(terms, values.ToArray()) Then
                        FilteredPayrollDetails.Add(d)
                    End If
                End If
            Next
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If SelectedBatch IsNot Nothing Then
                SelectedBatch.RecalculateTotals()
            End If
            If e.PropertyName = NameOf(PayrollDetail.IsDirty) OrElse e.PropertyName = NameOf(PayrollDetail.NetSalary) Then
                NotifyBatchStatusChanged()
            End If
        End Sub

        Private Sub SyncSelectedBatchWithMonthYear()
            If _isSyncing Then Return
            _isSyncing = True
            Try
                If Batches IsNot Nothing Then
                    Dim matching = Batches.FirstOrDefault(Function(b) b.Month = _selectedMonth AndAlso b.Year = _selectedYear)
                    If matching IsNot Nothing Then
                        If _selectedBatch IsNot matching Then
                            SelectedBatch = matching
                        End If
                    Else
                        ' فحص قاعدة البيانات عبر الإجراء المخزن للتأكد إن كان الشهر موجوداً بصفحة أخرى
                        Dim dbBatch = _hrService.GetPayrollBatchByMonthYear(_selectedMonth, _selectedYear)
                        If dbBatch IsNot Nothing Then
                            SelectedBatch = dbBatch
                        End If
                    End If
                End If
            Catch
            Finally
                _isSyncing = False
            End Try
        End Sub

        Private Sub GenerateBatch(parameter As Object)
            If Not CanAddPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoAddPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            Try
                ' 1. التحقق أولاً من القائمة المحملة محلياً
                Dim existingBatch = Batches.FirstOrDefault(Function(b) b.Month = SelectedMonth AndAlso b.Year = SelectedYear)

                ' 2. إذا لم يكن بالقائمة المحملة، استعلام قاعدة البيانات عبر SP للتحقق من حالة الشهر المحدد
                If existingBatch Is Nothing Then
                    existingBatch = _hrService.GetPayrollBatchByMonthYear(SelectedMonth, SelectedYear)
                End If

                ' 3. منع التوليد إذا كان المسير معتمداً ومقفلاً
                If existingBatch IsNot Nothing AndAlso existingBatch.IsApproved Then
                    SelectedBatch = existingBatch
                    Errors.SnapMessageService.ShowWarning(
                        Errors.SystemMessages.HR.PayrollGenerateLocked(SelectedMonth, SelectedYear),
                        Errors.SystemMessages.HR.PayrollLockedTitle,
                        "HRPayrollViewModel")
                    Return
                End If

                Dim user = If(Session.CurrentUser?.Username, "Admin")
                Dim batchID = _hrService.GeneratePayrollBatch(SelectedMonth, SelectedYear, user)
                LoadBatches()
                SelectedBatch = Batches.FirstOrDefault(Function(b) b.BatchID = batchID)
                If SelectedBatch Is Nothing Then
                    SelectedBatch = _hrService.GetPayrollBatchDetails(batchID)
                End If
                NotifyBatchStatusChanged()
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.PayrollGeneratedSuccess(SelectedMonth, SelectedYear), "HRPayrollViewModel")
            Catch ex As Exception
                Dim msg = ex.Message
                If msg.Contains("لا يمكن توليد مسير رواتب جديد") OrElse msg.Contains("إلغاء الاعتماد") Then
                    Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollLockedShort(SelectedMonth, SelectedYear), Errors.SystemMessages.HR.PayrollLockedTitle, msg)
                Else
                    Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollGenerateError, "HRPayrollViewModel")
                End If
            End Try
        End Sub

        Public Sub RegenerateSingleEmployee(parameter As Object)
            If Not CanAddPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoAddPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            If IsBatchApproved Then
                Errors.SnapMessageService.ShowWarning(
                    Errors.SystemMessages.HR.PayrollGenerateLocked(SelectedMonth, SelectedYear),
                    Errors.SystemMessages.HR.PayrollLockedTitle,
                    "HRPayrollViewModel")
                Return
            End If

            Dim detail = TryCast(parameter, PayrollDetail)
            If detail Is Nothing OrElse detail.EmployeeID <= 0 Then Return

            Try
                Dim user = If(Session.CurrentUser?.Username, "Admin")
                Dim batchID = _hrService.GeneratePayrollBatch(SelectedMonth, SelectedYear, user, detail.EmployeeID)
                LoadBatchDetails(batchID)
                LoadBatches()
                Dim refreshed = Batches.FirstOrDefault(Function(b) b.BatchID = batchID)
                If refreshed IsNot Nothing Then
                    SelectedBatch = refreshed
                End If
                NotifyBatchStatusChanged()
                Errors.SnapMessageService.ShowSuccess($"✅ تم إعادة احتساب وتوليد راتب الموظف ({detail.EmployeeName}) بنجاح", "HRPayrollViewModel")
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollGenerateError, "HRPayrollViewModel")
            End Try
        End Sub

        Public Sub SaveDetail(parameter As Object)
            If Not CanEditPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoEditPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            If IsBatchApproved Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollDetailLocked, Errors.SystemMessages.HR.PayrollLockedTitle, "HRPayrollViewModel")
                Return
            End If

            Dim d = TryCast(parameter, PayrollDetail)
            If d Is Nothing Then Return
            Try
                d.Recalculate()
                _hrService.SavePayrollDetail(d)
                If SelectedBatch IsNot Nothing Then
                    SelectedBatch.RecalculateTotals()
                End If
                NotifyBatchStatusChanged()
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.PayrollDetailSaved(d.EmployeeName, d.NetSalary), "HRPayrollViewModel")
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollDetailSaveError, "HRPayrollViewModel")
            End Try
        End Sub

        Public Function SaveAllPayrollInternal(showNoChangesMessage As Boolean) As Boolean
            If Not CanEditPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoEditPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return False
            End If

            If SelectedBatch Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollSelectBatchFirst, "تنبيه", "HRPayrollViewModel")
                Return False
            End If

            If IsBatchApproved Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollDetailLocked, Errors.SystemMessages.HR.PayrollLockedTitle, "HRPayrollViewModel")
                Return False
            End If

            Dim dirtyRows = PayrollDetailsList.Where(Function(d) d.IsDirty).ToList()
            If dirtyRows.Count = 0 Then
                If showNoChangesMessage Then
                    Errors.SnapMessageService.ShowInfo(Errors.SystemMessages.HR.PayrollSaveAllNoChanges, "HRPayrollViewModel")
                End If
                Return True
            End If

            Try
                For Each d In dirtyRows
                    d.Recalculate()
                Next

                Dim updatedBatch = _hrService.SavePayrollBatchJson(SelectedBatch.BatchID, dirtyRows)
                If updatedBatch IsNot Nothing Then
                    SyncBatchHeaderValues(SelectedBatch, updatedBatch)
                    Dim listEntry = Batches.FirstOrDefault(Function(b) b.BatchID = updatedBatch.BatchID)
                    If listEntry IsNot Nothing AndAlso listEntry IsNot SelectedBatch Then
                        SyncBatchHeaderValues(listEntry, updatedBatch)
                    End If
                Else
                    SelectedBatch.RecalculateTotals()
                End If

                NotifyBatchStatusChanged()
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.PayrollSaveAllSuccess(dirtyRows.Count), "HRPayrollViewModel")
                Return True
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollSaveAllError, "HRPayrollViewModel")
                Return False
            End Try
        End Function

        Private Sub SaveAllPayroll(parameter As Object)
            SaveAllPayrollInternal(showNoChangesMessage:=True)
        End Sub

        Private Sub ApproveBatch(parameter As Object)
            If Not CanEditPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoEditPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            If SelectedBatch Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollSelectBatchFirst, "تنبيه", "HRPayrollViewModel")
                Return
            End If

            If SelectedBatch.IsApproved Then
                ' Re-open / Unapprove batch (Trigger deletes linked JournalEntries & resets JournalID)
                If Errors.SnapMessageService.Confirm(Errors.SystemMessages.HR.ConfirmUnapprovePayroll(SelectedBatch.Month, SelectedBatch.Year), Errors.SystemMessages.HR.PayrollUnapproveTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.HR.PayrollUnapproveBtn, Errors.SystemMessages.Common.BtnBack) Then
                    Try
                        Dim updated = _hrService.UnapprovePayrollBatch(SelectedBatch.BatchID)
                        If updated IsNot Nothing Then
                            SyncBatchHeaderValues(SelectedBatch, updated)
                            Dim listEntry = Batches.FirstOrDefault(Function(b) b.BatchID = updated.BatchID)
                            If listEntry IsNot Nothing AndAlso listEntry IsNot SelectedBatch Then
                                SyncBatchHeaderValues(listEntry, updated)
                            End If
                        Else
                            SelectedBatch.Status = "Draft"
                            SelectedBatch.ApprovedBy = Nothing
                            SelectedBatch.ApprovedAt = Nothing
                            SelectedBatch.JournalID = Nothing
                        End If
                        NotifyBatchStatusChanged()
                        Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.PayrollUnapprovedSuccess, "HRPayrollViewModel")
                    Catch ex As Exception
                        Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollUnapproveError, "HRPayrollViewModel")
                    End Try
                End If
            Else
                ' Check unsaved row edits BEFORE final approval
                If HasUnsavedChanges Then
                    If Errors.SnapMessageService.Confirm(
                        Errors.SystemMessages.HR.PayrollUnsavedBeforeApproveMsg(UnsavedChangesCount),
                        Errors.SystemMessages.HR.PayrollUnsavedBeforeApproveTitle,
                        Errors.SnapConfirmIntent.Question,
                        Errors.SystemMessages.HR.PayrollUnsavedBeforeApproveBtn,
                        Errors.SystemMessages.Common.BtnCancel) Then
                        If Not SaveAllPayrollInternal(showNoChangesMessage:=False) Then Return
                    Else
                        Return
                    End If
                End If

                ' Final approve batch (Trigger creates Auto-Journal if enabled)
                If Errors.SnapMessageService.Confirm(Errors.SystemMessages.HR.ConfirmApprovePayroll(SelectedBatch.Month, SelectedBatch.Year), Errors.SystemMessages.HR.PayrollApproveTitle, Errors.SnapConfirmIntent.Question, Errors.SystemMessages.HR.PayrollApproveBtn, Errors.SystemMessages.Common.BtnCancel) Then
                    Try
                        Dim user = If(Session.CurrentUser?.Username, "Admin")
                        Dim updated = _hrService.ApprovePayrollBatch(SelectedBatch.BatchID, user)
                        If updated IsNot Nothing Then
                            SyncBatchHeaderValues(SelectedBatch, updated)
                            Dim listEntry = Batches.FirstOrDefault(Function(b) b.BatchID = updated.BatchID)
                            If listEntry IsNot Nothing AndAlso listEntry IsNot SelectedBatch Then
                                SyncBatchHeaderValues(listEntry, updated)
                            End If
                        Else
                            SelectedBatch.Status = "Approved"
                            SelectedBatch.ApprovedBy = user
                            SelectedBatch.ApprovedAt = DateTime.Now
                        End If
                        NotifyBatchStatusChanged()
                        Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.PayrollApprovedSuccess, "HRPayrollViewModel")
                    Catch ex As Exception
                        Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollApproveError, "HRPayrollViewModel")
                    End Try
                End If
            End If
        End Sub

        Public Sub NotifyBatchStatusChanged()
            OnPropertyChanged(NameOf(CanAddPayroll))
            OnPropertyChanged(NameOf(CanEditPayroll))
            OnPropertyChanged(NameOf(CanPrintPayroll))
            OnPropertyChanged(NameOf(IsBatchApproved))
            OnPropertyChanged(NameOf(IsBatchEditable))
            OnPropertyChanged(NameOf(HasUnsavedChanges))
            OnPropertyChanged(NameOf(UnsavedChangesCount))
            OnPropertyChanged(NameOf(SaveAllBadgeText))
            OnPropertyChanged(NameOf(CanGenerateBatchVisible))
            OnPropertyChanged(NameOf(CanSaveAllVisible))
            OnPropertyChanged(NameOf(CanApproveOrUnapproveVisible))
            OnPropertyChanged(NameOf(CanPrintBatchVisible))
            OnPropertyChanged(NameOf(HasJournalLinked))
            OnPropertyChanged(NameOf(JournalDisplayText))
            OnPropertyChanged(NameOf(ApproveButtonText))
            OnPropertyChanged(NameOf(ApproveButtonToolTip))
            OnPropertyChanged(NameOf(ApproveButtonBackground))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub PrintPayslip(parameter As Object)
            If Not CanPrintPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoPrintPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            Dim detail = TryCast(parameter, PayrollDetail)
            If detail Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollSelectEmpSlip, "تنبيه", "HRPayrollViewModel")
                Return
            End If

            Dim emp = _hrService.GetEmployeeById(detail.EmployeeID)
            _printer.PrintSalaryPayslip(emp, detail, SelectedBatch)
        End Sub

        Private Sub PrintFullBatch(parameter As Object)
            If Not CanPrintPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoPrintPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            Dim rowsToPrint = If(String.IsNullOrWhiteSpace(SearchText), PayrollDetailsList, FilteredPayrollDetails)
            If SelectedBatch Is Nothing OrElse rowsToPrint Is Nothing OrElse Not rowsToPrint.Any() Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoDataToPrint, "تنبيه", "HRPayrollViewModel")
                Return
            End If

            _printer.PrintPayrollBatchReport(SelectedBatch, rowsToPrint)
        End Sub

        Private Sub ExportBatchPdf(parameter As Object)
            If Not CanPrintPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoPrintPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            Dim rowsToExport = If(String.IsNullOrWhiteSpace(SearchText), PayrollDetailsList.ToList(), FilteredPayrollDetails.ToList())
            If SelectedBatch Is Nothing OrElse rowsToExport.Count = 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoDataToPrint, "تنبيه", "HRPayrollViewModel")
                Return
            End If

            Helpers.ReportExporter.ExportPayrollBatchToPdf(SelectedBatch, rowsToExport)
        End Sub

        Private Sub ExportBatchCsv(parameter As Object)
            If Not CanPrintPayroll Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoPrintPerm, "تنبيه الصلاحيات", "HRPayrollViewModel")
                Return
            End If

            Dim rowsToExport = If(String.IsNullOrWhiteSpace(SearchText), PayrollDetailsList.ToList(), FilteredPayrollDetails.ToList())
            If SelectedBatch Is Nothing OrElse rowsToExport.Count = 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.HR.PayrollNoDataToPrint, "تنبيه", "HRPayrollViewModel")
                Return
            End If

            Helpers.ReportExporter.ExportPayrollBatchToCsv(SelectedBatch, rowsToExport)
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
                LoadBatches()
            End If
        End Sub

        Public Sub GoToPreviousPage()
            If HasPreviousPage Then
                CurrentPage -= 1
                LoadBatches()
            End If
        End Sub
    End Class
End Namespace
