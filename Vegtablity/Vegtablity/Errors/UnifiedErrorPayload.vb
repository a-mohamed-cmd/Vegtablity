Imports System
Imports System.Collections
Imports System.Collections.Generic
Imports System.Data
Imports System.Linq
Imports System.Text
Imports System.Web.Script.Serialization

Namespace Errors

    ''' <summary>
    ''' محلل ذكي لتحويل النصوص المتضمنة بيانات JSON (كائن أو مصفوفة) إلى DataTable للعرض الجدولي السهل مع استخراج النص التوضيحي
    ''' </summary>
    Public NotInheritable Class SnapJsonTableHelper
        Private Sub New()
        End Sub

        Public Shared Function TryExtractTable(rawText As String,
                                               ByRef extractedSummary As String,
                                               ByRef extractedJson As String,
                                               ByRef tableResult As DataTable) As Boolean
            extractedSummary = If(rawText, "").Trim()
            extractedJson = ""
            tableResult = Nothing

            If String.IsNullOrWhiteSpace(rawText) Then Return False

            Dim trimmed = rawText.Trim()
            Dim jsonStartIdx = FindJsonCandidateStart(trimmed)
            If jsonStartIdx < 0 Then Return False

            Dim leadingText = If(jsonStartIdx > 0, trimmed.Substring(0, jsonStartIdx).Trim().TrimEnd(":"c, "-"c), "")
            Dim candidate = trimmed.Substring(jsonStartIdx).Trim()

            Dim obj As Object = Nothing
            Try
                Dim ser As New JavaScriptSerializer() With {.MaxJsonLength = Integer.MaxValue}
                obj = ser.DeserializeObject(candidate)
            Catch
                Return False
            End Try

            If obj Is Nothing Then Return False

            Dim innerSummary As String = ""
            Dim dt As DataTable = ConvertObjectToTable(obj, innerSummary)
            If dt Is Nothing OrElse dt.Rows.Count = 0 Then Return False

            extractedJson = candidate
            tableResult = dt

            If Not String.IsNullOrWhiteSpace(leadingText) Then
                extractedSummary = leadingText
            ElseIf Not String.IsNullOrWhiteSpace(innerSummary) Then
                extractedSummary = innerSummary
            Else
                extractedSummary = $"بيانات تفصيلية ({dt.Rows.Count} صف)"
            End If

            Return True
        End Function

        Private Shared Function FindJsonCandidateStart(text As String) As Integer
            If String.IsNullOrWhiteSpace(text) Then Return -1
            Dim braceIdx = text.IndexOf("{"c)
            Dim bracketIdx = text.IndexOf("["c)
            If braceIdx < 0 AndAlso bracketIdx < 0 Then Return -1
            If braceIdx < 0 Then Return bracketIdx
            If bracketIdx < 0 Then Return braceIdx
            Return Math.Min(braceIdx, bracketIdx)
        End Function

        Private Shared Function ConvertObjectToTable(parsed As Object, ByRef innerSummary As String) As DataTable
            innerSummary = ""
            Dim arr = TryCast(parsed, IEnumerable)
            If arr IsNot Nothing AndAlso Not TypeOf parsed Is String AndAlso Not TypeOf parsed Is IDictionary Then
                Return BuildTableFromArray(arr)
            End If

            Dim dict = TryCast(parsed, IDictionary)
            If dict IsNot Nothing Then
                Dim summaryKeys = New String() {"message", "msg", "friendlyMessage", "title", "detail", "details", "error", "notes", "note"}
                For Each sk In summaryKeys
                    For Each kObj In dict.Keys
                        Dim kStr = Convert.ToString(kObj)
                        If String.Equals(kStr, sk, StringComparison.OrdinalIgnoreCase) AndAlso dict(kObj) IsNot Nothing Then
                            Dim valStr = Convert.ToString(dict(kObj)).Trim()
                            If Not String.IsNullOrWhiteSpace(valStr) AndAlso Not valStr.StartsWith("{") AndAlso Not valStr.StartsWith("[") Then
                                innerSummary = valStr
                                Exit For
                            End If
                        End If
                    Next
                    If Not String.IsNullOrWhiteSpace(innerSummary) Then Exit For
                Next

                ' إذا احتوى الكائن على مصفوفة داخلية للبيانات (items / data / rows / ...) نعرضها كجدول متعدد الأعمدة
                Dim arrayPriorityKeys = New String() {"items", "rows", "data", "records", "details", "list", "recipes", "products"}
                For Each ak In arrayPriorityKeys
                    For Each kObj In dict.Keys
                        If String.Equals(Convert.ToString(kObj), ak, StringComparison.OrdinalIgnoreCase) Then
                            Dim subArr = TryCast(dict(kObj), IEnumerable)
                            If subArr IsNot Nothing AndAlso Not TypeOf dict(kObj) Is String AndAlso Not TypeOf dict(kObj) Is IDictionary Then
                                Dim subDt = BuildTableFromArray(subArr)
                                If subDt IsNot Nothing AndAlso subDt.Rows.Count > 0 Then Return subDt
                            End If
                        End If
                    Next
                Next

                For Each kObj In dict.Keys
                    Dim v = dict(kObj)
                    Dim subArr = TryCast(v, IEnumerable)
                    If subArr IsNot Nothing AndAlso Not TypeOf v Is String AndAlso Not TypeOf v Is IDictionary Then
                        Dim subDt = BuildTableFromArray(subArr)
                        If subDt IsNot Nothing AndAlso subDt.Rows.Count > 0 Then Return subDt
                    End If
                Next

                ' كائن مسطح من أزواج مفتاح / قيمة -> جدول من عمودين (البيان | القيمة)
                Dim kvTable As New DataTable("JsonFields")
                kvTable.Columns.Add("البيان", GetType(String))
                kvTable.Columns.Add("القيمة", GetType(String))
                For Each kObj In dict.Keys
                    Dim keyName = Convert.ToString(kObj)
                    Dim valFormatted = FormatJsonCellValue(dict(kObj))
                    kvTable.Rows.Add(keyName, valFormatted)
                Next
                Return kvTable
            End If

            Return Nothing
        End Function

        Private Shared Function BuildTableFromArray(items As IEnumerable) As DataTable
            Dim rowsList As New List(Of Object)()
            For Each it In items
                rowsList.Add(it)
            Next
            If rowsList.Count = 0 Then Return Nothing

            Dim dictRows = rowsList.Select(Function(x) TryCast(x, IDictionary)).Where(Function(d) d IsNot Nothing).ToList()
            Dim dt As New DataTable("JsonData")

            If dictRows.Count = rowsList.Count Then
                Dim rawToSafe As New Dictionary(Of String, String)(StringComparer.Ordinal)
                Dim rawKeys As New List(Of String)()
                For Each d In dictRows
                    For Each kObj In d.Keys
                        Dim colName = Convert.ToString(kObj)
                        If Not String.IsNullOrWhiteSpace(colName) AndAlso Not rawToSafe.ContainsKey(colName) Then
                            Dim safeName = SanitizeDataGridColumnName(colName, dt)
                            rawToSafe(colName) = safeName
                            rawKeys.Add(colName)
                            dt.Columns.Add(safeName, GetType(String))
                        End If
                    Next
                Next
                If rawKeys.Count = 0 Then Return Nothing
                For Each d In dictRows
                    Dim row = dt.NewRow()
                    For Each rawKey In rawKeys
                        Dim safeName = rawToSafe(rawKey)
                        row(safeName) = If(d.Contains(rawKey), FormatJsonCellValue(d(rawKey)), "")
                    Next
                    dt.Rows.Add(row)
                Next
                Return dt
            End If

            dt.Columns.Add("القيمة", GetType(String))
            For Each item In rowsList
                dt.Rows.Add(FormatJsonCellValue(item))
            Next
            Return dt
        End Function

        Private Shared Function SanitizeDataGridColumnName(rawName As String, existingTable As DataTable) As String
            ' WPF DataGrid AutoGenerateColumns uses PropertyPath where "/", ".", "[", "]", "^", "(", ")" break binding resolution
            Dim cleaned = rawName.Trim().
                Replace(" / ", " - ").
                Replace("/", " - ").
                Replace("\", " - ").
                Replace(".", " · ").
                Replace("[", "").
                Replace("]", "").
                Replace("^", "").
                Replace("(", "").
                Replace(")", "")
            If String.IsNullOrWhiteSpace(cleaned) Then cleaned = "عمود"
            Dim candidate = cleaned
            Dim idx = 2
            While existingTable IsNot Nothing AndAlso existingTable.Columns.Contains(candidate)
                candidate = $"{cleaned} ({idx})"
                idx += 1
            End While
            Return candidate
        End Function

        Private Shared Function FormatJsonCellValue(val As Object) As String
            If val Is Nothing Then Return ""
            If TypeOf val Is Boolean Then Return If(CBool(val), "نعم", "لا")
            If TypeOf val Is IDictionary OrElse (TypeOf val Is IEnumerable AndAlso Not TypeOf val Is String) Then
                Try
                    Return New JavaScriptSerializer().Serialize(val)
                Catch
                End Try
            End If
            Return Convert.ToString(val)
        End Function
    End Class

    ''' <summary>
    ''' التصنيف الموحد لأنواع الأخطاء لتمييز أخطاء قاعدة البيانات عن أخطاء الخادم والـ API والشبكة
    ''' </summary>
    Public Enum UnifiedErrorCategory
        DatabaseSql
        ApiEndpoint
        NetworkTimeout
        AuthorizationPermission
        BusinessValidation
        SchemaOrConfig
        DeviceOrIO
        UnexpectedSystem
    End Enum

    ''' <summary>
    ''' مستوى الإشعار العائم (SnapMessage)
    ''' </summary>
    Public Enum SnapMessageSeverity
        Success
        Warning
        [Error]
        Info
    End Enum

    ''' <summary>
    ''' نموذج البيانات الموحد للرسائل والأخطاء في WPF: يضم الرسالة المفهومة والرسالة التقنية الأصلية
    ''' </summary>
    Public Class UnifiedErrorPayload
        Public Property Severity As SnapMessageSeverity = SnapMessageSeverity.[Error]
        Public Property Category As UnifiedErrorCategory = UnifiedErrorCategory.UnexpectedSystem
        Public Property CategoryBadgeAr As String = "خطأ نظام"
        Public Property TitleAr As String = "حدث خطأ غير متوقع"
        Public Property FriendlyMessage As String = ""
        Public Property OriginalTechnicalMessage As String = ""
        Public Property HintAr As String = ""
        Public Property ErrorCode As String = ""
        Public Property SourceName As String = ""
        Public Property OccurredAt As DateTime = DateTime.Now
        Public Property CustomDurationSeconds As Double? = Nothing
        Public Property StructuredJson As String = ""

        Public Function GetStructuredDataTable(ByRef summaryText As String) As DataTable
            summaryText = ""
            Dim dummyJson As String = ""
            Dim dt As DataTable = Nothing

            If Not String.IsNullOrWhiteSpace(StructuredJson) AndAlso
               SnapJsonTableHelper.TryExtractTable(StructuredJson, summaryText, dummyJson, dt) Then
                Return dt
            End If

            If Not String.IsNullOrWhiteSpace(OriginalTechnicalMessage) AndAlso
               SnapJsonTableHelper.TryExtractTable(OriginalTechnicalMessage, summaryText, dummyJson, dt) Then
                Return dt
            End If

            If Not String.IsNullOrWhiteSpace(FriendlyMessage) AndAlso
               SnapJsonTableHelper.TryExtractTable(FriendlyMessage, summaryText, dummyJson, dt) Then
                Return dt
            End If

            Return Nothing
        End Function

        Public ReadOnly Property HasStructuredJson As Boolean
            Get
                Dim sumTmp As String = ""
                Dim dt = GetStructuredDataTable(sumTmp)
                Return dt IsNot Nothing AndAlso dt.Rows.Count > 0
            End Get
        End Property

        Public ReadOnly Property IsError As Boolean
            Get
                Return Severity = SnapMessageSeverity.[Error]
            End Get
        End Property

        Public ReadOnly Property HasTechnicalDetails As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(OriginalTechnicalMessage) OrElse
                       Not String.IsNullOrWhiteSpace(ErrorCode) OrElse
                       Not String.IsNullOrWhiteSpace(SourceName) OrElse
                       Not String.IsNullOrWhiteSpace(HintAr) OrElse
                       HasStructuredJson
            End Get
        End Property

        Public ReadOnly Property ShowActionButtons As Boolean
            Get
                Return IsError OrElse HasTechnicalDetails OrElse HasStructuredJson
            End Get
        End Property

        Public ReadOnly Property FormattedBadge As String
            Get
                If Not String.IsNullOrWhiteSpace(ErrorCode) Then
                    Return $"{CategoryBadgeAr} • {ErrorCode.Trim()}"
                End If
                Return CategoryBadgeAr
            End Get
        End Property

        Public ReadOnly Property FormattedTimestamp As String
            Get
                Return OccurredAt.ToString("yyyy-MM-dd HH:mm:ss")
            End Get
        End Property

        Public ReadOnly Property BackgroundHex As String
            Get
                Select Case Severity
                    Case SnapMessageSeverity.Success
                        Return "#065F46"
                    Case SnapMessageSeverity.Warning
                        Return "#92400E"
                    Case SnapMessageSeverity.Info
                        Return "#1E40AF"
                    Case Else
                        Select Case Category
                            Case UnifiedErrorCategory.DatabaseSql
                                Return "#9A3412"
                            Case UnifiedErrorCategory.ApiEndpoint
                                Return "#B91C1C"
                            Case UnifiedErrorCategory.NetworkTimeout
                                Return "#1E3A8A"
                            Case UnifiedErrorCategory.AuthorizationPermission
                                Return "#6B21A8"
                            Case UnifiedErrorCategory.BusinessValidation
                                Return "#B45309"
                            Case UnifiedErrorCategory.SchemaOrConfig
                                Return "#9D174D"
                            Case UnifiedErrorCategory.DeviceOrIO
                                Return "#334155"
                            Case Else
                                Return "#7F1D1D"
                        End Select
                End Select
            End Get
        End Property

        Public ReadOnly Property AccentHex As String
            Get
                Select Case Severity
                    Case SnapMessageSeverity.Success
                        Return "#34D399"
                    Case SnapMessageSeverity.Warning
                        Return "#FBBF24"
                    Case SnapMessageSeverity.Info
                        Return "#60A5FA"
                    Case Else
                        Select Case Category
                            Case UnifiedErrorCategory.DatabaseSql
                                Return "#FB923C"
                            Case UnifiedErrorCategory.ApiEndpoint
                                Return "#F87171"
                            Case UnifiedErrorCategory.NetworkTimeout
                                Return "#60A5FA"
                            Case UnifiedErrorCategory.AuthorizationPermission
                                Return "#C084FC"
                            Case UnifiedErrorCategory.BusinessValidation
                                Return "#FBBF24"
                            Case UnifiedErrorCategory.SchemaOrConfig
                                Return "#F472B6"
                            Case UnifiedErrorCategory.DeviceOrIO
                                Return "#94A3B8"
                            Case Else
                                Return "#FCA5A5"
                        End Select
                End Select
            End Get
        End Property

        Public ReadOnly Property IconText As String
            Get
                Select Case Severity
                    Case SnapMessageSeverity.Success
                        Return "✅"
                    Case SnapMessageSeverity.Warning
                        Return "⚠️"
                    Case SnapMessageSeverity.Info
                        Return "ℹ️"
                    Case Else
                        Select Case Category
                            Case UnifiedErrorCategory.DatabaseSql
                                Return "🗄️"
                            Case UnifiedErrorCategory.ApiEndpoint
                                Return "☁️"
                            Case UnifiedErrorCategory.NetworkTimeout
                                Return "📡"
                            Case UnifiedErrorCategory.AuthorizationPermission
                                Return "🔒"
                            Case UnifiedErrorCategory.BusinessValidation
                                Return "⚠️"
                            Case UnifiedErrorCategory.SchemaOrConfig
                                Return "⚙️"
                            Case UnifiedErrorCategory.DeviceOrIO
                                Return "🖨️"
                            Case Else
                                Return "⛔"
                        End Select
                End Select
            End Get
        End Property

        Public Function BuildClipboardReport() As String
            Dim sb As New StringBuilder()
            sb.AppendLine("=== تقرير إشعار النظام (Vegtablity) ===")
            sb.AppendLine($"التصنيف: {FormattedBadge}")
            If Not String.IsNullOrWhiteSpace(TitleAr) Then
                sb.AppendLine($"العنوان: {TitleAr}")
            End If
            sb.AppendLine($"الرسالة: {FriendlyMessage}")
            If Not String.IsNullOrWhiteSpace(HintAr) Then
                sb.AppendLine($"الحل المقترح: {HintAr}")
            End If
            If Not String.IsNullOrWhiteSpace(SourceName) Then
                sb.AppendLine($"المصدر: {SourceName}")
            End If
            sb.AppendLine($"الوقت: {FormattedTimestamp}")
            If Not String.IsNullOrWhiteSpace(OriginalTechnicalMessage) Then
                sb.AppendLine("--- الرسالة التقنية الأصلية ---")
                sb.AppendLine(OriginalTechnicalMessage.Trim())
            End If
            Return sb.ToString().Trim()
        End Function

        Public Shared Function CreateSuccess(message As String, Optional titleAr As String = "تم بنجاح") As UnifiedErrorPayload
            Return New UnifiedErrorPayload() With {
                .Severity = SnapMessageSeverity.Success,
                .Category = UnifiedErrorCategory.BusinessValidation,
                .CategoryBadgeAr = "تم بنجاح",
                .TitleAr = titleAr,
                .FriendlyMessage = message
            }
        End Function

        Public Shared Function CreateWarning(message As String, Optional titleAr As String = "تنبيه", Optional details As String = "") As UnifiedErrorPayload
            Return New UnifiedErrorPayload() With {
                .Severity = SnapMessageSeverity.Warning,
                .Category = UnifiedErrorCategory.BusinessValidation,
                .CategoryBadgeAr = "تنبيه",
                .TitleAr = titleAr,
                .FriendlyMessage = message,
                .OriginalTechnicalMessage = If(details, "")
            }
        End Function

        Public Shared Function CreateInfo(message As String, Optional titleAr As String = "معلومة") As UnifiedErrorPayload
            Return New UnifiedErrorPayload() With {
                .Severity = SnapMessageSeverity.Info,
                .Category = UnifiedErrorCategory.BusinessValidation,
                .CategoryBadgeAr = "إشعار",
                .TitleAr = titleAr,
                .FriendlyMessage = message
            }
        End Function
    End Class

End Namespace
