# Usta Market — alət və xırdavat mağazası (MVP)

Kataloq saytı + admin panel. Ziyarətçi kateqoriyalara baxır, məhsul axtarır, filtrləyir və əlaqə formu ilə
müraciət göndərir; admin kateqoriya, məhsul, şəkil və mesajları idarə edir. Səbət və onlayn ödəniş MVP-də yoxdur —
sifariş telefon/email ilə qəbul olunur.

| Hissə | Texnologiya |
|---|---|
| Backend | ASP.NET Core 10 Web API, Clean Architecture (Domain / Application / Infrastructure / Api) |
| Baza | PostgreSQL 18, EF Core (snake_case), migration-lar |
| Auth | ASP.NET Identity + JWT, `Admin` rolu |
| Frontend | React 19 + Vite + TypeScript, Tailwind CSS v4, React Query, React Router, react-hook-form + zod |
| Dil | Çoxdilli: az (əsas) + en. UI — `web/src/i18n/locales/*.json`, API — `Resources/*.resx` |

Ətraflı: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) · [docs/DATABASE.md](docs/DATABASE.md) ·
[docs/API.md](docs/API.md) · [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md)

## Tələblər

- .NET SDK 10
- Node.js 22+ (24 LTS tövsiyə olunur)
- PostgreSQL 17 və ya 18 (`localhost:5432`)

## Lokal işə salma

### 1. PostgreSQL

PostgreSQL xidməti işləməlidir (`services.msc` → `postgresql-x64-18` → Start; daimi üçün Startup type: Automatic,
və ya `start-postgres.bat`-ı administrator kimi işə salın). Bazanı əl ilə yaratmaq lazım deyil — API ilk dəfə
işə düşəndə `ecommerce` bazasını migration-larla yaradır və nümunə kataloqu doldurur.

### 2. Sirlər (bir dəfə)

Sirlər git-ə düşmür, `dotnet user-secrets`-də saxlanılır:

```bash
cd src/ECommerce.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=ecommerce;Username=postgres;Password=<postgres parolu>"
dotnet user-secrets set "Jwt:SigningKey" "<ən azı 32 simvolluq təsadüfi sətir>"
```

### 3. Backend

```bash
dotnet run --project src/ECommerce.Api --launch-profile https
```

- API: https://localhost:7100 (http: 5100)
- Swagger: https://localhost:7100/swagger

### 4. Frontend

```bash
cd web
npm install
npm run dev
```

- Sayt: http://localhost:5173
- Admin panel: http://localhost:5173/admin

Vite `/api` və `/uploads` sorğularını API-yə yönləndirir (dev-də CORS problemi yoxdur).

### Admin girişi (yalnız development)

Development-də admin istifadəçisi `appsettings.Development.json`-dakı `Seed` bölməsindən yaradılır:

| Email | Parol |
|---|---|
| `admin@mail.com` | `admin` |

Bu sadə parolun keçməsi üçün **yalnız Development-də** `Identity:RelaxPasswordRules: true` qoyulub. Production-da
parol qaydaları tətbiq olunur (≥ 10 simvol, böyük/kiçik hərf, rəqəm) və seed default olaraq söndürülüb.
Admin paneldə **Hesab → Parolu dəyiş** ilə parolu dəyişmək olar (yeni parol həmişə güclü qaydalara tabedir).
Seeder admini yalnız **yoxdursa** yaradır — artıq mövcud olan hesabın parolunu appsettings dəyişmir.

## Testlər

```bash
# Unit testlər (PostgreSQL lazım deyil)
dotnet test --filter "Category!=Integration"

# Hamısı — lokal PostgreSQL lazımdır. Test bazası (ecommerce_test) hər run-da silinib yenidən yaradılır.
# Parol "postgres" deyilsə, connection string-i verin:
#   PowerShell: $env:ECOMMERCE_TEST_DB = "Host=localhost;Port=5432;Database=ecommerce_test;Username=postgres;Password=<parol>"
dotnet test
```

Frontend yoxlamaları:

```bash
cd web
npm run lint
npm run build   # tsc -b + vite build
```

## Funksionallıq

**Sayt**
- Ana səhifə: hero, kateqoriyalar, seçilmiş və endirimli məhsullar
- Kataloq (`/products`, `/categories/:slug`): axtarış, kateqoriya ağacı, qiymət aralığı, "stokda var", "endirimdə",
  sıralama, səhifələmə; filtrlər URL-də saxlanır, mobilda filtr paneli "drawer" kimi açılır
- Məhsul səhifəsi (`/products/:slug`): qalereya, endirim faizi, stok vəziyyəti, oxşar məhsullar
- Haqqımızda, Əlaqə (forma + rate limit), 404; hər səhifədə `<title>` / `meta description`

**Admin panel** (`/admin`)
- İcmal: statistika, son məhsullar
- Kateqoriyalar: ağac, sıralama, alt kateqoriya, şəkil, deaktiv etmə; alt kateqoriyası/məhsulu olan kateqoriya silinmir
- Məhsullar: filtrli siyahı, yaratma/redaktə, 10-a qədər şəkil (JPG/PNG/WEBP, ≤ 5 MB), əsas şəkil, sıralama
- Mesajlar: oxunmuş/oxunmamış, email ilə cavab, silmə
- Görünüş: saytın əsas rəngi (hazır rənglər və ya istənilən rəng, canlı önizləmə) — bazada saxlanılır və bütün
  ziyarətçilərə tətbiq olunur; bütün `brand-*` çalarları bir CSS dəyişənindən (`--brand`) hesablanır
- Hesab: parol dəyişmə

## Konfiqurasiya

| Nə | Harada |
|---|---|
| Brend adı, telefon, email | `web/src/config/site.ts` |
| Menyular (route + tərcümə açarı) | `web/src/config/navigation.ts` |
| UI mətnləri (slogan, ünvan, iş saatları daxil) | `web/src/i18n/locales/<dil>.json` |
| API xəta mesajları | `src/ECommerce.Api/Resources/SharedResource[.<dil>].resx` |
| Dəstəklənən dillər (API) | `appsettings.json → Localization:SupportedLanguages` (+ `DefaultLanguage`) |
| Sirlər (DB, JWT açarı) | user-secrets (lokal) / environment variables (server) — bax `docs/DEVELOPMENT.md` §3 |
| Yüklənən şəkillər | `src/ECommerce.Api/uploads/` (git-ə düşmür) |

## Production üçün qeydlər

- Frontend: `npm run build` → `web/dist` statik fayllardır (istənilən static hosting / nginx). SPA olduğu üçün
  bütün naməlum yollar `index.html`-ə yönləndirilməlidir; `/api` və `/uploads` API-yə proxy edilməlidir.
- Backend environment variables: `ConnectionStrings__Default`, `Jwt__SigningKey`, `Cors__AllowedOrigins__0`,
  `Database__ApplyMigrationsOnStartup` (və ya migration-ları ayrıca tətbiq edin).
- İlk admin: API-ni bir dəfə `Seed__Enabled=true`, `Seed__SampleCatalog=false`, `Seed__AdminEmail=...`,
  `Seed__AdminPassword=<güclü parol>` ilə işə salın, sonra bu dəyişənləri silin.
- `uploads/` qovluğu davamlı (persistent) diskdə olmalıdır və backup-a daxil edilməlidir.
