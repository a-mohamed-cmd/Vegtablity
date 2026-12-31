Imports System
Imports System.ComponentModel

Namespace Models.HR
    Public Class EndOfServiceSettlement
        Implements INotifyPropertyChanged

        Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

        Protected Sub OnPropertyChanged(propName As String)
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propName))
        End Sub

        Private _settlementId As Integer
        Private _employeeId As Integer
        Private _employeeCode As String
        Private _employeeName As String
        Private _department As String
        Private _hireDate As DateTime
        Private _endDate As DateTime = DateTime.Today
        Private _serviceYears As Integer = 0
        Private _serviceMonths As Integer = 0
        Private _serviceDays As Integer = 0
        Private _departureReason As String = "Termination"
        Private _lastBasicSalary As Decimal = 0
        Private _lastAllowances As Decimal = 0
        Private _indemnityAmount As Decimal = 0
        Private _unpaidLeaveBalanceDays As Decimal = 0
        Private _unpaidLeaveCompensation As Decimal = 0
        Private _otherEntitlements As Decimal = 0
        Private _deductionsLoans As Decimal = 0
        Private _netSettlementAmount As Decimal = 0
        Private _status As String = "Draft"
        Private _notes As String
        Private _approvedBy As String
        Private _createdAt As DateTime = DateTime.Now
        Private _userId As Integer?
        Private _userName As String
        Private _deviceName As String
        Private _approvedAt As DateTime?
        Private _updatedAt As DateTime?
        Private _displayUserName As String
        Private _canApprovePermission As Boolean = True
        Private _canDeletePermission As Boolean = True
        Private _canPrintPermission As Boolean = True

        ' === Last Month Worked Salary Breakdown (Editable & Persisted) ===
        Private _isHydratingLastMonth As Boolean = False
        Private _isCalculatingEOS As Boolean = False
        Public Property ActiveSettings As PayrollSettings

        Private _lastMonthGrossDays As Decimal = 0
        Private _lastMonthAbsenceDays As Decimal = 0
        Private _lastMonthAbsenceAmount As Decimal = 0
        Private _lastMonthOvertimeHours As Decimal = 0
        Private _lastMonthOvertimeAmount As Decimal = 0
        Private _lastMonthDelayDeductions As Decimal = 0
        Private _lastMonthBasicAmount As Decimal = 0
        Private _lastMonthAllowancesAmount As Decimal = 0
        Private _lastMonthNetSalary As Decimal = 0
        Private _journalId As Integer?

        Public Sub BeginLastMonthHydration()
            _isHydratingLastMonth = True
        End Sub

        Public Sub EndLastMonthHydration()
            _isHydratingLastMonth = False
            RecalculateTotalsOnly()
        End Sub

        Public Property SettlementID As Integer
            Get
                Return _settlementId
            End Get
            Set(value As Integer)
                _settlementId = value
                OnPropertyChanged(NameOf(SettlementID))
                OnPropertyChanged(NameOf(IsDraft))
                OnPropertyChanged(NameOf(CanCardApproveVisible))
                OnPropertyChanged(NameOf(CanCardDeleteVisible))
                OnPropertyChanged(NameOf(CanCardPrintVisible))
            End Set
        End Property

        Public Property EmployeeID As Integer
            Get
                Return _employeeId
            End Get
            Set(value As Integer)
                _employeeId = value
                OnPropertyChanged(NameOf(EmployeeID))
            End Set
        End Property

        Public Property EmployeeCode As String
            Get
                Return _employeeCode
            End Get
            Set(value As String)
                _employeeCode = value
                OnPropertyChanged(NameOf(EmployeeCode))
            End Set
        End Property

        Public Property EmployeeName As String
            Get
                Return _employeeName
            End Get
            Set(value As String)
                _employeeName = value
                OnPropertyChanged(NameOf(EmployeeName))
            End Set
        End Property

        Public Property Department As String
            Get
                Return _department
            End Get
            Set(value As String)
                _department = value
                OnPropertyChanged(NameOf(Department))
            End Set
        End Property

        Public Property HireDate As DateTime
            Get
                Return _hireDate
            End Get
            Set(value As DateTime)
                _hireDate = value
                OnPropertyChanged(NameOf(HireDate))
                Calculate()
            End Set
        End Property

        Public Property EndDate As DateTime
            Get
                Return _endDate
            End Get
            Set(value As DateTime)
                _endDate = value
                OnPropertyChanged(NameOf(EndDate))
                Calculate()
            End Set
        End Property

        Public Property ServiceYears As Integer
            Get
                Return _serviceYears
            End Get
            Set(value As Integer)
                _serviceYears = value
                OnPropertyChanged(NameOf(ServiceYears))
                OnPropertyChanged(NameOf(DurationDescription))
            End Set
        End Property

        Public Property ServiceMonths As Integer
            Get
                Return _serviceMonths
            End Get
            Set(value As Integer)
                _serviceMonths = value
                OnPropertyChanged(NameOf(ServiceMonths))
                OnPropertyChanged(NameOf(DurationDescription))
            End Set
        End Property

        Public Property ServiceDays As Integer
            Get
                Return _serviceDays
            End Get
            Set(value As Integer)
                _serviceDays = value
                OnPropertyChanged(NameOf(ServiceDays))
                OnPropertyChanged(NameOf(DurationDescription))
            End Set
        End Property

        Public Property DepartureReason As String
            Get
                Return _departureReason
            End Get
            Set(value As String)
                _departureReason = value
                OnPropertyChanged(NameOf(DepartureReason))
                Calculate()
            End Set
        End Property

        Public Property LastBasicSalary As Decimal
            Get
                Return _lastBasicSalary
            End Get
            Set(value As Decimal)
                _lastBasicSalary = value
                OnPropertyChanged(NameOf(LastBasicSalary))
                Calculate()
            End Set
        End Property

        Public Property LastAllowances As Decimal
            Get
                Return _lastAllowances
            End Get
            Set(value As Decimal)
                _lastAllowances = value
                OnPropertyChanged(NameOf(LastAllowances))
                Calculate()
            End Set
        End Property

        Public Property IndemnityAmount As Decimal
            Get
                Return _indemnityAmount
            End Get
            Set(value As Decimal)
                _indemnityAmount = value
                OnPropertyChanged(NameOf(IndemnityAmount))
                If Not _isHydratingLastMonth AndAlso Not _isCalculatingEOS Then RecalculateTotalsOnly()
            End Set
        End Property

        Public Property UnpaidLeaveBalanceDays As Decimal
            Get
                Return _unpaidLeaveBalanceDays
            End Get
            Set(value As Decimal)
                _unpaidLeaveBalanceDays = value
                OnPropertyChanged(NameOf(UnpaidLeaveBalanceDays))
                Calculate()
            End Set
        End Property

        Public Property UnpaidLeaveCompensation As Decimal
            Get
                Return _unpaidLeaveCompensation
            End Get
            Set(value As Decimal)
                _unpaidLeaveCompensation = value
                OnPropertyChanged(NameOf(UnpaidLeaveCompensation))
                If Not _isHydratingLastMonth AndAlso Not _isCalculatingEOS Then RecalculateTotalsOnly()
            End Set
        End Property

        Public Property OtherEntitlements As Decimal
            Get
                Return _otherEntitlements
            End Get
            Set(value As Decimal)
                _otherEntitlements = value
                OnPropertyChanged(NameOf(OtherEntitlements))
                Calculate()
            End Set
        End Property

        Public Property DeductionsLoans As Decimal
            Get
                Return _deductionsLoans
            End Get
            Set(value As Decimal)
                _deductionsLoans = value
                OnPropertyChanged(NameOf(DeductionsLoans))
                Calculate()
            End Set
        End Property

        Public Property NetSettlementAmount As Decimal
            Get
                Return _netSettlementAmount
            End Get
            Set(value As Decimal)
                _netSettlementAmount = value
                OnPropertyChanged(NameOf(NetSettlementAmount))
            End Set
        End Property

        Public Property LastMonthGrossDays As Decimal
            Get
                Return _lastMonthGrossDays
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthGrossDays <> clean Then
                    _lastMonthGrossDays = clean
                    OnPropertyChanged(NameOf(LastMonthGrossDays))
                    OnPropertyChanged(NameOf(LastMonthEffectiveWorkDays))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthDerived(recomputeWorkPay:=True, recomputeOt:=False, recomputeAbs:=False)
                End If
            End Set
        End Property

        Public Property LastMonthAbsenceDays As Decimal
            Get
                Return _lastMonthAbsenceDays
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthAbsenceDays <> clean Then
                    _lastMonthAbsenceDays = clean
                    OnPropertyChanged(NameOf(LastMonthAbsenceDays))
                    OnPropertyChanged(NameOf(LastMonthEffectiveWorkDays))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthDerived(recomputeWorkPay:=False, recomputeOt:=False, recomputeAbs:=True)
                End If
            End Set
        End Property

        Public ReadOnly Property LastMonthEffectiveWorkDays As Decimal
            Get
                Return Math.Max(0D, _lastMonthGrossDays - _lastMonthAbsenceDays)
            End Get
        End Property

        Public Property LastMonthAbsenceAmount As Decimal
            Get
                Return _lastMonthAbsenceAmount
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthAbsenceAmount <> clean Then
                    _lastMonthAbsenceAmount = clean
                    OnPropertyChanged(NameOf(LastMonthAbsenceAmount))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthNetOnly()
                End If
            End Set
        End Property

        Public Property LastMonthOvertimeHours As Decimal
            Get
                Return _lastMonthOvertimeHours
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthOvertimeHours <> clean Then
                    _lastMonthOvertimeHours = clean
                    OnPropertyChanged(NameOf(LastMonthOvertimeHours))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthDerived(recomputeWorkPay:=False, recomputeOt:=True, recomputeAbs:=False)
                End If
            End Set
        End Property

        Public Property LastMonthOvertimeAmount As Decimal
            Get
                Return _lastMonthOvertimeAmount
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthOvertimeAmount <> clean Then
                    _lastMonthOvertimeAmount = clean
                    OnPropertyChanged(NameOf(LastMonthOvertimeAmount))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthNetOnly()
                End If
            End Set
        End Property

        Public Property LastMonthDelayDeductions As Decimal
            Get
                Return _lastMonthDelayDeductions
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthDelayDeductions <> clean Then
                    _lastMonthDelayDeductions = clean
                    OnPropertyChanged(NameOf(LastMonthDelayDeductions))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthNetOnly()
                End If
            End Set
        End Property

        Public Property LastMonthBasicAmount As Decimal
            Get
                Return _lastMonthBasicAmount
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthBasicAmount <> clean Then
                    _lastMonthBasicAmount = clean
                    OnPropertyChanged(NameOf(LastMonthBasicAmount))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthNetOnly()
                End If
            End Set
        End Property

        Public Property LastMonthAllowancesAmount As Decimal
            Get
                Return _lastMonthAllowancesAmount
            End Get
            Set(value As Decimal)
                Dim clean = Math.Max(0D, value)
                If _lastMonthAllowancesAmount <> clean Then
                    _lastMonthAllowancesAmount = clean
                    OnPropertyChanged(NameOf(LastMonthAllowancesAmount))
                    If Not _isHydratingLastMonth Then RecalculateLastMonthNetOnly()
                End If
            End Set
        End Property

        Public Property LastMonthNetSalary As Decimal
            Get
                Return _lastMonthNetSalary
            End Get
            Set(value As Decimal)
                If _lastMonthNetSalary <> value Then
                    _lastMonthNetSalary = value
                    OnPropertyChanged(NameOf(LastMonthNetSalary))
                    If Not _isHydratingLastMonth Then RecalculateTotalsOnly()
                End If
            End Set
        End Property

        Public Property JournalID As Integer?
            Get
                Return _journalId
            End Get
            Set(value As Integer?)
                If Not Nullable.Equals(_journalId, value) Then
                    _journalId = value
                    OnPropertyChanged(NameOf(JournalID))
                    OnPropertyChanged(NameOf(HasJournalLinked))
                End If
            End Set
        End Property

        Public ReadOnly Property HasJournalLinked As Boolean
            Get
                Return _journalId.HasValue AndAlso _journalId.Value > 0
            End Get
        End Property

        Public Property Status As String
            Get
                Return _status
            End Get
            Set(value As String)
                _status = If(String.IsNullOrWhiteSpace(value), "Draft", value)
                OnPropertyChanged(NameOf(Status))
                OnPropertyChanged(NameOf(IsApproved))
                OnPropertyChanged(NameOf(IsDraft))
                OnPropertyChanged(NameOf(IsEditable))
                OnPropertyChanged(NameOf(CanCardApproveVisible))
                OnPropertyChanged(NameOf(CanCardDeleteVisible))
            End Set
        End Property

        Public Property Notes As String
            Get
                Return _notes
            End Get
            Set(value As String)
                _notes = value
                OnPropertyChanged(NameOf(Notes))
                OnPropertyChanged(NameOf(HasNotes))
            End Set
        End Property

        Public Property ApprovedBy As String
            Get
                Return _approvedBy
            End Get
            Set(value As String)
                _approvedBy = value
                OnPropertyChanged(NameOf(ApprovedBy))
                OnPropertyChanged(NameOf(CardUserDeviceText))
            End Set
        End Property

        Public Property CreatedAt As DateTime
            Get
                Return _createdAt
            End Get
            Set(value As DateTime)
                _createdAt = value
                OnPropertyChanged(NameOf(CreatedAt))
            End Set
        End Property

        Public Property UserID As Integer?
            Get
                Return _userId
            End Get
            Set(value As Integer?)
                _userId = value
                OnPropertyChanged(NameOf(UserID))
            End Set
        End Property

        Public Property UserName As String
            Get
                Return _userName
            End Get
            Set(value As String)
                _userName = value
                OnPropertyChanged(NameOf(UserName))
                OnPropertyChanged(NameOf(CardUserDeviceText))
            End Set
        End Property

        Public Property DeviceName As String
            Get
                Return _deviceName
            End Get
            Set(value As String)
                _deviceName = value
                OnPropertyChanged(NameOf(DeviceName))
                OnPropertyChanged(NameOf(CardUserDeviceText))
            End Set
        End Property

        Public Property ApprovedAt As DateTime?
            Get
                Return _approvedAt
            End Get
            Set(value As DateTime?)
                _approvedAt = value
                OnPropertyChanged(NameOf(ApprovedAt))
            End Set
        End Property

        Public Property UpdatedAt As DateTime?
            Get
                Return _updatedAt
            End Get
            Set(value As DateTime?)
                _updatedAt = value
                OnPropertyChanged(NameOf(UpdatedAt))
            End Set
        End Property

        Public Property DisplayUserName As String
            Get
                Return _displayUserName
            End Get
            Set(value As String)
                _displayUserName = value
                OnPropertyChanged(NameOf(DisplayUserName))
                OnPropertyChanged(NameOf(CardUserDeviceText))
            End Set
        End Property

        Public Property CanApprovePermission As Boolean
            Get
                Return _canApprovePermission
            End Get
            Set(value As Boolean)
                _canApprovePermission = value
                OnPropertyChanged(NameOf(CanCardApproveVisible))
            End Set
        End Property

        Public Property CanDeletePermission As Boolean
            Get
                Return _canDeletePermission
            End Get
            Set(value As Boolean)
                _canDeletePermission = value
                OnPropertyChanged(NameOf(CanCardDeleteVisible))
            End Set
        End Property

        Public Property CanPrintPermission As Boolean
            Get
                Return _canPrintPermission
            End Get
            Set(value As Boolean)
                _canPrintPermission = value
                OnPropertyChanged(NameOf(CanCardPrintVisible))
            End Set
        End Property

        Public ReadOnly Property IsApproved As Boolean
            Get
                Return String.Equals(Status, "Approved", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(Status, "Paid", StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public ReadOnly Property IsDraft As Boolean
            Get
                Return SettlementID > 0 AndAlso Not IsApproved
            End Get
        End Property

        Public ReadOnly Property IsEditable As Boolean
            Get
                Return Not IsApproved
            End Get
        End Property

        Public ReadOnly Property DepartureReasonArabic As String
            Get
                Select Case DepartureReason
                    Case "Resignation" : Return "استقالة"
                    Case "Termination" : Return "إنهاء خدمة"
                    Case "ContractExpiry" : Return "انتهاء عقد"
                    Case "Retirement" : Return "تقاعد"
                    Case Else : Return "تصفية"
                End Select
            End Get
        End Property

        Public ReadOnly Property HasNotes As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(Notes)
            End Get
        End Property

        Public ReadOnly Property CardUserDeviceText As String
            Get
                Dim u = If(Not String.IsNullOrWhiteSpace(DisplayUserName), DisplayUserName.Trim(),
                        If(Not String.IsNullOrWhiteSpace(UserName), UserName.Trim(),
                        If(Not String.IsNullOrWhiteSpace(ApprovedBy), ApprovedBy.Trim(), "النظام")))
                If String.IsNullOrWhiteSpace(DeviceName) Then Return $"👤 {u}"
                Return $"👤 {u}  •  💻 {DeviceName.Trim()}"
            End Get
        End Property

        Public ReadOnly Property CanCardApproveVisible As Boolean
            Get
                Return IsDraft AndAlso CanApprovePermission
            End Get
        End Property

        Public ReadOnly Property CanCardDeleteVisible As Boolean
            Get
                Return IsDraft AndAlso CanDeletePermission
            End Get
        End Property

        Public ReadOnly Property CanCardPrintVisible As Boolean
            Get
                Return SettlementID > 0 AndAlso CanPrintPermission
            End Get
        End Property

        Public ReadOnly Property DurationDescription As String
            Get
                Return $"{ServiceYears} سنة، {ServiceMonths} شهر، {ServiceDays} يوم"
            End Get
        End Property

        Public Sub RecalculateLastMonthDerived(recomputeWorkPay As Boolean, recomputeOt As Boolean, recomputeAbs As Boolean)
            Dim s = ActiveSettings
            Dim stdDays As Decimal = If(s IsNot Nothing AndAlso s.StandardMonthlyDays > 0, CDec(s.StandardMonthlyDays), 30.0D)
            Dim dailyHrs As Decimal = If(s IsNot Nothing AndAlso s.DailyWorkHours > 0, s.DailyWorkHours, 8.0D)
            Dim otMult As Decimal = If(s IsNot Nothing AndAlso s.OvertimeHourMultiplier > 0, s.OvertimeHourMultiplier, 1.5D)
            Dim absMult As Decimal = If(s IsNot Nothing AndAlso s.AbsenceDayMultiplier > 0, s.AbsenceDayMultiplier, 1.0D)
            Dim isGross As Boolean = s IsNot Nothing AndAlso (String.Equals(s.CalculationBasis, "GrossTotal", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(s.CalculationBasis, "BasicAndAllowances", StringComparison.OrdinalIgnoreCase))

            Dim rateBase As Decimal = If(isGross, _lastBasicSalary + _lastAllowances, _lastBasicSalary)
            Dim dayRate As Decimal = rateBase / stdDays
            Dim hourRate As Decimal = rateBase / (stdDays * dailyHrs)

            If recomputeWorkPay Then
                _lastMonthBasicAmount = Math.Round((_lastBasicSalary / stdDays) * _lastMonthGrossDays, 3)
                _lastMonthAllowancesAmount = Math.Round((_lastAllowances / stdDays) * _lastMonthGrossDays, 3)
                OnPropertyChanged(NameOf(LastMonthBasicAmount))
                OnPropertyChanged(NameOf(LastMonthAllowancesAmount))
            End If
            If recomputeOt Then
                _lastMonthOvertimeAmount = Math.Round(_lastMonthOvertimeHours * hourRate * otMult, 3)
                OnPropertyChanged(NameOf(LastMonthOvertimeAmount))
            End If
            If recomputeAbs Then
                _lastMonthAbsenceAmount = Math.Round(_lastMonthAbsenceDays * dayRate * absMult, 3)
                OnPropertyChanged(NameOf(LastMonthAbsenceAmount))
            End If

            RecalculateLastMonthNetOnly()
        End Sub

        Public Sub RecalculateLastMonthNetOnly()
            _lastMonthNetSalary = Math.Round((_lastMonthBasicAmount + _lastMonthAllowancesAmount + _lastMonthOvertimeAmount) - (_lastMonthAbsenceAmount + _lastMonthDelayDeductions), 3)
            OnPropertyChanged(NameOf(LastMonthNetSalary))
            RecalculateTotalsOnly()
        End Sub

        Public Sub RecalculateTotalsOnly()
            NetSettlementAmount = Math.Max(0D, _lastMonthNetSalary + _indemnityAmount + _unpaidLeaveCompensation + _otherEntitlements - _deductionsLoans)
            OnPropertyChanged(NameOf(NetSettlementAmount))
        End Sub

        Public Sub Calculate()
            If _isHydratingLastMonth Then Return
            _isCalculatingEOS = True
            Try
                Dim totalSalary As Decimal = LastBasicSalary + LastAllowances
                Dim totalDays As Double = Math.Max(0, (EndDate - HireDate).TotalDays)
                Dim decYears As Double = totalDays / 365.25

                _serviceYears = CInt(Math.Floor(decYears))
                Dim remDays As Double = totalDays Mod 365.25
                _serviceMonths = CInt(Math.Floor(remDays / 30.4375))
                _serviceDays = CInt(Math.Floor(remDays Mod 30.4375))

                ' Kuwait Labor Law No. 6/2010: 15 days/yr for first 5 yrs + 1 month/yr thereafter (/30 basis)
                Dim fullIndemnity As Decimal = 0
                If decYears <= 5 Then
                    fullIndemnity = CDec(decYears * (CDbl(totalSalary) * 0.5))
                Else
                    fullIndemnity = CDec((5 * (CDbl(totalSalary) * 0.5)) + ((decYears - 5) * CDbl(totalSalary)))
                End If

                ' Kuwait Labor Law No. 6/2010 Art. 53 Resignation Factors:
                ' <3 yrs: 0%, 3 to <5 yrs: 50% (Half), 5 to <10 yrs: 2/3, >=10 yrs: 100%
                Dim factor As Decimal = 1.0D
                If DepartureReason = "Resignation" Then
                    If decYears < 3 Then
                        factor = 0.0D
                    ElseIf decYears < 5 Then
                        factor = 0.5D
                    ElseIf decYears < 10 Then
                        factor = CDec(2.0 / 3.0)
                    Else
                        factor = 1.0D
                    End If
                End If

                _indemnityAmount = Math.Round(fullIndemnity * factor, 3)
                _unpaidLeaveCompensation = Math.Round((totalSalary / 30.0D) * UnpaidLeaveBalanceDays, 3)

                OnPropertyChanged(NameOf(ServiceYears))
                OnPropertyChanged(NameOf(ServiceMonths))
                OnPropertyChanged(NameOf(ServiceDays))
                OnPropertyChanged(NameOf(DurationDescription))
                OnPropertyChanged(NameOf(IndemnityAmount))
                OnPropertyChanged(NameOf(UnpaidLeaveCompensation))
            Finally
                _isCalculatingEOS = False
            End Try
            RecalculateTotalsOnly()
        End Sub
    End Class
End Namespace
