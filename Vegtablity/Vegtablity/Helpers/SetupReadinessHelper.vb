Imports System
Imports System.Collections.ObjectModel
Imports Vegtablity.Models
Imports Vegtablity.Models.HR
Imports Vegtablity.Models.Integrations

Namespace Helpers

    ''' <summary>
    ''' يمثل عنصر فحص واحد ضمن قائمة الجاهزية للإعدادات العامة أو الفرعية.
    ''' </summary>
    Public Class SetupReadinessItem
        Public Property Key As String
        Public Property Title As String
        Public Property Hint As String
        Public Property Weight As Integer
        Public Property IsCompleted As Boolean
        Public Property TargetFormName As String
        Public Property TargetTabIndex As Integer
        Public Property TargetProviderCode As String
        Public Property CanNavigate As Boolean = True

        Public ReadOnly Property StatusIcon As String
            Get
                Return If(IsCompleted, "✅", "⚠️")
            End Get
        End Property
    End Class

    ''' <summary>
    ''' نتيجة التقييم الذكي لنسبة جاهزية الإعدادات وقائمة العناصر الناقصة.
    ''' </summary>
    Public Class SetupReadinessReport
        Public Property Percentage As Integer
        Public Property CompletedCount As Integer
        Public Property TotalCount As Integer
        Public Property IsReady As Boolean
        Public Property ShowBanner As Boolean
        Public Property StateLevel As String = "Warning"
        Public Property Headline As String
        Public Property SubHeadline As String
        Public Property MissingItems As New ObservableCollection(Of SetupReadinessItem)()
        Public Property AllItems As New ObservableCollection(Of SetupReadinessItem)()

        Public ReadOnly Property PercentageText As String
            Get
                Return String.Format("{0}%", Percentage)
            End Get
        End Property

        Public ReadOnly Property SummaryBadgeText As String
            Get
                Return String.Format("{0} / {1} مكتمل", CompletedCount, TotalCount)
            End Get
        End Property
    End Class

    ''' <summary>
    ''' مركز المزامنة والتوجيه الذري بين شاشات الإعدادات المختلفة (General, Company, HR, Integrations).
    ''' </summary>
    Public NotInheritable Class SetupReadinessHub
        Private Sub New()
        End Sub

        Public Shared Event ReadinessInvalidated As EventHandler(Of String)
        Public Shared Event NavigationRequested As Action(Of String, Integer)

        Public Shared PendingAccountStatementAccountID As Integer = 0
        Public Shared PendingAccountStatementEndDate As DateTime? = Nothing

        Public Shared Sub NotifySettingsChanged(Optional source As String = "Settings")
            RaiseEvent ReadinessInvalidated(Nothing, If(source, "Settings"))
        End Sub

        Public Shared Sub RequestNavigation(formName As String, Optional tabIndex As Integer = 0)
            If String.IsNullOrWhiteSpace(formName) Then Return
            RaiseEvent NavigationRequested(formName, tabIndex)
        End Sub

        Public Shared Sub OpenAccountStatement(accountId As Integer, asOfDate As DateTime)
            If accountId <= 0 Then Return
            PendingAccountStatementAccountID = accountId
            PendingAccountStatementEndDate = asOfDate.Date
            RequestNavigation("AccountStatement", 0)
        End Sub
    End Class

    ''' <summary>
    ''' محرك فحص مشترك لحساب نسبة الجاهزية وإنتاج الإرشادات الذكية وقواعد الفحص المشتركة.
    ''' </summary>
    Public NotInheritable Class SetupReadinessEvaluator
        Private Sub New()
        End Sub

        Public Shared Function IsWorkScheduleValid(rules As PayrollSettings) As Boolean
            If rules Is Nothing Then Return False
            Return rules.StandardMonthlyDays >= 1 AndAlso
                   rules.StandardMonthlyDays <= 31 AndAlso
                   rules.DailyWorkHours > 0D AndAlso
                   rules.DailyWorkHours <= 24D
        End Function

        Public Shared Function AreOvertimeMultipliersValid(rules As PayrollSettings) As Boolean
            If rules Is Nothing Then Return False
            Return rules.OvertimeHourMultiplier >= 1D AndAlso
                   rules.OvertimeDayMultiplier >= 1D
        End Function

        Public Shared Function IsCalculationAndAbsenceValid(rules As PayrollSettings) As Boolean
            If rules Is Nothing Then Return False
            Return (rules.CalculationBasis = "BasicOnly" OrElse rules.CalculationBasis = "GrossTotal") AndAlso
                   rules.AbsenceDayMultiplier >= 0D AndAlso
                   rules.DelayGracePeriodMinutes >= 0
        End Function

        Public Shared Function IsPayrollApproved(rules As PayrollSettings, Optional hasSavedInSession As Boolean = False) As Boolean
            If hasSavedInSession Then Return True
            If rules Is Nothing OrElse rules.SettingID <= 0 Then Return False

            Dim updatedBy = If(rules.UpdatedBy, "").Trim()
            If Not String.IsNullOrWhiteSpace(updatedBy) AndAlso
               Not updatedBy.Equals("System", StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If

            ' إذا قام المستخدم بتخصيص أي من القيم عن البذرة الافتراضية للنظام، تُعدّ مراجَعة ومعتمدة
            Dim notesTrimmed = If(rules.Notes, "").Trim()
            Dim isFactorySeedValues As Boolean =
                rules.StandardMonthlyDays = 30 AndAlso
                rules.DailyWorkHours = 8D AndAlso
                rules.OvertimeHourMultiplier = 1.5D AndAlso
                rules.OvertimeDayMultiplier = 1.5D AndAlso
                String.Equals(rules.CalculationBasis, "BasicOnly", StringComparison.OrdinalIgnoreCase) AndAlso
                rules.EnableDelayDeduction = True AndAlso
                rules.DelayGracePeriodMinutes = 0 AndAlso
                rules.AbsenceDayMultiplier = 1D AndAlso
                (String.IsNullOrEmpty(notesTrimmed) OrElse notesTrimmed = "الإعدادات والضوابط الافتراضية لحساب الرواتب")

            Return Not isFactorySeedValues
        End Function

        Public Shared Function IsPayrollFullyReady(rules As PayrollSettings, leaveTypesCount As Integer, Optional hasSavedInSession As Boolean = False) As Boolean
            Return IsWorkScheduleValid(rules) AndAlso
                   AreOvertimeMultipliersValid(rules) AndAlso
                   IsCalculationAndAbsenceValid(rules) AndAlso
                   IsPayrollApproved(rules, hasSavedInSession) AndAlso
                   leaveTypesCount > 0
        End Function

        Public Shared Function IsProviderConfiguredAndVerified(provider As IntegrationProviderConfig) As Boolean
            If provider Is Nothing Then Return False
            Return provider.IsConfigured AndAlso provider.IsConnectionVerified
        End Function

        Public Shared Function IsCompanyIdentityReady(company As CompanyInfo) As Boolean
            If company Is Nothing Then Return False
            Return Not String.IsNullOrWhiteSpace(company.CompanyName) AndAlso
                   Not String.IsNullOrWhiteSpace(company.CurrencySymbol)
        End Function

        Public Shared Function IsCompanyContactReady(company As CompanyInfo) As Boolean
            If company Is Nothing Then Return False
            Return Not String.IsNullOrWhiteSpace(company.Phone) AndAlso
                   Not String.IsNullOrWhiteSpace(company.Address)
        End Function

        Public Shared Function IsInventoryCostingApproved(costing As InventoryCostingSettings) As Boolean
            If costing Is Nothing Then Return False
            If costing.IsApproved Then Return True
            Dim updatedBy = If(costing.UpdatedBy, "").Trim()
            Return Not String.IsNullOrWhiteSpace(updatedBy) AndAlso
                   Not updatedBy.Equals("System", StringComparison.OrdinalIgnoreCase)
        End Function

        Public Shared Function Evaluate(
            items As IEnumerable(Of SetupReadinessItem),
            readyHeadline As String,
            incompleteHeadline As String,
            Optional criticalHeadline As String = Nothing,
            Optional subHeadline As String = Nothing
        ) As SetupReadinessReport
            Dim list = If(items IsNot Nothing, items.ToList(), New List(Of SetupReadinessItem)())
            Dim totalWeight As Integer = list.Sum(Function(x) Math.Max(0, x.Weight))
            Dim completedWeight As Integer = list.Where(Function(x) x.IsCompleted).Sum(Function(x) Math.Max(0, x.Weight))
            Dim completedCount As Integer = list.Where(Function(x) x.IsCompleted).Count()
            Dim missing = list.Where(Function(x) Not x.IsCompleted).ToList()

            Dim pct As Integer = 100
            If totalWeight > 0 Then
                pct = CInt(Math.Round((CDbl(completedWeight) / CDbl(totalWeight)) * 100.0R, MidpointRounding.AwayFromZero))
                If missing.Count > 0 AndAlso pct >= 100 Then
                    pct = 99
                ElseIf missing.Count = 0 Then
                    pct = 100
                End If
            ElseIf missing.Count > 0 Then
                pct = 0
            End If

            Dim isReady As Boolean = (missing.Count = 0)
            Dim level As String = If(isReady, "Ready", If(pct < 50, "Critical", "Warning"))
            Dim chosenHeadline As String = If(isReady, readyHeadline, If(pct < 50 AndAlso Not String.IsNullOrWhiteSpace(criticalHeadline), criticalHeadline, incompleteHeadline))

            Return New SetupReadinessReport With {
                .Percentage = pct,
                .CompletedCount = completedCount,
                .TotalCount = list.Count,
                .IsReady = isReady,
                .ShowBanner = Not isReady,
                .StateLevel = level,
                .Headline = chosenHeadline,
                .SubHeadline = If(String.IsNullOrWhiteSpace(subHeadline), "أكمل النواقص التالية للوصول إلى 100%؛ سيختفي هذا التنبيه تلقائياً عند اتمام الجاهزية.", subHeadline),
                .MissingItems = New ObservableCollection(Of SetupReadinessItem)(missing),
                .AllItems = New ObservableCollection(Of SetupReadinessItem)(list)
            }
        End Function
    End Class

End Namespace
