Imports System.Threading.Tasks
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace ViewModels
    Public Class LicenseViewModel
        Inherits BaseViewModel

        Private ReadOnly _licenseService As Services.LicenseService
        Private _hardwareID As String
        Private _statusTitle As String = "التحقق من ترخيص الجهاز"
        Private _statusMessage As String = "جاري التحقق من حالة اشتراك النظام..."
        Private _expiryInfoText As String = String.Empty
        Private _badgeText As String = "فحص الترخيص"
        Private _statusIcon As String = "🛡️"
        Private _supportEmail As String = "mohamed.ragab.bohy@gmail.com"
        Private _supportWebsite As String = String.Empty
        Private _supportWhatsApp As String = "55381505"
        Private _supportSecondaryWhatsApp As String = "01008588201"
        Private _isChecking As Boolean = False
        Private _isCopyConfirmed As Boolean = False
        Private _isSessionLocked As Boolean = False
        Private _isLicenseGranted As Boolean = False
        Private _validationState As LicenseValidationState = LicenseValidationState.NotRegistered
        Private _lastCheckResult As LicenseCheckResult = Nothing

        Public ReadOnly Property LastCheckResult As LicenseCheckResult
            Get
                Return _lastCheckResult
            End Get
        End Property

        Public Event LicenseValidated As EventHandler

        Public Sub New()
            CopyCommand = New RelayCommand(AddressOf CopyHardwareID)
            ExitCommand = New RelayCommand(AddressOf ExitApplication)
            RefreshCommand = New RelayCommand(AddressOf ExecuteRefresh, Function() Not IsChecking)

            Try
                _licenseService = New Services.LicenseService()
                HardwareID = _licenseService.GetHardwareID()
                Dim contacts = _licenseService.GetSupportContacts()
                If contacts IsNot Nothing Then
                    SupportEmail = If(contacts.Email, String.Empty)
                    SupportWebsite = If(contacts.Website, String.Empty)
                    SupportWhatsApp = If(contacts.WhatsApp, String.Empty)
                    SupportSecondaryWhatsApp = If(contacts.SecondaryWhatsApp, String.Empty)
                End If
            Catch ex As Exception
                HardwareID = Environment.MachineName
                _statusTitle = "خطأ في تهيئة الاتصال"
                StatusMessage = ex.Message
                _validationState = LicenseValidationState.ErrorState
                _badgeText = "خطأ في التهيئة"
                _statusIcon = "⚠️"
            End Try
        End Sub

        Public Property HardwareID As String
            Get
                Return _hardwareID
            End Get
            Set(value As String)
                SetProperty(_hardwareID, value)
            End Set
        End Property

        Public Property StatusTitle As String
            Get
                Return _statusTitle
            End Get
            Set(value As String)
                SetProperty(_statusTitle, value)
            End Set
        End Property

        Public Property StatusMessage As String
            Get
                Return _statusMessage
            End Get
            Set(value As String)
                SetProperty(_statusMessage, value)
            End Set
        End Property

        Public Property ExpiryInfoText As String
            Get
                Return _expiryInfoText
            End Get
            Set(value As String)
                If SetProperty(_expiryInfoText, value) Then
                    OnPropertyChanged(NameOf(HasExpiryInfo))
                End If
            End Set
        End Property

        Public ReadOnly Property HasExpiryInfo As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_expiryInfoText)
            End Get
        End Property

        Public Property BadgeText As String
            Get
                Return _badgeText
            End Get
            Set(value As String)
                SetProperty(_badgeText, value)
            End Set
        End Property

        Public Property StatusIcon As String
            Get
                Return _statusIcon
            End Get
            Set(value As String)
                SetProperty(_statusIcon, value)
            End Set
        End Property

        Public Property SupportEmail As String
            Get
                Return _supportEmail
            End Get
            Set(value As String)
                If SetProperty(_supportEmail, value) Then
                    OnPropertyChanged(NameOf(HasSupportEmail))
                End If
            End Set
        End Property

        Public ReadOnly Property HasSupportEmail As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_supportEmail)
            End Get
        End Property

        Public Property SupportWebsite As String
            Get
                Return _supportWebsite
            End Get
            Set(value As String)
                If SetProperty(_supportWebsite, value) Then
                    OnPropertyChanged(NameOf(HasSupportWebsite))
                End If
            End Set
        End Property

        Public ReadOnly Property HasSupportWebsite As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_supportWebsite)
            End Get
        End Property

        Public Property SupportWhatsApp As String
            Get
                Return _supportWhatsApp
            End Get
            Set(value As String)
                If SetProperty(_supportWhatsApp, value) Then
                    OnPropertyChanged(NameOf(HasSupportWhatsApp))
                End If
            End Set
        End Property

        Public ReadOnly Property HasSupportWhatsApp As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_supportWhatsApp)
            End Get
        End Property

        Public Property SupportSecondaryWhatsApp As String
            Get
                Return _supportSecondaryWhatsApp
            End Get
            Set(value As String)
                If SetProperty(_supportSecondaryWhatsApp, value) Then
                    OnPropertyChanged(NameOf(HasSupportSecondaryWhatsApp))
                End If
            End Set
        End Property

        Public ReadOnly Property HasSupportSecondaryWhatsApp As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_supportSecondaryWhatsApp)
            End Get
        End Property

        Public Property IsChecking As Boolean
            Get
                Return _isChecking
            End Get
            Set(value As Boolean)
                If SetProperty(_isChecking, value) Then
                    OnPropertyChanged(NameOf(RefreshButtonText))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Public ReadOnly Property RefreshButtonText As String
            Get
                Return If(_isChecking, "⏳ جاري الفحص...", "🔄 فحص وتحديث الحالة")
            End Get
        End Property

        Public Property IsCopyConfirmed As Boolean
            Get
                Return _isCopyConfirmed
            End Get
            Set(value As Boolean)
                If SetProperty(_isCopyConfirmed, value) Then
                    OnPropertyChanged(NameOf(CopyButtonText))
                End If
            End Set
        End Property

        Public ReadOnly Property CopyButtonText As String
            Get
                Return If(_isCopyConfirmed, "✓ تم النسخ", "📋 نسخ الكود")
            End Get
        End Property

        Public Property IsSessionLocked As Boolean
            Get
                Return _isSessionLocked
            End Get
            Set(value As Boolean)
                SetProperty(_isSessionLocked, value)
            End Set
        End Property

        Public Property IsLicenseGranted As Boolean
            Get
                Return _isLicenseGranted
            End Get
            Private Set(value As Boolean)
                SetProperty(_isLicenseGranted, value)
            End Set
        End Property

        Public Property ValidationState As LicenseValidationState
            Get
                Return _validationState
            End Get
            Private Set(value As LicenseValidationState)
                SetProperty(_validationState, value)
            End Set
        End Property

        Public Property CopyCommand As ICommand
        Public Property ExitCommand As ICommand
        Public Property RefreshCommand As ICommand

        Private Sub CopyHardwareID(obj As Object)
            If Not String.IsNullOrEmpty(HardwareID) Then
                Clipboard.SetText(HardwareID)
                IsCopyConfirmed = True
            End If
        End Sub

        Private Sub ExitApplication(obj As Object)
            Application.Current.Shutdown()
        End Sub

        Private Async Sub ExecuteRefresh(obj As Object)
            Await CheckLicenseAsync()
        End Sub

        Public Sub ApplyCheckResult(result As LicenseCheckResult)
            If result Is Nothing Then Return
            _lastCheckResult = result
            If Not String.IsNullOrWhiteSpace(result.HardwareID) Then
                HardwareID = result.HardwareID
            End If

            ValidationState = result.State
            StatusTitle = If(String.IsNullOrWhiteSpace(result.Title), "التحقق من الترخيص", result.Title)
            StatusMessage = If(String.IsNullOrWhiteSpace(result.Message), "يرجى مراجعة الدعم الفني.", result.Message)
            SupportEmail = If(result.SupportEmail, String.Empty)
            SupportWebsite = If(result.SupportWebsite, String.Empty)
            SupportWhatsApp = If(result.SupportWhatsApp, String.Empty)
            SupportSecondaryWhatsApp = If(result.SupportSecondaryWhatsApp, String.Empty)

            If result.ExpiryDate.HasValue Then
                ExpiryInfoText = $"تاريخ انتهاء الاشتراك المسجل: {result.ExpiryDate.Value:yyyy/MM/dd}"
            Else
                ExpiryInfoText = String.Empty
            End If

            Select Case result.State
                Case LicenseValidationState.Valid
                    StatusIcon = "✅"
                    BadgeText = "ترخيص مفعل"
                    IsLicenseGranted = True
                Case LicenseValidationState.Expired
                    StatusIcon = "⏳"
                    BadgeText = "اشتراك منتهي"
                Case LicenseValidationState.Deactivated
                    StatusIcon = "🔒"
                    BadgeText = "تم إيقاف التفعيل"
                Case LicenseValidationState.ErrorState
                    StatusIcon = "⚠️"
                    BadgeText = "خطأ في الاتصال"
                Case Else
                    StatusIcon = "🛡️"
                    BadgeText = "جهاز غير مرخص"
            End Select
        End Sub

        Public Async Function CheckLicenseAsync() As Task
            If _licenseService Is Nothing OrElse IsChecking Then Return
            IsChecking = True
            IsCopyConfirmed = False
            StatusMessage = "جاري التحقق من حالة الاشتراك عبر الخادم..."

            Try
                Dim result = Await _licenseService.CheckLicenseDetailedAsync(HardwareID)
                ApplyCheckResult(result)

                If result.IsValid Then
                    IsLicenseGranted = True
                    RaiseEvent LicenseValidated(Me, EventArgs.Empty)
                End If
            Finally
                IsChecking = False
            End Try
        End Function
    End Class
End Namespace
