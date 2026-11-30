Imports System.Data
Imports System.Globalization
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    Public Class VoucherService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetAllVouchers(voucherType As String) As List(Of Voucher)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Voucher)(
                    Helpers.StoredProcedures.SP_VOUCHER_GETALL,
                    New With {.VoucherType = voucherType},
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Private Shared Function NormalizeSearchToken(value As String) As String
            If String.IsNullOrWhiteSpace(value) Then Return Nothing
            Dim trimmed = value.Trim().TrimStart("#"c).Trim()
            Return If(String.IsNullOrWhiteSpace(trimmed), Nothing, trimmed)
        End Function

        Private Shared Function MatchesAmount(voucherAmount As Decimal, amountQuery As String) As Boolean
            If String.IsNullOrWhiteSpace(amountQuery) Then Return True
            Dim cleanQuery = amountQuery.Replace(",", "").Trim()
            Dim parsedQuery As Decimal
            If Decimal.TryParse(cleanQuery, NumberStyles.Any, CultureInfo.InvariantCulture, parsedQuery) Then
                If voucherAmount = parsedQuery Then Return True
            End If
            Dim s3 = voucherAmount.ToString("0.000", CultureInfo.InvariantCulture)
            Dim sPlain = voucherAmount.ToString(CultureInfo.InvariantCulture)
            Return s3.IndexOf(cleanQuery, StringComparison.OrdinalIgnoreCase) >= 0 OrElse
                   sPlain.IndexOf(cleanQuery, StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        Private Shared Function ContainsIgnoreCase(source As String, needle As String) As Boolean
            If String.IsNullOrWhiteSpace(needle) Then Return True
            If String.IsNullOrEmpty(source) Then Return False
            Return source.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0
        End Function

        ''' <summary>
        ''' فلترة السندات في الذاكرة كمسار احتياطي متكامل (يطابق sp_Voucher_GetPaged) لضمان عمل الفلاتر حتى قبل تحديث إجراء SQL
        ''' </summary>
        Private Shared Function FilterVouchersInMemory(fullList As List(Of Voucher),
                                                       searchText As String,
                                                       criteria As VoucherFilterCriteria) As List(Of Voucher)
            If fullList Is Nothing Then Return New List(Of Voucher)()
            Dim q = NormalizeSearchToken(searchText)
            Dim noF = NormalizeSearchToken(criteria?.VoucherNo)
            Dim partnerF = If(criteria?.PartnerName, "").Trim()
            Dim accountF = If(criteria?.AccountName, "").Trim()
            Dim descF = If(criteria?.Description, "").Trim()
            Dim amtF = If(criteria?.AmountText, "").Trim()
            Dim dateFrom = criteria?.DateFrom
            Dim dateTo = criteria?.DateTo

            Return fullList.Where(Function(v)
                If v Is Nothing Then Return False

                If q IsNot Nothing Then
                    Dim matchesSearch =
                        ContainsIgnoreCase(v.Description, q) OrElse
                        ContainsIgnoreCase(v.PartnerName, q) OrElse
                        ContainsIgnoreCase(v.AccountName, q) OrElse
                        ContainsIgnoreCase(v.PaymentMethodName, q) OrElse
                        ContainsIgnoreCase(v.VoucherNo.ToString(CultureInfo.InvariantCulture), q) OrElse
                        ContainsIgnoreCase(v.VoucherID.ToString(CultureInfo.InvariantCulture), q) OrElse
                        MatchesAmount(v.Amount, q)
                    If Not matchesSearch Then Return False
                End If

                If noF IsNot Nothing Then
                    If Not (ContainsIgnoreCase(v.VoucherNo.ToString(CultureInfo.InvariantCulture), noF) OrElse
                            ContainsIgnoreCase(v.VoucherID.ToString(CultureInfo.InvariantCulture), noF)) Then
                        Return False
                    End If
                End If

                If Not String.IsNullOrWhiteSpace(partnerF) AndAlso Not ContainsIgnoreCase(v.PartnerName, partnerF) Then
                    Return False
                End If

                If Not String.IsNullOrWhiteSpace(accountF) AndAlso
                   Not (ContainsIgnoreCase(v.AccountName, accountF) OrElse ContainsIgnoreCase(v.PaymentMethodName, accountF)) Then
                    Return False
                End If

                If Not String.IsNullOrWhiteSpace(descF) AndAlso Not ContainsIgnoreCase(v.Description, descF) Then
                    Return False
                End If

                If Not String.IsNullOrWhiteSpace(amtF) AndAlso Not MatchesAmount(v.Amount, amtF) Then
                    Return False
                End If

                If dateFrom.HasValue AndAlso v.VoucherDate.Date < dateFrom.Value.Date Then
                    Return False
                End If

                If dateTo.HasValue AndAlso v.VoucherDate.Date > dateTo.Value.Date Then
                    Return False
                End If

                Return True
            End Function).ToList()
        End Function

        Public Function GetPagedVouchers(voucherType As String,
                                         pageIndex As Integer,
                                         pageSize As Integer,
                                         searchText As String,
                                         ByRef totalCount As Integer,
                                         Optional criteria As VoucherFilterCriteria = Nothing) As List(Of Voucher)
            Dim normalizedSearch = NormalizeSearchToken(searchText)
            Dim noFilter = NormalizeSearchToken(criteria?.VoucherNo)
            Dim partnerFilter = If(String.IsNullOrWhiteSpace(criteria?.PartnerName), Nothing, criteria.PartnerName.Trim())
            Dim accountFilter = If(String.IsNullOrWhiteSpace(criteria?.AccountName), Nothing, criteria.AccountName.Trim())
            Dim descFilter = If(String.IsNullOrWhiteSpace(criteria?.Description), Nothing, criteria.Description.Trim())
            Dim amountFilter = If(String.IsNullOrWhiteSpace(criteria?.AmountText), Nothing, criteria.AmountText.Trim())
            Dim dateFrom = If(criteria IsNot Nothing AndAlso criteria.DateFrom.HasValue, DirectCast(criteria.DateFrom.Value.Date, Object), Nothing)
            Dim dateTo = If(criteria IsNot Nothing AndAlso criteria.DateTo.HasValue, DirectCast(criteria.DateTo.Value.Date, Object), Nothing)

            Try
                Using conn As IDbConnection = _dbHelper.GetConnection()
                    Dim p As New DynamicParameters()
                    p.Add("@VoucherType", voucherType)
                    p.Add("@PageIndex", pageIndex)
                    p.Add("@PageSize", pageSize)
                    p.Add("@SearchText", normalizedSearch)
                    p.Add("@VoucherNoFilter", noFilter)
                    p.Add("@PartnerFilter", partnerFilter)
                    p.Add("@AccountFilter", accountFilter)
                    p.Add("@DescriptionFilter", descFilter)
                    p.Add("@AmountFilter", amountFilter)
                    p.Add("@DateFrom", dateFrom, DbType.Date)
                    p.Add("@DateTo", dateTo, DbType.Date)
                    p.Add("@TotalCount", dbType:=DbType.Int32, direction:=ParameterDirection.Output)

                    Dim result = conn.Query(Of Voucher)(
                        Helpers.StoredProcedures.SP_VOUCHER_GETPAGED,
                        p,
                        commandType:=CommandType.StoredProcedure).AsList()

                    totalCount = p.Get(Of Integer)("@TotalCount")
                    Return result
                End Using
            Catch ex As Exception
                ' Fallback in-memory filtering & paging for older DB instances without updated sp_Voucher_GetPaged
                Dim allList = GetAllVouchers(voucherType)
                Dim filtered = FilterVouchersInMemory(allList, searchText, criteria)
                totalCount = filtered.Count
                Return filtered.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToList()
            End Try
        End Function

        Public Function GetVoucherByID(voucherID As Integer) As Voucher
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.QueryFirstOrDefault(Of Voucher)(
                    Helpers.StoredProcedures.SP_VOUCHER_GETBYID,
                    New With {.VoucherID = voucherID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Function SaveVoucher(v As Voucher) As Integer
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.ExecuteScalar(Of Integer)(
                    Helpers.StoredProcedures.SP_VOUCHER_SAVE,
                    New With {v.VoucherID, v.VoucherType, v.VoucherDate, v.PartnerID, v.AccountID,
                              v.Amount, v.Description, v.PaymentMethod, v.UserID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Sub DeleteVoucher(voucherID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(
                    Helpers.StoredProcedures.SP_VOUCHER_DELETE,
                    New With {.VoucherID = voucherID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Sub

        Public Function SearchVouchers(voucherType As String, searchText As String) As List(Of Voucher)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Voucher)(
                    Helpers.StoredProcedures.SP_VOUCHER_SEARCH,
                    New With {.VoucherType = voucherType, .SearchText = searchText},
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        Public Sub PostVoucher(voucherID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(
                    Helpers.StoredProcedures.SP_VOUCHER_POST,
                    New With {.VoucherID = voucherID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Sub

        Public Sub UnpostVoucher(voucherID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(
                    Helpers.StoredProcedures.SP_VOUCHER_UNPOST,
                    New With {.VoucherID = voucherID},
                    commandType:=CommandType.StoredProcedure)
            End Using
        End Sub
    End Class
End Namespace
