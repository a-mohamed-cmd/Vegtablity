Imports System.Collections
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input

Namespace Controls
    Partial Public Class ReportColumnSelectorControl
        Inherits UserControl

        Public Shared ReadOnly HeaderTitleProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(HeaderTitle), GetType(String), GetType(ReportColumnSelectorControl),
                                        New PropertyMetadata("🎛️ التحكم في أعمدة التقرير"))

        Public Property HeaderTitle As String
            Get
                Return CStr(GetValue(HeaderTitleProperty))
            End Get
            Set(value As String)
                SetValue(HeaderTitleProperty, value)
            End Set
        End Property

        Public Shared ReadOnly ColumnsSourceProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ColumnsSource), GetType(IEnumerable), GetType(ReportColumnSelectorControl),
                                        New PropertyMetadata(Nothing))

        Public Property ColumnsSource As IEnumerable
            Get
                Return CType(GetValue(ColumnsSourceProperty), IEnumerable)
            End Get
            Set(value As IEnumerable)
                SetValue(ColumnsSourceProperty, value)
            End Set
        End Property

        Public Shared ReadOnly ShowAllCommandProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ShowAllCommand), GetType(ICommand), GetType(ReportColumnSelectorControl),
                                        New PropertyMetadata(Nothing))

        Public Property ShowAllCommand As ICommand
            Get
                Return CType(GetValue(ShowAllCommandProperty), ICommand)
            End Get
            Set(value As ICommand)
                SetValue(ShowAllCommandProperty, value)
            End Set
        End Property

        Public Shared ReadOnly CloseCommandProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(CloseCommand), GetType(ICommand), GetType(ReportColumnSelectorControl),
                                        New PropertyMetadata(Nothing))

        Public Property CloseCommand As ICommand
            Get
                Return CType(GetValue(CloseCommandProperty), ICommand)
            End Get
            Set(value As ICommand)
                SetValue(CloseCommandProperty, value)
            End Set
        End Property

        Public Sub New()
            InitializeComponent()
        End Sub
    End Class
End Namespace
