Imports System.Data
Imports Dapper
Imports Vegtablity.Models

Namespace Services
    Public Class WarehouseService
        Private ReadOnly _dbHelper As DatabaseHelper

        Public Sub New()
            _dbHelper = New DatabaseHelper()
        End Sub

        Public Function GetAllWarehouses() As List(Of Warehouse)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Warehouse)(
                    Helpers.StoredProcedures.SP_WAREHOUSE_GETALL,
                    commandType:=CommandType.StoredProcedure).AsList()
            End Using
        End Function

        ''' <summary>
        ''' فلترة قائمة المستودعات بالاسم أو الرقم لعرضها في SearchableDropdown.
        ''' </summary>
        Public Shared Function FilterWarehouses(source As IEnumerable(Of Warehouse), Optional searchText As String = "") As List(Of Warehouse)
            If source Is Nothing Then Return New List(Of Warehouse)()
            Dim txt = If(searchText, "").Trim()
            If String.IsNullOrEmpty(txt) Then Return source.ToList()
            Return source.Where(Function(w) w IsNot Nothing AndAlso
                                            ((Not String.IsNullOrEmpty(w.WarehouseName) AndAlso w.WarehouseName.IndexOf(txt, StringComparison.OrdinalIgnoreCase) >= 0) OrElse
                                             w.WarehouseID.ToString().Equals(txt, StringComparison.Ordinal))).ToList()
        End Function
    End Class
End Namespace
