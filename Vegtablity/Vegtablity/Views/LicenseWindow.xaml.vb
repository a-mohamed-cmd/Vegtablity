Imports System.ComponentModel
Imports System.Windows
Imports System.Windows.Input
Imports Vegtablity.Models

Namespace Views
    Public Class LicenseWindow
        Inherits Window

        Private ReadOnly _hasInitialResult As Boolean = False

        Public Sub New()
            InitializeComponent()
            WireViewModelEvents()
        End Sub

        Public Sub New(initialResult As LicenseCheckResult, Optional isSessionLocked As Boolean = False)
            Me.New()
            _hasInitialResult = (initialResult IsNot Nothing)
            Dim vm = TryCast(Me.DataContext, ViewModels.LicenseViewModel)
            If vm IsNot Nothing Then
                vm.IsSessionLocked = isSessionLocked
                If initialResult IsNot Nothing Then
                    vm.ApplyCheckResult(initialResult)
                End If
            End If
        End Sub

        Private Sub WireViewModelEvents()
            Dim vm = TryCast(Me.DataContext, ViewModels.LicenseViewModel)
            If vm IsNot Nothing Then
                AddHandler vm.LicenseValidated, AddressOf OnLicenseValidated
            End If
        End Sub

        Private Async Sub LicenseWindow_Loaded(sender As Object, e As RoutedEventArgs)
            If _hasInitialResult Then Return
            Dim vm = TryCast(Me.DataContext, ViewModels.LicenseViewModel)
            If vm IsNot Nothing Then
                Await vm.CheckLicenseAsync()
            End If
        End Sub

        Private Sub OnLicenseValidated(sender As Object, e As EventArgs)
            Dim vm = TryCast(Me.DataContext, ViewModels.LicenseViewModel)
            If vm Is Nothing Then Return

            If vm.IsSessionLocked Then
                ' جلسة مقفلة أثناء التشغيل: نغلق النافذة بنجاح لفك التجميد
                Me.DialogResult = True
                Me.Close()
                Services.LicenseMonitorService.Instance.NotifyExpiryWarningIfNeeded(vm.LastCheckResult)
            Else
                ' فحص بداية التشغيل: فتح شاشة تسجيل الدخول وبدء المراقب اليومي في الخلفية
                Dim loginWin As New Views.LoginWindow()
                Application.Current.MainWindow = loginWin
                loginWin.Show()
                Services.LicenseMonitorService.Instance.Start(DateTime.Today)
                Services.LicenseMonitorService.Instance.NotifyExpiryWarningIfNeeded(vm.LastCheckResult)
                Me.Close()
            End If
        End Sub

        Private Sub LicenseWindow_Closing(sender As Object, e As CancelEventArgs)
            Dim vm = TryCast(Me.DataContext, ViewModels.LicenseViewModel)
            If vm IsNot Nothing AndAlso vm.IsSessionLocked AndAlso Not vm.IsLicenseGranted Then
                ' منع تجاوز تجميد الشاشة عند الإغلاق عبر Alt+F4
                Application.Current.Shutdown()
            End If
        End Sub

        Private Sub Window_MouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
            If e.ButtonState = MouseButtonState.Pressed Then
                Try
                    DragMove()
                Catch
                End Try
            End If
        End Sub
    End Class
End Namespace
