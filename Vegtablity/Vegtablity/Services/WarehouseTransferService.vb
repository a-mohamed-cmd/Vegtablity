Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.Data
Imports System.Linq
Imports System.Web.Script.Serialization
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    ''' <summary>خدمة التحويلات المخزنية عبر الإجراءات المخزنة فقط بنمط MVVM.</summary>
    Public Class WarehouseTransferService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetProductCostForTransfer(productID As Integer, fromWarehouseID As Integer) As ProductCostResolutionResult
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim res = conn.QueryFirstOrDefault(Of ProductCostResolutionResult)(
                        Helpers.StoredProcedures.SP_TRANSFER_GET_PRODUCT_COST,
                        New With {.ProductID = productID, .WarehouseID = fromWarehouseID},
                        commandType:=CommandType.StoredProcedure)
                    If res IsNot Nothing Then Return res
                End Using
            Catch
            End Try
            Return New ProductCostResolutionResult With {.ResolvedCost = 0D, .PriceSource = "ZeroFallback"}
        End Function

        Public Function SaveTransfer(header As TransferHeader,
                                     details As IEnumerable(Of InvoiceDetail),
                                     postImmediately As Boolean) As Integer
            Dim validRows = details.Where(Function(d) d IsNot Nothing AndAlso d.ProductID > 0 AndAlso d.Quantity > 0).
                                    Select(Function(d) New With {
                                        .ProductID = d.ProductID,
                                        .Quantity = d.Quantity,
                                        .UnitCost = d.UnitPrice
                                    }).ToList()

            Dim json = New JavaScriptSerializer().Serialize(validRows)

            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@TransferID", header.TransferID, DbType.Int32, ParameterDirection.InputOutput)
                p.Add("@TransferDate", header.TransferDate, DbType.DateTime)
                p.Add("@FromWarehouseID", If(header.FromWarehouseID, 0), DbType.Int32)
                p.Add("@ToWarehouseID", If(header.ToWarehouseID, 0), DbType.Int32)
                p.Add("@UserID", If(header.UserID, 1), DbType.Int32)
                p.Add("@ShiftID", header.ShiftID, DbType.Int32)
                p.Add("@Notes", header.Notes, DbType.String)
                p.Add("@IsPosted", postImmediately, DbType.Boolean)
                p.Add("@DeviceName", header.DeviceName, DbType.String)
                p.Add("@ClientRequestId", header.ClientRequestId, DbType.String)
                p.Add("@DetailsJson", json, DbType.String)

                conn.Execute(Helpers.StoredProcedures.SP_TRANSFER_SAVE_JSON, p, commandType:=CommandType.StoredProcedure)
                Dim savedId = p.Get(Of Integer)("@TransferID")
                Return savedId
            End Using
        End Function

        Public Sub PostTransfer(transferID As Integer, userID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(
                    Helpers.StoredProcedures.SP_TRANSFER_POST,
                    New With {.TransferID = transferID, .UserID = userID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Sub

        Public Sub UnpostTransfer(transferID As Integer, userID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(
                    Helpers.StoredProcedures.SP_TRANSFER_UNPOST,
                    New With {.TransferID = transferID, .UserID = userID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Sub

        Public Function CheckUnpostImpact(transferID As Integer) As UnpostImpactResult
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim res = conn.QueryFirstOrDefault(Of UnpostImpactResult)(
                        Helpers.StoredProcedures.SP_TRANSFER_CHECK_UNPOST_IMPACT,
                        New With {.TransferID = transferID},
                        commandType:=CommandType.StoredProcedure)
                    If res IsNot Nothing Then Return res
                End Using
            Catch
            End Try
            Return New UnpostImpactResult With {.HasImpact = False}
        End Function

        Public Sub DeleteTransfer(transferID As Integer, Optional userID As Integer? = Nothing)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(
                    Helpers.StoredProcedures.SP_TRANSFER_DELETE,
                    New With {.TransferID = transferID, .UserID = userID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Sub

        Public Function GetTransferByID(transferID As Integer) As TransferHeader
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Using multi = conn.QueryMultiple(
                    Helpers.StoredProcedures.SP_TRANSFER_GET_BY_ID,
                    New With {.TransferID = transferID},
                    commandType:=CommandType.StoredProcedure)

                    Dim header = multi.ReadFirstOrDefault(Of TransferHeader)()
                    If header Is Nothing Then Return Nothing

                    Dim rawDetails = multi.Read(Of TransferDetailRecord)().ToList()
                    header.Details = New ObservableCollection(Of InvoiceDetail)(
                        rawDetails.Select(Function(r) New InvoiceDetail With {
                            .DetID = r.DetailID,
                            .InvID = r.TransferID,
                            .ProductID = r.ProductID,
                            .Barcode = r.Barcode,
                            .ProductName = r.ProductName,
                            .ProductNameEn = r.ProductNameEn,
                            .UnitName = r.UnitName,
                            .Quantity = r.Quantity,
                            .UnitPrice = r.UnitCost,
                            .CostPrice = r.AvailableQtyInFromWarehouse
                        }))
                    Return header
                End Using
            End Using
        End Function

        Public Function GetTransfersPaged(pageNumber As Integer,
                                          pageSize As Integer,
                                          Optional fromDate As DateTime? = Nothing,
                                          Optional toDate As DateTime? = Nothing,
                                          Optional warehouseID As Integer? = Nothing,
                                          Optional statusFilter As Integer? = Nothing,
                                          Optional searchText As String = Nothing) As TransferPagedResult
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@PageNumber", pageNumber, DbType.Int32)
                p.Add("@PageSize", pageSize, DbType.Int32)
                p.Add("@FromDate", If(fromDate.HasValue, CObj(fromDate.Value.Date), Nothing), DbType.Date)
                p.Add("@ToDate", If(toDate.HasValue, CObj(toDate.Value.Date), Nothing), DbType.Date)
                p.Add("@WarehouseID", warehouseID, DbType.Int32)
                p.Add("@StatusFilter", statusFilter, DbType.Int32)
                p.Add("@SearchText", searchText, DbType.String)

                Dim rows = conn.Query(Helpers.StoredProcedures.SP_TRANSFER_GET_PAGED, p, commandType:=CommandType.StoredProcedure).ToList()
                Dim res As New TransferPagedResult()
                For Each r In rows
                    Dim d = CType(r, IDictionary(Of String, Object))
                    If res.TotalCount = 0 AndAlso d.ContainsKey("TotalCount") AndAlso d("TotalCount") IsNot Nothing Then
                        res.TotalCount = Convert.ToInt32(d("TotalCount"))
                    End If
                    res.Items.Add(New TransferHeader With {
                        .TransferID = Convert.ToInt32(d("TransferID")),
                        .TransferDate = Convert.ToDateTime(d("TransferDate")),
                        .FromWarehouseID = Convert.ToInt32(d("FromWarehouseID")),
                        .FromWarehouseName = If(d("FromWarehouseName")?.ToString(), String.Empty),
                        .ToWarehouseID = Convert.ToInt32(d("ToWarehouseID")),
                        .ToWarehouseName = If(d("ToWarehouseName")?.ToString(), String.Empty),
                        .TotalQty = Convert.ToDecimal(d("TotalQty")),
                        .TotalCost = Convert.ToDecimal(d("TotalCost")),
                        .UserID = If(d("UserID") Is Nothing OrElse TypeOf d("UserID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("UserID"))),
                        .UserName = If(d("UserName")?.ToString(), String.Empty),
                        .ShiftID = If(d("ShiftID") Is Nothing OrElse TypeOf d("ShiftID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("ShiftID"))),
                        .Notes = If(d("Notes")?.ToString(), String.Empty),
                        .IsPosted = Convert.ToBoolean(d("IsPosted")),
                        .DeviceName = If(d("DeviceName")?.ToString(), String.Empty)
                    })
                Next
                Return res
            End Using
        End Function
    End Class
End Namespace
