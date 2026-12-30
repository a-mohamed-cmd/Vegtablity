Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Globalization
Imports System.Windows
Imports System.Windows.Data
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace ViewModels
    Public Class QuickProductTypeOption
        Public Property Code As Integer
        Public Property DisplayText As String
    End Class

    Public Class RecipeParentNavState
        Public Property ProductID As Integer
        Public Property ProductName As String
        Public Property WarehouseID As Integer?
    End Class

    Public Class RecipeViewModel
        Inherits BaseViewModel

        Private ReadOnly _recipeService As RecipeService
        Private ReadOnly _productService As ProductService
        Private ReadOnly _warehouseService As Services.WarehouseService
        Private ReadOnly _inventoryService As Services.InventoryService
        Private ReadOnly _settingsService As Services.SettingsService

        Private _suppressTargetFilter As Boolean = False
        Private _suppressIngredientFilter As Boolean = False
        Private _isLoadingRecipeDetails As Boolean = False
        Private _allProducts As New List(Of Product)()
        Private ReadOnly _recipeNavigationStack As New Stack(Of RecipeParentNavState)()
        Private ReadOnly _recipeSearchDebounceTimer As New System.Windows.Threading.DispatcherTimer() With {
            .Interval = TimeSpan.FromMilliseconds(260)
        }

        Public Property Warehouses As ObservableCollection(Of Warehouse)
        Public Property FilteredWarehouses As New ObservableCollection(Of Warehouse)()

        Private _selectedWarehouseID As Integer?
        Public Property SelectedWarehouseID As Integer?
            Get
                Return _selectedWarehouseID
            End Get
            Set(value As Integer?)
                If SetProperty(_selectedWarehouseID, value) Then
                    OnPropertyChanged(NameOf(SelectedWarehouseSummary))
                    OnPropertyChanged(NameOf(SelectedRecipeSummary))
                    If Not _isLoadingRecipeDetails Then
                        LoadRawMaterialProductsForSelectedWarehouse()
                        If SelectedTargetProduct IsNot Nothing Then
                            LoadRecipeDetails(SelectedTargetProduct.ProductID)
                        End If
                    End If
                    NotifyActionButtonStates()
                End If
            End Set
        End Property

        Public Property Recipes As ObservableCollection(Of Recipe)
        Public Property FilteredRecipes As ObservableCollection(Of Recipe)
        Public Property ManufacturedProducts As ObservableCollection(Of Product)

        Private _rawMaterialProducts As ObservableCollection(Of Product)
        Public Property RawMaterialProducts As ObservableCollection(Of Product)
            Get
                Return _rawMaterialProducts
            End Get
            Set(value As ObservableCollection(Of Product))
                SetProperty(_rawMaterialProducts, value)
            End Set
        End Property

        Public Property FilteredManufacturedProducts As ObservableCollection(Of Product)
        Public Property FilteredRawMaterialProducts As ObservableCollection(Of Product)
        Public Property CurrentRecipeDetails As ObservableCollection(Of RecipeDetail)

        Private _detailsView As ICollectionView
        Public Property DetailsView As ICollectionView
            Get
                Return _detailsView
            End Get
            Private Set(value As ICollectionView)
                SetProperty(_detailsView, value)
            End Set
        End Property

        Private _recipeSearchText As String = String.Empty
        Public Property RecipeSearchText As String
            Get
                Return _recipeSearchText
            End Get
            Set(value As String)
                Dim nextVal = If(value, String.Empty)
                If SetProperty(_recipeSearchText, nextVal) Then
                    OnPropertyChanged(NameOf(HasRecipeSearch))
                    ScheduleServerRecipeSearch(immediate:=String.IsNullOrWhiteSpace(nextVal))
                End If
            End Set
        End Property

        Public ReadOnly Property HasRecipeSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(RecipeSearchText)
            End Get
        End Property

        Private _detailSearchText As String = String.Empty
        Public Property DetailSearchText As String
            Get
                Return _detailSearchText
            End Get
            Set(value As String)
                Dim nextVal = If(value, String.Empty)
                If SetProperty(_detailSearchText, nextVal) Then
                    OnPropertyChanged(NameOf(HasDetailSearch))
                    ApplyDetailsSearchFilter()
                End If
            End Set
        End Property

        Public ReadOnly Property HasDetailSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(DetailSearchText)
            End Get
        End Property

        Public ReadOnly Property TotalDetailsCount As Integer
            Get
                If CurrentRecipeDetails Is Nothing Then Return 0
                Return CurrentRecipeDetails.Where(Function(d) d IsNot Nothing AndAlso d.IngredientProductID > 0).Count()
            End Get
        End Property

        Public ReadOnly Property VisibleDetailsCount As Integer
            Get
                If DetailsView Is Nothing Then Return 0
                Dim cnt As Integer = 0
                For Each item In DetailsView
                    Dim det = TryCast(item, RecipeDetail)
                    If det IsNot Nothing AndAlso det.IngredientProductID > 0 Then
                        cnt += 1
                    End If
                Next
                Return cnt
            End Get
        End Property

        Public ReadOnly Property DetailsFilterSummaryText As String
            Get
                If Not HasDetailSearch Then Return String.Empty
                Return $"عرض {VisibleDetailsCount} من {TotalDetailsCount}"
            End Get
        End Property

        Private _isHeaderCardExpanded As Boolean = True
        Public Property IsHeaderCardExpanded As Boolean
            Get
                Return _isHeaderCardExpanded
            End Get
            Set(value As Boolean)
                If SetProperty(_isHeaderCardExpanded, value) Then
                    OnPropertyChanged(NameOf(HeaderToggleIcon))
                End If
            End Set
        End Property

        Public ReadOnly Property HeaderToggleIcon As String
            Get
                Return If(IsHeaderCardExpanded, "▲", "▼")
            End Get
        End Property

        Public ReadOnly Property SelectedWarehouseSummary As String
            Get
                If Not SelectedWarehouseID.HasValue OrElse SelectedWarehouseID.Value <= 0 Then Return "غير محدد"
                Dim wh = Warehouses?.FirstOrDefault(Function(w) w.WarehouseID = SelectedWarehouseID.Value)
                Return If(wh IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(wh.WarehouseName), wh.WarehouseName, $"#{SelectedWarehouseID.Value}")
            End Get
        End Property

        Public ReadOnly Property SelectedRecipeSummary As String
            Get
                Dim prodName = If(SelectedTargetProduct IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(SelectedTargetProduct.ProductName), SelectedTargetProduct.ProductName, "لم يُحدد منتج")
                Return $"📦 {prodName}  •  🏢 {SelectedWarehouseSummary}  •  ⚖ المنتجة: {YieldQty:0.##}"
            End Get
        End Property

        Private _currentRecipeID As Integer = 0
        Public Property CurrentRecipeID As Integer
            Get
                Return _currentRecipeID
            End Get
            Private Set(value As Integer)
                If SetProperty(_currentRecipeID, value) Then
                    OnPropertyChanged(NameOf(IsExistingRecipe))
                    OnPropertyChanged(NameOf(SaveButtonTag))
                    NotifyActionButtonStates()
                End If
            End Set
        End Property

        Public ReadOnly Property IsExistingRecipe As Boolean
            Get
                Return CurrentRecipeID > 0
            End Get
        End Property

        Private _isViewMode As Boolean = False
        Public Property IsViewMode As Boolean
            Get
                Return _isViewMode
            End Get
            Set(value As Boolean)
                If SetProperty(_isViewMode, value) Then
                    OnPropertyChanged(NameOf(IsEditMode))
                    OnPropertyChanged(NameOf(IsEditingLocked))
                    OnPropertyChanged(NameOf(ModeBadgeText))
                    NotifyActionButtonStates()
                End If
            End Set
        End Property

        Public ReadOnly Property IsEditMode As Boolean
            Get
                Return Not IsViewMode
            End Get
        End Property

        Public ReadOnly Property IsEditingLocked As Boolean
            Get
                Return IsViewMode
            End Get
        End Property

        Public ReadOnly Property ModeBadgeText As String
            Get
                If IsViewMode Then
                    Return "👁️ وضع العرض (اضغط على أي صنف للفتح)"
                End If
                Return If(IsExistingRecipe, "✏️ وضع التعديل", "🆕 وصفة جديدة")
            End Get
        End Property

        Public ReadOnly Property CanReturnToParentRecipe As Boolean
            Get
                Return _recipeNavigationStack.Count > 0
            End Get
        End Property

        Public ReadOnly Property ParentRecipeNavigationSummary As String
            Get
                If _recipeNavigationStack.Count = 0 Then Return String.Empty
                Dim parentState = _recipeNavigationStack.Peek()
                Return $"وصفة منتج وسيط  •  متفرعة من الوصفة الرئيسية: {parentState.ProductName}"
            End Get
        End Property

        Private _canReturnToMaintenanceCenter As Boolean = False
        Public Property CanReturnToMaintenanceCenter As Boolean
            Get
                Return _canReturnToMaintenanceCenter
            End Get
            Set(value As Boolean)
                SetProperty(_canReturnToMaintenanceCenter, value)
            End Set
        End Property

        Public ReadOnly Property CanShowEnterEditModeButton As Boolean
            Get
                Return IsExistingRecipe AndAlso IsViewMode AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Public ReadOnly Property CanShowExitEditModeButton As Boolean
            Get
                Return IsExistingRecipe AndAlso Not IsViewMode
            End Get
        End Property

        Public ReadOnly Property SaveButtonTag As String
            Get
                Return If(IsExistingRecipe, "حفظ تعديلات الوصفة", "حفظ الوصفة الجديدة")
            End Get
        End Property

        Private _currentRecipeUserName As String = String.Empty
        Public Property CurrentRecipeUserName As String
            Get
                Return _currentRecipeUserName
            End Get
            Private Set(value As String)
                If SetProperty(_currentRecipeUserName, If(value, String.Empty)) Then
                    OnPropertyChanged(NameOf(HasCurrentUserName))
                End If
            End Set
        End Property

        Public ReadOnly Property HasCurrentUserName As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(CurrentRecipeUserName)
            End Get
        End Property

        Private _targetSearchText As String = ""
        Public Property TargetSearchText As String
            Get
                Return _targetSearchText
            End Get
            Set(value As String)
                If SetProperty(_targetSearchText, value) AndAlso Not _suppressTargetFilter Then
                    FilterManufacturedProducts()
                End If
            End Set
        End Property

        Private _ingredientSearchText As String = ""
        Public Property IngredientSearchText As String
            Get
                Return _ingredientSearchText
            End Get
            Set(value As String)
                If SetProperty(_ingredientSearchText, value) AndAlso Not _suppressIngredientFilter Then
                    FilterRawMaterialProducts()
                End If
            End Set
        End Property

        Private _selectedRecipe As Recipe
        Public Property SelectedRecipe As Recipe
            Get
                Return _selectedRecipe
            End Get
            Set(value As Recipe)
                If SetProperty(_selectedRecipe, value) AndAlso value IsNot Nothing Then
                    LoadRecipeDetails(value.ProductID)
                End If
            End Set
        End Property

        Public Sub ForceLoadRecipe(recipe As Recipe)
            If recipe Is Nothing Then Return
            If CurrentRecipeID = recipe.RecipeID AndAlso SelectedTargetProduct IsNot Nothing AndAlso SelectedTargetProduct.ProductID = recipe.ProductID Then
                Return
            End If
            LoadRecipeDetails(recipe.ProductID)
        End Sub

        Private _selectedTargetProduct As Product
        Public Property SelectedTargetProduct As Product
            Get
                Return _selectedTargetProduct
            End Get
            Set(value As Product)
                If SetProperty(_selectedTargetProduct, value) Then
                    OnPropertyChanged(NameOf(SelectedRecipeSummary))
                    If value IsNot Nothing Then
                        _suppressTargetFilter = True
                        _targetSearchText = value.ProductName
                        OnPropertyChanged(NameOf(TargetSearchText))
                        _suppressTargetFilter = False
                        LoadRecipeDetails(value.ProductID)
                    Else
                        CurrentRecipeID = 0
                    End If
                    NotifyActionButtonStates()
                End If
            End Set
        End Property

        Private _selectedIngredientToAdd As Product
        Public Property SelectedIngredientToAdd As Product
            Get
                Return _selectedIngredientToAdd
            End Get
            Set(value As Product)
                If SetProperty(_selectedIngredientToAdd, value) Then
                    If value IsNot Nothing Then
                        _suppressIngredientFilter = True
                        _ingredientSearchText = value.ProductName
                        OnPropertyChanged(NameOf(IngredientSearchText))
                        _suppressIngredientFilter = False
                    End If
                End If
            End Set
        End Property

        Private _ingredientQtyToAdd As Decimal = 1.0D
        Public Property IngredientQtyToAdd As Decimal
            Get
                Return _ingredientQtyToAdd
            End Get
            Set(value As Decimal)
                SetProperty(_ingredientQtyToAdd, value)
            End Set
        End Property

        Private _notes As String
        Public Property Notes As String
            Get
                Return _notes
            End Get
            Set(value As String)
                SetProperty(_notes, value)
            End Set
        End Property

        Private _yieldQty As Decimal = 1D
        Public Property YieldQty As Decimal
            Get
                Return _yieldQty
            End Get
            Set(value As Decimal)
                If SetProperty(_yieldQty, value) Then
                    OnPropertyChanged(NameOf(SelectedRecipeSummary))
                    CalculateTotalCost()
                    NotifyActionButtonStates()
                End If
            End Set
        End Property

        Private _batchTotalCost As Decimal
        Public Property BatchTotalCost As Decimal
            Get
                Return _batchTotalCost
            End Get
            Set(value As Decimal)
                SetProperty(_batchTotalCost, value)
            End Set
        End Property

        Private _totalRecipeCost As Decimal
        Public Property TotalRecipeCost As Decimal
            Get
                Return _totalRecipeCost
            End Get
            Set(value As Decimal)
                SetProperty(_totalRecipeCost, value)
            End Set
        End Property

        Private _currencySymbol As String = "د.أ"
        Public Property CurrencySymbol As String
            Get
                Return _currencySymbol
            End Get
            Set(value As String)
                SetProperty(_currencySymbol, value)
            End Set
        End Property

        ' Pagination (10 records per page)
        Private _currentPage As Integer = 1
        Public Property CurrentPage As Integer
            Get
                Return _currentPage
            End Get
            Set(value As Integer)
                SetProperty(_currentPage, value)
            End Set
        End Property

        Public Const PageSize As Integer = 10

        Private _totalRecords As Integer = 0
        Public Property TotalRecords As Integer
            Get
                Return _totalRecords
            End Get
            Set(value As Integer)
                SetProperty(_totalRecords, value)
            End Set
        End Property

        Public ReadOnly Property TotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(TotalRecords / CDbl(PageSize))))
            End Get
        End Property

        Public ReadOnly Property HasPreviousPage As Boolean
            Get
                Return CurrentPage > 1
            End Get
        End Property

        Public ReadOnly Property HasNextPage As Boolean
            Get
                Return CurrentPage < TotalPages
            End Get
        End Property

        Public ReadOnly Property PageInfo As String
            Get
                Return $"صفحة {CurrentPage} من {TotalPages} (إجمالي: {TotalRecords})"
            End Get
        End Property

        ' Dynamic Visibility Properties (Rule 7.7)
        Public ReadOnly Property CanShowNewButton As Boolean
            Get
                Return CanNewRecipe()
            End Get
        End Property

        Public ReadOnly Property CanShowAddItemButton As Boolean
            Get
                Return CanAddIngredient()
            End Get
        End Property

        Public ReadOnly Property CanShowSaveButton As Boolean
            Get
                Return CanSaveRecipe()
            End Get
        End Property

        Public ReadOnly Property CanShowExportButtons As Boolean
            Get
                Return CanExportRecipe()
            End Get
        End Property

        Public ReadOnly Property CanShowDeleteButton As Boolean
            Get
                Return CanDeleteRecipe()
            End Get
        End Property

        Public ReadOnly Property CanShowQuickAddProductButton As Boolean
            Get
                Return Not IsViewMode AndAlso
                       (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        ' === Quick Add Product Floating Dialog Properties ===
        Public Property QuickProductTypes As ObservableCollection(Of QuickProductTypeOption)
        Public Property FilteredQuickProductTypes As ObservableCollection(Of QuickProductTypeOption)
        Public Property QuickCategories As ObservableCollection(Of Category)
        Public Property FilteredQuickCategories As ObservableCollection(Of Category)
        Public Property QuickUnits As ObservableCollection(Of Unit)
        Public Property FilteredQuickUnits As ObservableCollection(Of Unit)

        Private _quickTargetRecipeRow As RecipeDetail

        Private _isQuickAddModalOpen As Boolean
        Public Property IsQuickAddModalOpen As Boolean
            Get
                Return _isQuickAddModalOpen
            End Get
            Set(value As Boolean)
                SetProperty(_isQuickAddModalOpen, value)
            End Set
        End Property

        Private _quickProductName As String
        Public Property QuickProductName As String
            Get
                Return _quickProductName
            End Get
            Set(value As String)
                If SetProperty(_quickProductName, value) Then
                    OnPropertyChanged(NameOf(CanSaveQuickProductVisible))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Private _quickProductNameEn As String
        Public Property QuickProductNameEn As String
            Get
                Return _quickProductNameEn
            End Get
            Set(value As String)
                SetProperty(_quickProductNameEn, value)
            End Set
        End Property

        Private _quickBarcode As String
        Public Property QuickBarcode As String
            Get
                Return _quickBarcode
            End Get
            Set(value As String)
                SetProperty(_quickBarcode, value)
            End Set
        End Property

        Private _selectedQuickProductType As QuickProductTypeOption
        Public Property SelectedQuickProductType As QuickProductTypeOption
            Get
                Return _selectedQuickProductType
            End Get
            Set(value As QuickProductTypeOption)
                If SetProperty(_selectedQuickProductType, value) Then
                    OnPropertyChanged(NameOf(CanSaveQuickProductVisible))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Private _selectedQuickCategory As Category
        Public Property SelectedQuickCategory As Category
            Get
                Return _selectedQuickCategory
            End Get
            Set(value As Category)
                SetProperty(_selectedQuickCategory, value)
            End Set
        End Property

        Private _selectedQuickUnit As Unit
        Public Property SelectedQuickUnit As Unit
            Get
                Return _selectedQuickUnit
            End Get
            Set(value As Unit)
                SetProperty(_selectedQuickUnit, value)
            End Set
        End Property

        Private _quickPurchasePrice As Decimal
        Public Property QuickPurchasePrice As Decimal
            Get
                Return _quickPurchasePrice
            End Get
            Set(value As Decimal)
                If SetProperty(_quickPurchasePrice, value) Then
                    OnPropertyChanged(NameOf(CanSaveQuickProductVisible))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Private _quickSalePrice As Decimal
        Public Property QuickSalePrice As Decimal
            Get
                Return _quickSalePrice
            End Get
            Set(value As Decimal)
                If SetProperty(_quickSalePrice, value) Then
                    OnPropertyChanged(NameOf(CanSaveQuickProductVisible))
                    CommandManager.InvalidateRequerySuggested()
                End If
            End Set
        End Property

        Private _quickAlertQty As Decimal
        Public Property QuickAlertQty As Decimal
            Get
                Return _quickAlertQty
            End Get
            Set(value As Decimal)
                SetProperty(_quickAlertQty, value)
            End Set
        End Property

        Public ReadOnly Property CanSaveQuickProductVisible As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(QuickProductName) AndAlso
                       SelectedQuickProductType IsNot Nothing AndAlso
                       QuickPurchasePrice >= 0D AndAlso
                       QuickSalePrice >= 0D
            End Get
        End Property

        Public Property OpenQuickAddProductCommand As ICommand
        Public Property CloseQuickAddProductCommand As ICommand
        Public Property SaveQuickProductCommand As ICommand
        Public Property GenerateQuickBarcodeCommand As ICommand
        Public Property EnterEditModeCommand As ICommand
        Public Property ExitEditModeCommand As ICommand
        Public Property ReturnToParentRecipeCommand As ICommand
        Public Property InspectIngredientCommand As ICommand
        Public Property ReturnToMaintenanceCommand As ICommand

        Public Event QuickAddModalOpened As EventHandler
        Public Event RequestOpenProductCard As EventHandler(Of (ProductID As Integer, ProductName As String, Barcode As String))
        Public Event RequestReturnToMaintenance As EventHandler

        ' Commands
        Public Property AddIngredientCommand As ICommand
        Public Property RemoveIngredientCommand As ICommand
        Public Property SaveRecipeCommand As ICommand
        Public Property DeleteRecipeCommand As ICommand
        Public Property NewRecipeCommand As ICommand
        Public Property RefreshCommand As ICommand
        Public Property ExportPdfCommand As ICommand
        Public Property ExportCsvCommand As ICommand
        Public Property PrintCardCommand As ICommand
        Public Property ClearRecipeSearchCommand As ICommand
        Public Property ClearDetailSearchCommand As ICommand
        Public Property ToggleHeaderCardCommand As ICommand
        Public Property NextPageCommand As ICommand
        Public Property PreviousPageCommand As ICommand
        Public Property FirstPageCommand As ICommand
        Public Property LastPageCommand As ICommand

        ''' <summary>Fired to display a Snackbar notification</summary>
        Public Event RequestSnackbar As Action(Of String)

        ''' <summary>Fired after a recipe is loaded — carries (productID, productName)</summary>
        Public Event RecipeLoaded As EventHandler(Of (productID As Integer, productName As String))

        Public Sub New()
            _recipeService = New RecipeService()
            _productService = New ProductService()
            _warehouseService = New Services.WarehouseService()
            _inventoryService = New Services.InventoryService()
            _settingsService = New Services.SettingsService()

            QuickProductTypes = New ObservableCollection(Of QuickProductTypeOption) From {
                New QuickProductTypeOption With {.Code = 0, .DisplayText = "مادة خام / أولية (0)"},
                New QuickProductTypeOption With {.Code = 1, .DisplayText = "صنف عادي (1)"},
                New QuickProductTypeOption With {.Code = 3, .DisplayText = "منتج وسيط (3)"}
            }
            FilteredQuickProductTypes = New ObservableCollection(Of QuickProductTypeOption)(QuickProductTypes)
            QuickCategories = New ObservableCollection(Of Category)()
            FilteredQuickCategories = New ObservableCollection(Of Category)()
            QuickUnits = New ObservableCollection(Of Unit)()
            FilteredQuickUnits = New ObservableCollection(Of Unit)()

            Warehouses = New ObservableCollection(Of Warehouse)()
            Recipes = New ObservableCollection(Of Recipe)()
            FilteredRecipes = New ObservableCollection(Of Recipe)()
            ManufacturedProducts = New ObservableCollection(Of Product)()
            RawMaterialProducts = New ObservableCollection(Of Product)()
            FilteredManufacturedProducts = New ObservableCollection(Of Product)()
            FilteredRawMaterialProducts = New ObservableCollection(Of Product)()
            CurrentRecipeDetails = New ObservableCollection(Of RecipeDetail)()

            AddIngredientCommand = New RelayCommand(AddressOf AddIngredient, AddressOf CanAddIngredient)
            RemoveIngredientCommand = New RelayCommand(AddressOf RemoveIngredient)
            SaveRecipeCommand = New RelayCommand(AddressOf SaveRecipe, AddressOf CanSaveRecipe)
            DeleteRecipeCommand = New RelayCommand(AddressOf DeleteRecipe, AddressOf CanDeleteRecipe)
            NewRecipeCommand = New RelayCommand(AddressOf ResetForm, AddressOf CanNewRecipe)
            RefreshCommand = New RelayCommand(AddressOf LoadAllRecipes)
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, AddressOf CanExportRecipe)
            ExportCsvCommand = New RelayCommand(AddressOf ExecuteExportCsv, AddressOf CanExportRecipe)
            PrintCardCommand = New RelayCommand(AddressOf ExecutePrintCard, AddressOf CanExecutePrintCard)
            ClearRecipeSearchCommand = New RelayCommand(Sub(o) RecipeSearchText = String.Empty, Function(o) HasRecipeSearch)
            AddHandler _recipeSearchDebounceTimer.Tick, AddressOf OnRecipeSearchDebounceTick
            ClearDetailSearchCommand = New RelayCommand(Sub(o) DetailSearchText = String.Empty, Function(o) HasDetailSearch)
            ToggleHeaderCardCommand = New RelayCommand(Sub(o) IsHeaderCardExpanded = Not IsHeaderCardExpanded)
            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            FirstPageCommand = New RelayCommand(AddressOf GoToFirstPage, Function() HasPreviousPage)
            LastPageCommand = New RelayCommand(AddressOf GoToLastPage, Function() HasNextPage)
            OpenQuickAddProductCommand = New RelayCommand(Sub(o) ExecuteOpenQuickAddProduct(TryCast(o, RecipeDetail)), Function(o) CanShowQuickAddProductButton)
            CloseQuickAddProductCommand = New RelayCommand(Sub(o) IsQuickAddModalOpen = False)
            GenerateQuickBarcodeCommand = New RelayCommand(Sub(o) QuickBarcode = "ING" & DateTime.Now.ToString("yyMMddHHmmss"))
            SaveQuickProductCommand = New RelayCommand(Sub(o) ExecuteSaveQuickProduct(), Function(o) CanSaveQuickProductVisible)
            EnterEditModeCommand = New RelayCommand(Sub(o) IsViewMode = False, Function(o) CanShowEnterEditModeButton)
            ExitEditModeCommand = New RelayCommand(AddressOf ExecuteExitEditMode, Function(o) CanShowExitEditModeButton)
            ReturnToParentRecipeCommand = New RelayCommand(AddressOf ExecuteReturnToParentRecipe, Function(o) CanReturnToParentRecipe)
            InspectIngredientCommand = New RelayCommand(Sub(o) ExecuteInspectIngredient(TryCast(o, RecipeDetail)))
            ReturnToMaintenanceCommand = New RelayCommand(Sub(o) RaiseEvent RequestReturnToMaintenance(Me, EventArgs.Empty), Function(o) CanReturnToMaintenanceCenter)

            LoadPermissions("Recipes")
            CurrentRecipeUserName = ResolveCurrentUserDisplayName()
            RefreshDetailsViewSource()
            LoadInitialData()
            NotifyActionButtonStates()
        End Sub

        Private Shared Function ResolveCurrentUserDisplayName() As String
            If Services.Session.CurrentUser Is Nothing Then Return "النظام"
            If Not String.IsNullOrWhiteSpace(Services.Session.CurrentUser.FullName) Then
                Return Services.Session.CurrentUser.FullName.Trim()
            End If
            If Not String.IsNullOrWhiteSpace(Services.Session.CurrentUser.Username) Then
                Return Services.Session.CurrentUser.Username.Trim()
            End If
            Return "النظام"
        End Function

        Private Function CanAddOrEditPermission() As Boolean
            If CurrentPermissions Is Nothing Then Return True
            Return If(IsExistingRecipe, CurrentPermissions.CanEdit, CurrentPermissions.CanAdd)
        End Function

        Private Function CanNewRecipe() As Boolean
            Return CurrentPermissions Is Nothing OrElse CurrentPermissions.CanAdd
        End Function

        Private Function CanAddIngredient() As Boolean
            Return Not IsViewMode AndAlso
                   SelectedTargetProduct IsNot Nothing AndAlso
                   SelectedWarehouseID.GetValueOrDefault() > 0 AndAlso
                   CanAddOrEditPermission()
        End Function

        Private Function HasValidIngredients() As Boolean
            Return CurrentRecipeDetails IsNot Nothing AndAlso
                   CurrentRecipeDetails.Any(Function(d) d IsNot Nothing AndAlso d.IngredientProductID > 0 AndAlso d.Qty > 0D)
        End Function

        Private Function CanSaveRecipe() As Boolean
            Return Not IsViewMode AndAlso
                   SelectedTargetProduct IsNot Nothing AndAlso
                   SelectedWarehouseID.GetValueOrDefault() > 0 AndAlso
                   YieldQty > 0D AndAlso
                   HasValidIngredients() AndAlso
                   CanAddOrEditPermission()
        End Function

        Private Function CanExportRecipe() As Boolean
            Return IsExistingRecipe AndAlso
                   SelectedTargetProduct IsNot Nothing AndAlso
                   (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
        End Function

        Private Function CanDeleteRecipe() As Boolean
            Return Not IsViewMode AndAlso
                   IsExistingRecipe AndAlso
                   (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanDelete)
        End Function

        Private Sub NotifyActionButtonStates()
            OnPropertyChanged(NameOf(CanShowNewButton))
            OnPropertyChanged(NameOf(CanShowAddItemButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowExportButtons))
            OnPropertyChanged(NameOf(CanShowDeleteButton))
            OnPropertyChanged(NameOf(CanShowQuickAddProductButton))
            OnPropertyChanged(NameOf(CanShowEnterEditModeButton))
            OnPropertyChanged(NameOf(CanShowExitEditModeButton))
            OnPropertyChanged(NameOf(CanReturnToParentRecipe))
            OnPropertyChanged(NameOf(ParentRecipeNavigationSummary))
            OnPropertyChanged(NameOf(ModeBadgeText))
            OnPropertyChanged(NameOf(TotalDetailsCount))
            OnPropertyChanged(NameOf(VisibleDetailsCount))
            OnPropertyChanged(NameOf(DetailsFilterSummaryText))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub LoadInitialData()
            Try
                Try
                    Dim settingsSvc As New Services.SettingsService()
                    Dim companyInfo = settingsSvc.GetCompanyInfo()
                    If companyInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(companyInfo.CurrencySymbol) Then
                        If companyInfo.CurrencySymbol.Contains("/") Then
                            CurrencySymbol = companyInfo.CurrencySymbol.Split("/"c)(0).Trim()
                        Else
                            CurrencySymbol = companyInfo.CurrencySymbol.Trim()
                        End If
                    End If
                Catch
                End Try

                Try
                    Dim wList = _warehouseService.GetAllWarehouses()
                    Warehouses.Clear()
                    For Each w In wList
                        Warehouses.Add(w)
                    Next
                    If Warehouses.Any() AndAlso Not SelectedWarehouseID.HasValue Then
                        SelectedWarehouseID = Warehouses.First().WarehouseID
                    End If
                    ApplyWarehouseFilter(String.Empty)
                Catch
                End Try

                _allProducts = If(_productService.GetAllProducts(), New List(Of Product)())
                RawMaterialProducts.Clear()

                RefreshManufacturedProducts()
                LoadRawMaterialProductsForSelectedWarehouse()
                LoadAllRecipes()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل بيانات الأصناف والوصفات")
            End Try
        End Sub

        Private Sub RefreshManufacturedProducts()
            ManufacturedProducts.Clear()
            Dim mProducts = _productService.GetProductsForRecipeTarget(SelectedWarehouseID)
            For Each p In mProducts
                ManufacturedProducts.Add(p)
            Next
            FilterManufacturedProducts()
        End Sub

        Public Sub ApplyWarehouseFilter(query As String)
            FilteredWarehouses.Clear()
            For Each w In Services.WarehouseService.FilterWarehouses(Warehouses, query)
                FilteredWarehouses.Add(w)
            Next
        End Sub

        Private Sub LoadRawMaterialProductsForSelectedWarehouse()
            Try
                Dim rProducts = _productService.GetProductsForRecipeIngredients(SelectedWarehouseID)
                RawMaterialProducts = New ObservableCollection(Of Product)(If(rProducts, New List(Of Product)()))
                FilterRawMaterialProducts()
            Catch
            End Try
        End Sub

        Private Sub FilterManufacturedProducts()
            ApplyManufacturedFilter(TargetSearchText)
        End Sub

        ''' <summary>Called by SearchableDropdown.SearchChanged event to filter ManufacturedProducts</summary>
        Public Sub ApplyManufacturedFilter(query As String)
            FilteredManufacturedProducts.Clear()
            Dim q = NormalizeSearchText(query).ToLowerInvariant()

            For Each p In ManufacturedProducts
                If String.IsNullOrWhiteSpace(q) OrElse
                   (p.ProductName IsNot Nothing AndAlso p.ProductName.ToLowerInvariant().Contains(q)) OrElse
                   (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.ToLowerInvariant().Contains(q)) OrElse
                   (p.Barcode IsNot Nothing AndAlso p.Barcode.ToLowerInvariant().Contains(q)) Then
                    FilteredManufacturedProducts.Add(p)
                End If
            Next
        End Sub

        Private Sub FilterRawMaterialProducts()
            FilteredRawMaterialProducts.Clear()
            Dim query = NormalizeSearchText(IngredientSearchText).ToLowerInvariant()

            For Each p In RawMaterialProducts
                If String.IsNullOrWhiteSpace(query) OrElse
                   (p.ProductName IsNot Nothing AndAlso p.ProductName.ToLowerInvariant().Contains(query)) OrElse
                   (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.ToLowerInvariant().Contains(query)) OrElse
                   (p.Barcode IsNot Nothing AndAlso p.Barcode.ToLowerInvariant().Contains(query)) Then
                    FilteredRawMaterialProducts.Add(p)
                End If
            Next
        End Sub

        Private Sub ScheduleServerRecipeSearch(immediate As Boolean)
            _recipeSearchDebounceTimer.Stop()
            If immediate Then
                CurrentPage = 1
                LoadAllRecipes()
            Else
                _recipeSearchDebounceTimer.Start()
            End If
        End Sub

        Private Sub OnRecipeSearchDebounceTick(sender As Object, e As EventArgs)
            _recipeSearchDebounceTimer.Stop()
            CurrentPage = 1
            LoadAllRecipes()
        End Sub

        Private Sub LoadAllRecipes()
            Try
                Dim queryText = NormalizeSearchText(RecipeSearchText)
                Dim result = _recipeService.GetRecipesPaged(_currentPage, PageSize, queryText)
                Dim canPrintPerm = (CurrentPermissions Is Nothing OrElse CurrentPermissions.CanPrint)
                Recipes.Clear()
                If result.Data IsNot Nothing Then
                    For Each r In result.Data
                        r.CanUserPrintPermission = canPrintPerm
                        Recipes.Add(r)
                    Next
                End If
                _totalRecords = result.TotalCount
                If _currentPage > TotalPages Then
                    _currentPage = TotalPages
                End If
                NotifyPaginationChanged()
                FilterRecipes()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب الوصفات")
            End Try
        End Sub

        Private Sub NotifyPaginationChanged()
            OnPropertyChanged(NameOf(CurrentPage))
            OnPropertyChanged(NameOf(TotalRecords))
            OnPropertyChanged(NameOf(TotalPages))
            OnPropertyChanged(NameOf(HasPreviousPage))
            OnPropertyChanged(NameOf(HasNextPage))
            OnPropertyChanged(NameOf(PageInfo))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Public Sub GoToNextPage()
            If HasNextPage Then
                CurrentPage += 1
                LoadAllRecipes()
            End If
        End Sub

        Public Sub GoToPreviousPage()
            If HasPreviousPage Then
                CurrentPage -= 1
                LoadAllRecipes()
            End If
        End Sub

        Public Sub GoToFirstPage()
            If CurrentPage <> 1 Then
                CurrentPage = 1
                LoadAllRecipes()
            End If
        End Sub

        Public Sub GoToLastPage()
            If CurrentPage <> TotalPages Then
                CurrentPage = TotalPages
                LoadAllRecipes()
            End If
        End Sub

        Private Shared Function NormalizeSearchText(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return String.Empty
            Dim sb As New System.Text.StringBuilder(raw.Length)
            For Each ch In raw.Trim()
                Select Case ch
                    Case "٠"c, "۰"c : sb.Append("0"c)
                    Case "١"c, "۱"c : sb.Append("1"c)
                    Case "٢"c, "۲"c : sb.Append("2"c)
                    Case "٣"c, "۳"c : sb.Append("3"c)
                    Case "٤"c, "۴"c : sb.Append("4"c)
                    Case "٥"c, "۵"c : sb.Append("5"c)
                    Case "٦"c, "۶"c : sb.Append("6"c)
                    Case "٧"c, "۷"c : sb.Append("7"c)
                    Case "٨"c, "۸"c : sb.Append("8"c)
                    Case "٩"c, "۹"c : sb.Append("9"c)
                    Case "٫"c : sb.Append("."c)
                    Case Else : sb.Append(ch)
                End Select
            Next
            Return sb.ToString()
        End Function

        Public Sub FilterRecipes()
            FilteredRecipes.Clear()
            Dim normalizedQuery = NormalizeSearchText(RecipeSearchText)
            Dim terms = normalizedQuery.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)

            For Each r In Recipes
                If terms.Length = 0 Then
                    FilteredRecipes.Add(r)
                    Continue For
                End If

                Dim haystack = String.Join(" ",
                    r.RecipeID.ToString(CultureInfo.InvariantCulture),
                    r.ProductID.ToString(CultureInfo.InvariantCulture),
                    If(r.ProductName, String.Empty),
                    If(r.Barcode, String.Empty),
                    If(r.WarehouseName, String.Empty),
                    If(r.DisplayUserName, String.Empty))

                Dim allMatched As Boolean = True
                For Each term In terms
                    If haystack.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 Then
                        allMatched = False
                        Exit For
                    End If
                Next

                If allMatched Then
                    FilteredRecipes.Add(r)
                End If
            Next
        End Sub

        Public Sub RefreshDetailsViewSource()
            If CurrentRecipeDetails IsNot Nothing Then
                Dim view = CollectionViewSource.GetDefaultView(CurrentRecipeDetails)
                view.Filter = AddressOf FilterDetailItem
                DetailsView = view
            Else
                DetailsView = Nothing
            End If
            ApplyDetailsSearchFilter()
        End Sub

        Private Sub ApplyDetailsSearchFilter()
            If DetailsView IsNot Nothing Then
                DetailsView.Refresh()
            End If
            NotifyActionButtonStates()
        End Sub

        Private Function FilterDetailItem(obj As Object) As Boolean
            Dim detail = TryCast(obj, RecipeDetail)
            If detail Is Nothing Then Return False

            Dim normalizedQuery = NormalizeSearchText(DetailSearchText)
            If String.IsNullOrWhiteSpace(normalizedQuery) Then Return True

            ' إبقاء الأسطر الفارغة المضافة حديثاً ظاهرة لسهولة الإدخال المباشر
            If detail.IngredientProductID <= 0 AndAlso
               String.IsNullOrWhiteSpace(detail.IngredientBarcode) AndAlso
               String.IsNullOrWhiteSpace(detail.IngredientName) Then
                Return True
            End If

            Dim terms = normalizedQuery.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
            If terms.Length = 0 Then Return True

            Dim rowIndexText = String.Join(" ",
                detail.IngredientProductID.ToString(CultureInfo.InvariantCulture),
                If(detail.IngredientBarcode, String.Empty),
                If(detail.IngredientName, String.Empty),
                If(detail.UnitName, String.Empty),
                detail.Qty.ToString("0.####", CultureInfo.InvariantCulture),
                detail.PerUnitQty.ToString("0.####", CultureInfo.InvariantCulture),
                detail.UnitCost.ToString("0.###", CultureInfo.InvariantCulture),
                detail.LineCost.ToString("0.###", CultureInfo.InvariantCulture))

            For Each term In terms
                If rowIndexText.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 Then
                    Return False
                End If
            Next
            Return True
        End Function

        Private Sub SetSelectedTargetProductSilently(product As Product)
            SetProperty(_selectedTargetProduct, product, NameOf(SelectedTargetProduct))
            _suppressTargetFilter = True
            _targetSearchText = If(product?.ProductName, String.Empty)
            OnPropertyChanged(NameOf(TargetSearchText))
            OnPropertyChanged(NameOf(SelectedRecipeSummary))
            _suppressTargetFilter = False
        End Sub

        Private Sub LoadRecipeDetails(productID As Integer,
                                      Optional preserveNavStack As Boolean = False,
                                      Optional overrideWarehouseID As Integer? = Nothing)
            Try
                If Not preserveNavStack AndAlso _recipeNavigationStack.Count > 0 Then
                    _recipeNavigationStack.Clear()
                    OnPropertyChanged(NameOf(CanReturnToParentRecipe))
                    OnPropertyChanged(NameOf(ParentRecipeNavigationSummary))
                End If

                If overrideWarehouseID.HasValue AndAlso overrideWarehouseID.Value > 0 AndAlso
                   Warehouses.Any(Function(w) w.WarehouseID = overrideWarehouseID.Value) AndAlso
                   SelectedWarehouseID.GetValueOrDefault() <> overrideWarehouseID.Value Then
                    _isLoadingRecipeDetails = True
                    Try
                        SelectedWarehouseID = overrideWarehouseID.Value
                        LoadRawMaterialProductsForSelectedWarehouse()
                    Finally
                        _isLoadingRecipeDetails = False
                    End Try
                End If

                Dim r = _recipeService.GetRecipeByProduct(productID, SelectedWarehouseID)
                If r Is Nothing AndAlso SelectedWarehouseID.HasValue Then
                    r = _recipeService.GetRecipeByProduct(productID, Nothing)
                End If
                If r IsNot Nothing AndAlso r.WarehouseID.HasValue AndAlso r.WarehouseID.Value > 0 AndAlso
                   (Not SelectedWarehouseID.HasValue OrElse SelectedWarehouseID.Value <> r.WarehouseID.Value) AndAlso
                   Warehouses.Any(Function(w) w.WarehouseID = r.WarehouseID.Value) Then
                    _isLoadingRecipeDetails = True
                    Try
                        SelectedWarehouseID = r.WarehouseID.Value
                        LoadRawMaterialProductsForSelectedWarehouse()
                    Finally
                        _isLoadingRecipeDetails = False
                    End Try
                    r = _recipeService.GetRecipeByProduct(productID, SelectedWarehouseID)
                End If
                CurrentRecipeDetails.Clear()

                If r IsNot Nothing Then
                    Notes = r.Notes
                    YieldQty = If(r.YieldQty > 0D, r.YieldQty, 1D)
                    CurrentRecipeID = r.RecipeID
                    CurrentRecipeUserName = If(Not String.IsNullOrWhiteSpace(r.UserName),
                                               r.UserName,
                                               If(SelectedRecipe IsNot Nothing AndAlso SelectedRecipe.RecipeID = r.RecipeID, SelectedRecipe.DisplayUserName, "النظام"))
                    If r.Details IsNot Nothing Then
                        For Each d In r.Details
                            CurrentRecipeDetails.Add(d)
                        Next
                    End If
                    IsViewMode = True
                Else
                    Notes = String.Empty
                    YieldQty = 1D
                    CurrentRecipeID = 0
                    CurrentRecipeUserName = ResolveCurrentUserDisplayName()
                    IsViewMode = False
                End If

                ' Resolve target product across un-reciped candidates, full product catalog, or recipe header
                Dim matchedProduct As Product = Nothing
                If _selectedTargetProduct IsNot Nothing AndAlso _selectedTargetProduct.ProductID = productID Then
                    matchedProduct = _selectedTargetProduct
                End If
                If matchedProduct Is Nothing Then
                    matchedProduct = ManufacturedProducts.FirstOrDefault(Function(p) p.ProductID = productID)
                End If
                If matchedProduct Is Nothing AndAlso _allProducts IsNot Nothing Then
                    matchedProduct = _allProducts.FirstOrDefault(Function(p) p.ProductID = productID)
                End If
                If matchedProduct Is Nothing Then
                    Dim fallbackName = If(Not String.IsNullOrWhiteSpace(r?.ProductName), r.ProductName, If(SelectedRecipe IsNot Nothing AndAlso SelectedRecipe.ProductID = productID, SelectedRecipe.ProductName, String.Empty))
                    If Not String.IsNullOrWhiteSpace(fallbackName) Then
                        matchedProduct = New Product With {
                            .ProductID = productID,
                            .ProductName = fallbackName,
                            .Barcode = If(SelectedRecipe IsNot Nothing AndAlso SelectedRecipe.ProductID = productID, SelectedRecipe.Barcode, Nothing),
                            .ProductType = If(SelectedRecipe IsNot Nothing AndAlso SelectedRecipe.ProductID = productID, SelectedRecipe.ProductType, 2)
                        }
                    End If
                End If

                SetSelectedTargetProductSilently(matchedProduct)
                _detailSearchText = String.Empty
                OnPropertyChanged(NameOf(DetailSearchText))
                OnPropertyChanged(NameOf(HasDetailSearch))
                RefreshDetailsViewSource()
                CalculateTotalCost()

                Dim name = If(matchedProduct?.ProductName, If(r?.ProductName, String.Empty))
                RaiseEvent RecipeLoaded(Me, (productID, If(name, String.Empty)))
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب تفاصيل الوصفة")
            End Try
        End Sub

        Private Sub AddIngredient(parameter As Object)
            If Not CanAddIngredient() Then Return
            Dim newDetail As New RecipeDetail With {
                .IngredientProductID = 0,
                .IngredientName = String.Empty,
                .IngredientBarcode = String.Empty,
                .UnitName = String.Empty,
                .Qty = 1,
                .UnitCost = 0,
                .LineCost = 0
            }
            CurrentRecipeDetails.Add(newDetail)
            RefreshDetailsViewSource()
            CalculateTotalCost()
        End Sub

        Private Sub RemoveIngredient(parameter As Object)
            Dim detail = TryCast(parameter, RecipeDetail)
            If detail IsNot Nothing Then
                CurrentRecipeDetails.Remove(detail)
                RefreshDetailsViewSource()
                CalculateTotalCost()
            End If
        End Sub

        Public Sub CalculateTotalCost()
            Dim sum As Decimal = 0D
            Dim safeYield As Decimal = If(YieldQty > 0D, YieldQty, 0D)
            For Each d In CurrentRecipeDetails
                d.LineCost = d.Qty * d.UnitCost
                d.PerUnitQty = If(safeYield > 0D, Math.Round(d.Qty / safeYield, 6, MidpointRounding.AwayFromZero), 0D)
                sum += d.LineCost
            Next
            BatchTotalCost = Math.Round(sum, 3, MidpointRounding.AwayFromZero)
            TotalRecipeCost = If(safeYield > 0D, Math.Round(sum / safeYield, 3, MidpointRounding.AwayFromZero), 0D)
            NotifyActionButtonStates()
        End Sub

        Private Sub SaveRecipe(parameter As Object)
            If SelectedTargetProduct Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Recipe.SelectProductForSave, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If

            If YieldQty <= 0D Then
                Errors.SnapMessageService.ShowWarning("يجب إدخال الكمية المنتجة من الوصفة بقيمة أكبر من صفر.", Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If

            Dim emptyRows = CurrentRecipeDetails.Where(
                Function(d) d.IngredientProductID <= 0 OrElse d.Qty <= 0 OrElse
                            (String.IsNullOrWhiteSpace(d.IngredientBarcode) AndAlso String.IsNullOrWhiteSpace(d.IngredientName))
            ).ToList()

            For Each row In emptyRows
                CurrentRecipeDetails.Remove(row)
            Next

            CalculateTotalCost()

            If CurrentRecipeDetails.Count = 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Recipe.SelectRawMaterial, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If

            Try
                Dim recipeID = _recipeService.SaveRecipe(SelectedTargetProduct.ProductID, Notes, CurrentRecipeDetails.ToList(), SelectedWarehouseID, YieldQty)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.Recipe.SavedSuccess, Errors.SystemMessages.Recipe.SaveTitle)

                RefreshManufacturedProducts()
                LoadAllRecipes()
                Dim saved = Recipes.FirstOrDefault(Function(r) r.RecipeID = recipeID)
                If saved IsNot Nothing Then
                    SetProperty(_selectedRecipe, saved, NameOf(SelectedRecipe))
                End If
                LoadRecipeDetails(SelectedTargetProduct.ProductID, preserveNavStack:=True)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Recipe.SaveError)
            End Try
        End Sub

        Private Sub DeleteRecipe(parameter As Object)
            Dim targetRecipeID = CurrentRecipeID
            If targetRecipeID <= 0 AndAlso SelectedRecipe IsNot Nothing Then
                targetRecipeID = SelectedRecipe.RecipeID
            End If
            If targetRecipeID <= 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Recipe.SelectToDelete, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If

            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Recipe.ConfirmDeleteMessage, Errors.SystemMessages.Recipe.ConfirmDeleteTitle, Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _recipeService.DeleteRecipe(targetRecipeID)
                    Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.Recipe.DeletedSuccess, Errors.SystemMessages.Common.DefaultSuccessTitle)
                    ResetForm(Nothing)
                    RefreshManufacturedProducts()
                    LoadAllRecipes()
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Recipe.DeleteError)
                End Try
            End If
        End Sub

        Private Sub ResetForm(parameter As Object)
            _recipeNavigationStack.Clear()
            IsViewMode = False
            SetProperty(_selectedRecipe, Nothing, NameOf(SelectedRecipe))
            SetSelectedTargetProductSilently(Nothing)
            FilterManufacturedProducts()
            SelectedIngredientToAdd = Nothing
            IngredientQtyToAdd = 1.0D
            YieldQty = 1D
            Notes = String.Empty
            CurrentRecipeID = 0
            CurrentRecipeUserName = ResolveCurrentUserDisplayName()
            CurrentRecipeDetails.Clear()
            _detailSearchText = String.Empty
            OnPropertyChanged(NameOf(DetailSearchText))
            OnPropertyChanged(NameOf(HasDetailSearch))
            RefreshDetailsViewSource()
            BatchTotalCost = 0D
            TotalRecipeCost = 0D
            NotifyActionButtonStates()
            RaiseEvent RecipeLoaded(Me, (0, String.Empty))
        End Sub

        ' ─────────────────────────────────────────────
        ' طباعة وتصدير الوصفة (PDF & CSV)
        ' ─────────────────────────────────────────────
        Private Function BuildExportableRecipe(productID As Integer, warehouseID As Integer?, Optional fallbackHeader As Recipe = Nothing) As (RecipeData As Recipe, WarehouseName As String)
            Dim recipeData = _recipeService.GetRecipeByProduct(productID, warehouseID)

            If recipeData Is Nothing OrElse recipeData.Details Is Nothing OrElse recipeData.Details.Count = 0 Then
                recipeData = New Recipe With {
                    .RecipeID = If(fallbackHeader IsNot Nothing, fallbackHeader.RecipeID, CurrentRecipeID),
                    .ProductID = productID,
                    .ProductName = If(fallbackHeader IsNot Nothing, fallbackHeader.ProductName, SelectedTargetProduct?.ProductName),
                    .WarehouseID = warehouseID,
                    .YieldQty = YieldQty,
                    .BatchTotalCost = BatchTotalCost,
                    .TotalCost = TotalRecipeCost,
                    .Notes = Notes,
                    .Details = CurrentRecipeDetails.Where(Function(d) d IsNot Nothing AndAlso d.IngredientProductID > 0).ToList()
                }
            End If

            If recipeData.Details IsNot Nothing Then
                For Each d In recipeData.Details
                    If String.IsNullOrWhiteSpace(d.IngredientName) OrElse String.IsNullOrWhiteSpace(d.IngredientBarcode) OrElse String.IsNullOrWhiteSpace(d.UnitName) Then
                        Dim p = RawMaterialProducts.FirstOrDefault(Function(item) item.ProductID = d.IngredientProductID)
                        If p Is Nothing AndAlso _allProducts IsNot Nothing Then
                            p = _allProducts.FirstOrDefault(Function(item) item.ProductID = d.IngredientProductID)
                        End If
                        If p IsNot Nothing Then
                            If String.IsNullOrWhiteSpace(d.IngredientName) Then d.IngredientName = p.ProductName
                            If String.IsNullOrWhiteSpace(d.IngredientBarcode) Then d.IngredientBarcode = p.Barcode
                            If String.IsNullOrWhiteSpace(d.UnitName) Then d.UnitName = p.UnitName
                        End If
                    End If
                Next
            End If

            Dim effWhId = If(recipeData.WarehouseID, warehouseID)
            Dim whName As String = If(recipeData.WarehouseName, String.Empty)
            If String.IsNullOrWhiteSpace(whName) AndAlso effWhId.HasValue AndAlso Warehouses IsNot Nothing Then
                Dim wh = Warehouses.FirstOrDefault(Function(w) w.WarehouseID = effWhId.Value)
                If wh IsNot Nothing Then whName = wh.WarehouseName
            End If

            Return (recipeData, whName)
        End Function

        Private Sub ExecuteExportPdf()
            If SelectedTargetProduct Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Recipe.SelectProductBeforeExport, Errors.SystemMessages.Common.DefaultWarningTitle, "RecipePage")
                Return
            End If
            Try
                Dim built = BuildExportableRecipe(SelectedTargetProduct.ProductID, SelectedWarehouseID)
                Helpers.ReportExporter.ExportRecipeToPdf(built.RecipeData, built.WarehouseName)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تصدير الوصفة إلى PDF")
            End Try
        End Sub

        Private Sub ExecuteExportCsv()
            If SelectedTargetProduct Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Recipe.SelectProductBeforeExport, Errors.SystemMessages.Common.DefaultWarningTitle, "RecipePage")
                Return
            End If
            Try
                Dim built = BuildExportableRecipe(SelectedTargetProduct.ProductID, SelectedWarehouseID)
                Helpers.ReportExporter.ExportRecipeToCsv(built.RecipeData, built.WarehouseName)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تصدير الوصفة إلى CSV")
            End Try
        End Sub

        Private Function CanExecutePrintCard(parameter As Object) As Boolean
            Dim card = TryCast(parameter, Recipe)
            Return card IsNot Nothing AndAlso card.CanShowPrintCard
        End Function

        Private Sub ExecutePrintCard(parameter As Object)
            Dim card = TryCast(parameter, Recipe)
            If card Is Nothing OrElse card.ProductID <= 0 Then Return
            Try
                Dim built = BuildExportableRecipe(card.ProductID, card.WarehouseID, card)
                Helpers.ReportExporter.ExportRecipeToPdf(built.RecipeData, built.WarehouseName)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر طباعة الوصفة")
            End Try
        End Sub

#Region "Quick Add Product Floating Modal"
        Private Sub EnsureQuickAddLookupsLoaded()
            Try
                If QuickCategories.Count = 0 Then
                    Dim cats = _settingsService.GetAllCategories()
                    If cats IsNot Nothing Then
                        For Each c In cats
                            QuickCategories.Add(c)
                            FilteredQuickCategories.Add(c)
                        Next
                    End If
                End If
                If QuickUnits.Count = 0 Then
                    Dim units = _settingsService.GetAllUnits()
                    If units IsNot Nothing Then
                        For Each u In units
                            QuickUnits.Add(u)
                            FilteredQuickUnits.Add(u)
                        Next
                    End If
                End If
            Catch
            End Try
        End Sub

        Public Sub ApplyQuickTypeFilter(query As String)
            FilteredQuickProductTypes.Clear()
            Dim q = If(query, "").Trim()
            For Each opt In QuickProductTypes
                If String.IsNullOrEmpty(q) OrElse opt.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 Then
                    FilteredQuickProductTypes.Add(opt)
                End If
            Next
        End Sub

        Public Sub ApplyQuickCategoryFilter(query As String)
            FilteredQuickCategories.Clear()
            Dim q = If(query, "").Trim()
            For Each c In QuickCategories
                If String.IsNullOrEmpty(q) OrElse (c.CatName IsNot Nothing AndAlso c.CatName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) Then
                    FilteredQuickCategories.Add(c)
                End If
            Next
        End Sub

        Public Sub ApplyQuickUnitFilter(query As String)
            FilteredQuickUnits.Clear()
            Dim q = If(query, "").Trim()
            For Each u In QuickUnits
                If String.IsNullOrEmpty(q) OrElse (u.UnitName IsNot Nothing AndAlso u.UnitName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) Then
                    FilteredQuickUnits.Add(u)
                End If
            Next
        End Sub

        Private Sub ExecuteOpenQuickAddProduct(targetRow As RecipeDetail)
            If Not SelectedWarehouseID.HasValue OrElse SelectedWarehouseID.Value <= 0 Then
                Helpers.SnackbarService.ShowWarning("يرجى اختيار المستودع الخاص بالوصفة أولاً لإدراج الصنف داخل مخزن الوصفة.")
                Return
            End If
            EnsureQuickAddLookupsLoaded()
            _quickTargetRecipeRow = targetRow

            QuickProductName = String.Empty
            QuickProductNameEn = String.Empty
            QuickBarcode = String.Empty
            QuickPurchasePrice = 0D
            QuickSalePrice = 0D
            QuickAlertQty = 0D

            ' افتراضيًا: وسيط (3) عند الضغط بجانب منتج الوصفة والهدف فارغ، وإلا خام/أولي (0) للمكونات
            Dim preferredCode As Integer = If(targetRow Is Nothing AndAlso SelectedTargetProduct Is Nothing, 3, 0)
            SelectedQuickProductType = QuickProductTypes.FirstOrDefault(Function(x) x.Code = preferredCode)
            SelectedQuickCategory = QuickCategories.FirstOrDefault()
            SelectedQuickUnit = QuickUnits.FirstOrDefault()

            ApplyQuickTypeFilter(String.Empty)
            ApplyQuickCategoryFilter(String.Empty)
            ApplyQuickUnitFilter(String.Empty)

            IsQuickAddModalOpen = True
            RaiseEvent QuickAddModalOpened(Me, EventArgs.Empty)
        End Sub

        Private Sub ExecuteSaveQuickProduct()
            If Not CanSaveQuickProductVisible Then Return
            Try
                Dim barcodeToSave = If(QuickBarcode, String.Empty).Trim()
                If String.IsNullOrWhiteSpace(barcodeToSave) Then
                    barcodeToSave = "ING" & DateTime.Now.ToString("yyMMddHHmmssfff").Substring(0, 11)
                End If

                Dim p As New Product With {
                    .ProductID = 0,
                    .ProductName = QuickProductName.Trim(),
                    .ProductNameEn = If(String.IsNullOrWhiteSpace(QuickProductNameEn), Nothing, QuickProductNameEn.Trim()),
                    .Barcode = barcodeToSave,
                    .CategoryID = If(SelectedQuickCategory IsNot Nothing, SelectedQuickCategory.CatID, 0),
                    .UnitID = If(SelectedQuickUnit IsNot Nothing, SelectedQuickUnit.UnitID, 0),
                    .PurchasePrice = QuickPurchasePrice,
                    .SalePrice = QuickSalePrice,
                    .AlertQty = QuickAlertQty,
                    .ProductType = If(SelectedQuickProductType IsNot Nothing, SelectedQuickProductType.Code, 0)
                }

                ' استخدام نفس SP (sp_Product_Save) مع الربط الذري لجدول ProductStock بكمية 0 وآخر سعر شراء = PurchasePrice
                Dim newId = _inventoryService.SaveProduct(p, SelectedWarehouseID)
                If newId <= 0 Then
                    Helpers.SnackbarService.ShowWarning("تعذر حفظ الصنف الجديد.")
                    Return
                End If

                _allProducts = If(_productService.GetAllProducts(), New List(Of Product)())
                RefreshManufacturedProducts()
                LoadRawMaterialProductsForSelectedWarehouse()

                Dim resolvedIngredient = RawMaterialProducts.FirstOrDefault(Function(x) x.ProductID = newId)
                If resolvedIngredient Is Nothing Then
                    resolvedIngredient = _allProducts.FirstOrDefault(Function(x) x.ProductID = newId)
                End If

                If resolvedIngredient IsNot Nothing Then
                    If resolvedIngredient.PurchasePrice <= 0D AndAlso QuickPurchasePrice > 0D Then
                        resolvedIngredient.PurchasePrice = QuickPurchasePrice
                    End If

                    If _quickTargetRecipeRow IsNot Nothing Then
                        _quickTargetRecipeRow.IngredientProductID = resolvedIngredient.ProductID
                        _quickTargetRecipeRow.IngredientBarcode = resolvedIngredient.Barcode
                        _quickTargetRecipeRow.IngredientName = resolvedIngredient.ProductName
                        _quickTargetRecipeRow.UnitName = resolvedIngredient.UnitName
                        _quickTargetRecipeRow.UnitCost = resolvedIngredient.PurchasePrice
                        _quickTargetRecipeRow.LineCost = _quickTargetRecipeRow.Qty * _quickTargetRecipeRow.UnitCost
                    ElseIf p.ProductType = 3 AndAlso SelectedTargetProduct Is Nothing Then
                        Dim targetMatch = ManufacturedProducts.FirstOrDefault(Function(x) x.ProductID = newId)
                        If targetMatch IsNot Nothing Then
                            SelectedTargetProduct = targetMatch
                        End If
                    ElseIf SelectedTargetProduct IsNot Nothing Then
                        Dim newRow As New RecipeDetail With {
                            .IngredientProductID = resolvedIngredient.ProductID,
                            .IngredientBarcode = resolvedIngredient.Barcode,
                            .IngredientName = resolvedIngredient.ProductName,
                            .UnitName = resolvedIngredient.UnitName,
                            .Qty = 1D,
                            .UnitCost = resolvedIngredient.PurchasePrice,
                            .LineCost = resolvedIngredient.PurchasePrice
                        }
                        CurrentRecipeDetails.Add(newRow)
                    End If
                End If

                RefreshDetailsViewSource()
                CalculateTotalCost()
                IsQuickAddModalOpen = False
                Helpers.SnackbarService.ShowSuccess($"تمت إضافة ""{p.ProductName}"" وتهيئته في مخزن ({SelectedWarehouseSummary}) بكمية 0 وآخر سعر شراء {p.PurchasePrice:N3}.")
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر إضافة الصنف السريع")
            End Try
        End Sub
#End Region

#Region "View Mode Drill-Down (Product Card & Intermediate Sub-Recipe)"
        Private Sub ExecuteExitEditMode(parameter As Object)
            If SelectedTargetProduct IsNot Nothing AndAlso SelectedTargetProduct.ProductID > 0 Then
                LoadRecipeDetails(SelectedTargetProduct.ProductID, preserveNavStack:=True)
            Else
                IsViewMode = True
            End If
        End Sub

        Private Sub ExecuteInspectIngredient(detail As RecipeDetail)
            If Not IsViewMode OrElse detail Is Nothing OrElse detail.IngredientProductID <= 0 Then Return

            Dim ingType = detail.IngredientType
            If ingType = 0 AndAlso _allProducts IsNot Nothing Then
                Dim catalogMatch = _allProducts.FirstOrDefault(Function(p) p.ProductID = detail.IngredientProductID)
                If catalogMatch IsNot Nothing Then ingType = catalogMatch.ProductType
            End If

            ' حالة المنتج الوسيط (ProductType = 3): إعلام المستخدم والنقل لوصفة المنتج الوسيط مع إمكانية العودة للرئيسية
            If ingType = 3 Then
                Dim currentMainName = If(SelectedTargetProduct?.ProductName, "الوصفة الرئيسية")
                Dim confirmMsg = $"الصنف ""{detail.IngredientName}"" هو منتج وسيط." & vbCrLf &
                                 $"سيتم توجيهك الآن إلى الوصفة الخاصة بهذا المنتج الوسيط، مع إمكانية العودة إلى الوصفة الرئيسية ""{currentMainName}"" في أي وقت." & vbCrLf & vbCrLf &
                                 "هل تريد الانتقال إلى وصفة المنتج الوسيط؟"
                If Not Errors.SnapMessageService.Confirm(
                        confirmMsg,
                        "الانتقال إلى وصفة المنتج الوسيط",
                        Errors.SnapConfirmIntent.Question,
                        "✓ نعم، فتح وصفة الوسيط",
                        "✕ إلغاء") Then
                    Return
                End If

                Dim subRecipe = _recipeService.GetRecipeByProduct(detail.IngredientProductID, SelectedWarehouseID)
                If subRecipe Is Nothing Then
                    subRecipe = _recipeService.GetRecipeByProduct(detail.IngredientProductID, Nothing)
                End If

                If subRecipe IsNot Nothing AndAlso subRecipe.RecipeID > 0 AndAlso SelectedTargetProduct IsNot Nothing Then
                    _recipeNavigationStack.Push(New RecipeParentNavState With {
                        .ProductID = SelectedTargetProduct.ProductID,
                        .ProductName = SelectedTargetProduct.ProductName,
                        .WarehouseID = SelectedWarehouseID
                    })
                    OnPropertyChanged(NameOf(CanReturnToParentRecipe))
                    OnPropertyChanged(NameOf(ParentRecipeNavigationSummary))
                    LoadRecipeDetails(detail.IngredientProductID, preserveNavStack:=True, overrideWarehouseID:=subRecipe.WarehouseID)
                    Return
                End If

                Helpers.SnackbarService.ShowWarning($"لا توجد وصفة مسجلة حالياً للمنتج الوسيط ""{detail.IngredientName}"" — سيتم فتح بطاقة الصنف بدلاً من ذلك.")
            End If

            ' الأصناف العادية والخام (أو وسيط بدون وصفة): فتح بطاقة الصنف مع إمكانية الإغلاق والعودة للوصفة الرئيسية
            RaiseEvent RequestOpenProductCard(Me, (detail.IngredientProductID, detail.IngredientName, If(detail.IngredientBarcode, String.Empty)))
        End Sub

        Private Sub ExecuteReturnToParentRecipe(parameter As Object)
            If _recipeNavigationStack.Count = 0 Then Return
            Dim parentState = _recipeNavigationStack.Pop()
            OnPropertyChanged(NameOf(CanReturnToParentRecipe))
            OnPropertyChanged(NameOf(ParentRecipeNavigationSummary))
            LoadRecipeDetails(parentState.ProductID, preserveNavStack:=True, overrideWarehouseID:=parentState.WarehouseID)
        End Sub

        Public Sub OpenProductForRecipeCreation(productID As Integer, Optional fallbackName As String = Nothing)
            If productID <= 0 Then Return
            _recipeNavigationStack.Clear()
            OnPropertyChanged(NameOf(CanReturnToParentRecipe))
            OnPropertyChanged(NameOf(ParentRecipeNavigationSummary))
            CanReturnToMaintenanceCenter = True

            Dim target As Product = ManufacturedProducts.FirstOrDefault(Function(p) p.ProductID = productID)
            If target Is Nothing AndAlso _allProducts IsNot Nothing Then
                target = _allProducts.FirstOrDefault(Function(p) p.ProductID = productID)
            End If
            If target Is Nothing Then
                Try
                    target = _inventoryService.GetProductByID(productID)
                Catch
                End Try
            End If
            If target Is Nothing Then
                target = New Product With {
                    .ProductID = productID,
                    .ProductName = If(String.IsNullOrWhiteSpace(fallbackName), $"#{productID}", fallbackName.Trim()),
                    .ProductType = 2,
                    .IsActive = True
                }
            End If

            SelectedTargetProduct = target
            If CurrentRecipeDetails.Count = 0 Then
                IsViewMode = False
                If CanAddIngredient() Then
                    AddIngredient(Nothing)
                End If
            End If
        End Sub
#End Region
    End Class
End Namespace
