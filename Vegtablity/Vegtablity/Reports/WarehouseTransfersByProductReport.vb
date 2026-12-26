Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace Reports
    ''' <summary>
    ''' سطر ملخص التحويلات المخزنية مجمّعاً حسب الصنف المحوّل.
    ''' </summary>
    Public Class WarehouseTransferByProductItem
        Public Property ProductID As Integer
        Public Property Barcode As String = ""
        Public Property ProductName As String = ""
        Public Property ProductType As Integer
        Public Property ProductTypeLabel As String = "صنف عادي"
        Public Property UnitName As String = "-"
        Public Property TransfersCount As Integer
        Public Property TotalQuantity As Decimal
        Public Property AvgUnitCost As Decimal
        Public Property TotalCost As Decimal
    End Class

    ''' <summary>
    ''' تقرير التحويلات المخزنية مجمّعاً حسب الأصناف المحوّلة مع دعم فلاتر المستودع الصادر/الوارد والصنف والحالة.
    ''' </summary>
    Public Class WarehouseTransfersByProductReport
        Inherits ReportModuleBase(Of WarehouseTransferByProductItem)

        Public Function Load(startDate As DateTime,
                             endDate As DateTime,
                             Optional fromWarehouseId As Integer = 0,
                             Optional toWarehouseId As Integer = 0,
                             Optional productId As Integer = 0,
                             Optional statusFilter As Integer = -1) As List(Of WarehouseTransferByProductItem)
            Try
                Return QueryStoredProcedure(
                    StoredProcedures.SP_REPORT_TRANSFERS_BY_PRODUCT,
                    New With {
                        .StartDate = startDate.Date,
                        .EndDate = endDate.Date,
                        .FromWarehouseID = fromWarehouseId,
                        .ToWarehouseID = toWarehouseId,
                        .ProductID = productId,
                        .StatusFilter = statusFilter
                    })
            Catch ex As Exception
                Throw New Exception("تعذر تحميل تقرير التحويلات المخزنية المجمّع بالأصناف: " & ex.Message, ex)
            End Try
        End Function

        Public Function BuildHeaders() As List(Of ReportColumnHeader)
            Return New List(Of ReportColumnHeader) From {
                CreateHeader("الصنف", 2.0),
                CreateHeader("النوع", 0.95),
                CreateHeader("الوحدة", 0.85),
                CreateHeader("عدد السندات", 0.95),
                CreateHeader("إجمالي الكمية المحوّلة", 1.2, True, "#0F766E"),
                CreateHeader("متوسط تكلفة الوحدة", 1.15, True, "#D97706"),
                CreateHeader("إجمالي التكلفة", 1.25, True, "#2563EB")
            }
        End Function

        Public Function BuildRows(items As IEnumerable(Of WarehouseTransferByProductItem)) As List(Of ReportRowItem)
            Dim rows As New List(Of ReportRowItem)()
            Dim idx As Integer = 1
            For Each item In items
                Dim row As New ReportRowItem() With {
                    .RowNumber = idx,
                    .IsEvenRow = (idx Mod 2 = 0),
                    .RawItem = item,
                    .SearchableText = $"{item.ProductID} {item.ProductName} {item.Barcode} {item.ProductTypeLabel} {item.UnitName}"
                }
                row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ProductName, item.UnitName), 2.0, "#0F172A", True, "Left", item.Barcode))
                row.Cells.Add(CreateProductTypeBadge(item.ProductType, item.ProductTypeLabel, 0.95))
                row.Cells.Add(CreateCell(item.UnitName, 0.85, "#475569", False, "Center"))
                row.Cells.Add(CreateBadgeCell($"{item.TransfersCount:N0} سند", 0.95, "#334155", "#F1F5F9", "#CBD5E1"))
                row.Cells.Add(CreateCell(item.TotalQuantity.ToString("N3"), 1.2, "#0F766E", True, "Center"))
                row.Cells.Add(CreateCell(item.AvgUnitCost.ToString("N3"), 1.15, "#D97706", True))
                row.Cells.Add(CreateCell(item.TotalCost.ToString("N3"), 1.25, "#2563EB", True))
                rows.Add(row)
                idx += 1
            Next
            Return rows
        End Function

        Public Function BuildSummaryMetrics(items As IEnumerable(Of WarehouseTransferByProductItem)) As List(Of ReportSummaryMetric)
            Dim list = items.ToList()
            Dim totalQty = list.Sum(Function(x) x.TotalQuantity)
            Dim totalCost = list.Sum(Function(x) x.TotalCost)
            Dim avgCost = If(totalQty > 0D, totalCost / totalQty, 0D)
            Dim topItem = list.OrderByDescending(Function(x) x.TotalCost).FirstOrDefault()

            Return New List(Of ReportSummaryMetric) From {
                CreateMetric("الأصناف المحوّلة", $"{list.Count:N0} صنف", If(topItem IsNot Nothing, $"الأعلى تكلفة: {topItem.ProductName}", "-"), "📦", "#2563EB", "#EFF6FF", "#BFDBFE"),
                CreateMetric("إجمالي الكميات المحوّلة", $"{totalQty:N3}", "مجموع كميات الأصناف", "⚖️", "#0F766E", "#F0FDFA", "#99F6E4"),
                CreateMetric("متوسط تكلفة الوحدة", $"{avgCost:N3}", "مرجّح بالكميات المحوّلة", "📊", "#D97706", "#FFFBEB", "#FDE68A"),
                CreateMetric("إجمالي تكلفة التحويلات", $"{totalCost:N3}", "إجمالي قيمة التحويلات المجمّعة", "💰", "#0284C7", "#F0F9FF", "#BAE6FD")
            }
        End Function
    End Class
End Namespace
