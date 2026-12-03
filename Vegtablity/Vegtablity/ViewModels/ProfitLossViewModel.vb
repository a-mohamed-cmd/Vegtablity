Imports System.Collections.ObjectModel
Imports System.Windows.Media
Imports LiveCharts
Imports LiveCharts.Wpf
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class ProfitLossViewModel
        Inherits BaseViewModel

        Private ReadOnly _accountingService As New AccountingService()

        ' === Properties ===

        Private _selectedTabIndex As Integer = 0
        Public Property SelectedTabIndex As Integer
            Get
                Return _selectedTabIndex
            End Get
            Set(value As Integer)
                If SetProperty(_selectedTabIndex, value) Then
                    If value = 1 AndAlso (MonthlyReport Is Nothing OrElse MonthlyReport.Months.Count = 0) Then
                        ExecuteSearch(Nothing)
                    End If
                End If
            End Set
        End Property

        Private _startDate As Date = New Date(Now.Year, 1, 1)
        Public Property StartDate As Date
            Get
                Return _startDate
            End Get
            Set(value As Date)
                _startDate = value
                OnPropertyChanged()
                _startDateText = value.ToString("dd/MM/yyyy")
                OnPropertyChanged(NameOf(StartDateText))
            End Set
        End Property

        Private _startDateText As String = New Date(Now.Year, 1, 1).ToString("dd/MM/yyyy")
        Public Property StartDateText As String
            Get
                Return _startDateText
            End Get
            Set(value As String)
                _startDateText = If(value, "")
                OnPropertyChanged(NameOf(StartDateText))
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
                _endDateText = value.ToString("dd/MM/yyyy")
                OnPropertyChanged(NameOf(EndDateText))
            End Set
        End Property

        Private _endDateText As String = Now.ToString("dd/MM/yyyy")
        Public Property EndDateText As String
            Get
                Return _endDateText
            End Get
            Set(value As String)
                _endDateText = If(value, "")
                OnPropertyChanged(NameOf(EndDateText))
            End Set
        End Property

        Private _allRevenueItems As New List(Of FinancialReportItem)()
        Private _allExpenseItems As New List(Of FinancialReportItem)()
        Private _allMonthlyRevenueRows As New List(Of MonthlyComparativeRow)()
        Private _allMonthlyExpenseRows As New List(Of MonthlyComparativeRow)()

        Private _accountSearchText As String = ""
        Public Property AccountSearchText As String
            Get
                Return _accountSearchText
            End Get
            Set(value As String)
                If SetProperty(_accountSearchText, If(value, "")) Then
                    ApplyVisibleRowFilters()
                End If
            End Set
        End Property

        Private _hideZeroBalances As Boolean = False
        Public Property HideZeroBalances As Boolean
            Get
                Return _hideZeroBalances
            End Get
            Set(value As Boolean)
                If SetProperty(_hideZeroBalances, value) Then
                    ApplyVisibleRowFilters()
                End If
            End Set
        End Property

        Private _isCumulativeChartExpanded As Boolean = True
        Public Property IsCumulativeChartExpanded As Boolean
            Get
                Return _isCumulativeChartExpanded
            End Get
            Set(value As Boolean)
                If SetProperty(_isCumulativeChartExpanded, value) Then
                    OnPropertyChanged(NameOf(CumulativeChartToggleText))
                End If
            End Set
        End Property

        Public ReadOnly Property CumulativeChartToggleText As String
            Get
                Return If(IsCumulativeChartExpanded, "📊 إخفاء الرسوم البيانية", "📊 إظهار الرسوم البيانية")
            End Get
        End Property

        ' ============================================================
        ' Cumulative Report Properties (التقرير التراكمي)
        ' ============================================================
        Private _revenueItems As New ObservableCollection(Of FinancialReportItem)()
        Public Property RevenueItems As ObservableCollection(Of FinancialReportItem)
            Get
                Return _revenueItems
            End Get
            Set(value As ObservableCollection(Of FinancialReportItem))
                _revenueItems = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(TotalRevenues))
                OnPropertyChanged(NameOf(TotalRevenuesPercentage))
                UpdateNetProfit()
            End Set
        End Property

        Private _expenseItems As New ObservableCollection(Of FinancialReportItem)()
        Public Property ExpenseItems As ObservableCollection(Of FinancialReportItem)
            Get
                Return _expenseItems
            End Get
            Set(value As ObservableCollection(Of FinancialReportItem))
                _expenseItems = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(TotalExpenses))
                OnPropertyChanged(NameOf(TotalExpensesPercentage))
                UpdateNetProfit()
            End Set
        End Property

        Public ReadOnly Property TotalRevenues As Decimal
            Get
                Dim src As IEnumerable(Of FinancialReportItem) = If(_allRevenueItems.Count > 0, _allRevenueItems, RevenueItems)
                Return If(src IsNot Nothing, src.Sum(Function(x) x.Balance), 0)
            End Get
        End Property

        Public ReadOnly Property TotalExpenses As Decimal
            Get
                Dim src As IEnumerable(Of FinancialReportItem) = If(_allExpenseItems.Count > 0, _allExpenseItems, ExpenseItems)
                Return If(src IsNot Nothing, src.Sum(Function(x) x.Balance), 0)
            End Get
        End Property

        Public ReadOnly Property TotalRevenuesAbs As Decimal
            Get
                Return Math.Abs(TotalRevenues)
            End Get
        End Property

        Public ReadOnly Property TotalExpensesAbs As Decimal
            Get
                Return Math.Abs(TotalExpenses)
            End Get
        End Property

        Public ReadOnly Property ExpenseRatioNumeric As Double
            Get
                Dim baseSales = TotalRevenuesAbs
                If baseSales <= 0 Then Return 0
                Return Math.Min(100.0, CDbl((TotalExpensesAbs / baseSales) * 100D))
            End Get
        End Property

        Public ReadOnly Property CumulativeCountsSummary As String
            Get
                Return $"بنود الإيراد: {_allRevenueItems.Count} (المعروض {RevenueItems.Count})  •  بنود المصروف: {_allExpenseItems.Count} (المعروض {ExpenseItems.Count})"
            End Get
        End Property

        Public ReadOnly Property TotalRevenuesPercentage As String
            Get
                Return "100.0 %"
            End Get
        End Property

        Public ReadOnly Property TotalExpensesPercentage As String
            Get
                Dim baseSales = Math.Abs(TotalRevenues)
                If baseSales > 0 Then
                    Return ((Math.Abs(TotalExpenses) / baseSales) * 100D).ToString("F1") & " %"
                End If
                Return "0.0 %"
            End Get
        End Property

        Private _netProfit As Decimal
        Public Property NetProfit As Decimal
            Get
                Return _netProfit
            End Get
            Set(value As Decimal)
                _netProfit = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(NetProfitPercentage))
            End Set
        End Property

        Public ReadOnly Property NetProfitPercentage As String
            Get
                Dim baseSales = Math.Abs(TotalRevenues)
                If baseSales > 0 Then
                    Return ((Math.Abs(NetProfit) / baseSales) * 100D).ToString("F1") & " %"
                End If
                Return "0.0 %"
            End Get
        End Property

        Private _netProfitLabel As String = "صافي الأرباح للفترة"
        Public Property NetProfitLabel As String
            Get
                Return _netProfitLabel
            End Get
            Set(value As String)
                _netProfitLabel = value
                OnPropertyChanged()
            End Set
        End Property

        Private _netMarginLabel As String = "هامش الأرباح: "
        Public Property NetMarginLabel As String
            Get
                Return _netMarginLabel
            End Get
            Set(value As String)
                SetProperty(_netMarginLabel, value)
            End Set
        End Property

        Private _netResultBadgeText As String = "أرباح"
        Public Property NetResultBadgeText As String
            Get
                Return _netResultBadgeText
            End Get
            Set(value As String)
                SetProperty(_netResultBadgeText, value)
            End Set
        End Property

        Private _netResultIcon As String = "💎"
        Public Property NetResultIcon As String
            Get
                Return _netResultIcon
            End Get
            Set(value As String)
                SetProperty(_netResultIcon, value)
            End Set
        End Property

        Private _netResultBrush As Brush = New SolidColorBrush(Color.FromRgb(52, 211, 153))
        Public Property NetResultBrush As Brush
            Get
                Return _netResultBrush
            End Get
            Set(value As Brush)
                SetProperty(_netResultBrush, value)
            End Set
        End Property

        Private _netResultBadgeBgBrush As Brush = New SolidColorBrush(Color.FromRgb(22, 163, 74))
        Public Property NetResultBadgeBgBrush As Brush
            Get
                Return _netResultBadgeBgBrush
            End Get
            Set(value As Brush)
                SetProperty(_netResultBadgeBgBrush, value)
            End Set
        End Property

        Private _monthlyChartTitle As String = "📈 الرسم البياني لمسار الإيرادات والمصروفات وصافي الأرباح شهراً بشهر"
        Public Property MonthlyChartTitle As String
            Get
                Return _monthlyChartTitle
            End Get
            Set(value As String)
                SetProperty(_monthlyChartTitle, value)
            End Set
        End Property

        Private _monthlyNetLabel As String = "صافي الأرباح للفترة"
        Public Property MonthlyNetLabel As String
            Get
                Return _monthlyNetLabel
            End Get
            Set(value As String)
                SetProperty(_monthlyNetLabel, value)
            End Set
        End Property

        Private _monthlyNetValue As Decimal
        Public Property MonthlyNetValue As Decimal
            Get
                Return _monthlyNetValue
            End Get
            Set(value As Decimal)
                SetProperty(_monthlyNetValue, value)
            End Set
        End Property

        Private _monthlyNetBadgeText As String = "أرباح"
        Public Property MonthlyNetBadgeText As String
            Get
                Return _monthlyNetBadgeText
            End Get
            Set(value As String)
                SetProperty(_monthlyNetBadgeText, value)
            End Set
        End Property

        Private _monthlyNetBrush As Brush = New SolidColorBrush(Color.FromRgb(21, 128, 61))
        Public Property MonthlyNetBrush As Brush
            Get
                Return _monthlyNetBrush
            End Get
            Set(value As Brush)
                SetProperty(_monthlyNetBrush, value)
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
                If _selectedLevel <> value Then
                    _selectedLevel = value
                    OnPropertyChanged()
                End If
            End Set
        End Property

        ' ============================================================
        ' Monthly Comparative Report Properties (المقارنة الشهرية)
        ' ============================================================
        Private _monthlyReport As MonthlyComparativeReport
        Public Property MonthlyReport As MonthlyComparativeReport
            Get
                Return _monthlyReport
            End Get
            Set(value As MonthlyComparativeReport)
                SetProperty(_monthlyReport, value)
            End Set
        End Property

        Private _monthlyColumns As New ObservableCollection(Of MonthlyPeriodHeader)()
        Public Property MonthlyColumns As ObservableCollection(Of MonthlyPeriodHeader)
            Get
                Return _monthlyColumns
            End Get
            Set(value As ObservableCollection(Of MonthlyPeriodHeader))
                SetProperty(_monthlyColumns, value)
            End Set
        End Property

        Private _monthlyRevenueRows As New ObservableCollection(Of MonthlyComparativeRow)()
        Public Property MonthlyRevenueRows As ObservableCollection(Of MonthlyComparativeRow)
            Get
                Return _monthlyRevenueRows
            End Get
            Set(value As ObservableCollection(Of MonthlyComparativeRow))
                SetProperty(_monthlyRevenueRows, value)
            End Set
        End Property

        Private _monthlyExpenseRows As New ObservableCollection(Of MonthlyComparativeRow)()
        Public Property MonthlyExpenseRows As ObservableCollection(Of MonthlyComparativeRow)
            Get
                Return _monthlyExpenseRows
            End Get
            Set(value As ObservableCollection(Of MonthlyComparativeRow))
                SetProperty(_monthlyExpenseRows, value)
            End Set
        End Property

        Private _monthlySummaryRows As New ObservableCollection(Of MonthlyComparativeRow)()
        Public Property MonthlySummaryRows As ObservableCollection(Of MonthlyComparativeRow)
            Get
                Return _monthlySummaryRows
            End Get
            Set(value As ObservableCollection(Of MonthlyComparativeRow))
                SetProperty(_monthlySummaryRows, value)
            End Set
        End Property

        Private _monthlyRevenueTotalRows As New ObservableCollection(Of MonthlyComparativeRow)()
        Public Property MonthlyRevenueTotalRows As ObservableCollection(Of MonthlyComparativeRow)
            Get
                Return _monthlyRevenueTotalRows
            End Get
            Set(value As ObservableCollection(Of MonthlyComparativeRow))
                SetProperty(_monthlyRevenueTotalRows, value)
            End Set
        End Property

        Private _monthlyExpenseTotalRows As New ObservableCollection(Of MonthlyComparativeRow)()
        Public Property MonthlyExpenseTotalRows As ObservableCollection(Of MonthlyComparativeRow)
            Get
                Return _monthlyExpenseTotalRows
            End Get
            Set(value As ObservableCollection(Of MonthlyComparativeRow))
                SetProperty(_monthlyExpenseTotalRows, value)
            End Set
        End Property

        Private _cumulativeChartSeries As SeriesCollection
        Public Property CumulativeChartSeries As SeriesCollection
            Get
                Return _cumulativeChartSeries
            End Get
            Set(value As SeriesCollection)
                SetProperty(_cumulativeChartSeries, value)
            End Set
        End Property

        Private _cumulativeChartLabels As String()
        Public Property CumulativeChartLabels As String()
            Get
                Return _cumulativeChartLabels
            End Get
            Set(value As String())
                SetProperty(_cumulativeChartLabels, value)
            End Set
        End Property

        Private _topExpensePieSeries As SeriesCollection
        Public Property TopExpensePieSeries As SeriesCollection
            Get
                Return _topExpensePieSeries
            End Get
            Set(value As SeriesCollection)
                SetProperty(_topExpensePieSeries, value)
            End Set
        End Property

        Private _bestMonthSummary As String = "-"
        Public Property BestMonthSummary As String
            Get
                Return _bestMonthSummary
            End Get
            Set(value As String)
                SetProperty(_bestMonthSummary, value)
            End Set
        End Property

        Private _highestExpenseMonthSummary As String = "-"
        Public Property HighestExpenseMonthSummary As String
            Get
                Return _highestExpenseMonthSummary
            End Get
            Set(value As String)
                SetProperty(_highestExpenseMonthSummary, value)
            End Set
        End Property

        Private _monthlyProfitVsLossCountText As String = "-"
        Public Property MonthlyProfitVsLossCountText As String
            Get
                Return _monthlyProfitVsLossCountText
            End Get
            Set(value As String)
                SetProperty(_monthlyProfitVsLossCountText, value)
            End Set
        End Property

        Private _monthlyAverageNetText As String = "0.000"
        Public Property MonthlyAverageNetText As String
            Get
                Return _monthlyAverageNetText
            End Get
            Set(value As String)
                SetProperty(_monthlyAverageNetText, value)
            End Set
        End Property

        Private _monthlyChartSeries As SeriesCollection
        Public Property MonthlyChartSeries As SeriesCollection
            Get
                Return _monthlyChartSeries
            End Get
            Set(value As SeriesCollection)
                SetProperty(_monthlyChartSeries, value)
            End Set
        End Property

        Private _monthlyChartLabels As String()
        Public Property MonthlyChartLabels As String()
            Get
                Return _monthlyChartLabels
            End Get
            Set(value As String())
                SetProperty(_monthlyChartLabels, value)
            End Set
        End Property

        Public ReadOnly Property MonthlyChartFormatter As Func(Of Double, String)
            Get
                Return Function(val) val.ToString("N0")
            End Get
        End Property

        ' === Commands ===
        Public Property SearchCommand As RelayCommand
        Public Property ExportCsvCommand As RelayCommand
        Public Property ExportExcelCommand As RelayCommand
        Public Property ExportPdfCommand As RelayCommand
        Public Property ExportMonthlyPdfCommand As RelayCommand
        Public Property ExportMonthlyExcelCommand As RelayCommand
        Public Property ApplyQuickPeriodCommand As RelayCommand
        Public Property ToggleCumulativeChartCommand As RelayCommand

        Public Sub New()
            SearchCommand = New RelayCommand(AddressOf ExecuteSearch)
            ExportCsvCommand = New RelayCommand(AddressOf ExecuteExportCsv, AddressOf CanExport)
            ExportExcelCommand = New RelayCommand(AddressOf ExecuteExportExcel, AddressOf CanExport)
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, AddressOf CanExport)
            ExportMonthlyPdfCommand = New RelayCommand(AddressOf ExecuteExportMonthlyPdf, AddressOf CanExportMonthly)
            ExportMonthlyExcelCommand = New RelayCommand(AddressOf ExecuteExportMonthlyExcel, AddressOf CanExportMonthly)
            ApplyQuickPeriodCommand = New RelayCommand(AddressOf ExecuteApplyQuickPeriod)
            ToggleCumulativeChartCommand = New RelayCommand(Sub(o) IsCumulativeChartExpanded = Not IsCumulativeChartExpanded)
            
            ' Initial load
            ExecuteSearch(Nothing)
        End Sub

        Private Sub ExecuteApplyQuickPeriod(param As Object)
            Dim key As String = If(param, "").ToString().Trim()
            Dim today As Date = DateTime.Today
            Select Case key
                Case "ThisMonth"
                    StartDate = New Date(today.Year, today.Month, 1)
                    EndDate = today
                Case "LastMonth"
                    Dim firstThisMonth = New Date(today.Year, today.Month, 1)
                    Dim lastMonthEnd = firstThisMonth.AddDays(-1)
                    StartDate = New Date(lastMonthEnd.Year, lastMonthEnd.Month, 1)
                    EndDate = lastMonthEnd
                Case "Quarter"
                    Dim qStartMonth = ((today.Month - 1) \ 3) * 3 + 1
                    StartDate = New Date(today.Year, qStartMonth, 1)
                    EndDate = today
                Case "ThisYear"
                    StartDate = New Date(today.Year, 1, 1)
                    EndDate = today
                Case "LastYear"
                    StartDate = New Date(today.Year - 1, 1, 1)
                    EndDate = New Date(today.Year - 1, 12, 31)
                Case Else
                    Return
            End Select
            ExecuteSearch(Nothing)
        End Sub

        Private Sub ExecuteSearch(obj As Object)
            Try
                ' 1. Load Cumulative Profit Loss
                Dim report = _accountingService.GetProfitLoss(StartDate, EndDate, SelectedLevel)
                _allRevenueItems = report.Items.Where(Function(i) i.AccountType = "Revenue").ToList()
                _allExpenseItems = report.Items.Where(Function(i) i.AccountType = "Expenses").ToList()

                ' 2. Load Monthly Comparative Profit Loss
                Dim mReport = _accountingService.GetMonthlyComparativeProfitLoss(StartDate, EndDate, SelectedLevel)
                MonthlyReport = mReport
                MonthlyColumns = New ObservableCollection(Of MonthlyPeriodHeader)(mReport.Months)
                _allMonthlyRevenueRows = If(mReport.RevenueRows, New List(Of MonthlyComparativeRow)())
                _allMonthlyExpenseRows = If(mReport.ExpenseRows, New List(Of MonthlyComparativeRow)())

                ApplyVisibleRowFilters()
                UpdateMonthlyNetMetadata(mReport)

                ' 3. Build Visual Charts (Cumulative & Monthly)
                BuildCumulativeCharts()
                BuildMonthlyChart(mReport)

            Catch ex As Exception
                ' Error handling
            End Try
        End Sub

        Private Function MatchesFilter(code As String, name As String, amount As Decimal) As Boolean
            If HideZeroBalances AndAlso amount = 0D Then Return False
            Dim q = If(AccountSearchText, "").Trim()
            If String.IsNullOrEmpty(q) Then Return True
            Return (code IsNot Nothing AndAlso code.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                   (name IsNot Nothing AndAlso name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
        End Function

        Private Sub ApplyVisibleRowFilters()
            RevenueItems = New ObservableCollection(Of FinancialReportItem)(
                _allRevenueItems.Where(Function(i) MatchesFilter(i.AccountCode, i.AccountName, i.Balance))
            )
            ExpenseItems = New ObservableCollection(Of FinancialReportItem)(
                _allExpenseItems.Where(Function(i) MatchesFilter(i.AccountCode, i.AccountName, i.Balance))
            )
            MonthlyRevenueRows = New ObservableCollection(Of MonthlyComparativeRow)(
                _allMonthlyRevenueRows.Where(Function(r) MatchesFilter(r.AccountCode, r.AccountName, r.TotalBalance))
            )
            MonthlyExpenseRows = New ObservableCollection(Of MonthlyComparativeRow)(
                _allMonthlyExpenseRows.Where(Function(r) MatchesFilter(r.AccountCode, r.AccountName, r.TotalBalance))
            )
            OnPropertyChanged(NameOf(CumulativeCountsSummary))
        End Sub

        Private Sub BuildCumulativeCharts()
            Dim netState = ResolveProfitLossState(NetProfit)
            Dim netBarTitle = If(netState = "Profit", "صافي الأرباح", If(netState = "Loss", "صافي الخسائر", "متوازن"))
            Dim netBrush = If(netState = "Profit", Color.FromRgb(22, 163, 74), If(netState = "Loss", Color.FromRgb(220, 38, 38), Color.FromRgb(100, 116, 139)))

            CumulativeChartLabels = {"الإيرادات", "المصروفات", netBarTitle}
            CumulativeChartSeries = New SeriesCollection From {
                New ColumnSeries With {
                    .Title = "القيمة (د.ك)",
                    .Values = New ChartValues(Of Double) From {CDbl(TotalRevenuesAbs), CDbl(TotalExpensesAbs), CDbl(Math.Abs(NetProfit))},
                    .Fill = New SolidColorBrush(netBrush),
                    .DataLabels = True
                }
            }

            Dim sortedExp = _allExpenseItems.Where(Function(e) Math.Abs(e.Balance) > 0).
                OrderByDescending(Function(e) Math.Abs(e.Balance)).ToList()
            Dim pie As New SeriesCollection()
            Dim topCount = Math.Min(5, sortedExp.Count)
            For i As Integer = 0 To topCount - 1
                Dim itm = sortedExp(i)
                pie.Add(New PieSeries With {
                    .Title = itm.AccountName,
                    .Values = New ChartValues(Of Double) From {CDbl(Math.Abs(itm.Balance))},
                    .DataLabels = True
                })
            Next
            If sortedExp.Count > 5 Then
                Dim othersSum = sortedExp.Skip(5).Sum(Function(x) Math.Abs(x.Balance))
                If othersSum > 0 Then
                    pie.Add(New PieSeries With {
                        .Title = "مصروفات أخرى",
                        .Values = New ChartValues(Of Double) From {CDbl(othersSum)},
                        .DataLabels = True
                    })
                End If
            End If
            TopExpensePieSeries = pie
        End Sub

        Private Shared Function ResolveProfitLossState(amount As Decimal) As String
            If amount < 0 Then Return "Profit"
            If amount > 0 Then Return "Loss"
            Return "Balanced"
        End Function

        Private Sub UpdateMonthlyNetMetadata(mReport As MonthlyComparativeReport)
            Dim netVal As Decimal = If(mReport IsNot Nothing, mReport.TotalNetProfit, 0D)
            MonthlyNetValue = netVal

            Select Case ResolveProfitLossState(netVal)
                Case "Profit"
                    MonthlyNetLabel = "صافي الأرباح للفترة"
                    MonthlyNetBadgeText = "أرباح"
                    MonthlyNetBrush = New SolidColorBrush(Color.FromRgb(21, 128, 61))
                    MonthlyChartTitle = "📈 الرسم البياني لمسار الإيرادات والمصروفات وصافي الأرباح شهراً بشهر"
                Case "Loss"
                    MonthlyNetLabel = "صافي الخسائر للفترة"
                    MonthlyNetBadgeText = "خسائر"
                    MonthlyNetBrush = New SolidColorBrush(Color.FromRgb(185, 28, 28))
                    MonthlyChartTitle = "📉 الرسم البياني لمسار الإيرادات والمصروفات وصافي الخسائر شهراً بشهر"
                Case Else
                    MonthlyNetLabel = "النتيجة الصافية للفترة (متوازن)"
                    MonthlyNetBadgeText = "متوازن"
                    MonthlyNetBrush = New SolidColorBrush(Color.FromRgb(71, 85, 105))
                    MonthlyChartTitle = "📊 الرسم البياني لمسار الإيرادات والمصروفات والنتيجة شهراً بشهر"
            End Select

            If mReport IsNot Nothing AndAlso mReport.Months IsNot Nothing AndAlso mReport.Months.Count > 0 Then
                Dim revTotalRow As New MonthlyComparativeRow() With {
                    .AccountCode = "∑",
                    .AccountName = "إجمالي الإيرادات الشهرية",
                    .AccountType = "RevenueTotal",
                    .MonthlyValues = New Dictionary(Of String, Decimal)(mReport.MonthlyRevenuesTotal),
                    .TotalBalance = mReport.TotalRevenues,
                    .PercentageOfSales = If(Math.Abs(mReport.TotalRevenues) > 0, 100D, 0D)
                }
                MonthlyRevenueTotalRows = New ObservableCollection(Of MonthlyComparativeRow)({revTotalRow})

                Dim expTotalRow As New MonthlyComparativeRow() With {
                    .AccountCode = "∑",
                    .AccountName = "إجمالي المصروفات الشهرية",
                    .AccountType = "ExpenseTotal",
                    .MonthlyValues = New Dictionary(Of String, Decimal)(mReport.MonthlyExpensesTotal),
                    .TotalBalance = mReport.TotalExpenses,
                    .PercentageOfSales = If(Math.Abs(mReport.TotalRevenues) > 0, Math.Round((Math.Abs(mReport.TotalExpenses) / Math.Abs(mReport.TotalRevenues)) * 100D, 2), 0D)
                }
                MonthlyExpenseTotalRows = New ObservableCollection(Of MonthlyComparativeRow)({expTotalRow})

                Dim summaryRow As New MonthlyComparativeRow() With {
                    .AccountCode = "=",
                    .AccountName = MonthlyNetLabel,
                    .AccountType = "Net",
                    .MonthlyValues = New Dictionary(Of String, Decimal)(mReport.MonthlyNetProfit),
                    .TotalBalance = netVal,
                    .PercentageOfSales = mReport.NetProfitPercentageOfSales
                }
                MonthlySummaryRows = New ObservableCollection(Of MonthlyComparativeRow)({summaryRow})

                ' حساب مؤشرات الأداء الشهري التنفيذية
                Dim bestMonth As MonthlyPeriodHeader = Nothing
                Dim bestNet As Decimal = Decimal.MaxValue
                Dim highExpMonth As MonthlyPeriodHeader = Nothing
                Dim highExpVal As Decimal = -1D
                Dim profitMonthsCount As Integer = 0
                Dim lossMonthsCount As Integer = 0
                Dim netSum As Decimal = 0D

                For Each m In mReport.Months
                    Dim mNet = If(mReport.MonthlyNetProfit.ContainsKey(m.MonthKey), mReport.MonthlyNetProfit(m.MonthKey), 0D)
                    Dim mExp = If(mReport.MonthlyExpensesTotal.ContainsKey(m.MonthKey), Math.Abs(mReport.MonthlyExpensesTotal(m.MonthKey)), 0D)
                    netSum += mNet
                    If mNet < 0 Then
                        profitMonthsCount += 1
                    ElseIf mNet > 0 Then
                        lossMonthsCount += 1
                    End If
                    If mNet < bestNet Then
                        bestNet = mNet
                        bestMonth = m
                    End If
                    If mExp > highExpVal Then
                        highExpVal = mExp
                        highExpMonth = m
                    End If
                Next

                If bestMonth IsNot Nothing Then
                    Dim tag = If(bestNet < 0, "أرباح", If(bestNet > 0, "خسائر", "متوازن"))
                    BestMonthSummary = $"{bestMonth.MonthName}: {Math.Abs(bestNet):N3} ({tag})"
                Else
                    BestMonthSummary = "-"
                End If

                HighestExpenseMonthSummary = If(highExpMonth IsNot Nothing, $"{highExpMonth.MonthName}: {highExpVal:N3}", "-")
                MonthlyProfitVsLossCountText = $"🟢 {profitMonthsCount} أرباح   •   🔴 {lossMonthsCount} خسائر"

                Dim avgVal = netSum / mReport.Months.Count
                Dim avgTag = If(avgVal < 0, "أرباح", If(avgVal > 0, "خسائر", "متوازن"))
                MonthlyAverageNetText = $"{If(avgVal < 0, "(" & Math.Abs(avgVal).ToString("N3") & ")", avgVal.ToString("N3"))} ({avgTag})"
            Else
                MonthlyRevenueTotalRows = New ObservableCollection(Of MonthlyComparativeRow)()
                MonthlyExpenseTotalRows = New ObservableCollection(Of MonthlyComparativeRow)()
                MonthlySummaryRows = New ObservableCollection(Of MonthlyComparativeRow)()
                BestMonthSummary = "-"
                HighestExpenseMonthSummary = "-"
                MonthlyProfitVsLossCountText = "-"
                MonthlyAverageNetText = "0.000"
            End If
        End Sub

        Private Sub BuildMonthlyChart(mReport As MonthlyComparativeReport)
            If mReport Is Nothing OrElse mReport.Months.Count = 0 Then
                MonthlyChartSeries = New SeriesCollection()
                MonthlyChartLabels = Array.Empty(Of String)()
                Return
            End If

            Dim labels = mReport.Months.Select(Function(m) m.MonthName).ToArray()
            MonthlyChartLabels = labels

            Dim revValues As New ChartValues(Of Double)()
            Dim expValues As New ChartValues(Of Double)()
            Dim netValues As New ChartValues(Of Double)()

            For Each m In mReport.Months
                Dim r = If(mReport.MonthlyRevenuesTotal.ContainsKey(m.MonthKey), CDbl(Math.Abs(mReport.MonthlyRevenuesTotal(m.MonthKey))), 0.0)
                Dim e = If(mReport.MonthlyExpensesTotal.ContainsKey(m.MonthKey), CDbl(Math.Abs(mReport.MonthlyExpensesTotal(m.MonthKey))), 0.0)
                Dim n = If(mReport.MonthlyNetProfit.ContainsKey(m.MonthKey), CDbl(Math.Abs(mReport.MonthlyNetProfit(m.MonthKey))), 0.0)

                revValues.Add(r)
                expValues.Add(e)
                netValues.Add(n)
            Next

            Dim netState = ResolveProfitLossState(mReport.TotalNetProfit)
            Dim netSeriesTitle = If(netState = "Profit", "صافي الأرباح", If(netState = "Loss", "صافي الخسائر", "صافي النتيجة"))
            Dim netStroke = If(netState = "Profit", Color.FromRgb(22, 163, 74), If(netState = "Loss", Color.FromRgb(220, 38, 38), Color.FromRgb(79, 70, 229)))

            MonthlyChartSeries = New SeriesCollection From {
                New ColumnSeries With {
                    .Title = "الإيرادات",
                    .Values = revValues,
                    .Fill = New SolidColorBrush(Color.FromRgb(34, 197, 94)),
                    .DataLabels = True
                },
                New ColumnSeries With {
                    .Title = "المصروفات",
                    .Values = expValues,
                    .Fill = New SolidColorBrush(Color.FromRgb(239, 68, 68)),
                    .DataLabels = True
                },
                New LineSeries With {
                    .Title = netSeriesTitle,
                    .Values = netValues,
                    .Stroke = New SolidColorBrush(netStroke),
                    .Fill = Brushes.Transparent,
                    .PointGeometrySize = 10,
                    .DataLabels = True
                }
            }
        End Sub

        Private Sub UpdateNetProfit()
            ' القاعدة المحاسبية المعتمدة: السالب (< 0) يمثل أرباح، والموجب (> 0) يمثل خسائر
            NetProfit = Math.Abs(TotalExpenses) - Math.Abs(TotalRevenues)

            Select Case ResolveProfitLossState(NetProfit)
                Case "Profit"
                    NetProfitLabel = "صافي الأرباح للفترة"
                    NetMarginLabel = "هامش الأرباح: "
                    NetResultBadgeText = "أرباح"
                    NetResultIcon = "💎"
                    NetResultBrush = New SolidColorBrush(Color.FromRgb(52, 211, 153))
                    NetResultBadgeBgBrush = New SolidColorBrush(Color.FromRgb(22, 163, 74))
                Case "Loss"
                    NetProfitLabel = "صافي الخسائر للفترة"
                    NetMarginLabel = "نسبة الخسائر: "
                    NetResultBadgeText = "خسائر"
                    NetResultIcon = "📉"
                    NetResultBrush = New SolidColorBrush(Color.FromRgb(248, 113, 113))
                    NetResultBadgeBgBrush = New SolidColorBrush(Color.FromRgb(220, 38, 38))
                Case Else
                    NetProfitLabel = "النتيجة الصافية للفترة (متوازن)"
                    NetMarginLabel = "الهامش الصافي: "
                    NetResultBadgeText = "متوازن"
                    NetResultIcon = "⚖️"
                    NetResultBrush = New SolidColorBrush(Color.FromRgb(203, 213, 225))
                    NetResultBadgeBgBrush = New SolidColorBrush(Color.FromRgb(100, 116, 139))
            End Select

            OnPropertyChanged(NameOf(TotalRevenuesAbs))
            OnPropertyChanged(NameOf(TotalExpensesAbs))
            OnPropertyChanged(NameOf(ExpenseRatioNumeric))
            OnPropertyChanged(NameOf(TotalExpensesPercentage))
            OnPropertyChanged(NameOf(NetProfitPercentage))
            OnPropertyChanged(NameOf(CumulativeCountsSummary))
        End Sub

        Private Function CanExport(obj As Object) As Boolean
            Return _allRevenueItems.Count > 0 OrElse _allExpenseItems.Count > 0 OrElse RevenueItems.Count > 0 OrElse ExpenseItems.Count > 0
        End Function

        Private Function CanExportMonthly(obj As Object) As Boolean
            Return MonthlyReport IsNot Nothing AndAlso MonthlyReport.Months.Count > 0
        End Function

        Private Sub ExecuteExportCsv(obj As Object)
            Dim report As New FinancialReport() With {
                .Title = "Profit and Loss",
                .StartDate = StartDate,
                .EndDate = EndDate,
                .Items = _allRevenueItems.Concat(_allExpenseItems).ToList(),
                .TotalBalance = NetProfit
            }
            ReportExporter.ExportFinancialToCsv(report)
        End Sub

        Private Sub ExecuteExportExcel(obj As Object)
            Dim report As New FinancialReport() With {
                .Title = "قائمة الأرباح والخسائر",
                .StartDate = StartDate,
                .EndDate = EndDate,
                .Items = _allRevenueItems.Concat(_allExpenseItems).ToList(),
                .TotalBalance = NetProfit
            }
            ReportExporter.ExportProfitLossToExcel(report, StartDate, EndDate)
        End Sub

        Private Sub ExecuteExportPdf(obj As Object)
            Dim report As New FinancialReport() With {
                .Title = "قائمة الأرباح والخسائر",
                .StartDate = StartDate,
                .EndDate = EndDate,
                .Items = _allRevenueItems.Concat(_allExpenseItems).ToList(),
                .TotalBalance = NetProfit
            }
            ReportExporter.ExportProfitLossToPdf(report, StartDate, EndDate)
        End Sub

        Private Sub ExecuteExportMonthlyPdf(obj As Object)
            If MonthlyReport IsNot Nothing Then
                ReportExporter.ExportMonthlyComparativeToPdf(MonthlyReport, StartDate, EndDate)
            End If
        End Sub

        Private Sub ExecuteExportMonthlyExcel(obj As Object)
            If MonthlyReport IsNot Nothing Then
                ReportExporter.ExportMonthlyComparativeToExcel(MonthlyReport, StartDate, EndDate)
            End If
        End Sub
    End Class
End Namespace
