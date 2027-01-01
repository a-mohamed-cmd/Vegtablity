Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Linq
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class AccountStatementViewModel
        Inherits BaseViewModel

        Private ReadOnly _accountingService As New AccountingService()

        ' === Properties ===

        Private _startDate As Date = New Date(Now.Year, Now.Month, 1)
        Public Property StartDate As Date
            Get
                Return _startDate
            End Get
            Set(value As Date)
                _startDate = value
                OnPropertyChanged()
            End Set
        End Property

        Private _startDateText As String = New Date(Now.Year, Now.Month, 1).ToString("dd/MM/yyyy")
        Public Property StartDateText As String
            Get
                Return _startDateText
            End Get
            Set(value As String)
                _startDateText = value
                OnPropertyChanged()
            End Set
        End Property

        Private _endDate As Date = Now
        Public Property EndDate As Date
            Get
                Return _endDate
            End Get
            Set(value As Date)
                _endDate = value
                OnPropertyChanged()
            End Set
        End Property

        Private _endDateText As String = Now.ToString("dd/MM/yyyy")
        Public Property EndDateText As String
            Get
                Return _endDateText
            End Get
            Set(value As String)
                _endDateText = value
                OnPropertyChanged()
            End Set
        End Property

        Private _accounts As ObservableCollection(Of Account)
        
        Private _filteredAccounts As ObservableCollection(Of Account)
        Public Property FilteredAccounts As ObservableCollection(Of Account)
            Get
                Return _filteredAccounts
            End Get
            Set(value As ObservableCollection(Of Account))
                _filteredAccounts = value
                OnPropertyChanged()
            End Set
        End Property

        Public Sub FilterAccounts(searchText As String)
            If String.IsNullOrWhiteSpace(searchText) Then
                FilteredAccounts = Accounts
            Else
                Dim lower = searchText.ToLower()
                FilteredAccounts = New ObservableCollection(Of Account)(
                    Accounts.Where(Function(a) (a.AccountName IsNot Nothing AndAlso a.AccountName.ToLower().Contains(lower)) OrElse 
                                               (a.AccountCode IsNot Nothing AndAlso a.AccountCode.Contains(searchText)))
                )
            End If
        End Sub

        Public Property Accounts As ObservableCollection(Of Account)
            Get
                Return _accounts
            End Get
            Set(value As ObservableCollection(Of Account))
                _accounts = value
                OnPropertyChanged()
            End Set
        End Property

        Private _selectedAccount As Account
        Public Property SelectedAccount As Account
            Get
                Return _selectedAccount
            End Get
            Set(value As Account)
                _selectedAccount = value
                OnPropertyChanged()
            End Set
        End Property

        Private _selectedTransaction As AccountStatementItem
        Public Property SelectedTransaction As AccountStatementItem
            Get
                Return _selectedTransaction
            End Get
            Set(value As AccountStatementItem)
                _selectedTransaction = value
                OnPropertyChanged()
            End Set
        End Property

        Public Event RequestOpenManualJournal As Action(Of Integer)

        Private _reportData As AccountStatementReport
        Public Property ReportData As AccountStatementReport
            Get
                Return _reportData
            End Get
            Set(value As AccountStatementReport)
                _reportData = value
                OnPropertyChanged()
                ApplyTransactionFilter()
            End Set
        End Property

        Private _transactionSearchText As String = String.Empty
        Public Property TransactionSearchText As String
            Get
                Return _transactionSearchText
            End Get
            Set(value As String)
                Dim nextValue = If(value, String.Empty)
                If String.Equals(_transactionSearchText, nextValue, StringComparison.Ordinal) Then Return
                _transactionSearchText = nextValue
                OnPropertyChanged()
                OnPropertyChanged(NameOf(HasTransactionSearch))
                ApplyTransactionFilter()
            End Set
        End Property

        Public ReadOnly Property HasTransactionSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_transactionSearchText)
            End Get
        End Property

        Private _filteredTransactions As New ObservableCollection(Of AccountStatementItem)()
        Public Property FilteredTransactions As ObservableCollection(Of AccountStatementItem)
            Get
                Return _filteredTransactions
            End Get
            Set(value As ObservableCollection(Of AccountStatementItem))
                _filteredTransactions = If(value, New ObservableCollection(Of AccountStatementItem)())
                OnPropertyChanged()
                OnPropertyChanged(NameOf(FilteredCountText))
                RaiseTotalsChanged()
            End Set
        End Property

        ' === Column Visibility Control ===
        Private _isApplyingColumnChange As Boolean = False

        Private _statementColumns As New ObservableCollection(Of ReportColumnOption)()
        Public Property StatementColumns As ObservableCollection(Of ReportColumnOption)
            Get
                Return _statementColumns
            End Get
            Set(value As ObservableCollection(Of ReportColumnOption))
                _statementColumns = value
                OnPropertyChanged()
            End Set
        End Property

        Private _isColumnSelectorOpen As Boolean = False
        Public Property IsColumnSelectorOpen As Boolean
            Get
                Return _isColumnSelectorOpen
            End Get
            Set(value As Boolean)
                If _isColumnSelectorOpen = value Then Return
                _isColumnSelectorOpen = value
                OnPropertyChanged()
            End Set
        End Property

        Private Function IsStatementColumnVisible(key As String) As Boolean
            If StatementColumns Is Nothing Then Return True
            Dim col = StatementColumns.FirstOrDefault(Function(c) String.Equals(c.ColumnKey, key, StringComparison.Ordinal))
            Return col Is Nothing OrElse col.IsVisible
        End Function

        Public ReadOnly Property ShowColEntryNo As Boolean
            Get
                Return IsStatementColumnVisible("EntryNo")
            End Get
        End Property

        Public ReadOnly Property ShowColEntryDate As Boolean
            Get
                Return IsStatementColumnVisible("EntryDate")
            End Get
        End Property

        Public ReadOnly Property ShowColReferenceType As Boolean
            Get
                Return IsStatementColumnVisible("ReferenceType")
            End Get
        End Property

        Public ReadOnly Property ShowColDescription As Boolean
            Get
                Return IsStatementColumnVisible("Description")
            End Get
        End Property

        Public ReadOnly Property ShowColDebit As Boolean
            Get
                Return IsStatementColumnVisible("Debit")
            End Get
        End Property

        Public ReadOnly Property ShowColCredit As Boolean
            Get
                Return IsStatementColumnVisible("Credit")
            End Get
        End Property

        Public ReadOnly Property ShowColBalance As Boolean
            Get
                Return IsStatementColumnVisible("Balance")
            End Get
        End Property

        Public ReadOnly Property ShowAnyTotalsFooter As Boolean
            Get
                Return ShowColDebit OrElse ShowColCredit OrElse ShowColBalance
            End Get
        End Property

        Public ReadOnly Property DisplayTotalDebit As Decimal
            Get
                If ReportData Is Nothing Then Return 0D
                If Not ShowColDebit Then Return 0D
                If HasTransactionSearch Then
                    Return AccountStatementReport.TruncateTo3Decimals(FilteredTransactions.Sum(Function(x) x.DebitAmount))
                End If
                Return ReportData.TotalDebit
            End Get
        End Property

        Public ReadOnly Property DisplayTotalCredit As Decimal
            Get
                If ReportData Is Nothing Then Return 0D
                If Not ShowColCredit Then Return 0D
                If HasTransactionSearch Then
                    Return AccountStatementReport.TruncateTo3Decimals(FilteredTransactions.Sum(Function(x) x.CreditAmount))
                End If
                Return ReportData.TotalCredit
            End Get
        End Property

        Public ReadOnly Property DisplayEndingBalance As Decimal
            Get
                If ReportData Is Nothing Then Return 0D
                If Not ShowColBalance Then Return 0D
                If HasTransactionSearch Then
                    Return AccountStatementReport.TruncateTo3Decimals(FilteredTransactions.Sum(Function(x) x.DebitAmount - x.CreditAmount))
                End If
                Return ReportData.EndingBalance
            End Get
        End Property

        Public ReadOnly Property DisplayOpeningBalanceText As String
            Get
                If ReportData Is Nothing Then Return "0.000"
                Return ReportData.OpeningBalanceText
            End Get
        End Property

        Public ReadOnly Property DisplayTotalDebitText As String
            Get
                Return AccountStatementReport.FormatExact3Decimals(DisplayTotalDebit)
            End Get
        End Property

        Public ReadOnly Property DisplayTotalCreditText As String
            Get
                Return AccountStatementReport.FormatExact3Decimals(DisplayTotalCredit)
            End Get
        End Property

        Public ReadOnly Property DisplayEndingBalanceText As String
            Get
                Return AccountStatementReport.FormatExact3Decimals(DisplayEndingBalance)
            End Get
        End Property

        Private Sub RaiseTotalsChanged()
            OnPropertyChanged(NameOf(DisplayTotalDebit))
            OnPropertyChanged(NameOf(DisplayTotalCredit))
            OnPropertyChanged(NameOf(DisplayEndingBalance))
            OnPropertyChanged(NameOf(DisplayOpeningBalanceText))
            OnPropertyChanged(NameOf(DisplayTotalDebitText))
            OnPropertyChanged(NameOf(DisplayTotalCreditText))
            OnPropertyChanged(NameOf(DisplayEndingBalanceText))
        End Sub

        Private Sub InitializeStatementColumns()
            Dim defs = New List(Of (Key As String, Title As String, IsTotal As Boolean)) From {
                ("EntryNo", "#", False),
                ("EntryDate", "التاريخ", False),
                ("ReferenceType", "نوع السند", False),
                ("Description", "البيان", False),
                ("Debit", "مدين", True),
                ("Credit", "دائن", True),
                ("Balance", "الرصيد", True)
            }

            StatementColumns.Clear()
            For i As Integer = 0 To defs.Count - 1
                Dim opt As New ReportColumnOption() With {
                    .ColumnIndex = i,
                    .ColumnKey = defs(i).Key,
                    .Title = defs(i).Title,
                    .IsTotalColumn = defs(i).IsTotal,
                    .CanHide = True,
                    .IsVisible = True
                }
                AddHandler opt.PropertyChanged, AddressOf OnStatementColumnPropertyChanged
                StatementColumns.Add(opt)
            Next
        End Sub

        Private Sub OnStatementColumnPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If _isApplyingColumnChange Then Return
            If e.PropertyName <> NameOf(ReportColumnOption.IsVisible) Then Return

            If StatementColumns.All(Function(c) Not c.IsVisible) Then
                Dim toggled = TryCast(sender, ReportColumnOption)
                If toggled IsNot Nothing Then
                    _isApplyingColumnChange = True
                    toggled.IsVisible = True
                    _isApplyingColumnChange = False
                End If
                Errors.SnapMessageService.ShowWarning("يجب إبقاء عمود واحد على الأقل ظاهراً في كشف الحساب.")
                Return
            End If

            RaiseColumnVisibilityChanged()
        End Sub

        Private Sub RaiseColumnVisibilityChanged()
            OnPropertyChanged(NameOf(ShowColEntryNo))
            OnPropertyChanged(NameOf(ShowColEntryDate))
            OnPropertyChanged(NameOf(ShowColReferenceType))
            OnPropertyChanged(NameOf(ShowColDescription))
            OnPropertyChanged(NameOf(ShowColDebit))
            OnPropertyChanged(NameOf(ShowColCredit))
            OnPropertyChanged(NameOf(ShowColBalance))
            OnPropertyChanged(NameOf(ShowAnyTotalsFooter))
            RaiseTotalsChanged()
        End Sub

        Public ReadOnly Property FilteredCountText As String
            Get
                If ReportData Is Nothing OrElse ReportData.Transactions Is Nothing OrElse ReportData.Transactions.Count = 0 Then
                    Return String.Empty
                End If
                Dim totalCount = ReportData.Transactions.Count
                Dim visibleCount = If(_filteredTransactions Is Nothing, 0, _filteredTransactions.Count)
                If HasTransactionSearch Then
                    Return $"{visibleCount} من {totalCount} حركة"
                End If
                Return $"{totalCount} حركة"
            End Get
        End Property

        ' === Commands ===
        Public Property SearchCommand As RelayCommand
        Public Property ClearTransactionSearchCommand As RelayCommand
        Public Property OpenJournalCommand As RelayCommand
        Public Property PrintCommand As RelayCommand
        Public Property ExportCsvCommand As RelayCommand
        Public Property ExportPdfCommand As RelayCommand
        Public Property ToggleColumnSelectorCommand As RelayCommand
        Public Property ShowAllColumnsCommand As RelayCommand
        Public Property CloseColumnSelectorCommand As RelayCommand

        Public Sub New()
            InitializeStatementColumns()
            LoadAccounts()
            SearchCommand = New RelayCommand(AddressOf ExecuteSearch, AddressOf CanSearch)
            ClearTransactionSearchCommand = New RelayCommand(AddressOf ExecuteClearTransactionSearch)
            OpenJournalCommand = New RelayCommand(AddressOf ExecuteOpenJournal, AddressOf CanOpenJournal)
            PrintCommand = New RelayCommand(AddressOf ExecutePrint, AddressOf CanPrint)
            ExportCsvCommand = New RelayCommand(AddressOf ExecuteExportCsv, AddressOf CanPrint)
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, AddressOf CanPrint)
            ToggleColumnSelectorCommand = New RelayCommand(Sub(o) IsColumnSelectorOpen = Not IsColumnSelectorOpen)
            ShowAllColumnsCommand = New RelayCommand(Sub(o) ExecuteShowAllColumns())
            CloseColumnSelectorCommand = New RelayCommand(Sub(o) IsColumnSelectorOpen = False)

            If SetupReadinessHub.PendingAccountStatementAccountID > 0 Then
                Dim targetId = SetupReadinessHub.PendingAccountStatementAccountID
                Dim targetEnd = If(SetupReadinessHub.PendingAccountStatementEndDate, DateTime.Today)
                SetupReadinessHub.PendingAccountStatementAccountID = 0
                SetupReadinessHub.PendingAccountStatementEndDate = Nothing

                Dim matched = Accounts?.FirstOrDefault(Function(a) a.AccountID = targetId)
                If matched IsNot Nothing Then
                    SelectedAccount = matched
                    StartDate = New DateTime(targetEnd.Year, 1, 1)
                    StartDateText = StartDate.ToString("dd/MM/yyyy")
                    EndDate = targetEnd
                    EndDateText = EndDate.ToString("dd/MM/yyyy")
                    ExecuteSearch(Nothing)
                End If
            End If
        End Sub

        Private Sub ExecuteShowAllColumns()
            _isApplyingColumnChange = True
            For Each col In StatementColumns
                col.IsVisible = True
            Next
            _isApplyingColumnChange = False
            RaiseColumnVisibilityChanged()
        End Sub

        Private Sub ExecuteClearTransactionSearch(obj As Object)
            TransactionSearchText = String.Empty
        End Sub

        Private Sub ApplyTransactionFilter()
            If ReportData Is Nothing OrElse ReportData.Transactions Is Nothing Then
                FilteredTransactions = New ObservableCollection(Of AccountStatementItem)()
                Return
            End If

            Dim source = ReportData.Transactions
            If String.IsNullOrWhiteSpace(_transactionSearchText) Then
                FilteredTransactions = New ObservableCollection(Of AccountStatementItem)(source)
                Return
            End If

            Dim terms = SearchFilterHelper.ParseSearchTerms(_transactionSearchText)
            If terms.Length = 0 Then
                FilteredTransactions = New ObservableCollection(Of AccountStatementItem)(source)
                Return
            End If

            FilteredTransactions = New ObservableCollection(Of AccountStatementItem)(
                source.Where(Function(item) MatchesTransactionFilter(item, terms))
            )
        End Sub

        Private Shared Function MatchesTransactionFilter(item As AccountStatementItem, terms As String()) As Boolean
            If item Is Nothing Then Return False

            Dim inv = Global.System.Globalization.CultureInfo.InvariantCulture
            Dim values As New List(Of String) From {
                item.EntryNo.ToString(inv),
                item.EntryDate.ToString("yyyy/MM/dd", inv),
                item.EntryDate.ToString("dd/MM/yyyy", inv),
                item.EntryDate.ToString("yyyy-MM-dd", inv),
                If(item.ReferenceType, String.Empty),
                If(item.Description, String.Empty),
                item.DebitAmountText,
                item.CreditAmountText,
                item.BalanceText
            }
            SearchFilterHelper.AppendSearchableAmount(values, item.DebitAmount)
            SearchFilterHelper.AppendSearchableAmount(values, item.CreditAmount)
            SearchFilterHelper.AppendSearchableAmount(values, item.Balance)

            Return SearchFilterHelper.MatchesSearchTerms(terms, values.ToArray())
        End Function

        Private Sub LoadAccounts()
            Try
                Dim all = _accountingService.GetAllAccounts()
                ' Only show transactional accounts
                Accounts = New ObservableCollection(Of Account)(all.Where(Function(a) a.IsTransactional))
                FilteredAccounts = Accounts
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تحميل قائمة الحسابات", "AccountStatementViewModel")
            End Try
        End Sub

        Private Function CanSearch(obj As Object) As Boolean
            Return SelectedAccount IsNot Nothing
        End Function

        Private Sub ExecuteSearch(obj As Object)
            If SelectedAccount Is Nothing Then Return
            If StartDate.Date > EndDate.Date Then
                Errors.SnapMessageService.ShowWarning("تاريخ البداية يجب أن يكون قبل أو مساوياً لتاريخ النهاية.", "نطاق التاريخ", "AccountStatementViewModel")
                Return
            End If

            Try
                ReportData = _accountingService.GetAccountStatement(SelectedAccount.AccountID, StartDate, EndDate)
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تحميل كشف الحساب", "AccountStatementViewModel")
            End Try
        End Sub

        Private Function CanOpenJournal(obj As Object) As Boolean
            Dim item = If(TryCast(obj, AccountStatementItem), SelectedTransaction)
            Return item IsNot Nothing
        End Function

        Private Sub ExecuteOpenJournal(obj As Object)
            Dim item = If(TryCast(obj, AccountStatementItem), SelectedTransaction)
            If item Is Nothing Then Return

            If Not item.IsManualJournal Then
                Errors.SnapMessageService.ShowWarning($"الحركة المختارة من نوع ({If(item.ReferenceType, "غير محدد")}) وليست قيداً يدوياً.", "فتح القيد اليدوي", "AccountStatementViewModel")
                Return
            End If

            If Session.CurrentUser IsNot Nothing Then
                Dim permService As New PermissionService()
                If Not permService.CanViewForm(Session.CurrentUser.RoleID, "JournalEntries") Then
                    Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.SystemAndNavigation.NoViewFormPermission, Errors.SystemMessages.SystemAndNavigation.SystemMessageTitle, "AccountStatementViewModel")
                    Return
                End If
            End If

            RaiseEvent RequestOpenManualJournal(item.ReferenceID.Value)
        End Sub

        Private Function CanPrint(obj As Object) As Boolean
            Return ReportData IsNot Nothing AndAlso ReportData.Transactions IsNot Nothing AndAlso ReportData.Transactions.Count > 0
        End Function

        Private Sub ExecutePrint(obj As Object)
            ExecuteExportPdf(obj)
        End Sub

        Private Function GetVisibleStatementColumnKeys() As List(Of String)
            If StatementColumns Is Nothing Then Return Nothing
            Return StatementColumns.Where(Function(c) c.IsVisible).Select(Function(c) c.ColumnKey).ToList()
        End Function

        Private Sub ExecuteExportCsv(obj As Object)
            Try
                Dim cols = GetVisibleStatementColumnKeys()
                ReportExporter.ExportToCsv(
                    ReportData,
                    SelectedAccount.AccountName,
                    StartDate,
                    EndDate,
                    visibleColumns:=cols,
                    overrideTransactions:=FilteredTransactions,
                    overrideTotalDebit:=DisplayTotalDebit,
                    overrideTotalCredit:=DisplayTotalCredit,
                    overrideEndingBalance:=DisplayEndingBalance)
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تصدير كشف الحساب")
            End Try
        End Sub

        Private Sub ExecuteExportPdf(obj As Object)
            Try
                Dim cols = GetVisibleStatementColumnKeys()
                ReportExporter.ExportToPdf(
                    ReportData,
                    SelectedAccount.AccountName,
                    StartDate,
                    EndDate,
                    visibleColumns:=cols,
                    overrideTransactions:=FilteredTransactions,
                    overrideTotalDebit:=DisplayTotalDebit,
                    overrideTotalCredit:=DisplayTotalCredit,
                    overrideEndingBalance:=DisplayEndingBalance)
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تصدير كشف الحساب")
            End Try
        End Sub

    End Class
End Namespace
