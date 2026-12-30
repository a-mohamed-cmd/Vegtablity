Imports System.Collections
Imports System.Windows

Namespace Controls
    Partial Public Class PermissionTreeControl
        Inherits System.Windows.Controls.UserControl

        Public Shared ReadOnly TreeItemsSourceProperty As DependencyProperty =
            DependencyProperty.Register(
                NameOf(TreeItemsSource),
                GetType(IEnumerable),
                GetType(PermissionTreeControl),
                New PropertyMetadata(Nothing))

        Public Property TreeItemsSource As IEnumerable
            Get
                Return CType(GetValue(TreeItemsSourceProperty), IEnumerable)
            End Get
            Set(value As IEnumerable)
                SetValue(TreeItemsSourceProperty, value)
            End Set
        End Property

        Public Sub New()
            InitializeComponent()
        End Sub
    End Class
End Namespace
