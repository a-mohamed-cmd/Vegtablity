Imports System.Collections.ObjectModel
Imports System.Linq
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports Vegtablity.Models

Namespace ViewModels
    ''' <summary>
    ''' كلاس أساسي مشترك لشاشات الفواتير (المبيعات والمشتريات وما يماثلها):
    ''' يوحّد منطق طي/فتح رأس الفاتورة، تفعيل التنقل العمودي بالأسهم، البحث الشامل في تفاصيل الفاتورة، والترقيم.
    ''' </summary>
    Public MustInherit Class BaseInvoiceViewModel
        Inherits BaseViewModel

        Protected ReadOnly _allInvoiceDetails As New List(Of InvoiceDetail)()
        Protected Const DETAILS_PAGE_SIZE As Integer = 10
        Protected _detailsPage As Integer = 0

        ' --- Shared Header Card & Navigation State ---
        Private _isHeaderCardExpanded As Boolean = True
        Public Property IsHeaderCardExpanded As Boolean
            Get
                Return _isHeaderCardExpanded
            End Get
            Set(value As Boolean)
                SetProperty(_isHeaderCardExpanded, value)
            End Set
        End Property

        Private _isArrowNavigationEnabled As Boolean = False
        Public Property IsArrowNavigationEnabled As Boolean
            Get
                Return _isArrowNavigationEnabled
            End Get
            Set(value As Boolean)
                SetProperty(_isArrowNavigationEnabled, value)
            End Set
        End Property

        Private _detailSearchText As String = String.Empty
        Public Property DetailSearchText As String
            Get
                Return _detailSearchText
            End Get
            Set(value As String)
                Dim nextValue = If(value, String.Empty)
                If String.Equals(_detailSearchText, nextValue, StringComparison.Ordinal) Then Return
                _detailSearchText = nextValue
                _detailsPage = 0
                OnPropertyChanged()
                OnPropertyChanged(NameOf(HasDetailSearch))
                UpdateDetailsPagination()
            End Set
        End Property

        Public ReadOnly Property HasDetailSearch As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(_detailSearchText)
            End Get
        End Property

        ' --- Shared Commands ---
        Public Property ToggleHeaderCardCommand As ICommand
        Public Property ClearDetailSearchCommand As ICommand
        Public Property NextDetailsPageCommand As ICommand
        Public Property PrevDetailsPageCommand As ICommand

        Protected Sub InitializeInvoiceDetailsBase()
            ToggleHeaderCardCommand = New RelayCommand(Sub() IsHeaderCardExpanded = Not IsHeaderCardExpanded)
            ClearDetailSearchCommand = New RelayCommand(Sub() DetailSearchText = String.Empty)
            NextDetailsPageCommand = New RelayCommand(Sub() DetailsPage += 1, Function() CanGoNextDetails)
            PrevDetailsPageCommand = New RelayCommand(Sub() DetailsPage -= 1, Function() CanGoPrevDetails)
        End Sub

        ''' <summary>الفاتورة الحالية في الـ ViewModel المشتق</summary>
        Protected MustOverride ReadOnly Property ActiveInvoiceHeader As InvoiceHeader

        Protected Function GetFilteredInvoiceDetails() As List(Of InvoiceDetail)
            Dim terms = SearchFilterHelper.ParseSearchTerms(_detailSearchText)
            If terms.Length = 0 Then Return _allInvoiceDetails
            Return _allInvoiceDetails.Where(Function(d) SearchFilterHelper.MatchesInvoiceDetail(d, terms)).ToList()
        End Function

        Public Property DetailsPage As Integer
            Get
                Return _detailsPage
            End Get
            Set(value As Integer)
                If value < 0 Then value = 0
                Dim maxPage = Math.Max(0, DetailsTotalPages - 1)
                If value > maxPage Then value = maxPage
                SetProperty(_detailsPage, value)
                UpdateDetailsPagination()
            End Set
        End Property

        Public ReadOnly Property DetailsTotalPages As Integer
            Get
                Dim count = GetFilteredInvoiceDetails().Count
                Return Math.Max(1, CInt(Math.Ceiling(count / DETAILS_PAGE_SIZE)))
            End Get
        End Property

        Public ReadOnly Property DetailsPageLabel As String
            Get
                Dim filteredCount = GetFilteredInvoiceDetails().Count
                Dim countText = If(HasDetailSearch, $"{filteredCount} من {_allInvoiceDetails.Count} صنف", $"{_allInvoiceDetails.Count} صنف")
                Return $"صفحة {DetailsPage + 1} من {DetailsTotalPages} ({countText})"
            End Get
        End Property

        Public ReadOnly Property CanGoNextDetails As Boolean
            Get
                Return DetailsPage < DetailsTotalPages - 1
            End Get
        End Property

        Public ReadOnly Property CanGoPrevDetails As Boolean
            Get
                Return DetailsPage > 0
            End Get
        End Property

        Protected Sub UpdateDetailsPagination()
            Dim inv = ActiveInvoiceHeader
            If inv Is Nothing OrElse inv.Details Is Nothing Then Return
            Try
                Dim source = GetFilteredInvoiceDetails()
                Dim maxPage = Math.Max(0, Math.Max(1, CInt(Math.Ceiling(source.Count / DETAILS_PAGE_SIZE))) - 1)
                If _detailsPage > maxPage Then _detailsPage = maxPage

                Dim skip = _detailsPage * DETAILS_PAGE_SIZE
                Dim pageItems = source.Skip(skip).Take(DETAILS_PAGE_SIZE).ToList()
                inv.Details.Clear()
                For Each d In pageItems
                    inv.Details.Add(d)
                Next

                OnPropertyChanged(NameOf(DetailsPage))
                OnPropertyChanged(NameOf(DetailsTotalPages))
                OnPropertyChanged(NameOf(DetailsPageLabel))
                OnPropertyChanged(NameOf(CanGoNextDetails))
                OnPropertyChanged(NameOf(CanGoPrevDetails))
            Catch
            End Try
        End Sub

        Protected Sub ResetDetailsState()
            _allInvoiceDetails.Clear()
            _detailsPage = 0
            _detailSearchText = String.Empty
            OnPropertyChanged(NameOf(DetailSearchText))
            OnPropertyChanged(NameOf(HasDetailSearch))
        End Sub

        Protected Sub AppendDetailItemAndNavigate(newItem As InvoiceDetail)
            If HasDetailSearch Then
                _detailSearchText = String.Empty
                OnPropertyChanged(NameOf(DetailSearchText))
                OnPropertyChanged(NameOf(HasDetailSearch))
            End If

            _allInvoiceDetails.Add(newItem)
            Dim newPage = Math.Max(0, DetailsTotalPages - 1)
            If DetailsPage <> newPage Then
                DetailsPage = newPage
            Else
                Dim inv = ActiveInvoiceHeader
                If inv IsNot Nothing AndAlso inv.Details IsNot Nothing AndAlso inv.Details.Count < DETAILS_PAGE_SIZE Then
                    inv.Details.Add(newItem)
                    OnPropertyChanged(NameOf(DetailsTotalPages))
                    OnPropertyChanged(NameOf(DetailsPageLabel))
                    OnPropertyChanged(NameOf(CanGoNextDetails))
                    OnPropertyChanged(NameOf(CanGoPrevDetails))
                Else
                    UpdateDetailsPagination()
                End If
            End If
        End Sub

        Protected Sub RemoveDetailItemAndRefresh(item As InvoiceDetail)
            If item Is Nothing Then Return
            _allInvoiceDetails.Remove(item)
            If DetailsPage >= DetailsTotalPages AndAlso DetailsPage > 0 Then
                DetailsPage -= 1
            Else
                UpdateDetailsPagination()
            End If
        End Sub

        Protected _isSaving As Boolean = False
        Public ReadOnly Property IsSaving As Boolean
            Get
                Return _isSaving
            End Get
        End Property

        Protected Shared Function SafeMachineName() As String
            Try
                Return Environment.MachineName
            Catch
                Return Nothing
            End Try
        End Function

        Protected Shared Function ValidateFinancialBounds(header As InvoiceHeader) As String
            If header Is Nothing Then Return "لا توجد بيانات فاتورة صالحة."
            If header.Discount < 0D Then
                Return "قيمة الخصم لا يمكن أن تكون سالبة."
            End If
            If header.Discount > header.TotalAmount + 0.001D Then
                Return $"قيمة الخصم ({header.Discount:N3}) أكبر من إجمالي الفاتورة ({header.TotalAmount:N3}). يرجى المراجعة."
            End If
            If header.PaidAmount < 0D Then
                Return "المبلغ المدفوع لا يمكن أن يكون سالباً."
            End If
            If header.PaidAmount > header.NetAmount + 0.001D Then
                Return $"المبلغ المدفوع ({header.PaidAmount:N3}) أكبر من صافي الفاتورة ({header.NetAmount:N3}). يرجى المراجعة."
            End If
            Return Nothing
        End Function

        Protected Shared Function FindDuplicateProductNames(details As IEnumerable(Of InvoiceDetail)) As List(Of String)
            If details Is Nothing Then Return New List(Of String)()
            Return details.Where(Function(d) d.ProductID > 0) _
                          .GroupBy(Function(d) d.ProductID) _
                          .Where(Function(g) g.Count() > 1) _
                          .Select(Function(g)
                                      Dim firstItem = g.First()
                                      Dim name = If(Not String.IsNullOrWhiteSpace(firstItem.ProductName), firstItem.ProductName, $"صنف #{g.Key}")
                                      Return $"{name} (مكرر {g.Count()} مرات)"
                                  End Function).ToList()
        End Function

        Protected Shared Function ComputeInvoiceFingerprint(header As InvoiceHeader, details As IEnumerable(Of InvoiceDetail)) As String
            If header Is Nothing OrElse details Is Nothing Then Return String.Empty
            Dim itemsSig = String.Join(";", details.Where(Function(d) d.ProductID > 0) _
                                                   .OrderBy(Function(d) d.ProductID) _
                                                   .ThenBy(Function(d) d.Quantity) _
                                                   .Select(Function(d) $"{d.ProductID}:{d.Quantity:F3}:{d.UnitPrice:F3}"))
            Dim partnerKey = If(header.PartnerID.HasValue, header.PartnerID.Value.ToString(), "0")
            Dim whKey = If(header.WarehouseID.HasValue, header.WarehouseID.Value.ToString(), "0")
            Dim phoneKey = If(header.TempPhone, String.Empty).Trim()
            Return $"{header.InvType}|{partnerKey}|{whKey}|{header.NetAmount:F3}|{header.Discount:F3}|{phoneKey}|{itemsSig}"
        End Function

        ''' <summary>
        ''' توحيد صياغة ملاحظات المستند المنسوخ بدون تكرار البادئة عند النسخ المتتالي، مع تقييد الطول بـ 500 حرف.
        ''' </summary>
        Public Shared Function BuildCopiedDocumentNotes(prefixText As String, existingNotes As String) As String
            Dim cleanPrefix = If(prefixText, String.Empty).Trim()
            Dim cleanExisting = If(existingNotes, String.Empty).Trim()
            If String.IsNullOrEmpty(cleanExisting) Then
                Return If(cleanPrefix.Length > 500, cleanPrefix.Substring(0, 500), cleanPrefix)
            End If

            If cleanExisting.StartsWith("منسوخة من فاتورة رقم", StringComparison.Ordinal) OrElse
               cleanExisting.StartsWith("منسوخ من عرض سعر", StringComparison.Ordinal) OrElse
               cleanExisting.StartsWith("منسوخ من سند تحويل رقم", StringComparison.Ordinal) Then
                Dim sepIdx = cleanExisting.IndexOf("|", StringComparison.Ordinal)
                cleanExisting = If(sepIdx >= 0, cleanExisting.Substring(sepIdx + 1).Trim(), String.Empty)
            End If

            Dim combined = If(String.IsNullOrEmpty(cleanExisting), cleanPrefix, $"{cleanPrefix} | {cleanExisting}")
            Return If(combined.Length > 500, combined.Substring(0, 500), combined)
        End Function

        ''' <summary>
        ''' تهيئة الفاتورة المفتوحة في الذاكرة كنسخة جديدة قابلة للتعديل والحفظ دون المساس بالفاتورة الأصلية.
        ''' </summary>
        Protected Sub PrepareCopiedInvoiceInMemory(inv As InvoiceHeader,
                                                   sourceInvId As Integer,
                                                   defaultDeviceName As String,
                                                   isSales As Boolean)
            If inv Is Nothing Then Return

            inv.InvID = 0
            inv.IsPosted = False
            inv.InvDate = DateTime.Now
            inv.CreatedAt = DateTime.Now
            inv.PaidAmount = 0D
            inv.PaymentAccountID = Nothing
            inv.ShiftID = Nothing
            inv.ReferenceNo = If(isSales, Nothing, String.Empty)
            inv.ClientRequestId = Guid.NewGuid().ToString("N")
            inv.DeviceName = defaultDeviceName
            If Services.Session.CurrentUser IsNot Nothing Then
                inv.UserID = Services.Session.CurrentUser.UserID
            End If
            inv.UserName = Nothing
            inv.TempCustomerName = Nothing
            inv.TempPhone = Nothing
            inv.TempAddress = Nothing
            inv.TempDeliveryDate = Nothing
            inv.TempDeliveryTime = Nothing
            inv.ClearDeliveryInfo = False
            inv.Notes = BuildCopiedDocumentNotes($"منسوخة من فاتورة رقم #{sourceInvId}", inv.Notes)

            For Each d In _allInvoiceDetails
                d.DetID = 0
                d.InvID = 0
            Next
        End Sub
    End Class
End Namespace
