Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports Vegtablity.Helpers

Namespace ViewModels
    Public Class StockTakeViewModel
        Inherits BaseViewModel

        ' Events
        Public Event RequestSnackbar(message As String)
        Public Event StockTakeLoaded As Action

        Private ReadOnly _stockTakeService As New StockTakeService()
        Private ReadOnly _productService As New ProductService()
        Private ReadOnly _inventoryService As New InventoryService()
        Private ReadOnly _warehouseService As New WarehouseService()

        ' Products for Autocomplete (filtered by selected warehouse & IncludeZeroStock)
        Private _availableProducts As New ObservableCollection(Of Product)()
        Public Property AvailableProducts As ObservableCollection(Of Product)
            Get
                Return _availableProducts
            End Get
            Set(value As ObservableCollection(Of Product))
                SetProperty(_availableProducts, value)
            End Set
        End Property

        ' Warehouses
        Private _warehouses As ObservableCollection(Of Warehouse)
        Public Property Warehouses As ObservableCollection(Of Warehouse)
            Get
                Return _warehouses
            End Get
            Set(value As ObservableCollection(Of Warehouse))
                SetProperty(_warehouses, value)
            End Set
        End Property

        Public Property FilteredWarehouses As New ObservableCollection(Of Warehouse)()

        Private _includeZeroStock As Boolean = False
        Public Property IncludeZeroStock As Boolean
            Get
                Return _includeZeroStock
            End Get
            Set(value As Boolean)
                If SetProperty(_includeZeroStock, value) Then
                    LoadProductsForCurrentWarehouse()
                End If
            End Set
        End Property

        ' History
        Private _stockTakeHistory As ObservableCollection(Of StockTakeHeader)
        Public Property StockTakeHistory As ObservableCollection(Of StockTakeHeader)
            Get
                Return _stockTakeHistory
            End Get
            Set(value As ObservableCollection(Of StockTakeHeader))
                SetProperty(_stockTakeHistory, value)
            End Set
        End Property

        Public Property FilteredStockTakeHistory As New ObservableCollection(Of StockTakeHeader)()

        Private _historySearchText As String = ""
        Public Property HistorySearchText As String
            Get
                Return _historySearchText
            End Get
            Set(value As String)
                If SetProperty(_historySearchText, value) Then
                    FilterHistory()
                End If
            End Set
        End Property

        Private _historyStatusFilter As Integer = 0 ' 0: All, 1: Pending (مسودة), 2: Approved (معتمد)
        Public Property HistoryStatusFilter As Integer
            Get
                Return _historyStatusFilter
            End Get
            Set(value As Integer)
                If SetProperty(_historyStatusFilter, value) Then
                    FilterHistory()
                End If
            End Set
        End Property

        Private _selectedStockTake As StockTakeHeader
        Public Property SelectedStockTake As StockTakeHeader
            Get
                Return _selectedStockTake
            End Get
            Set(value As StockTakeHeader)
                _selectedStockTake = value
                OnPropertyChanged(NameOf(SelectedStockTake))
                If value IsNot Nothing Then
                    OpenStockTakeInEditor(value)
                End If
                CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        ' يُستدعى من Code-Behind لإعادة فتح السجل عند النقر عليه في السجل
        Public Sub ForceLoadDetails(header As StockTakeHeader)
            If header Is Nothing Then Return
            If IsEditing AndAlso CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.StockTakeID = header.StockTakeID AndAlso Object.ReferenceEquals(CurrentStockTake, header) Then
                Return
            End If
            OpenStockTakeInEditor(header)
            CommandManager.InvalidateRequerySuggested()
        End Sub

        ' Current Stock Take
        Private _currentStockTake As StockTakeHeader
        Public Property CurrentStockTake As StockTakeHeader
            Get
                Return _currentStockTake
            End Get
            Set(value As StockTakeHeader)
                If _currentStockTake IsNot Nothing Then
                    RemoveHandler _currentStockTake.PropertyChanged, AddressOf CurrentStockTake_PropertyChanged
                End If
                SetProperty(_currentStockTake, value)
                If _currentStockTake IsNot Nothing Then
                    AddHandler _currentStockTake.PropertyChanged, AddressOf CurrentStockTake_PropertyChanged
                End If
                OnPropertyChanged(NameOf(IsStockTakeEditable))
                OnPropertyChanged(NameOf(IsCurrentStockTakeLocked))
                LoadProductsForCurrentWarehouse()
                CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        Public ReadOnly Property IsStockTakeEditable As Boolean
            Get
                Return CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Status <> "Approved"
            End Get
        End Property

        Public ReadOnly Property IsCurrentStockTakeLocked As Boolean
            Get
                Return Not IsStockTakeEditable
            End Get
        End Property

        Private Sub CurrentStockTake_PropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            If e.PropertyName = NameOf(StockTakeHeader.Status) Then
                OnPropertyChanged(NameOf(IsStockTakeEditable))
                OnPropertyChanged(NameOf(IsCurrentStockTakeLocked))
                CommandManager.InvalidateRequerySuggested()
                Return
            End If
            If e.PropertyName = NameOf(StockTakeHeader.WarehouseID) AndAlso CurrentStockTake IsNot Nothing Then
                LoadProductsForCurrentWarehouse()
                If CurrentStockTake.Details IsNot Nothing Then
                    For Each d In CurrentStockTake.Details
                        If d.ProductID > 0 Then
                            FetchSystemQuantity(d)
                        End If
                    Next
                End If
            End If
        End Sub

        Private _isEditing As Boolean
        Public Property IsEditing As Boolean
            Get
                Return _isEditing
            End Get
            Set(value As Boolean)
                SetProperty(_isEditing, value)
            End Set
        End Property

        Private _isNewEntry As Boolean
        Public Property IsNewEntry As Boolean
            Get
                Return _isNewEntry
            End Get
            Set(value As Boolean)
                SetProperty(_isNewEntry, value)
            End Set
        End Property

        ' تحكم في تفعيل ComboBox المستودع
        Private _isWarehouseEnabled As Boolean = True
        Public Property IsWarehouseEnabled As Boolean
            Get
                Return _isWarehouseEnabled
            End Get
            Set(value As Boolean)
                SetProperty(_isWarehouseEnabled, value)
            End Set
        End Property

        ' Pagination (10 records per page)
        Private _currentPage As Integer = 1
        Public Property CurrentPage As Integer
            Get
                Return _currentPage
            End Get
            Set(value As Integer)
                SetProperty(_currentPage, value)
            End Set
        End Property

        Public Const PageSize As Integer = 10

        Private _totalRecords As Integer = 0
        Public Property TotalRecords As Integer
            Get
                Return _totalRecords
            End Get
            Set(value As Integer)
                SetProperty(_totalRecords, value)
            End Set
        End Property

        Public ReadOnly Property TotalPages As Integer
            Get
                Return Math.Max(1, CInt(Math.Ceiling(TotalRecords / CDbl(PageSize))))
            End Get
        End Property

        Public ReadOnly Property HasPreviousPage As Boolean
            Get
                Return CurrentPage > 1
            End Get
        End Property

        Public ReadOnly Property HasNextPage As Boolean
            Get
                Return CurrentPage < TotalPages
            End Get
        End Property

        Public ReadOnly Property PageInfo As String
            Get
                Return $"صفحة {CurrentPage} من {TotalPages} (إجمالي: {TotalRecords})"
            End Get
        End Property

        ' Commands
        Public Property AddNewCommand As ICommand
        Public Property SaveCommand As ICommand
        Public Property EditCommand As ICommand
        Public Property ApproveCommand As ICommand
        Public Property RefreshCommand As ICommand
        Public Property FetchSystemQuantityCommand As ICommand
        Public Property DownloadTemplateCommand As ICommand
        Public Property ImportExcelCommand As ICommand
        Public Property PrintCommand As ICommand
        Public Property ApproveCardCommand As ICommand
        Public Property PrintCardCommand As ICommand
        Public Property CancelCommand As ICommand
        Public Property ClearHistoryFilterCommand As ICommand
        Public Property NextPageCommand As ICommand
        Public Property PreviousPageCommand As ICommand
        Public Property FirstPageCommand As ICommand
        Public Property LastPageCommand As ICommand

        Public Sub New()
            AddNewCommand = New RelayCommand(AddressOf AddNew)
            SaveCommand = New RelayCommand(AddressOf Save, AddressOf CanSave)
            EditCommand = New RelayCommand(AddressOf EditDraft, AddressOf CanEditDraft)
            ApproveCommand = New RelayCommand(AddressOf Approve, AddressOf CanApprove)
            RefreshCommand = New RelayCommand(AddressOf LoadHistory)
            FetchSystemQuantityCommand = New RelayCommand(AddressOf FetchSystemQuantity)
            DownloadTemplateCommand = New RelayCommand(AddressOf DownloadTemplate)
            ImportExcelCommand = New RelayCommand(AddressOf ImportFromExcel, AddressOf CanImport)
            PrintCommand = New RelayCommand(AddressOf PrintStockTake, AddressOf CanPrintStockTake)
            ApproveCardCommand = New RelayCommand(AddressOf ExecuteApproveCard, AddressOf CanExecuteApproveCard)
            PrintCardCommand = New RelayCommand(AddressOf ExecutePrintCard, AddressOf CanExecutePrintCard)
            CancelCommand = New RelayCommand(AddressOf ExecuteCancel)
            ClearHistoryFilterCommand = New RelayCommand(AddressOf ClearHistoryFilter)
            NextPageCommand = New RelayCommand(AddressOf GoToNextPage, Function() HasNextPage)
            PreviousPageCommand = New RelayCommand(AddressOf GoToPreviousPage, Function() HasPreviousPage)
            FirstPageCommand = New RelayCommand(AddressOf GoToFirstPage, Function() HasPreviousPage)
            LastPageCommand = New RelayCommand(AddressOf GoToLastPage, Function() HasNextPage)
            
            LoadWarehouses()
            LoadHistory()
        End Sub

        Private Sub LoadProductsForCurrentWarehouse()
            Try
                If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.WarehouseID > 0 Then
                    Dim prods = _productService.GetProductsForRecipeIngredients(
                        CurrentStockTake.WarehouseID,
                        includeManufactured:=False,
                        onlyPositiveStock:=Not IncludeZeroStock,
                        forStockTake:=True)
                    AvailableProducts = New ObservableCollection(Of Product)(If(prods, New List(Of Product)()))
                Else
                    AvailableProducts = New ObservableCollection(Of Product)()
                End If
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل أصناف المخزن المحدد للجرد")
            End Try
        End Sub

        Private Sub LoadWarehouses()
            Try
                Dim list = _warehouseService.GetAllWarehouses()
                Warehouses = New ObservableCollection(Of Warehouse)(list)
                ApplyWarehouseFilter(String.Empty)
            Catch ex As Exception
                ' Log error
            End Try
        End Sub

        Public Sub ApplyWarehouseFilter(searchText As String)
            FilteredWarehouses.Clear()
            For Each w In WarehouseService.FilterWarehouses(Warehouses, searchText)
                FilteredWarehouses.Add(w)
            Next
        End Sub

        Private Sub LoadHistory()
            Try
                Dim result = _stockTakeService.GetStockTakeHistory(_currentPage, PageSize)
                If StockTakeHistory Is Nothing Then
                    StockTakeHistory = New ObservableCollection(Of StockTakeHeader)(result.Data)
                Else
                    StockTakeHistory.Clear()
                    For Each item In result.Data
                        StockTakeHistory.Add(item)
                    Next
                End If
                _totalRecords = result.TotalCount
                NotifyPaginationChanged()
                FilterHistory()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل سجل الجرد")
            End Try
        End Sub

        Private Sub NotifyPaginationChanged()
            OnPropertyChanged(NameOf(CurrentPage))
            OnPropertyChanged(NameOf(TotalRecords))
            OnPropertyChanged(NameOf(TotalPages))
            OnPropertyChanged(NameOf(HasPreviousPage))
            OnPropertyChanged(NameOf(HasNextPage))
            OnPropertyChanged(NameOf(PageInfo))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Public Sub GoToNextPage()
            If HasNextPage Then
                CurrentPage += 1
                LoadHistory()
            End If
        End Sub

        Public Sub GoToPreviousPage()
            If HasPreviousPage Then
                CurrentPage -= 1
                LoadHistory()
            End If
        End Sub

        Public Sub GoToFirstPage()
            If CurrentPage <> 1 Then
                CurrentPage = 1
                LoadHistory()
            End If
        End Sub

        Public Sub GoToLastPage()
            If CurrentPage <> TotalPages Then
                CurrentPage = TotalPages
                LoadHistory()
            End If
        End Sub

        Public Sub FilterHistory()
            FilteredStockTakeHistory.Clear()
            If StockTakeHistory Is Nothing Then Return

            Dim query = If(HistorySearchText, "").Trim().ToLower()

            For Each item In StockTakeHistory
                ' Status match
                Dim statusMatch As Boolean = True
                If HistoryStatusFilter = 1 Then
                    statusMatch = (item.Status = "Pending")
                ElseIf HistoryStatusFilter = 2 Then
                    statusMatch = (item.Status = "Approved")
                End If

                If Not statusMatch Then Continue For

                ' Text match
                Dim textMatch As Boolean = String.IsNullOrWhiteSpace(query) OrElse
                                           item.StockTakeID.ToString().Contains(query) OrElse
                                           (item.WarehouseName IsNot Nothing AndAlso item.WarehouseName.ToLower().Contains(query)) OrElse
                                           (item.UserName IsNot Nothing AndAlso item.UserName.ToLower().Contains(query)) OrElse
                                           (item.Notes IsNot Nothing AndAlso item.Notes.ToLower().Contains(query)) OrElse
                                           item.StockTakeDate.ToString("dd/MM/yyyy").Contains(query)

                If textMatch Then
                    FilteredStockTakeHistory.Add(item)
                End If
            Next
        End Sub

        Public Sub ClearHistoryFilter(parameter As Object)
            _historySearchText = ""
            _historyStatusFilter = 0
            OnPropertyChanged(NameOf(HistorySearchText))
            OnPropertyChanged(NameOf(HistoryStatusFilter))
            FilterHistory()
        End Sub

        Private Sub OpenStockTakeInEditor(header As StockTakeHeader)
            If header Is Nothing Then Return
            Try
                Dim details = _stockTakeService.GetStockTakeDetails(header.StockTakeID)
                header.Details = New ObservableCollection(Of StockTakeDetails)(If(details, New List(Of StockTakeDetails)()))
                If header.Status <> "Approved" Then
                    For Each d In header.Details
                        AttachDetailHandler(d)
                    Next
                End If
                IsNewEntry = False
                CurrentStockTake = header
                IsWarehouseEnabled = (header.Status <> "Approved")
                IsEditing = True
                RaiseEvent StockTakeLoaded()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر تحميل تفاصيل ورقة الجرد")
            End Try
        End Sub

        Private Sub ExecuteCancel()
            IsEditing = False
            IsNewEntry = False
            CurrentStockTake = Nothing
            _selectedStockTake = Nothing
            OnPropertyChanged(NameOf(SelectedStockTake))
            CommandManager.InvalidateRequerySuggested()
        End Sub

        Private Sub AddNew()
            Dim defaultWarehouseId = If(Warehouses IsNot Nothing AndAlso Warehouses.Any(), Warehouses.First().WarehouseID, 1)

            _selectedStockTake = Nothing
            OnPropertyChanged(NameOf(SelectedStockTake))
            IsNewEntry = True
            CurrentStockTake = New StockTakeHeader() With {
                .StockTakeDate = DateTime.Now,
                .UserID = Services.Session.CurrentUser.UserID,
                .WarehouseID = defaultWarehouseId,
                .Status = "Pending",
                .Details = New ObservableCollection(Of StockTakeDetails)()
            }
            ' فعّل اختيار المستودع عند إنشاء ورقة جديدة
            IsWarehouseEnabled = True
            IsEditing = True
            RaiseEvent StockTakeLoaded()
        End Sub

        Private Function CanEditDraft() As Boolean
            Return SelectedStockTake IsNot Nothing AndAlso SelectedStockTake.Status = "Pending" AndAlso Not IsEditing
        End Function

        Private Sub EditDraft()
            OpenStockTakeInEditor(SelectedStockTake)
        End Sub

        Public Sub AttachDetailHandler(detail As StockTakeDetails)
            If detail Is Nothing Then Return
            RemoveHandler detail.PropertyChanged, AddressOf OnDetailPropertyChanged
            AddHandler detail.PropertyChanged, AddressOf OnDetailPropertyChanged
        End Sub

        Private Sub OnDetailPropertyChanged(sender As Object, e As PropertyChangedEventArgs)
            Dim detail = TryCast(sender, StockTakeDetails)
            If detail Is Nothing Then Return

            If e.PropertyName = NameOf(StockTakeDetails.ProductID) Then
                Dim prod = AvailableProducts.FirstOrDefault(Function(p) p.ProductID = detail.ProductID)
                If prod IsNot Nothing Then
                    detail.ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString())
                    detail.ProductName = prod.ProductName
                    ' Automatically fetch quantity from system when product selected
                    FetchSystemQuantity(detail)
                End If
            ElseIf e.PropertyName = NameOf(StockTakeDetails.ProductCode) Then
                ' User typed code manually
                If Not String.IsNullOrEmpty(detail.ProductCode) Then
                    Dim prod = AvailableProducts.FirstOrDefault(Function(p) p.Barcode = detail.ProductCode OrElse p.ProductID.ToString() = detail.ProductCode)
                    If prod IsNot Nothing AndAlso prod.ProductID <> detail.ProductID Then
                        detail.ProductID = prod.ProductID
                        detail.ProductName = prod.ProductName
                        FetchSystemQuantity(detail)
                    End If
                End If
            End If

            ' If differences are changed, recalculate total
            If e.PropertyName = NameOf(StockTakeDetails.DifferenceValue) Then
                If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Details IsNot Nothing Then
                    CurrentStockTake.TotalDifferenceValue = CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
                End If
            End If
        End Sub

        Private Sub FetchSystemQuantity(param As Object)
            Dim detail = TryCast(param, StockTakeDetails)
            If detail IsNot Nothing AndAlso detail.ProductID > 0 AndAlso CurrentStockTake IsNot Nothing Then
                Try
                    detail.SystemQuantity = _inventoryService.GetStockByProduct(detail.ProductID, CurrentStockTake.WarehouseID)
                    Dim costRes = _inventoryService.GetProductCostByPolicy(detail.ProductID, CurrentStockTake.WarehouseID, "StockTake")
                    detail.CostPrice = If(costRes IsNot Nothing AndAlso costRes.ResolvedCost > 0D, costRes.ResolvedCost, _inventoryService.GetAvgCostByProduct(detail.ProductID, CurrentStockTake.WarehouseID))
                Catch ex As Exception
                    ' Log error
                End Try
            End If
        End Sub

        Private Function CanSave() As Boolean
            Return IsEditing AndAlso CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Details.Count > 0 AndAlso CurrentStockTake.Status = "Pending"
        End Function

        Private Sub Save()
            Try
                CurrentStockTake.TotalDifferenceValue = CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)
                Dim newId = _stockTakeService.SaveStockTake(CurrentStockTake, CurrentStockTake.Details.ToList())
                RaiseEvent RequestSnackbar("✅ تم حفظ مسودة الجرد بنجاح")
                IsEditing = False
                LoadHistory()
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, "تعذر حفظ الجرد")
            End Try
        End Sub

        Private Function CanApprove() As Boolean
            Dim target = If(CurrentStockTake, SelectedStockTake)
            Return target IsNot Nothing AndAlso target.StockTakeID > 0 AndAlso target.Status = "Pending"
        End Function

        Private Sub Approve()
            ExecuteApproveStockTake(If(CurrentStockTake, SelectedStockTake))
        End Sub

        Private Function CanExecuteApproveCard(parameter As Object) As Boolean
            Dim header = TryCast(parameter, StockTakeHeader)
            Return header IsNot Nothing AndAlso header.StockTakeID > 0 AndAlso header.Status = "Pending"
        End Function

        Private Sub ExecuteApproveCard(parameter As Object)
            ExecuteApproveStockTake(TryCast(parameter, StockTakeHeader))
        End Sub

        Private Sub ExecuteApproveStockTake(target As StockTakeHeader)
            If target Is Nothing OrElse target.StockTakeID <= 0 OrElse target.Status <> "Pending" Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.StockTake.ConfirmApproveMessage, Errors.SystemMessages.StockTake.ConfirmApproveTitle, Errors.SnapConfirmIntent.WarningAction, Errors.SystemMessages.StockTake.ConfirmApproveBtn, Errors.SystemMessages.Common.BtnCancel) Then
                Try
                    _stockTakeService.ApproveStockTake(target.StockTakeID, Services.Session.CurrentUser.UserID)
                    target.Status = "Approved"
                    If CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.StockTakeID = target.StockTakeID Then
                        CurrentStockTake.Status = "Approved"
                        IsWarehouseEnabled = False
                    End If
                    RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.ApprovedSuccess)
                    LoadHistory()
                Catch ex As Exception
                    Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.ApproveError)
                End Try
            End If
        End Sub

        ' ─────────────────────────────────────────────
        ' استيراد وتنزيل قالب Excel
        ' ─────────────────────────────────────────────
        Private Function CanImport() As Boolean
            Return IsEditing AndAlso CurrentStockTake IsNot Nothing AndAlso CurrentStockTake.Status = "Pending"
        End Function

        Private Sub DownloadTemplate()
            Try
                Dim dlg As New Microsoft.Win32.SaveFileDialog() With {
                    .Title           = "حفظ قالب استيراد الجرد",
                    .FileName        = "قالب_استيراد_الجرد.xlsx",
                    .Filter          = "Excel Files (*.xlsx)|*.xlsx",
                    .DefaultExt      = "xlsx",
                    .OverwritePrompt = True
                }
                If dlg.ShowDialog() <> True Then Return

                Using ms As New System.IO.MemoryStream()
                    Using doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(
                                    ms, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook)

                        Dim wbPart = doc.AddWorkbookPart()
                        wbPart.Workbook = New DocumentFormat.OpenXml.Spreadsheet.Workbook()

                        Dim wsPart = wbPart.AddNewPart(Of DocumentFormat.OpenXml.Packaging.WorksheetPart)()
                        Dim sheetData As New DocumentFormat.OpenXml.Spreadsheet.SheetData()
                        wsPart.Worksheet = New DocumentFormat.OpenXml.Spreadsheet.Worksheet(sheetData)

                        Dim sheets As New DocumentFormat.OpenXml.Spreadsheet.Sheets()
                        wbPart.Workbook.AppendChild(sheets)
                        Dim sh As New DocumentFormat.OpenXml.Spreadsheet.Sheet() With {
                            .Id      = wbPart.GetIdOfPart(wsPart),
                            .SheetId = 1,
                            .Name    = "الجرد"
                        }
                        sheets.AppendChild(sh)

                        ' Header
                        Dim headerRow As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 1}
                        Dim hdrLabels = {"كود الصنف / الباركود (*)", "الكمية الفعلية (*)", "اسم الصنف (للمرجع)"}
                        Dim hdrCols   = {"A", "B", "C"}
                        For i = 0 To hdrLabels.Length - 1
                            headerRow.AppendChild(MakeTextCell(hdrCols(i) & "1", hdrLabels(i)))
                        Next
                        sheetData.AppendChild(headerRow)

                        ' Rows 2-33: Empty data rows
                        For r = 2 To 33
                            Dim dr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {
                                .RowIndex = CUInt(r)
                            }
                            dr.AppendChild(MakeTextCell("A" & r, ""))
                            dr.AppendChild(MakeNumberCell("B" & r, ""))
                            sheetData.AppendChild(dr)
                        Next

                        ' Instructions
                        Dim instrHdr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {.RowIndex = 35}
                        instrHdr.AppendChild(MakeTextCell("A35", "تعليمات الاستيراد:"))
                        sheetData.AppendChild(instrHdr)

                        Dim notes() As String = {
                            "1. العمود A (إلزامي): كود الصنف أو الباركود.",
                            "2. العمود B (إلزامي): الكمية الفعلية الموجودة في المستودع.",
                            "3. العمود C (اختياري): اسم الصنف للمرجع فقط."
                        }
                        For n = 0 To notes.Length - 1
                            Dim nr As New DocumentFormat.OpenXml.Spreadsheet.Row() With {
                                .RowIndex = CUInt(36 + n)
                            }
                            nr.AppendChild(MakeTextCell("A" & (36 + n), notes(n)))
                            sheetData.AppendChild(nr)
                        Next

                        wbPart.Workbook.Save()
                    End Using

                    System.IO.File.WriteAllBytes(dlg.FileName, ms.ToArray())
                End Using

                Process.Start(New System.Diagnostics.ProcessStartInfo(dlg.FileName) With {.UseShellExecute = True})
                RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.TemplateCreatedSuccess)

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.TemplateError)
            End Try
        End Sub

        ' ─────────────────────────────────────────────
        ' طباعة سند الجرد (PDF)
        ' ─────────────────────────────────────────────
        Private Function CanPrintStockTake() As Boolean
            Dim target = If(CurrentStockTake, SelectedStockTake)
            Return target IsNot Nothing AndAlso target.StockTakeID > 0
        End Function

        Private Sub PrintStockTake()
            ExecutePrintStockTake(If(CurrentStockTake, SelectedStockTake))
        End Sub

        Private Function CanExecutePrintCard(parameter As Object) As Boolean
            Dim header = TryCast(parameter, StockTakeHeader)
            Return header IsNot Nothing AndAlso header.StockTakeID > 0
        End Function

        Private Sub ExecutePrintCard(parameter As Object)
            ExecutePrintStockTake(TryCast(parameter, StockTakeHeader))
        End Sub

        Private Sub ExecutePrintStockTake(target As StockTakeHeader)
            Try
                If target Is Nothing OrElse target.StockTakeID = 0 Then
                    RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.SelectSavedDocFirst)
                    Return
                End If

                ' Ensure details are loaded for printing
                If target.Details Is Nothing OrElse target.Details.Count = 0 Then
                    Dim details = _stockTakeService.GetStockTakeDetails(target.StockTakeID)
                    target.Details = New ObservableCollection(Of StockTakeDetails)(details)
                End If

                ' Attach warehouse name for print
                If Warehouses IsNot Nothing Then
                    Dim wh = Warehouses.FirstOrDefault(Function(w) w.WarehouseID = target.WarehouseID)
                    If wh IsNot Nothing Then target.WarehouseName = wh.WarehouseName
                End If

                Helpers.ReportExporter.ExportStockTakeVoucherToPdf(target)
            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.PrintError)
            End Try
        End Sub

        Private Sub ImportFromExcel()
            Try
                Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
                    .Title  = "استيراد الجرد من Excel",
                    .Filter = "Excel Files (*.xlsx)|*.xlsx",
                    .CheckFileExists = True
                }
                If dlg.ShowDialog() <> True Then Return

                If CurrentStockTake.Details Is Nothing Then
                    CurrentStockTake.Details = New System.Collections.ObjectModel.ObservableCollection(Of StockTakeDetails)()
                End If

                Dim matchedCount As Integer = 0
                Dim unmatchedList As New System.Text.StringBuilder()

                Using doc As DocumentFormat.OpenXml.Packaging.SpreadsheetDocument =
                          DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(dlg.FileName, False)

                    Dim wbPart  = doc.WorkbookPart
                    Dim sheet   = wbPart.Workbook.Sheets.Elements(Of DocumentFormat.OpenXml.Spreadsheet.Sheet)().FirstOrDefault()
                    If sheet Is Nothing Then
                        RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.EmptyImportFile)
                        Return
                    End If

                    Dim wsPart = CType(wbPart.GetPartById(sheet.Id), DocumentFormat.OpenXml.Packaging.WorksheetPart)
                    Dim allRows = wsPart.Worksheet.Descendants(Of DocumentFormat.OpenXml.Spreadsheet.Row)().ToList()
                    Dim sst As DocumentFormat.OpenXml.Packaging.SharedStringTablePart = wbPart.SharedStringTablePart

                    If allRows.Count = 0 Then
                        RaiseEvent RequestSnackbar(Errors.SystemMessages.StockTake.EmptyImportFile)
                        Return
                    End If

                    Dim dataStartIndex As Integer = 1
                    For idx = 0 To Math.Min(9, allRows.Count - 1)
                        Dim scanCells = allRows(idx).Elements(Of DocumentFormat.OpenXml.Spreadsheet.Cell)().ToList()
                        Dim scanVal = GetCellStringValue(scanCells, "A", sst).Trim()
                        If scanVal.Contains("كود") OrElse scanVal.ToLower().Contains("code") OrElse scanVal.ToLower().Contains("barcode") Then
                            dataStartIndex = idx + 1
                            Exit For
                        End If
                    Next

                    For rowIdx = dataStartIndex To allRows.Count - 1
                        Dim cells = allRows(rowIdx).Elements(Of DocumentFormat.OpenXml.Spreadsheet.Cell)().ToList()
                        If cells.Count = 0 Then Continue For

                        Dim codeVal = GetCellStringValue(cells, "A", sst).Trim()
                        Dim qtyStr  = GetCellStringValue(cells, "B", sst).Trim()
                        If String.IsNullOrEmpty(codeVal) Then Continue For

                        Dim qty As Decimal = 0
                        Decimal.TryParse(qtyStr, System.Globalization.NumberStyles.Any,
                                         System.Globalization.CultureInfo.InvariantCulture, qty)

                        Dim prod = AvailableProducts.FirstOrDefault(
                            Function(p) (Not String.IsNullOrEmpty(p.Barcode) AndAlso p.Barcode = codeVal) OrElse
                                        p.ProductID.ToString() = codeVal OrElse
                                        (Not String.IsNullOrEmpty(p.ProductName) AndAlso
                                         p.ProductName.ToLower() = codeVal.ToLower()))

                        If prod IsNot Nothing Then
                            Dim newDetail As New StockTakeDetails() With {
                                .ProductID   = prod.ProductID,
                                .ProductCode = If(Not String.IsNullOrEmpty(prod.Barcode), prod.Barcode, prod.ProductID.ToString()),
                                .ProductName = prod.ProductName,
                                .ActualQuantity = qty
                            }
                            Try
                                Dim costRes = _inventoryService.GetProductCostByPolicy(prod.ProductID, CurrentStockTake.WarehouseID, "StockTake")
                                Dim policyCost = If(costRes IsNot Nothing, costRes.ResolvedCost, 0D)
                                newDetail.CostPrice = If(policyCost > 0, policyCost, prod.PurchasePrice)
                            Catch
                                newDetail.CostPrice = prod.PurchasePrice
                            End Try
                            Try
                                newDetail.SystemQuantity = _inventoryService.GetStockByProduct(prod.ProductID, CurrentStockTake.WarehouseID)
                            Catch
                                newDetail.SystemQuantity = 0
                            End Try
                            
                            AttachDetailHandler(newDetail)
                            CurrentStockTake.Details.Add(newDetail)
                            matchedCount += 1
                        Else
                            unmatchedList.AppendLine($"  • {codeVal}")
                        End If
                    Next
                End Using

                CurrentStockTake.TotalDifferenceValue = CurrentStockTake.Details.Sum(Function(d) d.DifferenceValue)

                Dim msg = $"✅ تم استيراد {matchedCount} صنف بنجاح."
                If unmatchedList.Length > 0 Then
                    Errors.SnapMessageService.ShowWarning(Errors.SystemMessages.StockTake.ImportPartialSummary(matchedCount), Errors.SystemMessages.StockTake.ImportResultTitle, Errors.SystemMessages.StockTake.ImportPartialDetails(unmatchedList.ToString()))
                Else
                    RaiseEvent RequestSnackbar(msg)
                End If

            Catch ex As Exception
                Helpers.SnackbarService.ShowError(ex, Errors.SystemMessages.StockTake.ImportExcelError)
            End Try
        End Sub

        ' ── OpenXml Helpers ──────────────────
        Private Function GetCellStringValue(cells As List(Of DocumentFormat.OpenXml.Spreadsheet.Cell), colRef As String, sst As DocumentFormat.OpenXml.Packaging.SharedStringTablePart) As String
            Dim cell = cells.FirstOrDefault(Function(c) c.CellReference IsNot Nothing AndAlso c.CellReference.Value.StartsWith(colRef))
            If cell Is Nothing OrElse cell.CellValue Is Nothing Then Return ""

            Dim val = cell.CellValue.Text
            If cell.DataType IsNot Nothing AndAlso cell.DataType.Value = DocumentFormat.OpenXml.Spreadsheet.CellValues.SharedString Then
                If sst IsNot Nothing Then
                    Return sst.SharedStringTable.ElementAt(Integer.Parse(val)).InnerText
                End If
            End If
            Return val
        End Function

        Private Function MakeTextCell(cellRef As String, text As String) As DocumentFormat.OpenXml.Spreadsheet.Cell
            Return New DocumentFormat.OpenXml.Spreadsheet.Cell() With {
                .CellReference = cellRef,
                .DataType      = DocumentFormat.OpenXml.Spreadsheet.CellValues.String,
                .CellValue     = New DocumentFormat.OpenXml.Spreadsheet.CellValue(text)
            }
        End Function

        Private Function MakeNumberCell(cellRef As String, text As String) As DocumentFormat.OpenXml.Spreadsheet.Cell
            Return New DocumentFormat.OpenXml.Spreadsheet.Cell() With {
                .CellReference = cellRef,
                .DataType      = DocumentFormat.OpenXml.Spreadsheet.CellValues.Number,
                .CellValue     = New DocumentFormat.OpenXml.Spreadsheet.CellValue(text)
            }
        End Function

    End Class
End Namespace
