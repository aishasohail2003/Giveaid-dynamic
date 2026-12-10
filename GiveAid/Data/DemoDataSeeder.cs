using GiveAid.Web.Models;
using GiveAid.Web.Services;
using Microsoft.AspNetCore.Identity;

namespace GiveAid.Web.Data;

// Fills the database with fictional demo content so every page has something to show.
// Safe to leave in: it skips itself as soon as programs or NGOs already exist.
public static class DemoDataSeeder
{
    private static readonly (string Name, string Email, string City, string Job, string Org)[] People =
    {
        ("Ayesha Khan",  "ayesha.khan@example.com",  "Karachi",   "Teacher",           "City Grammar School"),
        ("Bilal Ahmed",  "bilal.ahmed@example.com",  "Lahore",    "Software engineer", "Nova Systems"),
        ("Sana Malik",   "sana.malik@example.com",   "Islamabad", "Doctor",            "Capital Hospital"),
        ("Usman Raza",   "usman.raza@example.com",   "Karachi",   "Accountant",        "Raza & Co."),
        ("Hina Siddiqui","hina.siddiqui@example.com","Hyderabad", "Designer",          "Freelance")
    };

    // Replaces the "will be updated by the administrator" placeholders
    private static readonly Dictionary<string, string> AboutContent = new()
    {
        ["what-we-do"] = "<p>Give-AID brings many NGOs together on one platform so that every donation reaches people who need it.</p><ul><li>Raise funds for children, education, health, women, youth and the elderly</li><li>Run welfare programs and camps</li><li>Publish every activity openly</li></ul>",
        ["our-mission"] = "<p>Our mission is to make giving simple, transparent and effective, so that no person in need is left without help.</p>",
        ["our-team"] = "<p>Give-AID is run by a small team of coordinators, volunteers and partner NGO representatives who work together on every program.</p>",
        ["career-with-us"] = "<p>We are always looking for volunteers and staff who care about community welfare. Write to us from the Contact page to learn about current openings.</p>",
        ["our-achievements"] = "<p>Together with our partner NGOs we have organised education drives, medical camps and relief distributions, supported by donors across the country.</p>",
        ["our-supporters"] = "<p>Our work is made possible by leading companies and by individual donors. Thank you for standing with us.</p>",
        ["read-about-us"] = "<p>Give-AID is a network of non-governmental organisations raising funds for the needy. Funds are given to the cause that the donor selects.</p>"
    };

    public static void Seed(AppDbContext db)
    {
        // Older demo seeds gave every donation the same test-card suffix.
        // Repair those rows before the early return below so existing databases
        // no longer look like all donations used one hard-coded card.
        NormaliseOldDemoCards(db);

        if (db.Programs.Any() || db.Ngos.Any())
            return;

        var rnd = new Random(2026);   // fixed seed, so the demo data is the same on every machine
        var today = DateTime.Today;

        // ----- About us pages -----
        foreach (var page in db.AboutPages.ToList())
        {
            if (page.Content.Contains("will be updated by the administrator") &&
                AboutContent.TryGetValue(page.Slug, out var html))
            {
                page.Content = html;
                page.UpdatedOn = DateTime.Now;
            }
        }

        // ----- Members (password for all of them: Demo@1234) -----
        var hasher = new PasswordHasher<Member>();
        var members = new List<Member>();
        foreach (var p in People)
        {
            var existing = db.Members.FirstOrDefault(m => m.Email == p.Email);
            if (existing != null) { members.Add(existing); continue; }

            var member = new Member
            {
                FullName = p.Name,
                Email = p.Email,
                Phone = "0300-1234567",
                City = p.City,
                Occupation = p.Job,
                Organization = p.Org,
                Role = "User",
                DonorCode = DonorCodeGenerator.NewCode(),
                RegisteredOn = DateTime.Now.AddDays(-rnd.Next(10, 120))
            };
            member.PasswordHash = hasher.HashPassword(member, "Demo@1234");
            db.Members.Add(member);
            members.Add(member);
        }

        // ----- Programs (some upcoming, some completed) -----
        var programs = new List<WelfareProgram>
        {
            new() { Title = "Free Eye Camp", Category = "Health Care", Location = "Karachi", EventDate = today.AddDays(10),
                    Description = "Free eye check-ups and spectacles for families who cannot afford them." },
            new() { Title = "Back to School Drive", Category = "Education", Location = "Lahore", EventDate = today.AddDays(25),
                    Description = "School bags, books and uniforms for children starting the new school year." },
            new() { Title = "Skills Workshop for Special Children", Category = "Specially Challenged Children", Location = "Islamabad", EventDate = today.AddDays(40),
                    Description = "Creative and practical activities for specially challenged children, led by trained volunteers." },
            new() { Title = "Winter Clothing Distribution", Category = "Community Welfare", Location = "Hyderabad", EventDate = today.AddDays(-30),
                    Description = "Warm clothes and blankets delivered to families before the cold season." },
            new() { Title = "Tailoring Course for Women", Category = "Women Empowerment", Location = "Karachi", EventDate = today.AddDays(-60),
                    Description = "A free three-month tailoring course that helped women start earning from home." }
        };
        db.Programs.AddRange(programs);

        // ----- NGOs -----
        db.Ngos.AddRange(
            new Ngo
            {
                Name = "Umeed Welfare Trust",
                City = "Karachi",
                ContactEmail = "contact@umeed.example.org",
                Phone = "021-1111111",
                Description = "Food, shelter and medical help for families in need."
            },
            new Ngo
            {
                Name = "Roshni Education Society",
                City = "Lahore",
                ContactEmail = "info@roshni.example.org",
                Phone = "042-2222222",
                Description = "Free schooling and scholarships for underprivileged children."
            },
            new Ngo
            {
                Name = "Sehat Foundation",
                City = "Islamabad",
                ContactEmail = "hello@sehat.example.org",
                Phone = "051-3333333",
                Description = "Mobile medical camps and health awareness in rural areas."
            },
            new Ngo
            {
                Name = "Pehchan Special Care",
                City = "Karachi",
                ContactEmail = "care@pehchan.example.org",
                Phone = "021-4444444",
                Description = "Therapy and education for specially challenged children."
            });

        db.SaveChanges();   // programs and members now have their IDs

        // ----- Donations spread over the last 90 days -----
        var causes = db.Causes.ToList();
        var amounts = new[] { 500m, 1000m, 1500m, 2500m, 5000m, 10000m };
        for (int i = 0; i < 24; i++)
        {
            var member = members[rnd.Next(members.Count)];
            var donatedOn = DateTime.Now.AddDays(-rnd.Next(0, 90)).AddMinutes(-rnd.Next(0, 1440));

            db.Donations.Add(new Donation
            {
                MemberId = member.Id,
                CauseId = causes[rnd.Next(causes.Count)].Id,
                Amount = amounts[rnd.Next(amounts.Length)],
                CardHolderName = member.FullName,
                CardType = i % 3 == 0 ? "Debit Card" : "Credit Card",
                CardLast4 = (4000 + i).ToString("D4"),
                TransactionRef = $"GA-{donatedOn:yyyyMMdd}-{100000 + i * 137}",
                Status = "Success",
                DonatedOn = donatedOn
            });
        }

        // ----- Interests, queries and contact messages -----
        var upcoming = programs.Where(p => p.IsUpcoming).ToList();
        db.ProgramInterests.AddRange(
            new ProgramInterest { MemberId = members[0].Id, ProgramId = upcoming[0].Id, Message = "I am a teacher and happy to help with registration." },
            new ProgramInterest { MemberId = members[1].Id, ProgramId = upcoming[0].Id, Message = "I can volunteer on the day." },
            new ProgramInterest { MemberId = members[2].Id, ProgramId = upcoming[1].Id });

        db.UserQueries.AddRange(
            new UserQuery
            {
                MemberId = members[0].Id,
                Subject = "Can I choose how my donation is used?",
                Message = "Hello, I would like to know if my donation can go to one specific program.",
                CreatedOn = DateTime.Now.AddDays(-5),
                Reply = "Yes. Pick the cause on the donation form and your donation is recorded against it.",
                RepliedOn = DateTime.Now.AddDays(-4)
            },
            new UserQuery
            {
                MemberId = members[1].Id,
                Subject = "Donation receipt for my company",
                Message = "Please tell me how I can get an official receipt for my company records."
            });

        db.ContactMessages.AddRange(
            new ContactMessage
            {
                Name = "Farhan Ali",
                Email = "farhan@example.com",
                Subject = "[Partnership] Corporate partnership",
                Message = "Our company would like to support Give-AID. Whom should we contact?",
                SentOn = DateTime.Now.AddDays(-1)
            },
            new ContactMessage
            {
                Name = "Maria Noor",
                Email = "maria@example.com",
                Subject = "[Volunteering] Volunteering in Karachi",
                Message = "I would like to volunteer on weekends. Are there openings?",
                SentOn = DateTime.Now.AddDays(-8),
                IsRead = true
            });

        db.SaveChanges();
    }

    // The original demo data used 4242 as the last four digits for every seeded
    // donation. Replace that old fixed value with a distinct suffix per record.
    private static void NormaliseOldDemoCards(AppDbContext db)
    {
        var oldDemoDonations = db.Donations
            .Where(d => d.CardLast4 == "4242"
                        && d.Member != null
                        && d.Member.Email.EndsWith("@example.com"))
            .OrderBy(d => d.Id)
            .ToList();

        if (oldDemoDonations.Count == 0)
            return;

        for (var i = 0; i < oldDemoDonations.Count; i++)
            oldDemoDonations[i].CardLast4 = (4000 + i).ToString("D4");

        db.SaveChanges();

        // Keep the demo members' saved-card summaries in step with their latest donation.
        var demoMembers = db.Members
            .Where(m => m.Email.EndsWith("@example.com") && m.SavedCardLast4 == "4242")
            .ToList();

        foreach (var member in demoMembers)
        {
            var latest = db.Donations
                .Where(d => d.MemberId == member.Id && d.Status == "Success")
                .OrderByDescending(d => d.DonatedOn)
                .Select(d => new { d.CardHolderName, d.CardType, d.CardLast4 })
                .FirstOrDefault();

            if (latest == null)
                continue;

            member.SavedCardHolderName = latest.CardHolderName;
            member.SavedCardType = latest.CardType;
            member.SavedCardLast4 = latest.CardLast4;
        }

        db.SaveChanges();
    }
}