Class Application
    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        MyBase.OnStartup(e)

        Try
            ' الفحص الأولي عند تشغيل النظام باستخدام الإجراء المخزن [Security].[sp_License_Check]
            Dim licenseService As New Services.LicenseService()
            Dim checkResult = licenseService.CheckLicenseDetailed()

            If checkResult IsNot Nothing AndAlso checkResult.IsValid Then
                Dim loginWin As New Views.LoginWindow()
                Me.MainWindow = loginWin
                loginWin.Show()
                ' بدء المراقبة اليومية في الخلفية لمنع تجاوز الاشتراك عند ترك البرنامج مفتوحاً
                Services.LicenseMonitorService.Instance.Start(DateTime.Today)
                Services.LicenseMonitorService.Instance.NotifyExpiryWarningIfNeeded(checkResult)
            Else
                Dim licenseWin As New Views.LicenseWindow(checkResult, isSessionLocked:=False)
                Me.MainWindow = licenseWin
                licenseWin.Show()
            End If
        Catch ex As Exception
            Dim fallbackResult As New Models.LicenseCheckResult() With {
                .IsValid = False,
                .State = Models.LicenseValidationState.ErrorState,
                .Title = "تعذر التحقق من الترخيص",
                .Message = "حدث خطأ أثناء التحقق الأولي من الاشتراك: " & ex.Message
            }
            Dim licenseWin As New Views.LicenseWindow(fallbackResult, isSessionLocked:=False)
            Me.MainWindow = licenseWin
            licenseWin.Show()
        End Try
    End Sub
End Class
