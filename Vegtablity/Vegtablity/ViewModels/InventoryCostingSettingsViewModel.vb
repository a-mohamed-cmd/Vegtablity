Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.Linq
Imports System.Threading.Tasks
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace ViewModels
    ''' <summary>
    ''' متحكم شاشة إعدادات تسعير وتكلفة المخزون وإعادة احتساب الوصفات بنمط MVVM
    ''' </summary>
    Public Class InventoryCostingSettingsViewModel
        Inherits BaseViewModel

        Private ReadOnly _inventoryService As New Services.InventoryService()
        Private ReadOnly _permissionService As New Services.PermissionService()

        Public Sub New()
            InitializeOptions()
            LoadCostingPermissions()
            LoadSettings()
        End Sub

#Region "Permissions & Commands"
        Private _permissions As RolePermission
        Public Property Permissions As RolePermission
            Get
                Return _permissions
            End Get
            Set(value As RolePermission)
                SetProperty(_permissions, value)
                OnPropertyChanged(NameOf(CanEditSettings))
            End Set
        End Property

        Public ReadOnly Property CanEditSettings As Boolean
            Get
                If Permissions Is Nothing Then Return True
                Return Permissions.CanEdit OrElse Permissions.CanAdd
            End Get
        End Property

        Public ReadOnly Property SaveAndRecalculateCommand As ICommand
            Get
                Return New RelayCommand(AddressOf ExecuteSaveAndRecalculate, Function(o) Not IsProcessing AndAlso CanEditSettings)
            End Get
        End Property

        Public ReadOnly Property ReloadCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) LoadSettings(), Function(o) Not IsProcessing)
            End Get
        End Property

        Public ReadOnly Property RefreshReadinessCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) EvaluateReadiness())
            End Get
        End Property

        Public ReadOnly Property NavigateToMissingCommand As ICommand
            Get
                Return New RelayCommand(Sub(param)
                                            Dim item = TryCast(param, SetupReadinessItem)
                                            If item IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(item.TargetFormName) Then
                                                SetupReadinessHub.RequestNavigation(item.TargetFormName, item.TargetTabIndex)
                                            End If
                                        End Sub)
            End Get
        End Property

        Private Sub LoadCostingPermissions()
            Try
                If Services.Session.CurrentUser IsNot Nothing Then
                    Permissions = _permissionService.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "InventoryCostingSettings")
                End If
            Catch
                Permissions = New RolePermission With {.CanView = True, .CanAdd = True, .CanEdit = True, .CanPrint = True}
            End Try
        End Sub
#End Region

#Region "Options & Selected Policies"
        Public Property AllPurchaseInvoiceOptions As New List(Of CostingOptionItem)()
        Public Property AllRawTransferOptions As New List(Of CostingOptionItem)()
        Public Property AllManufacturedTransferOptions As New List(Of CostingOptionItem)()
        Public Property AllCostBasisOptions As New List(Of CostingOptionItem)()
        Public Property AllManufacturedCostPriorityOptions As New List(Of CostingOptionItem)()

        Public Property FilteredPurchaseInvoiceOptions As New ObservableCollection(Of CostingOptionItem)()
        Public Property FilteredRawTransferOptions As New ObservableCollection(Of CostingOptionItem)()
        Public Property FilteredManufacturedTransferOptions As New ObservableCollection(Of CostingOptionItem)()
        Public Property FilteredWastageOptions As New ObservableCollection(Of CostingOptionItem)()
        Public Property FilteredStockTakeOptions As New ObservableCollection(Of CostingOptionItem)()
        Public Property FilteredRecipeCalcOptions As New ObservableCollection(Of CostingOptionItem)()
        Public Property FilteredManufacturedCostPriorityOptions As New ObservableCollection(Of CostingOptionItem)()

        Private _selectedPurchaseInvoiceOption As CostingOptionItem
        Public Property SelectedPurchaseInvoiceOption As CostingOptionItem
            Get
                Return _selectedPurchaseInvoiceOption
            End Get
            Set(value As CostingOptionItem)
                If SetProperty(_selectedPurchaseInvoiceOption, value) Then OnPropertyChanged(NameOf(PurchasePolicyDescription))
            End Set
        End Property

        Private _selectedRawTransferOption As CostingOptionItem
        Public Property SelectedRawTransferOption As CostingOptionItem
            Get
                Return _selectedRawTransferOption
            End Get
            Set(value As CostingOptionItem)
                If SetProperty(_selectedRawTransferOption, value) Then OnPropertyChanged(NameOf(RawTransferPolicyDescription))
            End Set
        End Property

        Private _selectedManufacturedTransferOption As CostingOptionItem
        Public Property SelectedManufacturedTransferOption As CostingOptionItem
            Get
                Return _selectedManufacturedTransferOption
            End Get
            Set(value As CostingOptionItem)
                If SetProperty(_selectedManufacturedTransferOption, value) Then OnPropertyChanged(NameOf(ManufacturedTransferPolicyDescription))
            End Set
        End Property

        Private _selectedWastageOption As CostingOptionItem
        Public Property SelectedWastageOption As CostingOptionItem
            Get
                Return _selectedWastageOption
            End Get
            Set(value As CostingOptionItem)
                If SetProperty(_selectedWastageOption, value) Then OnPropertyChanged(NameOf(WastagePolicyDescription))
            End Set
        End Property

        Private _selectedStockTakeOption As CostingOptionItem
        Public Property SelectedStockTakeOption As CostingOptionItem
            Get
                Return _selectedStockTakeOption
            End Get
            Set(value As CostingOptionItem)
                If SetProperty(_selectedStockTakeOption, value) Then OnPropertyChanged(NameOf(StockTakePolicyDescription))
            End Set
        End Property

        Private _selectedRecipeCalcOption As CostingOptionItem
        Public Property SelectedRecipeCalcOption As CostingOptionItem
            Get
                Return _selectedRecipeCalcOption
            End Get
            Set(value As CostingOptionItem)
                If SetProperty(_selectedRecipeCalcOption, value) Then OnPropertyChanged(NameOf(RecipePolicyDescription))
            End Set
        End Property

        Private _filterTransferProductsByWarehouseStock As Boolean = True
        Public Property FilterTransferProductsByWarehouseStock As Boolean
            Get
                Return _filterTransferProductsByWarehouseStock
            End Get
            Set(value As Boolean)
                SetProperty(_filterTransferProductsByWarehouseStock, value)
            End Set
        End Property

        Private _selectedManufacturedCostPriorityOption As CostingOptionItem
        Public Property SelectedManufacturedCostPriorityOption As CostingOptionItem
            Get
                Return _selectedManufacturedCostPriorityOption
            End Get
            Set(value As CostingOptionItem)
                If SetProperty(_selectedManufacturedCostPriorityOption, value) Then OnPropertyChanged(NameOf(ManufacturedCostPriorityDescription))
            End Set
        End Property

        Public ReadOnly Property ManufacturedCostPriorityDescription As String
            Get
                Return If(SelectedManufacturedCostPriorityOption IsNot Nothing, SelectedManufacturedCostPriorityOption.DescriptionAr, "")
            End Get
        End Property

        Public ReadOnly Property PurchasePolicyDescription As String
            Get
                Return If(SelectedPurchaseInvoiceOption IsNot Nothing, SelectedPurchaseInvoiceOption.DescriptionAr, "")
            End Get
        End Property

        Public ReadOnly Property RawTransferPolicyDescription As String
            Get
                Return If(SelectedRawTransferOption IsNot Nothing, SelectedRawTransferOption.DescriptionAr, "")
            End Get
        End Property

        Public ReadOnly Property ManufacturedTransferPolicyDescription As String
            Get
                Return If(SelectedManufacturedTransferOption IsNot Nothing, SelectedManufacturedTransferOption.DescriptionAr, "")
            End Get
        End Property

        Public ReadOnly Property WastagePolicyDescription As String
            Get
                Return If(SelectedWastageOption IsNot Nothing, SelectedWastageOption.DescriptionAr, "")
            End Get
        End Property

        Public ReadOnly Property StockTakePolicyDescription As String
            Get
                Return If(SelectedStockTakeOption IsNot Nothing, SelectedStockTakeOption.DescriptionAr, "")
            End Get
        End Property

        Public ReadOnly Property RecipePolicyDescription As String
            Get
                Return If(SelectedRecipeCalcOption IsNot Nothing, SelectedRecipeCalcOption.DescriptionAr, "")
            End Get
        End Property

        Private Sub InitializeOptions()
            AllPurchaseInvoiceOptions = New List(Of CostingOptionItem) From {
                New CostingOptionItem With {.Key = "LastPurchasePrice", .TitleAr = "آخر سعر شراء للوحدة", .DescriptionAr = "الأولوية الأولى إجبارية لعرض السعر النشط للمورد، وإن لم يوجد يعرض آخر سعر شراء مسجل في المستودع ثم متوسط التكلفة ثم سعر الشراء ببطاقة الصنف."},
                New CostingOptionItem With {.Key = "AvgCostPrice", .TitleAr = "سعر التكلفة المتوسط المرجح", .DescriptionAr = "الأولوية الأولى إجبارية لعرض السعر النشط للمورد، وإن لم يوجد يعرض متوسط التكلفة المرجح في المستودع ثم آخر سعر شراء ثم سعر الشراء ببطاقة الصنف."},
                New CostingOptionItem With {.Key = "ProductPurchasePrice", .TitleAr = "سعر الشراء الافتراضي في بطاقة الصنف", .DescriptionAr = "الأولوية الأولى إجبارية لعرض السعر النشط للمورد، وإن لم يوجد يعرض سعر الشراء المسجل في بطاقة الصنف."}
            }

            AllRawTransferOptions = New List(Of CostingOptionItem) From {
                New CostingOptionItem With {.Key = "LastPurchasePrice", .TitleAr = "آخر سعر شراء للوحدة", .DescriptionAr = "تحويل الأصناف العادية والأولية بآخر سعر شراء محدّث في المستودع المحوَّل منه (مع احتياطي متوسط التكلفة ثم سعر الشراء ببطاقة الصنف)."},
                New CostingOptionItem With {.Key = "AvgCostPrice", .TitleAr = "سعر التكلفة المتوسط المرجح", .DescriptionAr = "تحويل الأصناف العادية والأولية بسعر التكلفة المتوسط المرجح في المستودع المحوَّل منه (مع احتياطي آخر سعر شراء ثم سعر بطاقة الصنف)."}
            }

            AllManufacturedTransferOptions = New List(Of CostingOptionItem) From {
                New CostingOptionItem With {
                    .Key = "AvgCostThenCatalog",
                    .TitleAr = "متوسط التكلفة المحدّث من الوصفة (AvgCostPrice) ← ثم سعر بطاقة الصنف ← ثم 0",
                    .DescriptionAr = "الوضع التلقائي الافتراضي للتحويلات: يعتمد متوسط التكلفة المحدّث بتكلفة الوحدة من الوصفة شرط وجودها، ثم سعر التكلفة اليدوي ببطاقة الصنف (PurchasePrice)، ثم 0."
                },
                New CostingOptionItem With {
                    .Key = "CatalogThenAvgCost",
                    .TitleAr = "سعر بطاقة الصنف (PurchasePrice) ← ثم متوسط التكلفة المحدّث من الوصفة ← ثم 0",
                    .DescriptionAr = "يعطي الأولوية لسعر التكلفة اليدوي ببطاقة الصنف في التحويلات أولاً، ثم متوسط التكلفة المحدّث من الوصفة (AvgCostPrice)، ثم 0."
                }
            }

            AllCostBasisOptions = New List(Of CostingOptionItem) From {
                New CostingOptionItem With {.Key = "AvgCostPrice", .TitleAr = "سعر التكلفة المتوسط المرجح", .DescriptionAr = "الاعتماد المحاسبي القياسي على متوسط التكلفة المرجح المسجل للصنف في المستودع."},
                New CostingOptionItem With {.Key = "LastPurchasePrice", .TitleAr = "آخر سعر شراء للوحدة", .DescriptionAr = "الاعتماد على آخر سعر شراء محدّث للأصناف الأولية والعادية."}
            }

            AllManufacturedCostPriorityOptions = New List(Of CostingOptionItem) From {
                New CostingOptionItem With {
                    .Key = "AvgCostThenCatalog",
                    .TitleAr = "متوسط التكلفة المحدّث من الوصفة (AvgCostPrice) ← ثم سعر بطاقة الصنف ← ثم 0",
                    .DescriptionAr = "الوضع التلقائي الافتراضي للمبيعات: يعتمد متوسط التكلفة المحدّث بتكلفة الوحدة من الوصفة شرط وجودها، ثم سعر التكلفة اليدوي ببطاقة الصنف (PurchasePrice)، ثم 0."
                },
                New CostingOptionItem With {
                    .Key = "CatalogThenAvgCost",
                    .TitleAr = "سعر بطاقة الصنف (PurchasePrice) ← ثم متوسط التكلفة المحدّث من الوصفة ← ثم 0",
                    .DescriptionAr = "يعطي الأولوية لسعر التكلفة اليدوي ببطاقة الصنف في المبيعات (COGS) أولاً، ثم متوسط التكلفة المحدّث من الوصفة (AvgCostPrice)، ثم 0."
                }
            }

            ResetAllOptionFilters()
        End Sub

        Private Sub ResetAllOptionFilters()
            FilteredPurchaseInvoiceOptions = New ObservableCollection(Of CostingOptionItem)(AllPurchaseInvoiceOptions)
            FilteredRawTransferOptions = New ObservableCollection(Of CostingOptionItem)(AllRawTransferOptions)
            FilteredManufacturedTransferOptions = New ObservableCollection(Of CostingOptionItem)(AllManufacturedTransferOptions)
            FilteredWastageOptions = New ObservableCollection(Of CostingOptionItem)(AllCostBasisOptions)
            FilteredStockTakeOptions = New ObservableCollection(Of CostingOptionItem)(AllCostBasisOptions)
            FilteredRecipeCalcOptions = New ObservableCollection(Of CostingOptionItem)(AllCostBasisOptions)
            FilteredManufacturedCostPriorityOptions = New ObservableCollection(Of CostingOptionItem)(AllManufacturedCostPriorityOptions)
        End Sub

        Public Shared Function FilterOptions(source As IEnumerable(Of CostingOptionItem), searchText As String) As ObservableCollection(Of CostingOptionItem)
            If source Is Nothing Then Return New ObservableCollection(Of CostingOptionItem)()
            Dim txt = If(searchText, "").Trim()
            If String.IsNullOrEmpty(txt) Then Return New ObservableCollection(Of CostingOptionItem)(source)
            Return New ObservableCollection(Of CostingOptionItem)(
                source.Where(Function(o) o IsNot Nothing AndAlso
                                         ((Not String.IsNullOrEmpty(o.TitleAr) AndAlso o.TitleAr.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                                          (Not String.IsNullOrEmpty(o.Key) AndAlso o.Key.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0))))
        End Function
#End Region

#Region "Settings Loading, Readiness, Progress & Audit Results"
        Private _currentSettings As New InventoryCostingSettings()
        Public Property CurrentSettings As InventoryCostingSettings
            Get
                Return _currentSettings
            End Get
            Set(value As InventoryCostingSettings)
                SetProperty(_currentSettings, value)
                OnPropertyChanged(NameOf(LastUpdatedInfoText))
            End Set
        End Property

        Public ReadOnly Property LastUpdatedInfoText As String
            Get
                If CurrentSettings Is Nothing Then Return ""
                Dim statusAr = If(CurrentSettings.IsApproved, "✅ معتمد ومفعّل", "⚠️ بانتظار المراجعة والاعتماد")
                Return $"{statusAr}  |  آخر تحديث: {CurrentSettings.UpdatedAt:yyyy/MM/dd HH:mm} ({CurrentSettings.UpdatedBy})"
            End Get
        End Property

        Private _readinessReport As SetupReadinessReport
        Public Property ReadinessReport As SetupReadinessReport
            Get
                Return _readinessReport
            End Get
            Set(value As SetupReadinessReport)
                SetProperty(_readinessReport, value)
            End Set
        End Property

        Private _isProcessing As Boolean = False
        Public Property IsProcessing As Boolean
            Get
                Return _isProcessing
            End Get
            Set(value As Boolean)
                If SetProperty(_isProcessing, value) Then CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        Private _progressPercent As Integer = 0
        Public Property ProgressPercent As Integer
            Get
                Return _progressPercent
            End Get
            Set(value As Integer)
                If SetProperty(_progressPercent, value) Then OnPropertyChanged(NameOf(ProgressPercentText))
            End Set
        End Property

        Public ReadOnly Property ProgressPercentText As String
            Get
                Return $"{ProgressPercent}%"
            End Get
        End Property

        Private _currentOperationText As String = "جاهز للتعديل والاعتماد"
        Public Property CurrentOperationText As String
            Get
                Return _currentOperationText
            End Get
            Set(value As String)
                SetProperty(_currentOperationText, value)
            End Set
        End Property

        Private _showProgressOrReportPanel As Boolean = False
        Public Property ShowProgressOrReportPanel As Boolean
            Get
                Return _showProgressOrReportPanel
            End Get
            Set(value As Boolean)
                SetProperty(_showProgressOrReportPanel, value)
            End Set
        End Property

        Private _recalcSummary As New RecipeCostRecalcSummary()
        Public Property RecalcSummary As RecipeCostRecalcSummary
            Get
                Return _recalcSummary
            End Get
            Set(value As RecipeCostRecalcSummary)
                SetProperty(_recalcSummary, value)
                OnPropertyChanged(NameOf(RecalcSummaryLine))
            End Set
        End Property

        Public ReadOnly Property RecalcSummaryLine As String
            Get
                If RecalcSummary Is Nothing OrElse RecalcSummary.TotalEvaluatedRows = 0 Then
                    Return "لا توجد وصفات مسجلة حالياً أو لم يُنفّذ التحديث بعد."
                End If
                Dim modeAr = If(RecalcSummary.ModeUsed = "LastPurchasePrice", "آخر سعر شراء", "المتوسط المرجح")
                Return $"طريقة الحساب: {modeAr} | عدد الوصفات المتأثرة: {RecalcSummary.AffectedRecipesCount} (تغيّر سعر {RecalcSummary.ChangedRowsCount} سجل | ⬆️ {RecalcSummary.IncreasedCount} | ⬇️ {RecalcSummary.DecreasedCount} | ➖ {RecalcSummary.UnchangedCount})"
            End Get
        End Property

        Private _onlyChangedRows As Boolean = False
        Public Property OnlyChangedRows As Boolean
            Get
                Return _onlyChangedRows
            End Get
            Set(value As Boolean)
                If SetProperty(_onlyChangedRows, value) Then RefreshFilteredComparisonRows()
            End Set
        End Property

        Private _allComparisonItems As New List(Of RecipeCostComparisonItem)()
        Public Property ComparisonItems As New ObservableCollection(Of RecipeCostComparisonItem)()

        Private _showPriorityExplanation As Boolean = False
        Public Property ShowPriorityExplanation As Boolean
            Get
                Return _showPriorityExplanation
            End Get
            Set(value As Boolean)
                SetProperty(_showPriorityExplanation, value)
            End Set
        End Property

        Public Property PriorityExplanationItems As New ObservableCollection(Of CostingPriorityExplanationItem)()

        Private Shared Function GetPolicyDisplayLabel(policyKey As String) As String
            Select Case policyKey
                Case "LastPurchasePrice"
                    Return "آخر سعر شراء"
                Case "AvgCostPrice"
                    Return "متوسط التكلفة المرجح"
                Case "ProductPurchasePrice"
                    Return "سعر بطاقة الصنف"
                Case "RecipeCost"
                    Return "سعر الوصفة"
                Case "AvgCostThenCatalog"
                    Return "تكلفة الوصفة ← بطاقة الصنف"
                Case "CatalogThenAvgCost"
                    Return "بطاقة الصنف ← تكلفة الوصفة"
                Case Else
                    Return "السياسة الافتراضية"
            End Select
        End Function

        Private Sub BuildPriorityExplanationItems()
            Dim s = If(CurrentSettings, New InventoryCostingSettings())
            PriorityExplanationItems.Clear()

            Dim purchaseChain As String
            Select Case s.PurchaseInvoicePriceMode
                Case "AvgCostPrice"
                    purchaseChain = "1) عرض السعر النشط للمورد (إجباري أولاً) ← 2) متوسط التكلفة المرجح بالمستودع ← 3) آخر سعر شراء مسجل ← 4) سعر الشراء ببطاقة الصنف ← 5) 0 تلقائياً عند عدم وجود سعر"
                Case "ProductPurchasePrice"
                    purchaseChain = "1) عرض السعر النشط للمورد (إجباري أولاً) ← 2) سعر الشراء ببطاقة الصنف ← 3) 0 تلقائياً عند عدم وجود سعر"
                Case Else
                    purchaseChain = "1) عرض السعر النشط للمورد (إجباري أولاً) ← 2) آخر سعر شراء مسجل بالمستودع ← 3) متوسط التكلفة المرجح ← 4) سعر الشراء ببطاقة الصنف ← 5) 0 تلقائياً عند عدم وجود سعر"
            End Select

            Dim rawTransferChain As String = If(s.TransferRawNormalCostMode = "AvgCostPrice",
                "1) متوسط التكلفة المرجح بالمستودع المحوَّل منه ثم باقي المستودعات ← 2) آخر سعر شراء مسجل ← 3) سعر الشراء ببطاقة الصنف ← 4) 0 تلقائياً",
                "1) آخر سعر شراء بالمستودع المحوَّل منه ثم أحدث فاتورة شراء مرحّلة ← 2) متوسط التكلفة المرجح ← 3) سعر الشراء ببطاقة الصنف ← 4) 0 تلقائياً")

            Dim mfgTransferChain As String = If(s.TransferManufacturedCostMode = "CatalogThenAvgCost",
                "1) سعر بطاقة الصنف (PurchasePrice) ← 2) متوسط التكلفة المحدّث من الوصفة (AvgCostPrice) ← 3) 0 تلقائياً",
                "1) متوسط التكلفة المحدّث بتكلفة الوحدة من الوصفة (ProductStock.AvgCostPrice بشرط وجود وصفة) ← 2) سعر بطاقة الصنف (PurchasePrice) ← 3) 0 تلقائياً")

            Dim recipeCalcChain As String = If(s.RecipeCostCalculationMode = "LastPurchasePrice",
                "للمكونات العادية والأولية: 1) آخر سعر شراء ← 2) متوسط التكلفة ← 3) سعر بطاقة الصنف ← 4) 0 تلقائياً | للمكوّن الوسيط: متوسط تكلفته المحسوب من وصفته ← ثم تحديث تكلفة الوصفة ومتوسط تكلفة الصنف المصنّع تلقائياً",
                "للمكونات العادية والأولية: 1) متوسط التكلفة المرجح ← 2) آخر سعر شراء ← 3) سعر بطاقة الصنف ← 4) 0 تلقائياً | للمكوّن الوسيط: متوسط تكلفته المحسوب من وصفته ← ثم تحديث تكلفة الوصفة ومتوسط تكلفة الصنف المصنّع تلقائياً")

            Dim wastageChain As String = If(s.WastageCostMode = "LastPurchasePrice",
                "للأصناف العادية والأولية: 1) آخر سعر شراء ← 2) متوسط التكلفة ← 3) سعر بطاقة الصنف ← 4) 0 تلقائياً | للمصنّعات: متوسط التكلفة (سعر الوصفة) ← الوصفة ← بطاقة الصنف ← 0 تلقائياً",
                "للأصناف العادية والأولية: 1) متوسط التكلفة المرجح ← 2) آخر سعر شراء ← 3) سعر بطاقة الصنف ← 4) 0 تلقائياً | للمصنّعات: متوسط التكلفة (سعر الوصفة) ← الوصفة ← بطاقة الصنف ← 0 تلقائياً")

            Dim stockTakeChain As String = If(s.StockTakeCostMode = "LastPurchasePrice",
                "للأصناف العادية والأولية: 1) آخر سعر شراء ← 2) متوسط التكلفة ← 3) سعر بطاقة الصنف ← 4) 0 تلقائياً | للمصنّعات: متوسط التكلفة (سعر الوصفة) ← الوصفة ← بطاقة الصنف ← 0 تلقائياً",
                "للأصناف العادية والأولية: 1) متوسط التكلفة المرجح ← 2) آخر سعر شراء ← 3) سعر بطاقة الصنف ← 4) 0 تلقائياً | للمصنّعات: متوسط التكلفة (سعر الوصفة) ← الوصفة ← بطاقة الصنف ← 0 تلقائياً")

            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {.ModuleIcon = "🛒", .ModuleTitle = "فواتير المشتريات (العادية والأولية)", .ActivePolicyTitle = GetPolicyDisplayLabel(s.PurchaseInvoicePriceMode), .PriorityChainText = purchaseChain, .ImportantNote = "عرض السعر النشط للمورد له الأولوية المطلقة دائماً، وعند غياب أي سعر يتم الاعتماد على 0 تلقائياً لتفادي أي خطأ."})
            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {.ModuleIcon = "🔄", .ModuleTitle = "التحويلات المخزنية — العادية والأولية", .ActivePolicyTitle = GetPolicyDisplayLabel(s.TransferRawNormalCostMode), .PriorityChainText = rawTransferChain, .ImportantNote = ""})
            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {.ModuleIcon = "🏭", .ModuleTitle = "التحويلات المخزنية — المصنّعة النهائية والوسيطة", .ActivePolicyTitle = GetPolicyDisplayLabel(s.TransferManufacturedCostMode), .PriorityChainText = mfgTransferChain, .ImportantNote = "معلومة مهمة: في نظام الوصفات، تتحدّث تكلفة المخزون للأصناف المصنّعة تلقائياً بسعر الوصفة لوحدة الصنف، وهي نفسها التكلفة المعتمدة في التحويلات وتكلفة المبيعات."})
            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {.ModuleIcon = "📜", .ModuleTitle = "احتساب تكلفة الوصفات (النهائية والوسيطة)", .ActivePolicyTitle = GetPolicyDisplayLabel(s.RecipeCostCalculationMode), .PriorityChainText = recipeCalcChain, .ImportantNote = "عند إدخال أو صيانة سعر أي مكوّن لاحقاً (في بطاقة الصنف أو فاتورة المشتريات)، تتحدّث تفاصيل الوصفة وإجمالي تكلفتها وتكلفة الصنف المصنّع في المخزون تلقائياً."})
            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {.ModuleIcon = "🗑️", .ModuleTitle = "الهوالك والتوالف", .ActivePolicyTitle = GetPolicyDisplayLabel(s.WastageCostMode), .PriorityChainText = wastageChain, .ImportantNote = ""})
            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {.ModuleIcon = "📝", .ModuleTitle = "الجرد الآلي للمخزون", .ActivePolicyTitle = GetPolicyDisplayLabel(s.StockTakeCostMode), .PriorityChainText = stockTakeChain, .ImportantNote = ""})
            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {
                .ModuleIcon = "📦",
                .ModuleTitle = "أداة عرض الأصناف — التحويلات المخزنية",
                .ActivePolicyTitle = If(s.FilterTransferProductsByWarehouseStock, "مفعّل (رصيد المخزن + مصنّعات الوصفة)", "غير مفعّل (عرض كافة الأصناف)"),
                .PriorityChainText = If(s.FilterTransferProductsByWarehouseStock,
                    "تُعرض الأصناف المتوفرة (> 0) في المخزن المصدر مضافاً إليها المنتجات المصنّعة التي مخزن وصفتها المعتمد هو نفس المخزن المصدر حتى لو كان رصيد المنتج الجاهز = 0.",
                    "تُعرض كافة الأصناف النشطة في النظام بالوضع العادي دون التقييد برصيد المخزن المحوَّل منه."),
                .ImportantNote = ""
            })
            PriorityExplanationItems.Add(New CostingPriorityExplanationItem With {
                .ModuleIcon = "💰",
                .ModuleTitle = "تكلفة المنتجات المصنّعة — المبيعات (COGS وتكلفة البند)",
                .ActivePolicyTitle = GetPolicyDisplayLabel(s.ManufacturedCostPriorityMode),
                .PriorityChainText = If(s.ManufacturedCostPriorityMode = "CatalogThenAvgCost",
                    "1) السعر اليدوي في بطاقة الصنف (PurchasePrice) ← 2) متوسط التكلفة المحدّث من الوصفة (ProductStock.AvgCostPrice) ← 3) 0 تلقائياً",
                    "1) متوسط التكلفة المحدّث بتكلفة الوحدة من الوصفة (ProductStock.AvgCostPrice بشرط وجود وصفة) ← 2) السعر اليدوي ببطاقة الصنف (PurchasePrice) ← 3) 0 تلقائياً"),
                .ImportantNote = "سياسة مستقلة خاصة بالمبيعات فقط ولا تتعارض مع اختيار التحويلات."
            })
        End Sub

        Private Sub RefreshFilteredComparisonRows()
            ComparisonItems.Clear()
            Dim src = If(OnlyChangedRows, _allComparisonItems.Where(Function(x) x.HasChanged), _allComparisonItems)
            For Each item In src
                ComparisonItems.Add(item)
            Next
        End Sub

        Public Event PoliciesSynced As Action

        Public Sub LoadSettings()
            Try
                CurrentSettings = _inventoryService.GetInventoryCostingSettings()
                SelectedPurchaseInvoiceOption = FindOption(AllPurchaseInvoiceOptions, CurrentSettings.PurchaseInvoicePriceMode)
                SelectedRawTransferOption = FindOption(AllRawTransferOptions, CurrentSettings.TransferRawNormalCostMode)
                Dim rawMfgTransferKey = If(CurrentSettings IsNot Nothing AndAlso CurrentSettings.TransferManufacturedCostMode = "CatalogThenAvgCost", "CatalogThenAvgCost", "AvgCostThenCatalog")
                SelectedManufacturedTransferOption = FindOption(AllManufacturedTransferOptions, rawMfgTransferKey)
                SelectedWastageOption = FindOption(AllCostBasisOptions, CurrentSettings.WastageCostMode)
                SelectedStockTakeOption = FindOption(AllCostBasisOptions, CurrentSettings.StockTakeCostMode)
                SelectedRecipeCalcOption = FindOption(AllCostBasisOptions, CurrentSettings.RecipeCostCalculationMode)
                FilterTransferProductsByWarehouseStock = If(CurrentSettings IsNot Nothing, CurrentSettings.FilterTransferProductsByWarehouseStock, True)
                Dim rawMfgSalesKey = If(CurrentSettings IsNot Nothing AndAlso CurrentSettings.ManufacturedCostPriorityMode = "CatalogThenAvgCost", "CatalogThenAvgCost", "AvgCostThenCatalog")
                SelectedManufacturedCostPriorityOption = FindOption(AllManufacturedCostPriorityOptions, rawMfgSalesKey)

                EvaluateReadiness()
                BuildPriorityExplanationItems()
                RaiseEvent PoliciesSynced()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.InventoryCosting.LoadError, NameOf(InventoryCostingSettingsViewModel))
            End Try
        End Sub

        Private Shared Function FindOption(list As IEnumerable(Of CostingOptionItem), key As String) As CostingOptionItem
            If list Is Nothing Then Return Nothing
            Return If(list.FirstOrDefault(Function(x) String.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase)), list.FirstOrDefault())
        End Function

        Public Sub EvaluateReadiness()
            Dim s = CurrentSettings
            Dim purchaseValid = s IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(s.PurchaseInvoicePriceMode)
            Dim transferValid = s IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(s.TransferRawNormalCostMode) AndAlso Not String.IsNullOrWhiteSpace(s.TransferManufacturedCostMode)
            Dim opsValid = s IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(s.WastageCostMode) AndAlso Not String.IsNullOrWhiteSpace(s.StockTakeCostMode)
            Dim recipeValid = s IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(s.RecipeCostCalculationMode)
            Dim approved = SetupReadinessEvaluator.IsInventoryCostingApproved(s)

            Dim items As New List(Of SetupReadinessItem) From {
                New SetupReadinessItem With {.Key = "PurchasePolicy", .Title = "سياسة تسعير فاتورة المشتريات (أولوية عرض السعر)", .Hint = "تحديد السعر المعروض افتراضياً عند غياب عرض أسعار المورد.", .Weight = 20, .IsCompleted = purchaseValid, .CanNavigate = False},
                New SetupReadinessItem With {.Key = "TransferPolicy", .Title = "سياسة تسعير التحويلات المخزنية", .Hint = "تحديد أساس تكلفة الأصناف العادية والأولية والمصنّعة.", .Weight = 25, .IsCompleted = transferValid, .CanNavigate = False},
                New SetupReadinessItem With {.Key = "WastageStockTakePolicy", .Title = "سياسة الهوالك وجرد المخزون", .Hint = "تحديد التسعير بالمتوسط المرجح أو آخر سعر شراء.", .Weight = 20, .IsCompleted = opsValid, .CanNavigate = False},
                New SetupReadinessItem With {.Key = "RecipePolicy", .Title = "سياسة احتساب تكلفة الوصفات", .Hint = "تحديد احتساب المكونات بالمتوسط المرجح أم آخر سعر شراء.", .Weight = 15, .IsCompleted = recipeValid, .CanNavigate = False},
                New SetupReadinessItem With {.Key = "CostingApproval", .Title = "مراجعة واعتماد إعدادات تسعير المخزون", .Hint = "الإعدادات محملة بالقيم التلقائية — راجع السياسات ثم اضغط «حفظ واعتماد وتحديث الوصفات».", .Weight = 20, .IsCompleted = approved, .CanNavigate = False}
            }

            ReadinessReport = SetupReadinessEvaluator.Evaluate(
                items,
                "إعدادات تسعير وتكلفة المخزون مكتملة ومعتمدة",
                "سياسات تسعير المخزون تحتاج إلى مراجعة واعتماد",
                "إعدادات تكلفة المخزون غير مكتملة",
                "تعمل الإعدادات الافتراضية تلقائياً حتى تقوم بمراجعتها والضغط على حفظ واعتماد.")
        End Sub

        Private Async Sub ExecuteSaveAndRecalculate(obj As Object)
            If IsProcessing Then Return
            If Not CanEditSettings Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.InventoryCosting.NoPermission, Errors.SystemMessages.Common.InsufficientPermissionsTitle, NameOf(InventoryCostingSettingsViewModel))
                Return
            End If

            IsProcessing = True
            ShowProgressOrReportPanel = True
            ProgressPercent = 10
            CurrentOperationText = "الخطوة 1/4: التحقق من سياسات التسعير وصلاحيات المستخدم..."

            Try
                Dim updated As New InventoryCostingSettings With {
                    .PurchaseInvoicePriceMode = If(SelectedPurchaseInvoiceOption?.Key, "LastPurchasePrice"),
                    .TransferRawNormalCostMode = If(SelectedRawTransferOption?.Key, "LastPurchasePrice"),
                    .TransferManufacturedCostMode = If(SelectedManufacturedTransferOption?.Key, "AvgCostThenCatalog"),
                    .WastageCostMode = If(SelectedWastageOption?.Key, "AvgCostPrice"),
                    .StockTakeCostMode = If(SelectedStockTakeOption?.Key, "AvgCostPrice"),
                    .RecipeCostCalculationMode = If(SelectedRecipeCalcOption?.Key, "AvgCostPrice"),
                    .FilterTransferProductsByWarehouseStock = FilterTransferProductsByWarehouseStock,
                    .ManufacturedCostPriorityMode = If(SelectedManufacturedCostPriorityOption?.Key, "AvgCostThenCatalog")
                }
                Dim actor = If(Services.Session.CurrentUser IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(Services.Session.CurrentUser.Username),
                               Services.Session.CurrentUser.Username,
                               Environment.MachineName)

                ProgressPercent = 35
                CurrentOperationText = "الخطوة 2/4: حفظ واعتماد سياسات التسعير وإعدادات التكلفة..."
                Await Task.Run(Sub() _inventoryService.SaveInventoryCostingSettings(updated, actor))

                ProgressPercent = 65
                CurrentOperationText = "الخطوة 3/4: إعادة احتساب تكاليف الوصفات ومقارنة الأسعار قبل التحديث وبعده..."
                Dim recalcResult = Await Task.Run(Function() _inventoryService.RecalculateRecipesWithPreview())

                ProgressPercent = 90
                CurrentOperationText = "الخطوة 4/4: تحديث لوحة المقارنة ونظام فحص الجاهزية..."

                _allComparisonItems = If(recalcResult?.Items, New List(Of RecipeCostComparisonItem)())
                RecalcSummary = If(recalcResult?.Summary, New RecipeCostRecalcSummary())
                RefreshFilteredComparisonRows()

                LoadSettings()
                ShowPriorityExplanation = True
                SetupReadinessHub.NotifySettingsChanged("InventoryCosting")

                ProgressPercent = 100
                CurrentOperationText = $"اكتمل التحديث بنجاح ({RecalcSummary.AffectedRecipesCount} وصفة — {RecalcSummary.ChangedRowsCount} سجل متغيّر)."
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.InventoryCosting.SaveSuccess)
            Catch ex As Exception
                ProgressPercent = 0
                CurrentOperationText = "تعذر إكمال التحديث — تم التراجع عن أي تغييرات غير مكتملة."
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.InventoryCosting.SaveError, NameOf(InventoryCostingSettingsViewModel))
            Finally
                IsProcessing = False
            End Try
        End Sub
#End Region
    End Class
End Namespace
