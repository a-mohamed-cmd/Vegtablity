Imports System
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Media.Animation

Namespace Errors

    Public Class SnapMessageHostControl
        Private _dimDepth As Integer = 0

        Public Sub New()
            InitializeComponent()
            AddHandler Me.Loaded, AddressOf Host_Loaded
            AddHandler Me.Unloaded, AddressOf Host_Unloaded
        End Sub

        Private Sub Host_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler SnapMessageService.ModalDimRequested, AddressOf OnModalDimRequested
            AddHandler SnapMessageService.ModalDimRequested, AddressOf OnModalDimRequested
        End Sub

        Private Sub Host_Unloaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler SnapMessageService.ModalDimRequested, AddressOf OnModalDimRequested
        End Sub

        Public Sub ShowPayload(payload As UnifiedErrorPayload)
            If payload Is Nothing OrElse String.IsNullOrWhiteSpace(payload.FriendlyMessage) Then Return

            Dispatcher.BeginInvoke(New Action(Sub()
                ' إزالة أي بطاقة سابقة فوراً حتى تحل الجديدة محلها بدلاً من تكديس البطاقات وصعودها للأعلى
                For Each existing In ToastStackPanel.Children.OfType(Of SnapToastCardControl)().ToList()
                    existing.ForceClose()
                Next
                ToastStackPanel.Children.Clear()

                Dim card As SnapToastCardControl = Nothing
                card = New SnapToastCardControl(payload, Sub(dismissedCard)
                                                             Dispatcher.BeginInvoke(New Action(Sub()
                                                                 If ToastStackPanel.Children.Contains(dismissedCard) Then
                                                                     ToastStackPanel.Children.Remove(dismissedCard)
                                                                 End If
                                                                 If ToastStackPanel.Children.Count = 0 Then
                                                                     ToastStackPanel.Visibility = Visibility.Collapsed
                                                                 End If
                                                             End Sub))
                                                         End Sub)

                ToastStackPanel.Visibility = Visibility.Visible
                ToastStackPanel.Children.Add(card)
            End Sub))
        End Sub

        Private Sub OnModalDimRequested(isActive As Boolean)
            Dispatcher.BeginInvoke(New Action(Sub()
                If isActive Then
                    _dimDepth += 1
                    If _dimDepth = 1 Then
                        ModalBackdrop.Visibility = Visibility.Visible
                        ModalBackdrop.BeginAnimation(UIElement.OpacityProperty,
                                                     New DoubleAnimation(0, 1, New Duration(TimeSpan.FromMilliseconds(160))))
                    End If
                Else
                    _dimDepth = Math.Max(0, _dimDepth - 1)
                    If _dimDepth = 0 Then
                        Dim fadeOut As New DoubleAnimation(0, New Duration(TimeSpan.FromMilliseconds(150)))
                        AddHandler fadeOut.Completed, Sub(s, ev)
                                                          If _dimDepth = 0 Then
                                                              ModalBackdrop.Visibility = Visibility.Collapsed
                                                          End If
                                                      End Sub
                        ModalBackdrop.BeginAnimation(UIElement.OpacityProperty, fadeOut)
                    End If
                End If
            End Sub))
        End Sub
    End Class

End Namespace
