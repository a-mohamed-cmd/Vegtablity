Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports System.Windows.Input
Imports Vegtablity.Helpers
Imports System.Linq

Namespace ViewModels
    Public Class QuoteViewModel
        Inherits BaseViewModel

        Private ReadOnly _quoteService As QuoteService
        Private ReadOnly _partnerService As PartnerService
        Private ReadOnly _productService As ProductService
        Private _isUpdatingDetail As Boolean = False

        Public Property AllPartners As List(Of Partner)                         ' المصدر الكامل
        
        Private _filteredPartners As ObservableCollection(Of Partner)
        Public Property FilteredPartners As ObservableCollection(Of Partner)     ' المعروض في الـ ComboBox
            Get
                Return _filteredPartners
            End Get
            Set(value As ObservableCollection(Of Partner))
                SetProperty(_filteredPartners, value)
            End Set
        End Property

        Public Property Products As ObservableCollection(Of Product)

        Private _filteredQuoteItems As New ObservableCollection(Of QuoteDetail)()
        ''' <summary>قائمة الأصناف الموجودة حالياً داخل عرض السعر للبحث السريع والتنقل الفوري دون التأثير على القائمة الأصلية</summary>
        Public Property FilteredQuoteItems As ObservableCollection(Of QuoteDetail)
            Get
                Return _filteredQuoteItems
            End Get
            Set(value As ObservableCollection(Of QuoteDetail))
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

        Public Event RequestSnackbar As Action(Of String)
        Public Event InvoiceLoaded(partnerID As Integer?, partnerName As String)
        Public Event FocusQuoteItemRequested(item As QuoteDetail)

        Private _currentQuote As QuoteHeader
        Public Property CurrentQuote As QuoteHeader
            Get
                Return _currentQuote
            End Get
            Set(value As QuoteHeader)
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

        Private _canCopyCustomerQuote As Boolean = False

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
                Return _canCopyCustomerQuote AndAlso CurrentQuote IsNot Nothing AndAlso CurrentQuote.QuoteID > 0
            End Get
        End Property

        Private Sub NotifyActionButtonStates()
            OnPropertyChanged(NameOf(CanShowAddButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowExportButtons))
            OnPropertyChanged(NameOf(CanShowImportButtons))
            OnPropertyChanged(NameOf(CanShowCopyButton))
            System.Windows.Input.CommandManager.InvalidateRequerySuggested()
        End Sub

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
                If CurrentQuote.ExpiryDate.HasValue Then
                    ExpiryDateText = CurrentQuote.ExpiryDate.Value.ToString("dd/MM/yyyy")
                Else
                    ExpiryDateText = ""
                End If
            End If
        End Sub

        ''' <summary>فلترة قائمة الشركاء محلياً في الذاكرة بحسب نص البحث دون استعلام قاعدة البيانات مع كل حرف</summary>
        Public Sub ApplyPartnerFilter(Optional searchText As String = "")
            Try
                If AllPartners Is Nothing Then
                    Dim settingsSvc As New Vegtablity.Services.SettingsService()
                    Dim compInfo = settingsSvc.GetCompanyInfo()
                    Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)
                    AllPartners = If(isUnified, _partnerService.SearchAllPartners(""), _partnerService.GetAllPartners("Customer"))
                End If

                FilteredPartners = New ObservableCollection(Of Partner)(Services.PartnerService.FilterPartners(AllPartners, searchText))
                OnPropertyChanged(NameOf(FilteredPartners))
            Catch
            End Try
        End Sub

        Public Property SaveCommand As ICommand
        Public Property NewCommand As ICommand
        Public Property AddItemCommand As ICommand
        Public Property RemoveItemCommand As ICommand
        Public Property EditQuoteCommand As ICommand
        
        Public Property NextProductPageCommand As ICommand
        Public Property PrevProductPageCommand As ICommand
        Public Property NextDetailsPageCommand As ICommand
        Public Property PrevDetailsPageCommand As ICommand
        Public Property AddItemByBarcodeCommand As ICommand
        Public Property ExportCsvCommand As ICommand
        Public Property ExportPdfCommand As ICommand
        Public Property ImportFromExcelCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property CopyQuoteCommand As ICommand
        
        ' --- Pagination ---
        Private Const PAGE_SIZE As Integer = 20
        
        ' Products Pagination
        Private _productPage As Integer = 0
        Private _productTotalCount As Integer = 0
        Private _selectedProductsMap As New Dictionary(Of Integer, Product)()
        
        ' Details Pagination
        Private _detailsPage As Integer = 0
        Private _detailsTotalCount As Integer = 0

        ' Master list for the current quote to preserve items across pages
        Private _allQuoteDetails As New ObservableCollection(Of QuoteDetail)()

        Public Property ProductPage As Integer
            Get
                Return _productPage
            End Get
            Set(value As Integer)
                SetProperty(_productPage, value)
                UpdateProductPagination()
                OnPropertyChanged(NameOf(ProductPageLabel))
                OnPropertyChanged(NameOf(CanGoNextProduct))
                OnPropertyChanged(NameOf(CanGoPrevProduct))
            End Set
        End Property

        Public ReadOnly Property ProductTotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(CDbl(_productTotalCount) / PAGE_SIZE)))
            End Get
        End Property

        Public ReadOnly Property ProductPageLabel As String
            Get
                Return $"صفحة {ProductPage + 1} من {ProductTotalPages}"
            End Get
        End Property

        Public ReadOnly Property ProductTotalCount As Integer
            Get
                Return _productTotalCount
            End Get
        End Property

        Public ReadOnly Property CanGoNextProduct As Boolean
            Get
                Return ProductPage < ProductTotalPages - 1
            End Get
        End Property

        Public ReadOnly Property CanGoPrevProduct As Boolean
            Get
                Return ProductPage > 0
            End Get
        End Property

        ' Details Properties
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
                Return $"صفحة {DetailsPage + 1} من {DetailsTotalPages}"
            End Get
        End Property

        Public ReadOnly Property DetailsTotalCount As Integer
            Get
                Return _detailsTotalCount
            End Get
        End Property

        Public ReadOnly Property CanGoNextDetails As Boolean
            Get
                If CurrentQuote Is Nothing Then Return False
                Return DetailsPage < DetailsTotalPages - 1
            End Get
        End Property

        Public ReadOnly Property CanGoPrevDetails As Boolean
            Get
                Return DetailsPage > 0
            End Get
        End Property

        Private _barcodeSearch As String = ""
        Public Property BarcodeSearch As String
            Get
                Return _barcodeSearch
            End Get
            Set(value As String)
                SetProperty(_barcodeSearch, value)
            End Set
        End Property

        Public Sub New()
            If System.ComponentModel.DesignerProperties.GetIsInDesignMode(New System.Windows.DependencyObject()) Then
                Return
            End If

            _quoteService = New QuoteService()
            _partnerService = New PartnerService()
            _productService = New ProductService()

            AllPartners = New List(Of Partner)()
            FilteredPartners = New ObservableCollection(Of Partner)()
            Products = New ObservableCollection(Of Product)()

            SaveCommand = New RelayCommand(AddressOf ExecuteSave, AddressOf CanExecuteSave)
            NewCommand = New RelayCommand(AddressOf ExecuteNew)
            AddItemCommand = New RelayCommand(AddressOf ExecuteAddItem)
            RemoveItemCommand = New RelayCommand(AddressOf ExecuteRemoveItem, AddressOf CanExecuteRemoveItem)
            EditQuoteCommand = New RelayCommand(AddressOf ExecuteEditQuote)
            AddItemByBarcodeCommand = New RelayCommand(AddressOf ExecuteAddItemByBarcode)
            ExportCsvCommand = New RelayCommand(AddressOf ExecuteExportCsv, AddressOf CanExport)
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, AddressOf CanExport)
            ImportFromExcelCommand = New RelayCommand(AddressOf ExecuteImportFromExcel)
            DownloadTemplateCommand = New RelayCommand(AddressOf ExecuteDownloadTemplate)
            CopyQuoteCommand = New RelayCommand(AddressOf ExecuteCopyQuote, Function(p) CanShowCopyButton)
            
            NextProductPageCommand = New RelayCommand(Sub() ProductPage += 1, Function() CanGoNextProduct)
            PrevProductPageCommand = New RelayCommand(Sub() ProductPage -= 1, Function() CanGoPrevProduct)

            NextDetailsPageCommand = New RelayCommand(Sub() DetailsPage += 1, Function() CanGoNextDetails)
            PrevDetailsPageCommand = New RelayCommand(Sub() DetailsPage -= 1, Function() CanGoPrevDetails)

            LoadLookups()
            LoadPermissions("Quotes")
            Try
                Dim compInfo = New Services.SettingsService().GetCompanyInfo()
                Dim isCopyEnabled = (compInfo IsNot Nothing AndAlso compInfo.EnableQuoteCopy)
                If Services.Session.CurrentUser IsNot Nothing Then
                    Dim copyPerm = New Services.PermissionService().GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "QuotesCopy")
                    _canCopyCustomerQuote = Services.PermissionService.CanCopyDocument(isCopyEnabled, copyPerm, CurrentPermissions)
                Else
                    _canCopyCustomerQuote = False
                End If
            Catch
                _canCopyCustomerQuote = False
            End Try
            NotifyActionButtonStates()
            ExecuteNew(Nothing)
        End Sub

        Private Sub LoadLookups()
            Dim settingsSvc As New SettingsService()
            Dim compInfo = settingsSvc.GetCompanyInfo()
            Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)

            Dim partnerList As List(Of Partner)
            If isUnified Then
                partnerList = _partnerService.SearchAllPartners("")
            Else
                partnerList = _partnerService.GetAllPartners("Customer")
            End If

            AllPartners = New List(Of Partner)(partnerList)
            FilteredPartners = New ObservableCollection(Of Partner)(partnerList)
            OnPropertyChanged(NameOf(FilteredPartners))

            ' ✅ تحميل جميع الأصناف مرة واحدة في الذاكرة — بدون استدعاء DB عند كل تغيير
            Try
                Dim allProducts = _productService.GetProductsForSales()
                Products = New ObservableCollection(Of Product)(allProducts)
                OnPropertyChanged(NameOf(Products))
            Catch
            End Try
        End Sub

        Private _productFilter As String = ""
        Public Property ProductFilter As String
            Get
                Return _productFilter
            End Get
            Set(value As String)
                If SetProperty(_productFilter, value) Then
                    ProductPage = 0
                    UpdateProductPagination()
                End If
            End Set
        End Property

        Public Function GlobalFindProduct(term As String) As Product
            If String.IsNullOrWhiteSpace(term) Then Return Nothing
            Return _productService.GetProductByBarcode(term)
        End Function

        Public Sub SearchProducts(term As String)
            ProductFilter = term
        End Sub

        Private Sub UpdateProductPagination()
            Dim allMatching As List(Of Product)
            If Not String.IsNullOrWhiteSpace(ProductFilter) Then
                ' Logic changed to strict Barcode lookup as requested
                Dim found = _productService.GetProductByBarcode(ProductFilter)
                allMatching = New List(Of Product)()
                If found IsNot Nothing Then
                    allMatching.Add(found)
                End If
            Else
                ' Stop loading all products into memory for performance
                ' Only show products that are already in the quote to ensure dropdown visibility
                allMatching = New List(Of Product)()
            End If

            _productTotalCount = allMatching.Count
            
            ' Ensure we don't exceed page limits after a filter change
            If ProductPage >= ProductTotalPages AndAlso ProductTotalPages > 0 Then
                _productPage = ProductTotalPages - 1
            End If

            Dim pagedData = allMatching.Skip(ProductPage * PAGE_SIZE).Take(PAGE_SIZE).ToList()
            
            ' Which IDs are currently in use?
            Dim usedIds As New HashSet(Of Integer)()
            If CurrentQuote IsNot Nothing AndAlso CurrentQuote.Details IsNot Nothing Then
                For Each d In CurrentQuote.Details
                    If d.ProductID > 0 Then 
                        usedIds.Add(d.ProductID)
                    End If
                Next
            End If
            
            Products.Clear()
            ' 1. Add page items
            For Each p In pagedData
                Products.Add(p)
                usedIds.Remove(p.ProductID) ' Mark as added
                ' Cache for detail lookup/preservation
                If Not _selectedProductsMap.ContainsKey(p.ProductID) Then
                    _selectedProductsMap(p.ProductID) = p
                End If
            Next
            
            ' 2. Add remaining used items from cache (to avoid blank ComboBoxes)
            For Each id In usedIds
                If _selectedProductsMap.ContainsKey(id) Then
                    Products.Add(_selectedProductsMap(id))
                End If
            Next
            
            OnPropertyChanged(NameOf(Products))
            OnPropertyChanged(NameOf(ProductTotalCount))
            OnPropertyChanged(NameOf(ProductTotalPages))
            OnPropertyChanged(NameOf(ProductPageLabel))
            OnPropertyChanged(NameOf(CanGoNextProduct))
            OnPropertyChanged(NameOf(CanGoPrevProduct))
        End Sub

        Private Sub ExecuteNew(parameter As Object)
            CurrentQuote = New QuoteHeader() With {
                .QuoteDate = DateTime.Now,
                .ExpiryDate = DateTime.Now.AddMonths(1),
                .IsActive = True,
                .Details = New ObservableCollection(Of QuoteDetail)()
            }
            SyncDateText()
            _allQuoteDetails.Clear()
            ApplyQuoteItemFilter("")
            RaiseEvent InvoiceLoaded(Nothing, Nothing)
        End Sub

        ''' <summary>
        ''' تصفية أصناف عرض السعر الحالية في الذاكرة لأداة البحث السريع دون المساس بـ _allQuoteDetails
        ''' </summary>
        Public Sub ApplyQuoteItemFilter(Optional searchText As String = "")
            If _allQuoteDetails Is Nothing Then Return
            Dim validItems = _allQuoteDetails.Where(Function(d) d.ProductID > 0 OrElse Not String.IsNullOrWhiteSpace(d.ProductName) OrElse Not String.IsNullOrWhiteSpace(d.Barcode))
            If Not String.IsNullOrWhiteSpace(searchText) Then
                Dim lower = searchText.Trim().ToLower()
                validItems = validItems.Where(Function(d) (d.ProductName IsNot Nothing AndAlso d.ProductName.ToLower().Contains(lower)) OrElse
                                                          (d.Barcode IsNot Nothing AndAlso d.Barcode.ToLower().Contains(lower)))
            End If
            FilteredQuoteItems = New ObservableCollection(Of QuoteDetail)(validItems.ToList())
            OnPropertyChanged(NameOf(FilteredQuoteItems))
        End Sub

        ''' <summary>
        ''' الانتقال الفوري لصفحة الصنف المحدد من أداة البحث السريع وتحديده للتعديل مع الحفاظ الكامل على جميع الأصناف
        ''' </summary>
        Public Sub SelectQuoteItemForEdit(item As QuoteDetail)
            If item Is Nothing OrElse _allQuoteDetails Is Nothing Then Return
            Dim idx = _allQuoteDetails.IndexOf(item)
            If idx < 0 AndAlso item.ProductID > 0 Then
                Dim fallback = _allQuoteDetails.FirstOrDefault(Function(d) d.ProductID = item.ProductID)
                If fallback IsNot Nothing Then
                    item = fallback
                    idx = _allQuoteDetails.IndexOf(fallback)
                End If
            End If
            If idx < 0 Then Return

            Dim targetPage = idx \ PAGE_SIZE
            If DetailsPage <> targetPage Then
                DetailsPage = targetPage
            End If

            RaiseEvent FocusQuoteItemRequested(item)
        End Sub

        Private Sub UpdateDetailsPagination()
            If CurrentQuote Is Nothing Then Return
            
            Try
                _detailsTotalCount = _allQuoteDetails.Count
                
                Dim skip = DetailsPage * PAGE_SIZE
                Dim pageItems = _allQuoteDetails.Skip(skip).Take(PAGE_SIZE).ToList()
                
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
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "خطأ في تحديث صفحات العرض", "QuoteViewModel")
            End Try
        End Sub

        Private Sub ExecuteEditQuote(parameter As Object)
            Dim q = TryCast(parameter, QuoteHeader)
            If q IsNot Nothing Then
                Try
                    ' Ensure PartnerName is populated if missing
                    If String.IsNullOrEmpty(q.PartnerName) AndAlso q.PartnerID > 0 Then
                        Dim partner = AllPartners.FirstOrDefault(Function(p) p.PartnerID = q.PartnerID)
                        If partner IsNot Nothing Then
                            q.PartnerName = partner.PartnerName
                        Else
                            Dim pDb = _partnerService.GetPartnerByID(q.PartnerID)
                            If pDb IsNot Nothing Then q.PartnerName = pDb.PartnerName
                        End If
                    End If

                    ' Initial load of ALL items to ensure no data is lost during pagination/saving
                    _detailsPage = 0
                    Dim paged = _quoteService.GetQuoteDetails(q.QuoteID, 1, 10000) ' Fetch all
                    _detailsTotalCount = paged.Data.Count
                    
                    _allQuoteDetails.Clear()
                    For Each d In paged.Data
                        If Not _selectedProductsMap.ContainsKey(d.ProductID) Then
                            Dim prodRes = _productService.GetProductsPaged(1, 1, d.ProductID.ToString())
                            Dim prod = prodRes.Data.FirstOrDefault(Function(x) x.ProductID = d.ProductID)
                            If prod IsNot Nothing Then _selectedProductsMap(d.ProductID) = prod
                        End If
                        
                        AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                        _allQuoteDetails.Add(d)
                    Next
                    
                    CurrentQuote = q
                    SyncDateText()
                    UpdateDetailsPagination()
                    ApplyQuoteItemFilter("")
                    
                    OnPropertyChanged(NameOf(DetailsPage))
                    OnPropertyChanged(NameOf(DetailsPageLabel))
                    OnPropertyChanged(NameOf(CanGoNextDetails))
                    OnPropertyChanged(NameOf(CanGoPrevDetails))

                    ' أبلغ الواجهة بتحميل البيانات
                    RaiseEvent InvoiceLoaded(CurrentQuote.PartnerID, CurrentQuote.PartnerName)
                Catch ex As Exception
                    Errors.SnapMessageService.ShowError(ex, "تعذر تحميل تفاصيل العرض", "QuoteViewModel")
                End Try
            End If
        End Sub

        ''' <summary>
        ''' Public entry-point called by PartnersPage code-behind after navigating here.
        ''' Loads the given QuoteHeader for editing, exactly like double-clicking in the history grid.
        ''' </summary>
        Public Sub LoadQuoteForEditing(q As QuoteHeader)
            ExecuteEditQuote(q)
        End Sub

        Private Sub OnQuotePropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            NotifyActionButtonStates()
        End Sub

        Private Function CanExecuteSave(parameter As Object) As Boolean
            If CurrentQuote Is Nothing Then Return False
            If CurrentPermissions Is Nothing Then Return False
            If CurrentQuote.QuoteID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
            If CurrentQuote.QuoteID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False
            If CurrentQuote.PartnerID <= 0 Then Return False
            If _allQuoteDetails Is Nothing OrElse Not _allQuoteDetails.Any(Function(d) d.ProductID > 0) Then Return False
            Return True
        End Function

        Private Sub ExecuteSave(parameter As Object)
            Try
                ' Clean empty rows
                Dim emptyRows = _allQuoteDetails.Where(Function(d) d.ProductID = 0).ToList()
                For Each row In emptyRows
                    _allQuoteDetails.Remove(row)
                Next

                If _allQuoteDetails.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Quotes.AtLeastOneSalesItem, "تحذير")
                    Return
                End If

                CurrentQuote.Details = New ObservableCollection(Of QuoteDetail)(_allQuoteDetails)
                _quoteService.SaveQuote(CurrentQuote)
                RaiseEvent RequestSnackbar(Errors.SystemMessages.Quotes.SalesQuoteSaved)
                ExecuteNew(Nothing)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Quotes.SalesQuoteSaveError)
            End Try
        End Sub

        Private Function CanExport(parameter As Object) As Boolean
            If CurrentPermissions Is Nothing OrElse Not CurrentPermissions.CanPrint Then Return False
            Return CurrentQuote IsNot Nothing AndAlso
                   _allQuoteDetails IsNot Nothing AndAlso
                   _allQuoteDetails.Any(Function(d) d.ProductID > 0)
        End Function

        Private Function GetCurrentCustomerName() As String
            Dim partner = FilteredPartners.FirstOrDefault(Function(c) c.PartnerID = CurrentQuote.PartnerID)
            If partner Is Nothing Then partner = AllPartners.FirstOrDefault(Function(c) c.PartnerID = CurrentQuote.PartnerID)
            Return If(partner IsNot Nothing, partner.PartnerName, "عميل")
        End Function

        Private Sub ExecuteExportCsv(parameter As Object)
            If CurrentQuote Is Nothing OrElse _allQuoteDetails Is Nothing Then Return
            CurrentQuote.Details = New ObservableCollection(Of QuoteDetail)(_allQuoteDetails)
            ReportExporter.ExportQuoteToCsv(CurrentQuote, GetCurrentCustomerName())
            UpdateDetailsPagination()
        End Sub

        Private Sub ExecuteExportPdf(parameter As Object)
            If CurrentQuote Is Nothing OrElse _allQuoteDetails Is Nothing Then Return
            CurrentQuote.Details = New ObservableCollection(Of QuoteDetail)(_allQuoteDetails)
            ReportExporter.ExportQuoteToPdf(CurrentQuote, GetCurrentCustomerName())
            UpdateDetailsPagination()
        End Sub

        Private Sub ExecuteCopyQuote(parameter As Object)
            CopyCurrentQuoteAsNew()
        End Sub

        ''' <summary>تحويل عرض سعر العميل المفتوح في الذاكرة إلى عرض جديد دون المساس بالعرض الأصلي</summary>
        Public Sub CopyCurrentQuoteAsNew()
            If Not CanShowCopyButton Then Return
            Dim sourceQuoteId = CurrentQuote.QuoteID
            CurrentQuote.QuoteID = 0
            CurrentQuote.QuoteDate = DateTime.Now
            CurrentQuote.ExpiryDate = DateTime.Now.AddMonths(1)
            CurrentQuote.IsActive = True
            CurrentQuote.Notes = BaseInvoiceViewModel.BuildCopiedDocumentNotes($"منسوخ من عرض سعر رقم #{sourceQuoteId}", CurrentQuote.Notes)

            For Each d In _allQuoteDetails
                d.QuoteDetailID = 0
                d.QuoteID = 0
            Next

            SyncDateText()
            UpdateDetailsPagination()
            ApplyQuoteItemFilter("")
            NotifyActionButtonStates()
            RaiseEvent InvoiceLoaded(CurrentQuote.PartnerID, CurrentQuote.PartnerName)
            RaiseEvent RequestSnackbar($"✅ تم تجهيز نسخة جديدة من عرض سعر العميل رقم #{sourceQuoteId} — راجع البيانات ثم اضغط حفظ.")
        End Sub

        Private Sub ExecuteDownloadTemplate(parameter As Object)
            Helpers.ReportExporter.ExportQuoteTemplate()
        End Sub

        Private Sub ExecuteImportFromExcel(parameter As Object)
            Dim allProductsForImport = _productService.GetProductsForSales()
            Dim imported = Helpers.ReportExporter.ImportQuoteFromExcel(allProductsForImport, _productService)
            If imported Is Nothing Then Return ' user cancelled

            If imported.Count = 0 Then
                Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.Quotes.EmptyImportFile, Errors.SystemMessages.Common.DefaultWarningTitle, "QuoteViewModel")
                Return
            End If

            ' Clear blank placeholder rows first
            Dim emptyRows = _allQuoteDetails.Where(Function(d) d.ProductID = 0 AndAlso Not d.IsUnmatched).ToList()
            For Each row In emptyRows
                _allQuoteDetails.Remove(row)
            Next

            ' Add imported rows with PropertyChanged wired
            Dim unmatchedCount As Integer = 0
            For Each d In imported
                AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                _allQuoteDetails.Add(d)
                If d.IsUnmatched Then unmatchedCount += 1
            Next

            DetailsPage = Math.Max(0, DetailsTotalPages - 1)
            ApplyQuoteItemFilter("")

            Dim matchedCount As Integer = imported.Count - unmatchedCount
            Dim msg As String = $"✅ تم استيراد {imported.Count} صنف من ملف Excel." & vbCrLf &
                               $"🔹 الأصناف المعتمدة: {matchedCount}"
            
            If unmatchedCount > 0 Then
                msg &= vbCrLf & $"⚠️ الأصناف غير المعروفة (باللون الأحمر): {unmatchedCount} — سيتم حذفها يدوياً أو تصحيحها."
            End If
            
            msg &= vbCrLf & $"📊 إجمالي الأصناف في الجدول حالياً: {_allQuoteDetails.Count}"
            
            RaiseEvent RequestSnackbar(msg)
        End Sub

        Private Sub ExecuteAddItem(parameter As Object)
            Dim newItem = New QuoteDetail() With {.QuotedPrice = 0}
            AddHandler newItem.PropertyChanged, AddressOf OnDetailPropertyChanged
            _allQuoteDetails.Add(newItem)
            
            Dim newPage = Math.Max(0, DetailsTotalPages - 1)
            If DetailsPage <> newPage Then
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

            ' Search globally
            Dim found = GlobalFindProduct(BarcodeSearch)

            If found IsNot Nothing Then
                ' Check if already added
                Dim existing = _allQuoteDetails.FirstOrDefault(Function(d) d.ProductID = found.ProductID)
                If existing IsNot Nothing Then
                    RaiseEvent RequestSnackbar($"⚠️ الصنف ({found.ProductName}) مضاف بالفعل في جدول العرض")
                Else
                    ' Cache it
                    _selectedProductsMap(found.ProductID) = found
                    
                    Dim newItem As New QuoteDetail() With {
                        .ProductID = found.ProductID,
                        .ProductName = found.ProductName,
                        .Barcode = found.Barcode,
                        .UnitName = found.UnitName,
                        .QuotedPrice = found.SalePrice
                    }
                    AddHandler newItem.PropertyChanged, AddressOf OnDetailPropertyChanged
                    _allQuoteDetails.Add(newItem)
                    ApplyQuoteItemFilter("")
                    
                    Dim newPage = Math.Max(0, DetailsTotalPages - 1)
                    If DetailsPage <> newPage Then
                        DetailsPage = newPage
                    Else
                        UpdateDetailsPagination()
                    End If
                    RaiseEvent RequestSnackbar($"✅ تمت إضافة الصنف: {found.ProductName}")
                End If
            Else
                RaiseEvent RequestSnackbar($"❌ لم يُعثر على صنف بهذا الكود: {BarcodeSearch}")
            End If

            BarcodeSearch = "" ' Clear search box
        End Sub

        Private Function CanExecuteRemoveItem(parameter As Object) As Boolean
            Dim item = TryCast(parameter, QuoteDetail)
            Return item IsNot Nothing
        End Function

        Private Sub ExecuteRemoveItem(parameter As Object)
            Dim item = TryCast(parameter, QuoteDetail)
            If item IsNot Nothing Then
                RemoveHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
                _allQuoteDetails.Remove(item)
                ApplyQuoteItemFilter("")
                
                If DetailsPage >= DetailsTotalPages AndAlso DetailsPage > 0 Then
                    DetailsPage -= 1
                Else
                    UpdateDetailsPagination()
                End If
            End If
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            Dim detail = CType(sender, QuoteDetail)

            ' ملاحظة: تم حذف معالجة Barcode عمداً — التحميل يتم فقط عند الضغط على Enter في الواجهة

            If e.PropertyName = NameOf(QuoteDetail.ProductID) Then
                ' Default the quote price to the global standard sale price on first select
                Dim prod As Product = Nothing
                If _selectedProductsMap.TryGetValue(detail.ProductID, prod) Then
                    ' Safeguard updates to avoid circular property changes
                    If _isUpdatingDetail Then Return
                    
                    _isUpdatingDetail = True
                    Try
                        detail.QuotedPrice = prod.SalePrice
                        detail.Barcode = prod.Barcode
                        detail.UnitName = prod.UnitName
                        detail.ProductName = prod.ProductName
                    Finally
                        _isUpdatingDetail = False
                    End Try
                End If
            End If
            
            If e.PropertyName = NameOf(QuoteDetail.ProductID) OrElse e.PropertyName = NameOf(QuoteDetail.ProductName) Then
                ApplyQuoteItemFilter("")
            End If

            NotifyActionButtonStates()
        End Sub



    End Class
End Namespace
