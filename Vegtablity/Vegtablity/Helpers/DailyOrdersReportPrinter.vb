Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Windows
Imports Vegtablity.Models

Namespace Helpers
    ''' <summary>
    ''' طابعة تقرير الطلبات اليومية المجمع (جدول إجمالي الأصناف + جدول تفاصيل الطلبات والتوصيل والمنتجات وأرقام الفواتير)
    ''' </summary>
    Public Class DailyOrdersReportPrinter
        Private _reportData As DailyOrdersReportData
        Private _companyInfo As CompanyInfo
        Private _currencySymbol As String = "د.ك"

        Private _fontTitle As Font
        Private _fontHeader As Font
        Private _fontSubHeader As Font
        Private _fontBold As Font
        Private _fontNormal As Font
        Private _fontSmall As Font

        ' A4 dimensions in mm
        Private Const MARGIN_X_MM As Single = 10.0F
        Private Const PAGE_W_MM As Single = 210.0F
        Private Const CONTENT_W_MM As Single = 190.0F
        Private Const TOP_Y_MM As Single = 10.0F
        Private Const BOTTOM_LIMIT_MM As Single = 278.0F

        Private Enum PrintStage
            IntroAndSummaryHeader
            AggregatedTableHeader
            AggregatedRows
            AggregatedTotals
            OrdersSectionTitle
            OrderBlock
            Done
        End Enum

        Private _stage As PrintStage
        Private _aggIndex As Integer
        Private _orderIndex As Integer
        Private _orderDetailIndex As Integer
        Private _currentPage As Integer

        Public Sub PrintReport(reportData As DailyOrdersReportData)
            If reportData Is Nothing OrElse reportData.Orders Is Nothing OrElse reportData.Orders.Count = 0 Then
                MessageBox.Show("لا توجد طلبات توصيل في هذا التاريخ لطباعتها.", "تنبيه طباعة",
                                MessageBoxButton.OK, MessageBoxImage.Warning)
                Return
            End If

            _reportData = reportData

            Try
                Dim svc As New Services.SettingsService()
                _companyInfo = svc.GetCompanyInfo()
                If _companyInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_companyInfo.CurrencySymbol) Then
                    _currencySymbol = _companyInfo.CurrencySymbol.Split("/"c)(0).Trim()
                End If
            Catch
                _companyInfo = Nothing
            End Try

            _fontTitle = New Font("Arial", 14.0F, System.Drawing.FontStyle.Bold)
            _fontHeader = New Font("Arial", 11.0F, System.Drawing.FontStyle.Bold)
            _fontSubHeader = New Font("Arial", 9.5F, System.Drawing.FontStyle.Bold)
            _fontBold = New Font("Arial", 8.5F, System.Drawing.FontStyle.Bold)
            _fontNormal = New Font("Arial", 8.5F, System.Drawing.FontStyle.Regular)
            _fontSmall = New Font("Arial", 7.5F, System.Drawing.FontStyle.Regular)

            _stage = PrintStage.IntroAndSummaryHeader
            _aggIndex = 0
            _orderIndex = 0
            _orderDetailIndex = 0
            _currentPage = 1

            Dim pd As New PrintDocument()
            pd.DocumentName = "تقرير_الطلبات_اليومية_" & reportData.ReportDate.ToString("yyyy-MM-dd")
            pd.DefaultPageSettings.PaperSize = New PaperSize("A4", 827, 1169)
            pd.DefaultPageSettings.Margins = New Margins(20, 20, 20, 20)
            AddHandler pd.PrintPage, AddressOf OnPrintPage

            Dim dlg As New System.Windows.Forms.PrintDialog() With {
                .Document = pd,
                .AllowSomePages = True,
                .UseEXDialog = True
            }

            If dlg.ShowDialog() = System.Windows.Forms.DialogResult.OK Then
                Try
                    pd.Print()
                Catch ex As Exception
                    MessageBox.Show("حدث خطأ أثناء إرسال تقرير الطلبات اليومية إلى الطابعة:" & vbCrLf & ex.Message,
                                    "خطأ في الطباعة", MessageBoxButton.OK, MessageBoxImage.Error)
                End Try
            End If
        End Sub

        Private Sub OnPrintPage(sender As Object, e As PrintPageEventArgs)
            Try
                e.Graphics.PageUnit = GraphicsUnit.Millimeter
                Dim g = e.Graphics
                Dim brush As Brush = Brushes.Black

                Dim fRtlRight As New StringFormat() With {
                    .Alignment = StringAlignment.Near,
                    .LineAlignment = StringAlignment.Center,
                    .FormatFlags = StringFormatFlags.DirectionRightToLeft
                }
                Dim fRtlLeft As New StringFormat() With {
                    .Alignment = StringAlignment.Far,
                    .LineAlignment = StringAlignment.Center,
                    .FormatFlags = StringFormatFlags.DirectionRightToLeft
                }
                Dim fCenter As New StringFormat() With {
                    .Alignment = StringAlignment.Center,
                    .LineAlignment = StringAlignment.Center,
                    .FormatFlags = StringFormatFlags.DirectionRightToLeft
                }
                Dim fRtlTop As New StringFormat() With {
                    .Alignment = StringAlignment.Near,
                    .LineAlignment = StringAlignment.Near,
                    .FormatFlags = StringFormatFlags.DirectionRightToLeft
                }

                Using pBorder As New Pen(Color.FromArgb(148, 163, 184), 0.3F),
                      pDark As New Pen(Color.FromArgb(51, 65, 85), 0.35F),
                      pLight As New Pen(Color.FromArgb(226, 232, 240), 0.25F),
                      bgHeader As New SolidBrush(Color.FromArgb(241, 245, 249)),
                      bgTitle As New SolidBrush(Color.FromArgb(240, 253, 250)),
                      bgOrder As New SolidBrush(Color.FromArgb(248, 250, 252)),
                      bgPastDue As New SolidBrush(Color.FromArgb(255, 241, 242))

                    Dim y As Single = TOP_Y_MM

                    If _currentPage = 1 AndAlso _stage = PrintStage.IntroAndSummaryHeader Then
                        ' 1. Company Header
                        y = DrawCompanyHeader(g, y, brush, fRtlRight, fRtlLeft, fCenter, pBorder)
                        ' 2. Title & KPI Banner
                        y = DrawReportBanner(g, y, brush, fRtlTop, fCenter, pBorder, bgTitle)
                        _stage = PrintStage.AggregatedTableHeader
                    Else
                        ' Compact continuation banner
                        g.DrawString($"تقرير الطلبات اليومية ({_reportData.ReportDate:yyyy/MM/dd}) — تابع صفحة {_currentPage}",
                                     _fontBold, Brushes.DimGray, New RectangleF(MARGIN_X_MM, y, CONTENT_W_MM, 6.0F), fCenter)
                        y += 7.0F
                        g.DrawLine(pBorder, MARGIN_X_MM, y, MARGIN_X_MM + CONTENT_W_MM, y)
                        y += 3.0F
                    End If

                    ' RTL Column widths for Aggregated Table (Total = 190 mm)
                    ' Order in RTL (right to left): م(10), الصنف(75), الوحدة(25), عدد الطلبات(24), إجمالي الكمية(26), الإجمالي(30)
                    Dim aggColW As Single() = {10.0F, 75.0F, 25.0F, 24.0F, 26.0F, 30.0F}
                    Dim aggColX As Single() = BuildRtlColX(aggColW)

                    ' Stage loop on current page
                    Dim pageFull As Boolean = False
                    While Not pageFull AndAlso _stage <> PrintStage.Done
                        Select Case _stage
                            Case PrintStage.AggregatedTableHeader
                                If y + 18.0F > BOTTOM_LIMIT_MM Then
                                    pageFull = True
                                    Exit Select
                                End If
                                g.FillRectangle(bgTitle, MARGIN_X_MM, y, CONTENT_W_MM, 7.5F)
                                g.DrawRectangle(pBorder, MARGIN_X_MM, y, CONTENT_W_MM, 7.5F)
                                g.DrawString("جدول إجمالي الأصناف في طلبات اليوم (مجمّع حسب الصنف)", _fontSubHeader, Brushes.DarkSlateGray,
                                             New RectangleF(MARGIN_X_MM + 2, y, CONTENT_W_MM - 4, 7.5F), fRtlRight)
                                y += 7.5F

                                DrawAggregatedHeaderRow(g, y, aggColX, aggColW, bgHeader, pBorder, fCenter)
                                y += 7.0F
                                _stage = PrintStage.AggregatedRows

                            Case PrintStage.AggregatedRows
                                If _reportData.AggregatedItems Is Nothing OrElse _aggIndex >= _reportData.AggregatedItems.Count Then
                                    _stage = PrintStage.AggregatedTotals
                                    Exit Select
                                End If

                                While _aggIndex < _reportData.AggregatedItems.Count
                                    If y + 6.5F > BOTTOM_LIMIT_MM Then
                                        pageFull = True
                                        Exit While
                                    End If
                                    Dim item = _reportData.AggregatedItems(_aggIndex)
                                    DrawAggregatedRow(g, y, _aggIndex + 1, item, aggColX, aggColW, pLight, fCenter, fRtlRight)
                                    y += 6.2F
                                    _aggIndex += 1
                                End While

                                If pageFull Then
                                    ' Will re-draw table header on next page if more rows remain
                                    If _aggIndex < _reportData.AggregatedItems.Count Then
                                        _stage = PrintStage.AggregatedTableHeader
                                    End If
                                Else
                                    _stage = PrintStage.AggregatedTotals
                                End If

                            Case PrintStage.AggregatedTotals
                                If y + 8.0F > BOTTOM_LIMIT_MM Then
                                    pageFull = True
                                    Exit Select
                                End If
                                Dim sumQty As Decimal = If(_reportData.AggregatedItems IsNot Nothing, _reportData.AggregatedItems.Sum(Function(a) a.TotalQuantity), 0D)
                                Dim sumVal As Decimal = If(_reportData.AggregatedItems IsNot Nothing, _reportData.AggregatedItems.Sum(Function(a) a.TotalAmount), 0D)
                                g.FillRectangle(bgHeader, MARGIN_X_MM, y, CONTENT_W_MM, 7.0F)
                                g.DrawRectangle(pBorder, MARGIN_X_MM, y, CONTENT_W_MM, 7.0F)
                                g.DrawString($"إجمالي الأصناف: {If(_reportData.AggregatedItems IsNot Nothing, _reportData.AggregatedItems.Count, 0)} صنف   |   إجمالي الكميات: {sumQty:N3}   |   إجمالي المبيعات: {sumVal:N3} {_currencySymbol}",
                                             _fontBold, brush, New RectangleF(MARGIN_X_MM + 3, y, CONTENT_W_MM - 6, 7.0F), fCenter)
                                y += 11.0F
                                _stage = PrintStage.OrdersSectionTitle

                            Case PrintStage.OrdersSectionTitle
                                If y + 26.0F > BOTTOM_LIMIT_MM Then
                                    pageFull = True
                                    Exit Select
                                End If
                                g.FillRectangle(bgTitle, MARGIN_X_MM, y, CONTENT_W_MM, 8.0F)
                                g.DrawRectangle(pDark, MARGIN_X_MM, y, CONTENT_W_MM, 8.0F)
                                g.DrawString("تفاصيل الطلبات وبيانات التوصيل والمنتجات وأرقام الفواتير", _fontSubHeader, Brushes.DarkSlateGray,
                                             New RectangleF(MARGIN_X_MM + 2, y, CONTENT_W_MM - 4, 8.0F), fRtlRight)
                                y += 10.0F
                                _orderIndex = 0
                                _orderDetailIndex = 0
                                _stage = PrintStage.OrderBlock

                            Case PrintStage.OrderBlock
                                If _reportData.Orders Is Nothing OrElse _orderIndex >= _reportData.Orders.Count Then
                                    _stage = PrintStage.Done
                                    Exit Select
                                End If

                                While _orderIndex < _reportData.Orders.Count
                                    Dim ord = _reportData.Orders(_orderIndex)
                                    Dim details = If(ord.Details IsNot Nothing, ord.Details.ToList(), New List(Of InvoiceDetail)())

                                    ' Starting a fresh order block
                                    If _orderDetailIndex = 0 Then
                                        Dim notesText = If(String.IsNullOrWhiteSpace(ord.Notes), "", ord.Notes.Trim())
                                        Dim hasExtraLine = Not String.IsNullOrWhiteSpace(notesText) OrElse ord.Remainder > 0
                                        Dim orderHeaderH As Single = If(hasExtraLine, 18.5F, 13.5F)
                                        Dim minNeeded = orderHeaderH + 7.0F + If(details.Count > 0, 6.2F, 0.0F)
                                        If y + minNeeded > BOTTOM_LIMIT_MM Then
                                            pageFull = True
                                            Exit While
                                        End If

                                        ' Draw Order Header Box
                                        Dim boxBg = If(ord.IsPastDue, bgPastDue, bgOrder)
                                        g.FillRectangle(boxBg, MARGIN_X_MM, y, CONTENT_W_MM, orderHeaderH)
                                        g.DrawRectangle(pDark, MARGIN_X_MM, y, CONTENT_W_MM, orderHeaderH)

                                        Dim line1 = $"فاتورة #{ord.InvID}   |   الوقت: {If(String.IsNullOrWhiteSpace(ord.DeliveryTime), "--", ord.DeliveryTime)}   |   المستلم: {If(String.IsNullOrWhiteSpace(ord.CustomerName), "--", ord.CustomerName)}   |   الهاتف: {If(String.IsNullOrWhiteSpace(ord.Phone), "--", ord.Phone)}"
                                        g.DrawString(line1, _fontBold, brush, New RectangleF(MARGIN_X_MM + 35.0F, y + 1.0F, CONTENT_W_MM - 37.0F, 5.5F), fRtlRight)

                                        Dim statusAndNet = $"{ord.PaymentStatus}  |  {ord.NetAmount:N3} {_currencySymbol}"
                                        g.DrawString(statusAndNet, _fontBold, If(ord.Remainder <= 0, Brushes.DarkGreen, Brushes.DarkGoldenrod),
                                                     New RectangleF(MARGIN_X_MM + 2.0F, y + 1.0F, 33.0F, 5.5F), fRtlLeft)

                                        Dim line2 = $"العنوان: {If(String.IsNullOrWhiteSpace(ord.Address), "--", ord.Address)}"
                                        g.DrawString(line2, _fontNormal, Brushes.DarkSlateGray, New RectangleF(MARGIN_X_MM + 3.0F, y + 7.0F, CONTENT_W_MM - 6.0F, 5.2F), fRtlRight)

                                        If hasExtraLine Then
                                            Dim extraParts As New List(Of String)()
                                            If ord.Remainder > 0 Then
                                                extraParts.Add($"مدفوع: {ord.PaidAmount:N3} — متبقي: {ord.Remainder:N3} {_currencySymbol}")
                                            End If
                                            If Not String.IsNullOrWhiteSpace(notesText) Then
                                                extraParts.Add($"ملاحظات: {notesText}")
                                            End If
                                            g.DrawString(String.Join("   |   ", extraParts), _fontSmall, Brushes.DimGray,
                                                         New RectangleF(MARGIN_X_MM + 3.0F, y + 12.4F, CONTENT_W_MM - 6.0F, 5.0F), fRtlRight)
                                        End If

                                        y += orderHeaderH

                                        ' Sub-table header for items
                                        If details.Count > 0 Then
                                            DrawOrderItemsHeader(g, y, bgHeader, pBorder, fCenter)
                                            y += 6.2F
                                        End If
                                    Else
                                        ' Continuation of order items on new page
                                        g.FillRectangle(bgOrder, MARGIN_X_MM, y, CONTENT_W_MM, 6.0F)
                                        g.DrawRectangle(pBorder, MARGIN_X_MM, y, CONTENT_W_MM, 6.0F)
                                        g.DrawString($"تابع أصناف الفاتورة #{ord.InvID} — {If(ord.CustomerName, "")}", _fontBold, Brushes.DarkSlateGray,
                                                     New RectangleF(MARGIN_X_MM + 2, y, CONTENT_W_MM - 4, 6.0F), fRtlRight)
                                        y += 6.0F
                                        DrawOrderItemsHeader(g, y, bgHeader, pBorder, fCenter)
                                        y += 6.2F
                                    End If

                                    ' Draw order line items
                                    While _orderDetailIndex < details.Count
                                        If y + 6.0F > BOTTOM_LIMIT_MM Then
                                            pageFull = True
                                            Exit While
                                        End If
                                        Dim det = details(_orderDetailIndex)
                                        DrawOrderItemRow(g, y, _orderDetailIndex + 1, det, pLight, fCenter, fRtlRight)
                                        y += 5.6F
                                        _orderDetailIndex += 1
                                    End While

                                    If pageFull Then Exit While

                                    ' Spacing between orders
                                    y += 4.5F
                                    _orderIndex += 1
                                    _orderDetailIndex = 0
                                End While
                        End Select
                    End While

                    ' Page footer
                    g.DrawLine(pLight, MARGIN_X_MM, 282.0F, MARGIN_X_MM + CONTENT_W_MM, 282.0F)
                    g.DrawString($"صفحة {_currentPage}   •   تاريخ الطباعة: {DateTime.Now:yyyy/MM/dd HH:mm}",
                                 _fontSmall, Brushes.Gray, New RectangleF(MARGIN_X_MM, 283.0F, CONTENT_W_MM, 5.0F), fCenter)

                    If _stage <> PrintStage.Done Then
                        _currentPage += 1
                        e.HasMorePages = True
                    Else
                        e.HasMorePages = False
                    End If
                End Using
            Catch ex As Exception
                e.HasMorePages = False
                MessageBox.Show("خطأ أثناء تنسيق صفحة التقرير: " & ex.Message, "خطأ طباعة",
                                MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        Private Function DrawCompanyHeader(g As Graphics, startY As Single, brush As Brush, fRtlRight As StringFormat, fRtlLeft As StringFormat, fCenter As StringFormat, pBorder As Pen) As Single
            Dim y = startY
            If _companyInfo IsNot Nothing AndAlso _companyInfo.Logo IsNot Nothing AndAlso _companyInfo.Logo.Length > 0 Then
                Try
                    Using ms As New System.IO.MemoryStream(_companyInfo.Logo)
                        Using img = Image.FromStream(ms)
                            g.DrawImage(img, New RectangleF(MARGIN_X_MM, y, 18.0F, 18.0F))
                        End Using
                    End Using
                Catch
                End Try
            End If

            Dim compName = If(_companyInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_companyInfo.CompanyName), _companyInfo.CompanyName, "تقرير النظام")
            g.DrawString(compName, _fontTitle, brush, New RectangleF(32.0F, y, 168.0F, 6.5F), fRtlRight)

            Dim subParts As New List(Of String)()
            If _companyInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_companyInfo.Phone) Then subParts.Add("هاتف: " & _companyInfo.Phone)
            If _companyInfo IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(_companyInfo.Address) Then subParts.Add("العنوان: " & _companyInfo.Address)
            If subParts.Count > 0 Then
                g.DrawString(String.Join("   |   ", subParts), _fontSmall, Brushes.DimGray, New RectangleF(32.0F, y + 7.0F, 168.0F, 5.0F), fRtlRight)
            End If

            y += 19.5F
            g.DrawLine(pBorder, MARGIN_X_MM, y, MARGIN_X_MM + CONTENT_W_MM, y)
            Return y + 3.0F
        End Function

        Private Function DrawReportBanner(g As Graphics, startY As Single, brush As Brush, fRtlTop As StringFormat, fCenter As StringFormat, pBorder As Pen, bgTitle As SolidBrush) As Single
            Dim y = startY
            g.FillRectangle(bgTitle, MARGIN_X_MM, y, CONTENT_W_MM, 8.5F)
            g.DrawRectangle(pBorder, MARGIN_X_MM, y, CONTENT_W_MM, 8.5F)
            g.DrawString($"تقرير الطلبات اليومية للتوصيل المجمّع — تاريخ {_reportData.ReportDate:yyyy/MM/dd}",
                         _fontHeader, Brushes.Teal, New RectangleF(MARGIN_X_MM, y, CONTENT_W_MM, 8.5F), fCenter)
            y += 10.5F

            Dim ordersCount = If(_reportData.Orders IsNot Nothing, _reportData.Orders.Count, 0)
            Dim itemsCount = If(_reportData.AggregatedItems IsNot Nothing, _reportData.AggregatedItems.Count, 0)
            Dim totalAmt = If(_reportData.Orders IsNot Nothing, _reportData.Orders.Sum(Function(o) o.NetAmount), 0D)
            Dim totalPaid = If(_reportData.Orders IsNot Nothing, _reportData.Orders.Sum(Function(o) o.PaidAmount), 0D)
            Dim totalRem = If(_reportData.Orders IsNot Nothing, _reportData.Orders.Sum(Function(o) o.Remainder), 0D)
            Dim invNumbers = If(_reportData.Orders IsNot Nothing, String.Join("، ", _reportData.Orders.Select(Function(o) "#" & o.InvID.ToString())), "-")

            Dim kpiText = $"عدد الطلبات: {ordersCount}   |   عدد الأصناف المجمعة: {itemsCount}   |   الإجمالي: {totalAmt:N3} {_currencySymbol}   |   المدفوع: {totalPaid:N3}   |   المتبقي: {totalRem:N3}" & vbCrLf &
                          $"أرقام الفواتير: {invNumbers}"
            Dim measured = g.MeasureString(kpiText, _fontBold, CInt(CONTENT_W_MM - 6.0F))
            Dim boxH = Math.Max(12.5F, CSng(measured.Height) + 4.5F)

            g.DrawRectangle(pBorder, MARGIN_X_MM, y, CONTENT_W_MM, boxH)
            g.DrawString(kpiText, _fontBold, brush, New RectangleF(MARGIN_X_MM + 3.0F, y + 2.0F, CONTENT_W_MM - 6.0F, boxH - 3.0F), fRtlTop)
            Return y + boxH + 4.0F
        End Function

        Private Function BuildRtlColX(widths As Single()) As Single()
            Dim xs(widths.Length - 1) As Single
            Dim rightEdge As Single = MARGIN_X_MM + CONTENT_W_MM
            For i As Integer = 0 To widths.Length - 1
                rightEdge -= widths(i)
                xs(i) = rightEdge
            Next
            Return xs
        End Function

        Private Sub DrawAggregatedHeaderRow(g As Graphics, y As Single, colX As Single(), colW As Single(), bgHeader As SolidBrush, pBorder As Pen, fCenter As StringFormat)
            Dim titles As String() = {"م", "اسم الصنف", "الوحدة", "عدد الطلبات", "إجمالي الكمية", "الإجمالي"}
            g.FillRectangle(bgHeader, MARGIN_X_MM, y, CONTENT_W_MM, 7.0F)
            g.DrawRectangle(pBorder, MARGIN_X_MM, y, CONTENT_W_MM, 7.0F)
            For i As Integer = 0 To titles.Length - 1
                g.DrawRectangle(pBorder, colX(i), y, colW(i), 7.0F)
                g.DrawString(titles(i), _fontBold, Brushes.Black, New RectangleF(colX(i) + 1, y, colW(i) - 2, 7.0F), fCenter)
            Next
        End Sub

        Private Sub DrawAggregatedRow(g As Graphics, y As Single, rowNum As Integer, item As DailyOrderAggregatedItem, colX As Single(), colW As Single(), pLight As Pen, fCenter As StringFormat, fRtlRight As StringFormat)
            Dim h As Single = 6.2F
            g.DrawRectangle(pLight, MARGIN_X_MM, y, CONTENT_W_MM, h)
            For i As Integer = 0 To colX.Length - 1
                g.DrawRectangle(pLight, colX(i), y, colW(i), h)
            Next
            g.DrawString(rowNum.ToString(), _fontSmall, Brushes.DimGray, New RectangleF(colX(0) + 1, y, colW(0) - 2, h), fCenter)
            g.DrawString(If(item.ProductName, ""), _fontNormal, Brushes.Black, New RectangleF(colX(1) + 2, y, colW(1) - 4, h), fRtlRight)
            g.DrawString(If(item.UnitName, ""), _fontSmall, Brushes.DimGray, New RectangleF(colX(2) + 1, y, colW(2) - 2, h), fCenter)
            g.DrawString(item.OrdersCount.ToString(), _fontBold, Brushes.DarkBlue, New RectangleF(colX(3) + 1, y, colW(3) - 2, h), fCenter)
            g.DrawString(item.TotalQuantity.ToString("N3"), _fontBold, Brushes.Teal, New RectangleF(colX(4) + 1, y, colW(4) - 2, h), fCenter)
            g.DrawString(item.TotalAmount.ToString("N3"), _fontNormal, Brushes.Black, New RectangleF(colX(5) + 1, y, colW(5) - 2, h), fCenter)
        End Sub

        Private Sub DrawOrderItemsHeader(g As Graphics, y As Single, bgHeader As SolidBrush, pBorder As Pen, fCenter As StringFormat)
            ' Widths RTL: م(10), اسم الصنف(90), الوحدة(24), الكمية(22), السعر(22), الإجمالي(22) = 190
            Dim colW As Single() = {10.0F, 90.0F, 24.0F, 22.0F, 22.0F, 22.0F}
            Dim colX = BuildRtlColX(colW)
            Dim titles As String() = {"#", "المنتج", "الوحدة", "الكمية", "السعر", "الإجمالي"}
            g.FillRectangle(bgHeader, MARGIN_X_MM, y, CONTENT_W_MM, 6.2F)
            g.DrawRectangle(pBorder, MARGIN_X_MM, y, CONTENT_W_MM, 6.2F)
            For i As Integer = 0 To titles.Length - 1
                g.DrawRectangle(pBorder, colX(i), y, colW(i), 6.2F)
                g.DrawString(titles(i), _fontBold, Brushes.DarkSlateGray, New RectangleF(colX(i) + 1, y, colW(i) - 2, 6.2F), fCenter)
            Next
        End Sub

        Private Sub DrawOrderItemRow(g As Graphics, y As Single, rowNum As Integer, det As InvoiceDetail, pLight As Pen, fCenter As StringFormat, fRtlRight As StringFormat)
            Dim h As Single = 5.6F
            Dim colW As Single() = {10.0F, 90.0F, 24.0F, 22.0F, 22.0F, 22.0F}
            Dim colX = BuildRtlColX(colW)
            For i As Integer = 0 To colX.Length - 1
                g.DrawRectangle(pLight, colX(i), y, colW(i), h)
            Next
            g.DrawString(rowNum.ToString(), _fontSmall, Brushes.Gray, New RectangleF(colX(0) + 1, y, colW(0) - 2, h), fCenter)
            g.DrawString(If(det.ProductName, ""), _fontSmall, Brushes.Black, New RectangleF(colX(1) + 2, y, colW(1) - 4, h), fRtlRight)
            g.DrawString(If(det.UnitName, ""), _fontSmall, Brushes.DimGray, New RectangleF(colX(2) + 1, y, colW(2) - 2, h), fCenter)
            g.DrawString(det.Quantity.ToString("N3"), _fontBold, Brushes.RoyalBlue, New RectangleF(colX(3) + 1, y, colW(3) - 2, h), fCenter)
            g.DrawString(det.UnitPrice.ToString("N3"), _fontSmall, Brushes.Black, New RectangleF(colX(4) + 1, y, colW(4) - 2, h), fCenter)
            g.DrawString(det.TotalPrice.ToString("N3"), _fontBold, Brushes.Black, New RectangleF(colX(5) + 1, y, colW(5) - 2, h), fCenter)
        End Sub
    End Class
End Namespace
