from app.core.database import get_db_connection
from typing import Dict, Any
from app.core.db_procedures import StoredProcedures as SP
import base64

class SettingsService:
    def get_company_settings(self, catalog: str = None) -> dict:
        conn = get_db_connection(catalog)
        cursor = conn.cursor()
        try:
            # Stored procedure: [Settings].[sp_CompanySettings_Get]
            cursor.execute(SP.SETTINGS_COMPANY_GET)
            
            # Fetch the columns
            columns = [column[0] for column in cursor.description]
            row = cursor.fetchone()
            
            if row:
                data = dict(zip(columns, row))
                # Format binary logo to Base64 string if it exists
                # The binary logo column is typically 'Logo' or 'CompanyLogo' in the database.
                # We will handle any bytes column dynamically.
                formatted_data = {}
                for key, value in data.items():
                    if isinstance(value, bytes):
                        # Convert binary data to base64 string
                        formatted_data[key] = base64.b64encode(value).decode('utf-8')
                    else:
                        formatted_data[key] = value
                return formatted_data
            
            return {}
        finally:
            conn.close()

    def save_printer_settings(self, settings: dict) -> bool:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            # Stored procedure: [Settings].[sp_PrinterSettings_Save]
            cursor.execute(
                SP.SETTINGS_PRINTER_SAVE,
                (
                    settings.get("MachineHWID"),
                    settings.get("ConnectionType"),
                    settings.get("IPAddress"),
                    settings.get("Port"),
                    settings.get("BluetoothDevice")
                )
            )
            conn.commit()
            return True
        except Exception as e:
            print(f"Error saving printer settings to DB: {e}")
            raise e
        finally:
            conn.close()

    def get_printer_settings(self, machine_hwid: str) -> dict:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            # Stored procedure: [Settings].[sp_PrinterSettings_Get]
            cursor.execute(
                SP.SETTINGS_PRINTER_GET,
                (machine_hwid,)
            )
            
            # Fetch the columns
            columns = [column[0] for column in cursor.description]
            row = cursor.fetchone()
            
            if row:
                return dict(zip(columns, row))
            
            return {}
        except Exception as e:
            print(f"Error fetching printer settings from DB: {e}")
            raise e
        finally:
            conn.close()

    def get_warehouses(self) -> list:
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            cursor.execute(SP.WAREHOUSE_GETALL)
            columns = [column[0] for column in cursor.description]
            warehouses = []
            for row in cursor.fetchall():
                warehouses.append(dict(zip(columns, row)))
            return warehouses
        finally:
            conn.close()

    def get_inventory_costing_settings(self) -> Dict[str, Any]:
        defaults: Dict[str, Any] = {
            "RecipeCostCalculationMode": "AvgCostPrice",
            "TransferRawNormalCostMode": "AvgCostPrice",
            "TransferManufacturedCostMode": "AvgCostThenCatalog",
            "WastageCostMode": "AvgCostPrice",
            "StockTakeCostMode": "AvgCostPrice",
            "ManufacturedCostPriorityMode": "AvgCostThenCatalog",
            "FilterTransferProductsByWarehouseStock": True,
        }
        conn = get_db_connection()
        cursor = conn.cursor()
        try:
            try:
                cursor.execute(SP.INVENTORY_COSTING_SETTINGS_GET)
                while cursor.description is None:
                    if not cursor.nextset():
                        break
                if cursor.description is not None:
                    cols = [c[0] for c in cursor.description]
                    row = cursor.fetchone()
                    if row:
                        data = dict(zip(cols, row))
                        merged = dict(defaults)
                        for k, v in data.items():
                            if v is not None:
                                if k == "FilterTransferProductsByWarehouseStock":
                                    merged[k] = bool(v)
                                else:
                                    merged[k] = v
                        return merged
            except Exception:
                # Fallback آمن للنسخ القديمة التي لا تحتوي جدول/إجراء InventoryCostingSettings
                pass
            return defaults
        finally:
            conn.close()


