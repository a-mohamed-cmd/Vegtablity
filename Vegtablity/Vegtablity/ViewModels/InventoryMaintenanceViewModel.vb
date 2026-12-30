Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Linq
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace ViewModels
    Public Class MaintenanceFilterOption
        Public Property Code As Integer
        Public Property Key As String
        Public Property DisplayText As String
    End Class

    Public Class InventoryMaintenanceViewModel
        Inherits BaseViewModel

        Private ReadOnly _service As InventoryMaintenanceService
        Private ReadOnly _settingsService As SettingsService
        Private _allRecipeTargets As New List(Of MaintenanceProductOption)()
        Private _allIngredientOptions As New List(Of MaintenanceProductOption)()
        Private _allWarehouses As New List(Of Warehouse)()
        Private _allUnassigned As New List(Of UnassignedIngredientItem)()
        Private _allNegativeStock As New List(Of NegativeStockRecipeItem)()
        Private _allSwapPreviewRows As New List(Of IngredientSwapPreviewItem)()
        Private _allIntegrityIssues As New List(Of RecipeIntegrityIssueItem)()
        Private _allAuditLogs As New List(Of MaintenanceAuditLogEntry)()

        Public Event SyncDropdownsRequested As EventHandler
        Public Event SyncOldSwapDropdownRequested As EventHandler
        Public Event SyncStockTransferDropdownRequested As EventHandler
        Public Event OpenProductCardRequested As EventHandler(Of (ProductID As Integer, ProductName As String, Barcode As String))
        Public Event NavigateToRecipeForProductRequested As EventHandler(Of (ProductID As Integer, ProductName As String))
        Public Event ExportGridRequested As EventHandler(Of (TableKey As String, Format As String, Title As String))

        Public Sub New()
            _service = New InventoryMaintenanceService()
            _settingsService = New SettingsService()
            LoadPermissions("MaintenanceCenter")
            RefreshProductionModeStatus()

            Warehouses = New ObservableCollection(Of Warehouse)()
            ProductTypeFilters = New ObservableCollection(Of MaintenanceFilterOption) From {
                New MaintenanceFilterOption With {.Code = -1, .DisplayText = "الكل (خام + عادي)"},
                New MaintenanceFilterOption With {.Code = 0, .DisplayText = "المواد الخام فقط"},
                New MaintenanceFilterOption With {.Code = 1, .DisplayText = "الأصناف العادية فقط"}
            }
            FilteredProductTypeFilters = New ObservableCollection(Of MaintenanceFilterOption)(ProductTypeFilters)

            IssueFilterOptions = New ObservableCollection(Of MaintenanceFilterOption) From {
                New MaintenanceFilterOption With {.Key = "ALL", .DisplayText = "كافة المخالفات والثغرات"},
                New MaintenanceFilterOption With {.Key = "MISSING_RECIPE", .DisplayText = "منتجات مصنعة/وسيطة بدون وصفة"},
                New MaintenanceFilterOption With {.Key = "INACTIVE_INGREDIENT", .DisplayText = "مكونات موقوفة داخل وصفات"},
                New MaintenanceFilterOption With {.Key = "CIRCULAR_DEPENDENCY", .DisplayText = "اعتماد دائري في الوصفات"},
                New MaintenanceFilterOption With {.Key = "ZERO_QTY_OR_COST", .DisplayText = "كمية أو تكلفة صفرية"},
                New MaintenanceFilterOption With {.Key = "COST_DRIFT", .DisplayText = "تباين تكلفة الوصفات"}
            }
            FilteredIssueFilterOptions = New ObservableCollection(Of MaintenanceFilterOption)(IssueFilterOptions)

            AuditActionFilterOptions = New ObservableCollection(Of MaintenanceFilterOption) From {
                New MaintenanceFilterOption With {.Key = "ALL", .DisplayText = "جميع عمليات الصيانة والوصفات"},
                New MaintenanceFilterOption With {.Key = "RecipeSwap", .DisplayText = "استبدال من الوصفات"},
                New MaintenanceFilterOption With {.Key = "SwapIngredient", .DisplayText = "استبدال مكوّن (الصيانة)"},
                New MaintenanceFilterOption With {.Key = "SwapStockTake", .DisplayText = "تسوية جرد مع الاستبدال"},
                New MaintenanceFilterOption With {.Key = "StockTakeTransferOnly", .DisplayText = "تحويل رصيد سالب بجرد"},
                New MaintenanceFilterOption With {.Key = "RecipeEdit", .DisplayText = "تعديل وصفة"},
                New MaintenanceFilterOption With {.Key = "RecipeCreate", .DisplayText = "إنشاء وصفة"},
                New MaintenanceFilterOption With {.Key = "RecipeDelete", .DisplayText = "حذف وصفة"},
                New MaintenanceFilterOption With {.Key = "AppendToRecipe", .DisplayText = "إلحاق بوصفة"},
                New MaintenanceFilterOption With {.Key = "ExcludeAudit", .DisplayText = "استبعاد من الرقابة"},
                New MaintenanceFilterOption With {.Key = "IncludeAudit", .DisplayText = "إعادة للرقابة"}
            }
            FilteredAuditActionFilterOptions = New ObservableCollection(Of MaintenanceFilterOption)(AuditActionFilterOptions)

            UnassignedItems = New ObservableCollection(Of UnassignedIngredientItem)()
            FilteredRecipeTargets = New ObservableCollection(Of MaintenanceProductOption)()
            NegativeStockItems = New ObservableCollection(Of NegativeStockRecipeItem)()
            FilteredOldIngredients = New ObservableCollection(Of MaintenanceProductOption)()
            FilteredReplacementIngredients = New ObservableCollection(Of MaintenanceProductOption)()
            SwapPreviewRows = New ObservableCollection(Of IngredientSwapPreviewItem)()
            IntegrityIssues = New ObservableCollection(Of RecipeIntegrityIssueItem)()
            AuditLogs = New ObservableCollection(Of MaintenanceAuditLogEntry)()

            SelectedProductTypeFilter = ProductTypeFilters.First()
            SelectedIssueFilter = IssueFilterOptions.First()
            _selectedAuditActionFilter = AuditActionFilterOptions.First()
            OnPropertyChanged(NameOf(SelectedAuditActionFilter))

            RefreshAllCommand = New RelayCommand(Sub(o) LoadAllData())
            RefreshUnassignedCommand = New RelayCommand(Sub(o) LoadUnassignedItems())
            ClearUnassignedSearchCommand = New RelayCommand(Sub(o) UnassignedSearchText = String.Empty, Function(o) HasUnassignedSearch)
            ToggleSelectAllUnassignedCommand = New RelayCommand(Sub(o) ToggleSelectAllUnassigned())
            AppendToRecipeCommand = New RelayCommand(Sub(o) ExecuteAppendToRecipe(), Function(o) CanAppendSelectedVisible)
            ExcludeFromAuditCommand = New RelayCommand(Sub(o) ExecuteSetExclude(True), Function(o) CanExcludeSelectedVisible)
            IncludeInAuditCommand = New RelayCommand(Sub(o) ExecuteSetExclude(False), Function(o) CanIncludeSelectedVisible)

            RefreshNegativeStockCommand = New RelayCommand(Sub(o) LoadNegativeStock())
            ClearNegativeSearchCommand = New RelayCommand(Sub(o) NegativeSearchText = String.Empty, Function(o) HasNegativeSearch)
            ClearSwapPreviewSearchCommand = New RelayCommand(Sub(o) SwapPreviewSearchText = String.Empty, Function(o) HasSwapPreviewSearch)
            OpenFreeSwapCommand = New RelayCommand(Sub(o) OpenFreeSwapModal(), Function(o) CanEditPerm)
            SelectNegativeForSwapCommand = New RelayCommand(Sub(o) PickNegativeItemForSwap(TryCast(o, NegativeStockRecipeItem)))
            CloseSwapModalCommand = New RelayCommand(Sub(o) IsSwapModalOpen = False)
            PreviewSwapCommand = New RelayCommand(Sub(o) ExecutePreviewSwap(), Function(o) CanPreviewSwapVisible)
            ExecuteSwapCommand = New RelayCommand(Sub(o) ExecuteBulkSwap(), Function(o) CanExecuteSwapVisible)
            OpenNegativeProductCardCommand = New RelayCommand(Sub(o) ExecuteOpenNegativeProductCard(TryCast(o, NegativeStockRecipeItem)))
            OpenStockTransferModalCommand = New RelayCommand(Sub(o) ExecuteOpenStockTransferModal(TryCast(o, NegativeStockRecipeItem)))
            CloseStockTransferModalCommand = New RelayCommand(Sub(o) IsStockTransferModalOpen = False)
            ExecuteStockTransferOnlyCommand = New RelayCommand(Sub(o) ExecuteStockTransferOnly(), Function(o) CanExecuteStockTransferOnlyVisible)

            RefreshIntegrityCommand = New RelayCommand(Sub(o) LoadIntegrityAndLog())
            ClearIntegritySearchCommand = New RelayCommand(Sub(o) IntegritySearchText = String.Empty, Function(o) HasIntegritySearch)
            RecalculateAllRecipesCommand = New RelayCommand(Sub(o) ExecuteRecalculateAllRecipes(), Function(o) CanRecalculateRecipesVisible)
            OpenIssueInRecipeCommand = New RelayCommand(Sub(o) ExecuteOpenIssueInRecipe(TryCast(o, RecipeIntegrityIssueItem)))
            OpenAuditGuideCommand = New RelayCommand(Sub(o) IsAuditGuideOpen = True)
            CloseAuditGuideCommand = New RelayCommand(Sub(o) IsAuditGuideOpen = False)
            ViewAuditDetailsCommand = New RelayCommand(Sub(o) ExecuteViewAuditDetails(TryCast(o, MaintenanceAuditLogEntry)))
            RefreshAuditLogCommand = New RelayCommand(Sub(o) LoadAuditLogOnly())
            ClearAuditSearchCommand = New RelayCommand(Sub(o) AuditSearchText = String.Empty, Function(o) HasAuditSearch)
            ExportTableCommand = New RelayCommand(Sub(o) ExecuteExportTable(TryCast(o, String)), Function(o) CanExecuteExportTable(TryCast(o, String)))

            If IsProductionModeEnabled Then
                LoadAllData()
            End If
        End Sub

#Region "Permissions & Tab State"
        Private _isProductionModeEnabled As Boolean = True
        Public Property IsProductionModeEnabled As Boolean
            Get
                Return _isProductionModeEnabled
            End Get
            Set(value As Boolean)
                If SetProperty(_isProductionModeEnabled, value) Then
                    OnPropertyChanged(NameOf(IsProductionModeDisabled))
                    OnPropertyChanged(NameOf(CanRecalculateRecipesVisible))
                End If
            End Set
        End Property

        Public ReadOnly Property IsProductionModeDisabled As Boolean
            Get
                Return Not IsProductionModeEnabled
            End Get
        End Property

        Private Sub RefreshProductionModeStatus()
            Try
                Dim info = _settingsService.GetCompanyInfo()
                IsProductionModeEnabled = (info IsNot Nothing AndAlso info.ProductionMode)
            Catch
                IsProductionModeEnabled = False
            End Try
        End Sub

        Private ReadOnly Property CanAddPerm As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit
            End Get
        End Property

        Private ReadOnly Property CanEditPerm As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit
            End Get
        End Property

        Private ReadOnly Property CanExportPerm As Boolean
            Get
                Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint
            End Get
        End Property

        Public ReadOnly Property CanExportUnassignedVisible As Boolean
            Get
                Return CanExportPerm AndAlso UnassignedItems IsNot Nothing AndAlso UnassignedItems.Count > 0
            End Get
        End Property

        Public ReadOnly Property CanExportNegativeVisible As Boolean
            Get
                Return CanExportPerm AndAlso NegativeStockItems IsNot Nothing AndAlso NegativeStockItems.Count > 0
            End Get
        End Property

        Public ReadOnly Property CanExportSwapPreviewVisible As Boolean
            Get
                Return CanExportPerm AndAlso SwapPreviewRows IsNot Nothing AndAlso SwapPreviewRows.Count > 0
            End Get
        End Property

        Public ReadOnly Property CanExportIntegrityVisible As Boolean
            Get
                Return CanExportPerm AndAlso IntegrityIssues IsNot Nothing AndAlso IntegrityIssues.Count > 0
            End Get
        End Property

        Public ReadOnly Property CanExportAuditVisible As Boolean
            Get
                Return CanExportPerm AndAlso AuditLogs IsNot Nothing AndAlso AuditLogs.Count > 0
            End Get
        End Property

        Private _selectedTabIndex As Integer
        Public Property SelectedTabIndex As Integer
            Get
                Return _selectedTabIndex
            End Get
            Set(value As Integer)
                SetProperty(_selectedTabIndex, value)
            End Set
        End Property

        Private _isBusy As Boolean
        Public Property IsBusy As Boolean
            Get
                Return _isBusy
            End Get
            Set(value As Boolean)
                SetProperty(_isBusy, value)
            End Set
        End Property

        Public Property UnassignedCount As Integer
            Get
                Return _unassignedCount
            End Get
            Set(value As Integer)
                SetProperty(_unassignedCount, value)
            End Set
        End Property
        Private _unassignedCount As Integer

        Public Property NegativeStockCount As Integer
            Get
                Return _negativeStockCount
            End Get
            Set(value As Integer)
                SetProperty(_negativeStockCount, value)
            End Set
        End Property
        Private _negativeStockCount As Integer

        Public Property IntegrityIssuesCount As Integer
            Get
                Return _integrityIssuesCount
            End Get
            Set(value As Integer)
                SetProperty(_integrityIssuesCount, value)
            End Set
        End Property
        Private _integrityIssuesCount As Integer

        Public Property AuditLogCount As Integer
            Get
                Return _auditLogCount
            End Get
            Set(value As Integer)
                SetProperty(_auditLogCount, value)
            End Set
        End Property
        Private _auditLogCount As Integer
#End Region

#Region "Shared Filters & Options"
        Public Property Warehouses As ObservableCollection(Of Warehouse)
        Public Property FilteredWarehouses As New ObservableCollection(Of Warehouse)()

        Private _selectedWarehouse As Warehouse
        Public Property SelectedWarehouse As Warehouse
            Get
                Return _selectedWarehouse
            End Get
            Set(value As Warehouse)
                If SetProperty(_selectedWarehouse, value) Then
                    LoadUnassignedItems()
                    LoadNegativeStock()
                End If
            End Set
        End Property

        Public Property ProductTypeFilters As ObservableCollection(Of MaintenanceFilterOption)
        Public Property FilteredProductTypeFilters As ObservableCollection(Of MaintenanceFilterOption)

        Private _selectedProductTypeFilter As MaintenanceFilterOption
        Public Property SelectedProductTypeFilter As MaintenanceFilterOption
            Get
                Return _selectedProductTypeFilter
            End Get
            Set(value As MaintenanceFilterOption)
                If SetProperty(_selectedProductTypeFilter, value) Then
                    LoadUnassignedItems()
                End If
            End Set
        End Property
#End Region

#Region "Tab 1: Unassigned Items"
        Public Property UnassignedItems As ObservableCollection(Of UnassignedIngredientItem)
        Public Property FilteredRecipeTargets As ObservableCollection(Of MaintenanceProductOption)

        Private _includeExcludedItems As Boolean
        Public Property IncludeExcludedItems As Boolean
            Get
                Return _includeExcludedItems
            End Get
            Set(value As Boolean)
                If SetProperty(_includeExcludedItems, value) Then
                    LoadUnassignedItems()
                End If
            End Set
        End Property

        Private _onlyWithStockItems As Boolean = True
        Public Property OnlyWithStockItems As Boolean
            Get
                Return _onlyWithStockItems
            End Get
            Set(value As Boolean)
                If SetProperty(_onlyWithStockItems, value) Then
                    LoadUnassignedItems()
                End If
            End Set
        End Property

        Private _unassignedSearchText As String = String.Empty
        Public Property UnassignedSearchText As String
            Get
                Return _unassignedSearchText
            End Get
            Set(value As String)
                If SetProperty(_unassignedSearchText, value) Then
                    OnPropertyChanged(NameOf(HasUnassignedSearch))
                    ApplyUnassignedClientFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasUnassignedSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(UnassignedSearchText)
            End Get
        End Property

        Public Property ClearUnassignedSearchCommand As ICommand
        Public Property ClearNegativeSearchCommand As ICommand
        Public Property ClearSwapPreviewSearchCommand As ICommand
        Public Property ClearIntegritySearchCommand As ICommand

        Private _selectedTargetRecipe As MaintenanceProductOption
        Public Property SelectedTargetRecipe As MaintenanceProductOption
            Get
                Return _selectedTargetRecipe
            End Get
            Set(value As MaintenanceProductOption)
                If SetProperty(_selectedTargetRecipe, value) Then
                    NotifyTab1ActionStates()
                End If
            End Set
        End Property

        Public ReadOnly Property SelectedUnassignedCount As Integer
            Get
                Return UnassignedItems.Where(Function(i) i.IsSelected).Count()
            End Get
        End Property

        Public ReadOnly Property HasAnyUnassignedItems As Boolean
            Get
                Return UnassignedItems.Count > 0
            End Get
        End Property

        Public ReadOnly Property CanAppendSelectedVisible As Boolean
            Get
                Return CanAddPerm AndAlso
                       SelectedTargetRecipe IsNot Nothing AndAlso
                       SelectedTargetRecipe.ProductID > 0 AndAlso
                       UnassignedItems.Any(Function(i) i.IsSelected AndAlso i.QtyToAssign > 0D)
            End Get
        End Property

        Public ReadOnly Property CanExcludeSelectedVisible As Boolean
            Get
                Return CanEditPerm AndAlso
                       UnassignedItems.Any(Function(i) i.IsSelected AndAlso Not i.ExcludeFromRecipeAudit)
            End Get
        End Property

        Public ReadOnly Property CanIncludeSelectedVisible As Boolean
            Get
                Return CanEditPerm AndAlso
                       UnassignedItems.Any(Function(i) i.IsSelected AndAlso i.ExcludeFromRecipeAudit)
            End Get
        End Property
#End Region

#Region "Tab 2: Negative Stock & Smart Bulk Swap"
        Public Property NegativeStockItems As ObservableCollection(Of NegativeStockRecipeItem)
        Public Property FilteredOldIngredients As ObservableCollection(Of MaintenanceProductOption)
        Public Property FilteredReplacementIngredients As ObservableCollection(Of MaintenanceProductOption)
        Public Property SwapPreviewRows As ObservableCollection(Of IngredientSwapPreviewItem)

        Private _negativeSearchText As String = String.Empty
        Public Property NegativeSearchText As String
            Get
                Return _negativeSearchText
            End Get
            Set(value As String)
                If SetProperty(_negativeSearchText, value) Then
                    OnPropertyChanged(NameOf(HasNegativeSearch))
                    ApplyNegativeClientFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasNegativeSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(NegativeSearchText)
            End Get
        End Property

        Private _swapPreviewSearchText As String = String.Empty
        Public Property SwapPreviewSearchText As String
            Get
                Return _swapPreviewSearchText
            End Get
            Set(value As String)
                If SetProperty(_swapPreviewSearchText, value) Then
                    OnPropertyChanged(NameOf(HasSwapPreviewSearch))
                    ApplySwapPreviewClientFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasSwapPreviewSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(SwapPreviewSearchText)
            End Get
        End Property

        Private _includeAllNegativeTypes As Boolean
        Public Property IncludeAllNegativeTypes As Boolean
            Get
                Return _includeAllNegativeTypes
            End Get
            Set(value As Boolean)
                If SetProperty(_includeAllNegativeTypes, value) Then
                    LoadNegativeStock()
                End If
            End Set
        End Property

        Private _selectedNegativeItem As NegativeStockRecipeItem
        Public Property SelectedNegativeItem As NegativeStockRecipeItem
            Get
                Return _selectedNegativeItem
            End Get
            Set(value As NegativeStockRecipeItem)
                SetProperty(_selectedNegativeItem, value)
            End Set
        End Property

        Private _isSwapModalOpen As Boolean
        Public Property IsSwapModalOpen As Boolean
            Get
                Return _isSwapModalOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isSwapModalOpen, value)
            End Set
        End Property

        Private _swapContextWarehouseId As Integer?
        Private _swapContextWarehouseName As String = String.Empty

        Public ReadOnly Property SwapEffectiveWarehouseId As Integer
            Get
                If _swapContextWarehouseId.HasValue AndAlso _swapContextWarehouseId.Value > 0 Then
                    Return _swapContextWarehouseId.Value
                End If
                If SelectedWarehouse IsNot Nothing AndAlso SelectedWarehouse.WarehouseID > 0 Then
                    Return SelectedWarehouse.WarehouseID
                End If
                Return 0
            End Get
        End Property

        Public ReadOnly Property SwapEffectiveWarehouseName As String
            Get
                If _swapContextWarehouseId.HasValue AndAlso _swapContextWarehouseId.Value > 0 Then
                    Return If(String.IsNullOrWhiteSpace(_swapContextWarehouseName), $"مخزن #{_swapContextWarehouseId.Value}", _swapContextWarehouseName)
                End If
                If SelectedWarehouse IsNot Nothing AndAlso SelectedWarehouse.WarehouseID > 0 Then
                    Return If(String.IsNullOrWhiteSpace(SelectedWarehouse.WarehouseName), $"مخزن #{SelectedWarehouse.WarehouseID}", SelectedWarehouse.WarehouseName)
                End If
                Return "جميع المخازن (استبدال وصفات فقط)"
            End Get
        End Property

        Private _oldIngredientCost As Decimal
        Public Property OldIngredientCost As Decimal
            Get
                Return _oldIngredientCost
            End Get
            Set(value As Decimal)
                If SetProperty(_oldIngredientCost, value) Then
                    OnPropertyChanged(NameOf(SwapUnitCostDeltaDisplay))
                End If
            End Set
        End Property

        Private _oldIngredientStock As Decimal
        Public Property OldIngredientStock As Decimal
            Get
                Return _oldIngredientStock
            End Get
            Set(value As Decimal)
                SetProperty(_oldIngredientStock, value)
            End Set
        End Property

        Private _newIngredientCost As Decimal
        Public Property NewIngredientCost As Decimal
            Get
                Return _newIngredientCost
            End Get
            Set(value As Decimal)
                If SetProperty(_newIngredientCost, value) Then
                    OnPropertyChanged(NameOf(SwapUnitCostDeltaDisplay))
                End If
            End Set
        End Property

        Private _newIngredientStock As Decimal
        Public Property NewIngredientStock As Decimal
            Get
                Return _newIngredientStock
            End Get
            Set(value As Decimal)
                SetProperty(_newIngredientStock, value)
            End Set
        End Property

        Private _swapCostPolicyArabic As String = "متوسط التكلفة المرجح"
        Public Property SwapCostPolicyArabic As String
            Get
                Return _swapCostPolicyArabic
            End Get
            Set(value As String)
                SetProperty(_swapCostPolicyArabic, value)
            End Set
        End Property

        Public ReadOnly Property HasSelectedOldIngredient As Boolean
            Get
                Return SelectedOldIngredient IsNot Nothing AndAlso SelectedOldIngredient.ProductID > 0
            End Get
        End Property

        Public ReadOnly Property HasSelectedReplacementIngredient As Boolean
            Get
                Return SelectedReplacementIngredient IsNot Nothing AndAlso SelectedReplacementIngredient.ProductID > 0
            End Get
        End Property

        Public ReadOnly Property SwapUnitCostDeltaDisplay As String
            Get
                If Not HasSelectedOldIngredient OrElse Not HasSelectedReplacementIngredient Then Return "-"
                Dim effectiveNewCost = Math.Round(NewIngredientCost * If(SwapConversionRatio <= 0D, 1D, SwapConversionRatio), 3)
                Dim diff = Math.Round(effectiveNewCost - OldIngredientCost, 3)
                Return If(diff > 0D, $"+{diff:N3}", $"{diff:N3}")
            End Get
        End Property

        Private _selectedOldIngredient As MaintenanceProductOption
        Public Property SelectedOldIngredient As MaintenanceProductOption
            Get
                Return _selectedOldIngredient
            End Get
            Set(value As MaintenanceProductOption)
                If SetProperty(_selectedOldIngredient, value) Then
                    FilterReplacementIngredients(String.Empty)
                    SwapPreviewRows.Clear()
                    RefreshOldIngredientCostContext()
                    OnPropertyChanged(NameOf(HasSelectedOldIngredient))
                    NotifyTab2ActionStates()
                End If
            End Set
        End Property

        Private _selectedReplacementIngredient As MaintenanceProductOption
        Public Property SelectedReplacementIngredient As MaintenanceProductOption
            Get
                Return _selectedReplacementIngredient
            End Get
            Set(value As MaintenanceProductOption)
                If SetProperty(_selectedReplacementIngredient, value) Then
                    SwapPreviewRows.Clear()
                    RefreshReplacementIngredientCostContext()
                    OnPropertyChanged(NameOf(HasSelectedReplacementIngredient))
                    NotifyTab2ActionStates()
                End If
            End Set
        End Property

        Private _swapConversionRatio As Decimal = 1D
        Public Property SwapConversionRatio As Decimal
            Get
                Return _swapConversionRatio
            End Get
            Set(value As Decimal)
                If SetProperty(_swapConversionRatio, value) Then
                    OnPropertyChanged(NameOf(SwapUnitCostDeltaDisplay))
                    NotifyTab2ActionStates()
                End If
            End Set
        End Property

        ' === Stock-Only Transfer Modal (تحويل رصيد سالب ببطاقة جرد دون تعديل الوصفات) ===
        Private _isStockTransferModalOpen As Boolean
        Public Property IsStockTransferModalOpen As Boolean
            Get
                Return _isStockTransferModalOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isStockTransferModalOpen, value)
            End Set
        End Property

        Private _stockTransferSourceItem As NegativeStockRecipeItem
        Public Property StockTransferSourceItem As NegativeStockRecipeItem
            Get
                Return _stockTransferSourceItem
            End Get
            Set(value As NegativeStockRecipeItem)
                If SetProperty(_stockTransferSourceItem, value) Then
                    OnPropertyChanged(NameOf(StockTransferDeductedQty))
                    OnPropertyChanged(NameOf(CanExecuteStockTransferOnlyVisible))
                End If
            End Set
        End Property

        Private _selectedStockTransferReplacement As MaintenanceProductOption
        Public Property SelectedStockTransferReplacement As MaintenanceProductOption
            Get
                Return _selectedStockTransferReplacement
            End Get
            Set(value As MaintenanceProductOption)
                If SetProperty(_selectedStockTransferReplacement, value) Then
                    RefreshStockTransferNewCostContext()
                    OnPropertyChanged(NameOf(HasStockTransferReplacement))
                    OnPropertyChanged(NameOf(CanExecuteStockTransferOnlyVisible))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Private _stockTransferConversionRatio As Decimal = 1D
        Public Property StockTransferConversionRatio As Decimal
            Get
                Return _stockTransferConversionRatio
            End Get
            Set(value As Decimal)
                If SetProperty(_stockTransferConversionRatio, value) Then
                    OnPropertyChanged(NameOf(StockTransferDeductedQty))
                    OnPropertyChanged(NameOf(StockTransferProjectedNewQty))
                    OnPropertyChanged(NameOf(CanExecuteStockTransferOnlyVisible))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Private _stockTransferOldCost As Decimal
        Public Property StockTransferOldCost As Decimal
            Get
                Return _stockTransferOldCost
            End Get
            Set(value As Decimal)
                SetProperty(_stockTransferOldCost, value)
            End Set
        End Property

        Private _stockTransferNewCost As Decimal
        Public Property StockTransferNewCost As Decimal
            Get
                Return _stockTransferNewCost
            End Get
            Set(value As Decimal)
                SetProperty(_stockTransferNewCost, value)
            End Set
        End Property

        Private _stockTransferNewStock As Decimal
        Public Property StockTransferNewStock As Decimal
            Get
                Return _stockTransferNewStock
            End Get
            Set(value As Decimal)
                If SetProperty(_stockTransferNewStock, value) Then
                    OnPropertyChanged(NameOf(StockTransferProjectedNewQty))
                End If
            End Set
        End Property

        Private _stockTransferCostPolicyArabic As String = "متوسط التكلفة المرجح"
        Public Property StockTransferCostPolicyArabic As String
            Get
                Return _stockTransferCostPolicyArabic
            End Get
            Set(value As String)
                SetProperty(_stockTransferCostPolicyArabic, value)
            End Set
        End Property

        Public ReadOnly Property HasStockTransferReplacement As Boolean
            Get
                Return SelectedStockTransferReplacement IsNot Nothing AndAlso SelectedStockTransferReplacement.ProductID > 0
            End Get
        End Property

        Public ReadOnly Property StockTransferDeductedQty As Decimal
            Get
                If StockTransferSourceItem Is Nothing OrElse StockTransferSourceItem.CurrentQty >= 0D Then Return 0D
                Dim ratio = If(StockTransferConversionRatio <= 0D, 1D, StockTransferConversionRatio)
                Return Math.Round(Math.Abs(StockTransferSourceItem.CurrentQty) * ratio, 3)
            End Get
        End Property

        Public ReadOnly Property StockTransferProjectedNewQty As Decimal
            Get
                Return Math.Round(StockTransferNewStock - StockTransferDeductedQty, 3)
            End Get
        End Property

        Public ReadOnly Property CanExecuteStockTransferOnlyVisible As Boolean
            Get
                Return CanEditPerm AndAlso
                       StockTransferSourceItem IsNot Nothing AndAlso
                       StockTransferSourceItem.ProductID > 0 AndAlso
                       StockTransferSourceItem.WarehouseID > 0 AndAlso
                       StockTransferSourceItem.CurrentQty < 0D AndAlso
                       SelectedStockTransferReplacement IsNot Nothing AndAlso
                       SelectedStockTransferReplacement.ProductID > 0 AndAlso
                       SelectedStockTransferReplacement.ProductID <> StockTransferSourceItem.ProductID AndAlso
                       StockTransferConversionRatio > 0D
            End Get
        End Property

        Public ReadOnly Property CanPreviewSwapVisible As Boolean
            Get
                Return SelectedOldIngredient IsNot Nothing AndAlso
                       SelectedReplacementIngredient IsNot Nothing AndAlso
                       SelectedOldIngredient.ProductID > 0 AndAlso
                       SelectedReplacementIngredient.ProductID > 0 AndAlso
                       SelectedOldIngredient.ProductID <> SelectedReplacementIngredient.ProductID AndAlso
                       SwapConversionRatio > 0D
            End Get
        End Property

        Public ReadOnly Property CanExecuteSwapVisible As Boolean
            Get
                Return CanEditPerm AndAlso
                       CanPreviewSwapVisible AndAlso
                       SwapPreviewRows.Any(Function(r) r.IsSelected AndAlso Not r.WouldCreateCycle)
            End Get
        End Property

        Public ReadOnly Property SwapSelectedSummary As String
            Get
                If SwapPreviewRows.Count = 0 Then Return "اختر المكون القديم والمكون البديل ثم اضغط معاينة لعرض الوصفات المتأثرة."
                Dim validSelected = SwapPreviewRows.Where(Function(r) r.IsSelected AndAlso Not r.WouldCreateCycle).ToList()
                Dim totalDelta = validSelected.Sum(Function(r) r.CostDelta)
                Return $"مختار للاستبدال: {validSelected.Count} من {SwapPreviewRows.Count} وصفة | صافي فرق التكلفة الإجمالي: {totalDelta:N3}"
            End Get
        End Property
#End Region

#Region "Tab 3: Recipe Integrity & Audit Log"
        Public Property IssueFilterOptions As ObservableCollection(Of MaintenanceFilterOption)
        Public Property FilteredIssueFilterOptions As ObservableCollection(Of MaintenanceFilterOption)
        Public Property AuditActionFilterOptions As ObservableCollection(Of MaintenanceFilterOption)
        Public Property FilteredAuditActionFilterOptions As ObservableCollection(Of MaintenanceFilterOption)
        Public Property IntegrityIssues As ObservableCollection(Of RecipeIntegrityIssueItem)
        Public Property AuditLogs As ObservableCollection(Of MaintenanceAuditLogEntry)

        Private _selectedAuditActionFilter As MaintenanceFilterOption
        Public Property SelectedAuditActionFilter As MaintenanceFilterOption
            Get
                Return _selectedAuditActionFilter
            End Get
            Set(value As MaintenanceFilterOption)
                If SetProperty(_selectedAuditActionFilter, value) Then
                    LoadAuditLogOnly()
                End If
            End Set
        End Property

        Private _auditSearchText As String = String.Empty
        Public Property AuditSearchText As String
            Get
                Return _auditSearchText
            End Get
            Set(value As String)
                If SetProperty(_auditSearchText, value) Then
                    OnPropertyChanged(NameOf(HasAuditSearch))
                    ApplyAuditClientFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasAuditSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(AuditSearchText)
            End Get
        End Property

        Private _integritySearchText As String = String.Empty
        Public Property IntegritySearchText As String
            Get
                Return _integritySearchText
            End Get
            Set(value As String)
                If SetProperty(_integritySearchText, value) Then
                    OnPropertyChanged(NameOf(HasIntegritySearch))
                    ApplyIntegrityFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasIntegritySearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(IntegritySearchText)
            End Get
        End Property

        Private _selectedIssueFilter As MaintenanceFilterOption
        Public Property SelectedIssueFilter As MaintenanceFilterOption
            Get
                Return _selectedIssueFilter
            End Get
            Set(value As MaintenanceFilterOption)
                If SetProperty(_selectedIssueFilter, value) Then
                    ApplyIntegrityFilter()
                End If
            End Set
        End Property

        Private _isAuditGuideOpen As Boolean
        Public Property IsAuditGuideOpen As Boolean
            Get
                Return _isAuditGuideOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isAuditGuideOpen, value)
            End Set
        End Property

        Public ReadOnly Property CanRecalculateRecipesVisible As Boolean
            Get
                Return CanEditPerm
            End Get
        End Property
#End Region

#Region "Commands"
        Public Property RefreshAllCommand As ICommand
        Public Property RefreshUnassignedCommand As ICommand
        Public Property ToggleSelectAllUnassignedCommand As ICommand
        Public Property AppendToRecipeCommand As ICommand
        Public Property ExcludeFromAuditCommand As ICommand
        Public Property IncludeInAuditCommand As ICommand
        Public Property RefreshNegativeStockCommand As ICommand
        Public Property OpenFreeSwapCommand As ICommand
        Public Property SelectNegativeForSwapCommand As ICommand
        Public Property CloseSwapModalCommand As ICommand
        Public Property PreviewSwapCommand As ICommand
        Public Property ExecuteSwapCommand As ICommand
        Public Property OpenNegativeProductCardCommand As ICommand
        Public Property OpenStockTransferModalCommand As ICommand
        Public Property CloseStockTransferModalCommand As ICommand
        Public Property ExecuteStockTransferOnlyCommand As ICommand
        Public Property RefreshIntegrityCommand As ICommand
        Public Property RecalculateAllRecipesCommand As ICommand
        Public Property OpenIssueInRecipeCommand As ICommand
        Public Property OpenAuditGuideCommand As ICommand
        Public Property CloseAuditGuideCommand As ICommand
        Public Property ViewAuditDetailsCommand As ICommand
        Public Property RefreshAuditLogCommand As ICommand
        Public Property ClearAuditSearchCommand As ICommand
        Public Property ExportTableCommand As ICommand
#End Region

#Region "Load & Filter Methods"
        Public Sub LoadAllData()
            RefreshProductionModeStatus()
            If Not IsProductionModeEnabled Then Return
            If IsBusy Then Return
            IsBusy = True
            Try
                _allWarehouses = _service.GetWarehousesWithAllOption()
                Warehouses.Clear()
                FilteredWarehouses.Clear()
                For Each w In _allWarehouses
                    Warehouses.Add(w)
                    FilteredWarehouses.Add(w)
                Next
                If SelectedWarehouse Is Nothing Then
                    _selectedWarehouse = Warehouses.FirstOrDefault()
                    OnPropertyChanged(NameOf(SelectedWarehouse))
                End If

                _allRecipeTargets = _service.GetRecipeTargetOptions()
                FilterRecipeTargets(String.Empty)

                _allIngredientOptions = _service.GetReplacementIngredientOptions()
                FilterOldIngredients(String.Empty)
                FilterReplacementIngredients(String.Empty)

                LoadUnassignedItems()
                LoadNegativeStock()
                LoadIntegrityAndLog()

                RaiseEvent SyncDropdownsRequested(Me, EventArgs.Empty)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل بيانات مركز الصيانة")
            Finally
                IsBusy = False
            End Try
        End Sub

        Public Sub FilterWarehouses(searchText As String)
            FilteredWarehouses.Clear()
            Dim q = If(searchText, "").Trim()
            For Each w In _allWarehouses
                If String.IsNullOrEmpty(q) OrElse (w.WarehouseName IsNot Nothing AndAlso w.WarehouseName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) Then
                    FilteredWarehouses.Add(w)
                End If
            Next
        End Sub

        Public Sub FilterProductTypeFilters(searchText As String)
            FilteredProductTypeFilters.Clear()
            Dim q = If(searchText, "").Trim()
            For Each opt In ProductTypeFilters
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredProductTypeFilters.Add(opt)
                End If
            Next
        End Sub

        Public Sub FilterRecipeTargets(searchText As String)
            FilteredRecipeTargets.Clear()
            Dim q = If(searchText, "").Trim()
            For Each opt In _allRecipeTargets
                If String.IsNullOrEmpty(q) OrElse
                   opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredRecipeTargets.Add(opt)
                End If
            Next
        End Sub

        Public Sub FilterOldIngredients(searchText As String)
            FilteredOldIngredients.Clear()
            Dim q = If(searchText, "").Trim()
            For Each opt In _allIngredientOptions
                If String.IsNullOrEmpty(q) OrElse
                   opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredOldIngredients.Add(opt)
                End If
            Next
        End Sub

        Public Sub FilterReplacementIngredients(searchText As String)
            FilteredReplacementIngredients.Clear()
            Dim q = If(searchText, "").Trim()
            Dim excludeId = If(SelectedOldIngredient IsNot Nothing, SelectedOldIngredient.ProductID, 0)
            For Each opt In _allIngredientOptions
                If opt.ProductID = excludeId Then Continue For
                If String.IsNullOrEmpty(q) OrElse
                   opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredReplacementIngredients.Add(opt)
                End If
            Next
        End Sub

        Public Sub FilterIssueOptions(searchText As String)
            FilteredIssueFilterOptions.Clear()
            Dim q = If(searchText, "").Trim()
            For Each opt In IssueFilterOptions
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredIssueFilterOptions.Add(opt)
                End If
            Next
        End Sub

        Public Sub LoadUnassignedItems()
            Try
                Dim whId = If(SelectedWarehouse IsNot Nothing, SelectedWarehouse.WarehouseID, 0)
                Dim typeFilter = If(SelectedProductTypeFilter IsNot Nothing, SelectedProductTypeFilter.Code, -1)
                _allUnassigned = _service.GetUnassignedRawAndRegular(IncludeExcludedItems, typeFilter, whId, onlyWithStock:=OnlyWithStockItems)
                ApplyUnassignedClientFilter()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب الأصناف غير المدرجة في الوصفات")
            End Try
        End Sub

        Private Shared Function MatchesTableTerms(terms As String(), ParamArray values As String()) As Boolean
            If terms Is Nothing OrElse terms.Length = 0 Then Return True
            Return Helpers.SearchFilterHelper.MatchesSearchTerms(terms, values)
        End Function

        Private Sub ApplyUnassignedClientFilter()
            For Each oldItem In UnassignedItems
                RemoveHandler oldItem.PropertyChanged, AddressOf UnassignedItem_PropertyChanged
            Next
            UnassignedItems.Clear()

            Dim terms = Helpers.SearchFilterHelper.ParseSearchTerms(UnassignedSearchText)
            For Each item In _allUnassigned
                If MatchesTableTerms(terms,
                                     item.ProductID.ToString(),
                                     item.ProductName,
                                     item.Barcode,
                                     item.ProductTypeName,
                                     item.CategoryName,
                                     item.UnitName,
                                     item.CurrentStock.ToString("N3"),
                                     item.ResolvedUnitCost.ToString("N3"),
                                     item.EstimatedAddedCost.ToString("N3"),
                                     item.AuditStatusLabel) Then
                    AddHandler item.PropertyChanged, AddressOf UnassignedItem_PropertyChanged
                    UnassignedItems.Add(item)
                End If
            Next
            UnassignedCount = _allUnassigned.Where(Function(i) Not i.ExcludeFromRecipeAudit).Count()
            OnPropertyChanged(NameOf(HasAnyUnassignedItems))
            NotifyTab1ActionStates()
        End Sub

        Private Sub UnassignedItem_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(UnassignedIngredientItem.IsSelected) OrElse
               e.PropertyName = NameOf(UnassignedIngredientItem.QtyToAssign) Then
                NotifyTab1ActionStates()
            End If
        End Sub

        Private Sub NotifyTab1ActionStates()
            OnPropertyChanged(NameOf(SelectedUnassignedCount))
            OnPropertyChanged(NameOf(CanAppendSelectedVisible))
            OnPropertyChanged(NameOf(CanExcludeSelectedVisible))
            OnPropertyChanged(NameOf(CanIncludeSelectedVisible))
            OnPropertyChanged(NameOf(CanExportUnassignedVisible))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub LoadNegativeStock()
            Try
                Dim whId = If(SelectedWarehouse IsNot Nothing, SelectedWarehouse.WarehouseID, 0)
                _allNegativeStock = _service.GetNegativeStockWithRecipes(whId, IncludeAllNegativeTypes)
                ApplyNegativeClientFilter()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب الأرصدة السالبة")
            End Try
        End Sub

        Private Sub ApplyNegativeClientFilter()
            NegativeStockItems.Clear()
            Dim terms = Helpers.SearchFilterHelper.ParseSearchTerms(NegativeSearchText)
            For Each r In _allNegativeStock
                If MatchesTableTerms(terms,
                                     r.ProductID.ToString(),
                                     r.ProductName,
                                     r.Barcode,
                                     r.WarehouseName,
                                     r.UnitName,
                                     r.CurrentQty.ToString("N3"),
                                     r.UsedInRecipesCount.ToString(),
                                     r.Last30DaysPullQty.ToString("N2"),
                                     r.AffectedRecipeNames) Then
                    NegativeStockItems.Add(r)
                End If
            Next
            NegativeStockCount = _allNegativeStock.Count
            OnPropertyChanged(NameOf(CanExportNegativeVisible))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub LoadIntegrityAndLog()
            Try
                _allIntegrityIssues = _service.GetRecipeIntegrityAudit()
                IntegrityIssuesCount = _allIntegrityIssues.Count
                ApplyIntegrityFilter()
                LoadAuditLogOnly()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل فحص سلامة الوصفات")
            End Try
        End Sub

        Private Sub LoadAuditLogOnly()
            Try
                Dim actKey = If(SelectedAuditActionFilter IsNot Nothing AndAlso Not String.Equals(SelectedAuditActionFilter.Key, "ALL", StringComparison.OrdinalIgnoreCase), SelectedAuditActionFilter.Key, Nothing)
                _allAuditLogs = _service.GetAuditLog(300, actKey)
                ApplyAuditClientFilter()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل سجل عمليات الصيانة")
            End Try
        End Sub

        Private Sub ApplyAuditClientFilter()
            AuditLogs.Clear()
            Dim q = If(AuditSearchText, "").Trim()
            For Each entry In _allAuditLogs
                If String.IsNullOrEmpty(q) OrElse MatchesAuditSearch(entry, q) Then
                    AuditLogs.Add(entry)
                End If
            Next
            AuditLogCount = AuditLogs.Count
            OnPropertyChanged(NameOf(CanExportAuditVisible))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Shared Function MatchesAuditSearch(entry As MaintenanceAuditLogEntry, q As String) As Boolean
            If entry Is Nothing Then Return False
            Dim cmp = StringComparison.OrdinalIgnoreCase
            If entry.AuditID.ToString().IndexOf(q, cmp) >= 0 Then Return True
            If entry.CreatedAtDisplay.IndexOf(q, cmp) >= 0 Then Return True
            If entry.ActionType IsNot Nothing AndAlso entry.ActionType.IndexOf(q, cmp) >= 0 Then Return True
            If entry.ActionTypeArabic IsNot Nothing AndAlso entry.ActionTypeArabic.IndexOf(q, cmp) >= 0 Then Return True
            If entry.PrimaryProductName IsNot Nothing AndAlso entry.PrimaryProductName.IndexOf(q, cmp) >= 0 Then Return True
            If entry.PrimaryProductID.HasValue AndAlso entry.PrimaryProductID.Value.ToString().IndexOf(q, cmp) >= 0 Then Return True
            If entry.TargetProductName IsNot Nothing AndAlso entry.TargetProductName.IndexOf(q, cmp) >= 0 Then Return True
            If entry.TargetProductID.HasValue AndAlso entry.TargetProductID.Value.ToString().IndexOf(q, cmp) >= 0 Then Return True
            If entry.AffectedCount.ToString().IndexOf(q, cmp) >= 0 Then Return True
            If entry.UserName IsNot Nothing AndAlso entry.UserName.IndexOf(q, cmp) >= 0 Then Return True
            If entry.DeviceName IsNot Nothing AndAlso entry.DeviceName.IndexOf(q, cmp) >= 0 Then Return True
            If entry.Notes IsNot Nothing AndAlso entry.Notes.IndexOf(q, cmp) >= 0 Then Return True
            If entry.DetailsJson IsNot Nothing AndAlso entry.DetailsJson.IndexOf(q, cmp) >= 0 Then Return True
            Return False
        End Function

        Public Sub FilterAuditActionOptions(searchText As String)
            If AuditActionFilterOptions Is Nothing Then Return
            FilteredAuditActionFilterOptions.Clear()
            Dim q = If(searchText, "").Trim()
            For Each opt In AuditActionFilterOptions
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredAuditActionFilterOptions.Add(opt)
                End If
            Next
        End Sub

        Private Sub ApplyIntegrityFilter()
            IntegrityIssues.Clear()
            Dim key = If(SelectedIssueFilter IsNot Nothing, SelectedIssueFilter.Key, "ALL")
            Dim terms = Helpers.SearchFilterHelper.ParseSearchTerms(IntegritySearchText)
            For Each issue In _allIntegrityIssues
                If key = "ALL" OrElse String.Equals(issue.IssueCode, key, StringComparison.OrdinalIgnoreCase) Then
                    If MatchesTableTerms(terms,
                                         issue.Severity,
                                         issue.IssueCode,
                                         issue.IssueTitle,
                                         issue.ProductName,
                                         issue.WarehouseName,
                                         issue.DetailsText,
                                         issue.SuggestedAction) Then
                        IntegrityIssues.Add(issue)
                    End If
                End If
            Next
            OnPropertyChanged(NameOf(CanExportIntegrityVisible))
            CommandManager.InvalidateRequerySuggested()
        End Sub
#End Region

#Region "Tab 1 Actions"
        Private Sub ToggleSelectAllUnassigned()
            If UnassignedItems.Count = 0 Then Return
            Dim allSelected = UnassignedItems.All(Function(i) i.IsSelected)
            For Each item In UnassignedItems
                item.IsSelected = Not allSelected
            Next
            NotifyTab1ActionStates()
        End Sub

        Private Sub ExecuteAppendToRecipe()
            If Not CanAppendSelectedVisible Then Return
            Dim chosen = UnassignedItems.Where(Function(i) i.IsSelected AndAlso i.QtyToAssign > 0D).ToList()
            If chosen.Count = 0 OrElse SelectedTargetRecipe Is Nothing Then Return

            Try
                Dim whId As Integer? = If(SelectedWarehouse IsNot Nothing AndAlso SelectedWarehouse.WarehouseID > 0, SelectedWarehouse.WarehouseID, CType(Nothing, Integer?))
                Dim res = _service.AppendIngredientsToRecipe(SelectedTargetRecipe.ProductID, whId, chosen)
                Dim costStr = If(res IsNot Nothing, res.UnitCost.ToString("N3"), "-")
                Helpers.SnackbarService.ShowSuccess($"تم إلحاق {chosen.Count} صنف إلى وصفة ""{SelectedTargetRecipe.ProductName}"" وتحديث التكلفة ({costStr}).")

                LoadUnassignedItems()
                LoadIntegrityAndLog()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر إلحاق الأصناف بالوصفة")
            End Try
        End Sub

        Private Sub ExecuteSetExclude(exclude As Boolean)
            Dim ids = UnassignedItems.Where(Function(i) i.IsSelected).Select(Function(i) i.ProductID).ToList()
            If ids.Count = 0 Then Return
            Try
                Dim count = _service.SetExcludeFromRecipeAudit(ids, exclude)
                If exclude Then
                    Helpers.SnackbarService.ShowSuccess($"تم استبعاد {count} صنف كأصناف بيع مباشر.")
                Else
                    Helpers.SnackbarService.ShowSuccess($"تمت إعادة {count} صنف إلى قائمة رقابة الوصفات.")
                End If
                LoadUnassignedItems()
                LoadIntegrityAndLog()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحديث حالة الصنف")
            End Try
        End Sub
#End Region

#Region "Tab 2 Actions"
        Private Sub RefreshSwapIngredientCatalog()
            Dim whId As Integer? = If(SwapEffectiveWarehouseId > 0, SwapEffectiveWarehouseId, CType(Nothing, Integer?))
            _allIngredientOptions = _service.GetReplacementIngredientOptions(warehouseId:=whId)
            FilterOldIngredients(String.Empty)
            FilterReplacementIngredients(String.Empty)
        End Sub

        Private Sub RefreshOldIngredientCostContext()
            If SelectedOldIngredient Is Nothing OrElse SelectedOldIngredient.ProductID <= 0 Then
                OldIngredientCost = 0D
                OldIngredientStock = 0D
                Return
            End If
            Try
                Dim ctx = _service.GetIngredientCostContext(SelectedOldIngredient.ProductID, SwapEffectiveWarehouseId, useStockTakeMode:=False)
                OldIngredientCost = ctx.UnitCost
                OldIngredientStock = ctx.CurrentStock
                If Not String.IsNullOrWhiteSpace(ctx.CostPolicyArabic) Then
                    SwapCostPolicyArabic = ctx.CostPolicyArabic
                End If
            Catch
                OldIngredientCost = SelectedOldIngredient.PurchasePrice
                OldIngredientStock = 0D
            End Try
        End Sub

        Private Sub RefreshReplacementIngredientCostContext()
            If SelectedReplacementIngredient Is Nothing OrElse SelectedReplacementIngredient.ProductID <= 0 Then
                NewIngredientCost = 0D
                NewIngredientStock = 0D
                Return
            End If
            Try
                Dim ctx = _service.GetIngredientCostContext(SelectedReplacementIngredient.ProductID, SwapEffectiveWarehouseId, useStockTakeMode:=False)
                NewIngredientCost = ctx.UnitCost
                NewIngredientStock = ctx.CurrentStock
                If Not String.IsNullOrWhiteSpace(ctx.CostPolicyArabic) Then
                    SwapCostPolicyArabic = ctx.CostPolicyArabic
                End If
            Catch
                NewIngredientCost = SelectedReplacementIngredient.PurchasePrice
                NewIngredientStock = 0D
            End Try
        End Sub

        Private Sub OpenFreeSwapModal()
            _swapContextWarehouseId = Nothing
            _swapContextWarehouseName = String.Empty
            OnPropertyChanged(NameOf(SwapEffectiveWarehouseId))
            OnPropertyChanged(NameOf(SwapEffectiveWarehouseName))

            RefreshSwapIngredientCatalog()
            _selectedOldIngredient = Nothing
            OnPropertyChanged(NameOf(SelectedOldIngredient))
            OnPropertyChanged(NameOf(HasSelectedOldIngredient))
            _selectedReplacementIngredient = Nothing
            OnPropertyChanged(NameOf(SelectedReplacementIngredient))
            OnPropertyChanged(NameOf(HasSelectedReplacementIngredient))
            OldIngredientCost = 0D
            OldIngredientStock = 0D
            NewIngredientCost = 0D
            NewIngredientStock = 0D
            SwapConversionRatio = 1D

            Dim policyProbe = _service.GetIngredientCostContext(0, SwapEffectiveWarehouseId, useStockTakeMode:=False)
            If policyProbe IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(policyProbe.CostPolicyArabic) Then
                SwapCostPolicyArabic = policyProbe.CostPolicyArabic
            End If

            For Each r In _allSwapPreviewRows
                RemoveHandler r.PropertyChanged, AddressOf SwapPreviewRow_PropertyChanged
            Next
            _allSwapPreviewRows.Clear()
            SwapPreviewRows.Clear()
            NotifyTab2ActionStates()
            IsSwapModalOpen = True
            RaiseEvent SyncOldSwapDropdownRequested(Me, EventArgs.Empty)
        End Sub

        Private Sub PickNegativeItemForSwap(item As NegativeStockRecipeItem)
            If item Is Nothing Then Return
            _swapContextWarehouseId = item.WarehouseID
            _swapContextWarehouseName = item.WarehouseName
            OnPropertyChanged(NameOf(SwapEffectiveWarehouseId))
            OnPropertyChanged(NameOf(SwapEffectiveWarehouseName))

            RefreshSwapIngredientCatalog()
            Dim matched = _allIngredientOptions.FirstOrDefault(Function(x) x.ProductID = item.ProductID)
            If matched Is Nothing Then
                matched = New MaintenanceProductOption With {
                    .ProductID = item.ProductID,
                    .ProductName = item.ProductName,
                    .Barcode = item.Barcode,
                    .ProductType = item.ProductType,
                    .UnitName = item.UnitName,
                    .PurchasePrice = item.PurchasePrice,
                    .AvgCostPrice = item.AvgCostPrice
                }
                _allIngredientOptions.Insert(0, matched)
                FilterOldIngredients(String.Empty)
            End If
            _selectedOldIngredient = matched
            OnPropertyChanged(NameOf(SelectedOldIngredient))
            OnPropertyChanged(NameOf(HasSelectedOldIngredient))
            _selectedReplacementIngredient = Nothing
            OnPropertyChanged(NameOf(SelectedReplacementIngredient))
            OnPropertyChanged(NameOf(HasSelectedReplacementIngredient))
            SwapConversionRatio = 1D
            FilterReplacementIngredients(String.Empty)
            RefreshOldIngredientCostContext()
            NewIngredientCost = 0D
            NewIngredientStock = 0D

            For Each r In _allSwapPreviewRows
                RemoveHandler r.PropertyChanged, AddressOf SwapPreviewRow_PropertyChanged
            Next
            _allSwapPreviewRows.Clear()
            SwapPreviewRows.Clear()
            NotifyTab2ActionStates()
            IsSwapModalOpen = True
            RaiseEvent SyncOldSwapDropdownRequested(Me, EventArgs.Empty)
        End Sub

        Private Sub ExecuteOpenNegativeProductCard(item As NegativeStockRecipeItem)
            If item Is Nothing OrElse item.ProductID <= 0 Then Return
            RaiseEvent OpenProductCardRequested(Me, (item.ProductID, item.ProductName, If(item.Barcode, String.Empty)))
        End Sub

        Private Sub ExecuteOpenStockTransferModal(item As NegativeStockRecipeItem)
            If item Is Nothing OrElse item.ProductID <= 0 Then Return
            If Not CanEditPerm Then
                Errors.SnapMessageService.ShowWarning("ليست لديك صلاحية تعديل الأرصدة وإصدار بطاقات الجرد.", Errors.SystemMessages.Common.InsufficientPermissionsTitle)
                Return
            End If
            If item.HasAffectedRecipes Then
                Errors.SnapMessageService.ShowWarning("هذا الصنف مستخدم داخل وصفات نشطة؛ يرجى استخدام أداة استبدال المكوّن في الوصفات بدلاً من الجرد المنفرد.", "تنبيه الوصفات المرتبطة")
                Return
            End If

            _allIngredientOptions = _service.GetReplacementIngredientOptions(warehouseId:=item.WarehouseID)
            FilterReplacementIngredients(String.Empty)
            StockTransferSourceItem = item
            _selectedStockTransferReplacement = Nothing
            OnPropertyChanged(NameOf(SelectedStockTransferReplacement))
            OnPropertyChanged(NameOf(HasStockTransferReplacement))
            StockTransferConversionRatio = 1D
            StockTransferNewCost = 0D
            StockTransferNewStock = 0D

            Try
                Dim oldCtx = _service.GetIngredientCostContext(item.ProductID, item.WarehouseID, useStockTakeMode:=True)
                StockTransferOldCost = oldCtx.UnitCost
                If Not String.IsNullOrWhiteSpace(oldCtx.CostPolicyArabic) Then
                    StockTransferCostPolicyArabic = oldCtx.CostPolicyArabic
                End If
            Catch
                StockTransferOldCost = item.AvgCostPrice
            End Try

            OnPropertyChanged(NameOf(CanExecuteStockTransferOnlyVisible))
            CommandManager.InvalidateRequerySuggested()
            IsStockTransferModalOpen = True
            RaiseEvent SyncStockTransferDropdownRequested(Me, EventArgs.Empty)
        End Sub

        Private Sub RefreshStockTransferNewCostContext()
            If StockTransferSourceItem Is Nothing OrElse SelectedStockTransferReplacement Is Nothing OrElse SelectedStockTransferReplacement.ProductID <= 0 Then
                StockTransferNewCost = 0D
                StockTransferNewStock = 0D
                Return
            End If
            Try
                Dim ctx = _service.GetIngredientCostContext(SelectedStockTransferReplacement.ProductID, StockTransferSourceItem.WarehouseID, useStockTakeMode:=True)
                StockTransferNewCost = ctx.UnitCost
                StockTransferNewStock = ctx.CurrentStock
                If Not String.IsNullOrWhiteSpace(ctx.CostPolicyArabic) Then
                    StockTransferCostPolicyArabic = ctx.CostPolicyArabic
                End If
            Catch
                StockTransferNewCost = SelectedStockTransferReplacement.PurchasePrice
                StockTransferNewStock = 0D
            End Try
        End Sub

        Public Sub FilterStockTransferReplacements(searchText As String)
            FilteredReplacementIngredients.Clear()
            Dim q = If(searchText, "").Trim()
            Dim excludeId = If(StockTransferSourceItem IsNot Nothing, StockTransferSourceItem.ProductID, 0)
            For Each opt In _allIngredientOptions
                If opt.ProductID = excludeId Then Continue For
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredReplacementIngredients.Add(opt)
                End If
            Next
        End Sub

        Private Shared Function BuildStockTakePreviewJsonAndNote(previewLines As List(Of SwapStockTakePreviewLine),
                                                                whName As String,
                                                                oldName As String,
                                                                newName As String,
                                                                ratio As Decimal,
                                                                headerLine As String,
                                                                actionLine As String) As String
            Dim ser As New System.Web.Script.Serialization.JavaScriptSerializer()
            Dim miniRows = previewLines.OrderBy(Function(l) l.LineOrder).Select(Function(l) New Dictionary(Of String, Object) From {
                {"البند", If(l.LineOrder = 1, "الصنف القديم - تصفير", "الصنف البديل - خصم السالب")},
                {"الصنف", l.ProductName},
                {"الوحدة", If(String.IsNullOrWhiteSpace(l.UnitName), "-", l.UnitName)},
                {"الدفتري", l.SystemQuantity.ToString("N3")},
                {"المخصوم", If(l.LineOrder = 1, "-", l.DeductedQty.ToString("N3"))},
                {"الفعلي", l.ActualQuantity.ToString("N3")},
                {"التسوية", If(l.DifferenceQuantity > 0D, "+" & l.DifferenceQuantity.ToString("N3"), l.DifferenceQuantity.ToString("N3"))},
                {"قيمة التسوية", l.DifferenceValue.ToString("N3")}
            }).ToList()
            Dim miniTableJson = ser.Serialize(miniRows)

            Dim newLine = previewLines.FirstOrDefault(Function(l) l.LineOrder = 2)
            Dim negNewNote = If(newLine IsNot Nothing AndAlso newLine.ActualQuantity < 0D,
                                vbCrLf & $"ملاحظة: رصيد الصنف البديل ({newLine.SystemQuantity:N3}) أقل من الكمية المخصومة وسيصبح سالباً ({newLine.ActualQuantity:N3}) بعد الجرد.",
                                "")

            ' هام: عدم إدراج رموز [ أو { في النص التمهيدي حتى يتمكن محلل JSON المدمج من عرض الجدول بدقة
            Return headerLine & negNewNote & vbCrLf & actionLine & vbCrLf & miniTableJson
        End Function

        Private Sub ExecuteStockTransferOnly()
            If Not CanExecuteStockTransferOnlyVisible Then Return
            Dim src = StockTransferSourceItem
            Dim rep = SelectedStockTransferReplacement
            Dim whName = If(String.IsNullOrWhiteSpace(src.WarehouseName), $"مخزن #{src.WarehouseID}", src.WarehouseName)

            Dim previewLines As List(Of SwapStockTakePreviewLine)
            Try
                previewLines = _service.GetSwapStockTakePreview(src.ProductID, rep.ProductID, src.WarehouseID, StockTransferConversionRatio)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تجهيز معاينة بطاقة جرد تحويل الرصيد السالب")
                Return
            End Try

            If previewLines Is Nothing OrElse Not previewLines.Any(Function(l) l.HasNegativeOldStock) Then
                Errors.SnapMessageService.ShowWarning($"رصيد «{src.ProductName}» في مخزن «{whName}» لم يعد سالباً.", "تنبيه الرصيد")
                LoadNegativeStock()
                IsStockTransferModalOpen = False
                Return
            End If

            Dim totalDiffVal = previewLines.Sum(Function(l) l.DifferenceValue)
            Dim confirmMsg = BuildStockTakePreviewJsonAndNote(
                previewLines,
                whName,
                src.ProductName,
                rep.ProductName,
                StockTransferConversionRatio,
                $"معاينة بطاقة جرد تحويل الرصيد السالب في مخزن «{whName}» من «{src.ProductName}» إلى «{rep.ProductName}» (معامل التحويل: {StockTransferConversionRatio:N4}، صافي فرق القيمة: {totalDiffVal:N3}) دون أي تعديل على الوصفات:",
                "عند الموافقة سيتم حفظ واعتماد بطاقة الجرد أدناه ونقل الرصيد السالب مباشرة إلى الصنف البديل:")

            If Not Errors.SnapMessageService.Confirm(
                    confirmMsg,
                    "تأكيد تحويل الرصيد السالب ببطاقة جرد",
                    Errors.SnapConfirmIntent.Question,
                    "✓ موافقة (حفظ واعتماد الجرد)",
                    "✕ إلغاء") Then
                Return
            End If

            Try
                Dim execResult = _service.ExecuteStockTakeSwapOnly(src.ProductID, rep.ProductID, src.WarehouseID, StockTransferConversionRatio)
                If execResult IsNot Nothing AndAlso execResult.StockTakeID.HasValue Then
                    Helpers.SnackbarService.ShowSuccess($"تم تحويل الرصيد السالب وحفظ واعتماد بطاقة الجرد رقم #{execResult.StockTakeID.Value} بنجاح (دون تعديل الوصفات).")
                Else
                    Helpers.SnackbarService.ShowSuccess("تم تنفيذ التسوية الجردية بنجاح.")
                End If
                IsStockTransferModalOpen = False
                LoadNegativeStock()
                LoadUnassignedItems()
                LoadIntegrityAndLog()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "فشل حفظ واعتماد بطاقة جرد تحويل الرصيد السالب")
            End Try
        End Sub

        Private Sub ExecutePreviewSwap()
            If Not CanPreviewSwapVisible Then Return
            Try
                For Each r In _allSwapPreviewRows
                    RemoveHandler r.PropertyChanged, AddressOf SwapPreviewRow_PropertyChanged
                Next
                _allSwapPreviewRows.Clear()
                SwapPreviewRows.Clear()

                Dim rows = _service.PreviewIngredientSwap(SelectedOldIngredient.ProductID, SelectedReplacementIngredient.ProductID, SwapConversionRatio)
                For Each r In rows
                    AddHandler r.PropertyChanged, AddressOf SwapPreviewRow_PropertyChanged
                    _allSwapPreviewRows.Add(r)
                Next

                ApplySwapPreviewClientFilter()

                If _allSwapPreviewRows.Count = 0 Then
                    Helpers.SnackbarService.ShowWarning($"الصنف ""{SelectedOldIngredient.ProductName}"" غير مستخدم حالياً في أي وصفة.")
                End If
                NotifyTab2ActionStates()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر معاينة استبدال المكوّن")
            End Try
        End Sub

        Private Sub ApplySwapPreviewClientFilter()
            SwapPreviewRows.Clear()
            Dim terms = Helpers.SearchFilterHelper.ParseSearchTerms(SwapPreviewSearchText)
            For Each r In _allSwapPreviewRows
                If MatchesTableTerms(terms,
                                     r.RecipeID.ToString(),
                                     r.RecipeProductName,
                                     r.OldQty.ToString("N3"),
                                     r.NewQty.ToString("N3"),
                                     r.CurrentBatchTotalCost.ToString("N3"),
                                     r.ProjectedBatchTotalCost.ToString("N3"),
                                     r.CostDelta.ToString("N3"),
                                     r.StatusBadge) Then
                    SwapPreviewRows.Add(r)
                End If
            Next
            NotifyTab2ActionStates()
        End Sub

        Private Sub SwapPreviewRow_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(IngredientSwapPreviewItem.IsSelected) Then
                NotifyTab2ActionStates()
            End If
        End Sub

        Private Sub NotifyTab2ActionStates()
            OnPropertyChanged(NameOf(CanPreviewSwapVisible))
            OnPropertyChanged(NameOf(CanExecuteSwapVisible))
            OnPropertyChanged(NameOf(SwapSelectedSummary))
            OnPropertyChanged(NameOf(CanExportSwapPreviewVisible))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub ExecuteBulkSwap()
            If Not CanExecuteSwapVisible Then Return
            Dim selectedIds = SwapPreviewRows.Where(Function(r) r.IsSelected AndAlso Not r.WouldCreateCycle).Select(Function(r) r.RecipeID).ToList()
            If selectedIds.Count = 0 Then Return

            Dim applyStockTake As Boolean = False
            Dim targetWarehouseId As Integer? = Nothing
            Dim effWhId = SwapEffectiveWarehouseId
            Dim effWhName = SwapEffectiveWarehouseName

            If effWhId <= 0 Then
                Dim allWhMsg = $"لم يتم تحديد مخزن محدد (المحدد حالياً: جميع المخازن)." & vbCrLf &
                               "لن يتم إنشاء بطاقة جرد لتسوية الرصيد السالب قبل اختيار المخزن المطلوب." & vbCrLf & vbCrLf &
                               $"هل تريد تنفيذ استبدال ""{SelectedOldIngredient.ProductName}"" بـ ""{SelectedReplacementIngredient.ProductName}"" داخل {selectedIds.Count} وصفة فقط دون بطاقة جرد؟"
                If Not Errors.SnapMessageService.Confirm(
                        allWhMsg,
                        "تنبيه: لم يتم تحديد مخزن للتسوية الجردية",
                        Errors.SnapConfirmIntent.WarningAction,
                        "✓ نعم، الاستبدال في الوصفات فقط",
                        "✕ إلغاء لاختيار المخزن") Then
                    Return
                End If
            Else
                targetWarehouseId = effWhId

                Dim previewLines As List(Of SwapStockTakePreviewLine)
                Try
                    previewLines = _service.GetSwapStockTakePreview(
                        SelectedOldIngredient.ProductID,
                        SelectedReplacementIngredient.ProductID,
                        effWhId,
                        SwapConversionRatio)
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, "تعذر تجهيز معاينة بطاقة جرد التسوية للمخزن المحدد")
                    Return
                End Try

                Dim hasNegOld = previewLines IsNot Nothing AndAlso previewLines.Any(Function(l) l.HasNegativeOldStock)
                If hasNegOld Then
                    Dim totalDiffVal = previewLines.Sum(Function(l) l.DifferenceValue)
                    Dim confirmWithStockTakeMsg = BuildStockTakePreviewJsonAndNote(
                        previewLines,
                        effWhName,
                        SelectedOldIngredient.ProductName,
                        SelectedReplacementIngredient.ProductName,
                        SwapConversionRatio,
                        $"معاينة بطاقة جرد تسوية الرصيد السالب في مخزن «{effWhName}» قبل استبدال «{SelectedOldIngredient.ProductName}» بـ «{SelectedReplacementIngredient.ProductName}» (معامل التحويل: {SwapConversionRatio:N4}، الوصفات المختارة: {selectedIds.Count}، صافي فرق القيمة: {totalDiffVal:N3}):",
                        "عند الموافقة سيتم استبدال المكوّن وحفظ واعتماد بطاقة الجرد أدناه معاً في معاملة ذرية واحدة:")

                    If Errors.SnapMessageService.Confirm(
                            confirmWithStockTakeMsg,
                            "تأكيد الاستبدال + حفظ واعتماد بطاقة جرد التسوية",
                            Errors.SnapConfirmIntent.Question,
                            "✓ موافقة (استبدال + اعتماد الجرد)",
                            "✕ رفض الجرد...") Then
                        applyStockTake = True
                    Else
                        If Not Errors.SnapMessageService.Confirm(
                                $"تم رفض إنشاء بطاقة جرد التسوية. هل تريد تنفيذ استبدال المكوّن داخل {selectedIds.Count} وصفة فقط دون تسوية المخزون؟",
                                "تنفيذ الاستبدال في الوصفات فقط",
                                Errors.SnapConfirmIntent.WarningAction,
                                "✓ نعم، الاستبدال في الوصفات فقط",
                                "✕ إلغاء العملية بالكامل") Then
                            Return
                        End If
                        applyStockTake = False
                    End If
                Else
                    Dim oldLine = If(previewLines IsNot Nothing, previewLines.FirstOrDefault(Function(l) l.LineOrder = 1), Nothing)
                    Dim oldQtyText = If(oldLine IsNot Nothing, oldLine.SystemQuantity.ToString("N3"), "0.000")
                    Dim confirmMsg = $"رصيد «{SelectedOldIngredient.ProductName}» في مخزن «{effWhName}» غير سالب ({oldQtyText})، لذا لا يلزم إصدار بطاقة جرد." & vbCrLf & vbCrLf &
                                     $"سيتم استبدال ""{SelectedOldIngredient.ProductName}"" بالصنف ""{SelectedReplacementIngredient.ProductName}"" (معامل تحويل: {SwapConversionRatio:N4}) داخل {selectedIds.Count} وصفة وإعادة احتساب التكاليف تلقائياً." &
                                     vbCrLf & vbCrLf & "هل تريد المتابعة؟"
                    If Not Errors.SnapMessageService.Confirm(
                            confirmMsg,
                            "تأكيد الاستبدال الذكي لمكوّن الوصفات",
                            Errors.SnapConfirmIntent.Question,
                            "✓ نعم، تنفيذ الاستبدال",
                            "✕ إلغاء") Then
                        Return
                    End If
                End If
            End If

            Try
                Dim execResult = _service.ExecuteIngredientSwap(
                    SelectedOldIngredient.ProductID,
                    SelectedReplacementIngredient.ProductID,
                    SwapConversionRatio,
                    selectedIds,
                    applyStockTake,
                    targetWarehouseId)

                If execResult IsNot Nothing AndAlso execResult.AppliedStockTake AndAlso execResult.StockTakeID.HasValue Then
                    Helpers.SnackbarService.ShowSuccess($"تم استبدال المكوّن في {execResult.SwappedRecipesCount} وصفة + حفظ واعتماد بطاقة الجرد رقم #{execResult.StockTakeID.Value} بنجاح.")
                Else
                    Helpers.SnackbarService.ShowSuccess($"تم استبدال المكوّن بنجاح في {If(execResult IsNot Nothing, execResult.SwappedRecipesCount, selectedIds.Count)} وصفة وتحديث تكاليف التصنيع.")
                End If

                For Each r In _allSwapPreviewRows
                    RemoveHandler r.PropertyChanged, AddressOf SwapPreviewRow_PropertyChanged
                Next
                _allSwapPreviewRows.Clear()
                SwapPreviewRows.Clear()
                IsSwapModalOpen = False
                LoadNegativeStock()
                LoadUnassignedItems()
                LoadIntegrityAndLog()
                NotifyTab2ActionStates()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "فشل تنفيذ استبدال المكوّن وتسوية المخزون")
            End Try
        End Sub
#End Region

#Region "Tab 3 Actions"
        Private Sub ExecuteRecalculateAllRecipes()
            If Not CanRecalculateRecipesVisible Then Return
            Try
                Dim res = _service.RecalculateAllRecipesUnified()
                Dim updatedCount = If(res IsNot Nothing AndAlso res.Summary IsNot Nothing, res.Summary.ChangedRowsCount, 0)
                Helpers.SnackbarService.ShowSuccess($"تمت مزامنة وإعادة احتساب كافة الوصفات بنجاح (الوصفات المحدّثة: {updatedCount}).")
                LoadIntegrityAndLog()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر إعادة احتساب تكاليف الوصفات")
            End Try
        End Sub

        Private Sub ExecuteOpenIssueInRecipe(issue As RecipeIntegrityIssueItem)
            If issue Is Nothing OrElse Not issue.CanOpenInRecipePage Then Return
            RaiseEvent NavigateToRecipeForProductRequested(Me, (issue.RelatedProductID, issue.ProductName))
        End Sub

        Private Sub ExecuteViewAuditDetails(entry As MaintenanceAuditLogEntry)
            If entry Is Nothing Then Return
            If entry.HasDetailsJson Then
                Errors.SnapMessageService.ShowJsonData(
                    entry.DetailsJson,
                    $"تفاصيل عملية: {entry.ActionTypeArabic} (#{entry.AuditID})",
                    Errors.SnapMessageSeverity.Info,
                    entry.Notes)
            ElseIf Not String.IsNullOrWhiteSpace(entry.Notes) Then
                Errors.SnapMessageService.ShowInfo(entry.Notes, $"تفاصيل عملية: {entry.ActionTypeArabic}")
            End If
        End Sub

        Public Sub RefreshAfterReturnFromRecipe()
            If Not IsProductionModeEnabled Then Return
            LoadAllData()
        End Sub

        Private Shared Function ParseExportArg(arg As String) As (TableKey As String, Format As String)
            If String.IsNullOrWhiteSpace(arg) Then Return ("", "")
            Dim parts = arg.Split("|"c)
            If parts.Length <> 2 Then Return ("", "")
            Return (parts(0).Trim(), parts(1).Trim().ToUpperInvariant())
        End Function

        Private Function CanExecuteExportTable(arg As String) As Boolean
            If Not CanExportPerm Then Return False
            Dim parsed = ParseExportArg(arg)
            Select Case parsed.TableKey
                Case "Unassigned" : Return UnassignedItems IsNot Nothing AndAlso UnassignedItems.Count > 0
                Case "Negative" : Return NegativeStockItems IsNot Nothing AndAlso NegativeStockItems.Count > 0
                Case "SwapPreview" : Return SwapPreviewRows IsNot Nothing AndAlso SwapPreviewRows.Count > 0
                Case "Integrity" : Return IntegrityIssues IsNot Nothing AndAlso IntegrityIssues.Count > 0
                Case "Audit" : Return AuditLogs IsNot Nothing AndAlso AuditLogs.Count > 0
                Case Else : Return False
            End Select
        End Function

        Private Sub ExecuteExportTable(arg As String)
            Dim parsed = ParseExportArg(arg)
            If String.IsNullOrEmpty(parsed.TableKey) OrElse Not CanExecuteExportTable(arg) Then
                Errors.SnapMessageService.ShowWarning("لا توجد بيانات متاحة للتصدير أو لا تملك صلاحية الطباعة والتصدير.", "تنبيه التصدير", "InventoryMaintenanceViewModel")
                Return
            End If

            Dim title As String
            Select Case parsed.TableKey
                Case "Unassigned" : title = "أصناف_خارج_الوصفات"
                Case "Negative" : title = "الأرصدة_السالبة_والوصفات_المرتبطة"
                Case "SwapPreview" : title = "معاينة_أثر_استبدال_مكونات_الوصفات"
                Case "Integrity" : title = "تقرير_تدقيق_سلامة_الوصفات"
                Case "Audit" : title = "سجل_عمليات_مركز_الصيانة_والوصفات"
                Case Else : Return
            End Select

            RaiseEvent ExportGridRequested(Me, (parsed.TableKey, parsed.Format, title))
        End Sub
#End Region
    End Class
End Namespace
