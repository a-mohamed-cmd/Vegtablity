Imports System.Management
Imports System.Security.Cryptography
Imports System.Text
Imports System.Data
Imports System.Linq
Imports System.Threading.Tasks
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    Public Class LicenseService
        Private ReadOnly _dbHelper As DatabaseHelper
        Private Shared ReadOnly _hwidLock As New Object()
        Private Shared _cachedHardwareID As String = Nothing

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetHardwareID() As String
            If Not String.IsNullOrEmpty(_cachedHardwareID) Then Return _cachedHardwareID

            SyncLock _hwidLock
                If Not String.IsNullOrEmpty(_cachedHardwareID) Then Return _cachedHardwareID

                Dim hwid As String = ""
                Try
                    Dim mc As New ManagementClass("Win32_Processor")
                    For Each mo As ManagementObject In mc.GetInstances()
                        hwid = Convert.ToString(mo.Properties("ProcessorId").Value)
                        Exit For
                    Next

                    Dim mc2 As New ManagementClass("Win32_BaseBoard")
                    For Each mo As ManagementObject In mc2.GetInstances()
                        hwid &= Convert.ToString(mo.Properties("SerialNumber").Value)
                        Exit For
                    Next
                Catch
                    hwid = Environment.MachineName
                End Try

                If String.IsNullOrWhiteSpace(hwid) Then
                    hwid = Environment.MachineName
                End If

                _cachedHardwareID = HashString(hwid)
            End SyncLock

            Return _cachedHardwareID
        End Function

        Private Function HashString(input As String) As String
            Using sha256 As SHA256 = SHA256.Create()
                Dim bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input))
                Return BitConverter.ToString(bytes).Replace("-", "").Substring(0, 16).ToUpper()
            End Using
        End Function

        Public Function IsLicensed(hardwareID As String) As Boolean
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim result = conn.QueryFirstOrDefault(Of Boolean?)(
                        Helpers.StoredProcedures.SP_LICENSE_CHECK,
                        New With {.MachineHWID = hardwareID},
                        commandType:=CommandType.StoredProcedure)
                    Return result.HasValue AndAlso result.Value
                End Using
            Catch
                Return False
            End Try
        End Function

        ''' <summary>
        ''' فحص حالة الترخيص عبر الإجراء المخزن [Security].[sp_License_Check] وإرجاع التفاصيل وسبب التوقف ومعلومات التواصل عند الحاجة.
        ''' </summary>
        Public Function CheckLicenseDetailed(Optional hardwareID As String = Nothing) As LicenseCheckResult
            Dim targetHwid = If(String.IsNullOrWhiteSpace(hardwareID), GetHardwareID(), hardwareID)
            Dim result As New LicenseCheckResult() With {
                .HardwareID = targetHwid,
                .State = LicenseValidationState.NotRegistered
            }

            ApplyDefaultSupportContacts(result)

            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    PopulateSupportContactInfo(result, conn)

                    Dim isValid = conn.QueryFirstOrDefault(Of Boolean?)(
                        Helpers.StoredProcedures.SP_LICENSE_CHECK,
                        New With {.MachineHWID = targetHwid},
                        commandType:=CommandType.StoredProcedure)

                    If isValid.HasValue AndAlso isValid.Value Then
                        result.IsValid = True
                        result.State = LicenseValidationState.Valid
                        result.Title = "الترخيص ساري المفعول"
                        result.Message = "تم التحقق من ترخيص الجهاز بنجاح."
                        Dim validMatch = FindMatchedLicense(conn, targetHwid)
                        If validMatch IsNot Nothing Then
                            result.MachineName = validMatch.MachineName
                            result.ExpiryDate = validMatch.ExpiryDate
                        End If
                        Return result
                    End If

                    ' عند عدم اجتياز الفحص، نتحقق من السجل في [Security].[DeviceLicenses] لتحديد السبب الدقيق (تاريخ الانتهاء أو IsActive)
                    Dim matched = FindMatchedLicense(conn, targetHwid)

                    result.IsValid = False
                    If matched Is Nothing Then
                        result.State = LicenseValidationState.NotRegistered
                        result.Title = "الجهاز غير مُفعّل"
                        result.Message = "هذا الجهاز غير مُسجّل أو غير مُفعّل للعمل على النظام. يرجى إرسال كود الجهاز إلى الدعم الفني لتفعيله."
                    Else
                        result.MachineName = matched.MachineName
                        result.ExpiryDate = matched.ExpiryDate

                        If Not matched.IsActive Then
                            result.State = LicenseValidationState.Deactivated
                            result.Title = "تم إيقاف تفعيل الجهاز"
                            result.Message = "تم إيقاف تفعيل هذا الجهاز في نظام التراخيص (IsActive = 0). يرجى التواصل مع الدعم الفني أو الإدارة لإعادة التفعيل."
                        ElseIf matched.ExpiryDate.HasValue AndAlso matched.ExpiryDate.Value.Date < Date.Today Then
                            result.State = LicenseValidationState.Expired
                            result.Title = "انتهت مدة الاشتراك"
                            result.Message = $"انتهت مدة اشتراك النظام بتاريخ {matched.ExpiryDate.Value:yyyy/MM/dd}. يرجى التواصل مع الدعم الفني لتجديد الاشتراك ومواصلة العمل."
                        Else
                            result.State = LicenseValidationState.NotRegistered
                            result.Title = "تعذر التحقق من الترخيص"
                            result.Message = "الاشتراك غير صالح حالياً. يرجى التواصل مع الدعم الفني ومشاركة كود الجهاز."
                        End If
                    End If
                End Using
            Catch ex As Exception
                result.IsValid = False
                result.State = LicenseValidationState.ErrorState
                result.Title = "تعذر التحقق من الاشتراك"
                result.Message = "حدث خطأ أثناء الاتصال بخادم قاعدة البيانات للتحقق من الاشتراك: " & ex.Message
            End Try

            Return result
        End Function

        Public Function CheckLicenseDetailedAsync(Optional hardwareID As String = Nothing) As Task(Of LicenseCheckResult)
            Dim captured = hardwareID
            Return Task.Run(Function() CheckLicenseDetailed(captured))
        End Function

        Private Const DefaultSupportEmail As String = "mohamed.ragab.bohy@gmail.com"
        Private Const DefaultSupportWebsite As String = ""
        Private Const DefaultSupportWhatsApp As String = "55381505"
        Private Const DefaultSupportSecondaryWhatsApp As String = "01008588201"
        Private Const DefaultExpiryWarningMessage As String =
            "تنبيه: سينتهي اشتراك النظام خلال {DaysRemaining} يوم (بتاريخ {ExpiryDate}). يرجى التواصل مع الدعم الفني لتجديد الاشتراك قبل انتهاء المدة حتى لا تنقطع الخدمة."

        Private Shared Function FindMatchedLicense(conn As IDbConnection, targetHwid As String) As DeviceLicense
            Dim allLicenses = conn.Query(Of DeviceLicense)(
                Helpers.StoredProcedures.SP_LICENSE_GETALL_CTRL,
                commandType:=CommandType.StoredProcedure).ToList()

            Return allLicenses.FirstOrDefault(Function(l) Not String.IsNullOrWhiteSpace(l.MachineHWID) AndAlso
                                                          String.Equals(l.MachineHWID.Trim(), targetHwid, StringComparison.OrdinalIgnoreCase))
        End Function

        Public Function GetSupportContacts() As LicenseSupportContact
            Dim res As New LicenseCheckResult()
            ApplyDefaultSupportContacts(res)
            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    PopulateSupportContactInfo(res, conn)
                End Using
            Catch
                ' Keep defaults when DB is unreachable during early startup/error state
            End Try

            Return New LicenseSupportContact With {
                .Email = res.SupportEmail,
                .Website = If(String.IsNullOrWhiteSpace(res.SupportWebsite), Nothing, res.SupportWebsite),
                .WhatsApp = res.SupportWhatsApp,
                .SecondaryWhatsApp = res.SupportSecondaryWhatsApp,
                .ExpiryWarningMessage = res.ExpiryWarningTemplate
            }
        End Function

        Private Shared Sub ApplyDefaultSupportContacts(target As LicenseCheckResult)
            target.SupportEmail = DefaultSupportEmail
            target.SupportWebsite = DefaultSupportWebsite
            target.SupportWhatsApp = DefaultSupportWhatsApp
            target.SupportSecondaryWhatsApp = DefaultSupportSecondaryWhatsApp
            target.ExpiryWarningTemplate = DefaultExpiryWarningMessage
        End Sub

        Private Shared Sub PopulateSupportContactInfo(target As LicenseCheckResult, conn As IDbConnection)
            Try
                Dim contact = conn.QueryFirstOrDefault(Of LicenseSupportContact)(
                    Helpers.StoredProcedures.SP_LICENSE_SUPPORTCONTACT_GET,
                    commandType:=CommandType.StoredProcedure)

                If contact IsNot Nothing Then
                    target.SupportEmail = If(String.IsNullOrWhiteSpace(contact.Email), String.Empty, contact.Email.Trim())
                    target.SupportWebsite = If(String.IsNullOrWhiteSpace(contact.Website), String.Empty, contact.Website.Trim())
                    target.SupportWhatsApp = If(String.IsNullOrWhiteSpace(contact.WhatsApp), String.Empty, contact.WhatsApp.Trim())
                    target.SupportSecondaryWhatsApp = If(String.IsNullOrWhiteSpace(contact.SecondaryWhatsApp), String.Empty, contact.SecondaryWhatsApp.Trim())
                    If Not String.IsNullOrWhiteSpace(contact.ExpiryWarningMessage) Then
                        target.ExpiryWarningTemplate = contact.ExpiryWarningMessage.Trim()
                    End If
                End If
            Catch
                ' Preserve defaults already applied on target
            End Try
        End Sub
    End Class
End Namespace
