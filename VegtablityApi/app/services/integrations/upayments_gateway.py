"""Dedicated isolated gateway client for UPayments API v1 (Vegtablity ERP & POS)."""

from __future__ import annotations

import hashlib
import hmac
import json
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime
from typing import Any, Dict, List, Optional, Tuple


class UPaymentsGateway:
    """Isolated UPayments API v1 client aligned with Tap Payments & MyFatoorah architecture."""

    SANDBOX_BASE_URL = "https://sandboxapi.upayments.com/api/v1"
    LIVE_BASE_URL = "https://uapi.upayments.com/api/v1"

    @classmethod
    def resolve_base_url(cls, provider_cfg: Dict[str, Any]) -> str:
        configured = str(provider_cfg.get("BaseUrl") or "").strip().rstrip("/")
        if configured:
            return configured
        env_mode = str(provider_cfg.get("EnvironmentMode") or "Sandbox").strip().lower()
        return cls.LIVE_BASE_URL if env_mode == "live" else cls.SANDBOX_BASE_URL

    @staticmethod
    def _headers(secret: str) -> Dict[str, str]:
        return {
            "Authorization": f"Bearer {secret.strip()}",
            "Content-Type": "application/json",
            "Accept": "application/json",
        }

    @staticmethod
    def extract_error_details(raw_text: str) -> str:
        if not raw_text:
            return ""
        try:
            data = json.loads(raw_text)
        except Exception:
            return raw_text.strip()

        if not isinstance(data, dict):
            return raw_text.strip()

        parts: List[str] = []
        for key in ("message", "Message", "error", "detail"):
            val = data.get(key)
            if isinstance(val, str) and val.strip():
                parts.append(val.strip())

        errors = data.get("errors") or data.get("error_description")
        if isinstance(errors, dict):
            for k, v in errors.items():
                if isinstance(v, list):
                    parts.extend(f"{k}: {item}" for item in v if item)
                elif v:
                    parts.append(f"{k}: {v}")
        elif isinstance(errors, list):
            for item in errors:
                if isinstance(item, dict):
                    parts.append(str(item.get("message") or item.get("description") or item))
                elif item:
                    parts.append(str(item))

        return " | ".join(parts) if parts else raw_text.strip()

    @staticmethod
    def extract_session_id_from_link(payment_url: str) -> str:
        if not payment_url:
            return ""
        try:
            parsed = urllib.parse.urlparse(payment_url)
            qs = urllib.parse.parse_qs(parsed.query)
            vals = qs.get("session_id") or qs.get("sessionId")
            if vals:
                return str(vals[0]).strip()
        except Exception:
            pass
        return ""

    @staticmethod
    def build_status_url(base_url: str, external_id: str) -> str:
        raw_id = (external_id or "").strip()
        lower = raw_id.lower()
        if lower.startswith("session_id:"):
            sid = raw_id.split(":", 1)[1].strip()
            return f"{base_url}/get-payment-status?session_id={urllib.parse.quote(sid)}"
        if lower.startswith("invoice_id:"):
            iid = raw_id.split(":", 1)[1].strip()
            return f"{base_url}/get-payment-status?invoice_id={urllib.parse.quote(iid)}"
        return f"{base_url}/get-payment-status/{urllib.parse.quote(raw_id)}"

    @staticmethod
    def map_status(raw_result: str, is_terminal: Optional[bool] = None) -> str:
        res = (raw_result or "").strip().upper()
        if res in ("CAPTURED", "PAID", "SUCCESS", "APPROVED"):
            return "Paid"
        if res == "REFUNDED":
            return "Refunded"
        if res in ("PARTIALLY_REFUNDED", "PARTIALLYREFUNDED"):
            return "PartiallyRefunded"
        if res in ("CANCELED", "CANCELLED", "EXPIRED"):
            return "Expired"
        if res in ("NOT CAPTURED", "FAILED", "DECLINED", "ERROR"):
            return "Expired" if is_terminal else "Failed"
        return "Pending"

    def create_payment_link(
        self,
        provider_cfg: Dict[str, Any],
        inv_id: int,
        amount: float,
        currency: str,
        customer_name: str,
        phone_digits: str,
        description: str,
        callback_url: str,
        customer_email: Optional[str] = None,
    ) -> Dict[str, Any]:
        secret = str(provider_cfg.get("SecretKeyEncrypted") or "").strip()
        if not secret:
            raise ValueError("المفتاح السري (Bearer API Token) لبوابة UPayments غير مسجل في الإعدادات.")

        base_url = self.resolve_base_url(provider_cfg)
        url = f"{base_url}/charge"
        order_ref = f"ORD_{inv_id}_{int(datetime.utcnow().timestamp())}"
        amount_val = round(float(amount), 3)
        desc_text = (description or f"Invoice #{inv_id}").strip()[:200]
        email_val = (customer_email or "").strip() or "customer@vegtablity.local"
        auto_sms = bool(provider_cfg.get("AutoSendSms"))
        notification_type = "sms" if auto_sms and phone_digits else "link"

        body: Dict[str, Any] = {
            "products": [
                {
                    "name": f"Invoice #{inv_id}",
                    "description": desc_text,
                    "price": amount_val,
                    "quantity": 1,
                }
            ],
            "order": {
                "id": order_ref,
                "reference": f"INV_{inv_id}",
                "description": desc_text,
                "currency": currency or "KWD",
                "amount": amount_val,
            },
            "language": "ar",
            "paymentGateway": {"src": "create-invoice"},
            "notificationType": notification_type,
            "reference": {"id": f"INV_{inv_id}"},
            "customer": {
                "uniqueId": f"CUST_{inv_id}",
                "name": (customer_name or "عميل نقدي").strip(),
                "email": email_val,
                "mobile": f"+965{phone_digits}",
            },
            "returnUrl": callback_url,
            "cancelUrl": callback_url,
            "notificationUrl": callback_url,
        }

        req = urllib.request.Request(
            url,
            data=json.dumps(body).encode("utf-8"),
            headers=self._headers(secret),
            method="POST",
        )
        try:
            with urllib.request.urlopen(req, timeout=20) as resp:
                raw_text = resp.read().decode("utf-8", errors="ignore")
                data = json.loads(raw_text) if raw_text else {}
        except urllib.error.HTTPError as http_err:
            err_body = http_err.read().decode("utf-8", errors="ignore")
            detail = self.extract_error_details(err_body)
            raise ValueError(f"❌ خطأ من بوابة UPayments ({http_err.code}): {detail or err_body}") from http_err

        if data.get("status") is False:
            raise ValueError(f"❌ رفضت بوابة UPayments الطلب: {self.extract_error_details(raw_text)}")

        d_obj = data.get("data") if isinstance(data.get("data"), dict) else data
        pay_url = str(d_obj.get("link") or "").strip()
        track_id = str(d_obj.get("trackId") or d_obj.get("track_id") or "").strip()
        invoice_id = str(d_obj.get("invoice_id") or d_obj.get("invoiceId") or "").strip()
        session_id = str(d_obj.get("session_id") or d_obj.get("sessionId") or "").strip() or self.extract_session_id_from_link(pay_url)

        if track_id:
            ext_charge_id = track_id
        elif invoice_id:
            ext_charge_id = f"invoice_id:{invoice_id}"
        elif session_id:
            ext_charge_id = f"session_id:{session_id}"
        else:
            ext_charge_id = order_ref

        ext_invoice_id = str(d_obj.get("order_id") or d_obj.get("orderId") or order_ref).strip()
        if not pay_url:
            raise ValueError(f"❌ لم تُعد بوابة UPayments رابط دفع صالحاً: {self.extract_error_details(raw_text)}")

        return {
            "ExternalChargeID": ext_charge_id,
            "ExternalInvoiceID": ext_invoice_id,
            "PaymentUrl": pay_url,
            "RawJson": raw_text,
        }

    def get_payment_status(self, provider_cfg: Dict[str, Any], external_id: str) -> Tuple[str, Dict[str, Any]]:
        secret = str(provider_cfg.get("SecretKeyEncrypted") or "").strip()
        if not secret or not external_id:
            return "Pending", {}

        base_url = self.resolve_base_url(provider_cfg)
        url = self.build_status_url(base_url, external_id)
        req = urllib.request.Request(
            url,
            headers={"Authorization": f"Bearer {secret}", "Accept": "application/json"},
            method="GET",
        )
        try:
            with urllib.request.urlopen(req, timeout=20) as resp:
                raw_text = resp.read().decode("utf-8", errors="ignore")
                data = json.loads(raw_text or "{}")
                d_obj = data.get("data") if isinstance(data.get("data"), dict) else data
                tx_obj = d_obj.get("transaction") if isinstance(d_obj.get("transaction"), dict) else d_obj
                res_val = str(
                    tx_obj.get("result")
                    or d_obj.get("result")
                    or data.get("result")
                    or ""
                )
                is_terminal = tx_obj.get("isTerminalStatus")
                if is_terminal is None:
                    is_terminal = d_obj.get("isTerminalStatus")
                return self.map_status(res_val, bool(is_terminal) if is_terminal is not None else None), tx_obj
        except Exception:
            return "Pending", {}

    def _resolve_refund_order_id(self, provider_cfg: Dict[str, Any], link: Dict[str, Any]) -> str:
        ext_charge = str(link.get("ExternalChargeID") or "").strip()
        ext_invoice = str(link.get("ExternalInvoiceID") or "").strip()

        if ext_charge:
            _, tx_data = self.get_payment_status(provider_cfg, ext_charge)
            if isinstance(tx_data, dict):
                resolved_order_id = str(tx_data.get("order_id") or tx_data.get("orderId") or "").strip()
                if resolved_order_id:
                    return resolved_order_id

        raw_json = str(link.get("RawResponseJson") or "").strip()
        if raw_json:
            try:
                raw_dict = json.loads(raw_json)
                d_obj = raw_dict.get("data") if isinstance(raw_dict.get("data"), dict) else raw_dict
                candidate = str(d_obj.get("order_id") or d_obj.get("orderId") or "").strip()
                if candidate:
                    return candidate
            except Exception:
                pass

        return ext_invoice or ext_charge

    def make_refund(
        self,
        provider_cfg: Dict[str, Any],
        link: Dict[str, Any],
        refund_amount: float,
        reason: str,
    ) -> str:
        secret = str(provider_cfg.get("SecretKeyEncrypted") or "").strip()
        base_url = self.resolve_base_url(provider_cfg)
        url = f"{base_url}/create-refund"
        order_id = self._resolve_refund_order_id(provider_cfg, link)
        callback_url = str(
            provider_cfg.get("CallbackUrl")
            or "http://185.216.203.50:8000/integrations/webhooks/upayments"
        ).strip()

        phone_raw = str(link.get("CustomerPhone") or "50000000")
        digits = "".join(ch for ch in phone_raw if ch.isdigit())
        if digits.startswith("00965"):
            digits = digits[5:]
        if digits.startswith("965") and len(digits) > 8:
            digits = digits[3:]
        digits = digits or "50000000"

        payload: Dict[str, Any] = {
            "orderId": order_id,
            "totalPrice": round(float(refund_amount), 3),
            "customerFirstName": (link.get("CustomerName") or "Customer").strip(),
            "customerEmail": (link.get("CustomerEmail") or "refund@vegtablity.local").strip(),
            "customerMobileNumber": f"+965{digits}",
            "reference": f"REF_{link.get('LinkID')}",
            "notifyUrl": callback_url,
            "refundReason": (reason or f"Refund link #{link.get('LinkID')}").strip()[:200],
        }
        req = urllib.request.Request(
            url,
            data=json.dumps(payload).encode("utf-8"),
            headers=self._headers(secret),
            method="POST",
        )
        with urllib.request.urlopen(req, timeout=20) as resp:
            raw_resp = resp.read().decode("utf-8", errors="ignore")
            data = json.loads(raw_resp or "{}")
            if data.get("status") is False:
                raise ValueError(self.extract_error_details(raw_resp) or "Refused by UPayments create-refund")
            d_obj = data.get("data") if isinstance(data.get("data"), dict) else data
            return str(
                d_obj.get("refund_order_id")
                or d_obj.get("refundOrderId")
                or d_obj.get("refund_arn")
                or d_obj.get("refundArn")
                or f"UP_REF_{link.get('LinkID')}"
            )

    @staticmethod
    def verify_webhook_signature(
        webhook_secret: str,
        timestamp: Optional[str],
        http_method: str,
        full_url: str,
        raw_body: str,
        signature_header: Optional[str],
    ) -> bool:
        secret = (webhook_secret or "").strip()
        if not secret:
            return True
        if not signature_header or not timestamp:
            return False

        signed_payload = f"{timestamp.strip()}{http_method.upper()}{full_url}{raw_body}"
        expected = hmac.new(
            secret.encode("utf-8"),
            signed_payload.encode("utf-8"),
            hashlib.sha256,
        ).hexdigest()
        return hmac.compare_digest(expected.lower(), signature_header.strip().lower())

    @classmethod
    def parse_webhook_event(cls, data: Dict[str, Any]) -> Tuple[Optional[str], str]:
        d_obj = data.get("data") if isinstance(data.get("data"), dict) else data
        tx_obj = d_obj.get("transaction") if isinstance(d_obj.get("transaction"), dict) else d_obj

        ext_id = (
            tx_obj.get("track_id")
            or tx_obj.get("trackId")
            or d_obj.get("track_id")
            or d_obj.get("trackId")
            or tx_obj.get("requested_order_id")
            or d_obj.get("requested_order_id")
            or tx_obj.get("order_id")
            or tx_obj.get("orderId")
            or d_obj.get("order_id")
            or d_obj.get("orderId")
        )
        if not ext_id:
            inv_id = tx_obj.get("invoice_id") or d_obj.get("invoice_id")
            sess_id = tx_obj.get("session_id") or d_obj.get("session_id")
            if inv_id:
                ext_id = f"invoice_id:{inv_id}"
            elif sess_id:
                ext_id = f"session_id:{sess_id}"

        raw_result = str(
            tx_obj.get("result")
            or d_obj.get("result")
            or data.get("result")
            or tx_obj.get("status")
            or ""
        )
        is_terminal = tx_obj.get("isTerminalStatus")
        if is_terminal is None:
            is_terminal = d_obj.get("isTerminalStatus")
        target_status = cls.map_status(raw_result, bool(is_terminal) if is_terminal is not None else None)
        return (str(ext_id).strip() if ext_id else None), target_status
