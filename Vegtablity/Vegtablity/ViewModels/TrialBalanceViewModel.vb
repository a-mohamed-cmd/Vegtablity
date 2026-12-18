Imports System.Collections.ObjectModel
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class TrialBalanceViewModel
        Inherits BaseViewModel

        Private ReadOnly _accountingService As New AccountingService()

        ' === Properties ===

        Private _startDate As Date = New Date(Now.Year, Now.Month, 1)
        Public Property StartDate As Date
            Get
                Return _startDate
            End Get
            Set(value As Date)
                _startDate = value.Date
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

        Private _endDate As Date = DateTime.Today
        Public Property EndDate As Date
            Get
                Return _endDate
            End Get
            Set(value As Date)
                _endDate = value.Date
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

        Private _reportData As TrialBalanceReport
        Public Property ReportData As TrialBalanceReport
            Get
                Return _reportData
            End Get
            Set(value As TrialBalanceReport)
                _reportData = value
                OnPropertyChanged()
                ApplyResultFilter()
            End Set
        End Property

        Private _resultSearchText As String = String.Empty
        Public Property ResultSearchText As String
            Get
                Return _resultSearchText
            End Get
            Set(value As String)
                Dim nextValue = If(value, String.Empty)
                If String.Equals(_resultSearchText, nextValue, StringComparison.Ordinal) Then Return
                _resultSearchText = nextValue
                OnPropertyChanged()
                OnPropertyChanged(NameOf(HasResultSearch))
                ApplyResultFilter()
            End Set
        End Property

        Public ReadOnly Property HasResultSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_resultSearchText)
            End Get
        End Property

        Private _filteredItems As New ObservableCollection(Of TrialBalanceItem)()
        Public Property FilteredItems As ObservableCollection(Of TrialBalanceItem)
            Get
                Return _filteredItems
            End Get
            Set(value As ObservableCollection(Of TrialBalanceItem))
                _filteredItems = If(value, New ObservableCollection(Of TrialBalanceItem)())
                OnPropertyChanged()
                OnPropertyChanged(NameOf(FilteredCountText))
            End Set
        End Property

        Public ReadOnly Property FilteredCountText As String
            Get
                If ReportData Is Nothing OrElse ReportData.Items Is Nothing OrElse ReportData.Items.Count = 0 Then
                    Return String.Empty
                End If
                Dim totalCount = ReportData.Items.Count
                Dim visibleCount = If(_filteredItems Is Nothing, 0, _filteredItems.Count)
                If HasResultSearch OrElse HideZeroBalances OrElse visibleCount <> totalCount Then
                    Return $"{visibleCount} من {totalCount} حساب"
                End If
                Return $"{totalCount} حساب"
            End Get
        End Property

        Public ReadOnly Property CanExportReport As Boolean
            Get
                Return _filteredItems IsNot Nothing AndAlso _filteredItems.Count > 0
            End Get
        End Property

        Private _displayTotalOpeningBalance As Decimal
        Public Property DisplayTotalOpeningBalance As Decimal
            Get
                Return _displayTotalOpeningBalance
            End Get
            Set(value As Decimal)
                If _displayTotalOpeningBalance <> value Then
                    _displayTotalOpeningBalance = value
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Private _displayTotalPeriodDebit As Decimal
        Public Property DisplayTotalPeriodDebit As Decimal
            Get
                Return _displayTotalPeriodDebit
            End Get
            Set(value As Decimal)
                If _displayTotalPeriodDebit <> value Then
                    _displayTotalPeriodDebit = value
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Private _displayTotalPeriodCredit As Decimal
        Public Property DisplayTotalPeriodCredit As Decimal
            Get
                Return _displayTotalPeriodCredit
            End Get
            Set(value As Decimal)
                If _displayTotalPeriodCredit <> value Then
                    _displayTotalPeriodCredit = value
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Private _displayTotalEndingBalance As Decimal
        Public Property DisplayTotalEndingBalance As Decimal
            Get
                Return _displayTotalEndingBalance
            End Get
            Set(value As Decimal)
                If _displayTotalEndingBalance <> value Then
                    _displayTotalEndingBalance = value
                    OnPropertyChanged()
                End If
            End Set
        End Property



        Public Property AvailableLevels As New Dictionary(Of String, Integer) From {
            {"المستوى الرئيسي (0)", 0},
            {"المستوى الفرعي (1)", 1},
            {"مستوى المجموعات (2)", 2}
        }

        Private _selectedLevel As Integer = 0
        Public Property SelectedLevel As Integer
            Get
                Return _selectedLevel
            End Get
            Set(value As Integer)
                ' Set the value and notify the UI without auto-triggering search
                If _selectedLevel <> value Then
                    _selectedLevel = value
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Private _isDetailedReport As Boolean = True
        Public Property IsDetailedReport As Boolean
            Get
                Return _isDetailedReport
            End Get
            Set(value As Boolean)
                If _isDetailedReport <> value Then
                    _isDetailedReport = value
                    OnPropertyChanged()
                    ApplyResultFilter()
                End If
            End Set
        End Property

        Private _hideZeroBalances As Boolean = False
        Public Property HideZeroBalances As Boolean
            Get
                Return _hideZeroBalances
            End Get
            Set(value As Boolean)
                If _hideZeroBalances <> value Then
                    _hideZeroBalances = value
                    OnPropertyChanged()
                    ApplyResultFilter()
                End If
            End Set
        End Property

        ' === Commands ===
        Public Property SearchCommand As RelayCommand
        Public Property ClearResultSearchCommand As RelayCommand
        Public Property ExportCsvCommand As RelayCommand
        Public Property ExportPdfCommand As RelayCommand

        Public Sub New()
            SearchCommand = New RelayCommand(AddressOf ExecuteSearch)
            ClearResultSearchCommand = New RelayCommand(AddressOf ExecuteClearResultSearch)
            ExportCsvCommand = New RelayCommand(AddressOf ExecuteExportCsv, AddressOf CanExport)
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, AddressOf CanExport)
            
            ' Initial load
            ExecuteSearch(Nothing)
        End Sub

        Private Sub ExecuteClearResultSearch(obj As Object)
            ResultSearchText = String.Empty
        End Sub

        Private Sub ApplyResultFilter()
            If ReportData Is Nothing OrElse ReportData.Items Is Nothing Then
                FilteredItems = New ObservableCollection(Of TrialBalanceItem)()
                UpdateDisplayedTotals(FilteredItems)
                Return
            End If

            Dim query As IEnumerable(Of TrialBalanceItem) = ReportData.Items.Where(Function(item) item IsNot Nothing)
            If _hideZeroBalances Then
                query = query.Where(Function(item) item.EndingBalance <> 0D)
            End If

            Dim terms = SearchFilterHelper.ParseSearchTerms(_resultSearchText)
            If terms.Length > 0 Then
                query = query.Where(Function(item) MatchesTrialBalanceFilter(item, terms, _isDetailedReport))
            End If

            FilteredItems = New ObservableCollection(Of TrialBalanceItem)(query)
            UpdateDisplayedTotals(FilteredItems)
        End Sub

        Private Sub UpdateDisplayedTotals(items As IEnumerable(Of TrialBalanceItem))
            Dim list = If(items, Enumerable.Empty(Of TrialBalanceItem)()).ToList()
            DisplayTotalOpeningBalance = list.Sum(Function(i) i.OpeningBalance)
            DisplayTotalPeriodDebit = list.Sum(Function(i) i.PeriodDebit)
            DisplayTotalPeriodCredit = list.Sum(Function(i) i.PeriodCredit)
            DisplayTotalEndingBalance = list.Sum(Function(i) i.EndingBalance)
            OnPropertyChanged(NameOf(CanExportReport))
            System.Windows.Input.CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Function BuildFilteredReportForExport() As TrialBalanceReport
            Dim visibleItems = If(_filteredItems, New ObservableCollection(Of TrialBalanceItem)()).ToList()
            Return New TrialBalanceReport With {
                .StartDate = StartDate,
                .EndDate = EndDate,
                .Items = visibleItems,
                .TotalOpeningBalance = visibleItems.Sum(Function(i) i.OpeningBalance),
                .TotalPeriodDebit = visibleItems.Sum(Function(i) i.PeriodDebit),
                .TotalPeriodCredit = visibleItems.Sum(Function(i) i.PeriodCredit),
                .TotalEndingBalance = visibleItems.Sum(Function(i) i.EndingBalance)
            }
        End Function

        Private Shared Function MatchesTrialBalanceFilter(item As TrialBalanceItem, terms As String(), includeMovements As Boolean) As Boolean
            If item Is Nothing Then Return False

            Dim values As New List(Of String) From {
                If(item.AccountCode, String.Empty),
                If(item.AccountName, String.Empty)
            }
            SearchFilterHelper.AppendSearchableAmount(values, item.OpeningBalance)
            If includeMovements Then
                SearchFilterHelper.AppendSearchableAmount(values, item.PeriodDebit)
                SearchFilterHelper.AppendSearchableAmount(values, item.PeriodCredit)
            End If
            SearchFilterHelper.AppendSearchableAmount(values, item.EndingBalance)

            Return SearchFilterHelper.MatchesSearchTerms(terms, values.ToArray())
        End Function

        Private Sub ExecuteSearch(obj As Object)
            Try
                ReportData = _accountingService.GetTrialBalance(StartDate, EndDate, SelectedLevel)
            Catch ex As Exception
                ' Log error
            End Try
        End Sub



        Private Function CanExport(obj As Object) As Boolean
            Return FilteredItems IsNot Nothing AndAlso FilteredItems.Count > 0
        End Function

        Private Sub ExecuteExportCsv(obj As Object)
            Try
                Dim filteredReport = BuildFilteredReportForExport()
                If filteredReport Is Nothing OrElse filteredReport.Items.Count = 0 Then Return
                ReportExporter.ExportTrialBalanceToCsv(filteredReport, StartDate, EndDate, IsDetailedReport)
            Catch ex As Exception
                ' MessageBox.Show("Error: " & ex.Message)
            End Try
        End Sub

        Private Sub ExecuteExportPdf(obj As Object)
            Try
                Dim filteredReport = BuildFilteredReportForExport()
                If filteredReport Is Nothing OrElse filteredReport.Items.Count = 0 Then Return
                ReportExporter.ExportTrialBalanceToPdf(filteredReport, StartDate, EndDate, IsDetailedReport)
            Catch ex As Exception
                ' MessageBox.Show("Error: " & ex.Message)
            End Try
        End Sub

    End Class
End Namespace
