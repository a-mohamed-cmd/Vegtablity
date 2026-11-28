Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Globalization
Imports System.Net
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Text
Imports System.Threading.Tasks
Imports System.Web.Script.Serialization
Imports Vegtablity.Models.Integrations

Namespace Services.Integrations

    ''' <summary>
    ''' مزود الدفع المباشر MyFatoorah KNET Direct (POST /v2/InitiatePayment + POST /v2/ExecutePayment)
    ''' يتجاوز صفحة اختيار الوسائل ويوجه العميل مباشرة لصفحة KNET عند توفر PaymentMethodCode = "kn"
    ''' </summary>
    Public Class MyFatoorahKnetDirectProvider
        Implements IPaymentGatewayProvider

        Private Shared ReadOnly JsonSerializer As New JavaScriptSerializer() With {.MaxJsonLength = Integer.MaxValue}

        Public ReadOnly Property ProviderCode As String Implements IPaymentGatewayProvider.ProviderCode
            Get
                Return "MYFATOORAH_KNET"
            End Get
        End Property

        Private Function ResolveBaseUrl(config As IntegrationProviderConfig) As String
            If config IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(config.BaseUrl) Then
                Return config.BaseUrl.Trim().TrimEnd("/"c)
            End If
            If config IsNot Nothing AndAlso String.Equals(config.EnvironmentMode, "Live", StringComparison.OrdinalIgnoreCase) Then
                Return "https://api.myfatoorah.com"
            End If
            Return "https://apitest.myfatoorah.com"
        End Function

        Private Function CreateClient(secretKey As String, Optional timeoutSeconds As Integer = 20) As HttpClient
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
            Dim client As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(timeoutSeconds)}
            client.DefaultRequestHeaders.Authorization = New AuthenticationHeaderValue("Bearer", secretKey.Trim())
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Return client
        End Function

        Private Async Function ResolveKnetPaymentMethodIdAsync(config As IntegrationProviderConfig, Optional amountVal As Decimal = 1.000D) As Task(Of (Found As Boolean, MethodId As Integer, RawJson As String, StatusCode As Integer))
            Dim url As String = ResolveBaseUrl(config) & "/v2/InitiatePayment"
            Dim bodyJson As String = JsonSerializer.Serialize(New Dictionary(Of String, Object) From {
                {"InvoiceAmount", Math.Round(If(amountVal > 0D, amountVal, 1.000D), 3, MidpointRounding.AwayFromZero)},
                {"CurrencyIso", "KWD"}
            })

            Using client = CreateClient(config.SecretKeyEncrypted, 15)
                Dim resp = Await client.PostAsync(url, New StringContent(bodyJson, Encoding.UTF8, "application/json"))
                Dim rawJson = Await resp.Content.ReadAsStringAsync()
                If Not resp.IsSuccessStatusCode Then
                    Return (False, 0, rawJson, CInt(resp.StatusCode))
                End If

                Dim root = TryCast(JsonSerializer.DeserializeObject(rawJson), Dictionary(Of String, Object))
                If root Is Nothing Then Return (False, 0, rawJson, CInt(resp.StatusCode))

                Dim dataDict = If(root.ContainsKey("Data"), TryCast(root("Data"), Dictionary(Of String, Object)), Nothing)
                Dim methodsObj = If(dataDict IsNot Nothing AndAlso dataDict.ContainsKey("PaymentMethods"), dataDict("PaymentMethods"), Nothing)
                Dim enumerable = TryCast(methodsObj, Collections.IEnumerable)
                If enumerable IsNot Nothing Then
                    For Each item In enumerable
                        Dim m = TryCast(item, Dictionary(Of String, Object))
                        If m Is Nothing Then Continue For
                        Dim code = If(m.ContainsKey("PaymentMethodCode") AndAlso m("PaymentMethodCode") IsNot Nothing, m("PaymentMethodCode").ToString().Trim(), "")
                        Dim enName = If(m.ContainsKey("PaymentMethodEn") AndAlso m("PaymentMethodEn") IsNot Nothing, m("PaymentMethodEn").ToString().Trim(), "")
                        If String.Equals(code, "kn", StringComparison.OrdinalIgnoreCase) OrElse
                           String.Equals(code, "knet", StringComparison.OrdinalIgnoreCase) OrElse
                           enName.IndexOf("knet", StringComparison.OrdinalIgnoreCase) >= 0 Then
                            Dim idVal As Integer = 0
                            If m.ContainsKey("PaymentMethodId") AndAlso m("PaymentMethodId") IsNot Nothing Then
                                Integer.TryParse(m("PaymentMethodId").ToString(), idVal)
                            End If
                            If idVal > 0 Then
                                Return (True, idVal, rawJson, CInt(resp.StatusCode))
                            End If
                        End If
                    Next
                End If
                Return (False, 0, rawJson, CInt(resp.StatusCode))
            End Using
        End Function

        Public Async Function TestConnectionAsync(config As IntegrationProviderConfig) As Task(Of ConnectionTestResult) Implements IPaymentGatewayProvider.TestConnectionAsync
            Dim sw As Stopwatch = Stopwatch.StartNew()
            Dim res As New ConnectionTestResult()

            Try
                If config Is Nothing OrElse String.IsNullOrWhiteSpace(config.SecretKeyEncrypted) Then
                    res.IsSuccess = False
                    res.VerifiedStatus = "Error"
                    res.MessageAr = "❌ يرجى إدخال API Token الخاص ببوابة MyFatoorah KNET."
                    res.NextStepGuidanceAr = "لبيئة التجربة يتوفر التوكن الرسمي SK_KWT_... تلقائياً؛ تأكد من اختيار KWD."
                    Return res
                End If

                Dim curr As String = If(String.IsNullOrWhiteSpace(config.DefaultCurrency), "KWD", config.DefaultCurrency.Trim().ToUpperInvariant())
                If curr <> "KWD" Then
                    res.IsSuccess = False
                    res.VerifiedStatus = "Error"
                    res.MessageAr = "⚠️ الدفع المباشر KNET في MyFatoorah يتطلب العملة KWD."
                    res.NextStepGuidanceAr = "عدّل حقل العملة إلى KWD ثم أعد اختبار الاتصال."
                    Return res
                End If

                Dim lookup = Await ResolveKnetPaymentMethodIdAsync(config, 1.000D)
                sw.Stop()
                res.LatencyMs = sw.ElapsedMilliseconds
                res.RawResponse = lookup.RawJson

                If lookup.Found Then
                    res.IsSuccess = True
                    res.VerifiedStatus = If(String.Equals(config.EnvironmentMode, "Live", StringComparison.OrdinalIgnoreCase), "LiveVerified", "SandboxVerified")
                    res.MessageAr = $"✅ نجح الاتصال ببوابة MyFatoorah KNET Direct ({config.EnvironmentMode}) خلال {res.LatencyMs}ms — معرف KNET (PaymentMethodId = {lookup.MethodId})."
                    res.NextStepGuidanceAr = "اضغط (💾 حفظ الإعدادات وتفعيل البوابة) لإنشاء الحساب البنكي MyFatoorahKnet وربط العمولات وتفعيل التحصيل المباشر."
                ElseIf lookup.StatusCode >= 400 OrElse lookup.StatusCode = 0 Then
                    res.IsSuccess = False
                    res.VerifiedStatus = "Error"
                    Dim errInfo = Helpers.IntegrationErrorClassifier.ClassifyGatewayResponse("MyFatoorah KNET Direct", lookup.StatusCode, lookup.RawJson, "/v2/InitiatePayment", "اختبار الاتصال")
                    res.MessageAr = errInfo.FormatCompact()
                    res.NextStepGuidanceAr = errInfo.ActionHintAr
                Else
                    res.IsSuccess = False
                    res.VerifiedStatus = "Error"
                    res.MessageAr = "⚠️ نجح المصادقة مع MyFatoorah لكن وسيلة KNET (kn) غير مفعلة في حساب التاجر للعملة KWD."
                    res.NextStepGuidanceAr = "فعّل وسيلة الدفع KNET داخل لوحة تحكم التاجر في MyFatoorah ثم أعد الاختبار."
                End If
            Catch ex As Exception
                sw.Stop()
                Dim errInfo = Helpers.IntegrationErrorClassifier.ClassifyException(ex, "MyFatoorah KNET Direct", ResolveBaseUrl(config) & "/v2/InitiatePayment", "اختبار الاتصال")
                res.IsSuccess = False
                res.VerifiedStatus = "Error"
                res.LatencyMs = sw.ElapsedMilliseconds
                res.MessageAr = errInfo.FormatCompact()
                res.NextStepGuidanceAr = errInfo.ActionHintAr
            End Try

            Return res
        End Function

        Public Async Function CreatePaymentLinkAsync(config As IntegrationProviderConfig, request As PaymentLinkRequest) As Task(Of PaymentLinkCreationResult) Implements IPaymentGatewayProvider.CreatePaymentLinkAsync
            Try
                Dim lookup = Await ResolveKnetPaymentMethodIdAsync(config, request.Amount)
                Dim methodId As Integer = If(lookup.Found, lookup.MethodId, 1)
                Dim baseProvider As New MyFatoorahProvider()
                Return Await baseProvider.SendOrExecutePaymentAsync(config, request, methodId)
            Catch ex As Exception
                Return New PaymentLinkCreationResult With {
                    .IsSuccess = False,
                    .ErrorMessageAr = Helpers.IntegrationErrorClassifier.ClassifyException(ex, "MyFatoorah KNET Direct", ResolveBaseUrl(config) & "/v2/ExecutePayment", "إصدار جلسة KNET").FormatCompact()
                }
            End Try
        End Function

        Public Function CheckPaymentStatusAsync(config As IntegrationProviderConfig, externalId As String) As Task(Of String) Implements IPaymentGatewayProvider.CheckPaymentStatusAsync
            Return New MyFatoorahProvider().CheckPaymentStatusAsync(config, externalId)
        End Function

        Public Function ProcessRefundAsync(config As IntegrationProviderConfig, request As PaymentRefundRequest) As Task(Of PaymentRefundResult) Implements IPaymentGatewayProvider.ProcessRefundAsync
            Return New MyFatoorahProvider().ProcessRefundAsync(config, request)
        End Function

    End Class

End Namespace
