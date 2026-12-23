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
        Private _allIntegrityIssues As New List(Of RecipeIntegrityIssueItem)()

        Public Event SyncDropdownsRequested As EventHandler
        Public Event SyncOldSwapDropdownRequested As EventHandler
        Public Event NavigateToRecipeForProductRequested As EventHandler(Of (ProductID As Integer, ProductName As String))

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

            RefreshAllCommand = New RelayCommand(Sub(o) LoadAllData())
            RefreshUnassignedCommand = New RelayCommand(Sub(o) LoadUnassignedItems())
            ToggleSelectAllUnassignedCommand = New RelayCommand(Sub(o) ToggleSelectAllUnassigned())
            AppendToRecipeCommand = New RelayCommand(Sub(o) ExecuteAppendToRecipe(), Function(o) CanAppendSelectedVisible)
            ExcludeFromAuditCommand = New RelayCommand(Sub(o) ExecuteSetExclude(True), Function(o) CanExcludeSelectedVisible)
            IncludeInAuditCommand = New RelayCommand(Sub(o) ExecuteSetExclude(False), Function(o) CanIncludeSelectedVisible)

            RefreshNegativeStockCommand = New RelayCommand(Sub(o) LoadNegativeStock())
            SelectNegativeForSwapCommand = New RelayCommand(Sub(o) PickNegativeItemForSwap(TryCast(o, NegativeStockRecipeItem)))
            PreviewSwapCommand = New RelayCommand(Sub(o) ExecutePreviewSwap(), Function(o) CanPreviewSwapVisible)
            ExecuteSwapCommand = New RelayCommand(Sub(o) ExecuteBulkSwap(), Function(o) CanExecuteSwapVisible)

            RefreshIntegrityCommand = New RelayCommand(Sub(o) LoadIntegrityAndLog())
            RecalculateAllRecipesCommand = New RelayCommand(Sub(o) ExecuteRecalculateAllRecipes(), Function(o) CanRecalculateRecipesVisible)
            OpenIssueInRecipeCommand = New RelayCommand(Sub(o) ExecuteOpenIssueInRecipe(TryCast(o, RecipeIntegrityIssueItem)))
            OpenAuditGuideCommand = New RelayCommand(Sub(o) IsAuditGuideOpen = True)
            CloseAuditGuideCommand = New RelayCommand(Sub(o) IsAuditGuideOpen = False)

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

        Private _unassignedSearchText As String
        Public Property UnassignedSearchText As String
            Get
                Return _unassignedSearchText
            End Get
            Set(value As String)
                If SetProperty(_unassignedSearchText, value) Then
                    ApplyUnassignedClientFilter()
                End If
            End Set
        End Property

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
                If SetProperty(_selectedNegativeItem, value) Then
                    If value IsNot Nothing Then
                        PickNegativeItemForSwap(value)
                    End If
                End If
            End Set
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
                    NotifyTab2ActionStates()
                End If
            End Set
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
        Public Property IntegrityIssues As ObservableCollection(Of RecipeIntegrityIssueItem)
        Public Property AuditLogs As ObservableCollection(Of MaintenanceAuditLogEntry)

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
        Public Property SelectNegativeForSwapCommand As ICommand
        Public Property PreviewSwapCommand As ICommand
        Public Property ExecuteSwapCommand As ICommand
        Public Property RefreshIntegrityCommand As ICommand
        Public Property RecalculateAllRecipesCommand As ICommand
        Public Property OpenIssueInRecipeCommand As ICommand
        Public Property OpenAuditGuideCommand As ICommand
        Public Property CloseAuditGuideCommand As ICommand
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
                _allUnassigned = _service.GetUnassignedRawAndRegular(IncludeExcludedItems, typeFilter, whId)
                ApplyUnassignedClientFilter()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب الأصناف غير المدرجة في الوصفات")
            End Try
        End Sub

        Private Sub ApplyUnassignedClientFilter()
            For Each oldItem In UnassignedItems
                RemoveHandler oldItem.PropertyChanged, AddressOf UnassignedItem_PropertyChanged
            Next
            UnassignedItems.Clear()

            Dim q = If(UnassignedSearchText, "").Trim()
            For Each item In _allUnassigned
                If String.IsNullOrEmpty(q) OrElse
                   (item.ProductName IsNot Nothing AndAlso item.ProductName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                   (item.Barcode IsNot Nothing AndAlso item.Barcode.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                   (item.CategoryName IsNot Nothing AndAlso item.CategoryName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) Then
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
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub LoadNegativeStock()
            Try
                Dim whId = If(SelectedWarehouse IsNot Nothing, SelectedWarehouse.WarehouseID, 0)
                Dim rows = _service.GetNegativeStockWithRecipes(whId, IncludeAllNegativeTypes)
                NegativeStockItems.Clear()
                For Each r In rows
                    NegativeStockItems.Add(r)
                Next
                NegativeStockCount = NegativeStockItems.Count
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب الأرصدة السالبة")
            End Try
        End Sub

        Private Sub LoadIntegrityAndLog()
            Try
                _allIntegrityIssues = _service.GetRecipeIntegrityAudit()
                IntegrityIssuesCount = _allIntegrityIssues.Count
                ApplyIntegrityFilter()

                Dim logs = _service.GetAuditLog(100)
                AuditLogs.Clear()
                For Each l In logs
                    AuditLogs.Add(l)
                Next
                AuditLogCount = AuditLogs.Count
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل فحص سلامة الوصفات")
            End Try
        End Sub

        Private Sub ApplyIntegrityFilter()
            IntegrityIssues.Clear()
            Dim key = If(SelectedIssueFilter IsNot Nothing, SelectedIssueFilter.Key, "ALL")
            For Each issue In _allIntegrityIssues
                If key = "ALL" OrElse String.Equals(issue.IssueCode, key, StringComparison.OrdinalIgnoreCase) Then
                    IntegrityIssues.Add(issue)
                End If
            Next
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
        Private Sub PickNegativeItemForSwap(item As NegativeStockRecipeItem)
            If item Is Nothing Then Return
            Dim matched = _allIngredientOptions.FirstOrDefault(Function(x) x.ProductID = item.ProductID)
            If matched Is Nothing Then
                matched = New MaintenanceProductOption With {
                    .ProductID = item.ProductID,
                    .ProductName = item.ProductName,
                    .Barcode = item.Barcode,
                    .ProductType = item.ProductType,
                    .UnitName = item.UnitName,
                    .PurchasePrice = item.PurchasePrice
                }
                _allIngredientOptions.Insert(0, matched)
                FilterOldIngredients(String.Empty)
            End If
            _selectedOldIngredient = matched
            OnPropertyChanged(NameOf(SelectedOldIngredient))
            FilterReplacementIngredients(String.Empty)
            SwapPreviewRows.Clear()
            NotifyTab2ActionStates()
            RaiseEvent SyncOldSwapDropdownRequested(Me, EventArgs.Empty)
        End Sub

        Private Sub ExecutePreviewSwap()
            If Not CanPreviewSwapVisible Then Return
            Try
                For Each r In SwapPreviewRows
                    RemoveHandler r.PropertyChanged, AddressOf SwapPreviewRow_PropertyChanged
                Next
                SwapPreviewRows.Clear()

                Dim rows = _service.PreviewIngredientSwap(SelectedOldIngredient.ProductID, SelectedReplacementIngredient.ProductID, SwapConversionRatio)
                For Each r In rows
                    AddHandler r.PropertyChanged, AddressOf SwapPreviewRow_PropertyChanged
                    SwapPreviewRows.Add(r)
                Next

                If SwapPreviewRows.Count = 0 Then
                    Helpers.SnackbarService.ShowWarning($"الصنف ""{SelectedOldIngredient.ProductName}"" غير مستخدم حالياً في أي وصفة.")
                End If
                NotifyTab2ActionStates()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر معاينة استبدال المكوّن")
            End Try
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
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub ExecuteBulkSwap()
            If Not CanExecuteSwapVisible Then Return
            Dim selectedIds = SwapPreviewRows.Where(Function(r) r.IsSelected AndAlso Not r.WouldCreateCycle).Select(Function(r) r.RecipeID).ToList()
            If selectedIds.Count = 0 Then Return

            Dim confirmMsg = $"سيتم استبدال ""{SelectedOldIngredient.ProductName}"" بالصنف ""{SelectedReplacementIngredient.ProductName}"" (معامل تحويل: {SwapConversionRatio:N4}) داخل {selectedIds.Count} وصفة وإعادة احتساب التكاليف تلقائياً." &
                             vbCrLf & vbCrLf & "هل تريد المتابعة؟"
            If Not Errors.SnapMessageService.Confirm(
                    confirmMsg,
                    "تأكيد الاستبدال الذكي لمكوّن الوصفات",
                    Errors.SnapConfirmIntent.Question,
                    "✓ نعم، تنفيذ الاستبدال",
                    "✕ إلغاء") Then
                Return
            End If

            Try
                Dim swappedCount = _service.ExecuteIngredientSwap(
                    SelectedOldIngredient.ProductID,
                    SelectedReplacementIngredient.ProductID,
                    SwapConversionRatio,
                    selectedIds)

                Helpers.SnackbarService.ShowSuccess($"تم استبدال المكوّن بنجاح في {swappedCount} وصفة وتحديث تكاليف التصنيع.")
                SwapPreviewRows.Clear()
                LoadNegativeStock()
                LoadUnassignedItems()
                LoadIntegrityAndLog()
                NotifyTab2ActionStates()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "فشل تنفيذ استبدال المكوّن")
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

        Public Sub RefreshAfterReturnFromRecipe()
            If Not IsProductionModeEnabled Then Return
            LoadAllData()
        End Sub
#End Region
    End Class
End Namespace
