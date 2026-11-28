Imports System
Imports System.Collections.Generic
Imports System.Data.SqlClient
Imports System.IO
Imports System.Net.Http
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading.Tasks
Imports System.Windows

Namespace Errors

    ''' <summary>
    ''' المحوّل المصنّف الموحد لأخطاء قاعدة البيانات وواجهات الـ API والنظام في WPF
    ''' </summary>
    Public NotInheritable Class UnifiedErrorTranslator
        Private Sub New()
        End Sub

        Private Shared ReadOnly _bearerRegex As New Regex(
            "(Bearer\s+)[A-Za-z0-9\-_\.=]+",
            RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        Private Shared ReadOnly _secretKvRegex As New Regex(
            "((?:PWD|Password|SecretKey|WebhookSecret|ApiKey|Token)\s*[=:]\s*)[^;\s,""\}\r\n]+",
            RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        Public Shared Function ScrubSecrets(text As String) As String
            If String.IsNullOrWhiteSpace(text) Then Return ""
            Dim cleaned = _bearerRegex.Replace(text, "$1***")
            cleaned = _secretKvRegex.Replace(cleaned, "$1***")
            Return cleaned
        End Function

        Public Shared Function SafeCopyToClipboard(text As String) As Boolean
            If String.IsNullOrEmpty(text) Then Return False
            For attempt As Integer = 1 To 3
                Try
                    Clipboard.SetDataObject(text, False)
                    Return True
                Catch
                    System.Threading.Thread.Sleep(35)
                End Try
            Next
            Return False
        End Function

        Public Shared Sub GetCategoryDefaults(category As UnifiedErrorCategory,
                                              ByRef badgeAr As String,
                                              ByRef titleAr As String,
                                              ByRef hintAr As String)
            Select Case category
                Case UnifiedErrorCategory.DatabaseSql
                    badgeAr = SystemMessages.Translator.DbBadgeAr
                    titleAr = SystemMessages.Translator.DbTitleAr
                    hintAr = SystemMessages.Translator.DbHintAr
                Case UnifiedErrorCategory.ApiEndpoint
                    badgeAr = SystemMessages.Translator.ApiBadgeAr
                    titleAr = SystemMessages.Translator.ApiTitleAr
                    hintAr = SystemMessages.Translator.ApiHintAr
                Case UnifiedErrorCategory.NetworkTimeout
                    badgeAr = SystemMessages.Translator.NetBadgeAr
                    titleAr = SystemMessages.Translator.NetTitleAr
                    hintAr = SystemMessages.Translator.NetHintAr
                Case UnifiedErrorCategory.AuthorizationPermission
                    badgeAr = SystemMessages.Translator.AuthBadgeAr
                    titleAr = SystemMessages.Translator.AuthTitleAr
                    hintAr = SystemMessages.Translator.AuthHintAr
                Case UnifiedErrorCategory.BusinessValidation
                    badgeAr = SystemMessages.Translator.BizBadgeAr
                    titleAr = SystemMessages.Translator.BizTitleAr
                    hintAr = SystemMessages.Translator.BizHintAr
                Case UnifiedErrorCategory.SchemaOrConfig
                    badgeAr = SystemMessages.Translator.SchemaBadgeAr
                    titleAr = SystemMessages.Translator.SchemaTitleAr
                    hintAr = SystemMessages.Translator.SchemaHintAr
                Case UnifiedErrorCategory.DeviceOrIO
                    badgeAr = SystemMessages.Translator.IoBadgeAr
                    titleAr = SystemMessages.Translator.IoTitleAr
                    hintAr = SystemMessages.Translator.IoHintAr
                Case Else
                    badgeAr = SystemMessages.Translator.SysBadgeAr
                    titleAr = SystemMessages.Translator.SysTitleAr
                    hintAr = SystemMessages.Translator.SysHintAr
            End Select
        End Sub

        Public Shared Function Translate(ex As Exception,
                                         Optional prefix As String = Nothing,
                                         Optional sourceName As String = Nothing) As UnifiedErrorPayload
            If ex Is Nothing Then
                Return New UnifiedErrorPayload() With {
                    .Severity = SnapMessageSeverity.[Error],
                    .Category = UnifiedErrorCategory.UnexpectedSystem,
                    .CategoryBadgeAr = "خطأ نظام",
                    .TitleAr = "حدث خطأ غير متوقع",
                    .FriendlyMessage = If(String.IsNullOrWhiteSpace(prefix), "حدث خطأ غير متوقع.", prefix.Trim()),
                    .SourceName = If(sourceName, "")
                }
            End If

            Dim friendly As String = Helpers.DatabaseErrorHelper.FormatError(ex, prefix)
            Dim rawTechnical As String = BuildRawExceptionDetails(ex)
            Dim sqlEx As SqlException = FindSqlException(ex)

            Dim category As UnifiedErrorCategory = UnifiedErrorCategory.UnexpectedSystem
            Dim errorCode As String = ""
            Dim detectedSource As String = If(sourceName, "").Trim()

            If sqlEx IsNot Nothing Then
                Dim primaryNum As Integer = sqlEx.Number
                Dim primaryProc As String = sqlEx.Procedure

                For Each err As SqlError In sqlEx.Errors
                    If err.Number >= 50000 Then
                        primaryNum = err.Number
                        If String.IsNullOrWhiteSpace(primaryProc) Then primaryProc = err.Procedure
                        Exit For
                    ElseIf err.Number <> 3621 AndAlso err.Number <> 3609 AndAlso err.Number <> 0 Then
                        primaryNum = err.Number
                        If String.IsNullOrWhiteSpace(primaryProc) Then primaryProc = err.Procedure
                        Exit For
                    End If
                Next

                errorCode = $"SQL {primaryNum}"
                If String.IsNullOrWhiteSpace(detectedSource) AndAlso Not String.IsNullOrWhiteSpace(primaryProc) Then
                    detectedSource = primaryProc.Trim()
                End If

                Select Case primaryNum
                    Case 53, 40, 2, 10060, 10061, 11001, 18456, 4060, -1, -2
                        category = UnifiedErrorCategory.NetworkTimeout
                    Case 229, 262
                        category = UnifiedErrorCategory.AuthorizationPermission
                    Case 2812, 208, 207
                        category = UnifiedErrorCategory.SchemaOrConfig
                    Case Is >= 50000
                        category = UnifiedErrorCategory.BusinessValidation
                    Case Else
                        category = UnifiedErrorCategory.DatabaseSql
                End Select
            Else
                Dim lowerMsg = rawTechnical.ToLowerInvariant()
                If TypeOf ex Is TimeoutException OrElse TypeOf ex Is TaskCanceledException OrElse
                   lowerMsg.Contains("timeout") OrElse lowerMsg.Contains("timed out") Then
                    category = UnifiedErrorCategory.NetworkTimeout
                    errorCode = "TIMEOUT"
                ElseIf TypeOf ex Is HttpRequestException OrElse lowerMsg.Contains("http ") OrElse lowerMsg.Contains("endpoint") Then
                    category = UnifiedErrorCategory.ApiEndpoint
                    errorCode = "API_ERR"
                ElseIf TypeOf ex Is UnauthorizedAccessException OrElse lowerMsg.Contains("unauthorized") OrElse lowerMsg.Contains("401") OrElse lowerMsg.Contains("403") Then
                    category = UnifiedErrorCategory.AuthorizationPermission
                    errorCode = "AUTH_ERR"
                ElseIf TypeOf ex Is IOException OrElse lowerMsg.Contains("printer") OrElse lowerMsg.Contains("الطابعة") Then
                    category = UnifiedErrorCategory.DeviceOrIO
                    errorCode = "IO_ERR"
                ElseIf TypeOf ex Is ArgumentException OrElse TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is FormatException Then
                    category = UnifiedErrorCategory.BusinessValidation
                    errorCode = "VALIDATION"
                Else
                    category = UnifiedErrorCategory.UnexpectedSystem
                    errorCode = ex.GetType().Name
                End If
            End If

            Dim badgeAr As String = ""
            Dim titleAr As String = ""
            Dim hintAr As String = ""
            GetCategoryDefaults(category, badgeAr, titleAr, hintAr)

            Return New UnifiedErrorPayload() With {
                .Severity = SnapMessageSeverity.[Error],
                .Category = category,
                .CategoryBadgeAr = badgeAr,
                .TitleAr = titleAr,
                .FriendlyMessage = friendly,
                .OriginalTechnicalMessage = rawTechnical,
                .HintAr = hintAr,
                .ErrorCode = errorCode,
                .SourceName = detectedSource
            }
        End Function

        Public Shared Function TranslateIntegration(info As Helpers.IntegrationErrorInfo,
                                                    Optional rawException As Exception = Nothing) As UnifiedErrorPayload
            If info Is Nothing Then
                Return Translate(rawException)
            End If

            Dim category As UnifiedErrorCategory
            Select Case info.Category
                Case Helpers.IntegrationErrorCategory.DatabaseOrAccountingTrigger
                    category = UnifiedErrorCategory.DatabaseSql
                Case Helpers.IntegrationErrorCategory.GatewayEndpointApi
                    category = UnifiedErrorCategory.ApiEndpoint
                Case Helpers.IntegrationErrorCategory.NetworkOrTimeout
                    category = UnifiedErrorCategory.NetworkTimeout
                Case Helpers.IntegrationErrorCategory.AuthorizationOrPermission
                    category = UnifiedErrorCategory.AuthorizationPermission
                Case Else
                    category = UnifiedErrorCategory.BusinessValidation
            End Select

            Dim code As String = If(info.HttpStatusCode.HasValue, $"HTTP {info.HttpStatusCode.Value}", "")
            Dim srcParts As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(info.ProviderName) Then srcParts.Add(info.ProviderName.Trim())
            If Not String.IsNullOrWhiteSpace(info.EndpointPath) Then srcParts.Add(info.EndpointPath.Trim())

            Dim rawDetails As String = If(rawException IsNot Nothing, BuildRawExceptionDetails(rawException), info.FormatForBanner())
            Dim msg As String = If(String.IsNullOrWhiteSpace(info.MessageAr), info.TitleAr, info.MessageAr)

            Return New UnifiedErrorPayload() With {
                .Severity = SnapMessageSeverity.[Error],
                .Category = category,
                .CategoryBadgeAr = If(String.IsNullOrWhiteSpace(info.SourceBadgeAr), "التكامل والربط", info.SourceBadgeAr),
                .TitleAr = info.TitleAr,
                .FriendlyMessage = msg,
                .OriginalTechnicalMessage = ScrubSecrets(rawDetails),
                .HintAr = If(info.ActionHintAr, ""),
                .ErrorCode = code,
                .SourceName = String.Join(" • ", srcParts)
            }
        End Function

        Private Shared Function FindSqlException(ex As Exception) As SqlException
            Dim cur As Exception = ex
            While cur IsNot Nothing
                If TypeOf cur Is SqlException Then Return DirectCast(cur, SqlException)
                If TypeOf cur Is AggregateException Then
                    For Each inner In DirectCast(cur, AggregateException).Flatten().InnerExceptions
                        Dim found = FindSqlException(inner)
                        If found IsNot Nothing Then Return found
                    Next
                End If
                cur = cur.InnerException
            End While
            Return Nothing
        End Function

        Private Shared Function BuildRawExceptionDetails(ex As Exception) As String
            Dim sb As New StringBuilder()
            Dim cur As Exception = ex
            Dim depth As Integer = 0

            While cur IsNot Nothing AndAlso depth < 8
                If depth > 0 Then sb.AppendLine("--- InnerException ---")
                sb.AppendLine($"[{cur.GetType().FullName}] {cur.Message}")

                If TypeOf cur Is SqlException Then
                    Dim sqlEx = DirectCast(cur, SqlException)
                    sb.AppendLine($"SQL Number: {sqlEx.Number}, State: {sqlEx.State}, Class: {sqlEx.Class}, Line: {sqlEx.LineNumber}, Procedure: {sqlEx.Procedure}")
                    For i As Integer = 0 To sqlEx.Errors.Count - 1
                        Dim se = sqlEx.Errors(i)
                        sb.AppendLine($"  SqlError[{i}]: #{se.Number} (Line {se.LineNumber}, Proc '{se.Procedure}'): {se.Message}")
                    Next
                End If

                cur = cur.InnerException
                depth += 1
            End While

            If Not String.IsNullOrWhiteSpace(ex.StackTrace) Then
                sb.AppendLine("--- StackTrace ---")
                sb.AppendLine(ex.StackTrace.Trim())
            End If

            Return ScrubSecrets(sb.ToString().Trim())
        End Function
    End Class

End Namespace
