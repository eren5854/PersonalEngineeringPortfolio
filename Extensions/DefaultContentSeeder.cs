using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Context;
using PersonalEngineeringPortfolio.Models;

namespace PersonalEngineeringPortfolio.Extensions;

/// <summary>
/// Site profili hiç yoksa ana sayfanın mevcut tasarımındaki örnek içeriği veritabanına ekler.
/// Böylece ilk açılışta site boş görünmez; tüm içerik admin panelinden düzenlenebilir.
/// </summary>
public static class DefaultContentSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, ILogger logger)
    {
        // Silinmiş kayıtlar dahil hiç profil yoksa ilk kurulum kabul edilir
        if (await context.Set<SiteProfile>().IgnoreQueryFilters().AnyAsync())
            return;

        context.Add(new SiteProfile
        {
            SiteTitle = "Mühendislik Portfolyo",
            LogoText = "M",
            FullName = "Adınız Soyadınız",
            AboutText = "Merhaba, ben elektrik-elektronik mühendisiyim. Gömülü sistemler, güç elektroniği ve otomasyon alanlarında; " +
                        "fikri devre şemasından çalışan prototipe taşımayı seviyorum. Hem donanım hem yazılım tarafında çalışarak " +
                        "ölçülebilir, güvenilir ve bakımı kolay çözümler üretiyorum. Boş zamanlarımda açık kaynak projelere katkı " +
                        "veriyor, yeni teknolojileri atölyemde deniyorum.",
            Email = "ornek@eposta.com",
            Phone = "+90 500 000 00 00",
            Address = "İstanbul, Türkiye",
            FooterDescription = "Gömülü sistemler, güç elektroniği ve otomasyon alanında çözümler geliştiren bir elektrik-elektronik mühendisi.",
            FooterSlogan = "Elektrikle çalışır, kodla yaşar."
        });

        if (!await context.Set<MenuItem>().AnyAsync())
        {
            AddOrdered(context, new (string Title, string Anchor)[]
            {
                ("Ana Sayfa", "ana"), ("Hakkımda", "hakkimda"), ("Yetenekler", "yetenekler"),
                ("Projeler", "projeler"), ("İletişim", "iletisim")
            }.Select(x => new MenuItem { Title = x.Title, Anchor = x.Anchor }));
        }

        if (!await context.Set<HeroRole>().AnyAsync())
        {
            AddOrdered(context, new[] { "Elektrik-Elektronik Mühendisi", "Gömülü Sistem Geliştirici", "Otomasyon Tasarımcısı" }
                .Select(t => new HeroRole { Title = t }));
        }

        if (!await context.Set<SocialLink>().AnyAsync())
        {
            AddOrdered(context, new[]
            {
                new SocialLink { Platform = SocialPlatform.LinkedIn, Url = "https://www.linkedin.com/in/kullaniciadi" },
                new SocialLink { Platform = SocialPlatform.GitHub, Url = "https://github.com/kullaniciadi" },
                new SocialLink { Platform = SocialPlatform.Instagram, Url = "https://www.instagram.com/kullaniciadi", ShowInFooter = false },
                new SocialLink { Platform = SocialPlatform.X, Url = "https://x.com/kullaniciadi" }
            });
        }

        if (!await context.Set<Education>().AnyAsync())
        {
            AddOrdered(context, new[]
            {
                new Education { Title = "Lisans: Elektrik-Elektronik Müh.", Organization = "Üniversite adı", StartYear = 2014, EndYear = 2018 },
                new Education { Title = "Yüksek Lisans: Kontrol Sistemleri", Organization = "Üniversite adı", StartYear = 2018, EndYear = 2020 },
                new Education { Title = "Gömülü Sistemler Sertifikası", Organization = "Kurum adı", StartYear = 2021, EndYear = 2021 }
            });
        }

        if (!await context.Set<WorkExperience>().AnyAsync())
        {
            AddOrdered(context, new[]
            {
                new WorkExperience { Title = "Stajyer Mühendis", Organization = "Şirket adı", StartYear = 2018, EndYear = 2020 },
                new WorkExperience { Title = "Elektronik Tasarım Mühendisi", Organization = "Şirket adı", StartYear = 2020, EndYear = 2023 },
                new WorkExperience { Title = "Kıdemli Ar-Ge Mühendisi", Organization = "Şirket adı", StartYear = 2023, EndYear = null }
            });
        }

        if (!await context.Set<SkillCategory>().AnyAsync())
        {
            var skillData = new (string Name, WaveType Wave, string[] Skills)[]
            {
                ("Donanım", WaveType.Sine, ["Devre Tasarımı", "PCB (KiCad)", "Altium", "Lehimleme", "Ölçüm & Test", "Sensörler"]),
                ("Yazılım", WaveType.Square, ["C / C++", "Python", "Embedded Linux", "RTOS", "Git", "JavaScript"]),
                ("Güç", WaveType.Triangle, ["SMPS", "Motor Sürücü", "Inverter", "Batarya Yönetimi", "EMC", "Simülasyon"]),
                ("Otomasyon", WaveType.Complex, ["PLC", "SCADA", "Modbus", "MQTT", "Arduino", "Raspberry Pi"])
            };

            for (int i = 0; i < skillData.Length; i++)
            {
                var (name, wave, skills) = skillData[i];
                var category = new SkillCategory { Name = name, ChannelCode = $"CH{i + 1}", WaveType = wave, DisplayOrder = i + 1 };
                for (int j = 0; j < skills.Length; j++)
                    category.Skills.Add(new Skill { Name = skills[j], DisplayOrder = j + 1 });
                context.Add(category);
            }
        }

        if (!await context.Set<ProjectCategory>().AnyAsync())
        {
            var categories = new[]
            {
                new ProjectCategory { Name = "Gömülü", Slug = "gomulu", DisplayOrder = 1 },
                new ProjectCategory { Name = "Güç", Slug = "guc", DisplayOrder = 2 },
                new ProjectCategory { Name = "Yazılım", Slug = "yazilim", DisplayOrder = 3 },
                new ProjectCategory { Name = "Otomasyon", Slug = "otomasyon", DisplayOrder = 4 }
            };
            context.AddRange(categories);

            var projects = new (string Title, int Category)[]
            {
                ("Akıllı Enerji Sayacı", 0), ("Motor Sürücü Kartı", 1), ("Veri Toplama Paneli", 2), ("PLC Üretim Hattı", 3),
                ("Sıcaklık Veri Kaydedici", 0), ("Güç Kaynağı 1 kW", 1), ("Telemetri Arayüzü", 2), ("Sulama Otomasyonu", 3)
            };
            for (int i = 0; i < projects.Length; i++)
            {
                context.Add(new Project
                {
                    Title = projects[i].Title,
                    Url = "https://github.com/kullaniciadi",
                    ProjectCategory = categories[projects[i].Category],
                    DisplayOrder = i + 1
                });
            }
        }

        if (!await context.Set<Expertise>().AnyAsync())
        {
            AddOrdered(context, new[] { "Devre tasarımı", "PCB ve prototip", "Gömülü yazılım", "Endüstriyel otomasyon" }
                .Select(t => new Expertise { Title = t }));
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Varsayılan site içeriği eklendi. Admin panelinden düzenleyebilirsiniz.");
    }

    private static void AddOrdered<T>(ApplicationDbContext context, IEnumerable<T> items) where T : OrderedEntity
    {
        int order = 1;
        foreach (var item in items)
        {
            item.DisplayOrder = order++;
            context.Add(item);
        }
    }
}
