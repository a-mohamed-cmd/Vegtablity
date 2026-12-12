Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media.Animation
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Public Class QuoteDashboardPage

        Private ReadOnly Property VM As QuoteDashboardViewModel
            Get
                Return TryCast(Me.DataContext, QuoteDashboardViewModel)
            End Get
        End Property

        Public Sub New()
            InitializeComponent()
        End Sub

        Private _hasLoadedOnce As Boolean = False

        Private Sub Page_Loaded(sender As Object, e As RoutedEventArgs)
            If VM Is Nothing Then Return

            RemoveHandler VM.RequestOpenCustomerQuote, AddressOf OnRequestOpenCustomerQuote
            AddHandler VM.RequestOpenCustomerQuote, AddressOf OnRequestOpenCustomerQuote

            RemoveHandler VM.RequestOpenSupplierQuote, AddressOf OnRequestOpenSupplierQuote
            AddHandler VM.RequestOpenSupplierQuote, AddressOf OnRequestOpenSupplierQuote

            RemoveHandler VM.RequestNewCustomerQuote, AddressOf OnRequestNewCustomerQuote
            AddHandler VM.RequestNewCustomerQuote, AddressOf OnRequestNewCustomerQuote

            RemoveHandler VM.RequestNewSupplierQuote, AddressOf OnRequestNewSupplierQuote
            AddHandler VM.RequestNewSupplierQuote, AddressOf OnRequestNewSupplierQuote

            If Not _hasLoadedOnce Then
                _hasLoadedOnce = True
                Return
            End If

            ' تحديث السجل تلقائياً عند الرجوع مع الحفاظ على الصفحة والفلتر والمكان المحدد
            VM.LoadQuotes(preserveState:=True)
            If VM.SelectedQuote IsNot Nothing AndAlso dgQuotes IsNot Nothing Then
                Dispatcher.BeginInvoke(New Action(Sub()
                    dgQuotes.UpdateLayout()
                    If VM.SelectedQuote IsNot Nothing Then
                        dgQuotes.ScrollIntoView(VM.SelectedQuote)
                    End If
                End Sub), System.Windows.Threading.DispatcherPriority.Loaded)
            End If
        End Sub

        ' ── Stats Panel Toggle ──
        Private _statsVisible As Boolean = False

        Private Sub ToggleStatsBtn_Click(sender As Object, e As RoutedEventArgs)
            If _statsVisible Then
                Dim sb = TryCast(Me.Resources("CollapseStats"), Storyboard)
                If sb IsNot Nothing Then sb.Begin(Me)
            Else
                StatsPanel.Visibility = Visibility.Visible
                Dim sb = TryCast(Me.Resources("ExpandStats"), Storyboard)
                If sb IsNot Nothing Then sb.Begin(Me)
                _statsVisible = True
                UpdateStatsBtnLabel()
            End If
        End Sub

        Private Sub CollapseStats_Completed(sender As Object, e As EventArgs)
            StatsPanel.Visibility = Visibility.Collapsed
            _statsVisible = False
            UpdateStatsBtnLabel()
        End Sub

        Private Sub UpdateStatsBtnLabel()
            Dim lbl = TryCast(ToggleStatsBtn.Template.FindName("StatsBtnLabel", ToggleStatsBtn), TextBlock)
            If lbl IsNot Nothing Then
                lbl.Text = If(_statsVisible, "إخفاء الإحصائيات", "إظهار الإحصائيات")
            End If
        End Sub

        ' ── Navigation Handlers ──
        Private Function FindParentWindow() As DashboardWindow
            Return TryCast(Window.GetWindow(Me), DashboardWindow)
        End Function

        Private Sub OnRequestOpenCustomerQuote(quote As QuoteHeader)
            Dim parent = FindParentWindow()
            If parent Is Nothing OrElse quote Is Nothing Then Return

            Dim page = New QuotePage()
            Dim pageVm = TryCast(page.DataContext, QuoteViewModel)
            pageVm?.LoadQuoteForEditing(quote)
            parent.NavigateTo(page, keepCurrentInStack:=True)
        End Sub

        Private Sub OnRequestOpenSupplierQuote(quote As PurchaseQuoteHeader)
            Dim parent = FindParentWindow()
            If parent Is Nothing OrElse quote Is Nothing Then Return

            Dim page = New PurchaseQuotePage()
            Dim pageVm = TryCast(page.DataContext, PurchaseQuoteViewModel)
            If pageVm IsNot Nothing AndAlso pageVm.EditQuoteCommand IsNot Nothing AndAlso pageVm.EditQuoteCommand.CanExecute(quote) Then
                pageVm.EditQuoteCommand.Execute(quote)
            End If
            parent.NavigateTo(page, keepCurrentInStack:=True)
        End Sub

        Private Sub OnRequestNewCustomerQuote()
            Dim parent = FindParentWindow()
            If parent Is Nothing Then Return
            parent.NavigateTo(New QuotePage(), keepCurrentInStack:=True)
        End Sub

        Private Sub OnRequestNewSupplierQuote()
            Dim parent = FindParentWindow()
            If parent Is Nothing Then Return
            parent.NavigateTo(New PurchaseQuotePage(), keepCurrentInStack:=True)
        End Sub

        ' ── Row Actions ──
        Private Shared Sub ExecuteRowCommand(sender As Object, command As ICommand)
            Dim btn = TryCast(sender, Button)
            If btn IsNot Nothing AndAlso command IsNot Nothing AndAlso command.CanExecute(btn.Tag) Then
                command.Execute(btn.Tag)
            End If
        End Sub

        Private Sub OpenQuoteBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.OpenQuoteCommand)
        End Sub

        Private Sub DeleteQuoteBtn_Click(sender As Object, e As RoutedEventArgs)
            ExecuteRowCommand(sender, VM?.DeleteQuoteCommand)
        End Sub

        Private Sub DgQuotes_MouseDoubleClick(sender As Object, e As MouseButtonEventArgs)
            If VM IsNot Nothing AndAlso VM.SelectedQuote IsNot Nothing AndAlso VM.OpenQuoteCommand.CanExecute(VM.SelectedQuote) Then
                VM.OpenQuoteCommand.Execute(VM.SelectedQuote)
            End If
        End Sub
    End Class
End Namespace
