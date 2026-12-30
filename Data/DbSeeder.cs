using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RekhtaBalochi.Models.Entities;
using RekhtaBalochi.Models.Enums;

namespace RekhtaBalochi.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<ApplicationDbContext>>();
        try
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var config      = services.GetRequiredService<IConfiguration>();
            var db          = services.GetRequiredService<ApplicationDbContext>();

            await SeedRolesAsync(roleManager, logger);
            await SeedAdminUserAsync(userManager, config, logger);
            await SeedLanguagesAsync(db, logger);
            await SeedCategoriesAsync(db, logger);
            await SeedPoetsAsync(db, logger);
            await SeedContentsAsync(db, logger);
            await SeedBooksAsync(db, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during database seeding.");
        }
    }

    // -- Roles ----------------------------------------------------------------
    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        var roles = new[] { "SuperAdmin", "Admin", "Editor", "Moderator", "User" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Role '{Role}' created.", role);
            }
        }
    }

    // -- Admin User -----------------------------------------------------------
    private static async Task SeedAdminUserAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration config,
        ILogger logger)
    {
        var adminSettings = config.GetSection("AdminSettings");
        var email    = adminSettings["DefaultAdminEmail"]    ?? "admin@rekhta-balochi.com";
        var password = adminSettings["DefaultAdminPassword"] ?? "Admin@123456";
        var username = adminSettings["DefaultAdminUsername"] ?? "superadmin";

        var existing = await userManager.FindByEmailAsync(email);
        if (existing != null) return;

        var adminUser = new ApplicationUser
        {
            FirstName = "Super", LastName = "Admin",
            Email = email, UserName = username,
            EmailConfirmed = true, IsActive = true,
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(adminUser, password);
        if (result.Succeeded)
        {
            await userManager.AddToRolesAsync(adminUser, new[] { "SuperAdmin", "Admin" });
            logger.LogInformation("SuperAdmin user '{Email}' created.", email);
        }
        else
            logger.LogError("Failed to create admin user: {Errors}",
                string.Join(", ", result.Errors.Select(e => e.Description)));
    }

    // -- Languages ------------------------------------------------------------
    private static async Task SeedLanguagesAsync(ApplicationDbContext db, ILogger logger)
    {
        if (await db.Languages.AnyAsync()) return;

        var languages = new[]
        {
            new Language { Name = "Balochi (Makrani)",   Code = "bal-makrani",  Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 1 },
            new Language { Name = "Balochi (Sulemani)",  Code = "bal-sulemani", Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 2 },
            new Language { Name = "Balochi (Rakhshani)", Code = "bal-rakhshani",Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 3 },
            new Language { Name = "Balochi (Latin)",     Code = "bal-latin",    Script = "Latin",    IsRightToLeft = false, IsActive = true, SortOrder = 4 },
            new Language { Name = "Urdu",    Code = "ur",  Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 5 },
            new Language { Name = "Persian", Code = "fa",  Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 6 },
            new Language { Name = "English", Code = "en",  Script = "Latin",    IsRightToLeft = false, IsActive = true, SortOrder = 7 },
            new Language { Name = "Brahui",  Code = "brh", Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 8 },
            new Language { Name = "Sindhi",  Code = "sd",  Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 9 },
            new Language { Name = "Pashto",  Code = "ps",  Script = "Nastaliq", IsRightToLeft = true,  IsActive = true, SortOrder = 10 }
        };

        await db.Languages.AddRangeAsync(languages);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} languages.", languages.Length);
    }

    // -- Categories -----------------------------------------------------------
    private static async Task SeedCategoriesAsync(ApplicationDbContext db, ILogger logger)
    {
        if (await db.Categories.AnyAsync()) return;

        var categories = new[]
        {
            new Category { Name = "Classical Poetry",     Slug = "classical-poetry",   Icon = "feather",  Color = "#8B4513", SortOrder = 1,  IsActive = true },
            new Category { Name = "Modern Poetry",        Slug = "modern-poetry",      Icon = "pen",      Color = "#2E8B57", SortOrder = 2,  IsActive = true },
            new Category { Name = "Folk Songs",           Slug = "folk-songs",         Icon = "music",    Color = "#4169E1", SortOrder = 3,  IsActive = true },
            new Category { Name = "Love Poetry",          Slug = "love-poetry",        Icon = "heart",    Color = "#DC143C", SortOrder = 4,  IsActive = true },
            new Category { Name = "National & Patriotic", Slug = "national-patriotic", Icon = "flag",     Color = "#006400", SortOrder = 5,  IsActive = true },
            new Category { Name = "Mystical Poetry",      Slug = "mystical-poetry",    Icon = "star",     Color = "#800080", SortOrder = 6,  IsActive = true },
            new Category { Name = "Laments & Marsiya",    Slug = "laments-marsiya",    Icon = "cloud",    Color = "#708090", SortOrder = 7,  IsActive = true },
            new Category { Name = "Nature Poetry",        Slug = "nature-poetry",      Icon = "leaf",     Color = "#228B22", SortOrder = 8,  IsActive = true },
            new Category { Name = "Religious Poetry",     Slug = "religious-poetry",   Icon = "moon",     Color = "#DAA520", SortOrder = 9,  IsActive = true },
            new Category { Name = "Children's Poetry",    Slug = "childrens-poetry",   Icon = "smile",    Color = "#FF69B4", SortOrder = 10, IsActive = true },
            new Category { Name = "Prose & Articles",     Slug = "prose-articles",     Icon = "book",     Color = "#5F9EA0", SortOrder = 11, IsActive = true },
            new Category { Name = "Short Stories",        Slug = "short-stories",      Icon = "bookmark", Color = "#CD853F", SortOrder = 12, IsActive = true }
        };

        await db.Categories.AddRangeAsync(categories);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} categories.", categories.Length);
    }

    // -- Poets ----------------------------------------------------------------
    private static async Task SeedPoetsAsync(ApplicationDbContext db, ILogger logger)
    {
        if (await db.Poets.AnyAsync()) return;

        var now = DateTime.UtcNow;
        var poets = new[]
        {
            new Poet
            {
                Name = "Jam Durrak", Slug = "jam-durrak",
                Bio  = "Jam Durrak is considered the father of Balochi classical poetry. Born in the 17th century, his ghazals and poems explore themes of love, separation, and longing. His verses have been passed down orally through generations.",
                BirthDate = new DateTime(1625, 1, 1), DeathDate = new DateTime(1700, 1, 1),
                BirthPlace = "Makran, Balochistan",
                Era = "Classical", IsVerified = true, IsFeatured = true, IsActive = true,
                ContentCount = 0, FollowerCount = 1240, ViewCount = 45200,
                CreatedAt = now, UpdatedAt = now
            },
            new Poet
            {
                Name = "Mir Gul Khan Nasir", Slug = "mir-gul-khan-nasir",
                Bio  = "Mir Gul Khan Nasir (1914-1983) is widely regarded as the greatest Balochi poet of the modern era. A political activist and poet, his works championed Balochi national identity and language. His poetry collection Gulbang is a landmark in Balochi literature.",
                BirthDate = new DateTime(1914, 3, 15), DeathDate = new DateTime(1983, 7, 22),
                BirthPlace = "Noshki, Balochistan",
                Era = "Modern", IsVerified = true, IsFeatured = true, IsActive = true,
                ContentCount = 0, FollowerCount = 3800, ViewCount = 128000,
                CreatedAt = now, UpdatedAt = now
            },
            new Poet
            {
                Name = "Ata Shad", Slug = "ata-shad",
                Bio  = "Ata Shad (1939-1997) was a pioneering Balochi poet known for lyrical excellence and philosophical depth. He played a key role in modernising Balochi literary language and introduced new poetic forms blending classical traditions with contemporary expression.",
                BirthDate = new DateTime(1939, 6, 10), DeathDate = new DateTime(1997, 2, 14),
                BirthPlace = "Turbat, Balochistan",
                Era = "Modern", IsVerified = true, IsFeatured = true, IsActive = true,
                ContentCount = 0, FollowerCount = 2100, ViewCount = 76500,
                CreatedAt = now, UpdatedAt = now
            },
            new Poet
            {
                Name = "Syed Zahoor Shah Hashmi", Slug = "syed-zahoor-shah-hashmi",
                Bio  = "Syed Zahoor Shah Hashmi (1926-1978) was a luminary of Balochi literature who made immense contributions to the standardisation of Balochi script and prose. He compiled the first comprehensive Balochi dictionary.",
                BirthDate = new DateTime(1926, 1, 1), DeathDate = new DateTime(1978, 1, 1),
                BirthPlace = "Karachi, Sindh",
                Era = "Modern", IsVerified = true, IsFeatured = true, IsActive = true,
                ContentCount = 0, FollowerCount = 1560, ViewCount = 52300,
                CreatedAt = now, UpdatedAt = now
            },
            new Poet
            {
                Name = "Azat Jamaldini", Slug = "azat-jamaldini",
                Bio  = "Azat Jamaldini (1915-1956) was a revolutionary Balochi poet and one of the earliest voices for Balochi national consciousness. His poetry combines the raw emotion of folk traditions with sharp political awareness.",
                BirthDate = new DateTime(1915, 1, 1), DeathDate = new DateTime(1956, 1, 1),
                BirthPlace = "Balochistan",
                Era = "Modern", IsVerified = true, IsFeatured = false, IsActive = true,
                ContentCount = 0, FollowerCount = 980, ViewCount = 34100,
                CreatedAt = now, UpdatedAt = now
            },
            new Poet
            {
                Name = "Mast Tawakali", Slug = "mast-tawakali",
                Bio  = "Mast Tawakali is one of the most celebrated classical Balochi poets, renowned for deeply romantic and mystical ghazals. His poetry on love and longing continues to be sung in Balochistan.",
                BirthDate = new DateTime(1765, 1, 1), DeathDate = new DateTime(1851, 1, 1),
                BirthPlace = "Sarawan, Balochistan",
                Era = "Classical", IsVerified = true, IsFeatured = true, IsActive = true,
                ContentCount = 0, FollowerCount = 2950, ViewCount = 98700,
                CreatedAt = now, UpdatedAt = now
            },
            new Poet
            {
                Name = "Faiz Mohammad Faiz", Slug = "faiz-mohammad-faiz",
                Bio  = "Faiz Mohammad Faiz is a prominent contemporary Balochi poet whose work is celebrated for linguistic richness and emotional depth. He has contributed significantly to modern Balochi literary movements.",
                BirthPlace = "Quetta, Balochistan",
                Era = "Contemporary", IsVerified = true, IsFeatured = false, IsActive = true,
                ContentCount = 0, FollowerCount = 730, ViewCount = 22400,
                CreatedAt = now, UpdatedAt = now
            },
        };

        await db.Poets.AddRangeAsync(poets);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} poets.", poets.Length);
    }

    // -- Contents -------------------------------------------------------------
    private static async Task SeedContentsAsync(ApplicationDbContext db, ILogger logger)
    {
        if (await db.Contents.AnyAsync()) return;

        var poets      = await db.Poets.ToDictionaryAsync(p => p.Slug);
        var categories = await db.Categories.ToDictionaryAsync(c => c.Slug);
        var language   = await db.Languages.FirstOrDefaultAsync(l => l.Code == "bal-makrani");

        if (!poets.Any()) return;

        var now = DateTime.UtcNow;
        int? CatId(string slug) => categories.ContainsKey(slug) ? categories[slug].Id : (int?)null;

        var contents = new List<Content>
        {
            // Jam Durrak
            new Content
            {
                Title = "Shap o Roch", Slug = "shap-o-roch-jam-durrak",
                Body  = "Shap o roch man dima tura arzo kanan\nDil-e dard-a dil-a darman kanan\nTay yada man dar labzanak-e sar\nTura yad kanan, tura yad kanan",
                BodyTranslation = "Day and night I long for you\nSeeking a remedy for the heart's pain\nWith your memory on my lips\nRemembering you, remembering you",
                ContentType = ContentType.Ghazal,
                PoetId = poets["jam-durrak"].Id, CategoryId = CatId("love-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 8420, LikeCount = 342, CommentCount = 18, FavoriteCount = 156,
                PublishedAt = now.AddDays(-400), CreatedAt = now.AddDays(-401), UpdatedAt = now
            },
            new Content
            {
                Title = "Baloch o Balochistan", Slug = "baloch-o-balochistan-jam-durrak",
                Body  = "Balochistan, man-e mat, man-e watan\nTura man dost daran, ay gulshan\nTay koh-e saya-a mana aram ant\nTay darya-a mana dilshad kant",
                BodyTranslation = "Balochistan, my mother, my homeland\nI love you, oh garden\nIn the shadow of your mountains I find peace\nYour rivers bring joy to my heart",
                ContentType = ContentType.Poem,
                PoetId = poets["jam-durrak"].Id, CategoryId = CatId("national-patriotic"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 12100, LikeCount = 580, CommentCount = 34, FavoriteCount = 290,
                PublishedAt = now.AddDays(-390), CreatedAt = now.AddDays(-391), UpdatedAt = now
            },
            new Content
            {
                Title = "Dost o Dushman", Slug = "dost-o-dushman-jam-durrak",
                Body  = "Dost-e yari, dil-e nor it\nDushman-e dori, dil-e sor it\nDosti-e rah-a kanp ne ant\nMahabbat-e dargah-a dor ne ant",
                BodyTranslation = "The friendship of a friend is the light of the heart\nThe distance of an enemy is the sorrow of the heart\nOn the path of friendship there are no thorns\nFrom the threshold of love there is no distance",
                ContentType = ContentType.Poem,
                PoetId = poets["jam-durrak"].Id, CategoryId = CatId("classical-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 5600, LikeCount = 210, CommentCount = 9, FavoriteCount = 98,
                PublishedAt = now.AddDays(-380), CreatedAt = now.AddDays(-381), UpdatedAt = now
            },

            // Mir Gul Khan Nasir
            new Content
            {
                Title = "Balochistan Biyaban", Slug = "balochistan-biyaban-nasir",
                Body  = "Ay Balochistan, ay biyaban-e sarzamin\nTay matti-e khushbu mana diwana kant\nTay paharan-e shan o shaukat-a\nMan-e dil wush butag, man-e roch azad ant\n\nTay dasht-e garmi, tay koh-e khanaki\nMana zindagi-e raz sakant\nTay asman-a starag rand ant\nMana rah-e chirag ant, mana awaz kant",
                BodyTranslation = "Oh Balochistan, oh land of the wilderness\nThe fragrance of your soil drives me wild\nWith the grandeur of your mountains\nMy heart is joyful, my soul is free\n\nYour plains' heat, your mountains' coolness\nReveal to me the secret of life\nThe stars in your sky are many\nThey are the lamp of my path, they call to me",
                ContentType = ContentType.Nazm,
                PoetId = poets["mir-gul-khan-nasir"].Id, CategoryId = CatId("national-patriotic"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 24500, LikeCount = 1120, CommentCount = 67, FavoriteCount = 540,
                PublishedAt = now.AddDays(-360), CreatedAt = now.AddDays(-361), UpdatedAt = now
            },
            new Content
            {
                Title = "Mani Watan", Slug = "mani-watan-nasir",
                Body  = "Mani watan, mani dil-e tab o tab\nTura yad kanan shap o roch\nTay kohistan, tay dasht o darya\nMana arzo ant, mani shap o roch\n\nTura man dost daran, ay watan\nTura man dost daran, ay gulshan\nTay khak-a man-e dil aram bit\nTay hawa-a man-e jan taza bit",
                BodyTranslation = "My homeland, the fire of my heart\nI remember you day and night\nYour mountains, your plains and rivers\nI long for you, my days and nights\n\nI love you, oh homeland\nI love you, oh garden\nIn your soil my heart finds peace\nIn your air my soul is refreshed",
                ContentType = ContentType.Poem,
                PoetId = poets["mir-gul-khan-nasir"].Id, CategoryId = CatId("national-patriotic"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 18700, LikeCount = 890, CommentCount = 45, FavoriteCount = 412,
                PublishedAt = now.AddDays(-340), CreatedAt = now.AddDays(-341), UpdatedAt = now
            },
            new Content
            {
                Title = "Zindagi", Slug = "zindagi-nasir",
                Body  = "Zindagi yak safar ant\nKa ma hame rah-a rawan ant\nGahin khush, gahin gamgin\nBale ma hamesha rawan ant\n\nAy safar-e anjam nist\nShoru bit, tamam nist\nJo chizi shoru kani\nAy ra anjam dadan nist",
                BodyTranslation = "Life is a journey\nThat we travel on this path\nSometimes happy, sometimes sad\nBut we always move forward\n\nThis journey has no end\nIt begins, it does not conclude\nWhatever you begin\nThis has no ending",
                ContentType = ContentType.Nazm,
                PoetId = poets["mir-gul-khan-nasir"].Id, CategoryId = CatId("modern-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 9300, LikeCount = 445, CommentCount = 22, FavoriteCount = 198,
                PublishedAt = now.AddDays(-300), CreatedAt = now.AddDays(-301), UpdatedAt = now
            },

            // Mast Tawakali
            new Content
            {
                Title = "Yar o Yari", Slug = "yar-o-yari-mast-tawakali",
                Body  = "Yar-e yada man-a be qarar kant\nDil-e darda mana bimar kant\nTura arzo kanan shap o roch\nTay didar-e asa man-a war kant\n\nTay gisu-e sham-a man gum bit\nTay ru-e mahtab-a man khum bit\nIshq-e rah-a man qadam kant\nYar-e yari-a man mast-e jam bit",
                BodyTranslation = "The memory of my beloved makes me restless\nThe pain of the heart makes me ill\nI long for you day and night\nThe hope of seeing you sustains me\n\nI am lost in the evening of your tresses\nI bow before the moonlight of your face\nI step onto the path of love\nIn my beloved's friendship I am drunk with joy",
                ContentType = ContentType.Ghazal,
                PoetId = poets["mast-tawakali"].Id, CategoryId = CatId("love-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 32100, LikeCount = 1540, CommentCount = 89, FavoriteCount = 720,
                PublishedAt = now.AddDays(-500), CreatedAt = now.AddDays(-501), UpdatedAt = now
            },
            new Content
            {
                Title = "Ishq o Mazhab", Slug = "ishq-o-mazhab-mast-tawakali",
                Body  = "Ishq man-e mazhab, ishq man-e din\nIshq-e rah-a man rawan ant\nDil-e kaaba-a yar it, yar it\nYar-e yada man-a diwan ant\n\nIshq be payan ant, ishq be intaha\nIshq-a wal nist, ishq be naha\nIshq-e atash-a dil sozan ant\nIshq-e ab-a jan taza kant",
                BodyTranslation = "Love is my religion, love is my faith\nI walk on the path of love\nThe beloved is the Kaaba of the heart\nThe memory of the beloved drives me to ecstasy\n\nLove is endless, love is infinite\nLove has no boundary, love has no shore\nIn the fire of love the heart burns\nIn the water of love the soul is refreshed",
                ContentType = ContentType.Ghazal,
                PoetId = poets["mast-tawakali"].Id, CategoryId = CatId("mystical-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 27600, LikeCount = 1280, CommentCount = 72, FavoriteCount = 610,
                PublishedAt = now.AddDays(-480), CreatedAt = now.AddDays(-481), UpdatedAt = now
            },
            new Content
            {
                Title = "Saraban", Slug = "saraban-mast-tawakali",
                Body  = "Saraban, saraban, war man-a bar\nYar-e kocha-a war man-a bar\nDil man-e griban-a dast kant\nYar-e didar-e asa marg kant",
                BodyTranslation = "O camel driver, take me along\nTake me to the lane of my beloved\nThe heart clutches at its collar\nThe hope of seeing the beloved kills",
                ContentType = ContentType.Poem,
                PoetId = poets["mast-tawakali"].Id, CategoryId = CatId("love-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 19400, LikeCount = 920, CommentCount = 54, FavoriteCount = 430,
                PublishedAt = now.AddDays(-460), CreatedAt = now.AddDays(-461), UpdatedAt = now
            },

            // Ata Shad
            new Content
            {
                Title = "Dil o Dard", Slug = "dil-o-dard-ata-shad",
                Body  = "Dil-e dard-a kas na zanat\nGushtaga shair tanha ranat\nMahabbat-e rah-a kanp bit\nDil-e arzo darya bit\n\nShair-e qalam-a khun chakat\nDard-e kaghoz-a naqsh kant\nZamana-e be wafai-a\nDil-e zakhm-a marham kant",
                BodyTranslation = "No one knows the pain of the heart\nThe poet walks alone\nOn the path of love there are thorns\nThe heart's longing becomes a sea\n\nBlood drips from the poet's pen\nThe pain is inscribed on paper\nIn the faithlessness of the age\nThe wound of the heart is its own balm",
                ContentType = ContentType.Ghazal,
                PoetId = poets["ata-shad"].Id, CategoryId = CatId("love-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 15600, LikeCount = 720, CommentCount = 38, FavoriteCount = 330,
                PublishedAt = now.AddDays(-280), CreatedAt = now.AddDays(-281), UpdatedAt = now
            },
            new Content
            {
                Title = "Mehr o Mah", Slug = "mehr-o-mah-ata-shad",
                Body  = "Mehr it roch it, mah it shap\nDo dost, do yar, do hamsafar\nPameshin wati rahan-e sar\nZamana guzar bit, wati sar",
                BodyTranslation = "The sun is the day, the moon is the night\nTwo friends, two companions, two travelers\nEach on their own path\nTime passes, each on its own",
                ContentType = ContentType.Poem,
                PoetId = poets["ata-shad"].Id, CategoryId = CatId("classical-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 7800, LikeCount = 310, CommentCount = 14, FavoriteCount = 142,
                PublishedAt = now.AddDays(-260), CreatedAt = now.AddDays(-261), UpdatedAt = now
            },
            new Content
            {
                Title = "Kohzad", Slug = "kohzad-ata-shad",
                Body  = "Koh-e zad, koh-e pasar\nTay daman-a abad bit\nTay bozorgi-e saya-a\nMa sab azad bit",
                BodyTranslation = "Born of the mountain, son of the mountain\nMay your slopes be flourishing\nIn the shadow of your greatness\nMay we all be free",
                ContentType = ContentType.Nazm,
                PoetId = poets["ata-shad"].Id, CategoryId = CatId("nature-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 6100, LikeCount = 255, CommentCount = 11, FavoriteCount = 118,
                PublishedAt = now.AddDays(-240), CreatedAt = now.AddDays(-241), UpdatedAt = now
            },

            // Azat Jamaldini
            new Content
            {
                Title = "Azadi", Slug = "azadi-azat-jamaldini",
                Body  = "Azadi man-e arzo ant\nAzadi man-e dil-e tab ant\nAy Baloch, bar awsar kan\nWatan-e azadi-e bab ant\n\nZanjir-a shikan, qaid-a shikan\nGholami-e band-a shikan\nBalochistan-e azadi-a\nAy jang-a jit, ay razm-a jan",
                BodyTranslation = "Freedom is my longing\nFreedom is the fire of my heart\nOh Baloch, rise up\nThe door of the homeland's freedom is open\n\nBreak the chains, break the bonds\nBreak the shackles of servitude\nFor the freedom of Balochistan\nWin this battle, fight this fight",
                ContentType = ContentType.Nazm,
                PoetId = poets["azat-jamaldini"].Id, CategoryId = CatId("national-patriotic"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = true, IsApproved = true,
                ViewCount = 19800, LikeCount = 940, CommentCount = 51, FavoriteCount = 445,
                PublishedAt = now.AddDays(-420), CreatedAt = now.AddDays(-421), UpdatedAt = now
            },
            new Content
            {
                Title = "Baloch Jawan", Slug = "baloch-jawan-azat-jamaldini",
                Body  = "Baloch jawan, Baloch jawan\nTay qaum-e shan ay jawan\nTay watan-a to sunbal kan\nTay mat-e arzo poran kan",
                BodyTranslation = "Baloch youth, Baloch youth\nYou are the pride of your nation, oh youth\nProtect your homeland\nFulfil your mother's dream",
                ContentType = ContentType.Poem,
                PoetId = poets["azat-jamaldini"].Id, CategoryId = CatId("national-patriotic"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 11300, LikeCount = 520, CommentCount = 27, FavoriteCount = 243,
                PublishedAt = now.AddDays(-400), CreatedAt = now.AddDays(-401), UpdatedAt = now
            },

            // Syed Zahoor Shah Hashmi
            new Content
            {
                Title = "Balochi Zaban", Slug = "balochi-zaban-hashmi",
                Body  = "Balochi zaban, man-e mati zaban\nTura man dost daran, ay gul bustan\nTay lafzan-e khushbu-a dil wush bit\nTay shairanain saya-a jan taza bit\n\nTay adab-e darya-e moujan-e sar\nMan yak qatra iyam, man yak asar\nBalochi adab-a zinda kan\nBalochi zaban-a balinda kan",
                BodyTranslation = "Balochi language, my mother tongue\nI love you, oh garden of flowers\nThe fragrance of your words gladdens the heart\nIn the shade of your poems the soul is refreshed\n\nOn the waves of your sea of literature\nI am a single drop, I am a single trace\nKeep Balochi literature alive\nLet the Balochi language flourish",
                ContentType = ContentType.Poem,
                PoetId = poets["syed-zahoor-shah-hashmi"].Id, CategoryId = CatId("modern-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 11200, LikeCount = 520, CommentCount = 28, FavoriteCount = 238,
                PublishedAt = now.AddDays(-320), CreatedAt = now.AddDays(-321), UpdatedAt = now
            },

            // Faiz Mohammad Faiz
            new Content
            {
                Title = "Shair o Shab", Slug = "shair-o-shab-faiz",
                Body  = "Shair tanha shab-a kapat\nDil-e darda shair-a lapat\nCharagh-e roshni-a likant\nZamana-e raz-a kapat",
                BodyTranslation = "The poet falls into the night alone\nThe pain of the heart is wrapped in poetry\nHe writes by the light of a lamp\nHe falls into the secrets of the age",
                ContentType = ContentType.Poem,
                PoetId = poets["faiz-mohammad-faiz"].Id, CategoryId = CatId("modern-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 5400, LikeCount = 220, CommentCount = 11, FavoriteCount = 98,
                PublishedAt = now.AddDays(-180), CreatedAt = now.AddDays(-181), UpdatedAt = now
            },
            new Content
            {
                Title = "Koh o Daman", Slug = "koh-o-daman-faiz",
                Body  = "Koh-e daman-a barani shap\nFitrat-e khamosh awaz\nDil man-e dard-e hamrah\nKoh-e saya-a awaz",
                BodyTranslation = "A rainy night at the foot of the mountain\nThe silent voice of nature\nA companion to the pain of my heart\nA voice in the shadow of the mountain",
                ContentType = ContentType.Nazm,
                PoetId = poets["faiz-mohammad-faiz"].Id, CategoryId = CatId("nature-poetry"), LanguageId = language?.Id,
                IsPublished = true, IsActive = true, IsFeatured = false, IsApproved = true,
                ViewCount = 4200, LikeCount = 178, CommentCount = 8, FavoriteCount = 76,
                PublishedAt = now.AddDays(-150), CreatedAt = now.AddDays(-151), UpdatedAt = now
            },
        };

        await db.Contents.AddRangeAsync(contents);
        await db.SaveChangesAsync();

        // Update content counts on poets
        foreach (var poet in await db.Poets.ToListAsync())
        {
            poet.ContentCount = await db.Contents.CountAsync(c => c.PoetId == poet.Id && c.IsActive);
            poet.UpdatedAt = now;
        }
        await db.SaveChangesAsync();

        logger.LogInformation("Seeded {Count} content items.", contents.Count);
    }

    // -- Books ----------------------------------------------------------------
    private static async Task SeedBooksAsync(ApplicationDbContext db, ILogger logger)
    {
        if (await db.Books.AnyAsync()) return;

        var poets = await db.Poets.ToDictionaryAsync(p => p.Slug);
        if (!poets.Any()) return;

        var now = DateTime.UtcNow;

        var books = new[]
        {
            new Book
            {
                Title = "Gulbang", Slug = "gulbang",
                Description = "Gulbang is the celebrated poetry collection of Mir Gul Khan Nasir, the poet laureate of Balochistan. It remains the most influential anthology in modern Balochi literature.",
                PoetId = poets["mir-gul-khan-nasir"].Id,
                PublishedYear = 1951, Publisher = "Balochi Academy",
                IsFeatured = true, IsActive = true,
                ViewCount = 24000, DownloadCount = 3200,
                CreatedAt = now, UpdatedAt = now
            },
            new Book
            {
                Title = "Shaping Shair", Slug = "shaping-shair",
                Description = "A landmark collection by Ata Shad that revolutionised the language and form of Balochi poetry, introducing modern literary sensibilities to a centuries-old tradition.",
                PoetId = poets["ata-shad"].Id,
                PublishedYear = 1968, Publisher = "Balochi Adabi Sangat",
                IsFeatured = true, IsActive = true,
                ViewCount = 18500, DownloadCount = 2100,
                CreatedAt = now, UpdatedAt = now
            },
            new Book
            {
                Title = "Divan-e Mast", Slug = "divan-e-mast",
                Description = "The collected ghazals and poems of Mast Tawakali, the greatest romantic poet in Balochi classical literature. His verses on love and mysticism have endured for centuries.",
                PoetId = poets["mast-tawakali"].Id,
                PublishedYear = 1920, Publisher = "Balochi Academy Quetta",
                IsFeatured = true, IsActive = true,
                ViewCount = 32000, DownloadCount = 4800,
                CreatedAt = now, UpdatedAt = now
            },
            new Book
            {
                Title = "Balochi Ganj", Slug = "balochi-ganj",
                Description = "A treasury of Balochi poetry compiled by Syed Zahoor Shah Hashmi, featuring classical and folk poems from across Balochistan's rich literary tradition.",
                PoetId = poets["syed-zahoor-shah-hashmi"].Id,
                PublishedYear = 1962, Publisher = "Balochi Academy",
                IsFeatured = false, IsActive = true,
                ViewCount = 9800, DownloadCount = 1400,
                CreatedAt = now, UpdatedAt = now
            },
            new Book
            {
                Title = "Waja Jam Durrak", Slug = "waja-jam-durrak",
                Description = "A comprehensive collection of classical ghazals and poems attributed to Jam Durrak, the father of Balochi poetry, compiled from oral traditions and historical manuscripts.",
                PoetId = poets["jam-durrak"].Id,
                PublishedYear = 1930, Publisher = "Balochi Cultural Society",
                IsFeatured = false, IsActive = true,
                ViewCount = 7600, DownloadCount = 980,
                CreatedAt = now, UpdatedAt = now
            },
        };

        await db.Books.AddRangeAsync(books);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} books.", books.Length);
    }
}
