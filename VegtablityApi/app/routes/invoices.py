from fastapi import APIRouter, Depends, HTTPException, Request, status
from app.schemas.invoices import InvoiceCreate, InvoiceUpdateWithDelivery, InvoiceResponse
from app.services.invoice_service import InvoiceService
from app.core.security import get_current_user_id
from typing import List

router = APIRouter()

@router.get("", response_model=List[dict], include_in_schema=False)
@router.get("/", response_model=List[dict])
async def get_invoices(
    type: str = "Sales", 
    search: str = None,
    shift_id: int = None,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        return service.get_all_invoices(type, search, shift_id)
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.post("/{inv_id}/pay", response_model=dict)
async def pay_invoice(
    inv_id: int,
    payload: dict,
    user_id: int = Depends(get_current_user_id)
):
    payment_amount = payload.get("PaymentAmount")
    payment_account_id = payload.get("PaymentAccountID")
    
    if payment_amount is None or payment_amount <= 0:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="مبلغ السداد يجب أن يكون أكبر من الصفر")
        
    service = InvoiceService()
    try:
        success = service.pay_invoice(inv_id, payment_amount, payment_account_id, user_id)
        if not success:
            raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail="فشل سداد الفاتورة")
        return {"message": "تم سداد الفاتورة بنجاح"}
    except Exception as e:
        raise HTTPException(status_code=status.HTTP_500_INTERNAL_SERVER_ERROR, detail=str(e))

@router.get("/daily-orders", response_model=List[dict])
async def get_daily_orders(
    date: str,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        return service.get_daily_orders(date)
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/daily-orders/report", response_model=dict)
async def get_daily_orders_report(
    date: str,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        return service.get_daily_orders_report(date)
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.get("/by-phone", response_model=dict)
async def search_invoices_by_phone(
    phone: str,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        return service.search_invoices_by_phone(phone)
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.get("/{inv_id}", response_model=dict)
async def get_invoice(
    inv_id: int,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        invoice = service.get_invoice_details(inv_id)
        if not invoice:
            raise HTTPException(status_code=404, detail="Invoice not found")
        return invoice
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.get("/{inv_id}/payment-splits", response_model=List[dict])
async def get_invoice_payment_splits(
    inv_id: int,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        return service.get_payment_splits(inv_id)
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.get("/{inv_id}/check-unpost-impact", response_model=dict)
async def check_invoice_unpost_impact(
    inv_id: int,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        return service.check_unpost_impact(inv_id)
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.post("/", response_model=InvoiceResponse)
async def create_invoice(
    invoice: InvoiceCreate,
    request: Request,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        device_name = request.headers.get("X-Device-Name")
        inv_id = int(service.save_invoice(invoice, user_id, device_name=device_name))
        return {
            "InvID": inv_id,
            "id": inv_id,
            "InvoiceID": inv_id,
            "message": "Invoice saved successfully"
        }
    except ValueError as ve:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(ve))
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))


@router.put("/{inv_id}/with-delivery", response_model=InvoiceResponse)
async def update_invoice_with_delivery(
    inv_id: int,
    invoice: InvoiceUpdateWithDelivery,
    request: Request,
    user_id: int = Depends(get_current_user_id)
):
    """
    Separate atomic endpoint for updating an invoice, its details, payment splits,
    and delivery info (TempOrderInfo) when EnableDailyOrders is enabled.
    """
    service = InvoiceService()
    try:
        device_name = request.headers.get("X-Device-Name")
        updated_id = int(service.update_invoice_with_delivery(inv_id, invoice, user_id, device_name=device_name))
        return {
            "InvID": updated_id,
            "id": updated_id,
            "InvoiceID": updated_id,
            "message": "Invoice and delivery details updated successfully"
        }
    except ValueError as ve:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(ve))
    except Exception as e:
        raise HTTPException(status_code=status.HTTP_500_INTERNAL_SERVER_ERROR, detail=str(e))


@router.delete("/{inv_id}", response_model=dict)
async def delete_invoice(
    inv_id: int,
    user_id: int = Depends(get_current_user_id)
):
    service = InvoiceService()
    try:
        return service.delete_invoice(inv_id, user_id)
    except PermissionError as pe:
        raise HTTPException(status_code=status.HTTP_403_FORBIDDEN, detail=str(pe))
    except LookupError as le:
        raise HTTPException(status_code=status.HTTP_404_NOT_FOUND, detail=str(le))
    except ValueError as ve:
        raise HTTPException(status_code=status.HTTP_400_BAD_REQUEST, detail=str(ve))
    except Exception as e:
        raise HTTPException(status_code=status.HTTP_500_INTERNAL_SERVER_ERROR, detail=str(e))

