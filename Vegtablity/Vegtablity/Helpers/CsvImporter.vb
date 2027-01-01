Imports System.Globalization
Imports System.IO
Imports System.Text
Imports Microsoft.Win32

Namespace Helpers

    ''' <summary>
    ''' أداة مشتركة لاستيراد قوائم الأصناف (الكود/الباركود/الاسم + الكمية) من ملفات CSV
    ''' مع كشف الترميز (UTF-8 / Windows-1256) والفاصل وصف العناوين والأرقام العربية تلقائياً.
    ''' </summary>
    Public Class CsvImporter

        ''' <summary>
        ''' يفتح نافذة اختيار ملف CSV ويعيد قائمة السطور المقروءة، أو Nothing عند إلغاء المستخدم.
        ''' </summary>
        Public Shared Function ReadCodeQuantityRows(Optional dialogTitle As String = "استيراد بيانات من ملف CSV") As List(Of ImportedRow)
            Dim dlg As New OpenFileDialog() With {
                .Title = dialogTitle,
                .Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*",
                .CheckFileExists = True
            }
            If dlg.ShowDialog() <> True Then Return Nothing

            Dim lines = ReadLinesSmart(dlg.FileName)
            Dim result As New List(Of ImportedRow)()
            If lines.Count = 0 Then Return result

            Dim delimiter = DetectDelimiter(lines(0))
            Dim firstFields = ParseCsvLine(lines(0), delimiter)
            Dim codeColIdx As Integer = 0
            Dim qtyColIdx As Integer = 1
            Dim startIndex As Integer = 0

            If LooksLikeHeader(firstFields, codeColIdx, qtyColIdx) Then
                startIndex = 1
            End If

            For i As Integer = startIndex To lines.Count - 1
                Dim fields = ParseCsvLine(lines(i), delimiter)
                If fields.Count = 0 OrElse codeColIdx >= fields.Count Then Continue For

                Dim codeVal = ExcelImporter.NormalizeBarcode(fields(codeColIdx))
                If String.IsNullOrWhiteSpace(codeVal) Then Continue For

                Dim qtyStr = If(qtyColIdx >= 0 AndAlso qtyColIdx < fields.Count, fields(qtyColIdx).Trim(), "0")
                result.Add(New ImportedRow() With {
                    .Barcode = codeVal,
                    .Quantity = ParseQuantity(qtyStr)
                })
            Next

            Return result
        End Function

        Private Shared Function ReadLinesSmart(filePath As String) As List(Of String)
            Dim utf8Strict As New UTF8Encoding(False, True)
            Dim content As String
            Try
                Using sr As New StreamReader(filePath, utf8Strict, True)
                    content = sr.ReadToEnd()
                End Using
            Catch
                content = File.ReadAllText(filePath, Encoding.GetEncoding(1256))
            End Try

            Return content.Split({vbCrLf, vbLf, vbCr}, StringSplitOptions.RemoveEmptyEntries) _
                          .Where(Function(l) Not String.IsNullOrWhiteSpace(l)) _
                          .ToList()
        End Function

        Private Shared Function DetectDelimiter(sampleLine As String) As Char
            If String.IsNullOrEmpty(sampleLine) Then Return ","c
            Dim inQuotes As Boolean = False
            Dim commas As Integer = 0
            Dim semis As Integer = 0
            Dim tabs As Integer = 0

            For Each ch In sampleLine
                If ch = """"c Then
                    inQuotes = Not inQuotes
                ElseIf Not inQuotes Then
                    If ch = ","c Then
                        commas += 1
                    ElseIf ch = ";"c Then
                        semis += 1
                    ElseIf ch = ChrW(9) Then
                        tabs += 1
                    End If
                End If
            Next

            If semis >= commas AndAlso semis > 0 Then Return ";"c
            If tabs > commas AndAlso tabs > 0 Then Return ChrW(9)
            Return ","c
        End Function

        Private Shared Function ParseCsvLine(line As String, delimiter As Char) As List(Of String)
            Dim result As New List(Of String)()
            If line Is Nothing Then Return result

            Dim sb As New StringBuilder()
            Dim inQuotes As Boolean = False
            Dim i As Integer = 0

            While i < line.Length
                Dim ch = line(i)
                If ch = """"c Then
                    If inQuotes AndAlso i + 1 < line.Length AndAlso line(i + 1) = """"c Then
                        sb.Append(""""c)
                        i += 1
                    Else
                        inQuotes = Not inQuotes
                    End If
                ElseIf ch = delimiter AndAlso Not inQuotes Then
                    result.Add(sb.ToString().Trim())
                    sb.Clear()
                Else
                    sb.Append(ch)
                End If
                i += 1
            End While

            result.Add(sb.ToString().Trim())
            Return result
        End Function

        Private Shared Function LooksLikeHeader(fields As List(Of String), ByRef codeColIdx As Integer, ByRef qtyColIdx As Integer) As Boolean
            codeColIdx = 0
            qtyColIdx = 1
            If fields Is Nothing OrElse fields.Count = 0 Then Return False

            Dim detectedCodeIdx As Integer = -1
            Dim detectedQtyIdx As Integer = -1

            For i As Integer = 0 To fields.Count - 1
                Dim col = fields(i).Trim().ToLowerInvariant()
                If detectedCodeIdx < 0 AndAlso (col.Contains("كود") OrElse col.Contains("باركود") OrElse col.Contains("code") OrElse col.Contains("barcode") OrElse col.Contains("sku") OrElse col = "id" OrElse col = "productid") Then
                    detectedCodeIdx = i
                ElseIf detectedQtyIdx < 0 AndAlso (col.Contains("كمية") OrElse col.Contains("الفعلي") OrElse col.Contains("qty") OrElse col.Contains("quantity") OrElse col.Contains("actual") OrElse col.Contains("count")) Then
                    detectedQtyIdx = i
                End If
            Next

            If detectedCodeIdx >= 0 OrElse detectedQtyIdx >= 0 Then
                If detectedCodeIdx >= 0 Then codeColIdx = detectedCodeIdx
                If detectedQtyIdx >= 0 Then qtyColIdx = detectedQtyIdx
                Return True
            End If

            If fields.Count >= 2 Then
                Dim second = NormalizeDigits(fields(1))
                Dim parsedNum As Decimal
                If Not Decimal.TryParse(second, NumberStyles.Any, CultureInfo.InvariantCulture, parsedNum) Then
                    Return True
                End If
            End If

            Return False
        End Function

        Friend Shared Function TryParseQuantity(rawQty As String, ByRef parsedQty As Decimal) As Boolean
            parsedQty = 0D
            If String.IsNullOrWhiteSpace(rawQty) Then Return False

            Dim normalized = NormalizeDigits(rawQty).Replace(" ", String.Empty)
            If String.IsNullOrEmpty(normalized) Then Return False

            If Decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, parsedQty) Then
                Return True
            End If
            If Decimal.TryParse(normalized.Replace(","c, "."c), NumberStyles.Any, CultureInfo.InvariantCulture, parsedQty) Then
                Return True
            End If
            parsedQty = 0D
            Return False
        End Function

        Friend Shared Function ParseQuantity(rawQty As String) As Decimal
            Dim qty As Decimal = 0D
            Return If(TryParseQuantity(rawQty, qty), qty, 0D)
        End Function

        Private Shared Function NormalizeDigits(raw As String) As String
            If String.IsNullOrWhiteSpace(raw) Then Return String.Empty
            Dim sb As New StringBuilder(raw.Length)
            For Each ch In raw.Trim()
                Select Case ch
                    Case "٠"c, "۰"c : sb.Append("0"c)
                    Case "١"c, "۱"c : sb.Append("1"c)
                    Case "٢"c, "۲"c : sb.Append("2"c)
                    Case "٣"c, "۳"c : sb.Append("3"c)
                    Case "٤"c, "۴"c : sb.Append("4"c)
                    Case "٥"c, "۵"c : sb.Append("5"c)
                    Case "٦"c, "۶"c : sb.Append("6"c)
                    Case "٧"c, "۷"c : sb.Append("7"c)
                    Case "٨"c, "۸"c : sb.Append("8"c)
                    Case "٩"c, "۹"c : sb.Append("9"c)
                    Case "٫"c : sb.Append("."c)
                    Case Else : sb.Append(ch)
                End Select
            Next
            Return sb.ToString()
        End Function

    End Class
End Namespace
