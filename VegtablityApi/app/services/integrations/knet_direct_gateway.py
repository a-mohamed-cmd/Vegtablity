"""Dedicated isolated gateway client for Direct KNET Redirect (TAP_KNET & MYFATOORAH_KNET)."""

from __future__ import annotations

import json
import urllib.error
import urllib.parse
import urllib.request
from typing import Any, Dict, Optional

from app.services.integrations.myfatoorah_gateway import MyFatoorahGateway


class KnetDirectGateway:
    """Handles Direct KNET Web Redirection without intermediate gateway chooser pages."""

    @staticmethod
    def _clean_phone(phone: str) -> str:
        digits = "".join(ch for ch in str(phone or "") if ch.isdigit())
        if digits.startswith("00965"):
            digits = digits[5:]
        if digits.startswith("965") and len(digits) > 8:
            digits = digits[3:]
        return digits or "50000000"

    def resolve_myfatoorah_knet_method_id(self, provider_cfg: Dict[str, Any], amount: float = 1.0) -> int:
        mf = MyFatoorahGateway()
        secret = str(provider_cfg.get("SecretKeyEncrypted") or "").strip()
        if not secret:
            raise ValueError("المفتاح السري (API Token) لبوابة MyFatoorah KNET غير مسجل.")
        url = f"{mf.resolve_base_url(provider_cfg)}/v2/InitiatePayment"
        body = {"InvoiceAmount": round(float(amount or 1.0), 3), "CurrencyIso": "KWD"}
        req = urllib.request.Request(
            url,
            data=json.dumps(body).encode("utf-8"),
            headers={
                "Authorization": f"Bearer {secret}",
                "Content-Type": "application/json",
                "Accept": "application/json",
            },
            method="POST",
        )
        try:
            with urllib.request.urlopen(req, timeout=15) as resp:
                data = json.loads(resp.read().decode("utf-8", errors="ignore") or "{}")
                methods = ((data.get("Data") or {}).get("PaymentMethods")) or []
                for m in methods:
                    if not isinstance(m, dict):
                        continue
                    code = str(m.get("PaymentMethodCode") or "").strip().lower()
                    en_name = str(m.get("PaymentMethodEn") or "").strip().lower()
                    if code in ("kn", "knet") or "knet" in en_name:
                        mid = int(m.get("PaymentMethodId") or 0)
                        if mid > 0:
                            return mid
        except urllib.error.HTTPError as http_err:
            err_body = http_err.read().decode("utf-8", errors="ignore")
            detail = mf.extract_error_details(err_body)
            raise ValueError(f"❌ خطأ من MyFatoorah KNET ({http_err.code}): {detail or err_body}") from http_err
        return 1

    def create_direct_knet_payment(
        self,
        provider_cfg: Dict[str, Any],
        inv_id: int,
        amount: float,
        customer_name: str,
        phone_digits: str,
        description: str,
        callback_url: str,
        customer_email: Optional[str] = None,
    ) -> Dict[str, Any]:
        code = str(provider_cfg.get("ProviderCode") or "").upper()
        secret = str(provider_cfg.get("SecretKeyEncrypted") or "").strip()
        base_url = str(provider_cfg.get("BaseUrl") or "").strip().rstrip("/")
        clean_phone = self._clean_phone(phone_digits)
        cust_name = (customer_name or "عميل نقدي").strip()
        email_val = (customer_email or "").strip() or "customer@vegtablity.local"

        if not secret:
            raise ValueError(f"المفتاح السري لبوابة {provider_cfg.get('ProviderNameAr', code)} غير مسجل في الإعدادات.")

        if code == "TAP_KNET":
            url = f"{base_url or 'https://api.tap.company/v2'}/charges"
            body = {
                "amount": round(float(amount), 3),
                "currency": "KWD",
                "customer_initiated": True,
                "threeDSecure": True,
                "save_card": False,
                "description": description or f"سداد KNET مباشر - فاتورة رقم #{inv_id}",
                "statement_descriptor": "KNET Payment",
                "metadata": {"invoice_id": str(inv_id)},
                "reference": {"transaction": f"txn_knet_{inv_id}", "order": f"ORD_{inv_id}"},
                "customer": {
                    "first_name": cust_name,
                    "email": email_val,
                    "phone": {"country_code": "965", "number": clean_phone},
                },
                "source": {"id": "src_kw.knet"},
                "post": {"url": callback_url},
                "redirect": {"url": callback_url},
            }
            req = urllib.request.Request(
                url,
                data=json.dumps(body).encode("utf-8"),
                headers={
                    "Authorization": f"Bearer {secret}",
                    "Content-Type": "application/json",
                    "Accept": "application/json",
                },
                method="POST",
            )
            with urllib.request.urlopen(req, timeout=20) as resp:
                raw_text = resp.read().decode("utf-8", errors="ignore")
                data = json.loads(raw_text) if raw_text else {}
                tx_obj = data.get("transaction") or {}
                pay_url = tx_obj.get("url") or data.get("url")
                ext_id = data.get("id")
                if not pay_url:
                    raise ValueError("❌ لم تُرجع Tap Payments رابط صفحة KNET المباشرة (transaction.url).")
                return {
                    "ExternalChargeID": ext_id,
                    "ExternalInvoiceID": ext_id,
                    "PaymentUrl": pay_url,
                    "RawJson": raw_text,
                }

        elif code == "MYFATOORAH_KNET":
            method_id = self.resolve_myfatoorah_knet_method_id(provider_cfg, amount)
            return MyFatoorahGateway().create_payment_link(
                provider_cfg=provider_cfg,
                inv_id=inv_id,
                amount=amount,
                currency="KWD",
                customer_name=cust_name,
                phone_digits=clean_phone,
                description=description or f"Direct KNET Invoice #{inv_id}",
                callback_url=callback_url,
                payment_method_id=method_id,
            )

        raise ValueError(f"مزود الدفع المباشر KNET غير مدعوم: {code}")

    def check_direct_knet_status(self, provider_cfg: Dict[str, Any], external_id: str) -> str:
        code = str(provider_cfg.get("ProviderCode") or "").upper()
        secret = str(provider_cfg.get("SecretKeyEncrypted") or "").strip()
        base_url = str(provider_cfg.get("BaseUrl") or "").strip().rstrip("/")
        if not secret or not external_id:
            return "Pending"

        if code == "TAP_KNET":
            url = f"{base_url or 'https://api.tap.company/v2'}/charges/{urllib.parse.quote(external_id)}"
            req = urllib.request.Request(
                url,
                headers={"Authorization": f"Bearer {secret}", "Accept": "application/json"},
                method="GET",
            )
            with urllib.request.urlopen(req, timeout=20) as resp:
                data = json.loads(resp.read().decode("utf-8", errors="ignore") or "{}")
                st = str(data.get("status") or "").upper()
                if st == "CAPTURED":
                    return "Paid"
                if st == "REFUNDED":
                    return "Refunded"
                if st == "PARTIALLY_REFUNDED":
                    return "PartiallyRefunded"
                if st in ("CANCELLED", "ABANDONED", "TIMEDOUT", "VOID"):
                    return "Expired"
                if st in ("FAILED", "DECLINED", "RESTRICTED"):
                    return "Failed"
                return "Pending"

        elif code == "MYFATOORAH_KNET":
            status, _ = MyFatoorahGateway().get_payment_status(provider_cfg, external_id)
            return status

        return "Pending"

    def make_direct_knet_refund(
        self,
        provider_cfg: Dict[str, Any],
        link: Dict[str, Any],
        refund_amount: float,
        reason: str,
    ) -> str:
        code = str(provider_cfg.get("ProviderCode") or "").upper()
        if code == "MYFATOORAH_KNET":
            return MyFatoorahGateway().make_refund(provider_cfg, link, refund_amount, reason)

        secret = str(provider_cfg.get("SecretKeyEncrypted") or "").strip()
        base_url = str(provider_cfg.get("BaseUrl") or "").strip().rstrip("/")
        ext_id = str(link.get("ExternalChargeID") or link.get("ExternalInvoiceID") or "").strip()
        url = f"{base_url or 'https://api.tap.company/v2'}/refunds"
        payload = {
            "charge_id": ext_id,
            "amount": round(float(refund_amount), 3),
            "currency": "KWD",
            "description": (reason or f"استرداد KNET فاتورة #{link.get('InvID')}").strip(),
            "reason": "requested_by_customer",
            "reference": {"merchant": f"REF_LNK_{link.get('LinkID')}_INV_{link.get('InvID')}"},
        }
        req = urllib.request.Request(
            url,
            data=json.dumps(payload).encode("utf-8"),
            headers={"Authorization": f"Bearer {secret}", "Content-Type": "application/json", "Accept": "application/json"},
            method="POST",
        )
        with urllib.request.urlopen(req, timeout=20) as resp:
            raw_resp = resp.read().decode("utf-8", errors="ignore")
            data = json.loads(raw_resp or "{}")
            return str(data.get("id") or f"TAP_REF_{link.get('LinkID')}")
