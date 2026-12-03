Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports Vegtablity.Helpers

Namespace Controls
    Partial Public Class SetupReadinessBannerControl
        Inherits UserControl

        Public Sub New()
            InitializeComponent()
        End Sub

        Public Shared ReadOnly ReportProperty As DependencyProperty = DependencyProperty.Register(
            NameOf(Report), GetType(SetupReadinessReport), GetType(SetupReadinessBannerControl), New PropertyMetadata(Nothing))

        Public Property Report As SetupReadinessReport
            Get
                Return CType(GetValue(ReportProperty), SetupReadinessReport)
            End Get
            Set(value As SetupReadinessReport)
                SetValue(ReportProperty, value)
            End Set
        End Property

        Public Shared ReadOnly NavigateCommandProperty As DependencyProperty = DependencyProperty.Register(
            NameOf(NavigateCommand), GetType(ICommand), GetType(SetupReadinessBannerControl), New PropertyMetadata(Nothing))

        Public Property NavigateCommand As ICommand
            Get
                Return CType(GetValue(NavigateCommandProperty), ICommand)
            End Get
            Set(value As ICommand)
                SetValue(NavigateCommandProperty, value)
            End Set
        End Property

        Public Shared ReadOnly RefreshCommandProperty As DependencyProperty = DependencyProperty.Register(
            NameOf(RefreshCommand), GetType(ICommand), GetType(SetupReadinessBannerControl), New PropertyMetadata(Nothing))

        Public Property RefreshCommand As ICommand
            Get
                Return CType(GetValue(RefreshCommandProperty), ICommand)
            End Get
            Set(value As ICommand)
                SetValue(RefreshCommandProperty, value)
            End Set
        End Property
    End Class
End Namespace
