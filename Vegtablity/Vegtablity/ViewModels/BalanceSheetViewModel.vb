Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace ViewModels
    Public Class BalanceSheetLevelOption
        Public Property Level As Integer
        Public Property DisplayText As String
    End Class

    Public Class BalanceSheetViewModel
        Inherits BaseViewModel

        Private ReadOnly _accountingService As New AccountingService()
        Private _allReportItems As New List(Of FinancialReportItem)()
        Private _isApplyingColumnChange As Boolean = False
        Private _previousLevelBeforeDrill As Integer? = Nothing

        Public Event SyncDropdownsRequested As EventHandler

        ' === Filters & Options ===
        Private _asOfDate As Date = DateTime.Today
        Public Property AsOfDate As Date
            Get
                Return _asOfDate
            End Get
            Set(value As Date)
                Dim clean = value.Date
                If _asOfDate <> clean Then
                    _asOfDate = clean
                    OnPropertyChanged()
                    OnPropertyChanged(NameOf(AsOfDateDisplay))
                End If
            End Set
        End Property

        Public ReadOnly Property AsOfDateDisplay As String
            Get
                Return AsOfDate.ToString("yyyy/MM/dd")
            End Get
        End Property

        Public Property AvailableLevels As ObservableCollection(Of BalanceSheetLevelOption)
        Public Property FilteredLevels As ObservableCollection(Of BalanceSheetLevelOption)

        Private _selectedLevelOption As BalanceSheetLevelOption
        Public Property SelectedLevelOption As BalanceSheetLevelOption
            Get
                Return _selectedLevelOption
            End Get
            Set(value As BalanceSheetLevelOption)
                If SetProperty(_selectedLevelOption, value) AndAlso value IsNot Nothing Then
                    _selectedLevel = value.Level
                    OnPropertyChanged(NameOf(SelectedLevel))
                End If
            End Set
        End Property

        Private _selectedLevel As Integer = 0
        Public Property SelectedLevel As Integer
            Get
                Return _selectedLevel
            End Get
            Set(value As Integer)
                If _selectedLevel <> value Then
                    _selectedLevel = value
                    OnPropertyChanged()
                    Dim match = AvailableLevels?.FirstOrDefault(Function(l) l.Level = value)
                    If match IsNot Nothing AndAlso match IsNot _selectedLevelOption Then
                        _selectedLevelOption = match
                        OnPropertyChanged(NameOf(SelectedLevelOption))
                        RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
                    End If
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
                    ApplyFilters()
                End If
            End Set
        End Property

        Private _includeCurrentPeriodPL As Boolean = True
        Public Property IncludeCurrentPeriodPL As Boolean
            Get
                Return _includeCurrentPeriodPL
            End Get
            Set(value As Boolean)
                If SetProperty(_includeCurrentPeriodPL, value) Then
                    ApplyFilters()
                End If
            End Set
        End Property

        Private _resultSearchText As String = String.Empty
        Public Property ResultSearchText As String
            Get
                Return _resultSearchText
            End Get
            Set(value As String)
                Dim nextVal = If(value, String.Empty)
                If String.Equals(_resultSearchText, nextVal, StringComparison.Ordinal) Then Return
                _resultSearchText = nextVal
                OnPropertyChanged()
                OnPropertyChanged(NameOf(HasResultSearch))
                ApplyFilters()
            End Set
        End Property

        Public ReadOnly Property HasResultSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_resultSearchText)
            End Get
        End Property

        ' === Layout, Guidance & Column Selector State ===
        Private _isTwoColumnLayout As Boolean = True
        Public Property IsTwoColumnLayout As Boolean
            Get
                Return _isTwoColumnLayout
            End Get
            Set(value As Boolean)
                If SetProperty(_isTwoColumnLayout, value) Then
                    OnPropertyChanged(NameOf(LayoutButtonIcon))
                    OnPropertyChanged(NameOf(LayoutButtonTag))
                End If
            End Set
        End Property

        Public ReadOnly Property LayoutButtonIcon As String
            Get
                Return If(IsTwoColumnLayout, "☰", "◫")
            End Get
        End Property

        Public ReadOnly Property LayoutButtonTag As String
            Get
                Return If(IsTwoColumnLayout, "التبديل إلى العرض العمودي المتتالي (أقسام متتابعة)", "التبديل إلى عرض العمودين المتقابلين (الأصول مقابل الالتزامات وحقوق الملكية)")
            End Get
        End Property

        Private _isGuidanceVisible As Boolean = False
        Public Property IsGuidanceVisible As Boolean
            Get
                Return _isGuidanceVisible
            End Get
            Set(value As Boolean)
                If SetProperty(_isGuidanceVisible, value) Then
                    OnPropertyChanged(NameOf(GuidanceButtonTag))
                End If
            End Set
        End Property

        Public ReadOnly Property GuidanceButtonTag As String
            Get
                Return If(IsGuidanceVisible, "إخفاء البطاقة الإرشادية للمركز المالي", "إظهار البطاقة الإرشادية لشرح المعادلات والمستويات والربح/الخسارة")
            End Get
        End Property

        Private _isColumnSelectorOpen As Boolean = False
        Public Property IsColumnSelectorOpen As Boolean
            Get
                Return _isColumnSelectorOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isColumnSelectorOpen, value)
            End Set
        End Property

        Public Property BalanceSheetColumns As New ObservableCollection(Of ReportColumnOption)()

        Public ReadOnly Property ShowColAccountCode As Boolean
            Get
                Return IsColumnVisible("AccountCode")
            End Get
        End Property

        Public ReadOnly Property ShowColAccountName As Boolean
            Get
                Return IsColumnVisible("AccountName")
            End Get
        End Property

        Public ReadOnly Property ShowColBalance As Boolean
            Get
                Return IsColumnVisible("Balance")
            End Get
        End Property

        Public ReadOnly Property ShowColPercentage As Boolean
            Get
                Return IsColumnVisible("Percentage")
            End Get
        End Property

        Private Function IsColumnVisible(key As String) As Boolean
            Dim col = BalanceSheetColumns?.FirstOrDefault(Function(c) String.Equals(c.ColumnKey, key, StringComparison.OrdinalIgnoreCase))
            Return col Is Nothing OrElse col.IsVisible
        End Function

        ' === Drilldown Back Banner State ===
        Public ReadOnly Property CanReturnFromDrilldown As Boolean
            Get
                Return _previousLevelBeforeDrill.HasValue
            End Get
        End Property

        Public ReadOnly Property DrilldownBannerText As String
            Get
                If Not _previousLevelBeforeDrill.HasValue Then Return String.Empty
                Return $"🔍 وضع استعراض الحسابات التفصيلية (التصفية الحالية: {ResultSearchText})"
            End Get
        End Property

        ' === Filtered Collections ===
        Private _assetItems As New ObservableCollection(Of FinancialReportItem)()
        Public Property AssetItems As ObservableCollection(Of FinancialReportItem)
            Get
                Return _assetItems
            End Get
            Set(value As ObservableCollection(Of FinancialReportItem))
                _assetItems = If(value, New ObservableCollection(Of FinancialReportItem)())
                OnPropertyChanged()
                NotifyFinancialTotalsChanged()
            End Set
        End Property

        Private _liabilityItems As New ObservableCollection(Of FinancialReportItem)()
        Public Property LiabilityItems As ObservableCollection(Of FinancialReportItem)
            Get
                Return _liabilityItems
            End Get
            Set(value As ObservableCollection(Of FinancialReportItem))
                _liabilityItems = If(value, New ObservableCollection(Of FinancialReportItem)())
                OnPropertyChanged()
                NotifyFinancialTotalsChanged()
            End Set
        End Property

        Private _equityItems As New ObservableCollection(Of FinancialReportItem)()
        Public Property EquityItems As ObservableCollection(Of FinancialReportItem)
            Get
                Return _equityItems
            End Get
            Set(value As ObservableCollection(Of FinancialReportItem))
                _equityItems = If(value, New ObservableCollection(Of FinancialReportItem)())
                OnPropertyChanged()
                NotifyFinancialTotalsChanged()
            End Set
        End Property

        ' === Financial Totals & Balance Validation ===
        Public ReadOnly Property TotalAssets As Decimal
            Get
                Return Math.Round(AssetItems.Sum(Function(x) x.Balance), 3)
            End Get
        End Property

        Public ReadOnly Property TotalLiabilities As Decimal
            Get
                Return Math.Round(LiabilityItems.Sum(Function(x) x.Balance), 3)
            End Get
        End Property

        Public ReadOnly Property TotalEquity As Decimal
            Get
                Return Math.Round(EquityItems.Sum(Function(x) x.Balance), 3)
            End Get
        End Property

        Public ReadOnly Property TotalLiabilitiesAndEquity As Decimal
            Get
                Return Math.Round(TotalLiabilities + TotalEquity, 3)
            End Get
        End Property

        Public ReadOnly Property BalanceDifference As Decimal
            Get
                Return Math.Round(TotalAssets - TotalLiabilitiesAndEquity, 3)
            End Get
        End Property

        Public ReadOnly Property IsBalanced As Boolean
            Get
                Return Math.Abs(BalanceDifference) < 0.005D
            End Get
        End Property

        Public ReadOnly Property BalanceStatusText As String
            Get
                If _allReportItems.Count = 0 Then Return "لا توجد بيانات معروضة"
                If IsBalanced Then Return "⚖️ الميزانية متوازنة 100%"
                Return $"⚠️ فرق عدم توازن: {BalanceDifference:N3}"
            End Get
        End Property

        Public ReadOnly Property CurrentPeriodPLAmount As Decimal
            Get
                Dim pl = _allReportItems.FirstOrDefault(Function(x) x.IsCurrentPeriodPL)
                Return If(pl IsNot Nothing, pl.Balance, 0D)
            End Get
        End Property

        Public ReadOnly Property HasCurrentPeriodPL As Boolean
            Get
                Return _allReportItems.Any(Function(x) x.IsCurrentPeriodPL)
            End Get
        End Property

        Public ReadOnly Property IsCurrentPeriodProfit As Boolean
            Get
                Return CurrentPeriodPLAmount >= 0D
            End Get
        End Property

        Public ReadOnly Property CurrentPeriodPLCardTitle As String
            Get
                If Not IncludeCurrentPeriodPL Then Return "نتيجة الفترة (مخفاة)"
                Return If(CurrentPeriodPLAmount >= 0D, "صافي ربح الفترة المفتوحة", "صافي خسارة الفترة المفتوحة")
            End Get
        End Property

        Public ReadOnly Property CurrentPeriodPLBadgeText As String
            Get
                If Not IncludeCurrentPeriodPL Then Return "⏸️ نتيجة الفترة غير مدرجة"
                If CurrentPeriodPLAmount > 0D Then Return $"🟢 ربح الفترة: {CurrentPeriodPLAmount:N3}"
                If CurrentPeriodPLAmount < 0D Then Return $"🔴 خسارة الفترة: ({Math.Abs(CurrentPeriodPLAmount):N3})"
                Return "⚪ نتيجة الفترة: 0.000"
            End Get
        End Property

        Public ReadOnly Property AssetsCountBadge As String
            Get
                Return $"{AssetItems.Count} بند"
            End Get
        End Property

        Public ReadOnly Property LiabilitiesCountBadge As String
            Get
                Return $"{LiabilityItems.Count} بند"
            End Get
        End Property

        Public ReadOnly Property EquityCountBadge As String
            Get
                Return $"{EquityItems.Count} بند"
            End Get
        End Property

        Public ReadOnly Property CanExportReport As Boolean
            Get
                Dim hasPerm = (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
                Return hasPerm AndAlso (AssetItems.Count > 0 OrElse LiabilityItems.Count > 0 OrElse EquityItems.Count > 0)
            End Get
        End Property

        ' === Commands ===
        Public Property SearchCommand As ICommand
        Public Property ClearResultSearchCommand As ICommand
        Public Property ExportCsvCommand As ICommand
        Public Property ExportPdfCommand As ICommand
        Public Property ToggleLayoutCommand As ICommand
        Public Property ToggleGuidanceCommand As ICommand
        Public Property ToggleColumnSelectorCommand As ICommand
        Public Property ShowAllColumnsCommand As ICommand
        Public Property CloseColumnSelectorCommand As ICommand
        Public Property SetPresetDateCommand As ICommand
        Public Property InspectItemCommand As ICommand
        Public Property ReturnFromDrilldownCommand As ICommand

        Public Sub New()
            AvailableLevels = New ObservableCollection(Of BalanceSheetLevelOption) From {
                New BalanceSheetLevelOption With {.Level = 0, .DisplayText = "المستوى الرئيسي (0)"},
                New BalanceSheetLevelOption With {.Level = 1, .DisplayText = "المستوى الفرعي (1)"},
                New BalanceSheetLevelOption With {.Level = 2, .DisplayText = "مستوى المجموعات (2)"},
                New BalanceSheetLevelOption With {.Level = 3, .DisplayText = "المستوى التفصيلي (حسابات الحركة - 3)"}
            }
            FilteredLevels = New ObservableCollection(Of BalanceSheetLevelOption)(AvailableLevels)
            _selectedLevelOption = AvailableLevels.First()
            _selectedLevel = 0

            InitializeColumns()

            SearchCommand = New RelayCommand(AddressOf ExecuteSearch)
            ClearResultSearchCommand = New RelayCommand(Sub(o) ResultSearchText = String.Empty, Function(o) HasResultSearch)
            ExportCsvCommand = New RelayCommand(AddressOf ExecuteExportCsv, Function(o) CanExportReport)
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, Function(o) CanExportReport)
            ToggleLayoutCommand = New RelayCommand(Sub(o) IsTwoColumnLayout = Not IsTwoColumnLayout)
            ToggleGuidanceCommand = New RelayCommand(Sub(o) IsGuidanceVisible = Not IsGuidanceVisible)
            ToggleColumnSelectorCommand = New RelayCommand(Sub(o) IsColumnSelectorOpen = Not IsColumnSelectorOpen)
            ShowAllColumnsCommand = New RelayCommand(Sub(o) ExecuteShowAllColumns())
            CloseColumnSelectorCommand = New RelayCommand(Sub(o) IsColumnSelectorOpen = False)
            SetPresetDateCommand = New RelayCommand(AddressOf ExecuteSetPresetDate)
            InspectItemCommand = New RelayCommand(AddressOf ExecuteInspectItem)
            ReturnFromDrilldownCommand = New RelayCommand(AddressOf ExecuteReturnFromDrilldown, Function(o) CanReturnFromDrilldown)

            LoadPermissions("BalanceSheet")
            ExecuteSearch(Nothing)
        End Sub

        Public Sub FilterLevels(searchText As String)
            If AvailableLevels Is Nothing Then Return
            Dim terms = SearchFilterHelper.ParseSearchTerms(searchText)
            FilteredLevels.Clear()
            For Each opt In AvailableLevels
                If terms.Length = 0 OrElse SearchFilterHelper.MatchesSearchTerms(terms, opt.DisplayText, opt.Level.ToString()) Then
                    FilteredLevels.Add(opt)
                End If
            Next
        End Sub

        Private Sub InitializeColumns()
            Dim defs = New List(Of (Key As String, Title As String, IsTotal As Boolean)) From {
                ("AccountCode", "رقم الحساب", False),
                ("AccountName", "اسم الحساب", False),
                ("Balance", "المبلغ", True),
                ("Percentage", "النسبة % من الأصول", False)
            }
            BalanceSheetColumns.Clear()
            For i As Integer = 0 To defs.Count - 1
                Dim opt As New ReportColumnOption With {
                    .ColumnIndex = i,
                    .ColumnKey = defs(i).Key,
                    .Title = defs(i).Title,
                    .IsTotalColumn = defs(i).IsTotal,
                    .CanHide = True,
                    .IsVisible = True
                }
                AddHandler opt.PropertyChanged, AddressOf OnColumnOptionChanged
                BalanceSheetColumns.Add(opt)
            Next
        End Sub

        Private Sub OnColumnOptionChanged(sender As Object, e As PropertyChangedEventArgs)
            If _isApplyingColumnChange OrElse e.PropertyName <> NameOf(ReportColumnOption.IsVisible) Then Return
            If BalanceSheetColumns.All(Function(c) Not c.IsVisible) Then
                Dim col = TryCast(sender, ReportColumnOption)
                If col IsNot Nothing Then
                    _isApplyingColumnChange = True
                    col.IsVisible = True
                    _isApplyingColumnChange = False
                End If
                Errors.SnapMessageService.ShowWarning("يجب إبقاء عمود واحد على الأقل ظاهراً في قائمة المركز المالي.")
                Return
            End If
            OnPropertyChanged(NameOf(ShowColAccountCode))
            OnPropertyChanged(NameOf(ShowColAccountName))
            OnPropertyChanged(NameOf(ShowColBalance))
            OnPropertyChanged(NameOf(ShowColPercentage))
        End Sub

        Private Sub ExecuteShowAllColumns()
            _isApplyingColumnChange = True
            For Each col In BalanceSheetColumns
                col.IsVisible = True
            Next
            _isApplyingColumnChange = False
            OnPropertyChanged(NameOf(ShowColAccountCode))
            OnPropertyChanged(NameOf(ShowColAccountName))
            OnPropertyChanged(NameOf(ShowColBalance))
            OnPropertyChanged(NameOf(ShowColPercentage))
        End Sub

        Private Sub ExecuteSetPresetDate(param As Object)
            Dim key = TryCast(param, String)
            Dim today = DateTime.Today
            Select Case key
                Case "Today"
                    AsOfDate = today
                Case "PrevMonthEnd"
                    AsOfDate = New DateTime(today.Year, today.Month, 1).AddDays(-1)
                Case "PrevYearEnd"
                    AsOfDate = New DateTime(today.Year - 1, 12, 31)
                Case Else
                    AsOfDate = today
            End Select
            ExecuteSearch(Nothing)
        End Sub

        Private Sub ExecuteSearch(obj As Object)
            Try
                ' نُحضر البيانات متضمنة صافي ربح/خسارة الفترة المفتوحة ثم نتحكم بالإخفاء/الإظهار لحظياً في الذاكرة
                Dim report = _accountingService.GetBalanceSheet(AsOfDate, SelectedLevel, hideZeroBalances:=False, includeCurrentPeriodPL:=True)
                _allReportItems = If(report?.Items, New List(Of FinancialReportItem)())
                ApplyFilters()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر تحميل قائمة المركز المالي.", NameOf(BalanceSheetViewModel))
            End Try
        End Sub

        Private Sub ApplyFilters()
            Dim source As IEnumerable(Of FinancialReportItem) = _allReportItems.Where(Function(i) i IsNot Nothing)

            If Not IncludeCurrentPeriodPL Then
                source = source.Where(Function(i) Not i.IsCurrentPeriodPL)
            End If

            If HideZeroBalances Then
                source = source.Where(Function(i) i.Balance <> 0D)
            End If

            Dim filteredList = source.ToList()

            ' احتساب النسبة المئوية لكل بند قياساً إلى إجمالي الأصول قبل البحث النصي
            Dim baseTotalAssets = filteredList.Where(Function(i) String.Equals(i.AccountType, "Assets", StringComparison.OrdinalIgnoreCase)).Sum(Function(i) i.Balance)
            For Each item In filteredList
                If baseTotalAssets <> 0D Then
                    item.PercentageOfAssets = Math.Round((item.Balance / baseTotalAssets) * 100D, 1)
                Else
                    item.PercentageOfAssets = 0D
                End If
            Next

            Dim terms = SearchFilterHelper.ParseSearchTerms(_resultSearchText)
            If terms.Length > 0 Then
                filteredList = filteredList.Where(Function(i) MatchesSearch(i, terms)).ToList()
            End If

            AssetItems = New ObservableCollection(Of FinancialReportItem)(
                filteredList.Where(Function(i) String.Equals(i.AccountType, "Assets", StringComparison.OrdinalIgnoreCase))
            )
            LiabilityItems = New ObservableCollection(Of FinancialReportItem)(
                filteredList.Where(Function(i) String.Equals(i.AccountType, "Liabilities", StringComparison.OrdinalIgnoreCase))
            )
            EquityItems = New ObservableCollection(Of FinancialReportItem)(
                filteredList.Where(Function(i) String.Equals(i.AccountType, "Equity", StringComparison.OrdinalIgnoreCase))
            )

            NotifyFinancialTotalsChanged()
        End Sub

        Private Shared Function MatchesSearch(item As FinancialReportItem, terms As String()) As Boolean
            If item Is Nothing Then Return False
            Dim values As New List(Of String) From {
                If(item.AccountCode, String.Empty),
                If(item.AccountName, String.Empty),
                item.AccountCodeAndName,
                item.ProfitLossBadgeText,
                item.PercentageOfAssetsText
            }
            SearchFilterHelper.AppendSearchableAmount(values, item.Balance)
            Return SearchFilterHelper.MatchesSearchTerms(terms, values.ToArray())
        End Function

        Private Sub ExecuteInspectItem(param As Object)
            Dim item = TryCast(param, FinancialReportItem)
            If item Is Nothing Then Return

            If item.IsCurrentPeriodPL Then
                SetupReadinessHub.RequestNavigation("ProfitLoss", 0)
                Return
            End If

            If item.IsTransactional AndAlso item.AccountID > 0 Then
                SetupReadinessHub.OpenAccountStatement(item.AccountID, AsOfDate)
                Return
            End If

            ' عند النقر على بند تجميعي في المستويات (0/1/2)، ننتقل تلقائياً للمستوى التفصيلي (3) مع تصفية بكود البند
            If SelectedLevel < 3 AndAlso Not String.IsNullOrWhiteSpace(item.AccountCode) Then
                _previousLevelBeforeDrill = SelectedLevel
                OnPropertyChanged(NameOf(CanReturnFromDrilldown))
                OnPropertyChanged(NameOf(DrilldownBannerText))

                SelectedLevel = 3
                _resultSearchText = item.AccountCode
                OnPropertyChanged(NameOf(ResultSearchText))
                OnPropertyChanged(NameOf(HasResultSearch))
                ExecuteSearch(Nothing)
                OnPropertyChanged(NameOf(DrilldownBannerText))
                CommandManager.InvalidateRequerySuggested()
            ElseIf item.AccountID > 0 Then
                SetupReadinessHub.OpenAccountStatement(item.AccountID, AsOfDate)
            End If
        End Sub

        Private Sub ExecuteReturnFromDrilldown(param As Object)
            If Not _previousLevelBeforeDrill.HasValue Then Return
            Dim prev = _previousLevelBeforeDrill.Value
            _previousLevelBeforeDrill = Nothing
            OnPropertyChanged(NameOf(CanReturnFromDrilldown))
            OnPropertyChanged(NameOf(DrilldownBannerText))

            SelectedLevel = prev
            _resultSearchText = String.Empty
            OnPropertyChanged(NameOf(ResultSearchText))
            OnPropertyChanged(NameOf(HasResultSearch))
            ExecuteSearch(Nothing)
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub NotifyFinancialTotalsChanged()
            OnPropertyChanged(NameOf(TotalAssets))
            OnPropertyChanged(NameOf(TotalLiabilities))
            OnPropertyChanged(NameOf(TotalEquity))
            OnPropertyChanged(NameOf(TotalLiabilitiesAndEquity))
            OnPropertyChanged(NameOf(BalanceDifference))
            OnPropertyChanged(NameOf(IsBalanced))
            OnPropertyChanged(NameOf(BalanceStatusText))
            OnPropertyChanged(NameOf(CurrentPeriodPLAmount))
            OnPropertyChanged(NameOf(HasCurrentPeriodPL))
            OnPropertyChanged(NameOf(IsCurrentPeriodProfit))
            OnPropertyChanged(NameOf(CurrentPeriodPLCardTitle))
            OnPropertyChanged(NameOf(CurrentPeriodPLBadgeText))
            OnPropertyChanged(NameOf(AssetsCountBadge))
            OnPropertyChanged(NameOf(LiabilitiesCountBadge))
            OnPropertyChanged(NameOf(EquityCountBadge))
            OnPropertyChanged(NameOf(CanExportReport))
            OnPropertyChanged(NameOf(DrilldownBannerText))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Function BuildReportForExport() As FinancialReport
            Return New FinancialReport With {
                .Title = "قائمة المركز المالي",
                .EndDate = AsOfDate,
                .Items = AssetItems.Concat(LiabilityItems).Concat(EquityItems).ToList(),
                .TotalAssets = TotalAssets,
                .TotalLiabilities = TotalLiabilities,
                .TotalEquity = TotalEquity,
                .TotalLiabilitiesAndEquity = TotalLiabilitiesAndEquity,
                .NetPeriodProfitLoss = If(IncludeCurrentPeriodPL, CurrentPeriodPLAmount, 0D),
                .BalanceDifference = BalanceDifference,
                .TotalBalance = TotalAssets
            }
        End Function

        Private Sub ExecuteExportCsv(obj As Object)
            If CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanPrint Then
                Errors.SnapMessageService.ShowWarning("عفواً، ليس لديك صلاحية لطباعة أو تصدير قائمة المركز المالي.", Errors.SystemMessages.Common.InsufficientPermissionsTitle, NameOf(BalanceSheetViewModel))
                Return
            End If
            ReportExporter.ExportFinancialToCsv(BuildReportForExport(), ShowColAccountCode, ShowColAccountName, ShowColBalance, ShowColPercentage)
        End Sub

        Private Sub ExecuteExportPdf(obj As Object)
            If CurrentPermissions IsNot Nothing AndAlso Not CurrentPermissions.CanPrint Then
                Errors.SnapMessageService.ShowWarning("عفواً، ليس لديك صلاحية لطباعة أو تصدير قائمة المركز المالي.", Errors.SystemMessages.Common.InsufficientPermissionsTitle, NameOf(BalanceSheetViewModel))
                Return
            End If
            ReportExporter.ExportBalanceSheetToPdf(BuildReportForExport(), AsOfDate, ShowColAccountCode, ShowColAccountName, ShowColBalance, ShowColPercentage)
        End Sub
    End Class
End Namespace
