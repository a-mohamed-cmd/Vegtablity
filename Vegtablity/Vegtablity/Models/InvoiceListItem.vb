Namespace Models
    ''' <summary>Lightweight model used in Invoice Dashboard list</summary>
    Public Class InvoiceListItem
        Public Property InvID As Integer
        Public Property InvType As String         ' "Sales" or "Purchase"
        Public Property InvDate As Date
        Public Property PartnerID As Integer?
        Public Property PartnerName As String
        Public Property WarehouseID As Integer?
        Public Property WarehouseName As String
        Public Property TotalAmount As Decimal
        Public Property Discount As Decimal
        Public Property NetAmount As Decimal
        Public Property PaidAmount As Decimal
        Public Property Remainder As Decimal
        Public Property IsPosted As Boolean
        Public Property ReferenceNo As String
        Public Property Notes As String
        Public Property ArchiveID As Integer?
        Public Property CancelledAt As DateTime?
        Public Property CancelledByUserName As String
        Public Property IsCancelled As Boolean

        ''' <summary>Human-readable label for InvType</summary>
        Public ReadOnly Property InvTypeLabel As String
            Get
                Return If(InvType = "Sales", "مبيعات", "مشتريات")
            End Get
        End Property

        ''' <summary>True when invoice is posted and has remaining balance</summary>
        Public ReadOnly Property CanAddPayment As Boolean
            Get
                Return (Not IsCancelled) AndAlso IsPosted AndAlso Remainder > 0
            End Get
        End Property

        Private _canUserDeletePermission As Boolean = False
        Public Property CanUserDeletePermission As Boolean
            Get
                Return _canUserDeletePermission
            End Get
            Set(value As Boolean)
                _canUserDeletePermission = value
            End Set
        End Property

        ''' <summary>Visible only when invoice is unposted and user has delete permission</summary>
        Public ReadOnly Property CanDeleteUnposted As Boolean
            Get
                Return (Not IsCancelled) AndAlso (Not IsPosted) AndAlso InvID > 0 AndAlso _canUserDeletePermission
            End Get
        End Property

        Private _canUserPrintPermission As Boolean = False
        Public Property CanUserPrintPermission As Boolean
            Get
                Return _canUserPrintPermission
            End Get
            Set(value As Boolean)
                _canUserPrintPermission = value
            End Set
        End Property

        ''' <summary>Visible only when invoice is active and user has print permission</summary>
        Public ReadOnly Property CanPrintInvoice As Boolean
            Get
                Return (Not IsCancelled) AndAlso InvID > 0 AndAlso _canUserPrintPermission
            End Get
        End Property

        ''' <summary>Visible only for active sales invoices when user has print permission</summary>
        Public ReadOnly Property CanPrintStockIssue As Boolean
            Get
                Return CanPrintInvoice AndAlso String.Equals(InvType, "Sales", StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Private _canUserEditPermission As Boolean = False
        Public Property CanUserEditPermission As Boolean
            Get
                Return _canUserEditPermission
            End Get
            Set(value As Boolean)
                _canUserEditPermission = value
            End Set
        End Property

        ''' <summary>Visible only when invoice is unposted, active, and user has edit permission</summary>
        Public ReadOnly Property CanPostUnposted As Boolean
            Get
                Return (Not IsCancelled) AndAlso (Not IsPosted) AndAlso InvID > 0 AndAlso _canUserEditPermission
            End Get
        End Property

        ''' <summary>Visible only when invoice is posted, active, and user has edit permission</summary>
        Public ReadOnly Property CanUnpostPosted As Boolean
            Get
                Return (Not IsCancelled) AndAlso IsPosted AndAlso InvID > 0 AndAlso _canUserEditPermission
            End Get
        End Property

        Private _canUserCopyPermission As Boolean = False
        Public Property CanUserCopyPermission As Boolean
            Get
                Return _canUserCopyPermission
            End Get
            Set(value As Boolean)
                _canUserCopyPermission = value
            End Set
        End Property

        ''' <summary>Visible only for active invoices when EnableInvoiceCopy is active and user has copy permission</summary>
        Public ReadOnly Property CanCopyInvoice As Boolean
            Get
                Return (Not IsCancelled) AndAlso InvID > 0 AndAlso _canUserCopyPermission
            End Get
        End Property
    End Class

    ''' <summary>Dashboard KPI stats returned by sp_Invoice_GetDashboardStats</summary>
    Public Class DashboardStats
        Public Property TotalSalesCount As Integer
        Public Property TotalSalesAmount As Decimal
        Public Property SalesRemainder As Decimal
        Public Property TotalPurchaseCount As Integer
        Public Property TotalPurchaseAmount As Decimal
        Public Property PurchaseRemainder As Decimal
        Public Property TotalInvoices As Integer
    End Class
End Namespace
