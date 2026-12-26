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
        End Sub
    End Class
End Namespace
