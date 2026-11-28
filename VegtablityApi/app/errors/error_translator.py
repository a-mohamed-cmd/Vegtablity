import json
import re
from typing import Any, Dict, Optional, Tuple
from app.core.db_errors import clean_db_error_message
from .error_models import ErrorCategory, ErrorMeta
from .system_messages import SystemMessages


_SECRET_PATTERNS = [
    (re.compile(r"(Bearer\s+)[A-Za-z0-9\-_\.=]+", re.IGNORECASE), r"\1***"),
    (re.compile(r"((?:PWD|Password|SecretKey|WebhookSecret|ApiKey|Token)\s*[=:]\s*)[^;\s,\"'}]+", re.IGNORECASE), r"\1***"),
]

_SQL_NUM_RE = re.compile(r"\((\-?\d+)\)")
_SQL_STATE_RE = re.compile(r"\[([0-9A-Za-z]{5})\]")


def scrub_secrets(text: str) -> str:
    """إخفاء أي توكنات أو كلمات مرور أو بيانات اتصال حساسة قبل إرسال النص التقني."""
    if not text:
        return ""
    cleaned = text
    for pattern, repl in _SECRET_PATTERNS:
        cleaned = pattern.sub(repl, cleaned)
    return cleaned


def extract_raw_message(raw_error: Any) -> str:
    """استخراج الرسالة التقنية الأصلية الكاملة مع الحفاظ على رقم خطأ SQL أو اسم الاستثناء."""
    if raw_error is None:
        return ""
    if isinstance(raw_error, (dict, list)):
        try:
            raw_text = json.dumps(raw_error, ensure_ascii=False)
        except Exception:
            raw_text = str(raw_error)
        return scrub_secrets(raw_text)

    args = getattr(raw_error, "args", None)
    if args and isinstance(args, (tuple, list)) and len(args) >= 2 and isinstance(args[1], str):
        raw_text = f"[{args[0]}] {args[1]}"
    else:
        raw_text = str(raw_error)

    exc_type = type(raw_error).__name__
    if not isinstance(raw_error, str) and exc_type not in ("Exception", "str", "HTTPException"):
        if exc_type not in raw_text:
            raw_text = f"{exc_type}: {raw_text}"

    return scrub_secrets(raw_text.strip())


def _detect_sql_state_and_num(raw_text: str) -> Tuple[str, Optional[int]]:
    state_match = _SQL_STATE_RE.search(raw_text or "")
    sql_state = state_match.group(1).upper() if state_match else ""
    num_match = _SQL_NUM_RE.search(raw_text or "")
    sql_num = int(num_match.group(1)) if num_match else None
    return sql_state, sql_num


def classify_error(
    raw_error: Any,
    status_code: Optional[int] = None,
    is_db: bool = False,
    endpoint: str = "",
) -> ErrorMeta:
    raw_text = extract_raw_message(raw_error)
    lower = raw_text.lower()
    sql_state, sql_num = _detect_sql_state_and_num(raw_text)

    has_sql_markers = (
        is_db
        or bool(sql_state)
        or "[sql server]" in lower
        or "[odbc" in lower
        or "pyodbc" in lower
        or "raiserror" in lower
        or "foreign key" in lower
        or "reference constraint" in lower
        or "duplicate key" in lower
    )

    category = ErrorCategory.UNEXPECTED_SYSTEM
    code = f"HTTP_{status_code}" if status_code else "SYS_ERR"
    hint = ""

    if status_code in (401, 403) or sql_num in (229, 262) or "permission was denied" in lower or "unauthorized" in lower:
        category = ErrorCategory.AUTHORIZATION_PERMISSION
        code = f"SQL_{sql_num}" if sql_num in (229, 262) else f"HTTP_{status_code or 403}"
        hint = SystemMessages.HINT_AUTH
    elif (
        sql_state in ("08001", "08S01", "HYT00", "HYT01")
        or sql_num in (-2, 53, 40, 2, 18456, 4060)
        or status_code in (408, 502, 503, 504)
        or "timeout" in lower
        or "connection refused" in lower
    ):
        category = ErrorCategory.NETWORK_TIMEOUT
        code = f"SQL_{sql_num}" if sql_num is not None else f"HTTP_{status_code or 504}"
        hint = SystemMessages.HINT_NETWORK_TIMEOUT
    elif sql_num in (2812, 208, 207) or "could not find stored procedure" in lower or "invalid object name" in lower:
        category = ErrorCategory.SCHEMA_OR_CONFIG
        code = f"SQL_{sql_num}" if sql_num is not None else "SCHEMA_ERR"
        hint = SystemMessages.HINT_SCHEMA_CONFIG
    elif has_sql_markers:
        if sql_num == 50000 or (sql_num is not None and sql_num >= 50000):
            category = ErrorCategory.BUSINESS_VALIDATION
            code = f"SQL_{sql_num}"
            hint = SystemMessages.HINT_BUSINESS_RULE
        else:
            category = ErrorCategory.DATABASE_SQL
            code = f"SQL_{sql_num}" if sql_num is not None else (f"SQL_{sql_state}" if sql_state else "SQL_ERR")
            hint = SystemMessages.HINT_DB_CONSTRAINT
    elif status_code in (400, 422) or "validation" in lower:
        category = ErrorCategory.BUSINESS_VALIDATION
        code = f"HTTP_{status_code or 400}"
        hint = SystemMessages.HINT_VALIDATION
    elif status_code is not None and status_code >= 400:
        category = ErrorCategory.API_ENDPOINT
        code = f"HTTP_{status_code}"
        hint = SystemMessages.HINT_API_ENDPOINT

    return ErrorMeta(
        category=category,
        code=code,
        raw_message=raw_text,
        endpoint=endpoint or "",
        sql_state=sql_state,
        hint=hint,
    )


def build_error_response(
    raw_error: Any,
    status_code: Optional[int] = None,
    endpoint: str = "",
    is_db: bool = False,
) -> Tuple[int, Dict[str, Any]]:
    """
    إنتاج استجابة خطأ موحدة تحافظ على المفتاح `detail` متوافقاً عكسياً
    وترفق `error_meta` بالتصنيف والرسالة الأصلية المعقمة.
    """
    if isinstance(raw_error, (dict, list)):
        final_status = status_code or 400
        meta = classify_error(raw_error, status_code=final_status, is_db=False, endpoint=endpoint)
        return final_status, {"detail": raw_error, "error_meta": meta.to_dict()}

    cleaned_msg, suggested_status = clean_db_error_message(raw_error)
    final_status = status_code or suggested_status
    meta = classify_error(raw_error, status_code=final_status, is_db=is_db, endpoint=endpoint)

    return final_status, {
        "detail": cleaned_msg,
        "error_meta": meta.to_dict(),
    }
