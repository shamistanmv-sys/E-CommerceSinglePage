using ECommerce.Application.Constants;
using ECommerce.Domain.Catalog;
using ECommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ECommerce.Infrastructure.Persistence;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Run the seeder at startup. Keep false in production.</summary>
    public bool Enabled { get; set; }

    /// <summary>Insert demo categories and products when the catalog is empty.</summary>
    public bool SampleCatalog { get; set; } = true;

    public string? AdminEmail { get; set; }
    public string? AdminPassword { get; set; }
    public string AdminFullName { get; set; } = "Administrator";
}

/// <summary>Idempotent seeder: running it repeatedly never creates duplicates.</summary>
public sealed class DataSeeder(
    AppDbContext db,
    UserManager<AppUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IOptions<SeedOptions> options,
    ILogger<DataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled)
            return;

        await SeedRolesAsync();
        await SeedAdminAsync(settings);

        if (settings.SampleCatalog)
            await SeedCatalogAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.CreateVersion7() });
        }
    }

    private async Task SeedAdminAsync(SeedOptions settings)
    {
        if (string.IsNullOrWhiteSpace(settings.AdminEmail) || string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            logger.LogWarning(
                "Admin user was not seeded: set Seed:AdminEmail and Seed:AdminPassword (user-secrets or environment variables).");
            return;
        }

        var existing = await userManager.FindByEmailAsync(settings.AdminEmail);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, Roles.Admin))
                await userManager.AddToRoleAsync(existing, Roles.Admin);
            return;
        }

        var admin = new AppUser
        {
            UserName = settings.AdminEmail,
            Email = settings.AdminEmail,
            EmailConfirmed = true,
            FullName = settings.AdminFullName,
        };

        var result = await userManager.CreateAsync(admin, settings.AdminPassword);
        if (!result.Succeeded)
        {
            logger.LogError("Admin user could not be created: {Errors}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(admin, Roles.Admin);
        logger.LogInformation("Admin user {Email} created", settings.AdminEmail);
    }

    private async Task SeedCatalogAsync(CancellationToken cancellationToken)
    {
        if (await db.Categories.AnyAsync(cancellationToken))
            return;

        var hardware = NewCategory("Xırdavat", "xirdavat", null, 0,
            "Tikinti, təmir və məişət üçün alətlər, elektrik avadanlıqları və aksesuarlar.");
        var electrical = NewCategory("Elektrik avadanlıqları", "elektrik-avadanliqlari", hardware.Id, 0,
            "Elektrik alətləri, uzadıcılar, işıqlandırma və elektrik montaj məhsulları.");
        var handTools = NewCategory("Əl alətləri", "el-aletleri", hardware.Id, 1,
            "Çəkiclər, açarlar, kəlbətinlər, tornavidalar və ölçü alətləri.");
        var socketSets = NewCategory("Açar dəstləri", "acar-destleri", handTools.Id, 0,
            "Peşəkar və məişət istifadəsi üçün açar dəstləri.");
        var accessories = NewCategory("Aksesuarlar", "aksesuarlar", hardware.Id, 2,
            "Burğular, kəsmə diskləri, bitlər və digər sərf materialları.");
        var other = NewCategory("Digər məhsullar", "diger-mehsullar", hardware.Id, 3,
            "İş geyimləri, qoruyucu vasitələr, germetiklər və digər məhsullar.");

        db.Categories.AddRange(hardware, electrical, handTools, socketSets, accessories, other);

        db.Products.AddRange(
            NewProduct(electrical, "Akkumulyatorlu drel-şurupburan 18V", "DRL-18V-001", 189m, 159m, 25, true,
                "2 akkumulyator, sürətli şarj cihazı və plastik çanta ilə.",
                "Kompakt və güclü 18V drel-şurupburan. 2 sürət rejimi, 21+1 fırlanma momenti tənzimləməsi, LED işıq. " +
                "Taxta, metal və plastik üzərində deşmə və vintləmə işləri üçün idealdır."),
            NewProduct(electrical, "Bucaq daşlama maşını 125 mm, 900W", "GRN-125-900", 115m, null, 14, true,
                "Metal kəsmə və cilalama üçün etibarlı bolqarka.",
                "900W mühərrik, 11 000 dövr/dəq, yan dəstək və qoruyucu qapaq. Diskin tez dəyişdirilməsi üçün mil kilidi."),
            NewProduct(electrical, "Elektrik perforator 800W SDS-Plus", "PRF-800-SDS", 245m, 219m, 8, false,
                "Beton və kərpicdə deşmə və yonma üçün.",
                "3 iş rejimi: deşmə, zərbə ilə deşmə, yonma. Zərbə enerjisi 2.8 J. Komplektdə 3 burğu və 2 kəski."),
            NewProduct(electrical, "Uzadıcı 5 yuvalı, 3 m, torpaqlı", "EXT-5S-3M", 18.5m, null, 120, false,
                "Açar-söndürəni və uşaq qoruyucusu ilə.",
                "Maksimal yük 3500W. Torpaqlama kontaktlı yuvalar, odadavamlı korpus, 3 metr kabel."),
            NewProduct(electrical, "LED projektor 50W, IP65", "LED-PRJ-50W", 32m, null, 40, true,
                "Həyət, anbar və tikinti sahələri üçün.",
                "4500 lümen, soyuq ağ işıq (6500K), suya və toza davamlı IP65 korpus, alüminium radiator."),
            NewProduct(socketSets, "Açar dəsti 1/4\" və 1/2\", 94 hissəli", "SKT-SET-94", 129m, 109m, 10, true,
                "Xrom-vanadium poladdan, möhkəm çantada.",
                "Cırcırlı açarlar, başlıqlar 4–32 mm, uzadıcılar, kardan oynaq və bit dəsti. Avtomobil və məişət təmiri üçün."),
            NewProduct(handTools, "Çəkic 500 q, fiberqlas dəstəkli", "HMR-500-FG", 16.9m, null, 60, false,
                "Titrəməni azaldan rezin tutacaq.",
                "Döymə polad baş, sınmayan fiberqlas dəstək, ergonomik tutacaq."),
            NewProduct(handTools, "Ölçü lenti (ruletka) 5 m", "TPM-5M", 7.5m, null, 200, false,
                "Avtomatik kilid və maqnitli uc.",
                "25 mm enində polad lent, zərbəyə davamlı rezin korpus, kəmər klipsi."),
            NewProduct(handTools, "Universal kəlbətin 200 mm", "PLR-200-UNI", 12.4m, null, 45, false,
                "Kəsmə, tutma və bükmə üçün.",
                "CrV poladdan, izolyasiyalı iki komponentli dəstək."),
            NewProduct(handTools, "Tornavida dəsti, 12 hissəli", "SCR-SET-12", 24.9m, 19.9m, 0, false,
                "Düz, xaçvari və torx uclar.",
                "Maqnitli uclar, sürüşməyən dəstəklər, divardan asılan stend."),
            NewProduct(accessories, "Metal üçün burğu dəsti HSS, 19 hissəli", "DRB-HSS-19", 22m, null, 35, true,
                "1–10 mm ölçülərdə, metal qutuda.",
                "HSS polad, 135° iti uc — sürüşmədən dəqiq başlanğıc. Polad, alüminium və plastik üçün."),
            NewProduct(accessories, "Kəsmə diski 125 mm, metal üçün (10 ədəd)", "CUT-125-10", 14.5m, null, 80, false,
                "Nazik 1 mm disk — sürətli və təmiz kəsim.",
                "Bucaq daşlama maşınları üçün. Maksimal sürət 12 200 dövr/dəq."),
            NewProduct(other, "İş əlcəkləri, nitril örtüklü (12 cüt)", "GLV-NTR-12", 15m, null, 50, false,
                "Yağa və aşınmaya davamlı.",
                "Nəfəs alan arxa hissə, ovucda nitril örtük. Ölçü: L."),
            NewProduct(other, "Silikon germetik, şəffaf, 280 ml", "SIL-280-CLR", 6.8m, null, 150, false,
                "Hamam, mətbəx və pəncərə işləri üçün.",
                "Kifə qarşı davamlı, rütubətə davamlı, -40°C ilə +120°C arasında elastik qalır."));

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Sample catalog seeded");
    }

    private static Category NewCategory(string name, string slug, Guid? parentId, int sortOrder, string description) =>
        new(name, slug, parentId, description, sortOrder, isActive: true);

    private static Product NewProduct(
        Category category, string name, string sku, decimal price, decimal? discountPrice, int stock, bool featured,
        string shortDescription, string description)
    {
        var slug = Application.Common.SlugGenerator.Generate(name, Product.SlugMaxLength);
        var product = new Product(name, slug, sku, category.Id);
        product.SetBasicInfo(name, slug, sku, shortDescription, description);
        product.SetPricing(price, discountPrice);
        product.SetStock(stock);
        product.SetStatus(isActive: true, isFeatured: featured);
        return product;
    }
}
