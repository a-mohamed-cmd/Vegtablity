Imports System.Collections.ObjectModel
Imports System.Windows.Input
Imports Vegtablity.Models
Imports Vegtablity.Services
Imports Vegtablity.Helpers
Imports System.Threading.Tasks

Namespace ViewModels
    Public Class DailyOrdersViewModel
        Inherits BaseViewModel

        Private ReadOnly _orderService As New OrderService()

        ' === Properties ===

        Private _selectedDate As Date = Date.Today
        Public Property SelectedDate As Date
            Get
                Return _selectedDate
            End Get
            Set(value As Date)
                _selectedDate = value
                SelectedDateText = value.ToString("dd/MM/yyyy")
                OnPropertyChanged()
                LoadOrders()
            End Set
        End Property

        Private _selectedDateText As String = Date.Today.ToString("dd/MM/yyyy")
        Public Property SelectedDateText As String
            Get
                Return _selectedDateText
            End Get
            Set(value As String)
                _selectedDateText = value
                OnPropertyChanged()
            End Set
        End Property

        Private _orders As New ObservableCollection(Of DailyOrder)()
        Public Property Orders As ObservableCollection(Of DailyOrder)
            Get
                Return _orders
            End Get
            Set(value As ObservableCollection(Of DailyOrder))
                _orders = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(CanPrintReport))
            End Set
        End Property

        Private _aggregatedItems As New ObservableCollection(Of DailyOrderAggregatedItem)()
        Public Property AggregatedItems As ObservableCollection(Of DailyOrderAggregatedItem)
            Get
                Return _aggregatedItems
            End Get
            Set(value As ObservableCollection(Of DailyOrderAggregatedItem))
                _aggregatedItems = value
                OnPropertyChanged()
            End Set
        End Property

        Private _totalOrdersCount As Integer
        Public Property TotalOrdersCount As Integer
            Get
                Return _totalOrdersCount
            End Get
            Set(value As Integer)
                SetProperty(_totalOrdersCount, value)
                OnPropertyChanged(NameOf(CanPrintReport))
            End Set
        End Property

        Private _aggregatedProductsCount As Integer
        Public Property AggregatedProductsCount As Integer
            Get
                Return _aggregatedProductsCount
            End Get
            Set(value As Integer)
                SetProperty(_aggregatedProductsCount, value)
            End Set
        End Property

        Private _totalOrdersAmount As Decimal
        Public Property TotalOrdersAmount As Decimal
            Get
                Return _totalOrdersAmount
            End Get
            Set(value As Decimal)
                SetProperty(_totalOrdersAmount, value)
            End Set
        End Property

        Public ReadOnly Property CanPrintReport As Boolean
            Get
                Return Not IsLoading AndAlso Orders IsNot Nothing AndAlso Orders.Count > 0
            End Get
        End Property

        Private _isLoading As Boolean
        Public Property IsLoading As Boolean
            Get
                Return _isLoading
            End Get
            Set(value As Boolean)
                _isLoading = value
                OnPropertyChanged()
                OnPropertyChanged(NameOf(CanPrintReport))
                System.Windows.Input.CommandManager.InvalidateRequerySuggested()
            End Set
        End Property

        ' === Commands ===

        Public ReadOnly Property RefreshCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) LoadOrders())
            End Get
        End Property

        Public ReadOnly Property PrintReportCommand As ICommand
            Get
                Return New RelayCommand(Sub(o) ExecutePrintReport(), Function(o) CanPrintReport)
            End Get
        End Property

        Public ReadOnly Property ToggleCardCommand As ICommand
            Get
                Return New RelayCommand(Sub(o)
                                            Dim ord = TryCast(o, DailyOrder)
                                            If ord IsNot Nothing Then
                                                ord.IsExpanded = Not ord.IsExpanded
                                            End If
                                        End Sub)
            End Get
        End Property

        Public Sub New()
            LoadOrders()
        End Sub

        Public Sub LoadOrders()
            IsLoading = True
            Orders.Clear()
            AggregatedItems.Clear()
            TotalOrdersCount = 0
            AggregatedProductsCount = 0
            TotalOrdersAmount = 0D

            Dim targetDate = SelectedDate
            ' Single round-trip via sp_TempOrder_GetDailyDeliveriesReport
            Task.Run(Sub()
                         Try
                             Dim report = _orderService.GetDailyOrdersReport(targetDate)
                             System.Windows.Application.Current.Dispatcher.Invoke(Sub()
                                 For Each ord In report.Orders
                                     Orders.Add(ord)
                                 Next
                                 For Each agg In report.AggregatedItems
                                     AggregatedItems.Add(agg)
                                 Next
                                 TotalOrdersCount = Orders.Count
                                 AggregatedProductsCount = AggregatedItems.Count
                                 TotalOrdersAmount = Orders.Sum(Function(o) o.NetAmount)
                                 OnPropertyChanged(NameOf(CanPrintReport))
                             End Sub)
                         Catch ex As Exception
                             ' ignore
                         Finally
                             System.Windows.Application.Current.Dispatcher.Invoke(Sub() IsLoading = False)
                         End Try
                     End Sub)
        End Sub

        Private Sub ExecutePrintReport()
            If Not CanPrintReport Then Return
            Dim reportData As New DailyOrdersReportData() With {
                .ReportDate = SelectedDate,
                .Orders = Orders.ToList(),
                .AggregatedItems = AggregatedItems.ToList()
            }
            Dim printer As New Helpers.DailyOrdersReportPrinter()
            printer.PrintReport(reportData)
        End Sub
    End Class
End Namespace
