Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows
Imports Vegtablity.Models

Namespace Services
    ''' <summary>
    ''' خدمة مراقبة يومية تعمل في الخلفية بدون أي تأثير على واجهة المستخدم (UI Thread):
    ''' تتحقق يومياً من صلاحية الاشتراك وتاريخ الانتهاء وحالة التفعيل عبر [Security].[sp_License_Check]،
    ''' وتنبه المستخدم مرة يومياً خلال آخر 7 أيام قبل الانتهاء، وتجمّد الواجهة فور الانتهاء.
    ''' </summary>
    Public NotInheritable Class LicenseMonitorService
        Private Shared ReadOnly _instanceLock As New Object()
        Private Shared _instance As LicenseMonitorService

        Private _timer As Timer
        Private _lastCheckedDate As Date = Date.Today
        Private _lastCheckUtc As DateTime = DateTime.UtcNow
        Private _isCheckingFlag As Integer = 0
        Private _isLockedOutFlag As Integer = 0
        Private _isRunning As Boolean = False

        Private ReadOnly _warningLock As New Object()
        Private _pendingWarningResult As LicenseCheckResult = Nothing
        Private _lastWarningShownDate As Date? = Nothing

        Private Sub New()
        End Sub

        Public Shared ReadOnly Property Instance As LicenseMonitorService
            Get
                If _instance Is Nothing Then
                    SyncLock _instanceLock
                        If _instance Is Nothing Then
                            _instance = New LicenseMonitorService()
                        End If
                    End SyncLock
                End If
                Return _instance
            End Get
        End Property

        ''' <summary>
        ''' بدء المراقبة اليومية في الخلفية بعد نجاح الفحص الأولي عند تشغيل النظام.
        ''' </summary>
        Public Sub Start(Optional initialCheckDate As Date? = Nothing)
            If initialCheckDate.HasValue Then
                _lastCheckedDate = initialCheckDate.Value.Date
            Else
                _lastCheckedDate = Date.Today
            End If
            _lastCheckUtc = DateTime.UtcNow

            If _isRunning Then Return
            _isRunning = True

            ' فحص خفيف جداً في الذاكرة كل دقيقة لاكتشاف دخول يوم جديد أو مرور 24 ساعة فورياً بدون استهلاك قاعدة البيانات أثناء اليوم
            _timer = New Timer(AddressOf OnTimerTick, Nothing, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1))

            If Application.Current IsNot Nothing Then
                AddHandler Application.Current.Exit, AddressOf OnApplicationExit
            End If
        End Sub

        Public Sub [Stop]()
            _isRunning = False
            Dim t = Interlocked.Exchange(_timer, Nothing)
            If t IsNot Nothing Then
                t.Dispose()
            End If
        End Sub

        Private Sub OnApplicationExit(sender As Object, e As ExitEventArgs)
            [Stop]()
        End Sub

        Private Sub OnTimerTick(state As Object)
            If Not _isRunning Then Return
            If Interlocked.CompareExchange(_isLockedOutFlag, 0, 0) = 1 Then Return

            Dim nowDate = Date.Today
            Dim elapsed = DateTime.UtcNow - _lastCheckUtc

            ' لا يتم الاتصال بقاعدة البيانات إلا عند تغير التاريخ (يوم جديد) أو مرور 24 ساعة منذ آخر فحص
            If nowDate <= _lastCheckedDate AndAlso elapsed < TimeSpan.FromHours(24) Then
                Return
            End If

            TriggerBackgroundCheckAsync(nowDate)
        End Sub

        Private Sub TriggerBackgroundCheckAsync(targetDate As Date)
            If Interlocked.CompareExchange(_isCheckingFlag, 1, 0) <> 0 Then Return

            Task.Run(Sub()
                         Try
                             Dim svc As New LicenseService()
                             Dim res = svc.CheckLicenseDetailed()

                             If res.IsValid Then
                                 _lastCheckedDate = targetDate
                                 _lastCheckUtc = DateTime.UtcNow
                                 NotifyExpiryWarningIfNeeded(res)
                             ElseIf res.State <> LicenseValidationState.ErrorState Then
                                 ' تم التأكد من انتهاء الاشتراك أو إيقاف تفعيل الجهاز (IsActive = 0)
                                 LockApplicationOnUiThread(res)
                             Else
                                 ' خطأ اتصال مؤقت: أعد المحاولة في الدقيقة التالية دون إرباك المستخدم بالخطأ العابر إلا إذا كان الجهاز غير مرخص فعلياً
                                 _lastCheckUtc = DateTime.UtcNow.Subtract(TimeSpan.FromHours(23))
                             End If
                         Catch
                         Finally
                             Interlocked.Exchange(_isCheckingFlag, 0)
                         End Try
                     End Sub)
        End Sub

        Private Sub LockApplicationOnUiThread(checkResult As LicenseCheckResult)
            If Interlocked.CompareExchange(_isLockedOutFlag, 1, 0) <> 0 Then Return

            Dim app = Application.Current
            If app Is Nothing Then Return

            app.Dispatcher.BeginInvoke(New Action(Sub()
                Dim frozenWindows As New List(Of Window)()
                Try
                    ' تجميد جميع نوافذ النظام المفتوحة لمنع استكمال العمل بأي شكل
                    For Each win As Window In app.Windows
                        If win IsNot Nothing AndAlso win.IsVisible AndAlso Not TypeOf win Is Views.LicenseWindow Then
                            win.IsEnabled = False
                            frozenWindows.Add(win)
                        End If
                    Next

                    Dim lockWin As New Views.LicenseWindow(checkResult, isSessionLocked:=True)
                    Dim activeOwner = frozenWindows.FirstOrDefault(Function(w) w.IsActive)
                    If activeOwner Is Nothing Then activeOwner = frozenWindows.FirstOrDefault()
                    If activeOwner IsNot Nothing AndAlso activeOwner.IsLoaded Then
                        lockWin.Owner = activeOwner
                    End If

                    Dim restored = lockWin.ShowDialog()
                    If restored.HasValue AndAlso restored.Value Then
                        ' تمت إعادة التفعيل بنجاح: فك تجميد النوافذ واستئناف المراقبة
                        For Each win In frozenWindows
                            If win IsNot Nothing Then win.IsEnabled = True
                        Next
                        _lastCheckedDate = Date.Today
                        _lastCheckUtc = DateTime.UtcNow
                        Interlocked.Exchange(_isLockedOutFlag, 0)
                    Else
                        app.Shutdown()
                    End If
                Catch
                    For Each win In frozenWindows
                        If win IsNot Nothing Then win.IsEnabled = True
                    Next
                    Interlocked.Exchange(_isLockedOutFlag, 0)
                End Try
            End Sub))
        End Sub

        ' ══════════════════════════════════════════════════════
        '  تنبيه قرب انتهاء الرخصة (مرة يومياً خلال آخر 7 أيام)
        ' ══════════════════════════════════════════════════════

        ''' <summary>
        ''' فحص ما إذا كان الترخيص خلال آخر 7 أيام قبل الانتهاء وإظهار تنبيه يومي واحد عبر نظام الرسائل الموحد.
        ''' إذا لم تكن شاشة المضيف نشطة بعد (أثناء شاشة الدخول)، يتم تعليق التنبيه لعرضه فور فتح DashboardWindow.
        ''' </summary>
        Public Sub NotifyExpiryWarningIfNeeded(checkResult As LicenseCheckResult, Optional stateFilePathOverride As String = Nothing)
            If checkResult Is Nothing OrElse Not checkResult.IsValid OrElse Not checkResult.IsExpiringSoon Then Return

            SyncLock _warningLock
                If HasShownWarningToday(checkResult.HardwareID, stateFilePathOverride) Then Return

                If Errors.SnapMessageService.HasActiveHost Then
                    DispatchExpiryWarning(checkResult)
                    MarkWarningShownToday(checkResult.HardwareID, stateFilePathOverride)
                    _pendingWarningResult = Nothing
                Else
                    _pendingWarningResult = checkResult
                End If
            End SyncLock
        End Sub

        ''' <summary>
        ''' استدعاء التنبيه المعلق فور جاهزية SnapMessageHostControl في DashboardWindow.
        ''' </summary>
        Public Sub FlushPendingExpiryWarning(Optional stateFilePathOverride As String = Nothing)
            Dim toShow As LicenseCheckResult = Nothing
            SyncLock _warningLock
                If _pendingWarningResult Is Nothing Then Return
                If Not Errors.SnapMessageService.HasActiveHost Then Return
                If HasShownWarningToday(_pendingWarningResult.HardwareID, stateFilePathOverride) Then
                    _pendingWarningResult = Nothing
                    Return
                End If
                toShow = _pendingWarningResult
                _pendingWarningResult = Nothing
                MarkWarningShownToday(toShow.HardwareID, stateFilePathOverride)
            End SyncLock

            If toShow IsNot Nothing Then
                DispatchExpiryWarning(toShow)
            End If
        End Sub

        Private Shared Sub DispatchExpiryWarning(checkResult As LicenseCheckResult)
            Dim msg = checkResult.BuildExpiryWarningMessage()
            Dim details = checkResult.BuildSupportContactsDetails()
            Dim payload As New Errors.UnifiedErrorPayload() With {
                .Severity = Errors.SnapMessageSeverity.Warning,
                .Category = Errors.UnifiedErrorCategory.BusinessValidation,
                .CategoryBadgeAr = "تنبيه انتهاء الاشتراك",
                .TitleAr = "تنبيه قرب انتهاء مدة الترخيص",
                .FriendlyMessage = msg,
                .HintAr = "يرجى تجديد الاشتراك قبل انتهاء المدة لضمان عدم انقطاع الخدمة.",
                .OriginalTechnicalMessage = details,
                .SourceName = "نظام التراخيص",
                .CustomDurationSeconds = 12.0
            }
            Errors.SnapMessageService.ShowPayload(payload)
        End Sub

        Private Shared Function GetWarningStateFilePath(overridePath As String) As String
            If Not String.IsNullOrWhiteSpace(overridePath) Then Return overridePath
            Dim dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vegtablity")
            Return Path.Combine(dir, "license_warning_state.txt")
        End Function

        Private Function HasShownWarningToday(hardwareID As String, Optional stateFilePathOverride As String = Nothing) As Boolean
            Dim todayKey = Date.Today.ToString("yyyy-MM-dd")
            Dim hwidKey = If(hardwareID, String.Empty).Trim()

            ' في حال عدم تمرير مسار اختبار خارجي نتحقق أولاً من الذاكرة لنفس الجلسة
            If String.IsNullOrWhiteSpace(stateFilePathOverride) AndAlso
               _lastWarningShownDate.HasValue AndAlso _lastWarningShownDate.Value.Date = Date.Today Then
                Return True
            End If

            Try
                Dim path = GetWarningStateFilePath(stateFilePathOverride)
                If File.Exists(path) Then
                    Dim raw = File.ReadAllText(path).Trim()
                    Dim expected = $"{hwidKey}|{todayKey}"
                    If String.Equals(raw, expected, StringComparison.OrdinalIgnoreCase) Then
                        If String.IsNullOrWhiteSpace(stateFilePathOverride) Then
                            _lastWarningShownDate = Date.Today
                        End If
                        Return True
                    End If
                End If
            Catch
            End Try

            Return False
        End Function

        Private Sub MarkWarningShownToday(hardwareID As String, Optional stateFilePathOverride As String = Nothing)
            If String.IsNullOrWhiteSpace(stateFilePathOverride) Then
                _lastWarningShownDate = Date.Today
            End If

            Try
                Dim filePath = GetWarningStateFilePath(stateFilePathOverride)
                Dim dir = Path.GetDirectoryName(filePath)
                If Not String.IsNullOrWhiteSpace(dir) AndAlso Not Directory.Exists(dir) Then
                    Directory.CreateDirectory(dir)
                End If
                Dim hwidKey = If(hardwareID, String.Empty).Trim()
                File.WriteAllText(filePath, $"{hwidKey}|{Date.Today:yyyy-MM-dd}")
            Catch
            End Try
        End Sub
    End Class
End Namespace
