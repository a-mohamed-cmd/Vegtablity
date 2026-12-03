Imports System
Imports System.Collections.Generic
Imports System.Collections.ObjectModel
Imports System.Linq
Imports System.Windows
Imports Vegtablity.Helpers
Imports Vegtablity.Models.Integrations
Imports Vegtablity.Services.Integrations

Namespace ViewModels.Integrations

    ''' <summary>
    ''' ViewModel شاشة إعدادات الربط وبوابات الدفع الإلكتروني ومنصات التوصيل
    ''' يطبق القاعدة الإلزامية: لا يتم حفظ الإعدادات ولا تنفيذ ما يترتب عليها إلا بعد نجاح اختبار الاتصال الفعلي لكل بوابة على حدة
    ''' </summary>
    Public Class IntegrationSettingsViewModel
        Inherits BaseViewModel

        Private ReadOnly _integrationService As New IntegrationManagerService()
        Private ReadOnly _settingsService As New Services.SettingsService()
        Private _integrationReadinessReport As SetupReadinessReport

        Public Property EnabledProviders As New ObservableCollection(Of IntegrationProviderConfig)()
        Public Property AvailableAccounts As New ObservableCollection(Of GatewayAccountOption)()
        Public Property AvailableDebitAccounts As New ObservableCollection(Of GatewayAccountOption)()
        Public Property AvailableCreditAccounts As New ObservableCollection(Of GatewayAccountOption)()
        Public Property AvailableCommissionAccounts As New ObservableCollection(Of GatewayAccountOption)()
        Public Property AvailableRefundDebitAccounts As New ObservableCollection(Of GatewayAccountOption)()
        Public Property AvailableRefundCreditAccounts As New ObservableCollection(Of GatewayAccountOption)()

        Private _selectedProvider As IntegrationProviderConfig
        Public Property SelectedProvider As IntegrationProviderConfig
            Get
                Return _selectedProvider
            End Get
            Set(value As IntegrationProviderConfig)
                _selectedProvider = value
                ApplySandboxDefaultTokens(value, overwriteIfEmptyOnly:=True)
                OnPropertyChanged()
                OnPropertyChanged(NameOf(HasSelectedProvider))
                OnPropertyChanged(NameOf(IsPaymentGatewaySelected))
                OnPropertyChanged(NameOf(IsDirectKnetSelected))
                OnPropertyChanged(NameOf(IsDeliveryPlatformSelected))
                OnPropertyChanged(NameOf(CanSaveConfig))
                OnPropertyChanged(NameOf(CanDisconnectProvider))
                OnPropertyChanged(NameOf(ConnectionStatusBadge))
                OnPropertyChanged(NameOf(GuidanceMessageAr))
                OnPropertyChanged(NameOf(LinkedEntitySummary))
                OnPropertyChanged(NameOf(ProviderCredentialsHintAr))
                NotifyAccountSelectionsChanged()
            End Set
        End Property

        Private Function FindAccountOption(options As ObservableCollection(Of GatewayAccountOption), accId As Integer?) As GatewayAccountOption
            If options Is Nothing OrElse options.Count = 0 Then Return Nothing
            If Not accId.HasValue OrElse accId.Value <= 0 Then
                Return options.FirstOrDefault(Function(a) Not a.AccountID.HasValue)
            End If
            Return options.FirstOrDefault(Function(a) a.AccountID.HasValue AndAlso a.AccountID.Value = accId.Value)
        End Function

        Public Property SelectedDebitAccount As GatewayAccountOption
            Get
                If SelectedProvider Is Nothing Then Return Nothing
                Return FindAccountOption(AvailableDebitAccounts, SelectedProvider.LinkedAccountID)
            End Get
            Set(value As GatewayAccountOption)
                If SelectedProvider IsNot Nothing Then
                    SelectedProvider.LinkedAccountID = If(value IsNot Nothing, value.AccountID, Nothing)
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Public Property SelectedCreditAccount As GatewayAccountOption
            Get
                If SelectedProvider Is Nothing Then Return Nothing
                Return FindAccountOption(AvailableCreditAccounts, SelectedProvider.DefaultCreditAccountID)
            End Get
            Set(value As GatewayAccountOption)
                If SelectedProvider IsNot Nothing Then
                    SelectedProvider.DefaultCreditAccountID = If(value IsNot Nothing, value.AccountID, Nothing)
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Public Property SelectedCommissionAccount As GatewayAccountOption
            Get
                If SelectedProvider Is Nothing Then Return Nothing
                Return FindAccountOption(AvailableCommissionAccounts, SelectedProvider.CommissionAccountID)
            End Get
            Set(value As GatewayAccountOption)
                If SelectedProvider IsNot Nothing Then
                    SelectedProvider.CommissionAccountID = If(value IsNot Nothing, value.AccountID, Nothing)
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Public Property SelectedRefundDebitAccount As GatewayAccountOption
            Get
                If SelectedProvider Is Nothing Then Return Nothing
                Return FindAccountOption(AvailableRefundDebitAccounts, SelectedProvider.RefundDebitAccountID)
            End Get
            Set(value As GatewayAccountOption)
                If SelectedProvider IsNot Nothing Then
                    SelectedProvider.RefundDebitAccountID = If(value IsNot Nothing, value.AccountID, Nothing)
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Public Property SelectedRefundCreditAccount As GatewayAccountOption
            Get
                If SelectedProvider Is Nothing Then Return Nothing
                Return FindAccountOption(AvailableRefundCreditAccounts, SelectedProvider.RefundCreditAccountID)
            End Get
            Set(value As GatewayAccountOption)
                If SelectedProvider IsNot Nothing Then
                    SelectedProvider.RefundCreditAccountID = If(value IsNot Nothing, value.AccountID, Nothing)
                    OnPropertyChanged()
                End If
            End Set
        End Property

        Public Function GetAccountsCollectionForDropdown(dropdownName As String) As ObservableCollection(Of GatewayAccountOption)
            Select Case If(dropdownName, "")
                Case "DdDebitAccount"
                    Return AvailableDebitAccounts
                Case "DdCreditAccount"
                    Return AvailableCreditAccounts
                Case "DdCommissionAccount"
                    Return AvailableCommissionAccounts
                Case "DdRefundDebitAccount"
                    Return AvailableRefundDebitAccounts
                Case "DdRefundCreditAccount"
                    Return AvailableRefundCreditAccounts
                Case Else
                    Return AvailableAccounts
            End Select
        End Function

        Public Function GetFilteredAccounts(searchText As String, Optional dropdownName As String = "") As System.Collections.Generic.List(Of GatewayAccountOption)
            Dim source = GetAccountsCollectionForDropdown(dropdownName)
            If source Is Nothing Then Return New System.Collections.Generic.List(Of GatewayAccountOption)()
            If String.IsNullOrWhiteSpace(searchText) Then
                Return source.ToList()
            End If
            Dim q = searchText.Trim()
            Return source.Where(Function(a) _
                (a.DisplayText IsNot Nothing AndAlso a.DisplayText.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                (a.AccountCode IsNot Nothing AndAlso a.AccountCode.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                (a.AccountName IsNot Nothing AndAlso a.AccountName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
            ).ToList()
        End Function

        Private Sub NotifyAccountSelectionsChanged()
            OnPropertyChanged(NameOf(SelectedDebitAccount))
            OnPropertyChanged(NameOf(SelectedCreditAccount))
            OnPropertyChanged(NameOf(SelectedCommissionAccount))
            OnPropertyChanged(NameOf(SelectedRefundDebitAccount))
            OnPropertyChanged(NameOf(SelectedRefundCreditAccount))
        End Sub

        Private _isBusy As Boolean = False
        Public Property IsBusy As Boolean
            Get
                Return _isBusy
            End Get
            Set(value As Boolean)
                _isBusy = value
                OnPropertyChanged()
            End Set
        End Property

        Private _guidanceText As String = "يرجى اختيار البوابة، إدخال مفاتيح الربط، ثم الضغط على زر (🔌 اختبار الاتصال) لتفعيل زر الحفظ."
        Public Property GuidanceMessageAr As String
            Get
                Return _guidanceText
            End Get
            Set(value As String)
                _guidanceText = value
                OnPropertyChanged()
            End Set
        End Property

        Public ReadOnly Property HasSelectedProvider As Boolean
            Get
                Return SelectedProvider IsNot Nothing
            End Get
        End Property

        Public ReadOnly Property HasNoEnabledProviders As Boolean
            Get
                Return EnabledProviders Is Nothing OrElse EnabledProviders.Count = 0
            End Get
        End Property

        Public ReadOnly Property IsPaymentGatewaySelected As Boolean
            Get
                Return SelectedProvider IsNot Nothing AndAlso SelectedProvider.IsPaymentGateway
            End Get
        End Property

        Public ReadOnly Property IsDirectKnetSelected As Boolean
            Get
                Return SelectedProvider IsNot Nothing AndAlso SelectedProvider.IsDirectKnetFlow
            End Get
        End Property

        Public ReadOnly Property IsDeliveryPlatformSelected As Boolean
            Get
                Return SelectedProvider IsNot Nothing AndAlso SelectedProvider.IsDeliveryPlatform
            End Get
        End Property

        ''' <summary>
        ''' زر الحفظ لا يتفعل إلا إذا نجح اختبار الاتصال للبوابة المحددة
        ''' </summary>
        Public ReadOnly Property CanSaveConfig As Boolean
            Get
                Return SelectedProvider IsNot Nothing AndAlso SelectedProvider.IsConnectionVerified AndAlso Not IsBusy
            End Get
        End Property

        ''' <summary>
        ''' زر فصل الاتصال يتفعل عندما تكون البوابة متصلة أو مفعلة حالياً
        ''' </summary>
        Public ReadOnly Property CanDisconnectProvider As Boolean
            Get
                Return SelectedProvider IsNot Nothing AndAlso
                       (SelectedProvider.IsConfigured OrElse SelectedProvider.IsConnectionVerified) AndAlso
                       Not IsBusy
            End Get
        End Property

        Public ReadOnly Property ConnectionStatusBadge As String
            Get
                If SelectedProvider Is Nothing Then Return "⚪ لم يتم اختيار بوابة"
                Return SelectedProvider.StatusBadgeText
            End Get
        End Property

        Public ReadOnly Property ProviderCredentialsHintAr As String
            Get
                If SelectedProvider Is Nothing Then Return ""
                Select Case If(SelectedProvider.ProviderCode, "").ToUpperInvariant()
                    Case "TAP"
                        Return "🔑 دليل تعبئة Tap Payments (روابط الدفع): ضع Secret Key (مفتاح التجربة sk_test_... أو الإنتاج sk_live_... من لوحة Tap) في حقل (المفتاح السري)، و Public Key (pk_...) في (المفتاح العام)، ورابط العودة (http://185.216.203.50:8000/integrations/webhooks/tap)."
                    Case "TAP_KNET"
                        Return "💳 دليل تعبئة Tap KNET Direct (دفع مباشر): يتوجه تلقائياً إلى صفحة KNET عبر (source: src_kw.knet) وعملة KWD حصراً ورابط الـ Webhook (http://185.216.203.50:8000/integrations/webhooks/tap_kent). ينشئ عند الحفظ حساباً بنكياً مستقلاً (TapKnet) تحت 11 ويربط حساب العمولة تحت 65."
                    Case "MYFATOORAH"
                        Return "🔑 دليل تعبئة MyFatoorah (روابط الدفع): ضع API Token Key في حقل (المفتاح السري)، ومفتاح التوقيع MyFatoorah-Signature في (مفتاح الـ Webhook)، ورابط الـ Webhook (http://185.216.203.50:8000/integrations/webhooks/myfatoorah). للتجربة: Base URL = https://apitest.myfatoorah.com والتوكن الرسمي SK_KWT_... — للإنتاج: https://api.myfatoorah.com."
                    Case "MYFATOORAH_KNET"
                        Return "💳 دليل تعبئة MyFatoorah KNET Direct (دفع مباشر): يستدعي InitiatePayment لاكتشاف معرف KNET ثم ExecutePayment لتوجيه العميل مباشرة لصفحة KNET بعملة KWD، وينشئ عند الحفظ حساباً بنكياً مستقلاً (MyFatoorahKnet) تحت 11."
                    Case "UPAYMENTS"
                        Return "🔑 دليل تعبئة UPayments (API v1): ضع Bearer API Token في حقل (المفتاح السري)، ومفتاح HMAC Secret الخاص بحسابك في (مفتاح الـ Webhook)، والرابط في (Base URL): https://sandboxapi.upayments.com/api/v1 للتجربة (توكن Non-Whitelabel: NWty8gdjt79cf756hdtyu6u8jht5ns6gfhgy8hdjL) أو https://uapi.upayments.com/api/v1 للإنتاج."
                    Case "TALABAT"
                        Return "🛵 دليل تعبئة Talabat: أدخل Client Secret في (المفتاح السري)، و Chain Code في (معرف التاجر)، و Client Username في (المفتاح العام)، و Vendor ID في (مفتاح الـ Webhook)."
                    Case Else
                        Return "🔑 أدخل مفاتيح الربط الرسمية للبوابة ثم اضغط (🔌 اختبار الاتصال الفوري) قبل الحفظ."
                End Select
            End Get
        End Property

        Public ReadOnly Property LinkedEntitySummary As String
            Get
                If SelectedProvider Is Nothing Then Return "-"
                If Not SelectedProvider.IsConfigured Then
                    Return "⏳ سيتم الإنشاء والربط تلقائياً فور نجاح اختبار الاتصال وحفظ الإعدادات"
                End If
                If SelectedProvider.IsDeliveryPlatform Then
                    Return $"👤 عميل المبيعات: {If(String.IsNullOrWhiteSpace(SelectedProvider.LinkedPartnerName), SelectedProvider.ProviderNameAr, SelectedProvider.LinkedPartnerName)} | 🏦 رقم الحساب: {If(String.IsNullOrWhiteSpace(SelectedProvider.LinkedAccountCode), "مرتبط تلقائياً", SelectedProvider.LinkedAccountCode & " - " & SelectedProvider.LinkedAccountName)}"
                End If
                Return $"🏦 الحساب الفرعي في شجرة الحسابات: {If(String.IsNullOrWhiteSpace(SelectedProvider.LinkedAccountCode), "سيتم توليده عند الحفظ", SelectedProvider.LinkedAccountCode & " - " & SelectedProvider.LinkedAccountName)}"
            End Get
        End Property

        ' === Commands & Readiness ===
        Public Property IntegrationReadinessReport As SetupReadinessReport
            Get
                Return _integrationReadinessReport
            End Get
            Set(value As SetupReadinessReport)
                SetProperty(_integrationReadinessReport, value)
            End Set
        End Property

        Public Property RefreshProvidersCommand As RelayCommand
        Public Property TestConnectionCommand As RelayCommand
        Public Property SaveProviderConfigCommand As RelayCommand
        Public Property DisconnectProviderCommand As RelayCommand
        Public Property SetSandboxModeCommand As RelayCommand
        Public Property SetLiveModeCommand As RelayCommand
        Public Property RefreshIntegrationReadinessCommand As RelayCommand
        Public Property NavigateToMissingIntegrationCommand As RelayCommand

        Public Sub New()
            RefreshProvidersCommand = New RelayCommand(AddressOf ExecuteRefreshProviders)
            TestConnectionCommand = New RelayCommand(AddressOf ExecuteTestConnection)
            SaveProviderConfigCommand = New RelayCommand(AddressOf ExecuteSaveProviderConfig)
            DisconnectProviderCommand = New RelayCommand(AddressOf ExecuteDisconnectProvider)
            SetSandboxModeCommand = New RelayCommand(AddressOf ExecuteSetSandboxMode)
            SetLiveModeCommand = New RelayCommand(AddressOf ExecuteSetLiveMode)
            RefreshIntegrationReadinessCommand = New RelayCommand(AddressOf ExecuteRefreshProviders)
            NavigateToMissingIntegrationCommand = New RelayCommand(AddressOf ExecuteNavigateToMissingIntegration)

            LoadAvailableAccounts()
            LoadEnabledProviders()
        End Sub

        Private Sub PopulateOptionsCollection(target As ObservableCollection(Of GatewayAccountOption), autoDisplayText As String, accounts As System.Collections.Generic.List(Of Models.Account))
            target.Clear()
            target.Add(New GatewayAccountOption With {
                .AccountID = Nothing,
                .AccountCode = "AUTO",
                .AccountName = "تلقائي",
                .DisplayText = autoDisplayText
            })
            For Each acc In accounts
                target.Add(New GatewayAccountOption With {
                    .AccountID = acc.AccountID,
                    .AccountCode = acc.AccountCode,
                    .AccountName = acc.AccountName,
                    .DisplayText = $"{acc.AccountCode}  —  {acc.AccountName}"
                })
            Next
        End Sub

        Public Sub LoadAvailableAccounts()
            Try
                Dim list = _integrationService.GetTransactionalAccounts()
                PopulateOptionsCollection(AvailableAccounts, "🔄 تلقائي (الافتراضي: حساب البوابة / حساب العميل في الفاتورة)", list)
                PopulateOptionsCollection(AvailableDebitAccounts, "🔄 تلقائي (يُولّد تلقائياً تحت حساب 11 باسم البوابة)", list)
                PopulateOptionsCollection(AvailableCreditAccounts, "🔄 تلقائي (الافتراضي: حساب العميل في الفاتورة / 1201)", list)
                PopulateOptionsCollection(AvailableCommissionAccounts, "🔄 تلقائي (يُولّد تلقائياً تحت حساب 65: مصروف عمولات البوابة)", list)
                PopulateOptionsCollection(AvailableRefundDebitAccounts, "🔄 تلقائي (الافتراضي: حساب العميل)", list)
                PopulateOptionsCollection(AvailableRefundCreditAccounts, "🔄 تلقائي (الافتراضي: حساب البوابة)", list)
                NotifyAccountSelectionsChanged()
            Catch
            End Try
        End Sub

        Private Shared ReadOnly SandboxDefaultSecretTokens As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
            {"MYFATOORAH", "SK_KWT_vVZlnnAqu8jRByOWaRPNId4ShzEDNt256dvnjebuyzo52dXjAfRx2ixW5umjWSUx"},
            {"MYFATOORAH_KNET", "SK_KWT_vVZlnnAqu8jRByOWaRPNId4ShzEDNt256dvnjebuyzo52dXjAfRx2ixW5umjWSUx"},
            {"UPAYMENTS", "NWty8gdjt79cf756hdtyu6u8jht5ns6gfhgy8hdjL"}
        }

        Private Shared ReadOnly SandboxDefaultBaseUrls As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
            {"TAP", "https://api.tap.company/v2"},
            {"TAP_KNET", "https://api.tap.company/v2"},
            {"MYFATOORAH", "https://apitest.myfatoorah.com"},
            {"MYFATOORAH_KNET", "https://apitest.myfatoorah.com"},
            {"UPAYMENTS", "https://sandboxapi.upayments.com/api/v1"},
            {"TALABAT", "https://integration-middleware.stg.restaurant-partners.com"}
        }

        Private Sub ApplySandboxDefaultTokens(provider As IntegrationProviderConfig, Optional overwriteIfEmptyOnly As Boolean = True)
            If provider Is Nothing Then Return
            If Not String.Equals(provider.EnvironmentMode, "Sandbox", StringComparison.OrdinalIgnoreCase) Then Return

            Dim code = If(provider.ProviderCode, "").Trim().ToUpperInvariant()
            If SandboxDefaultBaseUrls.ContainsKey(code) AndAlso String.IsNullOrWhiteSpace(provider.BaseUrl) Then
                provider.BaseUrl = SandboxDefaultBaseUrls(code)
            End If

            If SandboxDefaultSecretTokens.ContainsKey(code) Then
                Dim curSecret = If(provider.SecretKeyEncrypted, "").Trim()
                If String.IsNullOrWhiteSpace(curSecret) OrElse Not overwriteIfEmptyOnly Then
                    provider.SecretKeyEncrypted = SandboxDefaultSecretTokens(code)
                End If
            End If

            If String.IsNullOrWhiteSpace(provider.DefaultCurrency) Then
                provider.DefaultCurrency = "KWD"
            End If

            If provider.IsPaymentGateway AndAlso Not String.IsNullOrWhiteSpace(code) Then
                provider.CallbackUrl = Services.Integrations.IntegrationManagerService.NormalizeWebhookUrl(provider.CallbackUrl, code)
            End If
        End Sub

        Private Sub ClearSandboxDefaultTokensForLive(provider As IntegrationProviderConfig)
            If provider Is Nothing Then Return
            Dim code = If(provider.ProviderCode, "").Trim().ToUpperInvariant()
            If SandboxDefaultSecretTokens.ContainsKey(code) AndAlso
               String.Equals(If(provider.SecretKeyEncrypted, "").Trim(), SandboxDefaultSecretTokens(code), StringComparison.Ordinal) Then
                provider.SecretKeyEncrypted = ""
            End If
        End Sub

        Private Sub RefreshSelectedProviderBindings()
            Dim current = _selectedProvider
            If current Is Nothing Then
                NotifyProviderStateChanged()
                Return
            End If
            _selectedProvider = Nothing
            OnPropertyChanged(NameOf(SelectedProvider))
            _selectedProvider = current
            NotifyProviderStateChanged()
            NotifyAccountSelectionsChanged()
        End Sub

        Public Sub LoadEnabledProviders()
            Try
                Dim currentCode As String = SelectedProvider?.ProviderCode
                EnabledProviders.Clear()

                Dim list = _integrationService.GetProviders(onlyEnabled:=True)
                For Each item In list
                    If item.IsPaymentGateway Then
                        item.CallbackUrl = Services.Integrations.IntegrationManagerService.NormalizeWebhookUrl(item.CallbackUrl, item.ProviderCode)
                    End If
                    ApplySandboxDefaultTokens(item, overwriteIfEmptyOnly:=True)
                    EnabledProviders.Add(item)
                Next

                OnPropertyChanged(NameOf(HasNoEnabledProviders))

                If EnabledProviders.Count > 0 Then
                    SelectedProvider = If(
                        EnabledProviders.FirstOrDefault(Function(p) String.Equals(p.ProviderCode, currentCode, StringComparison.OrdinalIgnoreCase)),
                        EnabledProviders.First()
                    )
                    GuidanceMessageAr = If(SelectedProvider.IsConnectionVerified,
                                           SelectedProvider.StatusMessageAr,
                                           $"أدخل بيانات الربط الخاصة بـ ({SelectedProvider.ProviderNameAr}) ثم اضغط (🔌 اختبار الاتصال الفوري) لتفعيل الحفظ.")
                Else
                    SelectedProvider = Nothing
                    GuidanceMessageAr = "لا توجد بوابات مفعلة حالياً في إعدادات الشركة (CompanySettings). يرجى تفعيل البوابات المطلوبة أولاً."
                End If
                EvaluateIntegrationReadiness()
            Catch ex As Exception
                GuidanceMessageAr = "حدث خطأ أثناء تحميل البوابات: " & ex.Message
                EvaluateIntegrationReadiness()
            End Try
        End Sub

        ''' <summary>
        ''' فحص جاهزية بوابات الدفع ومنصات التوصيل المفعلة وربطها مع بيانات الشركة والحسابات.
        ''' </summary>
        Public Sub EvaluateIntegrationReadiness()
            Dim company As Models.CompanyInfo = Nothing
            Try
                company = _settingsService.GetCompanyInfo()
            Catch
                company = New Models.CompanyInfo()
            End Try

            Dim hasCompanyCurrency As Boolean = SetupReadinessEvaluator.IsCompanyIdentityReady(company)
            Dim hasEnabledProviders As Boolean = (EnabledProviders IsNot Nothing AndAlso EnabledProviders.Count > 0)
            Dim unverifiedProviders = If(EnabledProviders, New ObservableCollection(Of IntegrationProviderConfig)()).
                                      Where(Function(p) Not SetupReadinessEvaluator.IsProviderConfiguredAndVerified(p)).ToList()
            Dim allProvidersVerified As Boolean = hasEnabledProviders AndAlso unverifiedProviders.Count = 0

            Dim unlinkedGateways = If(EnabledProviders, New ObservableCollection(Of IntegrationProviderConfig)()).
                                   Where(Function(p) p.IsPaymentGateway AndAlso (Not p.IsConfigured OrElse (Not p.LinkedAccountID.HasValue AndAlso String.IsNullOrWhiteSpace(p.LinkedAccountCode)))).ToList()
            Dim allGatewaysLinked As Boolean = hasEnabledProviders AndAlso unlinkedGateways.Count = 0

            Dim firstPendingCode As String = If(unverifiedProviders.FirstOrDefault()?.ProviderCode, unlinkedGateways.FirstOrDefault()?.ProviderCode)

            Dim checks As New List(Of SetupReadinessItem) From {
                New SetupReadinessItem With {
                    .Key = "CompanyCurrency",
                    .Title = "عملة وهوية الشركة",
                    .Hint = "أكمل اسم الشركة ورمز العملة في بيانات الشركة لاعتمادها في طلبات بوابات الدفع.",
                    .Weight = 20,
                    .IsCompleted = hasCompanyCurrency,
                    .TargetFormName = "Settings",
                    .TargetTabIndex = 3
                },
                New SetupReadinessItem With {
                    .Key = "EnabledProvidersPresent",
                    .Title = "تفعيل بوابات الدفع أو التوصيل",
                    .Hint = "فعّل بوابة دفع أو توصيل واحدة على الأقل في بيانات الشركة ثم أعد الفحص.",
                    .Weight = 20,
                    .IsCompleted = hasEnabledProviders,
                    .TargetFormName = "Settings",
                    .TargetTabIndex = 3
                },
                New SetupReadinessItem With {
                    .Key = "ProvidersVerified",
                    .Title = "اختبار الاتصال وحفظ البوابات المفعلة",
                    .Hint = If(unverifiedProviders.Count > 0,
                               "بوابات تنتظر اختبار الاتصال والحفظ: " & String.Join("، ", unverifiedProviders.Select(Function(p) p.ProviderNameAr)),
                               "أدخل المفاتيح واختبر الاتصال ثم احفظ البوابة."),
                    .Weight = 40,
                    .IsCompleted = allProvidersVerified,
                    .TargetProviderCode = firstPendingCode,
                    .CanNavigate = Not String.IsNullOrWhiteSpace(firstPendingCode)
                },
                New SetupReadinessItem With {
                    .Key = "ProvidersAccounts",
                    .Title = "ربط الحسابات المحاسبية للبوابات",
                    .Hint = If(unlinkedGateways.Count > 0,
                               "بوابات لم يُربط حسابها المحاسبي بعد: " & String.Join("، ", unlinkedGateways.Select(Function(p) p.ProviderNameAr)),
                               "احفظ البوابة بعد اختبار الاتصال لتوليد أو ربط حسابها في شجرة الحسابات تلقائياً."),
                    .Weight = 20,
                    .IsCompleted = allGatewaysLinked,
                    .TargetProviderCode = unlinkedGateways.FirstOrDefault()?.ProviderCode,
                    .CanNavigate = unlinkedGateways.Count > 0
                }
            }

            IntegrationReadinessReport = SetupReadinessEvaluator.Evaluate(
                checks,
                "جميع بوابات الدفع والتوصيل المفعلة جاهزة ومعتمدة",
                "بعض إعدادات الربط أو البوابات لم تكتمل جاهزيتها بعد",
                "مطلوب استكمال إعدادات الربط واختبار الاتصال قبل الاعتماد",
                "أكمل النواقص أدناه؛ سيختفي هذا التنبيه تلقائياً فور نجاح اختبار وحفظ جميع البوابات المفعلة."
            )
        End Sub

        Private Sub ExecuteNavigateToMissingIntegration(param As Object)
            Dim item = TryCast(param, SetupReadinessItem)
            If item Is Nothing Then Return
            If Not String.IsNullOrWhiteSpace(item.TargetFormName) Then
                SetupReadinessHub.RequestNavigation(item.TargetFormName, item.TargetTabIndex)
            ElseIf Not String.IsNullOrWhiteSpace(item.TargetProviderCode) AndAlso EnabledProviders IsNot Nothing Then
                Dim match = EnabledProviders.FirstOrDefault(Function(p) String.Equals(p.ProviderCode, item.TargetProviderCode, StringComparison.OrdinalIgnoreCase))
                If match IsNot Nothing Then SelectedProvider = match
            End If
        End Sub

        Private Sub ExecuteRefreshProviders(obj As Object)
            LoadAvailableAccounts()
            LoadEnabledProviders()
        End Sub

        Private Sub ExecuteSetSandboxMode(obj As Object)
            If SelectedProvider Is Nothing Then Return
            SelectedProvider.EnvironmentMode = "Sandbox"
            SelectedProvider.ConnectionStatus = "Disconnected"
            Select Case SelectedProvider.ProviderCode.ToUpperInvariant()
                Case "TAP", "TAP_KNET"
                    SelectedProvider.BaseUrl = "https://api.tap.company/v2"
                Case "MYFATOORAH", "MYFATOORAH_KNET"
                    SelectedProvider.BaseUrl = "https://apitest.myfatoorah.com"
                Case "UPAYMENTS"
                    SelectedProvider.BaseUrl = "https://sandboxapi.upayments.com/api/v1"
                Case "TALABAT"
                    SelectedProvider.BaseUrl = "https://integration-middleware.stg.restaurant-partners.com"
            End Select
            ApplySandboxDefaultTokens(SelectedProvider, overwriteIfEmptyOnly:=True)
            GuidanceMessageAr = "🟡 تم التبديل إلى بيئة الاختبار (Sandbox) وتعبئة جميع إعدادات التجربة الافتراضية تلقائياً. يرجى الضغط على (🔌 اختبار الاتصال) للتحقق قبل الحفظ."
            RefreshSelectedProviderBindings()
        End Sub

        Private Sub ExecuteSetLiveMode(obj As Object)
            If SelectedProvider Is Nothing Then Return
            SelectedProvider.EnvironmentMode = "Live"
            SelectedProvider.ConnectionStatus = "Disconnected"
            Select Case SelectedProvider.ProviderCode.ToUpperInvariant()
                Case "TAP", "TAP_KNET"
                    SelectedProvider.BaseUrl = "https://api.tap.company/v2"
                Case "MYFATOORAH", "MYFATOORAH_KNET"
                    SelectedProvider.BaseUrl = "https://api.myfatoorah.com"
                Case "UPAYMENTS"
                    SelectedProvider.BaseUrl = "https://uapi.upayments.com/api/v1"
                Case "TALABAT"
                    SelectedProvider.BaseUrl = "https://integration-middleware.restaurant-partners.com"
            End Select
            ClearSandboxDefaultTokensForLive(SelectedProvider)
            GuidanceMessageAr = "🟢 تم التبديل إلى البيئة الفعلية (Live). يرجى إدخال مفاتيح الإنتاج والضغط على (🔌 اختبار الاتصال) للتحقق قبل الحفظ."
            RefreshSelectedProviderBindings()
        End Sub

        Private Async Sub ExecuteTestConnection(obj As Object)
            If SelectedProvider Is Nothing OrElse IsBusy Then Return

            Try
                IsBusy = True
                GuidanceMessageAr = $"⏳ جاري اختبار الاتصال الفعلي مع خوادم {SelectedProvider.ProviderNameAr}..."
                NotifyProviderStateChanged()

                Dim result As ConnectionTestResult = Await _integrationService.TestProviderConnectionAsync(SelectedProvider)
                SelectedProvider.ConnectionStatus = result.VerifiedStatus
                SelectedProvider.StatusMessageAr = result.MessageAr
                SelectedProvider.LastTestedAt = DateTime.Now

                GuidanceMessageAr = result.MessageAr & Environment.NewLine & "💡 الخطوة التالية: " & result.NextStepGuidanceAr
            Catch ex As Exception
                Dim errInfo = IntegrationErrorClassifier.ClassifyException(
                    ex,
                    SelectedProvider?.ProviderNameAr,
                    SelectedProvider?.BaseUrl,
                    "اختبار الاتصال"
                )
                SelectedProvider.ConnectionStatus = "Error"
                SelectedProvider.StatusMessageAr = errInfo.FormatCompact()
                GuidanceMessageAr = errInfo.FormatForBanner()
                Errors.SnapMessageService.ShowIntegrationError(errInfo, ex)
            Finally
                IsBusy = False
                NotifyProviderStateChanged()
            End Try
        End Sub

        Private Sub ExecuteSaveProviderConfig(obj As Object)
            If SelectedProvider Is Nothing Then Return

            If Not SelectedProvider.IsConnectionVerified Then
                Errors.SnapMessageService.ShowWarning(
                    "لا يمكن حفظ الإعدادات وتنفيذ ما يترتب عليها إلا بعد نجاح اختبار الاتصال (🔌 اختبار الاتصال الفوري) أولاً!",
                    "اختبار الاتصال إلزامي قبل الحفظ"
                )
                Return
            End If

            Try
                IsBusy = True
                Dim saved = _integrationService.SaveProviderConfiguration(SelectedProvider)
                LoadAvailableAccounts()
                LoadEnabledProviders()

                Dim extraMsg As String = If(saved.IsDeliveryPlatform,
                    "تم إنشاء وربط عميل المبيعات (Talabat) في شجرة الحسابات وتفعيل شاشة طلبات Talabat في قسم المبيعات وتطبيق الكاشير.",
                    "تم إنشاء وربط الحساب الفرعي للبوابة تحت حساب 11 وحساب مصروف العمولات تحت حساب 65 وتفعيل إصدار روابط الدفع ورموز QR.")

                GuidanceMessageAr = $"✅ تم حفظ إعدادات ({saved.ProviderNameAr}) بنجاح! {extraMsg}"
                Errors.SnapMessageService.ShowSuccess(GuidanceMessageAr, "تم الحفظ والتفعيل بنجاح")
            Catch ex As Exception
                Dim errInfo = IntegrationErrorClassifier.ClassifyException(ex, SelectedProvider?.ProviderNameAr, SelectedProvider?.BaseUrl, "حفظ إعدادات البوابة")
                GuidanceMessageAr = errInfo.FormatForBanner()
                Errors.SnapMessageService.ShowIntegrationError(errInfo, ex)
            Finally
                IsBusy = False
                NotifyProviderStateChanged()
            End Try
        End Sub

        Private Sub ExecuteDisconnectProvider(obj As Object)
            If SelectedProvider Is Nothing OrElse IsBusy Then Return

            If Not Errors.SnapMessageService.Confirm(
                Errors.SystemMessages.Integrations.ConfirmDisconnectProvider(SelectedProvider.ProviderNameAr),
                Errors.SystemMessages.Integrations.DisconnectTitle,
                Errors.SnapConfirmIntent.DangerDelete,
                Errors.SystemMessages.Integrations.DisconnectBtn,
                Errors.SystemMessages.Common.BtnCancel) Then Return

            Try
                IsBusy = True
                Dim provName As String = SelectedProvider.ProviderNameAr
                _integrationService.DisconnectProvider(SelectedProvider.ProviderID)
                LoadEnabledProviders()
                GuidanceMessageAr = Errors.SystemMessages.Integrations.ProviderDisconnected(provName)
                Errors.SnapMessageService.ShowSuccess(GuidanceMessageAr, Errors.SystemMessages.Integrations.DisconnectDoneTitle)
            Catch ex As Exception
                Dim errInfo = IntegrationErrorClassifier.ClassifyException(ex, SelectedProvider?.ProviderNameAr, Nothing, "فصل الاتصال بالبوابة")
                GuidanceMessageAr = errInfo.FormatForBanner()
                Errors.SnapMessageService.ShowIntegrationError(errInfo, ex)
            Finally
                IsBusy = False
                NotifyProviderStateChanged()
            End Try
        End Sub

        Private Sub NotifyProviderStateChanged()
            OnPropertyChanged(NameOf(SelectedProvider))
            OnPropertyChanged(NameOf(IsDirectKnetSelected))
            OnPropertyChanged(NameOf(CanSaveConfig))
            OnPropertyChanged(NameOf(CanDisconnectProvider))
            OnPropertyChanged(NameOf(ConnectionStatusBadge))
            OnPropertyChanged(NameOf(LinkedEntitySummary))
            OnPropertyChanged(NameOf(ProviderCredentialsHintAr))
        End Sub

    End Class

End Namespace

