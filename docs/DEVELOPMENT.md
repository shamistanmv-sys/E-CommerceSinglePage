# İnkişaf təlimatı və plan

> Status: **MVP hazırdır** (7 günlük plan tamamlanıb). Lokal işə salma əmrləri: [README.md](../README.md).

## 1. Tələb olunan alətlər

| Alət | Versiya | Qeyd |
|---|---|---|
| .NET SDK | 10.0.x | |
| Node.js | 24 LTS (və ya 22 LTS) | https://nodejs.org |
| PostgreSQL | 17 və ya 18 | https://www.postgresql.org/download/windows/ — Windows xidməti `postgresql-x64-18` |
| Git | — | Opsional, amma tövsiyə olunur (`.gitignore` hazırdır) |
| `dotnet-ef` | layihə ilə | Lokal tool manifest ilə (`dotnet tool restore`) |

## 2. Qovluq strukturu

```
E-CommerceSinglePage/
├── E-CommerceSinglePage.sln
├── README.md
├── start-postgres.bat               # PostgreSQL xidmətini başladır (administrator kimi)
├── .config/dotnet-tools.json        # dotnet-ef
├── .gitignore / .editorconfig
├── docs/
│   ├── ARCHITECTURE.md  DATABASE.md  API.md  DEVELOPMENT.md
├── src/
│   ├── ECommerce.Domain/
│   │   ├── Common/                  # BaseEntity, IAuditable
│   │   ├── Catalog/                 # Category, Product, ProductImage
│   │   └── Contact/                 # ContactMessage
│   ├── ECommerce.Application/
│   │   ├── Common/                  # PagedResult, exceptions (NotFound, Conflict), IApplicationDbContext,
│   │   │                            # IFileStorage, ICurrentUser, SlugGenerator, validation
│   │   ├── Catalog/
│   │   │   ├── Categories/          # ICategoryService, CategoryService, DTOs, validators
│   │   │   └── Products/            # IProductService, ProductService, ProductImageService, DTOs, validators
│   │   ├── Identity/                # IAuthService, LoginRequest, AuthResponse
│   │   ├── Contact/
│   │   ├── Dashboard/
│   │   └── DependencyInjection.cs
│   ├── ECommerce.Infrastructure/
│   │   ├── Persistence/             # AppDbContext, Configurations/, Migrations/, DataSeeder
│   │   ├── Identity/                # AppUser, AuthService, JwtTokenGenerator, JwtOptions
│   │   ├── Storage/                 # LocalFileStorage, StorageOptions
│   │   └── DependencyInjection.cs
│   └── ECommerce.Api/
│       ├── Controllers/             # Public: Categories, Products, Contact, Auth
│       │   └── Admin/               # AdminCategories, AdminProducts, AdminProductImages, ...
│       ├── Infrastructure/          # GlobalExceptionHandler, Swagger config, CurrentUser
│       ├── Program.cs
│       ├── appsettings.json / appsettings.Development.json   # sirr YOXDUR
│       └── uploads/                 # lokal şəkillər (git-ə düşmür)
├── tests/
│   └── ECommerce.Tests/             # unit (slug, kateqoriya dövrü, validatorlar)
│                                    # + integration (WebApplicationFactory, ayrıca test DB)
└── web/                             # React + Vite + TS (struktur: ARCHITECTURE.md §7)
```

## 3. Konfiqurasiya və sirlər

`appsettings.json`-da yalnız sirr olmayan default-lar olur. Sirlər:

| Açar | Lokal (user-secrets) | Server (env var) |
|---|---|---|
| `ConnectionStrings:Default` | ✅ | `ConnectionStrings__Default` |
| `Jwt:SigningKey` (min. 32 simvol) | ✅ | `Jwt__SigningKey` |
| `Seed:AdminEmail`, `Seed:AdminPassword` | `appsettings.Development.json` (yalnız dev: `admin@mail.com` / `admin`) | yalnız ilk admin üçün bir dəfə (README → Production) |
| `Identity:RelaxPasswordRules` | `appsettings.Development.json`: `true` | qoyulmur (default `false`) |

Digər parametrlər: `Jwt:Issuer`, `Jwt:Audience`, `Jwt:AccessTokenMinutes`, `Cors:AllowedOrigins`,
`Storage:Local:RootPath`, `Storage:MaxFileSizeBytes`, `Catalog:Currency`.

## 4. Lokal portlar

| Xidmət | URL |
|---|---|
| API | `https://localhost:7100` (http: 5100) |
| Swagger | `https://localhost:7100/swagger` |
| Sayt | `http://localhost:5173` |
| Admin panel | `http://localhost:5173/admin` |

Vite dev server `/api` və `/uploads` sorğularını API-yə **proxy** edir (dev-də CORS problemi olmur);
CORS siyasəti yenə də konfiqurasiya olunur (production və birbaşa çağırışlar üçün).

## 5. Bir həftəlik plan

| Gün | İş | Nəticə |
|---|---|---|
| **1** | Solution + 4 backend layihəsi + test layihəsi; Domain entity-ləri; `AppDbContext`, Fluent konfiqurasiyalar; PostgreSQL; ilk migration; Serilog, ProblemDetails, Swagger, CORS; seed | API işə düşür, DB yaranır, seed data var, Swagger açılır |
| **2** | Kateqoriya servisi (ağac, slug, dövr yoxlaması, sıralama, silmə qaydaları); məhsul servisi (CRUD, filtr, axtarış, sıralama, səhifələmə); public endpoint-lər; validatorlar; unit testlər | Bütün public API Swagger-dən işləyir |
| **3** | Identity + JWT + login/me/change-password; rate limit; Admin policy; admin endpoint-ləri; şəkil yükləmə (`IFileStorage`, validasiya); dashboard; əlaqə formu; integration testlər (401/403) | Backend funksional olaraq tamamdır |
| **4** | Vite + React + TS layihəsi; Tailwind, router, React Query, axios client, i18n; dizayn sistemi (UI komponentləri); AuthContext, login səhifəsi, ProtectedRoute; AdminLayout + Dashboard | Admin-ə login olmaq olur |
| **5** | Admin: kateqoriya idarəsi (ağac, yaratma/redaktə, alt kateqoriya, sıra, deaktiv); məhsul siyahısı + forma + şəkil menecmenti (drag/upload, əsas şəkil); əlaqə mesajları | Admin paneli tamamdır |
| **6** | Public sayt: Header (kateqoriya menyusu, axtarış), Home (hero, kateqoriyalar, seçilmiş məhsullar), Kataloq (filtr, sıralama, pagination, mobil drawer), Məhsul detalı (qalereya), Haqqımızda, Əlaqə, Footer, 404; SEO meta | Public sayt tamamdır |
| **7** | End-to-end yoxlama (Definition of Done siyahısı), responsive test, kritik bug-lar; `README.md` və bütün `docs/` yekunlaşdırılır; təmiz DB ilə sıfırdan işə salma testi | **MVP təhvil** |

Hər gün sonunda işləyən vəziyyət olacaq (layihə "yarımçıq" halda qalmır).

## 6. Kod qaydaları

- Bütün identifikatorlar (class, method, property, variable) — **ingilis dilində**.
- Kod şərhləri — ingilis dilində; yalnız lazım olanda.
- UI mətnləri — `web/src/i18n/locales/<dil>.json`; API mesajları — `src/ECommerce.Api/Resources/SharedResource[.<dil>].resx`.
  Kodda istifadəçi mətni yazılmır, yalnız açar (`t('nav.home')`, `"Product.SkuTaken"`).
- Backend: `nullable` aktiv, `TreatWarningsAsErrors` əsas layihələrdə, async metodlar `CancellationToken` qəbul edir.
- Frontend: `strict` TypeScript, ESLint (Vite şablonu ilə gələn konfiqurasiya).

## 7. Testləmə strategiyası

- **Unit:** slug generator (Azərbaycan hərfləri), kateqoriya dövr yoxlaması, endirim qiyməti qaydası, validatorlar.
- **Integration:** `WebApplicationFactory` + ayrıca lokal test bazası (`ecommerce_test`):
  login, admin endpoint-lərinə tokensiz (401) və admin olmayan (403) giriş, kateqoriya/məhsul CRUD,
  şəkil yükləmə validasiyası.
- **Manual / E2E:** Definition of Done siyahısı brauzerdə, mobil ölçülərdə (DevTools) yoxlanılır.

### Testləri işə salmaq

```bash
# Yalnız unit testlər (PostgreSQL lazım deyil)
dotnet test --filter "Category!=Integration"

# Hamısı (unit + integration) — lokal PostgreSQL lazımdır
dotnet test
```

Integration testlər (`tests/ECommerce.Tests/Integration`) API-ni yaddaşda (`WebApplicationFactory`) real
PostgreSQL bazası ilə işə salır:

- Connection string: `ECOMMERCE_TEST_DB` environment variable-ı; verilməyibsə
  `Host=localhost;Port=5432;Database=ecommerce_test;Username=postgres;Password=postgres`.
- Hər test run-ın əvvəlində baza **silinib migration-larla yenidən yaradılır** — ona görə bazanın adında
  mütləq `test` sözü olmalıdır (əks halda testlər bazaya toxunmadan dayanır).
- Seed: test admini, adi (admin olmayan) istifadəçi və nümunə kataloq. Yüklənən şəkillər müvəqqəti qovluğa yazılır.
- Yoxlananlar: login/me/change-password, bütün `/api/admin/*` endpoint-ləri üçün 401 (tokensiz) və 403 (admin deyil),
  kateqoriya/məhsul CRUD və silmə qaydaları (409), şəkil yükləmə (415 / 413 / 404), public kataloq, əlaqə formu.
