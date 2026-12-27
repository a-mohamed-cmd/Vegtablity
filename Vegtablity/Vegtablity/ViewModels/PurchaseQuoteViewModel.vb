Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports System.Linq

Namespace ViewModels
    Public Class PurchaseQuoteViewModel
        Inherits BaseViewModel

        Private ReadOnly _quoteService As New PurchaseQuoteService()
        Private ReadOnly _partnerService As New PartnerService()
        Private ReadOnly _productService As New ProductService()
        Private _isUpdatingDetail As Boolean = False

        ' ── Pagination ─────────────────────────────────────────
        Private Const PAGE_SIZE As Integer = 20

        ' Master list — lives in memory, never cleared between pages
        Private _allDetails As New List(Of PurchaseQuoteDetail)()

        Private _detailsPage As Integer = 0
        Private _detailsTotalCount As Integer = 0

        ' ── Collections ────────────────────────────────────────
        Public Property AllPartners As List(Of Partner)
        Private _filteredPartners As ObservableCollection(Of Partner)
        Public Property FilteredPartners As ObservableCollection(Of Partner)
            Get
                Return _filteredPartners
            End Get
            Set(value As ObservableCollection(Of Partner))
                SetProperty(_filteredPartners, value)
            End Set
        End Property

        ' Loaded ONCE at startup — pagination is pure in-memory (no extra DB calls)
        Public Property Products As ObservableCollection(Of Product)

        Private _filteredQuoteItems As New ObservableCollection(Of PurchaseQuoteDetail)()
        ''' <summary>قائمة الأصناف الموجودة حالياً داخل عرض المشتريات للبحث السريع والتنقل الفوري دون التأثير على القائمة الأصلية</summary>
        Public Property FilteredQuoteItems As ObservableCollection(Of PurchaseQuoteDetail)
            Get
                Return _filteredQuoteItems
            End Get
            Set(value As ObservableCollection(Of PurchaseQuoteDetail))
                SetProperty(_filteredQuoteItems, value)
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

        ' ── Events ─────────────────────────────────────────────
        Public Event RequestSnackbar As Action(Of String)
        Public Event InvoiceLoaded(partnerID As Integer?, partnerName As String)
        Public Event DetailsRefreshed As Action   ' triggers fade animation in View
        Public Event FocusQuoteItemRequested(item As PurchaseQuoteDetail)

        ' ── Date Texts ─────────────────────────────────────────
        Private _quoteDateText As String
        Public Property QuoteDateText As String
            Get
                Return _quoteDateText
            End Get
            Set(value As String)
                SetProperty(_quoteDateText, value)
            End Set
        End Property

        Private _expiryDateText As String
        Public Property ExpiryDateText As String
            Get
                Return _expiryDateText
            End Get
            Set(value As String)
                SetProperty(_expiryDateText, value)
            End Set
        End Property

        Public Sub SyncDateText()
            If CurrentQuote IsNot Nothing Then
                QuoteDateText = CurrentQuote.QuoteDate.ToString("dd/MM/yyyy")
                ExpiryDateText = If(CurrentQuote.ExpiryDate.HasValue,
                                    CurrentQuote.ExpiryDate.Value.ToString("dd/MM/yyyy"), "")
            End If
        End Sub

        ' ── Current Quote ───────────────────────────────────────
        Private _currentQuote As PurchaseQuoteHeader
        Public Property CurrentQuote As PurchaseQuoteHeader
            Get
                Return _currentQuote
            End Get
            Set(value As PurchaseQuoteHeader)
                If _currentQuote IsNot Nothing Then
                    RemoveHandler _currentQuote.PropertyChanged, AddressOf OnQuotePropertyChanged
                End If
                SetProperty(_currentQuote, value)
                If _currentQuote IsNot Nothing Then
                    AddHandler _currentQuote.PropertyChanged, AddressOf OnQuotePropertyChanged
                End If
                NotifyActionButtonStates()
            End Set
        End Property

        Private _canCopySupplierQuote As Boolean = False

        Public ReadOnly Property CanShowAddButton As Boolean
            Get
                Return CurrentPermissions IsNot Nothing AndAlso CurrentPermissions.CanAdd
            End Get
        End Property

        Public ReadOnly Property CanShowSaveButton As Boolean
            Get
                Return CanExecuteSave(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowExportButtons As Boolean
            Get
                Return CanExport(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowImportButtons As Boolean
            Get
                Return CurrentPermissions IsNot Nothing AndAlso CurrentPermissions.CanAdd
            End Get
        End Property

        Public ReadOnly Property CanShowCopyButton As Boolean
            Get
                Return _canCopySupplierQuote AndAlso CurrentQuote IsNot Nothing AndAlso CurrentQuote.PurchaseQuoteID > 0
            End Get
        End Property

        Private Sub NotifyActionButtonStates()
            OnPropertyChanged(NameOf(CanShowAddButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowExportButtons))
            OnPropertyChanged(NameOf(CanShowImportButtons))
            OnPropertyChanged(NameOf(CanShowCopyButton))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        ' ── Commands ───────────────────────────────────────────
        Public Property SaveCommand As ICommand
        Public Property NewCommand As ICommand
        Public Property AddItemCommand As ICommand
        Public Property RemoveItemCommand As ICommand
        Public Property EditQuoteCommand As ICommand
        Public Property AddItemByBarcodeCommand As ICommand
        Public Property NextDetailsPageCommand As ICommand
        Public Property PrevDetailsPageCommand As ICommand
        Public Property ExportCsvCommand As ICommand
        Public Property ExportPdfCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property ImportFromExcelCommand As ICommand
        Public Property CopyQuoteCommand As ICommand

        ' ── Barcode Search ─────────────────────────────────────
        Private _barcodeSearch As String = ""
        Public Property BarcodeSearch As String
            Get
                Return _barcodeSearch
            End Get
            Set(value As String)
                SetProperty(_barcodeSearch, value)
            End Set
        End Property

        ' ── Details Pagination Properties ──────────────────────
        Public Property DetailsPage As Integer
            Get
                Return _detailsPage
            End Get
            Set(value As Integer)
                SetProperty(_detailsPage, value)
                UpdateDetailsPagination()
                OnPropertyChanged(NameOf(DetailsPageLabel))
                OnPropertyChanged(NameOf(CanGoNextDetails))
                OnPropertyChanged(NameOf(CanGoPrevDetails))
            End Set
        End Property

        Public ReadOnly Property DetailsTotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(CDbl(_detailsTotalCount) / PAGE_SIZE)))
            End Get
        End Property

        Public ReadOnly Property DetailsPageLabel As String
            Get
                Return $"صفحة {_detailsPage + 1} من {DetailsTotalPages}"
            End Get
        End Property

        Public ReadOnly Property DetailsTotalCount As Integer
            Get
                Return _detailsTotalCount
            End Get
        End Property

        Public ReadOnly Property CanGoNextDetails As Boolean
            Get
                Return _detailsPage < DetailsTotalPages - 1
            End Get
        End Property

        Public ReadOnly Property CanGoPrevDetails As Boolean
            Get
                Return _detailsPage > 0
            End Get
        End Property

        ' ── Constructor ────────────────────────────────────────
        Public Sub New()
            If System.ComponentModel.DesignerProperties.GetIsInDesignMode(New System.Windows.DependencyObject()) Then
                Return
            End If

            FilteredPartners = New ObservableCollection(Of Partner)()
            Products = New ObservableCollection(Of Product)()

            SaveCommand = New RelayCommand(AddressOf ExecuteSave, AddressOf CanExecuteSave)
            NewCommand = New RelayCommand(AddressOf ExecuteNew)
            AddItemCommand = New RelayCommand(AddressOf ExecuteAddItem)
            RemoveItemCommand = New RelayCommand(AddressOf ExecuteRemoveItem, AddressOf CanExecuteRemoveItem)
            EditQuoteCommand = New RelayCommand(AddressOf ExecuteEditQuote)
            AddItemByBarcodeCommand = New RelayCommand(AddressOf ExecuteAddItemByBarcode)
            NextDetailsPageCommand = New RelayCommand(Sub() DetailsPage += 1, Function() CanGoNextDetails)
            PrevDetailsPageCommand = New RelayCommand(Sub() DetailsPage -= 1, Function() CanGoPrevDetails)
            ExportCsvCommand = New RelayCommand(AddressOf ExecuteExportCsv, AddressOf CanExport)
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, AddressOf CanExport)
            DownloadTemplateCommand = New RelayCommand(AddressOf ExecuteDownloadTemplate)
            ImportFromExcelCommand = New RelayCommand(AddressOf ExecuteImportFromExcel)
            CopyQuoteCommand = New RelayCommand(AddressOf ExecuteCopyQuote, Function(p) CanShowCopyButton)

            ' Load all lookups ONCE — products stay in memory
            LoadLookups()
            LoadPermissions("PurchaseQuotes")
            Try
                Dim compInfo = New Services.SettingsService().GetCompanyInfo()
                Dim isCopyEnabled = (compInfo IsNot Nothing AndAlso compInfo.EnableQuoteCopy)
                If Services.Session.CurrentUser IsNot Nothing Then
                    Dim copyPerm = New Services.PermissionService().GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "PurchaseQuotesCopy")
                    _canCopySupplierQuote = Services.PermissionService.CanCopyDocument(isCopyEnabled, copyPerm, CurrentPermissions)
                Else
                    _canCopySupplierQuote = False
                End If
            Catch
                _canCopySupplierQuote = False
            End Try
            NotifyActionButtonStates()
            ExecuteNew(Nothing)
        End Sub

        ' ── LoadLookups: single DB call at startup ──────────────
        Private Sub LoadLookups()
            Try
                Dim settingsSvc As New Services.SettingsService()
                Dim compInfo = settingsSvc.GetCompanyInfo()
                Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)

                Dim results As System.Collections.Generic.List(Of Partner)
                If isUnified Then
                    results = _partnerService.SearchAllPartners("")
                Else
                    results = _partnerService.GetAllPartners("Supplier")
                End If
                AllPartners = New List(Of Partner)(results)
                FilteredPartners = New ObservableCollection(Of Partner)(results)

                ' ✅ تحميل الأصناف مرة واحدة فقط — لا استدعاء DB عند التنقل بين الصفحات
                Dim allProducts = _productService.GetProductsForPurchase()
                Products = New ObservableCollection(Of Product)(allProducts)
            Catch
            End Try
        End Sub

        ''' <summary>فلترة قائمة الشركاء محلياً في الذاكرة بحسب نص البحث دون استعلام قاعدة البيانات مع كل حرف</summary>
        Public Sub ApplyPartnerFilter(Optional searchText As String = "")
            Try
                If AllPartners Is Nothing Then
                    Dim settingsSvc As New Services.SettingsService()
                    Dim compInfo = settingsSvc.GetCompanyInfo()
                    Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)
                    AllPartners = If(isUnified, _partnerService.SearchAllPartners(""), _partnerService.GetAllPartners("Supplier"))
                End If

                FilteredPartners = New ObservableCollection(Of Partner)(Services.PartnerService.FilterPartners(AllPartners, searchText))
                OnPropertyChanged(NameOf(FilteredPartners))
            Catch
            End Try
        End Sub

        ' ── UpdateDetailsPagination: pure in-memory slicing ────
        Private Sub UpdateDetailsPagination()
            If CurrentQuote Is Nothing Then Return

            _detailsTotalCount = _allDetails.Count

            ' Guard page bounds
            If _detailsPage >= DetailsTotalPages AndAlso DetailsTotalPages > 0 Then
                _detailsPage = DetailsTotalPages - 1
            End If

            Dim skip = _detailsPage * PAGE_SIZE
            Dim pageItems = _allDetails.Skip(skip).Take(PAGE_SIZE).ToList()

            CurrentQuote.Details.Clear()
            For Each d In pageItems
                CurrentQuote.Details.Add(d)
            Next

            OnPropertyChanged(NameOf(DetailsTotalPages))
            OnPropertyChanged(NameOf(DetailsPageLabel))
            OnPropertyChanged(NameOf(CanGoNextDetails))
            OnPropertyChanged(NameOf(CanGoPrevDetails))
            OnPropertyChanged(NameOf(DetailsTotalCount))
            NotifyActionButtonStates()

            ' Notify View to play fade animation
            RaiseEvent DetailsRefreshed()
        End Sub

        ' ── Commands Implementation ─────────────────────────────
        Private Sub ExecuteNew(parameter As Object)
            _allDetails.Clear()
            CurrentQuote = New PurchaseQuoteHeader() With {
                .QuoteDate = DateTime.Now,
                .Details = New ObservableCollection(Of PurchaseQuoteDetail)()
            }
            _detailsPage = 0
            _detailsTotalCount = 0
            UpdateDetailsPagination()
            ApplyQuoteItemFilter("")
            SyncDateText()
            RaiseEvent InvoiceLoaded(Nothing, Nothing)
        End Sub

        ''' <summary>
        ''' تصفية أصناف عرض المشتريات الحالية في الذاكرة لأداة البحث السريع دون المساس بـ _allDetails
        ''' </summary>
        Public Sub ApplyQuoteItemFilter(Optional searchText As String = "")
            If _allDetails Is Nothing Then Return
            Dim validItems = _allDetails.Where(Function(d) d.ProductID > 0 OrElse Not String.IsNullOrWhiteSpace(d.ProductName) OrElse Not String.IsNullOrWhiteSpace(d.Barcode))
            If Not String.IsNullOrWhiteSpace(searchText) Then
                Dim lower = searchText.Trim().ToLower()
                validItems = validItems.Where(Function(d) (d.ProductName IsNot Nothing AndAlso d.ProductName.ToLower().Contains(lower)) OrElse
                                                          (d.Barcode IsNot Nothing AndAlso d.Barcode.ToLower().Contains(lower)))
            End If
            FilteredQuoteItems = New ObservableCollection(Of PurchaseQuoteDetail)(validItems.ToList())
            OnPropertyChanged(NameOf(FilteredQuoteItems))
        End Sub

        ''' <summary>
        ''' الانتقال الفوري لصفحة الصنف المحدد من أداة البحث السريع وتحديده للتعديل مع الحفاظ الكامل على جميع الأصناف
        ''' </summary>
        Public Sub SelectQuoteItemForEdit(item As PurchaseQuoteDetail)
            If item Is Nothing OrElse _allDetails Is Nothing Then Return
            Dim idx = _allDetails.IndexOf(item)
            If idx < 0 AndAlso item.ProductID > 0 Then
                Dim fallback = _allDetails.FirstOrDefault(Function(d) d.ProductID = item.ProductID)
                If fallback IsNot Nothing Then
                    item = fallback
                    idx = _allDetails.IndexOf(fallback)
                End If
            End If
            If idx < 0 Then Return

            Dim targetPage = idx \ PAGE_SIZE
            If DetailsPage <> targetPage Then
                DetailsPage = targetPage
            End If

            RaiseEvent FocusQuoteItemRequested(item)
        End Sub

        Public Sub LoadQuoteForEditing(q As PurchaseQuoteHeader)
            ExecuteEditQuote(q)
        End Sub

        Private Sub ExecuteEditQuote(parameter As Object)
            Dim q = TryCast(parameter, PurchaseQuoteHeader)
            If q IsNot Nothing Then
                ' Ensure PartnerName is populated if missing
                If String.IsNullOrEmpty(q.PartnerName) AndAlso q.PartnerID > 0 Then
                    Dim partner = FilteredPartners.FirstOrDefault(Function(p) p.PartnerID = q.PartnerID)
                    If partner IsNot Nothing Then
                        q.PartnerName = partner.PartnerName
                    Else
                        Dim pDb = _partnerService.GetPartnerByID(q.PartnerID)
                        If pDb IsNot Nothing Then q.PartnerName = pDb.PartnerName
                    End If
                End If

                _allDetails.Clear()
                
                ' تحميل التفاصيل من قاعدة البيانات باستخدام SP الجديد
                Dim details = _quoteService.GetQuoteDetails(q.PurchaseQuoteID)
                If details IsNot Nothing Then
                    For Each d In details
                        AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                        _allDetails.Add(d)
                    Next
                End If
                
                CurrentQuote = q
                CurrentQuote.Details = New ObservableCollection(Of PurchaseQuoteDetail)()
                _detailsPage = 0
                UpdateDetailsPagination()
                ApplyQuoteItemFilter("")
                SyncDateText()
                RaiseEvent InvoiceLoaded(CurrentQuote.PartnerID, CurrentQuote.PartnerName)
            End If
        End Sub

        Private Sub ExecuteAddItem(parameter As Object)
            Dim newItem = New PurchaseQuoteDetail()
            AddHandler newItem.PropertyChanged, AddressOf OnDetailPropertyChanged
            _allDetails.Add(newItem)

            ' Jump to last page so new row is visible
            Dim newPage = Math.Max(0, DetailsTotalPages - 1)
            If _detailsPage <> newPage Then
                DetailsPage = newPage
            Else
                If CurrentQuote IsNot Nothing AndAlso CurrentQuote.Details IsNot Nothing AndAlso CurrentQuote.Details.Count < PAGE_SIZE Then
                    CurrentQuote.Details.Add(newItem)
                    OnPropertyChanged(NameOf(DetailsTotalPages))
                    OnPropertyChanged(NameOf(DetailsPageLabel))
                    OnPropertyChanged(NameOf(CanGoNextDetails))
                    OnPropertyChanged(NameOf(CanGoPrevDetails))
                Else
                    UpdateDetailsPagination()
                End If
            End If
        End Sub

        Private Sub ExecuteAddItemByBarcode(parameter As Object)
            If String.IsNullOrWhiteSpace(BarcodeSearch) Then Return

            ' Search in-memory first (already loaded at startup)
            Dim found = Products.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso
                                                             p.Barcode.Equals(BarcodeSearch.Trim(), StringComparison.OrdinalIgnoreCase))

            ' Fallback to DB only if not found in memory (e.g. new product added later)
            If found Is Nothing Then
                found = _productService.GetProductByBarcode(BarcodeSearch)
                If found IsNot Nothing Then Products.Add(found) ' cache it
            End If

            If found IsNot Nothing Then
                Dim newItem As New PurchaseQuoteDetail() With {
                    .ProductID = found.ProductID,
                    .Barcode = found.Barcode,
                    .ProductName = found.ProductName,
                    .UnitName = found.UnitName,
                    .UnitPrice = found.PurchasePrice,
                    .Quantity = 1
                }
                AddHandler newItem.PropertyChanged, AddressOf OnDetailPropertyChanged
                _allDetails.Add(newItem)
                ApplyQuoteItemFilter("")

                Dim newPage = Math.Max(0, DetailsTotalPages - 1)
                If _detailsPage <> newPage Then
                    DetailsPage = newPage
                Else
                    UpdateDetailsPagination()
                End If
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Quotes.PurchaseBarcodeAdded(found.ProductName))
            Else
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Quotes.PurchaseBarcodeNotFound(BarcodeSearch))
            End If
            BarcodeSearch = ""
        End Sub

        Private Function CanExecuteRemoveItem(parameter As Object) As Boolean
            Return TryCast(parameter, PurchaseQuoteDetail) IsNot Nothing
        End Function

        Private Sub ExecuteRemoveItem(parameter As Object)
            Dim item = TryCast(parameter, PurchaseQuoteDetail)
            If item IsNot Nothing Then
                RemoveHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
                _allDetails.Remove(item)
                ApplyQuoteItemFilter("")
                If _detailsPage >= DetailsTotalPages AndAlso _detailsPage > 0 Then
                    DetailsPage = _detailsPage - 1
                Else
                    UpdateDetailsPagination()
                End If
            End If
        End Sub

        Private Function CanExecuteSave(parameter As Object) As Boolean
            If CurrentQuote Is Nothing Then Return False
            If CurrentPermissions Is Nothing Then Return False
            If CurrentQuote.PurchaseQuoteID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
            If CurrentQuote.PurchaseQuoteID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False
            Return CurrentQuote.PartnerID > 0 AndAlso
                   _allDetails.Any(Function(d) d.ProductID > 0)
        End Function

        Private Sub ExecuteCopyQuote(parameter As Object)
            CopyCurrentQuoteAsNew()
        End Sub

        ''' <summary>تحويل عرض سعر المورد المفتوح في الذاكرة إلى عرض جديد دون المساس بالعرض الأصلي</summary>
        Public Sub CopyCurrentQuoteAsNew()
            If Not CanShowCopyButton Then Return
            Dim sourceQuoteId = CurrentQuote.PurchaseQuoteID
            CurrentQuote.PurchaseQuoteID = 0
            CurrentQuote.QuoteDate = DateTime.Now
            CurrentQuote.ExpiryDate = DateTime.Now.AddMonths(1)
            CurrentQuote.Notes = BaseInvoiceViewModel.BuildCopiedDocumentNotes($"منسوخ من عرض سعر مورد رقم #{sourceQuoteId}", CurrentQuote.Notes)

            For Each d In _allDetails
                d.DetailID = 0
                d.PurchaseQuoteID = 0
            Next

            SyncDateText()
            UpdateDetailsPagination()
            ApplyQuoteItemFilter("")
            NotifyActionButtonStates()
            RaiseEvent InvoiceLoaded(CurrentQuote.PartnerID, CurrentQuote.PartnerName)
            Helpers.SnackbarService.ShowSuccess($"تم تجهيز نسخة جديدة من عرض سعر المورد رقم #{sourceQuoteId} — راجع البيانات ثم اضغط حفظ.")
        End Sub

        Private Sub ExecuteSave(parameter As Object)
            Try
                Dim finalDetails = _allDetails.Where(Function(d) d.ProductID > 0).ToList()
                If finalDetails.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Quotes.AtLeastOnePurchaseItem, Errors.SystemMessages.Common.DefaultWarningTitle)
                    Return
                End If

                CurrentQuote.Details = New ObservableCollection(Of PurchaseQuoteDetail)(finalDetails)
                Dim id = _quoteService.SaveQuote(CurrentQuote)
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.Quotes.PurchaseQuoteSaved, Errors.SystemMessages.Quotes.PurchaseQuoteSaveTitle)
                ExecuteNew(Nothing)
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Quotes.PurchaseQuoteSaveError, "PurchaseQuoteViewModel.ExecuteSave")
            End Try
        End Sub

        ' ── Property Change Handlers ────────────────────────────
        Private Sub OnQuotePropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            NotifyActionButtonStates()
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If _isUpdatingDetail Then Return

            Dim detail = CType(sender, PurchaseQuoteDetail)

            ' Auto-fill from in-memory Products when ProductID changes (ComboBox selection)
            If e.PropertyName = NameOf(PurchaseQuoteDetail.ProductID) Then
                If detail.ProductID <= 0 Then Return
                Dim prod = Products.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)
                If prod IsNot Nothing Then
                    _isUpdatingDetail = True
                    Try
                        detail.ProductName = prod.ProductName
                        detail.UnitName    = prod.UnitName
                        detail.UnitPrice   = prod.PurchasePrice
                        detail.Barcode     = prod.Barcode
                        If detail.Quantity <= 0 Then detail.Quantity = 1
                    Finally
                        _isUpdatingDetail = False
                    End Try
                End If
            End If

            If e.PropertyName = NameOf(PurchaseQuoteDetail.ProductID) OrElse e.PropertyName = NameOf(PurchaseQuoteDetail.ProductName) Then
                ApplyQuoteItemFilter("")
            End If

            NotifyActionButtonStates()
        End Sub

        ' ── Export/Import Logic ────────────────────────────────
        Private Function CanExport(parameter As Object) As Boolean
            If CurrentPermissions Is Nothing OrElse Not CurrentPermissions.CanPrint Then Return False
            Return CurrentQuote IsNot Nothing AndAlso _allDetails IsNot Nothing AndAlso _allDetails.Any(Function(d) d.ProductID > 0)
        End Function

        Private Function GetCurrentSupplierName() As String
            If CurrentQuote Is Nothing OrElse CurrentQuote.PartnerID = 0 Then Return "مورد"
            Dim partner = FilteredPartners.FirstOrDefault(Function(p) p.PartnerID = CurrentQuote.PartnerID)
            Return If(partner IsNot Nothing, partner.PartnerName, "مورد")
        End Function

        Private Sub ExecuteExportCsv(parameter As Object)
            ' Ensure master details are sync'd to CurrentQuote for exporter
            CurrentQuote.Details = New ObservableCollection(Of PurchaseQuoteDetail)(_allDetails)
            Helpers.ReportExporter.ExportPurchaseQuoteToCsv(CurrentQuote, GetCurrentSupplierName())
            UpdateDetailsPagination()
        End Sub

        Private Sub ExecuteExportPdf(parameter As Object)
            CurrentQuote.Details = New ObservableCollection(Of PurchaseQuoteDetail)(_allDetails)
            Helpers.ReportExporter.ExportPurchaseQuoteToPdf(CurrentQuote, GetCurrentSupplierName())
            UpdateDetailsPagination()
        End Sub

        Private Sub ExecuteDownloadTemplate(parameter As Object)
            Helpers.ReportExporter.ExportPurchaseQuoteTemplate()
        End Sub

        Private Sub ExecuteImportFromExcel(parameter As Object)
            Dim imported = Helpers.ReportExporter.ImportPurchaseQuoteFromExcel(Products, _productService)
            If imported Is Nothing OrElse imported.Count = 0 Then Return

            ' Clear and load imported items
            _allDetails.Clear()
            For Each item In imported
                AddHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
                _allDetails.Add(item)
            Next

            _detailsPage = 0
            UpdateDetailsPagination()
            ApplyQuoteItemFilter("")
            RaiseEvent RequestSnackbar($"✅ تم استيراد {imported.Count} صنف بنجاح!")
        End Sub
    End Class
End Namespace
