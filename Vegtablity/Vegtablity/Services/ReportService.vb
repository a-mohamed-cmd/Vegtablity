Imports System.Collections.Generic
Imports System.Data
Imports Dapper
Imports Vegtablity.Models
Imports Vegtablity.Helpers

Namespace Services
    Public Class ReportService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        ' 1. Product Profits
        Public Function GetProductProfits(startDate As DateTime, endDate As DateTime, orderBy As String,
                                          Optional warehouseId As Integer = 0,
                                          Optional groupByWarehouse As Boolean = False) As List(Of ReportProductProfit)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Try
                        Return conn.Query(Of ReportProductProfit)(
                            StoredProcedures.SP_REPORT_PRODUCTPROFITS,
                            New With {
                                .StartDate = startDate.Date,
                                .EndDate = endDate.Date,
                                .OrderBy = orderBy,
                                .WarehouseID = warehouseId,
                                .GroupByWarehouse = groupByWarehouse
                            },
                            commandType:=CommandType.StoredProcedure
                        ).AsList()
                    Catch sqlEx As System.Data.SqlClient.SqlException When sqlEx.Number = 8145
                        Return conn.Query(Of ReportProductProfit)(
                            StoredProcedures.SP_REPORT_PRODUCTPROFITS,
                            New With {.StartDate = startDate.Date, .EndDate = endDate.Date, .OrderBy = orderBy},
                            commandType:=CommandType.StoredProcedure
                        ).AsList()
                    End Try
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading product profits report: " & ex.Message, ex)
            End Try
        End Function

        ' 2. Invoice Profits
        Public Function GetInvoiceProfits(startDate As DateTime, endDate As DateTime, Optional warehouseId As Integer = 0) As List(Of ReportInvoiceProfit)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Try
                        Return conn.Query(Of ReportInvoiceProfit)(
                            StoredProcedures.SP_REPORT_INVOICEPROFITS,
                            New With {.StartDate = startDate.Date, .EndDate = endDate.Date, .WarehouseID = warehouseId},
                            commandType:=CommandType.StoredProcedure
                        ).AsList()
                    Catch exSql As Global.System.Data.SqlClient.SqlException When exSql.Number = 8145
                        Dim rows = conn.Query(Of ReportInvoiceProfit)(
                            StoredProcedures.SP_REPORT_INVOICEPROFITS,
                            New With {.StartDate = startDate.Date, .EndDate = endDate.Date},
                            commandType:=CommandType.StoredProcedure
                        ).AsList()
                        If warehouseId > 0 Then
                            Return rows.Where(Function(r) r.WarehouseID = warehouseId).ToList()
                        End If
                        Return rows
                    End Try
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading invoice profits report: " & ex.Message, ex)
            End Try
        End Function

        ' 3. Sales By Period
        Public Function GetSalesSummaryByPeriod(startDate As DateTime, endDate As DateTime, periodType As String) As List(Of ReportSalesSummary)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportSalesSummary)(
                        StoredProcedures.SP_REPORT_SALESSUMMARYBYPERIOD,
                        New With {.StartDate = startDate.Date, .EndDate = endDate.Date, .PeriodType = periodType},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading sales summary report: " & ex.Message, ex)
            End Try
        End Function

        ' 4. Top Customers
        Public Function GetTopCustomers(startDate As DateTime, endDate As DateTime) As List(Of ReportTopCustomer)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportTopCustomer)(
                        StoredProcedures.SP_REPORT_TOPCUSTOMERS,
                        New With {.StartDate = startDate.Date, .EndDate = endDate.Date},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading top customers report: " & ex.Message, ex)
            End Try
        End Function

        ' 5. Aging Unpaid Invoices
        Public Function GetUnpaidInvoicesAging(asOfDate As DateTime?, Optional partnerID As Integer? = Nothing, Optional startDate As DateTime? = Nothing, Optional endDate As DateTime? = Nothing) As List(Of ReportUnpaidInvoice)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportUnpaidInvoice)(
                        StoredProcedures.SP_REPORT_UNPAIDINVOICESAGING,
                        New With {
                            .AsOfDate = If(asOfDate.HasValue, CType(asOfDate.Value.Date, DateTime?), Nothing),
                            .PartnerID = partnerID,
                            .StartDate = If(startDate.HasValue, CType(startDate.Value.Date, DateTime?), Nothing),
                            .EndDate = If(endDate.HasValue, CType(endDate.Value.Date, DateTime?), Nothing)
                        },
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading aging invoices report: " & ex.Message, ex)
            End Try
        End Function

        ' 6. Inventory Valuation
        Public Function GetInventoryValuation(warehouseId As Integer) As List(Of ReportInventoryValuation)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportInventoryValuation)(
                        StoredProcedures.SP_REPORT_INVENTORYVALUATION,
                        New With {.WarehouseID = warehouseId},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading inventory valuation report: " & ex.Message, ex)
            End Try
        End Function

        ' 7. Slow Moving Stock
        Public Function GetSlowMovingStock(monthsInactive As Integer) As List(Of ReportSlowMovingStock)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportSlowMovingStock)(
                        StoredProcedures.SP_REPORT_SLOWMOVINGSTOCK,
                        New With {.MonthsInactive = monthsInactive, .ThresholdDays = 30},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading slow moving stock report: " & ex.Message, ex)
            End Try
        End Function

        ' 8. Stock Movement (Reads unified ledger StockMovements via SP with OpeningBalance & RunningBalance)
        Public Function GetStockMovement(productId As Integer, warehouseId As Integer, startDate As DateTime, endDate As DateTime) As List(Of ReportStockMovement)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportStockMovement)(
                        StoredProcedures.SP_REPORT_STOCKMOVEMENT,
                        New With {.ProductID = productId, .WarehouseID = warehouseId, .StartDate = startDate.Date, .EndDate = endDate.Date},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading stock movement report: " & ex.Message, ex)
            End Try
        End Function

        ' 9. Expenses Analysis
        Public Function GetExpensesAnalysis(startDate As DateTime, endDate As DateTime) As List(Of ReportExpenseAnalysis)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportExpenseAnalysis)(
                        StoredProcedures.SP_REPORT_EXPENSESANALYSIS,
                        New With {.StartDate = startDate.Date, .EndDate = endDate.Date},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading expenses analysis report: " & ex.Message, ex)
            End Try
        End Function

        ' 10. Quotation Status
        Public Function GetQuotationsStatus(status As String) As List(Of ReportQuotationStatus)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportQuotationStatus)(
                        StoredProcedures.SP_REPORT_QUOTATIONSSTATUS,
                        New With {.Status = status},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading quotations status report: " & ex.Message, ex)
            End Try
        End Function

        ' 11. Customer Sales Summary
        Public Function GetCustomerSalesSummary(startDate As DateTime, endDate As DateTime) As List(Of ReportCustomerSalesSummary)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportCustomerSalesSummary)(
                        StoredProcedures.SP_REPORT_CUSTOMERSALESSUMMARY,
                        New With {.StartDate = startDate.Date, .EndDate = endDate.Date},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading customer sales summary report: " & ex.Message, ex)
            End Try
        End Function

        ' 12. Customer Invoices Detail
        Public Function GetCustomerInvoicesDetail(partnerID As Integer, startDate As DateTime, endDate As DateTime) As List(Of ReportCustomerInvoiceDetail)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportCustomerInvoiceDetail)(
                        StoredProcedures.SP_REPORT_CUSTOMERINVOICESDETAIL,
                        New With {.PartnerID = partnerID, .StartDate = startDate.Date, .EndDate = endDate.Date},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading customer invoices detail report: " & ex.Message, ex)
            End Try
        End Function

        ' 13. Customer Product Sales
        Public Function GetCustomerProductSales(partnerID As Integer, startDate As DateTime, endDate As DateTime) As List(Of ReportCustomerProductSale)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportCustomerProductSale)(
                        StoredProcedures.SP_REPORT_CUSTOMERPRODUCTSALES,
                        New With {.PartnerID = partnerID, .StartDate = startDate.Date, .EndDate = endDate.Date},
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading customer product sales report: " & ex.Message, ex)
            End Try
        End Function

        ' 14. Wastage Report (تقرير الهالك)
        Public Function GetWastageReport(startDate As DateTime, endDate As DateTime,
                                         Optional warehouseID As Integer? = Nothing,
                                         Optional productID As Integer? = Nothing) As List(Of ReportWastageItem)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportWastageItem)(
                        StoredProcedures.SP_WASTAGE_REPORT,
                        New With {
                            .StartDate = startDate.Date,
                            .EndDate = endDate.Date,
                            .WarehouseID = If(warehouseID.HasValue, CObj(warehouseID.Value), CObj(DBNull.Value)),
                            .ProductID = If(productID.HasValue, CObj(productID.Value), CObj(DBNull.Value))
                        },
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading wastage report: " & ex.Message, ex)
            End Try
        End Function

        ' 15. Warehouse / Branch Sales Report (تقرير مبيعات الفروع والمخازن)
        Public Function GetWarehouseSales(startDate As DateTime, endDate As DateTime,
                                          Optional warehouseID As Integer? = Nothing) As List(Of ReportWarehouseSales)
            Dim whIdParam As Integer = If(warehouseID.HasValue AndAlso warehouseID.Value > 0, warehouseID.Value, 0)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportWarehouseSales)(
                        StoredProcedures.SP_REPORT_WAREHOUSESALES,
                        New With {
                            .StartDate = startDate.Date,
                            .EndDate = endDate.Date,
                            .WarehouseID = whIdParam
                        },
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading warehouse sales report: " & ex.Message, ex)
            End Try
        End Function

        ' 16. Purchase Invoices Report (تقرير فواتير المشتريات)
        Public Function GetPurchaseInvoicesReport(startDate As DateTime, endDate As DateTime,
                                                  Optional partnerID As Integer? = Nothing,
                                                  Optional warehouseID As Integer? = Nothing) As List(Of ReportPurchaseInvoice)
            Dim pIdParam As Integer = If(partnerID.HasValue AndAlso partnerID.Value > 0, partnerID.Value, 0)
            Dim whIdParam As Integer = If(warehouseID.HasValue AndAlso warehouseID.Value > 0, warehouseID.Value, 0)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportPurchaseInvoice)(
                        StoredProcedures.SP_REPORT_PURCHASEINVOICES,
                        New With {
                            .StartDate = startDate.Date,
                            .EndDate = endDate.Date,
                            .PartnerID = pIdParam,
                            .WarehouseID = whIdParam
                        },
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading purchase invoices report: " & ex.Message, ex)
            End Try
        End Function

        ' 17 & 18. TempOrder Delivery Reports (By DeliveryDate / By OrderDate)
        Public Function GetTempOrderDeliveryReport(startDate As DateTime,
                                                   endDate As DateTime,
                                                   dateFilterMode As String,
                                                   Optional warehouseId As Integer = 0,
                                                   Optional partnerId As Integer = 0,
                                                   Optional statusFilter As Integer = -1) As List(Of ReportTempOrderDelivery)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Return conn.Query(Of ReportTempOrderDelivery)(
                        StoredProcedures.SP_REPORT_TEMPORDER_DELIVERIES,
                        New With {
                            .StartDate = startDate.Date,
                            .EndDate = endDate.Date,
                            .DateFilterMode = If(String.IsNullOrWhiteSpace(dateFilterMode), "DeliveryDate", dateFilterMode),
                            .WarehouseID = warehouseId,
                            .PartnerID = partnerId,
                            .StatusFilter = statusFilter
                        },
                        commandType:=CommandType.StoredProcedure
                    ).AsList()
                End Using
            Catch ex As Exception
                Throw New Exception("Error loading temp order delivery report: " & ex.Message, ex)
            End Try
        End Function

    End Class
End Namespace
