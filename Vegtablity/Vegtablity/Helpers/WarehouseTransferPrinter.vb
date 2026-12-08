Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Linq
Imports System.Windows.Forms
Imports Vegtablity.Models

Namespace Helpers
    ''' <summary>محرك طباعة سندات التحويلات المخزنية بمقاس A4.</summary>
    Public Class WarehouseTransferPrinter
        Private ReadOnly _header As TransferHeader
        Private ReadOnly _details As List(Of InvoiceDetail)
        Private ReadOnly _company As CompanyInfo
        Private _currentIndex As Integer = 0
        Private _pageNumber As Integer = 1

        Public Sub New(header As TransferHeader, details As IEnumerable(Of InvoiceDetail), Optional company As CompanyInfo = Nothing)
            _header = header
            _details = If(details, Enumerable.Empty(Of InvoiceDetail)()).Where(Function(d) d IsNot Nothing AndAlso d.ProductID > 0).ToList()
            _company = company
        End Sub

        Public Shared Function PrintTransfer(header As TransferHeader, details As IEnumerable(Of InvoiceDetail)) As Boolean
            If header Is Nothing Then Return False
            Dim company As CompanyInfo = Nothing
            Try
                company = New Services.SettingsService().GetCompanyInfo()
            Catch
            End Try
            Dim printer As New WarehouseTransferPrinter(header, details, company)
            Return printer.ShowPreview()
        End Function

        Public Function ShowPreview() As Boolean
            Try
                _currentIndex = 0
                _pageNumber = 1
                Dim doc As New PrintDocument()
                doc.DocumentName = $"Transfer_{_header.TransferID}"
                AddHandler doc.PrintPage, AddressOf OnPrintPage

                Using preview As New PrintPreviewDialog()
                    preview.Document = doc
                    preview.WindowState = FormWindowState.Maximized
                    preview.ShowDialog()
                End Using
                Return True
            Catch
                Return False
            End Try
        End Function

        Private Sub OnPrintPage(sender As Object, e As PrintPageEventArgs)
            Dim g = e.Graphics
            g.PageUnit = GraphicsUnit.Millimeter
            Dim leftMargin As Single = 14.0F
            Dim rightMargin As Single = 196.0F
            Dim y As Single = 14.0F

            Using fTitle As New Font("Cairo", 15, FontStyle.Bold),
                  fSub As New Font("Cairo", 10, FontStyle.Bold),
                  fBody As New Font("Cairo", 9, FontStyle.Regular),
                  fSmall As New Font("Cairo", 8.5F, FontStyle.Regular),
                  penBorder As New Pen(Color.FromArgb(203, 213, 225), 0.35F),
                  brushDark As New SolidBrush(Color.FromArgb(15, 23, 42)),
                  brushMuted As New SolidBrush(Color.FromArgb(100, 116, 139)),
                  brushHeaderBg As New SolidBrush(Color.FromArgb(241, 245, 249))

                Dim fmtRight As New StringFormat(StringFormatFlags.DirectionRightToLeft) With {.Alignment = StringAlignment.Near, .LineAlignment = StringAlignment.Center}
                Dim fmtCenter As New StringFormat(StringFormatFlags.DirectionRightToLeft) With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}

                If _company IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_company.CompanyName) Then
                    g.DrawString(_company.CompanyName, fSub, brushMuted, New RectangleF(leftMargin, y, rightMargin - leftMargin, 6), fmtCenter)
                    y += 7
                End If

                g.DrawString($"سند تحويل مخزني {_header.TransferNumberDisplay}", fTitle, brushDark, New RectangleF(leftMargin, y, rightMargin - leftMargin, 9), fmtCenter)
                y += 11

                ' Metadata box
                Dim metaRect As New RectangleF(leftMargin, y, rightMargin - leftMargin, 22)
                g.FillRectangle(brushHeaderBg, metaRect)
                g.DrawRectangle(penBorder, metaRect.X, metaRect.Y, metaRect.Width, metaRect.Height)

                g.DrawString($"من المستودع: {_header.FromWarehouseName}", fSub, brushDark, New RectangleF(rightMargin - 92, y + 2, 90, 6), fmtRight)
                g.DrawString($"إلى المستودع: {_header.ToWarehouseName}", fSub, brushDark, New RectangleF(leftMargin + 2, y + 2, 90, 6), fmtRight)
                g.DrawString($"التاريخ: {_header.TransferDate:yyyy/MM/dd HH:mm}", fBody, brushMuted, New RectangleF(rightMargin - 92, y + 9, 90, 6), fmtRight)
                g.DrawString($"الحالة: {_header.StatusText} | المستخدم: {_header.UserName}", fBody, brushMuted, New RectangleF(leftMargin + 2, y + 9, 90, 6), fmtRight)
                If Not String.IsNullOrWhiteSpace(_header.Notes) Then
                    g.DrawString($"ملاحظات: {_header.Notes}", fSmall, brushMuted, New RectangleF(leftMargin + 2, y + 15, rightMargin - leftMargin - 4, 5), fmtRight)
                End If
                y += 26

                ' Table columns (right-to-left)
                Dim colX As Single() = {184, 154, 102, 82, 58, 36, 14}
                Dim colW As Single() = {12, 30, 52, 20, 24, 22, 22}
                Dim headers As String() = {"#", "الباركود", "اسم الصنف", "الوحدة", "الكمية", "التكلفة", "الإجمالي"}

                g.FillRectangle(brushHeaderBg, leftMargin, y, rightMargin - leftMargin, 8)
                g.DrawRectangle(penBorder, leftMargin, y, rightMargin - leftMargin, 8)
                For c = 0 To headers.Length - 1
                    g.DrawString(headers(c), fSub, brushDark, New RectangleF(colX(c), y, colW(c), 8), fmtCenter)
                Next
                y += 8

                Dim maxY As Single = 262.0F
                While _currentIndex < _details.Count AndAlso y + 7 <= maxY
                    Dim d = _details(_currentIndex)
                    g.DrawRectangle(penBorder, leftMargin, y, rightMargin - leftMargin, 7)
                    Dim vals As String() = {
                        (_currentIndex + 1).ToString(),
                        If(d.Barcode, ""),
                        If(d.ProductName, ""),
                        If(d.UnitName, ""),
                        d.Quantity.ToString("N3"),
                        d.UnitPrice.ToString("N3"),
                        d.TotalPrice.ToString("N3")
                    }
                    For c = 0 To vals.Length - 1
                        g.DrawString(vals(c), fBody, brushDark, New RectangleF(colX(c), y, colW(c), 7), If(c = 2, fmtRight, fmtCenter))
                    Next
                    y += 7
                    _currentIndex += 1
                End While

                If _currentIndex < _details.Count Then
                    _pageNumber += 1
                    e.HasMorePages = True
                    Return
                End If

                y += 5
                g.FillRectangle(brushHeaderBg, leftMargin, y, rightMargin - leftMargin, 10)
                g.DrawRectangle(penBorder, leftMargin, y, rightMargin - leftMargin, 10)
                g.DrawString($"إجمالي الأصناف: {_details.Count}   |   إجمالي الكميات: {_header.TotalQty:N3}   |   إجمالي قيمة التكلفة: {_header.TotalCost:N3}",
                             fSub, brushDark, New RectangleF(leftMargin, y, rightMargin - leftMargin, 10), fmtCenter)

                y += 16
                g.DrawString("أمين المستودع المحوَّل منه: ____________________", fBody, brushMuted, New RectangleF(rightMargin - 90, y, 88, 6), fmtRight)
                g.DrawString("أمين المستودع المحوَّل إليه: ____________________", fBody, brushMuted, New RectangleF(leftMargin + 2, y, 88, 6), fmtRight)
                g.DrawString($"صفحة {_pageNumber}", fSmall, brushMuted, New RectangleF(leftMargin, 282, rightMargin - leftMargin, 6), fmtCenter)
                e.HasMorePages = False
            End Using
        End Sub
    End Class
End Namespace
