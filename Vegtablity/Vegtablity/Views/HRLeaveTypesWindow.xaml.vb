Imports System
Imports System.Collections.ObjectModel
Imports System.Windows
Imports System.Windows.Controls
Imports Vegtablity.Models.HR
Imports Vegtablity.Services

Namespace Views
    Partial Public Class HRLeaveTypesWindow
        Inherits Window

        Private ReadOnly _hrService As New HRService()
        Private ReadOnly _items As New ObservableCollection(Of LeaveType)()
        Private _currentId As Integer = 0

        Public Property HasChanges As Boolean = False

        Public Sub New()
            InitializeComponent()
            LstLeaveTypes.ItemsSource = _items
            LoadLeaveTypes()
            PrepareNew()
        End Sub

        Private Sub LoadLeaveTypes()
            Try
                Dim list = _hrService.GetLeaveTypes()
                _items.Clear()
                For Each lt In list
                    _items.Add(lt)
                Next
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر جلب أنواع الإجازات", NameOf(HRLeaveTypesWindow))
            End Try
        End Sub

        Private Sub PrepareNew()
            _currentId = 0
            LstLeaveTypes.SelectedItem = Nothing
            TxtEditorHeader.Text = "➕ إضافة نوع إجازة جديد"
            TxtTypeName.Text = String.Empty
            NumAllowance.Value = 30D
            ChkRequiresSettlement.IsChecked = False
            ChkIsPaid.IsChecked = True
            ChkIsPaid.IsEnabled = True
            ChkRequiresApproval.IsChecked = True
            BtnDelete.Visibility = Visibility.Collapsed
            TxtTypeName.Focus()
        End Sub

        Private Sub LstLeaveTypes_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
            Dim selected = TryCast(LstLeaveTypes.SelectedItem, LeaveType)
            If selected Is Nothing Then Return

            _currentId = selected.LeaveTypeID
            TxtEditorHeader.Text = $"✏️ تعديل نوع الإجازة (#{selected.LeaveTypeID})"
            TxtTypeName.Text = selected.TypeName
            NumAllowance.Value = CDec(selected.AnnualDaysAllowance)
            ChkRequiresSettlement.IsChecked = selected.RequiresSettlement
            ChkIsPaid.IsChecked = selected.IsPaid
            ChkIsPaid.IsEnabled = Not selected.RequiresSettlement
            ChkRequiresApproval.IsChecked = selected.RequiresApproval
            BtnDelete.Visibility = Visibility.Visible
        End Sub

        Private Sub ChkRequiresSettlement_Changed(sender As Object, e As RoutedEventArgs)
            If ChkRequiresSettlement Is Nothing OrElse ChkIsPaid Is Nothing Then Return
            Dim isSettle = (ChkRequiresSettlement.IsChecked = True)
            If isSettle Then
                ChkIsPaid.IsChecked = True
            End If
            ChkIsPaid.IsEnabled = Not isSettle
        End Sub

        Private Sub BtnNew_Click(sender As Object, e As RoutedEventArgs)
            PrepareNew()
        End Sub

        Private Sub BtnSave_Click(sender As Object, e As RoutedEventArgs)
            NumAllowance.CommitCurrentText()
            Dim cleanName = If(TxtTypeName.Text, String.Empty).Trim()
            If String.IsNullOrWhiteSpace(cleanName) Then
                Errors.SnapMessageService.ShowWarning("يرجى إدخال مسمى نوع الإجازة.", "تنبيه", NameOf(HRLeaveTypesWindow))
                Return
            End If

            Dim lt As New LeaveType With {
                .LeaveTypeID = _currentId,
                .TypeName = cleanName,
                .AnnualDaysAllowance = Math.Max(0, CInt(Math.Round(NumAllowance.Value))),
                .RequiresSettlement = (ChkRequiresSettlement.IsChecked = True),
                .IsPaid = If(ChkRequiresSettlement.IsChecked = True, True, (ChkIsPaid.IsChecked = True)),
                .RequiresApproval = (ChkRequiresApproval.IsChecked = True)
            }

            Try
                _hrService.SaveLeaveType(lt)
                HasChanges = True
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.LeaveTypeSavedSuccess, NameOf(HRLeaveTypesWindow))
                LoadLeaveTypes()
                PrepareNew()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حفظ نوع الإجازة", NameOf(HRLeaveTypesWindow))
            End Try
        End Sub

        Private Sub BtnDelete_Click(sender As Object, e As RoutedEventArgs)
            If _currentId <= 0 Then Return
            If Not Errors.SnapMessageService.Confirm($"هل تريد حذف نوع الإجازة ""{TxtTypeName.Text}"" نهائياً؟", "تأكيد الحذف", Errors.SnapConfirmIntent.DangerDelete) Then
                Return
            End If

            Try
                _hrService.DeleteLeaveType(_currentId)
                HasChanges = True
                Errors.SnapMessageService.ShowSuccess(Errors.SystemMessages.HR.LeaveTypeDeletedSuccess, NameOf(HRLeaveTypesWindow))
                LoadLeaveTypes()
                PrepareNew()
            Catch ex As Exception
                Errors.SnapMessageService.ShowError(ex, "تعذر حذف نوع الإجازة", NameOf(HRLeaveTypesWindow))
            End Try
        End Sub

        Private Sub BtnClose_Click(sender As Object, e As RoutedEventArgs)
            Me.DialogResult = HasChanges
            Me.Close()
        End Sub
    End Class
End Namespace
