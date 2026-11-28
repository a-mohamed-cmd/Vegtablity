Imports System
Imports System.Collections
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
    ''' مزود بوابة الدفع UPayments API v1 (كلاس معزول بالكامل عن Tap و MyFatoorah)
    ''' يطبق كتيب UPayments الرسمي (developers.upayments.com):
    ''' /api/v1/charge, /api/v1/get-payment-status, /api/v1/create-refund, /api/v1/check-refund
    ''' </summary>
    Public Class UPaymentsProvider
        Implements IPaymentGatewayProvider

        Private Shared ReadOnly JsonSerializer As New JavaScriptSerializer() With {.MaxJsonLength = Integer.MaxValue}

        Public ReadOnly Property ProviderCode As String Implements IPaymentGatewayProvider.ProviderCode
            Get
                Return "UPAYMENTS"
            End Get
        End Property

        Private Function ResolveBaseUrl(config As IntegrationProviderConfig) As String
            If config IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(config.BaseUrl) Then
                Return config.BaseUrl.Trim().TrimEnd("/"c)
            End If
            If config IsNot Nothing AndAlso String.Equals(config.EnvironmentMode, "Live", StringComparison.OrdinalIgnoreCase) Then
                Return "https://uapi.upayments.com/api/v1"
            End If
            Return "https://sandboxapi.upayments.com/api/v1"
        End Function

        Private Function CreateClient(token As String, Optional timeoutSeconds As Integer = 20) As HttpClient
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12
            Dim client As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(timeoutSeconds)}
            client.DefaultRequestHeaders.Authorization = New AuthenticationHeaderValue("Bearer", token.Trim())
            client.DefaultRequestHeaders.Accept.Add(New MediaTypeWithQualityHeaderValue("application/json"))
            Return client
        End Function

        Private Function DeserializeDict(rawJson As String) As Dictionary(Of String, Object)
            If String.IsNullOrWhiteSpace(rawJson) Then Return New Dictionary(Of String, Object)()
            Try
                Dim obj = JsonSerializer.DeserializeObject(rawJson)
                Dim dict = TryCast(obj, Dictionary(Of String, Object))
                If dict IsNot Nothing Then Return dict
            Catch
            End Try
            Return New Dictionary(Of String, Object)()
        End Function

        Private Function GetStr(dict As Dictionary(Of String, Object), key As String) As String
            If dict Is Nothing Then Return ""
            For Each kvp In dict
                If String.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase) Then
                    Return If(kvp.Value Is Nothing, "", Convert.ToString(kvp.Value, CultureInfo.InvariantCulture))
                End If
            Next
            Return ""
        End Function

        Private Function GetBool(dict As Dictionary(Of String, Object), key As String, defaultVal As Boolean) As Boolean
            If dict Is Nothing Then Return defaultVal
            For Each kvp In dict
                If String.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase) AndAlso kvp.Value IsNot Nothing Then
                    Dim parsed As Boolean
                    If Boolean.TryParse(kvp.Value.ToString(), parsed) Then Return parsed
                End If
            Next
            Return defaultVal
        End Function

        Private Function GetDict(dict As Dictionary(Of String, Object), key As String) As Dictionary(Of String, Object)
            If dict Is Nothing Then Return Nothing
            For Each kvp In dict
                If String.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase) Then
                    Return TryCast(kvp.Value, Dictionary(Of String, Object))
                End If
            Next
            Return Nothing
        End Function

        Private Function ExtractUPaymentsErrorDetails(rawJson As String) As String
            Dim root = DeserializeDict(rawJson)
            If root.Count = 0 Then Return ExtractJsonString(rawJson, "message")

            Dim parts As New List(Of String)()
            For Each key In New String() {"message", "error", "detail"}
                Dim v = GetStr(root, key).Trim()
                If Not String.IsNullOrWhiteSpace(v) Then parts.Add(v)
            Next

            Dim errsDict = GetDict(root, "errors")
            If errsDict IsNot Nothing Then
                For Each kvp In errsDict
                    Dim arr = TryCast(kvp.Value, Object())
                    Dim lst = TryCast(kvp.Value, ArrayList)
                    If arr IsNot Nothing Then
                        For Each item In arr
                            If item IsNot Nothing Then parts.Add($"{kvp.Key}: {item}")
                        Next
                    ElseIf lst IsNot Nothing Then
                        For Each item In lst
                            If item IsNot Nothing Then parts.Add($"{kvp.Key}: {item}")
                        Next
                    ElseIf kvp.Value IsNot Nothing Then
                        parts.Add($"{kvp.Key}: {kvp.Value}")
                    End If
                Next
            End If

            Return String.Join(" | ", parts)
        End Function

        Private Function ExtractSessionIdFromUrl(paymentUrl As String) As String
            If String.IsNullOrWhiteSpace(paymentUrl) Then Return ""
            Try
                Dim uri As Uri = Nothing
                If Uri.TryCreate(paymentUrl, UriKind.Absolute, uri) Then
                    Dim q = uri.Query.TrimStart("?"c)
                    For Each part In q.Split("&"c)
                        Dim kv = part.Split("="c)
                        If kv.Length = 2 AndAlso (String.Equals(kv(0), "session_id", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(kv(0), "sessionId", StringComparison.OrdinalIgnoreCase)) Then
                            Return Uri.UnescapeDataString(kv(1)).Trim()
                        End If
                    Next
                End If
            Catch
            End Try
            Return ""
        End Function

        Private Function BuildStatusUrl(baseUrl As String, externalId As String) As String
            Dim rawId As String = If(externalId, "").Trim()
            If rawId.StartsWith("session_id:", StringComparison.OrdinalIgnoreCase) Then
                Dim sid = rawId.Substring("session_id:".Length).Trim()
                Return $"{baseUrl}/get-payment-status?session_id={Uri.EscapeDataString(sid)}"
            ElseIf rawId.StartsWith("invoice_id:", StringComparison.OrdinalIgnoreCase) Then
                Dim iid = rawId.Substring("invoice_id:".Length).Trim()
                Return $"{baseUrl}/get-payment-status?invoice_id={Uri.EscapeDataString(iid)}"
            End If
            Return $"{baseUrl}/get-payment-status/{Uri.EscapeDataString(rawId)}"
        End Function

        ''' <summary>
        ''' اختبار الاتصال والتحقق من صلاحية Bearer Token في UPayments (Sandbox / Live)
        ''' </summary>
        Public Async Function TestConnectionAsync(config As IntegrationProviderConfig) As Task(Of ConnectionTestResult) Implements IPaymentGatewayProvider.TestConnectionAsync
            Dim sw As Stopwatch = Stopwatch.StartNew()
            Dim res As New ConnectionTestResult()

            Try
                Dim token As String = If(config?.SecretKeyEncrypted, "").Trim()
                If String.IsNullOrWhiteSpace(token) Then
                    res.IsSuccess = False
                    res.VerifiedStatus = "Error"
                    res.MessageAr = "❌ يرجى إدخال مفتاح Bearer Token الخاص ببوابة UPayments."
                    res.NextStepGuidanceAr = "لبيئة التجربة (Sandbox) يمكن استخدام توكن الاختبار الرسمي: NWty8gdjt79cf756hdtyu6u8jht5ns6gfhgy8hdjL أو توكن لوحة تحكم UPayments."
                    Return res
                End If

                Dim url As String = ResolveBaseUrl(config) & "/get-payment-status/TEST_PING_CHECK"
                Using client = CreateClient(token, 15)
                    Using resp As HttpResponseMessage = Await client.GetAsync(url)
                        sw.Stop()
                        res.LatencyMs = sw.ElapsedMilliseconds
                        res.RawResponse = Await resp.Content.ReadAsStringAsync()

                        Dim statusCode As Integer = CInt(resp.StatusCode)
                        ' In UPayments, 401/403 means invalid token; 200 or 404/422 with valid JSON means Bearer token authenticated
                        If statusCode <> 401 AndAlso statusCode <> 403 AndAlso (resp.IsSuccessStatusCode OrElse res.RawResponse.Contains("status") OrElse res.RawResponse.Contains("message")) Then
                            res.IsSuccess = True
                            res.VerifiedStatus = If(String.Equals(config.EnvironmentMode, "Live", StringComparison.OrdinalIgnoreCase), "LiveVerified", "SandboxVerified")
                            res.MessageAr = $"✅ نجح الاتصال ببوابة UPayments ({config.EnvironmentMode}) خلال {res.LatencyMs}ms."
                            res.NextStepGuidanceAr = "تم التحقق من Bearer Token بنجاح! اضغط على (حفظ الإعدادات وتفعيل البوابة) لإنشاء الحساب الفرعي تحت 11 وحساب العمولات تحت 65."
                        Else
                            res.IsSuccess = False
                            res.VerifiedStatus = "Error"
                            Dim errDetail = ExtractUPaymentsErrorDetails(res.RawResponse)
                            Dim errInfo = Helpers.IntegrationErrorClassifier.ClassifyGatewayResponse("UPayments", statusCode, res.RawResponse, "/get-payment-status/TEST_PING_CHECK", "اختبار الاتصال", errDetail)
                            res.MessageAr = errInfo.FormatCompact()
                            res.NextStepGuidanceAr = errInfo.ActionHintAr
                        End If
                    End Using
                End Using
            Catch ex As Exception
                sw.Stop()
                Dim errInfo = Helpers.IntegrationErrorClassifier.ClassifyException(ex, "UPayments", ResolveBaseUrl(config) & "/get-payment-status/TEST_PING_CHECK", "اختبار الاتصال")
                res.IsSuccess = False
                res.VerifiedStatus = "Error"
                res.LatencyMs = sw.ElapsedMilliseconds
                res.MessageAr = errInfo.FormatCompact()
                res.NextStepGuidanceAr = errInfo.ActionHintAr
            End Try

            Return res
        End Function

        ''' <summary>
        ''' إصدار رابط دفع / فاتورة عبر POST /api/v1/charge
        ''' يدعم products و notificationType الإلزامي لوضع create-invoice واستخراج session_id / invoice_id / trackId
        ''' </summary>
        Public Async Function CreatePaymentLinkAsync(config As IntegrationProviderConfig, request As PaymentLinkRequest) As Task(Of PaymentLinkCreationResult) Implements IPaymentGatewayProvider.CreatePaymentLinkAsync
            Dim result As New PaymentLinkCreationResult()
            Try
                Dim token As String = If(config.SecretKeyEncrypted, "").Trim()
                Dim url As String = ResolveBaseUrl(config) & "/charge"
                Dim curr As String = If(String.IsNullOrWhiteSpace(request.CurrencyCode), If(String.IsNullOrWhiteSpace(config.DefaultCurrency), "KWD", config.DefaultCurrency), request.CurrencyCode)
                Dim amtVal As Decimal = Math.Round(request.Amount, 3, MidpointRounding.AwayFromZero)
                Dim custName As String = If(String.IsNullOrWhiteSpace(request.CustomerName), "عميل نقدي", request.CustomerName.Trim())
                Dim phoneDigits As String = CleanPhoneDigits(request.CustomerPhone)
                Dim emailVal As String = If(String.IsNullOrWhiteSpace(request.CustomerEmail), "customer@vegtablity.local", request.CustomerEmail.Trim())
                Dim callbackUrl As String = IntegrationManagerService.NormalizeWebhookUrl(config.CallbackUrl, "UPAYMENTS")
                Dim descText As String = If(String.IsNullOrWhiteSpace(request.Description), $"Invoice #{request.InvID}", request.Description.Trim())
                If descText.Length > 200 Then descText = descText.Substring(0, 200)
                Dim orderRef As String = $"ORD_{request.InvID}_{DateTime.UtcNow.Ticks}"
                Dim notifType As String = If(config.AutoSendSms AndAlso Not String.IsNullOrWhiteSpace(phoneDigits), "sms", "link")

                Dim payloadObj As New Dictionary(Of String, Object) From {
                    {"products", New Object() {
                        New Dictionary(Of String, Object) From {
                            {"name", $"Invoice #{request.InvID}"},
                            {"description", descText},
                            {"price", amtVal},
                            {"quantity", 1}
                        }
                    }},
                    {"order", New Dictionary(Of String, Object) From {
                        {"id", orderRef},
                        {"reference", $"INV_{request.InvID}"},
                        {"description", descText},
                        {"currency", curr},
                        {"amount", amtVal}
                    }},
                    {"language", "ar"},
                    {"paymentGateway", New Dictionary(Of String, Object) From {{"src", "create-invoice"}}},
                    {"notificationType", notifType},
                    {"reference", New Dictionary(Of String, Object) From {{"id", $"INV_{request.InvID}"}}},
                    {"customer", New Dictionary(Of String, Object) From {
                        {"uniqueId", $"CUST_{If(request.PartnerID, 0)}"},
                        {"name", custName},
                        {"email", emailVal},
                        {"mobile", $"+965{phoneDigits}"}
                    }},
                    {"returnUrl", callbackUrl},
                    {"cancelUrl", callbackUrl},
                    {"notificationUrl", callbackUrl}
                }
                Dim bodyJson As String = JsonSerializer.Serialize(payloadObj)

                Using client = CreateClient(token, 20)
                    Dim resp = Await client.PostAsync(url, New StringContent(bodyJson, Encoding.UTF8, "application/json"))
                    result.RawJson = Await resp.Content.ReadAsStringAsync()

                    Dim root = DeserializeDict(result.RawJson)
                    Dim apiOk As Boolean = resp.IsSuccessStatusCode AndAlso GetBool(root, "status", resp.IsSuccessStatusCode)
                    If apiOk Then
                        Dim dataDict = If(GetDict(root, "data"), root)
                        Dim payUrl As String = GetStr(dataDict, "link").Trim()
                        Dim trackId As String = GetStr(dataDict, "trackId").Trim()
                        If String.IsNullOrWhiteSpace(trackId) Then trackId = GetStr(dataDict, "track_id").Trim()
                        Dim invoiceId As String = GetStr(dataDict, "invoice_id").Trim()
                        If String.IsNullOrWhiteSpace(invoiceId) Then invoiceId = GetStr(dataDict, "invoiceId").Trim()
                        Dim sessionId As String = GetStr(dataDict, "session_id").Trim()
                        If String.IsNullOrWhiteSpace(sessionId) Then sessionId = ExtractSessionIdFromUrl(payUrl)
                        Dim upayOrderId As String = GetStr(dataDict, "order_id").Trim()

                        If Not String.IsNullOrWhiteSpace(trackId) Then
                            result.ExternalChargeID = trackId
                        ElseIf Not String.IsNullOrWhiteSpace(invoiceId) Then
                            result.ExternalChargeID = $"invoice_id:{invoiceId}"
                        ElseIf Not String.IsNullOrWhiteSpace(sessionId) Then
                            result.ExternalChargeID = $"session_id:{sessionId}"
                        Else
                            result.ExternalChargeID = orderRef
                        End If

                        result.ExternalInvoiceID = If(String.IsNullOrWhiteSpace(upayOrderId), orderRef, upayOrderId)
                        result.PaymentUrl = payUrl
                        result.QrCodePayload = payUrl
                        result.IsSuccess = Not String.IsNullOrWhiteSpace(payUrl)
                        If Not result.IsSuccess Then
                            result.ErrorMessageAr = "لم تقم بوابة UPayments بإرجاع رابط دفع صالح."
                        End If
                    Else
                        result.IsSuccess = False
                        Dim errDetail = ExtractUPaymentsErrorDetails(result.RawJson)
                        result.ErrorMessageAr = Helpers.IntegrationErrorClassifier.ClassifyGatewayResponse("UPayments", CInt(resp.StatusCode), result.RawJson, "/charge", "إنشاء رابط الدفع", errDetail).FormatCompact()
                    End If
                End Using
            Catch ex As Exception
                result.IsSuccess = False
                result.ErrorMessageAr = Helpers.IntegrationErrorClassifier.ClassifyException(ex, "UPayments", ResolveBaseUrl(config) & "/charge", "إنشاء رابط الدفع").FormatCompact()
            End Try
            Return result
        End Function

        Private Async Function FetchTransactionDetailsAsync(config As IntegrationProviderConfig, externalId As String) As Task(Of Dictionary(Of String, Object))
            If String.IsNullOrWhiteSpace(externalId) Then Return Nothing
            Try
                Dim token As String = If(config.SecretKeyEncrypted, "").Trim()
                Dim url As String = BuildStatusUrl(ResolveBaseUrl(config), externalId)
                Using client = CreateClient(token, 15)
                    Using resp As HttpResponseMessage = Await client.GetAsync(url)
                        If Not resp.IsSuccessStatusCode Then Return Nothing
                        Dim body As String = Await resp.Content.ReadAsStringAsync()
                        Dim root = DeserializeDict(body)
                        Dim dataDict = If(GetDict(root, "data"), root)
                        Dim txDict = GetDict(dataDict, "transaction")
                        Return If(txDict, dataDict)
                    End Using
                End Using
            Catch
                Return Nothing
            End Try
        End Function

        ''' <summary>
        ''' الاستعلام عن حالة الدفع عبر GET /api/v1/get-payment-status
        ''' </summary>
        Public Async Function CheckPaymentStatusAsync(config As IntegrationProviderConfig, externalId As String) As Task(Of String) Implements IPaymentGatewayProvider.CheckPaymentStatusAsync
            Try
                Dim txDict = Await FetchTransactionDetailsAsync(config, externalId)
                If txDict Is Nothing Then Return "Pending"

                Dim resVal As String = GetStr(txDict, "result").Trim().ToUpperInvariant()
                Dim isTerminal As Boolean = GetBool(txDict, "isTerminalStatus", False)
                Select Case resVal
                    Case "CAPTURED", "PAID", "SUCCESS", "APPROVED"
                        Return "Paid"
                    Case "REFUNDED"
                        Return "Refunded"
                    Case "CANCELED", "CANCELLED", "EXPIRED"
                        Return "Expired"
                    Case "NOT CAPTURED", "FAILED", "DECLINED", "ERROR"
                        Return If(isTerminal, "Expired", "Failed")
                End Select
            Catch
            End Try
            Return "Pending"
        End Function

        ''' <summary>
        ''' إرجاع المبلغ للعميل عبر POST /api/v1/create-refund
        ''' يستخرج أولاً order_id الحقيقي من get-payment-status ثم يرسل orderId و totalPrice
        ''' </summary>
        Public Async Function ProcessRefundAsync(config As IntegrationProviderConfig, request As PaymentRefundRequest) As Task(Of PaymentRefundResult) Implements IPaymentGatewayProvider.ProcessRefundAsync
            Dim res As New PaymentRefundResult()
            Try
                Dim token As String = If(config.SecretKeyEncrypted, "").Trim()
                Dim url As String = ResolveBaseUrl(config) & "/create-refund"
                Dim amtVal As Decimal = Math.Round(request.RefundAmount, 3, MidpointRounding.AwayFromZero)
                Dim callbackUrl As String = IntegrationManagerService.NormalizeWebhookUrl(config.CallbackUrl, "UPAYMENTS")

                Dim refundOrderId As String = If(request.ExternalChargeID, "").Trim()
                If Not String.IsNullOrWhiteSpace(refundOrderId) Then
                    Dim txDict = Await FetchTransactionDetailsAsync(config, refundOrderId)
                    Dim resolved = GetStr(txDict, "order_id").Trim()
                    If String.IsNullOrWhiteSpace(resolved) Then resolved = GetStr(txDict, "orderId").Trim()
                    If Not String.IsNullOrWhiteSpace(resolved) Then
                        refundOrderId = resolved
                    End If
                End If

                Dim payloadObj As New Dictionary(Of String, Object) From {
                    {"orderId", refundOrderId},
                    {"totalPrice", amtVal},
                    {"customerFirstName", "Customer"},
                    {"customerEmail", "refund@vegtablity.local"},
                    {"customerMobileNumber", "+96550000000"},
                    {"reference", $"REF_{request.LinkID}"},
                    {"notifyUrl", callbackUrl},
                    {"refundReason", If(String.IsNullOrWhiteSpace(request.Reason), $"Refund link #{request.LinkID}", request.Reason.Trim())}
                }
                Dim bodyJson As String = JsonSerializer.Serialize(payloadObj)

                Using client = CreateClient(token, 20)
                    Dim resp = Await client.PostAsync(url, New StringContent(bodyJson, Encoding.UTF8, "application/json"))
                    res.RawJson = Await resp.Content.ReadAsStringAsync()

                    Dim root = DeserializeDict(res.RawJson)
                    Dim apiOk As Boolean = resp.IsSuccessStatusCode AndAlso GetBool(root, "status", resp.IsSuccessStatusCode)
                    If apiOk Then
                        Dim dObj = If(GetDict(root, "data"), root)
                        Dim refId As String = GetStr(dObj, "refund_order_id").Trim()
                        If String.IsNullOrWhiteSpace(refId) Then refId = GetStr(dObj, "refundOrderId").Trim()
                        If String.IsNullOrWhiteSpace(refId) Then refId = GetStr(dObj, "refund_arn").Trim()
                        If String.IsNullOrWhiteSpace(refId) Then refId = GetStr(dObj, "refundArn").Trim()

                        res.ExternalRefundID = If(String.IsNullOrWhiteSpace(refId), $"UP_REF_{request.LinkID}", refId)
                        res.RefundStatus = "REFUNDED"
                        res.IsSuccess = True
                        res.MessageAr = $"✅ تم تنفيذ إرجاع المبلغ عبر UPayments بنجاح (مرجع الاسترداد: {res.ExternalRefundID})."
                    Else
                        res.IsSuccess = False
                        res.RefundStatus = "FAILED"
                        Dim errDetail = ExtractUPaymentsErrorDetails(res.RawJson)
                        res.MessageAr = TranslateGatewayRefundError("UPayments", CInt(resp.StatusCode), res.RawJson, errDetail)
                    End If
                End Using
            Catch ex As Exception
                res.IsSuccess = False
                res.RefundStatus = "FAILED"
                res.MessageAr = "❌ استثناء أثناء إرجاع المبلغ عبر UPayments: " & ex.Message
            End Try
            Return res
        End Function

    End Class

End Namespace
