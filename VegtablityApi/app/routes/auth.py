from fastapi import APIRouter, HTTPException, status, Request, Query, Depends
from typing import Optional
from app.schemas.auth import TokenResponse, CurrentUserResponse
from app.services.auth_service import AuthService
from app.core.security import create_access_token, get_current_user_id

router = APIRouter()

def extract_database(request: Request, database: Optional[str] = None) -> Optional[str]:
    """استخراج قاعدة البيانات المستهدفة إما من الباراميتر أو من اسم الدومين الفرعي (Subdomain)"""
    if database and database.strip():
        return database.strip()
    
    host = request.headers.get("host", "").lower()
    if "washa" in host:
        return "WashaDB"
    elif "jawhara" in host:
        return "JawharaDB"
    elif "zatter" in host:
        return "zatterDB"
    elif "oman" in host:
        return "OmanCustmerDB"
    elif "vegtablity" in host or "veg" in host:
        return "VegtablityDB"
    
    return None

@router.post("/login", response_model=TokenResponse)
async def login(
    request: Request,
    database: Optional[str] = Query(None, description="Target database name/alias")
):
    """
    تسجيل الدخول الموحد لجميع الأنظمة (Web, Mobile POS, Desktop, Swagger UI)
    يدعم كلاً من application/json و application/x-www-form-urlencoded و multipart/form-data
    """
    username = None
    password = None
    target_db = database
    
    content_type = request.headers.get("content-type", "").lower()
    
    # 1. محاولة قراءة البيانات كـ JSON
    if "application/json" in content_type:
        try:
            body = await request.json()
            if isinstance(body, dict):
                username = body.get("username")
                password = body.get("password")
                if not target_db:
                    target_db = body.get("database")
        except Exception:
            pass
            
    # 2. محاولة قراءة البيانات كـ Form-Urlencoded أو Multipart (من نقاط البيع POS و Swagger)
    if not username or not password:
        try:
            form = await request.form()
            username = form.get("username")
            password = form.get("password")
            if not target_db:
                target_db = form.get("database")
        except Exception:
            pass
            
    if not username or not password:
        raise HTTPException(
            status_code=status.HTTP_422_UNPROCESSABLE_ENTITY,
            detail="اسم المستخدم وكلمة المرور مطلوبان"
        )
        
    db = extract_database(request, target_db)
    auth_service = AuthService()
    user = auth_service.authenticate_user(username, password, database=db)
    
    if not user:
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="اسم المستخدم أو كلمة المرور غير صحيحة",
            headers={"WWW-Authenticate": "Bearer"},
        )
        
    can_refund = bool(user.get("CanRefundPaymentGateway", False))
    can_del_sales = bool(user.get("CanDeleteSalesInvoice", False))
    can_del_purchase = bool(user.get("CanDeletePurchaseInvoice", False))
    access_token = create_access_token(
        data={
            "sub": username,
            "user_id": user["UserID"],
            "can_refund_payment_gateway": can_refund,
        }
    )

    return {
        "access_token": access_token,
        "token_type": "bearer",
        "username": username,
        "user_id": user["UserID"],
        "role_name": user.get("RoleName", "admin"),
        "can_refund_payment_gateway": can_refund,
        "can_delete_sales_invoice": can_del_sales,
        "can_delete_purchase_invoice": can_del_purchase,
        "can_view_warehouse_transfers": bool(user.get("CanViewWarehouseTransfers", False)),
        "can_add_warehouse_transfer": bool(user.get("CanAddWarehouseTransfer", False)),
        "can_edit_warehouse_transfer": bool(user.get("CanEditWarehouseTransfer", False)),
        "can_delete_warehouse_transfer": bool(user.get("CanDeleteWarehouseTransfer", False)),
        "can_print_warehouse_transfer": bool(user.get("CanPrintWarehouseTransfer", False)),
    }


@router.get("/me", response_model=CurrentUserResponse)
async def get_current_user_info(
    request: Request,
    database: Optional[str] = Query(None, description="Target database name/alias"),
    user_id: int = Depends(get_current_user_id),
):
    db = extract_database(request, database)
    auth_service = AuthService()
    user = auth_service.get_user_by_id(user_id, database=db)
    if not user:
        raise HTTPException(
            status_code=status.HTTP_404_NOT_FOUND,
            detail="المستخدم غير موجود",
        )
    return {
        "user_id": int(user["UserID"]),
        "username": str(user.get("Username") or ""),
        "role_name": user.get("RoleName") or "user",
        "can_refund_payment_gateway": bool(user.get("CanRefundPaymentGateway", False)),
        "can_delete_sales_invoice": bool(user.get("CanDeleteSalesInvoice", False)),
        "can_delete_purchase_invoice": bool(user.get("CanDeletePurchaseInvoice", False)),
        "can_view_warehouse_transfers": bool(user.get("CanViewWarehouseTransfers", False)),
        "can_add_warehouse_transfer": bool(user.get("CanAddWarehouseTransfer", False)),
        "can_edit_warehouse_transfer": bool(user.get("CanEditWarehouseTransfer", False)),
        "can_delete_warehouse_transfer": bool(user.get("CanDeleteWarehouseTransfer", False)),
        "can_print_warehouse_transfer": bool(user.get("CanPrintWarehouseTransfer", False)),
    }

