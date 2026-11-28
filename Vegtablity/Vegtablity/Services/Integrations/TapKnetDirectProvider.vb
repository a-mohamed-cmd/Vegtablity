Imports System
Imports System.Diagnostics
Imports System.Globalization
Imports System.Net
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Text
Imports System.Threading.Tasks
Imports Vegtablity.Models.Integrations

Namespace Services.Integrations

    ''' <summary>
    ''' مزود الدفع المباشر Tap KNET Direct (API v2 — "source": {"id": "src_kw.knet"})
    ''' معزول بالكامل عن TapPaymentProvider الخاص باللينكات، ويسجل عملياته في نفس سجل InvoicePaymentLinks
    ''' </summary>
    Public Class TapKnetDirectProvider
        Implements IPaymentGatewayProvider

        Private Shared ReadOnly _httpClient As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(20)}

        Public ReadOnly Property ProviderCode As String Implements IPaymentGatewayProvider.ProviderCode
            Get
                Return "TAP_KNET"
            End Get
        End Property

        Private Function ResolveBaseUrl(config As IntegrationProviderConfig) As String
            If config IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(config.BaseUrl) Then
                Return config.BaseUrl.Trim().TrimEnd("/"c)
            End If
            Return "https://api.tap.company/v2"
        End Function

        Public Async Function TestConnectionAsync(config As IntegrationProviderConfig) As Task(Of ConnectionTestResult) Implements IPaymentGatewayProvider.TestConnectionAsync
            Dim sw As Stopwatch = Stopwatch.StartNew()
            Dim res As New ConnectionTestResult()

            Try
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
                Dim secret As String = If(config?.SecretKeyEncrypted, "").Trim()
                If String.IsNullOrWhiteSpace(secret) Then
                    res.IsSuccess = False
                    res.VerifiedStatus = "Error"
                    res.MessageAr = "❌ يرجى إدخال المفتاح السري (Secret Key) لبوابة Tap KNET المباشرة."
                    res.NextStepGuidanceAr = "للتجربة استخدم مفتاح Sandbox (sk_test_...)، وللإنتاج استخدم (sk_live_...) من لوحة تحكم Tap."
                    Return res
                End If

                Dim curr As String = If(String.IsNullOrWhiteSpace(config.DefaultCurrency), "KWD", config.DefaultCurrency.Trim().ToUpperInvariant())
                If curr <> "KWD" Then
                    res.IsSuccess = False
                    res.VerifiedStatus = "Error"
                    res.MessageAr = "⚠️ الدفع المباشر KNET عبر Tap يتطلب العملة KWD حصراً."
                    res.NextStepGuidanceAr = "عدّل حقل العملة إلى KWD ثم أعد اختبار الاتصال."
                    Return res
                End If

                Dim url As String = ResolveBaseUrl(config) & "/charges/list"
                Using req As New HttpRequestMessage(HttpMethod.Post, url)
                    req.Headers.Authorization = New AuthenticationHeaderValue("Bearer", secret)
                    req.Content = New StringContent("{""limit"": 1}", Encoding.UTF8, "application/json")

                    Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req)
                        sw.Stop()
                        res.LatencyMs = sw.ElapsedMilliseconds
                        res.RawResponse = Await resp.Content.ReadAsStringAsync()

                        Dim isLiveKey As Boolean = secret.StartsWith("sk_live_", StringComparison.OrdinalIgnoreCase)
                        If resp.IsSuccessStatusCode OrElse CInt(resp.StatusCode) = 200 OrElse CInt(resp.StatusCode) = 204 Then
                            res.IsSuccess = True
                            res.VerifiedStatus = If(isLiveKey OrElse String.Equals(config.EnvironmentMode, "Live", StringComparison.OrdinalIgnoreCase), "LiveVerified", "SandboxVerified")
                            res.MessageAr = $"✅ نجح الاتصال ببوابة Tap KNET Direct ({config.EnvironmentMode}) خلال {res.LatencyMs}ms."
                            res.NextStepGuidanceAr = "اضغط (💾 حفظ الإعدادات وتفعيل البوابة) لإنشاء الحساب البنكي TapKnet وربط حساب العمولات وتفعيل خيار التحصيل في Flutter."
                        Else
                            res.IsSuccess = False
                            res.VerifiedStatus = "Error"
                            Dim errInfo = Helpers.IntegrationErrorClassifier.ClassifyGatewayResponse("Tap KNET Direct", CInt(resp.StatusCode), res.RawResponse, "/v2/charges/list", "اختبار الاتصال")
                            res.MessageAr = errInfo.FormatCompact()
                            res.NextStepGuidanceAr = errInfo.ActionHintAr
                        End If
                    End Using
                End Using
            Catch ex As Exception
                sw.Stop()
                Dim errInfo = Helpers.IntegrationErrorClassifier.ClassifyException(ex, "Tap KNET Direct", ResolveBaseUrl(config) & "/charges/list", "اختبار الاتصال")
                res.IsSuccess = False
                res.VerifiedStatus = "Error"
                res.LatencyMs = sw.ElapsedMilliseconds
                res.MessageAr = errInfo.FormatCompact()
                res.NextStepGuidanceAr = errInfo.ActionHintAr
            End Try

            Return res
        End Function

        Public Async Function CreatePaymentLinkAsync(config As IntegrationProviderConfig, request As PaymentLinkRequest) As Task(Of PaymentLinkCreationResult) Implements IPaymentGatewayProvider.CreatePaymentLinkAsync
            Dim result As New PaymentLinkCreationResult()
            Try
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
                Dim secret As String = If(config.SecretKeyEncrypted, "").Trim()
                Dim baseUrl As String = ResolveBaseUrl(config) & "/charges"
                Dim amtStr As String = request.Amount.ToString("0.000", CultureInfo.InvariantCulture)
                Dim custName As String = EscapeJson(If(String.IsNullOrWhiteSpace(request.CustomerName), "عميل نقدي", request.CustomerName))
                Dim email As String = EscapeJson(If(String.IsNullOrWhiteSpace(request.CustomerEmail), "customer@vegtablity.local", request.CustomerEmail))
                Dim phoneDigits As String = CleanPhoneDigits(request.CustomerPhone)
                Dim callbackUrl As String = EscapeJson(IntegrationManagerService.NormalizeWebhookUrl(config.CallbackUrl, "TAP_KNET"))
                Dim desc As String = EscapeJson(If(String.IsNullOrWhiteSpace(request.Description), $"سداد KNET مباشر - فاتورة #{request.InvID}", request.Description))

                Dim payload As String =
                    "{" &
                    $"""amount"": {amtStr}," &
                    """currency"": ""KWD""," &
                    """customer_initiated"": true," &
                    """threeDSecure"": true," &
                    """save_card"": false," &
                    $"""description"": ""{desc}""," &
                    """statement_descriptor"": ""KNET Payment""," &
                    $"""metadata"": {{""invoice_id"": ""{request.InvID}""}}," &
                    $"""reference"": {{""transaction"": ""txn_knet_{request.InvID}"", ""order"": ""ORD_{request.InvID}""}}," &
                    $"""customer"": {{""first_name"": ""{custName}"", ""email"": ""{email}"", ""phone"": {{""country_code"": ""965"", ""number"": ""{phoneDigits}""}}}}," &
                    """source"": {""id"": ""src_kw.knet""}," &
                    $"""post"": {{""url"": ""{callbackUrl}""}}," &
                    $"""redirect"": {{""url"": ""{callbackUrl}""}}" &
                    "}"

                Using req As New HttpRequestMessage(HttpMethod.Post, baseUrl)
                    req.Headers.Authorization = New AuthenticationHeaderValue("Bearer", secret)
                    req.Content = New StringContent(payload, Encoding.UTF8, "application/json")

                    Using resp As HttpResponseMessage = Await _httpClient.SendAsync(req)
                        result.RawJson = Await resp.Content.ReadAsStringAsync()
                        If resp.IsSuccessStatusCode Then
                            result.ExternalChargeID = ExtractTapChargeId(result.RawJson)
                            result.ExternalInvoiceID = result.ExternalChargeID
                            result.PaymentUrl = ExtractTapTransactionUrl(result.RawJson, callbackUrl)
                            result.QrCodePayload = result.PaymentUrl
                            result.IsSuccess = Not String.IsNullOrWhiteSpace(result.PaymentUrl)
                            If Not result.IsSuccess Then
                                result.ErrorMessageAr = "تم إنشاء عملية KNET لدى Tap ولكن لم يتم إرجاع رابط صفحة KPay في transaction.url."
                            End If
                        Else
                            result.IsSuccess = False
                            result.ErrorMessageAr = Helpers.IntegrationErrorClassifier.ClassifyGatewayResponse("Tap KNET Direct", CInt(resp.StatusCode), result.RawJson, "/v2/charges (src_kw.knet)", "إصدار جلسة KNET").FormatCompact()
                        End If
                    End Using
                End Using
            Catch ex As Exception
                result.IsSuccess = False
                result.ErrorMessageAr = Helpers.IntegrationErrorClassifier.ClassifyException(ex, "Tap KNET Direct", ResolveBaseUrl(config) & "/charges", "إصدار جلسة KNET").FormatCompact()
            End Try
            Return result
        End Function

        Public Function CheckPaymentStatusAsync(config As IntegrationProviderConfig, externalId As String) As Task(Of String) Implements IPaymentGatewayProvider.CheckPaymentStatusAsync
            Return New TapPaymentProvider().CheckPaymentStatusAsync(config, externalId)
        End Function

        Public Function ProcessRefundAsync(config As IntegrationProviderConfig, request As PaymentRefundRequest) As Task(Of PaymentRefundResult) Implements IPaymentGatewayProvider.ProcessRefundAsync
            Return New TapPaymentProvider().ProcessRefundAsync(config, request)
        End Function

    End Class

End Namespace
