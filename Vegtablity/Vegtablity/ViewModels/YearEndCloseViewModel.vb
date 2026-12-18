Imports System.Collections.ObjectModel
Imports System.Windows
Imports System.Windows.Input
Imports System.Windows.Media
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class YearEndCloseViewModel
        Inherits BaseViewModel

        Private ReadOnly _accountingService As New AccountingService()

        ' === Properties ===

        Private _closingDate As Date = New Date(Now.Year, 12, 31)
        Public Property ClosingDate As Date
            Get
                Return _closingDate
            End Get
            Set(value As Date)
                If _closingDate.Date <> value.Date Then
                    _closingDate = value.Date
                    OnPropertyChanged()
                    PreviewNetProfit()
                End If
            End Set
        End Property

        Private _totalRevenues As Decimal = 0D
        Public Property TotalRevenues As Decimal
            Get
                Return _totalRevenues
            End Get
            Set(value As Decimal)
                _totalRevenues = value
                OnPropertyChanged()
            End Set
        End Property

        Private _totalExpenses As Decimal = 0D
        Public Property TotalExpenses As Decimal
            Get
                Return _totalExpenses
            End Get
            Set(value As Decimal)
                _totalExpenses = value
                OnPropertyChanged()
            End Set
        End Property

        Private _netProfitPreview As Decimal = 0D
        Public Property NetProfitPreview As Decimal
            Get
                Return _netProfitPreview
            End Get
            Set(value As Decimal)
                _netProfitPreview = value
                OnPropertyChanged()
            End Set
        End Property

        Private _netProfitLabel As String = "النتيجة الصافية المتوقعة:"
        Public Property NetProfitLabel As String
            Get
                Return _netProfitLabel
            End Get
            Set(value As String)
                _netProfitLabel = value
                OnPropertyChanged()
            End Set
        End Property

        Private _netResultBadgeText As String = "متوازن"
        Public Property NetResultBadgeText As String
            Get
                Return _netResultBadgeText
            End Get
            Set(value As String)
                _netResultBadgeText = value
                OnPropertyChanged()
            End Set
        End Property

        Private _netResultBrush As Brush = New SolidColorBrush(Color.FromRgb(71, 85, 105))
        Public Property NetResultBrush As Brush
            Get
                Return _netResultBrush
            End Get
            Set(value As Brush)
                _netResultBrush = value
                OnPropertyChanged()
            End Set
        End Property

        Private _closingAccountsCount As Integer = 0
        Public Property ClosingAccountsCount As Integer
            Get
                Return _closingAccountsCount
            End Get
            Set(value As Integer)
                _closingAccountsCount = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(HasBalancesToClose))
                OnPropertyChanged(NameOf(CanShowCloseButton))
                OnPropertyChanged(NameOf(CanShowNoBalancesMessage))
                CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        Public ReadOnly Property HasBalancesToClose As Boolean
            Get
                Return ClosingAccountsCount > 0
            End Get
        End Property

        Public ReadOnly Property CanShowNoBalancesMessage As Boolean
            Get
                Return ClosingAccountsCount = 0 AndAlso Not IsLoading
            End Get
        End Property

        Private _currentYearNetResult As Decimal = 0D
        Public Property CurrentYearNetResult As Decimal
            Get
                Return _currentYearNetResult
            End Get
            Set(value As Decimal)
                _currentYearNetResult = value
                OnPropertyChanged()
            End Set
        End Property

        Private _priorYearAlertMessage As String = ""
        Public Property PriorYearAlertMessage As String
            Get
                Return _priorYearAlertMessage
            End Get
            Set(value As String)
                _priorYearAlertMessage = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(HasPriorYearAlert))
            End Set
        End Property

        Public ReadOnly Property HasPriorYearAlert As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(PriorYearAlertMessage)
            End Get
        End Property

        Private _retainedEarningsAccountID As Integer = 0
        Public Property RetainedEarningsAccountID As Integer
            Get
                Return _retainedEarningsAccountID
            End Get
            Set(value As Integer)
                _retainedEarningsAccountID = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(CanShowCloseButton))
                CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        Private _isLoading As Boolean = False
        Public Property IsLoading As Boolean
            Get
                Return _isLoading
            End Get
            Set(value As Boolean)
                _isLoading = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(CanShowCloseButton))
                OnPropertyChanged(NameOf(CanShowNoBalancesMessage))
                CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        Public ReadOnly Property CanShowCloseButton As Boolean
            Get
                Return CanCloseYear(Nothing)
            End Get
        End Property

        Private _statusMessage As String = ""
        Public Property StatusMessage As String
            Get
                Return _statusMessage
            End Get
            Set(value As String)
                _statusMessage = value
                OnPropertyChanged()
            End Set
        End Property

        Private _isStatusError As Boolean = False
        Public Property IsStatusError As Boolean
            Get
                Return _isStatusError
            End Get
            Set(value As Boolean)
                _isStatusError = value
                OnPropertyChanged()
            End Set
        End Property

        ' === Commands ===
        Public Property CloseYearCommand As RelayCommand
        Public Property RefreshPreviewCommand As RelayCommand

        Public Sub New()
            CloseYearCommand = New RelayCommand(AddressOf ExecuteCloseYear, AddressOf CanCloseYear)
            RefreshPreviewCommand = New RelayCommand(Sub(o) PreviewNetProfit(), Function(o) Not IsLoading)

            ' Initial load
            LoadRetainedEarningsAccount()
            PreviewNetProfit()
        End Sub

        Private Sub LoadRetainedEarningsAccount()
            Try
                Dim accounts = _accountingService.GetAllAccounts()
                Dim reAcc = accounts.FirstOrDefault(Function(a) a.AccountCode = "311" AndAlso a.IsTransactional)
                If reAcc Is Nothing Then
                    reAcc = accounts.FirstOrDefault(Function(a) a.AccountCode = "311")
                End If
                If reAcc Is Nothing Then
                    reAcc = accounts.FirstOrDefault(Function(a) a.IsTransactional AndAlso a.AccountType = "Equity" AndAlso (a.AccountCode.StartsWith("31") OrElse (a.AccountName IsNot Nothing AndAlso a.AccountName.Contains("أرباح وخسائر"))))
                End If

                If reAcc IsNot Nothing Then
                    RetainedEarningsAccountID = reAcc.AccountID
                    IsStatusError = False
                    StatusMessage = "حساب الإقفال المعتمد: " & reAcc.AccountName & " (" & reAcc.AccountCode & ")"
                Else
                    IsStatusError = True
                    StatusMessage = "تنبيه: الرجاء تهيئة الحسابات الذكية أولاً لإنشاء حساب 'أرباح وخسائر مرحله / مبقاة' (311)."
                End If
            Catch ex As Exception
                IsStatusError = True
                StatusMessage = "حدث خطأ أثناء تحميل الحسابات: " & ex.Message
            End Try
        End Sub

        Private Sub PreviewNetProfit()
            Try
                Dim preview = _accountingService.GetYearEndClosePreview(ClosingDate)

                TotalRevenues = preview.TotalRevenues
                TotalExpenses = preview.TotalExpenses
                ClosingAccountsCount = preview.ClosingAccountsCount
                CurrentYearNetResult = preview.CurrentYearNetResult

                ' القاعدة المحاسبية المعتمدة في قائمة الأرباح والخسائر:
                ' السالب (< 0) = صافي أرباح، والموجب (> 0) = صافي خسائر، والصفر = متوازن
                Dim netResult = preview.ClosingNetResult
                NetProfitPreview = netResult

                If netResult < 0D Then
                    NetProfitLabel = "صافي الربح المتوقع للإقفال:"
                    NetResultBadgeText = "أرباح"
                    NetResultBrush = New SolidColorBrush(Color.FromRgb(22, 163, 74))
                ElseIf netResult > 0D Then
                    NetProfitLabel = "صافي الخسارة المتوقعة للإقفال:"
                    NetResultBadgeText = "خسائر"
                    NetResultBrush = New SolidColorBrush(Color.FromRgb(220, 38, 38))
                Else
                    NetProfitLabel = "صافي نتيجة الإقفال (متوازن):"
                    NetResultBadgeText = "متوازن"
                    NetResultBrush = New SolidColorBrush(Color.FromRgb(71, 85, 105))
                End If

                Dim alerts As New List(Of String)()
                If preview.DuplicateCloseEntryCount > 0 Then
                    alerts.Add($"تنبيه تدقيقي: تم رصد ({preview.DuplicateCloseEntryCount}) قيد إقفال سنوي سابق مكرر الترحيل، ويؤثر أثره على الأرصدة المرحلة حتى يتم تصحيحه/إلغاء ترحيله وإعادة إقفاله.")
                End If
                If preview.PriorYearsNetResult <> 0D Then
                    Dim cyDesc = FormatSignedAccountingLabel(preview.CurrentYearNetResult)
                    Dim pyDesc = FormatSignedAccountingLabel(preview.PriorYearsNetResult)
                    alerts.Add($"ملاحظة: صافي العام {ClosingDate.Year} فقط = {cyDesc}، ويوجد فرق ناتج عن أرصدة سنوات سابقة غير مقفلة بقيمة {pyDesc} يتم ضمّه لإجمالي الإقفال.")
                End If
                PriorYearAlertMessage = String.Join(Environment.NewLine, alerts)
            Catch ex As Exception
                TotalRevenues = 0D
                TotalExpenses = 0D
                ClosingAccountsCount = 0
                NetProfitPreview = 0D
                NetProfitLabel = "غير قادر على حساب النتيجة:"
                NetResultBadgeText = "خطأ"
                NetResultBrush = New SolidColorBrush(Color.FromRgb(220, 38, 38))
                PriorYearAlertMessage = ""
            End Try
        End Sub

        Private Shared Function FormatSignedAccountingLabel(amount As Decimal) As String
            Dim absFormatted = Math.Abs(amount).ToString("N3")
            If amount < 0D Then Return $"({absFormatted}) ربح"
            If amount > 0D Then Return $"{absFormatted} خسارة"
            Return "0.000"
        End Function

        Private Function CanCloseYear(obj As Object) As Boolean
            Return RetainedEarningsAccountID > 0 AndAlso HasBalancesToClose AndAlso Not IsLoading
        End Function

        Private Sub ExecuteCloseYear(obj As Object)
            If Not CanCloseYear(obj) Then Return

            If Not Errors.SnapMessageService.Confirm(
                Errors.SystemMessages.Accounting.ConfirmYearEndClose(ClosingDate),
                Errors.SystemMessages.Accounting.YearEndConfirmTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.Accounting.YearEndConfirmBtn, Errors.SystemMessages.Common.BtnCancel) Then Return

            Try
                IsLoading = True

                Dim currentUserId As Integer = If(Session.CurrentUser IsNot Nothing AndAlso Session.CurrentUser.UserID > 0, Session.CurrentUser.UserID, 1)
                Dim result = _accountingService.CloseFiscalYear(ClosingDate, RetainedEarningsAccountID, currentUserId)

                If result.ResultID > 0 Then
                    Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.Accounting.YearEndSuccessMessage(result.ResultMsg, result.EntryNo, result.ResultID), Errors.SystemMessages.Accounting.YearEndSuccessTitle)
                    IsStatusError = False
                    StatusMessage = Errors.SystemMessages.Accounting.YearEndStatusDone

                    ' Refresh preview (Should now be 0)
                    PreviewNetProfit()
                Else
                    Errors.SnapMessageService.ShowWarning(result.ResultMsg, Errors.SystemMessages.Accounting.YearEndResultTitle, "YearEndCloseViewModel")
                End If

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Accounting.YearEndError)
            Finally
                IsLoading = False
            End Try
        End Sub
    End Class
End Namespace
