Imports System.Collections.Generic
Imports System.Data
Imports Dapper
Imports Vegtablity.Helpers
Imports Vegtablity.Models
Imports Vegtablity.Services

Namespace Reports
    ''' <summary>
    ''' قاعدة مشتركة لتقارير النظام المستقلة (تنفيذ الإجراء المخزن، وبناء الأعمدة والصفوف وبطاقات الملخص).
    ''' </summary>
    Public MustInherit Class ReportModuleBase(Of TItem)
        Protected ReadOnly DbHelper As New DatabaseHelper()

        Protected Function QueryStoredProcedure(spName As String, parameters As Object) As List(Of TItem)
            Using conn As IDbConnection = DbHelper.GetConnection()
                Return conn.Query(Of TItem)(
                    spName,
                    parameters,
                    commandType:=CommandType.StoredProcedure
                ).AsList()
            End Using
        End Function

        Protected Shared Function CreateMetric(title As String,
                                               valueText As String,
                                               subText As String,
                                               icon As String,
                                               accent As String,
                                               bg As String,
                                               border As String) As ReportSummaryMetric
            Return New ReportSummaryMetric() With {
                .Title = title,
                .ValueText = valueText,
                .SubText = subText,
                .Icon = icon,
                .AccentColor = accent,
                .BgColor = bg,
                .BorderColor = border
            }
        End Function

        Protected Shared Function CreateHeader(title As String,
                                               weight As Double,
                                               Optional isHighlight As Boolean = False,
                                               Optional accentColor As String = "#334155") As ReportColumnHeader
            Return New ReportColumnHeader() With {
                .Title = title,
                .WidthWeight = weight,
                .IsHighlight = isHighlight,
                .AccentColor = accentColor
            }
        End Function

        Protected Shared Function CreateCell(text As String,
                                             weight As Double,
                                             Optional fg As String = "#1E293B",
                                             Optional isBold As Boolean = False,
                                             Optional align As String = "Left",
                                             Optional subText As String = "") As ReportCellInfo
            Return New ReportCellInfo() With {
                .Text = If(text, String.Empty),
                .SubText = If(subText, String.Empty),
                .WidthWeight = weight,
                .ForegroundColor = fg,
                .IsBold = isBold,
                .IsBadge = False,
                .HorizontalAlign = align
            }
        End Function

        Protected Shared Function CreateBadgeCell(text As String,
                                                  weight As Double,
                                                  fg As String,
                                                  bg As String,
                                                  border As String,
                                                  Optional align As String = "Center") As ReportCellInfo
            Return New ReportCellInfo() With {
                .Text = If(text, String.Empty),
                .WidthWeight = weight,
                .ForegroundColor = fg,
                .IsBold = True,
                .IsBadge = True,
                .BadgeBgColor = bg,
                .BadgeBorderColor = border,
                .HorizontalAlign = align
            }
        End Function

        Protected Shared Function CreateProductTypeBadge(productType As Integer,
                                                         label As String,
                                                         weight As Double) As ReportCellInfo
            Select Case productType
                Case 0 ' مادة خام
                    Return CreateBadgeCell(If(String.IsNullOrWhiteSpace(label), "مادة خام", label), weight, "#92400E", "#FEF3C7", "#FDE68A")
                Case 2 ' منتج مصنع
                    Return CreateBadgeCell(If(String.IsNullOrWhiteSpace(label), "منتج مصنّع", label), weight, "#1E40AF", "#DBEAFE", "#BFDBFE")
                Case 3 ' منتج وسيط
                    Return CreateBadgeCell(If(String.IsNullOrWhiteSpace(label), "منتج وسيط", label), weight, "#6D28D9", "#F5F3FF", "#DDD6FE")
                Case Else ' صنف عادي
                    Return CreateBadgeCell(If(String.IsNullOrWhiteSpace(label), "صنف عادي", label), weight, "#047857", "#ECFDF5", "#A7F3D0")
            End Select
        End Function
    End Class
End Namespace
