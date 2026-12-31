Imports System
Imports System.ComponentModel

Namespace Models.HR
    Public Class LeaveType
        Implements INotifyPropertyChanged

        Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

        Private Sub OnPropertyChanged(propName As String)
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propName))
        End Sub

        Private _leaveTypeID As Integer
        Private _typeName As String = String.Empty
        Private _annualDaysAllowance As Integer = 30
        Private _isPaid As Boolean = True
        Private _requiresApproval As Boolean = True
        Private _requiresSettlement As Boolean = False

        Public Property LeaveTypeID As Integer
            Get
                Return _leaveTypeID
            End Get
            Set(value As Integer)
                If _leaveTypeID <> value Then
                    _leaveTypeID = value
                    OnPropertyChanged(NameOf(LeaveTypeID))
                End If
            End Set
        End Property

        Public Property TypeName As String
            Get
                Return _typeName
            End Get
            Set(value As String)
                If _typeName <> value Then
                    _typeName = value
                    OnPropertyChanged(NameOf(TypeName))
                    OnPropertyChanged(NameOf(DisplayText))
                End If
            End Set
        End Property

        Public Property AnnualDaysAllowance As Integer
            Get
                Return _annualDaysAllowance
            End Get
            Set(value As Integer)
                If _annualDaysAllowance <> value Then
                    _annualDaysAllowance = value
                    OnPropertyChanged(NameOf(AnnualDaysAllowance))
                End If
            End Set
        End Property

        Public Property IsPaid As Boolean
            Get
                Return _isPaid
            End Get
            Set(value As Boolean)
                If _isPaid <> value Then
                    _isPaid = value
                    OnPropertyChanged(NameOf(IsPaid))
                    OnPropertyChanged(NameOf(PaidStatusDisplay))
                End If
            End Set
        End Property

        Public Property RequiresApproval As Boolean
            Get
                Return _requiresApproval
            End Get
            Set(value As Boolean)
                If _requiresApproval <> value Then
                    _requiresApproval = value
                    OnPropertyChanged(NameOf(RequiresApproval))
                End If
            End Set
        End Property

        Public Property RequiresSettlement As Boolean
            Get
                Return _requiresSettlement
            End Get
            Set(value As Boolean)
                If _requiresSettlement <> value Then
                    _requiresSettlement = value
                    If value AndAlso Not _isPaid Then
                        _isPaid = True
                        OnPropertyChanged(NameOf(IsPaid))
                        OnPropertyChanged(NameOf(PaidStatusDisplay))
                    End If
                    OnPropertyChanged(NameOf(RequiresSettlement))
                    OnPropertyChanged(NameOf(SettlementModeDisplay))
                End If
            End Set
        End Property

        Public ReadOnly Property PaidStatusDisplay As String
            Get
                Return If(IsPaid, "مدفوعة الأجر", "غير مدفوعة (تُخصم بالمسير)")
            End Get
        End Property

        Public ReadOnly Property SettlementModeDisplay As String
            Get
                If RequiresSettlement Then Return "تصفية مستحقات وبدل إجازة"
                Return If(IsPaid, "عرضية / مدفوعة بالمسير", "عرضية / طارئة (تُخصم بالمسير)")
            End Get
        End Property

        Public ReadOnly Property DisplayText As String
            Get
                Return TypeName
            End Get
        End Property
    End Class

    Public Class LeaveSettlementContext
        Public Property RequiresSettlement As Boolean
        Public Property IsPaid As Boolean
        Public Property StandardMonthlyDays As Integer = 30
        Public Property DailyWorkHours As Decimal = 8.0D
        Public Property OvertimeHourMultiplier As Decimal = 1.5D
        Public Property AbsenceDayMultiplier As Decimal = 1.0D
        Public Property CalculationBasis As String = "BasicOnly"
        Public Property DayRate As Decimal
        Public Property HourRate As Decimal
        Public Property BasicSalary As Decimal
        Public Property Allowances As Decimal
        Public Property GrossWorkDays As Decimal
        Public Property AbsenceDays As Decimal
        Public Property AbsenceAmount As Decimal
        Public Property OvertimeHours As Decimal
        Public Property OvertimeAmount As Decimal
        Public Property DelayDeductions As Decimal
        Public Property WorkedBasicAmount As Decimal
        Public Property WorkedAllowancesAmount As Decimal
        Public Property RemainingBalanceDays As Decimal
        Public Property PaidLeaveDays As Decimal
        Public Property LeaveAllowanceAmount As Decimal
        Public Property NetSettlementAmount As Decimal
    End Class

    Public Class EndOfServiceSettlementContext
        Public Property StandardMonthlyDays As Integer = 30
        Public Property DailyWorkHours As Decimal = 8.0D
        Public Property OvertimeHourMultiplier As Decimal = 1.5D
        Public Property AbsenceDayMultiplier As Decimal = 1.0D
        Public Property CalculationBasis As String = "BasicOnly"
        Public Property DayRate As Decimal
        Public Property HourRate As Decimal
        Public Property BasicSalary As Decimal
        Public Property Allowances As Decimal
        Public Property GrossWorkDays As Decimal
        Public Property AbsenceDays As Decimal
        Public Property AbsenceAmount As Decimal
        Public Property OvertimeHours As Decimal
        Public Property OvertimeAmount As Decimal
        Public Property DelayDeductions As Decimal
        Public Property WorkedBasicAmount As Decimal
        Public Property WorkedAllowancesAmount As Decimal
        Public Property LastMonthNetSalary As Decimal
    End Class
End Namespace
