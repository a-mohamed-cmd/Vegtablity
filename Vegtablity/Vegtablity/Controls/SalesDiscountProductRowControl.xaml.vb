Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports Vegtablity.Models

Namespace Controls
    ''' <summary>
    ''' صف عرض وتفاعل احترافي لأصناف خصومات وباقات المبيعات يحل محل DataGrid.
    ''' </summary>
    Public Class SalesDiscountProductRowControl
        Inherits UserControl

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub RowBorder_MouseLeftButtonUp(sender As Object, e As MouseButtonEventArgs)
            If IsDescendantOfCheckBox(TryCast(e.OriginalSource, DependencyObject)) Then Return
            Dim item = TryCast(Me.DataContext, ProductDiscountItemBinding)
            If item IsNot Nothing Then
                item.IsSelected = Not item.IsSelected
            End If
        End Sub

        Private Shared Function IsDescendantOfCheckBox(source As DependencyObject) As Boolean
            Dim current = source
            While current IsNot Nothing
                If TypeOf current Is CheckBox Then Return True
                current = VisualTreeHelper.GetParent(current)
            End While
            Return False
        End Function
    End Class
End Namespace
