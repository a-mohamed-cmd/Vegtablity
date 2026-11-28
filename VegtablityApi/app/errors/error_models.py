from dataclasses import dataclass, asdict
from enum import Enum
from typing import Optional, Dict, Any


class ErrorCategory(str, Enum):
    DATABASE_SQL = "DatabaseSql"
    API_ENDPOINT = "ApiEndpoint"
    NETWORK_TIMEOUT = "NetworkTimeout"
    AUTHORIZATION_PERMISSION = "AuthorizationPermission"
    BUSINESS_VALIDATION = "BusinessValidation"
    SCHEMA_OR_CONFIG = "SchemaOrConfig"
    DEVICE_OR_IO = "DeviceOrIO"
    UNEXPECTED_SYSTEM = "UnexpectedSystem"


@dataclass
class ErrorMeta:
    category: ErrorCategory
    code: str
    raw_message: str
    endpoint: str = ""
    sql_state: str = ""
    hint: str = ""

    def to_dict(self) -> Dict[str, Any]:
        return {
            "category": self.category.value,
            "code": self.code,
            "sql_state": self.sql_state,
            "endpoint": self.endpoint,
            "raw_message": self.raw_message,
            "hint": self.hint,
        }
