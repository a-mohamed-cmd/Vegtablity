Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports Vegtablity.ViewModels

Namespace Models
    ''' <summary>رأس سند التحويل المخزني متوافق مع MVVM وإجراءات SQL الموحدة.</summary>
    Public Class TransferHeader
        Inherits BaseViewModel

        Private _transferID As Integer
        Public Property TransferID As Integer
            Get
                Return _transferID
            End Get
            Set(value As Integer)
                If SetProperty(_transferID, value) Then
                    OnPropertyChanged(NameOf(TransferNumberDisplay))
                End If
            End Set
        End Property

        Private _transferDate As DateTime = DateTime.Now
        Public Property TransferDate As DateTime
            Get
                Return _transferDate
            End Get
            Set(value As DateTime)
                SetProperty(_transferDate, value)
            End Set
        End Property

        Private _fromWarehouseID As Integer?
        Public Property FromWarehouseID As Integer?
            Get
                Return _fromWarehouseID
            End Get
            Set(value As Integer?)
                SetProperty(_fromWarehouseID, value)
            End Set
        End Property

        Private _fromWarehouseName As String = String.Empty
        Public Property FromWarehouseName As String
            Get
                Return _fromWarehouseName
            End Get
            Set(value As String)
                SetProperty(_fromWarehouseName, value)
            End Set
        End Property

        Private _toWarehouseID As Integer?
        Public Property ToWarehouseID As Integer?
            Get
                Return _toWarehouseID
            End Get
            Set(value As Integer?)
                SetProperty(_toWarehouseID, value)
            End Set
        End Property

        Private _toWarehouseName As String = String.Empty
        Public Property ToWarehouseName As String
            Get
                Return _toWarehouseName
            End Get
            Set(value As String)
                SetProperty(_toWarehouseName, value)
            End Set
        End Property

        Private _totalQty As Decimal
        Public Property TotalQty As Decimal
            Get
                Return _totalQty
            End Get
            Set(value As Decimal)
                SetProperty(_totalQty, value)
            End Set
        End Property

        Private _totalCost As Decimal
        Public Property TotalCost As Decimal
            Get
                Return _totalCost
            End Get
            Set(value As Decimal)
                SetProperty(_totalCost, value)
            End Set
        End Property

        Public Property UserID As Integer?
        Public Property UserName As String

        Private _shiftID As Integer?
        Public Property ShiftID As Integer?
            Get
                Return _shiftID
            End Get
            Set(value As Integer?)
                If SetProperty(_shiftID, value) Then
                    OnPropertyChanged(NameOf(HasShiftID))
                    OnPropertyChanged(NameOf(ShiftBadgeText))
                End If
            End Set
        End Property

        Private _notes As String = String.Empty
        Public Property Notes As String
            Get
                Return _notes
            End Get
            Set(value As String)
                SetProperty(_notes, value)
            End Set
        End Property

        Private _isPosted As Boolean
        Public Property IsPosted As Boolean
            Get
                Return _isPosted
            End Get
            Set(value As Boolean)
                If SetProperty(_isPosted, value) Then
                    OnPropertyChanged(NameOf(StatusText))
                    OnPropertyChanged(NameOf(CanPostUnposted))
                    OnPropertyChanged(NameOf(CanUnpostPosted))
                    OnPropertyChanged(NameOf(CanDeleteUnposted))
                End If
            End Set
        End Property

        Private _isCancelled As Boolean
        Public Property IsCancelled As Boolean
            Get
                Return _isCancelled
            End Get
            Set(value As Boolean)
                If SetProperty(_isCancelled, value) Then
                    OnPropertyChanged(NameOf(StatusText))
                    OnPropertyChanged(NameOf(CanPostUnposted))
                    OnPropertyChanged(NameOf(CanUnpostPosted))
                    OnPropertyChanged(NameOf(CanDeleteUnposted))
                    OnPropertyChanged(NameOf(CanPrintTransfer))
                    OnPropertyChanged(NameOf(CanCopyTransfer))
                    OnPropertyChanged(NameOf(CancelledBadgeText))
                End If
            End Set
        End Property

        Public Property ArchiveID As Integer
        Public Property CancelledAt As DateTime?
        Public Property CancelledByUserName As String = String.Empty

        Public ReadOnly Property CancelledBadgeText As String
            Get
                If Not IsCancelled Then Return String.Empty
                Dim dt = If(CancelledAt.HasValue, CancelledAt.Value.ToString("yyyy/MM/dd HH:mm"), String.Empty)
                Dim actor = If(String.IsNullOrWhiteSpace(CancelledByUserName), "النظام", CancelledByUserName)
                Return $"🚫 ملغى (أرشيف #{ArchiveID}) | {actor} | {dt}"
            End Get
        End Property

        Private _deviceName As String
        Public Property DeviceName As String
            Get
                Return _deviceName
            End Get
            Set(value As String)
                If SetProperty(_deviceName, value) Then
                    OnPropertyChanged(NameOf(HasDeviceName))
                    OnPropertyChanged(NameOf(DeviceBadgeText))
                End If
            End Set
        End Property

        Public Property ClientRequestId As String
        Public Property CreatedAt As DateTime = DateTime.Now
        Public Property PostedBy As Integer?
        Public Property PostedAt As DateTime?

        Public Property Details As New ObservableCollection(Of InvoiceDetail)()

        Public ReadOnly Property TransferNumberDisplay As String
            Get
                Return If(TransferID > 0, $"#{TransferID}", "سند جديد")
            End Get
        End Property

        Public ReadOnly Property StatusText As String
            Get
                If IsCancelled Then Return "🚫 ملغى"
                Return If(IsPosted, "✔ مرحّل", "✎ مسودة")
            End Get
        End Property

        Public ReadOnly Property HasShiftID As Boolean
            Get
                Return ShiftID.HasValue AndAlso ShiftID.Value > 0
            End Get
        End Property

        Public ReadOnly Property ShiftBadgeText As String
            Get
                Return If(HasShiftID, $"وردية #{ShiftID.Value}", String.Empty)
            End Get
        End Property

        Public ReadOnly Property HasDeviceName As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(DeviceName)
            End Get
        End Property

        Public ReadOnly Property DeviceBadgeText As String
            Get
                Return If(HasDeviceName, $"🖥️ {DeviceName}", String.Empty)
            End Get
        End Property

        ' ===== Dashboard Display & Permission Helpers =====
        Private _directionType As String = "Transfer"
        Public Property DirectionType As String
            Get
                Return _directionType
            End Get
            Set(value As String)
                If SetProperty(_directionType, value) Then
                    OnPropertyChanged(NameOf(DirectionLabel))
                End If
            End Set
        End Property

        Public ReadOnly Property DirectionLabel As String
            Get
                Select Case DirectionType
                    Case "Outgoing"
                        Return "📤 صادر"
                    Case "Incoming"
                        Return "📥 وارد"
                    Case Else
                        Return "🔄 تحويل"
                End Select
            End Get
        End Property

        Private _canUserEditPermission As Boolean
        Public Property CanUserEditPermission As Boolean
            Get
                Return _canUserEditPermission
            End Get
            Set(value As Boolean)
                If SetProperty(_canUserEditPermission, value) Then
                    OnPropertyChanged(NameOf(CanPostUnposted))
                    OnPropertyChanged(NameOf(CanUnpostPosted))
                End If
            End Set
        End Property

        Private _canUserDeletePermission As Boolean
        Public Property CanUserDeletePermission As Boolean
            Get
                Return _canUserDeletePermission
            End Get
            Set(value As Boolean)
                If SetProperty(_canUserDeletePermission, value) Then
                    OnPropertyChanged(NameOf(CanDeleteUnposted))
                End If
            End Set
        End Property

        Private _canUserPrintPermission As Boolean
        Public Property CanUserPrintPermission As Boolean
            Get
                Return _canUserPrintPermission
            End Get
            Set(value As Boolean)
                If SetProperty(_canUserPrintPermission, value) Then
                    OnPropertyChanged(NameOf(CanPrintTransfer))
                End If
            End Set
        End Property

        Private _canUserCopyPermission As Boolean
        Public Property CanUserCopyPermission As Boolean
            Get
                Return _canUserCopyPermission
            End Get
            Set(value As Boolean)
                If SetProperty(_canUserCopyPermission, value) Then
                    OnPropertyChanged(NameOf(CanCopyTransfer))
                End If
            End Set
        End Property

        Public ReadOnly Property CanOpenTransfer As Boolean
            Get
                Return TransferID > 0
            End Get
        End Property

        Public ReadOnly Property CanPostUnposted As Boolean
            Get
                Return (Not IsCancelled) AndAlso (Not IsPosted) AndAlso CanUserEditPermission AndAlso TransferID > 0 AndAlso
                       FromWarehouseID.HasValue AndAlso FromWarehouseID.Value > 0 AndAlso
                       ToWarehouseID.HasValue AndAlso ToWarehouseID.Value > 0 AndAlso
                       FromWarehouseID.Value <> ToWarehouseID.Value AndAlso TotalQty > 0D
            End Get
        End Property

        Public ReadOnly Property CanUnpostPosted As Boolean
            Get
                Return (Not IsCancelled) AndAlso IsPosted AndAlso CanUserEditPermission AndAlso TransferID > 0
            End Get
        End Property

        Public ReadOnly Property CanDeleteUnposted As Boolean
            Get
                Return (Not IsCancelled) AndAlso (Not IsPosted) AndAlso CanUserDeletePermission AndAlso TransferID > 0
            End Get
        End Property

        Public ReadOnly Property CanPrintTransfer As Boolean
            Get
                Return CanUserPrintPermission AndAlso TransferID > 0
            End Get
        End Property

        Public ReadOnly Property CanCopyTransfer As Boolean
            Get
                Return (Not IsCancelled) AndAlso TransferID > 0 AndAlso _canUserCopyPermission
            End Get
        End Property
    End Class

    ''' <summary>تمثيل سطر التحويل الخام المسترجع من sp_Transfer_GetByID.</summary>
    Public Class TransferDetailRecord
        Public Property DetailID As Integer
        Public Property TransferID As Integer
        Public Property ProductID As Integer
        Public Property Barcode As String
        Public Property ProductName As String
        Public Property ProductNameEn As String
        Public Property UnitName As String
        Public Property ProductType As Integer
        Public Property Quantity As Decimal
        Public Property UnitCost As Decimal
        Public Property TotalCost As Decimal
        Public Property WasExploded As Boolean
        Public Property AvailableQtyInFromWarehouse As Decimal
    End Class

    Public Class TransferPagedResult
        Public Property Items As List(Of TransferHeader) = New List(Of TransferHeader)()
        Public Property TotalCount As Integer = 0
    End Class

    ''' <summary>نتيجة فحص أثر إلغاء الترحيل على المبيعات والحركات اللاحقة.</summary>
    Public Class UnpostImpactResult
        Public Property HasImpact As Boolean
        Public Property DownstreamSalesCount As Integer
        Public Property DownstreamOtherCount As Integer
        Public Property NegativeStockItemsCount As Integer
        Public Property AffectedProductNames As String

        ''' <summary>صياغة رسالة التنبيه الإرشادية الموحدة عند وجود مبيعات أو صرف لاحق مرتبط بالسند.</summary>
        Public Function BuildWarningMessage(docLabel As String, defaultConfirmMessage As String) As String
            If Not HasImpact Then Return defaultConfirmMessage

            Dim sb As New System.Text.StringBuilder()
            sb.AppendLine($"⚠️ تنبيه هام: إلغاء ترحيل {docLabel} مترتب عليه عمليات أخرى لاحقة في المخزن!")
            If DownstreamSalesCount > 0 Then
                sb.AppendLine($"• فواتير مبيعات مرتبطة/لاحقة: {DownstreamSalesCount}")
            End If
            If DownstreamOtherCount > 0 Then
                sb.AppendLine($"• سندات تحويل صادرة أو هوالك لاحقة: {DownstreamOtherCount}")
            End If
            If NegativeStockItemsCount > 0 Then
                sb.AppendLine($"• أصناف سينخفض رصيدها للسالب: {NegativeStockItemsCount}")
            End If
            If Not String.IsNullOrWhiteSpace(AffectedProductNames) Then
                sb.AppendLine($"• الأصناف المتأثرة: {AffectedProductNames}")
            End If
            sb.AppendLine()
            sb.AppendLine("يُفضّل عدم إلغاء الترحيل؛ وإذا قمت بالتعديل يجب إعادة ترحيل السند فوراً للحفاظ على دقة الأرصدة وتكلفة المخزون.")
            sb.Append("هل أنت متأكد من المتابعة وإلغاء الترحيل؟")
            Return sb.ToString()
        End Function
    End Class
End Namespace
