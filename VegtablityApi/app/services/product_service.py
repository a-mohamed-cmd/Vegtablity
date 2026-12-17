from typing import List, Dict, Any, Optional
from app.core.database import get_db_connection
from app.core.db_procedures import StoredProcedures as SP

class ProductService:
    @staticmethod
    def _normalize_product_row(row_dict: Dict[str, Any], default_stock: Optional[float] = None) -> Dict[str, Any]:
        row_dict['PurchasePrice'] = float(row_dict.get('PurchasePrice') or 0.0)
        row_dict['SalePrice'] = float(row_dict.get('SalePrice') or 0.0)
        if default_stock is not None:
            row_dict['StockQuantity'] = default_stock
        else:
            row_dict['StockQuantity'] = float(row_dict.get('StockQuantity') or 0.0)
        raw_type = row_dict.get('ProductType')
        row_dict['ProductType'] = int(raw_type) if raw_type is not None else 1
        return row_dict

    def get_products(self, search_text: str = ""):
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            if search_text:
                cursor.execute(SP.PRODUCT_SEARCH, (search_text,))
            else:
                cursor.execute(SP.PRODUCT_GET_ALL)
            
            columns = [column[0] for column in cursor.description]
            products = []
            for row in cursor.fetchall():
                products.append(self._normalize_product_row(dict(zip(columns, row)), default_stock=0.0))

            return products
        finally:
            conn.close()

    def get_product_by_barcode(self, barcode: str):
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.PRODUCT_GET_BY_BARCODE, (barcode,))
            columns = [column[0] for column in cursor.description]
            row = cursor.fetchone()
            if row:
                return self._normalize_product_row(dict(zip(columns, row)), default_stock=0.0)
            return None
        finally:
            conn.close()

    def get_products_for_purchase(self) -> List[Dict[str, Any]]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.PRODUCT_GET_FOR_PURCHASE)
            columns = [column[0] for column in cursor.description]
            products = []
            for row in cursor.fetchall():
                products.append(self._normalize_product_row(dict(zip(columns, row))))
            return products
        finally:
            conn.close()

    def get_products_for_sales(self) -> List[Dict[str, Any]]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.PRODUCT_GET_FOR_SALES)
            columns = [column[0] for column in cursor.description]
            products = []
            for row in cursor.fetchall():
                products.append(self._normalize_product_row(dict(zip(columns, row))))
            return products
        finally:
            conn.close()

    def get_products_for_recipe_ingredients(
        self,
        warehouse_id: Any = None,
        include_manufactured: bool = False,
        only_positive_stock: bool = False,
        for_stock_take: bool = False,
    ) -> List[Dict[str, Any]]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            inc = 1 if include_manufactured else 0
            pos = 1 if only_positive_stock else 0
            fst = 1 if for_stock_take else 0
            try:
                cursor.execute(SP.PRODUCT_GET_FOR_RECIPE_INGREDIENTS, (warehouse_id, inc, pos, fst))
            except Exception:
                try:
                    cursor.execute(SP.PRODUCT_GET_FOR_RECIPE_INGREDIENTS_3P, (warehouse_id, inc, pos))
                except Exception:
                    cursor.execute(SP.PRODUCT_GET_FOR_RECIPE_INGREDIENTS_1P, (warehouse_id,))

            while cursor.description is None:
                if not cursor.nextset():
                    break
            if cursor.description is None:
                return []

            columns = [column[0] for column in cursor.description]
            products = []
            for row in cursor.fetchall():
                products.append(self._normalize_product_row(dict(zip(columns, row))))
            return products
        finally:
            conn.close()

    @staticmethod
    def _fetch_single_row(cursor, sql: str, params: tuple) -> Optional[Dict[str, Any]]:
        cursor.execute(sql, params)
        while cursor.description is None:
            if not cursor.nextset():
                break
        if cursor.description is None:
            return None
        cols = [c[0] for c in cursor.description]
        row = cursor.fetchone()
        return dict(zip(cols, row)) if row else None

    @staticmethod
    def _normalize_pricing_row(data: Dict[str, Any], clean_inv_type: str) -> Dict[str, Any]:
        default_sale = float(data.get("DefaultSalePrice") or data.get("SalePrice") or 0.0)
        cost_price = float(data.get("CostPrice") or data.get("ResolvedCost") or data.get("PurchasePrice") or 0.0)
        raw_quoted = data.get("QuotedPrice")
        quoted_price = float(raw_quoted) if raw_quoted is not None and float(raw_quoted) > 0 else None
        raw_resolved = data.get("ResolvedPrice")
        if raw_resolved is not None:
            resolved_price = float(raw_resolved)
        elif quoted_price is not None and quoted_price > 0:
            resolved_price = quoted_price
        else:
            resolved_price = cost_price if clean_inv_type == "Purchase" else default_sale

        return {
            "ProductID": int(data.get("ProductID") or 0),
            "Barcode": str(data.get("Barcode") or ""),
            "ProductName": str(data.get("ProductName") or ""),
            "UnitName": str(data.get("UnitName") or ""),
            "DefaultSalePrice": default_sale,
            "CostPrice": cost_price,
            "QuotedPrice": quoted_price,
            "ResolvedPrice": resolved_price,
            "PriceSource": str(data.get("PriceSource") or ("CustomerActiveQuote" if quoted_price else ("Products.PurchasePrice" if clean_inv_type == "Purchase" else "Products.SalePrice"))),
            "PolicyApplied": str(data.get("PolicyApplied") or clean_inv_type),
        }

    def get_product_pricing_for_invoice(
        self,
        barcode: Optional[str] = None,
        product_id: Optional[int] = None,
        partner_id: Optional[int] = None,
        warehouse_id: Optional[int] = None,
        inv_type: str = "Sales",
    ) -> Dict[str, Any]:
        clean_barcode = (barcode or "").strip() or None
        clean_inv_type = "Purchase" if (inv_type or "").strip().lower() in ("purchase", "purchases") else "Sales"
        effective_wh = warehouse_id if (warehouse_id and warehouse_id > 0) else 1
        effective_partner = partner_id if (partner_id and partner_id > 0) else 0

        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            try:
                data = self._fetch_single_row(
                    cursor,
                    SP.GET_PRODUCT_PRICING_FOR_INVOICE,
                    (clean_barcode, effective_partner, clean_inv_type, effective_wh, product_id),
                )
                return self._normalize_pricing_row(data, clean_inv_type) if data else {}
            except Exception:
                # Fallback متوافق مع قواعد البيانات الأقدم
                base_product = None
                if product_id and product_id > 0:
                    base_product = self._fetch_single_row(cursor, SP.PRODUCT_GET_BY_ID, (product_id,))
                elif clean_barcode:
                    base_product = self._fetch_single_row(cursor, SP.PRODUCT_GET_BY_BARCODE, (clean_barcode,))
                if not base_product:
                    return {}

                resolved_pid = int(base_product.get("ProductID") or 0)
                resolved_barcode = str(base_product.get("Barcode") or clean_barcode or "")

                if clean_inv_type == "Purchase":
                    try:
                        policy_row = self._fetch_single_row(
                            cursor,
                            SP.PRODUCT_COST_BY_POLICY,
                            (resolved_pid, effective_wh, "Purchase", effective_partner if effective_partner > 0 else None),
                        )
                        if policy_row:
                            quote_val = float(policy_row.get("SupplierQuotePrice") or 0.0)
                            resolved_cost = float(policy_row.get("ResolvedCost") or 0.0)
                            merged = dict(base_product)
                            merged["CostPrice"] = resolved_cost
                            merged["ResolvedPrice"] = resolved_cost
                            merged["QuotedPrice"] = quote_val if quote_val > 0 else None
                            merged["PriceSource"] = policy_row.get("PriceSource") or ""
                            merged["PolicyApplied"] = policy_row.get("PolicyApplied") or "Purchase"
                            return self._normalize_pricing_row(merged, "Purchase")
                    except Exception:
                        pass
                    return self._normalize_pricing_row(base_product, "Purchase")

                try:
                    sales_row = self._fetch_single_row(
                        cursor,
                        SP.GET_PRODUCT_PRICING_FOR_INVOICE_2P,
                        (resolved_barcode, effective_partner),
                    )
                    if sales_row:
                        return self._normalize_pricing_row(sales_row, "Sales")
                except Exception:
                    pass
                return self._normalize_pricing_row(base_product, "Sales")
        finally:
            conn.close()

    def get_products_for_recipe_target(self, warehouse_id: Any = None, include_all: bool = False) -> List[Dict[str, Any]]:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.PRODUCT_GET_FOR_RECIPE_TARGET, (warehouse_id, 1 if include_all else 0))
            columns = [column[0] for column in cursor.description]
            products = []
            for row in cursor.fetchall():
                products.append(self._normalize_product_row(dict(zip(columns, row))))
            return products
        finally:
            conn.close()

    def quick_add_product(self, barcode: str, name: str, purchase_price: float, sale_price: float, product_type: int = 1) -> int:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(
                "EXEC [Inventory].[sp_Product_QuickAdd] ?, ?, ?, ?, ?",
                (barcode, name, purchase_price, sale_price, product_type)
            )
            row = cursor.fetchone()
            if not row:
                raise Exception("Failed to insert quick product")
            conn.commit()
            return row[0]
        except Exception as e:
            conn.rollback()
            raise e
        finally:
            conn.close()


