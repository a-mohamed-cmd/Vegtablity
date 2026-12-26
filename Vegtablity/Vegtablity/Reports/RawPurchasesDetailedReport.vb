Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace Reports
    ''' <summary>
    ''' سطر تفاصيل مشتريات المواد الخام والعادية مرتبطاً برقم فاتورة المشتريات.
    ''' </summary>
    Public Class RawPurchaseDetailedItem
        Public Property InvID As Integer
        Public Property InvDate As DateTime
        Public Property ProductID As Integer
        Public Property Barcode As String = ""
        Public Property ProductName As String = ""
        Public Property ProductType As Integer
        Public Property ProductTypeLabel As String = "صنف عادي"
        Public Property UnitName As String = "-"
        Public Property SupplierName As String = "مورد نقدي"
        Public Property WarehouseName As String = "-"
        Public Property Quantity As Decimal
        Public Property UnitPrice As Decimal
        Public Property TotalPrice As Decimal
        Public Property Notes As String = ""
    End Class

    ''' <summary>
    ''' تقرير تفاصيل مشتريات المواد الخام والعادية حسب الصنف وأرقام الفواتير.
    ''' </summary>
    Public Class RawPurchasesDetailedReport
        Inherits ReportModuleBase(Of RawPurchaseDetailedItem)

        Public Function Load(startDate As DateTime,
                             endDate As DateTime,
                             Optional productId As Integer = 0,
                             Optional partnerId As Integer = 0,
                             Optional warehouseId As Integer = 0) As List(Of RawPurchaseDetailedItem)
            Try
                Return QueryStoredProcedure(
                    StoredProcedures.SP_REPORT_RAWPURCHASES_DETAILED,
                    New With {
                        .StartDate = startDate.Date,
                        .EndDate = endDate.Date,
                        .ProductID = productId,
                        .PartnerID = partnerId,
                        .WarehouseID = warehouseId
                    })
            Catch ex As Exception
                Throw New Exception("تعذر تحميل تقرير تفاصيل مشتريات الخام والعادية: " & ex.Message, ex)
            End Try
        End Function

        Public Function BuildHeaders() As List(Of ReportColumnHeader)
            Return New List(Of ReportColumnHeader) From {
                CreateHeader("رقم الفاتورة", 0.85),
                CreateHeader("التاريخ", 1.1),
                CreateHeader("الصنف", 1.75),
                CreateHeader("النوع", 0.9),
                CreateHeader("المورد", 1.45),
                CreateHeader("الكمية", 1.0, True, "#0F766E"),
                CreateHeader("سعر الوحدة", 0.95),
                CreateHeader("الإجمالي", 1.1, True, "#2563EB"),
                CreateHeader("ملاحظات", 1.2)
            }
        End Function

        Public Function BuildRows(items As IEnumerable(Of RawPurchaseDetailedItem)) As List(Of ReportRowItem)
            Dim rows As New List(Of ReportRowItem)()
            Dim idx As Integer = 1
            For Each item In items
                Dim row As New ReportRowItem() With {
                    .RowNumber = idx,
                    .IsEvenRow = (idx Mod 2 = 0),
                    .RawItem = item,
                    .SearchableText = $"{item.InvID} {item.ProductName} {item.UnitName} {item.Barcode} {item.ProductTypeLabel} {item.SupplierName} {item.WarehouseName} {item.Notes} {item.InvDate:yyyy/MM/dd}"
                }
                row.Cells.Add(CreateBadgeCell($"#{item.InvID}", 0.85, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                row.Cells.Add(CreateCell(item.InvDate.ToString("yyyy/MM/dd HH:mm"), 1.1, "#475569"))
                row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 1.75, "#0F172A", True, "Left", item.Barcode))
                row.Cells.Add(CreateProductTypeBadge(item.ProductType, item.ProductTypeLabel, 0.9))
                row.Cells.Add(CreateCell(item.SupplierName, 1.45, "#334155", False, "Left", item.WarehouseName))
                row.Cells.Add(CreateCell($"{item.Quantity:N3} {item.UnitName}", 1.0, "#0F766E", True, "Center"))
                row.Cells.Add(CreateCell(item.UnitPrice.ToString("N3"), 0.95, "#475569"))
                row.Cells.Add(CreateCell(item.TotalPrice.ToString("N3"), 1.1, "#2563EB", True))
                row.Cells.Add(CreateCell(If(String.IsNullOrWhiteSpace(item.Notes), "-", item.Notes), 1.2, "#64748B"))
                rows.Add(row)
                idx += 1
            Next
            Return rows
        End Function

        Public Function BuildSummaryMetrics(items As IEnumerable(Of RawPurchaseDetailedItem)) As List(Of ReportSummaryMetric)
            Dim list = items.ToList()
            Dim invoicesCount = list.Select(Function(x) x.InvID).Distinct().Count()
            Dim productsCount = list.Select(Function(x) x.ProductID).Distinct().Count()
            Dim totalQty = list.Sum(Function(x) x.Quantity)
            Dim totalCost = list.Sum(Function(x) x.TotalPrice)
            Dim avgUnit = If(totalQty > 0D, totalCost / totalQty, 0D)

            Return New List(Of ReportSummaryMetric) From {
                CreateMetric("إجمالي بنود المشتريات", $"{list.Count:N0} بند", $"ضمن {invoicesCount:N0} فاتورة مشتريات", "🧾", "#2563EB", "#EFF6FF", "#BFDBFE"),
                CreateMetric("الأصناف المشتراة", $"{productsCount:N0} صنف", "مواد خام وأصناف عادية", "📦", "#7C3AED", "#F5F3FF", "#DDD6FE"),
                CreateMetric("إجمالي الكميات", $"{totalQty:N3}", $"متوسط سعر الوحدة: {avgUnit:N3}", "⚖️", "#0F766E", "#F0FDFA", "#99F6E4"),
                CreateMetric("إجمالي قيمة المشتريات", $"{totalCost:N3}", "إجمالي الفواتير المرحّلة للمدة", "💰", "#0284C7", "#F0F9FF", "#BAE6FD")
            }
        End Function
    End Class
End Namespace
