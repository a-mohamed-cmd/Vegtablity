Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace Reports
    ''' <summary>
    ''' سطر تفصيلي لاستهلاك ومشاركة المادة الخام في المنتجات المصنّعة والوسيطة (حسب الوصفة والمبيعات والتحويلات والهوالك).
    ''' </summary>
    Public Class RawRecipeConsumptionItem
        Public Property MovementID As Long
        Public Property MovementDate As DateTime
        Public Property SourceType As String = ""
        Public Property SourceTypeLabel As String = ""
        Public Property SourceID As Integer
        Public Property ReferenceNo As String = ""
        Public Property WarehouseID As Integer
        Public Property WarehouseName As String = ""
        Public Property RawProductID As Integer
        Public Property RawBarcode As String = ""
        Public Property RawProductName As String = ""
        Public Property RawUnitName As String = ""
        Public Property ParentProductID As Integer
        Public Property ParentProductName As String = ""
        Public Property ParentUnitName As String = ""
        Public Property ParentProductType As Integer
        Public Property ParentQty As Decimal
        Public Property RecipeShareRatio As Decimal
        Public Property ConsumedQty As Decimal
        Public Property UnitCost As Decimal
        Public Property TotalCost As Decimal
        Public Property SharePercent As Decimal
        Public Property UserName As String = "-"
    End Class

    ''' <summary>
    ''' تقرير استهلاك ومشاركة المادة الخام في المنتجات بناءً على الوصفات والمبيعات والتحويلات والهوالك.
    ''' </summary>
    Public Class RawRecipeConsumptionReport
        Inherits ReportModuleBase(Of RawRecipeConsumptionItem)

        Public Function Load(startDate As DateTime,
                             endDate As DateTime,
                             Optional productId As Integer = 0,
                             Optional warehouseId As Integer = 0,
                             Optional sourceFilter As String = "ALL") As List(Of RawRecipeConsumptionItem)
            Try
                Return QueryStoredProcedure(
                    StoredProcedures.SP_REPORT_RAWRECIPECONSUMPTION,
                    New With {
                        .StartDate = startDate.Date,
                        .EndDate = endDate.Date,
                        .ProductID = productId,
                        .WarehouseID = warehouseId,
                        .SourceFilter = If(String.IsNullOrWhiteSpace(sourceFilter), "ALL", sourceFilter)
                    })
            Catch ex As Exception
                Throw New Exception("تعذر تحميل تقرير استهلاك ومشاركة المواد الخام بالوصفات: " & ex.Message, ex)
            End Try
        End Function

        Public Function BuildHeaders() As List(Of ReportColumnHeader)
            Return New List(Of ReportColumnHeader) From {
                CreateHeader("التاريخ والمرجع", 1.25),
                CreateHeader("مصدر الاستهلاك", 1.2),
                CreateHeader("المخزن", 1.0),
                CreateHeader("المادة الخام", 1.65),
                CreateHeader("المنتج المصنّع / الوسيط", 1.7),
                CreateHeader("الكمية المستهلكة", 1.15, True, "#0F766E"),
                CreateHeader("نسبة المشاركة", 0.9, True, "#7C3AED"),
                CreateHeader("إجمالي التكلفة", 1.1, True, "#2563EB"),
                CreateHeader("المستخدم", 0.95)
            }
        End Function

        Public Function BuildRows(items As IEnumerable(Of RawRecipeConsumptionItem)) As List(Of ReportRowItem)
            Dim rows As New List(Of ReportRowItem)()
            Dim idx As Integer = 1
            For Each item In items
                Dim fgColor As String = "#047857"
                Dim bgColor As String = "#ECFDF5"
                Dim borderColor As String = "#A7F3D0"

                If String.Equals(item.SourceType, "TransferRecipeConsumption", StringComparison.OrdinalIgnoreCase) Then
                    fgColor = "#1D4ED8"
                    bgColor = "#EFF6FF"
                    borderColor = "#BFDBFE"
                ElseIf String.Equals(item.SourceType, "WastageRecipeConsumption", StringComparison.OrdinalIgnoreCase) Then
                    fgColor = "#BE123C"
                    bgColor = "#FFF1F2"
                    borderColor = "#FECDD3"
                End If

                Dim row As New ReportRowItem() With {
                    .RowNumber = idx,
                    .IsEvenRow = (idx Mod 2 = 0),
                    .RawItem = item,
                    .SearchableText = $"{item.ReferenceNo} {item.SourceTypeLabel} {item.WarehouseName} {item.RawProductName} {item.RawUnitName} {item.RawBarcode} {item.ParentProductName} {item.ParentUnitName} {item.UserName}"
                }

                row.Cells.Add(CreateCell(item.MovementDate.ToString("yyyy/MM/dd HH:mm"), 1.25, "#475569", False, "Left", item.ReferenceNo))
                row.Cells.Add(CreateBadgeCell(item.SourceTypeLabel, 1.2, fgColor, bgColor, borderColor))
                row.Cells.Add(CreateCell(item.WarehouseName, 1.0, "#334155"))
                row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.RawProductName, item.RawUnitName), 1.65, "#0F172A", True, "Left", item.RawBarcode))
                row.Cells.Add(CreateCell(ReportFormatHelper.WithUnit(item.ParentProductName, item.ParentUnitName), 1.7, "#1E293B", True, "Left", $"كمية المنتج: {item.ParentQty:N2} | حصة الوحدة: {item.RecipeShareRatio:N4}"))
                row.Cells.Add(CreateCell($"{item.ConsumedQty:N4} {item.RawUnitName}", 1.15, "#0F766E", True, "Center"))
                row.Cells.Add(CreateBadgeCell($"{item.SharePercent:N1}%", 0.9, "#6D28D9", "#F5F3FF", "#DDD6FE"))
                row.Cells.Add(CreateCell(item.TotalCost.ToString("N3"), 1.1, "#2563EB", True, "Left", $"سعر الوحدة: {item.UnitCost:N3}"))
                row.Cells.Add(CreateCell(item.UserName, 0.95, "#64748B"))

                rows.Add(row)
                idx += 1
            Next
            Return rows
        End Function

        Public Function BuildSummaryMetrics(items As IEnumerable(Of RawRecipeConsumptionItem)) As List(Of ReportSummaryMetric)
            Dim list = items.ToList()
            Dim rawCount = list.Select(Function(x) x.RawProductID).Distinct().Count()
            Dim parentCount = list.Select(Function(x) x.ParentProductID).Where(Function(id) id > 0).Distinct().Count()
            Dim totalConsumed = list.Sum(Function(x) x.ConsumedQty)
            Dim totalCost = list.Sum(Function(x) x.TotalCost)

            Dim salesQty = list.Where(Function(x) x.SourceType = "SalesRecipeConsumption").Sum(Function(x) x.ConsumedQty)
            Dim trfQty = list.Where(Function(x) x.SourceType = "TransferRecipeConsumption").Sum(Function(x) x.ConsumedQty)
            Dim wstQty = list.Where(Function(x) x.SourceType = "WastageRecipeConsumption").Sum(Function(x) x.ConsumedQty)

            Dim topParent = list.GroupBy(Function(x) x.ParentProductName).
                Select(Function(g) New With {.Name = g.Key, .Qty = g.Sum(Function(x) x.ConsumedQty)}).
                OrderByDescending(Function(x) x.Qty).
                FirstOrDefault()

            Return New List(Of ReportSummaryMetric) From {
                CreateMetric("حركات الاستهلاك / الخام", $"{list.Count:N0} سجل", $"المواد الخام المشاركة: {rawCount:N0}", "🧪", "#0F766E", "#F0FDFA", "#99F6E4"),
                CreateMetric("المنتجات المستهلِكة", $"{parentCount:N0} منتج", If(topParent IsNot Nothing, $"الأكثر سحباً: {topParent.Name}", "-"), "🍔", "#7C3AED", "#F5F3FF", "#DDD6FE"),
                CreateMetric("إجمالي الكمية المستهلكة", $"{totalConsumed:N3}", $"مبيعات: {salesQty:N2} | تحويل: {trfQty:N2} | هالك: {wstQty:N2}", "⚖️", "#D97706", "#FFFBEB", "#FDE68A"),
                CreateMetric("إجمالي تكلفة الاستهلاك", $"{totalCost:N3}", "حسب متوسط التكلفة وقت الترحيل", "💰", "#2563EB", "#EFF6FF", "#BFDBFE")
            }
        End Function
    End Class
End Namespace
