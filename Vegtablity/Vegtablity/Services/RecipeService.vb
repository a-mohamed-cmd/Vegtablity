Imports System.Data
Imports System.Data.SqlClient
Imports System.Xml.Linq
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    Public Class RecipeService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetAllRecipes() As List(Of Recipe)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Recipe)(
                    Helpers.StoredProcedures.SP_RECIPE_GETALL,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetRecipesPaged(pageNumber As Integer, pageSize As Integer, Optional searchText As String = Nothing) As (Data As List(Of Recipe), TotalCount As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@PageNumber", pageNumber)
                p.Add("@PageSize", pageSize)
                Dim cleanSearch = If(String.IsNullOrWhiteSpace(searchText), Nothing, searchText.Trim())
                p.Add("@SearchText", cleanSearch)

                Try
                    Using multi = conn.QueryMultiple(Helpers.StoredProcedures.SP_RECIPE_GETALL, p, commandType:=CommandType.StoredProcedure)
                        Dim totalCount = multi.Read(Of Integer)().FirstOrDefault()
                        Dim data = multi.Read(Of Recipe)().ToList()
                        Return (data, totalCount)
                    End Using
                Catch ex As SqlException When ex.Number = 8145
                    Dim fallback As New DynamicParameters()
                    fallback.Add("@PageNumber", pageNumber)
                    fallback.Add("@PageSize", pageSize)

                    Using multi = conn.QueryMultiple(Helpers.StoredProcedures.SP_RECIPE_GETALL, fallback, commandType:=CommandType.StoredProcedure)
                        Dim totalCount = multi.Read(Of Integer)().FirstOrDefault()
                        Dim data = multi.Read(Of Recipe)().ToList()
                        Return (data, totalCount)
                    End Using
                End Try
            End Using
        End Function

        Public Function GetRecipeByProduct(productID As Integer, Optional warehouseID As Integer? = Nothing) As Recipe
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@ProductID", productID)
                p.Add("@WarehouseID", warehouseID)

                Using multi = conn.QueryMultiple(Helpers.StoredProcedures.SP_RECIPE_GETBYPRODUCT, p, commandType:=CommandType.StoredProcedure)
                    Dim recipeHeader = multi.Read(Of Recipe)().FirstOrDefault()
                    If recipeHeader IsNot Nothing Then
                        recipeHeader.Details = multi.Read(Of RecipeDetail)().ToList()
                    End If
                    Return recipeHeader
                End Using
            End Using
        End Function

        Public Function SaveRecipe(productID As Integer, notes As String, details As List(Of RecipeDetail), Optional warehouseID As Integer? = Nothing, Optional yieldQty As Decimal = 1D) As Integer
            If yieldQty <= 0D Then
                Throw New ArgumentException("يجب أن تكون الكمية المنتجة من الوصفة أكبر من صفر.")
            End If
            ' Construct XML format: <Details><Detail><IngredientProductID>1</IngredientProductID><Qty>0.5</Qty><Cost>10</Cost></Detail></Details>
            Dim xmlDoc As New XElement("Details",
                From d In details
                Select New XElement("Detail",
                    New XElement("IngredientProductID", d.IngredientProductID),
                    New XElement("Qty", d.Qty),
                    New XElement("Cost", d.UnitCost)
                )
            )

            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@ProductID", productID)
                p.Add("@Notes", notes)
                p.Add("@DetailsXML", xmlDoc.ToString())
                p.Add("@WarehouseID", warehouseID)
                p.Add("@YieldQty", yieldQty)
                Dim currentUserId = If(Services.Session.CurrentUser IsNot Nothing AndAlso Services.Session.CurrentUser.UserID > 0, CType(Services.Session.CurrentUser.UserID, Integer?), Nothing)
                If currentUserId.HasValue Then
                    p.Add("@UserID", currentUserId.Value)
                Else
                    p.Add("@UserID", CType(Nothing, Integer?))
                End If
                p.Add("@DeviceName", Environment.MachineName)

                Try
                    Return conn.ExecuteScalar(Of Integer)(
                        Helpers.StoredProcedures.SP_RECIPE_SAVE_XML,
                        p,
                        commandType:=CommandType.StoredProcedure)
                Catch ex As SqlException When ex.Number = 8145
                    Try
                        Dim midParams As New DynamicParameters()
                        midParams.Add("@ProductID", productID)
                        midParams.Add("@Notes", notes)
                        midParams.Add("@DetailsXML", xmlDoc.ToString())
                        midParams.Add("@WarehouseID", warehouseID)
                        midParams.Add("@YieldQty", yieldQty)
                        If currentUserId.HasValue Then
                            midParams.Add("@UserID", currentUserId.Value)
                        End If
                        Return conn.ExecuteScalar(Of Integer)(
                            Helpers.StoredProcedures.SP_RECIPE_SAVE_XML,
                            midParams,
                            commandType:=CommandType.StoredProcedure)
                    Catch exInner As SqlException When exInner.Number = 8145
                        Dim legacyParams As New DynamicParameters()
                        legacyParams.Add("@ProductID", productID)
                        legacyParams.Add("@Notes", notes)
                        legacyParams.Add("@DetailsXML", xmlDoc.ToString())
                        legacyParams.Add("@WarehouseID", warehouseID)
                        legacyParams.Add("@YieldQty", yieldQty)
                        Return conn.ExecuteScalar(Of Integer)(
                            Helpers.StoredProcedures.SP_RECIPE_SAVE_XML,
                            legacyParams,
                            commandType:=CommandType.StoredProcedure)
                    End Try
                End Try
            End Using
        End Function

        Public Sub DeleteRecipe(recipeID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim currentUserId = If(Services.Session.CurrentUser IsNot Nothing AndAlso Services.Session.CurrentUser.UserID > 0, CType(Services.Session.CurrentUser.UserID, Integer?), Nothing)
                Dim p As New DynamicParameters()
                p.Add("@RecipeID", recipeID)
                p.Add("@UserID", currentUserId)
                p.Add("@DeviceName", Environment.MachineName)

                Try
                    conn.Execute(
                        Helpers.StoredProcedures.SP_RECIPE_DELETE,
                        p,
                        commandType:=CommandType.StoredProcedure)
                Catch ex As SqlException When ex.Number = 8145
                    conn.Execute(
                        Helpers.StoredProcedures.SP_RECIPE_DELETE,
                        New With {.RecipeID = recipeID},
                        commandType:=CommandType.StoredProcedure)
                End Try
            End Using
        End Sub
    End Class
End Namespace
