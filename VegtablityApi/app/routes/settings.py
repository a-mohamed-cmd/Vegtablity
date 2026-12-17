from fastapi import APIRouter, HTTPException, status, Request, Query
from typing import Optional
from app.services.settings_service import SettingsService
from app.schemas.settings import PrinterSettingsSaveRequest
from app.routes.reports import extract_database

router = APIRouter()

@router.get("/company", response_model=dict)
async def get_company_settings(
    request: Request,
    database: Optional[str] = Query(None, description="Database name/alias e.g. WashaDB, washa")
):
    db = extract_database(request, database)
    service = SettingsService()
    try:
        settings = service.get_company_settings(catalog=db)
        return settings
    except Exception as e:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=f"خطأ أثناء جلب إعدادات الشركة: {str(e)}"
        )

@router.post("/printer", response_model=dict)
async def save_printer_settings(request: PrinterSettingsSaveRequest):
    service = SettingsService()
    try:
        success = service.save_printer_settings(request.model_dump())
        return {"success": success, "message": "تم حفظ الإعدادات بنجاح في قاعدة البيانات"}
    except Exception as e:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=f"خطأ أثناء حفظ إعدادات الطابعة: {str(e)}"
        )

@router.get("/printer/{machine_hwid}", response_model=dict)
async def get_printer_settings(machine_hwid: str):
    service = SettingsService()
    try:
        settings = service.get_printer_settings(machine_hwid)
        # Return settings dict (might be empty if new machine)
        return settings
    except Exception as e:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=f"خطأ أثناء جلب إعدادات الطابعة للجهاز: {str(e)}"
        )

from typing import List

@router.get("/warehouses", response_model=List[dict])
async def get_warehouses():
    service = SettingsService()
    try:
        return service.get_warehouses()
    except Exception as e:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=f"خطأ أثناء جلب المستودعات: {str(e)}"
        )

@router.get("/payment-accounts", response_model=List[dict])
async def get_payment_accounts():
    try:
        from app.services.voucher_service import VoucherService
        return VoucherService().get_accounts_for_voucher()
    except Exception as e:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=f"خطأ أثناء جلب طرق الدفع: {str(e)}"
        )


@router.get("/inventory-costing", response_model=dict)
async def get_inventory_costing_settings():
    service = SettingsService()
    try:
        return service.get_inventory_costing_settings()
    except Exception as e:
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail=f"خطأ أثناء جلب إعدادات تكلفة المخزون: {str(e)}"
        )



