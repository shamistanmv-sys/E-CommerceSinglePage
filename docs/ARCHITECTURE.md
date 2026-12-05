# Arxitektura

> Status: **MVP-də implementasiya olunub**
> Bu sənəd MVP üçün qəbul edilmiş texniki qərarları və onların səbəblərini izah edir.

## 1. Qısa xülasə

| Mövzu | Qərar |
|---|---|
| Backend arxitekturası | Clean Architecture (4 layihə) + daxildə **feature (modul) əsaslı qovluqlar** |
| Backend platforması | ASP.NET Core **.NET 10 (LTS)**, Controllers, EF Core 10 |
| Verilənlər bazası | **PostgreSQL** (Npgsql EF Core provider) |
| Autentifikasiya | ASP.NET Core Identity (yalnız user/role/parol hash) + JWT Bearer |
| Frontend | React 19 + TypeScript + Vite, **bir SPA** — public sayt və `/admin` paneli eyni tətbiqdə |
| Şəkillər | `IFileStorage` interfeysi + lokal disk implementasiyası (sonra S3/MinIO ilə əvəz olunur) |
| Çoxdillilik | İndi bir dil (az). UI mətnləri i18n faylında, DB-də translation cədvəlləri üçün hazır yol |
| Mikroservis | **Yoxdur.** Bir deploy olunan backend + bir frontend |

## 2. Niyə bu arxitektura?

### Seçilən: Clean Architecture + modul əsaslı qovluqlar

Backend 4 layihədən ibarətdir:

```
ECommerce.Domain          → Entity-lər, biznes qaydaları (heç nədən asılı deyil)
ECommerce.Application     → Use-case servisləri, DTO-lar, validasiya, interfeyslər
ECommerce.Infrastructure  → EF Core, PostgreSQL, Identity, JWT, fayl saxlama, seed
ECommerce.Api             → Controller-lər, middleware, Swagger, DI konfiqurasiyası
```

Asılılıq istiqaməti: `Api → Infrastructure → Application → Domain`. Domain heç nəyə bağlı deyil.

Hər layihənin **daxilində** kod texniki tipə görə yox, **modula görə** qruplaşdırılır:

```
Application/
  Catalog/Categories/...
  Catalog/Products/...
  Identity/...
  Contact/...
```

**Sadə izah:** Bu, "Modular Monolith"un ən yüngül formasıdır. Sabah `Orders`, `Cart`, `Payments`
modulu lazım olanda hər layihədə yeni bir qovluq açırıq — mövcud kodu yenidən yazmırıq.
Modullardan biri çox böyüsə, onu ayrıca layihəyə (və ya ayrıca `DbContext` schema-sına) çıxarmaq asandır.

### Niyə tam Modular Monolith yox?

Hal-hazırda real olaraq yalnız 2 modul var (Catalog, Identity). Tam modular monolith hər modul üçün
ayrıca layihə, ayrıca DbContext, modul-arası kontraktlar tələb edir — bir həftəlik MVP üçün
bu, dəyər verməyən əlavə işdir. Seçdiyimiz struktur gələcəkdə o modelə keçidi bağlamır.

### Niyə sadə layered (bir layihə) yox?

Bir layihədə hər şey sürətli başlayır, amma Domain/Infrastructure qarışır və bir neçə ay sonra
refaktorinq lazım olur. Tələblər bunu açıq şəkildə qadağan edir ("temporary architecture" olmasın).

## 3. Əsas texniki prinsiplər

1. **Controller-lər nazikdir.** Yalnız HTTP-ni (route, status code, model binding) idarə edir və
   Application servisini çağırır. Biznes məntiqi və DB sorğusu controller-də olmur.
2. **Generic Repository yoxdur.** EF Core `DbContext` artıq Unit of Work + Repository rolunu oynayır.
   Application layer `IApplicationDbContext` interfeysi vasitəsilə `DbSet<T>`-lərə çıxış alır.
   *Kompromis:* Application layihəsi EF Core abstraksiyalarından asılı olur. Bu, praktik və geniş
   yayılmış yanaşmadır — əvəzində onlarla boş repository class-ından qaçırıq.
3. **Entity-lər API-dən heç vaxt birbaşa qaytarılmır.** Hər endpoint DTO qaytarır. Mapping əl ilə
   (extension method / LINQ `Select` projection) yazılır — AutoMapper istifadə etmirik
   (lisenziyası kommersiya modelinə keçib və projection-larla bizə lazım deyil).
4. **MediatR istifadə etmirik.** Sadə servis class-ları (`CategoryService`, `ProductService`) kifayətdir.
   Səbəb: lisenziya dəyişikliyi + MVP üçün əlavə dolayılıq.
5. **Validasiya:** FluentValidation (request DTO-lar üçün) + Domain daxilində invariant yoxlamaları
   (məs. endirim qiyməti əsas qiymətdən böyük ola bilməz).
6. **Xəta idarəetməsi:** Qlobal `IExceptionHandler` → bütün xətalar **RFC 7807 ProblemDetails**
   formatında qaytarılır. Production-da stack trace və daxili məlumat göstərilmir.
7. **Konfiqurasiya:** Gizli dəyərlər (JWT açarı, DB parolu, admin parolu) heç vaxt git-ə düşmür —
   lokal olaraq `dotnet user-secrets`, serverdə environment variable.
8. **DB-yə xas kod yalnız Infrastructure-dadır.** `UseNpgsql(...)` və provider-ə xas konfiqurasiya bir
   yerdə qeydiyyatdan keçir. Application və Domain PostgreSQL haqqında heç nə bilmir.

## 4. Backend texnologiyaları (paketlər)

| Paket | Məqsəd |
|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | EF Core PostgreSQL provider |
| `EFCore.NamingConventions` | Cədvəl/sütun adlarını `snake_case` etmək (PostgreSQL-də dırnaqsız SQL üçün) |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | İstifadəçi, rol, təhlükəsiz parol hash (PBKDF2) |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | JWT doğrulaması |
| `FluentValidation.DependencyInjectionExtensions` | Request validasiyası |
| `Serilog.AspNetCore` | Strukturlaşdırılmış log (console + fayl) |
| `Swashbuckle.AspNetCore` | Swagger UI + JWT "Authorize" düyməsi |
| `xunit`, `Microsoft.AspNetCore.Mvc.Testing` | Testlər |

Başqa paket əlavə olunmur.

### .NET versiyası haqqında

Kompüterdə **.NET 10 SDK (10.0.403)** quraşdırılıb. .NET 10 — **LTS** versiyadır (Noyabr 2028-ə qədər dəstək).
Əgər .NET 11 artıq stabil buraxılıbsa və ona keçmək istəsəniz, bu yalnız `TargetFramework` və paket
versiyalarının dəyişməsidir — arxitekturaya təsir etmir. MVP üçün LTS seçilməsini tövsiyə edirəm.

## 5. Autentifikasiya və avtorizasiya

- **ASP.NET Core Identity** (`AddIdentityCore<AppUser>` + `AddRoles<IdentityRole<Guid>>`) — yalnız
  istifadəçi saxlama, rollar və parol hash üçün. Cookie/Razor UI istifadə olunmur.
- `POST /api/auth/login` → email + parol yoxlanılır → **JWT access token** (default 60 dəq) qaytarılır.
- Token içində: `sub`, `email`, `name`, `role` claim-ləri.
- Bütün `/api/admin/*` controller-ləri `[Authorize(Policy = "AdminOnly")]` ilə qorunur — **backend-də**.
  Frontend-dəki route qorunması yalnız UX üçündür.
- Logout — frontend token-i silir (stateless JWT).
- Login endpoint-inə **rate limiting** (built-in `RateLimiter`) və Identity **lockout** tətbiq olunur.
- **Gələcək:** `Customer` rolu, qeydiyyat, refresh token-lər — mövcud `AppUser` modelinə əlavə olunur,
  struktur dəyişmir.

## 6. Şəkil saxlama

```
Application:     IFileStorage { SaveAsync, DeleteAsync, GetPublicUrl }
Infrastructure:  LocalFileStorage  → {ContentRoot}/uploads/products/{productId}/{guid}.webp|jpg|png
                 (gələcək) S3FileStorage / MinIoFileStorage
```

- DB-də yalnız **storage key** (nisbi yol) saxlanılır, fayl özü yox.
- Validasiya: icazəli tiplər `jpg, jpeg, png, webp`; **maks. 5 MB**; həm extension, həm də faylın
  ilk baytları (magic bytes) yoxlanılır; fayl adı həmişə server tərəfindən GUID ilə yaradılır.
- Lokal mühitdə fayllar `/uploads/...` URL-i ilə static file kimi verilir.
- S3-ə keçid = yeni class + DI qeydiyyatında bir sətir dəyişikliyi.

## 7. Frontend arxitekturası

### SPA, yoxsa SSR?

**Qərar: Vite + React SPA.** Səbəblər: ən sürətli inkişaf, admin panel və public sayt bir kod bazasında,
deploy sadəcə static fayllardır.

SEO riskini azaltmaq üçün:
- Hər səhifədə React 19-un daxili `<title>` / `<meta>` dəstəyi (əlavə paket yoxdur).
- Slug əsaslı oxunaqlı URL-lər: `/products/akkumulyatorlu-drel-18v`, `/categories/el-aletleri`.
- Google artıq JS səhifələri index edir; lazım olsa **gələcəkdə** React Router-in "framework mode"-u
  ilə eyni route-lar üzərində SSR/prerender əlavə etmək mümkündür (yenidən yazmadan).

### Kitabxanalar

| Ehtiyac | Seçim | Səbəb |
|---|---|---|
| Routing | `react-router` v7 | Standart, lazy route, gələcəkdə SSR imkanı |
| Server state / HTTP cache | `@tanstack/react-query` | Loading/error/caching, pagination, invalidation |
| HTTP | `axios` | Mərkəzi instance, JWT interceptor, 401 idarəsi |
| Formlar | `react-hook-form` + `zod` + `@hookform/resolvers` | Tip-təhlükəsiz validasiya |
| Auth state | React Context + `localStorage` | Ayrıca state kitabxanası lazım deyil |
| UI / stil | `tailwindcss` v4 + öz komponentlərimiz | Unikal, "admin template" görünüşü olmayan dizayn |
| İkonlar | `lucide-react` | Yüngül, tree-shakable |
| Bildirişlər | `sonner` | Toast mesajları |
| i18n | `i18next` + `react-i18next` | Bütün UI mətnləri bir yerdə — gələcək dillər üçün hazır |
| Şrift | `@fontsource-variable/inter` | Lokal (offline) şrift, Azərbaycan hərflərini (ə, ğ, ı, ş) tam dəstəkləyir |

Global state kitabxanası (Redux/Zustand) **qoyulmur** — server state React Query-də, auth Context-də.

### Struktur

```
web/src/
  app/            → App, providers (QueryClient, Auth, i18n), router
  layouts/        → PublicLayout, AdminLayout
  components/ui/  → Button, Input, Select, Modal, Badge, Pagination, Spinner, EmptyState ...
  components/     → ProductCard, CategoryMenu, Breadcrumbs, SearchBar ...
  features/
    catalog/      → api.ts, hooks.ts, types.ts, components
    auth/         → AuthContext, ProtectedRoute, LoginPage
    admin/        → dashboard, categories, products (səhifələr + formalar)
    contact/
  pages/          → Home, Catalog, ProductDetails, About, Contact, NotFound
  services/       → apiClient.ts (axios instance, interceptors)
  i18n/           → az.json
  config/         → site.ts (brend adı, əlaqə məlumatları)
  utils/          → format (qiymət, tarix), slug
```

Admin bölməsi `/admin/*` altında **lazy-load** olunur — public istifadəçilər admin kodunu yükləmir.

### Vizual istiqamət

- Ağ, təmiz səthlər + tünd qrafit (`#1C1F24`) + **"təhlükəsizlik narıncısı"** aksent (`#F26B1D`) —
  hardware sektoruna uyğun, amma generic deyil.
- Böyük hero blok, kateqoriya kartları (şəkil + ad), "Seçilmiş məhsullar", endirim nişanları.
- Mobil-first: hamburger menyu, kataloqda filtr paneli mobilda "drawer" kimi açılır.
- Brend adı bir yerdən (`config/site.ts`) idarə olunur. İşçi ad: **"Usta Market"** (istədiyiniz vaxt dəyişilir).

## 8. Çoxdilliliyə hazırlıq (indi implement olunmur)

İndi:
- Bütün UI mətnləri `i18n/az.json`-dadır, komponentlərdə sabit mətn yoxdur.
- DB-də `Name`, `Description` sahələri **default dil** (az) dəyərləridir.
- Slug-lar dil-neytral generasiya olunur (ə→e, ı→i, ş→s ...).
- Qiymət/tarix formatı `Intl` API ilə mərkəzi `utils/format.ts`-dədir.

Gələcək miqrasiya yolu (ətraflı: `DATABASE.md` §6):
1. `languages` cədvəli (`code`, `is_default`, `is_active`).
2. `category_translations`, `product_translations` (`entity_id`, `language_code`, `name`, `description`, `slug`).
3. Mövcud sahələr default dil dəyəri kimi saxlanılır → **tərcümə yoxdursa fallback**.
4. API `Accept-Language` header və ya `?lang=` parametri ilə dili seçir.
5. Frontend: `/en/...` URL prefiksi + dil seçicisi + yeni `en.json`.

## 9. Gələcək modulların əlavə olunması

| Modul | Necə əlavə olunur |
|---|---|
| Səbət (Cart) | `Domain/Ordering/Cart`, anonim səbət localStorage-da, login sonrası DB-yə |
| Müştəri qeydiyyatı / profil | `Customer` rolu, `POST /api/auth/register`, `AppUser`-ə profil sahələri |
| Sifarişlər | `Order`, `OrderItem` (məhsul adı/qiyməti **snapshot** kimi saxlanılır) |
| Ödəniş | `IPaymentGateway` interfeysi Application-da, provider Infrastructure-da |
| Endirim / promo | `Promotion` entity, qiymət hesablaması bir `PricingService`-də |
| Rəylər | `ProductReview` (Customer-ə bağlı) |
| Anbar | İndiki `StockQuantity` → `InventoryMovement` cədvəli ilə genişlənir |
| Məhsul atributları/variantlar | `ProductAttribute`, `ProductVariant` cədvəlləri (MVP-də yoxdur) |

Hər modul eyni nümunəni izləyir: `Domain/<Module>`, `Application/<Module>`, `Infrastructure/Persistence/Configurations`, `Api/Controllers`.

## 10. Bilərəkdən MVP-yə daxil edilməyənlər

- Refresh token, email təsdiqi, parol bərpası
- Admin üçün tam istifadəçi idarəetməsi (admin seed ilə yaradılır; parol dəyişmə endpoint-i var)
- Məhsul variantları və dinamik atributlar
- Full-text axtarış (MVP-də `ILIKE`; sonra PostgreSQL `pg_trgm` / full-text index)
- Şəkil ölçüləndirmə/thumbnail generasiyası
- CDN, cache server (Redis), message queue
