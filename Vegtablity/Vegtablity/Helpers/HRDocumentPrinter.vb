Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Printing
Imports System.Linq
Imports System.Windows
Imports Vegtablity.Models
Imports Vegtablity.Models.HR

Namespace Helpers
    Public Class HRDocumentPrinter
        Private _companyInfo As CompanyInfo
        Private _printFontSmall As Font
        Private _printFontNormal As Font
        Private _printFontBold As Font
        Private _printFontHeader As Font
        Private _printFontTitle As Font

        Private _docType As String ' "Commencement", "Leave", "Settlement", "Payslip", "BatchReport"
        Private _emp As Employee
        Private _leave As EmployeeLeave
        Private _settlement As EndOfServiceSettlement
        Private _payrollDetail As PayrollDetail
        Private _payrollBatch As PayrollBatch
        Private _payrollDetailsList As List(Of PayrollDetail)
        Private _extraNotes As String

        ' Multi-page print state
        Private _printRowIndex As Integer = 0
        Private _printPageNumber As Integer = 1
        Private _batchTableColWidths As Single()
        Private _batchTableHeaders As String()

        Public Sub New()
            Try
                Dim svc As New Services.SettingsService()
                _companyInfo = svc.GetCompanyInfo()
            Catch
                _companyInfo = Nothing
            End Try

            _printFontSmall = New Font("Arial", 8.5F, System.Drawing.FontStyle.Regular)
            _printFontNormal = New Font("Arial", 10.0F, System.Drawing.FontStyle.Regular)
            _printFontBold = New Font("Arial", 10.0F, System.Drawing.FontStyle.Bold)
            _printFontHeader = New Font("Arial", 12.0F, System.Drawing.FontStyle.Bold)
            _printFontTitle = New Font("Arial", 15.0F, System.Drawing.FontStyle.Bold)
        End Sub

        Public Sub PrintJobCommencement(emp As Employee, leave As EmployeeLeave, Optional notes As String = Nothing)
            _docType = "Commencement"
            _emp = emp
            _leave = leave
            _extraNotes = notes
            ExecutePrint("طباعة نموذج مباشرة عمل")
        End Sub

        Public Sub PrintLeaveApplication(emp As Employee, leave As EmployeeLeave, Optional remainingBalance As Decimal = 0)
            _docType = "Leave"
            _emp = emp
            _leave = leave
            _extraNotes = remainingBalance.ToString("0.0")
            ExecutePrint("طباعة نموذج طلب إجازة")
        End Sub

        Public Sub PrintEndOfServiceSettlement(emp As Employee, settlement As EndOfServiceSettlement)
            _docType = "Settlement"
            _emp = emp
            _settlement = settlement
            ExecutePrint("طباعة نموذج تصفية نهاية الخدمة")
        End Sub

        Public Sub PrintSalaryPayslip(emp As Employee, detail As PayrollDetail, batch As PayrollBatch)
            _docType = "Payslip"
            _emp = emp
            _payrollDetail = detail
            _payrollBatch = batch
            ExecutePrint("طباعة قسيمة الراتب")
        End Sub

        Public Sub PrintPayrollBatchReport(batch As PayrollBatch, details As IEnumerable(Of PayrollDetail))
            _docType = "BatchReport"
            _payrollBatch = batch
            _payrollDetailsList = If(details IsNot Nothing, details.ToList(), New List(Of PayrollDetail)())
            ExecutePrint($"مسير رواتب شهر {batch?.Month:D2} / {batch?.Year}", landscape:=True)
        End Sub

        Private Sub ExecutePrint(docTitle As String, Optional landscape As Boolean = False)
            Try
                Dim svc As New Services.SettingsService()
                _companyInfo = svc.GetCompanyInfo()
            Catch
            End Try

            Dim pd As New PrintDocument()
            pd.DocumentName = docTitle
            pd.DefaultPageSettings.PaperSize = New PaperSize("A4", 827, 1169) ' Standard A4
            pd.DefaultPageSettings.Landscape = landscape
            pd.DefaultPageSettings.Margins = New Margins(25, 25, 25, 25)

            _printRowIndex = 0
            _printPageNumber = 1

            AddHandler pd.BeginPrint, Sub(s, ev)
                                          _printRowIndex = 0
                                          _printPageNumber = 1
                                      End Sub
            AddHandler pd.PrintPage, AddressOf OnPrintPage

            Dim dlg As New System.Windows.Forms.PrintDialog()
            dlg.Document = pd
            dlg.UseEXDialog = True

            If dlg.ShowDialog() = System.Windows.Forms.DialogResult.OK Then
                pd.Print()
            End If
        End Sub

        Private Sub OnPrintPage(sender As Object, e As PrintPageEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.TextRenderingHint = Drawing.Text.TextRenderingHint.ClearTypeGridFit

            Dim rtl As New StringFormat(StringFormatFlags.DirectionRightToLeft)
            rtl.Alignment = StringAlignment.Near
            rtl.LineAlignment = StringAlignment.Center

            Dim centerFmt As New StringFormat(StringFormatFlags.DirectionRightToLeft)
            centerFmt.Alignment = StringAlignment.Center
            centerFmt.LineAlignment = StringAlignment.Center

            Dim marginX = e.MarginBounds.Left
            Dim width = e.MarginBounds.Width
            Dim rightX = e.MarginBounds.Right
            Dim curY = e.MarginBounds.Top

            ' ─────────────────────────────────────────────
            ' 1. ترويسة الشركة الكاملة (Company Header with Logo & Details)
            ' ─────────────────────────────────────────────
            Dim headerTop = e.MarginBounds.Top
            Dim logoWidth As Single = 100.0F
            Dim logoHeight As Single = 65.0F
            Dim hasLogo As Boolean = (_companyInfo IsNot Nothing AndAlso _companyInfo.Logo IsNot Nothing AndAlso _companyInfo.Logo.Length > 0)

            ' أ) رسم شعار الشركة من الجهة اليسرى
            If hasLogo Then
                Try
                    Using ms As New System.IO.MemoryStream(_companyInfo.Logo)
                        Using originalImg As Image = Image.FromStream(ms)
                            Dim scaleRatio = Math.Min(logoWidth / originalImg.Width, logoHeight / originalImg.Height)
                            Dim drawW = originalImg.Width * scaleRatio
                            Dim drawH = originalImg.Height * scaleRatio
                            Dim drawX = marginX + (logoWidth - drawW) / 2.0F
                            Dim drawY = headerTop + (logoHeight - drawH) / 2.0F

                            g.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                            g.DrawImage(originalImg, drawX, drawY, drawW, drawH)
                        End Using
                    End Using
                Catch
                End Try
            End If

            ' ب) بيانات الشركة من الجهة اليمنى
            Dim compTextRightX As Single = rightX
            Dim compTextWidth As Single = width - If(hasLogo, (logoWidth + 25.0F), 0.0F)
            Dim compName = If(Not String.IsNullOrWhiteSpace(_companyInfo?.CompanyName), _companyInfo.CompanyName, "مؤسسة تجارية")

            g.DrawString(compName, _printFontTitle, Brushes.MidnightBlue, New RectangleF(compTextRightX - compTextWidth, headerTop, compTextWidth, 26), rtl)

            Dim deptSubText = "إدارة الموارد البشرية والشؤون الإدارية والمالية"
            g.DrawString(deptSubText, _printFontBold, Brushes.DimGray, New RectangleF(compTextRightX - compTextWidth, headerTop + 26, compTextWidth, 18), rtl)

            ' سطر العنوان والاتصال
            Dim contactLine As String = ""
            If _companyInfo IsNot Nothing Then
                If Not String.IsNullOrWhiteSpace(_companyInfo.Address) Then
                    contactLine &= "العنوان: " & _companyInfo.Address.Trim()
                End If
                If Not String.IsNullOrWhiteSpace(_companyInfo.Phone) Then
                    If contactLine.Length > 0 Then contactLine &= "  |  "
                    contactLine &= "هاتف: " & _companyInfo.Phone.Trim()
                End If
                If Not String.IsNullOrWhiteSpace(_companyInfo.Email) Then
                    If contactLine.Length > 0 Then contactLine &= "  |  "
                    contactLine &= "البريد: " & _companyInfo.Email.Trim()
                End If
            End If

            If contactLine.Length > 0 Then
                g.DrawString(contactLine, _printFontSmall, Brushes.DarkSlateGray, New RectangleF(compTextRightX - compTextWidth, headerTop + 45, compTextWidth, 16), rtl)
            End If

            ' تاريخ الطباعة في أقصى اليسار تحت الشعار أو مكانه
            Dim printDateText = $"تاريخ الطباعة: {DateTime.Now:yyyy-MM-dd HH:mm}"
            Dim ltrSmall As New StringFormat() With {.Alignment = StringAlignment.Near, .LineAlignment = StringAlignment.Center}
            Dim printDateY = If(hasLogo, headerTop + logoHeight + 2, headerTop + 45)
            g.DrawString(printDateText, _printFontSmall, Brushes.Gray, New RectangleF(marginX, printDateY, 200, 15), ltrSmall)

            ' خط فاصل جمالي مزدوج تحت الترويسة
            curY = Math.Max(headerTop + logoHeight + 18, headerTop + 68)
            Using p1 As New Pen(Color.FromArgb(79, 70, 229), 1.5F), p2 As New Pen(Color.FromArgb(226, 232, 240), 1.0F)
                g.DrawLine(p1, marginX, curY, rightX, curY)
                g.DrawLine(p2, marginX, curY + 2.5F, rightX, curY + 2.5F)
            End Using

            curY += 12

            ' ─────────────────────────────────────────────
            ' 2. عنوان المستند (Document Title Box)
            ' ─────────────────────────────────────────────
            Dim titleRect As New RectangleF(marginX + 30, curY, width - 60, 32)
            g.FillRectangle(New SolidBrush(Color.FromArgb(245, 247, 250)), titleRect)
            g.DrawRectangle(New Pen(Color.FromArgb(200, 210, 220), 1.5F), Rectangle.Round(titleRect))

            Dim docTitleText = ""
            Select Case _docType
                Case "Commencement" : docTitleText = "نموذج مباشرة عمل (تعيين / عودة من إجازة)"
                Case "Leave" : docTitleText = "نموذج طلب وموافقة إجازة رسمية"
                Case "Settlement" : docTitleText = "تصفية مستحقات ونهاية خدمة وإبراء ذمة"
                Case "Payslip" : docTitleText = $"قسيمة راتب شهر {_payrollBatch?.Month:D2} / {_payrollBatch?.Year}"
                Case "BatchReport" : docTitleText = $"كشف مسير الرواتب والأجور لشهر {_payrollBatch?.Month:D2} / {_payrollBatch?.Year} (الحالة: {If(_payrollBatch?.Status = "Approved", "معتمد", "مسودة")})"
            End Select

            g.DrawString(docTitleText, _printFontHeader, Brushes.DarkBlue, titleRect, centerFmt)
            curY = titleRect.Bottom + 18


            If _docType <> "BatchReport" Then
                ' Employee Section Box
                DrawSectionHeader(g, "1. البيانات الأساسية للموظف", rightX, curY, width, rtl)
                curY += 28

                Dim empCode = If(_emp?.EmployeeCode, "-")
                Dim empName = If(_emp?.FullName, "-")
                Dim jobTitle = If(_emp?.JobTitle, "-")
                Dim dept = If(_emp?.Department, "-")
                Dim civilID = If(_emp?.CivilID, "-")
                Dim hireDate = If(_emp?.HireDate.ToString("yyyy-MM-dd"), "-")

                DrawDataRow(g, "اسم الموظف:", empName, "الرقم الوظيفي:", empCode, marginX, rightX, curY, width, rtl)
                curY += 24
                DrawDataRow(g, "المسمى الوظيفي:", jobTitle, "القسم / الإدارة:", dept, marginX, rightX, curY, width, rtl)
                curY += 24
                DrawDataRow(g, "الرقم المدني/الوطني:", civilID, "تاريخ التعيين:", hireDate, marginX, rightX, curY, width, rtl)
                curY += 35
            End If

            ' Specific Content per Type
            Select Case _docType
                Case "Commencement"
                    DrawSectionHeader(g, "2. تفاصيل مباشرة العمل", rightX, curY, width, rtl)
                    curY += 28
                    Dim resDate = If(_leave?.ResumptionDate?.ToString("yyyy-MM-dd"), DateTime.Today.ToString("yyyy-MM-dd"))
                    Dim expDate = If(_leave?.ExpectedReturnDate.ToString("yyyy-MM-dd"), "-")
                    Dim delay = If(_leave IsNot Nothing, _leave.DelayDays.ToString() & " يوم", "0 يوم")

                    DrawDataRow(g, "تاريخ المباشرة الفعلي:", resDate, "العودة المقررة أصلاً:", expDate, marginX, rightX, curY, width, rtl)
                    curY += 24
                    DrawDataRow(g, "أيام التأخير المسجلة:", delay, "نوع المباشرة:", "عودة من إجازة", marginX, rightX, curY, width, rtl)
                    curY += 24
                    DrawDataRow(g, "ملاحظات المباشرة:", If(_leave?.ResumptionNotes, If(_extraNotes, "باشر الموظف عمله بانتظام")), "", "", marginX, rightX, curY, width, rtl)
                    curY += 40

                Case "Leave"
                    DrawSectionHeader(g, "2. تفاصيل الإجازة والرصيد", rightX, curY, width, rtl)
                    curY += 28
                    Dim lType = If(_leave?.LeaveTypeName, "إجازة سنوية")
                    Dim sDate = If(_leave?.StartDate.ToString("yyyy-MM-dd"), "-")
                    Dim eDate = If(_leave?.EndDate.ToString("yyyy-MM-dd"), "-")
                    Dim days = If(_leave?.DaysCount.ToString(), "-") & " يوماً"

                    DrawDataRow(g, "نوع الإجازة:", lType, "المدة المطلوبة:", days, marginX, rightX, curY, width, rtl)
                    curY += 24
                    DrawDataRow(g, "تاريخ بدء الإجازة:", sDate, "تاريخ الانتهاء:", eDate, marginX, rightX, curY, width, rtl)
                    curY += 24
                    DrawDataRow(g, "الرصيد المتاح:", _extraNotes & " يوم", "سبب الإجازة:", If(String.IsNullOrWhiteSpace(_leave?.Reason), "—", _leave.Reason), marginX, rightX, curY, width, rtl)
                    curY += 30

                    If _leave IsNot Nothing AndAlso _leave.RequiresSettlement Then
                        DrawSectionHeader(g, "3. كشف تصفية مستحقات الإجازة وراتب الفترة", rightX, curY, width, rtl)
                        curY += 28
                        DrawDataRow(g, "الراتب الأساسي:", _leave.SettlementBasicSalary.ToString("N3"), "البدلات الشهرية:", _leave.SettlementAllowances.ToString("N3"), marginX, rightX, curY, width, rtl)
                        curY += 22
                        DrawDataRow(g, "أيام العمل الفعلية:", _leave.SettlementGrossWorkDays.ToString("N1") & " يوم", "ساعات الإضافي:", $"{_leave.SettlementOvertimeHours:N2} س ({_leave.SettlementOvertimeAmount:N3})", marginX, rightX, curY, width, rtl)
                        curY += 22
                        DrawDataRow(g, "مستحق الأساسي:", _leave.SettlementWorkedBasicAmount.ToString("N3"), "مستحق البدلات:", _leave.SettlementWorkedAllowancesAmount.ToString("N3"), marginX, rightX, curY, width, rtl)
                        curY += 22
                        DrawDataRow(g, "خصم الغياب:", $"{_leave.SettlementAbsenceAmount:N3} ({_leave.SettlementAbsenceDays:N1} ي)", "خصم التأخير:", _leave.SettlementDelayDeductions.ToString("N3"), marginX, rightX, curY, width, rtl)
                        curY += 22
                        DrawDataRow(g, "أيام الإجازة ببدل:", _leave.SettlementPaidLeaveDays.ToString("N1") & " يوم", "قيمة بدل الإجازة:", _leave.SettlementLeaveAllowanceAmount.ToString("N3"), marginX, rightX, curY, width, rtl)
                        curY += 22
                        DrawDataRow(g, "صافي راتب الفترة:", _leave.SettlementWorkedNetSalary.ToString("N3"), "استقطاع السلف:", _leave.SettlementAdvancesDeductions.ToString("N3"), marginX, rightX, curY, width, rtl)
                        curY += 28

                        Dim netBox As New RectangleF(marginX + 35, curY, width - 70, 32)
                        g.FillRectangle(New SolidBrush(Color.FromArgb(235, 250, 240)), netBox)
                        g.DrawRectangle(Pens.MediumSeaGreen, Rectangle.Round(netBox))
                        g.DrawString($"إجمالي الصافي المستحق لتصفية الإجازة: {_leave.SettlementNetAmount:N3}", _printFontBold, Brushes.DarkGreen, netBox, centerFmt)
                        curY += 40

                        If _leave.ExceedsLeaveBalance Then
                            g.DrawString(_leave.LeaveBalanceWarningText, _printFontSmall, Brushes.DarkOrange, New RectangleF(marginX, curY, width, 20), rtl)
                            curY += 24
                        End If
                    Else
                        curY += 10
                    End If

                Case "Settlement"
                    DrawSectionHeader(g, "2. مكافأة نهاية الخدمة وتعويض الإجازات (قانون العمل الكويتي /30)", rightX, curY, width, rtl)
                    curY += 28
                    Dim dur = If(_settlement?.DurationDescription, "-")
                    Dim reason = If(_settlement?.DepartureReasonArabic, If(_settlement?.DepartureReason, "إنهاء خدمة"))
                    Dim basicLast = If(_settlement IsNot Nothing, _settlement.LastBasicSalary.ToString("N3"), "0.000")
                    Dim allowLast = If(_settlement IsNot Nothing, _settlement.LastAllowances.ToString("N3"), "0.000")
                    Dim indemnity = If(_settlement IsNot Nothing, _settlement.IndemnityAmount.ToString("N3"), "0.000")
                    Dim leaveDays = If(_settlement IsNot Nothing, _settlement.UnpaidLeaveBalanceDays.ToString("N1") & " يوم", "0 يوم")
                    Dim leaveComp = If(_settlement IsNot Nothing, _settlement.UnpaidLeaveCompensation.ToString("N3"), "0.000")
                    Dim otherEnt = If(_settlement IsNot Nothing, _settlement.OtherEntitlements.ToString("N3"), "0.000")
                    Dim deductions = If(_settlement IsNot Nothing, _settlement.DeductionsLoans.ToString("N3"), "0.000")
                    Dim netPayout = If(_settlement IsNot Nothing, _settlement.NetSettlementAmount.ToString("N3"), "0.000")

                    DrawDataRow(g, "مدة الخدمة:", dur, "سبب الترك:", reason, marginX, rightX, curY, width, rtl)
                    curY += 22
                    DrawDataRow(g, "الراتب الأساسي:", basicLast, "البدلات الثابتة:", allowLast, marginX, rightX, curY, width, rtl)
                    curY += 22
                    DrawDataRow(g, "مكافأة الخدمة:", indemnity, "رصيد الإجازات:", leaveDays, marginX, rightX, curY, width, rtl)
                    curY += 22
                    DrawDataRow(g, "بدل الإجازات:", leaveComp, "مستحقات أخرى:", otherEnt, marginX, rightX, curY, width, rtl)
                    curY += 22
                    DrawDataRow(g, "سلف وخصومات:", deductions, "ملاحظات:", If(String.IsNullOrWhiteSpace(_settlement?.Notes), "—", _settlement.Notes), marginX, rightX, curY, width, rtl)
                    curY += 30

                    DrawSectionHeader(g, "3. تفاصيل راتب آخر شهر حتى تاريخ نهاية الخدمة", rightX, curY, width, rtl)
                    curY += 28
                    Dim lmDays = If(_settlement IsNot Nothing, _settlement.LastMonthGrossDays.ToString("N1") & " يوم", "0 يوم")
                    Dim lmBasic = If(_settlement IsNot Nothing, _settlement.LastMonthBasicAmount.ToString("N3"), "0.000")
                    Dim lmAllow = If(_settlement IsNot Nothing, _settlement.LastMonthAllowancesAmount.ToString("N3"), "0.000")
                    Dim lmOt = If(_settlement IsNot Nothing, $"{_settlement.LastMonthOvertimeAmount:N3} ({_settlement.LastMonthOvertimeHours:N1} س)", "0.000")
                    Dim lmAbs = If(_settlement IsNot Nothing, $"{_settlement.LastMonthAbsenceAmount:N3} ({_settlement.LastMonthAbsenceDays:N1} ي)", "0.000")
                    Dim lmDelay = If(_settlement IsNot Nothing, _settlement.LastMonthDelayDeductions.ToString("N3"), "0.000")
                    Dim lmNet = If(_settlement IsNot Nothing, _settlement.LastMonthNetSalary.ToString("N3"), "0.000")

                    DrawDataRow(g, "أيام آخر شهر:", lmDays, "صافي آخر شهر:", lmNet, marginX, rightX, curY, width, rtl)
                    curY += 22
                    DrawDataRow(g, "مستحق الأساسي:", lmBasic, "مستحق البدلات:", lmAllow, marginX, rightX, curY, width, rtl)
                    curY += 22
                    DrawDataRow(g, "بدل الإضافي:", lmOt, "خصم الغياب:", lmAbs, marginX, rightX, curY, width, rtl)
                    curY += 22
                    DrawDataRow(g, "خصم التأخير:", lmDelay, "القيد المحاسبي:", If(_settlement IsNot Nothing AndAlso _settlement.HasJournalLinked, $"#{_settlement.JournalID}", "—"), marginX, rightX, curY, width, rtl)
                    curY += 28

                    Dim netBox As New RectangleF(marginX + 40, curY, width - 80, 32)
                    g.FillRectangle(New SolidBrush(Color.FromArgb(235, 250, 240)), netBox)
                    g.DrawRectangle(Pens.MediumSeaGreen, Rectangle.Round(netBox))
                    g.DrawString($"صافي المستحقات النهائي للصرف (شامل راتب آخر شهر): {netPayout}", _printFontBold, Brushes.DarkGreen, netBox, centerFmt)
                    curY += 42

                Case "Payslip"
                    DrawSectionHeader(g, "2. مفردات الراتب والبدلات والاستقطاعات", rightX, curY, width, rtl)
                    curY += 28
                    Dim basic = If(_payrollDetail IsNot Nothing, _payrollDetail.BasicSalary.ToString("N3"), "0.000")
                    Dim allowances = If(_payrollDetail IsNot Nothing, _payrollDetail.TotalAllowances.ToString("N3"), "0.000")
                    Dim overtime = If(_payrollDetail IsNot Nothing, _payrollDetail.OvertimeAmount.ToString("N3"), "0.000")
                    Dim absenceDed = If(_payrollDetail IsNot Nothing, _payrollDetail.DeductionAmount.ToString("N3"), "0.000")
                    Dim delayDed = If(_payrollDetail IsNot Nothing, _payrollDetail.DelayDeductions.ToString("N3"), "0.000")
                    Dim advDed = If(_payrollDetail IsNot Nothing, _payrollDetail.AdvancesDeductions.ToString("N3"), "0.000")
                    Dim totalDed = If(_payrollDetail IsNot Nothing, _payrollDetail.TotalDeductions.ToString("N3"), "0.000")
                    Dim payStatus = If(String.Equals(_payrollDetail?.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase), "مدفوع", "غير مدفوع")
                    Dim net = If(_payrollDetail IsNot Nothing, _payrollDetail.NetSalary.ToString("N3"), "0.000")

                    DrawDataRow(g, "الراتب الأساسي:", basic, "إجمالي البدلات:", allowances, marginX, rightX, curY, width, rtl)
                    curY += 24
                    DrawDataRow(g, "قيمة الإضافي:", overtime, "خصم الغياب والجزاءات:", absenceDed, marginX, rightX, curY, width, rtl)
                    curY += 24
                    DrawDataRow(g, "خصم التأخير:", delayDed, "استقطاع السلف:", advDed, marginX, rightX, curY, width, rtl)
                    curY += 24
                    DrawDataRow(g, "إجمالي الاستقطاعات:", totalDed, "حالة الصرف:", payStatus, marginX, rightX, curY, width, rtl)
                    curY += 28

                    Dim netBox As New RectangleF(marginX + 50, curY, width - 100, 32)
                    g.FillRectangle(New SolidBrush(Color.FromArgb(235, 250, 240)), netBox)
                    g.DrawRectangle(Pens.MediumSeaGreen, Rectangle.Round(netBox))
                    g.DrawString($"صافي الراتب المستحق: {net}", _printFontBold, Brushes.DarkGreen, netBox, centerFmt)
                    curY += 42

                    ' ملاحظات الموظف مع التفاف النص
                    Dim slipNotes As String = If(_payrollDetail?.Notes, "").Trim()
                    If String.IsNullOrWhiteSpace(slipNotes) Then slipNotes = "لا توجد ملاحظات."
                    Dim wrapNoteFmt As New StringFormat(StringFormatFlags.DirectionRightToLeft) With {
                        .Alignment = StringAlignment.Near,
                        .LineAlignment = StringAlignment.Center
                    }
                    Dim noteTextW As Single = Math.Max(120.0F, width - 130.0F)
                    Dim measuredNoteH As Single = g.MeasureString(slipNotes, _printFontNormal, CInt(noteTextW), wrapNoteFmt).Height
                    Dim noteBoxH As Single = Math.Max(34.0F, measuredNoteH + 12.0F)
                    Dim noteBoxRect As New RectangleF(marginX, curY, width, noteBoxH)
                    g.FillRectangle(New SolidBrush(Color.FromArgb(248, 250, 252)), noteBoxRect)
                    g.DrawRectangle(Pens.LightGray, Rectangle.Round(noteBoxRect))
                    g.DrawString("الملاحظات:", _printFontBold, Brushes.DimGray, New RectangleF(rightX - 110, curY, 105, noteBoxH), rtl)
                    g.DrawString(slipNotes, _printFontNormal, Brushes.Black, New RectangleF(marginX + 8, curY, width - 122, noteBoxH), wrapNoteFmt)
                    curY += noteBoxH + 16

                Case "BatchReport"
                    Dim footerReserve As Single = 24.0F
                    Dim maxBodyBottom As Single = e.MarginBounds.Bottom - footerReserve

                    ' Summary Totals Card on Page 1
                    If _printPageNumber = 1 Then
                        Dim totBasicHdr = _payrollDetailsList.Sum(Function(d) d.BasicSalary)
                        Dim totAllowHdr = _payrollDetailsList.Sum(Function(d) d.TotalAllowances)
                        Dim totOverHdr = _payrollDetailsList.Sum(Function(d) d.OvertimeAmount)
                        Dim totDedHdr = _payrollDetailsList.Sum(Function(d) d.TotalDeductions)
                        Dim totNetHdr = _payrollDetailsList.Sum(Function(d) d.NetSalary)

                        Dim sumRect As New RectangleF(marginX, curY, width, 24)
                        g.FillRectangle(New SolidBrush(Color.FromArgb(248, 250, 252)), sumRect)
                        g.DrawRectangle(Pens.LightGray, Rectangle.Round(sumRect))
                        Dim sumText = $"عدد الموظفين: {_payrollDetailsList.Count}  |  الأساسي: {totBasicHdr:N3}  |  البدلات: {totAllowHdr:N3}  |  الإضافي: {totOverHdr:N3}  |  إجمالي الخصومات والسلف: {totDedHdr:N3}  |  الصافي: {totNetHdr:N3}"
                        g.DrawString(sumText, _printFontBold, Brushes.DarkSlateGray, sumRect, centerFmt)
                        curY += 30
                    End If

                    ' Columns widths (includes DelayDeductions & word-wrapped Notes)
                    Dim colCodeW As Single = 54
                    Dim colNameW As Single = 136
                    Dim colBasicW As Single = 68
                    Dim colAllowW As Single = 62
                    Dim colOverW As Single = 62
                    Dim colDeductW As Single = 66
                    Dim colDelayW As Single = 62
                    Dim colAdvW As Single = 62
                    Dim colNetW As Single = 76
                    Dim colStatusW As Single = 62
                    Dim colNotesW As Single = Math.Max(140.0F, width - (colCodeW + colNameW + colBasicW + colAllowW + colOverW + colDeductW + colDelayW + colAdvW + colNetW + colStatusW))

                    Dim drawBatchHeaderRow = Sub()
                                                 Dim tblHeaderRect As New RectangleF(marginX, curY, width, 26)
                                                 g.FillRectangle(New SolidBrush(Color.FromArgb(238, 242, 255)), tblHeaderRect)
                                                 g.DrawRectangle(Pens.SlateGray, Rectangle.Round(tblHeaderRect))

                                                 Dim cx As Single = rightX
                                                 Dim drawH = Sub(title As String, w As Single)
                                                                 cx -= w
                                                                 g.DrawString(title, _printFontSmall, Brushes.MidnightBlue, New RectangleF(cx, curY, w, 26), centerFmt)
                                                                 g.DrawLine(Pens.LightGray, cx, curY, cx, curY + 26)
                                                             End Sub

                                                 drawH("الكود", colCodeW)
                                                 drawH("اسم الموظف", colNameW)
                                                 drawH("الأساسي", colBasicW)
                                                 drawH("البدلات", colAllowW)
                                                 drawH("إضافي", colOverW)
                                                 drawH("خصم غياب", colDeductW)
                                                 drawH("تأخير", colDelayW)
                                                 drawH("سلف", colAdvW)
                                                 drawH("صافي الراتب", colNetW)
                                                 drawH("الحالة", colStatusW)
                                                 drawH("الملاحظات", colNotesW)
                                                 curY += 26
                                             End Sub

                    drawBatchHeaderRow()

                    Dim wrapRtlFmt As New StringFormat(StringFormatFlags.DirectionRightToLeft) With {
                        .Alignment = StringAlignment.Near,
                        .LineAlignment = StringAlignment.Center
                    }

                    ' Multi-page Data Rows Loop
                    While _printRowIndex < _payrollDetailsList.Count
                        Dim row = _payrollDetailsList(_printRowIndex)
                        Dim noteTxt As String = If(row.Notes, "").Trim()
                        Dim empTxt As String = If(row.EmployeeName, "").Trim()

                        Dim nameH As Single = g.MeasureString(If(empTxt = "", " ", empTxt), _printFontSmall, CInt(Math.Max(40.0F, colNameW - 6)), wrapRtlFmt).Height
                        Dim notesH As Single = If(String.IsNullOrEmpty(noteTxt), 14.0F, g.MeasureString(noteTxt, _printFontSmall, CInt(Math.Max(60.0F, colNotesW - 8)), wrapRtlFmt).Height)
                        Dim rowH As Single = Math.Max(22.0F, Math.Max(nameH, notesH) + 8.0F)

                        If curY + rowH > maxBodyBottom Then
                            DrawPageNumberFooter(g, marginX, width, e.MarginBounds.Bottom, _printPageNumber)
                            _printPageNumber += 1
                            e.HasMorePages = True
                            Return
                        End If

                        Dim rowRect As New RectangleF(marginX, curY, width, rowH)
                        If _printRowIndex Mod 2 = 1 Then
                            g.FillRectangle(New SolidBrush(Color.FromArgb(248, 250, 252)), rowRect)
                        End If
                        g.DrawRectangle(Pens.LightGray, Rectangle.Round(rowRect))

                        Dim curColX As Single = rightX
                        Dim drawCell = Sub(text As String, w As Single, isBold As Boolean, fontBrush As Brush, useWrapRtl As Boolean)
                                           curColX -= w
                                           Dim f = If(isBold, _printFontBold, _printFontSmall)
                                           Dim pad As Single = If(useWrapRtl, 4.0F, 0.0F)
                                           g.DrawString(If(text, ""), f, fontBrush, New RectangleF(curColX + pad, curY, Math.Max(10.0F, w - pad * 2), rowH), If(useWrapRtl, wrapRtlFmt, centerFmt))
                                           g.DrawLine(Pens.LightGray, curColX, curY, curColX, curY + rowH)
                                       End Sub

                        drawCell(row.EmployeeCode, colCodeW, True, Brushes.Black, False)
                        drawCell(empTxt, colNameW, False, Brushes.Black, True)
                        drawCell(row.BasicSalary.ToString("N3"), colBasicW, False, Brushes.Black, False)
                        drawCell(row.TotalAllowances.ToString("N3"), colAllowW, False, Brushes.DarkGreen, False)
                        drawCell(row.OvertimeAmount.ToString("N3"), colOverW, False, Brushes.DarkBlue, False)
                        drawCell(row.DeductionAmount.ToString("N3"), colDeductW, False, Brushes.DarkRed, False)
                        drawCell(row.DelayDeductions.ToString("N3"), colDelayW, False, Brushes.DarkGoldenrod, False)
                        drawCell(row.AdvancesDeductions.ToString("N3"), colAdvW, False, Brushes.Purple, False)
                        drawCell(row.NetSalary.ToString("N3"), colNetW, True, If(row.NetSalary < 0D, Brushes.Red, Brushes.DarkGreen), False)
                        drawCell(If(String.Equals(row.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase), "مدفوع", "غير مدفوع"), colStatusW, False, If(String.Equals(row.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase), Brushes.Green, Brushes.Red), False)
                        drawCell(If(String.IsNullOrEmpty(noteTxt), "-", noteTxt), colNotesW, False, Brushes.DarkSlateGray, True)

                        curY += rowH
                        _printRowIndex += 1
                    End While

                    ' Reserve space for Totals + Dynamic Signatures on Final Page
                    Dim sigReserveH As Single = GetSignaturesBlockHeight(useHrDefaultFallback:=False)
                    If curY + 34.0F + sigReserveH > maxBodyBottom Then
                        DrawPageNumberFooter(g, marginX, width, e.MarginBounds.Bottom, _printPageNumber)
                        _printPageNumber += 1
                        e.HasMorePages = True
                        Return
                    End If

                    ' Consistent Totals Bottom Row
                    Dim totRect As New RectangleF(marginX, curY, width, 26)
                    g.FillRectangle(New SolidBrush(Color.FromArgb(236, 253, 245)), totRect)
                    g.DrawRectangle(Pens.MediumSeaGreen, Rectangle.Round(totRect))

                    Dim totColX As Single = rightX
                    Dim drawTotCell = Sub(text As String, w As Single, isBold As Boolean, fontBrush As Brush)
                                          totColX -= w
                                          Dim f = If(isBold, _printFontBold, _printFontSmall)
                                          g.DrawString(text, f, fontBrush, New RectangleF(totColX, curY, w, 26), centerFmt)
                                          g.DrawLine(Pens.MediumSeaGreen, totColX, curY, totColX, curY + 26)
                                      End Sub

                    drawTotCell("الإجمالي", colCodeW + colNameW, True, Brushes.DarkSlateGray)
                    drawTotCell(_payrollDetailsList.Sum(Function(d) d.BasicSalary).ToString("N3"), colBasicW, True, Brushes.Black)
                    drawTotCell(_payrollDetailsList.Sum(Function(d) d.TotalAllowances).ToString("N3"), colAllowW, True, Brushes.DarkGreen)
                    drawTotCell(_payrollDetailsList.Sum(Function(d) d.OvertimeAmount).ToString("N3"), colOverW, True, Brushes.DarkBlue)
                    drawTotCell(_payrollDetailsList.Sum(Function(d) d.DeductionAmount).ToString("N3"), colDeductW, True, Brushes.DarkRed)
                    drawTotCell(_payrollDetailsList.Sum(Function(d) d.DelayDeductions).ToString("N3"), colDelayW, True, Brushes.DarkGoldenrod)
                    drawTotCell(_payrollDetailsList.Sum(Function(d) d.AdvancesDeductions).ToString("N3"), colAdvW, True, Brushes.Purple)
                    drawTotCell(_payrollDetailsList.Sum(Function(d) d.NetSalary).ToString("N3"), colNetW, True, Brushes.DarkGreen)
                    drawTotCell("-", colStatusW, False, Brushes.Gray)
                    drawTotCell("-", colNotesW, False, Brushes.Gray)

                    curY += 32
            End Select

            ' Dynamic Signatures Footer
            DrawSignaturesSection(g, marginX, rightX, width, curY, e.MarginBounds.Bottom, centerFmt, useHrDefaultFallback:=(_docType <> "BatchReport"))
            DrawPageNumberFooter(g, marginX, width, e.MarginBounds.Bottom, _printPageNumber)

            e.HasMorePages = False
        End Sub

        Private Function GetSignaturesList(useHrDefaultFallback As Boolean) As List(Of ReportSignatureItem)
            Dim active = _companyInfo?.GetActiveReportSignatures()
            If active IsNot Nothing AndAlso active.Count > 0 Then
                Return active
            End If
            If useHrDefaultFallback Then
                Return New List(Of ReportSignatureItem) From {
                    New ReportSignatureItem With {.Title = "المحاسب / إعداد", .IsEnabled = True},
                    New ReportSignatureItem With {.Title = "الموارد البشرية / تدقيق", .IsEnabled = True},
                    New ReportSignatureItem With {.Title = "المدير المالي / اعتماد", .IsEnabled = True}
                }
            End If
            Return New List(Of ReportSignatureItem)()
        End Function

        Private Function GetSignaturesBlockHeight(useHrDefaultFallback As Boolean) As Single
            Dim sigs = GetSignaturesList(useHrDefaultFallback)
            If sigs.Count = 0 Then Return 0.0F
            Dim rowCount As Integer = CInt(Math.Ceiling(sigs.Count / 4.0R))
            Return (rowCount * 62.0F) + 20.0F
        End Function

        Private Sub DrawSignaturesSection(g As Graphics,
                                          marginX As Single,
                                          rightX As Single,
                                          width As Single,
                                          ByRef curY As Single,
                                          marginBottom As Single,
                                          centerFmt As StringFormat,
                                          useHrDefaultFallback As Boolean)
            Dim sigs = GetSignaturesList(useHrDefaultFallback)
            If sigs.Count = 0 Then Return

            Dim blockH As Single = GetSignaturesBlockHeight(useHrDefaultFallback)
            If curY + blockH < marginBottom - 24.0F AndAlso _docType <> "BatchReport" Then
                curY = Math.Max(curY + 20.0F, marginBottom - blockH - 22.0F)
            Else
                curY += 12.0F
            End If

            g.DrawLine(New Pen(Color.LightGray, 1) With {.DashStyle = Drawing2D.DashStyle.Dash}, marginX, curY, rightX, curY)
            curY += 10.0F

            Dim maxPerRow As Integer = 4
            Dim idx As Integer = 0
            While idx < sigs.Count
                Dim rowCountThisLine = Math.Min(maxPerRow, sigs.Count - idx)
                Dim colSignW As Single = width / CSng(rowCountThisLine)
                For col As Integer = 0 To rowCountThisLine - 1
                    Dim item = sigs(idx + col)
                    Dim boxLeft As Single = rightX - ((col + 1) * colSignW)
                    g.DrawString(If(item.Title, ""), _printFontBold, Brushes.Black, New RectangleF(boxLeft, curY, colSignW, 18), centerFmt)
                    If Not String.IsNullOrWhiteSpace(item.SignerName) Then
                        g.DrawString(item.SignerName, _printFontSmall, Brushes.DimGray, New RectangleF(boxLeft, curY + 18, colSignW, 16), centerFmt)
                    End If
                    Dim linePad As Single = Math.Min(30.0F, colSignW * 0.18F)
                    g.DrawLine(Pens.Gray, boxLeft + linePad, curY + 50, boxLeft + colSignW - linePad, curY + 50)
                Next
                curY += 62.0F
                idx += rowCountThisLine
            End While
        End Sub

        Private Sub DrawPageNumberFooter(g As Graphics, marginX As Single, width As Single, marginBottom As Single, pageNumber As Integer)
            Dim fmt As New StringFormat(StringFormatFlags.DirectionRightToLeft) With {
                .Alignment = StringAlignment.Center,
                .LineAlignment = StringAlignment.Center
            }
            g.DrawString($"صفحة {pageNumber}", _printFontSmall, Brushes.Gray, New RectangleF(marginX, marginBottom - 18.0F, width, 16.0F), fmt)
        End Sub

        Private Sub DrawSectionHeader(g As Graphics, title As String, rightX As Single, curY As Single, width As Single, rtl As StringFormat)
            Dim rect As New RectangleF(rightX - width, curY, width, 22)
            g.FillRectangle(New SolidBrush(Color.FromArgb(240, 244, 248)), rect)
            g.FillRectangle(New SolidBrush(Color.FromArgb(79, 70, 229)), rightX - 5, curY, 5, 22)
            g.DrawString(title, _printFontBold, Brushes.DarkSlateGray, New RectangleF(rightX - width + 10, curY + 1, width - 20, 20), rtl)
        End Sub

        Private Sub DrawDataRow(g As Graphics, lbl1 As String, val1 As String, lbl2 As String, val2 As String, marginX As Single, rightX As Single, curY As Single, width As Single, rtl As StringFormat)
            Dim colW = width / 2.0F
            ' Col 1
            g.DrawString(lbl1, _printFontNormal, Brushes.Gray, New RectangleF(rightX - 120, curY, 120, 20), rtl)
            g.DrawString(val1, _printFontBold, Brushes.Black, New RectangleF(rightX - colW, curY, colW - 120, 20), rtl)
            ' Col 2
            If Not String.IsNullOrEmpty(lbl2) Then
                g.DrawString(lbl2, _printFontNormal, Brushes.Gray, New RectangleF(rightX - colW - 120, curY, 120, 20), rtl)
                g.DrawString(val2, _printFontBold, Brushes.Black, New RectangleF(marginX, curY, colW - 120, 20), rtl)
            End If
        End Sub
    End Class
End Namespace
