Imports System.Data
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    Public Class PartnerService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetAllPartners(partnerType As String) As List(Of Partner)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Partner)(
                    Helpers.StoredProcedures.SP_PARTNER_GETALL,
                    New With {.PartnerType = partnerType},
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Function GetPartnerByID(partnerID As Integer) As Partner
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.QueryFirstOrDefault(Of Partner)(
                    Helpers.StoredProcedures.SP_PARTNER_GETBYID,
                    New With {.PartnerID = partnerID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Function SavePartner(p As Partner) As Integer
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.ExecuteScalar(Of Integer)(
                    Helpers.StoredProcedures.SP_PARTNER_SAVE,
                    New With {p.PartnerID, p.PartnerName, p.PartnerType, p.Phone, p.Address, p.AccountID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Sub DeletePartner(partnerID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(
                    Helpers.StoredProcedures.SP_PARTNER_DELETE,
                    New With {.PartnerID = partnerID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Sub

        Public Function SearchPartners(partnerType As String, searchText As String) As List(Of Partner)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Partner)(
                    Helpers.StoredProcedures.SP_PARTNER_SEARCH,
                    New With {.PartnerType = partnerType, .SearchText = searchText},
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        ''' <summary>
        ''' جلب جميع الشركاء (عملاء + موردون) مع دعم البحث بالاسم أو رقم الحساب.
        ''' </summary>
        Public Function SearchAllPartners(Optional searchText As String = "") As List(Of Partner)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Partner)(
                    Helpers.StoredProcedures.SP_PARTNER_SEARCH_ALL,
                    New With {.SearchText = searchText},
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        ''' <summary>
        ''' فلترة قائمة الشركاء في الذاكرة بالاسم أو الهاتف أو كود الحساب دون الاتصال بقاعدة البيانات مع كل حرف.
        ''' </summary>
        Public Shared Function FilterPartners(source As IEnumerable(Of Partner), Optional searchText As String = "") As List(Of Partner)
            If source Is Nothing Then Return New List(Of Partner)()
            Dim txt = If(searchText, "").Trim()
            If String.IsNullOrEmpty(txt) Then Return source.ToList()
            Return source.Where(Function(p) p IsNot Nothing AndAlso
                                            ((Not String.IsNullOrEmpty(p.PartnerName) AndAlso p.PartnerName.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                                             (Not String.IsNullOrEmpty(p.Phone) AndAlso p.Phone.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                                             (Not String.IsNullOrEmpty(p.AccountCode) AndAlso p.AccountCode.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                                             p.SearchText.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                                             p.PartnerID.ToString().Equals(txt, StringComparison.Ordinal))).ToList()
        End Function
    End Class
End Namespace
