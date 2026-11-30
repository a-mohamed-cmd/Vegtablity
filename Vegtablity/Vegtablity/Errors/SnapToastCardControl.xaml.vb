Imports System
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
            _durationSeconds = If(payload.Severity = SnapMessageSeverity.[Error], 8.0,
                                  If(payload.Severity = SnapMessageSeverity.Warning, 2.75, 1.9))
            BindPayload()
            AddHandler Me.Loaded, AddressOf Card_Loaded
        End Sub

        Private Sub BindPayload()
            If _payload Is Nothing Then Return

            Try
                Dim bc As New BrushConverter()
                CardBorder.Background = DirectCast(bc.ConvertFromString(_payload.BackgroundHex), Brush)
                CardBorder.BorderBrush = DirectCast(bc.ConvertFromString(_payload.AccentHex), Brush)
                AccentStrip.Background = DirectCast(bc.ConvertFromString(_payload.AccentHex), Brush)
                ProgressBarFill.Background = DirectCast(bc.ConvertFromString(_payload.AccentHex), Brush)
            Catch
            End Try

            IconTextBlock.Text = _payload.IconText
            BadgeTextBlock.Text = _payload.FormattedBadge
            TimeTextBlock.Text = _payload.OccurredAt.ToString("HH:mm:ss")
            MessageTextBlock.Text = _payload.FriendlyMessage

            If _payload.IsError AndAlso Not String.IsNullOrWhiteSpace(_payload.HintAr) Then
                HintTextBlock.Text = "💡 " & _payload.HintAr
                HintTextBlock.Visibility = Visibility.Visible
            End If

            ActionsPanel.Visibility = If(_payload.ShowActionButtons, Visibility.Visible, Visibility.Collapsed)
        End Sub

        Private Sub Card_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler Me.Loaded, AddressOf Card_Loaded
            PlayEntranceAnimation()
            StartCountdown(_durationSeconds)
        End Sub

        Private Sub PlayEntranceAnimation()
            Dim dur As New Duration(TimeSpan.FromMilliseconds(260))
            Dim ease As New CubicEase() With {.EasingMode = EasingMode.EaseOut}

            CardBorder.BeginAnimation(UIElement.OpacityProperty, New DoubleAnimation(0, 1, dur) With {.EasingFunction = ease})
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, New DoubleAnimation(44, 0, dur) With {.EasingFunction = ease})
            CardScale.BeginAnimation(ScaleTransform.ScaleXProperty, New DoubleAnimation(0.94, 1.0, dur) With {.EasingFunction = ease})
            CardScale.BeginAnimation(ScaleTransform.ScaleYProperty, New DoubleAnimation(0.94, 1.0, dur) With {.EasingFunction = ease})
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

            ProgressScale.BeginAnimation(ScaleTransform.ScaleXProperty,
                                         New DoubleAnimation(1.0, 0.0, New Duration(TimeSpan.FromSeconds(seconds))))
        End Sub

        Public Sub Dismiss()
            If _isClosing Then Return
            _isClosing = True
            If _timer IsNot Nothing Then _timer.Stop()

            Dim dur As New Duration(TimeSpan.FromMilliseconds(200))
            Dim ease As New CubicEase() With {.EasingMode = EasingMode.EaseIn}

            Dim fadeOut As New DoubleAnimation(0, dur) With {.EasingFunction = ease}
            AddHandler fadeOut.Completed, Sub(s, ev)
                                              If _onDismissed IsNot Nothing Then
                                                  _onDismissed(Me)
                                              End If
                                          End Sub

            CardBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut)
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, New DoubleAnimation(0, 22, dur) With {.EasingFunction = ease})
            CardScale.BeginAnimation(ScaleTransform.ScaleYProperty, New DoubleAnimation(1.0, 0.92, dur) With {.EasingFunction = ease})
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
            ProgressScale.BeginAnimation(ScaleTransform.ScaleXProperty, Nothing)
            ProgressScale.ScaleX = 1.0
        End Sub

        Private Sub CardBorder_MouseLeave(sender As Object, e As MouseEventArgs)
            If _isClosing Then Return
            StartCountdown(_durationSeconds)
        End Sub
    End Class

End Namespace
