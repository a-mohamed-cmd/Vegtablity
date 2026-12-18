Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Windows
Imports Vegtablity.Models

''' <summary>
''' فئة مستقلة وموحدة لطباعة سند الصرف المخزني بالتصميم المخطط (جدول وأعمدة وبيانات الشركة)
''' بغض النظر عن وضع طباعة الفواتير المفعّل في إعدادات الشركة (بدون أسعار أو إجماليات أو تفقيط).
''' </summary>
Public Class StockIssuePrinter

    Private _reportData As Models.InvoiceReportData
    Private _printFontNormal As Font
    Private _printFontBold As Font

    Private _currentItemIndex As Integer
    Private _currentPageNumber As Integer
    Private _totalPages As Integer
    Private _companyInfo As Models.CompanyInfo

    Private Const ITEM_END_CM As Single = 22.0F
    Private Const ROW_H_MM As Single = 5.0F
    Private Const ITEMS_PER_PAGE As Double = 26.0

    ''' <summary>
    ''' طباعة سند الصرف المخزني انطلاقاً من معرف الفاتورة بالتصميم المخطط الموحّد.
    ''' </summary>
    Public Shared Function PrintByInvoiceId(invID As Integer,
                                            Optional invoiceService As Services.InvoiceService = Nothing,
                                            Optional settingsService As Services.SettingsService = Nothing) As Boolean
        If invID <= 0 Then Return False

        Dim invSvc = If(invoiceService, New Services.InvoiceService())
        Dim reportData = invSvc.GetInvoiceForReport(invID)
        If reportData Is Nothing OrElse reportData.Header Is Nothing Then
            Return False
        End If

        Dim company As Models.CompanyInfo = Nothing
        Try
            Dim setSvc = If(settingsService, New Services.SettingsService())
            company = setSvc.GetCompanyInfo()
        Catch
            ' Fallback if DB is not ready
        End Try

        Dim printer As New StockIssuePrinter()
        printer.PrintStockIssue(reportData, company)
        Return True
    End Function

    Public Sub PrintStockIssue(reportData As Models.InvoiceReportData,
                               Optional companyInfo As Models.CompanyInfo = Nothing,
                               Optional useCustomOffsets As Boolean = False)
        If reportData Is Nothing OrElse reportData.Header Is Nothing OrElse
           reportData.Details Is Nothing OrElse reportData.Details.Count = 0 Then
            MessageBox.Show("لا يوجد بيانات لطباعتها.", "خطأ طباعة",
                            MessageBoxButton.OK, MessageBoxImage.Warning)
            Return
        End If

        _reportData = reportData
        _currentItemIndex = 0
        _currentPageNumber = 1

        If companyInfo Is Nothing Then
            Try
                companyInfo = New Services.SettingsService().GetCompanyInfo()
            Catch
            End Try
        End If
        _companyInfo = companyInfo

        _printFontNormal = New Font("Arial", 10, System.Drawing.FontStyle.Bold)
        _printFontBold = New Font("Arial", 10, System.Drawing.FontStyle.Bold)

        ' دائماً التصميم المخطط الموحد مع جدول وأعمدة وبيانات الشركة بغض النظر عن أي وضع مفعّل في CompanySettings
        _totalPages = Math.Max(1, CInt(Math.Ceiling(reportData.Details.Count / ITEMS_PER_PAGE)))

        Dim pd As New PrintDocument()
        Dim customPaperSize As PaperSize = FindMatchingPaperSize(pd.PrinterSettings)
        pd.DefaultPageSettings.PaperSize = customPaperSize
        pd.DefaultPageSettings.Margins = New Margins(0, 0, 0, 0)
        pd.PrinterSettings.DefaultPageSettings.PaperSize = customPaperSize
        pd.PrinterSettings.DefaultPageSettings.Margins = New Margins(0, 0, 0, 0)

        AddHandler pd.QueryPageSettings, AddressOf OnQueryPageSettings
        AddHandler pd.PrintPage, AddressOf OnPrintPage

        Dim dlg As New System.Windows.Forms.PrintDialog()
        dlg.Document = pd
        If dlg.ShowDialog() = System.Windows.Forms.DialogResult.OK Then
            Try
                customPaperSize = FindMatchingPaperSize(pd.PrinterSettings)
                pd.DefaultPageSettings.PaperSize = customPaperSize
                pd.DefaultPageSettings.Margins = New Margins(0, 0, 0, 0)
                pd.PrinterSettings.DefaultPageSettings.PaperSize = customPaperSize
                pd.PrinterSettings.DefaultPageSettings.Margins = New Margins(0, 0, 0, 0)

                pd.Print()
            Catch ex As Exception
                MessageBox.Show("حدث خطأ أثناء الطباعة: " & ex.Message,
                                "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End If
    End Sub

    Private Function FindMatchingPaperSize(settings As PrinterSettings) As PaperSize
        Dim customPaperSize As New PaperSize("Custom", 827, 1102)
        If settings Is Nothing OrElse settings.PaperSizes Is Nothing Then
            Return customPaperSize
        End If

        For Each ps As PaperSize In settings.PaperSizes
            If Math.Abs(ps.Width - 827) <= 5 AndAlso Math.Abs(ps.Height - 1102) <= 5 Then
                Return ps
            End If
        Next

        Return customPaperSize
    End Function

    Private Sub OnQueryPageSettings(sender As Object, e As QueryPageSettingsEventArgs)
        Dim doc = TryCast(sender, PrintDocument)
        Dim customPaperSize As PaperSize = If(doc IsNot Nothing, FindMatchingPaperSize(doc.PrinterSettings), New PaperSize("Custom", 827, 1102))
        e.PageSettings.PaperSize = customPaperSize
        e.PageSettings.Margins = New Margins(0, 0, 0, 0)
    End Sub

    Private Sub OnPrintPage(sender As Object, e As PrintPageEventArgs)
        Try
            Dim doc = TryCast(sender, PrintDocument)
            Dim customPaperSize As PaperSize = If(doc IsNot Nothing, FindMatchingPaperSize(doc.PrinterSettings), New PaperSize("Custom", 827, 1102))
            e.PageSettings.PaperSize = customPaperSize
            e.PageSettings.Margins = New Margins(0, 0, 0, 0)

            e.Graphics.PageUnit = GraphicsUnit.Millimeter

            Dim g As Graphics = e.Graphics
            Dim brush As Brush = Brushes.Black

            Dim fLeft As New StringFormat() With {.Alignment = StringAlignment.Near}
            Dim fRight As New StringFormat() With {
                .Alignment = StringAlignment.Far,
                .FormatFlags = StringFormatFlags.DirectionRightToLeft
            }
            Dim fCtr As New StringFormat() With {
                .Alignment = StringAlignment.Center,
                .LineAlignment = StringAlignment.Center
            }

            Dim gt As Func(Of Single, Single) = Function(cm) cm * 10.0F

            Using p1 As New Pen(Color.Black, 0.0F)
                RenderDetailedPage(g, brush, p1, fLeft, fRight, fCtr, gt, e)
            End Using
        Catch ex As Exception
            System.Windows.MessageBox.Show("خطأ أثناء الطباعة: " & ex.Message & vbCrLf & ex.StackTrace,
                                           "خطأ طباعة", MessageBoxButton.OK, MessageBoxImage.Error)
        End Try
    End Sub

    ' ══════════════════════════════════════════════════════
    '  التصميم المخطط الموحّد (جدول وأعمدة وبيانات الشركة — بدون أسعار/إجماليات/تفقيط)
    ' ══════════════════════════════════════════════════════
    Private Sub RenderDetailedPage(g As Graphics, brush As Brush, p1 As Pen,
                                   fLeft As StringFormat, fRight As StringFormat, fCtr As StringFormat,
                                   gt As Func(Of Single, Single), e As PrintPageEventArgs)

        ' 1. خط أيسر ممتد وهيكل الشعار
        g.DrawLine(p1, 10.0F, 18.0F, 32.0F, 18.0F)

        If _companyInfo IsNot Nothing AndAlso _companyInfo.Logo IsNot Nothing AndAlso _companyInfo.Logo.Length > 0 Then
            Try
                Using ms As New System.IO.MemoryStream(_companyInfo.Logo)
                    Using img As Image = Image.FromStream(ms)
                        Using bmp As New Bitmap(img)
                            bmp.MakeTransparent()
                            g.DrawImage(bmp, New RectangleF(33.0F, 9.0F, 18.0F, 18.0F))
                        End Using
                    End Using
                End Using
            Catch
            End Try
        End If

        Dim abbrevFont As New Font("Arial", 14, System.Drawing.FontStyle.Bold)
        g.DrawString("I.G.C", abbrevFont, brush, New RectangleF(53.0F, 14.5F, 16.0F, 6.0F), fLeft)

        ' 2. اسم وعنوان الشركة
        If _companyInfo IsNot Nothing Then
            Dim fCompanyRight As New StringFormat() With {
                .Alignment = StringAlignment.Near,
                .FormatFlags = StringFormatFlags.DirectionRightToLeft
            }
            Dim companyNameFont As New Font("Arial", 16, System.Drawing.FontStyle.Bold)
            g.DrawString(_companyInfo.CompanyName, companyNameFont, brush, New RectangleF(75.0F, 9.0F, 125.0F, 8.0F), fCompanyRight)
            g.DrawLine(p1, 70.0F, 18.0F, 200.0F, 18.0F)

            If Not String.IsNullOrWhiteSpace(_companyInfo.Address) Then
                Dim addressFont As New Font("Arial", 11, System.Drawing.FontStyle.Bold)
                Using orangeBrush As New SolidBrush(Color.FromArgb(220, 53, 69))
                    g.DrawString(_companyInfo.Address, addressFont, orangeBrush, New RectangleF(75.0F, 20.0F, 125.0F, 6.0F), fCompanyRight)
                End Using
            End If

            g.DrawLine(p1, 10.0F, 27.0F, 32.0F, 27.0F)
            g.DrawLine(p1, 52.0F, 27.0F, 200.0F, 27.0F)
        End If

        ' 3. عنوان المستند (إذن صرف مخزني)
        g.FillRectangle(Brushes.WhiteSmoke, 10.0F, 41.0F, 190.0F, 7.0F)
        g.DrawRectangle(p1, 10.0F, 41.0F, 190.0F, 7.0F)
        Dim titleFont As New Font("Arial", 11, System.Drawing.FontStyle.Bold)
        g.DrawString("إذن صرف مخزني / STOCK ISSUE NOTE", titleFont, brush, New RectangleF(10.0F, 41.0F, 190.0F, 7.0F), fCtr)

        ' 4. صناديق بيانات العميل والمستند
        g.DrawRectangle(p1, 10.0F, 50.0F, 92.5F, 20.0F)
        g.DrawRectangle(p1, 107.5F, 50.0F, 92.5F, 20.0F)

        Dim rectCustName As New RectangleF(12.0F, 52.0F, 88.5F, 5.0F)
        g.DrawString("العميل: " & If(_reportData.Header.PartnerName, ""), _printFontBold, brush, rectCustName, fRight)

        Dim rectDocType As New RectangleF(12.0F, 57.0F, 88.5F, 5.0F)
        g.DrawString("نوع المستند / إذن صرف مخزني", _printFontBold, brush, rectDocType, fRight)

        If Not String.IsNullOrWhiteSpace(_reportData.Header.Notes) Then
            Dim rectNotesText As New RectangleF(12.0F, 62.0F, 88.5F, 7.0F)
            g.DrawString("ملاحظات: " & _reportData.Header.Notes, _printFontNormal, brush, rectNotesText, fRight)
        End If

        g.DrawString("Invoice No: " & _reportData.Header.InvID.ToString(), _printFontBold, brush, 110.5F, 52.0F, fLeft)
        g.DrawString("Invoice Date: " & _reportData.Header.InvDate.ToString("dd/MM/yyyy"), _printFontNormal, brush, 110.5F, 57.0F, fLeft)
        g.DrawString("Account No: " & If(_reportData.Header.AccountCode, ""), _printFontNormal, brush, 110.5F, 62.0F, fLeft)

        ' 5. ترويسة الجدول وأعمدته
        Dim tableHeaderY As Single = gt(7.5F)
        Dim limitY As Single = gt(ITEM_END_CM)
        Dim headerHeight As Single = 10.0F
        g.FillRectangle(Brushes.WhiteSmoke, 10.0F, tableHeaderY, 190.0F, headerHeight)
        g.DrawLine(p1, 10.0F, tableHeaderY + headerHeight, 200.0F, tableHeaderY + headerHeight)

        Dim colX As Single() = {10.0F, 20.0F, 70.0F, 120.0F, 140.0F, 160.0F, 180.0F, 200.0F}
        For i As Integer = 1 To colX.Length - 2
            g.DrawLine(p1, colX(i), tableHeaderY, colX(i), limitY)
        Next

        g.DrawString("م / Seq", _printFontNormal, brush, New RectangleF(10.0F, tableHeaderY, 10.0F, headerHeight), fCtr)
        g.DrawString("Description (EN)", _printFontNormal, brush, New RectangleF(20.0F, tableHeaderY, 50.0F, headerHeight), fCtr)
        g.DrawString("وصف الصنف / (AR)", _printFontNormal, brush, New RectangleF(70.0F, tableHeaderY, 50.0F, headerHeight), fCtr)
        g.DrawString("الوحدة / Unit", _printFontNormal, brush, New RectangleF(120.0F, tableHeaderY, 20.0F, headerHeight), fCtr)
        g.DrawString("الكمية / Qty", _printFontNormal, brush, New RectangleF(140.0F, tableHeaderY, 20.0F, headerHeight), fCtr)

        ' 6. رسم الأصناف بدون السعر والإجمالي
        Dim itemsLimitY As Single = limitY - ROW_H_MM
        Dim curY As Single = gt(8.5F)
        Dim hasMore As Boolean = False

        While _currentItemIndex < _reportData.Details.Count
            If curY + ROW_H_MM > itemsLimitY Then
                hasMore = True
                Exit While
            End If

            DrawDetailedItemRow(g, brush, fLeft, fRight, fCtr, curY, _reportData.Details(_currentItemIndex), _currentItemIndex + 1)
            curY += ROW_H_MM
            _currentItemIndex += 1
        End While

        ' 7. الإطار المزدوج وصف الذيل
        Dim tableHeight As Single = limitY - tableHeaderY
        g.DrawRectangle(p1, 10.0F, tableHeaderY, 190.0F, tableHeight)
        g.DrawRectangle(p1, 10.4F, tableHeaderY + 0.4F, 189.2F, tableHeight - 0.8F)

        Dim totalRowY As Single = limitY - ROW_H_MM
        g.DrawLine(p1, 10.0F, totalRowY, 200.0F, totalRowY)

        Dim rectTotalLabel As New RectangleF(10.0F, totalRowY, 170.0F, ROW_H_MM)
        If hasMore Then
            g.DrawString("يتبع / Continued...", _printFontNormal, brush, rectTotalLabel, fRight)
        End If

        ' 8. التوقيعات (دون إظهار الإجمالي أو التفقيط)
        If Not hasMore Then
            Dim totalBoxY As Single = gt(ITEM_END_CM + 0.2F)

            g.FillRectangle(Brushes.WhiteSmoke, 10.0F, totalBoxY, 190.0F, 12.0F)
            g.DrawRectangle(p1, 10.0F, totalBoxY, 190.0F, 12.0F)
            g.DrawRectangle(p1, 10.4F, totalBoxY + 0.4F, 189.2F, 11.2F)

            Dim sigY1 As Single = totalBoxY + 15.0F
            Dim sigY2 As Single = totalBoxY + 21.0F

            Dim rectSellerName As New RectangleF(107.5F, sigY1, 92.5F, 5.0F)
            g.DrawString("اسم البائع: ....................................................", _printFontNormal, brush, rectSellerName, fRight)

            Dim rectSellerSig As New RectangleF(107.5F, sigY2, 92.5F, 5.0F)
            g.DrawString("توقيع البائع: ..................................................", _printFontNormal, brush, rectSellerSig, fRight)

            Dim rectBuyerName As New RectangleF(10.0F, sigY1, 92.5F, 5.0F)
            g.DrawString("اسم المستلم: ..................................................", _printFontNormal, brush, rectBuyerName, fLeft)

            Dim rectBuyerSig As New RectangleF(10.0F, sigY2, 92.5F, 5.0F)
            g.DrawString("توقيع المستلم: ..................................................", _printFontNormal, brush, rectBuyerSig, fLeft)
        End If

        ' 9. تذييل الشركة ورقم الصفحة
        If _companyInfo IsNot Nothing Then
            g.DrawLine(p1, 10.0F, gt(25.3F), 200.0F, gt(25.3F))
            Dim footerInfoText As String = $"الهاتف: {If(_companyInfo.Phone, "لا يوجد")}    |    {If(_companyInfo.Email, "لا يوجد")}"
            g.DrawString(footerInfoText, _printFontNormal, brush, New RectangleF(10.0F, gt(25.5F), 190.0F, 5.0F), fCtr)
        End If

        Dim pageText As String = $"صفحة {_currentPageNumber} من {_totalPages}    |    رقم الفاتورة: {_reportData.Header.InvID}"
        g.DrawString(pageText, _printFontNormal, brush, New RectangleF(10.0F, gt(26.2F), 190.0F, 5.0F), fCtr)

        e.HasMorePages = hasMore
        If hasMore Then _currentPageNumber += 1
    End Sub

    Private Sub DrawDetailedItemRow(g As Graphics, brush As Brush, fLeft As StringFormat, fRight As StringFormat, fCtr As StringFormat,
                                    y As Single, item As Models.InvoiceReportItem, seq As Integer)
        g.DrawString(seq.ToString(), _printFontNormal, brush, New RectangleF(10.0F, y, 10.0F, ROW_H_MM), fCtr)

        Dim rectEN As New RectangleF(21.0F, y, 48.0F, ROW_H_MM)
        g.DrawString(If(item.ProductNameEn, ""), _printFontNormal, brush, rectEN, fLeft)

        Dim rectAR As New RectangleF(71.0F, y, 48.0F, ROW_H_MM)
        g.DrawString(If(item.ProductName, ""), _printFontNormal, brush, rectAR, fRight)

        g.DrawString(If(item.UnitName, ""), _printFontNormal, brush, New RectangleF(120.0F, y, 20.0F, ROW_H_MM), fCtr)
        g.DrawString(item.Quantity.ToString("N2"), _printFontNormal, brush, New RectangleF(140.0F, y, 20.0F, ROW_H_MM), fCtr)
    End Sub

End Class
