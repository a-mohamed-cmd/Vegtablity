Imports System.Data
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    Public Class ProductService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetAllProducts() As List(Of Product)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Product)(
                    Helpers.StoredProcedures.SP_PRODUCT_GETALL,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function SearchProducts(searchText As String) As List(Of Product)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Product)(
                    Helpers.StoredProcedures.SP_PRODUCT_SEARCH,
                    New With {.SearchText = searchText},
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetProductsPaged(pageNumber As Integer, pageSize As Integer, Optional searchText As String = Nothing) As PagedResult(Of Product)
            Dim result As New PagedResult(Of Product)()
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim p As New DynamicParameters()
                    p.Add("@PageNumber", pageNumber)
                    p.Add("@PageSize", pageSize)
                    p.Add("@SearchText", searchText)

                    Using multi = conn.QueryMultiple(Helpers.StoredProcedures.SP_PRODUCT_GETPAGED, p, commandType:=CommandType.StoredProcedure)
                        result.TotalCount = multi.Read(Of Integer)().FirstOrDefault()
                        result.Data = multi.Read(Of Product)().ToList()
                    End Using
                End Using
            Catch ex As Exception
                ' Fallback or log error
            End Try
            Return result
        End Function
        Public Function GetProductByBarcode(barcode As String) As Product
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of Product)(
                        Helpers.StoredProcedures.SP_PRODUCT_GETBYBARCODE,
                        New With {.Barcode = barcode},
                        commandType:=CommandType.StoredProcedure).FirstOrDefault()
                End Using
            Catch ex As Exception
                Return Nothing
            End Try
        End Function
        Public Function GetProductPricingForInvoice(barcode As String, partnerID As Integer) As ProductPricingInfo
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim p As New DynamicParameters()
                    p.Add("@Barcode", barcode)
                    p.Add("@PartnerID", partnerID)
                    Return conn.Query(Of ProductPricingInfo)(
                        Helpers.StoredProcedures.SP_SALES_GETPRODUCTPRICING_INVOICE,
                        p,
                        commandType:=CommandType.StoredProcedure).FirstOrDefault()
                End Using
            Catch ex As Exception
                Return Nothing
            End Try
        End Function
        Public Function GetProductsForPurchase() As List(Of Product)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Product)(
                    Helpers.StoredProcedures.SP_PRODUCT_GETFORPURCHASE,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetProductsForSales() As List(Of Product)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Product)(
                    Helpers.StoredProcedures.SP_PRODUCT_GETFORSALES,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetProductsForRecipeIngredients(Optional warehouseID As Integer? = Nothing,
                                                      Optional includeManufactured As Boolean = False,
                                                      Optional onlyPositiveStock As Boolean = False,
                                                      Optional forStockTake As Boolean = False) As List(Of Product)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@WarehouseID", warehouseID)
                If includeManufactured Then p.Add("@IncludeManufactured", True)
                If onlyPositiveStock Then p.Add("@OnlyPositiveStock", True)
                If forStockTake Then p.Add("@ForStockTake", True)
                Return conn.Query(Of Product)(
                    Helpers.StoredProcedures.SP_PRODUCT_GETFORRECIPEINGREDIENTS,
                    p,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetProductsForRecipeTarget(Optional warehouseID As Integer? = Nothing) As List(Of Product)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@WarehouseID", warehouseID)
                Return conn.Query(Of Product)(
                    Helpers.StoredProcedures.SP_PRODUCT_GETFORRECIPETARGET,
                    p,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function
    End Class
End Namespace
