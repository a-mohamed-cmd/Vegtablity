from typing import Optional
from app.core.database import get_db_connection
from app.core.db_procedures import StoredProcedures as SP

class AuthService:
    def _enrich_invoice_delete_permissions(self, cursor, user_data: dict) -> dict:
        if not user_data:
            return user_data

        has_all = (
            "CanDeleteSalesInvoice" in user_data
            and "CanDeletePurchaseInvoice" in user_data
            and "CanViewWarehouseTransfers" in user_data
        )
        if has_all:
            return user_data

        can_sales = bool(user_data.get("CanDeleteSalesInvoice", False))
        can_purchase = bool(user_data.get("CanDeletePurchaseInvoice", False))
        can_wt_view = bool(user_data.get("CanViewWarehouseTransfers", False))
        can_wt_add = bool(user_data.get("CanAddWarehouseTransfer", False))
        can_wt_edit = bool(user_data.get("CanEditWarehouseTransfer", False))
        can_wt_del = bool(user_data.get("CanDeleteWarehouseTransfer", False))
        can_wt_print = bool(user_data.get("CanPrintWarehouseTransfer", False))

        role_id = int(user_data.get("RoleID") or 0)
        if role_id > 0:
            try:
                cursor.execute(SP.PERMISSION_GET_BY_ROLE, (role_id,))
                p_cols = [c[0] for c in cursor.description] if cursor.description else []
                for p_row in cursor.fetchall():
                    perm = dict(zip(p_cols, p_row))
                    form = str(perm.get("FormName") or "").strip().lower()
                    if bool(perm.get("CanDelete", False)):
                        if form in ("sales", "invoicedashboard"):
                            can_sales = True
                        if form in ("purchases", "invoicedashboard"):
                            can_purchase = True
                    if form == "warehousetransfers":
                        can_wt_view = bool(perm.get("CanView", False))
                        can_wt_add = bool(perm.get("CanAdd", False))
                        can_wt_edit = bool(perm.get("CanEdit", False))
                        can_wt_del = bool(perm.get("CanDelete", False))
                        can_wt_print = bool(perm.get("CanPrint", False))
            except Exception:
                pass
        user_data["CanDeleteSalesInvoice"] = can_sales
        user_data["CanDeletePurchaseInvoice"] = can_purchase
        user_data["CanViewWarehouseTransfers"] = can_wt_view
        user_data["CanAddWarehouseTransfer"] = can_wt_add
        user_data["CanEditWarehouseTransfer"] = can_wt_edit
        user_data["CanDeleteWarehouseTransfer"] = can_wt_del
        user_data["CanPrintWarehouseTransfer"] = can_wt_print
        return user_data

    def authenticate_user(self, username: str, password: str, database: Optional[str] = None):
        # The password is validated via [Security].[sp_User_Login]
        conn = get_db_connection(database)
        cursor = conn.cursor()
        
        try:
            cursor.execute(SP.USER_LOGIN, (username, password))
            row = cursor.fetchone()
            
            if row:
                columns = [column[0] for column in cursor.description]
                user_data = dict(zip(columns, row))
                return self._enrich_invoice_delete_permissions(cursor, user_data)
            return None
        finally:
            conn.close()

    def get_user_by_id(self, user_id: int, database: Optional[str] = None):
        conn = get_db_connection(database)
        cursor = conn.cursor()

        try:
            cursor.execute(SP.USER_GET_ALL)
            columns = [column[0] for column in cursor.description]
            for row in cursor.fetchall():
                item = dict(zip(columns, row))
                if item.get("UserID") == user_id:
                    return self._enrich_invoice_delete_permissions(cursor, item)
            return None
        finally:
            conn.close()
