Imports System.Linq
Imports Vegtablity.Models

Namespace Helpers
    ''' <summary>
    ''' مساعد عام قابل لإعادة الاستخدام للبحث والفلترة عبر جميع الأعمدة في الجداول والفواتير والتقارير.
    ''' </summary>
    Public NotInheritable Class SearchFilterHelper
        Private Sub New()
        End Sub

        ''' <summary>
        ''' توحيد النص العربي وإزالة المسافات الزائدة لتسهيل البحث الشامل.
        ''' </summary>
        Public Shared Function NormalizeSearchText(value As String) As String
            If String.IsNullOrWhiteSpace(value) Then Return String.Empty
            Return value.Trim().
                         ToLowerInvariant().
                         Replace("أ", "ا").
                         Replace("إ", "ا").
                         Replace("آ", "ا").
                         Replace("ى", "ي").
                         Replace("ة", "ه").
                         Replace("ؤ", "و").
                         Replace("ئ", "ي")
        End Function

        ''' <summary>
        ''' تقسيم نص البحث إلى كلمات موحّدة (يدعم البحث المتعدد الكلمات).
        ''' </summary>
        Public Shared Function ParseSearchTerms(searchText As String) As String()
            If String.IsNullOrWhiteSpace(searchText) Then Return Array.Empty(Of String)()
            Return NormalizeSearchText(searchText).
                   Split(New Char() {" "c, vbTab(0)}, StringSplitOptions.RemoveEmptyEntries)
        End Function

        ''' <summary>
        ''' إضافة جميع صيغ عرض الرقم (مع/بدون فواصل، مع/بدون أقواس للسالب) لقائمة القيم القابلة للبحث.
        ''' </summary>
        Public Shared Sub AppendSearchableAmount(values As List(Of String), amount As Decimal)
            If values Is Nothing Then Return
            Dim inv = Global.System.Globalization.CultureInfo.InvariantCulture
            values.Add(amount.ToString("N3", inv))
            If amount < 0 Then
                values.Add("(" & Math.Abs(amount).ToString("N3", inv) & ")")
            End If
            values.Add(amount.ToString("0.###", inv))
            values.Add(amount.ToString("0.000", inv))
        End Sub

        ''' <summary>
        ''' التحقق من تطابق جميع كلمات البحث مع أي قيمة ضمن الحقول المعروضة للصف.
        ''' </summary>
        Public Shared Function MatchesSearchTerms(terms As String(), ParamArray values As String()) As Boolean
            If terms Is Nothing OrElse terms.Length = 0 Then Return True
            If values Is Nothing OrElse values.Length = 0 Then Return False
            Dim haystack = NormalizeSearchText(String.Join(" ", values.Where(Function(v) Not String.IsNullOrEmpty(v))))
            Return terms.All(Function(t) haystack.Contains(t))
        End Function

        ''' <summary>
        ''' التحقق من تطابق سطر تفاصيل الفاتورة مع كلمات البحث عبر كافة خلايا السطر
        ''' (الكود/الباركود، اسم الصنف، الوحدة، الكمية، السعر، الإجمالي).
        ''' </summary>
        Public Shared Function MatchesInvoiceDetail(detail As InvoiceDetail, terms As String()) As Boolean
            If detail Is Nothing Then Return False
            If terms Is Nothing OrElse terms.Length = 0 Then Return True

            Dim values As New List(Of String) From {
                If(detail.Barcode, String.Empty),
                If(detail.ProductName, String.Empty),
                If(detail.ProductNameEn, String.Empty),
                If(detail.UnitName, String.Empty)
            }
            AppendSearchableAmount(values, detail.Quantity)
            AppendSearchableAmount(values, detail.UnitPrice)
            AppendSearchableAmount(values, detail.TotalPrice)

            Return MatchesSearchTerms(terms, values.ToArray())
        End Function
    End Class
End Namespace
