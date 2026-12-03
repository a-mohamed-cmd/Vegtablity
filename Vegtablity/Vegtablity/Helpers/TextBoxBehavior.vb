Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input

Namespace Helpers
    ''' <summary>
    ''' سلوك مرفق عام لحقول الإدخال (TextBox) لتحديد كامل النص تلقائياً عند التركيز أو النقر بالماوس.
    ''' قابل لإعادة الاستخدام في أي شاشة XAML بدون تكرار في الـ Code-Behind.
    ''' </summary>
    Public NotInheritable Class TextBoxBehavior
        Private Sub New()
        End Sub

        Public Shared ReadOnly SelectAllOnFocusProperty As DependencyProperty =
            DependencyProperty.RegisterAttached(
                "SelectAllOnFocus",
                GetType(Boolean),
                GetType(TextBoxBehavior),
                New PropertyMetadata(False, AddressOf OnSelectAllOnFocusChanged))

        Public Shared Function GetSelectAllOnFocus(obj As DependencyObject) As Boolean
            Return CBool(obj.GetValue(SelectAllOnFocusProperty))
        End Function

        Public Shared Sub SetSelectAllOnFocus(obj As DependencyObject, value As Boolean)
            obj.SetValue(SelectAllOnFocusProperty, value)
        End Sub

        Private Shared Sub OnSelectAllOnFocusChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim tb = TryCast(d, TextBox)
            If tb Is Nothing Then Return

            RemoveHandler tb.GotFocus, AddressOf OnTextBoxGotFocus
            RemoveHandler tb.PreviewMouseLeftButtonDown, AddressOf OnTextBoxPreviewMouseLeftButtonDown
            RemoveHandler tb.MouseDoubleClick, AddressOf OnTextBoxMouseDoubleClick

            If CBool(e.NewValue) Then
                AddHandler tb.GotFocus, AddressOf OnTextBoxGotFocus
                AddHandler tb.PreviewMouseLeftButtonDown, AddressOf OnTextBoxPreviewMouseLeftButtonDown
                AddHandler tb.MouseDoubleClick, AddressOf OnTextBoxMouseDoubleClick
            End If
        End Sub

        Private Shared Sub OnTextBoxGotFocus(sender As Object, e As RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb IsNot Nothing Then tb.SelectAll()
        End Sub

        Private Shared Sub OnTextBoxPreviewMouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            If Not tb.IsKeyboardFocusWithin Then
                tb.Focus()
                tb.SelectAll()
                e.Handled = True
            End If
        End Sub

        Private Shared Sub OnTextBoxMouseDoubleClick(sender As Object, e As MouseButtonEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb Is Nothing Then Return
            tb.SelectAll()
            e.Handled = True
        End Sub
    End Class
End Namespace
