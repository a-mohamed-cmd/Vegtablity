Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Linq
Imports System.Web.Script.Serialization
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    Public Class InventoryMaintenanceService
        Private ReadOnly _dbHelper As DatabaseHelper
        Private ReadOnly _productService As ProductService
        Private ReadOnly _settingsService As SettingsService
        Private ReadOnly _inventoryService As InventoryService

        Public Sub New()
            _dbHelper = New DatabaseHelper()
            _productService = New ProductService()
            _settingsService = New SettingsService()
            _inventoryService = New InventoryService()
        End Sub

        Private Shared Function GetAuditIdentity() As (UserId As Integer?, UserName As String, DeviceName As String)
            Dim uid As Integer? = Nothing
            Dim uname As String = "النظام"
            If Session.CurrentUser IsNot Nothing Then
                If Session.CurrentUser.UserID > 0 Then uid = Session.CurrentUser.UserID
                If Not String.IsNullOrWhiteSpace(Session.CurrentUser.FullName) Then
                    uname = Session.CurrentUser.FullName.Trim()
                ElseIf Not String.IsNullOrWhiteSpace(Session.CurrentUser.Username) Then
                    uname = Session.CurrentUser.Username.Trim()
                End If
            End If
            Dim dev = Environment.MachineName
            If String.IsNullOrWhiteSpace(dev) Then dev = "Desktop"
            Return (uid, uname, dev)
        End Function

        Public Function GetWarehousesWithAllOption() As List(Of Warehouse)
            Dim list As New List(Of Warehouse)()
            list.Add(New Warehouse With {.WarehouseID = 0, .WarehouseName = "جميع المخازن"})
            Dim dbWarehouses = _settingsService.GetAllWarehouses()
            If dbWarehouses IsNot Nothing Then
                list.AddRange(dbWarehouses)
            End If
            Return list
        End Function

        Public Function GetRecipeTargetOptions(Optional warehouseId As Integer? = Nothing) As List(Of MaintenanceProductOption)
            Dim items = _productService.GetProductsForRecipeTarget(warehouseId)
            If items Is Nothing Then Return New List(Of MaintenanceProductOption)()
            Return items.Where(Function(p) p IsNot Nothing AndAlso p.IsActive).
                         Select(Function(p) New MaintenanceProductOption With {
                             .ProductID = p.ProductID,
                             .ProductName = p.ProductName,
                             .Barcode = p.Barcode,
                             .ProductType = p.ProductType,
                             .UnitName = p.UnitName,
                             .PurchasePrice = p.PurchasePrice
                         }).
                         OrderBy(Function(x) x.ProductName).
                         ToList()
        End Function

        Public Function GetReplacementIngredientOptions(Optional excludeProductId As Integer = 0, Optional warehouseId As Integer? = Nothing) As List(Of MaintenanceProductOption)
            ' Reuse SP_PRODUCT_GETFORRECIPEINGREDIENTS with IncludeManufactured = True to allow raw/regular/intermediate ingredients
            Dim resolvedWhId = If(warehouseId.HasValue AndAlso warehouseId.Value > 0, warehouseId.Value, CType(Nothing, Integer?))
            Dim items = _productService.GetProductsForRecipeIngredients(warehouseID:=resolvedWhId, includeManufactured:=True)
            If items Is Nothing Then Return New List(Of MaintenanceProductOption)()
            Return items.Where(Function(p) p IsNot Nothing AndAlso p.IsActive AndAlso p.ProductID <> excludeProductId).
                         Select(Function(p) New MaintenanceProductOption With {
                             .ProductID = p.ProductID,
                             .ProductName = p.ProductName,
                             .Barcode = p.Barcode,
                             .ProductType = p.ProductType,
                             .UnitName = p.UnitName,
                             .PurchasePrice = p.PurchasePrice,
                             .AvgCostPrice = p.PurchasePrice
                         }).
                         OrderBy(Function(x) x.ProductName).
                         ToList()
        End Function

        Public Function GetUnassignedRawAndRegular(includeExcluded As Boolean,
                                                   productTypeFilter As Integer,
                                                   warehouseId As Integer,
                                                   Optional searchText As String = Nothing,
                                                   Optional onlyWithStock As Boolean = True) As List(Of UnassignedIngredientItem)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@IncludeExcluded", includeExcluded)
                p.Add("@ProductTypeFilter", productTypeFilter)
                p.Add("@WarehouseID", warehouseId)
                p.Add("@SearchText", If(String.IsNullOrWhiteSpace(searchText), Nothing, searchText.Trim()))
                p.Add("@OnlyWithStock", onlyWithStock)

                Try
                    Return conn.Query(Of UnassignedIngredientItem)(
                        Helpers.StoredProcedures.SP_MAINT_GET_UNASSIGNED,
                        p,
                        commandType:=CommandType.StoredProcedure).AsList()
                Catch ex As Global.System.Data.SqlClient.SqlException When ex.Number = 8145
                    Dim fallback As New DynamicParameters()
                    fallback.Add("@IncludeExcluded", includeExcluded)
                    fallback.Add("@ProductTypeFilter", productTypeFilter)
                    fallback.Add("@WarehouseID", warehouseId)
                    fallback.Add("@SearchText", If(String.IsNullOrWhiteSpace(searchText), Nothing, searchText.Trim()))

                    Dim rows = conn.Query(Of UnassignedIngredientItem)(
                        Helpers.StoredProcedures.SP_MAINT_GET_UNASSIGNED,
                        fallback,
                        commandType:=CommandType.StoredProcedure).AsList()
                    If onlyWithStock Then
                        Return rows.Where(Function(r) r IsNot Nothing AndAlso r.CurrentStock <> 0D).ToList()
                    End If
                    Return rows
                End Try
            End Using
        End Function

        Public Function SetExcludeFromRecipeAudit(productIds As IEnumerable(Of Integer), exclude As Boolean, Optional notes As String = Nothing) As Integer
            Dim ids = If(productIds, Enumerable.Empty(Of Integer)()).Where(Function(id) id > 0).Distinct().ToList()
            If ids.Count = 0 Then Return 0

            Dim ser As New JavaScriptSerializer()
            Dim json = ser.Serialize(ids)
            Dim identity = GetAuditIdentity()

            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@ProductIDsJson", json)
                p.Add("@Exclude", exclude)
                p.Add("@Notes", notes)
                p.Add("@UserID", identity.UserId)
                p.Add("@UserName", identity.UserName)
                p.Add("@DeviceName", identity.DeviceName)

                Return conn.ExecuteScalar(Of Integer)(
                    Helpers.StoredProcedures.SP_MAINT_SET_EXCLUDE_AUDIT,
                    p,
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Function AppendIngredientsToRecipe(targetProductId As Integer,
                                                  warehouseId As Integer?,
                                                  items As IEnumerable(Of UnassignedIngredientItem)) As AppendIngredientsResult
            Dim payload = If(items, Enumerable.Empty(Of UnassignedIngredientItem)()).
                          Where(Function(x) x IsNot Nothing AndAlso x.ProductID > 0 AndAlso x.QtyToAssign > 0D).
                          Select(Function(x) New With {
                              .IngredientProductID = x.ProductID,
                              .Qty = x.QtyToAssign
                          }).ToList()

            If payload.Count = 0 Then
                Throw New ArgumentException("يرجى تحديد صنف واحد على الأقل بكمية موجبة أكبر من صفر.")
            End If

            Dim ser As New JavaScriptSerializer()
            Dim json = ser.Serialize(payload)
            Dim identity = GetAuditIdentity()

            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@TargetProductID", targetProductId)
                p.Add("@WarehouseID", If(warehouseId.HasValue AndAlso warehouseId.Value > 0, warehouseId.Value, CType(Nothing, Integer?)))
                p.Add("@ItemsJson", json)
                p.Add("@UserID", identity.UserId)
                p.Add("@UserName", identity.UserName)
                p.Add("@DeviceName", identity.DeviceName)

                Return conn.QueryFirstOrDefault(Of AppendIngredientsResult)(
                    Helpers.StoredProcedures.SP_MAINT_APPEND_TO_RECIPE,
                    p,
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Function GetNegativeStockWithRecipes(warehouseId As Integer, includeAllTypes As Boolean) As List(Of NegativeStockRecipeItem)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@WarehouseID", warehouseId)
                p.Add("@IncludeAllTypes", includeAllTypes)

                Return conn.Query(Of NegativeStockRecipeItem)(
                    Helpers.StoredProcedures.SP_MAINT_GET_NEGATIVE_STOCK,
                    p,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function PreviewIngredientSwap(oldProductId As Integer, newProductId As Integer, conversionRatio As Decimal) As List(Of IngredientSwapPreviewItem)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@OldProductID", oldProductId)
                p.Add("@NewProductID", newProductId)
                p.Add("@ConversionRatio", If(conversionRatio <= 0D, 1D, conversionRatio))

                Return conn.Query(Of IngredientSwapPreviewItem)(
                    Helpers.StoredProcedures.SP_MAINT_PREVIEW_SWAP,
                    p,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetSwapStockTakePreview(oldProductId As Integer,
                                                  newProductId As Integer,
                                                  warehouseId As Integer,
                                                  conversionRatio As Decimal) As List(Of SwapStockTakePreviewLine)
            If warehouseId <= 0 Then
                Throw New ArgumentException("يرجى تحديد مخزن محدد أولاً لمعاينة بطاقة جرد التسوية.")
            End If

            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@OldProductID", oldProductId)
                p.Add("@NewProductID", newProductId)
                p.Add("@WarehouseID", warehouseId)
                p.Add("@ConversionRatio", If(conversionRatio <= 0D, 1D, conversionRatio))

                Return conn.Query(Of SwapStockTakePreviewLine)(
                    Helpers.StoredProcedures.SP_MAINT_GET_SWAP_STOCKTAKE_PREVIEW,
                    p,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function ExecuteIngredientSwap(oldProductId As Integer,
                                              newProductId As Integer,
                                              conversionRatio As Decimal,
                                              selectedRecipeIds As IEnumerable(Of Integer),
                                              Optional applyStockTake As Boolean = False,
                                              Optional warehouseId As Integer? = Nothing) As IngredientSwapExecuteResult
            Dim recipeIds = If(selectedRecipeIds, Enumerable.Empty(Of Integer)()).Where(Function(id) id > 0).Distinct().ToList()
            If recipeIds.Count = 0 Then
                Throw New ArgumentException("يرجى اختيار وصفة واحدة على الأقل لتنفيذ الاستبدال.")
            End If

            Dim ser As New JavaScriptSerializer()
            Dim json = ser.Serialize(recipeIds)
            Dim identity = GetAuditIdentity()

            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@OldProductID", oldProductId)
                p.Add("@NewProductID", newProductId)
                p.Add("@ConversionRatio", If(conversionRatio <= 0D, 1D, conversionRatio))
                p.Add("@RecipeIDsJson", json)
                p.Add("@UserID", identity.UserId)
                p.Add("@UserName", identity.UserName)
                p.Add("@DeviceName", identity.DeviceName)
                p.Add("@ApplyStockTake", applyStockTake)
                p.Add("@WarehouseID", If(warehouseId.HasValue AndAlso warehouseId.Value > 0, warehouseId.Value, CType(Nothing, Integer?)))

                Dim result = conn.QueryFirstOrDefault(Of IngredientSwapExecuteResult)(
                    Helpers.StoredProcedures.SP_MAINT_EXECUTE_SWAP,
                    p,
                    commandType:=CommandType.StoredProcedure)

                Return If(result, New IngredientSwapExecuteResult())
            End Using
        End Function

        Public Function GetIngredientCostContext(productId As Integer,
                                                 Optional warehouseId As Integer = 0,
                                                 Optional useStockTakeMode As Boolean = False) As IngredientCostContextResult
            If productId <= 0 Then Return New IngredientCostContextResult()

            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@ProductID", productId)
                p.Add("@WarehouseID", If(warehouseId > 0, warehouseId, 0))
                p.Add("@UseStockTakeMode", useStockTakeMode)

                Try
                    Dim res = conn.QueryFirstOrDefault(Of IngredientCostContextResult)(
                        Helpers.StoredProcedures.SP_MAINT_GET_INGREDIENT_COST_CONTEXT,
                        p,
                        commandType:=CommandType.StoredProcedure)
                    Return If(res, New IngredientCostContextResult With {.ProductID = productId})
                Catch ex As Global.System.Data.SqlClient.SqlException When ex.Number = 2812
                    Return New IngredientCostContextResult With {.ProductID = productId, .CostPolicyArabic = "متوسط التكلفة"}
                End Try
            End Using
        End Function

        Public Function ExecuteStockTakeSwapOnly(oldProductId As Integer,
                                                 newProductId As Integer,
                                                 warehouseId As Integer,
                                                 conversionRatio As Decimal) As IngredientSwapExecuteResult
            If warehouseId <= 0 Then
                Throw New ArgumentException("يرجى تحديد مخزن محدد لإنشاء بطاقة الجرد.")
            End If

            Dim identity = GetAuditIdentity()
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@OldProductID", oldProductId)
                p.Add("@NewProductID", newProductId)
                p.Add("@WarehouseID", warehouseId)
                p.Add("@ConversionRatio", If(conversionRatio <= 0D, 1D, conversionRatio))
                p.Add("@UserID", identity.UserId)
                p.Add("@UserName", identity.UserName)
                p.Add("@DeviceName", identity.DeviceName)

                Dim result = conn.QueryFirstOrDefault(Of IngredientSwapExecuteResult)(
                    Helpers.StoredProcedures.SP_MAINT_EXECUTE_STOCKTAKE_ONLY,
                    p,
                    commandType:=CommandType.StoredProcedure)
                Return If(result, New IngredientSwapExecuteResult())
            End Using
        End Function

        Public Function GetRecipeIntegrityAudit() As List(Of RecipeIntegrityIssueItem)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of RecipeIntegrityIssueItem)(
                    Helpers.StoredProcedures.SP_MAINT_GET_RECIPE_AUDIT,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetAuditLog(Optional top As Integer = 100, Optional actionType As String = Nothing) As List(Of MaintenanceAuditLogEntry)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@Top", top)
                p.Add("@ActionType", If(String.IsNullOrWhiteSpace(actionType), Nothing, actionType.Trim()))

                Return conn.Query(Of MaintenanceAuditLogEntry)(
                    Helpers.StoredProcedures.SP_MAINT_GET_AUDIT_LOG,
                    p,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function RecalculateAllRecipesUnified() As RecipeCostRecalcResult
            Return _inventoryService.RecalculateRecipesWithPreview()
        End Function
    End Class
End Namespace
