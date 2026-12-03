Imports System.Windows

Namespace Controls
    Public Class InvoiceTotalsCardControl
        Public Shared ReadOnly NetAmountLabelProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(NetAmountLabel), GetType(String), GetType(InvoiceTotalsCardControl),
                                        New PropertyMetadata("الصافي:"))

        Public Property NetAmountLabel As String
            Get
                Return CStr(GetValue(NetAmountLabelProperty))
            End Get
            Set(value As String)
                SetValue(NetAmountLabelProperty, value)
            End Set
        End Property

        Public Sub New()
            InitializeComponent()
        End Sub
    End Class
End Namespace
