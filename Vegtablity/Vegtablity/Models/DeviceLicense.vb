Namespace Models
    Public Enum LicenseValidationState
        Valid = 0
        Expired = 1
        Deactivated = 2
        NotRegistered = 3
        ErrorState = 4
    End Enum

    Public Class LicenseSupportContact
        Public Property ContactID As Integer
        Public Property Email As String
        Public Property Website As String
        Public Property WhatsApp As String
        Public Property SecondaryWhatsApp As String
        Public Property ExpiryWarningMessage As String
        Public Property UpdatedAt As DateTime
    End Class

    Public Class LicenseCheckResult
        Public Const ExpiryWarningWindowDays As Integer = 7

        Public Property IsValid As Boolean
        Public Property State As LicenseValidationState
        Public Property Title As String
        Public Property Message As String
        Public Property HardwareID As String
        Public Property ExpiryDate As DateTime?
        Public Property MachineName As String
        Public Property SupportEmail As String
        Public Property SupportWebsite As String
        Public Property SupportWhatsApp As String
        Public Property SupportSecondaryWhatsApp As String
        Public Property ExpiryWarningTemplate As String

        ''' <summary>عدد الأيام المتبقية حتى انتهاء الترخيص (0 = ينتهي اليوم)</summary>
        Public ReadOnly Property DaysRemaining As Integer?
            Get
                If Not ExpiryDate.HasValue Then Return Nothing
                Return CInt((ExpiryDate.Value.Date - Date.Today).TotalDays)
            End Get
        End Property

        ''' <summary>يكون True خلال آخر 7 أيام قبل الانتهاء بينما الترخيص ما زال سارياً</summary>
        Public ReadOnly Property IsExpiringSoon As Boolean
            Get
                If Not IsValid OrElse Not DaysRemaining.HasValue Then Return False
                Dim d = DaysRemaining.Value
                Return d >= 0 AndAlso d <= ExpiryWarningWindowDays
            End Get
        End Property

        Public Function BuildExpiryWarningMessage() As String
            Dim tpl = If(String.IsNullOrWhiteSpace(ExpiryWarningTemplate),
                         "تنبيه: سينتهي اشتراك النظام خلال {DaysRemaining} يوم (بتاريخ {ExpiryDate}). يرجى التواصل مع الدعم الفني لتجديد الاشتراك قبل انتهاء المدة حتى لا تنقطع الخدمة.",
                         ExpiryWarningTemplate.Trim())

            Dim daysStr As String = If(DaysRemaining.HasValue, Math.Max(0, DaysRemaining.Value).ToString(), "?")
            Dim dateStr As String = If(ExpiryDate.HasValue, ExpiryDate.Value.ToString("yyyy/MM/dd"), "-")

            Return tpl.Replace("{DaysRemaining}", daysStr).Replace("{ExpiryDate}", dateStr)
        End Function

        Public Function BuildSupportContactsDetails() As String
            Dim parts As New System.Collections.Generic.List(Of String)()
            If ExpiryDate.HasValue Then
                parts.Add($"تاريخ انتهاء الترخيص: {ExpiryDate.Value:yyyy/MM/dd}")
            End If
            If DaysRemaining.HasValue Then
                Dim remText = If(DaysRemaining.Value = 0, "ينتهي اليوم", $"{DaysRemaining.Value} يوم")
                parts.Add($"المدة المتبقية: {remText}")
            End If
            If Not String.IsNullOrWhiteSpace(HardwareID) Then
                parts.Add($"كود الجهاز (HWID): {HardwareID}")
            End If
            If Not String.IsNullOrWhiteSpace(SupportWhatsApp) Then
                parts.Add($"واتساب الدعم: {SupportWhatsApp}")
            End If
            If Not String.IsNullOrWhiteSpace(SupportSecondaryWhatsApp) Then
                parts.Add($"واتساب إضافي: {SupportSecondaryWhatsApp}")
            End If
            If Not String.IsNullOrWhiteSpace(SupportEmail) Then
                parts.Add($"البريد الإلكتروني: {SupportEmail}")
            End If
            If Not String.IsNullOrWhiteSpace(SupportWebsite) Then
                parts.Add($"الموقع الإلكتروني: {SupportWebsite}")
            End If
            Return String.Join(Environment.NewLine, parts)
        End Function
    End Class

    Public Class DeviceLicense
        Public Property LicenseID As Integer
        Public Property MachineName As String
        Public Property MachineHWID As String
        Public Property LicenseKey As String
        Public Property IsActive As Boolean
        Public Property ExpiryDate As DateTime?
        Public Property CreatedDate As DateTime
    End Class
End Namespace
