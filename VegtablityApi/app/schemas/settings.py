from pydantic import BaseModel
from typing import Optional

class CompanySettingsResponse(BaseModel):
    id: Optional[int] = None
    CompanyName: Optional[str] = None
    Address: Optional[str] = None
    Phone: Optional[str] = None
    Email: Optional[str] = None
    Logo: Optional[str] = None
    CurrencySymbol: Optional[str] = None
    IsActive: Optional[bool] = None
    ProductionMode: Optional[bool] = None
    EnableDailyOrders: Optional[bool] = False
    DeliverySystemMode: Optional[str] = None
    EnableSalesDiscounts: Optional[bool] = False

    class Config:
        from_attributes = True

class PrinterSettingsSaveRequest(BaseModel):
    MachineHWID: str
    ConnectionType: str
    IPAddress: Optional[str] = None
    Port: Optional[int] = 9100
    BluetoothDevice: Optional[str] = None


class InventoryCostingSettingsModel(BaseModel):
    RecipeCostCalculationMode: Optional[str] = "AvgCostPrice"
    TransferRawNormalCostMode: Optional[str] = "AvgCostPrice"
    TransferManufacturedCostMode: Optional[str] = "AvgCostThenCatalog"
    WastageCostMode: Optional[str] = "AvgCostPrice"
    StockTakeCostMode: Optional[str] = "AvgCostPrice"
    ManufacturedCostPriorityMode: Optional[str] = "AvgCostThenCatalog"
    FilterTransferProductsByWarehouseStock: Optional[bool] = True
