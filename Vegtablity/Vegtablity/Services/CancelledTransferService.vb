Imports System
Imports System.Collections
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.Data
Imports System.Globalization
Imports System.Web.Script.Serialization
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    ''' <summary>
    ''' خدمة مستقلة لقراءة أرشيف سندات التحويل المخزني المحذوفة / الملغاة (Cancel)
    ''' تستدعي الإجراءات المخزنة المعزولة [Inventory].[sp_CancelledTransfer_*] فقط.
    ''' </summary>
    Public Class CancelledTransferService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetCancelledTransfersPaged(Optional pageNumber As Integer = 1,
                                                   Optional pageSize As Integer = 5000,
                                                   Optional fromDate As DateTime? = Nothing,
                                                   Optional toDate As DateTime? = Nothing,
                                                   Optional warehouseID As Integer? = Nothing,
                                                   Optional searchText As String = Nothing) As TransferPagedResult
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p As New DynamicParameters()
                p.Add("@PageNumber", pageNumber, DbType.Int32)
                p.Add("@PageSize", pageSize, DbType.Int32)
                p.Add("@FromDate", If(fromDate.HasValue, CObj(fromDate.Value.Date), Nothing), DbType.Date)
                p.Add("@ToDate", If(toDate.HasValue, CObj(toDate.Value.Date), Nothing), DbType.Date)
                p.Add("@WarehouseID", warehouseID, DbType.Int32)
                p.Add("@SearchText", searchText, DbType.String)

                Dim rows = conn.Query(Helpers.StoredProcedures.SP_CANCELLED_TRANSFER_GET_PAGED, p, commandType:=CommandType.StoredProcedure)
                Dim res As New TransferPagedResult()
                For Each r In rows
                    Dim d = CType(r, IDictionary(Of String, Object))
                    If res.TotalCount = 0 AndAlso d.ContainsKey("TotalCount") AndAlso d("TotalCount") IsNot Nothing Then
                        res.TotalCount = Convert.ToInt32(d("TotalCount"))
                    End If
                    res.Items.Add(New TransferHeader With {
                        .TransferID = Convert.ToInt32(d("TransferID")),
                        .TransferDate = Convert.ToDateTime(d("TransferDate")),
                        .FromWarehouseID = If(d("FromWarehouseID") Is Nothing OrElse TypeOf d("FromWarehouseID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("FromWarehouseID"))),
                        .FromWarehouseName = If(d("FromWarehouseName")?.ToString(), String.Empty),
                        .ToWarehouseID = If(d("ToWarehouseID") Is Nothing OrElse TypeOf d("ToWarehouseID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("ToWarehouseID"))),
                        .ToWarehouseName = If(d("ToWarehouseName")?.ToString(), String.Empty),
                        .TotalQty = Convert.ToDecimal(d("TotalQty")),
                        .TotalCost = Convert.ToDecimal(d("TotalCost")),
                        .UserID = If(d("UserID") Is Nothing OrElse TypeOf d("UserID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("UserID"))),
                        .UserName = If(d("UserName")?.ToString(), String.Empty),
                        .ShiftID = If(d("ShiftID") Is Nothing OrElse TypeOf d("ShiftID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("ShiftID"))),
                        .Notes = If(d("Notes")?.ToString(), String.Empty),
                        .IsPosted = False,
                        .DeviceName = If(d("DeviceName")?.ToString(), String.Empty),
                        .ArchiveID = Convert.ToInt32(d("ArchiveID")),
                        .CancelledAt = If(d("CancelledAt") Is Nothing OrElse TypeOf d("CancelledAt") Is DBNull, CType(Nothing, DateTime?), Convert.ToDateTime(d("CancelledAt"))),
                        .CancelledByUserName = If(d("CancelledByUserName")?.ToString(), String.Empty),
                        .IsCancelled = True
                    })
                Next
                Return res
            End Using
        End Function

        Public Function GetCancelledTransferById(Optional archiveID As Integer? = Nothing,
                                                 Optional originalTransferID As Integer? = Nothing) As TransferHeader
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim row = conn.QueryFirstOrDefault(
                    Helpers.StoredProcedures.SP_CANCELLED_TRANSFER_GET_BY_ID,
                    New With {.ArchiveID = archiveID, .OriginalTransferID = originalTransferID},
                    commandType:=CommandType.StoredProcedure)
                If row Is Nothing Then Return Nothing

                Dim d = CType(row, IDictionary(Of String, Object))
                Dim header As New TransferHeader With {
                    .TransferID = Convert.ToInt32(d("OriginalTransferID")),
                    .TransferDate = Convert.ToDateTime(d("TransferDate")),
                    .FromWarehouseID = If(d("FromWarehouseID") Is Nothing OrElse TypeOf d("FromWarehouseID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("FromWarehouseID"))),
                    .FromWarehouseName = If(d("FromWarehouseName")?.ToString(), String.Empty),
                    .ToWarehouseID = If(d("ToWarehouseID") Is Nothing OrElse TypeOf d("ToWarehouseID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("ToWarehouseID"))),
                    .ToWarehouseName = If(d("ToWarehouseName")?.ToString(), String.Empty),
                    .TotalQty = Convert.ToDecimal(d("TotalQty")),
                    .TotalCost = Convert.ToDecimal(d("TotalCost")),
                    .Notes = If(d("Notes")?.ToString(), String.Empty),
                    .DeviceName = If(d("DeviceName")?.ToString(), String.Empty),
                    .ShiftID = If(d("ShiftID") Is Nothing OrElse TypeOf d("ShiftID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("ShiftID"))),
                    .UserID = If(d("OriginalUserID") Is Nothing OrElse TypeOf d("OriginalUserID") Is DBNull, CType(Nothing, Integer?), Convert.ToInt32(d("OriginalUserID"))),
                    .UserName = If(d("OriginalUserName")?.ToString(), String.Empty),
                    .ArchiveID = Convert.ToInt32(d("ArchiveID")),
                    .CancelledAt = If(d("CancelledAt") Is Nothing OrElse TypeOf d("CancelledAt") Is DBNull, CType(Nothing, DateTime?), Convert.ToDateTime(d("CancelledAt"))),
                    .CancelledByUserName = If(d("CancelledByUserName")?.ToString(), String.Empty),
                    .IsPosted = False,
                    .IsCancelled = True,
                    .Details = New ObservableCollection(Of InvoiceDetail)()
                }

                Dim jsonText = If(d("TransferSnapshotJson")?.ToString(), String.Empty)
                If Not String.IsNullOrWhiteSpace(jsonText) Then
                    Try
                        Dim ser As New JavaScriptSerializer() With {.MaxJsonLength = Integer.MaxValue}
                        Dim root = TryCast(ser.DeserializeObject(jsonText), Dictionary(Of String, Object))
                        If root IsNot Nothing AndAlso root.ContainsKey("TransferDetails") Then
                            Dim detList = TryCast(root("TransferDetails"), IEnumerable)
                            If detList IsNot Nothing Then
                                For Each obj In detList
                                    Dim det = TryCast(obj, Dictionary(Of String, Object))
                                    If det Is Nothing Then Continue For
                                    Dim item As New InvoiceDetail With {
                                        .DetID = GetInt(det, "DetailID"),
                                        .InvID = header.TransferID,
                                        .ProductID = GetInt(det, "ProductID"),
                                        .Barcode = GetStr(det, "Barcode"),
                                        .ProductName = GetStr(det, "ProductName"),
                                        .ProductNameEn = GetStr(det, "ProductNameEn"),
                                        .UnitName = GetStr(det, "UnitName"),
                                        .Quantity = GetDec(det, "Quantity"),
                                        .UnitPrice = GetDec(det, "UnitCost")
                                    }
                                    item.CalculateTotal()
                                    header.Details.Add(item)
                                Next
                            End If
                        End If
                    Catch
                    End Try
                End If

                Return header
            End Using
        End Function

        Private Shared Function GetStr(d As Dictionary(Of String, Object), key As String) As String
            If d Is Nothing OrElse Not d.ContainsKey(key) OrElse d(key) Is Nothing Then Return String.Empty
            Return d(key).ToString()
        End Function

        Private Shared Function GetInt(d As Dictionary(Of String, Object), key As String) As Integer
            If d Is Nothing OrElse Not d.ContainsKey(key) OrElse d(key) Is Nothing Then Return 0
            Dim v As Integer
            Integer.TryParse(d(key).ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, v)
            Return v
        End Function

        Private Shared Function GetDec(d As Dictionary(Of String, Object), key As String) As Decimal
            If d Is Nothing OrElse Not d.ContainsKey(key) OrElse d(key) Is Nothing Then Return 0D
            Dim v As Decimal
            Decimal.TryParse(d(key).ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, v)
            Return v
        End Function
    End Class
End Namespace
