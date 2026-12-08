Imports System.Collections.ObjectModel
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Models

Namespace ViewModels
    Public Class SettingsViewModel
        Inherits BaseViewModel

        Private ReadOnly _settingsService As New Services.SettingsService()
        Private ReadOnly _hrService As New Services.HRService()
        Private ReadOnly _integrationService As New Services.Integrations.IntegrationManagerService()
        Private ReadOnly _inventoryService As New Services.InventoryService()

        ' ===== Units =====
        Private _units As ObservableCollection(Of Unit)
        Private _selectedUnit As Unit
        Private _editUnitName As String
        Private _isEditingUnit As Boolean
        Private _unitNameError As String

        ' ===== Categories =====
        Private _categories As ObservableCollection(Of Category)
        Private _selectedCategory As Category
        Private _editCatName As String
        Private _isEditingCategory As Boolean
        Private _catNameError As String

        ' ===== Warehouses =====
        Private _warehouses As ObservableCollection(Of Warehouse)
        Private _selectedWarehouse As Warehouse
        Private _editWarehouseName As String
        Private _editWarehouseAddress As String
        Private _editWarehouseKeeper As String
        Private _isEditingWarehouse As Boolean
        Private _warehouseNameError As String

        ' ===== Status & Readiness =====
        Private _statusMessage As String
        Private _selectedTabIndex As Integer
        Private _companyInfo As CompanyInfo
        Private _readinessReport As Helpers.SetupReadinessReport

        Public Sub New()
            LoadData()
        End Sub

#Region "Properties - Units"
        Public Property Units As ObservableCollection(Of Unit)
            Get
                Return _units
            End Get
            Set(value As ObservableCollection(Of Unit))
                SetProperty(_units, value)
            End Set
        End Property

        Public Property SelectedUnit As Unit
            Get
                Return _selectedUnit
            End Get
            Set(value As Unit)
                SetProperty(_selectedUnit, value)
                If value IsNot Nothing Then
                    EditUnitName = value.UnitName
                    IsEditingUnit = True
                    UnitNameError = Nothing
                End If
            End Set
        End Property

        Public Property EditUnitName As String
            Get
                Return _editUnitName
            End Get
            Set(value As String)
                SetProperty(_editUnitName, value)
                If Not String.IsNullOrEmpty(value) Then UnitNameError = Nothing
            End Set
        End Property

        Public Property IsEditingUnit As Boolean
            Get
                Return _isEditingUnit
            End Get
            Set(value As Boolean)
                SetProperty(_isEditingUnit, value)
            End Set
        End Property

        Public Property UnitNameError As String
            Get
                Return _unitNameError
            End Get
            Set(value As String)
                SetProperty(_unitNameError, value)
            End Set
        End Property
#End Region

#Region "Properties - Categories"
        Public Property Categories As ObservableCollection(Of Category)
            Get
                Return _categories
            End Get
            Set(value As ObservableCollection(Of Category))
                SetProperty(_categories, value)
            End Set
        End Property

        Public Property SelectedCategory As Category
            Get
                Return _selectedCategory
            End Get
            Set(value As Category)
                SetProperty(_selectedCategory, value)
                If value IsNot Nothing Then
                    EditCatName = value.CatName
                    IsEditingCategory = True
                    CatNameError = Nothing
                End If
            End Set
        End Property

        Public Property EditCatName As String
            Get
                Return _editCatName
            End Get
            Set(value As String)
                SetProperty(_editCatName, value)
                If Not String.IsNullOrEmpty(value) Then CatNameError = Nothing
            End Set
        End Property

        Public Property IsEditingCategory As Boolean
            Get
                Return _isEditingCategory
            End Get
            Set(value As Boolean)
                SetProperty(_isEditingCategory, value)
            End Set
        End Property

        Public Property CatNameError As String
            Get
                Return _catNameError
            End Get
            Set(value As String)
                SetProperty(_catNameError, value)
            End Set
        End Property
#End Region

#Region "Properties - Warehouses"
        Public Property Warehouses As ObservableCollection(Of Warehouse)
            Get
                Return _warehouses
            End Get
            Set(value As ObservableCollection(Of Warehouse))
                SetProperty(_warehouses, value)
            End Set
        End Property

        Public Property SelectedWarehouse As Warehouse
            Get
                Return _selectedWarehouse
            End Get
            Set(value As Warehouse)
                SetProperty(_selectedWarehouse, value)
                If value IsNot Nothing Then
                    EditWarehouseName = value.WarehouseName
                    EditWarehouseAddress = value.Address
                    EditWarehouseKeeper = value.KeeperName
                    IsEditingWarehouse = True
                    WarehouseNameError = Nothing
                End If
            End Set
        End Property

        Public Property EditWarehouseName As String
            Get
                Return _editWarehouseName
            End Get
            Set(value As String)
                SetProperty(_editWarehouseName, value)
                If Not String.IsNullOrEmpty(value) Then WarehouseNameError = Nothing
            End Set
        End Property

        Public Property EditWarehouseAddress As String
            Get
                Return _editWarehouseAddress
            End Get
            Set(value As String)
                SetProperty(_editWarehouseAddress, value)
            End Set
        End Property

        Public Property EditWarehouseKeeper As String
            Get
                Return _editWarehouseKeeper
            End Get
            Set(value As String)
                SetProperty(_editWarehouseKeeper, value)
            End Set
        End Property

        Public Property IsEditingWarehouse As Boolean
            Get
                Return _isEditingWarehouse
            End Get
            Set(value As Boolean)
                SetProperty(_isEditingWarehouse, value)
            End Set
        End Property

        Public Property WarehouseNameError As String
            Get
                Return _warehouseNameError
            End Get
            Set(value As String)
                SetProperty(_warehouseNameError, value)
            End Set
        End Property
#End Region

#Region "Properties - Status & Readiness"
        Public Property StatusMessage As String
            Get
                Return _statusMessage
            End Get
            Set(value As String)
                SetProperty(_statusMessage, value)
                Errors.SnapMessageService.ShowFromStatusMessage(value, "SettingsViewModel")
            End Set
        End Property

        Public Property SelectedTabIndex As Integer
            Get
                Return _selectedTabIndex
            End Get
            Set(value As Integer)
                SetProperty(_selectedTabIndex, value)
            End Set
        End Property

        Public Property ReadinessReport As Helpers.SetupReadinessReport
            Get
                Return _readinessReport
            End Get
            Set(value As Helpers.SetupReadinessReport)
                SetProperty(_readinessReport, value)
            End Set
        End Property

        Public ReadOnly Property RefreshReadinessCommand As ICommand
            Get
                Return New Helpers.RelayCommand(Sub(o) RefreshReadiness())
            End Get
        End Property

        Public ReadOnly Property NavigateToMissingCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteNavigateToMissing)
            End Get
        End Property
#End Region

#Region "Commands - Units"
        Public ReadOnly Property SaveUnitCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteSaveUnit)
            End Get
        End Property

        Public ReadOnly Property NewUnitCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteNewUnit)
            End Get
        End Property

        Public ReadOnly Property DeleteUnitCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteDeleteUnit, Function(o) SelectedUnit IsNot Nothing)
            End Get
        End Property
#End Region

#Region "Commands - Categories"
        Public ReadOnly Property SaveCategoryCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteSaveCategory)
            End Get
        End Property

        Public ReadOnly Property NewCategoryCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteNewCategory)
            End Get
        End Property

        Public ReadOnly Property DeleteCategoryCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteDeleteCategory, Function(o) SelectedCategory IsNot Nothing)
            End Get
        End Property
#End Region

#Region "Commands - Warehouses"
        Public ReadOnly Property SaveWarehouseCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteSaveWarehouse)
            End Get
        End Property

        Public ReadOnly Property NewWarehouseCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteNewWarehouse)
            End Get
        End Property

        Public ReadOnly Property DeleteWarehouseCommand As ICommand
            Get
                Return New Helpers.RelayCommand(AddressOf ExecuteDeleteWarehouse, Function(o) SelectedWarehouse IsNot Nothing)
            End Get
        End Property
#End Region

#Region "Methods"
        Private Sub LoadData()
            Try
                Units = New ObservableCollection(Of Unit)(_settingsService.GetAllUnits())
                Categories = New ObservableCollection(Of Category)(_settingsService.GetAllCategories())
                Warehouses = New ObservableCollection(Of Warehouse)(_settingsService.GetAllWarehouses())
                _companyInfo = _settingsService.GetCompanyInfo()
                EvaluateReadiness(_companyInfo)
            Catch ex As Exception
                StatusMessage = "خطأ في تحميل البيانات: " & ex.Message
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Settings.LoadError, "SettingsViewModel")
                EvaluateReadiness(If(_companyInfo, New CompanyInfo()))
            End Try
        End Sub

        ''' <summary>
        ''' يعيد تحميل حالة الإعدادات العامة وتحديث نسبة الجاهزية وإرشادات النواقص.
        ''' </summary>
        Public Sub RefreshReadiness()
            Try
                _companyInfo = _settingsService.GetCompanyInfo()
            Catch
                If _companyInfo Is Nothing Then _companyInfo = New CompanyInfo()
            End Try
            EvaluateReadiness(_companyInfo)
        End Sub

        ''' <summary>
        ''' يفحص عناصر الإعدادات الأساسية ويحسب نسبة الجاهزية؛ تختفي الإرشادات عند وصول النسبة إلى 100%.
        ''' </summary>
        Public Sub EvaluateReadiness(Optional companyOverride As CompanyInfo = Nothing)
            Dim company = If(companyOverride, If(_companyInfo, New CompanyInfo()))
            Dim hasUnits = Units IsNot Nothing AndAlso Units.Count > 0
            Dim hasCategories = Categories IsNot Nothing AndAlso Categories.Count > 0
            Dim hasWarehouses = Warehouses IsNot Nothing AndAlso Warehouses.Count > 0
            Dim hasCompanyIdentity = Helpers.SetupReadinessEvaluator.IsCompanyIdentityReady(company)
            Dim hasCompanyContact = Helpers.SetupReadinessEvaluator.IsCompanyContactReady(company)

            Dim checks As New List(Of Helpers.SetupReadinessItem) From {
                New Helpers.SetupReadinessItem With {
                    .Key = "Units",
                    .Title = "وحدات القياس",
                    .Hint = "أضف وحدة قياس واحدة على الأقل (حبة، كرتون، كيلو...) لبدء تعريف الأصناف.",
                    .Weight = 15,
                    .IsCompleted = hasUnits,
                    .TargetTabIndex = 0
                },
                New Helpers.SetupReadinessItem With {
                    .Key = "Categories",
                    .Title = "تصنيفات الأصناف",
                    .Hint = "أضف تصنيفاً واحداً على الأقل لتنظيم الأصناف وتقارير المبيعات والمخزون.",
                    .Weight = 15,
                    .IsCompleted = hasCategories,
                    .TargetTabIndex = 1
                },
                New Helpers.SetupReadinessItem With {
                    .Key = "Warehouses",
                    .Title = "المخازن والمستودعات",
                    .Hint = "أنشئ مخزناً واحداً على الأقل لضبط الأرصدة وحركات الفواتير.",
                    .Weight = 15,
                    .IsCompleted = hasWarehouses,
                    .TargetTabIndex = 2
                },
                New Helpers.SetupReadinessItem With {
                    .Key = "CompanyIdentity",
                    .Title = "اسم الشركة والعملة",
                    .Hint = "أدخل اسم الشركة ورمز العملة/العملة الصغرى في تبويب بيانات الشركة لظهورها بالفواتير والتفقيط.",
                    .Weight = 25,
                    .IsCompleted = hasCompanyIdentity,
                    .TargetTabIndex = 3
                },
                New Helpers.SetupReadinessItem With {
                    .Key = "CompanyContact",
                    .Title = "رقم التواصل والعنوان الرسمي",
                    .Hint = "أكمل رقم التواصل والعنوان الرسمي في تبويب بيانات الشركة لاعتمادهما بترويسة المطبوعات.",
                    .Weight = 15,
                    .IsCompleted = hasCompanyContact,
                    .TargetTabIndex = 3
                }
            }

            ' الربط الذري مع ضوابط احتساب الرواتب والموارد البشرية عند تفعيلها
            If company.EnableHR Then
                Dim hrReady As Boolean = False
                Try
                    Dim rules = _hrService.GetPayrollSettings()
                    Dim leaveCount = _hrService.GetLeaveTypes().Count()
                    hrReady = Helpers.SetupReadinessEvaluator.IsPayrollFullyReady(rules, leaveCount)
                Catch
                    hrReady = False
                End Try

                checks.Add(New Helpers.SetupReadinessItem With {
                    .Key = "HRPayrollRules",
                    .Title = "ضوابط احتساب الرواتب (الموارد البشرية)",
                    .Hint = "نظام الموارد البشرية مفعّل، وتحتاج ضوابط احتساب الرواتب إلى مراجعة واعتماد في شاشة ضوابط الرواتب.",
                    .Weight = 15,
                    .IsCompleted = hrReady,
                    .TargetFormName = "HRSettings",
                    .TargetTabIndex = 0
                })
            End If

            ' الربط الذري مع إعدادات الربط وبوابات الدفع والتوصيل عند تفعيل أي بوابة
            If company.HasAnyIntegrationEnabled Then
                Dim intReady As Boolean = False
                Dim pendingNames As String = ""
                Try
                    Dim enabledProviders = _integrationService.GetProviders(onlyEnabled:=True)
                    Dim incomplete = enabledProviders.Where(Function(p) Not Helpers.SetupReadinessEvaluator.IsProviderConfiguredAndVerified(p)).ToList()
                    intReady = (enabledProviders.Count > 0 AndAlso incomplete.Count = 0)
                    If incomplete.Count > 0 Then
                        pendingNames = String.Join("، ", incomplete.Select(Function(p) p.ProviderNameAr))
                    End If
                Catch
                    intReady = False
                End Try

                checks.Add(New Helpers.SetupReadinessItem With {
                    .Key = "IntegrationGateways",
                    .Title = "جاهزية بوابات الدفع والربط المفعّلة",
                    .Hint = If(String.IsNullOrWhiteSpace(pendingNames),
                               "أكمل مفاتيح الربط واختبر الاتصال واحفظ الإعدادات للبوابات المفعّلة.",
                               $"بوابات مفعّلة تنتظر اختبار الاتصال والحفظ: {pendingNames}"),
                    .Weight = 15,
                    .IsCompleted = intReady,
                    .TargetFormName = "IntegrationSettings",
                    .TargetTabIndex = 0
                })
            End If

            ' الربط الذري مع إعدادات تسعير وتكلفة المخزون والوصفات
            Dim costingApproved As Boolean = False
            Try
                Dim costing = _inventoryService.GetInventoryCostingSettings()
                costingApproved = Helpers.SetupReadinessEvaluator.IsInventoryCostingApproved(costing)
            Catch
                costingApproved = False
            End Try
            checks.Add(New Helpers.SetupReadinessItem With {
                .Key = "InventoryCostingSettings",
                .Title = "سياسات تسعير وتكلفة المخزون والوصفات",
                .Hint = "النظام يستخدم الإعدادات التلقائية حالياً — راجع طريقة تسعير المشتريات والتحويلات والهوالك والوصفات واضغط «حفظ واعتماد».",
                .Weight = 15,
                .IsCompleted = costingApproved,
                .TargetFormName = "InventoryCostingSettings",
                .TargetTabIndex = 0
            })

            ReadinessReport = Helpers.SetupReadinessEvaluator.Evaluate(
                checks,
                "جميع الإعدادات الأساسية والمربوطة مكتملة وجاهزة لبدء العمل",
                "الإعدادات العامة والإعدادات المرتبطة غير مكتملة بعد",
                "مطلوب استكمال الإعدادات التأسيسية قبل بدء التشغيل",
                "أكمل النواقص الموضحة أدناه أو انتقل مباشرة لإعداداتها للوصول إلى 100%؛ سيختفي هذا التنبيه تلقائياً عند اتمام الجاهزية."
            )
        End Sub

        Private Sub ExecuteNavigateToMissing(param As Object)
            Dim item = TryCast(param, Helpers.SetupReadinessItem)
            If item Is Nothing Then Return
            If Not String.IsNullOrWhiteSpace(item.TargetFormName) Then
                Helpers.SetupReadinessHub.RequestNavigation(item.TargetFormName, item.TargetTabIndex)
            ElseIf item.TargetTabIndex >= 0 Then
                SelectedTabIndex = item.TargetTabIndex
            End If
        End Sub

        ' --- Units ---
        Private Sub ExecuteNewUnit(obj As Object)
            SelectedUnit = Nothing
            EditUnitName = ""
            IsEditingUnit = False
            UnitNameError = Nothing
        End Sub

        Private Sub ExecuteSaveUnit(obj As Object)
            UnitNameError = Helpers.ValidationHelper.IsRequired(EditUnitName, "اسم الوحدة")
            If UnitNameError IsNot Nothing Then Return

            Try
                Dim u As New Unit With {
                    .UnitID = If(IsEditingUnit AndAlso SelectedUnit IsNot Nothing, SelectedUnit.UnitID, 0),
                    .UnitName = EditUnitName
                }
                _settingsService.SaveUnit(u)
                StatusMessage = If(u.UnitID = 0, Errors.SystemMessages.Settings.UnitAddedSuccess, Errors.SystemMessages.Settings.UnitUpdatedSuccess)
                LoadData()
                ExecuteNewUnit(Nothing)
            Catch ex As Exception
                StatusMessage = "خطأ: " & ex.Message
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Settings.SaveUnitError, "SettingsViewModel")
            End Try
        End Sub

        Private Sub ExecuteDeleteUnit(obj As Object)
            If SelectedUnit Is Nothing Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Settings.ConfirmDeactivateUnit, Errors.SystemMessages.Settings.ConfirmDeactivateTitle, Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _settingsService.DeleteUnit(SelectedUnit.UnitID)
                    StatusMessage = Errors.SystemMessages.Settings.UnitDeactivatedSuccess
                    LoadData()
                    ExecuteNewUnit(Nothing)
                Catch ex As Exception
                    StatusMessage = "خطأ: " & ex.Message
                    Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Settings.DeactivateUnitError, "SettingsViewModel")
                End Try
            End If
        End Sub

        ' --- Categories ---
        Private Sub ExecuteNewCategory(obj As Object)
            SelectedCategory = Nothing
            EditCatName = ""
            IsEditingCategory = False
            CatNameError = Nothing
        End Sub

        Private Sub ExecuteSaveCategory(obj As Object)
            CatNameError = Helpers.ValidationHelper.IsRequired(EditCatName, "اسم التصنيف")
            If CatNameError IsNot Nothing Then Return

            Try
                Dim c As New Category With {
                    .CatID = If(IsEditingCategory AndAlso SelectedCategory IsNot Nothing, SelectedCategory.CatID, 0),
                    .CatName = EditCatName
                }
                _settingsService.SaveCategory(c)
                StatusMessage = If(c.CatID = 0, Errors.SystemMessages.Settings.CategoryAddedSuccess, Errors.SystemMessages.Settings.CategoryUpdatedSuccess)
                LoadData()
                ExecuteNewCategory(Nothing)
            Catch ex As Exception
                StatusMessage = "خطأ: " & ex.Message
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Settings.SaveCategoryError, "SettingsViewModel")
            End Try
        End Sub

        Private Sub ExecuteDeleteCategory(obj As Object)
            If SelectedCategory Is Nothing Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Settings.ConfirmDeactivateCategory, Errors.SystemMessages.Settings.ConfirmDeactivateTitle, Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _settingsService.DeleteCategory(SelectedCategory.CatID)
                    StatusMessage = Errors.SystemMessages.Settings.CategoryDeactivatedSuccess
                    LoadData()
                    ExecuteNewCategory(Nothing)
                Catch ex As Exception
                    StatusMessage = "خطأ: " & ex.Message
                    Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Settings.DeactivateCategoryError, "SettingsViewModel")
                End Try
            End If
        End Sub

        ' --- Warehouses ---
        Private Sub ExecuteNewWarehouse(obj As Object)
            SelectedWarehouse = Nothing
            EditWarehouseName = ""
            EditWarehouseAddress = ""
            EditWarehouseKeeper = ""
            IsEditingWarehouse = False
            WarehouseNameError = Nothing
        End Sub

        Private Sub ExecuteSaveWarehouse(obj As Object)
            WarehouseNameError = Helpers.ValidationHelper.IsRequired(EditWarehouseName, "اسم المخزن")
            If WarehouseNameError IsNot Nothing Then Return

            Try
                Dim w As New Warehouse With {
                    .WarehouseID = If(IsEditingWarehouse AndAlso SelectedWarehouse IsNot Nothing, SelectedWarehouse.WarehouseID, 0),
                    .WarehouseName = EditWarehouseName,
                    .Address = EditWarehouseAddress,
                    .KeeperName = EditWarehouseKeeper
                }
                _settingsService.SaveWarehouse(w)
                StatusMessage = If(w.WarehouseID = 0, Errors.SystemMessages.Settings.WarehouseAddedSuccess, Errors.SystemMessages.Settings.WarehouseUpdatedSuccess)
                LoadData()
                ExecuteNewWarehouse(Nothing)
            Catch ex As Exception
                StatusMessage = "خطأ: " & ex.Message
                Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Settings.SaveWarehouseError, "SettingsViewModel")
            End Try
        End Sub

        Private Sub ExecuteDeleteWarehouse(obj As Object)
            If SelectedWarehouse Is Nothing Then Return
            If Errors.SnapMessageService.Confirm(Errors.SystemMessages.Settings.ConfirmDeactivateWarehouse, Errors.SystemMessages.Settings.ConfirmDeactivateTitle, Errors.SnapConfirmIntent.DangerDelete) Then
                Try
                    _settingsService.DeleteWarehouse(SelectedWarehouse.WarehouseID)
                    StatusMessage = Errors.SystemMessages.Settings.WarehouseDeactivatedSuccess
                    LoadData()
                    ExecuteNewWarehouse(Nothing)
                Catch ex As Exception
                    StatusMessage = "خطأ: " & ex.Message
                    Errors.SnapMessageService.ShowError(ex, Errors.SystemMessages.Settings.DeactivateWarehouseError, "SettingsViewModel")
                End Try
            End If
        End Sub
#End Region

    End Class
End Namespace
