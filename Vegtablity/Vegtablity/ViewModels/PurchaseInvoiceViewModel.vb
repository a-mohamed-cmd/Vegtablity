Imports System.Collections.ObjectModel
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports System.Windows.Input
Imports System.Linq
Imports System.ComponentModel
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class PurchaseInvoiceViewModel
        Inherits BaseInvoiceViewModel

        Private ReadOnly _invoiceService As InvoiceService
        Private ReadOnly _partnerService As PartnerService
        Private ReadOnly _productService As ProductService
        Private ReadOnly _warehouseService As WarehouseService
        Private ReadOnly _accountingService As AccountingService
        Private ReadOnly _purchaseQuoteService As PurchaseQuoteService  ' ← عروض أسعار الموردين
        Private ReadOnly _inventoryService As New Services.InventoryService()

        ' --- Collections for UI Dropdowns ---
        Public Property AllPartners As List(Of Partner)          ' المصدر الكامل (لا يتغير)
        Public Property FilteredPartners As ObservableCollection(Of Partner)  ' المعروض في القائمة
        Public Property Warehouses As ObservableCollection(Of Warehouse)
        Public Property FilteredWarehouses As ObservableCollection(Of Warehouse)
        Public Property CashAccounts As ObservableCollection(Of Account)  ' حسابات النقدية (11xx)

        ' --- Partner Search Text ---
        Private _partnerSearchText As String = ""
        Public Property PartnerSearchText As String
            Get
                Return _partnerSearchText
            End Get
            Set(value As String)
                _partnerSearchText = If(value, "")
                OnPropertyChanged(NameOf(PartnerSearchText))
            End Set
        End Property

        ' --- Invoice Date Text (إدخال يدوي مرن) ---
        Private _invDateText As String = ""
        Public Property InvDateText As String
            Get
                Return _invDateText
            End Get
            Set(value As String)
                _invDateText = If(value, "")
                OnPropertyChanged(NameOf(InvDateText))
            End Set
        End Property

        Public Sub SyncDateText()
            If CurrentInvoice IsNot Nothing Then
                InvDateText = CurrentInvoice.InvDate.ToString("dd/MM/yyyy")
            End If
        End Sub

        ''' <summary>فلترة قائمة الشركاء محلياً في الذاكرة بحسب نص البحث دون استعلام قاعدة البيانات مع كل حرف</summary>
        Public Sub ApplyPartnerFilter(Optional searchText As String = "")
            If AllPartners Is Nothing Then
                Dim settingsSvc As New Vegtablity.Services.SettingsService()
                Dim compInfo = settingsSvc.GetCompanyInfo()
                Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)
                AllPartners = If(isUnified, _partnerService.SearchAllPartners(), _partnerService.GetAllPartners("Supplier"))
            End If

            FilteredPartners = New ObservableCollection(Of Partner)(Services.PartnerService.FilterPartners(AllPartners, searchText))
            OnPropertyChanged(NameOf(FilteredPartners))
        End Sub

        ''' <summary>فلترة قائمة المستودعات محلياً بحسب نص البحث</summary>
        Public Sub ApplyWarehouseFilter(Optional searchText As String = "")
            FilteredWarehouses = New ObservableCollection(Of Warehouse)(WarehouseService.FilterWarehouses(Warehouses, searchText))
            OnPropertyChanged(NameOf(FilteredWarehouses))
        End Sub

        ' Event raised to ask the View to show a Snackbar notification
        Public Event RequestSnackbar As Action(Of String)

        ''' <summary>يُطلَق بعد تحميل فاتورة أو إنشاء جديدة لتحديث الـ View (التاريخ + الشريك)</summary>
        Public Event InvoiceLoaded As Action(Of Integer?, String)
        Public Property Products As ObservableCollection(Of Product)

        ' --- Current Invoice Data ---
        Private _currentInvoice As InvoiceHeader
        Public Property CurrentInvoice As InvoiceHeader
            Get
                Return _currentInvoice
            End Get
            Set(value As InvoiceHeader)
                If _currentInvoice IsNot Nothing Then
                    RemoveHandler _currentInvoice.PropertyChanged, AddressOf OnInvoicePropertyChanged
                End If
                SetProperty(_currentInvoice, value)
                If _currentInvoice IsNot Nothing Then
                    AddHandler _currentInvoice.PropertyChanged, AddressOf OnInvoicePropertyChanged
                End If
                ' Notify all derived UI state properties when invoice is replaced (e.g. New Invoice)
                NotifyActionButtonStates()
            End Set
        End Property

        Protected Overrides ReadOnly Property ActiveInvoiceHeader As InvoiceHeader
            Get
                Return _currentInvoice
            End Get
        End Property

        Private _canDeleteFromDashboard As Boolean = False
        Private _canCopyPurchaseInvoice As Boolean = False
        Public ReadOnly Property HasDeleteInvoicePermission As Boolean
            Get
                Return (CurrentPermissions IsNot Nothing AndAlso CurrentPermissions.CanDelete) OrElse _canDeleteFromDashboard
            End Get
        End Property

        Public ReadOnly Property CanShowDeleteButton As Boolean
            Get
                Return HasDeleteInvoicePermission AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.InvID > 0 AndAlso Not IsInvoicePosted
            End Get
        End Property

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

        Public ReadOnly Property CanShowPostButton As Boolean
            Get
                Return CanExecutePost(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowUnpostButton As Boolean
            Get
                Return CanExecuteUnpostInvoice(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowExportPdfButton As Boolean
            Get
                Return CanExecuteExportPdf(Nothing)
            End Get
        End Property

        Public ReadOnly Property CanShowImportButton As Boolean
            Get
                Return CanExecuteImportExcel(Nothing) AndAlso CurrentPermissions IsNot Nothing AndAlso (CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Public ReadOnly Property CanShowDownloadTemplateButton As Boolean
            Get
                Return IsEditAllowed AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentPermissions IsNot Nothing AndAlso (CurrentPermissions.CanAdd OrElse CurrentPermissions.CanEdit)
            End Get
        End Property

        Public ReadOnly Property CanShowCopyButton As Boolean
            Get
                Return _canCopyPurchaseInvoice AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.InvID > 0
            End Get
        End Property

        Private Sub NotifyActionButtonStates()
            OnPropertyChanged(NameOf(IsInvoicePosted))
            OnPropertyChanged(NameOf(IsEditAllowed))
            OnPropertyChanged(NameOf(IsDataGridReadOnly))
            OnPropertyChanged(NameOf(IsPaymentAccountEnabled))
            OnPropertyChanged(NameOf(HasDeleteInvoicePermission))
            OnPropertyChanged(NameOf(CanShowDeleteButton))
            OnPropertyChanged(NameOf(CanShowAddButton))
            OnPropertyChanged(NameOf(CanShowSaveButton))
            OnPropertyChanged(NameOf(CanShowPostButton))
            OnPropertyChanged(NameOf(CanShowUnpostButton))
            OnPropertyChanged(NameOf(CanShowExportPdfButton))
            OnPropertyChanged(NameOf(CanShowImportButton))
            OnPropertyChanged(NameOf(CanShowDownloadTemplateButton))
            OnPropertyChanged(NameOf(CanShowCopyButton))
            System.Windows.Input.CommandManager.InvalidateRequerySuggested()
        End Sub

        Public ReadOnly Property IsInvoicePosted As Boolean
            Get
                If CurrentInvoice IsNot Nothing Then Return CurrentInvoice.IsPosted
                Return False
            End Get
        End Property

        ''' <summary>True while invoice is not posted — controls field editability.</summary>
        Public ReadOnly Property IsEditAllowed As Boolean
            Get
                Return Not IsInvoicePosted
            End Get
        End Property

        ''' <summary>Used by DataGrid.IsReadOnly binding.</summary>
        Public ReadOnly Property IsDataGridReadOnly As Boolean
            Get
                Return IsInvoicePosted
            End Get
        End Property

        Public ReadOnly Property IsPaymentAccountEnabled As Boolean
            Get
                Return IsEditAllowed AndAlso CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.PaidAmount > 0
            End Get
        End Property

        ' --- Commands ---
        Public Property SaveCommand As ICommand
        Public Property PostCommand As ICommand
        Public Property NewCommand As ICommand
        Public Property AddItemCommand As ICommand
        Public Property RemoveItemCommand As ICommand
        Public Property UnpostInvoiceCommand As ICommand
        Public Property DeleteInvoiceCommand As ICommand
        Public Property ImportExcelCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property ExportPdfCommand As ICommand
        Public Property CopyInvoiceCommand As ICommand

        Public Sub New()
            If System.ComponentModel.DesignerProperties.GetIsInDesignMode(New System.Windows.DependencyObject()) Then
                AllPartners = New List(Of Partner)()
                FilteredPartners = New ObservableCollection(Of Partner)()
                Warehouses = New ObservableCollection(Of Warehouse)()
                FilteredWarehouses = New ObservableCollection(Of Warehouse)()
                Products = New ObservableCollection(Of Product)()
                CurrentInvoice = New InvoiceHeader() With {
                    .InvDate = DateTime.Now,
                    .Details = New ObservableCollection(Of InvoiceDetail)() 
                }
                Return
            End If

            _invoiceService = New InvoiceService()
            _partnerService = New PartnerService()
            _productService = New ProductService()
            _warehouseService = New WarehouseService()
            _accountingService = New AccountingService()
            _purchaseQuoteService = New PurchaseQuoteService()  ' ← عروض أسعار الموردين

            AllPartners = New List(Of Partner)()
            FilteredPartners = New ObservableCollection(Of Partner)()
            Warehouses = New ObservableCollection(Of Warehouse)()
            FilteredWarehouses = New ObservableCollection(Of Warehouse)()
            Products = New ObservableCollection(Of Product)()
            CashAccounts = New ObservableCollection(Of Account)()

            SaveCommand = New RelayCommand(AddressOf ExecuteSave, AddressOf CanExecuteSave)
            PostCommand = New RelayCommand(AddressOf ExecutePost, AddressOf CanExecutePost)
            NewCommand = New RelayCommand(AddressOf ExecuteNew)
            AddItemCommand = New RelayCommand(AddressOf ExecuteAddItem, AddressOf CanExecuteAddItem)
            RemoveItemCommand = New RelayCommand(AddressOf ExecuteRemoveItem, AddressOf CanExecuteRemoveItem)
            UnpostInvoiceCommand = New RelayCommand(AddressOf ExecuteUnpostInvoice, AddressOf CanExecuteUnpostInvoice)
            DeleteInvoiceCommand = New RelayCommand(AddressOf ExecuteDeleteInvoice, AddressOf CanExecuteDeleteInvoice)
            ImportExcelCommand = New RelayCommand(AddressOf ExecuteImportExcel, AddressOf CanExecuteImportExcel)
            DownloadTemplateCommand = New RelayCommand(Sub(p) ExcelImporter.DownloadTemplate())
            ExportPdfCommand = New RelayCommand(AddressOf ExecuteExportPdf, AddressOf CanExecuteExportPdf)
            CopyInvoiceCommand = New RelayCommand(AddressOf ExecuteCopyInvoice, AddressOf CanExecuteCopyInvoice)

            InitializeInvoiceDetailsBase()

            LoadLookups()
            LoadPermissions("Purchases")
            Try
                Dim compInfo = New Services.SettingsService().GetCompanyInfo()
                Dim isCopyEnabled = (compInfo IsNot Nothing AndAlso compInfo.EnableInvoiceCopy)
                If Services.Session.CurrentUser IsNot Nothing Then
                    Dim permSvc As New Services.PermissionService()
                    Dim dashPerm = permSvc.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "InvoiceDashboard")
                    _canDeleteFromDashboard = (dashPerm IsNot Nothing AndAlso dashPerm.CanDelete)
                    Dim copyPerm = permSvc.GetPermissionsForForm(Services.Session.CurrentUser.RoleID, "PurchasesCopy")
                    _canCopyPurchaseInvoice = Services.PermissionService.CanCopyDocument(isCopyEnabled, copyPerm, CurrentPermissions)
                Else
                    _canCopyPurchaseInvoice = False
                End If
            Catch
                _canCopyPurchaseInvoice = False
            End Try
            NotifyActionButtonStates()
            ExecuteNew(Nothing)
        End Sub

        Private Sub LoadLookups()
            Dim settingsSvc As New Vegtablity.Services.SettingsService()
            Dim compInfo = settingsSvc.GetCompanyInfo()
            Dim isUnified = If(compInfo IsNot Nothing, compInfo.UnifiedPartnerSearch, True)

            Dim partnerList As System.Collections.Generic.List(Of Partner)
            If isUnified Then
                partnerList = _partnerService.SearchAllPartners()
            Else
                partnerList = _partnerService.GetAllPartners("Supplier")
            End If
            
            AllPartners = partnerList
            FilteredPartners = New ObservableCollection(Of Partner)(partnerList)
            OnPropertyChanged(NameOf(FilteredPartners))

            Dim warehouseList = _warehouseService.GetAllWarehouses()
            Warehouses.Clear()
            For Each w In warehouseList
                Warehouses.Add(w)
            Next
            FilteredWarehouses = New ObservableCollection(Of Warehouse)(warehouseList)
            OnPropertyChanged(NameOf(FilteredWarehouses))

            Dim productList = _productService.GetProductsForPurchase()
            Products.Clear()
            For Each p In productList
                Products.Add(p)
            Next

            Dim cashList = _accountingService.GetCashAccounts(includePaymentGateways:=False)
            CashAccounts.Clear()
            For Each a In cashList
                CashAccounts.Add(a)
            Next
        End Sub

        Private Sub OnInvoicePropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(InvoiceHeader.PaidAmount) Then
                ' Clear payment account if amount becomes 0
                If CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.PaidAmount = 0 Then
                    CurrentInvoice.PaymentAccountID = Nothing
                End If
            End If
            NotifyActionButtonStates()
        End Sub

        Private Sub ExecuteNew(parameter As Object)
            ResetDetailsState()
            CurrentInvoice = New InvoiceHeader() With {
                .InvType = "Purchase",
                .InvDate = DateTime.Now,
                .CreatedAt = DateTime.Now,
                .ReferenceNo = "",
                .Discount = 0,
                .PaidAmount = 0,
                .ShiftID = Nothing,
                .DeviceName = SafeMachineName(),
                .ClientRequestId = Guid.NewGuid().ToString("N"),
                .Details = New ObservableCollection(Of InvoiceDetail)()
            }
            If Warehouses.Any() Then
                CurrentInvoice.WarehouseID = Warehouses.First().WarehouseID
            End If
            
            ' Automatically add an empty row for the new invoice
            ExecuteAddItem(Nothing)

            ' أبلغ الـ View بمسح الشريك وتحديث التاريخ
            SyncDateText()
            RaiseEvent InvoiceLoaded(Nothing, Nothing)
        End Sub

        ''' <summary>Load an existing invoice by ID (called from Invoice Dashboard)</summary>
        Public Sub LoadInvoice(invID As Integer)
            Try
                Dim loaded = _invoiceService.LoadInvoiceForEdit(invID)
                If loaded IsNot Nothing Then
                    ResetDetailsState()
                    For Each d In loaded.Details
                        AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                        _allInvoiceDetails.Add(d)
                    Next
                    loaded.Details = New ObservableCollection(Of InvoiceDetail)()
                    CurrentInvoice = loaded
                    If Not CurrentInvoice.IsPosted AndAlso _allInvoiceDetails.Count = 0 Then
                        ExecuteAddItem(Nothing)
                    Else
                        UpdateDetailsPagination()
                    End If

                    ' أبلغ الـ View بتحديث التاريخ واسم الشريك
                    SyncDateText()
                    RaiseEvent InvoiceLoaded(CurrentInvoice.PartnerID, CurrentInvoice.PartnerName)
                Else
                    Errors.SnapMessageService.ShowWarning($"عذراً، تعذر العثور على فاتورة المشتريات رقم {invID} أو بياناتها ناقصة.", "خطأ في التحميل")
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل فاتورة المشتريات")
            End Try
        End Sub

        Private Function CanExecuteSave(parameter As Object) As Boolean
            If _isSaving Then Return False
            If CurrentInvoice Is Nothing OrElse CurrentInvoice.IsPosted Then Return False
            If CurrentInvoice.InvID = 0 AndAlso Not CurrentPermissions.CanAdd Then Return False
            If CurrentInvoice.InvID > 0 AndAlso Not CurrentPermissions.CanEdit Then Return False
            If Not CurrentInvoice.PartnerID.HasValue Then Return False
            If Not CurrentInvoice.WarehouseID.HasValue Then Return False
            If Not _allInvoiceDetails.Any(Function(d) d.ProductID > 0) Then Return False
            If CurrentInvoice.PaidAmount > 0 AndAlso Not CurrentInvoice.PaymentAccountID.HasValue Then Return False
            Return True
        End Function

        Private _lastSavedFingerprint As String = String.Empty
        Private _lastSavedUtc As DateTime = DateTime.MinValue

        Private Sub ExecuteSave(parameter As Object)
            If _isSaving Then Return
            _isSaving = True
            OnPropertyChanged(NameOf(IsSaving))
            NotifyActionButtonStates()
            Try
                Dim emptyRows = _allInvoiceDetails.Where(Function(d) d.ProductID = 0).ToList()
                For Each row In emptyRows
                    RemoveHandler row.PropertyChanged, AddressOf OnDetailPropertyChanged
                    _allInvoiceDetails.Remove(row)
                Next

                Dim validDetails = _allInvoiceDetails.Where(Function(d) d.ProductID > 0).ToList()
                If validDetails.Count = 0 Then
                    Errors.SnapMessageService.ShowWarning("يجب إضافة صنف واحد على الأقل لحفظ الفاتورة.", "تحذير")
                    Return
                End If

                ' ── مراجعة الكميات والأسعار الصفرية قبل الحفظ ──
                If Not ValidateInvoiceItemsBeforeSave(validDetails, isSalesInvoice:=False) Then
                    Return
                End If

                CurrentInvoice.Details = New ObservableCollection(Of InvoiceDetail)(validDetails)
                RecalculateTotals()

                Dim boundsErr = ValidateFinancialBounds(CurrentInvoice)
                If Not String.IsNullOrEmpty(boundsErr) Then
                    Errors.SnapMessageService.ShowWarning(boundsErr, "تحقق من القيم المالية")
                    Return
                End If

                Dim dupNames = FindDuplicateProductNames(validDetails)
                If dupNames.Count > 0 Then
                    Dim dupMsg = "تنبيه: تم إدخال نفس الصنف في أكثر من سطر داخل الفاتورة:" & vbCrLf &
                                 String.Join(vbCrLf, dupNames.Select(Function(n) "  • " & n)) & vbCrLf & vbCrLf &
                                 "هل تريد المتابعة والحفظ أم مراجعة الأصناف؟"
                    If Not Errors.SnapMessageService.Confirm(dupMsg, "فحص تكرار الأصناف", Errors.SnapConfirmIntent.WarningAction, "نعم، متابعة والحفظ", "مراجعة") Then
                        Return
                    End If
                End If

                Dim currentFingerprint = ComputeInvoiceFingerprint(CurrentInvoice, validDetails)
                If CurrentInvoice.InvID = 0 AndAlso
                   Not String.IsNullOrEmpty(_lastSavedFingerprint) AndAlso
                   String.Equals(currentFingerprint, _lastSavedFingerprint, StringComparison.Ordinal) AndAlso
                   (DateTime.UtcNow - _lastSavedUtc).TotalSeconds <= 45 Then
                    If Not Errors.SnapMessageService.Confirm(
                        "تنبيه حماية من التكرار: بيانات هذه الفاتورة مطابقة تماماً لآخر فاتورة تم حفظها قبل قليل." & vbCrLf & "هل تريد حفظها كفاتورة جديدة على أي حال؟",
                        "تأكيد منع التكرار", Errors.SnapConfirmIntent.WarningAction, "نعم، حفظ كفاتورة جديدة", "إلغاء ومراجعة") Then
                        Return
                    End If
                End If

                If String.IsNullOrWhiteSpace(CurrentInvoice.DeviceName) Then
                    CurrentInvoice.DeviceName = SafeMachineName()
                End If
                If CurrentInvoice.InvID = 0 AndAlso String.IsNullOrWhiteSpace(CurrentInvoice.ClientRequestId) Then
                    CurrentInvoice.ClientRequestId = Guid.NewGuid().ToString("N")
                End If

                If Services.Session.CurrentUser IsNot Nothing Then
                    CurrentInvoice.UserID = Services.Session.CurrentUser.UserID
                End If

                Dim invId = _invoiceService.SaveInvoice(CurrentInvoice)
                If CurrentInvoice.InvID = 0 Then
                    CurrentInvoice.InvID = invId
                    Dim freshInvoice = _invoiceService.GetInvoiceByID(invId)
                    If freshInvoice IsNot Nothing Then
                        CurrentInvoice.ReferenceNo = freshInvoice.ReferenceNo
                        CurrentInvoice.CreatedAt = freshInvoice.CreatedAt
                        CurrentInvoice.DeviceName = freshInvoice.DeviceName
                        CurrentInvoice.ShiftID = freshInvoice.ShiftID
                    End If
                End If

                _lastSavedFingerprint = currentFingerprint
                _lastSavedUtc = DateTime.UtcNow

                UpdateDetailsPagination()
                NotifyActionButtonStates()
                RaiseEvent RequestSnackbar("✅ تم حفظ الفاتورة بنجاح")
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر حفظ الفاتورة")
            Finally
                _isSaving = False
                OnPropertyChanged(NameOf(IsSaving))
                NotifyActionButtonStates()
            End Try
        End Sub

        Private Function CanExecutePost(parameter As Object) As Boolean
            If Not CurrentPermissions.CanEdit Then Return False
            If CurrentInvoice Is Nothing OrElse CurrentInvoice.IsPosted Then Return False
            If CurrentInvoice.InvID = 0 Then Return False
            Return True
        End Function

        Private Sub ExecutePost(parameter As Object)
            If Errors.SnapMessageService.Confirm("هل أنت متأكد من ترحيل الفاتورة؟ لن يمكنك التعديل عليها أو حذفها بعد الترحيل، وسيتم تحديث المخزون وتوليد القيود المحاسبية الآلية.", "تأكيد الترحيل", Errors.SnapConfirmIntent.WarningAction, "نعم، ترحيل الآن", "إلغاء") Then
                Try
                    Dim userID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 0)
                    _invoiceService.PostInvoice(CurrentInvoice.InvID, userID)
                    
                    ' Reload To Refresh UI state (IsPosted, JournalEntries, etc.)
                    LoadInvoice(CurrentInvoice.InvID)
                    
                    RaiseEvent RequestSnackbar("✅ تم ترحيل الفاتورة بنجاح")
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, "تعذر ترحيل الفاتورة")
                End Try
            End If
        End Sub

        Private Function CanExecuteUnpostInvoice(parameter As Object) As Boolean
            If Not CurrentPermissions.CanEdit Then Return False
            Return CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.IsPosted AndAlso CurrentInvoice.InvID > 0
        End Function

        Private Sub ExecuteUnpostInvoice(parameter As Object)
            Dim defaultMsg =
                "تحذير: إلغاء الترحيل سيعكس المخزون ويحذف القيود." & vbCrLf &
                "ستعود الفاتورة لوضع مسودة حيث يمكنك تعديلها ثم إعادة الترحيل." & vbCrLf & vbCrLf &
                "هل أنت متأكد؟"
            Dim confirmMsg = _invoiceService.CheckPurchaseUnpostImpact(CurrentInvoice.InvID).BuildWarningMessage("فاتورة المشتريات", defaultMsg)

            If Not Errors.SnapMessageService.Confirm(
                confirmMsg,
                "إلغاء الترحيل", Errors.SnapConfirmIntent.WarningAction, "نعم، إلغاء الترحيل", "تراجع") Then Return

            Try
                Dim userID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 0)
                _invoiceService.UnpostInvoice(CurrentInvoice.InvID, userID)
                LoadInvoice(CurrentInvoice.InvID)
                NotifyActionButtonStates()
                RaiseEvent RequestSnackbar("✅ تم إلغاء الترحيل — الفاتورة مفتوحة للتعديل")
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر إلغاء الترحيل")
            End Try
        End Sub

        Private Function CanExecuteDeleteInvoice(parameter As Object) As Boolean
            Return CanShowDeleteButton
        End Function

        Private Function CanExecuteCopyInvoice(parameter As Object) As Boolean
            Return CanShowCopyButton
        End Function

        Private Sub ExecuteCopyInvoice(parameter As Object)
            CopyCurrentInvoiceAsNew()
        End Sub

        ''' <summary>تحويل فاتورة المشتريات المفتوحة في الذاكرة إلى فاتورة جديدة دون المساس بالفاتورة الأصلية</summary>
        Public Sub CopyCurrentInvoiceAsNew()
            If Not CanShowCopyButton Then
                Helpers.SnackbarService.ShowWarning("ميزة نسخ فواتير المشتريات غير مفعّلة في الإعدادات أو ليست ضمن صلاحياتك.")
                Return
            End If

            Dim sourceInvId = CurrentInvoice.InvID
            PrepareCopiedInvoiceInMemory(CurrentInvoice, sourceInvId, SafeMachineName(), isSales:=False)
            _lastSavedFingerprint = String.Empty
            _lastSavedUtc = DateTime.MinValue
            RecalculateTotals()
            SyncDateText()
            UpdateDetailsPagination()
            NotifyActionButtonStates()
            RaiseEvent InvoiceLoaded(CurrentInvoice.PartnerID, CurrentInvoice.PartnerName)
            Helpers.SnackbarService.ShowSuccess($"تم تجهيز نسخة جديدة من فاتورة المشتريات رقم #{sourceInvId} — راجع البيانات ثم اضغط حفظ.")
        End Sub

        Private Sub ExecuteDeleteInvoice(parameter As Object)
            If Not CanShowDeleteButton Then Return

            If Not Errors.SnapMessageService.Confirm(
                $"هل أنت متأكد من حذف فاتورة المشتريات رقم #{CurrentInvoice.InvID} نهائياً؟",
                "تأكيد حذف الفاتورة",
                Errors.SnapConfirmIntent.DangerDelete, "نعم، حذف الفاتورة", "إلغاء") Then Return

            Try
                Dim userID = If(Services.Session.CurrentUser IsNot Nothing, Services.Session.CurrentUser.UserID, 0)
                _invoiceService.DeleteInvoice(CurrentInvoice.InvID, userID)
                ExecuteNew(Nothing)
                RaiseEvent RequestSnackbar("✅ تم حذف الفاتورة بنجاح")
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر حذف الفاتورة")
            End Try
        End Sub

        ''' <summary>
        ''' فحص مراجعة الأصناف قبل الحفظ (الكميات الصفرية والأسعار الصفرية)
        ''' </summary>
        Private Function ValidateInvoiceItemsBeforeSave(validDetails As List(Of InvoiceDetail), isSalesInvoice As Boolean) As Boolean
            Dim zeroQtyItems As New System.Collections.Generic.List(Of String)()
            Dim zeroPriceItems As New System.Collections.Generic.List(Of String)()

            For i As Integer = 0 To validDetails.Count - 1
                Dim detailItem = validDetails(i)
                Dim rowNum = i + 1
                Dim pName = If(Not String.IsNullOrWhiteSpace(detailItem.ProductName), detailItem.ProductName, "صنف بدون اسم")

                If detailItem.Quantity <= 0 Then
                    zeroQtyItems.Add($"  • الصف رقم [{rowNum}]: {pName} (الكمية = {detailItem.Quantity:0.##})")
                End If

                If detailItem.UnitPrice <= 0 Then
                    Dim priceLabel As String = If(isSalesInvoice, "سعر البيع", "سعر الشراء")
                    zeroPriceItems.Add($"  • الصف رقم [{rowNum}]: {pName} ({priceLabel} = {detailItem.UnitPrice:0.###})")
                End If
            Next

            If zeroQtyItems.Count > 0 OrElse zeroPriceItems.Count > 0 Then
                Dim msgParts As New System.Collections.Generic.List(Of String)()

                If zeroQtyItems.Count > 0 Then
                    msgParts.Add("⚠️ توجد أصناف بدون كمية (الكمية = 0) في الفاتورة:" & vbCrLf & String.Join(vbCrLf, zeroQtyItems))
                End If

                If zeroPriceItems.Count > 0 Then
                    Dim priceSectionTitle As String = If(isSalesInvoice, "⚠️ توجد أصناف بدون سعر (سعر البيع = 0) في الفاتورة:", "⚠️ توجد أصناف بدون سعر (سعر الشراء = 0) في الفاتورة:")
                    msgParts.Add(priceSectionTitle & vbCrLf & String.Join(vbCrLf, zeroPriceItems))
                End If

                Dim warningMsg As String = String.Join(vbCrLf & vbCrLf & "──────────────────────────────────" & vbCrLf & vbCrLf, msgParts) & _
                                           vbCrLf & vbCrLf & "هل تريد الاستمرار والحفظ على أي حال؟"

                If Not Errors.SnapMessageService.Confirm(warningMsg, "تنبيه قبل حفظ الفاتورة", Errors.SnapConfirmIntent.WarningAction, "نعم، استمرار وحفظ", "مراجعة") Then
                    Return False
                End If
            End If

            Return True
        End Function

        Private Function CanExecuteAddItem(parameter As Object) As Boolean
            Return IsEditAllowed
        End Function

        Private Sub ExecuteAddItem(parameter As Object)
            Dim newItem = New InvoiceDetail() With {.Quantity = 1, .UnitPrice = 0}
            AddHandler newItem.PropertyChanged, AddressOf OnDetailPropertyChanged
            AppendDetailItemAndNavigate(newItem)
            RecalculateTotals()
        End Sub

        Private Function CanExecuteRemoveItem(parameter As Object) As Boolean
            Dim item = TryCast(parameter, InvoiceDetail)
            Return IsEditAllowed AndAlso item IsNot Nothing
        End Function

        Private Sub ExecuteRemoveItem(parameter As Object)
            Dim item = TryCast(parameter, InvoiceDetail)
            If item IsNot Nothing Then
                RemoveHandler item.PropertyChanged, AddressOf OnDetailPropertyChanged
                RemoveDetailItemAndRefresh(item)
                RecalculateTotals()
            End If
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(InvoiceDetail.ProductID) Then
                ' ─────────────────────────────────────────────────────────────
                '  تحميل بيانات الصنف عند اختياره:
                '  1. السعر: يُؤخذ من عرض أسعار المورد المحدد إن وُجد
                '            وإلا يُستخدم PurchasePrice الافتراضي للصنف
                '  2. باقي البيانات: الاسم والباركود والوحدة
                ' ─────────────────────────────────────────────────────────────
                Dim detail = TryCast(sender, InvoiceDetail)
                If detail IsNot Nothing AndAlso detail.ProductID > 0 Then
                    Dim prod = Products.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)
                    If prod IsNot Nothing Then
                        ' Keep existing quantity if already set, otherwise default to 1
                        If detail.Quantity <= 0 Then detail.Quantity = 1

                        ' ── تحديد السعر: الأولوية الإجبارية لعرض أسعار المورد النشط، ثم سياسة تسعير المخزون ──
                        Dim resolvedPrice As Decimal = prod.PurchasePrice  ' الافتراضي
                        Dim quoteApplied As Boolean = False

                        ' هل يوجد مورد محدد على الفاتورة الحالية؟ (الأولوية الأولى إجبارية لعرض السعر النشط)
                        If CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.PartnerID.HasValue Then
                            Dim quotePrice = _purchaseQuoteService.GetProductPriceForPartner(
                                                CurrentInvoice.PartnerID.Value, detail.ProductID)
                            If quotePrice.HasValue AndAlso quotePrice.Value > 0 Then
                                resolvedPrice = quotePrice.Value  ' ← سعر عرض الأسعار
                                quoteApplied = True
                            End If
                        End If

                        If Not quoteApplied Then
                            Dim whId As Integer = If(CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.WarehouseID.HasValue, CurrentInvoice.WarehouseID.Value, 1)
                            Dim policyResult = _inventoryService.GetProductCostByPolicy(detail.ProductID, whId, "Purchase", Nothing)
                            resolvedPrice = If(policyResult IsNot Nothing AndAlso policyResult.ResolvedCost > 0D, policyResult.ResolvedCost, prod.PurchasePrice)
                            If CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.PartnerID.HasValue Then
                                RaiseEvent RequestSnackbar($"⚠️ الصنف [{prod.ProductName}] غير موجود في عرض أسعار المورد — تم استخدام السعر وفق إعدادات تسعير المخزون")
                            End If
                        End If

                        detail.UnitPrice = resolvedPrice
                        detail.Barcode = prod.Barcode
                        detail.ProductName = prod.ProductName
                        detail.ProductNameEn = prod.ProductNameEn
                        detail.UnitName = prod.UnitName
                    End If
                End If
            End If

            If e.PropertyName = NameOf(InvoiceDetail.Quantity) OrElse
               e.PropertyName = NameOf(InvoiceDetail.UnitPrice) OrElse
               e.PropertyName = NameOf(InvoiceDetail.TotalPrice) Then
                RecalculateTotals()
            End If

            NotifyActionButtonStates()
        End Sub

        Private Sub RecalculateTotals()
            If CurrentInvoice Is Nothing Then Return
            
            Dim total As Decimal = 0
            For Each item In _allInvoiceDetails
                total += item.TotalPrice
            Next
            CurrentInvoice.TotalAmount = total
            NotifyActionButtonStates()
        End Sub

        Private Function CanExecuteImportExcel(parameter As Object) As Boolean
            Return IsEditAllowed AndAlso CurrentInvoice IsNot Nothing
        End Function

        Private Sub ExecuteImportExcel(parameter As Object)
            Try
                Dim importedRows = ExcelImporter.ReadExcelRows()
                If importedRows Is Nothing OrElse importedRows.Count = 0 Then
                    Return
                End If

                ' جلب كل الأصناف مباشرة من قاعدة البيانات لضمان عدم التأثر بنظام الـ Pagination
                Dim productList = _productService.GetProductsForPurchase()
                Dim allDbProducts As List(Of Product) = Nothing
                Dim unknownRows As New List(Of ImportedRow)()
                Dim newDetails As New List(Of InvoiceDetail)()

                For Each row In importedRows
                    Dim cleanBarcode = If(row.Barcode, "").Trim()
                    Dim cleanName = If(row.ProductName, "").Trim()
                    If String.IsNullOrWhiteSpace(cleanBarcode) AndAlso String.IsNullOrWhiteSpace(cleanName) Then Continue For

                    Dim matched As Product = Nothing
                    ' 1. البحث بالباركود في قائمة أصناف المشتريات
                    If Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                        matched = productList.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.Trim().Equals(cleanBarcode, StringComparison.OrdinalIgnoreCase))
                    End If
                    ' 2. البحث بالباركود مباشرة عبر sp_Product_GetByBarcode (نفس الإدخال اليدوي)
                    If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                        matched = _productService.GetProductByBarcode(cleanBarcode)
                    End If
                    ' 3. البحث بالاسم في قائمة أصناف المشتريات
                    If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                        matched = productList.FirstOrDefault(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)) OrElse
                                                                         (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
                    End If
                    ' 4. فحص شامل في كل أصناف قاعدة البيانات sp_Product_GetAll (لضمان عدم اعتبار صنف موجود كغير معروف)
                    If matched Is Nothing Then
                        If allDbProducts Is Nothing Then
                            allDbProducts = _productService.GetAllProducts()
                        End If
                        If Not String.IsNullOrWhiteSpace(cleanBarcode) Then
                            matched = allDbProducts.FirstOrDefault(Function(p) p.Barcode IsNot Nothing AndAlso p.Barcode.Trim().Equals(cleanBarcode, StringComparison.OrdinalIgnoreCase))
                        End If
                        If matched Is Nothing AndAlso Not String.IsNullOrWhiteSpace(cleanName) Then
                            matched = allDbProducts.FirstOrDefault(Function(p) (p.ProductName IsNot Nothing AndAlso p.ProductName.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)) OrElse
                                                                               (p.ProductNameEn IsNot Nothing AndAlso p.ProductNameEn.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
                        End If
                    End If

                    Dim detail As New InvoiceDetail() With {
                        .Barcode = cleanBarcode,
                        .Quantity = row.Quantity,
                        .UnitPrice = row.UnitPrice,
                        .TotalPrice = row.Quantity * row.UnitPrice
                    }

                    If matched IsNot Nothing AndAlso matched.ProductID > 0 Then
                        If Not Products.Any(Function(p) p.ProductID = matched.ProductID) Then
                            Products.Add(matched)
                        End If

                        detail.ProductID = matched.ProductID
                        detail.Barcode = If(Not String.IsNullOrWhiteSpace(matched.Barcode), matched.Barcode, cleanBarcode)
                        detail.ProductName = matched.ProductName
                        detail.ProductNameEn = matched.ProductNameEn
                        detail.UnitName = matched.UnitName
                        detail.CostPrice = matched.PurchasePrice

                        If detail.UnitPrice = 0 Then
                            Dim resolvedPrice As Decimal = matched.PurchasePrice
                            If CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.PartnerID.HasValue Then
                                Dim quotePrice = _purchaseQuoteService.GetProductPriceForPartner(CurrentInvoice.PartnerID.Value, matched.ProductID)
                                If quotePrice.HasValue AndAlso quotePrice.Value > 0 Then
                                    resolvedPrice = quotePrice.Value
                                End If
                            End If
                            detail.UnitPrice = resolvedPrice
                        End If

                        detail.CalculateTotal()
                        detail.IsUnknown = False
                    Else
                        detail.ProductName = cleanName
                        detail.IsUnknown = True
                        unknownRows.Add(row)
                    End If

                    newDetails.Add(detail)
                Next

                ' إزالة السطر الفارغ الافتراضي إن كانت الفاتورة جديدة قبل إضافة الأصناف المستوردة
                Dim emptyPlaceholder = _allInvoiceDetails.Where(Function(d) d.ProductID = 0 AndAlso Not d.IsUnknown AndAlso String.IsNullOrWhiteSpace(d.Barcode) AndAlso String.IsNullOrWhiteSpace(d.ProductName)).ToList()
                For Each ep In emptyPlaceholder
                    RemoveHandler ep.PropertyChanged, AddressOf OnDetailPropertyChanged
                    _allInvoiceDetails.Remove(ep)
                Next

                ' Add all to grid
                For Each d In newDetails
                    AddHandler d.PropertyChanged, AddressOf OnDetailPropertyChanged
                    _allInvoiceDetails.Add(d)
                Next

                If unknownRows.Count > 0 Then
                    Dim dlg As New Views.UnknownProductsDialog(unknownRows)
                    If dlg.ShowDialog() = True AndAlso dlg.Approved Then
                        ' Auto-add
                        Dim invService As New Services.InventoryService()
                        For Each row In unknownRows
                            Dim newId = invService.QuickAddProduct(row.Barcode, row.ProductName, row.UnitPrice, 0)
                            
                            ' Link in grid
                            Dim matchingDetails = _allInvoiceDetails.Where(Function(d) d.IsUnknown AndAlso d.Barcode = row.Barcode AndAlso d.ProductName = row.ProductName).ToList()
                            For Each d In matchingDetails
                                d.ProductID = newId
                                d.IsUnknown = False
                            Next
                        Next
                        ' Refresh products
                        LoadLookups()
                    Else
                        ' Remove unknown rows
                        Dim rowsToRemove = _allInvoiceDetails.Where(Function(d) d.IsUnknown).ToList()
                        For Each r In rowsToRemove
                            RemoveHandler r.PropertyChanged, AddressOf OnDetailPropertyChanged
                            _allInvoiceDetails.Remove(r)
                        Next
                    End If
                End If

                _detailsPage = Math.Max(0, DetailsTotalPages - 1)
                UpdateDetailsPagination()
                RecalculateTotals()

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.ImportError)
            End Try
        End Sub

        Private Function CanExecuteExportPdf(parameter As Object) As Boolean
            If Not CurrentPermissions.CanPrint Then Return False
            Return CurrentInvoice IsNot Nothing AndAlso CurrentInvoice.InvID > 0
        End Function

        Private Sub ExecuteExportPdf(parameter As Object)
            Try
                Dim reportData = _invoiceService.GetInvoiceForReport(CurrentInvoice.InvID)
                If reportData Is Nothing OrElse reportData.Header Is Nothing Then
                    RaiseEvent RequestSnackbar(Errors.SystemMessages.Invoices.SaveBeforeExport)
                    Return
                End If
                Helpers.ReportExporter.ExportInvoiceToPdf(reportData, isPurchase:=True)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.Invoices.ExportPrepError)
            End Try
        End Sub

    End Class
End Namespace
