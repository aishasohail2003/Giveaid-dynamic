using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Identity;

namespace GiveAid.Web.Data;

// Inserts default data the first time the database is created
public static class DbSeeder
{
    public static void Seed(AppDbContext db)
    {
        // Default admin account (change this password after the first login)
        const string oldAdminEmail = "admin@giveaid.org";
        const string adminEmail = "giveaid.admin@gmail.com";
        const string oldAdminName = "Site Administrator";
        const string adminName = "Administrator";

        var admin = db.Members.FirstOrDefault(m => m.Role == "Admin");
        if (admin is null)
        {
            admin = new Member
            {
                FullName = adminName,
                Email = adminEmail,
                Role = "Admin"
            };
            admin.PasswordHash = new PasswordHasher<Member>().HashPassword(admin, "Admin@123");
            db.Members.Add(admin);
        }
        else if (admin.Email.Equals(oldAdminEmail, StringComparison.OrdinalIgnoreCase)
                 && !db.Members.Any(m => m.Email == adminEmail))
        {
            // Keep an already-seeded database in sync with the new admin address.
            admin.Email = adminEmail;
        }

        // Keep an already-seeded admin's display name in sync with the new default.
        if (admin.FullName == oldAdminName)
        {
            admin.FullName = adminName;
        }

        // Causes, as shown in the specification's sample snapshot
        if (!db.Causes.Any())
        {
            string[] causes = { "Children", "Disabled", "Education", "Elderly",
                                "Employment", "Environment", "Health", "Women", "Youth" };
            db.Causes.AddRange(causes.Select(c => new Cause
            {
                Name = c,
                ImagePath = CauseImageLookup.For(c)
            }));
        }

        // Amount ranges for the "by amount" dropdown
        if (!db.AmountRanges.Any())
        {
            db.AmountRanges.AddRange(
                new AmountRange { Label = "Rs. 100-500", MinAmount = 100, MaxAmount = 500, SortOrder = 1 },
                new AmountRange { Label = "Rs. 501-1500", MinAmount = 501, MaxAmount = 1500, SortOrder = 2 },
                new AmountRange { Label = "Rs. 1501-5000", MinAmount = 1501, MaxAmount = 5000, SortOrder = 3 },
                new AmountRange { Label = "Rs. 5001-10000", MinAmount = 5001, MaxAmount = 10000, SortOrder = 4 },
                new AmountRange { Label = "Rs. 10001 and above", MinAmount = 10001, MaxAmount = null, SortOrder = 5 });
        }

        // Editable About us pages
        if (!db.AboutPages.Any())
        {
            string[,] pages =
            {
                { "what-we-do", "What we do" },
                { "our-mission", "Our mission" },
                { "our-team", "Our team" },
                { "career-with-us", "Career with us" },
                { "our-achievements", "Our achievements" },
                { "our-supporters", "Our supporters" },
                { "read-about-us", "Read About us" }
            };
            var content = new Dictionary<string, string>
            {
                ["what-we-do"] = "<p>Give-AID brings many NGOs together on one platform so that every donation reaches people who need it.</p><ul><li>Raise funds for children, education, health, women, youth and the elderly</li><li>Run welfare programs and camps</li><li>Publish every activity openly</li></ul>",
                ["our-mission"] = "<p>Our mission is to make giving simple, transparent and effective, so that no person in need is left without help.</p>",
                ["our-team"] = "<p>Give-AID is run by a small team of coordinators, volunteers and partner NGO representatives who work together on every program.</p>",
                ["career-with-us"] = "<p>We are always looking for volunteers and staff who care about community welfare. Write to us from the Contact page to learn about current openings.</p>",
                ["our-achievements"] = "<p>Together with our partner NGOs we have organised education drives, medical camps and relief distributions, supported by donors across the country.</p>",
                ["our-supporters"] = "<p>Our work is made possible by leading companies and by individual donors. Thank you for standing with us.</p>",
                ["read-about-us"] = "<p>Give-AID is a network of non-governmental organisations raising funds for the needy. Funds are given to the cause that the donor selects.</p>"
            };

            for (int i = 0; i < pages.GetLength(0); i++)
            {
                db.AboutPages.Add(new AboutPage
                {
                    Slug = pages[i, 0],
                    Title = pages[i, 1],
                    Content = content.TryGetValue(pages[i, 0], out var html)
                        ? html
                        : $"<p>Learn more about {pages[i, 1]}.</p>",
                    SortOrder = i + 1
                });
            }
        }

        // Partner companies with their bundled logos. Existing databases get the
        // logos attached to already-seeded rows; new databases also get the rows.
        (string Name, string Logo)[] partners =
        {
            ("BrightPath Bank", "/images/logos/partners/brightpath-bank.png"),
            ("Crescent Foods", "/images/logos/partners/crescent-foods.png"),
            ("Skyline Telecom", "/images/logos/partners/skyline-telecom.png"),
            ("GreenLeaf Pharma", "/images/logos/partners/greenleaf-pharma.png")
        };

        foreach (var (name, logo) in partners)
        {
            var partner = db.Partners.FirstOrDefault(p => p.Name == name);
            if (partner is null)
                db.Partners.Add(new Partner { Name = name, LogoPath = logo });
            else if (string.IsNullOrWhiteSpace(partner.LogoPath))
                partner.LogoPath = logo;
        }

        db.SaveChanges();
    }
}