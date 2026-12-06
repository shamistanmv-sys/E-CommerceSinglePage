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
| Çoxdillilik | az (aktiv) + en, ru (hazır, `meta.enabled` ilə açılır). UI → i18n JSON, API mesajları → resx, kataloq məzmunu → DB translation cədvəlləri (fallback default dilə) |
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

Application layihəsinin **daxilində** kod texniki rola görə qovluqlara bölünür, hər qovluğun içində
isə modul (feature) alt-qovluqları var. **Hər fayl = bir tip.**

```
Application/
  Dtos/<Modul>/          → request/response record-ları (CategoryTreeDto, UpsertProductRequest, ...)
  Interfaces/            → servis kontraktları (ICategoryService, IAuthService, ...)
  Services/              → interfeyslərin implementasiyası (internal)
  Validators/<Modul>/    → FluentValidation qaydaları
  Models/Catalog/        → daxili modellər (CategoryTreeSnapshot)
  Constants/             → API kontraktının sabitləri (ProductSort, Roles) — mətn yox
  Common/                → Exceptions, Options, Files, Models (PagedResult), Validation
```

Yeni modul (məs. `Orders`) = `Dtos/Orders`, `Interfaces/IOrderService.cs`, `Services/OrderService.cs`,
`Validators/Orders` — mövcud kodu dəyişmədən.

### Mətnlər və dillər (lokalizasiya)

- **Application/Infrastructure heç bir istifadəçi mətni saxlamır** — yalnız açar (key) atır:
  `throw new ConflictException("Category.HasChildren")`, validatorlarda `.WithErrorCode("Product.NameRequired")`.
- Açarı mətnə çevirən tək yer — `Api/Infrastructure/GlobalExceptionHandler` (+ `IMessageLocalizer`).
- Mətnlər: `Api/Resources/SharedResource.resx` (az, əsas) və `SharedResource.en.resx`. `{MaxLength}` kimi
  placeholder-lər avtomatik doldurulur.
- Dil `Accept-Language` header-indən seçilir (frontend aktiv dili göndərir); dəstəklənən dillər
  `appsettings.json → Localization:SupportedLanguages`.
- Yeni dil (backend): `.resx`-i kopyala → tərcümə et → `SupportedLanguages`-a əlavə et. Kod dəyişmir.
- Kateqoriya/məhsul mətnlərinin tərcüməsi DB-dədir — bax §8.
  `TranslationResourcesTests` bütün dillərdə açarların eyni olduğunu yoxlayır.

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
9. **Sorğular həcm böyüyəndə də sürətli qalmalıdır.** Hər siyahı sorğusu bir indeksə uyğun yazılır
   (DATABASE.md §5). Az dəyişən məlumat (kateqoriya ağacı, kateqoriya üzrə məhsul sayları) yaddaşda
   keşlənir və dəyişəndə sıfırlanır. `COUNT(*)` yalnız həqiqətən lazım olanda işləyir. Kiçik, həcmi
   məhdud kolleksiyalar (şəkillər, tərcümələr) bir sorğuda yüklənir (`QuerySplittingBehavior.SingleQuery`).
   Yeni sorğu əlavə edəndə onun `EXPLAIN`-i böyük test məlumatı üzərində yoxlanılır (DATABASE.md §5.1).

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
  i18n/locales/   → az.json, en.json (dillər avtomatik tapılır)
  config/         → site.ts (brend adı, telefon, email), navigation.ts (menyular: route + tərcümə açarı)
  utils/          → format (qiymət, tarix), slug
```

Admin bölməsi `/admin/*` altında **lazy-load** olunur — public istifadəçilər admin kodunu yükləmir.

### Vizual istiqamət

- Ağ, təmiz səthlər + tünd qrafit (`#1C1F24`) + **"təhlükəsizlik narıncısı"** aksent (`#F26B1D`) —
  hardware sektoruna uyğun, amma generic deyil.
- Böyük hero blok, kateqoriya kartları (şəkil + ad), "Seçilmiş məhsullar", endirim nişanları.
- Mobil-first: hamburger menyu, kataloqda filtr paneli mobilda "drawer" kimi açılır.
- Brend adı bir yerdən (`config/site.ts`) idarə olunur. İşçi ad: **"Usta Market"** (istədiyiniz vaxt dəyişilir).

## 8. Çoxdillilik

Üç qat mətn var, hamısı çoxdillidir:

| Mətn | Harada saxlanılır |
|---|---|
| UI (menyular, düymələr, slogan, ünvan...) | `web/src/i18n/locales/<dil>.json` |
| API xəta mesajları | `Api/Resources/SharedResource[.<dil>].resx` |
| Kataloq məzmunu (kateqoriya/məhsul adı və təsviri) | DB: əsas sütunlar + `category_translations`, `product_translations` |

**DB məzmunu:**
- `categories.name/description`, `products.name/short_description/description` — **default dil** (az) mətni.
- Digər dillər ayrıca cədvəldə: bir sətir = (entity, dil). PK `(category_id, language)` /
  `(product_id, language)`, entity silinəndə tərcümələr də silinir (cascade).
- Tərcümə yoxdursa (və ya bir sahəsi boşdursa) **default dil mətni göstərilir** (fallback).
- Oxuma: `ICurrentLanguage` (API-də `Accept-Language`-dan) → servislər dilə görə mətn seçir. Məhsul
  siyahısında seçim SQL-də olur (ada görə sıralama da tərcüməyə görədir); axtarış bütün dillərdə işləyir.
  Kateqoriya ağacı keşdə bütün dillərlə saxlanılır.
- Admin həmişə default dil məlumatı ilə işləyir; formalarda hər əlavə dil üçün "Digər dillər" bölməsi var.
  `Translations: null` göndərilsə mövcud tərcümələr toxunulmaz qalır, siyahı göndərilsə onları əvəz edir.
- Slug və SKU dil-neytraldır (bir məhsul = bir URL).

**Planlaşdırılan dillər:** az (əsas), en, ru. Hamısının faylları hazırdır; hazırda yalnız **az** aktivdir.

**Dili açmaq / bağlamaq** — `web/src/i18n/locales/<dil>.json → meta.enabled` (`true` / `false`).
Bağlı dil UI-da görünmür (dil seçicisi, admin formalarındakı tərcümə bölməsi). Tək aktiv dil olanda həmin
dilin bayrağı kliklənməyən göstərici kimi görünür; ikinci dil aktiv olan kimi seçiciyə çevrilir. Dil seçicisi mətn yox, bayraq göstərir (`web/src/i18n/flags/<dil>.svg`;
ad yalnız tooltip və ekran oxuyucu üçündür).

**Yeni dil əlavə etmək (kod dəyişmir):**
1. `web/src/i18n/locales/<dil>.json` (`meta.name`, `meta.locale`, `meta.enabled` ilə) + `flags/<dil>.svg`.
2. `Api/Resources/SharedResource.<dil>.resx` (`TranslationResourcesTests`-ə dil kodunu əlavə et).
3. `appsettings.json → Localization:SupportedLanguages`-a dil kodunu əlavə et.

Migration lazım deyil — tərcümə cədvəlləri istənilən sayda dili saxlayır.

### Məhsul baxış sayğacı

Məhsul kartında və səhifəsində göz ikonu + baxış sayı. **Eyni IP sayı ikinci dəfə artırmır.**

```
Məhsul səhifəsi açılır
  → POST /api/products/{id}/views        (cavab dərhal 202, DB gözlənilmir)
  → ProductViewTracker: IP → HMAC-SHA256 hash; son 6 saatda görülübsə — dayan
  → yaddaşdakı növbə (bounded Channel, 10 000)
  → ProductViewFlushService (fon, 5 saniyədən bir, 500-lük paketlər, BİR SQL):
       INSERT INTO product_views ... ON CONFLICT DO NOTHING
       UPDATE products SET view_count = view_count + <yalnız yeni sətirlər>
```

Performans qərarları (sayt böyüyəndə çökməsin, ləngiməsin):
- **Oxuma pulsuzdur:** say `products.view_count` sütunundadır — siyahılarda `COUNT`/`JOIN` yoxdur.
- **Yazma sorğunu ləngitmir:** endpoint DB-yə toxunmur, yalnız növbəyə yazır (~ms).
- **DB yükü paketlənir:** minlərlə baxış = bir neçə SQL; `view_count` atomik artırılır (yarış yoxdur).
- **Yaddaş məhduddur:** növbə dolarsa yeni baxışlar atılır (sayt yox, sayğac "itirir");
  "son görülənlər" keşi ölçü limitlidir (100 000).
- **Sayğac saytı sala bilməz:** flush xətası yalnız log-a yazılır.
- **Qoruma:** endpoint-də rate limit (60/dəq/IP), bot User-Agent-ləri sayılmır.

Unikallıq: `product_views` PK `(product_id, visitor_hash)`. IP özü saxlanmır — yalnız gizli açarla
hash (`ProductViews:HashKey`; boşdursa `Jwt:SigningKey`-dən törədilir; dəyişsə hamı "yeni" sayılır).

**Reverse proxy:** real IP `X-Forwarded-For`-dan yalnız etibarlı proxy-dən oxunur (loopback + 
`ReverseProxy:KnownProxies`). nginx başqa maşındadırsa, onun IP-sini bura əlavə etmək **mütləqdir**,
əks halda bütün ziyarətçilər proxy-nin bir IP-si kimi görünər. Dev-də Vite proxy `xfwd: true` ilə göndərir.

Qeyd: eyni NAT/ofis şəbəkəsindəki bir neçə nəfər bir IP-dir — tələbə uyğun olaraq bir baxış sayılır.
Proses qəfil dayanarsa, son ~5 saniyənin baxışları itə bilər (sayğac üçün məqbuldur).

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
