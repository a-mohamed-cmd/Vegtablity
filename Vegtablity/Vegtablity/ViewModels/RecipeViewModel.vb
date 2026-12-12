Imports System.Collections.ObjectModel
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace ViewModels
    Public Class RecipeViewModel
        Inherits BaseViewModel

        Private ReadOnly _recipeService As RecipeService
        Private ReadOnly _productService As ProductService
        Private ReadOnly _warehouseService As Services.WarehouseService

        Private _suppressTargetFilter As Boolean = False
        Private _suppressIngredientFilter As Boolean = False
        Private _allProducts As New List(Of Product)()

        Public Property Warehouses As ObservableCollection(Of Warehouse)
        Public Property FilteredWarehouses As New ObservableCollection(Of Warehouse)()

        Private _isLoadingRecipeDetails As Boolean = False

        Private _selectedWarehouseID As Integer?
        Public Property SelectedWarehouseID As Integer?
            Get
                Return _selectedWarehouseID
            End Get
            Set(value As Integer?)
                If SetProperty(_selectedWarehouseID, value) Then
                    If Not _isLoadingRecipeDetails Then
                        LoadRawMaterialProductsForSelectedWarehouse()
                        If SelectedTargetProduct IsNot Nothing Then
                            LoadRecipeDetails(SelectedTargetProduct.ProductID)
                        End If
                    End If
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

        Private _recipeSearchBarcode As String = ""
        Public Property RecipeSearchBarcode As String
            Get
                Return _recipeSearchBarcode
            End Get
            Set(value As String)
                If SetProperty(_recipeSearchBarcode, value) Then
                    FilterRecipes()
                End If
            End Set
        End Property

        Private _recipeSearchName As String = ""
        Public Property RecipeSearchName As String
            Get
                Return _recipeSearchName
            End Get
            Set(value As String)
                If SetProperty(_recipeSearchName, value) Then
                    FilterRecipes()
                End If
            End Set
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

        Private _selectedTargetProduct As Product
        Public Property SelectedTargetProduct As Product
            Get
                Return _selectedTargetProduct
            End Get
            Set(value As Product)
                If SetProperty(_selectedTargetProduct, value) Then
                    If value IsNot Nothing Then
                        ' Block filter re-run when WPF writes display name back into Text
                        _suppressTargetFilter = True
                        _targetSearchText = value.ProductName
                        OnPropertyChanged(NameOf(TargetSearchText))
                        _suppressTargetFilter = False
                        LoadRecipeDetails(value.ProductID)
                    End If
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
                        ' Block filter re-run when WPF writes display name back into Text
                        _suppressIngredientFilter = True
                        _ingredientSearchText = value.ProductName
                        OnPropertyChanged(NameOf(IngredientSearchText))
                        _suppressIngredientFilter = False
                    End If
                End If
            End Set
        End Property

        Private _ingredientQtyToAdd As Decimal = 1.0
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
                    CalculateTotalCost()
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

        Public Property AddIngredientCommand As ICommand
        Public Property RemoveIngredientCommand As ICommand
        Public Property SaveRecipeCommand As ICommand
        Public Property DeleteRecipeCommand As ICommand
        Public Property NewRecipeCommand As ICommand
        Public Property ClearRecipeFilterCommand As ICommand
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

            Warehouses = New ObservableCollection(Of Warehouse)()
            Recipes = New ObservableCollection(Of Recipe)()
            FilteredRecipes = New ObservableCollection(Of Recipe)()
            ManufacturedProducts = New ObservableCollection(Of Product)()
            RawMaterialProducts = New ObservableCollection(Of Product)()
            FilteredManufacturedProducts = New ObservableCollection(Of Product)()
            FilteredRawMaterialProducts = New ObservableCollection(Of Product)()
            CurrentRecipeDetails = New ObservableCollection(Of RecipeDetail)()

            AddIngredientCommand = New RelayCommand(AddressOf AddIngredient)
            RemoveIngredientCommand = New RelayCommand(AddressOf RemoveIngredient)
            SaveRecipeCommand = New RelayCommand(AddressOf SaveRecipe)
            DeleteRecipeCommand = New RelayCommand(AddressOf DeleteRecipe)
            NewRecipeCommand = New RelayCommand(AddressOf ResetForm)
            ClearRecipeFilterCommand = New RelayCommand(AddressOf ClearRecipeFilter)
            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            FirstPageCommand = New RelayCommand(AddressOf GoToFirstPage, Function() HasPreviousPage)
            LastPageCommand = New RelayCommand(AddressOf GoToLastPage, Function() HasNextPage)

            LoadPermissions("Recipes")
            LoadInitialData()
        End Sub

        Private Sub LoadInitialData()
            Try
                ' Load Currency Symbol from Company Settings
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

                ' Load Warehouses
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

                ' Load all products (used as fallback lookup when loading existing recipes)
                _allProducts = If(_productService.GetAllProducts(), New List(Of Product)())

                RawMaterialProducts.Clear()

                ' Target Products: Manufactured (2) or Semi-Finished (3) without a recipe yet
                RefreshManufacturedProducts()

                ' Ingredient Products: Raw Material (0), Semi-Finished (3), or Standard (1) loaded via sp_Product_GetForRecipeIngredients for selected warehouse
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
            Catch ex As Exception
            End Try
        End Sub

        Private Sub FilterManufacturedProducts()
            ApplyManufacturedFilter(TargetSearchText)
        End Sub

        ''' <summary>Called by SearchableDropdown.SearchChanged event to filter ManufacturedProducts</summary>
        Public Sub ApplyManufacturedFilter(query As String)
            FilteredManufacturedProducts.Clear()
            Dim q = If(query, "").Trim().ToLower()

            For Each p In ManufacturedProducts
                If String.IsNullOrWhiteSpace(q) OrElse
                   (p.ProductName IsNot Nothing AndAlso p.ProductName.ToLower().Contains(q)) OrElse
                   (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.ToLower().Contains(q)) OrElse
                   (p.Barcode IsNot Nothing AndAlso p.Barcode.ToLower().Contains(q)) Then
                    FilteredManufacturedProducts.Add(p)
                End If
            Next
        End Sub

        Private Sub FilterRawMaterialProducts()
            FilteredRawMaterialProducts.Clear()
            Dim query = IngredientSearchText.Trim().ToLower()

            For Each p In RawMaterialProducts
                If String.IsNullOrWhiteSpace(query) OrElse
                   (p.ProductName IsNot Nothing AndAlso p.ProductName.ToLower().Contains(query)) OrElse
                   (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.ToLower().Contains(query)) OrElse
                   (p.Barcode IsNot Nothing AndAlso p.Barcode.ToLower().Contains(query)) Then
                    FilteredRawMaterialProducts.Add(p)
                End If
            Next
        End Sub

        Private Sub LoadAllRecipes()
            Try
                Dim result = _recipeService.GetRecipesPaged(_currentPage, PageSize)
                Recipes.Clear()
                For Each r In result.Data
                    Recipes.Add(r)
                Next
                _totalRecords = result.TotalCount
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

        Public Sub FilterRecipes()
            FilteredRecipes.Clear()
            Dim bCode = If(RecipeSearchBarcode, "").Trim().ToLower()
            Dim pName = If(RecipeSearchName, "").Trim().ToLower()

            For Each r In Recipes
                Dim matchBarcode = String.IsNullOrWhiteSpace(bCode) OrElse (r.Barcode IsNot Nothing AndAlso r.Barcode.ToLower().Contains(bCode))
                Dim matchName = String.IsNullOrWhiteSpace(pName) OrElse (r.ProductName IsNot Nothing AndAlso r.ProductName.ToLower().Contains(pName))
                If matchBarcode AndAlso matchName Then
                    FilteredRecipes.Add(r)
                End If
            Next
        End Sub

        Public Sub ClearRecipeFilter(parameter As Object)
            _recipeSearchBarcode = ""
            _recipeSearchName = ""
            OnPropertyChanged(NameOf(RecipeSearchBarcode))
            OnPropertyChanged(NameOf(RecipeSearchName))
            FilterRecipes()
        End Sub

        Private Sub SetSelectedTargetProductSilently(product As Product)
            SetProperty(_selectedTargetProduct, product, NameOf(SelectedTargetProduct))
            _suppressTargetFilter = True
            _targetSearchText = If(product?.ProductName, String.Empty)
            OnPropertyChanged(NameOf(TargetSearchText))
            _suppressTargetFilter = False
        End Sub

        Private Sub LoadRecipeDetails(productID As Integer)
            Try
                Dim r = _recipeService.GetRecipeByProduct(productID, SelectedWarehouseID)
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
                    If r.Details IsNot Nothing Then
                        For Each d In r.Details
                            CurrentRecipeDetails.Add(d)
                        Next
                    End If
                Else
                    Notes = String.Empty
                    YieldQty = 1D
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
                CalculateTotalCost()

                ' Notify view to sync SearchableDropdown display text
                Dim name = If(matchedProduct?.ProductName, If(r?.ProductName, String.Empty))
                RaiseEvent RecipeLoaded(Me, (productID, If(name, String.Empty)))
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر جلب تفاصيل الوصفة")
            End Try
        End Sub

        Private Sub AddIngredient(parameter As Object)
            ' Add an empty row directly to the grid for inline editing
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
            CalculateTotalCost()
        End Sub

        Private Sub RemoveIngredient(parameter As Object)
            Dim detail = TryCast(parameter, RecipeDetail)
            If detail IsNot Nothing Then
                CurrentRecipeDetails.Remove(detail)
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

            ' تلقائياً: حذف الصفوف الفارغة أو غير المكتملة (بدون صنف أو بكمية أقل من أو تساوي 0)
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
                SelectedRecipe = Recipes.FirstOrDefault(Function(r) r.RecipeID = recipeID)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Recipe.SaveError)
            End Try
        End Sub

        Private Sub DeleteRecipe(parameter As Object)
            If SelectedRecipe Is Nothing Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Recipe.SelectToDelete, Errors.SystemMessages.Common.DefaultWarningTitle)
                Return
            End If

            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Recipe.ConfirmDeleteMessage, Errors.SystemMessages.Recipe.ConfirmDeleteTitle, Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _recipeService.DeleteRecipe(SelectedRecipe.RecipeID)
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
            SetProperty(_selectedRecipe, Nothing, NameOf(SelectedRecipe))
            SetSelectedTargetProductSilently(Nothing)
            FilterManufacturedProducts()
            SelectedIngredientToAdd = Nothing
            IngredientQtyToAdd = 1.0
            YieldQty = 1D
            Notes = String.Empty
            CurrentRecipeDetails.Clear()
            BatchTotalCost = 0D
            TotalRecipeCost = 0D
            RaiseEvent RecipeLoaded(Me, (0, String.Empty))
        End Sub
    End Class
End Namespace
