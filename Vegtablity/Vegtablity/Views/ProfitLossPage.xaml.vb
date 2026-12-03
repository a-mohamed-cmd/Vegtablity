Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Data
Imports Vegtablity.Models
Imports Vegtablity.ViewModels

Namespace Views
    Public Class ProfitLossPage
        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub ProfitLossPage_DataContextChanged(sender As Object, e As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
            Dim oldVm = TryCast(e.OldValue, ProfitLossViewModel)
            If oldVm IsNot Nothing Then
                RemoveHandler oldVm.PropertyChanged, AddressOf OnViewModelPropertyChanged
            End If

            Dim newVm = TryCast(e.NewValue, ProfitLossViewModel)
            If newVm IsNot Nothing Then
                AddHandler newVm.PropertyChanged, AddressOf OnViewModelPropertyChanged
                If newVm.MonthlyReport IsNot Nothing Then
                    RebuildMonthlyGridColumns(newVm.MonthlyReport)
                End If
            End If
        End Sub

        Private Sub OnViewModelPropertyChanged(sender As Object, e As System.ComponentModel.PropertyChangedEventArgs)
            If e.PropertyName = NameOf(ProfitLossViewModel.MonthlyReport) Then
                Dim vm = TryCast(Me.DataContext, ProfitLossViewModel)
                If vm IsNot Nothing Then
                    RebuildMonthlyGridColumns(vm.MonthlyReport)
                End If
            End If
        End Sub

        Private Sub RebuildMonthlyGridColumns(report As MonthlyComparativeReport)
            If report Is Nothing OrElse report.Months Is Nothing Then Return
            RebuildGridFor(MonthlyRevenueGrid, report)
            RebuildGridFor(MonthlyRevenueTotalGrid, report, isTotalRow:=True)
            RebuildGridFor(MonthlyExpenseGrid, report)
            RebuildGridFor(MonthlyExpenseTotalGrid, report, isTotalRow:=True)
            RebuildGridFor(MonthlySummaryGrid, report, isSummaryGrid:=True)
        End Sub

        Private Function CreateSummaryValueTemplate(bindingPath As String, accConv As IValueConverter, badgeConv As IValueConverter, colorConv As IValueConverter) As DataTemplate
            Dim stack As New FrameworkElementFactory(GetType(StackPanel))
            stack.SetValue(StackPanel.OrientationProperty, Orientation.Vertical)
            stack.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center)
            stack.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center)

            Dim amtTxt As New FrameworkElementFactory(GetType(TextBlock))
            amtTxt.SetBinding(TextBlock.TextProperty, New Binding(bindingPath) With {.Converter = accConv, .TargetNullValue = "0.000"})
            amtTxt.SetBinding(TextBlock.ForegroundProperty, New Binding(bindingPath) With {.Converter = colorConv})
            amtTxt.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold)
            amtTxt.SetValue(TextBlock.FontSizeProperty, 12.0)
            amtTxt.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center)

            Dim statusTxt As New FrameworkElementFactory(GetType(TextBlock))
            statusTxt.SetBinding(TextBlock.TextProperty, New Binding(bindingPath) With {.Converter = badgeConv})
            statusTxt.SetBinding(TextBlock.ForegroundProperty, New Binding(bindingPath) With {.Converter = colorConv})
            statusTxt.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold)
            statusTxt.SetValue(TextBlock.FontSizeProperty, 10.5)
            statusTxt.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Center)

            stack.AppendChild(amtTxt)
            stack.AppendChild(statusTxt)
            Return New DataTemplate() With {.VisualTree = stack}
        End Function

        Private Sub RebuildGridFor(grid As DataGrid, report As MonthlyComparativeReport, Optional isSummaryGrid As Boolean = False, Optional isTotalRow As Boolean = False)
            If grid Is Nothing Then Return
            grid.Columns.Clear()

            Dim isBoldRow As Boolean = isSummaryGrid OrElse isTotalRow

            ' 1. Code
            grid.Columns.Add(New DataGridTextColumn() With {
                .Header = "الكود",
                .Binding = New Binding("AccountCode"),
                .FontWeight = If(isBoldRow, FontWeights.Bold, FontWeights.Normal),
                .Width = 90
            })

            ' 2. Name
            grid.Columns.Add(New DataGridTextColumn() With {
                .Header = "اسم الحساب",
                .Binding = New Binding("AccountName"),
                .FontWeight = If(isBoldRow, FontWeights.Bold, FontWeights.Normal),
                .Width = New DataGridLength(1, DataGridLengthUnitType.Star)
            })

            ' 3. Dynamic Month Columns
            Dim accConv = TryCast(FindResource("AccountConverter"), IValueConverter)
            Dim badgeConv = If(isSummaryGrid, TryCast(FindResource("ProfitLossBadgeConverter"), IValueConverter), Nothing)
            Dim colorConv = If(isSummaryGrid, TryCast(FindResource("ProfitLossColorConverter"), IValueConverter), Nothing)

            For Each m In report.Months
                Dim monthKey = m.MonthKey
                If isSummaryGrid Then
                    grid.Columns.Add(New DataGridTemplateColumn() With {
                        .Header = m.MonthName,
                        .CellTemplate = CreateSummaryValueTemplate($"MonthlyValues[{monthKey}]", accConv, badgeConv, colorConv),
                        .Width = 105
                    })
                Else
                    grid.Columns.Add(New DataGridTextColumn() With {
                        .Header = m.MonthName,
                        .Binding = New Binding($"MonthlyValues[{monthKey}]") With {
                            .Converter = accConv,
                            .TargetNullValue = If(isTotalRow, "0.000", "-")
                        },
                        .FontWeight = If(isBoldRow, FontWeights.Bold, FontWeights.Normal),
                        .Width = 105
                    })
                End If
            Next

            ' 4. Total Period
            If isSummaryGrid Then
                grid.Columns.Add(New DataGridTemplateColumn() With {
                    .Header = "إجمالي الفترة",
                    .CellTemplate = CreateSummaryValueTemplate("TotalBalance", accConv, badgeConv, colorConv),
                    .Width = 120
                })
            Else
                grid.Columns.Add(New DataGridTextColumn() With {
                    .Header = "إجمالي الفترة",
                    .Binding = New Binding("TotalBalance") With {
                        .Converter = accConv
                    },
                    .FontWeight = FontWeights.Bold,
                    .Width = 120
                })
            End If

            ' 5. % of Sales
            grid.Columns.Add(New DataGridTextColumn() With {
                .Header = "% من المبيعات",
                .Binding = New Binding("PercentageOfSalesText"),
                .FontWeight = FontWeights.Bold,
                .Width = 100
            })
        End Sub
    End Class
End Namespace
