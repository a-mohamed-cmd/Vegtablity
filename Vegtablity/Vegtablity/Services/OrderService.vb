Imports System.Data
Imports Dapper
Imports Vegtablity.Models
Imports System.Collections.ObjectModel

Namespace Services
    Public Class OrderService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetDailyOrdersReport(deliveryDate As DateTime) As DailyOrdersReportData
            Dim report As New DailyOrdersReportData() With {
                .ReportDate = deliveryDate.Date
            }
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim formattedDate = deliveryDate.ToString("yyyy-MM-dd")
                    Using multi = conn.QueryMultiple(
                        Helpers.StoredProcedures.SP_TEMPORDER_GETDAILYDELIVERIES_REPORT,
                        New With {.DeliveryDate = formattedDate},
                        commandType:=CommandType.StoredProcedure)

                        Dim ordersList = multi.Read(Of DailyOrder)().ToList()
                        Dim detailRows = multi.Read(Of DailyOrderDetailRow)().ToList()
                        Dim aggregated = multi.Read(Of DailyOrderAggregatedItem)().ToList()

                        Dim detailsLookup = detailRows.GroupBy(Function(d) d.InvID).ToDictionary(Function(g) g.Key, Function(g) g.ToList())
                        For Each ord In ordersList
                            Dim items As List(Of DailyOrderDetailRow) = Nothing
                            If detailsLookup.TryGetValue(ord.InvID, items) Then
                                ord.Details = New ObservableCollection(Of InvoiceDetail)(items)
                            Else
                                ord.Details = New ObservableCollection(Of InvoiceDetail)()
                            End If
                        Next

                        report.Orders = ordersList
                        report.AggregatedItems = aggregated
                    End Using
                End Using
            Catch
                ' Keep empty report safely on failure
            End Try
            Return report
        End Function

        Public Function GetDailyOrders(deliveryDate As DateTime) As List(Of DailyOrder)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim formattedDate = deliveryDate.ToString("yyyy-MM-dd")
                    Return conn.Query(Of DailyOrder)(
                        Helpers.StoredProcedures.SP_TEMPORDER_GETDAILYDELIVERIES,
                        New With {.DeliveryDate = formattedDate},
                        commandType:=CommandType.StoredProcedure).AsList()
                End Using
            Catch ex As Exception
                Return New List(Of DailyOrder)()
            End Try
        End Function

        Public Function GetInvoiceDetails(invID As Integer) As List(Of InvoiceDetail)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of InvoiceDetail)(
                        Helpers.StoredProcedures.SP_INVOICEDETAIL_GETBYINVID,
                        New With {.InvID = invID},
                        commandType:=CommandType.StoredProcedure).AsList()
                End Using
            Catch ex As Exception
                Return New List(Of InvoiceDetail)()
            End Try
        End Function
    End Class
End Namespace
