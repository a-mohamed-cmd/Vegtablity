from app.core.database import get_db_connection
from typing import List, Dict, Any
from app.core.db_procedures import StoredProcedures as SP

class PartnerService:
    def get_partners(self, partner_type: str, search_text: str = ""):
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            if search_text:
                cursor.execute(SP.PARTNER_SEARCH, (partner_type, search_text))
            else:
                cursor.execute(SP.PARTNER_GET_ALL, (partner_type,))
            
            columns = [column[0] for column in cursor.description]
            partners = []
            for row in cursor.fetchall():
                partners.append(dict(zip(columns, row)))
            
            # Ensure float conversion for balance if needed
            for p in partners:
                if 'CurrentBalance' in p and p['CurrentBalance'] is not None:
                    p['CurrentBalance'] = float(p['CurrentBalance'])
                else:
                    p['CurrentBalance'] = 0.0

            return partners
        finally:
            conn.close()

    def get_active_purchase_partners(self) -> List[dict]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.PURCHASE_ACTIVE_PARTNERS)
            columns = [column[0] for column in cursor.description]
            partners = []
            for row in cursor.fetchall():
                partners.append(dict(zip(columns, row)))
            for p in partners:
                p['PartnerType'] = 'Supplier'
                if 'CurrentBalance' in p and p['CurrentBalance'] is not None:
                    p['CurrentBalance'] = float(p['CurrentBalance'])
                else:
                    p['CurrentBalance'] = 0.0
            return partners
        finally:
            conn.close()

    def get_active_sales_partners(self) -> List[dict]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.SALES_ACTIVE_PARTNERS)
            columns = [column[0] for column in cursor.description]
            partners = []
            for row in cursor.fetchall():
                partners.append(dict(zip(columns, row)))
            for p in partners:
                p['PartnerType'] = 'Customer'
                if 'CurrentBalance' in p and p['CurrentBalance'] is not None:
                    p['CurrentBalance'] = float(p['CurrentBalance'])
                else:
                    p['CurrentBalance'] = 0.0
            return partners
        finally:
            conn.close()

    def create_partner(self, partner_name: str, partner_type: str = "Supplier",
                       phone: str = None, address: str = None, account_id: int = None) -> Dict[str, Any]:
        clean_name = (partner_name or "").strip()
        if not clean_name:
            raise ValueError("اسم المورد / الشريك مطلوب.")
        clean_type = (partner_type or "Supplier").strip()
        if clean_type not in ("Supplier", "Customer", "Employee", "Delegate", "Other"):
            raise ValueError("نوع الشريك غير صالح.")
        clean_phone = (phone or "").strip() or None
        clean_address = (address or "").strip() or None

        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute("SET NOCOUNT ON;")
            cursor.execute(
                SP.PARTNER_SAVE,
                (0, clean_name, clean_type, clean_phone, clean_address, account_id),
            )
            save_row = None
            save_cols = []
            while True:
                if cursor.description is not None:
                    save_cols = [c[0] for c in cursor.description]
                    save_row = cursor.fetchone()
                    if save_row is not None:
                        break
                if not cursor.nextset():
                    break

            if not save_row or save_row[0] is None:
                raise RuntimeError("لم يتم إرجاع رقم المورد بعد الحفظ.")

            save_info = dict(zip(save_cols, save_row))
            new_partner_id = int(save_info.get("PartnerID") or save_row[0])
            conn.commit()

            cursor.execute(SP.PARTNER_GET_BY_ID, (new_partner_id,))
            cols = [c[0] for c in cursor.description]
            by_id_row = cursor.fetchone()
            if by_id_row:
                item = dict(zip(cols, by_id_row))
                item["CurrentBalance"] = float(item.get("CurrentBalance") or 0.0)
                if item.get("AccountID") is None and save_info.get("AccountID") is not None:
                    item["AccountID"] = save_info.get("AccountID")
                if item.get("AccountCode") is None and save_info.get("AccountCode") is not None:
                    item["AccountCode"] = save_info.get("AccountCode")
                item.setdefault("AccountCode", None)
                return item

            return {
                "PartnerID": new_partner_id,
                "PartnerName": clean_name,
                "PartnerType": clean_type,
                "Phone": clean_phone,
                "Address": clean_address,
                "CurrentBalance": 0.0,
                "AccountID": account_id,
                "AccountCode": None,
            }
        except Exception:
            conn.rollback()
            raise
        finally:
            conn.close()
