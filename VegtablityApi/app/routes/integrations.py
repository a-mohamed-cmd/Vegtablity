import html
import json
from typing import Optional
from fastapi import APIRouter, Depends, HTTPException, Request
from fastapi.responses import HTMLResponse
from app.core.security import get_current_user_id
from app.schemas.integrations import (
    ProviderConfigSaveRequest,
    CreatePaymentLinkRequest,
    PaymentLinkRefundRequest,
    TalabatOrderActionRequest,
)
from app.services.integrations.integration_service import IntegrationService

router = APIRouter(prefix="/integrations", tags=["Payment Gateways & Delivery Integrations"])
service = IntegrationService()


@router.get("/providers")
def get_providers(only_enabled: bool = False):
    return {
        "providers": service.get_providers(only_enabled=only_enabled),
        "is_talabat_configured": service.is_talabat_configured_and_active(),
    }


@router.post("/providers/save")
def save_provider_config(payload: ProviderConfigSaveRequest):
    try:
        return service.save_provider_config(payload.dict())
    except ValueError as ve:
        raise HTTPException(status_code=400, detail=str(ve))
    except Exception as ex:
        raise HTTPException(status_code=500, detail=str(ex))


@router.get("/payment-links")
def get_payment_links(
    provider_code: Optional[str] = None,
    status: Optional[str] = None,
    start_date: Optional[str] = None,
    end_date: Optional[str] = None,
    search_text: Optional[str] = None,
    page_number: int = 1,
    page_size: int = 25,
):
    return service.get_payment_links(
        provider_code, status, start_date, end_date, search_text, page_number, page_size
    )


@router.get("/payment-links/paged")
def get_payment_links_paged(
    provider_code: Optional[str] = None,
    status: Optional[str] = None,
    start_date: Optional[str] = None,
    end_date: Optional[str] = None,
    search_text: Optional[str] = None,
    page_number: int = 1,
    page_size: int = 25,
):
    return service.get_payment_links_paged(
        provider_code=provider_code,
        status=status,
        start_date=start_date,
        end_date=end_date,
        search_text=search_text,
        page_number=page_number,
        page_size=page_size,
    )


@router.get("/payment-links/invoice-quick-info/{inv_id}")
def get_invoice_quick_info(inv_id: int):
    info = service.get_invoice_quick_info(inv_id)
    if not info:
        raise HTTPException(status_code=404, detail=f"⚠️ لم يتم العثور على الفاتورة رقم #{inv_id}.")
    return info


@router.post("/payment-links")
def create_payment_link(payload: CreatePaymentLinkRequest):
    try:
        return service.create_payment_link(payload.dict())
    except ValueError as ve:
        raise HTTPException(status_code=400, detail=str(ve))
    except Exception as ex:
        raise HTTPException(status_code=500, detail=str(ex))


@router.post("/payment-links/{link_id}/status")
def update_link_status(link_id: int, new_status: str = "Paid"):
    try:
        return service.update_payment_link_status(link_id=link_id, new_status=new_status)
    except ValueError as ve:
        raise HTTPException(status_code=400, detail=str(ve))
    except Exception as ex:
        raise HTTPException(status_code=500, detail=str(ex))


@router.post("/payment-links/{link_id}/refresh")
def refresh_link_status(link_id: int):
    try:
        return service.refresh_payment_link_status(link_id=link_id)
    except ValueError as ve:
        raise HTTPException(status_code=400, detail=str(ve))
    except Exception as ex:
        raise HTTPException(status_code=500, detail=str(ex))


@router.post("/payment-links/refund")
def refund_payment_link(
    payload: PaymentLinkRefundRequest,
    current_user_id: int = Depends(get_current_user_id),
):
    try:
        return service.refund_payment_link(
            link_id=payload.LinkID,
            refund_amount=payload.RefundAmount,
            reason=payload.RefundReason or "Customer Request",
            user_id=current_user_id,
        )
    except PermissionError as pe:
        raise HTTPException(status_code=403, detail=str(pe))
    except ValueError as ve:
        raise HTTPException(status_code=400, detail=str(ve))
    except Exception as ex:
        raise HTTPException(status_code=400, detail=str(ex))


# =========================================================================
# Webhooks & Browser Redirects for Tap, MyFatoorah, UPayments
# =========================================================================
@router.get("/webhooks/{provider_code}", response_class=HTMLResponse)
async def payment_gateway_redirect(provider_code: str, request: Request):
    """Handles browser GET redirect after customer completes/cancels payment on KNET/Gateway page."""
    result = service.verify_redirect_callback(provider_code, dict(request.query_params))
    status = str(result.get("status") or "Pending")
    ext_id = html.escape(str(result.get("external_id") or "-"))
    lower = status.lower()

    if lower == "paid":
        badge_bg, badge_fg, border_col = "#DCFCE7", "#166534", "#86EFAC"
        icon, title_ar = "✅", "تم تأكيد السداد بنجاح"
        desc_ar = "تم استلام الدفعة وتحديث حالة الفاتورة تلقائياً. يمكنك إغلاق هذه الصفحة والعودة إلى التطبيق الآن."
    elif lower in ("failed", "expired", "cancelled"):
        badge_bg, badge_fg, border_col = "#FEE2E2", "#991B1B", "#FCA5A5"
        icon, title_ar = "❌", "لم تكتمل عملية السداد"
        desc_ar = f"تمت العودة من بوابة الدفع بالحالة ({html.escape(status)}). يمكنك إغلاق هذه الصفحة والعودة إلى التطبيق."
    else:
        badge_bg, badge_fg, border_col = "#FEF3C7", "#92400E", "#FDE68A"
        icon, title_ar = "⏳", "تم استلام نتيجة الدفع"
        desc_ar = "يرجى إغلاق هذه الصفحة والعودة إلى التطبيق لإتمام المزامنة والتحقق النهائي."

    page_html = f"""<!DOCTYPE html>
<html lang="ar" dir="rtl">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>{title_ar}</title>
  <style>
    body {{ font-family: 'Segoe UI', Tahoma, Arial, sans-serif; background: #F8FAFC; color: #0F172A; margin: 0; padding: 24px; display: flex; min-height: 100vh; align-items: center; justify-content: center; box-sizing: border-box; }}
    .card {{ background: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 16px; max-width: 440px; width: 100%; padding: 28px 24px; text-align: center; box-shadow: 0 10px 25px rgba(15, 23, 42, 0.08); }}
    .icon {{ font-size: 46px; margin-bottom: 12px; }}
    h1 {{ font-size: 20px; margin: 0 0 10px; }}
    p {{ font-size: 14px; color: #475569; line-height: 1.7; margin: 0 0 18px; }}
    .badge {{ display: inline-block; padding: 6px 14px; border-radius: 999px; background: {badge_bg}; color: {badge_fg}; border: 1px solid {border_col}; font-weight: 700; font-size: 13px; margin-bottom: 14px; }}
    .ref {{ font-size: 12px; color: #64748B; background: #F1F5F9; padding: 8px 12px; border-radius: 8px; word-break: break-all; margin-bottom: 18px; }}
    button {{ background: #0F766E; color: #FFFFFF; border: 0; border-radius: 10px; padding: 11px 22px; font-size: 14px; font-weight: 700; cursor: pointer; width: 100%; }}
  </style>
</head>
<body>
  <div class="card">
    <div class="icon">{icon}</div>
    <div class="badge">{html.escape(status)}</div>
    <h1>{title_ar}</h1>
    <p>{desc_ar}</p>
    <div class="ref">مرجع العملية: {ext_id}</div>
    <button onclick="window.close();">إغلاق الصفحة والعودة للتطبيق</button>
  </div>
</body>
</html>"""
    return HTMLResponse(content=page_html, status_code=200)


@router.post("/webhooks/{provider_code}")
async def payment_gateway_webhook(provider_code: str, request: Request):
    body_bytes = await request.body()
    raw_text = body_bytes.decode("utf-8", errors="ignore")
    try:
        data = json.loads(raw_text) if raw_text else {}
    except Exception:
        data = {}

    code = provider_code.upper()
    ext_id = None
    target_status = "Pending"

    if code in ("TAP", "TAP_KNET", "TAP_KENT"):
        ext_id = data.get("id")
        st = str(data.get("status", "")).upper()
        if st == "CAPTURED":
            target_status = "Paid"
        elif st in ("CANCELLED", "TIMEDOUT", "ABANDONED"):
            target_status = "Expired"
        elif st in ("FAILED", "DECLINED"):
            target_status = "Failed"
    elif code in ("MYFATOORAH", "MYFATOORAH_KNET", "MYFATOORAH_KENT"):
        from app.services.integrations.myfatoorah_gateway import MyFatoorahGateway

        lookup_code = "MYFATOORAH_KNET" if code == "MYFATOORAH_KENT" else code
        mf_cfg = next(
            (p for p in service.get_providers(only_enabled=False) if str(p.get("ProviderCode", "")).upper() == lookup_code),
            {},
        )
        webhook_secret = str(mf_cfg.get("WebhookSecret") or "").strip()
        sig_header = request.headers.get("myfatoorah-signature") or request.headers.get("MyFatoorah-Signature")
        if webhook_secret and not MyFatoorahGateway.verify_webhook_signature(webhook_secret, data, sig_header):
            raise HTTPException(status_code=401, detail="Invalid MyFatoorah-Signature")

        ext_id, target_status = MyFatoorahGateway.parse_webhook_event(data)
    elif code == "UPAYMENTS":
        from app.services.integrations.upayments_gateway import UPaymentsGateway

        up_cfg = next(
            (p for p in service.get_providers(only_enabled=False) if str(p.get("ProviderCode", "")).upper() == "UPAYMENTS"),
            {},
        )
        webhook_secret = str(up_cfg.get("WebhookSecret") or "").strip()
        sig_header = request.headers.get("x-signature") or request.headers.get("X-Signature")
        ts_header = request.headers.get("x-timestamp") or request.headers.get("X-Timestamp")
        if webhook_secret and sig_header:
            if not UPaymentsGateway.verify_webhook_signature(
                webhook_secret,
                ts_header,
                request.method,
                str(request.url),
                raw_text,
                sig_header,
            ):
                raise HTTPException(status_code=401, detail="Invalid UPayments X-Signature")

        ext_id, target_status = UPaymentsGateway.parse_webhook_event(data)

    if ext_id:
        service.update_payment_link_status(
            link_id=0, external_charge_id=str(ext_id), new_status=target_status, raw_json=raw_text
        )

    return {"received": True, "provider": code, "status": target_status}


# =========================================================================
# Talabat POS Plugin Endpoints & Order Management
# =========================================================================
@router.get("/talabat/orders")
def get_talabat_orders(
    status: Optional[str] = None,
    start_date: Optional[str] = None,
    end_date: Optional[str] = None,
    search_text: Optional[str] = None,
):
    return {
        "is_talabat_configured": service.is_talabat_configured_and_active(),
        "orders": service.get_talabat_orders(status, start_date, end_date, search_text),
    }


@router.post("/talabat/order/{remote_id}", status_code=202)
async def dispatch_talabat_order(remote_id: str, request: Request):
    """
    Official Talabat POS Plugin Dispatch Order Endpoint:
    POST /integrations/talabat/order/{remoteId} -> returns HTTP 202 Accepted
    """
    raw_bytes = await request.body()
    raw_json = raw_bytes.decode("utf-8", errors="ignore")
    data = json.loads(raw_json) if raw_json else {}

    price_info = data.get("price") or {}
    customer = data.get("customer") or {}
    delivery = data.get("delivery") or {}
    address = delivery.get("address") or {}
    products = data.get("products") or []

    payload = {
        "OrderToken": data.get("token") or f"TOKEN_{ data.get('code', remote_id) }",
        "OrderCode": data.get("code") or remote_id,
        "ShortCode": data.get("shortCode") or "",
        "RemoteVendorId": remote_id,
        "ExpeditionType": data.get("expeditionType", "delivery"),
        "PaymentType": (data.get("payment") or {}).get("type", "ONLINE"),
        "SubTotal": float(price_info.get("subTotal", price_info.get("grandTotal", 0))),
        "DeliveryFee": float(price_info.get("deliveryFee", 0)),
        "DiscountAmount": float(price_info.get("discountTotal", 0)),
        "GrandTotal": float(price_info.get("grandTotal", 0)),
        "CurrencyCode": price_info.get("currency", "KWD"),
        "OrderStatus": "Received",
        "CustomerName": f"{customer.get('firstName', '')} {customer.get('lastName', '')}".strip() or "عميل Talabat",
        "CustomerPhone": customer.get("mobilePhone", ""),
        "DeliveryAddress": f"{address.get('city', '')} {address.get('street', '')} {address.get('building', '')}".strip(),
        "Comments": (data.get("comments") or {}).get("customerComment", ""),
        "ItemsJson": json.dumps(products, ensure_ascii=False),
        "RawPayloadJson": raw_json,
    }
    saved = service.save_or_update_talabat_order(payload, auto_create_invoice=False)
    return {"status": "Accepted", "remoteOrderId": f"TLB_{saved.get('TalabatOrderID', 0)}"}


@router.put("/talabat/remoteId/{remote_id}/remoteOrder/{remote_order_id}/posOrderStatus")
async def update_talabat_order_status_webhook(remote_id: str, remote_order_id: str, request: Request):
    raw_bytes = await request.body()
    data = json.loads(raw_bytes.decode("utf-8", errors="ignore") or "{}")
    new_status = data.get("status", "Cancelled")
    service.save_or_update_talabat_order(
        {
            "OrderToken": remote_order_id,
            "OrderCode": remote_order_id,
            "RemoteVendorId": remote_id,
            "OrderStatus": new_status,
            "RejectionReason": data.get("message", ""),
        },
        auto_create_invoice=False,
    )
    return {"status": "Updated"}


@router.post("/talabat/orders/action")
def perform_talabat_order_action(req: TalabatOrderActionRequest):
    action = req.Action.capitalize()
    target_status = "Accepted" if action == "Accept" else ("Prepared" if action == "Prepared" else "Rejected")
    saved = service.save_or_update_talabat_order(
        {
            "OrderToken": req.OrderToken,
            "OrderCode": req.OrderCode,
            "OrderStatus": target_status,
            "RejectionReason": req.RejectionReason,
            "UserID": req.UserID,
        },
        auto_create_invoice=(target_status == "Accepted"),
    )
    return saved

