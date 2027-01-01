Imports System.IO
Imports System.Text
Imports PdfSharp.Pdf
Imports PdfSharp.Drawing
Imports PdfSharp
Imports System.Linq
Imports Microsoft.Win32
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports ClosedXML.Excel

Namespace Helpers
    Public Class ReportExporter
        Private Shared ReadOnly _cairoLock As New Object()
        Private Shared _cairoPfc As Global.System.Drawing.Text.PrivateFontCollection
        Private Shared _cairoFontFamily As Global.System.Drawing.FontFamily
        Private Shared _cairoFontBufferPtr As IntPtr = IntPtr.Zero

        ''' <summary>
        ''' تحميل عائلة خط Cairo المضمنة في موارد المشروع لاستخدامها في تقارير PDF بدون الاعتماد على تثبيتها في النظام.
        ''' </summary>
        Private Shared Function GetCairoFontFamily() As Global.System.Drawing.FontFamily
            If _cairoFontFamily IsNot Nothing Then Return _cairoFontFamily

            SyncLock _cairoLock
                If _cairoFontFamily IsNot Nothing Then Return _cairoFontFamily

                Try
                    Dim pfc As New Global.System.Drawing.Text.PrivateFontCollection()
                    Dim loaded As Boolean = False

                    ' 1. التحميل من موارد WPF المدمجة (pack://application:,,,/Resources/Fonts/Cairo.ttf)
                    Try
                        Dim resUri As New Uri("pack://application:,,,/Resources/Fonts/Cairo.ttf", UriKind.Absolute)
                        Dim resInfo = Global.System.Windows.Application.GetResourceStream(resUri)
                        If resInfo IsNot Nothing AndAlso resInfo.Stream IsNot Nothing Then
                            Using resStream = resInfo.Stream
                                Using ms As New MemoryStream()
                                    resStream.CopyTo(ms)
                                    Dim fontBytes = ms.ToArray()
                                    If fontBytes.Length > 0 Then
                                        _cairoFontBufferPtr = Global.System.Runtime.InteropServices.Marshal.AllocCoTaskMem(fontBytes.Length)
                                        Global.System.Runtime.InteropServices.Marshal.Copy(fontBytes, 0, _cairoFontBufferPtr, fontBytes.Length)
                                        pfc.AddMemoryFont(_cairoFontBufferPtr, fontBytes.Length)
                                        loaded = (pfc.Families.Length > 0)
                                    End If
                                End Using
                            End Using
                        End If
                    Catch
                    End Try

                    ' 2. مسار احتياطي من مجلد التشغيل بجانب التطبيق
                    If Not loaded Then
                        Dim diskPath = Global.System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Fonts", "Cairo.ttf")
                        If Global.System.IO.File.Exists(diskPath) Then
                            pfc.AddFontFile(diskPath)
                            loaded = (pfc.Families.Length > 0)
                        End If
                    End If

                    If loaded AndAlso pfc.Families.Length > 0 Then
                        _cairoPfc = pfc
                        Dim matched = pfc.Families.FirstOrDefault(Function(f) f.Name.Equals("Cairo", StringComparison.OrdinalIgnoreCase))
                        _cairoFontFamily = If(matched, pfc.Families(0))
                    End If
                Catch
                    _cairoFontFamily = Nothing
                End Try
            End SyncLock

            Return _cairoFontFamily
        End Function

        Private Shared Function CreateReportPdfFont(size As Double, style As XFontStyle) As XFont
            Dim unicodeOpts As New XPdfFontOptions(PdfFontEncoding.Unicode)
            Dim effectiveStyle As XFontStyle = If(style = XFontStyle.Regular, XFontStyle.Bold, style)
            Dim calibratedSize As Double = If(size >= 14.0, Math.Max(11.5, Math.Round(size * 0.82, 1)),
                                           If(size >= 11.0, Math.Max(9.5, Math.Round(size * 0.86, 1)),
                                           Math.Max(7.5, Math.Round(size * 0.9, 1))))
            Try
                Return New XFont("Times New Roman", calibratedSize, effectiveStyle, unicodeOpts)
            Catch
                Return New XFont("Arial", calibratedSize, effectiveStyle, unicodeOpts)
            End Try
        End Function

        Private Shared Function CreateCairoPdfFont(size As Double, style As XFontStyle) As XFont
            Return CreateReportPdfFont(size, style)
        End Function

        Private Shared ReadOnly fontBold As XFont = CreateReportPdfFont(11, XFontStyle.Bold)
        Private Shared ReadOnly fontReg As XFont = CreateReportPdfFont(10, XFontStyle.Bold)
        Private Shared ReadOnly fontSmall As XFont = CreateReportPdfFont(9, XFontStyle.Bold)
        Private Shared ReadOnly fontLarge As XFont = CreateReportPdfFont(17, XFontStyle.Bold)
        Private Shared ReadOnly _fontTitle As XFont = CreateReportPdfFont(15, XFontStyle.Bold)
        Private Shared ReadOnly headerFont As XFont = CreateReportPdfFont(11, XFontStyle.Bold)
        Private Shared ReadOnly fontTable As XFont = CreateReportPdfFont(10, XFontStyle.Bold)

        ''' <summary>
        ''' تقسيم النص الطويل على عدة أسطر منطقية متوافقة مع عرض العمود قبل تمريره لمشكّل الحروف العربية (ArabicTextHelper).
        ''' </summary>
        Private Shared Function WrapTextLinesForPdf(gfx As XGraphics, text As String, font As XFont, maxWidth As Double) As List(Of String)
            Dim lines As New List(Of String)()
            If String.IsNullOrWhiteSpace(text) Then
                lines.Add("")
                Return lines
            End If

            Dim safeMaxW As Double = Math.Max(24.0, maxWidth)
            Dim paragraphs = text.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf).Split(CChar(vbLf))

            For Each para In paragraphs
                Dim trimmedPara = If(para, "").Trim()
                If trimmedPara.Length = 0 Then
                    lines.Add("")
                    Continue For
                End If

                Dim words = trimmedPara.Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
                Dim currentLine As String = ""

                For Each word In words
                    Dim candidate As String = If(currentLine.Length = 0, word, currentLine & " " & word)
                    Dim candidateWidth As Double = gfx.MeasureString(ArabicTextHelper.Fix(candidate), font).Width

                    If candidateWidth <= safeMaxW Then
                        currentLine = candidate
                    Else
                        If currentLine.Length > 0 Then
                            lines.Add(currentLine)
                            currentLine = ""
                        End If

                        ' في حال وجود كلمة أو رقم طويل جداً بدون مسافات يتجاوز عرض العمود، يتم تقسيمه بالحرف
                        If gfx.MeasureString(ArabicTextHelper.Fix(word), font).Width > safeMaxW Then
                            Dim chunk As String = ""
                            For Each ch In word
                                Dim nextChunk = chunk & ch
                                If gfx.MeasureString(ArabicTextHelper.Fix(nextChunk), font).Width <= safeMaxW OrElse chunk.Length = 0 Then
                                    chunk = nextChunk
                                Else
                                    lines.Add(chunk)
                                    chunk = ch.ToString()
                                End If
                            Next
                            currentLine = chunk
                        Else
                            currentLine = word
                        End If
                    End If
                Next

                If currentLine.Length > 0 Then
                    lines.Add(currentLine)
                End If
            Next

            If lines.Count = 0 Then lines.Add("")
            Return lines
        End Function

        ''' <summary>Helper to resolve nested property paths (e.g. "Customer.Name")</summary>
        Private Shared Function GetValueFromProperty(obj As Object, path As String) As Object
            Try
                If obj Is Nothing OrElse String.IsNullOrEmpty(path) Then Return Nothing
                Dim parts = path.Split("."c)
                Dim current = obj
                For Each part In parts
                    If current Is Nothing Then Return Nothing
                    Dim prop = current.GetType().GetProperty(part)
                    If prop Is Nothing Then Return Nothing
                    current = prop.GetValue(current)
                Next
                Return current
            Catch
                Return Nothing
            End Try
        End Function

        ' ===================================================
        ' Dynamic Report Signatures Renderer (PDF & CSV - Roll Standard)
        ' ===================================================
        Private Shared Sub AppendSignaturesToCsv(sw As Global.System.IO.StreamWriter, Optional company As CompanyInfo = Nothing)
            Try
                If sw Is Nothing Then Return
                Dim effCompany = company
                If effCompany Is Nothing Then
                    effCompany = New SettingsService().GetCompanyInfo()
                End If
                Dim sigs = effCompany?.GetActiveReportSignatures()
                If sigs Is Nothing OrElse sigs.Count = 0 Then Return

                sw.WriteLine()
                sw.WriteLine("التوقيعات المعتمدة:")
                Dim titles = sigs.Select(Function(s)
                                             Dim t = If(s.Title, "").Trim()
                                             Dim n = If(s.SignerName, "").Trim()
                                             Return If(String.IsNullOrEmpty(n), t, $"{t} ({n})")
                                         End Function).ToArray()
                sw.WriteLine(String.Join(",", titles))
                Dim lines = sigs.Select(Function(s) "__________________").ToArray()
                sw.WriteLine(String.Join(",", lines))
            Catch
            End Try
        End Sub

        Private Shared Function GetSignatureReserveHeight(company As CompanyInfo) As Double
            Try
                Dim effCompany = If(company, New SettingsService().GetCompanyInfo())
                Dim sigs = effCompany?.GetActiveReportSignatures()
                If sigs Is Nothing OrElse sigs.Count = 0 Then Return 0.0
                Dim rowCount As Integer = CInt(Math.Ceiling(sigs.Count / 4.0R))
                Return (rowCount * 40.0) + 12.0
            Catch
                Return 0.0
            End Try
        End Function

        Private Shared Sub DrawReportSignaturesPdf(document As PdfDocument,
                                                   ByRef gfx As XGraphics,
                                                   ByRef page As PdfPage,
                                                   ByRef currentY As Double,
                                                   margin As Double,
                                                   pageWidth As Double,
                                                   company As CompanyInfo,
                                                   createPageFn As Func(Of XGraphics),
                                                   Optional bottomReserve As Double = 24.0)
            Try
                Dim effCompany = company
                If effCompany Is Nothing Then
                    effCompany = New SettingsService().GetCompanyInfo()
                End If
                Dim sigs = effCompany?.GetActiveReportSignatures()
                If sigs Is Nothing OrElse sigs.Count = 0 Then Return

                Dim maxPerRow As Integer = 4
                Dim rowCount As Integer = CInt(Math.Ceiling(sigs.Count / CDbl(maxPerRow)))
                Dim singleBlockH As Double = 46.0
                Dim topGap As Double = 10.0
                Dim maxAllowedY As Double = page.Height.Point - margin - bottomReserve

                ' إذا كانت المساحة المتبقية أسفل التقرير ضيقة قليلاً، نضغط ارتفاع كتلة التوقيع لتبقى في نفس الصفحة دون صفحة فارغة
                If currentY + topGap + (rowCount * singleBlockH) > maxAllowedY Then
                    Dim tightBlockH As Double = 34.0
                    Dim tightGap As Double = 5.0
                    Dim tightAllowedY As Double = page.Height.Point - Math.Min(margin, 16.0) - Math.Min(bottomReserve, 24.0)
                    If currentY + tightGap + (rowCount * tightBlockH) <= tightAllowedY Then
                        singleBlockH = tightBlockH
                        topGap = tightGap
                    ElseIf createPageFn IsNot Nothing Then
                        gfx = createPageFn()
                        page = document.Pages(document.PageCount - 1)
                        currentY = 105.0
                    End If
                End If

                ' رسم التوقيعات مباشرة بعد نهاية محتوى التقرير دون دفعها لأسفل الصفحة بشكل يترك فراغاً كبيراً
                Dim startY As Double = currentY + topGap

                Dim sepPen As New XPen(XColor.FromArgb(203, 213, 225), 0.8) With {.DashStyle = XDashStyle.Dash}
                gfx.DrawLine(sepPen, margin, startY - 4.0, margin + pageWidth, startY - 4.0)

                Dim sigTitleFont = CreateCairoPdfFont(If(singleBlockH < 40.0, 9.5, 10.0), XFontStyle.Bold)
                Dim sigNameFont = CreateCairoPdfFont(If(singleBlockH < 40.0, 8.5, 9.0), XFontStyle.Regular)
                Dim sigLabelBrush As New XSolidBrush(XColor.FromArgb(15, 23, 42))
                Dim sigSubBrush As New XSolidBrush(XColor.FromArgb(71, 85, 105))
                Dim linePen As New XPen(XColor.FromArgb(148, 163, 184), 0.9)

                Dim lineOffset As Double = If(singleBlockH < 40.0, 29.0, 38.0)
                Dim nameOffset As Double = If(singleBlockH < 40.0, 15.0, 18.0)

                Dim idx As Integer = 0
                For r As Integer = 0 To rowCount - 1
                    Dim itemsInRow As Integer = Math.Min(maxPerRow, sigs.Count - idx)
                    Dim slotW As Double = pageWidth / Math.Max(1, itemsInRow)
                    Dim boxPad As Double = 10.0
                    Dim rowY As Double = startY + (r * singleBlockH)

                    Dim curX As Double = margin + pageWidth ' RTL right-to-left placement
                    For c As Integer = 0 To itemsInRow - 1
                        Dim sig = sigs(idx)
                        idx += 1
                        curX -= slotW

                        Dim boxX As Double = curX + boxPad
                        Dim boxW As Double = Math.Max(60.0, slotW - (boxPad * 2))

                        gfx.DrawString(ArabicTextHelper.Fix(If(sig.Title, "").Trim()), sigTitleFont, sigLabelBrush,
                                       New XRect(boxX, rowY + 2.0, boxW, 15.0), XStringFormats.TopCenter)

                        If Not String.IsNullOrWhiteSpace(sig.SignerName) Then
                            gfx.DrawString(ArabicTextHelper.Fix(sig.SignerName.Trim()), sigNameFont, sigSubBrush,
                                           New XRect(boxX, rowY + nameOffset, boxW, 14.0), XStringFormats.TopCenter)
                        End If

                        Dim lineY As Double = rowY + lineOffset
                        gfx.DrawLine(linePen, boxX + 12.0, lineY, boxX + boxW - 12.0, lineY)
                    Next
                Next

                currentY = startY + (rowCount * singleBlockH) + 4.0
            Catch
            End Try
        End Sub

        Private Shared Function IsExportableDataGridColumn(col As System.Windows.Controls.DataGridColumn) As Boolean
            If col Is Nothing OrElse col.Visibility <> System.Windows.Visibility.Visible Then Return False
            If TypeOf col Is System.Windows.Controls.DataGridCheckBoxColumn Then Return False
            If TypeOf col Is System.Windows.Controls.DataGridBoundColumn Then Return True
            Dim tmpl = TryCast(col, System.Windows.Controls.DataGridTemplateColumn)
            Return tmpl IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(tmpl.SortMemberPath)
        End Function

        Private Shared Function ExtractDataGridCellText(item As Object, col As System.Windows.Controls.DataGridColumn, isCsv As Boolean) As String
            If item Is Nothing OrElse col Is Nothing Then Return ""
            Dim bindingPath As String = Nothing
            Dim fmt As String = Nothing

            Dim boundCol = TryCast(col, System.Windows.Controls.DataGridBoundColumn)
            If boundCol IsNot Nothing AndAlso boundCol.Binding IsNot Nothing Then
                Dim b = TryCast(boundCol.Binding, System.Windows.Data.Binding)
                bindingPath = b?.Path?.Path
                fmt = b?.StringFormat
            Else
                Dim tmplCol = TryCast(col, System.Windows.Controls.DataGridTemplateColumn)
                If tmplCol IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(tmplCol.SortMemberPath) Then
                    bindingPath = tmplCol.SortMemberPath.Trim()
                End If
            End If

            If String.IsNullOrEmpty(bindingPath) Then Return ""
            Dim value = GetValueFromProperty(item, bindingPath)
            If value Is Nothing Then Return ""

            If TypeOf value Is Decimal OrElse TypeOf value Is Double Then
                Dim decVal = Convert.ToDecimal(value)
                If Not String.IsNullOrEmpty(fmt) AndAlso fmt.Contains("N4") Then
                    Return decVal.ToString(If(isCsv, "F4", "N4"))
                ElseIf Not String.IsNullOrEmpty(fmt) AndAlso fmt.Contains("N3") Then
                    Return decVal.ToString(If(isCsv, "F3", "N3"))
                ElseIf Not String.IsNullOrEmpty(fmt) AndAlso fmt.Contains("N2") Then
                    Return decVal.ToString(If(isCsv, "F2", "N2"))
                End If
                Return value.ToString()
            ElseIf TypeOf value Is DateTime Then
                Return Convert.ToDateTime(value).ToString("yyyy/MM/dd HH:mm")
            End If

            Return value.ToString()
        End Function

        ' ===================================================
        ' Generic Export for ANY WPF DataGrid to CSV (Standard for this system)
        ' ===================================================
        Public Shared Sub ExportDataGridToCsv(grid As System.Windows.Controls.DataGrid, reportTitle As String)
            Try
                If grid Is Nothing OrElse grid.ItemsSource Is Nothing OrElse grid.Items.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning("لا توجد بيانات ليتم تصديرها.", "تنبيه التصدير", "ReportExporter")
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير إلى CSV (Excel)"
                dlg.Filter = "ملفات CSV (*.csv)|*.csv"

                ' Sanitize filename
                Dim safeName As String = reportTitle.Replace(" ", "_")
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = safeName & "_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() = True Then
                    Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                        ' Header info
                        sw.WriteLine("التقرير: " & reportTitle)
                        sw.WriteLine("تاريخ الاستخراج: " & DateTime.Now.ToString("yyyy/MM/dd HH:mm"))
                        sw.WriteLine()

                        ' Exportable Columns Header
                        Dim visibleCols = grid.Columns.Where(AddressOf IsExportableDataGridColumn).ToList()
                        Dim headerRow = visibleCols.Select(Function(col)
                                                               Dim h = If(col.Header?.ToString(), "")
                                                               If h.Contains(",") OrElse h.Contains("""") Then
                                                                   h = """" & h.Replace("""", """""") & """"
                                                               End If
                                                               Return h
                                                           End Function).ToArray()
                        sw.WriteLine(String.Join(",", headerRow))

                        ' Data Rows
                        For Each item In grid.ItemsSource
                            If item Is Nothing Then Continue For

                            Dim rowValues As New List(Of String)()
                            For Each col In visibleCols
                                Dim text As String = ExtractDataGridCellText(item, col, isCsv:=True)

                                ' Quote and escape CSV field
                                If text.Contains(",") OrElse text.Contains("""") OrElse text.Contains(vbCr) OrElse text.Contains(vbLf) Then
                                    text = """" & text.Replace("""", """""") & """"
                                End If
                                rowValues.Add(text)
                            Next
                            sw.WriteLine(String.Join(",", rowValues))
                        Next
                        AppendSignaturesToCsv(sw, New SettingsService().GetCompanyInfo())
                    End Using

                    If Global.System.IO.File.Exists(dlg.FileName) Then
                        Errors.SnapMessageService.ShowSuccess($"تم تصدير ملف CSV بنجاح ({grid.Items.Count} صف).", "تصدير CSV")
                        System.Diagnostics.Process.Start(New System.Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                    End If
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير ملف CSV", "ReportExporter")
            End Try
        End Sub

        ' ===================================================
        ' Generic Export for ANY WPF DataGrid to PDF
        ' ===================================================
        Public Shared Sub ExportDataGridToPdf(grid As System.Windows.Controls.DataGrid, reportTitle As String)
            Try
                If grid Is Nothing OrElse grid.ItemsSource Is Nothing OrElse grid.Items.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning("لا توجد بيانات ليتم تصديرها.", "تنبيه التصدير", "ReportExporter")
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير إلى PDF"
                dlg.Filter = "ملفات PDF (*.pdf)|*.pdf"
                Dim safeName As String = reportTitle.Replace(" ", "_")
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = safeName & "_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() = True Then
                    ' Setup document
                    Dim document As New PdfDocument()
                    document.Info.Title = reportTitle

                    ' Standard system margins & info
                    Dim settingsSvc As New SettingsService()
                    Dim company = settingsSvc.GetCompanyInfo()
                    Dim pageIndex = 0
                    Dim margin As Double = 25

                    ' Helper to create page with standard header
                    Dim createPageWithHeader = Function() As XGraphics
                        Dim newPage = document.AddPage()
                        newPage.Orientation = PageOrientation.Landscape
                        Dim g = XGraphics.FromPdfPage(newPage)
                        pageIndex += 1

                        Dim currentH As Double = 30
                        Dim pWidth = newPage.Width.Point - margin * 2
                        DrawReportHeader(g, company, newPage, currentH, margin, pWidth, pageIndex)
                        Return g
                    End Function

                    ' Initial Page
                    Dim gfx = createPageWithHeader()
                    Dim page = document.Pages(pageIndex - 1)
                    Dim currentY As Double = 110 ' Start below standard header
                    Dim pageWidth As Double = page.Width.Point - margin * 2

                    ' Title centered below header
                    gfx.DrawString(ArabicTextHelper.Fix(reportTitle), _fontTitle, XBrushes.DarkBlue, New XRect(margin, currentY, pageWidth, 30), XStringFormats.TopCenter)
                    currentY += 36

                    ' Get Exportable Visible Columns Info
                    Dim visibleCols = grid.Columns.Where(AddressOf IsExportableDataGridColumn).ToList()
                    Dim colCount As Integer = Math.Max(1, visibleCols.Count)
                    Dim columnWidth As Double = pageWidth / colCount

                    ' Draw Headers Table (Standard Background)
                    Dim headerBgBrush As New XSolidBrush(XColor.FromArgb(241, 245, 249))
                    Dim drawHeaders = Sub()
                        Dim cx As Double = page.Width.Point - margin
                        For Each col In visibleCols
                            Dim text = ArabicTextHelper.Fix(If(col.Header?.ToString(), ""))
                            Dim rect As New XRect(cx - columnWidth, currentY, columnWidth, 26)
                            gfx.DrawRectangle(XPens.DarkGray, headerBgBrush, rect)
                            gfx.DrawString(text, headerFont, XBrushes.Black, rect, XStringFormats.Center)
                            cx -= columnWidth
                        Next
                        currentY += 26
                    End Sub

                    drawHeaders()

                    ' Draw Data Rows with Smart Arabic Wrapping
                    Dim zebraBrush As New XSolidBrush(XColor.FromArgb(248, 250, 252))
                    Dim gridItemsList = grid.ItemsSource.Cast(Of Object)().Where(Function(x) x IsNot Nothing).ToList()
                    Dim sigReserveH As Double = GetSignatureReserveHeight(company)
                    Dim rowIdx As Integer = 0
                    For Each item In gridItemsList
                        Dim cellLinesList As New List(Of List(Of String))()
                        Dim maxLines As Integer = 1
                        For Each col In visibleCols
                            Dim rawText = ExtractDataGridCellText(item, col, isCsv:=False)
                            Dim wrapped = WrapTextLinesForPdf(gfx, rawText, fontReg, columnWidth - 8)
                            If wrapped.Count > maxLines Then maxLines = wrapped.Count
                            cellLinesList.Add(wrapped)
                        Next

                        Dim rowHeight As Double = Math.Max(24.0, (maxLines * 13.5) + 8.0)
                        Dim keepSigReserve As Double = If(gridItemsList.Count >= 2 AndAlso rowIdx = gridItemsList.Count - 1, sigReserveH, 0.0)

                        ' Page break if needed (keeps last row with signatures so no blank page appears)
                        If currentY + rowHeight + keepSigReserve > page.Height.Point - 30 Then
                            gfx = createPageWithHeader()
                            page = document.Pages(pageIndex - 1)
                            currentY = 110
                            drawHeaders()
                        End If

                        Dim currentX As Double = page.Width.Point - margin
                        For cIdx As Integer = 0 To visibleCols.Count - 1
                            Dim rect As New XRect(currentX - columnWidth, currentY, columnWidth, rowHeight)
                            If rowIdx Mod 2 = 1 Then
                                gfx.DrawRectangle(XPens.LightGray, zebraBrush, rect)
                            Else
                                gfx.DrawRectangle(XPens.LightGray, rect)
                            End If

                            Dim lines = cellLinesList(cIdx)
                            Dim startY = currentY + ((rowHeight - (lines.Count * 13.5)) / 2.0) + 1.0
                            For lIdx As Integer = 0 To lines.Count - 1
                                Dim fixedLine = ArabicTextHelper.Fix(lines(lIdx))
                                Dim lineRect As New XRect(currentX - columnWidth + 4, startY + (lIdx * 13.5), columnWidth - 8, 13.5)
                                gfx.DrawString(fixedLine, fontReg, XBrushes.Black, lineRect, XStringFormats.Center)
                            Next

                            currentX -= columnWidth
                        Next

                        currentY += rowHeight
                        rowIdx += 1
                    Next

                    DrawReportSignaturesPdf(document, gfx, page, currentY, margin, pageWidth, company, createPageWithHeader, bottomReserve:=20.0)

                    document.Save(dlg.FileName)

                    If Global.System.IO.File.Exists(dlg.FileName) Then
                        Errors.SnapMessageService.ShowSuccess($"تم تصدير تقرير PDF بنجاح ({grid.Items.Count} صف).", "تصدير PDF")
                        System.Diagnostics.Process.Start(New System.Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                    End If
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير ملف PDF", "ReportExporter")
            End Try
        End Sub
        ' ===================================================
        ' Export Custom ReportRowControl Rows & Summary Bar to CSV
        ' ===================================================
        Public Shared Sub ExportReportRowsToCsv(reportTitle As String,
                                                headers As IList(Of Models.ReportColumnHeader),
                                                rows As IList(Of Models.ReportRowItem),
                                                Optional summaryMetrics As IList(Of Models.ReportSummaryMetric) = Nothing)
            Try
                If rows Is Nothing OrElse rows.Count = 0 OrElse headers Is Nothing OrElse headers.Count = 0 Then
                    MessageBox.Show("لا توجد بيانات ليتم تصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير إلى CSV (Excel)"
                dlg.Filter = "ملفات CSV (*.csv)|*.csv"

                Dim safeName As String = reportTitle.Replace(" ", "_")
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = safeName & "_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() = True Then
                    Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                        sw.WriteLine("التقرير: " & reportTitle)
                        sw.WriteLine("تاريخ الاستخراج: " & DateTime.Now.ToString("yyyy/MM/dd HH:mm"))
                        If summaryMetrics IsNot Nothing AndAlso summaryMetrics.Count > 0 Then
                            Dim summaryLine = String.Join(" | ", summaryMetrics.Select(Function(m) m.Title & ": " & m.ValueText))
                            sw.WriteLine("ملخص الإجماليات: " & summaryLine)
                        End If
                        sw.WriteLine()

                        Dim headerList As New List(Of String) From {"#"}
                        headerList.AddRange(headers.Select(Function(h) If(h.Title, "")))
                        sw.WriteLine(String.Join(",", headerList))

                        For Each row In rows
                            If row Is Nothing OrElse row.Cells Is Nothing Then Continue For
                            Dim rowValues As New List(Of String) From {row.RowNumber.ToString()}
                            For Each cell In row.Cells
                                Dim text As String = If(cell?.Text, "")
                                If Not String.IsNullOrEmpty(cell?.SubText) Then
                                    text &= " (" & cell.SubText & ")"
                                End If
                                If text.Contains(",") OrElse text.Contains("""") OrElse text.Contains(vbCr) OrElse text.Contains(vbLf) Then
                                    text = """" & text.Replace("""", """""") & """"
                                End If
                                rowValues.Add(text)
                            Next
                            sw.WriteLine(String.Join(",", rowValues))
                        Next
                        AppendSignaturesToCsv(sw, New SettingsService().GetCompanyInfo())
                    End Using

                    If Global.System.IO.File.Exists(dlg.FileName) Then
                        System.Diagnostics.Process.Start(New System.Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                    End If
                End If
            Catch ex As Exception
                MessageBox.Show("حدث خطأ أثناء تصدير ملف CSV: " & vbCrLf & ex.Message, "خطأ في التصدير", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Custom ReportRowControl Rows & Summary Bar to PDF
        ' ===================================================
        Public Shared Sub ExportReportRowsToPdf(reportTitle As String,
                                                headers As IList(Of Models.ReportColumnHeader),
                                                rows As IList(Of Models.ReportRowItem),
                                                Optional summaryMetrics As IList(Of Models.ReportSummaryMetric) = Nothing)
            Try
                If rows Is Nothing OrElse rows.Count = 0 OrElse headers Is Nothing OrElse headers.Count = 0 Then
                    MessageBox.Show("لا توجد بيانات ليتم تصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير إلى PDF"
                dlg.Filter = "ملفات PDF (*.pdf)|*.pdf"
                Dim safeName As String = reportTitle.Replace(" ", "_")
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = safeName & "_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() = True Then
                    Dim document As New PdfDocument()
                    document.Info.Title = reportTitle

                    Dim settingsSvc As New SettingsService()
                    Dim company = settingsSvc.GetCompanyInfo()
                    Dim pageIndex = 0
                    Dim margin As Double = 25

                    Dim createPageWithHeader = Function() As XGraphics
                        Dim newPage = document.AddPage()
                        newPage.Orientation = PageOrientation.Landscape
                        Dim g = XGraphics.FromPdfPage(newPage)
                        pageIndex += 1

                        Dim currentH As Double = 30
                        Dim pWidth = newPage.Width.Point - margin * 2
                        DrawReportHeader(g, company, newPage, currentH, margin, pWidth, pageIndex)
                        Return g
                    End Function

                    Dim gfx = createPageWithHeader()
                    Dim page = document.Pages(pageIndex - 1)
                    Dim currentY As Double = 105
                    Dim pageWidth As Double = page.Width.Point - margin * 2

                    ' Title centered below header
                    gfx.DrawString(ArabicTextHelper.Fix(reportTitle), _fontTitle, XBrushes.DarkBlue, New XRect(margin, currentY, pageWidth, 26), XStringFormats.TopCenter)
                    currentY += 28

                    ' Summary Bar on First Page
                    If summaryMetrics IsNot Nothing AndAlso summaryMetrics.Count > 0 Then
                        Dim summaryBg As New XSolidBrush(XColor.FromArgb(239, 246, 255))
                        Dim summaryBorder As New XPen(XColor.FromArgb(191, 219, 254), 1)
                        Dim cardW As Double = pageWidth / summaryMetrics.Count
                        Dim sX As Double = page.Width.Point - margin
                        For Each m In summaryMetrics
                            Dim sRect As New XRect(sX - cardW + 2, currentY, cardW - 4, 28)
                            gfx.DrawRectangle(summaryBorder, summaryBg, sRect)
                            Dim lblTxt = ArabicTextHelper.Fix(m.Title & ": " & m.ValueText)
                            gfx.DrawString(lblTxt, headerFont, XBrushes.MidnightBlue, sRect, XStringFormats.Center)
                            sX -= cardW
                        Next
                        currentY += 34
                    End If

                    Dim totalWeight As Double = headers.Sum(Function(h) If(h.WidthWeight > 0, h.WidthWeight, 1.0)) + 0.45
                    Dim seqColWidth As Double = pageWidth * (0.45 / totalWeight)
                    Dim colWidths As List(Of Double) = headers.Select(Function(h) pageWidth * (If(h.WidthWeight > 0, h.WidthWeight, 1.0) / totalWeight)).ToList()

                    Dim headerBgBrush As New XSolidBrush(XColor.FromArgb(241, 245, 249))

                    Dim drawTableHeaders = Sub()
                        Dim cx As Double = page.Width.Point - margin
                        Dim seqRect As New XRect(cx - seqColWidth, currentY, seqColWidth, 28)
                        gfx.DrawRectangle(XPens.DarkGray, headerBgBrush, seqRect)
                        gfx.DrawString("#", headerFont, XBrushes.Black, seqRect, XStringFormats.Center)
                        cx -= seqColWidth

                        For i As Integer = 0 To headers.Count - 1
                            Dim cw = colWidths(i)
                            Dim text = ArabicTextHelper.Fix(If(headers(i).Title, ""))
                            Dim rect As New XRect(cx - cw, currentY, cw, 28)
                            gfx.DrawRectangle(XPens.DarkGray, headerBgBrush, rect)
                            gfx.DrawString(text, headerFont, XBrushes.Black, rect, XStringFormats.Center)
                            cx -= cw
                        Next
                        currentY += 28
                    End Sub

                    drawTableHeaders()

                    Dim validRows = rows.Where(Function(r) r IsNot Nothing AndAlso r.Cells IsNot Nothing).ToList()
                    Dim sigReserveReport As Double = GetSignatureReserveHeight(company)
                    For rIdx As Integer = 0 To validRows.Count - 1
                        Dim row = validRows(rIdx)

                        Dim count As Integer = Math.Min(headers.Count, row.Cells.Count)
                        Dim wrappedCells As New List(Of List(Of String))(count)
                        Dim maxCellLines As Integer = 1
                        For i As Integer = 0 To count - 1
                            Dim rawText As String = If(row.Cells(i)?.Text, "")
                            Dim cw = colWidths(i)
                            Dim cellLines = WrapTextLinesForPdf(gfx, rawText, fontReg, cw - 8)
                            wrappedCells.Add(cellLines)
                            If cellLines.Count > maxCellLines Then maxCellLines = cellLines.Count
                        Next

                        Dim rowLineHeight As Double = 16.5
                        Dim dynamicRowHeight As Double = Math.Max(28.0, (maxCellLines * rowLineHeight) + 10.0)
                        Dim sigResH As Double = If(validRows.Count >= 2 AndAlso rIdx = validRows.Count - 1, sigReserveReport, 0.0)

                        If currentY + dynamicRowHeight + sigResH > page.Height.Point - 38 Then
                            gfx = createPageWithHeader()
                            page = document.Pages(pageIndex - 1)
                            currentY = 110
                            drawTableHeaders()
                        End If

                        Dim cx As Double = page.Width.Point - margin
                        Dim seqRect As New XRect(cx - seqColWidth, currentY, seqColWidth, dynamicRowHeight)
                        gfx.DrawRectangle(XPens.LightGray, seqRect)
                        gfx.DrawString(row.RowNumber.ToString(), fontReg, XBrushes.DimGray, seqRect, XStringFormats.Center)
                        cx -= seqColWidth

                        For i As Integer = 0 To count - 1
                            Dim cw = colWidths(i)
                            Dim cellLines = wrappedCells(i)
                            Dim rect As New XRect(cx - cw, currentY, cw, dynamicRowHeight)
                            gfx.DrawRectangle(XPens.LightGray, rect)

                            If cellLines.Count <= 1 Then
                                Dim singleTxt = ArabicTextHelper.Fix(If(cellLines.Count = 1, cellLines(0), ""))
                                gfx.DrawString(singleTxt, fontReg, XBrushes.Black, rect, XStringFormats.Center)
                            Else
                                Dim totalTextH = cellLines.Count * rowLineHeight
                                Dim startY = currentY + Math.Max(3.0, (dynamicRowHeight - totalTextH) / 2.0)
                                For lineIdx As Integer = 0 To cellLines.Count - 1
                                    Dim lineRect As New XRect(cx - cw + 4, startY + (lineIdx * rowLineHeight), cw - 8, rowLineHeight)
                                    gfx.DrawString(ArabicTextHelper.Fix(cellLines(lineIdx)), fontReg, XBrushes.Black, lineRect, XStringFormats.TopCenter)
                                Next
                            End If
                            cx -= cw
                        Next
                        currentY += dynamicRowHeight
                    Next

                    DrawReportSignaturesPdf(document, gfx, page, currentY, margin, pageWidth, company, createPageWithHeader, bottomReserve:=20.0)

                    document.Save(dlg.FileName)

                    If Global.System.IO.File.Exists(dlg.FileName) Then
                        System.Diagnostics.Process.Start(New System.Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                    End If
                End If
            Catch ex As Exception
                MessageBox.Show("حدث خطأ أثناء تصدير ملف PDF: " & vbCrLf & ex.Message, "خطأ في التصدير", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' Helper to format financial amounts (parentheses for negative)
        Private Shared Function FormatAmount(amt As Decimal) As String
            If amt < 0 Then
                Return "(" & Math.Abs(amt).ToString("N3") & ")"
            Else
                Return amt.ToString("N3")
            End If
        End Function

        ' ===================================================
        ' Export to CSV using Global.System.IO.StreamWriter (Arabic Support)
        ' ===================================================
        Public Shared Sub ExportToCsv(report As AccountStatementReport,
                                      accountName As String,
                                      startDate As Date,
                                      endDate As Date,
                                      Optional visibleColumns As ICollection(Of String) = Nothing,
                                      Optional overrideTransactions As IEnumerable(Of AccountStatementItem) = Nothing,
                                      Optional overrideTotalDebit As Decimal? = Nothing,
                                      Optional overrideTotalCredit As Decimal? = Nothing,
                                      Optional overrideEndingBalance As Decimal? = Nothing)
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير إلى CSV"
                dlg.Filter = "CSV Files (*.csv)|*.csv"

                ' Sanitize filename to avoid invalid characters
                Dim safeName = accountName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "كشف_حساب_" & safeName & "_" & startDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim visSet As HashSet(Of String) = Nothing
                If visibleColumns IsNot Nothing AndAlso visibleColumns.Count > 0 Then
                    visSet = New HashSet(Of String)(visibleColumns, StringComparer.OrdinalIgnoreCase)
                End If
                Dim isVis = Function(key As String) visSet Is Nothing OrElse visSet.Contains(key)

                Dim txList = If(overrideTransactions IsNot Nothing, overrideTransactions.ToList(), If(report?.Transactions, New List(Of AccountStatementItem)()))
                Dim effDebit = If(overrideTotalDebit.HasValue, overrideTotalDebit.Value, report.TotalDebit)
                Dim effCredit = If(overrideTotalCredit.HasValue, overrideTotalCredit.Value, report.TotalCredit)
                Dim effEnding = If(overrideEndingBalance.HasValue, overrideEndingBalance.Value, report.EndingBalance)

                ' Use UTF8 with BOM to ensure Excel opens it correctly with Arabic characters
                Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                    ' --- Header ---
                    Dim settingsSvc As New SettingsService()
                    Dim company = settingsSvc.GetCompanyInfo()

                    sw.WriteLine("كشف حساب: " & accountName)
                    sw.WriteLine("الفترة: " & startDate.ToString("yyyy/MM/dd") & " - " & endDate.ToString("yyyy/MM/dd"))
                    sw.WriteLine("الرصيد الافتتاحي: " & AccountStatementReport.TruncateTo3Decimals(report.OpeningBalance).ToString("0.000", Global.System.Globalization.CultureInfo.InvariantCulture))
                    sw.WriteLine()

                    Dim allCols = New(Key As String, Title As String)() {
                        ("EntryNo", "#"),
                        ("EntryDate", "التاريخ"),
                        ("ReferenceType", "نوع السند"),
                        ("Description", "البيان"),
                        ("Debit", "مدين"),
                        ("Credit", "دائن"),
                        ("Balance", "الرصيد")
                    }.Where(Function(c) isVis(c.Key)).ToList()

                    ' --- Table Headers ---
                    sw.WriteLine(String.Join(",", allCols.Select(Function(c) c.Title)))

                    ' --- Data Rows ---
                    For Each item In txList
                        Dim rowVals As New List(Of String)()
                        For Each colDef In allCols
                            Select Case colDef.Key
                                Case "EntryNo" : rowVals.Add(item.EntryNo.ToString())
                                Case "EntryDate" : rowVals.Add(item.EntryDate.ToString("yyyy/MM/dd"))
                                Case "ReferenceType" : rowVals.Add("""" & If(item.ReferenceType, "").Replace("""", """""") & """")
                                Case "Description" : rowVals.Add("""" & If(item.Description, "").Replace("""", """""") & """")
                                Case "Debit" : rowVals.Add(AccountStatementReport.TruncateTo3Decimals(item.DebitAmount).ToString("0.000", Global.System.Globalization.CultureInfo.InvariantCulture))
                                Case "Credit" : rowVals.Add(AccountStatementReport.TruncateTo3Decimals(item.CreditAmount).ToString("0.000", Global.System.Globalization.CultureInfo.InvariantCulture))
                                Case "Balance" : rowVals.Add(AccountStatementReport.TruncateTo3Decimals(item.Balance).ToString("0.000", Global.System.Globalization.CultureInfo.InvariantCulture))
                            End Select
                        Next
                        sw.WriteLine(String.Join(",", rowVals))
                    Next

                    ' --- Totals ---
                    If isVis("Debit") OrElse isVis("Credit") OrElse isVis("Balance") Then
                        sw.WriteLine()
                        Dim labelColIdx As Integer = -1
                        For idx As Integer = 0 To allCols.Count - 1
                            Dim k = allCols(idx).Key
                            If k <> "Debit" AndAlso k <> "Credit" AndAlso k <> "Balance" Then labelColIdx = idx
                        Next
                        Dim totVals As New List(Of String)()
                        For idx As Integer = 0 To allCols.Count - 1
                            Select Case allCols(idx).Key
                                Case "Debit" : totVals.Add(AccountStatementReport.TruncateTo3Decimals(effDebit).ToString("0.000", Global.System.Globalization.CultureInfo.InvariantCulture))
                                Case "Credit" : totVals.Add(AccountStatementReport.TruncateTo3Decimals(effCredit).ToString("0.000", Global.System.Globalization.CultureInfo.InvariantCulture))
                                Case "Balance" : totVals.Add(AccountStatementReport.TruncateTo3Decimals(effEnding).ToString("0.000", Global.System.Globalization.CultureInfo.InvariantCulture))
                                Case Else : totVals.Add(If(idx = labelColIdx, "الإجمالي", ""))
                            End Select
                        Next
                        sw.WriteLine(String.Join(",", totVals))
                    End If

                    AppendSignaturesToCsv(sw, company)
                End Using

                ' Open the file after saving if it exists
                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                Else
                    Errors.SnapMessageService.ShowWarning("عذراً، تعذر العثور على الملف بعد الحفظ.", Errors.SystemMessages.Common.DefaultWarningTitle, "ReportExporter")
                End If

            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير ملف CSV", "ReportExporter.ExportToCsv")
            End Try
        End Sub

        Private Shared Function FormatStatementBalancePdf(amt As Decimal) As String
            Dim truncated = AccountStatementReport.TruncateTo3Decimals(amt)
            If truncated < 0D Then
                Return "(" & AccountStatementReport.FormatExact3Decimals(Math.Abs(truncated)) & ")"
            End If
            Return AccountStatementReport.FormatExact3Decimals(truncated)
        End Function

        ' ===================================================
        ' Export to PDF using PdfSharp
        ' ===================================================
        Public Shared Sub ExportToPdf(report As AccountStatementReport,
                                      accountName As String,
                                      startDate As Date,
                                      endDate As Date,
                                      Optional visibleColumns As ICollection(Of String) = Nothing,
                                      Optional overrideTransactions As IEnumerable(Of AccountStatementItem) = Nothing,
                                      Optional overrideTotalDebit As Decimal? = Nothing,
                                      Optional overrideTotalCredit As Decimal? = Nothing,
                                      Optional overrideEndingBalance As Decimal? = Nothing)
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير إلى PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"

                ' Sanitize PDF filename
                Dim safeName = accountName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "كشف_حساب_" & safeName & "_" & startDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()
                Dim doc = BuildAccountStatementPdfDocument(report, accountName, startDate, endDate, company, visibleColumns, overrideTransactions, overrideTotalDebit, overrideTotalCredit, overrideEndingBalance)

                doc.Save(dlg.FileName)

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                Else
                    Errors.SnapMessageService.ShowWarning("عذراً، تعذر العثور على الملف بعد الحفظ.", Errors.SystemMessages.Common.DefaultWarningTitle, "ReportExporter")
                End If

            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير ملف PDF", "ReportExporter.ExportToPdf")
            End Try
        End Sub

        Public Shared Function BuildAccountStatementPdfDocument(report As AccountStatementReport,
                                                                accountName As String,
                                                                startDate As Date,
                                                                endDate As Date,
                                                                Optional company As CompanyInfo = Nothing,
                                                                Optional visibleColumns As ICollection(Of String) = Nothing,
                                                                Optional overrideTransactions As IEnumerable(Of AccountStatementItem) = Nothing,
                                                                Optional overrideTotalDebit As Decimal? = Nothing,
                                                                Optional overrideTotalCredit As Decimal? = Nothing,
                                                                Optional overrideEndingBalance As Decimal? = Nothing) As PdfDocument
            Dim doc As New PdfDocument()
            doc.Info.Title = "كشف حساب - " & accountName
            doc.Info.Author = "Vegtablity ERP"

            Dim visSet As HashSet(Of String) = Nothing
            If visibleColumns IsNot Nothing AndAlso visibleColumns.Count > 0 Then
                visSet = New HashSet(Of String)(visibleColumns, StringComparer.OrdinalIgnoreCase)
            End If
            Dim isVis = Function(key As String) visSet Is Nothing OrElse visSet.Contains(key)

            Dim txList = If(overrideTransactions IsNot Nothing, overrideTransactions.ToList(), If(report?.Transactions, New List(Of AccountStatementItem)()))
            Dim effDebit = If(overrideTotalDebit.HasValue, overrideTotalDebit.Value, report.TotalDebit)
            Dim effCredit = If(overrideTotalCredit.HasValue, overrideTotalCredit.Value, report.TotalCredit)
            Dim effEnding = If(overrideEndingBalance.HasValue, overrideEndingBalance.Value, report.EndingBalance)

            ' خطوط Cairo بأحجام واضحة ومتناسقة مع الصفحة الرأسية (Portrait A4)
            Dim fontHeaderTitle = CreateCairoPdfFont(16, XFontStyle.Bold)
            Dim fontHeaderReg = CreateCairoPdfFont(10, XFontStyle.Regular)
            Dim fontHeaderSmall = CreateCairoPdfFont(9, XFontStyle.Regular)

            Dim fontTitle = CreateCairoPdfFont(14.5, XFontStyle.Bold)
            Dim fontBold = CreateCairoPdfFont(11, XFontStyle.Bold)
            Dim fontReg = CreateCairoPdfFont(10, XFontStyle.Regular)
            Dim fontTableHeader = CreateCairoPdfFont(10, XFontStyle.Bold)
            Dim fontTableRow = CreateCairoPdfFont(9.5, XFontStyle.Regular)
            Dim fontBalanceBold = CreateCairoPdfFont(9.5, XFontStyle.Bold)
            Dim fontTotal = CreateCairoPdfFont(10, XFontStyle.Bold)

            Dim margin = 24.0
            Dim bottomReserve = 46.0
            Dim pageCount = 0
            Dim pageContexts As New List(Of (Page As PdfPage, Gfx As XGraphics))()

            Dim createStatementPage = Function() As (Page As PdfPage, Gfx As XGraphics, StartY As Double)
                                          Dim p = doc.AddPage()
                                          p.Size = PdfSharp.PageSize.A4
                                          p.Orientation = PdfSharp.PageOrientation.Portrait
                                          Dim g = XGraphics.FromPdfPage(p)
                                          pageContexts.Add((p, g))
                                          Dim currentY = margin
                                          Dim pWidth = p.Width.Point - margin * 2
                                          pageCount += 1

                                          DrawReportHeader(g, company, p, currentY, margin, pWidth, pageCount, fontHeaderTitle, fontHeaderReg, fontHeaderSmall)
                                          Return (p, g, currentY + 4.0)
                                      End Function

            ' Initial Page
            Dim firstPageInfo = createStatementPage()
            Dim page = firstPageInfo.Page
            Dim gfx = firstPageInfo.Gfx
            Dim pageWidth = page.Width.Point - margin * 2
            Dim y = firstPageInfo.StartY

            ' Title & Opening Balance
            gfx.DrawString(ArabicTextHelper.Fix("Account Statement: " & accountName), fontTitle,
                           XBrushes.Black, New XRect(margin, y, pageWidth, 22), XStringFormats.TopLeft)
            y += 22
            gfx.DrawString(ArabicTextHelper.Fix("Opening Balance: " & FormatStatementBalancePdf(report.OpeningBalance)),
                           fontBold, XBrushes.Black, margin, y)
            y += 20

            ' Report Date Range centered directly above the table in Black
            Dim periodLine = $"من تاريخ: {startDate:yyyy/MM/dd}   إلى تاريخ: {endDate:yyyy/MM/dd}"
            gfx.DrawString(ArabicTextHelper.Fix(periodLine),
                           fontBold, XBrushes.Black, New XRect(margin, y, pageWidth, 18), XStringFormats.TopCenter)
            y += 21

            ' Measure dynamic auto-fit widths for numeric/code columns so numbers never clip while staying inside A4 Portrait
            Dim maxNoW As Double = gfx.MeasureString(ArabicTextHelper.Fix("No."), fontTableHeader).Width
            Dim maxDebitW As Double = Math.Max(gfx.MeasureString(ArabicTextHelper.Fix("Debit"), fontTableHeader).Width,
                                               gfx.MeasureString(AccountStatementReport.FormatExact3Decimals(effDebit), fontTotal).Width)
            Dim maxCreditW As Double = Math.Max(gfx.MeasureString(ArabicTextHelper.Fix("Credit"), fontTableHeader).Width,
                                                gfx.MeasureString(AccountStatementReport.FormatExact3Decimals(effCredit), fontTotal).Width)
            Dim maxBalW As Double = Math.Max(gfx.MeasureString(ArabicTextHelper.Fix("Balance"), fontTableHeader).Width,
                                             gfx.MeasureString(FormatStatementBalancePdf(effEnding), fontTotal).Width)
            For Each item In txList
                Dim noW = gfx.MeasureString(item.EntryNo.ToString(), fontTableRow).Width
                If noW > maxNoW Then maxNoW = noW
                Dim debW = gfx.MeasureString(item.DebitAmountText, fontTableRow).Width
                If debW > maxDebitW Then maxDebitW = debW
                Dim crdW = gfx.MeasureString(item.CreditAmountText, fontTableRow).Width
                If crdW > maxCreditW Then maxCreditW = crdW
                Dim balW = gfx.MeasureString(FormatStatementBalancePdf(item.Balance), fontBalanceBold).Width
                If balW > maxBalW Then maxBalW = balW
            Next

            Dim noColWidth As Double = Math.Ceiling(Math.Min(64.0, Math.Max(42.0, maxNoW + 10.0)))
            Dim debitColWidth As Double = Math.Ceiling(Math.Max(68.0, maxDebitW + 10.0))
            Dim creditColWidth As Double = Math.Ceiling(Math.Max(68.0, maxCreditW + 10.0))
            Dim balColWidth As Double = Math.Ceiling(Math.Max(82.0, maxBalW + 10.0))

            Dim activeDefs = New(Key As String, Title As String, BaseW As Double)() {
                ("EntryNo", "No.", noColWidth),
                ("EntryDate", "Date", 68.0),
                ("ReferenceType", "Ref. Type", 72.0),
                ("Description", "Description", 0.0),
                ("Debit", "Debit", debitColWidth),
                ("Credit", "Credit", creditColWidth),
                ("Balance", "Balance", balColWidth)
            }.Where(Function(c) isVis(c.Key)).ToList()

            Dim hasDescCol As Boolean = activeDefs.Any(Function(c) c.Key = "Description")
            Dim nonDescW As Double = activeDefs.Where(Function(c) c.Key <> "Description").Sum(Function(c) c.BaseW)
            Dim activeWidths As New List(Of Double)()
            If hasDescCol Then
                ' تقليص عرض عمود البيان لتوافق العرض الرأسي مع الإبقاء على حد أدنى مريح والتفاف النص
                Dim minDescW As Double = 115.0
                Dim availForNonDesc As Double = pageWidth - minDescW
                Dim nonDescScale As Double = If(nonDescW > availForNonDesc AndAlso nonDescW > 0, availForNonDesc / nonDescW, 1.0)
                Dim scaledNonDescTotal As Double = nonDescW * nonDescScale
                Dim descW As Double = Math.Max(minDescW, pageWidth - scaledNonDescTotal)
                For Each c In activeDefs
                    activeWidths.Add(If(c.Key = "Description", descW, c.BaseW * nonDescScale))
                Next
            Else
                Dim scaleFactor As Double = If(nonDescW > 0, pageWidth / nonDescW, 1.0)
                For Each c In activeDefs
                    activeWidths.Add(c.BaseW * scaleFactor)
                Next
            End If

            Dim headerHeight As Double = 23.0
            Dim headerBrush As New XSolidBrush(XColor.FromArgb(30, 58, 95))
            Dim headerDividerPen As New XPen(XColor.FromArgb(51, 88, 128), 0.75)
            Dim headerAccentPen As New XPen(XColor.FromArgb(14, 165, 233), 1.75)

            Dim drawAccHeader = Sub()
                                    Dim hx As Double = margin
                                    gfx.DrawRectangle(headerBrush, margin, y, pageWidth, headerHeight)
                                    For hi = 0 To activeDefs.Count - 1
                                        If hi > 0 Then
                                            gfx.DrawLine(headerDividerPen, hx, y + 3, hx, y + headerHeight - 3)
                                        End If
                                        gfx.DrawString(ArabicTextHelper.Fix(activeDefs(hi).Title), fontTableHeader, XBrushes.White, New XRect(hx + 4, y, activeWidths(hi) - 8, headerHeight), XStringFormats.CenterLeft)
                                        hx += activeWidths(hi)
                                    Next
                                    gfx.DrawLine(headerAccentPen, margin, y + headerHeight, margin + pageWidth, y + headerHeight)
                                    y += headerHeight
                                End Sub
            drawAccHeader()

            ' Table rows (~20% tighter vertical height for Portrait density while keeping wrapped Description crisp)
            Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 250, 252))
            Dim debitBrush As New XSolidBrush(XColor.FromArgb(192, 57, 43))
            Dim creditBrush As New XSolidBrush(XColor.FromArgb(39, 174, 96))
            Dim balanceBrush As New XSolidBrush(XColor.FromArgb(30, 58, 95))
            Dim negBalanceBrush As New XSolidBrush(XColor.FromArgb(220, 38, 38))
            Dim descLineHeight As Double = 13.2
            Dim minRowHeight As Double = 22.0
            Dim rowIndex = 0
            Dim x As Double
            Dim descIdx As Integer = activeDefs.FindIndex(Function(c) c.Key = "Description")

            Dim sigReserveStmt As Double = GetSignatureReserveHeight(company)
            Dim hasTotalsRow As Boolean = (isVis("Debit") OrElse isVis("Credit") OrElse isVis("Balance"))
            Dim stmtTotalsReserve As Double = If(hasTotalsRow, 29.0, 0.0)

            For Each item In txList
                Dim rawDesc = If(item.Description, "").Trim()
                Dim descLines As List(Of String) = Nothing
                Dim rowHeight As Double = minRowHeight
                If descIdx >= 0 Then
                    descLines = WrapTextLinesForPdf(gfx, rawDesc, fontTableRow, activeWidths(descIdx) - 8)
                    rowHeight = Math.Max(minRowHeight, (descLines.Count * descLineHeight) + 6.0)
                End If

                Dim tailReserve As Double = If(txList.Count >= 2 AndAlso rowIndex = txList.Count - 1, stmtTotalsReserve + sigReserveStmt, 0.0)
                If y + rowHeight + tailReserve > page.Height.Point - margin - bottomReserve Then
                    Dim nextInfo = createStatementPage()
                    page = nextInfo.Page
                    gfx = nextInfo.Gfx
                    y = nextInfo.StartY
                    drawAccHeader()
                End If

                If rowIndex Mod 2 = 0 Then
                    gfx.DrawRectangle(altBrush, margin, y, pageWidth, rowHeight)
                End If

                x = margin
                Dim balFormatted As String = FormatStatementBalancePdf(item.Balance)

                For i = 0 To activeDefs.Count - 1
                    Dim colKey = activeDefs(i).Key
                    Dim cw = activeWidths(i)
                    Dim brush As XBrush = If(colKey = "Debit", debitBrush,
                                             If(colKey = "Credit", creditBrush,
                                             If(colKey = "Balance", If(item.Balance < 0D, negBalanceBrush, balanceBrush), XBrushes.Black)))
                    Dim textFont = If(colKey = "Balance", fontBalanceBold, fontTableRow)

                    If colKey = "Description" Then
                        Dim isArabicDesc As Boolean = Global.System.Text.RegularExpressions.Regex.IsMatch(rawDesc, "[\u0600-\u06FF]")
                        Dim descFormat = If(isArabicDesc, XStringFormats.TopRight, XStringFormats.TopLeft)
                        Dim descBlockTop As Double = y + Math.Max(3.0, (rowHeight - (descLines.Count * descLineHeight)) / 2.0)
                        For lineIdx = 0 To descLines.Count - 1
                            Dim lineRect As New XRect(x + 4, descBlockTop + (lineIdx * descLineHeight), cw - 8, descLineHeight)
                            gfx.DrawString(ArabicTextHelper.Fix(descLines(lineIdx)), fontTableRow, XBrushes.Black, lineRect, descFormat)
                        Next
                    Else
                        Dim cellVal As String = ""
                        Select Case colKey
                            Case "EntryNo" : cellVal = item.EntryNo.ToString()
                            Case "EntryDate" : cellVal = item.EntryDate.ToString("yyyy/MM/dd")
                            Case "ReferenceType" : cellVal = If(item.ReferenceType, "")
                            Case "Debit" : cellVal = item.DebitAmountText
                            Case "Credit" : cellVal = item.CreditAmountText
                            Case "Balance" : cellVal = balFormatted
                        End Select
                        gfx.DrawString(ArabicTextHelper.Fix(cellVal), textFont, brush, New XRect(x + 4, y, cw - 8, rowHeight), XStringFormats.CenterLeft)
                    End If

                    If i > 0 Then
                        gfx.DrawLine(XPens.Gainsboro, x, y, x, y + rowHeight)
                    End If
                    x += cw
                Next

                gfx.DrawRectangle(XPens.LightGray, margin, y, pageWidth, rowHeight)
                y += rowHeight
                rowIndex += 1
            Next

            ' Totals row (only if at least one numeric total column is visible)
            If isVis("Debit") OrElse isVis("Credit") OrElse isVis("Balance") Then
                y += 5
                Dim totalHeight As Double = 24.0
                If y + totalHeight > page.Height.Point - margin - bottomReserve Then
                    Dim nextInfo = createStatementPage()
                    page = nextInfo.Page
                    gfx = nextInfo.Gfx
                    y = nextInfo.StartY
                    drawAccHeader()
                End If

                Dim totalBgBrush As New XSolidBrush(XColor.FromArgb(241, 245, 249))
                Dim totalBorderPen As New XPen(XColor.FromArgb(30, 58, 95), 1.5)
                Dim totalDividerPen As New XPen(XColor.FromArgb(203, 213, 225), 0.75)
                gfx.DrawRectangle(totalBgBrush, margin, y, pageWidth, totalHeight)
                gfx.DrawLine(totalBorderPen, margin, y, margin + pageWidth, y)
                gfx.DrawLine(totalBorderPen, margin, y + totalHeight, margin + pageWidth, y + totalHeight)

                Dim labelColIdx As Integer = -1
                For i = 0 To activeDefs.Count - 1
                    Dim k = activeDefs(i).Key
                    If k <> "Debit" AndAlso k <> "Credit" AndAlso k <> "Balance" Then labelColIdx = i
                Next

                x = margin
                Dim endingBalFormatted As String = FormatStatementBalancePdf(effEnding)
                Dim effDebitText = AccountStatementReport.FormatExact3Decimals(effDebit)
                Dim effCreditText = AccountStatementReport.FormatExact3Decimals(effCredit)

                For i = 0 To activeDefs.Count - 1
                    Dim colKey = activeDefs(i).Key
                    Dim cw = activeWidths(i)
                    If i > 0 Then
                        gfx.DrawLine(totalDividerPen, x, y + 3, x, y + totalHeight - 3)
                    End If
                    Dim totBrush As XBrush = If(colKey = "Debit", debitBrush,
                                             If(colKey = "Credit", creditBrush,
                                             If(colKey = "Balance", If(effEnding < 0D, negBalanceBrush, balanceBrush), balanceBrush)))
                    Dim fmt As XStringFormat = If(i = labelColIdx, XStringFormats.CenterRight, XStringFormats.CenterLeft)
                    Dim totVal As String = ""
                    Select Case colKey
                        Case "Debit" : totVal = effDebitText
                        Case "Credit" : totVal = effCreditText
                        Case "Balance" : totVal = endingBalFormatted
                        Case Else : totVal = If(i = labelColIdx, "الإجمالي", "")
                    End Select
                    gfx.DrawString(ArabicTextHelper.Fix(totVal), fontTotal, totBrush, New XRect(x + 4, y, cw - 8, totalHeight), fmt)
                    x += cw
                Next
                y += totalHeight
            End If

            ' Dynamic Report Signatures inside pageContexts tracking so page numbers stay exact
            DrawReportSignaturesPdf(doc, gfx, page, y, margin, pageWidth, company,
                Function() As XGraphics
                    Dim np = createStatementPage()
                    y = np.StartY
                    Return np.Gfx
                End Function,
                bottomReserve:=bottomReserve)

            ' Footer with full page numbering (صفحة X من Y) & print timestamp on every page
            Dim fontFooter = CreateCairoPdfFont(9.5, XFontStyle.Bold)
            Dim footerSepPen As New XPen(XColor.FromArgb(203, 213, 225), 0.8)
            Dim footerBrush As New XSolidBrush(XColor.FromArgb(71, 85, 105))
            Dim totalPages As Integer = pageContexts.Count
            Dim printTimeText As String = $"تاريخ الطباعة: {DateTime.Now:yyyy/MM/dd HH:mm}"

            For pIdx As Integer = 0 To totalPages - 1
                Dim pCtx = pageContexts(pIdx)
                Dim pgWidth As Double = pCtx.Page.Width.Point - margin * 2
                Dim footerLineY As Double = pCtx.Page.Height.Point - margin - 26.0
                pCtx.Gfx.DrawLine(footerSepPen, margin, footerLineY, margin + pgWidth, footerLineY)

                Dim pageNumberText As String = $"صفحة {pIdx + 1} من {totalPages}"
                pCtx.Gfx.DrawString(ArabicTextHelper.Fix(pageNumberText), fontFooter, footerBrush,
                                    New XRect(margin, footerLineY + 5.0, pgWidth, 18.0), XStringFormats.TopRight)
                pCtx.Gfx.DrawString(ArabicTextHelper.Fix(printTimeText), fontFooter, footerBrush,
                                    New XRect(margin, footerLineY + 5.0, pgWidth, 18.0), XStringFormats.TopLeft)
                pCtx.Gfx.Dispose()
            Next

            Return doc
        End Function

        ' ===================================================
        ' Export Single Journal to PDF
        ' ===================================================
        Public Shared Sub ExportJournalToPdf(journal As JournalHeader)
            Try
                If journal Is Nothing Then Return

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير القيد إلى PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                dlg.FileName = "قيد_رقم_" & journal.JournalNo & "_" & DateTime.Now.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                doc.Info.Title = "قيد يومية رقم - " & journal.JournalNo

                Dim fontBold = CreateCairoPdfFont(11, XFontStyle.Bold)
                Dim fontReg = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim fontLarge = CreateCairoPdfFont(16, XFontStyle.Bold)

                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim margin = 40.0
                Dim width = page.Width.Point - margin * 2
                Dim currentY = margin

                DrawReportHeader(gfx, company, page, currentY, margin, width, 1)

                Dim y = currentY

                ' --- Journal Title ---
                gfx.DrawLine(XPens.DarkGray, margin, y, margin + width, y)
                y += 10
                gfx.DrawString(ArabicTextHelper.Fix("سند قيد يومية رقم: " & journal.JournalNo), fontBold, XBrushes.Black,
                               New XRect(margin, y, width, 20), XStringFormats.TopCenter)
                y += 25

                ' --- Journal Info ---
                gfx.DrawString(ArabicTextHelper.Fix("التاريخ: " & journal.JDate.ToString("yyyy/MM/dd")), fontReg, XBrushes.Black, margin, y)
                y += 15
                gfx.DrawString(ArabicTextHelper.Fix("الوصف: " & journal.Description), fontReg, XBrushes.Black, margin, y)
                y += 25

                ' --- Table Header ---
                Dim cols() As Double = {150, 150, 70, 70}
                Dim headers() As String = {"الحساب", "ملاحظات", "مدين", "دائن"}
                Dim x = margin
                gfx.DrawRectangle(XBrushes.LightGray, margin, y, width, 20)

                ' Sum of columns is 440, but A4 Portrait is ~515 width at 40 margin. Let's adjust.
                cols(0) = width * 0.35 ' Account
                cols(1) = width * 0.35 ' Notes
                cols(2) = width * 0.15 ' Debit
                cols(3) = width * 0.15 ' Credit

                For i = 0 To headers.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(headers(i)), fontBold, XBrushes.Black, New XRect(x + 2, y + 2, cols(i) - 4, 16), XStringFormats.TopLeft)
                    x += cols(i)
                Next
                y += 20

                ' --- Table Rows ---
                For Each d In journal.Details
                    x = margin
                    gfx.DrawString(ArabicTextHelper.Fix(d.AccountName), fontReg, XBrushes.Black, New XRect(x + 2, y + 2, cols(0) - 4, 16), XStringFormats.TopLeft)
                    x += cols(0)
                    gfx.DrawString(ArabicTextHelper.Fix(d.Notes), fontReg, XBrushes.Black, New XRect(x + 2, y + 2, cols(1) - 4, 16), XStringFormats.TopLeft)
                    x += cols(1)
                    gfx.DrawString(d.Debit.ToString("N3"), fontReg, XBrushes.Black, New XRect(x + 2, y + 2, cols(2) - 4, 16), XStringFormats.TopRight)
                    x += cols(2)
                    gfx.DrawString(d.Credit.ToString("N3"), fontReg, XBrushes.Black, New XRect(x + 2, y + 2, cols(3) - 4, 16), XStringFormats.TopRight)

                    y += 18
                    gfx.DrawLine(XPens.LightGray, margin, y, margin + width, y)

                    ' Simple page overflow check
                    If y > page.Height.Point - margin - 100 Then
                        page = doc.AddPage()
                        gfx = XGraphics.FromPdfPage(page)
                        y = margin
                    End If
                Next

                ' --- Totals ---
                y += 10
                gfx.DrawRectangle(XBrushes.GhostWhite, margin, y, width, 20)
                gfx.DrawString(ArabicTextHelper.Fix("الإجمالي:"), fontBold, XBrushes.Black, margin + 10, y + 4)

                Dim totalDebit = journal.Details.Sum(Function(d) d.Debit)
                Dim totalCredit = journal.Details.Sum(Function(d) d.Credit)

                gfx.DrawString(totalDebit.ToString("N3"), fontBold, XBrushes.DarkRed, New XRect(margin + width - cols(3) - cols(2), y + 4, cols(2) - 4, 16), XStringFormats.TopRight)
                gfx.DrawString(totalCredit.ToString("N3"), fontBold, XBrushes.DarkGreen, New XRect(margin + width - cols(3), y + 4, cols(3) - 4, 16), XStringFormats.TopRight)

                ' --- Signatures ---
                y += 60
                gfx.DrawString(ArabicTextHelper.Fix("المحاسب: ....................."), fontReg, XBrushes.Black, margin, y)
                gfx.DrawString(ArabicTextHelper.Fix("المدير: ....................."), fontReg, XBrushes.Black, margin + width - 150, y)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء طباعة القيد: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Trial Balance to CSV
        ' ===================================================
        Public Shared Sub ExportTrialBalanceToCsv(report As TrialBalanceReport, startDate As Date, endDate As Date, isDetailed As Boolean)
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير ميزان المراجعة إلى CSV"
                dlg.Filter = "CSV Files (*.csv)|*.csv"
                dlg.FileName = "ميزان_المراجعة_" & startDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                    sw.WriteLine("ميزان المراجعة")
                    sw.WriteLine("الفترة: " & startDate.ToString("yyyy/MM/dd") & " - " & endDate.ToString("yyyy/MM/dd"))
                    sw.WriteLine()

                    ' --- Table Headers ---
                    Dim headers As New List(Of String) From {"كود الحساب", "اسم الحساب", "رصيد أول"}
                    If isDetailed Then
                        headers.Add("مدين الحركة")
                        headers.Add("دائن الحركة")
                    End If
                    headers.Add("رصيد آخر")

                    sw.WriteLine(String.Join(",", headers))

                    ' --- Data Rows ---
                    For Each i In report.Items
                        Dim row As New List(Of String) From {
                            i.AccountCode,
                            """" & i.AccountName & """",
                            i.OpeningBalance.ToString("F3")
                        }
                        If isDetailed Then
                            row.Add(i.PeriodDebit.ToString("F3"))
                            row.Add(i.PeriodCredit.ToString("F3"))
                        End If
                        row.Add(i.EndingBalance.ToString("F3"))

                        sw.WriteLine(String.Join(",", row))
                    Next

                    ' --- Summary ---
                    sw.WriteLine()
                    Dim totals As New List(Of String) From {"", "الإجمالي", report.TotalOpeningBalance.ToString("F3")}
                    If isDetailed Then
                        totals.Add(report.TotalPeriodDebit.ToString("F3"))
                        totals.Add(report.TotalPeriodCredit.ToString("F3"))
                    End If
                    totals.Add(report.TotalEndingBalance.ToString("F3"))
                    sw.WriteLine(String.Join(",", totals))
                    AppendSignaturesToCsv(sw)
                End Using

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("Error: " & ex.Message)
            End Try
        End Sub

        ' ===================================================
        ' Export Trial Balance to PDF (Landscape)
        ' ===================================================
        Public Shared Sub ExportTrialBalanceToPdf(report As TrialBalanceReport, startDate As Date, endDate As Date, isDetailed As Boolean)
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير ميزان المراجعة إلى PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                dlg.FileName = "ميزان_المراجعة_" & startDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                page.Orientation = PdfSharp.PageOrientation.Landscape
                Dim gfx = XGraphics.FromPdfPage(page)

                Dim fontBold = CreateCairoPdfFont(11, XFontStyle.Bold)
                Dim fontReg = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim _fontTitle = CreateCairoPdfFont(16, XFontStyle.Bold)

                Dim margin = 30.0
                Dim width = page.Width.Point - margin * 2
                Dim currentY = margin
                Dim pageCount = 1

                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                DrawReportHeader(gfx, company, page, currentY, margin, width, pageCount)

                Dim y = currentY

                ' --- Title ---
                gfx.DrawString(ArabicTextHelper.Fix("ميزان المراجعة"), _fontTitle, XBrushes.Black, New XRect(margin, y, width, 25), XStringFormats.TopCenter)
                y += 30
                gfx.DrawString(ArabicTextHelper.Fix("الفترة: " & startDate.ToString("yyyy/MM/dd") & " - " & endDate.ToString("yyyy/MM/dd")), fontReg, XBrushes.Black, margin, y)
                y += 20

                ' --- Table Header ---
                Dim cols As New List(Of Double) From {width * 0.12, width * 0.35, width * 0.15} ' Code, Name, Opening
                If isDetailed Then
                    cols.Add(width * 0.12) ' Period Dr
                    cols.Add(width * 0.12) ' Period Cr
                End If
                cols.Add(width * 0.14) ' Ending

                Dim headers As New List(Of String) From {"كود الحساب", "اسم الحساب", "رصيد أول"}
                If isDetailed Then
                    headers.Add("مدين الحركة")
                    headers.Add("دائن الحركة")
                End If
                headers.Add("رصيد آخر")

                Dim x = margin
                gfx.DrawRectangle(XBrushes.LightGray, margin, y, width, 26)
                For idx = 0 To headers.Count - 1
                    gfx.DrawString(ArabicTextHelper.Fix(headers(idx)), fontBold, XBrushes.Black, New XRect(x + 5, y, cols(idx) - 10, 26), XStringFormats.CenterLeft)
                    x += cols(idx)
                Next
                y += 26

                ' --- Table Body ---
                Dim tbItems = If(report?.Items, New List(Of TrialBalanceItem)())
                Dim sigReserveTb As Double = GetSignatureReserveHeight(company)
                For tbIdx As Integer = 0 To tbItems.Count - 1
                    Dim item = tbItems(tbIdx)
                    Dim tailTbRes As Double = If(tbItems.Count >= 2 AndAlso tbIdx = tbItems.Count - 1, 32.0 + sigReserveTb, 0.0)
                    If y + 24.0 + tailTbRes > page.Height.Point - margin - 24.0 Then
                        page = doc.AddPage()
                        page.Orientation = PdfSharp.PageOrientation.Landscape
                        gfx = XGraphics.FromPdfPage(page)
                        currentY = margin
                        pageCount += 1
                        DrawReportHeader(gfx, company, page, currentY, margin, width, pageCount)
                        y = currentY
                    End If

                    x = margin
                    gfx.DrawString(item.AccountCode, fontReg, XBrushes.Black, New XRect(x + 5, y, cols(0) - 10, 24), XStringFormats.CenterLeft)
                    x += cols(0)
                    gfx.DrawString(ArabicTextHelper.Fix(item.AccountName), fontReg, XBrushes.Black, New XRect(x + 5, y, cols(1) - 10, 24), XStringFormats.CenterLeft)
                    x += cols(1)
                    gfx.DrawString(FormatAmount(item.OpeningBalance), fontReg, XBrushes.Black, New XRect(x + 5, y, cols(2) - 10, 24), XStringFormats.CenterRight)
                    x += cols(2)

                    Dim curPos = 3
                    If isDetailed Then
                        gfx.DrawString(FormatAmount(item.PeriodDebit), fontReg, XBrushes.Black, New XRect(x + 5, y, cols(curPos) - 10, 24), XStringFormats.CenterRight)
                        x += cols(curPos)
                        curPos += 1
                        gfx.DrawString(FormatAmount(item.PeriodCredit), fontReg, XBrushes.Black, New XRect(x + 5, y, cols(curPos) - 10, 24), XStringFormats.CenterRight)
                        x += cols(curPos)
                        curPos += 1
                    End If

                    gfx.DrawString(FormatAmount(item.EndingBalance), fontBold, XBrushes.DarkBlue, New XRect(x + 5, y, cols(headers.Count - 1) - 10, 24), XStringFormats.CenterRight)

                    y += 24
                    gfx.DrawLine(XPens.LightGray, margin, y, margin + width, y)
                Next

                ' --- Summary ---
                y += 10
                gfx.DrawRectangle(XBrushes.GhostWhite, margin, y, width, 22)
                x = margin + cols(0) + cols(1)
                gfx.DrawString(FormatAmount(report.TotalOpeningBalance), fontBold, XBrushes.Black, New XRect(x + 5, y + 4, cols(2) - 10, 16), XStringFormats.TopRight)
                x += cols(2)

                If isDetailed Then
                    gfx.DrawString(FormatAmount(report.TotalPeriodDebit), fontBold, XBrushes.Black, New XRect(x + 5, y + 4, cols(3) - 10, 16), XStringFormats.TopRight)
                    x += cols(3)
                    gfx.DrawString(FormatAmount(report.TotalPeriodCredit), fontBold, XBrushes.Black, New XRect(x + 5, y + 4, cols(4) - 10, 16), XStringFormats.TopRight)
                    x += cols(4)
                End If
                gfx.DrawString(FormatAmount(report.TotalEndingBalance), fontBold, XBrushes.DarkGreen, New XRect(x + 5, y + 4, cols(headers.Count - 1) - 10, 16), XStringFormats.TopRight)
                y += 26

                DrawReportSignaturesPdf(doc, gfx, page, y, margin, width, company,
                    Function() As XGraphics
                        Dim np = doc.AddPage()
                        np.Size = PdfSharp.PageSize.A4
                        np.Orientation = PageOrientation.Landscape
                        Dim ng = XGraphics.FromPdfPage(np)
                        pageCount += 1
                        Dim curY As Double = margin
                        DrawReportHeader(ng, company, np, curY, margin, width, pageCount)
                        Return ng
                    End Function)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("Error: " & ex.Message)
            End Try
        End Sub

        ' ===================================================
        ' Export Single Payment Voucher (طباعة سند صرف)
        ' ===================================================
        Public Shared Sub ExportPaymentVoucherToPdf(voucher As Voucher)
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "حفظ سند الصرف كـ PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                dlg.FileName = "سند_صرف_" & voucher.VoucherNo & "_" & DateTime.Now.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A5
                page.Orientation = PdfSharp.PageOrientation.Landscape
                Dim gfx = XGraphics.FromPdfPage(page)

                Dim margin = 20.0
                Dim width = page.Width.Point - margin * 2
                Dim currentY = margin

                ' 1. Header & Branding
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()
                DrawReportHeader(gfx, company, page, currentY, margin, width, 1)

                Dim labelFont = CreateCairoPdfFont(10, XFontStyle.Bold)
                Dim valueFont = CreateCairoPdfFont(11, XFontStyle.Regular)

                ' 2. Voucher Title & Status
                currentY += 10
                Dim title = "سند صرف"
                gfx.DrawString(ArabicTextHelper.Fix(title), _fontTitle, XBrushes.DarkRed, New XRect(margin, currentY, width, 30), XStringFormats.TopCenter)

                ' Status Badge
                Dim statusText = If(voucher.IsPosted, "(Posted)", "(Draft)")
                Dim statusBrush = If(voucher.IsPosted, XBrushes.DarkGreen, XBrushes.Gray)
                gfx.DrawString(ArabicTextHelper.Fix(statusText), labelFont, statusBrush, New XRect(margin + 5, currentY, 150, 20), XStringFormats.TopLeft)

                currentY += 45

                ' 3. Voucher Info Grid

                ' Row 1: No and Date
                gfx.DrawString(ArabicTextHelper.Fix("رقم السند:"), labelFont, XBrushes.Black, New XRect(width - margin - 40, currentY, 50, 20), XStringFormats.TopRight)
                gfx.DrawString(voucher.VoucherNo.ToString(), valueFont, XBrushes.Black, New XRect(width - margin - 150, currentY, 100, 20), XStringFormats.TopRight)

                gfx.DrawString(ArabicTextHelper.Fix("التاريخ:"), labelFont, XBrushes.Black, New XRect(margin, currentY, 50, 20), XStringFormats.TopLeft)
                gfx.DrawString(voucher.VoucherDate.ToString("yyyy/MM/dd"), valueFont, XBrushes.Black, New XRect(margin + 60, currentY, 100, 20), XStringFormats.TopLeft)

                currentY += 30

                ' Row 2: Pay to
                Dim payToLabel = If(Not String.IsNullOrEmpty(voucher.PartnerName), "يصرف للمكرم:", "يصرف لحساب:")
                Dim payToValue = If(Not String.IsNullOrEmpty(voucher.PartnerName), voucher.PartnerName, voucher.AccountName)

                gfx.DrawString(ArabicTextHelper.Fix(payToLabel), labelFont, XBrushes.Black, New XRect(width - margin - 70, currentY, 80, 20), XStringFormats.TopRight)
                gfx.DrawRectangle(XPens.LightGray, margin, currentY - 2, width - 85, 24)
                gfx.DrawString(ArabicTextHelper.Fix(payToValue), valueFont, XBrushes.Black, New XRect(margin + 5, currentY + 2, width - 95, 20), XStringFormats.TopRight)

                currentY += 35

                ' Row 3: Amount
                gfx.DrawString(ArabicTextHelper.Fix("مبلغ وقدره:"), labelFont, XBrushes.Black, New XRect(width - margin - 70, currentY, 80, 20), XStringFormats.TopRight)

                ' Amount Box
                Dim amountRect As New XRect(width - margin - 190, currentY - 5, 110, 30)
                gfx.DrawRectangle(XBrushes.WhiteSmoke, amountRect)
                gfx.DrawRectangle(XPens.Black, amountRect)
                gfx.DrawString(voucher.Amount.ToString("N3"), fontBold, XBrushes.Black, New XRect(width - margin - 185, currentY, 100, 20), XStringFormats.Center)

                ' Amount in Words (Tafqeet) - Centered on the left side
                Dim currSymbol = If(company IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(company.CurrencySymbol), company.CurrencySymbol, "دينار كويتي")
                Dim tafqeet = CurrencyToLetters.Convert(voucher.Amount, currSymbol, "", 3)
                gfx.DrawString(ArabicTextHelper.Fix(tafqeet), fontReg, XBrushes.Black, New XRect(margin, currentY + 12, width - 210, 25), XStringFormats.TopCenter)

                currentY += 50

                ' Row 4: Description
                gfx.DrawString(ArabicTextHelper.Fix("وذلك عن:"), labelFont, XBrushes.Black, New XRect(width - margin - 70, currentY, 80, 20), XStringFormats.TopRight)
                gfx.DrawRectangle(XPens.LightGray, margin, currentY - 2, width - 85, 40)
                gfx.DrawString(ArabicTextHelper.Fix(voucher.Description), fontReg, XBrushes.Black, New XRect(margin + 5, currentY + 2, width - 95, 35), XStringFormats.TopRight)

                currentY += 60

                ' 4. Signatures
                Dim sigY = currentY + 20
                gfx.DrawLine(XPens.Black, margin + 20, sigY, margin + 120, sigY)
                gfx.DrawString(ArabicTextHelper.Fix("المحاسب"), labelFont, XBrushes.Black, New XRect(margin + 20, sigY + 5, 100, 20), XStringFormats.TopCenter)

                gfx.DrawLine(XPens.Black, width - 100 + margin, sigY, width + margin, sigY)
                gfx.DrawString(ArabicTextHelper.Fix("المستلم"), labelFont, XBrushes.Black, New XRect(width - 100 + margin, sigY + 5, 100, 20), XStringFormats.TopCenter)

                ' 5. Save and Close
                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء طباعة السند: " & ex.Message)
            End Try
        End Sub

        ' ===================================================
        ' Export Single Receipt Voucher (طباعة سند قبض)
        ' ===================================================
        Public Shared Sub ExportReceiptVoucherToPdf(voucher As Voucher)
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "حفظ سند القبض كـ PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                dlg.FileName = "سند_قبض_" & voucher.VoucherNo & "_" & DateTime.Now.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A5
                page.Orientation = PdfSharp.PageOrientation.Landscape
                Dim gfx = XGraphics.FromPdfPage(page)

                Dim margin = 20.0
                Dim width = page.Width.Point - margin * 2
                Dim currentY = margin

                ' 1. Header & Branding
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()
                DrawReportHeader(gfx, company, page, currentY, margin, width, 1)

                Dim labelFont = CreateCairoPdfFont(10, XFontStyle.Bold)
                Dim valueFont = CreateCairoPdfFont(11, XFontStyle.Regular)

                ' 2. Voucher Title & Status
                currentY += 10
                Dim title = "سند قبض"
                gfx.DrawString(ArabicTextHelper.Fix(title), _fontTitle, XBrushes.DarkGreen, New XRect(margin, currentY, width, 30), XStringFormats.TopCenter)

                ' Status Badge
                Dim statusText = If(voucher.IsPosted, "(Posted)", "(Draft)")
                Dim statusBrush = If(voucher.IsPosted, XBrushes.DarkGreen, XBrushes.Gray)
                gfx.DrawString(ArabicTextHelper.Fix(statusText), labelFont, statusBrush, New XRect(margin + 5, currentY, 150, 20), XStringFormats.TopLeft)

                currentY += 45

                ' 3. Voucher Info Grid

                ' Row 1: No and Date
                gfx.DrawString(ArabicTextHelper.Fix("رقم السند:"), labelFont, XBrushes.Black, New XRect(width - margin - 40, currentY, 50, 20), XStringFormats.TopRight)
                gfx.DrawString(voucher.VoucherNo.ToString(), valueFont, XBrushes.Black, New XRect(width - margin - 150, currentY, 100, 20), XStringFormats.TopRight)

                gfx.DrawString(ArabicTextHelper.Fix("التاريخ:"), labelFont, XBrushes.Black, New XRect(margin, currentY, 50, 20), XStringFormats.TopLeft)
                gfx.DrawString(voucher.VoucherDate.ToString("yyyy/MM/dd"), valueFont, XBrushes.Black, New XRect(margin + 60, currentY, 100, 20), XStringFormats.TopLeft)

                currentY += 30

                ' Row 2: Received from
                Dim fromLabel = If(Not String.IsNullOrEmpty(voucher.PartnerName), "استلمنا من المكرم:", "استحقاق لحساب:")
                Dim fromValue = If(Not String.IsNullOrEmpty(voucher.PartnerName), voucher.PartnerName, voucher.AccountName)

                gfx.DrawString(ArabicTextHelper.Fix(fromLabel), labelFont, XBrushes.Black, New XRect(width - margin - 100, currentY, 110, 20), XStringFormats.TopRight)
                gfx.DrawRectangle(XPens.LightGray, margin, currentY - 2, width - 115, 24)
                gfx.DrawString(ArabicTextHelper.Fix(fromValue), valueFont, XBrushes.Black, New XRect(margin + 5, currentY + 2, width - 125, 20), XStringFormats.TopRight)

                currentY += 35

                ' Row 3: Amount
                gfx.DrawString(ArabicTextHelper.Fix("مبلغ وقدره:"), labelFont, XBrushes.Black, New XRect(width - margin - 70, currentY, 80, 20), XStringFormats.TopRight)

                ' Amount Box
                Dim amountRect As New XRect(width - margin - 190, currentY - 5, 110, 30)
                gfx.DrawRectangle(XBrushes.WhiteSmoke, amountRect)
                gfx.DrawRectangle(XPens.Black, amountRect)
                gfx.DrawString(voucher.Amount.ToString("N3"), fontBold, XBrushes.Black, New XRect(width - margin - 185, currentY, 100, 20), XStringFormats.Center)

                ' Amount in Words (Tafqeet) - Centered on the left side
                Dim currSymbol = If(company IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(company.CurrencySymbol), company.CurrencySymbol, "دينار كويتي")
                Dim tafqeet = CurrencyToLetters.Convert(voucher.Amount, currSymbol, "", 3)
                gfx.DrawString(ArabicTextHelper.Fix(tafqeet), fontReg, XBrushes.Black, New XRect(margin, currentY + 12, width - 210, 25), XStringFormats.TopCenter)

                currentY += 50

                ' Row 4: Description
                gfx.DrawString(ArabicTextHelper.Fix("وذلك عن:"), labelFont, XBrushes.Black, New XRect(width - margin - 70, currentY, 80, 20), XStringFormats.TopRight)
                gfx.DrawRectangle(XPens.LightGray, margin, currentY - 2, width - 85, 40)
                gfx.DrawString(ArabicTextHelper.Fix(voucher.Description), fontReg, XBrushes.Black, New XRect(margin + 5, currentY + 2, width - 95, 35), XStringFormats.TopRight)

                currentY += 60

                ' 4. Signatures
                Dim sigY = currentY + 20
                gfx.DrawLine(XPens.Black, margin + 20, sigY, margin + 120, sigY)
                gfx.DrawString(ArabicTextHelper.Fix("المحاسب"), labelFont, XBrushes.Black, New XRect(margin + 20, sigY + 5, 100, 20), XStringFormats.TopCenter)

                gfx.DrawLine(XPens.Black, width - 100 + margin, sigY, width + margin, sigY)
                gfx.DrawString(ArabicTextHelper.Fix("أمين الصندوق"), labelFont, XBrushes.Black, New XRect(width - 100 + margin, sigY + 5, 100, 20), XStringFormats.TopCenter)

                ' 5. Save and Close
                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء طباعة السند: " & ex.Message)
            End Try
        End Sub

        ' ===================================================
        ' Financial Reports PDF Export
        ' ===================================================

        Private Shared Function GetProfitLossDescriptor(amount As Decimal, Optional includePeriodSuffix As Boolean = False) As String
            Dim baseText As String
            If amount < 0 Then
                baseText = "صافي الأرباح"
            ElseIf amount > 0 Then
                baseText = "صافي الخسائر"
            Else
                baseText = "النتيجة الصافية (متوازن)"
            End If
            Return If(includePeriodSuffix AndAlso amount <> 0, baseText & " للفترة", baseText)
        End Function

        Private Shared Function GetProfitLossMarginDescriptor(amount As Decimal) As String
            If amount < 0 Then Return "هامش الأرباح: "
            If amount > 0 Then Return "نسبة الخسائر: "
            Return "الهامش الصافي: "
        End Function

        Private Shared Function AddNewReportPdfPage(doc As PdfDocument,
                                                    ByRef gfx As XGraphics,
                                                    ByRef page As PdfPage,
                                                    company As CompanyInfo,
                                                    ByRef currentY As Double,
                                                    margin As Double,
                                                    width As Double,
                                                    Optional orientation As PdfSharp.PageOrientation = PdfSharp.PageOrientation.Portrait) As XGraphics
            page = doc.AddPage()
            page.Size = PdfSharp.PageSize.A4
            page.Orientation = orientation
            gfx = XGraphics.FromPdfPage(page)
            currentY = 20
            DrawReportHeader(gfx, company, page, currentY, margin, width, doc.PageCount)
            Return gfx
        End Function

        Public Shared Sub ExportProfitLossToPdf(report As FinancialReport, startDate As Date, endDate As Date)
            Try
                If report Is Nothing Then Return

                Dim dlg As New SaveFileDialog() With {
                    .Filter = "PDF Files (*.pdf)|*.pdf",
                    .FileName = "Profit_Loss_Report_" & DateTime.Now.ToString("yyyyMMdd_HHmm") & ".pdf"
                }

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()

                ' ============================================================
                ' PAGES 1..N: Financial Statement Table (قائمة الأرباح والخسائر)
                ' ============================================================
                Dim margin As Double = 35
                Dim page1 = doc.AddPage()
                page1.Size = PdfSharp.PageSize.A4
                Dim gfx1 = XGraphics.FromPdfPage(page1)
                Dim width = page1.Width.Point - (2 * margin)
                Dim currentY As Double = 20

                Dim service As New Services.SettingsService()
                Dim company = service.GetCompanyInfo()

                DrawReportHeader(gfx1, company, page1, currentY, margin, width, 1)

                ' Title & Period
                gfx1.DrawString(ArabicTextHelper.Fix(If(report.Title, "قائمة الأرباح والخسائر")), _fontTitle, XBrushes.DarkRed, New XRect(margin, currentY, width, 26), XStringFormats.TopCenter)
                currentY += 28
                gfx1.DrawString(ArabicTextHelper.Fix("الفترة من: " & startDate.ToString("yyyy/MM/dd") & "  إلى: " & endDate.ToString("yyyy/MM/dd")), fontReg, XBrushes.Gray, New XRect(margin, currentY, width, 18), XStringFormats.TopCenter)
                currentY += 26

                ' Revenues
                Dim revItems = report.Items.Where(Function(i) i.AccountType = "Revenue").ToList()
                Dim totalRev As Decimal = revItems.Sum(Function(i) i.Balance)
                DrawFinancialSectionWithPercentage(doc, gfx1, page1, company, "الإيرادات", revItems, totalRev, currentY, margin, width)

                ' Expenses
                currentY += 14
                Dim expItems = report.Items.Where(Function(i) i.AccountType = "Expenses").ToList()
                DrawFinancialSectionWithPercentage(doc, gfx1, page1, company, "المصروفات", expItems, totalRev, currentY, margin, width)

                ' Net Result Block (Ensure enough space on current page)
                currentY += 16
                Dim maxAllowedY As Double = page1.Height.Point - margin - 24.0
                If currentY + 46 > maxAllowedY Then
                    AddNewReportPdfPage(doc, gfx1, page1, company, currentY, margin, width)
                End If

                Dim isProfit As Boolean = (report.TotalBalance < 0)
                Dim isLoss As Boolean = (report.TotalBalance > 0)
                Dim netBgBrush As XBrush = If(isProfit, New XSolidBrush(XColor.FromArgb(209, 250, 229)), If(isLoss, New XSolidBrush(XColor.FromArgb(254, 226, 226)), New XSolidBrush(XColor.FromArgb(241, 245, 249))))
                Dim netBorderPen As XPen = If(isProfit, New XPen(XColor.FromArgb(5, 150, 105), 1.6), If(isLoss, New XPen(XColor.FromArgb(220, 38, 38), 1.6), New XPen(XColor.FromArgb(148, 163, 184), 1.5)))

                gfx1.DrawRoundedRectangle(netBgBrush, margin, currentY, width, 38, 5, 5)
                gfx1.DrawRoundedRectangle(netBorderPen, margin, currentY, width, 38, 5, 5)

                Dim netLabel As String = GetProfitLossDescriptor(report.TotalBalance, includePeriodSuffix:=True) & ":"
                Dim netPercent As Decimal = If(Math.Abs(totalRev) > 0, Math.Round((Math.Abs(report.TotalBalance) / Math.Abs(totalRev)) * 100D, 1), 0)

                Dim amountBrush As XBrush = If(isProfit, New XSolidBrush(XColor.FromArgb(6, 95, 70)), If(isLoss, New XSolidBrush(XColor.FromArgb(153, 27, 27)), XBrushes.DarkSlateGray))
                gfx1.DrawString(ArabicTextHelper.Fix(netLabel), fontLarge, amountBrush, New XRect(margin + 12, currentY + 9, width, 25), XStringFormats.TopLeft)

                Dim netText = FormatAmount(report.TotalBalance) & "  (" & netPercent.ToString("F1") & " %)"
                gfx1.DrawString(ArabicTextHelper.Fix(netText), fontLarge, amountBrush, New XRect(margin, currentY + 9, width - 12, 25), XStringFormats.TopRight)
                currentY += 44

                DrawReportSignaturesPdf(doc, gfx1, page1, currentY, margin, width, company,
                    Function() As XGraphics
                        Dim curY As Double = 20
                        Return AddNewReportPdfPage(doc, gfx1, page1, company, curY, margin, width)
                    End Function)

                ' ============================================================
                ' LAST PAGE: Financial Analysis & Visual Charts (ورقة الرسوم البيانية)
                ' ============================================================
                Dim page2 = doc.AddPage()
                page2.Size = PdfSharp.PageSize.A4
                Dim gfx2 = XGraphics.FromPdfPage(page2)
                DrawProfitLossChartsPage(gfx2, company, page2, revItems, expItems, report.TotalBalance, startDate, endDate, doc.PageCount)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير قائمة الأرباح والخسائر PDF", NameOf(ReportExporter))
            End Try
        End Sub

        Private Shared Sub DrawFinancialSectionWithPercentage(doc As PdfDocument,
                                                              ByRef gfx As XGraphics,
                                                              ByRef page As PdfPage,
                                                              company As CompanyInfo,
                                                              title As String,
                                                              items As List(Of FinancialReportItem),
                                                              baseSalesTotal As Decimal,
                                                              ByRef currentY As Double,
                                                              margin As Double,
                                                              width As Double)
            Dim colCodeW As Double = 75
            Dim colPercentW As Double = 75
            Dim colAmountW As Double = 110
            Dim colNameW As Double = width - (colCodeW + colPercentW + colAmountW)
            Dim isRevenueSection As Boolean = title.Contains("الإيرادات")

            Dim sectionBrush As XBrush = If(isRevenueSection, New XSolidBrush(XColor.FromArgb(220, 252, 231)), New XSolidBrush(XColor.FromArgb(254, 226, 226)))
            Dim sectionTextBrush As XBrush = If(isRevenueSection, New XSolidBrush(XColor.FromArgb(21, 128, 61)), New XSolidBrush(XColor.FromArgb(185, 28, 28)))
            Dim sectionBorderPen As XPen = If(isRevenueSection, New XPen(XColor.FromArgb(22, 163, 74), 0.9), New XPen(XColor.FromArgb(220, 38, 38), 0.9))

            Dim drawTableHeader = Sub(g As XGraphics, yPos As Double)
                                      Dim thBg = New XSolidBrush(XColor.FromArgb(241, 245, 249))
                                      g.DrawRectangle(thBg, margin, yPos, width, 24)
                                      g.DrawRectangle(XPens.LightGray, margin, yPos, width, 24)

                                      g.DrawString(ArabicTextHelper.Fix("الكود"), fontBold, XBrushes.DarkSlateGray, New XRect(margin, yPos, colCodeW, 24), XStringFormats.Center)
                                      g.DrawString(ArabicTextHelper.Fix("اسم الحساب"), fontBold, XBrushes.DarkSlateGray, New XRect(margin + colCodeW + 5, yPos, colNameW - 10, 24), XStringFormats.CenterLeft)
                                      g.DrawString(ArabicTextHelper.Fix("المبلغ"), fontBold, XBrushes.DarkSlateGray, New XRect(margin + colCodeW + colNameW, yPos, colAmountW - 5, 24), XStringFormats.CenterRight)
                                      g.DrawString(ArabicTextHelper.Fix("% من المبيعات"), fontBold, XBrushes.DarkSlateGray, New XRect(margin + width - colPercentW, yPos, colPercentW, 24), XStringFormats.Center)
                                  End Sub

            Dim drawSectionBanner = Sub(g As XGraphics, yPos As Double, bannerTitle As String)
                                        g.DrawRoundedRectangle(sectionBrush, margin, yPos, width, 24, 4, 4)
                                        g.DrawString(ArabicTextHelper.Fix(bannerTitle), headerFont, sectionTextBrush, New XRect(margin + 8, yPos + 4, width - 16, 18), XStringFormats.TopLeft)
                                    End Sub

            Dim maxAllowedY As Double = page.Height.Point - margin - 24.0
            If currentY + 76 > maxAllowedY Then
                AddNewReportPdfPage(doc, gfx, page, company, currentY, margin, width)
                maxAllowedY = page.Height.Point - margin - 24.0
            End If

            drawSectionBanner(gfx, currentY, title)
            currentY += 26
            drawTableHeader(gfx, currentY)
            currentY += 24

            ' Items Rows (with automatic multi-page continuation & text wrapping)
            Dim total As Decimal = 0
            For Each itm In items
                Dim nameLines = WrapTextLinesForPdf(gfx, If(itm.AccountName, ""), fontReg, colNameW - 10)
                Dim rowH As Double = Math.Max(24.0, (nameLines.Count * 16.0) + 6.0)

                If currentY + rowH > maxAllowedY Then
                    AddNewReportPdfPage(doc, gfx, page, company, currentY, margin, width)
                    maxAllowedY = page.Height.Point - margin - 24.0
                    drawSectionBanner(gfx, currentY, title & " (تابع)")
                    currentY += 26
                    drawTableHeader(gfx, currentY)
                    currentY += 24
                    ' إعادة قياس أسطر النص على السياق الرسومي الجديد
                    nameLines = WrapTextLinesForPdf(gfx, If(itm.AccountName, ""), fontReg, colNameW - 10)
                    rowH = Math.Max(24.0, (nameLines.Count * 16.0) + 6.0)
                End If

                Dim percent = If(Math.Abs(baseSalesTotal) > 0, (Math.Abs(itm.Balance) / Math.Abs(baseSalesTotal)) * 100D, 0)

                gfx.DrawString(If(itm.AccountCode, ""), fontReg, XBrushes.Black, New XRect(margin, currentY, colCodeW, rowH), XStringFormats.Center)
                Dim textY As Double = currentY + 4.0
                For Each lineTxt In nameLines
                    gfx.DrawString(ArabicTextHelper.Fix(lineTxt), fontReg, XBrushes.Black, New XRect(margin + colCodeW + 5, textY, colNameW - 10, 16), XStringFormats.TopLeft)
                    textY += 16.0
                Next
                gfx.DrawString(FormatAmount(Math.Abs(itm.Balance)), fontReg, XBrushes.Black, New XRect(margin + colCodeW + colNameW, currentY, colAmountW - 5, rowH), XStringFormats.CenterRight)
                gfx.DrawString(percent.ToString("F1") & " %", fontReg, XBrushes.DarkBlue, New XRect(margin + width - colPercentW, currentY, colPercentW, rowH), XStringFormats.Center)

                gfx.DrawLine(XPens.LightGray, margin, currentY + rowH, margin + width, currentY + rowH)
                currentY += rowH
                total += itm.Balance
            Next

            ' Section Total Row
            If currentY + 26 > maxAllowedY Then
                AddNewReportPdfPage(doc, gfx, page, company, currentY, margin, width)
                drawSectionBanner(gfx, currentY, title & " (تابع)")
                currentY += 26
                drawTableHeader(gfx, currentY)
                currentY += 24
            End If

            Dim secPercent = If(Math.Abs(baseSalesTotal) > 0, (Math.Abs(total) / Math.Abs(baseSalesTotal)) * 100D, 0)
            gfx.DrawRectangle(sectionBrush, margin, currentY, width, 24)
            gfx.DrawRectangle(sectionBorderPen, margin, currentY, width, 24)

            gfx.DrawString(ArabicTextHelper.Fix("إجمالي " & title), fontBold, sectionTextBrush, New XRect(margin + colCodeW + 5, currentY + 4, colNameW - 10, 18), XStringFormats.TopLeft)
            gfx.DrawString(FormatAmount(Math.Abs(total)), fontBold, sectionTextBrush, New XRect(margin + colCodeW + colNameW, currentY + 4, colAmountW - 5, 18), XStringFormats.TopRight)
            gfx.DrawString(secPercent.ToString("F1") & " %", fontBold, sectionTextBrush, New XRect(margin + width - colPercentW, currentY + 4, colPercentW, 18), XStringFormats.TopCenter)
            currentY += 26
        End Sub

        Private Shared Sub DrawProfitLossChartsPage(gfx As XGraphics, company As CompanyInfo, page As PdfPage, revItems As List(Of FinancialReportItem), expItems As List(Of FinancialReportItem), netProfit As Decimal, startDate As Date, endDate As Date, Optional pageNumber As Integer = 2)
            Dim margin As Double = 35
            Dim width = page.Width.Point - (2 * margin)
            Dim currentY As Double = 20

            DrawReportHeader(gfx, company, page, currentY, margin, width, pageNumber)

            ' Page Title
            gfx.DrawString(ArabicTextHelper.Fix("📊 التحليل المالي والرسوم البيانية لقائمة الأرباح والخسائر"), _fontTitle, XBrushes.DarkSlateBlue, New XRect(margin, currentY, width, 26), XStringFormats.TopCenter)
            currentY += 28
            gfx.DrawString(ArabicTextHelper.Fix("الفترة من: " & startDate.ToString("yyyy/MM/dd") & "  إلى: " & endDate.ToString("yyyy/MM/dd")), fontReg, XBrushes.Gray, New XRect(margin, currentY, width, 18), XStringFormats.TopCenter)
            currentY += 30

            Dim totalRev = Math.Abs(revItems.Sum(Function(i) i.Balance))
            Dim totalExp = Math.Abs(expItems.Sum(Function(i) i.Balance))
            Dim netAbs = Math.Abs(netProfit)
            Dim netMargin = If(totalRev > 0, Math.Round((netAbs / totalRev) * 100D, 1), 0)
            Dim expRatio = If(totalRev > 0, Math.Round((totalExp / totalRev) * 100D, 1), 0)

            ' 1. Financial KPI Cards (3 Cards)
            Dim cardW As Double = (width - 20) / 3
            Dim cardH As Double = 65

            ' Card 1: Total Revenues
            DrawKpiCard(gfx, margin, currentY, cardW, cardH, "إجمالي المبيعات / الإيرادات", FormatAmount(totalRev), "100.0 % من الإيراد", XColor.FromArgb(240, 253, 244), XColor.FromArgb(34, 197, 94), XColor.FromArgb(21, 128, 61))
            
            ' Card 2: Total Expenses
            DrawKpiCard(gfx, margin + cardW + 10, currentY, cardW, cardH, "إجمالي المصروفات", FormatAmount(totalExp), expRatio.ToString("F1") & " % من المبيعات", XColor.FromArgb(254, 242, 242), XColor.FromArgb(239, 68, 68), XColor.FromArgb(185, 28, 28))

            ' Card 3: Net Profit / Loss
            Dim isProfit As Boolean = (netProfit < 0)
            Dim isLoss As Boolean = (netProfit > 0)
            Dim netTitle = GetProfitLossDescriptor(netProfit)
            Dim netCardBg = If(isProfit, XColor.FromArgb(240, 253, 244), If(isLoss, XColor.FromArgb(255, 241, 242), XColor.FromArgb(241, 245, 249)))
            Dim netCardBorder = If(isProfit, XColor.FromArgb(34, 197, 94), If(isLoss, XColor.FromArgb(244, 63, 94), XColor.FromArgb(148, 163, 184)))
            Dim netCardText = If(isProfit, XColor.FromArgb(21, 128, 61), If(isLoss, XColor.FromArgb(190, 18, 60), XColor.FromArgb(71, 85, 105)))
            DrawKpiCard(gfx, margin + (cardW + 10) * 2, currentY, cardW, cardH, netTitle, FormatAmount(netProfit), GetProfitLossMarginDescriptor(netProfit) & netMargin.ToString("F1") & " %", netCardBg, netCardBorder, netCardText)

            currentY += cardH + 25

            ' 2. Bar Chart: Revenues vs Expenses vs Net Result
            Dim chartBoxW As Double = (width - 15) / 2
            Dim chartBoxH As Double = 230

            ' Draw Left Box: Bar Chart
            gfx.DrawRoundedRectangle(New XSolidBrush(XColor.FromArgb(248, 250, 252)), margin, currentY, chartBoxW, chartBoxH, 6, 6)
            gfx.DrawRoundedRectangle(New XPen(XColor.FromArgb(226, 232, 240)), margin, currentY, chartBoxW, chartBoxH, 6, 6)
            gfx.DrawString(ArabicTextHelper.Fix("مقارنة الإيرادات بالمصروفات و" & netTitle), fontBold, XBrushes.DarkSlateBlue, New XRect(margin + 10, currentY + 10, chartBoxW - 20, 20), XStringFormats.TopLeft)

            Dim maxVal = Math.Max(totalRev, Math.Max(totalExp, netAbs))
            If maxVal <= 0 Then maxVal = 1

            Dim barAreaX = margin + 15
            Dim barAreaY = currentY + 40
            Dim barMaxH = 140.0
            Dim barColW = (chartBoxW - 50) / 3

            ' Bar 1: Revenues
            Dim revH = (totalRev / maxVal) * barMaxH
            Dim revX = barAreaX + 10
            Dim revY = barAreaY + (barMaxH - revH)
            gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(34, 197, 94)), revX, revY, barColW - 10, revH)
            gfx.DrawString(FormatAmount(totalRev), fontSmall, XBrushes.Black, New XRect(revX - 5, revY - 14, barColW, 14), XStringFormats.TopCenter)
            gfx.DrawString(ArabicTextHelper.Fix("الإيرادات"), fontSmall, XBrushes.DarkSlateGray, New XRect(revX - 5, barAreaY + barMaxH + 5, barColW, 14), XStringFormats.TopCenter)

            ' Bar 2: Expenses
            Dim expH = (totalExp / maxVal) * barMaxH
            Dim expX = revX + barColW + 5
            Dim expY = barAreaY + (barMaxH - expH)
            gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(239, 68, 68)), expX, expY, barColW - 10, expH)
            gfx.DrawString(FormatAmount(totalExp), fontSmall, XBrushes.Black, New XRect(expX - 5, expY - 14, barColW, 14), XStringFormats.TopCenter)
            gfx.DrawString(ArabicTextHelper.Fix("المصروفات"), fontSmall, XBrushes.DarkSlateGray, New XRect(expX - 5, barAreaY + barMaxH + 5, barColW, 14), XStringFormats.TopCenter)

            ' Bar 3: Net Profit / Loss
            Dim netH = (netAbs / maxVal) * barMaxH
            Dim netX = expX + barColW + 5
            Dim netY = barAreaY + (barMaxH - netH)
            Dim netBarColor = If(isProfit, XColor.FromArgb(22, 163, 74), If(isLoss, XColor.FromArgb(220, 38, 38), XColor.FromArgb(100, 116, 139)))
            gfx.DrawRectangle(New XSolidBrush(netBarColor), netX, netY, barColW - 10, netH)
            gfx.DrawString(FormatAmount(netProfit), fontSmall, XBrushes.Black, New XRect(netX - 5, netY - 14, barColW, 14), XStringFormats.TopCenter)
            gfx.DrawString(ArabicTextHelper.Fix(netTitle), fontSmall, XBrushes.DarkSlateGray, New XRect(netX - 5, barAreaY + barMaxH + 5, barColW, 14), XStringFormats.TopCenter)

            ' Base line
            gfx.DrawLine(XPens.DarkGray, barAreaX, barAreaY + barMaxH, barAreaX + chartBoxW - 30, barAreaY + barMaxH)

            ' 3. Right Box: Donut / Pie Chart for Expense Distribution
            Dim pieBoxX = margin + chartBoxW + 15
            gfx.DrawRoundedRectangle(New XSolidBrush(XColor.FromArgb(248, 250, 252)), pieBoxX, currentY, chartBoxW, chartBoxH, 6, 6)
            gfx.DrawRoundedRectangle(New XPen(XColor.FromArgb(226, 232, 240)), pieBoxX, currentY, chartBoxW, chartBoxH, 6, 6)
            gfx.DrawString(ArabicTextHelper.Fix("توزيع المصروفات التشغيلية حسب البنود"), fontBold, XBrushes.DarkSlateBlue, New XRect(pieBoxX + 10, currentY + 10, chartBoxW - 20, 20), XStringFormats.TopLeft)

            ' Draw Pie Chart
            Dim pieColors = {
                XColor.FromArgb(239, 68, 68),
                XColor.FromArgb(249, 115, 22),
                XColor.FromArgb(234, 179, 8),
                XColor.FromArgb(59, 130, 246),
                XColor.FromArgb(168, 85, 247),
                XColor.FromArgb(20, 184, 166),
                XColor.FromArgb(100, 116, 139)
            }

            Dim pieSize = 110.0
            Dim pieX = pieBoxX + 12
            Dim pieY = currentY + 45

            Dim sortedExpenses = expItems.OrderByDescending(Function(e) Math.Abs(e.Balance)).ToList()
            Dim startAngle As Double = 0

            If totalExp > 0 AndAlso sortedExpenses.Count > 0 Then
                For i As Integer = 0 To Math.Min(sortedExpenses.Count - 1, pieColors.Length - 1)
                    Dim itm = sortedExpenses(i)
                    Dim sweep = (CDbl(Math.Abs(itm.Balance)) / CDbl(totalExp)) * 360.0
                    If sweep > 0 Then
                        gfx.DrawPie(New XSolidBrush(pieColors(i)), pieX, pieY, pieSize, pieSize, startAngle, sweep)
                        startAngle += sweep
                    End If
                Next
            Else
                gfx.DrawEllipse(New XSolidBrush(XColor.FromArgb(226, 232, 240)), pieX, pieY, pieSize, pieSize)
            End If

            ' Legend on the right side of pie
            Dim legendX = pieX + pieSize + 12
            Dim legendY = pieY - 2
            For i As Integer = 0 To Math.Min(sortedExpenses.Count - 1, 5)
                Dim itm = sortedExpenses(i)
                Dim pVal = If(totalExp > 0, (Math.Abs(itm.Balance) / totalExp) * 100D, 0)
                Dim c = pieColors(Math.Min(i, pieColors.Length - 1))
                gfx.DrawRectangle(New XSolidBrush(c), legendX, legendY + 2, 8, 8)
                Dim legText = itm.AccountName
                If legText.Length > 12 Then legText = legText.Substring(0, 12) & ".."
                gfx.DrawString(ArabicTextHelper.Fix(legText & " (" & pVal.ToString("F0") & "%)"), fontSmall, XBrushes.DarkSlateGray, New XRect(legendX + 12, legendY, chartBoxW - pieSize - 35, 14), XStringFormats.TopLeft)
                legendY += 18
            Next

            ' Footer note on charts page
            currentY += chartBoxH + 20
            gfx.DrawString(ArabicTextHelper.Fix("تم استخراج هذا التقرير المالي آلياً بواسطة نظام Vegtablity المحاسبي"), fontSmall, XBrushes.Gray, New XRect(margin, currentY, width, 18), XStringFormats.TopCenter)
        End Sub

        Private Shared Sub DrawKpiCard(gfx As XGraphics, x As Double, y As Double, w As Double, h As Double, title As String, mainVal As String, subText As String, bgCol As XColor, borderCol As XColor, textCol As XColor)
            gfx.DrawRoundedRectangle(New XSolidBrush(bgCol), x, y, w, h, 6, 6)
            gfx.DrawRoundedRectangle(New XPen(borderCol, 1), x, y, w, h, 6, 6)

            gfx.DrawString(ArabicTextHelper.Fix(title), fontSmall, New XSolidBrush(textCol), New XRect(x + 8, y + 6, w - 16, 14), XStringFormats.TopLeft)
            gfx.DrawString(mainVal, headerFont, New XSolidBrush(textCol), New XRect(x + 8, y + 22, w - 16, 20), XStringFormats.TopLeft)
            gfx.DrawString(ArabicTextHelper.Fix(subText), fontSmall, XBrushes.Gray, New XRect(x + 8, y + 44, w - 16, 14), XStringFormats.TopLeft)
        End Sub

        Private Shared Function EscapeCsv(val As Object) As String
            If val Is Nothing Then Return ""
            Dim s = val.ToString()
            If s.Contains(",") OrElse s.Contains("""") OrElse s.Contains(vbCr) OrElse s.Contains(vbLf) Then
                Return """" & s.Replace("""", """""") & """"
            End If
            Return s
        End Function

        Public Shared Sub ExportProfitLossToExcel(report As FinancialReport, startDate As Date, endDate As Date)
            Try
                Dim dlg As New SaveFileDialog() With {
                    .Title = "تصدير قائمة الأرباح والخسائر إلى Excel / CSV",
                    .Filter = "ملفات Excel / CSV (*.csv)|*.csv",
                    .FileName = "Profit_Loss_" & DateTime.Now.ToString("yyyyMMdd_HHmm") & ".csv"
                }

                If dlg.ShowDialog() <> True Then Return

                Using sw As New StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                    ' Title & Info
                    sw.WriteLine(EscapeCsv("قائمة الأرباح والخسائر"))
                    sw.WriteLine(EscapeCsv("الفترة: من " & startDate.ToString("yyyy/MM/dd") & " إلى " & endDate.ToString("yyyy/MM/dd")))
                    sw.WriteLine()

                    ' 1. Revenues Section
                    sw.WriteLine(EscapeCsv("=== الإيرادات والمبيعات ==="))
                    sw.WriteLine(String.Join(",", {EscapeCsv("رمز الحساب"), EscapeCsv("اسم الحساب"), EscapeCsv("المبلغ"), EscapeCsv("النسبة من المبيعات")}))

                    Dim revItems = report.Items.Where(Function(i) i.AccountType = "Revenue").ToList()
                    Dim totalRev As Decimal = revItems.Sum(Function(i) i.Balance)
                    Dim baseSales = Math.Abs(totalRev)

                    For Each itm In revItems
                        Dim p = If(baseSales > 0, ((Math.Abs(itm.Balance) / baseSales) * 100D).ToString("F1") & " %", "0.0 %")
                        sw.WriteLine(String.Join(",", {
                            EscapeCsv(itm.AccountCode),
                            EscapeCsv(itm.AccountName),
                            Math.Abs(itm.Balance).ToString("F3"),
                            EscapeCsv(p)
                        }))
                    Next

                    ' Total Revenues
                    sw.WriteLine(String.Join(",", {
                        "",
                        EscapeCsv("إجمالي الإيرادات"),
                        baseSales.ToString("F3"),
                        EscapeCsv("100.0 %")
                    }))
                    sw.WriteLine()

                    ' 2. Expenses Section
                    sw.WriteLine(EscapeCsv("=== المصروفات التشغيلية والعمومية ==="))
                    sw.WriteLine(String.Join(",", {EscapeCsv("رمز الحساب"), EscapeCsv("اسم الحساب"), EscapeCsv("المبلغ"), EscapeCsv("النسبة من المبيعات")}))

                    Dim expItems = report.Items.Where(Function(i) i.AccountType = "Expenses").ToList()
                    Dim totalExp As Decimal = expItems.Sum(Function(i) i.Balance)
                    Dim expAbs = Math.Abs(totalExp)

                    For Each itm In expItems
                        Dim p = If(baseSales > 0, ((Math.Abs(itm.Balance) / baseSales) * 100D).ToString("F1") & " %", "0.0 %")
                        sw.WriteLine(String.Join(",", {
                            EscapeCsv(itm.AccountCode),
                            EscapeCsv(itm.AccountName),
                            Math.Abs(itm.Balance).ToString("F3"),
                            EscapeCsv(p)
                        }))
                    Next

                    ' Total Expenses
                    Dim expRatio = If(baseSales > 0, ((expAbs / baseSales) * 100D).ToString("F1") & " %", "0.0 %")
                    sw.WriteLine(String.Join(",", {
                        "",
                        EscapeCsv("إجمالي المصروفات"),
                        expAbs.ToString("F3"),
                        EscapeCsv(expRatio)
                    }))
                    sw.WriteLine()

                    ' 3. Net Profit / Loss
                    Dim netLabel = GetProfitLossDescriptor(report.TotalBalance, includePeriodSuffix:=True)
                    Dim netRatio = If(baseSales > 0, ((Math.Abs(report.TotalBalance) / baseSales) * 100D).ToString("F1") & " %", "0.0 %")
                    sw.WriteLine(String.Join(",", {
                        "",
                        EscapeCsv(netLabel),
                        report.TotalBalance.ToString("F3"),
                        EscapeCsv(netRatio)
                    }))
                End Using

                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير Excel / CSV: " & ex.Message)
            End Try
        End Sub

        ' ============================================================
        ' Monthly Comparative Profit & Loss Reports (PDF & Excel / CSV)
        ' ============================================================
        Public Shared Sub ExportMonthlyComparativeToPdf(report As MonthlyComparativeReport, startDate As Date, endDate As Date)
            Try
                If report Is Nothing Then Return

                Dim dlg As New SaveFileDialog() With {
                    .Filter = "PDF Files (*.pdf)|*.pdf",
                    .FileName = "Monthly_Comparative_P&L_" & DateTime.Now.ToString("yyyyMMdd_HHmm") & ".pdf"
                }

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()

                ' Landscape Pages 1..N: Matrix Table
                Dim margin As Double = 28
                Dim page1 = doc.AddPage()
                page1.Size = PdfSharp.PageSize.A4
                page1.Orientation = PdfSharp.PageOrientation.Landscape
                Dim gfx1 = XGraphics.FromPdfPage(page1)

                Dim width = page1.Width.Point - (2 * margin)
                Dim currentY As Double = 20

                Dim service As New Services.SettingsService()
                Dim company = service.GetCompanyInfo()

                DrawReportHeader(gfx1, company, page1, currentY, margin, width, 1)

                gfx1.DrawString(ArabicTextHelper.Fix(If(report.Title, "قائمة الأرباح والخسائر الشهرية المقارنة")), _fontTitle, XBrushes.DarkSlateBlue, New XRect(margin, currentY, width, 26), XStringFormats.TopCenter)
                currentY += 28
                gfx1.DrawString(ArabicTextHelper.Fix("الفترة من: " & startDate.ToString("yyyy/MM/dd") & "  إلى: " & endDate.ToString("yyyy/MM/dd")), fontReg, XBrushes.Gray, New XRect(margin, currentY, width, 18), XStringFormats.TopCenter)
                currentY += 24

                ' Calculate Dynamic Columns Width (guaranteed to fit within Landscape page width)
                Dim numMonths = Math.Max(1, report.Months.Count)
                Dim isCompact = (numMonths > 7)
                Dim colCodeW As Double = If(isCompact, 48.0, 58.0)
                Dim colTotalW As Double = If(isCompact, 70.0, 86.0)
                Dim colPercentW As Double = If(isCompact, 48.0, 62.0)
                Dim minNameW As Double = If(isCompact, 108.0, 130.0)
                Dim maxMonthW As Double = If(isCompact, 64.0, 82.0)
                Dim availForMonths = Math.Max(numMonths * 34.0, width - colCodeW - minNameW - colTotalW - colPercentW)
                Dim colMonthW As Double = Math.Min(maxMonthW, availForMonths / numMonths)
                Dim colNameW As Double = Math.Max(90.0, width - (colCodeW + colTotalW + colPercentW + (colMonthW * numMonths)))

                Dim cellFont As XFont = If(isCompact, CreateReportPdfFont(8.5, XFontStyle.Bold), fontReg)
                Dim cellBoldFont As XFont = If(isCompact, CreateReportPdfFont(8.5, XFontStyle.Bold), fontBold)
                Dim hdrFont As XFont = If(isCompact, CreateReportPdfFont(8.5, XFontStyle.Bold), fontBold)

                Dim drawMatrixHeader = Sub(g As XGraphics, yPos As Double)
                                           Dim thBg = New XSolidBrush(XColor.FromArgb(241, 245, 249))
                                           g.DrawRectangle(thBg, margin, yPos, width, 24)
                                           g.DrawRectangle(XPens.LightGray, margin, yPos, width, 24)

                                           Dim curX = margin
                                           g.DrawString(ArabicTextHelper.Fix("الكود"), hdrFont, XBrushes.DarkSlateGray, New XRect(curX, yPos + 4, colCodeW, 18), XStringFormats.TopCenter)
                                           curX += colCodeW
                                           g.DrawString(ArabicTextHelper.Fix("اسم الحساب"), hdrFont, XBrushes.DarkSlateGray, New XRect(curX + 5, yPos + 4, colNameW - 10, 18), XStringFormats.TopLeft)
                                           curX += colNameW

                                           For Each m In report.Months
                                               g.DrawString(ArabicTextHelper.Fix(m.MonthName), hdrFont, XBrushes.DarkSlateGray, New XRect(curX, yPos + 4, colMonthW, 18), XStringFormats.TopCenter)
                                               curX += colMonthW
                                           Next

                                           g.DrawString(ArabicTextHelper.Fix("إجمالي الفترة"), hdrFont, XBrushes.DarkSlateGray, New XRect(curX, yPos + 4, colTotalW, 18), XStringFormats.TopCenter)
                                           curX += colTotalW
                                           g.DrawString(ArabicTextHelper.Fix("% المبيعات"), hdrFont, XBrushes.DarkSlateGray, New XRect(curX, yPos + 4, colPercentW, 18), XStringFormats.TopCenter)
                                       End Sub

                Dim drawSectionBanner = Sub(g As XGraphics, yPos As Double, title As String, bgCol As XColor, fgCol As XColor)
                                            g.DrawRoundedRectangle(New XSolidBrush(bgCol), margin, yPos, width, 20, 2, 2)
                                            g.DrawString(ArabicTextHelper.Fix(title), fontBold, New XSolidBrush(fgCol), New XRect(margin + 5, yPos + 2, width - 10, 18), XStringFormats.TopLeft)
                                        End Sub

                Dim ensureSpace = Sub(neededH As Double, repeatSectionTitle As String, sectionBg As XColor, sectionFg As XColor)
                                      Dim maxAllowedY As Double = page1.Height.Point - margin - 20.0
                                      If currentY + neededH > maxAllowedY Then
                                          AddNewReportPdfPage(doc, gfx1, page1, company, currentY, margin, width, PdfSharp.PageOrientation.Landscape)
                                          drawMatrixHeader(gfx1, currentY)
                                          currentY += 24
                                          If Not String.IsNullOrEmpty(repeatSectionTitle) Then
                                              drawSectionBanner(gfx1, currentY, repeatSectionTitle, sectionBg, sectionFg)
                                              currentY += 20
                                          End If
                                      End If
                                  End Sub

                drawMatrixHeader(gfx1, currentY)
                currentY += 24

                ' Section 1: Revenues
                Dim revBgCol = XColor.FromArgb(236, 253, 245)
                Dim revFgCol = XColor.FromArgb(21, 128, 61)
                ensureSpace(44, Nothing, revBgCol, revFgCol)
                drawSectionBanner(gfx1, currentY, "الإيرادات والمبيعات", revBgCol, revFgCol)
                currentY += 20

                For Each r In report.RevenueRows
                    Dim nameLines = WrapTextLinesForPdf(gfx1, If(r.AccountName, ""), cellFont, colNameW - 10)
                    Dim rowH = Math.Max(20.0, (nameLines.Count * 14.0) + 6.0)
                    ensureSpace(rowH, "الإيرادات والمبيعات (تابع)", revBgCol, revFgCol)
                    DrawMonthlyRow(gfx1, r, report.Months, currentY, rowH, margin, width, colCodeW, colNameW, colMonthW, colTotalW, colPercentW, cellFont, cellBoldFont)
                    currentY += rowH
                Next

                ' Total Revenues Row
                ensureSpace(26, Nothing, revBgCol, revFgCol)
                DrawMonthlySummaryRow(gfx1, "إجمالي الإيرادات", report.MonthlyRevenuesTotal, report.TotalRevenues, 100D, report.Months, currentY, margin, width, colCodeW, colNameW, colMonthW, colTotalW, colPercentW, XColor.FromArgb(220, 252, 231), XColor.FromArgb(21, 128, 61), borderCol:=XColor.FromArgb(22, 163, 74), cellFont:=cellBoldFont)
                currentY += 26

                ' Section 2: Expenses
                Dim expBgCol = XColor.FromArgb(254, 242, 242)
                Dim expFgCol = XColor.FromArgb(185, 28, 28)
                ensureSpace(46, Nothing, expBgCol, expFgCol)
                drawSectionBanner(gfx1, currentY, "المصروفات التشغيلية والعمومية", expBgCol, expFgCol)
                currentY += 20

                For Each r In report.ExpenseRows
                    Dim nameLines = WrapTextLinesForPdf(gfx1, If(r.AccountName, ""), cellFont, colNameW - 10)
                    Dim rowH = Math.Max(20.0, (nameLines.Count * 14.0) + 6.0)
                    ensureSpace(rowH, "المصروفات التشغيلية والعمومية (تابع)", expBgCol, expFgCol)
                    DrawMonthlyRow(gfx1, r, report.Months, currentY, rowH, margin, width, colCodeW, colNameW, colMonthW, colTotalW, colPercentW, cellFont, cellBoldFont)
                    currentY += rowH
                Next

                ' Closing Summary: Total Expenses + Net Profit/Loss kept together with strong color distinction
                ensureSpace(58, Nothing, expBgCol, expFgCol)

                ' Total Expenses Row (Distinct Red/Rose Highlight)
                Dim expRatio = If(Math.Abs(report.TotalRevenues) > 0, (Math.Abs(report.TotalExpenses) / Math.Abs(report.TotalRevenues)) * 100D, 0)
                DrawMonthlySummaryRow(gfx1, "إجمالي المصروفات", report.MonthlyExpensesTotal, report.TotalExpenses, expRatio, report.Months, currentY, margin, width, colCodeW, colNameW, colMonthW, colTotalW, colPercentW, XColor.FromArgb(254, 226, 226), XColor.FromArgb(185, 28, 28), borderCol:=XColor.FromArgb(220, 38, 38), rowHeight:=24.0, cellFont:=cellBoldFont)
                currentY += 27

                ' Net Profit / Loss Monthly Row (Prominent Emerald for Profit / Crimson for Loss)
                Dim monthlyNetTitle = GetProfitLossDescriptor(report.TotalNetProfit)
                Dim isNetProfit = (report.TotalNetProfit < 0)
                Dim isNetLoss = (report.TotalNetProfit > 0)
                Dim mNetBg = If(isNetProfit, XColor.FromArgb(187, 247, 208), If(isNetLoss, XColor.FromArgb(254, 205, 211), XColor.FromArgb(226, 232, 240)))
                Dim mNetFg = If(isNetProfit, XColor.FromArgb(6, 95, 70), If(isNetLoss, XColor.FromArgb(159, 18, 57), XColor.FromArgb(51, 65, 85)))
                Dim mNetBorder = If(isNetProfit, XColor.FromArgb(5, 150, 105), If(isNetLoss, XColor.FromArgb(225, 29, 72), XColor.FromArgb(100, 116, 139)))
                DrawMonthlySummaryRow(gfx1, monthlyNetTitle, report.MonthlyNetProfit, report.TotalNetProfit, report.NetProfitPercentageOfSales, report.Months, currentY, margin, width, colCodeW, colNameW, colMonthW, colTotalW, colPercentW, mNetBg, mNetFg, preserveSign:=True, borderCol:=mNetBorder, rowHeight:=26.0, borderThickness:=1.5, cellFont:=cellBoldFont)
                currentY += 32

                DrawReportSignaturesPdf(doc, gfx1, page1, currentY, margin, width, company,
                    Function() As XGraphics
                        Dim curY As Double = 20
                        Return AddNewReportPdfPage(doc, gfx1, page1, company, curY, margin, width, PdfSharp.PageOrientation.Landscape)
                    End Function)

                ' Landscape Last Page: Monthly Trends & Performance Charts
                Dim page2 = doc.AddPage()
                page2.Size = PdfSharp.PageSize.A4
                page2.Orientation = PdfSharp.PageOrientation.Landscape
                Dim gfx2 = XGraphics.FromPdfPage(page2)
                DrawMonthlyChartsPage(gfx2, company, page2, report, startDate, endDate, doc.PageCount)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير تقرير المقارنة الشهرية PDF", NameOf(ReportExporter))
            End Try
        End Sub

        Private Shared Sub DrawMonthlyRow(gfx As XGraphics, row As MonthlyComparativeRow, months As List(Of MonthlyPeriodHeader), y As Double, rowH As Double, margin As Double, width As Double, colCodeW As Double, colNameW As Double, colMonthW As Double, colTotalW As Double, colPercentW As Double, cellFont As XFont, cellBoldFont As XFont)
            Dim curX = margin
            gfx.DrawString(If(row.AccountCode, ""), cellFont, XBrushes.Black, New XRect(curX, y, colCodeW, rowH), XStringFormats.Center)
            curX += colCodeW

            Dim nameLines = WrapTextLinesForPdf(gfx, If(row.AccountName, ""), cellFont, colNameW - 10)
            Dim textY As Double = y + 3.0
            For Each lineTxt In nameLines
                gfx.DrawString(ArabicTextHelper.Fix(lineTxt), cellFont, XBrushes.Black, New XRect(curX + 5, textY, colNameW - 10, 14), XStringFormats.TopLeft)
                textY += 14.0
            Next
            curX += colNameW

            For Each m In months
                Dim val = row.GetMonthValue(m.MonthKey)
                Dim valText = If(val = 0, "-", FormatAmount(Math.Abs(val)))
                gfx.DrawString(valText, cellFont, XBrushes.Black, New XRect(curX, y, colMonthW - 3, rowH), XStringFormats.CenterRight)
                curX += colMonthW
            Next

            gfx.DrawString(FormatAmount(Math.Abs(row.TotalBalance)), cellBoldFont, XBrushes.Black, New XRect(curX, y, colTotalW - 3, rowH), XStringFormats.CenterRight)
            curX += colTotalW
            gfx.DrawString(row.PercentageOfSalesText, cellFont, XBrushes.DarkSlateBlue, New XRect(curX, y, colPercentW, rowH), XStringFormats.Center)

            gfx.DrawLine(XPens.LightGray, margin, y + rowH, margin + width, y + rowH)
        End Sub

        Private Shared Sub DrawMonthlySummaryRow(gfx As XGraphics, title As String, monthlyDict As Dictionary(Of String, Decimal), totalVal As Decimal, percentVal As Decimal, months As List(Of MonthlyPeriodHeader), y As Double, margin As Double, width As Double, colCodeW As Double, colNameW As Double, colMonthW As Double, colTotalW As Double, colPercentW As Double, bgCol As XColor, textCol As XColor, Optional preserveSign As Boolean = False, Optional borderCol As XColor? = Nothing, Optional rowHeight As Double = 22.0, Optional borderThickness As Double = 1.0, Optional cellFont As XFont = Nothing)
            Dim useFont = If(cellFont, fontBold)
            Dim borderPen = If(borderCol.HasValue, New XPen(borderCol.Value, borderThickness), XPens.LightGray)
            gfx.DrawRectangle(New XSolidBrush(bgCol), margin, y, width, rowHeight)
            gfx.DrawRectangle(borderPen, margin, y, width, rowHeight)

            Dim curX = margin
            curX += colCodeW
            gfx.DrawString(ArabicTextHelper.Fix(title), useFont, New XSolidBrush(textCol), New XRect(curX + 5, y, colNameW - 10, rowHeight), XStringFormats.CenterLeft)
            curX += colNameW

            For Each m In months
                Dim val As Decimal = 0
                If monthlyDict.ContainsKey(m.MonthKey) Then val = monthlyDict(m.MonthKey)
                Dim valText = If(preserveSign, FormatAmount(val), FormatAmount(Math.Abs(val)))
                Dim cellBrush As XBrush = If(preserveSign,
                                             If(val < 0, New XSolidBrush(XColor.FromArgb(6, 95, 70)), If(val > 0, New XSolidBrush(XColor.FromArgb(159, 18, 57)), XBrushes.DarkSlateGray)),
                                             New XSolidBrush(textCol))
                gfx.DrawString(valText, useFont, cellBrush, New XRect(curX, y, colMonthW - 3, rowHeight), XStringFormats.CenterRight)
                curX += colMonthW
            Next

            Dim totalDisplay = If(preserveSign, FormatAmount(totalVal), FormatAmount(Math.Abs(totalVal)))
            gfx.DrawString(totalDisplay, useFont, New XSolidBrush(textCol), New XRect(curX, y, colTotalW - 3, rowHeight), XStringFormats.CenterRight)
            curX += colTotalW
            gfx.DrawString(percentVal.ToString("F1") & " %", useFont, New XSolidBrush(textCol), New XRect(curX, y, colPercentW, rowHeight), XStringFormats.Center)
        End Sub

        Private Shared Sub DrawMonthlyChartsPage(gfx As XGraphics, company As CompanyInfo, page As PdfPage, report As MonthlyComparativeReport, startDate As Date, endDate As Date, Optional pageNumber As Integer = 2)
            Dim margin As Double = 30
            Dim width = page.Width.Point - (2 * margin)
            Dim currentY As Double = 20

            DrawReportHeader(gfx, company, page, currentY, margin, width, pageNumber)

            gfx.DrawString(ArabicTextHelper.Fix("📈 الرسوم البيانية ومسار الأداء المالي المقارن شهرياً"), _fontTitle, XBrushes.DarkSlateBlue, New XRect(margin, currentY, width, 26), XStringFormats.TopCenter)
            currentY += 28
            gfx.DrawString(ArabicTextHelper.Fix("الفترة من: " & startDate.ToString("yyyy/MM/dd") & "  إلى: " & endDate.ToString("yyyy/MM/dd")), fontReg, XBrushes.Gray, New XRect(margin, currentY, width, 18), XStringFormats.TopCenter)
            currentY += 30

            ' Monthly Bar / Trend Chart across months
            Dim chartH As Double = 280.0
            gfx.DrawRoundedRectangle(New XSolidBrush(XColor.FromArgb(248, 250, 252)), margin, currentY, width, chartH, 6, 6)
            gfx.DrawRoundedRectangle(New XPen(XColor.FromArgb(226, 232, 240)), margin, currentY, width, chartH, 6, 6)

            Dim monthlyNetChartLabel = GetProfitLossDescriptor(report.TotalNetProfit)
            Dim monthlyNetLegendCol = If(report.TotalNetProfit < 0, XColor.FromArgb(22, 163, 74), If(report.TotalNetProfit > 0, XColor.FromArgb(220, 38, 38), XColor.FromArgb(79, 70, 229)))

            gfx.DrawString(ArabicTextHelper.Fix("مقارنة الإيرادات والمصروفات و" & monthlyNetChartLabel & " شهراً بشهر"), fontBold, XBrushes.DarkSlateBlue, New XRect(margin + 15, currentY + 12, width - 30, 20), XStringFormats.TopLeft)

            ' Legend on top right
            Dim legX = margin + width - 280
            Dim legY = currentY + 12
            gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(34, 197, 94)), legX, legY + 2, 10, 10)
            gfx.DrawString(ArabicTextHelper.Fix("الإيرادات"), fontSmall, XBrushes.DarkSlateGray, New XRect(legX + 14, legY, 50, 14), XStringFormats.TopLeft)
            
            gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(239, 68, 68)), legX + 70, legY + 2, 10, 10)
            gfx.DrawString(ArabicTextHelper.Fix("المصروفات"), fontSmall, XBrushes.DarkSlateGray, New XRect(legX + 84, legY, 55, 14), XStringFormats.TopLeft)

            gfx.DrawRectangle(New XSolidBrush(monthlyNetLegendCol), legX + 150, legY + 2, 10, 10)
            gfx.DrawString(ArabicTextHelper.Fix(monthlyNetChartLabel), fontSmall, XBrushes.DarkSlateGray, New XRect(legX + 164, legY, 80, 14), XStringFormats.TopLeft)

            ' Calculate Max Val across all months
            Dim maxMonthVal As Decimal = 1
            For Each m In report.Months
                Dim rVal = If(report.MonthlyRevenuesTotal.ContainsKey(m.MonthKey), Math.Abs(report.MonthlyRevenuesTotal(m.MonthKey)), 0)
                Dim eVal = If(report.MonthlyExpensesTotal.ContainsKey(m.MonthKey), Math.Abs(report.MonthlyExpensesTotal(m.MonthKey)), 0)
                Dim nVal = If(report.MonthlyNetProfit.ContainsKey(m.MonthKey), Math.Abs(report.MonthlyNetProfit(m.MonthKey)), 0)
                maxMonthVal = Math.Max(maxMonthVal, Math.Max(rVal, Math.Max(eVal, nVal)))
            Next

            Dim chartAreaX = margin + 30
            Dim chartAreaY = currentY + 45
            Dim chartMaxH = 180.0
            Dim chartAreaW = width - 60
            Dim monthSlotW = chartAreaW / Math.Max(1, report.Months.Count)

            ' Draw Axis
            gfx.DrawLine(XPens.DarkGray, chartAreaX, chartAreaY + chartMaxH, chartAreaX + chartAreaW, chartAreaY + chartMaxH)

            For i As Integer = 0 To report.Months.Count - 1
                Dim m = report.Months(i)
                Dim slotX = chartAreaX + (i * monthSlotW)
                Dim slotCenterX = slotX + (monthSlotW / 2)
                
                Dim rVal = If(report.MonthlyRevenuesTotal.ContainsKey(m.MonthKey), Math.Abs(report.MonthlyRevenuesTotal(m.MonthKey)), 0)
                Dim eVal = If(report.MonthlyExpensesTotal.ContainsKey(m.MonthKey), Math.Abs(report.MonthlyExpensesTotal(m.MonthKey)), 0)
                Dim nVal = If(report.MonthlyNetProfit.ContainsKey(m.MonthKey), report.MonthlyNetProfit(m.MonthKey), 0)

                Dim barW = Math.Min(22.0, (monthSlotW - 20) / 3)

                ' Revenue Bar
                Dim rH = (rVal / maxMonthVal) * chartMaxH
                Dim rX = slotCenterX - (barW * 1.5)
                Dim rY = chartAreaY + (chartMaxH - rH)
                gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(34, 197, 94)), rX, rY, barW, rH)

                ' Expense Bar
                Dim eH = (eVal / maxMonthVal) * chartMaxH
                Dim eX = rX + barW + 2
                Dim eY = chartAreaY + (chartMaxH - eH)
                gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(239, 68, 68)), eX, eY, barW, eH)

                ' Net Profit / Loss Bar
                Dim nAbs = Math.Abs(nVal)
                Dim nH = (nAbs / maxMonthVal) * chartMaxH
                Dim nX = eX + barW + 2
                Dim nY = chartAreaY + (chartMaxH - nH)
                Dim nColor = If(nVal < 0, XColor.FromArgb(22, 163, 74), If(nVal > 0, XColor.FromArgb(220, 38, 38), XColor.FromArgb(100, 116, 139)))
                gfx.DrawRectangle(New XSolidBrush(nColor), nX, nY, barW, nH)

                ' Month Label below axis
                gfx.DrawString(ArabicTextHelper.Fix(m.MonthName), fontSmall, XBrushes.Black, New XRect(slotX, chartAreaY + chartMaxH + 6, monthSlotW, 16), XStringFormats.TopCenter)
            Next

            currentY += chartH + 20
            gfx.DrawString(ArabicTextHelper.Fix("تم استخراج هذا التقرير المالي والمقارنة الشهرية آلياً بواسطة نظام Vegtablity"), fontSmall, XBrushes.Gray, New XRect(margin, currentY, width, 16), XStringFormats.TopCenter)
        End Sub

        Public Shared Sub ExportMonthlyComparativeToExcel(report As MonthlyComparativeReport, startDate As Date, endDate As Date)
            Try
                Dim dlg As New SaveFileDialog() With {
                    .Title = "تصدير قائمة الأرباح والخسائر المقارنة شهرياً إلى Excel / CSV",
                    .Filter = "ملفات Excel / CSV (*.csv)|*.csv",
                    .FileName = "Monthly_Comparative_P&L_" & DateTime.Now.ToString("yyyyMMdd_HHmm") & ".csv"
                }

                If dlg.ShowDialog() <> True Then Return

                Using sw As New StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                    ' Title
                    sw.WriteLine(EscapeCsv("قائمة الأرباح والخسائر المقارنة شهرياً"))
                    sw.WriteLine(EscapeCsv("الفترة: من " & startDate.ToString("yyyy/MM/dd") & " إلى " & endDate.ToString("yyyy/MM/dd")))
                    sw.WriteLine()

                    ' Header Row
                    Dim headers As New List(Of String) From {
                        EscapeCsv("رمز الحساب"),
                        EscapeCsv("اسم الحساب")
                    }
                    For Each m In report.Months
                        headers.Add(EscapeCsv(m.MonthName))
                    Next
                    headers.Add(EscapeCsv("إجمالي الفترة"))
                    headers.Add(EscapeCsv("النسبة من المبيعات"))
                    sw.WriteLine(String.Join(",", headers))

                    Dim baseSales = Math.Abs(report.TotalRevenues)

                    ' 1. Revenues Section
                    sw.WriteLine(EscapeCsv("--- الإيرادات والمبيعات ---"))
                    For Each r In report.RevenueRows
                        Dim rowCells As New List(Of String) From {
                            EscapeCsv(r.AccountCode),
                            EscapeCsv(r.AccountName)
                        }
                        For Each m In report.Months
                            Dim val = r.GetMonthValue(m.MonthKey)
                            rowCells.Add(Math.Abs(val).ToString("F3"))
                        Next
                        rowCells.Add(Math.Abs(r.TotalBalance).ToString("F3"))
                        rowCells.Add(EscapeCsv(r.PercentageOfSalesText))
                        sw.WriteLine(String.Join(",", rowCells))
                    Next

                    ' Total Revenues Row
                    Dim totalRevCells As New List(Of String) From {
                        "",
                        EscapeCsv("إجمالي الإيرادات")
                    }
                    For Each m In report.Months
                        Dim v = If(report.MonthlyRevenuesTotal.ContainsKey(m.MonthKey), Math.Abs(report.MonthlyRevenuesTotal(m.MonthKey)), 0)
                        totalRevCells.Add(v.ToString("F3"))
                    Next
                    totalRevCells.Add(baseSales.ToString("F3"))
                    totalRevCells.Add(EscapeCsv("100.0 %"))
                    sw.WriteLine(String.Join(",", totalRevCells))
                    sw.WriteLine()

                    ' 2. Expenses Section
                    sw.WriteLine(EscapeCsv("--- المصروفات التشغيلية والعمومية ---"))
                    For Each r In report.ExpenseRows
                        Dim rowCells As New List(Of String) From {
                            EscapeCsv(r.AccountCode),
                            EscapeCsv(r.AccountName)
                        }
                        For Each m In report.Months
                            Dim val = r.GetMonthValue(m.MonthKey)
                            rowCells.Add(Math.Abs(val).ToString("F3"))
                        Next
                        rowCells.Add(Math.Abs(r.TotalBalance).ToString("F3"))
                        rowCells.Add(EscapeCsv(r.PercentageOfSalesText))
                        sw.WriteLine(String.Join(",", rowCells))
                    Next

                    ' Total Expenses Row
                    Dim totalExpCells As New List(Of String) From {
                        "",
                        EscapeCsv("إجمالي المصروفات")
                    }
                    For Each m In report.Months
                        Dim v = If(report.MonthlyExpensesTotal.ContainsKey(m.MonthKey), Math.Abs(report.MonthlyExpensesTotal(m.MonthKey)), 0)
                        totalExpCells.Add(v.ToString("F3"))
                    Next
                    totalExpCells.Add(Math.Abs(report.TotalExpenses).ToString("F3"))
                    Dim expRatio = If(baseSales > 0, ((Math.Abs(report.TotalExpenses) / baseSales) * 100D).ToString("F1") & " %", "0.0 %")
                    totalExpCells.Add(EscapeCsv(expRatio))
                    sw.WriteLine(String.Join(",", totalExpCells))
                    sw.WriteLine()

                    ' 3. Net Profit / Loss Row
                    Dim netLabel = GetProfitLossDescriptor(report.TotalNetProfit)
                    Dim netCells As New List(Of String) From {
                        "",
                        EscapeCsv(netLabel)
                    }
                    For Each m In report.Months
                        Dim v = If(report.MonthlyNetProfit.ContainsKey(m.MonthKey), report.MonthlyNetProfit(m.MonthKey), 0)
                        netCells.Add(v.ToString("F3"))
                    Next
                    netCells.Add(report.TotalNetProfit.ToString("F3"))
                    Dim netRatio = If(baseSales > 0, ((Math.Abs(report.TotalNetProfit) / baseSales) * 100D).ToString("F1") & " %", "0.0 %")
                    netCells.Add(EscapeCsv(netRatio))
                    sw.WriteLine(String.Join(",", netCells))
                End Using

                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير Excel / CSV المقارن: " & ex.Message)
            End Try
        End Sub

        Public Shared Sub ExportBalanceSheetToPdf(report As FinancialReport,
                                                   asOfDate As Date,
                                                   Optional showCode As Boolean = True,
                                                   Optional showName As Boolean = True,
                                                   Optional showAmount As Boolean = True,
                                                   Optional showPercentage As Boolean = False)
            Try
                If Not (showCode OrElse showName OrElse showAmount OrElse showPercentage) Then
                    showCode = True : showName = True : showAmount = True
                End If

                Dim dlg As New SaveFileDialog() With {
                    .Filter = "PDF Files (*.pdf)|*.pdf",
                    .FileName = "Balance_Sheet_" & DateTime.Now.ToString("yyyyMMdd_HHmm") & ".pdf"
                }

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim margin As Double = 40
                Dim width = page.Width.Point - (2 * margin)
                Dim currentY As Double = 20

                Dim service As New Services.SettingsService()
                Dim company = service.GetCompanyInfo()

                DrawReportHeader(gfx, company, page, currentY, margin, width, 1)

                ' Title
                gfx.DrawString(ArabicTextHelper.Fix(report.Title), _fontTitle, XBrushes.DarkBlue, New XRect(margin, currentY, width, 28), XStringFormats.TopCenter)
                currentY += 30
                gfx.DrawString(ArabicTextHelper.Fix("كما في تاريخ: " & asOfDate.ToString("yyyy/MM/dd")), fontReg, XBrushes.Gray, New XRect(margin, currentY, width, 18), XStringFormats.TopCenter)
                currentY += 28

                Dim assets = report.Items.Where(Function(i) String.Equals(i.AccountType, "Assets", StringComparison.OrdinalIgnoreCase)).ToList()
                Dim liabilities = report.Items.Where(Function(i) String.Equals(i.AccountType, "Liabilities", StringComparison.OrdinalIgnoreCase)).ToList()
                Dim equity = report.Items.Where(Function(i) String.Equals(i.AccountType, "Equity", StringComparison.OrdinalIgnoreCase)).ToList()

                DrawFinancialSection(doc, gfx, page, company, "الأصول (الموجودات)", assets, currentY, margin, width, showCode, showName, showAmount, showPercentage, XColor.FromArgb(239, 246, 255), XBrushes.DarkBlue)
                currentY += 14
                DrawFinancialSection(doc, gfx, page, company, "الالتزامات (المطلوبات)", liabilities, currentY, margin, width, showCode, showName, showAmount, showPercentage, XColor.FromArgb(255, 247, 237), XBrushes.SaddleBrown)
                currentY += 14
                DrawFinancialSection(doc, gfx, page, company, "حقوق الملكية ونتيجة الفترة", equity, currentY, margin, width, showCode, showName, showAmount, showPercentage, XColor.FromArgb(245, 243, 255), XBrushes.Indigo)
                currentY += 16

                ' Balance Sheet Equation Summary Card
                Dim totAssets = assets.Sum(Function(x) x.Balance)
                Dim totLiabAndEq = liabilities.Sum(Function(x) x.Balance) + equity.Sum(Function(x) x.Balance)
                Dim diff = Math.Round(totAssets - totLiabAndEq, 3)
                Dim isBal = Math.Abs(diff) < 0.005D

                If currentY + 56 > page.Height.Point - margin - 26 Then
                    page = doc.AddPage()
                    page.Size = PdfSharp.PageSize.A4
                    gfx = XGraphics.FromPdfPage(page)
                    currentY = 20
                    DrawReportHeader(gfx, company, page, currentY, margin, width, doc.PageCount)
                End If

                Dim boxBg = If(isBal, New XSolidBrush(XColor.FromArgb(236, 253, 245)), New XSolidBrush(XColor.FromArgb(254, 242, 242)))
                Dim boxBorder = If(isBal, New XPen(XColor.FromArgb(22, 163, 74), 1.0), New XPen(XColor.FromArgb(220, 38, 38), 1.0))
                gfx.DrawRectangle(boxBg, margin, currentY, width, 46)
                gfx.DrawRectangle(boxBorder, margin, currentY, width, 46)
                Dim statusLbl = If(isBal, "⚖️ الميزانية متوازنة 100%", $"⚠️ فرق عدم توازن: {FormatAmount(diff)}")
                gfx.DrawString(ArabicTextHelper.Fix($"إجمالي الأصول: {FormatAmount(totAssets)}    |    إجمالي الالتزامات وحقوق الملكية: {FormatAmount(totLiabAndEq)}"),
                               fontBold, XBrushes.Black, New XRect(margin + 8, currentY + 5, width - 16, 18), XStringFormats.TopCenter)
                gfx.DrawString(ArabicTextHelper.Fix(statusLbl), fontBold, If(isBal, XBrushes.DarkGreen, XBrushes.DarkRed),
                               New XRect(margin + 8, currentY + 24, width - 16, 18), XStringFormats.TopCenter)
                currentY += 54

                DrawReportSignaturesPdf(doc, gfx, page, currentY, margin, width, company,
                    Function() As XGraphics
                        Dim np = doc.AddPage()
                        np.Size = PdfSharp.PageSize.A4
                        Dim ng = XGraphics.FromPdfPage(np)
                        Dim curY As Double = 20
                        DrawReportHeader(ng, company, np, curY, margin, width, doc.PageCount)
                        Return ng
                    End Function)

                doc.Save(dlg.FileName)
                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير قائمة المركز المالي PDF", NameOf(ReportExporter))
            End Try
        End Sub

        Private Shared Sub DrawFinancialSection(doc As PdfDocument,
                                                ByRef gfx As XGraphics,
                                                ByRef page As PdfPage,
                                                company As CompanyInfo,
                                                title As String,
                                                items As List(Of FinancialReportItem),
                                                ByRef currentY As Double,
                                                margin As Double,
                                                width As Double,
                                                showCode As Boolean,
                                                showName As Boolean,
                                                showAmount As Boolean,
                                                showPercentage As Boolean,
                                                accentBg As XColor,
                                                accentBrush As XBrush)
            Dim codeW As Double = If(showCode, 75.0, 0.0)
            Dim pctW As Double = If(showPercentage, 58.0, 0.0)
            Dim amtW As Double = If(showAmount, 115.0, 0.0)
            Dim nameW As Double = If(showName, Math.Max(80.0, width - codeW - pctW - amtW), 0.0)

            ' توزيع عرض إضافي إن أُخفي عمود الاسم
            If Not showName Then
                If showAmount Then amtW = width - codeW - pctW Else If showCode Then codeW = width - pctW Else pctW = width
            End If

            Dim drawTableHeader = Sub(g As XGraphics, yPos As Double)
                                      Dim curX As Double = margin
                                      If showAmount Then
                                          g.DrawRectangle(XBrushes.LightGray, curX, yPos, amtW, 20)
                                          g.DrawString(ArabicTextHelper.Fix("المبلغ"), fontBold, XBrushes.Black, New XRect(curX + 4, yPos + 3, amtW - 8, 16), XStringFormats.TopLeft)
                                          curX += amtW
                                      End If
                                      If showPercentage Then
                                          g.DrawRectangle(XBrushes.LightGray, curX, yPos, pctW, 20)
                                          g.DrawString(ArabicTextHelper.Fix("%"), fontBold, XBrushes.Black, New XRect(curX, yPos + 3, pctW, 16), XStringFormats.TopCenter)
                                          curX += pctW
                                      End If
                                      If showName Then
                                          g.DrawRectangle(XBrushes.LightGray, curX, yPos, nameW, 20)
                                          g.DrawString(ArabicTextHelper.Fix("اسم الحساب"), fontBold, XBrushes.Black, New XRect(curX + 6, yPos + 3, nameW - 12, 16), XStringFormats.TopRight)
                                          curX += nameW
                                      End If
                                      If showCode Then
                                          g.DrawRectangle(XBrushes.LightGray, curX, yPos, codeW, 20)
                                          g.DrawString(ArabicTextHelper.Fix("رقم الحساب"), fontBold, XBrushes.Black, New XRect(curX, yPos + 3, codeW, 16), XStringFormats.TopCenter)
                                      End If
                                  End Sub

            If currentY + 64 > page.Height.Point - margin - 26 Then
                page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                gfx = XGraphics.FromPdfPage(page)
                currentY = 20
                DrawReportHeader(gfx, company, page, currentY, margin, width, doc.PageCount)
            End If

            ' Section Header
            gfx.DrawRectangle(New XSolidBrush(accentBg), margin, currentY, width, 22)
            gfx.DrawString(ArabicTextHelper.Fix(title), headerFont, accentBrush, New XRect(margin + 6, currentY + 3, width - 12, 18), XStringFormats.TopRight)
            currentY += 22

            drawTableHeader(gfx, currentY)
            currentY += 20

            Dim total As Decimal = 0D
            For Each itm In items
                If currentY + 22 > page.Height.Point - margin - 26 Then
                    page = doc.AddPage()
                    page.Size = PdfSharp.PageSize.A4
                    gfx = XGraphics.FromPdfPage(page)
                    currentY = 20
                    DrawReportHeader(gfx, company, page, currentY, margin, width, doc.PageCount)
                    gfx.DrawRectangle(New XSolidBrush(accentBg), margin, currentY, width, 22)
                    gfx.DrawString(ArabicTextHelper.Fix(title & " (تابع)"), headerFont, accentBrush, New XRect(margin + 6, currentY + 3, width - 12, 18), XStringFormats.TopRight)
                    currentY += 22
                    drawTableHeader(gfx, currentY)
                    currentY += 20
                End If

                Dim rowBrush As XBrush = XBrushes.Black
                If itm.IsCurrentPeriodPL Then
                    Dim plBg = If(itm.Balance >= 0D, New XSolidBrush(XColor.FromArgb(236, 253, 245)), New XSolidBrush(XColor.FromArgb(254, 242, 242)))
                    gfx.DrawRectangle(plBg, margin, currentY, width, 20)
                    rowBrush = If(itm.Balance >= 0D, XBrushes.DarkGreen, XBrushes.DarkRed)
                End If

                Dim curX As Double = margin
                If showAmount Then
                    gfx.DrawString(FormatAmount(itm.Balance), fontReg, rowBrush, New XRect(curX + 4, currentY + 3, amtW - 8, 16), XStringFormats.TopLeft)
                    curX += amtW
                End If
                If showPercentage Then
                    gfx.DrawString(itm.PercentageOfAssetsText, fontSmall, XBrushes.DimGray, New XRect(curX, currentY + 3, pctW, 16), XStringFormats.TopCenter)
                    curX += pctW
                End If
                If showName Then
                    gfx.DrawString(ArabicTextHelper.Fix(If(itm.AccountName, "")), fontReg, rowBrush, New XRect(curX + 6, currentY + 3, nameW - 12, 16), XStringFormats.TopRight)
                    curX += nameW
                End If
                If showCode Then
                    gfx.DrawString(If(itm.AccountCode, ""), fontReg, rowBrush, New XRect(curX, currentY + 3, codeW, 16), XStringFormats.TopCenter)
                End If

                gfx.DrawLine(XPens.LightGray, margin, currentY + 20, margin + width, currentY + 20)
                currentY += 20
                total += itm.Balance
            Next

            ' Section Total
            gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(248, 250, 252)), margin, currentY, width, 22)
            If showAmount Then
                gfx.DrawString(FormatAmount(total), fontBold, accentBrush, New XRect(margin + 4, currentY + 3, amtW - 8, 16), XStringFormats.TopLeft)
            End If
            gfx.DrawString(ArabicTextHelper.Fix("إجمالي " & title), fontBold, accentBrush, New XRect(margin + amtW + 6, currentY + 3, width - amtW - 12, 16), XStringFormats.TopRight)
            currentY += 24
        End Sub

        Public Shared Sub ExportFinancialToCsv(report As FinancialReport,
                                                Optional showCode As Boolean = True,
                                                Optional showName As Boolean = True,
                                                Optional showAmount As Boolean = True,
                                                Optional showPercentage As Boolean = False)
            Try
                If Not (showCode OrElse showName OrElse showAmount OrElse showPercentage) Then
                    showCode = True : showName = True : showAmount = True
                End If

                Dim dlg As New SaveFileDialog() With {.Filter = "CSV Files (*.csv)|*.csv", .FileName = report.Title & ".csv"}
                If dlg.ShowDialog() <> True Then Return

                Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New System.Text.UTF8Encoding(True))
                    sw.WriteLine(report.Title)
                    If report.StartDate.HasValue Then
                        sw.WriteLine("الفترة: " & report.StartDate.Value.ToString("yyyy/MM/dd") & " - " & report.EndDate.ToString("yyyy/MM/dd"))
                    Else
                        sw.WriteLine("تاريخ: " & report.EndDate.ToString("yyyy/MM/dd"))
                    End If
                    sw.WriteLine()

                    Dim hdrs As New List(Of String)()
                    If showCode Then hdrs.Add("رقم الحساب")
                    If showName Then hdrs.Add("اسم الحساب")
                    If showAmount Then hdrs.Add("المبلغ")
                    If showPercentage Then hdrs.Add("النسبة %")
                    hdrs.Add("التصنيف")
                    sw.WriteLine(String.Join(",", hdrs))

                    For Each itm In report.Items
                        Dim cols As New List(Of String)()
                        If showCode Then cols.Add("""" & If(itm.AccountCode, "").Replace("""", """""") & """")
                        If showName Then cols.Add("""" & If(itm.AccountName, "").Replace("""", """""") & """")
                        If showAmount Then cols.Add(itm.Balance.ToString("F3"))
                        If showPercentage Then cols.Add(itm.PercentageOfAssets.ToString("F1") & "%")
                        cols.Add(If(itm.AccountType, ""))
                        sw.WriteLine(String.Join(",", cols))
                    Next

                    sw.WriteLine()
                    If report.TotalAssets <> 0D OrElse report.TotalLiabilitiesAndEquity <> 0D Then
                        sw.WriteLine("إجمالي الأصول," & report.TotalAssets.ToString("F3"))
                        sw.WriteLine("إجمالي الالتزامات," & report.TotalLiabilities.ToString("F3"))
                        sw.WriteLine("إجمالي حقوق الملكية," & report.TotalEquity.ToString("F3"))
                        sw.WriteLine("إجمالي الالتزامات وحقوق الملكية," & report.TotalLiabilitiesAndEquity.ToString("F3"))
                        sw.WriteLine("فرق التوازن," & report.BalanceDifference.ToString("F3"))
                    Else
                        Dim totalPrefix As String = If(report.Title IsNot Nothing AndAlso (report.Title.Contains("الأرباح") OrElse report.Title.Contains("Profit")),
                                                       GetProfitLossDescriptor(report.TotalBalance, includePeriodSuffix:=True) & ":",
                                                       "الإجمالي:")
                        sw.WriteLine(totalPrefix & "," & report.TotalBalance.ToString("F3"))
                    End If
                    AppendSignaturesToCsv(sw, New SettingsService().GetCompanyInfo())
                End Using
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "حدث خطأ أثناء تصدير التقرير إلى CSV", NameOf(ReportExporter))
            End Try
        End Sub

        ' ===================================================
        ' PDF Branding Helper
        ' ===================================================
        Private Shared Sub DrawReportHeader(gfx As XGraphics, company As CompanyInfo, page As PdfPage, ByRef currentY As Double, margin As Double, pWidth As Double, pageIndex As Integer, Optional titleFont As XFont = Nothing, Optional regFont As XFont = Nothing, Optional smallFont As XFont = Nothing)
            Dim hdrTitleFont = If(titleFont, fontLarge)
            Dim hdrRegFont = If(regFont, fontReg)
            Dim hdrSmallFont = If(smallFont, fontSmall)

            Dim logoDrawW As Double = 0.0
            Dim logoDrawH As Double = 0.0
            Dim textBottomY As Double = currentY

            If company IsNot Nothing Then
                ' 1. Draw Logo proportionally without distorting or overlapping adjacent text
                If company.Logo IsNot Nothing AndAlso company.Logo.Length > 0 Then
                    Try
                        Using ms As New MemoryStream(company.Logo)
                            Dim img = XImage.FromStream(ms)
                            Dim ratio = If(img.PixelHeight > 0, img.PixelWidth / CDbl(img.PixelHeight), 1.0)
                            logoDrawH = 58.0
                            logoDrawW = Math.Min(120.0, Math.Max(48.0, logoDrawH * ratio))
                            gfx.DrawImage(img, margin, currentY, logoDrawW, logoDrawH)
                        End Using
                    Catch
                        logoDrawW = 0.0
                        logoDrawH = 0.0
                    End Try
                End If

                ' 2. Dynamic Company Name + Info placed strictly outside logo bounds and wrapped across lines if needed
                Dim hasLogo As Boolean = (logoDrawW > 0.0)
                Dim textX As Double = margin + If(hasLogo, logoDrawW + 14.0, 0.0)
                Dim pageNumReserve As Double = 85.0
                Dim availTextW As Double = Math.Max(160.0, pWidth - (textX - margin) - pageNumReserve)

                Dim rawCompanyName = If(company.CompanyName, "").Trim()
                Dim nameLines = WrapTextLinesForPdf(gfx, rawCompanyName, hdrTitleFont, availTextW)
                If nameLines.Count = 0 AndAlso Not String.IsNullOrEmpty(rawCompanyName) Then nameLines.Add(rawCompanyName)

                Dim nameLineH As Double = Math.Ceiling(hdrTitleFont.Size * 1.35)
                Dim subTextY As Double = currentY
                For Each lineTxt In nameLines
                    gfx.DrawString(ArabicTextHelper.Fix(lineTxt), hdrTitleFont, XBrushes.Black, New XRect(textX, subTextY, availTextW, nameLineH), XStringFormats.TopLeft)
                    subTextY += nameLineH
                Next

                If Not String.IsNullOrWhiteSpace(company.Address) Then
                    Dim addrLines = WrapTextLinesForPdf(gfx, company.Address.Trim(), hdrRegFont, availTextW)
                    For Each addrLine In addrLines
                        gfx.DrawString(ArabicTextHelper.Fix(addrLine), hdrRegFont, XBrushes.Gray, New XRect(textX, subTextY, availTextW, 16), XStringFormats.TopLeft)
                        subTextY += 16
                    Next
                End If

                Dim contactInfo = ""
                If Not String.IsNullOrEmpty(company.Phone) Then contactInfo &= "Tel: " & company.Phone & "  "
                If Not String.IsNullOrEmpty(company.Email) Then contactInfo &= "Email: " & company.Email

                If Not String.IsNullOrEmpty(contactInfo) Then
                    Dim contactLines = WrapTextLinesForPdf(gfx, contactInfo.Trim(), hdrSmallFont, availTextW)
                    For Each cLine In contactLines
                        gfx.DrawString(ArabicTextHelper.Fix(cLine), hdrSmallFont, XBrushes.Gray, New XRect(textX, subTextY, availTextW, 15), XStringFormats.TopLeft)
                        subTextY += 15
                    Next
                End If

                textBottomY = subTextY
            End If

            Dim contentBottom As Double = Math.Max(Math.Max(currentY + logoDrawH, textBottomY), currentY + 58.0)

            ' 3. Page Number (Bottom Right of Header)
            gfx.DrawString(ArabicTextHelper.Fix("صفحة: " & pageIndex), hdrRegFont, XBrushes.Black, New XRect(margin, contentBottom - 18.0, pWidth, 16), XStringFormats.TopRight)

            ' 4. Dynamic Separator Line
            currentY = contentBottom + 7.0
            gfx.DrawLine(New XPen(XColors.DarkGray, 1.5), margin, currentY, margin + pWidth, currentY)
            currentY += 10.0
        End Sub

        ' ===================================================
        ' Export Product Movements to CSV
        ' ===================================================
        Public Shared Sub ExportProductMovementsToCsv(movements As List(Of ProductMovement), productName As String)
            Try
                If movements Is Nothing OrElse movements.Count = 0 Then
                    MessageBox.Show("لا توجد حركات للتصدير", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير حركات الصنف إلى CSV"
                dlg.Filter = "CSV Files (*.csv)|*.csv"

                Dim safeName = productName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "حركات_الصنف_" & safeName & "_" & DateTime.Now.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                    sw.WriteLine("تقرير حركات الصنف: " & productName)
                    sw.WriteLine("تاريخ الطباعة: " & DateTime.Now.ToString("yyyy/MM/dd HH:mm"))
                    sw.WriteLine()

                    ' --- Table Headers ---
                    Dim headers = {"رقم الفاتورة", "التاريخ", "النوع", "الاتجاه", "الكمية", "السعر", "الإجمالي", "العميل/المورد"}
                    sw.WriteLine(String.Join(",", headers))

                    ' --- Data Rows ---
                    For Each item In movements
                        Dim row = {
                            item.InvID.ToString(),
                            item.InvDate.ToString("yyyy/MM/dd"),
                            """" & If(item.InvTypeName, "").Replace("""", """""") & """",
                            item.MovementDirection,
                            item.Quantity.ToString("F2"),
                            item.UnitPrice.ToString("F3"),
                            item.TotalPrice.ToString("F3"),
                            """" & If(item.PartnerName, "").Replace("""", """""") & """"
                        }
                        sw.WriteLine(String.Join(",", row))
                    Next
                    AppendSignaturesToCsv(sw)
                End Using

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("حدث خطأ أثناء التصدير: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Product Movements to PDF
        ' ===================================================
        Public Shared Sub ExportProductMovementsToPdf(movements As List(Of ProductMovement), productName As String, Optional summary As ProductCardSummary = Nothing, Optional warehouses As List(Of WarehouseStock) = Nothing)
            Try
                If movements Is Nothing OrElse movements.Count = 0 Then
                    MessageBox.Show("لا توجد حركات لطباعتها", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير حركات الصنف إلى PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"

                Dim safeName = productName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "حركات_الصنف_" & safeName & "_" & DateTime.Now.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                doc.Info.Title = "حركات الصنف - " & productName

                Dim pageCount = 0
                Dim margin = 30.0

                Dim drawHeaderFunc = Function(ByRef p As PdfPage) As XGraphics
                                         Dim g = XGraphics.FromPdfPage(p)
                                         Dim currentY = margin
                                         Dim pWidth = p.Width.Point - margin * 2
                                         pageCount += 1
                                         DrawReportHeader(g, company, p, currentY, margin, pWidth, pageCount)
                                         Return g
                                     End Function

                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                page.Orientation = PdfSharp.PageOrientation.Portrait
                Dim gfx = drawHeaderFunc(page)

                Dim pageWidth = page.Width.Point - margin * 2
                Dim y = margin + 80

                ' Title
                gfx.DrawString(ArabicTextHelper.Fix("تقرير حركات الصنف: " & productName), CreateCairoPdfFont(16, XFontStyle.Bold),
                               XBrushes.Black, New XRect(margin, y, pageWidth, 25), XStringFormats.TopCenter)
                y += 35

                ' --- Product Summary Section ---
                If summary IsNot Nothing Then
                    Dim summaryFont = CreateCairoPdfFont(10, XFontStyle.Bold)
                    Dim valueFont = CreateCairoPdfFont(10, XFontStyle.Regular)

                    ' Row 1: Barcode & Avg Cost
                    gfx.DrawString(ArabicTextHelper.Fix("الباركود:   " & If(summary.Barcode, "-")), summaryFont, XBrushes.DarkSlateGray, margin, y)
                    gfx.DrawString(ArabicTextHelper.Fix("متوسط التكلفة: " & summary.AvgCost.ToString("N3")), summaryFont, XBrushes.DarkSlateGray, margin + 250, y)
                    gfx.DrawString(ArabicTextHelper.Fix("إجمالي الرصيد: " & summary.Balance.ToString("N2")), summaryFont, XBrushes.DarkBlue, margin + 400, y)
                    y += 20

                    ' Row 2: In/Out Totals
                    gfx.DrawString(ArabicTextHelper.Fix("إجمالي الإيرادات (وارد): " & summary.TotalInQty.ToString("N2") & " / " & summary.TotalInValue.ToString("N3")), summaryFont, XBrushes.DarkGreen, margin, y)
                    gfx.DrawString(ArabicTextHelper.Fix("إجمالي الصادرات (صادر): " & summary.TotalOutQty.ToString("N2") & " / " & summary.TotalOutValue.ToString("N3")), summaryFont, XBrushes.DarkRed, margin + 250, y)
                    y += 25
                End If

                ' --- Warehouse Stocks Section ---
                If warehouses IsNot Nothing AndAlso warehouses.Count > 0 Then
                    Dim whFont = CreateCairoPdfFont(9, XFontStyle.Bold)
                    gfx.DrawString(ArabicTextHelper.Fix("رصيد المستودعات:"), whFont, XBrushes.Black, margin, y)
                    y += 15

                    Dim whX = margin
                    For Each wh In warehouses
                        Dim whText = wh.WarehouseName & ": " & wh.CurrentQty.ToString("N2")
                        gfx.DrawString(ArabicTextHelper.Fix(whText), CreateCairoPdfFont(9, XFontStyle.Regular), XBrushes.DarkSlateGray, whX, y)
                        whX += 130
                        If whX > pageWidth - 100 Then
                            whX = margin
                            y += 15
                        End If
                    Next
                    y += 25
                Else
                    y += 10
                End If

                ' Table header
                Dim cols() As Double = {50, 70, 70, 50, 60, 60, 150}
                Dim headers() As String = {"الفاتورة", "التاريخ", "النوع", "الاتجاه", "الكمية", "الإجمالي", "الجهة"}
                Dim headerBrush As New XSolidBrush(XColor.FromArgb(41, 128, 185))

                Dim x = margin
                For i = 0 To headers.Length - 1
                    gfx.DrawRectangle(headerBrush, x, y, cols(i), 18)
                    gfx.DrawString(ArabicTextHelper.Fix(headers(i)), fontBold, XBrushes.White, New XRect(x + 2, y + 2, cols(i) - 4, 16), XStringFormats.TopLeft)
                    x += cols(i)
                Next
                y += 18

                ' Table rows
                Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 249, 250))
                Dim rowIndex = 0
                Dim sigReserveMov As Double = GetSignatureReserveHeight(company)
                For Each item In movements
                    Dim tailMovRes As Double = If(movements.Count >= 2 AndAlso rowIndex = movements.Count - 1, sigReserveMov, 0.0)
                    If y + 16.0 + tailMovRes > page.Height.Point - margin - 24 Then
                        page = doc.AddPage()
                        page.Size = PdfSharp.PageSize.A4
                        page.Orientation = PdfSharp.PageOrientation.Portrait
                        gfx = drawHeaderFunc(page)
                        y = margin + 80

                        x = margin
                        For i = 0 To headers.Length - 1
                            gfx.DrawRectangle(headerBrush, x, y, cols(i), 18)
                            gfx.DrawString(ArabicTextHelper.Fix(headers(i)), fontBold, XBrushes.White, New XRect(x + 2, y + 2, cols(i) - 4, 16), XStringFormats.TopLeft)
                            x += cols(i)
                        Next
                        y += 18
                    End If

                    If rowIndex Mod 2 = 0 Then
                        gfx.DrawRectangle(altBrush, margin, y, pageWidth, 16)
                    End If

                    x = margin
                    Dim partner = If(item.PartnerName, "")
                    Dim rowData() As String = {
                        item.InvID.ToString(),
                        item.InvDate.ToString("yyyy/MM/dd"),
                        If(item.InvTypeName, ""),
                        item.MovementDirection,
                        item.Quantity.ToString("F2"),
                        item.TotalPrice.ToString("N3"),
                        If(partner.Length > 25, partner.Substring(0, 25) & "...", partner)
                    }

                    For i = 0 To rowData.Length - 1
                        Dim brush = If(i = 3 AndAlso rowData(i) = "IN", New XSolidBrush(XColor.FromArgb(39, 174, 96)),
                                    If(i = 3 AndAlso rowData(i) = "OUT", New XSolidBrush(XColor.FromArgb(192, 57, 43)), XBrushes.Black))

                        gfx.DrawString(ArabicTextHelper.Fix(rowData(i)), fontSmall, brush, New XRect(x + 2, y + 2, cols(i) - 4, 14), XStringFormats.TopLeft)
                        x += cols(i)
                    Next

                    gfx.DrawRectangle(XPens.LightGray, margin, y, pageWidth, 16)
                    y += 16
                    rowIndex += 1
                Next

                DrawReportSignaturesPdf(doc, gfx, page, y, margin, pageWidth, company,
                    Function() As XGraphics
                        Dim np = doc.AddPage()
                        np.Size = PdfSharp.PageSize.A4
                        Dim ng = XGraphics.FromPdfPage(np)
                        pageCount += 1
                        Dim curY As Double = margin
                        DrawReportHeader(ng, company, np, curY, margin, pageWidth, pageCount)
                        Return ng
                    End Function)

                doc.Save(dlg.FileName)
                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("حدث خطأ أثناء التصدير: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Quote to CSV
        ' ===================================================
        Public Shared Sub ExportQuoteToCsv(quote As QuoteHeader, customerName As String)
            Try
                If quote Is Nothing OrElse quote.Details Is Nothing OrElse quote.Details.Count = 0 Then
                    MessageBox.Show("لا يوجد بيانات لتصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير عرض الأسعار - CSV"
                dlg.Filter = "CSV Files (*.csv)|*.csv"
                Dim safeName = customerName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "عرض_اسعار_" & safeName & "_" & quote.QuoteDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                    ' Header
                    sw.WriteLine("عرض أسعار")
                    sw.WriteLine("العميل:," & customerName)
                    sw.WriteLine("تاريخ العرض:," & quote.QuoteDate.ToString("yyyy/MM/dd"))
                    Dim expiry As String = If(quote.ExpiryDate.HasValue, quote.ExpiryDate.Value.ToString("yyyy/MM/dd"), "غير محدد")
                    sw.WriteLine("صالح حتى:," & expiry)
                    sw.WriteLine("الحالة:," & If(quote.IsActive, "فعال", "غير فعال"))
                    If Not String.IsNullOrWhiteSpace(quote.Notes) Then
                        sw.WriteLine("ملاحظات:,""" & quote.Notes.Replace("""", """""") & """")
                    End If
                    sw.WriteLine()
                    sw.WriteLine("م,كود الصنف,اسم الصنف,الوحدة,سعر العرض")

                    For i As Integer = 0 To quote.Details.Count - 1
                        Dim d = quote.Details(i)
                        Dim name As String = """" & If(d.ProductName, "").Replace("""", """""") & """"
                        sw.WriteLine($"{i + 1},{If(d.Barcode, "")},{name},{If(d.UnitName, "")},{d.QuotedPrice:N3}")
                    Next
                End Using

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء التصدير: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Quote to PDF (PdfSharp)
        ' ===================================================
        Public Shared Sub ExportQuoteToPdf(quote As QuoteHeader, customerName As String)
            Try
                If quote Is Nothing OrElse quote.Details Is Nothing OrElse quote.Details.Count = 0 Then
                    MessageBox.Show("لا يوجد بيانات لتصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير عرض الأسعار - PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                Dim safeName = customerName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "عرض_اسعار_" & safeName & "_" & quote.QuoteDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                doc.Info.Title = "عرض أسعار - " & customerName
                doc.Info.Author = "Vegtablity ERP"

                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                Dim margin As Double = 35
                Dim pageCount As Integer = 0

                ' ── Initial page ──
                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim pageWidth = page.Width.Point - margin * 2
                Dim currentY As Double = margin
                pageCount += 1
                DrawReportHeader(gfx, company, page, currentY, margin, pageWidth, pageCount)
                Dim y As Double = currentY

                ' ── Quote title ──
                Dim titleFont = CreateCairoPdfFont(16, XFontStyle.Bold)
                gfx.DrawString(ArabicTextHelper.Fix("عرض أسعار"), titleFont, XBrushes.Black,
                               New XRect(margin, y, pageWidth, 25), XStringFormats.TopCenter)
                y += 30

                ' ── Info card (background box) ──
                Dim infoH As Double = If(String.IsNullOrWhiteSpace(quote.Notes), 42, 56)
                gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(241, 245, 249)), margin, y, pageWidth, infoH)
                gfx.DrawRectangle(XPens.LightGray, margin, y, pageWidth, infoH)

                Dim lbf = CreateCairoPdfFont(9, XFontStyle.Bold)
                Dim lvf = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim col1 As Double = margin + 5
                Dim col2 As Double = margin + pageWidth / 2 + 5

                ' Row 1
                gfx.DrawString(ArabicTextHelper.Fix("العميل:"), lbf, XBrushes.DarkGray, col1, y + 8)
                gfx.DrawString(ArabicTextHelper.Fix(customerName), CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.Black, col1 + 35, y + 8)

                gfx.DrawString(ArabicTextHelper.Fix("تاريخ العرض:"), lbf, XBrushes.DarkGray, col2, y + 8)
                gfx.DrawString(quote.QuoteDate.ToString("dd/MM/yyyy"), lvf, XBrushes.Black, col2 + 55, y + 8)

                ' Row 2
                Dim expiry As String = If(quote.ExpiryDate.HasValue, quote.ExpiryDate.Value.ToString("dd/MM/yyyy"), "غير محدد")
                gfx.DrawString(ArabicTextHelper.Fix("صالح حتى:"), lbf, XBrushes.DarkGray, col1, y + 22)
                gfx.DrawString(expiry, lvf, XBrushes.Black, col1 + 35, y + 22)

                gfx.DrawString(ArabicTextHelper.Fix("الحالة:"), lbf, XBrushes.DarkGray, col2, y + 22)
                Dim statusBrush = If(quote.IsActive, New XSolidBrush(XColor.FromArgb(22, 163, 74)), XBrushes.Gray)
                gfx.DrawString(ArabicTextHelper.Fix(If(quote.IsActive, "فعال", "غير فعال")), CreateCairoPdfFont(9, XFontStyle.Bold), statusBrush, col2 + 35, y + 22)

                ' Row 3 - notes
                If Not String.IsNullOrWhiteSpace(quote.Notes) Then
                    gfx.DrawString(ArabicTextHelper.Fix("ملاحظات:"), lbf, XBrushes.DarkGray, col1, y + 36)
                    gfx.DrawString(ArabicTextHelper.Fix(quote.Notes), lvf, XBrushes.Black, col1 + 35, y + 36)
                End If
                y += infoH + 10

                ' ── Table header ──
                Dim colW() As Double = {pageWidth * 0.05, pageWidth * 0.18, pageWidth * 0.45, pageWidth * 0.15, pageWidth * 0.17}
                Dim colHdr() As String = {"م", "كود الصنف", "اسم الصنف", "الوحدة", "سعر العرض"}
                Dim rowH As Double = 16
                Dim headerBrush As New XSolidBrush(XColor.FromArgb(79, 70, 229))

                Dim hx As Double = margin
                gfx.DrawRectangle(headerBrush, margin, y, pageWidth, rowH)
                For c = 0 To colHdr.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(colHdr(c)), lbf, XBrushes.White,
                                   New XRect(hx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                    hx += colW(c)
                Next
                y += rowH

                ' ── Table rows ──
                Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 250, 252))
                For i = 0 To quote.Details.Count - 1
                    ' New page if needed
                    If y > page.Height.Point - margin - 30 Then
                        page = doc.AddPage()
                        page.Size = PdfSharp.PageSize.A4
                        gfx = XGraphics.FromPdfPage(page)
                        currentY = margin
                        pageCount += 1
                        DrawReportHeader(gfx, company, page, currentY, margin, pageWidth, pageCount)
                        y = currentY
                        ' Redraw header
                        hx = margin
                        gfx.DrawRectangle(headerBrush, margin, y, pageWidth, rowH)
                        For c = 0 To colHdr.Length - 1
                            gfx.DrawString(ArabicTextHelper.Fix(colHdr(c)), lbf, XBrushes.White,
                                           New XRect(hx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                            hx += colW(c)
                        Next
                        y += rowH
                    End If

                    Dim d = quote.Details(i)
                    If i Mod 2 = 1 Then gfx.DrawRectangle(altBrush, margin, y, pageWidth, rowH)
                    gfx.DrawLine(XPens.LightGray, margin, y + rowH, margin + pageWidth, y + rowH)

                    Dim cells() As String = {
                        (i + 1).ToString(),
                        If(d.Barcode, ""),
                        If(d.ProductName, ""),
                        If(d.UnitName, ""),
                        d.QuotedPrice.ToString("N3")
                    }
                    Dim cx As Double = margin
                    For c = 0 To cells.Length - 1
                        gfx.DrawString(ArabicTextHelper.Fix(cells(c)), lvf, XBrushes.Black,
                                       New XRect(cx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                        cx += colW(c)
                    Next
                    y += rowH
                Next

                ' ── Footer: total count ──
                y += 8
                gfx.DrawString(ArabicTextHelper.Fix($"إجمالي الأصناف: {quote.Details.Count} صنف"),
                               lbf, XBrushes.Black, New XRect(margin, y, pageWidth, 16), XStringFormats.TopLeft)
                gfx.DrawString($"صفحة {pageCount}",
                               lvf, XBrushes.DarkGray, New XRect(margin, y, pageWidth, 16), XStringFormats.TopRight)

                doc.Save(dlg.FileName)
                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير PDF: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Invoice to PDF (PdfSharp)
        ' ===================================================
        Public Shared Sub ExportInvoiceToPdf(reportData As Models.InvoiceReportData, isPurchase As Boolean)
            Try
                If reportData Is Nothing OrElse reportData.Header Is Nothing OrElse reportData.Details Is Nothing OrElse reportData.Details.Count = 0 Then
                    MessageBox.Show("لا يوجد بيانات لتصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                Dim titleText As String = If(isPurchase, "فاتورة مشتريات", "فاتورة مبيعات")
                dlg.Title = "تصدير " & titleText & " - PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                
                Dim partnerLabel As String = If(isPurchase, "المورد", "العميل")
                Dim partnerName = If(reportData.Header.PartnerName, partnerLabel)
                Dim safeName = partnerName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = If(isPurchase, "فاتورة_مشتريات_", "فاتورة_مبيعات_") & safeName & "_" & reportData.Header.InvDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                doc.Info.Title = titleText & " - " & partnerName
                doc.Info.Author = "Vegtablity ERP"

                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                Dim margin As Double = 35
                Dim pageCount As Integer = 0

                ' ── Initial page ──
                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim pageWidth = page.Width.Point - margin * 2
                Dim currentY As Double = margin
                pageCount += 1
                DrawReportHeader(gfx, company, page, currentY, margin, pageWidth, pageCount)
                Dim y As Double = currentY

                ' ── Title ──
                Dim titleFont = CreateCairoPdfFont(16, XFontStyle.Bold)
                gfx.DrawString(ArabicTextHelper.Fix(titleText), titleFont, XBrushes.Black,
                               New XRect(margin, y, pageWidth, 25), XStringFormats.TopCenter)
                y += 30

                ' ── Info card (background box) ──
                Dim infoH As Double = If(String.IsNullOrWhiteSpace(reportData.Header.Notes), 42, 56)
                gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(241, 245, 249)), margin, y, pageWidth, infoH)
                gfx.DrawRectangle(XPens.LightGray, margin, y, pageWidth, infoH)

                Dim lbf = CreateCairoPdfFont(9, XFontStyle.Bold)
                Dim lvf = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim col1 As Double = margin + 5
                Dim col2 As Double = margin + pageWidth / 2 + 5

                ' Row 1
                gfx.DrawString(ArabicTextHelper.Fix(partnerLabel & ":"), lbf, XBrushes.DarkGray, col1, y + 8)
                gfx.DrawString(ArabicTextHelper.Fix(partnerName), CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.Black, col1 + 45, y + 8)

                gfx.DrawString(ArabicTextHelper.Fix("رقم الفاتورة:"), lbf, XBrushes.DarkGray, col2, y + 8)
                gfx.DrawString(reportData.Header.InvID.ToString(), lvf, XBrushes.Black, col2 + 65, y + 8)

                ' Row 2
                gfx.DrawString(ArabicTextHelper.Fix("تاريخ الفاتورة:"), lbf, XBrushes.DarkGray, col1, y + 22)
                gfx.DrawString(reportData.Header.InvDate.ToString("dd/MM/yyyy"), lvf, XBrushes.Black, col1 + 55, y + 22)

                gfx.DrawString(ArabicTextHelper.Fix("الحساب:"), lbf, XBrushes.DarkGray, col2, y + 22)
                gfx.DrawString(If(reportData.Header.AccountCode, ""), lvf, XBrushes.Black, col2 + 65, y + 22)

                ' Row 3 - notes
                If Not String.IsNullOrWhiteSpace(reportData.Header.Notes) Then
                    gfx.DrawString(ArabicTextHelper.Fix("ملاحظات:"), lbf, XBrushes.DarkGray, col1, y + 36)
                    gfx.DrawString(ArabicTextHelper.Fix(reportData.Header.Notes), lvf, XBrushes.Black, col1 + 45, y + 36)
                End If
                y += infoH + 10

                ' ── Table header ──
                Dim colW() As Double = {pageWidth * 0.05, pageWidth * 0.40, pageWidth * 0.15, pageWidth * 0.12, pageWidth * 0.13, pageWidth * 0.15}
                Dim colHdr() As String = {"م", "اسم الصنف", "الوحدة", "الكمية", "السعر", "الإجمالي"}
                Dim rowH As Double = 16
                Dim headerBrush As New XSolidBrush(XColor.FromArgb(79, 70, 229))

                Dim hx As Double = margin
                gfx.DrawRectangle(headerBrush, margin, y, pageWidth, rowH)
                For c = 0 To colHdr.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(colHdr(c)), lbf, XBrushes.White,
                                   New XRect(hx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                    hx += colW(c)
                Next
                y += rowH

                ' ── Table rows ──
                Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 250, 252))
                For i = 0 To reportData.Details.Count - 1
                    ' New page if needed
                    If y > page.Height.Point - margin - 50 Then
                        page = doc.AddPage()
                        page.Size = PdfSharp.PageSize.A4
                        gfx = XGraphics.FromPdfPage(page)
                        currentY = margin
                        pageCount += 1
                        DrawReportHeader(gfx, company, page, currentY, margin, pageWidth, pageCount)
                        y = currentY
                        ' Redraw header
                        hx = margin
                        gfx.DrawRectangle(headerBrush, margin, y, pageWidth, rowH)
                        For c = 0 To colHdr.Length - 1
                            gfx.DrawString(ArabicTextHelper.Fix(colHdr(c)), lbf, XBrushes.White,
                                           New XRect(hx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                            hx += colW(c)
                        Next
                        y += rowH
                    End If

                    Dim d = reportData.Details(i)
                    If i Mod 2 = 1 Then gfx.DrawRectangle(altBrush, margin, y, pageWidth, rowH)
                    gfx.DrawLine(XPens.LightGray, margin, y + rowH, margin + pageWidth, y + rowH)

                    Dim cells() As String = {
                        (i + 1).ToString(),
                        If(d.ProductName, ""),
                        If(d.UnitName, ""),
                        d.Quantity.ToString("N2"),
                        d.UnitPrice.ToString("N3"),
                        d.TotalPrice.ToString("N3")
                    }
                    Dim cx As Double = margin
                    For c = 0 To cells.Length - 1
                        gfx.DrawString(ArabicTextHelper.Fix(cells(c)), lvf, XBrushes.Black,
                                       New XRect(cx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                        cx += colW(c)
                    Next
                    y += rowH
                Next

                ' ── Net Amount & Tafqeet ──
                If y > page.Height.Point - margin - 80 Then
                    page = doc.AddPage()
                    page.Size = PdfSharp.PageSize.A4
                    gfx = XGraphics.FromPdfPage(page)
                    currentY = margin
                    pageCount += 1
                    DrawReportHeader(gfx, company, page, currentY, margin, pageWidth, pageCount)
                    y = currentY
                End If

                y += 10
                Dim footerBg = New XSolidBrush(XColor.FromArgb(241, 245, 249))
                gfx.DrawRectangle(footerBg, margin, y, pageWidth, 30)
                gfx.DrawRectangle(XPens.LightGray, margin, y, pageWidth, 30)

                Dim currencySym As String = "دينار كويتي"
                If company IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(company.CurrencySymbol) Then
                    currencySym = company.CurrencySymbol
                End If
                Dim netText As String = $"الصافي الإجمالي: {reportData.Header.TotalAmount.ToString("N3")} {currencySym}"
                Dim tafqeet As String = CurrencyToLetters.Convert(reportData.Header.TotalAmount, currencySym, "", 3)
                Dim tafqeetText As String = $"فقط {tafqeet} لا غير"

                gfx.DrawString(ArabicTextHelper.Fix(netText), CreateCairoPdfFont(10, XFontStyle.Bold), XBrushes.Black,
                               New XRect(margin + 10, y + 5, pageWidth - 20, 12), XStringFormats.TopRight)
                gfx.DrawString(ArabicTextHelper.Fix(tafqeetText), CreateCairoPdfFont(9, XFontStyle.Regular), XBrushes.DarkGray,
                               New XRect(margin + 10, y + 17, pageWidth - 20, 12), XStringFormats.TopRight)

                y += 35
                gfx.DrawString(ArabicTextHelper.Fix($"إجمالي الأصناف: {reportData.Details.Count} صنف"),
                               lbf, XBrushes.Black, New XRect(margin, y, pageWidth, 16), XStringFormats.TopLeft)
                gfx.DrawString($"صفحة {pageCount}",
                               lvf, XBrushes.DarkGray, New XRect(margin, y, pageWidth, 16), XStringFormats.TopRight)

                doc.Save(dlg.FileName)
                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير PDF: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Generate Empty Excel Template for Quote Import
        ' Uses DocumentFormat.OpenXml (no extra DLL deps)
        ' ===================================================
        Public Shared Sub ExportQuoteTemplate()
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "حفظ قالب Excel"
                dlg.Filter = "Excel Files (*.xlsx)|*.xlsx"
                dlg.FileName = "قالب_استيراد_عرض_اسعار"

                If dlg.ShowDialog() <> True Then Return

                ' Build a minimal valid xlsx using Open XML SDK
                Using doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(
                            dlg.FileName, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook)

                    Dim wbPart = doc.AddWorkbookPart()
                    wbPart.Workbook = New DocumentFormat.OpenXml.Spreadsheet.Workbook()

                    Dim wsPart = wbPart.AddNewPart(Of DocumentFormat.OpenXml.Packaging.WorksheetPart)()
                    Dim sheetData As New DocumentFormat.OpenXml.Spreadsheet.SheetData()
                    wsPart.Worksheet = New DocumentFormat.OpenXml.Spreadsheet.Worksheet(sheetData)

                    Dim sheets = wbPart.Workbook.AppendChild(New DocumentFormat.OpenXml.Spreadsheet.Sheets())
                    sheets.AppendChild(New DocumentFormat.OpenXml.Spreadsheet.Sheet() With {
                        .Id = wbPart.GetIdOfPart(wsPart),
                        .SheetId = 1,
                        .Name = "عرض الأسعار"
                    })

                    ' Helper to create a text cell
                    Dim makeCell As Func(Of String, String, DocumentFormat.OpenXml.Spreadsheet.Cell) =
                        Function(cellRef As String, value As String)
                            Dim c As New DocumentFormat.OpenXml.Spreadsheet.Cell()
                            c.CellReference = cellRef
                            c.DataType = DocumentFormat.OpenXml.Spreadsheet.CellValues.InlineString
                            c.InlineString = New DocumentFormat.OpenXml.Spreadsheet.InlineString(
                                New DocumentFormat.OpenXml.Spreadsheet.Text(value))
                            Return c
                        End Function

                    ' Row 1 — headers
                    Dim row1 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 1}
                    row1.AppendChild(makeCell("A1", "كود الصنف (Barcode)"))
                    row1.AppendChild(makeCell("B1", "اسم الصنف"))
                    row1.AppendChild(makeCell("C1", "سعر العرض"))
                    sheetData.AppendChild(row1)

                    ' Row 2 — sample
                    Dim row2 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 2}
                    row2.AppendChild(makeCell("A2", "12345"))
                    row2.AppendChild(makeCell("B2", "توماتة"))
                    row2.AppendChild(makeCell("C2", "0.500"))
                    sheetData.AppendChild(row2)

                    ' Row 3 — sample
                    Dim row3 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 3}
                    row3.AppendChild(makeCell("A3", "22222"))
                    row3.AppendChild(makeCell("B3", "خيار"))
                    row3.AppendChild(makeCell("C3", "0.350"))
                    sheetData.AppendChild(row3)

                    ' Row 5 — note
                    Dim row5 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 5}
                    row5.AppendChild(makeCell("A5", "ملاحظة: عمود 'كود الصنف' إلزامي. 'سعر العرض' اختياري — إذا تُرك فارغاً يُستخدم السعر الافتراضي للصنف."))
                    sheetData.AppendChild(row5)

                    wbPart.Workbook.Save()
                End Using

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء إنشاء القالب: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Import Quote Details from Excel (Open XML SDK)
        ' Returns list of QuoteDetail rows (unmatched flagged)
        ' ===================================================
        Public Shared Function ImportQuoteFromExcel(products As IList(Of Product), Optional productService As ProductService = Nothing) As List(Of QuoteDetail)
            Dim result As New List(Of QuoteDetail)

            Try
                Dim dlg As New OpenFileDialog()
                dlg.Title = "استيراد عرض أسعار من Excel"
                dlg.Filter = "Excel Files (*.xlsx)|*.xlsx"

                If dlg.ShowDialog() <> True Then Return Nothing

                Using doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(dlg.FileName, False)
                    Dim wbPart = doc.WorkbookPart
                    If wbPart Is Nothing Then Return Nothing

                    ' Get first sheet
                    Dim sheet = wbPart.Workbook.Descendants(Of DocumentFormat.OpenXml.Spreadsheet.Sheet).FirstOrDefault()
                    If sheet Is Nothing Then Return Nothing

                    Dim wsPart = TryCast(wbPart.GetPartById(sheet.Id), DocumentFormat.OpenXml.Packaging.WorksheetPart)
                    If wsPart Is Nothing Then Return Nothing

                    ' Shared strings table for string cells
                    Dim sstPart = wbPart.SharedStringTablePart
                    Dim sharedStrings As New List(Of String)
                    If sstPart IsNot Nothing Then
                        For Each item In sstPart.SharedStringTable.Elements(Of DocumentFormat.OpenXml.Spreadsheet.SharedStringItem)()
                            sharedStrings.Add(item.InnerText)
                        Next
                    End If

                    ' Helper to get cell text value
                    Dim getCellValue As Func(Of DocumentFormat.OpenXml.Spreadsheet.Cell, String) =
                        Function(c As DocumentFormat.OpenXml.Spreadsheet.Cell) As String
                            If c Is Nothing OrElse c.CellValue Is Nothing Then Return ""
                            Dim raw = c.CellValue.InnerText.Trim()
                            If c.DataType IsNot Nothing AndAlso c.DataType.Value = DocumentFormat.OpenXml.Spreadsheet.CellValues.SharedString Then
                                Dim idx As Integer
                                If Integer.TryParse(raw, idx) AndAlso idx < sharedStrings.Count Then
                                    Return sharedStrings(idx)
                                End If
                            ElseIf c.DataType IsNot Nothing AndAlso c.DataType.Value = DocumentFormat.OpenXml.Spreadsheet.CellValues.InlineString Then
                                Return If(c.InlineString?.InnerText, raw)
                            End If
                            Return raw
                        End Function

                    ' Read all rows — skip row 1 (header)
                    Dim rows = wsPart.Worksheet.Descendants(Of DocumentFormat.OpenXml.Spreadsheet.Row)().
                                      Where(Function(r) r.RowIndex.HasValue AndAlso r.RowIndex.Value > CUInt(1)).ToList()

                    If rows.Count = 0 Then
                        MessageBox.Show("الملف لا يحتوي على بيانات بعد السطر الأول.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                        Return Nothing
                    End If

                    Dim addedBarcodes As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

                    For Each row In rows
                        ' Get cells by column letter
                        Dim cells = row.Elements(Of DocumentFormat.OpenXml.Spreadsheet.Cell)().ToList()

                        Dim getCol As Func(Of String, String) =
                            Function(col As String) As String
                                Dim c = cells.FirstOrDefault(Function(x) x.CellReference.HasValue AndAlso
                                                              x.CellReference.Value.StartsWith(col, StringComparison.OrdinalIgnoreCase))
                                Return getCellValue(c)
                            End Function

                        Dim barcodeVal = getCol("A").Trim()
                        Dim nameVal = getCol("B").Trim()
                        Dim priceVal = getCol("C").Trim()

                        If String.IsNullOrEmpty(barcodeVal) AndAlso String.IsNullOrEmpty(nameVal) Then Continue For

                        Dim quotedPrice As Decimal = 0
                        Decimal.TryParse(priceVal.Replace(",", "."), Globalization.NumberStyles.Any,
                                         Globalization.CultureInfo.InvariantCulture, quotedPrice)

                        ' ── Match product ──
                        Dim matchedProduct As Product = Nothing

                        If Not String.IsNullOrEmpty(barcodeVal) Then
                            matchedProduct = products.FirstOrDefault(
                                Function(p) p.Barcode IsNot Nothing AndAlso
                                            p.Barcode.Trim().Equals(barcodeVal, StringComparison.OrdinalIgnoreCase))
                        End If

                        If matchedProduct Is Nothing AndAlso Not String.IsNullOrEmpty(nameVal) Then
                            matchedProduct = products.FirstOrDefault(
                                Function(p) p.SearchText IsNot Nothing AndAlso
                                            p.SearchText.ToLower().Contains(nameVal.ToLower()))
                        End If

                        ' ── Try global lookup if not found in the passed list ──
                        If matchedProduct Is Nothing AndAlso productService IsNot Nothing AndAlso Not String.IsNullOrEmpty(barcodeVal) Then
                            matchedProduct = productService.GetProductByBarcode(barcodeVal)
                        End If

                        ' ── Duplicate guard ──
                        If matchedProduct IsNot Nothing Then
                            Dim key = matchedProduct.ProductID.ToString()
                            If addedBarcodes.Contains(key) Then Continue For
                            addedBarcodes.Add(key)
                        End If

                        ' ── Build row ──
                        If matchedProduct IsNot Nothing Then
                            result.Add(New QuoteDetail() With {
                                .ProductID = matchedProduct.ProductID,
                                .Barcode = matchedProduct.Barcode,
                                .ProductName = matchedProduct.ProductName,
                                .UnitName = matchedProduct.UnitName,
                                .QuotedPrice = If(quotedPrice > 0, quotedPrice, matchedProduct.SalePrice),
                                .IsUnmatched = False
                            })
                        Else
                            result.Add(New QuoteDetail() With {
                                .ProductID = 0,
                                .Barcode = barcodeVal,
                                .ProductName = If(Not String.IsNullOrEmpty(nameVal), nameVal, $"[غير معروف: {barcodeVal}]"),
                                .UnitName = "",
                                .QuotedPrice = quotedPrice,
                                .IsUnmatched = True
                            })
                        End If
                    Next
                End Using

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء الاستيراد: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
                Return Nothing
            End Try

            Return result
        End Function

        ' ===================================================
        ' Export Purchase Quote to CSV
        ' ===================================================
        Public Shared Sub ExportPurchaseQuoteToCsv(quote As PurchaseQuoteHeader, supplierName As String)
            Try
                If quote Is Nothing OrElse quote.Details Is Nothing OrElse quote.Details.Count = 0 Then
                    MessageBox.Show("لا يوجد بيانات لتصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير عرض المشتريات - CSV"
                dlg.Filter = "CSV Files (*.csv)|*.csv"
                Dim safeName = supplierName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "عرض_مشتريات_" & safeName & "_" & quote.QuoteDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                    sw.WriteLine("عرض مشتريات")
                    sw.WriteLine("المورد:," & supplierName)
                    sw.WriteLine("تاريخ العرض:," & quote.QuoteDate.ToString("yyyy/MM/dd"))
                    Dim expiry As String = If(quote.ExpiryDate.HasValue, quote.ExpiryDate.Value.ToString("yyyy/MM/dd"), "غير محدد")
                    sw.WriteLine("صالح حتى:," & expiry)
                    If Not String.IsNullOrWhiteSpace(quote.Notes) Then
                        sw.WriteLine("ملاحظات:,""" & quote.Notes.Replace("""", """""") & """")
                    End If
                    sw.WriteLine()
                    sw.WriteLine("م,كود الصنف,اسم الصنف,الوحدة,سعر الشراء")

                    For i As Integer = 0 To quote.Details.Count - 1
                        Dim d = quote.Details(i)
                        Dim name As String = """" & If(d.ProductName, "").Replace("""", """""") & """"
                        sw.WriteLine($"{i + 1},{If(d.Barcode, "")},{name},{If(d.UnitName, "")},{d.UnitPrice:N3}")
                    Next
                End Using

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء التصدير: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Purchase Quote to PDF (PdfSharp)
        ' ===================================================
        Public Shared Sub ExportPurchaseQuoteToPdf(quote As PurchaseQuoteHeader, supplierName As String)
            Try
                If quote Is Nothing OrElse quote.Details Is Nothing OrElse quote.Details.Count = 0 Then
                    MessageBox.Show("لا يوجد بيانات لتصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير عرض المشتريات - PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                Dim safeName = supplierName
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "عرض_مشتريات_" & safeName & "_" & quote.QuoteDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                doc.Info.Title = "عرض مشتريات - " & supplierName
                doc.Info.Author = "Vegtablity ERP"

                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                Dim margin As Double = 35
                Dim pageCount As Integer = 0

                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim pageWidth = page.Width.Point - margin * 2
                Dim currentY As Double = margin
                pageCount += 1
                DrawReportHeader(gfx, company, page, currentY, margin, pageWidth, pageCount)
                Dim y As Double = currentY

                Dim titleFont = CreateCairoPdfFont(16, XFontStyle.Bold)
                gfx.DrawString(ArabicTextHelper.Fix("عرض أسعار مشتريات"), titleFont, XBrushes.Black,
                               New XRect(margin, y, pageWidth, 25), XStringFormats.TopCenter)
                y += 30

                Dim infoH As Double = If(String.IsNullOrWhiteSpace(quote.Notes), 42, 56)
                gfx.DrawRectangle(New XSolidBrush(XColor.FromArgb(241, 245, 249)), margin, y, pageWidth, infoH)
                gfx.DrawRectangle(XPens.LightGray, margin, y, pageWidth, infoH)

                Dim lbf = CreateCairoPdfFont(9, XFontStyle.Bold)
                Dim lvf = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim col1 As Double = margin + 5
                Dim col2 As Double = margin + pageWidth / 2 + 5

                gfx.DrawString(ArabicTextHelper.Fix("المورد:"), lbf, XBrushes.DarkGray, col1, y + 8)
                gfx.DrawString(ArabicTextHelper.Fix(supplierName), CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.Black, col1 + 35, y + 8)

                gfx.DrawString(ArabicTextHelper.Fix("تاريخ العرض:"), lbf, XBrushes.DarkGray, col2, y + 8)
                gfx.DrawString(quote.QuoteDate.ToString("dd/MM/yyyy"), lvf, XBrushes.Black, col2 + 55, y + 8)

                Dim expiry As String = If(quote.ExpiryDate.HasValue, quote.ExpiryDate.Value.ToString("dd/MM/yyyy"), "غير محدد")
                gfx.DrawString(ArabicTextHelper.Fix("صالح حتى:"), lbf, XBrushes.DarkGray, col1, y + 22)
                gfx.DrawString(expiry, lvf, XBrushes.Black, col1 + 35, y + 22)

                If Not String.IsNullOrWhiteSpace(quote.Notes) Then
                    gfx.DrawString(ArabicTextHelper.Fix("ملاحظات:"), lbf, XBrushes.DarkGray, col1, y + 36)
                    gfx.DrawString(ArabicTextHelper.Fix(quote.Notes), lvf, XBrushes.Black, col1 + 35, y + 36)
                End If
                y += infoH + 10

                Dim colW() As Double = {pageWidth * 0.05, pageWidth * 0.2, pageWidth * 0.45, pageWidth * 0.15, pageWidth * 0.15}
                Dim colHdr() As String = {"م", "كود الصنف", "اسم الصنف", "الوحدة", "سعر الشراء"}
                Dim rowH As Double = 16
                Dim headerBrush As New XSolidBrush(XColor.FromArgb(79, 70, 229))

                Dim hx As Double = margin
                gfx.DrawRectangle(headerBrush, margin, y, pageWidth, rowH)
                For c = 0 To colHdr.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(colHdr(c)), lbf, XBrushes.White,
                                   New XRect(hx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                    hx += colW(c)
                Next
                y += rowH

                Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 250, 252))
                For i = 0 To quote.Details.Count - 1
                    If y > page.Height.Point - margin - 30 Then
                        page = doc.AddPage()
                        page.Size = PdfSharp.PageSize.A4
                        gfx = XGraphics.FromPdfPage(page)
                        currentY = margin
                        pageCount += 1
                        DrawReportHeader(gfx, company, page, currentY, margin, pageWidth, pageCount)
                        y = currentY
                        hx = margin
                        gfx.DrawRectangle(headerBrush, margin, y, pageWidth, rowH)
                        For c = 0 To colHdr.Length - 1
                            gfx.DrawString(ArabicTextHelper.Fix(colHdr(c)), lbf, XBrushes.White,
                                           New XRect(hx + 2, y + 2, colW(c) - 4, rowH - 4), XStringFormats.TopCenter)
                            hx += colW(c)
                        Next
                        y += rowH
                    End If

                    If i Mod 2 = 1 Then
                        gfx.DrawRectangle(altBrush, margin, y, pageWidth, rowH)
                    End If

                    Dim d = quote.Details(i)
                    hx = margin
                    Dim rowValues() As String = {
                        (i + 1).ToString(),
                        If(d.Barcode, ""),
                        If(d.ProductName, ""),
                        If(d.UnitName, ""),
                        d.UnitPrice.ToString("N2")
                    }

                    For c = 0 To rowValues.Length - 1
                        gfx.DrawString(ArabicTextHelper.Fix(rowValues(c)), lvf, XBrushes.Black,
                                       New XRect(hx + 2, y + 2, colW(c) - 4, rowH - 4),
                                       If(c >= 4, XStringFormats.TopRight, XStringFormats.TopCenter))
                        hx += colW(c)
                    Next

                    gfx.DrawLine(XPens.LightGray, margin, y + rowH, margin + pageWidth, y + rowH)
                    y += rowH
                Next

                doc.Save(dlg.FileName)
                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء التصدير: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Purchase Quote Template to Excel
        ' ===================================================
        Public Shared Sub ExportPurchaseQuoteTemplate()
            Try
                Dim dlg As New SaveFileDialog()
                dlg.Title = "حفظ قالب استيراد عرض مشتريات"
                dlg.Filter = "Excel Files (*.xlsx)|*.xlsx"
                dlg.FileName = "قالب_عرض_مشتريات.xlsx"

                If dlg.ShowDialog() <> True Then Return

                Using doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(
                            dlg.FileName, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook)

                    Dim wbPart = doc.AddWorkbookPart()
                    wbPart.Workbook = New DocumentFormat.OpenXml.Spreadsheet.Workbook()

                    Dim wsPart = wbPart.AddNewPart(Of DocumentFormat.OpenXml.Packaging.WorksheetPart)()
                    Dim sheetData As New DocumentFormat.OpenXml.Spreadsheet.SheetData()
                    wsPart.Worksheet = New DocumentFormat.OpenXml.Spreadsheet.Worksheet(sheetData)

                    Dim sheets = wbPart.Workbook.AppendChild(New DocumentFormat.OpenXml.Spreadsheet.Sheets())
                    sheets.AppendChild(New DocumentFormat.OpenXml.Spreadsheet.Sheet() With {
                        .Id = wbPart.GetIdOfPart(wsPart),
                        .SheetId = 1,
                        .Name = "عرض المشتريات"
                    })

                    Dim makeCell As Func(Of String, String, DocumentFormat.OpenXml.Spreadsheet.Cell) =
                        Function(cellRef As String, value As String)
                            Dim c As New DocumentFormat.OpenXml.Spreadsheet.Cell()
                            c.CellReference = cellRef
                            c.DataType = DocumentFormat.OpenXml.Spreadsheet.CellValues.InlineString
                            c.InlineString = New DocumentFormat.OpenXml.Spreadsheet.InlineString(
                                New DocumentFormat.OpenXml.Spreadsheet.Text(value))
                            Return c
                        End Function

                    ' Headers
                    Dim row1 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 1}
                    row1.AppendChild(makeCell("A1", "كود الصنف (Barcode)"))
                    row1.AppendChild(makeCell("B1", "اسم الصنف"))
                    row1.AppendChild(makeCell("C1", "سعر الشراء"))
                    sheetData.AppendChild(row1)

                    ' Sample
                    Dim row2 As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 2}
                    row2.AppendChild(makeCell("A2", "12345"))
                    row2.AppendChild(makeCell("B2", "مثال صنف"))
                    row2.AppendChild(makeCell("C2", "1.50"))
                    sheetData.AppendChild(row2)

                    wbPart.Workbook.Save()
                End Using

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء إنشاء القالب: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Import Purchase Quote Details from Excel
        ' ===================================================
        Public Shared Function ImportPurchaseQuoteFromExcel(products As IList(Of Product), Optional productService As ProductService = Nothing) As List(Of PurchaseQuoteDetail)
            Dim result As New List(Of PurchaseQuoteDetail)
            Try
                Dim dlg As New OpenFileDialog()
                dlg.Title = "استيراد عرض مشتريات من Excel"
                dlg.Filter = "Excel Files (*.xlsx)|*.xlsx"

                If dlg.ShowDialog() <> True Then Return Nothing

                Using doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(dlg.FileName, False)
                    Dim wbPart = doc.WorkbookPart
                    Dim sheet = wbPart.Workbook.Descendants(Of DocumentFormat.OpenXml.Spreadsheet.Sheet).FirstOrDefault()
                    Dim wsPart = TryCast(wbPart.GetPartById(sheet.Id), DocumentFormat.OpenXml.Packaging.WorksheetPart)
                    Dim sstPart = wbPart.SharedStringTablePart
                    Dim sharedStrings As New List(Of String)
                    If sstPart IsNot Nothing Then
                        For Each item In sstPart.SharedStringTable.Elements(Of DocumentFormat.OpenXml.Spreadsheet.SharedStringItem)()
                            sharedStrings.Add(item.InnerText)
                        Next
                    End If

                    Dim getCellValue As Func(Of DocumentFormat.OpenXml.Spreadsheet.Cell, String) =
                        Function(c As DocumentFormat.OpenXml.Spreadsheet.Cell) As String
                            If c Is Nothing OrElse c.CellValue Is Nothing Then Return ""
                            Dim raw = c.CellValue.InnerText.Trim()
                            If c.DataType IsNot Nothing AndAlso c.DataType.Value = DocumentFormat.OpenXml.Spreadsheet.CellValues.SharedString Then
                                Dim idx As Integer
                                If Integer.TryParse(raw, idx) AndAlso idx < sharedStrings.Count Then
                                    Return sharedStrings(idx)
                                End If
                            End If
                            Return raw
                        End Function

                    Dim rows = wsPart.Worksheet.Descendants(Of DocumentFormat.OpenXml.Spreadsheet.Row)().
                                      Where(Function(r) r.RowIndex.HasValue AndAlso r.RowIndex.Value > CUInt(1)).ToList()

                    For Each row In rows
                        Dim cells = row.Elements(Of DocumentFormat.OpenXml.Spreadsheet.Cell)().ToList()
                        Dim getCol As Func(Of String, String) =
                            Function(col As String) As String
                                Dim c = cells.FirstOrDefault(Function(x) x.CellReference.HasValue AndAlso
                                                              x.CellReference.Value.StartsWith(col, StringComparison.OrdinalIgnoreCase))
                                Return getCellValue(c)
                            End Function

                        Dim barcodeVal = getCol("A").Trim()
                        Dim nameVal = getCol("B").Trim()
                        Dim priceVal = getCol("C").Trim()

                        If String.IsNullOrEmpty(barcodeVal) AndAlso String.IsNullOrEmpty(nameVal) Then Continue For

                        Dim qty As Decimal = 1
                        Dim price As Decimal = 0
                        Decimal.TryParse(priceVal.Replace(",", "."), Globalization.NumberStyles.Any, Globalization.CultureInfo.InvariantCulture, price)

                        Dim matchedProduct = products.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.Trim().Equals(barcodeVal, StringComparison.OrdinalIgnoreCase))
                        If matchedProduct Is Nothing AndAlso Not String.IsNullOrEmpty(barcodeVal) AndAlso productService IsNot Nothing Then
                            matchedProduct = productService.GetProductByBarcode(barcodeVal)
                        End If

                        If matchedProduct IsNot Nothing Then
                            result.Add(New PurchaseQuoteDetail() With {
                                .ProductID = matchedProduct.ProductID,
                                .Barcode = matchedProduct.Barcode,
                                .ProductName = matchedProduct.ProductName,
                                .UnitName = matchedProduct.UnitName,
                                .Quantity = If(qty > 0, qty, 1),
                                .UnitPrice = If(price > 0, price, matchedProduct.PurchasePrice),
                                .IsUnmatched = False
                            })
                        Else
                            result.Add(New PurchaseQuoteDetail() With {
                                .ProductID = 0,
                                .Barcode = barcodeVal,
                                .ProductName = If(Not String.IsNullOrEmpty(nameVal), nameVal, $"[غير معروف: {barcodeVal}]"),
                                .Quantity = If(qty > 0, qty, 1),
                                .UnitPrice = price,
                                .IsUnmatched = True
                            })
                        End If
                    Next
                End Using
            Catch ex As Exception
                MessageBox.Show("خطأ أثناء الاستيراد: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
                Return Nothing
            End Try
            Return result
        End Function

        ' ===================================================
        ' Export Single Wastage Voucher to PDF (طباعة مستند الهالك)
        ' ===================================================
        Public Shared Sub ExportWastageVoucherToPdf(header As WastageHeader)
            Try
                If header Is Nothing Then Return

                Dim dlg As New SaveFileDialog()
                dlg.Title = "حفظ مستند الهالك كـ PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                dlg.FileName = "هالك_" & header.WastageID & "_" & header.WastageDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                doc.Info.Title = "مستند هالك رقم " & header.WastageID

                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                page.Orientation = PdfSharp.PageOrientation.Portrait
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim margin = 35.0
                Dim pageW = page.Width.Point - margin * 2
                Dim currentY = margin

                ' --- Company Header ---
                DrawReportHeader(gfx, company, page, currentY, margin, pageW, 1)
                Dim y = currentY

                ' --- Document Title ---
                y += 8
                Dim titleTxt = ArabicTextHelper.Fix("مستند هالك / توالف بضاعة")
                gfx.DrawString(titleTxt, CreateCairoPdfFont(15, XFontStyle.Bold), XBrushes.DarkRed,
                               New XRect(margin, y, pageW, 25), XStringFormats.TopCenter)
                y += 30

                ' --- Status Stamp ---
                Dim stampBrush = If(header.IsPosted, New XSolidBrush(XColor.FromArgb(39, 174, 96)), New XSolidBrush(XColor.FromArgb(211, 84, 0)))
                Dim stampTxt = If(header.IsPosted, ArabicTextHelper.Fix("مرحّل ✔"), ArabicTextHelper.Fix("مسودة"))
                Dim stampRect As New XRect(margin + pageW - 100, y - 28, 95, 22)
                gfx.DrawRectangle(stampBrush, stampRect)
                gfx.DrawString(stampTxt, CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.White, stampRect, XStringFormats.Center)

                ' --- Header Info Grid ---
                Dim labelFont = CreateCairoPdfFont(9, XFontStyle.Bold)
                Dim valueFont = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim col1X = margin
                Dim col2X = margin + pageW / 2

                gfx.DrawString(ArabicTextHelper.Fix("رقم المستند:"), labelFont, XBrushes.DarkGray, col1X, y)
                gfx.DrawString(header.WastageID.ToString(), valueFont, XBrushes.Black, col1X + 80, y)
                gfx.DrawString(ArabicTextHelper.Fix("التاريخ:"), labelFont, XBrushes.DarkGray, col2X, y)
                gfx.DrawString(header.WastageDate.ToString("yyyy/MM/dd"), valueFont, XBrushes.Black, col2X + 60, y)
                y += 18

                If Not String.IsNullOrEmpty(header.WarehouseName) Then
                    gfx.DrawString(ArabicTextHelper.Fix("المستودع:"), labelFont, XBrushes.DarkGray, col1X, y)
                    gfx.DrawString(ArabicTextHelper.Fix(header.WarehouseName), valueFont, XBrushes.Black, col1X + 80, y)
                End If
                If Not String.IsNullOrEmpty(header.Notes) Then
                    gfx.DrawString(ArabicTextHelper.Fix("الملاحظات:"), labelFont, XBrushes.DarkGray, col2X, y)
                    Dim notesText = If(header.Notes.Length > 40, header.Notes.Substring(0, 40) & "...", header.Notes)
                    gfx.DrawString(ArabicTextHelper.Fix(notesText), valueFont, XBrushes.Black, col2X + 70, y)
                End If
                y += 22

                gfx.DrawLine(XPens.DarkGray, margin, y, margin + pageW, y)
                y += 8

                ' --- Table Header ---
                Dim colWidths() As Double = {pageW * 0.12, pageW * 0.38, pageW * 0.15, pageW * 0.17, pageW * 0.18}
                Dim colHeaders() As String = {"الكود", "اسم الصنف", "الكمية", "سعر التكلفة", "الإجمالي"}
                Dim headerBrush As New XSolidBrush(XColor.FromArgb(44, 62, 80))
                Dim x = margin
                gfx.DrawRectangle(headerBrush, margin, y, pageW, 20)
                For i = 0 To colHeaders.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(colHeaders(i)), CreateCairoPdfFont(8, XFontStyle.Bold), XBrushes.White,
                                   New XRect(x + 2, y + 3, colWidths(i) - 4, 16), XStringFormats.Center)
                    x += colWidths(i)
                Next
                y += 20

                ' --- Table Rows ---
                Dim totalValue As Decimal = 0
                Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 249, 250))
                Dim rowIdx = 0
                For Each d In header.Details
                    If rowIdx Mod 2 = 0 Then gfx.DrawRectangle(altBrush, margin, y, pageW, 18)
                    x = margin
                    Dim lineTotal = d.Quantity * d.CostPrice
                    totalValue += lineTotal
                    Dim rowData() As String = {
                        If(d.ProductCode, ""),
                        If(d.ProductName, ""),
                        d.Quantity.ToString("N3"),
                        d.CostPrice.ToString("N3"),
                        lineTotal.ToString("N3")
                    }
                    For i = 0 To rowData.Length - 1
                        Dim brush = If(i = 4, New XSolidBrush(XColor.FromArgb(192, 57, 43)), XBrushes.Black)
                        gfx.DrawString(ArabicTextHelper.Fix(rowData(i)), CreateCairoPdfFont(8, XFontStyle.Regular), brush,
                                       New XRect(x + 3, y + 2, colWidths(i) - 6, 14),
                                       If(i = 0 OrElse i >= 2, XStringFormats.Center, XStringFormats.TopLeft))
                        x += colWidths(i)
                    Next
                    gfx.DrawRectangle(XPens.LightGray, margin, y, pageW, 18)
                    y += 18
                    rowIdx += 1

                    If y > page.Height.Point - margin - 60 Then
                        page = doc.AddPage()
                        gfx = XGraphics.FromPdfPage(page)
                        y = margin + 10
                    End If
                Next

                ' --- Totals Row ---
                y += 5
                Dim totalBrush As New XSolidBrush(XColor.FromArgb(44, 62, 80))
                gfx.DrawRectangle(totalBrush, margin, y, pageW, 22)
                gfx.DrawString(ArabicTextHelper.Fix("إجمالي قيمة الهالك:"), CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.White,
                               New XRect(margin + 5, y + 4, pageW * 0.6, 16), XStringFormats.TopLeft)
                gfx.DrawString(totalValue.ToString("N3"), CreateCairoPdfFont(10, XFontStyle.Bold), XBrushes.Yellow,
                               New XRect(margin + pageW - 120, y + 4, 115, 16), XStringFormats.TopRight)
                y += 40

                ' --- Signatures ---
                gfx.DrawString(ArabicTextHelper.Fix("أعده:  ............................."), valueFont, XBrushes.Black, margin, y)
                gfx.DrawString(ArabicTextHelper.Fix("اعتمده:  ............................."), valueFont, XBrushes.Black, margin + pageW - 180, y)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء طباعة مستند الهالك: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Single StockTake Voucher to PDF (طباعة سند الجرد)
        ' ===================================================
        Public Shared Sub ExportStockTakeVoucherToPdf(header As StockTakeHeader)
            Try
                If header Is Nothing Then Return

                Dim dlg As New SaveFileDialog()
                dlg.Title = "حفظ سند الجرد كـ PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                dlg.FileName = "جرد_" & header.StockTakeID & "_" & header.StockTakeDate.ToString("yyyyMMdd")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                doc.Info.Title = "سند جرد وتسوية مخزون رقم " & header.StockTakeID

                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                page.Orientation = PdfSharp.PageOrientation.Portrait
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim margin = 35.0
                Dim pageW = page.Width.Point - margin * 2
                Dim currentY = margin

                ' --- Company Header ---
                DrawReportHeader(gfx, company, page, currentY, margin, pageW, 1)
                Dim y = currentY

                ' --- Document Title ---
                y += 8
                Dim titleTxt = ArabicTextHelper.Fix("سند جرد وتسوية مخزون")
                gfx.DrawString(titleTxt, CreateCairoPdfFont(15, XFontStyle.Bold), XBrushes.DarkSlateGray,
                               New XRect(margin, y, pageW, 25), XStringFormats.TopCenter)
                y += 30

                ' --- Status Stamp ---
                Dim isApproved = (header.Status = "Approved")
                Dim stampBrush = If(isApproved, New XSolidBrush(XColor.FromArgb(39, 174, 96)), New XSolidBrush(XColor.FromArgb(211, 84, 0)))
                Dim stampTxt = If(isApproved, ArabicTextHelper.Fix("معتمد ✔"), ArabicTextHelper.Fix("مسودة"))
                Dim stampRect As New XRect(margin + pageW - 100, y - 28, 95, 22)
                gfx.DrawRectangle(stampBrush, stampRect)
                gfx.DrawString(stampTxt, CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.White, stampRect, XStringFormats.Center)

                ' --- Header Info Grid ---
                Dim labelFont = CreateCairoPdfFont(9, XFontStyle.Bold)
                Dim valueFont = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim col1X = margin
                Dim col2X = margin + pageW / 2

                gfx.DrawString(ArabicTextHelper.Fix("رقم الجرد:"), labelFont, XBrushes.DarkGray, col1X, y)
                gfx.DrawString(header.StockTakeID.ToString(), valueFont, XBrushes.Black, col1X + 80, y)
                gfx.DrawString(ArabicTextHelper.Fix("التاريخ:"), labelFont, XBrushes.DarkGray, col2X, y)
                gfx.DrawString(header.StockTakeDate.ToString("yyyy/MM/dd HH:mm"), valueFont, XBrushes.Black, col2X + 60, y)
                y += 18

                If Not String.IsNullOrEmpty(header.WarehouseName) Then
                    gfx.DrawString(ArabicTextHelper.Fix("المستودع:"), labelFont, XBrushes.DarkGray, col1X, y)
                    gfx.DrawString(ArabicTextHelper.Fix(header.WarehouseName), valueFont, XBrushes.Black, col1X + 80, y)
                End If
                If Not String.IsNullOrEmpty(header.Notes) Then
                    gfx.DrawString(ArabicTextHelper.Fix("الملاحظات:"), labelFont, XBrushes.DarkGray, col2X, y)
                    Dim notesText = If(header.Notes.Length > 40, header.Notes.Substring(0, 40) & "...", header.Notes)
                    gfx.DrawString(ArabicTextHelper.Fix(notesText), valueFont, XBrushes.Black, col2X + 70, y)
                End If
                y += 22

                gfx.DrawLine(XPens.DarkGray, margin, y, margin + pageW, y)
                y += 8

                ' --- Table Header ---
                Dim colWidths() As Double = {pageW * 0.15, pageW * 0.35, pageW * 0.12, pageW * 0.12, pageW * 0.11, pageW * 0.15}
                Dim colHeaders() As String = {"كود الصنف", "اسم المنتج", "الدفترية", "الفعلية", "الفرق", "قيمة الفروقات"}
                Dim headerBrush As New XSolidBrush(XColor.FromArgb(44, 62, 80))
                Dim x = margin
                gfx.DrawRectangle(headerBrush, margin, y, pageW, 20)
                For i = 0 To colHeaders.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(colHeaders(i)), CreateCairoPdfFont(8, XFontStyle.Bold), XBrushes.White,
                                   New XRect(x + 2, y + 3, colWidths(i) - 4, 16), XStringFormats.Center)
                    x += colWidths(i)
                Next
                y += 20

                ' --- Table Rows ---
                Dim totalSystemVal As Decimal = 0
                Dim totalActualVal As Decimal = 0
                Dim totalDiffVal As Decimal = 0
                Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 249, 250))
                Dim rowIdx = 0

                If header.Details IsNot Nothing Then
                    For Each d In header.Details
                        If rowIdx Mod 2 = 0 Then gfx.DrawRectangle(altBrush, margin, y, pageW, 18)
                        x = margin
                        totalSystemVal += (d.SystemQuantity * d.CostPrice)
                        totalActualVal += (d.ActualQuantity * d.CostPrice)
                        totalDiffVal += d.DifferenceValue
                        Dim rowData() As String = {
                            If(d.ProductCode, ""),
                            If(d.ProductName, ""),
                            d.SystemQuantity.ToString("N2"),
                            d.ActualQuantity.ToString("N2"),
                            d.DifferenceQuantity.ToString("N2"),
                            d.DifferenceValue.ToString("N3")
                        }
                        For i = 0 To rowData.Length - 1
                            Dim brush As XBrush = XBrushes.Black
                            If i = 4 AndAlso d.DifferenceQuantity <> 0 Then
                                brush = If(d.DifferenceQuantity < 0, New XSolidBrush(XColor.FromArgb(192, 57, 43)), New XSolidBrush(XColor.FromArgb(39, 174, 96)))
                            ElseIf i = 5 AndAlso d.DifferenceValue <> 0 Then
                                brush = If(d.DifferenceValue < 0, New XSolidBrush(XColor.FromArgb(192, 57, 43)), New XSolidBrush(XColor.FromArgb(39, 174, 96)))
                            End If

                            gfx.DrawString(ArabicTextHelper.Fix(rowData(i)), CreateCairoPdfFont(8, XFontStyle.Regular), brush,
                                           New XRect(x + 3, y + 2, colWidths(i) - 6, 14),
                                           If(i = 0 OrElse i >= 2, XStringFormats.Center, XStringFormats.TopLeft))
                            x += colWidths(i)
                        Next
                        gfx.DrawRectangle(XPens.LightGray, margin, y, pageW, 18)
                        y += 18
                        rowIdx += 1

                        If y > page.Height.Point - margin - 60 Then
                            page = doc.AddPage()
                            gfx = XGraphics.FromPdfPage(page)
                            y = margin + 10
                        End If
                    Next
                End If

                ' --- Totals Row ---
                y += 5
                Dim totalBrush As New XSolidBrush(XColor.FromArgb(44, 62, 80))
                gfx.DrawRectangle(totalBrush, margin, y, pageW, 24)
                Dim summaryLabel = $"الرصيد الدفتري: {totalSystemVal:N3}   |   الرصيد الفعلي للمخزن: {totalActualVal:N3}   |   إجمالي الفروقات المالية: {totalDiffVal:N3}"
                gfx.DrawString(ArabicTextHelper.Fix(summaryLabel), CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.White,
                               New XRect(margin + 6, y + 4, pageW - 12, 16), XStringFormats.Center)
                y += 42

                ' --- Signatures ---
                gfx.DrawString(ArabicTextHelper.Fix("أعده:  ............................."), valueFont, XBrushes.Black, margin, y)
                gfx.DrawString(ArabicTextHelper.Fix("اعتمده:  ............................."), valueFont, XBrushes.Black, margin + pageW - 180, y)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء طباعة سند الجرد: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Wastage Report to PDF (تقرير الهالك)
        ' ===================================================
        Public Shared Sub ExportWastageReportToPdf(items As List(Of ReportWastageItem), title As String)
            Try
                If items Is Nothing OrElse items.Count = 0 Then
                    MessageBox.Show("لا توجد بيانات ليتم تصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير تقرير الهالك إلى PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                dlg.FileName = "تقرير_الهالك_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                doc.Info.Title = title
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                Dim pageIndex = 0
                Dim margin = 25.0

                Dim createPage = Function() As XGraphics
                    Dim pg = doc.AddPage()
                    pg.Orientation = PdfSharp.PageOrientation.Landscape
                    Dim g = XGraphics.FromPdfPage(pg)
                    pageIndex += 1
                    Dim cH = margin
                    Dim pW = pg.Width.Point - margin * 2
                    DrawReportHeader(g, company, pg, cH, margin, pW, pageIndex)
                    Return g
                End Function

                Dim gfx = createPage()
                Dim page = doc.Pages(0)
                Dim pageW = page.Width.Point - margin * 2
                Dim y As Double = 110

                ' Title
                gfx.DrawString(ArabicTextHelper.Fix(title), _fontTitle, XBrushes.DarkRed,
                               New XRect(margin, y, pageW, 28), XStringFormats.TopCenter)
                y += 35

                ' Column widths
                Dim cols() As Double = {pageW * 0.07, pageW * 0.11, pageW * 0.18, pageW * 0.1, pageW * 0.25, pageW * 0.1, pageW * 0.1, pageW * 0.09}
                Dim heads() As String = {"م.الهالك", "التاريخ", "المستودع", "الكود", "الصنف", "الكمية", "التكلفة", "الإجمالي"}

                ' Header row
                Dim hdrBrush As New XSolidBrush(XColor.FromArgb(44, 62, 80))
                Dim x = margin
                gfx.DrawRectangle(hdrBrush, margin, y, pageW, 22)
                For i = 0 To heads.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(heads(i)), CreateCairoPdfFont(8, XFontStyle.Bold), XBrushes.White,
                                   New XRect(x + 2, y + 4, cols(i) - 4, 16), XStringFormats.Center)
                    x += cols(i)
                Next
                y += 22

                ' Data rows
                Dim altBr As New XSolidBrush(XColor.FromArgb(248, 249, 250))
                Dim rowI = 0
                Dim grandTotal As Decimal = 0
                Dim sigReserveWst As Double = GetSignatureReserveHeight(company)
                For Each item In items
                    Dim tailWstRes As Double = If(items.Count >= 2 AndAlso rowI = items.Count - 1, 28.0 + sigReserveWst, 0.0)
                    If y + 18.0 + tailWstRes > page.Height.Point - 36 Then
                        gfx = createPage()
                        page = doc.Pages(pageIndex - 1)
                        y = 110
                        x = margin
                        gfx.DrawRectangle(hdrBrush, margin, y, pageW, 22)
                        For i = 0 To heads.Length - 1
                            gfx.DrawString(ArabicTextHelper.Fix(heads(i)), CreateCairoPdfFont(8, XFontStyle.Bold), XBrushes.White,
                                           New XRect(x + 2, y + 4, cols(i) - 4, 16), XStringFormats.Center)
                            x += cols(i)
                        Next
                        y += 22
                    End If

                    If rowI Mod 2 = 0 Then gfx.DrawRectangle(altBr, margin, y, pageW, 18)
                    grandTotal += item.TotalCost
                    Dim statusBrush = If(item.IsPosted, New XSolidBrush(XColor.FromArgb(39, 174, 96)), New XSolidBrush(XColor.FromArgb(211, 84, 0)))
                    Dim rowData() As String = {
                        item.WastageID.ToString(),
                        item.WastageDate.ToString("yyyy/MM/dd"),
                        If(item.WarehouseName, ""),
                        If(item.ProductCode, ""),
                        ReportFormatHelper.WithUnit(item.ProductName, item.UnitName),
                        item.Quantity.ToString("N3"),
                        item.CostPrice.ToString("N3"),
                        item.TotalCost.ToString("N3")
                    }
                    x = margin
                    For i = 0 To rowData.Length - 1
                        Dim br = If(i = 7, New XSolidBrush(XColor.FromArgb(192, 57, 43)), XBrushes.Black)
                        gfx.DrawString(ArabicTextHelper.Fix(rowData(i)), CreateCairoPdfFont(7.5, XFontStyle.Regular), br,
                                       New XRect(x + 2, y + 2, cols(i) - 4, 14), XStringFormats.Center)
                        x += cols(i)
                    Next
                    gfx.DrawRectangle(XPens.LightGray, margin, y, pageW, 18)
                    y += 18
                    rowI += 1
                Next

                ' Grand Total
                y += 5
                Dim totalBr As New XSolidBrush(XColor.FromArgb(44, 62, 80))
                gfx.DrawRectangle(totalBr, margin, y, pageW, 22)
                gfx.DrawString(ArabicTextHelper.Fix("إجمالي الهالك:"), CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.White,
                               New XRect(margin + 5, y + 4, pageW * 0.7, 16), XStringFormats.TopLeft)
                gfx.DrawString(grandTotal.ToString("N3"), CreateCairoPdfFont(10, XFontStyle.Bold), XBrushes.Yellow,
                               New XRect(margin + pageW - 120, y + 4, 115, 16), XStringFormats.TopRight)
                y += 28

                DrawReportSignaturesPdf(doc, gfx, page, y, margin, pageW, company,
                    Function() As XGraphics
                        Dim np = doc.AddPage()
                        np.Size = PdfSharp.PageSize.A4
                        np.Orientation = PageOrientation.Landscape
                        Dim ng = XGraphics.FromPdfPage(np)
                        pageIndex += 1
                        Dim cH As Double = margin
                        DrawReportHeader(ng, company, np, cH, margin, pageW, pageIndex)
                        Return ng
                    End Function)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير تقرير الهالك: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Wastage Report to CSV
        ' ===================================================
        Public Shared Sub ExportWastageReportToCsv(items As List(Of ReportWastageItem), title As String)
            Try
                If items Is Nothing OrElse items.Count = 0 Then
                    MessageBox.Show("لا توجد بيانات ليتم تصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير تقرير الهالك إلى CSV"
                dlg.Filter = "CSV Files (*.csv)|*.csv"
                dlg.FileName = "تقرير_الهالك_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() <> True Then Return

                Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New System.Text.UTF8Encoding(True))
                    sw.WriteLine(title)
                    sw.WriteLine("تاريخ الاستخراج: " & DateTime.Now.ToString("yyyy/MM/dd HH:mm"))
                    sw.WriteLine()
                    sw.WriteLine("م.الهالك,التاريخ,المستودع,الكود,الصنف,الكمية,سعر التكلفة,الإجمالي,الحالة")

                    Dim grandTotal As Decimal = 0
                    For Each item In items
                        grandTotal += item.TotalCost
                        Dim row = {
                            item.WastageID.ToString(),
                            item.WastageDate.ToString("yyyy/MM/dd"),
                            """" & If(item.WarehouseName, "") & """",
                            If(item.ProductCode, ""),
                            """" & ReportFormatHelper.WithUnit(item.ProductName, item.UnitName).Replace("""", """""") & """",
                            item.Quantity.ToString("N3"),
                            item.CostPrice.ToString("N3"),
                            item.TotalCost.ToString("N3"),
                            item.StatusText
                        }
                        sw.WriteLine(String.Join(",", row))
                    Next
                    sw.WriteLine()
                    sw.WriteLine(",,,,,,,الإجمالي," & grandTotal.ToString("N3"))
                    AppendSignaturesToCsv(sw)
                End Using

                If Global.System.IO.File.Exists(dlg.FileName) Then
                    Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                End If
            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير CSV: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Recipe (الوصفة ومكوناتها) to PDF
        ' ===================================================
        Public Shared Sub ExportRecipeToPdf(recipe As Recipe, Optional warehouseName As String = "")
            Try
                If recipe Is Nothing Then Return

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير الوصفة كـ PDF"
                dlg.Filter = "PDF Files (*.pdf)|*.pdf"
                Dim prodName = If(Not String.IsNullOrWhiteSpace(recipe.ProductName), recipe.ProductName, "الوصفة")
                Dim safeName = prodName.Replace(" ", "_")
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "وصفة_" & safeName & "_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() <> True Then Return

                Dim doc As New PdfDocument()
                Dim settingsSvc As New SettingsService()
                Dim company = settingsSvc.GetCompanyInfo()

                doc.Info.Title = "وصفة صنف: " & prodName

                Dim page = doc.AddPage()
                page.Size = PdfSharp.PageSize.A4
                page.Orientation = PdfSharp.PageOrientation.Portrait
                Dim gfx = XGraphics.FromPdfPage(page)
                Dim margin = 35.0
                Dim pageW = page.Width.Point - margin * 2
                Dim currentY = margin

                ' --- Company Header ---
                DrawReportHeader(gfx, company, page, currentY, margin, pageW, 1)
                Dim y = currentY

                ' --- Document Title ---
                y += 8
                Dim titleTxt = ArabicTextHelper.Fix("بطاقة وصفة ومكونات صنف مصنع")
                gfx.DrawString(titleTxt, CreateCairoPdfFont(15, XFontStyle.Bold), XBrushes.DarkBlue,
                               New XRect(margin, y, pageW, 25), XStringFormats.TopCenter)
                y += 30

                ' --- Header Info Grid ---
                Dim labelFont = CreateCairoPdfFont(9, XFontStyle.Bold)
                Dim valueFont = CreateCairoPdfFont(9, XFontStyle.Regular)
                Dim col1X = margin
                Dim col2X = margin + pageW / 2

                gfx.DrawString(ArabicTextHelper.Fix("المنتج المصنع:"), labelFont, XBrushes.DarkGray, col1X, y)
                gfx.DrawString(ArabicTextHelper.Fix(prodName), valueFont, XBrushes.Black, col1X + 85, y)

                If Not String.IsNullOrEmpty(warehouseName) Then
                    gfx.DrawString(ArabicTextHelper.Fix("المستودع:"), labelFont, XBrushes.DarkGray, col2X, y)
                    gfx.DrawString(ArabicTextHelper.Fix(warehouseName), valueFont, XBrushes.Black, col2X + 60, y)
                End If
                y += 18

                If Not String.IsNullOrEmpty(recipe.Notes) Then
                    gfx.DrawString(ArabicTextHelper.Fix("الملاحظات:"), labelFont, XBrushes.DarkGray, col1X, y)
                    Dim notesText = If(recipe.Notes.Length > 50, recipe.Notes.Substring(0, 50) & "...", recipe.Notes)
                    gfx.DrawString(ArabicTextHelper.Fix(notesText), valueFont, XBrushes.Black, col1X + 85, y)
                End If
                y += 22

                gfx.DrawLine(XPens.DarkGray, margin, y, margin + pageW, y)
                y += 10

                ' --- Table Header ---
                ' Columns: الباركود (18%), المادة الخام / المكون (35%), الوحدة (11%), الكمية (12%), تكلفة الوحدة (12%), الإجمالي (12%)
                Dim colWidths() As Double = {pageW * 0.18, pageW * 0.35, pageW * 0.11, pageW * 0.12, pageW * 0.12, pageW * 0.12}
                Dim colHeaders() As String = {"الباركود", "المادة الخام / المكون", "الوحدة", "الكمية", "تكلفة الوحدة", "الإجمالي"}
                Dim headerBrush As New XSolidBrush(XColor.FromArgb(37, 99, 235))
                Dim x = margin
                gfx.DrawRectangle(headerBrush, margin, y, pageW, 20)
                For i = 0 To colHeaders.Length - 1
                    gfx.DrawString(ArabicTextHelper.Fix(colHeaders(i)), CreateCairoPdfFont(8, XFontStyle.Bold), XBrushes.White,
                                   New XRect(x + 2, y + 3, colWidths(i) - 4, 16), XStringFormats.Center)
                    x += colWidths(i)
                Next
                y += 20

                ' --- Table Rows ---
                Dim totalValue As Decimal = 0
                Dim altBrush As New XSolidBrush(XColor.FromArgb(248, 249, 250))
                Dim rowIdx = 0

                If recipe.Details IsNot Nothing Then
                    For Each d In recipe.Details
                        If rowIdx Mod 2 = 0 Then gfx.DrawRectangle(altBrush, margin, y, pageW, 18)
                        x = margin
                        Dim lineTotal = If(d.LineCost > 0, d.LineCost, d.Qty * d.UnitCost)
                        totalValue += lineTotal

                        Dim barcodeTxt = If(Not String.IsNullOrWhiteSpace(d.IngredientBarcode), d.IngredientBarcode, "")
                        Dim nameTxt = If(Not String.IsNullOrWhiteSpace(d.IngredientName), d.IngredientName, "")
                        Dim unitTxt = If(Not String.IsNullOrWhiteSpace(d.UnitName), d.UnitName, "")

                        Dim rowData() As String = {
                            barcodeTxt,
                            nameTxt,
                            unitTxt,
                            d.Qty.ToString("N3"),
                            d.UnitCost.ToString("N2"),
                            lineTotal.ToString("N2")
                        }
                        For i = 0 To rowData.Length - 1
                            Dim brush = If(i = 5, New XSolidBrush(XColor.FromArgb(22, 163, 74)), XBrushes.Black)
                            gfx.DrawString(ArabicTextHelper.Fix(rowData(i)), CreateCairoPdfFont(8, XFontStyle.Regular), brush,
                                           New XRect(x + 3, y + 2, colWidths(i) - 6, 14),
                                           If(i = 1, XStringFormats.TopLeft, XStringFormats.Center))
                            x += colWidths(i)
                        Next
                        gfx.DrawRectangle(XPens.LightGray, margin, y, pageW, 18)
                        y += 18
                        rowIdx += 1

                        If y > page.Height.Point - margin - 60 Then
                            page = doc.AddPage()
                            gfx = XGraphics.FromPdfPage(page)
                            y = margin + 10
                        End If
                    Next
                End If

                ' --- Totals Row ---
                y += 5
                Dim totalBrush As New XSolidBrush(XColor.FromArgb(15, 23, 42))
                gfx.DrawRectangle(totalBrush, margin, y, pageW, 22)
                gfx.DrawString(ArabicTextHelper.Fix("التكلفة الإجمالية للوصفة:"), CreateCairoPdfFont(9, XFontStyle.Bold), XBrushes.White,
                               New XRect(margin + 10, y + 4, pageW * 0.6, 16), XStringFormats.TopLeft)
                
                Dim finalTotal = If(recipe.TotalCost > 0, recipe.TotalCost, totalValue)
                gfx.DrawString(finalTotal.ToString("N2"), CreateCairoPdfFont(10, XFontStyle.Bold), XBrushes.Yellow,
                               New XRect(margin + pageW - 130, y + 4, 120, 16), XStringFormats.TopRight)
                y += 40

                ' --- Signatures ---
                gfx.DrawString(ArabicTextHelper.Fix("مسؤول الإنتاج:  ............................."), valueFont, XBrushes.Black, margin, y)
                gfx.DrawString(ArabicTextHelper.Fix("الاعتماد:  ............................."), valueFont, XBrushes.Black, margin + pageW - 180, y)

                doc.Save(dlg.FileName)
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})

            Catch ex As Exception
                MessageBox.Show("خطأ أثناء طباعة الوصفة: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Recipe (الوصفة ومكوناتها) to CSV / Excel
        ' ===================================================
        Public Shared Sub ExportRecipeToCsv(recipe As Recipe, Optional warehouseName As String = "")
            Try
                If recipe Is Nothing OrElse recipe.Details Is Nothing OrElse recipe.Details.Count = 0 Then
                    MessageBox.Show("لا توجد بيانات ليتم تصديرها.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information)
                    Return
                End If

                Dim dlg As New SaveFileDialog()
                dlg.Title = "تصدير الوصفة إلى Excel"
                dlg.Filter = "ملفات Excel (*.csv)|*.csv"
                Dim prodName = If(Not String.IsNullOrWhiteSpace(recipe.ProductName), recipe.ProductName, "الوصفة")
                Dim safeName = prodName.Replace(" ", "_")
                For Each c In Global.System.IO.Path.GetInvalidFileNameChars()
                    safeName = safeName.Replace(c, "_"c)
                Next
                dlg.FileName = "وصفة_" & safeName & "_" & DateTime.Now.ToString("yyyyMMdd_HHmm")

                If dlg.ShowDialog() = True Then
                    Using sw As New StreamWriter(dlg.FileName, False, Encoding.UTF8)
                        sw.WriteLine("الباركود,المادة الخام / المكون,الوحدة,الكمية,تكلفة الوحدة,إجمالي التكلفة")

                        For Each d In recipe.Details
                            Dim lineTotal = If(d.LineCost > 0, d.LineCost, d.Qty * d.UnitCost)
                            Dim barcodeTxt = """" & If(d.IngredientBarcode, "") & """"
                            Dim nameTxt = """" & If(d.IngredientName, "") & """"
                            Dim unitTxt = """" & If(d.UnitName, "") & """"

                            sw.WriteLine($"{barcodeTxt},{nameTxt},{unitTxt},{d.Qty:F3},{d.UnitCost:F2},{lineTotal:F2}")
                        Next

                        sw.WriteLine($",,,,إجمالي التكلفة,{recipe.TotalCost:F2}")
                    End Using

                    If Global.System.IO.File.Exists(dlg.FileName) Then
                        Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                    End If
                End If
            Catch ex As Exception
                MessageBox.Show("خطأ أثناء التصدير إلى Excel: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Single StockTake / Wastage Voucher to CSV
        ' ===================================================
        Private Shared Sub ExportVoucherCsv(dialogTitle As String, defaultFileName As String, writeBody As Action(Of StreamWriter))
            Dim dlg As New SaveFileDialog() With {
                .Title = dialogTitle,
                .Filter = "CSV Files (*.csv)|*.csv",
                .FileName = defaultFileName
            }
            If dlg.ShowDialog() <> True Then Return

            Using sw As New Global.System.IO.StreamWriter(dlg.FileName, False, New UTF8Encoding(True))
                writeBody(sw)
            End Using

            If Global.System.IO.File.Exists(dlg.FileName) Then
                Process.Start(New Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
            End If
        End Sub

        Public Shared Sub ExportStockTakeVoucherToCsv(header As StockTakeHeader)
            Try
                If header Is Nothing OrElse header.StockTakeID <= 0 Then
                    MessageBox.Show("يرجى حفظ أو اختيار ورقة جرد أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If
                If header.Details Is Nothing OrElse header.Details.Count = 0 Then
                    MessageBox.Show("لا توجد أصناف لتصديرها في ورقة الجرد.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                ExportVoucherCsv(
                    "تصدير ورقة الجرد - CSV",
                    "جرد_" & header.StockTakeID & "_" & header.StockTakeDate.ToString("yyyyMMdd"),
                    Sub(sw)
                        sw.WriteLine(EscapeCsv("سند جرد وتسوية مخزون"))
                        sw.WriteLine("رقم الجرد:," & EscapeCsv(header.StockTakeID))
                        sw.WriteLine("التاريخ:," & EscapeCsv(header.StockTakeDate.ToString("yyyy/MM/dd HH:mm")))
                        sw.WriteLine("المستودع:," & EscapeCsv(If(header.WarehouseName, "")))
                        sw.WriteLine("الحالة:," & EscapeCsv(If(header.Status = "Approved", "معتمد", "مسودة")))
                        If Not String.IsNullOrWhiteSpace(header.UserName) Then
                            sw.WriteLine("المستخدم:," & EscapeCsv(header.UserName))
                        End If
                        If Not String.IsNullOrWhiteSpace(header.Notes) Then
                            sw.WriteLine("ملاحظات:," & EscapeCsv(header.Notes))
                        End If
                        sw.WriteLine()
                        sw.WriteLine("م,كود الصنف,اسم الصنف,الكمية الدفترية,الكمية الفعلية,فرق الكمية,تكلفة الوحدة,قيمة الفرق,حالة الجرد")

                        Dim totalSystemVal As Decimal = 0D
                        Dim totalActualVal As Decimal = 0D
                        Dim totalDiffVal As Decimal = 0D
                        For i As Integer = 0 To header.Details.Count - 1
                            Dim d = header.Details(i)
                            totalSystemVal += (d.SystemQuantity * d.CostPrice)
                            totalActualVal += (d.ActualQuantity * d.CostPrice)
                            totalDiffVal += d.DifferenceValue
                            sw.WriteLine(String.Join(",", {
                                (i + 1).ToString(),
                                EscapeCsv(d.ProductCode),
                                EscapeCsv(d.ProductName),
                                d.SystemQuantity.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.ActualQuantity.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.DifferenceQuantity.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.CostPrice.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.DifferenceValue.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                EscapeCsv(If(d.IsCounted, "مجرود", "غير مجرود"))
                            }))
                        Next

                        sw.WriteLine($",,,,,,الرصيد الدفتري للمخزن,{totalSystemVal.ToString("0.###", Globalization.CultureInfo.InvariantCulture)},")
                        sw.WriteLine($",,,,,,الرصيد الفعلي للمخزن,{totalActualVal.ToString("0.###", Globalization.CultureInfo.InvariantCulture)},")
                        sw.WriteLine($",,,,,,إجمالي الفروقات المالية,{totalDiffVal.ToString("0.###", Globalization.CultureInfo.InvariantCulture)},")
                    End Sub)
            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير ورقة الجرد إلى CSV: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        Public Shared Sub ExportWastageVoucherToCsv(header As WastageHeader)
            Try
                If header Is Nothing OrElse header.WastageID <= 0 Then
                    MessageBox.Show("يرجى حفظ أو اختيار ورقة الهالك أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If
                If header.Details Is Nothing OrElse header.Details.Count = 0 Then
                    MessageBox.Show("لا توجد أصناف لتصديرها في ورقة الهالك.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning)
                    Return
                End If

                ExportVoucherCsv(
                    "تصدير ورقة الهالك - CSV",
                    "هالك_" & header.WastageID & "_" & header.WastageDate.ToString("yyyyMMdd"),
                    Sub(sw)
                        sw.WriteLine(EscapeCsv("مستند هوالك وتوالف بضاعة"))
                        sw.WriteLine("رقم المستند:," & EscapeCsv(header.WastageID))
                        sw.WriteLine("التاريخ:," & EscapeCsv(header.WastageDate.ToString("yyyy/MM/dd HH:mm")))
                        sw.WriteLine("المستودع:," & EscapeCsv(If(header.WarehouseName, "")))
                        sw.WriteLine("الحالة:," & EscapeCsv(If(header.IsPosted, "مرحل", "مسودة")))
                        If Not String.IsNullOrWhiteSpace(header.UserName) Then
                            sw.WriteLine("المستخدم:," & EscapeCsv(header.UserName))
                        End If
                        If Not String.IsNullOrWhiteSpace(header.Notes) Then
                            sw.WriteLine("ملاحظات:," & EscapeCsv(header.Notes))
                        End If
                        sw.WriteLine()
                        sw.WriteLine("م,كود الصنف,اسم الصنف,الكمية التالفة,الرصيد المتاح,تكلفة الوحدة,الإجمالي,الرصيد بعد الخصم")

                        Dim totalVal As Decimal = 0D
                        For i As Integer = 0 To header.Details.Count - 1
                            Dim d = header.Details(i)
                            totalVal += d.TotalCost
                            sw.WriteLine(String.Join(",", {
                                (i + 1).ToString(),
                                EscapeCsv(d.ProductCode),
                                EscapeCsv(d.ProductName),
                                d.Quantity.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.AvailableQuantity.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.CostPrice.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.TotalCost.ToString("0.###", Globalization.CultureInfo.InvariantCulture),
                                d.BalanceAfter.ToString("0.###", Globalization.CultureInfo.InvariantCulture)
                            }))
                        Next

                        sw.WriteLine($",,,,,إجمالي تكلفة الهالك,{totalVal.ToString("0.###", Globalization.CultureInfo.InvariantCulture)},")
                    End Sub)
            Catch ex As Exception
                MessageBox.Show("خطأ أثناء تصدير ورقة الهالك إلى CSV: " & ex.Message, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error)
            End Try
        End Sub

        ' ===================================================
        ' Export Payroll Batch Sheet to PDF & CSV (Dynamic Signatures & Wrapped Notes)
        ' ===================================================
        Private Shared Function BuildPayrollExportPayload(batch As Models.HR.PayrollBatch, details As IList(Of Models.HR.PayrollDetail)) As (Title As String, Headers As List(Of Models.ReportColumnHeader), Rows As List(Of Models.ReportRowItem), Metrics As List(Of Models.ReportSummaryMetric))
            Dim list = If(details, New List(Of Models.HR.PayrollDetail)())
            Dim statusText = If(batch IsNot Nothing AndAlso batch.IsApproved, "معتمد", "مسودة")
            Dim title = $"كشف مسير الرواتب لشهر {batch?.Month:D2} / {batch?.Year} ({statusText})"

            Dim headers As New List(Of Models.ReportColumnHeader) From {
                New Models.ReportColumnHeader With {.Title = "الكود", .WidthWeight = 0.75},
                New Models.ReportColumnHeader With {.Title = "اسم الموظف", .WidthWeight = 1.65},
                New Models.ReportColumnHeader With {.Title = "الأساسي", .WidthWeight = 0.9},
                New Models.ReportColumnHeader With {.Title = "البدلات", .WidthWeight = 0.85},
                New Models.ReportColumnHeader With {.Title = "إضافي", .WidthWeight = 0.85},
                New Models.ReportColumnHeader With {.Title = "خصم غياب", .WidthWeight = 0.9},
                New Models.ReportColumnHeader With {.Title = "تأخير", .WidthWeight = 0.8},
                New Models.ReportColumnHeader With {.Title = "سلف", .WidthWeight = 0.8},
                New Models.ReportColumnHeader With {.Title = "الصافي", .WidthWeight = 1.0},
                New Models.ReportColumnHeader With {.Title = "الحالة", .WidthWeight = 0.85},
                New Models.ReportColumnHeader With {.Title = "الملاحظات", .WidthWeight = 2.25}
            }

            Dim rows As New List(Of Models.ReportRowItem)()
            For idx As Integer = 0 To list.Count - 1
                Dim d = list(idx)
                rows.Add(New Models.ReportRowItem With {
                    .RowNumber = idx + 1,
                    .Cells = New List(Of Models.ReportCellInfo) From {
                        New Models.ReportCellInfo With {.Text = If(d.EmployeeCode, "-")},
                        New Models.ReportCellInfo With {.Text = If(d.EmployeeName, "-")},
                        New Models.ReportCellInfo With {.Text = FormatAmount(d.BasicSalary)},
                        New Models.ReportCellInfo With {.Text = FormatAmount(d.TotalAllowances)},
                        New Models.ReportCellInfo With {.Text = FormatAmount(d.OvertimeAmount)},
                        New Models.ReportCellInfo With {.Text = FormatAmount(d.DeductionAmount)},
                        New Models.ReportCellInfo With {.Text = FormatAmount(d.DelayDeductions)},
                        New Models.ReportCellInfo With {.Text = FormatAmount(d.AdvancesDeductions)},
                        New Models.ReportCellInfo With {.Text = FormatAmount(d.NetSalary)},
                        New Models.ReportCellInfo With {.Text = If(String.Equals(d.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase), "مدفوع", "غير مدفوع")},
                        New Models.ReportCellInfo With {.Text = If(String.IsNullOrWhiteSpace(d.Notes), "-", d.Notes.Trim())}
                    }
                })
            Next

            Dim totBasic = list.Sum(Function(x) x.BasicSalary)
            Dim totAllow = list.Sum(Function(x) x.TotalAllowances)
            Dim totOver = list.Sum(Function(x) x.OvertimeAmount)
            Dim totDed = list.Sum(Function(x) x.DeductionAmount)
            Dim totDelay = list.Sum(Function(x) x.DelayDeductions)
            Dim totAdv = list.Sum(Function(x) x.AdvancesDeductions)
            Dim totNet = list.Sum(Function(x) x.NetSalary)

            ' Totals Summary Row
            rows.Add(New Models.ReportRowItem With {
                .RowNumber = list.Count + 1,
                .Cells = New List(Of Models.ReportCellInfo) From {
                    New Models.ReportCellInfo With {.Text = "الإجمالي"},
                    New Models.ReportCellInfo With {.Text = $"{list.Count} موظف"},
                    New Models.ReportCellInfo With {.Text = FormatAmount(totBasic)},
                    New Models.ReportCellInfo With {.Text = FormatAmount(totAllow)},
                    New Models.ReportCellInfo With {.Text = FormatAmount(totOver)},
                    New Models.ReportCellInfo With {.Text = FormatAmount(totDed)},
                    New Models.ReportCellInfo With {.Text = FormatAmount(totDelay)},
                    New Models.ReportCellInfo With {.Text = FormatAmount(totAdv)},
                    New Models.ReportCellInfo With {.Text = FormatAmount(totNet)},
                    New Models.ReportCellInfo With {.Text = "-"},
                    New Models.ReportCellInfo With {.Text = "-"}
                }
            })

            Dim metrics As New List(Of Models.ReportSummaryMetric) From {
                New Models.ReportSummaryMetric With {.Title = "عدد الموظفين", .ValueText = list.Count.ToString()},
                New Models.ReportSummaryMetric With {.Title = "الأساسي", .ValueText = FormatAmount(totBasic)},
                New Models.ReportSummaryMetric With {.Title = "البدلات", .ValueText = FormatAmount(totAllow)},
                New Models.ReportSummaryMetric With {.Title = "الإضافي", .ValueText = FormatAmount(totOver)},
                New Models.ReportSummaryMetric With {.Title = "الخصومات والسلف", .ValueText = FormatAmount(totDed + totDelay + totAdv)},
                New Models.ReportSummaryMetric With {.Title = "الصافي المستحق", .ValueText = FormatAmount(totNet)}
            }

            Return (title, headers, rows, metrics)
        End Function

        Public Shared Sub ExportPayrollBatchToPdf(batch As Models.HR.PayrollBatch, details As IList(Of Models.HR.PayrollDetail))
            Dim payload = BuildPayrollExportPayload(batch, details)
            ExportReportRowsToPdf(payload.Title, payload.Headers, payload.Rows, payload.Metrics)
        End Sub

        Public Shared Sub ExportPayrollBatchToCsv(batch As Models.HR.PayrollBatch, details As IList(Of Models.HR.PayrollDetail))
            Dim payload = BuildPayrollExportPayload(batch, details)
            ExportReportRowsToCsv(payload.Title, payload.Headers, payload.Rows, payload.Metrics)
        End Sub

    End Class
End Namespace
