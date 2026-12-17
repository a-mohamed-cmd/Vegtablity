from typing import Optional
from fastapi import APIRouter, Depends, HTTPException, Query, Request, status

from app.core.security import get_current_user_id
from app.schemas.transfers import TransferActionResponse, TransferSaveRequest
from app.services.transfer_service import TransferService

router = APIRouter()


@router.get("", response_model=dict, include_in_schema=False)
@router.get("/", response_model=dict)
async def get_transfers(
    page_number: int = Query(1, ge=1),
    page_size: int = Query(20, ge=1, le=200),
    from_date: Optional[str] = None,
    to_date: Optional[str] = None,
    warehouse_id: Optional[int] = None,
    status_filter: Optional[int] = None,
    search_text: Optional[str] = None,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "view")
    return TransferService().get_transfers_paged(
        page_number=page_number,
        page_size=page_size,
        from_date=from_date,
        to_date=to_date,
        warehouse_id=warehouse_id,
        status_filter=status_filter,
        search_text=search_text,
    )


@router.get("/product-cost", response_model=dict)
async def get_transfer_product_cost(
    product_id: int,
    warehouse_id: Optional[int] = Query(None),
    from_warehouse_id: Optional[int] = Query(None),
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "view")
    resolved_wh = warehouse_id if warehouse_id is not None else from_warehouse_id
    if resolved_wh is None or resolved_wh <= 0:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="يرجى تحديد رقم المستودع.")
    return TransferService().get_product_cost(product_id, resolved_wh)


@router.get("/{transfer_id}", response_model=dict)
async def get_transfer_by_id(
    transfer_id: int,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "view")
    data = TransferService().get_transfer_by_id(transfer_id)
    if not data:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail="لم يتم العثور على سند التحويل المخزني.")
    return data


@router.post("", response_model=TransferActionResponse, include_in_schema=False)
@router.post("/", response_model=TransferActionResponse)
async def create_transfer(
    payload: TransferSaveRequest,
    request: Request,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "add")
    device_name = payload.DeviceName or request.headers.get("X-Device-Name")
    payload.TransferID = 0
    try:
        transfer_id = TransferService().save_transfer(payload, user_id, device_name=device_name)
        return {"TransferID": transfer_id, "message": "تم حفظ سند التحويل المخزني بنجاح"}
    except ValueError as ve:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(ve))


@router.put("/{transfer_id}", response_model=TransferActionResponse)
async def update_transfer(
    transfer_id: int,
    payload: TransferSaveRequest,
    request: Request,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "edit")
    device_name = payload.DeviceName or request.headers.get("X-Device-Name")
    payload.TransferID = transfer_id
    try:
        saved_id = TransferService().save_transfer(payload, user_id, device_name=device_name)
        return {"TransferID": saved_id, "message": "تم تعديل سند التحويل المخزني بنجاح"}
    except ValueError as ve:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(ve))


@router.post("/{transfer_id}/post", response_model=TransferActionResponse)
async def post_transfer(
    transfer_id: int,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "edit")
    TransferService().post_transfer(transfer_id, user_id)
    return {"TransferID": transfer_id, "message": "تم ترحيل سند التحويل المخزني وتحديث المخزون والقيود بنجاح"}


@router.post("/{transfer_id}/unpost", response_model=TransferActionResponse)
async def unpost_transfer(
    transfer_id: int,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "edit")
    TransferService().unpost_transfer(transfer_id, user_id)
    return {"TransferID": transfer_id, "message": "تم إلغاء ترحيل سند التحويل وإرجاع الكميات وحذف القيد"}


@router.get("/{transfer_id}/check-unpost-impact", response_model=dict)
async def check_transfer_unpost_impact(
    transfer_id: int,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "view")
    return TransferService().check_unpost_impact(transfer_id)


@router.delete("/{transfer_id}", response_model=TransferActionResponse)
async def delete_transfer(
    transfer_id: int,
    user_id: int = Depends(get_current_user_id),
):
    TransferService.require_permission(user_id, "delete")
    TransferService().delete_transfer(transfer_id)
    return {"TransferID": transfer_id, "message": "تم حذف سند التحويل المخزني بنجاح"}
