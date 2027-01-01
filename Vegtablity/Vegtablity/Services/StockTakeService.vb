Imports System.Data
Imports Dapper
Imports Vegtablity.Models
Imports System.Xml.Linq

Namespace Services
    Public Class StockTakeService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        ' Get paginated stock take history
        Public Function GetStockTakeHistory(pageNumber As Integer, pageSize As Integer) As PagedResult(Of StockTakeHeader)
            Dim result As New PagedResult(Of StockTakeHeader)()
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim p As New DynamicParameters()
                    p.Add("@PageNumber", pageNumber)
                    p.Add("@PageSize", pageSize)

                    Using multi = conn.QueryMultiple(Helpers.StoredProcedures.SP_STOCKTAKE_GETALL, p, commandType:=CommandType.StoredProcedure)
                        result.TotalCount = multi.Read(Of Integer)().FirstOrDefault()
                        result.Data = multi.Read(Of StockTakeHeader)().ToList()
                    End Using
                End Using
            Catch ex As Exception
                ' Log error
            End Try
            Return result
        End Function

        ' Get Stock Take Details
        Public Function GetStockTakeDetails(stockTakeID As Integer) As List(Of StockTakeDetails)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim p As New DynamicParameters()
                    p.Add("@StockTakeID", stockTakeID)
                    Return conn.Query(Of StockTakeDetails)(
                        Helpers.StoredProcedures.SP_STOCKTAKE_GETDETAILS, p,
                        commandType:=CommandType.StoredProcedure).AsList()
                End Using
            Catch ex As Exception
                Return New List(Of StockTakeDetails)()
            End Try
        End Function

        ' Save Stock Take (Draft)
        Public Function SaveStockTake(header As StockTakeHeader, details As List(Of StockTakeDetails)) As Integer
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim xml As New XElement("Details",
                        From d In details
                        Select New XElement("Item",
                            New XAttribute("ProductID", d.ProductID),
                            New XAttribute("SystemQuantity", d.SystemQuantity),
                            New XAttribute("ActualQuantity", d.ActualQuantity),
                            New XAttribute("CostPrice", d.CostPrice)
                        )
                    )

                    Dim resolvedDeviceName As String = If(Not String.IsNullOrWhiteSpace(header.DeviceName), header.DeviceName.Trim(), Environment.MachineName)

                    Dim p As New DynamicParameters()
                    p.Add("@StockTakeID", header.StockTakeID, dbType:=DbType.Int32, direction:=ParameterDirection.InputOutput)
                    p.Add("@StockTakeDate", header.StockTakeDate)
                    p.Add("@UserID", header.UserID)
                    p.Add("@WarehouseID", header.WarehouseID)
                    p.Add("@TotalDifferenceValue", header.TotalDifferenceValue)
                    p.Add("@Notes", header.Notes)
                    p.Add("@DetailsXml", xml.ToString(), dbType:=DbType.Xml)
                    p.Add("@UserName", header.UserName)
                    p.Add("@DeviceName", resolvedDeviceName)

                    conn.Execute(Helpers.StoredProcedures.SP_STOCKTAKE_SAVE_XML, p, commandType:=CommandType.StoredProcedure)
                    
                    Return p.Get(Of Integer)("@StockTakeID")
                End Using
            Catch ex As Exception
                Throw New Exception("حدث خطأ أثناء حفظ الجرد: " & ex.Message)
            End Try
        End Function

        ' Approve Stock Take
        Public Sub ApproveStockTake(stockTakeID As Integer, approvedBy As Integer)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim p As New DynamicParameters()
                    p.Add("@StockTakeID", stockTakeID)
                    p.Add("@ApprovedBy", approvedBy)
                    conn.Execute(Helpers.StoredProcedures.SP_STOCKTAKE_APPROVE, p, commandType:=CommandType.StoredProcedure)
                End Using
            Catch ex As Exception
                Throw New Exception("حدث خطأ أثناء اعتماد الجرد: " & ex.Message)
            End Try
        End Sub

        Public Function GetCurrentProductBalances(warehouseID As Integer, productIds As IEnumerable(Of Integer)) As Dictionary(Of Integer, StockTakeCurrentBalance)
            Dim result As New Dictionary(Of Integer, StockTakeCurrentBalance)()
            If warehouseID <= 0 OrElse productIds Is Nothing Then Return result

            Dim distinctIds = productIds.Where(Function(id) id > 0).Distinct().ToList()
            If distinctIds.Count = 0 Then Return result

            Try
                Dim ser As New System.Web.Script.Serialization.JavaScriptSerializer()
                Dim payload = distinctIds.Select(Function(pid) New With {.ProductID = pid}).ToList()
                Dim jsonPayload = ser.Serialize(payload)

                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim p As New DynamicParameters()
                    p.Add("@WarehouseID", warehouseID)
                    p.Add("@ProductIdsJson", jsonPayload, dbType:=DbType.String)

                    Dim rows = conn.Query(Of StockTakeCurrentBalance)(
                        Helpers.StoredProcedures.SP_STOCKTAKE_GETCURRENTBALANCES,
                        p,
                        commandType:=CommandType.StoredProcedure)

                    For Each row In rows
                        If row IsNot Nothing AndAlso row.ProductID > 0 AndAlso Not result.ContainsKey(row.ProductID) Then
                            result(row.ProductID) = row
                        End If
                    Next
                    Return result
                End Using
            Catch ex As System.Data.SqlClient.SqlException
                ' Fallback if sp_StockTake_GetCurrentBalances has not been deployed yet
                Dim invService As New InventoryService()
                For Each pid In distinctIds
                    Dim sysQty As Decimal = 0D
                    Dim costVal As Decimal = 0D
                    Try
                        sysQty = invService.GetStockByProduct(pid, warehouseID)
                    Catch
                        sysQty = 0D
                    End Try
                    Try
                        Dim costRes = invService.GetProductCostByPolicy(pid, warehouseID, "StockTake")
                        If costRes IsNot Nothing AndAlso costRes.ResolvedCost > 0D Then
                            costVal = costRes.ResolvedCost
                        Else
                            costVal = invService.GetAvgCostByProduct(pid, warehouseID)
                        End If
                    Catch
                        costVal = 0D
                    End Try
                    result(pid) = New StockTakeCurrentBalance() With {
                        .ProductID = pid,
                        .SystemQuantity = sysQty,
                        .CostPrice = costVal
                    }
                Next
                Return result
            End Try
        End Function
    End Class
End Namespace
