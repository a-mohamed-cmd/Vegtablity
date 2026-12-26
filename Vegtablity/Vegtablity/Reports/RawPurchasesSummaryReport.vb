Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace Reports
    ''' <summary>
    ''' سطر ملخص مشتريات المواد الخام والعادية مجمّعاً حسب الصنف خلال الفترة.
    ''' </summary>
    Public Class RawPurchaseSummaryItem
        Public Property ProductID As Integer
        Public Property Barcode As String = ""
        Public Property ProductName As String = ""
        Public Property ProductType As Integer
        Public Property ProductTypeLabel As String = "صنف عادي"
        Public Property UnitName As String = "-"
        Public Property InvoicesCount As Integer
        Public Property TotalQuantity As Decimal
        Public Property AvgUnitPrice As Decimal
        Public Property MinUnitPrice As Decimal
        Public Property MaxUnitPrice As Decimal
        Public Property TotalPurchaseAmount As Decimal
    End Class

    ''' <summary>
    ''' تقرير كميات ومتوسط أسعار وإجمالي مشتريات الخام والعادية مجمّعاً حسب الصنف.
    ''' </summary>
    Public Class RawPurchasesSummaryReport
        Inherits ReportModuleBase(Of RawPurchaseSummaryItem)

        Public Function Load(startDate As DateTime,
                             endDate As DateTime,
                             Optional productId As Integer = 0,
                             Optional partnerId As Integer = 0,
                             Optional warehouseId As Integer = 0) As List(Of RawPurchaseSummaryItem)
            Try
                Return QueryStoredProcedure(
                    StoredProcedures.SP_REPORT_RAWPURCHASES_SUMMARY,
                    New With {
                        .StartDate = startDate.Date,
                        .EndDate = endDate.Date,
                        .ProductID = productId,
                        .PartnerID = partnerId,
                        .WarehouseID = warehouseId
                    })
            Catch ex As Exception
                Throw New Exception("تعذر تحميل تقرير ملخص مشتريات الخام والعادية: " & ex.Message, ex)
            End Try
        End Function

        Public Function BuildHeaders() As List(Of ReportColumnHeader)
            Return New List(Of ReportColumnHeader) From {
                CreateHeader("الصنف", 2.0),
                CreateHeader("النوع", 0.95),
                CreateHeader("الوحدة", 0.85),
                CreateHeader("عدد الفواتير", 0.9),
                CreateHeader("إجمالي الكميات", 1.15, True, "#0F766E"),
                CreateHeader("متوسط سعر الوحدة", 1.25, True, "#D97706"),
                CreateHeader("إجمالي سعر الشراء", 1.3, True, "#2563EB")
            }
        End Function

        Public Function BuildRows(items As IEnumerable(Of RawPurchaseSummaryItem)) As List(Of ReportRowItem)
            Dim rows As New List(Of ReportRowItem)()
            Dim idx As Integer = 1
            For Each item In items
                Dim priceRangeSub As String = If(item.MinUnitPrice <> item.MaxUnitPrice,
                    $"أدنى: {item.MinUnitPrice:N3} | أعلى: {item.MaxUnitPrice:N3}",
                    String.Empty)

                Dim row As New ReportRowItem() With {
                    .RowNumber = idx,
                    .IsEvenRow = (idx Mod 2 = 0),
                    .RawItem = item,
                    .SearchableText = $"{item.ProductID} {item.ProductName} {item.Barcode} {item.ProductTypeLabel} {item.UnitName}"
                }
                row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 2.0, "#0F172A", True, "Left", item.Barcode))
                row.Cells.Add(CreateProductTypeBadge(item.ProductType, item.ProductTypeLabel, 0.95))
                row.Cells.Add(CreateCell(item.UnitName, 0.85, "#475569", False, "Center"))
                row.Cells.Add(CreateBadgeCell($"{item.InvoicesCount:N0} فاتورة", 0.9, "#334155", "#F1F5F9", "#CBD5E1"))
                row.Cells.Add(CreateCell(item.TotalQuantity.ToString("N3"), 1.15, "#0F766E", True, "Center"))
                row.Cells.Add(CreateCell(item.AvgUnitPrice.ToString("N3"), 1.25, "#D97706", True, "Left", priceRangeSub))
                row.Cells.Add(CreateCell(item.TotalPurchaseAmount.ToString("N3"), 1.3, "#2563EB", True))
                rows.Add(row)
                idx += 1
            Next
            Return rows
        End Function

        Public Function BuildSummaryMetrics(items As IEnumerable(Of RawPurchaseSummaryItem)) As List(Of ReportSummaryMetric)
            Dim list = items.ToList()
            Dim rawCount = list.Where(Function(x) x.ProductType = 0).Count()
            Dim normalCount = list.Count - rawCount
            Dim totalQty = list.Sum(Function(x) x.TotalQuantity)
            Dim totalAmount = list.Sum(Function(x) x.TotalPurchaseAmount)
            Dim weightedAvg = If(totalQty > 0D, totalAmount / totalQty, 0D)

            Return New List(Of ReportSummaryMetric) From {
                CreateMetric("عدد الأصناف المجمّعة", $"{list.Count:N0} صنف", $"خام: {rawCount:N0} | عادي: {normalCount:N0}", "📦", "#2563EB", "#EFF6FF", "#BFDBFE"),
                CreateMetric("إجمالي الكميات المشتراة", $"{totalQty:N3}", "مجموع الكميات لكافة الأصناف", "⚖️", "#0F766E", "#F0FDFA", "#99F6E4"),
                CreateMetric("المتوسط العام للوحدة", $"{weightedAvg:N3}", "مرجّح بالكميات خلال المدة", "📊", "#D97706", "#FFFBEB", "#FDE68A"),
                CreateMetric("إجمالي سعر الشراء", $"{totalAmount:N3}", "إجمالي مشتريات الخام والعادية", "💰", "#0284C7", "#F0F9FF", "#BAE6FD")
            }
        End Function
    End Class
End Namespace
