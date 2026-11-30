Namespace Models
    Public Class Voucher
        Public Property VoucherID As Integer
        Public Property VoucherNo As Integer             ' رقم السند التلقائي
        Public Property VoucherType As String            ' Receipt / Payment
        Public Property VoucherDate As DateTime
        Public Property PartnerID As Integer?
        Public Property PartnerName As String             ' من JOIN
        Public Property AccountID As Integer?
        Public Property AccountName As String             ' من JOIN
        Public Property Amount As Decimal
        Public Property Description As String
        Public Property PaymentMethod As String           ' معرف حساب طريقة الدفع (Cash/Bank AccountID)

        Private _paymentMethodName As String
        Public Property PaymentMethodName As String       ' اسم حساب طريقة الدفع من JOIN
            Get
                If Not String.IsNullOrEmpty(_paymentMethodName) Then
                    Return _paymentMethodName
                End If
                Return If(PaymentMethod, "")
            End Get
            Set(value As String)
                _paymentMethodName = value
            End Set
        End Property

        Public Property UserID As Integer?
        Public Property UserName As String                ' من JOIN
        Public Property IsPosted As Boolean
    End Class

    Public Class VoucherFilterCriteria
        Public Property VoucherNo As String
        Public Property PartnerName As String
        Public Property AccountName As String
        Public Property Description As String
        Public Property AmountText As String
        Public Property DateFrom As DateTime?
        Public Property DateTo As DateTime?

        Public ReadOnly Property ActiveCount As Integer
            Get
                Dim cnt As Integer = 0
                If Not String.IsNullOrWhiteSpace(VoucherNo) Then cnt += 1
                If Not String.IsNullOrWhiteSpace(PartnerName) Then cnt += 1
                If Not String.IsNullOrWhiteSpace(AccountName) Then cnt += 1
                If Not String.IsNullOrWhiteSpace(Description) Then cnt += 1
                If Not String.IsNullOrWhiteSpace(AmountText) Then cnt += 1
                If DateFrom.HasValue Then cnt += 1
                If DateTo.HasValue Then cnt += 1
                Return cnt
            End Get
        End Property

        Public ReadOnly Property HasAnyFilter As Boolean
            Get
                Return ActiveCount > 0
            End Get
        End Property
    End Class
End Namespace
