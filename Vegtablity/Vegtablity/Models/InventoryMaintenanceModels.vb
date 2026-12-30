Imports System
Imports Vegtablity.ViewModels

Namespace Models

    ''' <summary>
    ''' صنف خام أو عادي غير مدرج في أي وصفة (تبويب 1 - مركز الصيانة)
    ''' </summary>
    Public Class UnassignedIngredientItem
        Inherits BaseViewModel

        Public Property ProductID As Integer
        Public Property ProductName As String
        Public Property ProductNameEn As String
        Public Property Barcode As String
        Public Property ProductType As Integer
        Public Property ProductTypeName As String
        Public Property CategoryID As Integer?
        Public Property CategoryName As String
        Public Property UnitID As Integer?
        Public Property UnitName As String
        Public Property PurchasePrice As Decimal
        Public Property SalePrice As Decimal
        Public Property CurrentStock As Decimal
        Public Property AvgCostPrice As Decimal
        Public Property ResolvedUnitCost As Decimal
        Public Property ExcludeFromRecipeAudit As Boolean
        Public Property IsActive As Boolean

        Private _isSelected As Boolean
        Public Property IsSelected As Boolean
            Get
                Return _isSelected
            End Get
            Set(value As Boolean)
                SetProperty(_isSelected, value)
            End Set
        End Property

        Private _qtyToAssign As Decimal = 1D
        Public Property QtyToAssign As Decimal
            Get
                Return _qtyToAssign
            End Get
            Set(value As Decimal)
                If SetProperty(_qtyToAssign, value) Then
                    OnPropertyChanged(NameOf(EstimatedAddedCost))
                End If
            End Set
        End Property

        Public ReadOnly Property EstimatedAddedCost As Decimal
            Get
                Return Math.Round(QtyToAssign * ResolvedUnitCost, 3)
            End Get
        End Property

        Public ReadOnly Property AuditStatusLabel As String
            Get
                Return If(ExcludeFromRecipeAudit, "مستبعد (بيع مباشر)", "بانتظار الإدراج")
            End Get
        End Property

        Public ReadOnly Property DisplayTitle As String
            Get
                If String.IsNullOrWhiteSpace(Barcode) Then
                    Return ProductName
                End If
                Return $"{ProductName} ({Barcode})"
            End Get
        End Property
    End Class

    ''' <summary>
    ''' خيار في قوائم الاختيار الذكية (وصفة هدف / صنف بديل)
    ''' </summary>
    Public Class MaintenanceProductOption
        Public Property ProductID As Integer
        Public Property ProductName As String
        Public Property Barcode As String
        Public Property ProductType As Integer
        Public Property UnitName As String
        Public Property PurchasePrice As Decimal
        Public Property AvgCostPrice As Decimal

        Public ReadOnly Property ProductTypeBadge As String
            Get
                Select Case ProductType
                    Case 0 : Return "خام"
                    Case 1 : Return "عادي"
                    Case 2 : Return "مصنع"
                    Case 3 : Return "وسيط"
                    Case Else : Return ""
                End Select
            End Get
        End Property

        Public ReadOnly Property DisplayText As String
            Get
                Dim codePart = If(String.IsNullOrWhiteSpace(Barcode), "", $" [{Barcode}]")
                Dim typePart = If(String.IsNullOrWhiteSpace(ProductTypeBadge), "", $" — {ProductTypeBadge}")
                Return $"{ProductName}{codePart}{typePart}"
            End Get
        End Property
    End Class

    ''' <summary>
    ''' نتيجة إلحاق مكونات بوصفة
    ''' </summary>
    Public Class AppendIngredientsResult
        Public Property RecipeID As Integer
        Public Property TargetProductID As Integer
        Public Property AddedCount As Integer
        Public Property UpdatedCount As Integer
        Public Property BatchTotalCost As Decimal
        Public Property UnitCost As Decimal
    End Class

    ''' <summary>
    ''' رصيد سالب في ProductStock مع الوصفات المرتبطة وآخر حركة سحب (تبويب 2)
    ''' </summary>
    Public Class NegativeStockRecipeItem
        Public Property StockID As Integer
        Public Property ProductID As Integer
        Public Property ProductName As String
        Public Property Barcode As String
        Public Property ProductType As Integer
        Public Property ProductTypeName As String
        Public Property CategoryName As String
        Public Property UnitName As String
        Public Property WarehouseID As Integer
        Public Property WarehouseName As String
        Public Property CurrentQty As Decimal
        Public Property AvgCostPrice As Decimal
        Public Property PurchasePrice As Decimal
        Public Property EstimatedShortageValue As Decimal
        Public Property UsedInRecipesCount As Integer
        Public Property AffectedRecipeNames As String
        Public Property LastPullDate As DateTime?
        Public Property LastPullSource As String
        Public Property Last30DaysPullQty As Decimal

        Public ReadOnly Property LastPullDateDisplay As String
            Get
                Return If(LastPullDate.HasValue, LastPullDate.Value.ToString("yyyy-MM-dd HH:mm"), "-")
            End Get
        End Property

        Public ReadOnly Property HasAffectedRecipes As Boolean
            Get
                Return UsedInRecipesCount > 0
            End Get
        End Property

        Public ReadOnly Property CanSwapInRecipes As Boolean
            Get
                Return UsedInRecipesCount > 0
            End Get
        End Property

        Public ReadOnly Property CanTransferStockOnly As Boolean
            Get
                Return UsedInRecipesCount = 0
            End Get
        End Property
    End Class

    ''' <summary>
    ''' معاينة أثر استبدال مكون داخل وصفة قبل التنفيذ
    ''' </summary>
    Public Class IngredientSwapPreviewItem
        Inherits BaseViewModel

        Public Property RecipeID As Integer
        Public Property RecipeProductID As Integer
        Public Property RecipeProductName As String
        Public Property WarehouseID As Integer?
        Public Property WarehouseName As String
        Public Property YieldQty As Decimal
        Public Property OldQty As Decimal
        Public Property NewQty As Decimal
        Public Property OldUnitCost As Decimal
        Public Property NewUnitCost As Decimal
        Public Property CurrentBatchTotalCost As Decimal
        Public Property ProjectedBatchTotalCost As Decimal
        Public Property CostDelta As Decimal
        Public Property WouldCreateCycle As Boolean
        Public Property TargetAlreadyContainsNew As Boolean

        Private _isSelected As Boolean = True
        Public Property IsSelected As Boolean
            Get
                Return _isSelected
            End Get
            Set(value As Boolean)
                If WouldCreateCycle Then
                    _isSelected = False
                    OnPropertyChanged()
                    Return
                End If
                SetProperty(_isSelected, value)
            End Set
        End Property

        Public ReadOnly Property StatusBadge As String
            Get
                If WouldCreateCycle Then Return "ممنوع (دورة دائرية)"
                If TargetAlreadyContainsNew Then Return "سيتم دمج الكمية"
                Return "جاهز للاستبدال"
            End Get
        End Property
    End Class

    ''' <summary>
    ''' سطر معاينة بطاقة جرد التسوية المصاحبة لاستبدال مكوّن برصيد سالب
    ''' </summary>
    Public Class SwapStockTakePreviewLine
        Public Property LineOrder As Integer
        Public Property RoleLabel As String
        Public Property WarehouseID As Integer
        Public Property WarehouseName As String
        Public Property ProductID As Integer
        Public Property ProductName As String
        Public Property Barcode As String
        Public Property UnitName As String
        Public Property SystemQuantity As Decimal
        Public Property DeductedQty As Decimal
        Public Property ActualQuantity As Decimal
        Public Property DifferenceQuantity As Decimal
        Public Property CostPrice As Decimal
        Public Property DifferenceValue As Decimal
        Public Property HasNegativeOldStock As Boolean
        Public Property ConversionRatio As Decimal
        Public Property StockTakeCostMode As String
    End Class

    ''' <summary>
    ''' نتيجة تنفيذ استبدال المكوّن (وعدد الوصفات + رقم ورقة الجرد المعتمدة إن وُجدت)
    ''' </summary>
    Public Class IngredientSwapExecuteResult
        Public Property SwappedRecipesCount As Integer
        Public Property StockTakeID As Integer?
        Public Property AppliedStockTake As Boolean
    End Class

    ''' <summary>
    ''' تكلفة ورصيد الصنف المحسوبة ديناميكياً وفق إعدادات تكلفة المخزون والمخزن النشط
    ''' </summary>
    Public Class IngredientCostContextResult
        Public Property ProductID As Integer
        Public Property UnitCost As Decimal
        Public Property CurrentStock As Decimal
        Public Property CostPolicyMode As String
        Public Property CostPolicyArabic As String
    End Class

    ''' <summary>
    ''' بند مخالفة أو ثغرة في سلامة الوصفات (تبويب 3)
    ''' </summary>
    Public Class RecipeIntegrityIssueItem
        Public Property IssueCode As String
        Public Property Severity As String
        Public Property SeverityOrder As Integer
        Public Property IssueTitle As String
        Public Property EntityType As String
        Public Property EntityID As Integer
        Public Property RelatedProductID As Integer
        Public Property ProductName As String
        Public Property ProductType As Integer
        Public Property WarehouseID As Integer?
        Public Property WarehouseName As String
        Public Property DetailsText As String
        Public Property SuggestedAction As String
        Public Property CurrentValue As Decimal
        Public Property ExpectedValue As Decimal

        Public ReadOnly Property CanQuickRecalc As Boolean
            Get
                Return String.Equals(IssueCode, "COST_DRIFT", StringComparison.OrdinalIgnoreCase) OrElse
                       String.Equals(IssueCode, "ZERO_QTY_OR_COST", StringComparison.OrdinalIgnoreCase)
            End Get
        End Property

        Public ReadOnly Property CanOpenInRecipePage As Boolean
            Get
                Return String.Equals(IssueCode, "MISSING_RECIPE", StringComparison.OrdinalIgnoreCase) AndAlso
                       RelatedProductID > 0
            End Get
        End Property
    End Class

    ''' <summary>
    ''' سجل عمليات مركز الصيانة
    ''' </summary>
    Public Class MaintenanceAuditLogEntry
        Public Property AuditID As Long
        Public Property ActionType As String
        Public Property ActionTypeArabic As String
        Public Property PrimaryProductID As Integer?
        Public Property PrimaryProductName As String
        Public Property TargetProductID As Integer?
        Public Property TargetProductName As String
        Public Property AffectedCount As Integer
        Public Property DetailsJson As String
        Public Property Notes As String
        Public Property UserName As String
        Public Property DeviceName As String
        Public Property CreatedAt As DateTime

        Public ReadOnly Property HasDetailsJson As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(DetailsJson)
            End Get
        End Property

        Public ReadOnly Property CreatedAtDisplay As String
            Get
                Return CreatedAt.ToString("yyyy-MM-dd HH:mm")
            End Get
        End Property
    End Class

End Namespace
