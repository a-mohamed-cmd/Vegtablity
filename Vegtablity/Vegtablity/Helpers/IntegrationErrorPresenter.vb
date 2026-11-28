Imports System
Imports System.Collections
Imports System.Collections.Generic
Imports System.Data.SqlClient
Imports System.Net
Imports System.Net.Http
Imports System.Threading.Tasks
Imports System.Web.Script.Serialization

Namespace Helpers

    ''' <summary>
    ''' تصنيف مصدر الخطأ لتمييز أخطاء قاعدة البيانات والقيود المحاسبية عن أخطاء نقاط الاتصال (Endpoints) وبوابات الدفع
    ''' </summary>
    Public Enum IntegrationErrorCategory
        DatabaseOrAccountingTrigger
        GatewayEndpointApi
        NetworkOrTimeout
        AuthorizationOrPermission
        ValidationOrBusinessRule
    End Enum

    ''' <summary>
    ''' نموذج موحد ومنظم لرسائل الأخطاء في صفحات الربط وعمليات الدفع الإلكتروني
    ''' </summary>
    Public Class IntegrationErrorInfo
        Public Property Category As IntegrationErrorCategory = IntegrationErrorCategory.ValidationOrBusinessRule
        Public Property SourceBadgeAr As String = ""
        Public Property TitleAr As String = ""
        Public Property MessageAr As String = ""
        Public Property ActionHintAr As String = ""
        Public Property HttpStatusCode As Integer?
        Public Property EndpointPath As String = ""
        Public Property ProviderName As String = ""

        Public ReadOnly Property IsDatabaseError As Boolean
            Get
                Return Category = IntegrationErrorCategory.DatabaseOrAccountingTrigger
            End Get
        End Property

        Public ReadOnly Property IsEndpointError As Boolean
            Get
                Return Category = IntegrationErrorCategory.GatewayEndpointApi OrElse
                       Category = IntegrationErrorCategory.NetworkOrTimeout OrElse
                       Category = IntegrationErrorCategory.AuthorizationOrPermission
            End Get
        End Property

        Public Function FormatForBanner() As String
            Dim parts As New List(Of String)()
            If Not String.IsNullOrWhiteSpace(SourceBadgeAr) Then
                Dim epInfo As String = If(Not String.IsNullOrWhiteSpace(EndpointPath), $" | {EndpointPath}", "")
                Dim codeInfo As String = If(HttpStatusCode.HasValue, $" (HTTP {HttpStatusCode.Value})", "")
                parts.Add($"[{SourceBadgeAr}{codeInfo}{epInfo}]")
            End If
            If Not String.IsNullOrWhiteSpace(TitleAr) Then
                parts.Add(TitleAr)
            End If
            If Not String.IsNullOrWhiteSpace(MessageAr) Then
                parts.Add(MessageAr)
            End If
            If Not String.IsNullOrWhiteSpace(ActionHintAr) Then
                parts.Add("💡 الحل: " & ActionHintAr)
            End If
            Return String.Join(Environment.NewLine, parts)
        End Function

        Public Function FormatCompact() As String
            Dim header As String = If(String.IsNullOrWhiteSpace(SourceBadgeAr), TitleAr, $"[{SourceBadgeAr}] {TitleAr}")
            Dim body As String = If(String.IsNullOrWhiteSpace(MessageAr), "", MessageAr)
            Dim hint As String = If(String.IsNullOrWhiteSpace(ActionHintAr), "", $" — 💡 {ActionHintAr}")
            If String.IsNullOrWhiteSpace(header) Then Return body & hint
            If String.IsNullOrWhiteSpace(body) Then Return header & hint
            Return $"{header}: {body}{hint}"
        End Function
    End Class

    ''' <summary>
    ''' مصنّف ومنسّق احترافي موحد لأخطاء التكامل (Integration) وعمليات الدفع الإلكتروني في WPF
    ''' </summary>
    Public NotInheritable Class IntegrationErrorClassifier
        Private Sub New()
        End Sub

        Private Shared ReadOnly _json As New JavaScriptSerializer() With {.MaxJsonLength = Integer.MaxValue}

        Private Shared Function ContainsSqlException(ex As Exception) As Boolean
            Dim cur As Exception = ex
            While cur IsNot Nothing
                If TypeOf cur Is SqlException Then Return True
                If TypeOf cur Is AggregateException Then
                    For Each inner In DirectCast(cur, AggregateException).Flatten().InnerExceptions
                        If ContainsSqlException(inner) Then Return True
                    Next
                End If
                cur = cur.InnerException
            End While
            Return False
        End Function

        Private Shared Function LooksLikeDatabaseMessage(text As String) As Boolean
            If String.IsNullOrWhiteSpace(text) Then Return False
            Dim l = text.ToLowerInvariant()
            Return l.Contains("sql server") OrElse
                   l.Contains("raiserror") OrElse
                   l.Contains("stored procedure") OrElse
                   l.Contains("trigger") OrElse
                   l.Contains("تريجر") OrElse
                   l.Contains("قاعدة البيانات") OrElse
                   l.Contains("القيد المحاسبي") OrElse
                   l.Contains("شجرة الحسابات") OrElse
                   l.Contains("foreign key") OrElse
                   l.Contains("reference constraint") OrElse
                   l.Contains("unique key") OrElse
                   l.Contains("primary key") OrElse
                   l.Contains("deadlock")
        End Function

        Public Shared Function ExtractJsonErrorDetails(rawJson As String) As String
            If String.IsNullOrWhiteSpace(rawJson) Then Return ""
            Try
                Dim root = TryCast(_json.DeserializeObject(rawJson), Dictionary(Of String, Object))
                If root Is Nothing Then Return ""

                Dim parts As New List(Of String)()
                For Each key In New String() {"Message", "message", "description", "error_description", "error", "detail"}
                    If root.ContainsKey(key) AndAlso root(key) IsNot Nothing Then
                        Dim s = root(key).ToString().Trim()
                        If Not String.IsNullOrWhiteSpace(s) AndAlso
                           Not String.Equals(s, "Validation Errors", StringComparison.OrdinalIgnoreCase) AndAlso
                           Not String.Equals(s, "Bad Request", StringComparison.OrdinalIgnoreCase) Then
                            parts.Add(s)
                        End If
                    End If
                Next

                For Each arrKey In New String() {"ValidationErrors", "FieldsErrors"}
                    If root.ContainsKey(arrKey) AndAlso root(arrKey) IsNot Nothing Then
                        Dim enumerable = TryCast(root(arrKey), IEnumerable)
                        If enumerable IsNot Nothing Then
                            For Each item In enumerable
                                Dim d = TryCast(item, Dictionary(Of String, Object))
                                If d IsNot Nothing Then
                                    Dim nm = If(d.ContainsKey("Name") AndAlso d("Name") IsNot Nothing, d("Name").ToString().Trim(), "")
                                    Dim errTxt = If(d.ContainsKey("Error") AndAlso d("Error") IsNot Nothing, d("Error").ToString().Trim(), "")
                                    If Not String.IsNullOrWhiteSpace(errTxt) Then
                                        parts.Add(If(String.IsNullOrWhiteSpace(nm), errTxt, $"{nm}: {errTxt}"))
                                    End If
                                End If
                            Next
                        End If
                    End If
                Next

                If root.ContainsKey("errors") AndAlso root("errors") IsNot Nothing Then
                    Dim errDict = TryCast(root("errors"), Dictionary(Of String, Object))
                    If errDict IsNot Nothing Then
                        For Each kvp In errDict
                            Dim listItems = TryCast(kvp.Value, IEnumerable)
                            If listItems IsNot Nothing AndAlso Not TypeOf kvp.Value Is String Then
                                For Each subItem In listItems
                                    If subItem IsNot Nothing Then parts.Add($"{kvp.Key}: {subItem}")
                                Next
                            ElseIf kvp.Value IsNot Nothing Then
                                parts.Add($"{kvp.Key}: {kvp.Value}")
                            End If
                        Next
                    Else
                        Dim errArr = TryCast(root("errors"), IEnumerable)
                        If errArr IsNot Nothing AndAlso Not TypeOf root("errors") Is String Then
                            For Each item In errArr
                                Dim d = TryCast(item, Dictionary(Of String, Object))
                                If d IsNot Nothing Then
                                    Dim desc = If(d.ContainsKey("description") AndAlso d("description") IsNot Nothing, d("description").ToString(),
                                                  If(d.ContainsKey("message") AndAlso d("message") IsNot Nothing, d("message").ToString(), ""))
                                    If Not String.IsNullOrWhiteSpace(desc) Then parts.Add(desc.Trim())
                                ElseIf item IsNot Nothing Then
                                    parts.Add(item.ToString().Trim())
                                End If
                            Next
                        End If
                    End If
                End If

                Dim distinctParts As New List(Of String)()
                For Each p In parts
                    Dim clean = p.Trim()
                    If Not String.IsNullOrWhiteSpace(clean) AndAlso Not distinctParts.Contains(clean) Then
                        distinctParts.Add(clean)
                    End If
                Next
                Return String.Join(" | ", distinctParts)
            Catch
                Return ""
            End Try
        End Function

        Public Shared Function ClassifyException(
            ex As Exception,
            Optional providerName As String = Nothing,
            Optional endpointPath As String = Nothing,
            Optional operationNameAr As String = Nothing
        ) As IntegrationErrorInfo

            Dim gw As String = If(String.IsNullOrWhiteSpace(providerName), "النظام", providerName.Trim())
            Dim opTitle As String = If(String.IsNullOrWhiteSpace(operationNameAr), "تنفيذ العملية", operationNameAr.Trim())

            If ex Is Nothing Then
                Return New IntegrationErrorInfo With {
                    .Category = IntegrationErrorCategory.ValidationOrBusinessRule,
                    .SourceBadgeAr = "⚠️ تنبيه النظام",
                    .TitleAr = $"تعذر {opTitle}",
                    .MessageAr = "حدث خطأ غير متوقع.",
                    .ProviderName = gw,
                    .EndpointPath = If(endpointPath, "")
                }
            End If

            ' 1. خطأ قاعدة بيانات فعلي (SqlException / Trigger / Stored Procedure)
            If ContainsSqlException(ex) OrElse LooksLikeDatabaseMessage(ex.Message) Then
                Return New IntegrationErrorInfo With {
                    .Category = IntegrationErrorCategory.DatabaseOrAccountingTrigger,
                    .SourceBadgeAr = "🗄️ خطأ قاعدة البيانات / القيد المحاسبي",
                    .TitleAr = $"توقف {opTitle} على مستوى قاعدة البيانات",
                    .MessageAr = DatabaseErrorHelper.FormatError(ex),
                    .ActionHintAr = "تحقق من شجرة الحسابات (11 و 65) وحالة الوردية المفتوحة وصحة بيانات القيد في SQL Server.",
                    .ProviderName = gw
                }
            End If

            ' 2. خطأ شبكة / مهلة / SSL مع نقطة الاتصال (Endpoint)
            If TypeOf ex Is HttpRequestException OrElse TypeOf ex Is TaskCanceledException OrElse TypeOf ex Is TimeoutException OrElse TypeOf ex Is WebException Then
                Dim isTimeout = TypeOf ex Is TaskCanceledException OrElse TypeOf ex Is TimeoutException OrElse ex.Message.ToLowerInvariant().Contains("timed out")
                Return New IntegrationErrorInfo With {
                    .Category = IntegrationErrorCategory.NetworkOrTimeout,
                    .SourceBadgeAr = $"📡 خطأ اتصال بنقطة نهاية ({gw})",
                    .TitleAr = If(isTimeout, $"انتهت مهلة استجابة Endpoint ({gw})", $"تعذر الوصول إلى خادم {gw}"),
                    .MessageAr = ex.Message,
                    .ActionHintAr = "تحقق من اتصال الإنترنت، وصحة عنوان Base URL، وتفعيل بروتوكول TLS 1.2.",
                    .ProviderName = gw,
                    .EndpointPath = If(endpointPath, "")
                }
            End If

            ' 3. استثناء عام مرتبط بـ Endpoint إن وجد المسار
            If Not String.IsNullOrWhiteSpace(endpointPath) Then
                Return New IntegrationErrorInfo With {
                    .Category = IntegrationErrorCategory.GatewayEndpointApi,
                    .SourceBadgeAr = $"🌐 خطأ Endpoint ({gw})",
                    .TitleAr = $"فشل {opTitle} عبر {gw}",
                    .MessageAr = DatabaseErrorHelper.FormatError(ex),
                    .ActionHintAr = "راجع مسار الـ Endpoint ومفاتيح الربط في شاشة إعدادات البوابات.",
                    .ProviderName = gw,
                    .EndpointPath = endpointPath
                }
            End If

            Return New IntegrationErrorInfo With {
                .Category = IntegrationErrorCategory.ValidationOrBusinessRule,
                .SourceBadgeAr = "⚠️ خطأ تحقق / تشغيل",
                .TitleAr = $"تعذر {opTitle}",
                .MessageAr = DatabaseErrorHelper.FormatError(ex),
                .ProviderName = gw
            }
        End Function

        Public Shared Function ClassifyGatewayResponse(
            providerName As String,
            statusCode As Integer,
            rawJson As String,
            Optional endpointPath As String = Nothing,
            Optional operationNameAr As String = Nothing,
            Optional fallbackDetail As String = Nothing
        ) As IntegrationErrorInfo

            Dim gw As String = If(String.IsNullOrWhiteSpace(providerName), "بوابة الدفع", providerName.Trim())
            Dim opTitle As String = If(String.IsNullOrWhiteSpace(operationNameAr), "الاتصال بالبوابة", operationNameAr.Trim())
            Dim detail As String = If(fallbackDetail, "").Trim()
            If String.IsNullOrWhiteSpace(detail) Then
                detail = ExtractJsonErrorDetails(rawJson)
            End If

            Dim hay As String = $"{detail} {rawJson}".ToLowerInvariant()
            Dim info As New IntegrationErrorInfo With {
                .HttpStatusCode = statusCode,
                .EndpointPath = If(endpointPath, ""),
                .ProviderName = gw
            }

            If statusCode = 401 OrElse hay.Contains("unauthorized") OrElse hay.Contains("invalid token") OrElse hay.Contains("invalid key") OrElse hay.Contains("authentication") Then
                info.Category = IntegrationErrorCategory.AuthorizationOrPermission
                info.SourceBadgeAr = $"🔐 خطأ مصادقة Endpoint ({gw})"
                info.TitleAr = $"رفض التوكن / المفتاح السري من {gw}"
                info.MessageAr = If(String.IsNullOrWhiteSpace(detail), $"فشل التحقق من مفتاح الربط السري عند {opTitle}.", detail)
                info.ActionHintAr = "تأكد من صحة Secret Key / Bearer Token وتطابق بيئة التشغيل (Sandbox أو Live) وعنوان Base URL."
                Return info
            End If

            If statusCode = 403 OrElse hay.Contains("permission") OrElse hay.Contains("not enabled") OrElse hay.Contains("not allowed") OrElse hay.Contains("forbidden") OrElse hay.Contains("privilege") Then
                info.Category = IntegrationErrorCategory.AuthorizationOrPermission
                info.SourceBadgeAr = $"⛔ صلاحية مرفوضة من Endpoint ({gw})"
                info.TitleAr = $"الخدمة غير مفعّلة في حساب التاجر ({gw})"
                info.MessageAr = If(String.IsNullOrWhiteSpace(detail), $"حساب التاجر لا يملك صلاحية تنفيذ {opTitle}.", detail)
                info.ActionHintAr = "راجع صلاحيات الحساب أو فعّل الميزة من لوحة تحكم البوابة لدى التاجر."
                Return info
            End If

            If hay.Contains("already refunded") OrElse hay.Contains("fully refunded") OrElse hay.Contains("already reversed") Then
                info.Category = IntegrationErrorCategory.ValidationOrBusinessRule
                info.SourceBadgeAr = $"🌐 رد البوابة ({gw})"
                info.TitleAr = "المبلغ مسترد مسبقاً"
                info.MessageAr = $"تم استرداد كامل مبلغ هذه العملية مسبقاً لدى بوابة {gw}."
                info.ActionHintAr = "قم بعمل تحديث لحالة الرابط لمزامنة الحالة الحالية."
                Return info
            End If

            If hay.Contains("exceed") OrElse hay.Contains("greater than") OrElse hay.Contains("remaining amount") OrElse hay.Contains("more than paid") OrElse hay.Contains("refundable amount") Then
                info.Category = IntegrationErrorCategory.ValidationOrBusinessRule
                info.SourceBadgeAr = $"🌐 تحقق البوابة ({gw})"
                info.TitleAr = "تجاوز المبلغ المتاح"
                info.MessageAr = $"المبلغ المطلوب يتجاوز الرصيد المتاح للاسترداد لدى بوابة {gw}."
                info.ActionHintAr = "تحقق من المبلغ المتبقي القابل للاسترداد قبل إعادة المحاولة."
                Return info
            End If

            If hay.Contains("insufficient") OrElse hay.Contains("enough balance") OrElse hay.Contains("wallet balance") Then
                info.Category = IntegrationErrorCategory.GatewayEndpointApi
                info.SourceBadgeAr = $"🌐 رصيد التاجر ({gw})"
                info.TitleAr = "رصيد التاجر غير كافٍ"
                info.MessageAr = $"الرصيد المتاح في محفظة التاجر لدى {gw} غير كافٍ لتغطية العملية."
                info.ActionHintAr = "قم بتغذية رصيد التاجر لدى البوابة ثم أعد المحاولة."
                Return info
            End If

            If hay.Contains("not captured") OrElse hay.Contains("not paid") OrElse hay.Contains("no paid transaction") OrElse hay.Contains("cannot be refunded") OrElse hay.Contains("unpaid") Then
                info.Category = IntegrationErrorCategory.ValidationOrBusinessRule
                info.SourceBadgeAr = $"🌐 حالة المعاملة ({gw})"
                info.TitleAr = "المعاملة غير محصلة"
                info.MessageAr = $"لا يمكن استرداد هذه العملية لدى {gw} لأنها لم تُحصّل بعد."
                info.ActionHintAr = "اضغط على فحص الحالة أولاً للتأكد من تحصيل المبلغ."
                Return info
            End If

            If statusCode = 404 OrElse hay.Contains("not found") OrElse hay.Contains("invalid charge") OrElse hay.Contains("invalid invoice") OrElse hay.Contains("invalid order") Then
                info.Category = IntegrationErrorCategory.GatewayEndpointApi
                info.SourceBadgeAr = $"🌐 Endpoint / سجل غير موجود ({gw})"
                info.TitleAr = $"لم يتم العثور على المرجع أو المسار لدى {gw}"
                info.MessageAr = If(String.IsNullOrWhiteSpace(detail), "مسار الـ Endpoint غير صحيح أو أن المعاملة غير موجودة في نفس البيئة.", detail)
                info.ActionHintAr = "تحقق من Base URL (Sandbox مقابل Live) ومن رقم المرجع الخارجي للمعاملة."
                Return info
            End If

            If statusCode = 429 OrElse hay.Contains("too many requests") OrElse hay.Contains("rate limit") Then
                info.Category = IntegrationErrorCategory.GatewayEndpointApi
                info.SourceBadgeAr = $"⏳ تجاوز حد الطلبات ({gw})"
                info.TitleAr = $"Rate Limit على Endpoint ({gw})"
                info.MessageAr = $"تم إرسال طلبات متكررة تجاوزت الحد المسموح به لدى {gw}."
                info.ActionHintAr = "انتظر دقيقة واحدة ثم أعد تنفيذ العملية."
                Return info
            End If

            If statusCode >= 500 Then
                info.Category = IntegrationErrorCategory.GatewayEndpointApi
                info.SourceBadgeAr = $"🛠️ عطل خادم البوابة ({gw})"
                info.TitleAr = $"خادم {gw} غير متاح مؤقتاً"
                info.MessageAr = If(String.IsNullOrWhiteSpace(detail), $"أرجع الخادم رمز الحالة {statusCode}.", detail)
                info.ActionHintAr = "المشكلة من طرف خادم البوابة؛ أعد المحاولة بعد قليل."
                Return info
            End If

            info.Category = IntegrationErrorCategory.GatewayEndpointApi
            info.SourceBadgeAr = $"🌐 خطأ Endpoint ({gw})"
            info.TitleAr = $"رفضت بوابة {gw} طلب {opTitle}"
            info.MessageAr = If(String.IsNullOrWhiteSpace(detail), $"أرجعت البوابة رمز الاستجابة HTTP {statusCode}.", detail)
            info.ActionHintAr = "راجع الحقول المرسلة (العملة، رقم الهاتف، Callback URL، المبلغ) ثم أعد المحاولة."
            Return info
        End Function

    End Class

End Namespace
