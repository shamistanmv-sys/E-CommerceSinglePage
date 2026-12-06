# Verilənlər bazası

> Status: **MVP-də implementasiya olunub** (PostgreSQL 18, migration-lar: `InitialCreate`, `AddSiteSettings`)
>
> `site_settings` (`key` PK, `value`, `updated_at`) — sayt ayarları açar/dəyər şəklində (hazırda `theme.brandColor`).
> Yeni ayar əlavə etmək migration tələb etmir.

## 1. SQL Server, yoxsa PostgreSQL?

| Meyar | SQL Server | PostgreSQL |
|---|---|---|
| Lisenziya | Express pulsuzdur, amma 10 GB/DB limiti var; Standard — pullu (core əsaslı) | Tam pulsuz, açıq mənbə, limit yoxdur |
| Hostinq xərci | Managed (Azure SQL) nisbətən baha; Linux VPS-də Express limitli | Hər VPS-də pulsuz; managed variantlar ucuz (DigitalOcean, Neon, Supabase, AWS RDS) |
| İnkişaf xərci | Windows-da rahat (LocalDB) | Windows/Linux/Mac-da eyni; installer və ya Docker |
| EF Core uyğunluğu | Birinci dərəcəli (Microsoft) | Npgsql provider — rəsmi tövsiyə olunan, çox yetkin, EF Core ilə eyni versiya ritmində |
| Gələcək imkanlar | Güclü | `jsonb` (məhsul atributları üçün ideal), `pg_trgm` (fuzzy axtarış), full-text search, `citext` |
| Baxım | Windows mərkəzli ekosistem | Linux mərkəzli, Docker ilə çox sadə |

**Qərar: PostgreSQL.**

Sadə izah: Pulsuzdur, limiti yoxdur, ucuz hostinqdə işləyir və e-commerce üçün gələcəkdə ən lazımlı
imkanları (məhsul atributları üçün `jsonb`, yazı səhvlərinə dözümlü axtarış üçün `pg_trgm`) daxilində var.
EF Core dəstəyi SQL Server qədər etibarlıdır. Yalnız **bir** provider implement olunur.

Provider yalnız `ECommerce.Infrastructure` layihəsində qeydiyyatdan keçir; Domain və Application
PostgreSQL-dən asılı deyil.

## 2. Konvensiyalar

- Cədvəl və sütun adları: `snake_case` (`EFCore.NamingConventions`).
- Primary key: `uuid`, tətbiq tərəfində `Guid.CreateVersion7()` ilə — zamana görə sıralanan, index üçün
  əlverişli və URL-də təxmin olunmayan ID.
- Pul: `numeric(18,2)`. Valyuta MVP-də bir dənədir (**AZN**, konfiqurasiyadan).
- Zaman: `timestamptz`, həmişə UTC (`TimeProvider` vasitəsilə).
- Hər əsas entity-də `created_at`, `updated_at` — `SaveChanges` zamanı avtomatik doldurulur.
- Konfiqurasiyalar `IEntityTypeConfiguration<T>` class-larındadır (Fluent API), atributlarda yox.

## 3. ER diaqramı (MVP)

```
┌──────────────────────┐
│ categories           │◄──────┐ parent_id (self-reference, nullable)
│──────────────────────│───────┘
│ id            uuid PK│
│ parent_id     uuid FK│ NULL = kök kateqoriya
│ name          text   │
│ slug          text UQ│
│ description   text   │
│ image_key     text   │ nullable
│ sort_order    int    │
│ is_active     bool   │
│ created_at / updated_at
└─────────┬────────────┘
          │ 1
          │
          │ N
┌─────────▼────────────┐           ┌───────────────────────┐
│ products             │ 1       N │ product_images        │
│──────────────────────│──────────►│───────────────────────│
│ id            uuid PK│           │ id           uuid PK  │
│ category_id   uuid FK│           │ product_id   uuid FK  │ ON DELETE CASCADE
│ name          text   │           │ storage_key  text     │
│ slug          text UQ│           │ alt_text     text     │
│ sku           text UQ│           │ sort_order   int      │
│ short_description    │           │ is_main      bool     │
│ description   text   │           │ created_at            │
│ price     numeric    │           └───────────────────────┘
│ discount_price numeric NULL
│ stock_quantity int   │
│ is_active     bool   │
│ is_featured   bool   │
│ created_at / updated_at
└──────────────────────┘

┌──────────────────────┐   ┌───────────────────┐
│ contact_messages     │   │ Identity cədvəlləri│
│──────────────────────│   │ users, roles,      │
│ id, name, email,     │   │ user_roles, ...    │
│ phone, subject,      │   │ (AppUser: Guid PK, │
│ message, is_read,    │   │  full_name)        │
│ created_at           │   └───────────────────┘
└──────────────────────┘
```

## 4. Entity-lər və qaydalar

### Category
- Self-referencing `ParentId` (adjacency list) — **praktik olaraq limitsiz dərinlik**.
- `slug` unikal; addan avtomatik generasiya olunur (Azərbaycan hərfləri transliterasiya olunur:
  ə→e, ı→i, ö→o, ü→u, ş→s, ç→c, ğ→g), admin dəyişə bilər.
- `sort_order` — eyni valideyn altındakı bacı kateqoriyaların sırası.
- Dövr (cycle) qadağandır: kateqoriya özünün və ya öz alt kateqoriyasının alt kateqoriyası ola bilməz
  (Application servisində yoxlanılır).
- **Silmə:** alt kateqoriyası və ya məhsulu varsa → `409 Conflict`; əvəzində `is_active = false` tövsiyə olunur.
- Deaktiv kateqoriya və onun bütün alt ağacı public saytda görünmür.
- FK `parent_id` → `ON DELETE RESTRICT`.

**Ağac necə oxunur?** Kateqoriyaların sayı azdır (yüzlərlə), ona görə bütün siyahı bir sorğu ilə
yüklənir və ağac yaddaşda qurulur (qısa müddətli `IMemoryCache` ilə, dəyişiklikdə sıfırlanır).
"Bu kateqoriya + bütün alt kateqoriyaların məhsulları" filtri də bu ağacdan alınan ID siyahısı ilə
işləyir. Rekursiv CTE və ya `ltree` lazım olsa sonra əlavə edilə bilər.

### Product
- `category_id` → `ON DELETE RESTRICT` (məhsulu olan kateqoriya silinmir).
- `sku` və `slug` unikal.
- `discount_price` nullable; varsa `0 < discount_price < price` (DB `CHECK` constraint + validasiya).
- `price >= 0`, `stock_quantity >= 0` (CHECK constraint).
- **Silmə:** MVP-də sifariş olmadığı üçün hard delete (şəkil faylları da silinir). Gizlətmək üçün
  `is_active = false`. Sifariş modulu gələndə sifarişlər məhsul məlumatını **snapshot** kimi saxlayacaq.

### ProductImage
- Hər məhsulun bir `is_main` şəkli var (ilk yüklənən avtomatik əsas olur).
- `storage_key` — nisbi yol (`products/{productId}/{guid}.webp`). Tam URL API tərəfindən `IFileStorage`
  ilə qurulur, ona görə saxlama yeri dəyişəndə DB dəyişmir.

### ContactMessage
- "Bizimlə əlaqə" formasından gələn mesajlar; admin paneldə oxunur.

### AppUser (Identity)
- `IdentityUser<Guid>` + `FullName`. Rollar: `Admin` (gələcəkdə `Customer`).

## 5. İndekslər

| Cədvəl | İndeks |
|---|---|
| categories | `UNIQUE(slug)`, `(parent_id, sort_order)` |
| products | `UNIQUE(slug)`, `UNIQUE(sku)`, `(category_id)`, `(is_active, is_featured)`, `(created_at)` |
| product_images | `(product_id, sort_order)` |

Axtarış MVP-də `ILIKE '%...%'` (ad və SKU üzrə). Məhsul sayı minlərlə olanda `pg_trgm` GIN indeksi əlavə olunur.

## 6. Çoxdillilik (tərcümə cədvəlləri)

Migration: `AddCatalogTranslations`.

```
category_translations(category_id FK → categories ON DELETE CASCADE, language varchar(10),
                      name varchar(150) NOT NULL, description varchar(2000),
                      PK(category_id, language))

product_translations(product_id FK → products ON DELETE CASCADE, language varchar(10),
                     name varchar(200) NOT NULL, short_description varchar(500), description varchar(10000),
                     PK(product_id, language))
```

- Əsas cədvəllərdəki `name/description` — **default dil** (`az`) dəyəri; tərcümə cədvəllərində yalnız
  **digər** dillər saxlanılır. Data migration lazım olmadı.
- Sorğular `COALESCE(tərcümə, default)` məntiqi ilə işləyir (EF projection-da, SQL-ə çevrilir).
- Dillərin siyahısı DB-də deyil, konfiqurasiyadadır (`Localization:SupportedLanguages`) — validator
  yalnız dəstəklənən, default olmayan dilləri qəbul edir. Yeni dil üçün migration lazım deyil.
- Slug dil-neytraldır (hər dil üçün ayrı slug yoxdur) — gələcəkdə lazım olsa `slug` sütunu əlavə olunur.

## 6.1 Baxış sayğacı

Migration: `AddProductViews`.

```
products.view_count int NOT NULL DEFAULT 0        -- hazır say (oxuma üçün, COUNT yoxdur)

product_views(product_id FK → products ON DELETE CASCADE, visitor_hash bytea(32), created_at,
              PK(product_id, visitor_hash))        -- unikallıq qaydası: bir IP = bir baxış
```

- `view_count` yalnız fon xidmətinin SQL-i ilə artırılır (EF məhsulu yeniləyəndə bu sütunu yazmır).
- `product_views` məhsul × unikal ziyarətçi qədər böyüyür; PK həm unikallıq, həm də indeksdir.
  Çox böyüyərsə köhnə sətirləri silmək olar (say `products`-də qalır), amma onda həmin IP-lər yenidən sayılar.

## 7. Migrations və seed

- Migration-lar: `src/ECommerce.Infrastructure/Persistence/Migrations`.
- Yaratmaq: `dotnet ef migrations add <Name> -p src/ECommerce.Infrastructure -s src/ECommerce.Api`
- Tətbiq etmək: `dotnet ef database update -p src/ECommerce.Infrastructure -s src/ECommerce.Api`
- Development-də rahatlıq üçün: `Database:ApplyMigrationsOnStartup = true` (yalnız Development-də default).
- **Seed** (`DataSeeder`, idempotent — təkrar işləsə dublikat yaratmır), `Seed:Enabled = true` olduqda:
  - `Admin` rolu
  - Admin istifadəçi — email və parol **konfiqurasiyadan** (`Seed:AdminEmail`, `Seed:AdminPassword`);
    parol verilməyibsə admin yaradılmır və log-da xəbərdarlıq yazılır.
  - "Xırdavat" kök kateqoriyası + alt kateqoriyalar: Elektrik avadanlıqları, Əl alətləri, Aksesuarlar, Digər məhsullar
  - 10–12 nümunə məhsul (bir neçəsi endirimli və "seçilmiş")
- Production-da `Seed:Enabled = false` və demo parol istifadə olunmur.
