Imports System
Imports System.Data
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports System.Windows.Threading

Namespace Errors

    Public Class SnapToastCardControl
        Private ReadOnly _payload As UnifiedErrorPayload
        Private ReadOnly _durationSeconds As Double
        Private ReadOnly _onDismissed As Action(Of SnapToastCardControl)
        Private _timer As DispatcherTimer
        Private _isClosing As Boolean = False

        Public Sub New(payload As UnifiedErrorPayload, onDismissed As Action(Of SnapToastCardControl))
            InitializeComponent()
            _payload = payload
            _onDismissed = onDismissed
            If payload.CustomDurationSeconds.HasValue AndAlso payload.CustomDurationSeconds.Value > 0 Then
                _durationSeconds = payload.CustomDurationSeconds.Value
            Else
                _durationSeconds = If(payload.Severity = SnapMessageSeverity.[Error], 8.0,
                                      If(payload.Severity = SnapMessageSeverity.Warning, 2.75, 1.9))
            End If
            BindPayload()
            AddHandler Me.Loaded, AddressOf Card_Loaded
        End Sub

        Private Shared Function CreateFrozenBrush(hex As String) As Brush
            Dim obj = ColorConverter.ConvertFromString(hex)
            If obj Is Nothing Then Return Nothing
            Dim brush As New SolidColorBrush(DirectCast(obj, Color))
            If brush.CanFreeze Then brush.Freeze()
            Return brush
        End Function

        Private Sub BindPayload()
            If _payload Is Nothing Then Return

            Try
                Dim bg = CreateFrozenBrush(_payload.BackgroundHex)
                Dim accent = CreateFrozenBrush(_payload.AccentHex)
                If bg IsNot Nothing Then CardBorder.Background = bg
                If accent IsNot Nothing Then
                    CardBorder.BorderBrush = accent
                    AccentStrip.Background = accent
                    ProgressBarFill.Background = accent
                End If
            Catch
            End Try

            IconTextBlock.Text = _payload.IconText
            BadgeTextBlock.Text = _payload.FormattedBadge
            TimeTextBlock.Text = _payload.OccurredAt.ToString("HH:mm:ss")
            MessageTextBlock.Text = _payload.FriendlyMessage

            If (_payload.IsError OrElse _payload.Severity = SnapMessageSeverity.Warning) AndAlso
               Not String.IsNullOrWhiteSpace(_payload.HintAr) Then
                HintTextBlock.Text = "💡 " & _payload.HintAr
                HintTextBlock.Visibility = Visibility.Visible
            End If

            Dim jsonSummary As String = ""
            Dim jsonTable = _payload.GetStructuredDataTable(jsonSummary)
            If jsonTable IsNot Nothing AndAlso jsonTable.Rows.Count > 0 Then
                Me.Width = 468
                JsonPreviewBorder.Visibility = Visibility.Visible
                Dim previewTable As DataTable = jsonTable.Clone()
                Dim limit As Integer = Math.Min(4, jsonTable.Rows.Count)
                For idx As Integer = 0 To limit - 1
                    previewTable.ImportRow(jsonTable.Rows(idx))
                Next
                ToastJsonDataGrid.ItemsSource = previewTable.DefaultView
                BtnShowDetails.Content = If(jsonTable.Rows.Count > 4, $"📊 عرض الجدول كاملاً ({jsonTable.Rows.Count})", "📊 عرض الجدول والتفاصيل")
            Else
                JsonPreviewBorder.Visibility = Visibility.Collapsed
                BtnShowDetails.Content = "🔍 عرض التفاصيل"
            End If

            ActionsPanel.Visibility = If(_payload.ShowActionButtons, Visibility.Visible, Visibility.Collapsed)
        End Sub

        Private Sub Card_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler Me.Loaded, AddressOf Card_Loaded
            PlayEntranceAnimation()
            StartCountdown(_durationSeconds)
        End Sub

        Private Sub PlayEntranceAnimation()
            Dim dur As New Duration(TimeSpan.FromMilliseconds(140))
            Dim ease As New CubicEase() With {.EasingMode = EasingMode.EaseOut}
            If ease.CanFreeze Then ease.Freeze()

            Dim fadeIn As New DoubleAnimation(0, 1, dur) With {.EasingFunction = ease}
            Dim slideIn As New DoubleAnimation(14, 0, dur) With {.EasingFunction = ease}
            Timeline.SetDesiredFrameRate(fadeIn, 30)
            Timeline.SetDesiredFrameRate(slideIn, 30)

            CardBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn)
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, slideIn)
        End Sub

        Private Sub StartCountdown(seconds As Double)
            If _isClosing Then Return

            If _timer Is Nothing Then
                _timer = New DispatcherTimer()
                AddHandler _timer.Tick, Sub(s, ev)
                                            _timer.Stop()
                                            Dismiss()
                                        End Sub
            End If

            _timer.Stop()
            _timer.Interval = TimeSpan.FromSeconds(seconds)
            _timer.Start()
        End Sub

        Public Sub ForceClose()
            If _isClosing Then
                If _timer IsNot Nothing Then _timer.Stop()
                CardBorder.BeginAnimation(UIElement.OpacityProperty, Nothing)
                CardTranslate.BeginAnimation(TranslateTransform.YProperty, Nothing)
                Return
            End If

            _isClosing = True
            If _timer IsNot Nothing Then _timer.Stop()
            CardBorder.BeginAnimation(UIElement.OpacityProperty, Nothing)
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, Nothing)
        End Sub

        Public Sub Dismiss()
            If _isClosing Then Return
            _isClosing = True
            If _timer IsNot Nothing Then _timer.Stop()

            Dim dur As New Duration(TimeSpan.FromMilliseconds(120))
            Dim ease As New CubicEase() With {.EasingMode = EasingMode.EaseIn}
            If ease.CanFreeze Then ease.Freeze()

            Dim fadeOut As New DoubleAnimation(0, dur) With {.EasingFunction = ease}
            Dim slideOut As New DoubleAnimation(0, 10, dur) With {.EasingFunction = ease}
            Timeline.SetDesiredFrameRate(fadeOut, 30)
            Timeline.SetDesiredFrameRate(slideOut, 30)

            AddHandler fadeOut.Completed, Sub(s, ev)
                                              If _onDismissed IsNot Nothing Then
                                                  _onDismissed(Me)
                                              End If
                                          End Sub

            CardBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut)
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, slideOut)
        End Sub

        Private Sub BtnShowDetails_Click(sender As Object, e As RoutedEventArgs)
            If _timer IsNot Nothing Then _timer.Stop()
            If _payload Is Nothing Then Return
            Dismiss()

            Dim ownerWin = Window.GetWindow(Me)
            Dim dlg As New ErrorDetailsDialog(_payload)
            If ownerWin IsNot Nothing AndAlso ownerWin IsNot dlg Then
                dlg.Owner = ownerWin
            End If

            SnapMessageService.NotifyModalDim(True)
            Try
                dlg.ShowDialog()
            Finally
                SnapMessageService.NotifyModalDim(False)
            End Try
        End Sub

        Private Sub BtnCopyMessage_Click(sender As Object, e As RoutedEventArgs)
            If _payload Is Nothing Then Return
            If UnifiedErrorTranslator.SafeCopyToClipboard(_payload.BuildClipboardReport()) Then
                BtnCopyMessage.Content = "✓ تم النسخ"
                StartCountdown(1.5)
            End If
        End Sub

        Private Sub BtnClose_Click(sender As Object, e As RoutedEventArgs)
            Dismiss()
        End Sub

        Private Sub CardBorder_MouseEnter(sender As Object, e As MouseEventArgs)
            If _isClosing Then Return
            If _timer IsNot Nothing Then _timer.Stop()
        End Sub

        Private Sub CardBorder_MouseLeave(sender As Object, e As MouseEventArgs)
            If _isClosing Then Return
            StartCountdown(_durationSeconds)
        End Sub
    End Class

End Namespace
