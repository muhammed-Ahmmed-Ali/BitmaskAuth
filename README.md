# BitmaskAuth — Ordered Bitmask Permission System (.NET 8)

## كيف بيشتغل؟

كل permission بياخد **BitPosition ثابت** بناءً على ترتيب الاكتشاف (alphabetical):

```
bit 0  →  Orders.Create     →  value = 1
bit 1  →  Orders.GetAll     →  value = 2
bit 2  →  Orders.GetById    →  value = 4
bit 3  →  Orders.Ship       →  value = 8
bit 4  →  Products.Create   →  value = 16
bit 5  →  Products.Delete   →  value = 32
bit 6  →  Products.GetAll   →  value = 64
bit 7  →  Products.GetById  →  value = 128
bit 8  →  Products.Update   →  value = 256
```

الـ Role بيخزن mask واحد بس:
```
Role "Editor" → PermissionMask = "46" (hex)
             = 0b01000110
             = bits 1, 2, 6 are ON
             = Orders.GetAll + Orders.GetById + Products.GetAll
```

Check بيبقى بسيط جداً:
```csharp
bool hasAccess = (userMask & permission.BitValue) != 0;
// بدل ما تعمل JOIN كامل على جداول
```

---

## ⚡ Quick Start

### 1. غير الـ connection string في `appsettings.json`
```json
"Default": "Server=YOUR_SERVER;Database=BitmaskAuthDb;Trusted_Connection=True;TrustServerCertificate=True;"
```

### 2. شغل المشروع
```bash
dotnet run
```
- ✅ DB اتعملت أوتوماتيك
- ✅ Permissions اتضافت بـ BitPositions مرتبة
- ✅ Swagger: https://localhost:5001/swagger

---

## 🔄 Flow كامل

```
POST /api/auth/register   → سجل يوزر
POST /api/auth/login      → احصل على token

GET  /api/admin/permissions           → شوف كل البيرميشنز وبت بوزيشن كل واحدة
POST /api/admin/roles                 → { "name": "Editor" }
POST /api/admin/roles/1/grant         → { "permissionNames": ["Products.GetAll", "Orders.GetAll"] }
POST /api/admin/users/1/roles         → { "roleName": "Editor" }

GET  /api/products   + Bearer token   → ✅ 200 (عنده Products.GetAll)
DELETE /api/products/1 + Bearer token → ❌ 403 (ملوش Products.Delete)
```

---

## ➕ لو ضفت Controller جديد

```csharp
public class InvoicesController : ControllerBase
{
    [HttpGet]    public IActionResult GetAll()  => Ok();
    [HttpPost]   public IActionResult Create()  => Ok();
}
```

على أول run:
```
bit 9  →  Invoices.Create   ← ضُيف بعد آخر bit موجود
bit 10 →  Invoices.GetAll
```

الـ bits القديمة **مش بتتغير أبداً** — الـ masks بتاعت الـ roles تفضل صح.

---

## 🏗️ Project Structure

```
BitmaskAuth/
├── Authorization/
│   ├── PermissionMiddleware.cs       ← bitmask check على كل request
│   └── RequirePermissionAttribute.cs
├── Controllers/
│   ├── AuthController.cs             ← register, login, /me
│   ├── AdminController.cs            ← grant/revoke permissions
│   └── ExampleControllers.cs         ← Products + Orders
├── Data/
│   └── AppDbContext.cs
├── Migrations/
├── Models/
│   └── Models.cs
├── Services/
│   ├── BitmaskService.cs             ← 🔑 grant, revoke, check
│   ├── JwtService.cs
│   └── PermissionSyncService.cs      ← 🔑 auto-discover + assign bits
├── appsettings.json
└── Program.cs
```

---

## ⚡ مقارنة مع الـ Permission-based approach

| | Permission Tables | Bitmask |
|---|---|---|
| DB storage | Row لكل permission لكل role | رقم واحد لكل role |
| Check speed | JOIN query | Bitwise AND في memory |
| Max permissions | ♾️ | ♾️ (BigInteger) |
| Complexity | بسيط | أكتر شوية |
| Ordering | مش مهم | ⚠️ مهم جداً — bits ثابتة |
