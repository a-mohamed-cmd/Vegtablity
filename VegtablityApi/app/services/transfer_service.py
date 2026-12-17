import json
from calendar import monthrange
from datetime import date, datetime
from typing import Any, Dict, List, Optional
from fastapi import HTTPException, status

from app.core.database import get_db_connection
from app.core.db_procedures import StoredProcedures as SP
from app.schemas.transfers import TransferSaveRequest
from app.services.auth_service import AuthService
from app.services.shift_service import ShiftService


class TransferService:
    """خدمة التحويلات المخزنية بنمط MVVM: تتواصل حصراً عبر الإجراءات المخزنة وتتحقق من صلاحيات المستخدم."""

    @staticmethod
    def require_permission(user_id: int, action: str) -> None:
        auth_service = AuthService()
        user = auth_service.get_user_by_id(user_id)
        if not user:
            raise HTTPException(status_code=status.HTTP_401_UNAUTHORIZED, detail="المستخدم غير مصرح له.")

        perm_map = {
            "view": bool(user.get("CanViewWarehouseTransfers", False)),
            "add": bool(user.get("CanAddWarehouseTransfer", False)),
            "edit": bool(user.get("CanEditWarehouseTransfer", False)),
            "delete": bool(user.get("CanDeleteWarehouseTransfer", False)),
            "print": bool(user.get("CanPrintWarehouseTransfer", False)),
        }
        if not perm_map.get(action, False):
            raise HTTPException(
                status_code=status.HTTP_403_FORBIDDEN,
                detail="ليس لديك صلاحية تنفيذ هذا الإجراء في شاشة التحويلات المخزنية.",
            )

    def get_transfers_paged(
        self,
        page_number: int = 1,
        page_size: int = 20,
        from_date: Optional[str] = None,
        to_date: Optional[str] = None,
        warehouse_id: Optional[int] = None,
        status_filter: Optional[int] = None,
        search_text: Optional[str] = None,
    ) -> Dict[str, Any]:
        clean_search = (search_text or "").strip() or None
        if clean_search and clean_search.startswith("#") and clean_search[1:].strip().isdigit():
            clean_search = clean_search[1:].strip()

        # عند عدم البحث برقم التحويل، تُعرض تحويلات الشهر الحالي فقط؛ وعند البحث يُبحث لأي مدة
        effective_from = from_date
        effective_to = to_date
        if not clean_search and not effective_from and not effective_to:
            today = date.today()
            last_day = monthrange(today.year, today.month)[1]
            effective_from = f"{today.year:04d}-{today.month:02d}-01"
            effective_to = f"{today.year:04d}-{today.month:02d}-{last_day:02d}"

        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(
                SP.TRANSFER_GET_PAGED,
                (page_number, page_size, effective_from, effective_to, warehouse_id, status_filter, clean_search),
            )
            cols = [c[0] for c in cursor.description] if cursor.description else []
            rows = []
            total_count = 0
            for raw in cursor.fetchall():
                item = dict(zip(cols, raw))
                total_count = int(item.pop("TotalCount", total_count) or 0)
                if item.get("TransferDate") is not None:
                    item["TransferDate"] = str(item["TransferDate"])
                if item.get("CreatedAt") is not None:
                    item["CreatedAt"] = str(item["CreatedAt"])
                item["TotalQty"] = float(item.get("TotalQty") or 0)
                item["TotalCost"] = float(item.get("TotalCost") or 0)
                item["IsPosted"] = bool(item.get("IsPosted", False))
                rows.append(item)
            return {
                "items": rows,
                "total_count": total_count,
                "page_number": page_number,
                "page_size": page_size,
            }
        finally:
            conn.close()

    def get_transfer_by_id(self, transfer_id: int) -> Optional[Dict[str, Any]]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.TRANSFER_GET_BY_ID, (transfer_id,))
            if not cursor.description:
                return None
            h_cols = [c[0] for c in cursor.description]
            h_row = cursor.fetchone()
            if not h_row:
                return None
            header = dict(zip(h_cols, h_row))
            if header.get("TransferDate") is not None:
                header["TransferDate"] = str(header["TransferDate"])
            if header.get("CreatedAt") is not None:
                header["CreatedAt"] = str(header["CreatedAt"])
            if header.get("PostedAt") is not None:
                header["PostedAt"] = str(header["PostedAt"])
            header["TotalQty"] = float(header.get("TotalQty") or 0)
            header["TotalCost"] = float(header.get("TotalCost") or 0)
            header["IsPosted"] = bool(header.get("IsPosted", False))

            details: List[Dict[str, Any]] = []
            if cursor.nextset() and cursor.description:
                d_cols = [c[0] for c in cursor.description]
                for d_row in cursor.fetchall():
                    det = dict(zip(d_cols, d_row))
                    det["Quantity"] = float(det.get("Quantity") or 0)
                    det["UnitCost"] = float(det.get("UnitCost") or 0)
                    det["TotalCost"] = float(det.get("TotalCost") or 0)
                    det["AvailableQtyInFromWarehouse"] = float(det.get("AvailableQtyInFromWarehouse") or 0)
                    det["WasExploded"] = bool(det.get("WasExploded", False))
                    details.append(det)

            header["Details"] = details
            return header
        finally:
            conn.close()

    def get_product_cost(self, product_id: int, warehouse_id: int) -> Dict[str, Any]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.TRANSFER_GET_PRODUCT_COST, (product_id, warehouse_id))
            row = cursor.fetchone()
            if not row or not cursor.description:
                return {"ResolvedCost": 0.0, "StockQuantity": 0.0, "PriceSource": "ZeroFallback"}
            cols = [c[0] for c in cursor.description]
            data = dict(zip(cols, row))
            for k in ("ResolvedCost", "AvgCostPrice", "LastPurchasePrice", "RecipeCost", "CatalogPurchasePrice", "SupplierQuotePrice", "StockQuantity"):
                if k in data and data[k] is not None:
                    data[k] = float(data[k])
            return data
        finally:
            conn.close()

    def save_transfer(
        self,
        payload: TransferSaveRequest,
        user_id: int,
        device_name: Optional[str] = None,
    ) -> int:
        if payload.FromWarehouseID == payload.ToWarehouseID:
            raise ValueError("لا يمكن التحويل من وإلى نفس المستودع.")
        if not payload.Details:
            raise ValueError("يجب إضافة صنف واحد على الأقل لسند التحويل.")

        resolved_shift_id = (
            int(payload.ShiftID)
            if payload.ShiftID is not None and int(payload.ShiftID) > 0
            else None
        )
        if resolved_shift_id is None:
            try:
                active_shift = ShiftService().get_active_shift(user_id)
                if active_shift and active_shift.get("Status") == "Open":
                    resolved_shift_id = active_shift.get("ShiftID")
            except Exception:
                pass

        resolved_device_name = (
            (getattr(payload, "DeviceName", None) or device_name or "").strip() or None
        )

        details_json = json.dumps(
            [
                {
                    "ProductID": int(d.ProductID),
                    "Quantity": float(d.Quantity),
                    "UnitCost": float(d.UnitCost or 0.0),
                }
                for d in payload.Details
            ]
        )

        transfer_date = payload.TransferDate or datetime.now()
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(
                SP.TRANSFER_SAVE_JSON,
                (
                    int(payload.TransferID or 0),
                    transfer_date,
                    int(payload.FromWarehouseID),
                    int(payload.ToWarehouseID),
                    int(user_id),
                    resolved_shift_id,
                    payload.Notes,
                    1 if payload.IsPosted else 0,
                    resolved_device_name,
                    payload.ClientRequestId,
                    details_json,
                ),
            )
            row = cursor.fetchone()
            conn.commit()
            return int(row[0]) if row else int(payload.TransferID or 0)
        except Exception:
            conn.rollback()
            raise
        finally:
            conn.close()

    def post_transfer(self, transfer_id: int, user_id: int) -> None:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.TRANSFER_POST, (transfer_id, user_id))
            conn.commit()
        except Exception:
            conn.rollback()
            raise
        finally:
            conn.close()

    def unpost_transfer(self, transfer_id: int, user_id: int) -> None:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.TRANSFER_UNPOST, (transfer_id, user_id))
            conn.commit()
        except Exception:
            conn.rollback()
            raise
        finally:
            conn.close()

    def check_unpost_impact(self, transfer_id: int) -> Dict[str, Any]:
        safe_default: Dict[str, Any] = {
            "HasImpact": False,
            "DownstreamSalesCount": 0,
            "DownstreamOtherCount": 0,
            "NegativeStockItemsCount": 0,
            "AffectedProductNames": "",
        }
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            try:
                cursor.execute(SP.TRANSFER_CHECK_UNPOST_IMPACT, (transfer_id,))
                while cursor.description is None:
                    if not cursor.nextset():
                        break
                if cursor.description is not None:
                    cols = [c[0] for c in cursor.description]
                    row = cursor.fetchone()
                    if row:
                        data = dict(zip(cols, row))
                        return {
                            "HasImpact": bool(data.get("HasImpact", False)),
                            "DownstreamSalesCount": int(data.get("DownstreamSalesCount") or 0),
                            "DownstreamOtherCount": int(data.get("DownstreamOtherCount") or 0),
                            "NegativeStockItemsCount": int(data.get("NegativeStockItemsCount") or 0),
                            "AffectedProductNames": str(data.get("AffectedProductNames") or ""),
                        }
            except Exception:
                # Fallback آمن للنسخ القديمة قبل إضافة sp_Transfer_CheckUnpostImpact
                pass
            return safe_default
        finally:
            conn.close()

    def delete_transfer(self, transfer_id: int) -> None:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.TRANSFER_DELETE, (transfer_id,))
            conn.commit()
        except Exception:
            conn.rollback()
            raise
        finally:
            conn.close()
