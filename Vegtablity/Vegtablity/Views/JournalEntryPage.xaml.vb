Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media

Namespace Views
    Partial Public Class JournalEntryPage
        Public Sub New()
            InitializeComponent()
        End Sub

        Private Sub JournalEntryPage_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
            Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
            If BtnGoBack IsNot Nothing Then
                BtnGoBack.Visibility = If(parent IsNot Nothing AndAlso parent.CanGoBack, Visibility.Visible, Visibility.Collapsed)
            End If
        End Sub

        Private Sub BtnGoBack_Click(sender As Object, e As RoutedEventArgs)
            Dim parent = TryCast(Window.GetWindow(Me), DashboardWindow)
            If parent IsNot Nothing AndAlso parent.CanGoBack Then
                parent.GoBack()
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  Global Page Keyboard Shortcuts (F2, F5, Ctrl+S, Ctrl+P)
        ' ══════════════════════════════════════════════════
        Private Sub UserControl_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
            If vm Is Nothing Then Return

            ' 1. F2: قيد جديد (يعمل من أي مكان بالشاشة)
            If e.Key = Key.F2 Then
                e.Handled = True
                If vm.NewCommand IsNot Nothing AndAlso vm.NewCommand.CanExecute(Nothing) Then
                    vm.NewCommand.Execute(Nothing)
                End If
                Return
            End If

            ' 2. F5: تحديث البيانات وإعادة تحميل القائمة
            If e.Key = Key.F5 Then
                e.Handled = True
                If vm.RefreshCommand IsNot Nothing AndAlso vm.RefreshCommand.CanExecute(Nothing) Then
                    vm.RefreshCommand.Execute(Nothing)
                End If
                Return
            End If

            ' 3. Ctrl + S: حفظ القيد
            If (Keyboard.Modifiers = ModifierKeys.Control) AndAlso e.Key = Key.S Then
                e.Handled = True
                If vm.SaveCommand IsNot Nothing AndAlso vm.SaveCommand.CanExecute(Nothing) Then
                    vm.SaveCommand.Execute(Nothing)
                End If
                Return
            End If

            ' 4. Ctrl + P: طباعة القيد
            If (Keyboard.Modifiers = ModifierKeys.Control) AndAlso e.Key = Key.P Then
                e.Handled = True
                If vm.PrintCommand IsNot Nothing AndAlso vm.PrintCommand.CanExecute(Nothing) Then
                    vm.PrintCommand.Execute(Nothing)
                End If
                Return
            End If

            ' 5. Ctrl + D: ترحيل القيد إلى الدفتر العام
            If (Keyboard.Modifiers = ModifierKeys.Control) AndAlso e.Key = Key.D Then
                e.Handled = True
                If vm.PostCommand IsNot Nothing AndAlso vm.PostCommand.CanExecute(Nothing) Then
                    vm.PostCommand.Execute(Nothing)
                End If
                Return
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  JournalRowControl Event Handlers
        ' ══════════════════════════════════════════════════

        Private Sub JournalRow_RequestAddNewRow(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
            If vm IsNot Nothing Then
                vm.AddLine()
                
                ' التركيز المباشر على اختيار الحساب في السطر المضاف الجديد
                Dispatcher.BeginInvoke(New Action(Sub()
                    If DetailsItemsControl IsNot Nothing AndAlso DetailsItemsControl.Items.Count > 0 Then
                        Dim lastIndex = DetailsItemsControl.Items.Count - 1
                        Dim container = DetailsItemsControl.ItemContainerGenerator.ContainerFromIndex(lastIndex)
                        If container IsNot Nothing Then
                            Dim rowCtrl = FindVisualChild(Of Controls.JournalRowControl)(container)
                            If rowCtrl IsNot Nothing Then
                                rowCtrl.FocusAccount()
                            End If
                        End If
                    End If
                End Sub), Windows.Threading.DispatcherPriority.Background)
            End If
        End Sub

        Private Sub JournalRow_RequestDeleteRow(sender As Object, e As EventArgs)
            Dim rowCtrl = TryCast(sender, Controls.JournalRowControl)
            If rowCtrl Is Nothing Then Return
            Dim detail = TryCast(rowCtrl.DataContext, Models.JournalDetail)
            Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
            If vm IsNot Nothing AndAlso detail IsNot Nothing Then
                vm.DeleteLineCommand.Execute(detail)
            End If
        End Sub

        Private Sub JournalRow_AmountChanged(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
            If vm IsNot Nothing Then
                vm.UpdateTotals()
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  Sidebar Collapse / Expand Animation
        ' ══════════════════════════════════════════════════
        Private Sub ToggleButton_Click(sender As Object, e As RoutedEventArgs)
            If ListColumn Is Nothing OrElse JournalListBorder Is Nothing Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
            
            Dim isCollapsing As Boolean = (ListColumn.Width.Value > 50)
            Dim startVal As Double = If(isCollapsing, 330, 0)
            Dim endVal As Double = If(isCollapsing, 0, 330)

            Dim anim As New System.Windows.Media.Animation.DoubleAnimation() With {
                .From = startVal,
                .To = endVal,
                .Duration = TimeSpan.FromMilliseconds(220),
                .EasingFunction = New System.Windows.Media.Animation.CubicEase() With {.EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut}
            }
            
            AddHandler anim.Completed, Sub(s, args)
                                          ListColumn.Width = New GridLength(endVal)
                                       End Sub
            JournalListBorder.BeginAnimation(FrameworkElement.WidthProperty, anim)
            ListColumn.Width = New GridLength(endVal)
        End Sub

        ' ══════════════════════════════════════════════════
        '  Search & Filter Card Animation & Handlers
        ' ══════════════════════════════════════════════════
        Private _isFilterCardOpen As Boolean = False

        Private Sub ToggleFilterCard_Click(sender As Object, e As RoutedEventArgs)
            If SearchFilterCard Is Nothing Then Return
            _isFilterCardOpen = Not _isFilterCardOpen

            Dim targetHeight As Double = If(_isFilterCardOpen, 215, 0)
            Dim startHeight As Double = SearchFilterCard.ActualHeight

            Dim heightAnim As New System.Windows.Media.Animation.DoubleAnimation() With {
                .From = startHeight,
                .To = targetHeight,
                .Duration = TimeSpan.FromMilliseconds(240),
                .EasingFunction = New System.Windows.Media.Animation.CubicEase() With {.EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut}
            }

            Dim opacityAnim As New System.Windows.Media.Animation.DoubleAnimation() With {
                .From = If(_isFilterCardOpen, 0.0, 1.0),
                .To = If(_isFilterCardOpen, 1.0, 0.0),
                .Duration = TimeSpan.FromMilliseconds(240),
                .EasingFunction = New System.Windows.Media.Animation.CubicEase() With {.EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut}
            }

            If Not _isFilterCardOpen Then
                SearchFilterCard.BeginAnimation(FrameworkElement.HeightProperty, heightAnim)
                SearchFilterCard.BeginAnimation(UIElement.OpacityProperty, opacityAnim)
            Else
                AddHandler heightAnim.Completed, Sub(s, args)
                    If _isFilterCardOpen Then
                        SearchFilterCard.BeginAnimation(FrameworkElement.HeightProperty, Nothing)
                        SearchFilterCard.Height = Double.NaN ' Auto height to fit any DPI/scaling
                    End If
                End Sub
                SearchFilterCard.BeginAnimation(FrameworkElement.HeightProperty, heightAnim)
                SearchFilterCard.BeginAnimation(UIElement.OpacityProperty, opacityAnim)
            End If
        End Sub

        Private Sub SearchBox_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter Then
                e.Handled = True
                Dim tb = TryCast(sender, TextBox)
                If tb IsNot Nothing Then
                    FormatAndValidateDateBox(tb)
                End If
                Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
                If vm IsNot Nothing Then
                    vm.ExecuteApplyFilter()
                End If
            End If
        End Sub

        Private Sub SearchDateFrom_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter Then
                e.Handled = True
                Dim tb = TryCast(sender, TextBox)
                If tb IsNot Nothing Then
                    FormatAndValidateDateBox(tb)
                End If
                If TxtSearchDateTo IsNot Nothing Then
                    TxtSearchDateTo.Focus()
                Else
                    Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
                    If vm IsNot Nothing Then vm.ExecuteApplyFilter()
                End If
            End If
        End Sub

        Private Sub SearchDateTo_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key = Key.Enter Then
                e.Handled = True
                Dim tb = TryCast(sender, TextBox)
                If tb IsNot Nothing Then
                    FormatAndValidateDateBox(tb)
                End If
                Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
                If vm IsNot Nothing Then
                    vm.ExecuteApplyFilter()
                End If
            End If
        End Sub

        ' ══════════════════════════════════════════════════
        '  Date TextBox Handlers
        ' ══════════════════════════════════════════════════
        Private Function FormatAndValidateDateBox(tb As TextBox) As Boolean
            If tb Is Nothing Then Return False
            If String.IsNullOrWhiteSpace(tb.Text) Then
                tb.Foreground = System.Windows.Media.Brushes.Black
                Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
                If vm IsNot Nothing Then
                    If tb.Name = "TxtSearchDateFrom" Then
                        vm.SearchDateFrom = Nothing
                    ElseIf tb.Name = "TxtSearchDateTo" Then
                        vm.SearchDateTo = Nothing
                    End If
                End If
                Return True
            End If

            Dim raw = tb.Text.Trim().Replace("-", "/").Replace(".", "/")
            If raw.Length = 8 AndAlso Not raw.Contains("/") Then
                raw = raw.Substring(0, 2) & "/" & raw.Substring(2, 2) & "/" & raw.Substring(4, 4)
            End If
            Dim parsed As DateTime
            If DateTime.TryParseExact(raw, {"dd/MM/yyyy", "d/M/yyyy", "dd/MM/yy"},
                                      System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.None, parsed) Then
                tb.Text = parsed.ToString("dd/MM/yyyy")
                tb.Foreground = System.Windows.Media.Brushes.Black
                tb.ToolTip = "أدخل التاريخ: dd/MM/yyyy أو ddMMyyyy"

                Dim be = tb.GetBindingExpression(TextBox.TextProperty)
                If be IsNot Nothing Then be.UpdateSource()

                Dim vm = TryCast(Me.DataContext, ViewModels.JournalEntryViewModel)
                If vm IsNot Nothing Then
                    If tb.Name = "TxtJDate" AndAlso vm.CurrentJournal IsNot Nothing Then
                        vm.CurrentJournal.JDate = parsed
                    ElseIf tb.Name = "TxtSearchDateFrom" Then
                        vm.SearchDateFrom = parsed
                    ElseIf tb.Name = "TxtSearchDateTo" Then
                        vm.SearchDateTo = parsed
                    End If
                End If
                Return True
            Else
                tb.Foreground = System.Windows.Media.Brushes.Red
                tb.ToolTip = "صيغة تاريخ غير صحيحة — استخدم: dd/MM/yyyy"
                Return False
            End If
        End Function

        Private Sub Date_LostFocus(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            FormatAndValidateDateBox(tb)
        End Sub

        Private Sub Date_GotFocus(sender As Object, e As System.Windows.RoutedEventArgs)
            Dim tb = TryCast(sender, TextBox)
            If tb IsNot Nothing Then tb.SelectAll()
        End Sub
    
        Private Sub Date_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
            If e.Key = System.Windows.Input.Key.Enter Then
                e.Handled = True
                Dim tb = TryCast(sender, System.Windows.Controls.TextBox)
                If tb IsNot Nothing Then
                    Dim request As New System.Windows.Input.TraversalRequest(System.Windows.Input.FocusNavigationDirection.Next)
                    tb.MoveFocus(request)
                End If
            End If
        End Sub

        Private Sub ShowSnackbar(message As String)
            Errors.SnapMessageService.ShowFromLegacyMessage(message, Nothing, "JournalEntryPage")
        End Sub

        Private Function FindVisualChild(Of T As Visual)(parent As Visual) As T
            If parent Is Nothing Then Return Nothing
            For i As Integer = 0 To VisualTreeHelper.GetChildrenCount(parent) - 1
                Dim child = VisualTreeHelper.GetChild(parent, i)
                If child IsNot Nothing AndAlso TypeOf child Is T Then
                    Return CType(child, T)
                Else
                    Dim childOfChild = FindVisualChild(Of T)(child)
                    If childOfChild IsNot Nothing Then Return childOfChild
                End If
            Next
            Return Nothing
        End Function

    End Class
End Namespace
