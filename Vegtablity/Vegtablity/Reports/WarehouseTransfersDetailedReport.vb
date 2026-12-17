Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace Reports
    ''' <summary>
    ''' سطر تقرير سندات التحويلات المخزنية التفصيلي.
    ''' </summary>
    Public Class WarehouseTransferDetailedItem
        Public Property TransferID As Integer
        Public Property TransferDate As DateTime
        Public Property FromWarehouseID As Integer
        Public Property FromWarehouseName As String = "-"
        Public Property ToWarehouseID As Integer
        Public Property ToWarehouseName As String = "-"
        Public Property ItemsCount As Integer
        Public Property TotalQty As Decimal
        Public Property TotalCost As Decimal
        Public Property IsPosted As Boolean
        Public Property UserName As String = "-"
        Public Property DeviceName As String = ""
        Public Property Notes As String = ""

        Public ReadOnly Property StatusText As String
            Get
                Return If(IsPosted, "مرحّل", "مسودة")
            End Get
        End Property
    End Class

    ''' <summary>
    ''' تقرير سندات التحويلات المخزنية حسب رقم السند، التاريخ، الجهة الصادرة والواردة، التكلفة، والملاحظات.
    ''' </summary>
    Public Class WarehouseTransfersDetailedReport
        Inherits ReportModuleBase(Of WarehouseTransferDetailedItem)

        Public Function Load(startDate As DateTime,
                             endDate As DateTime,
                             Optional fromWarehouseId As Integer = 0,
                             Optional toWarehouseId As Integer = 0,
                             Optional statusFilter As Integer = -1) As List(Of WarehouseTransferDetailedItem)
            Try
                Return QueryStoredProcedure(
                    StoredProcedures.SP_REPORT_TRANSFERS_DETAILED,
                    New With {
                        .StartDate = startDate.Date,
                        .EndDate = endDate.Date,
                        .FromWarehouseID = fromWarehouseId,
                        .ToWarehouseID = toWarehouseId,
                        .StatusFilter = statusFilter
                    })
            Catch ex As Exception
                Throw New Exception("تعذر تحميل تقرير سندات التحويلات المخزنية: " & ex.Message, ex)
            End Try
        End Function

        Public Function BuildHeaders() As List(Of ReportColumnHeader)
            Return New List(Of ReportColumnHeader) From {
                CreateHeader("رقم السند", 0.85),
                CreateHeader("التاريخ", 1.15),
                CreateHeader("من مخزن (الصادر)", 1.35, True, "#DC2626"),
                CreateHeader("إلى مخزن (الوارد)", 1.35, True, "#059669"),
                CreateHeader("الأصناف", 0.75),
                CreateHeader("إجمالي الكمية", 0.95),
                CreateHeader("التكلفة", 1.1, True, "#2563EB"),
                CreateHeader("الحالة", 0.85),
                CreateHeader("الملاحظات", 1.5)
            }
        End Function

        Public Function BuildRows(items As IEnumerable(Of WarehouseTransferDetailedItem)) As List(Of ReportRowItem)
            Dim rows As New List(Of ReportRowItem)()
            Dim idx As Integer = 1
            For Each item In items
                Dim userSub As String = If(Not String.IsNullOrWhiteSpace(item.DeviceName),
                    $"{item.UserName} • {item.DeviceName}",
                    item.UserName)

                Dim row As New ReportRowItem() With {
                    .RowNumber = idx,
                    .IsEvenRow = (idx Mod 2 = 0),
                    .RawItem = item,
                    .SearchableText = $"{item.TransferID} {item.FromWarehouseName} {item.ToWarehouseName} {item.UserName} {item.DeviceName} {item.Notes} {item.StatusText} {item.TransferDate:yyyy/MM/dd}"
                }
                row.Cells.Add(CreateBadgeCell($"#{item.TransferID}", 0.85, "#1E40AF", "#DBEAFE", "#BFDBFE"))
                row.Cells.Add(CreateCell(item.TransferDate.ToString("yyyy/MM/dd HH:mm"), 1.15, "#475569", False, "Left", userSub))
                row.Cells.Add(CreateCell(item.FromWarehouseName, 1.35, "#B91C1C", True))
                row.Cells.Add(CreateCell(item.ToWarehouseName, 1.35, "#047857", True))
                row.Cells.Add(CreateCell($"{item.ItemsCount:N0} صنف", 0.75, "#334155", True, "Center"))
                row.Cells.Add(CreateCell(item.TotalQty.ToString("N3"), 0.95, "#0F172A", True, "Center"))
                row.Cells.Add(CreateCell(item.TotalCost.ToString("N3"), 1.1, "#2563EB", True))
                row.Cells.Add(CreateBadgeCell(item.StatusText, 0.85, If(item.IsPosted, "#047857", "#B45309"), If(item.IsPosted, "#ECFDF5", "#FFFBEB"), If(item.IsPosted, "#A7F3D0", "#FDE68A")))
                row.Cells.Add(CreateCell(If(String.IsNullOrWhiteSpace(item.Notes), "-", item.Notes), 1.5, "#64748B"))
                rows.Add(row)
                idx += 1
            Next
            Return rows
        End Function

        Public Function BuildSummaryMetrics(items As IEnumerable(Of WarehouseTransferDetailedItem)) As List(Of ReportSummaryMetric)
            Dim list = items.ToList()
            Dim postedCount = list.Where(Function(x) x.IsPosted).Count()
            Dim draftCount = list.Count - postedCount
            Dim totalQty = list.Sum(Function(x) x.TotalQty)
            Dim totalCost = list.Sum(Function(x) x.TotalCost)

            Return New List(Of ReportSummaryMetric) From {
                CreateMetric("عدد سندات التحويل", $"{list.Count:N0} سند", $"مرحّل: {postedCount:N0} | مسودة: {draftCount:N0}", "🚚", "#2563EB", "#EFF6FF", "#BFDBFE"),
                CreateMetric("السندات المرحّلة", $"{postedCount:N0} سند", $"قيمة المرحّل: {list.Where(Function(x) x.IsPosted).Sum(Function(x) x.TotalCost):N3}", "✅", "#059669", "#ECFDF5", "#A7F3D0"),
                CreateMetric("إجمالي الكميات المحوّلة", $"{totalQty:N3}", "مجموع كميات السندات الظاهرة", "⚖️", "#0F766E", "#F0FDFA", "#99F6E4"),
                CreateMetric("إجمالي تكلفة التحويلات", $"{totalCost:N3}", "تكلفة المستودعات المحوّل منها", "💰", "#0284C7", "#F0F9FF", "#BAE6FD")
            }
        End Function
    End Class
End Namespace
