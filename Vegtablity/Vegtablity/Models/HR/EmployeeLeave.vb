Imports System
Imports Vegtablity.ViewModels

Namespace Models.HR
    Public Class EmployeeLeave
        Inherits BaseViewModel

        Private _leaveID As Integer
        Public Property LeaveID As Integer
            Get
                Return _leaveID
            End Get
            Set(value As Integer)
                If SetProperty(_leaveID, value) Then
                    NotifyCardBindingsChanged()
                End If
            End Set
        End Property

        Private _employeeID As Integer
        Public Property EmployeeID As Integer
            Get
                Return _employeeID
            End Get
            Set(value As Integer)
                SetProperty(_employeeID, value)
            End Set
        End Property

        Private _employeeCode As String
        Public Property EmployeeCode As String
            Get
                Return _employeeCode
            End Get
            Set(value As String)
                SetProperty(_employeeCode, value)
            End Set
        End Property

        Private _employeeName As String
        Public Property EmployeeName As String
            Get
                Return _employeeName
            End Get
            Set(value As String)
                SetProperty(_employeeName, value)
            End Set
        End Property

        Private _department As String
        Public Property Department As String
            Get
                Return _department
            End Get
            Set(value As String)
                SetProperty(_department, value)
            End Set
        End Property

        Private _leaveTypeID As Integer
        Public Property LeaveTypeID As Integer
            Get
                Return _leaveTypeID
            End Get
            Set(value As Integer)
                SetProperty(_leaveTypeID, value)
            End Set
        End Property

        Private _leaveTypeName As String
        Public Property LeaveTypeName As String
            Get
                Return _leaveTypeName
            End Get
            Set(value As String)
                SetProperty(_leaveTypeName, value)
            End Set
        End Property

        Private _startDate As DateTime = DateTime.Today
        Public Property StartDate As DateTime
            Get
                Return _startDate
            End Get
            Set(value As DateTime)
                If SetProperty(_startDate, value) Then
                    RecalculateDatesAndDays()
                End If
            End Set
        End Property

        Private _endDate As DateTime = DateTime.Today.AddDays(7)
        Public Property EndDate As DateTime
            Get
                Return _endDate
            End Get
            Set(value As DateTime)
                If SetProperty(_endDate, value) Then
                    RecalculateDatesAndDays()
                End If
            End Set
        End Property

        Private Sub RecalculateDatesAndDays()
            If _endDate >= _startDate Then
                DaysCount = Math.Max(1, CInt((_endDate.Date - _startDate.Date).TotalDays) + 1)
                ExpectedReturnDate = _endDate.Date.AddDays(1)
            Else
                DaysCount = 0
                ExpectedReturnDate = _startDate.Date.AddDays(1)
            End If
            OnPropertyChanged(NameOf(CardPeriodText))
            OnPropertyChanged(NameOf(CardReturnInfoText))
        End Sub

        Private _daysCount As Integer = 7
        Public Property DaysCount As Integer
            Get
                Return _daysCount
            End Get
            Set(value As Integer)
                SetProperty(_daysCount, value)
            End Set
        End Property

        Private _reason As String
        Public Property Reason As String
            Get
                Return _reason
            End Get
            Set(value As String)
                SetProperty(_reason, value)
            End Set
        End Property

        Private _status As String = "Draft" ' Draft, Approved, Completed
        Public Property Status As String
            Get
                Return _status
            End Get
            Set(value As String)
                If SetProperty(_status, value) Then
                    NotifyCardBindingsChanged()
                End If
            End Set
        End Property

        Private _expectedReturnDate As DateTime = DateTime.Today.AddDays(8)
        Public Property ExpectedReturnDate As DateTime
            Get
                Return _expectedReturnDate
            End Get
            Set(value As DateTime)
                SetProperty(_expectedReturnDate, value)
            End Set
        End Property

        Private _actualReturnDate As DateTime?
        Public Property ActualReturnDate As DateTime?
            Get
                Return _actualReturnDate
            End Get
            Set(value As DateTime?)
                SetProperty(_actualReturnDate, value)
            End Set
        End Property

        Private _resumptionDate As DateTime?
        Public Property ResumptionDate As DateTime?
            Get
                Return _resumptionDate
            End Get
            Set(value As DateTime?)
                If SetProperty(_resumptionDate, value) Then
                    NotifyCardBindingsChanged()
                End If
            End Set
        End Property

        Private _delayDays As Integer = 0
        Public Property DelayDays As Integer
            Get
                Return _delayDays
            End Get
            Set(value As Integer)
                SetProperty(_delayDays, value)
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

        Private _approvedBy As String
        Public Property ApprovedBy As String
            Get
                Return _approvedBy
            End Get
            Set(value As String)
                SetProperty(_approvedBy, value)
            End Set
        End Property

        Private _createdAt As DateTime = DateTime.Now
        Public Property CreatedAt As DateTime
            Get
                Return _createdAt
            End Get
            Set(value As DateTime)
                SetProperty(_createdAt, value)
            End Set
        End Property

        Private _userID As Integer?
        Public Property UserID As Integer?
            Get
                Return _userID
            End Get
            Set(value As Integer?)
                SetProperty(_userID, value)
            End Set
        End Property

        Private _userName As String
        Public Property UserName As String
            Get
                Return _userName
            End Get
            Set(value As String)
                If SetProperty(_userName, value) Then
                    OnPropertyChanged(NameOf(CardUserDeviceText))
                End If
            End Set
        End Property

        Private _deviceName As String
        Public Property DeviceName As String
            Get
                Return _deviceName
            End Get
            Set(value As String)
                If SetProperty(_deviceName, value) Then
                    OnPropertyChanged(NameOf(CardUserDeviceText))
                End If
            End Set
        End Property

        Private _approvedAt As DateTime?
        Public Property ApprovedAt As DateTime?
            Get
                Return _approvedAt
            End Get
            Set(value As DateTime?)
                SetProperty(_approvedAt, value)
            End Set
        End Property

        Private _updatedAt As DateTime?
        Public Property UpdatedAt As DateTime?
            Get
                Return _updatedAt
            End Get
            Set(value As DateTime?)
                SetProperty(_updatedAt, value)
            End Set
        End Property

        ' === Leave Settlement Financial Fields (Editable & Persisted) ===
        Private _isHydratingSettlement As Boolean = False
        Public Property ActiveSettings As PayrollSettings

        Public Sub BeginSettlementHydration()
            _isHydratingSettlement = True
        End Sub

        Public Sub EndSettlementHydration()
            _isHydratingSettlement = False
            RecalculateSettlementNetOnly()
        End Sub

        Private _requiresSettlement As Boolean = False
        Public Property RequiresSettlement As Boolean
            Get
                Return _requiresSettlement
            End Get
            Set(value As Boolean)
                If SetProperty(_requiresSettlement, value) Then
                    OnPropertyChanged(NameOf(HasJournalLinked))
                    OnPropertyChanged(NameOf(ExceedsLeaveBalance))
                    OnPropertyChanged(NameOf(LeaveBalanceWarningText))
                End If
            End Set
        End Property

        Private _isPaid As Boolean = True
        Public Property IsPaid As Boolean
            Get
                Return _isPaid
            End Get
            Set(value As Boolean)
                SetProperty(_isPaid, value)
            End Set
        End Property

        Private _settlementBasicSalary As Decimal = 0
        Public Property SettlementBasicSalary As Decimal
            Get
                Return _settlementBasicSalary
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementBasicSalary, value) Then
                    If Not _isHydratingSettlement Then RecalculateSettlementDerived(recomputeWorkPay:=True, recomputeOt:=True, recomputeAbs:=True, recomputeLeave:=True)
                End If
            End Set
        End Property

        Private _settlementAllowances As Decimal = 0
        Public Property SettlementAllowances As Decimal
            Get
                Return _settlementAllowances
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementAllowances, value) Then
                    If Not _isHydratingSettlement Then RecalculateSettlementDerived(recomputeWorkPay:=True, recomputeOt:=True, recomputeAbs:=True, recomputeLeave:=True)
                End If
            End Set
        End Property

        Private _settlementGrossWorkDays As Decimal = 0
        Public Property SettlementGrossWorkDays As Decimal
            Get
                Return _settlementGrossWorkDays
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementGrossWorkDays, Math.Max(0D, value)) Then
                    OnPropertyChanged(NameOf(SettlementEffectiveWorkDays))
                    If Not _isHydratingSettlement Then RecalculateSettlementDerived(recomputeWorkPay:=True, recomputeOt:=False, recomputeAbs:=False, recomputeLeave:=False)
                End If
            End Set
        End Property

        Private _settlementAbsenceDays As Decimal = 0
        Public Property SettlementAbsenceDays As Decimal
            Get
                Return _settlementAbsenceDays
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementAbsenceDays, Math.Max(0D, value)) Then
                    OnPropertyChanged(NameOf(SettlementEffectiveWorkDays))
                    If Not _isHydratingSettlement Then RecalculateSettlementDerived(recomputeWorkPay:=False, recomputeOt:=False, recomputeAbs:=True, recomputeLeave:=False)
                End If
            End Set
        End Property

        Public ReadOnly Property SettlementEffectiveWorkDays As Decimal
            Get
                Return Math.Max(0D, _settlementGrossWorkDays - _settlementAbsenceDays)
            End Get
        End Property

        Private _settlementAbsenceAmount As Decimal = 0
        Public Property SettlementAbsenceAmount As Decimal
            Get
                Return _settlementAbsenceAmount
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementAbsenceAmount, Math.Max(0D, value)) Then
                    RecalculateSettlementNetOnly()
                End If
            End Set
        End Property

        Private _settlementOvertimeHours As Decimal = 0
        Public Property SettlementOvertimeHours As Decimal
            Get
                Return _settlementOvertimeHours
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementOvertimeHours, Math.Max(0D, value)) Then
                    If Not _isHydratingSettlement Then RecalculateSettlementDerived(recomputeWorkPay:=False, recomputeOt:=True, recomputeAbs:=False, recomputeLeave:=False)
                End If
            End Set
        End Property

        Private _settlementOvertimeAmount As Decimal = 0
        Public Property SettlementOvertimeAmount As Decimal
            Get
                Return _settlementOvertimeAmount
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementOvertimeAmount, Math.Max(0D, value)) Then
                    RecalculateSettlementNetOnly()
                End If
            End Set
        End Property

        Private _settlementDelayDeductions As Decimal = 0
        Public Property SettlementDelayDeductions As Decimal
            Get
                Return _settlementDelayDeductions
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementDelayDeductions, Math.Max(0D, value)) Then
                    RecalculateSettlementNetOnly()
                End If
            End Set
        End Property

        Private _settlementWorkedBasicAmount As Decimal = 0
        Public Property SettlementWorkedBasicAmount As Decimal
            Get
                Return _settlementWorkedBasicAmount
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementWorkedBasicAmount, Math.Max(0D, value)) Then
                    RecalculateSettlementNetOnly()
                End If
            End Set
        End Property

        Private _settlementWorkedAllowancesAmount As Decimal = 0
        Public Property SettlementWorkedAllowancesAmount As Decimal
            Get
                Return _settlementWorkedAllowancesAmount
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementWorkedAllowancesAmount, Math.Max(0D, value)) Then
                    RecalculateSettlementNetOnly()
                End If
            End Set
        End Property

        Private _settlementAdvancesDeductions As Decimal = 0
        Public Property SettlementAdvancesDeductions As Decimal
            Get
                Return _settlementAdvancesDeductions
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementAdvancesDeductions, Math.Max(0D, value)) Then
                    RecalculateSettlementNetOnly()
                End If
            End Set
        End Property

        Private _settlementLeaveBalanceDays As Decimal = 0
        Public Property SettlementLeaveBalanceDays As Decimal
            Get
                Return _settlementLeaveBalanceDays
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementLeaveBalanceDays, value) Then
                    OnPropertyChanged(NameOf(ExceedsLeaveBalance))
                    OnPropertyChanged(NameOf(LeaveBalanceWarningText))
                End If
            End Set
        End Property

        Private _settlementPaidLeaveDays As Decimal = 0
        Public Property SettlementPaidLeaveDays As Decimal
            Get
                Return _settlementPaidLeaveDays
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementPaidLeaveDays, Math.Max(0D, value)) Then
                    If Not _isHydratingSettlement Then RecalculateSettlementDerived(recomputeWorkPay:=False, recomputeOt:=False, recomputeAbs:=False, recomputeLeave:=True)
                End If
            End Set
        End Property

        Private _settlementLeaveAllowanceAmount As Decimal = 0
        Public Property SettlementLeaveAllowanceAmount As Decimal
            Get
                Return _settlementLeaveAllowanceAmount
            End Get
            Set(value As Decimal)
                If SetProperty(_settlementLeaveAllowanceAmount, Math.Max(0D, value)) Then
                    RecalculateSettlementNetOnly()
                End If
            End Set
        End Property

        Private _settlementNetAmount As Decimal = 0
        Public Property SettlementNetAmount As Decimal
            Get
                Return _settlementNetAmount
            End Get
            Set(value As Decimal)
                SetProperty(_settlementNetAmount, value)
            End Set
        End Property

        Private _journalID As Integer?
        Public Property JournalID As Integer?
            Get
                Return _journalID
            End Get
            Set(value As Integer?)
                If SetProperty(_journalID, value) Then
                    OnPropertyChanged(NameOf(HasJournalLinked))
                End If
            End Set
        End Property

        Public ReadOnly Property HasJournalLinked As Boolean
            Get
                Return _journalID.HasValue AndAlso _journalID.Value > 0
            End Get
        End Property

        Public ReadOnly Property SettlementWorkedNetSalary As Decimal
            Get
                Return Math.Round((_settlementWorkedBasicAmount + _settlementWorkedAllowancesAmount + _settlementOvertimeAmount) - (_settlementAbsenceAmount + _settlementDelayDeductions), 3)
            End Get
        End Property

        Public ReadOnly Property ExceedsLeaveBalance As Boolean
            Get
                Return _requiresSettlement AndAlso DaysCount > Math.Max(0D, _settlementLeaveBalanceDays)
            End Get
        End Property

        Public ReadOnly Property LeaveBalanceWarningText As String
            Get
                If Not ExceedsLeaveBalance Then Return String.Empty
                Dim avail = Math.Max(0D, _settlementLeaveBalanceDays)
                Dim unpaid = Math.Max(0D, CDec(DaysCount) - avail)
                Return $"⚠️ الأيام المطلوبة ({DaysCount} يوم) تتجاوز الرصيد المتاح ({avail:N1} يوم) — يُصرف البدل عن {avail:N1} يوم فقط والباقي ({unpaid:N1} يوم) بدون بدل."
            End Get
        End Property

        Public Sub RecalculateSettlementNetOnly()
            _settlementNetAmount = Math.Round((_settlementWorkedBasicAmount + _settlementWorkedAllowancesAmount + _settlementOvertimeAmount + _settlementLeaveAllowanceAmount) - (_settlementAbsenceAmount + _settlementDelayDeductions + _settlementAdvancesDeductions), 3)
            OnPropertyChanged(NameOf(SettlementWorkedNetSalary))
            OnPropertyChanged(NameOf(SettlementNetAmount))
            OnPropertyChanged(NameOf(ExceedsLeaveBalance))
            OnPropertyChanged(NameOf(LeaveBalanceWarningText))
        End Sub

        Public Sub RecalculateSettlementDerived(recomputeWorkPay As Boolean, recomputeOt As Boolean, recomputeAbs As Boolean, recomputeLeave As Boolean)
            Dim s = ActiveSettings
            Dim stdDays As Decimal = If(s IsNot Nothing AndAlso s.StandardMonthlyDays > 0, CDec(s.StandardMonthlyDays), 30.0D)
            Dim dailyHrs As Decimal = If(s IsNot Nothing AndAlso s.DailyWorkHours > 0, s.DailyWorkHours, 8.0D)
            Dim otMult As Decimal = If(s IsNot Nothing AndAlso s.OvertimeHourMultiplier > 0, s.OvertimeHourMultiplier, 1.5D)
            Dim absMult As Decimal = If(s IsNot Nothing AndAlso s.AbsenceDayMultiplier > 0, s.AbsenceDayMultiplier, 1.0D)
            Dim isGross As Boolean = s IsNot Nothing AndAlso (String.Equals(s.CalculationBasis, "GrossTotal", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(s.CalculationBasis, "BasicAndAllowances", StringComparison.OrdinalIgnoreCase))

            Dim rateBase As Decimal = If(isGross, _settlementBasicSalary + _settlementAllowances, _settlementBasicSalary)
            Dim dayRate As Decimal = rateBase / stdDays
            Dim hourRate As Decimal = rateBase / (stdDays * dailyHrs)

            If recomputeWorkPay Then
                _settlementWorkedBasicAmount = Math.Round((_settlementBasicSalary / stdDays) * _settlementGrossWorkDays, 3)
                _settlementWorkedAllowancesAmount = Math.Round((_settlementAllowances / stdDays) * _settlementGrossWorkDays, 3)
                OnPropertyChanged(NameOf(SettlementWorkedBasicAmount))
                OnPropertyChanged(NameOf(SettlementWorkedAllowancesAmount))
            End If
            If recomputeOt Then
                _settlementOvertimeAmount = Math.Round(_settlementOvertimeHours * hourRate * otMult, 3)
                OnPropertyChanged(NameOf(SettlementOvertimeAmount))
            End If
            If recomputeAbs Then
                _settlementAbsenceAmount = Math.Round(_settlementAbsenceDays * dayRate * absMult, 3)
                OnPropertyChanged(NameOf(SettlementAbsenceAmount))
            End If
            If recomputeLeave Then
                _settlementLeaveAllowanceAmount = If(_requiresSettlement, Math.Round(dayRate * _settlementPaidLeaveDays, 3), 0D)
                OnPropertyChanged(NameOf(SettlementLeaveAllowanceAmount))
            End If

            RecalculateSettlementNetOnly()
        End Sub

        Private _canApprovePermission As Boolean = True
        Public Property CanApprovePermission As Boolean
            Get
                Return _canApprovePermission
            End Get
            Set(value As Boolean)
                If SetProperty(_canApprovePermission, value) Then
                    OnPropertyChanged(NameOf(CanCardApproveVisible))
                End If
            End Set
        End Property

        Private _canDeletePermission As Boolean = True
        Public Property CanDeletePermission As Boolean
            Get
                Return _canDeletePermission
            End Get
            Set(value As Boolean)
                If SetProperty(_canDeletePermission, value) Then
                    OnPropertyChanged(NameOf(CanCardDeleteVisible))
                End If
            End Set
        End Property

        Private _canPrintPermission As Boolean = True
        Public Property CanPrintPermission As Boolean
            Get
                Return _canPrintPermission
            End Get
            Set(value As Boolean)
                If SetProperty(_canPrintPermission, value) Then
                    OnPropertyChanged(NameOf(CanCardPrintLeaveVisible))
                    OnPropertyChanged(NameOf(CanCardPrintCommencementVisible))
                End If
            End Set
        End Property

        Public ReadOnly Property IsDraft As Boolean
            Get
                Return String.IsNullOrWhiteSpace(_status) OrElse
                       String.Equals(_status, "Draft", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(_status, "Pending", StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public ReadOnly Property IsApprovedOnly As Boolean
            Get
                Return String.Equals(_status, "Approved", StringComparison.OrdinalIgnoreCase) AndAlso Not _resumptionDate.HasValue
            End Get
        End Property

        Public ReadOnly Property IsCompleted As Boolean
            Get
                Return String.Equals(_status, "Completed", StringComparison.OrdinalIgnoreCase) OrElse _resumptionDate.HasValue
            End Get
        End Property

        Public ReadOnly Property CanCardApproveVisible As Boolean
            Get
                Return _leaveID > 0 AndAlso IsDraft AndAlso _canApprovePermission
            End Get
        End Property

        Public ReadOnly Property CanCardDeleteVisible As Boolean
            Get
                Return _leaveID > 0 AndAlso IsDraft AndAlso _canDeletePermission
            End Get
        End Property

        Public ReadOnly Property CanCardPrintLeaveVisible As Boolean
            Get
                Return _leaveID > 0 AndAlso _canPrintPermission
            End Get
        End Property

        Public ReadOnly Property CanCardPrintCommencementVisible As Boolean
            Get
                Return _leaveID > 0 AndAlso IsCompleted AndAlso _canPrintPermission
            End Get
        End Property

        Public ReadOnly Property HasReason As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_reason)
            End Get
        End Property

        Public ReadOnly Property CardUserDeviceText As String
            Get
                Dim u = If(Not String.IsNullOrWhiteSpace(_userName), _userName.Trim(), If(Not String.IsNullOrWhiteSpace(_approvedBy), _approvedBy.Trim(), "System"))
                Dim d = If(Not String.IsNullOrWhiteSpace(_deviceName), _deviceName.Trim(), Environment.MachineName)
                Return $"👤 {u}   •   💻 {d}"
            End Get
        End Property

        Public ReadOnly Property CardPeriodText As String
            Get
                Return $"{_startDate:yyyy/MM/dd} ◀ {_endDate:yyyy/MM/dd} ({_daysCount} يوم)"
            End Get
        End Property

        Public ReadOnly Property CardReturnInfoText As String
            Get
                If IsCompleted AndAlso _resumptionDate.HasValue Then
                    If _delayDays > 0 Then
                        Return $"المباشرة: {_resumptionDate.Value:yyyy/MM/dd} (⚠️ تأخير +{_delayDays} يوم)"
                    End If
                    Return $"المباشرة: {_resumptionDate.Value:yyyy/MM/dd} (✓ منتظم)"
                ElseIf IsApprovedOnly Then
                    Return $"العودة المقررة: {_expectedReturnDate:yyyy/MM/dd} • بانتظار المباشرة"
                End If
                Return $"العودة المقررة: {_expectedReturnDate:yyyy/MM/dd} • مسودة"
            End Get
        End Property

        Private Sub NotifyCardBindingsChanged()
            OnPropertyChanged(NameOf(IsDraft))
            OnPropertyChanged(NameOf(IsApprovedOnly))
            OnPropertyChanged(NameOf(IsCompleted))
            OnPropertyChanged(NameOf(CanCardApproveVisible))
            OnPropertyChanged(NameOf(CanCardDeleteVisible))
            OnPropertyChanged(NameOf(CanCardPrintLeaveVisible))
            OnPropertyChanged(NameOf(CanCardPrintCommencementVisible))
            OnPropertyChanged(NameOf(CardReturnInfoText))
            OnPropertyChanged(NameOf(CardPeriodText))
            OnPropertyChanged(NameOf(ExceedsLeaveBalance))
            OnPropertyChanged(NameOf(LeaveBalanceWarningText))
        End Sub
    End Class
End Namespace
