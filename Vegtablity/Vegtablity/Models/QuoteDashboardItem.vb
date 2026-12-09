Imports System.ComponentModel

Namespace Models
    ''' <summary>
    ''' نموذج موحد لعرض عروض الأسعار (عملاء وموردين) داخل لوحة وسجل عروض الأسعار.
    ''' </summary>
    Public Class QuoteDashboardItem
        Implements INotifyPropertyChanged

        Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

        Protected Sub OnPropertyChanged(propertyName As String)
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propertyName))
        End Sub

        Public Property QuoteID As Integer
        Public Property QuoteType As String ' "Customer" or "Supplier"
        Public Property PartnerID As Integer
        Public Property PartnerName As String
        Public Property QuoteDate As DateTime
        Public Property ExpiryDate As DateTime?
        Public Property IsActive As Boolean = True
        Public Property Notes As String
        Public Property SourceCustomerQuote As QuoteHeader
        Public Property SourceSupplierQuote As PurchaseQuoteHeader
        Public Property CanUserDeletePermission As Boolean

        Public ReadOnly Property QuoteNumberDisplay As String
            Get
                Return If(QuoteType = "Customer", $"QT-{QuoteID}", $"PQ-{QuoteID}")
            End Get
        End Property

        Public ReadOnly Property QuoteTypeLabel As String
            Get
                Return If(QuoteType = "Customer", "عرض سعر عميل", "عرض سعر مورد")
            End Get
        End Property

        Public ReadOnly Property PartnerRoleLabel As String
            Get
                Return If(QuoteType = "Customer", "عميل", "مورد")
            End Get
        End Property

        Public ReadOnly Property IsCustomerQuote As Boolean
            Get
                Return QuoteType = "Customer"
            End Get
        End Property

        Public ReadOnly Property StatusText As String
            Get
                If Not IsActive Then Return "غير فعال"
                If ExpiryDate.HasValue AndAlso ExpiryDate.Value.Date < DateTime.Today Then
                    Return "منتهي الصلاحية"
                End If
                Return "فعال"
            End Get
        End Property

        Public ReadOnly Property ExpiryDateDisplay As String
            Get
                Return If(ExpiryDate.HasValue, ExpiryDate.Value.ToString("yyyy-MM-dd"), "مفتوح")
            End Get
        End Property

        Public ReadOnly Property CanDeleteQuote As Boolean
            Get
                ' الحذف متاح حالياً لعروض أسعار العملاء فقط لوجود إجراء مخزن للحذف [Sales].[sp_Quotations_Delete]
                Return QuoteType = "Customer" AndAlso CanUserDeletePermission
            End Get
        End Property
    End Class
End Namespace
