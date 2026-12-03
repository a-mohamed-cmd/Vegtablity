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
                    End If
                    NotifyBatchStatusChanged()
                End If
            End Set
        End Property

        Public Property PayrollDetailsList As ObservableCollection(Of PayrollDetail)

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

        Public ReadOnly Property ApproveButtonText As String
            Get
                If IsBatchApproved Then
                    Return "إلغاء الاعتماد"
                Else
                    Return "اعتماد"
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
        Public Property ApproveBatchCommand As ICommand
        Public Property PrintPayslipCommand As ICommand
        Public Property PrintFullBatchCommand As ICommand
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

            MonthsList = New ObservableCollection(Of Integer) From {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12}
            YearsList = New ObservableCollection(Of Integer) From {DateTime.Today.Year - 1, DateTime.Today.Year, DateTime.Today.Year + 1}

            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            GenerateBatchCommand = New RelayCommand(AddressOf GenerateBatch)
            RegenerateEmployeeCommand = New RelayCommand(AddressOf RegenerateSingleEmployee)
            SaveDetailCommand = New RelayCommand(AddressOf SaveDetail)
            ApproveBatchCommand = New RelayCommand(AddressOf ApproveBatch)
            PrintPayslipCommand = New RelayCommand(AddressOf PrintPayslip)
            PrintFullBatchCommand = New RelayCommand(AddressOf PrintFullBatch)
            RefreshCommand = New RelayCommand(Sub()
                                                  LoadPayrollSettings()
                                                  LoadBatches()
                                              End Sub)

            LoadPermissions("HRPayroll")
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
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب مسيرات الرواتب")
            End Try
        End Sub

        Private Sub LoadBatchDetails(batchID As Integer)
            Try
                Dim batch = _hrService.GetPayrollBatchDetails(batchID)
                If batch IsNot Nothing Then
                    PayrollDetailsList.Clear()
                    For Each d In batch.Details
                        AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                        PayrollDetailsList.Add(d)
                    Next
                    If SelectedBatch IsNot Nothing Then
                        SelectedBatch.Details = PayrollDetailsList
                        SelectedBatch.RecalculateTotals()
                    End If
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب تفاصيل المسير")
            End Try
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If SelectedBatch IsNot Nothing Then
                SelectedBatch.RecalculateTotals()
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
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollGeneratedSuccess(SelectedMonth, SelectedYear))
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
                RaiseEvent RequestSnackbar($"✅ تم إعادة احتساب وتوليد راتب الموظف ({detail.EmployeeName}) بنجاح")
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.HR.PayrollGenerateError, "HRPayrollViewModel")
            End Try
        End Sub

        Public Sub SaveDetail(parameter As Object)
            If IsBatchApproved Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollDetailLocked)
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
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollDetailSaved(d.EmployeeName, d.NetSalary))
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.PayrollDetailSaveError)
            End Try
        End Sub

        Private Sub ApproveBatch(parameter As Object)
            If SelectedBatch Is Nothing Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollSelectBatchFirst)
                Return
            End If

            If SelectedBatch.IsApproved Then
                ' Re-open / Unapprove batch
                If Errors.SnapMessageService.Confirm(Errors.SystemMessages.HR.ConfirmUnapprovePayroll(SelectedBatch.Month, SelectedBatch.Year), Errors.SystemMessages.HR.PayrollUnapproveTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.HR.PayrollUnapproveBtn, Errors.SystemMessages.Common.BtnBack) Then
                    Try
                        _hrService.UnapprovePayrollBatch(SelectedBatch.BatchID)
                        SelectedBatch.Status = "Draft"
                        SelectedBatch.ApprovedBy = Nothing
                        SelectedBatch.ApprovedAt = Nothing
                        NotifyBatchStatusChanged()
                        RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollUnapprovedSuccess)
                    Catch ex As Exception
                        Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.PayrollUnapproveError)
                    End Try
                End If
            Else
                ' Final approve batch
                If Errors.SnapMessageService.Confirm(Errors.SystemMessages.HR.ConfirmApprovePayroll(SelectedBatch.Month, SelectedBatch.Year), Errors.SystemMessages.HR.PayrollApproveTitle, Errors.SnapConfirmIntent.Question, Errors.SystemMessages.HR.PayrollApproveBtn, Errors.SystemMessages.Common.BtnCancel) Then
                    Try
                        Dim user = If(Session.CurrentUser?.Username, "Admin")
                        _hrService.ApprovePayrollBatch(SelectedBatch.BatchID, user)
                        SelectedBatch.Status = "Approved"
                        SelectedBatch.ApprovedBy = user
                        SelectedBatch.ApprovedAt = DateTime.Now
                        NotifyBatchStatusChanged()
                        RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollApprovedSuccess)
                    Catch ex As Exception
                        Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.HR.PayrollApproveError)
                    End Try
                End If
            End If
        End Sub

        Public Sub NotifyBatchStatusChanged()
            OnPropertyChanged(NameOf(IsBatchApproved))
            OnPropertyChanged(NameOf(IsBatchEditable))
            OnPropertyChanged(NameOf(ApproveButtonText))
            OnPropertyChanged(NameOf(ApproveButtonBackground))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub PrintPayslip(parameter As Object)
            Dim detail = TryCast(parameter, PayrollDetail)
            If detail Is Nothing Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollSelectEmpSlip)
                Return
            End If

            Dim emp = _hrService.GetEmployeeById(detail.EmployeeID)
            _printer.PrintSalaryPayslip(emp, detail, SelectedBatch)
        End Sub

        Private Sub PrintFullBatch(parameter As Object)
            If SelectedBatch Is Nothing OrElse Not PayrollDetailsList.Any() Then
                RaiseEvent RequestSnackbar(Errors.SystemMessages.HR.PayrollNoDataToPrint)
                Return
            End If

            _printer.PrintPayrollBatchReport(SelectedBatch, PayrollDetailsList)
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
