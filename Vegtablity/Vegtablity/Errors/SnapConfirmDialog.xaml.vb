Imports System
Imports System.Data
Imports System.Windows
Imports System.Windows.Media
Imports System.Windows.Media.Animation

Namespace Errors

    Public Enum SnapConfirmIntent
        WarningAction
        DangerDelete
        Question
    End Enum

    Public Class SnapConfirmDialog
        Public Property ChoiceResult As Boolean? = Nothing

        Public Sub New(message As String,
                       titleAr As String,
                       intent As SnapConfirmIntent,
                       confirmText As String,
                       cancelText As String,
                       Optional secondaryText As String = Nothing)
            InitializeComponent()

            TitleTextBlock.Text = If(String.IsNullOrWhiteSpace(titleAr), "تأكيد الإجراء", titleAr.Trim())

            Dim extractedSummary As String = ""
            Dim extractedJson As String = ""
            Dim jsonTable As DataTable = Nothing
            If SnapJsonTableHelper.TryExtractTable(message, extractedSummary, extractedJson, jsonTable) AndAlso
               jsonTable IsNot Nothing AndAlso jsonTable.Rows.Count > 0 Then
                MessageTextBlock.Text = extractedSummary
                ConfirmJsonTableBorder.Visibility = Visibility.Visible
                ConfirmJsonDataGrid.ItemsSource = jsonTable.DefaultView
                Me.Width = If(jsonTable.Columns.Count > 4, 700, 560)
            Else
                MessageTextBlock.Text = If(message, "").Trim()
                ConfirmJsonTableBorder.Visibility = Visibility.Collapsed
            End If

            BtnConfirm.Content = If(String.IsNullOrWhiteSpace(confirmText), "✓ نعم، تأكيد", confirmText.Trim())
            If Not String.IsNullOrWhiteSpace(secondaryText) Then
                BtnSecondary.Content = secondaryText.Trim()
                BtnSecondary.Visibility = Visibility.Visible
            Else
                BtnSecondary.Visibility = Visibility.Collapsed
            End If
            BtnCancel.Content = If(String.IsNullOrWhiteSpace(cancelText), "✕ إلغاء", cancelText.Trim())

            ApplyIntentStyle(intent)
            AddHandler Me.Loaded, AddressOf Dialog_Loaded
        End Sub

        Private Sub ApplyIntentStyle(intent As SnapConfirmIntent)
            Dim headerHex As String
            Dim badgeFgHex As String
            Dim btnHex As String
            Dim iconText As String
            Dim badgeText As String

            Select Case intent
                Case SnapConfirmIntent.DangerDelete
                    headerHex = "#991B1B"
                    badgeFgHex = "#FECACA"
                    btnHex = "#DC2626"
                    iconText = "🗑️"
                    badgeText = "تأكيد إجراء حساس / حذف"
                Case SnapConfirmIntent.Question
                    headerHex = "#1E3A8A"
                    badgeFgHex = "#BFDBFE"
                    btnHex = "#2563EB"
                    iconText = "❓"
                    badgeText = "طلب تأكيد من المستخدم"
                Case Else
                    headerHex = "#92400E"
                    badgeFgHex = "#FDE68A"
                    btnHex = "#D97706"
                    iconText = "⚠️"
                    badgeText = "تنبيه يتطلب موافقتك"
            End Select

            Try
                Dim bc As New BrushConverter()
                HeaderBanner.Background = DirectCast(bc.ConvertFromString(headerHex), Brush)
                BadgeTextBlock.Foreground = DirectCast(bc.ConvertFromString(badgeFgHex), Brush)
                BtnConfirm.Background = DirectCast(bc.ConvertFromString(btnHex), Brush)
            Catch
            End Try

            IconTextBlock.Text = iconText
            BadgeTextBlock.Text = badgeText
        End Sub

        Private Sub Dialog_Loaded(sender As Object, e As RoutedEventArgs)
            RemoveHandler Me.Loaded, AddressOf Dialog_Loaded
            Dim dur As New Duration(TimeSpan.FromMilliseconds(210))
            Dim ease As New CubicEase() With {.EasingMode = EasingMode.EaseOut}

            DialogCard.BeginAnimation(UIElement.OpacityProperty, New DoubleAnimation(0, 1, dur) With {.EasingFunction = ease})
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, New DoubleAnimation(18, 0, dur) With {.EasingFunction = ease})
            CardScale.BeginAnimation(ScaleTransform.ScaleXProperty, New DoubleAnimation(0.92, 1.0, dur) With {.EasingFunction = ease})
            CardScale.BeginAnimation(ScaleTransform.ScaleYProperty, New DoubleAnimation(0.92, 1.0, dur) With {.EasingFunction = ease})
        End Sub

        Private Sub BtnConfirm_Click(sender As Object, e As RoutedEventArgs)
            Me.ChoiceResult = True
            Me.DialogResult = True
            Me.Close()
        End Sub

        Private Sub BtnSecondary_Click(sender As Object, e As RoutedEventArgs)
            Me.ChoiceResult = False
            Me.DialogResult = True
            Me.Close()
        End Sub

        Private Sub BtnCancel_Click(sender As Object, e As RoutedEventArgs)
            Me.ChoiceResult = Nothing
            Me.DialogResult = False
            Me.Close()
        End Sub
    End Class

End Namespace
