Imports System
Imports System.Text

Namespace Errors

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
                       Not String.IsNullOrWhiteSpace(HintAr)
            End Get
        End Property

        Public ReadOnly Property ShowActionButtons As Boolean
            Get
                Return IsError OrElse HasTechnicalDetails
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
