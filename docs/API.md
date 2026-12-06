# API kontraktları

> Status: **MVP-də implementasiya olunub**. Dəqiq və aktual kontrakt üçün əsas mənbə Swagger-dir:
> `https://localhost:7100/swagger` (Development-də).
>
> Qeyd: təkrar SKU / slug kimi unikallıq xətaları `409` yox, sahəyə bağlı `400` validasiya xətası kimi qaytarılır
> (`errors.sku`) — formada xəta birbaşa uyğun sahənin altında göstərilir. `409` silmə qaydaları üçündür
> (alt kateqoriyası və ya məhsulu olan kateqoriya).

## 1. Ümumi qaydalar

- Base URL: `/api`. JSON, `camelCase`.
- Public endpoint-lər məhsul/kateqoriyanı **slug** ilə, admin endpoint-ləri **id (uuid)** ilə tapır.
- Public endpoint-lər yalnız **aktiv** məlumat qaytarır.
- `/api/admin/*` — `Authorization: Bearer <token>` + `Admin` rolu tələb olunur.

### Uğurlu cavablar

- Tək obyekt → DTO özü.
- Siyahı (səhifələnmiş) →

```json
{
  "items": [ ... ],
  "page": 1,
  "pageSize": 12,
  "totalCount": 57,
  "totalPages": 5,
  "isTotalCapped": false
}
```

`isTotalCapped: true` — server saymanı limitdə dayandırıb, real say `totalCount`-dan çoxdur (UI "1000+"
göstərir). Hazırda yalnız public axtarışda (`q`) istifadə olunur; limit `Catalog:SearchCountLimit` (1000).

### Xəta cavabları — RFC 7807 ProblemDetails

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation failed",
  "status": 400,
  "errors": { "price": ["Qiymət 0-dan böyük olmalıdır."] },
  "traceId": "00-..."
}
```

| Status | Nə vaxt |
|---|---|
| 200 / 201 / 204 | Uğurlu oxuma / yaratma (`Location` header ilə) / silmə-yeniləmə |
| 400 | Validasiya xətası |
| 401 | Token yoxdur və ya etibarsızdır |
| 403 | Token var, amma `Admin` rolu yoxdur |
| 404 | Tapılmadı |
| 409 | Konflikt (dublikat SKU/slug, alt elementi olan kateqoriyanı silmək) |
| 413 / 415 | Fayl çox böyükdür / icazəsiz fayl tipi |
| 429 | Login cəhdləri limiti |
| 500 | Gözlənilməz xəta (detallar gizlədilir, yalnız `traceId`) |

### Səhifələmə, filtr, sıralama

`page` (default 1), `pageSize` (default 12, maks. 100), `sort`:
`newest` (default) · `price_asc` · `price_desc` · `name_asc` · `name_desc`

## 2. Public endpoint-lər

| Metod | Route | Təsvir |
|---|---|---|
| GET | `/api/categories` | Aktiv kateqoriyaların **ağacı** (`children` daxil), `sortOrder` ilə |
| GET | `/api/categories/{slug}` | Kateqoriya + breadcrumb yolu + birbaşa alt kateqoriyalar |
| GET | `/api/products` | Səhifələnmiş siyahı. Parametrlər: `category` (slug, alt kateqoriyalar daxil), `q` (axtarış: ad — bütün dillərdə — və SKU hissəsi, böyük/kiçik hərf fərq etmir, maks. 5 söz), `minPrice`, `maxPrice`, `inStock`, `onSale`, `sort`, `page`, `pageSize` |
| GET | `/api/products/featured?take=8` | Seçilmiş məhsullar |
| GET | `/api/products/{slug}` | Məhsul detalları + bütün şəkillər + kateqoriya breadcrumb |
| POST | `/api/contact` | Əlaqə formu (rate limit) |
| GET | `/api/settings` | Sayt ayarları: `{ "brandColor": "#2563EB" }` (admin: `PUT /api/admin/settings`, eyni gövdə) |

> Qeyd: Tələblərdəki `GET /api/products/search` ayrıca endpoint kimi yox, `GET /api/products?q=...`
> kimi realizə olunur — axtarış, filtr və səhifələmə bir yerdə birləşir və təkrar kod yaranmır.

**ProductListItemDto**
```json
{
  "id": "uuid", "name": "Akkumulyatorlu drel 18V", "slug": "akkumulyatorlu-drel-18v",
  "sku": "DRL-18V-001", "price": 189.00, "discountPrice": 159.00,
  "currency": "AZN", "inStock": true, "isFeatured": true,
  "mainImageUrl": "/uploads/products/.../a1b2.webp",
  "category": { "name": "Elektrik avadanlıqları", "slug": "elektrik-avadanliqlari" }
}
```

**ProductDetailsDto** = yuxarıdakı + `shortDescription`, `description`, `stockQuantity`,
`images[] { id, url, altText, isMain }`, `breadcrumbs[] { name, slug }`.

**CategoryTreeDto**
```json
{ "id": "uuid", "name": "Xırdavat", "slug": "xirdavat", "imageUrl": null,
  "productCount": 24, "children": [ ... ] }
```
`productCount` keşdən gəlir: məhsul yaradılanda, silinəndə, statusu və ya kateqoriyası dəyişəndə dərhal
yenilənir, digər hallarda ən gec 2 dəqiqəyə.

## 3. Autentifikasiya

| Metod | Route | Təsvir |
|---|---|---|
| POST | `/api/auth/login` | `{ email, password }` → `{ accessToken, expiresAt, user: { id, email, fullName, roles[] } }` |
| GET | `/api/auth/me` | Cari istifadəçi (token tələb olunur) |
| POST | `/api/auth/change-password` | `{ currentPassword, newPassword }` (token tələb olunur) |

Logout — yalnız frontend-də token silinir.

## 4. Admin endpoint-ləri (`Admin` rolu)

### Dashboard
| GET | `/api/admin/dashboard` | Məhsul/kateqoriya sayları, aktiv/deaktiv, stokda bitənlər, oxunmamış mesajlar, son əlavə olunan məhsullar |
|---|---|---|

### Kateqoriyalar
| Metod | Route | Təsvir |
|---|---|---|
| GET | `/api/admin/categories` | Bütün kateqoriyalar (deaktivlər daxil), ağac formasında |
| GET | `/api/admin/categories/{id}` | Bir kateqoriya |
| POST | `/api/admin/categories` | `{ name, slug?, description?, parentId?, sortOrder?, isActive }` → 201 |
| PUT | `/api/admin/categories/{id}` | Yeniləmə (valideyn dəyişikliyi daxil, dövr yoxlanılır) |
| PUT | `/api/admin/categories/order` | `[{ id, sortOrder }]` — bacı kateqoriyaların sırası |
| DELETE | `/api/admin/categories/{id}` | 204; alt kateqoriya/məhsul varsa 409 |

### Məhsullar
| Metod | Route | Təsvir |
|---|---|---|
| GET | `/api/admin/products` | Səhifələnmiş; `q`, `categoryId`, `isActive`, `isFeatured`, `sort` |
| GET | `/api/admin/products/{id}` | Redaktə üçün tam məlumat |
| POST | `/api/admin/products` | `{ name, slug?, sku, categoryId, shortDescription?, description?, price, discountPrice?, stockQuantity, isActive, isFeatured }` → 201 |
| PUT | `/api/admin/products/{id}` | Yeniləmə |
| DELETE | `/api/admin/products/{id}` | 204 (şəkillər də silinir) |

### Məhsul şəkilləri
| Metod | Route | Təsvir |
|---|---|---|
| POST | `/api/admin/products/{id}/images` | `multipart/form-data`, bir və ya bir neçə `files` (jpg/png/webp, ≤ 5 MB) |
| PUT | `/api/admin/products/{id}/images/{imageId}/main` | Əsas şəkil et |
| PUT | `/api/admin/products/{id}/images/order` | `[{ id, sortOrder }]` |
| DELETE | `/api/admin/products/{id}/images/{imageId}` | 204 |

### Əlaqə mesajları
| Metod | Route | Təsvir |
|---|---|---|
| GET | `/api/admin/contact-messages` | Səhifələnmiş siyahı |
| PUT | `/api/admin/contact-messages/{id}/read` | Oxunmuş kimi işarələ |
| DELETE | `/api/admin/contact-messages/{id}` | Sil |
