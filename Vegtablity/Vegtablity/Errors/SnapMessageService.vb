Imports System
Imports System.Data
Imports System.Linq
Imports System.Windows

Namespace Errors

    ''' <summary>
    ''' خدمة SnapMessage المركزية المنفصلة على مستوى WPF: تدير عرض الإشعارات العائمة ونافذة التفاصيل والنسخ
    ''' </summary>
    Public NotInheritable Class SnapMessageService
        Private Sub New()
        End Sub

        Public Shared Event SnapRequested As Action(Of UnifiedErrorPayload)
        Public Shared Event ModalDimRequested As Action(Of Boolean)

        Public Shared Sub NotifyModalDim(isActive As Boolean)
            RaiseEvent ModalDimRequested(isActive)
        End Sub

        ''' <summary>
        ''' عرض رسالة تأكيد تفاعلية تعطل الشاشة وتبقى ظاهرة حتى يجيب المستخدم
        ''' </summary>
        Public Shared Function Confirm(message As String,
                                       Optional titleAr As String = "تأكيد العملية",
                                       Optional intent As SnapConfirmIntent = SnapConfirmIntent.WarningAction,
                                       Optional confirmText As String = "نعم، تأكيد",
                                       Optional cancelText As String = "إلغاء") As Boolean
            If String.IsNullOrWhiteSpace(message) Then Return False

            Dim app = Application.Current
            If app IsNot Nothing AndAlso app.Dispatcher IsNot Nothing AndAlso Not app.Dispatcher.CheckAccess() Then
                Return app.Dispatcher.Invoke(Function() ConfirmInternal(message, titleAr, intent, confirmText, cancelText))
            End If

            Return ConfirmInternal(message, titleAr, intent, confirmText, cancelText)
        End Function

        Private Shared Function ConfirmInternal(message As String,
                                                titleAr As String,
                                                intent As SnapConfirmIntent,
                                                confirmText As String,
                                                cancelText As String) As Boolean
            NotifyModalDim(True)
            Try
                Dim dlg As New SnapConfirmDialog(message, titleAr, intent, confirmText, cancelText)
                Dim app = Application.Current
                If app IsNot Nothing Then
                    Dim activeWin = app.Windows.OfType(Of Window)().FirstOrDefault(Function(w) w.IsActive AndAlso w.IsVisible AndAlso w IsNot dlg)
                    Dim owner = If(activeWin, app.MainWindow)
                    If owner IsNot Nothing AndAlso owner.IsVisible AndAlso owner IsNot dlg Then
                        dlg.Owner = owner
                    End If
                End If
                Dim res = dlg.ShowDialog()
                Return res.HasValue AndAlso res.Value
            Finally
                NotifyModalDim(False)
            End Try
        End Function

        ''' <summary>
        ''' عرض رسالة اختيار ثلاثية (خيار أول = True، خيار ثانٍ = False، إلغاء = Nothing)
        ''' </summary>
        Public Shared Function AskChoice(message As String,
                                         Optional titleAr As String = "اختيار الإجراء",
                                         Optional intent As SnapConfirmIntent = SnapConfirmIntent.Question,
                                         Optional primaryChoiceText As String = "نعم",
                                         Optional secondaryChoiceText As String = "لا",
                                         Optional cancelText As String = "إلغاء") As Boolean?
            If String.IsNullOrWhiteSpace(message) Then Return Nothing

            Dim app = Application.Current
            If app IsNot Nothing AndAlso app.Dispatcher IsNot Nothing AndAlso Not app.Dispatcher.CheckAccess() Then
                Return app.Dispatcher.Invoke(Function() AskChoiceInternal(message, titleAr, intent, primaryChoiceText, secondaryChoiceText, cancelText))
            End If

            Return AskChoiceInternal(message, titleAr, intent, primaryChoiceText, secondaryChoiceText, cancelText)
        End Function

        Private Shared Function AskChoiceInternal(message As String,
                                                  titleAr As String,
                                                  intent As SnapConfirmIntent,
                                                  primaryChoiceText As String,
                                                  secondaryChoiceText As String,
                                                  cancelText As String) As Boolean?
            NotifyModalDim(True)
            Try
                Dim dlg As New SnapConfirmDialog(message, titleAr, intent, primaryChoiceText, cancelText, secondaryChoiceText)
                Dim app = Application.Current
                If app IsNot Nothing Then
                    Dim activeWin = app.Windows.OfType(Of Window)().FirstOrDefault(Function(w) w.IsActive AndAlso w.IsVisible AndAlso w IsNot dlg)
                    Dim owner = If(activeWin, app.MainWindow)
                    If owner IsNot Nothing AndAlso owner.IsVisible AndAlso owner IsNot dlg Then
                        dlg.Owner = owner
                    End If
                End If
                Dim res = dlg.ShowDialog()
                If res.HasValue AndAlso res.Value Then
                    Return dlg.ChoiceResult
                End If
                Return Nothing
            Finally
                NotifyModalDim(False)
            End Try
        End Function

        Public Shared ReadOnly Property HasActiveHost As Boolean
            Get
                Return SnapRequestedEvent IsNot Nothing AndAlso SnapRequestedEvent.GetInvocationList().Length > 0
            End Get
        End Property

        Public Shared Sub ShowPayload(payload As UnifiedErrorPayload)
            If payload Is Nothing OrElse String.IsNullOrWhiteSpace(payload.FriendlyMessage) Then Return

            Dim app = Application.Current
            If app IsNot Nothing AndAlso app.Dispatcher IsNot Nothing Then
                app.Dispatcher.BeginInvoke(New Action(Sub()
                    DispatchPayload(payload)
                End Sub))
            Else
                DispatchPayload(payload)
            End If
        End Sub

        Public Shared Sub ShowError(ex As Exception,
                                    Optional prefix As String = Nothing,
                                    Optional sourceName As String = Nothing)
            Dim payload = UnifiedErrorTranslator.Translate(ex, prefix, sourceName)
            ShowPayload(payload)
        End Sub

        Public Shared Sub ShowErrorMessage(message As String,
                                           Optional originalMessage As String = Nothing,
                                           Optional category As UnifiedErrorCategory = UnifiedErrorCategory.BusinessValidation,
                                           Optional errorCode As String = "",
                                           Optional sourceName As String = "")
            If String.IsNullOrWhiteSpace(message) Then Return

            Dim badgeAr As String = ""
            Dim titleAr As String = ""
            Dim hintAr As String = ""
            UnifiedErrorTranslator.GetCategoryDefaults(category, badgeAr, titleAr, hintAr)

            Dim payload As New UnifiedErrorPayload() With {
                .Severity = SnapMessageSeverity.[Error],
                .Category = category,
                .CategoryBadgeAr = badgeAr,
                .TitleAr = titleAr,
                .FriendlyMessage = message.Trim(),
                .OriginalTechnicalMessage = If(String.IsNullOrWhiteSpace(originalMessage), message.Trim(), originalMessage.Trim()),
                .HintAr = hintAr,
                .ErrorCode = If(errorCode, ""),
                .SourceName = If(sourceName, "")
            }
            ShowPayload(payload)
        End Sub

        Public Shared Sub ShowIntegrationError(info As Helpers.IntegrationErrorInfo,
                                               Optional rawException As Exception = Nothing)
            ShowPayload(UnifiedErrorTranslator.TranslateIntegration(info, rawException))
        End Sub

        Public Shared Sub ShowSuccess(message As String, Optional titleAr As String = "تم بنجاح")
            If String.IsNullOrWhiteSpace(message) Then Return
            ShowPayload(UnifiedErrorPayload.CreateSuccess(message.Trim(), titleAr))
        End Sub

        Public Shared Sub ShowWarning(message As String,
                                      Optional titleAr As String = "تنبيه",
                                      Optional details As String = "",
                                      Optional durationSeconds As Double? = Nothing,
                                      Optional hintAr As String = "")
            If String.IsNullOrWhiteSpace(message) Then Return
            Dim payload = UnifiedErrorPayload.CreateWarning(message.Trim(), titleAr, details)
            payload.CustomDurationSeconds = durationSeconds
            payload.HintAr = If(hintAr, "")
            ShowPayload(payload)
        End Sub

        Public Shared Sub ShowInfo(message As String, Optional titleAr As String = "معلومة")
            If String.IsNullOrWhiteSpace(message) Then Return
            ShowPayload(UnifiedErrorPayload.CreateInfo(message.Trim(), titleAr))
        End Sub

        ''' <summary>
        ''' عرض نص أو بيانات JSON بشكل موحد (تُحوَّل بيانات JSON تلقائياً إلى جدول مقروء)
        ''' </summary>
        Public Shared Sub ShowJsonData(jsonOrText As String,
                                       Optional titleAr As String = "تفاصيل البيانات",
                                       Optional severity As SnapMessageSeverity = SnapMessageSeverity.Info,
                                       Optional friendlySummary As String = Nothing)
            If String.IsNullOrWhiteSpace(jsonOrText) Then Return
            Dim payload As New UnifiedErrorPayload() With {
                .Severity = severity,
                .Category = UnifiedErrorCategory.BusinessValidation,
                .CategoryBadgeAr = If(severity = SnapMessageSeverity.Success, "تم بنجاح",
                                   If(severity = SnapMessageSeverity.Warning, "تنبيه",
                                   If(severity = SnapMessageSeverity.[Error], "خطأ", "بيانات"))),
                .TitleAr = titleAr,
                .FriendlyMessage = If(String.IsNullOrWhiteSpace(friendlySummary), jsonOrText.Trim(), friendlySummary.Trim()),
                .OriginalTechnicalMessage = jsonOrText.Trim(),
                .StructuredJson = jsonOrText.Trim(),
                .CustomDurationSeconds = 7.0
            }
            ShowPayload(payload)
        End Sub

        ''' <summary>
        ''' توجيه رسائل النجاح والتحذير والخطأ النصية القديمة من صفحات النظام إلى SnapMessage الموحد مع تصنيفها تلقائياً
        ''' </summary>
        Public Shared Sub ShowFromLegacyMessage(message As String,
                                                Optional forceError As Boolean? = Nothing,
                                                Optional sourceName As String = Nothing)
            If String.IsNullOrWhiteSpace(message) Then Return

            Dim trimmed = message.Trim()
            Dim lower = trimmed.ToLowerInvariant()

            Dim isError As Boolean = False
            If forceError.HasValue Then
                isError = forceError.Value
            ElseIf trimmed.Contains("⛔") OrElse trimmed.Contains("❌") OrElse
                   trimmed.StartsWith("خطأ", StringComparison.OrdinalIgnoreCase) OrElse
                   trimmed.Contains("خطأ:") OrElse trimmed.Contains("حدث خطأ") OrElse
                   trimmed.Contains("فشل ") OrElse trimmed.Contains("فشل:") OrElse
                   trimmed.Contains("تعذر ") OrElse trimmed.Contains("لا يمكن ") OrElse
                   lower.Contains("exception") OrElse lower.Contains("sql ") OrElse
                   lower.Contains("http ") OrElse lower.Contains("timed out") OrElse
                   lower.Contains("timeout") OrElse lower.Contains("network") Then
                isError = True
            End If

            If isError Then
                Dim friendly As String = CleanLegacyPrefix(trimmed)
                Dim category As UnifiedErrorCategory = UnifiedErrorCategory.BusinessValidation

                If lower.Contains("sql") OrElse lower.Contains("stored procedure") OrElse lower.Contains("foreign key") OrElse lower.Contains("constraint") Then
                    category = UnifiedErrorCategory.DatabaseSql
                ElseIf lower.Contains("timeout") OrElse lower.Contains("timed out") OrElse lower.Contains("network") OrElse lower.Contains("اتصال") OrElse lower.Contains("الإنترنت") Then
                    category = UnifiedErrorCategory.NetworkTimeout
                ElseIf lower.Contains("http") OrElse lower.Contains("api") OrElse lower.Contains("webhook") OrElse lower.Contains("بوابة") Then
                    category = UnifiedErrorCategory.ApiEndpoint
                ElseIf trimmed.Contains("صلاحية") OrElse trimmed.Contains("صلاحيات") OrElse lower.Contains("unauthorized") OrElse lower.Contains("401") OrElse lower.Contains("403") Then
                    category = UnifiedErrorCategory.AuthorizationPermission
                ElseIf trimmed.Contains("طابعة") OrElse trimmed.Contains("طباعة") OrElse trimmed.Contains("ملف") OrElse lower.Contains("excel") OrElse lower.Contains("pdf") Then
                    category = UnifiedErrorCategory.DeviceOrIO
                End If

                ShowErrorMessage(friendly, trimmed, category, "", If(sourceName, ""))
                Return
            End If

            If trimmed.Contains("⚠️") OrElse
               trimmed.StartsWith("تنبيه", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.StartsWith("تحذير", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.Contains("يرجى") OrElse trimmed.Contains("الرجاء") OrElse
               trimmed.Contains("يجب ") OrElse trimmed.Contains("عفواً") OrElse
               trimmed.Contains("غير صالح") OrElse trimmed.Contains("غير متوازن") OrElse
               trimmed.Contains("فارغ") OrElse trimmed.Contains("مطلوب") OrElse
               trimmed.Contains("غير متاح") OrElse trimmed.Contains("غير موجود") Then
                Dim detailText = If(String.IsNullOrWhiteSpace(sourceName), "", $"المصدر: {sourceName}")
                ShowWarning(CleanLegacyPrefix(trimmed), "تنبيه", detailText)
                Return
            End If

            If trimmed.Contains("✅") OrElse trimmed.Contains("💾") OrElse trimmed.Contains("⚡") OrElse
               trimmed.Contains("تم ") OrElse trimmed.Contains("بنجاح") OrElse
               trimmed.Contains("حفظ ") OrElse trimmed.Contains("ترحيل ") OrElse trimmed.Contains("اعتماد ") Then
                ShowSuccess(CleanLegacyPrefix(trimmed))
                Return
            End If

            ShowInfo(CleanLegacyPrefix(trimmed))
        End Sub

        Private Shared Function CleanLegacyPrefix(text As String) As String
            If String.IsNullOrWhiteSpace(text) Then Return ""
            Dim icons = New String() {"✅", "💾", "⚡", "⚠️", "❌", "⛔", "ℹ️", "➕", "🗑️", "🖨️", "📄", "🏖️", "🏢", "⚪"}
            Dim result = text.Trim()
            For Each ic In icons
                If result.StartsWith(ic, StringComparison.Ordinal) Then
                    result = result.Substring(ic.Length).Trim()
                End If
            Next
            Return If(String.IsNullOrWhiteSpace(result), text.Trim(), result)
        End Function

        Private Shared Sub NormalizePayloadJson(payload As UnifiedErrorPayload)
            If payload Is Nothing Then Return
            Dim extractedSummary As String = ""
            Dim extractedJson As String = ""
            Dim dt As DataTable = Nothing

            If SnapJsonTableHelper.TryExtractTable(payload.FriendlyMessage, extractedSummary, extractedJson, dt) Then
                payload.StructuredJson = extractedJson
                If String.IsNullOrWhiteSpace(payload.OriginalTechnicalMessage) Then
                    payload.OriginalTechnicalMessage = payload.FriendlyMessage
                End If
                payload.FriendlyMessage = extractedSummary
                If Not payload.CustomDurationSeconds.HasValue OrElse payload.CustomDurationSeconds.Value < 6.0 Then
                    payload.CustomDurationSeconds = 7.0
                End If
            ElseIf String.IsNullOrWhiteSpace(payload.StructuredJson) AndAlso
                   SnapJsonTableHelper.TryExtractTable(payload.OriginalTechnicalMessage, extractedSummary, extractedJson, dt) Then
                payload.StructuredJson = extractedJson
                If Not payload.CustomDurationSeconds.HasValue OrElse payload.CustomDurationSeconds.Value < 6.0 Then
                    payload.CustomDurationSeconds = 7.0
                End If
            End If
        End Sub

        Private Shared Sub DispatchPayload(payload As UnifiedErrorPayload)
            NormalizePayloadJson(payload)
            If HasActiveHost Then
                RaiseEvent SnapRequested(payload)
                Return
            End If

            ' Fallback خارج DashboardWindow (مثل LoginWindow / LicenseWindow): عرض نافذة التفاصيل مباشرة للرسائل والأخطاء والبيانات الجدولية
            Try
                Dim dlg As New ErrorDetailsDialog(payload)
                If Application.Current IsNot Nothing AndAlso Application.Current.MainWindow IsNot Nothing AndAlso
                   Application.Current.MainWindow.IsVisible AndAlso Application.Current.MainWindow IsNot dlg Then
                    dlg.Owner = Application.Current.MainWindow
                End If
                dlg.ShowDialog()
                Return
            Catch
            End Try

            Dim img = If(payload.Severity = SnapMessageSeverity.[Error], MessageBoxImage.[Error],
                         If(payload.Severity = SnapMessageSeverity.Warning, MessageBoxImage.Warning, MessageBoxImage.Information))
            MessageBox.Show(payload.FriendlyMessage, payload.TitleAr, MessageBoxButton.OK, img)
        End Sub

        ''' <summary>
        ''' إرسال إشعار من تحديثات StatusMessage في شاشات المخزون والحسابات والإعدادات والشركاء مع تجاهل حالات الانتظار الأولية
        ''' </summary>
        Public Shared Sub ShowFromStatusMessage(statusText As String, Optional sourceName As String = Nothing)
            If String.IsNullOrWhiteSpace(statusText) Then Return
            Dim trimmed = statusText.Trim()
            If trimmed.StartsWith("جاهز", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.StartsWith("ℹ️", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.StartsWith("في انتظار", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.StartsWith("تم البدء", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.StartsWith("حساب الإقفال:", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.StartsWith("خطأ", StringComparison.OrdinalIgnoreCase) OrElse
               trimmed.StartsWith("❌ خطأ", StringComparison.OrdinalIgnoreCase) Then
                Return
            End If
            ShowFromLegacyMessage(trimmed, Nothing, sourceName)
        End Sub
    End Class

End Namespace
