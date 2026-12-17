from pydantic import BaseModel, Field
from typing import List, Optional
from datetime import datetime


class TransferItemRequest(BaseModel):
    ProductID: int
    Quantity: float = Field(..., gt=0)
    UnitCost: Optional[float] = 0.0


class TransferSaveRequest(BaseModel):
    TransferID: Optional[int] = 0
    TransferDate: Optional[datetime] = None
    FromWarehouseID: int
    ToWarehouseID: int
    Notes: Optional[str] = None
    IsPosted: bool = False
    ShiftID: Optional[int] = None
    DeviceName: Optional[str] = None
    ClientRequestId: Optional[str] = None
    Details: List[TransferItemRequest]


class TransferActionResponse(BaseModel):
    TransferID: int
    message: str
