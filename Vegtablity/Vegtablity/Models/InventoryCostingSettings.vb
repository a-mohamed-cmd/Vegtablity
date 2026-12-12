Imports System

Namespace Models
    ''' <summary>
    ''' نموذج إعدادات تسعير وتكلفة المخزون الموحدة على مستوى قاعدة البيانات والنظام
    ''' </summary>
    Public Class InventoryCostingSettings
        Public Property SettingID As Integer = 1
        Public Property PurchaseInvoicePriceMode As String = "LastPurchasePrice"
        Public Property TransferRawNormalCostMode As String = "LastPurchasePrice"
        Public Property TransferManufacturedCostMode As String = "AvgCostThenCatalog"
        Public Property WastageCostMode As String = "AvgCostPrice"
        Public Property StockTakeCostMode As String = "AvgCostPrice"
        Public Property RecipeCostCalculationMode As String = "AvgCostPrice"
        Public Property FilterTransferProductsByWarehouseStock As Boolean = True
        Public Property ManufacturedCostPriorityMode As String = "AvgCostThenCatalog"
        Public Property IsApproved As Boolean = False
        Public Property UpdatedBy As String = "System"
        Public Property UpdatedAt As DateTime = DateTime.Now
    End Class

    ''' <summary>
    ''' خيار اختياري لقوائم SearchableDropdown في إعدادات تكلفة المخزون
    ''' </summary>
    Public Class CostingOptionItem
        Public Property Key As String
        Public Property TitleAr As String
        Public Property DescriptionAr As String

        Public ReadOnly Property DisplayText As String
            Get
                Return TitleAr
            End Get
        End Property
    End Class

    ''' <summary>
    ''' نتيجة تسعير الصنف الموحدة وفق أولوية الإعدادات ونوع الصنف
    ''' </summary>
    Public Class ProductCostResolutionResult
        Public Property ResolvedCost As Decimal
        Public Property AvgCostPrice As Decimal
        Public Property LastPurchasePrice As Decimal
        Public Property RecipeCost As Decimal
        Public Property CatalogPurchasePrice As Decimal
        Public Property SupplierQuotePrice As Decimal
        Public Property PriceSource As String
        Public Property PolicyApplied As String
        Public Property ProductType As Integer = 1
        Public Property StockQuantity As Decimal
    End Class

    ''' <summary>
    ''' ملخص إعادة احتساب تكلفة الوصفات للمنتجات المصنّعة والوسيطة
    ''' </summary>
    Public Class RecipeCostRecalcSummary
        Public Property AffectedRecipesCount As Integer
        Public Property TotalEvaluatedRows As Integer
        Public Property ChangedRowsCount As Integer
        Public Property IncreasedCount As Integer
        Public Property DecreasedCount As Integer
        Public Property UnchangedCount As Integer
        Public Property ModeUsed As String = "AvgCostPrice"
    End Class

    ''' <summary>
    ''' صف مقارنة تكلفة وصفة قبل وبعد التحديث (من محرك التريجر الموحّد)
    ''' </summary>
    Public Class RecipeCostComparisonItem
        Public Property ProductID As Integer
        Public Property ProductName As String
        Public Property ProductType As Integer
        Public Property WarehouseID As Integer
        Public Property WarehouseName As String
        Public Property OldCost As Decimal
        Public Property NewCost As Decimal
        Public Property CostDelta As Decimal
        Public Property HasChanged As Boolean

        Public ReadOnly Property ProductTypeBadge As String
            Get
                Return If(ProductType = 3, "وسيط (3)", "نهائي (2)")
            End Get
        End Property

        Public ReadOnly Property OldCostFormatted As String
            Get
                Return $"{OldCost:N3}"
            End Get
        End Property

        Public ReadOnly Property NewCostFormatted As String
            Get
                Return $"{NewCost:N3}"
            End Get
        End Property

        Public ReadOnly Property DeltaFormatted As String
            Get
                If CostDelta > 0D Then Return $"+{CostDelta:N3}"
                If CostDelta < 0D Then Return $"{CostDelta:N3}"
                Return "0.000"
            End Get
        End Property

        Public ReadOnly Property DeltaForegroundHex As String
            Get
                If CostDelta > 0D Then Return "#DC2626"
                If CostDelta < 0D Then Return "#059669"
                Return "#64748B"
            End Get
        End Property

        Public ReadOnly Property StatusBadge As String
            Get
                If CostDelta > 0D Then Return "⬆️ ارتفعت"
                If CostDelta < 0D Then Return "⬇️ انخفضت"
                Return "➖ ثابتة"
            End Get
        End Property
    End Class

    Public Class RecipeCostRecalcResult
        Public Property Summary As New RecipeCostRecalcSummary()
        Public Property Items As New List(Of RecipeCostComparisonItem)()
    End Class

    ''' <summary>
    ''' عنصر شرح مبسّط لآلية وترتيب أولوية احتساب السعر بعد حفظ الإعدادات
    ''' </summary>
    Public Class CostingPriorityExplanationItem
        Public Property ModuleIcon As String
        Public Property ModuleTitle As String
        Public Property ActivePolicyTitle As String
        Public Property PriorityChainText As String
        Public Property ImportantNote As String
    End Class
End Namespace
