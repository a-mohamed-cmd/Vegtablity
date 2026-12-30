Imports Dapper
Imports System.Data
Imports Vegtablity.Models

Namespace Services
    Public Class SettingsService
        Private ReadOnly _dbHelper As New DatabaseHelper()

        ''' <summary>
        ''' يُطلق عند حفظ بيانات الشركة لتحديث فحص الجاهزية في الشاشات المرتبطة.
        ''' </summary>
        Public Shared Event CompanyInfoChanged As EventHandler

        Public Function GetCompanyInfo() As CompanyInfo
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim info = conn.Query(Of CompanyInfo)(
                    Helpers.StoredProcedures.SP_COMPANY_SETTINGS_GET,
                    commandType:=CommandType.StoredProcedure
                ).FirstOrDefault()
                Return info
            End Using
        End Function

        Public Sub SaveCompanyInfo(info As CompanyInfo)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Dim p = New With {
                    .CompanyName = info.CompanyName,
                    .Address = info.Address,
                    .Phone = info.Phone,
                    .Email = info.Email,
                    .Logo = info.Logo,
                    .CurrencySymbol = info.CurrencySymbol,
                    .UnifiedPartnerSearch = info.UnifiedPartnerSearch,
                    .UseDetailedInvoiceDesign = info.UseDetailedInvoiceDesign,
                    .UseCustomInvoiceDesign = info.UseCustomInvoiceDesign,
                    .ProductionMode = info.ProductionMode,
                    .EnableDailyOrders = info.EnableDailyOrders,
                    .DeliverySystemMode = info.DeliverySystemMode,
                    .EnableSalesDiscounts = info.EnableSalesDiscounts,
                    .EnableHR = info.EnableHR,
                    .EnableTapIntegration = info.EnableTapIntegration,
                    .EnableMyFatoorahIntegration = info.EnableMyFatoorahIntegration,
                    .EnableUPaymentsIntegration = info.EnableUPaymentsIntegration,
                    .EnableTalabatIntegration = info.EnableTalabatIntegration,
                    .EnableJahezIntegration = info.EnableJahezIntegration,
                    .PromptSendPaymentLinkOnSave = info.PromptSendPaymentLinkOnSave,
                    .EnableReportSignatures = info.EnableReportSignatures,
                    .ReportSignaturesJson = info.ReportSignaturesJson,
                    .EnableInvoiceCopy = info.EnableInvoiceCopy,
                    .EnableQuoteCopy = info.EnableQuoteCopy,
                    .EnableTransferCopy = info.EnableTransferCopy
                }
                Try
                    conn.Execute(
                        Helpers.StoredProcedures.SP_COMPANY_SETTINGS_SAVE,
                        p,
                        commandType:=CommandType.StoredProcedure
                    )
                Catch ex As Global.System.Data.SqlClient.SqlException When ex.Number = 8145
                    conn.Execute(
                        Helpers.StoredProcedures.SP_COMPANY_SETTINGS_SAVE,
                        New With {
                            .CompanyName = info.CompanyName,
                            .Address = info.Address,
                            .Phone = info.Phone,
                            .Email = info.Email,
                            .Logo = info.Logo,
                            .CurrencySymbol = info.CurrencySymbol,
                            .UnifiedPartnerSearch = info.UnifiedPartnerSearch,
                            .UseDetailedInvoiceDesign = info.UseDetailedInvoiceDesign,
                            .UseCustomInvoiceDesign = info.UseCustomInvoiceDesign,
                            .ProductionMode = info.ProductionMode,
                            .EnableDailyOrders = info.EnableDailyOrders,
                            .DeliverySystemMode = info.DeliverySystemMode,
                            .EnableSalesDiscounts = info.EnableSalesDiscounts,
                            .EnableHR = info.EnableHR,
                            .EnableTapIntegration = info.EnableTapIntegration,
                            .EnableMyFatoorahIntegration = info.EnableMyFatoorahIntegration,
                            .EnableUPaymentsIntegration = info.EnableUPaymentsIntegration,
                            .EnableTalabatIntegration = info.EnableTalabatIntegration,
                            .EnableJahezIntegration = info.EnableJahezIntegration,
                            .PromptSendPaymentLinkOnSave = info.PromptSendPaymentLinkOnSave
                        },
                        commandType:=CommandType.StoredProcedure
                    )
                End Try
            End Using
            RaiseEvent CompanyInfoChanged(Me, EventArgs.Empty)
            Helpers.SetupReadinessHub.NotifySettingsChanged("CompanyInfo")
        End Sub

        ' === Units ===
        Public Function GetAllUnits() As IEnumerable(Of Unit)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Unit)(Helpers.StoredProcedures.SP_UNIT_GETALL, commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Sub SaveUnit(u As Unit)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(Helpers.StoredProcedures.SP_UNIT_SAVE, New With {.UnitID = u.UnitID, .UnitName = u.UnitName}, commandType:=CommandType.StoredProcedure)
            End Using
            Helpers.SetupReadinessHub.NotifySettingsChanged("Settings")
        End Sub

        Public Sub DeleteUnit(unitID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(Helpers.StoredProcedures.SP_UNIT_DELETE, New With {.UnitID = unitID}, commandType:=CommandType.StoredProcedure)
            End Using
            Helpers.SetupReadinessHub.NotifySettingsChanged("Settings")
        End Sub

        ' === Categories ===
        Public Function GetAllCategories() As IEnumerable(Of Category)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Category)(Helpers.StoredProcedures.SP_CATEGORY_GETALL, commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Sub SaveCategory(c As Category)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(Helpers.StoredProcedures.SP_CATEGORY_SAVE, New With {.CatID = c.CatID, .CatName = c.CatName}, commandType:=CommandType.StoredProcedure)
            End Using
            Helpers.SetupReadinessHub.NotifySettingsChanged("Settings")
        End Sub

        Public Sub DeleteCategory(catID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(Helpers.StoredProcedures.SP_CATEGORY_DELETE, New With {.CatID = catID}, commandType:=CommandType.StoredProcedure)
            End Using
            Helpers.SetupReadinessHub.NotifySettingsChanged("Settings")
        End Sub

        ' === Warehouses ===
        Public Function GetAllWarehouses() As IEnumerable(Of Warehouse)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                Return conn.Query(Of Warehouse)(Helpers.StoredProcedures.SP_WAREHOUSE_GETALL, commandType:=CommandType.StoredProcedure)
            End Using
        End Function

        Public Sub SaveWarehouse(w As Warehouse)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(Helpers.StoredProcedures.SP_WAREHOUSE_SAVE, New With {
                    .WarehouseID = w.WarehouseID,
                    .WarehouseName = w.WarehouseName,
                    .Address = w.Address,
                    .KeeperName = w.KeeperName,
                    .AccountID = w.AccountID
                }, commandType:=CommandType.StoredProcedure)
            End Using
            Helpers.SetupReadinessHub.NotifySettingsChanged("Settings")
        End Sub

        Public Sub DeleteWarehouse(warehouseID As Integer)
            Using conn As IDbConnection = _dbHelper.GetConnection()
                conn.Execute(Helpers.StoredProcedures.SP_WAREHOUSE_DELETE, New With {.WarehouseID = warehouseID}, commandType:=CommandType.StoredProcedure)
            End Using
            Helpers.SetupReadinessHub.NotifySettingsChanged("Settings")
        End Sub

    End Class
End Namespace
