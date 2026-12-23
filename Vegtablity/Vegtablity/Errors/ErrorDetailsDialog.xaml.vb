Imports System
Imports System.Windows
Imports System.Windows.Media
Imports System.Windows.Threading

Namespace Errors

    Public Class ErrorDetailsDialog
        Private ReadOnly _payload As UnifiedErrorPayload

        Public Sub New(payload As UnifiedErrorPayload)
            InitializeComponent()
            _payload = If(payload, New UnifiedErrorPayload())
            BindPayload()
        End Sub

        Private Sub BindPayload()
            ApplySoftPalette()

            IconTextBlock.Text = _payload.IconText
            BadgeTextBlock.Text = _payload.FormattedBadge
            TitleTextBlock.Text = _payload.TitleAr
            FriendlyTextBlock.Text = _payload.FriendlyMessage

            If Not String.IsNullOrWhiteSpace(_payload.HintAr) Then
                HintBorder.Visibility = Visibility.Visible
                HintTextBlock.Text = "💡 " & _payload.HintAr
            End If

            TimeTextBlock.Text = "🕒 " & _payload.FormattedTimestamp

            If Not String.IsNullOrWhiteSpace(_payload.ErrorCode) Then
                CodeBorder.Visibility = Visibility.Visible
                CodeTextBlock.Text = "🏷️ " & _payload.ErrorCode
            End If

            If Not String.IsNullOrWhiteSpace(_payload.SourceName) Then
                SourceBorder.Visibility = Visibility.Visible
                SourceTextBlock.Text = "🔌 " & _payload.SourceName
            End If

            RawDetailsTextBox.Text = If(String.IsNullOrWhiteSpace(_payload.OriginalTechnicalMessage),
                                        _payload.FriendlyMessage,
                                        _payload.OriginalTechnicalMessage)

            Dim jsonSummary As String = ""
            Dim jsonTable = _payload.GetStructuredDataTable(jsonSummary)
            If jsonTable IsNot Nothing AndAlso jsonTable.Rows.Count > 0 Then
                StructuredTableBorder.Visibility = Visibility.Visible
                JsonTableHeaderText.Text = $"📊 عرض البيانات المنظمة ({jsonTable.Rows.Count} صف)"
                JsonTableDataGrid.ItemsSource = jsonTable.DefaultView
            Else
                StructuredTableBorder.Visibility = Visibility.Collapsed
            End If
        End Sub

        Private Sub ApplySoftPalette()
            Dim bgHex As String = "#FEF2F2"
            Dim borderHex As String = "#FECACA"
            Dim iconBgHex As String = "#FEE2E2"
            Dim badgeFgHex As String = "#B91C1C"
            Dim titleFgHex As String = "#7F1D1D"

            Select Case _payload.Severity
                Case SnapMessageSeverity.Success
                    bgHex = "#ECFDF5" : borderHex = "#A7F3D0" : iconBgHex = "#D1FAE5" : badgeFgHex = "#047857" : titleFgHex = "#064E3B"
                Case SnapMessageSeverity.Warning
                    bgHex = "#FFFBEB" : borderHex = "#FDE68A" : iconBgHex = "#FEF3C7" : badgeFgHex = "#B45309" : titleFgHex = "#78350F"
                Case SnapMessageSeverity.Info
                    bgHex = "#EFF6FF" : borderHex = "#BFDBFE" : iconBgHex = "#DBEAFE" : badgeFgHex = "#1D4ED8" : titleFgHex = "#1E3A8A"
                Case Else
                    Select Case _payload.Category
                        Case UnifiedErrorCategory.DatabaseSql
                            bgHex = "#FFF7ED" : borderHex = "#FED7AA" : iconBgHex = "#FFEDD5" : badgeFgHex = "#C2410C" : titleFgHex = "#7C2D12"
                        Case UnifiedErrorCategory.NetworkTimeout
                            bgHex = "#EFF6FF" : borderHex = "#BFDBFE" : iconBgHex = "#DBEAFE" : badgeFgHex = "#1D4ED8" : titleFgHex = "#1E3A8A"
                        Case UnifiedErrorCategory.AuthorizationPermission
                            bgHex = "#FAF5FF" : borderHex = "#E9D5FF" : iconBgHex = "#F3E8FF" : badgeFgHex = "#7E22CE" : titleFgHex = "#581C87"
                        Case UnifiedErrorCategory.BusinessValidation
                            bgHex = "#FFFBEB" : borderHex = "#FDE68A" : iconBgHex = "#FEF3C7" : badgeFgHex = "#B45309" : titleFgHex = "#78350F"
                        Case UnifiedErrorCategory.SchemaOrConfig
                            bgHex = "#FDF2F8" : borderHex = "#FBCFE8" : iconBgHex = "#FCE7F3" : badgeFgHex = "#BE185D" : titleFgHex = "#831843"
                        Case UnifiedErrorCategory.DeviceOrIO
                            bgHex = "#F8FAFC" : borderHex = "#CBD5E1" : iconBgHex = "#E2E8F0" : badgeFgHex = "#475569" : titleFgHex = "#1E293B"
                        Case Else
                            bgHex = "#FEF2F2" : borderHex = "#FECACA" : iconBgHex = "#FEE2E2" : badgeFgHex = "#B91C1C" : titleFgHex = "#7F1D1D"
                    End Select
            End Select

            Try
                Dim bc As New BrushConverter()
                HeaderBanner.Background = DirectCast(bc.ConvertFromString(bgHex), Brush)
                HeaderBanner.BorderBrush = DirectCast(bc.ConvertFromString(borderHex), Brush)
                IconBadgeBorder.Background = DirectCast(bc.ConvertFromString(iconBgHex), Brush)
                BadgeTextBlock.Foreground = DirectCast(bc.ConvertFromString(badgeFgHex), Brush)
                TitleTextBlock.Foreground = DirectCast(bc.ConvertFromString(titleFgHex), Brush)
                BtnHeaderClose.Foreground = DirectCast(bc.ConvertFromString(badgeFgHex), Brush)
            Catch
            End Try
        End Sub

        Private Sub BtnCopyFull_Click(sender As Object, e As RoutedEventArgs)
            If UnifiedErrorTranslator.SafeCopyToClipboard(_payload.BuildClipboardReport()) Then
                BtnCopyFull.Content = SystemMessages.Common.BtnCopied
                Dim t As New DispatcherTimer() With {.Interval = TimeSpan.FromSeconds(2)}
                AddHandler t.Tick, Sub(s, args)
                                       t.Stop()
                                       BtnCopyFull.Content = "📋 نسخ الرسالة كاملة"
                                   End Sub
                t.Start()
            End If
        End Sub

        Private Sub BtnClose_Click(sender As Object, e As RoutedEventArgs)
            Me.Close()
        End Sub
    End Class

End Namespace
