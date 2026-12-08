Imports System
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Threading

Namespace Helpers
    ''' <summary>معاملات حدث الانتقال التلقائي بين الصفحات عند تجاوز أول أو آخر صف بالأسهم.</summary>
    Public Class CrossPageNavigationEventArgs
        Inherits EventArgs

        Public ReadOnly Property ColumnIndex As Integer
        Public ReadOnly Property PageDelta As Integer

        Public Sub New(columnIndex As Integer, pageDelta As Integer)
            Me.ColumnIndex = columnIndex
            Me.PageDelta = pageDelta
        End Sub
    End Class

    ''' <summary>
    ''' مساعد موحّد للتنقل بالأسهم الأربعة (فوق/تحت/يمين/يسار) مع دعم اتجاه RTL
    ''' والانتقال التلقائي بين صفحات العناصر في الفواتير وعروض الأسعار.
    ''' </summary>
    Public NotInheritable Class RowNavigationHelper
        Private Sub New()
        End Sub

        ''' <summary>تحويل ضغطة السهم إلى إزاحة عمود (أفقياً حسب RTL) وإزاحة صف (عمودياً).</summary>
        Public Shared Function ResolveDirection(key As Key,
                                                element As FrameworkElement,
                                                ByRef colDelta As Integer,
                                                ByRef rowDelta As Integer) As Boolean
            colDelta = 0
            rowDelta = 0

            Select Case key
                Case Key.Up
                    rowDelta = -1
                    Return True
                Case Key.Down
                    rowDelta = 1
                    Return True
                Case Key.Left, Key.Right
                    Dim isRtl = (element IsNot Nothing AndAlso element.FlowDirection = FlowDirection.RightToLeft)
                    If key = Key.Left Then
                        colDelta = If(isRtl, 1, -1)
                    Else
                        colDelta = If(isRtl, -1, 1)
                    End If
                    Return True
                Case Else
                    Return False
            End Select
        End Function

        Public Shared Function FindParentVisual(Of T As DependencyObject)(child As DependencyObject) As T
            If child Is Nothing Then Return Nothing
            Dim current = VisualTreeHelper.GetParent(child)
            While current IsNot Nothing
                Dim match = TryCast(current, T)
                If match IsNot Nothing Then Return match
                current = VisualTreeHelper.GetParent(current)
            End While
            Return Nothing
        End Function

        Public Shared Function FindChildVisual(Of T As DependencyObject)(parent As DependencyObject) As T
            If parent Is Nothing Then Return Nothing
            If TypeOf parent Is T Then Return DirectCast(parent, T)
            For i As Integer = 0 To VisualTreeHelper.GetChildrenCount(parent) - 1
                Dim res = FindChildVisual(Of T)(VisualTreeHelper.GetChild(parent, i))
                If res IsNot Nothing Then Return res
            Next
            Return Nothing
        End Function

        ''' <summary>تنفيذ التنقل بين الصفحات والتركيز على أول أو آخر صف بنفس العمود فور توليد العناصر.</summary>
        Public Shared Sub HandleCrossPageNavigation(Of TRow As Control)(
                itemsCtrl As ItemsControl,
                canGoPrev As Func(Of Boolean),
                canGoNext As Func(Of Boolean),
                getPage As Func(Of Integer),
                setPage As Action(Of Integer),
                e As CrossPageNavigationEventArgs,
                focusAction As Action(Of TRow))
            If itemsCtrl Is Nothing OrElse e Is Nothing OrElse focusAction Is Nothing Then Return

            If e.PageDelta > 0 Then
                If canGoNext Is Nothing OrElse Not canGoNext() Then Return
                setPage(getPage() + 1)
                FocusBoundaryRow(itemsCtrl, True, focusAction)
            ElseIf e.PageDelta < 0 Then
                If canGoPrev Is Nothing OrElse Not canGoPrev() Then Return
                setPage(getPage() - 1)
                FocusBoundaryRow(itemsCtrl, False, focusAction)
            End If
        End Sub

        Public Shared Sub FocusBoundaryRow(Of TRow As Control)(
                itemsCtrl As ItemsControl,
                selectFirstRow As Boolean,
                focusAction As Action(Of TRow),
                Optional attempt As Integer = 0)
            If itemsCtrl Is Nothing OrElse focusAction Is Nothing Then Return

            itemsCtrl.Dispatcher.BeginInvoke(New Action(Sub()
                If itemsCtrl.Items.Count = 0 Then Return

                Dim targetIndex = If(selectFirstRow, 0, itemsCtrl.Items.Count - 1)
                itemsCtrl.UpdateLayout()
                Dim container = TryCast(itemsCtrl.ItemContainerGenerator.ContainerFromIndex(targetIndex), FrameworkElement)
                If container IsNot Nothing Then
                    Dim rowCtrl = FindChildVisual(Of TRow)(container)
                    If rowCtrl IsNot Nothing Then
                        rowCtrl.BringIntoView()
                        focusAction(rowCtrl)
                        Return
                    End If
                End If

                If attempt < 3 Then
                    FocusBoundaryRow(itemsCtrl, selectFirstRow, focusAction, attempt + 1)
                End If
            End Sub), If(attempt = 0, DispatcherPriority.Loaded, DispatcherPriority.Input))
        End Sub
    End Class
End Namespace
