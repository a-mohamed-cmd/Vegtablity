Imports System
Imports System.Collections
Imports System.Collections.Generic
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports Vegtablity.Models

Namespace Controls
    ''' <summary>
    ''' بطاقة الفلتر العميق الذكي المدمجة داخل لوحة تفاصيل السندات (قابلة للطي)
    ''' وتعتمد على أدوات النظام الذكية: NumericMathBox و SearchableDropdown و DateBoxControl.
    ''' </summary>
    Public Class VoucherSmartFilterControl
        Inherits UserControl

        Private _isSyncingPartner As Boolean = False
        Private _isSyncingAccount As Boolean = False

        Public Shared ReadOnly IsExpandedProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(IsExpanded), GetType(Boolean), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(False, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))

        Public Property IsExpanded As Boolean
            Get
                Return CBool(GetValue(IsExpandedProperty))
            End Get
            Set(value As Boolean)
                SetValue(IsExpandedProperty, value)
            End Set
        End Property

        Public Shared ReadOnly HasActiveFiltersProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(HasActiveFilters), GetType(Boolean), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(False))

        Public Property HasActiveFilters As Boolean
            Get
                Return CBool(GetValue(HasActiveFiltersProperty))
            End Get
            Set(value As Boolean)
                SetValue(HasActiveFiltersProperty, value)
            End Set
        End Property

        Public Shared ReadOnly FilterBadgeTextProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(FilterBadgeText), GetType(String), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(String.Empty))

        Public Property FilterBadgeText As String
            Get
                Return CStr(GetValue(FilterBadgeTextProperty))
            End Get
            Set(value As String)
                SetValue(FilterBadgeTextProperty, value)
            End Set
        End Property

        Public Shared ReadOnly ToggleCommandProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ToggleCommand), GetType(ICommand), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(Nothing))

        Public Property ToggleCommand As ICommand
            Get
                Return CType(GetValue(ToggleCommandProperty), ICommand)
            End Get
            Set(value As ICommand)
                SetValue(ToggleCommandProperty, value)
            End Set
        End Property

        Public Shared ReadOnly ClearCommandProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(ClearCommand), GetType(ICommand), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(Nothing))

        Public Property ClearCommand As ICommand
            Get
                Return CType(GetValue(ClearCommandProperty), ICommand)
            End Get
            Set(value As ICommand)
                SetValue(ClearCommandProperty, value)
            End Set
        End Property

        Public Shared ReadOnly VoucherNoValueProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(VoucherNoValue), GetType(Decimal?), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(CType(Nothing, Decimal?), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))

        Public Property VoucherNoValue As Decimal?
            Get
                Return CType(GetValue(VoucherNoValueProperty), Decimal?)
            End Get
            Set(value As Decimal?)
                SetValue(VoucherNoValueProperty, value)
            End Set
        End Property

        Public Shared ReadOnly AmountValueProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(AmountValue), GetType(Decimal?), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(CType(Nothing, Decimal?), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))

        Public Property AmountValue As Decimal?
            Get
                Return CType(GetValue(AmountValueProperty), Decimal?)
            End Get
            Set(value As Decimal?)
                SetValue(AmountValueProperty, value)
            End Set
        End Property

        Public Shared ReadOnly PartnerFilterTextProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(PartnerFilterText), GetType(String), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(String.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                                                      AddressOf OnPartnerFilterTextChanged))

        Public Property PartnerFilterText As String
            Get
                Return CStr(GetValue(PartnerFilterTextProperty))
            End Get
            Set(value As String)
                SetValue(PartnerFilterTextProperty, value)
            End Set
        End Property

        Public Shared ReadOnly AccountFilterTextProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(AccountFilterText), GetType(String), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(String.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                                                      AddressOf OnAccountFilterTextChanged))

        Public Property AccountFilterText As String
            Get
                Return CStr(GetValue(AccountFilterTextProperty))
            End Get
            Set(value As String)
                SetValue(AccountFilterTextProperty, value)
            End Set
        End Property

        Public Shared ReadOnly DescriptionFilterProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(DescriptionFilter), GetType(String), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(String.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))

        Public Property DescriptionFilter As String
            Get
                Return CStr(GetValue(DescriptionFilterProperty))
            End Get
            Set(value As String)
                SetValue(DescriptionFilterProperty, value)
            End Set
        End Property

        Public Shared ReadOnly DateFromProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(DateFrom), GetType(DateTime?), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(CType(Nothing, DateTime?), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))

        Public Property DateFrom As DateTime?
            Get
                Return CType(GetValue(DateFromProperty), DateTime?)
            End Get
            Set(value As DateTime?)
                SetValue(DateFromProperty, value)
            End Set
        End Property

        Public Shared ReadOnly DateToProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(DateTo), GetType(DateTime?), GetType(VoucherSmartFilterControl),
                                        New FrameworkPropertyMetadata(CType(Nothing, DateTime?), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))

        Public Property DateTo As DateTime?
            Get
                Return CType(GetValue(DateToProperty), DateTime?)
            End Get
            Set(value As DateTime?)
                SetValue(DateToProperty, value)
            End Set
        End Property

        Public Shared ReadOnly PartnersSourceProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(PartnersSource), GetType(IEnumerable), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(Nothing, AddressOf OnPartnersSourceChanged))

        Public Property PartnersSource As IEnumerable
            Get
                Return CType(GetValue(PartnersSourceProperty), IEnumerable)
            End Get
            Set(value As IEnumerable)
                SetValue(PartnersSourceProperty, value)
            End Set
        End Property

        Public Shared ReadOnly AccountsSourceProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(AccountsSource), GetType(IEnumerable), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(Nothing, AddressOf OnAccountsSourceChanged))

        Public Property AccountsSource As IEnumerable
            Get
                Return CType(GetValue(AccountsSourceProperty), IEnumerable)
            End Get
            Set(value As IEnumerable)
                SetValue(AccountsSourceProperty, value)
            End Set
        End Property

        Public Shared ReadOnly PartnerWatermarkProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(PartnerWatermark), GetType(String), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata("المستلم...", AddressOf OnPartnerWatermarkChanged))

        Public Property PartnerWatermark As String
            Get
                Return CStr(GetValue(PartnerWatermarkProperty))
            End Get
            Set(value As String)
                SetValue(PartnerWatermarkProperty, value)
            End Set
        End Property

        Public Shared ReadOnly PartnerLabelProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(PartnerLabel), GetType(String), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata("المستلم"))

        Public Property PartnerLabel As String
            Get
                Return CStr(GetValue(PartnerLabelProperty))
            End Get
            Set(value As String)
                SetValue(PartnerLabelProperty, value)
            End Set
        End Property

        Private Shared Sub OnPartnerWatermarkChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, VoucherSmartFilterControl)
            If ctrl Is Nothing Then Return
            Dim raw = If(TryCast(e.NewValue, String), "").Replace("...", "").Trim()
            ctrl.PartnerLabel = If(String.IsNullOrWhiteSpace(raw), "الطرف / الجهة", raw)
        End Sub

        Public Shared ReadOnly AccentColorBrushProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(AccentColorBrush), GetType(Brush), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(New SolidColorBrush(Color.FromRgb(15, 118, 110))))

        Public Property AccentColorBrush As Brush
            Get
                Return CType(GetValue(AccentColorBrushProperty), Brush)
            End Get
            Set(value As Brush)
                SetValue(AccentColorBrushProperty, value)
            End Set
        End Property

        Public Shared ReadOnly AccentBorderBrushProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(AccentBorderBrush), GetType(Brush), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(New SolidColorBrush(Color.FromRgb(209, 250, 229))))

        Public Property AccentBorderBrush As Brush
            Get
                Return CType(GetValue(AccentBorderBrushProperty), Brush)
            End Get
            Set(value As Brush)
                SetValue(AccentBorderBrushProperty, value)
            End Set
        End Property

        Public Shared ReadOnly BadgeBackgroundBrushProperty As DependencyProperty =
            DependencyProperty.Register(NameOf(BadgeBackgroundBrush), GetType(Brush), GetType(VoucherSmartFilterControl),
                                        New PropertyMetadata(New SolidColorBrush(Color.FromRgb(220, 252, 231))))

        Public Property BadgeBackgroundBrush As Brush
            Get
                Return CType(GetValue(BadgeBackgroundBrushProperty), Brush)
            End Get
            Set(value As Brush)
                SetValue(BadgeBackgroundBrushProperty, value)
            End Set
        End Property

        Public Sub New()
            InitializeComponent()
        End Sub

        Private Shared Sub OnPartnersSourceChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, VoucherSmartFilterControl)
            If ctrl IsNot Nothing Then ctrl.RefreshPartnerDropdown(ctrl.PartnerFilterText)
        End Sub

        Private Shared Sub OnAccountsSourceChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, VoucherSmartFilterControl)
            If ctrl IsNot Nothing Then ctrl.RefreshAccountDropdown(ctrl.AccountFilterText)
        End Sub

        Private Shared Sub OnPartnerFilterTextChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, VoucherSmartFilterControl)
            If ctrl Is Nothing OrElse ctrl._isSyncingPartner Then Return
            Dim txt = TryCast(e.NewValue, String)
            If String.IsNullOrWhiteSpace(txt) AndAlso ctrl.PartnerFilterDropdown IsNot Nothing Then
                ctrl.PartnerFilterDropdown.ClearSelection()
                ctrl.RefreshPartnerDropdown(Nothing)
            End If
        End Sub

        Private Shared Sub OnAccountFilterTextChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim ctrl = TryCast(d, VoucherSmartFilterControl)
            If ctrl Is Nothing OrElse ctrl._isSyncingAccount Then Return
            Dim txt = TryCast(e.NewValue, String)
            If String.IsNullOrWhiteSpace(txt) AndAlso ctrl.AccountFilterDropdown IsNot Nothing Then
                ctrl.AccountFilterDropdown.ClearSelection()
                ctrl.RefreshAccountDropdown(Nothing)
            End If
        End Sub

        Private Sub RefreshPartnerDropdown(query As String)
            If PartnerFilterDropdown Is Nothing Then Return
            If PartnersSource Is Nothing Then
                PartnerFilterDropdown.ItemsSource = Nothing
                Return
            End If
            Dim items = PartnersSource.OfType(Of Partner)()
            If String.IsNullOrWhiteSpace(query) Then
                PartnerFilterDropdown.ItemsSource = items.ToList()
            Else
                Dim q = query.Trim()
                PartnerFilterDropdown.ItemsSource = items.Where(Function(p) p IsNot Nothing AndAlso
                    Not String.IsNullOrEmpty(p.PartnerName) AndAlso
                    p.PartnerName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList()
            End If
        End Sub

        Private Sub RefreshAccountDropdown(query As String)
            If AccountFilterDropdown Is Nothing Then Return
            If AccountsSource Is Nothing Then
                AccountFilterDropdown.ItemsSource = Nothing
                Return
            End If
            Dim items = AccountsSource.OfType(Of Account)()
            If String.IsNullOrWhiteSpace(query) Then
                AccountFilterDropdown.ItemsSource = items.ToList()
            Else
                Dim q = query.Trim()
                AccountFilterDropdown.ItemsSource = items.Where(Function(a) a IsNot Nothing AndAlso
                    ((Not String.IsNullOrEmpty(a.AccountName) AndAlso a.AccountName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                     (Not String.IsNullOrEmpty(a.AccountCode) AndAlso a.AccountCode.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))).ToList()
            End If
        End Sub

        Private Sub PartnerDropdown_SearchChanged(sender As Object, e As String)
            _isSyncingPartner = True
            Try
                PartnerFilterText = If(e, String.Empty)
                RefreshPartnerDropdown(e)
            Finally
                _isSyncingPartner = False
            End Try
        End Sub

        Private Sub PartnerDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Partner)
            If selected Is Nothing Then Return
            _isSyncingPartner = True
            Try
                PartnerFilterText = If(selected.PartnerName, String.Empty)
            Finally
                _isSyncingPartner = False
            End Try
        End Sub

        Private Sub AccountDropdown_SearchChanged(sender As Object, e As String)
            _isSyncingAccount = True
            Try
                AccountFilterText = If(e, String.Empty)
                RefreshAccountDropdown(e)
            Finally
                _isSyncingAccount = False
            End Try
        End Sub

        Private Sub AccountDropdown_ItemSelected(sender As Object, e As Object)
            Dim selected = TryCast(e, Account)
            If selected Is Nothing Then Return
            _isSyncingAccount = True
            Try
                AccountFilterText = If(selected.AccountName, String.Empty)
            Finally
                _isSyncingAccount = False
            End Try
        End Sub
    End Class
End Namespace
