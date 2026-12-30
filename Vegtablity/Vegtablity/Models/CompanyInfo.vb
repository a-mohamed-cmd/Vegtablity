Imports System
Imports System.Collections.Generic
Imports System.ComponentModel
Imports System.Linq
Imports System.Web.Script.Serialization

Namespace Models
    Public Class ReportSignatureItem
        Implements INotifyPropertyChanged

        Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged

        Private Sub OnPropertyChanged(propName As String)
            RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propName))
        End Sub

        Private _title As String = ""
        Public Property Title As String
            Get
                Return _title
            End Get
            Set(value As String)
                _title = If(value, "")
                OnPropertyChanged(NameOf(Title))
            End Set
        End Property

        Private _signerName As String = ""
        Public Property SignerName As String
            Get
                Return _signerName
            End Get
            Set(value As String)
                _signerName = If(value, "")
                OnPropertyChanged(NameOf(SignerName))
            End Set
        End Property

        Private _isEnabled As Boolean = True
        Public Property IsEnabled As Boolean
            Get
                Return _isEnabled
            End Get
            Set(value As Boolean)
                _isEnabled = value
                OnPropertyChanged(NameOf(IsEnabled))
            End Set
        End Property
    End Class

    Public Class CompanyInfo
        Public Property CompanyName As String
        Public Property Address As String
        Public Property Phone As String
        Public Property Email As String
        Public Property Logo As Byte()
        Public Property CurrencySymbol As String
        Public Property UnifiedPartnerSearch As Boolean = True
        Public Property UseDetailedInvoiceDesign As Boolean = False
        Public Property UseCustomInvoiceDesign As Boolean = False
        Public Property ProductionMode As Boolean = False
        Public Property EnableDailyOrders As Boolean = False
        Public Property DeliverySystemMode As String = Nothing
        Public Property EnableSalesDiscounts As Boolean = False
        Public Property EnableHR As Boolean = False

        ' === Integration Feature Flags ===
        Public Property EnableTapIntegration As Boolean = False
        Public Property EnableMyFatoorahIntegration As Boolean = False
        Public Property EnableUPaymentsIntegration As Boolean = False
        Public Property EnableTalabatIntegration As Boolean = False
        Public Property EnableJahezIntegration As Boolean = False
        Public Property PromptSendPaymentLinkOnSave As Boolean = False

        ' === Dynamic Report Signatures ===
        Public Property EnableReportSignatures As Boolean = False
        Public Property ReportSignaturesJson As String = ""

        ' === Document Copy Feature Toggles ===
        Public Property EnableInvoiceCopy As Boolean = False
        Public Property EnableQuoteCopy As Boolean = False
        Public Property EnableTransferCopy As Boolean = False

        Public ReadOnly Property HasAnyIntegrationEnabled As Boolean
            Get
                Return EnableTapIntegration OrElse EnableMyFatoorahIntegration OrElse EnableUPaymentsIntegration OrElse EnableTalabatIntegration OrElse EnableJahezIntegration
            End Get
        End Property

        Public Function GetActiveReportSignatures() As List(Of ReportSignatureItem)
            If Not EnableReportSignatures Then Return New List(Of ReportSignatureItem)()
            Return ParseReportSignatures(ReportSignaturesJson).
                   Where(Function(s) s IsNot Nothing AndAlso s.IsEnabled AndAlso (Not String.IsNullOrWhiteSpace(s.Title) OrElse Not String.IsNullOrWhiteSpace(s.SignerName))).
                   ToList()
        End Function

        Public Shared Function ParseReportSignatures(json As String) As List(Of ReportSignatureItem)
            Dim result As New List(Of ReportSignatureItem)()
            If String.IsNullOrWhiteSpace(json) Then Return result
            Try
                Dim ser As New JavaScriptSerializer()
                Dim list = ser.Deserialize(Of List(Of ReportSignatureItem))(json)
                If list IsNot Nothing Then result.AddRange(list)
            Catch
            End Try
            Return result
        End Function

        Public Shared Function SerializeReportSignatures(items As IEnumerable(Of ReportSignatureItem)) As String
            Dim clean = If(items, Enumerable.Empty(Of ReportSignatureItem)()).
                        Where(Function(x) x IsNot Nothing AndAlso (Not String.IsNullOrWhiteSpace(x.Title) OrElse Not String.IsNullOrWhiteSpace(x.SignerName))).
                        Select(Function(x) New With {
                            .Title = If(x.Title, "").Trim(),
                            .SignerName = If(x.SignerName, "").Trim(),
                            .IsEnabled = x.IsEnabled
                        }).ToList()
            Dim ser As New JavaScriptSerializer()
            Return ser.Serialize(clean)
        End Function

        Public Shared Function GetDefaultReportSignatures() As List(Of ReportSignatureItem)
            Return New List(Of ReportSignatureItem) From {
                New ReportSignatureItem With {.Title = "إعداد وتجهيز", .SignerName = "المحاسب", .IsEnabled = True},
                New ReportSignatureItem With {.Title = "المراجعة والتدقيق", .SignerName = "المدير المالي", .IsEnabled = True},
                New ReportSignatureItem With {.Title = "الاعتماد", .SignerName = "المدير العام", .IsEnabled = True}
            }
        End Function
    End Class
End Namespace
