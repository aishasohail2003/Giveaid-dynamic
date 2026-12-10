using System.Text.RegularExpressions;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Areas.User.Controllers;

// Public form where an NGO asks to join Give-AID. Requests are saved as Pending.
[Area("User")]
public class RegisterNgoController : Controller
{
    private const string LastSentKey = "RegisterNgo.LastSentUtc";
    private const int CooldownSeconds = 60;

    private readonly AppDbContext _db;
    private readonly IEmailService _email;
    private readonly EmailSettings _settings;
    private readonly ILogger<RegisterNgoController> _logger;

    public RegisterNgoController(AppDbContext db, IEmailService email,
        IOptions<EmailSettings> settings, ILogger<RegisterNgoController> logger)
    {
        _db = db;
        _email = email;
        _settings = settings.Value;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        await LoadCitiesAsync();
        return View(new RegisterNgoViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(RegisterNgoViewModel model)
    {
        // Honeypot: a real visitor never sees this field. Pretend success and save nothing.
        if (!string.IsNullOrWhiteSpace(model.Fax))
            return RedirectToAction(nameof(Submitted), new { area = "User", reference = "NGO-00000" });

        await LoadCitiesAsync();

        // The website becomes a link on the public site, so only http and https are accepted
        var website = Clean(model.Website);
        if (website != null &&
            !(Uri.TryCreate(website, UriKind.Absolute, out var uri) &&
              (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
        {
            ModelState.AddModelError(nameof(model.Website), "The address must start with http:// or https://");
        }

        // Resolve "Other" city selection
        var resolvedCity = model.City?.Trim() ?? string.Empty;
        if (string.Equals(resolvedCity, "__other__", StringComparison.OrdinalIgnoreCase))
        {
            resolvedCity = model.OtherCity?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(resolvedCity))
                ModelState.AddModelError(nameof(model.OtherCity), "Please enter your city name.");
            else if (resolvedCity.Length > 80)
                ModelState.AddModelError(nameof(model.OtherCity), "City name is too long.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCitiesAsync();
            return View(model);
        }

        // One request per minute per visitor (stops accidental repeats and spam)
        if (DateTime.TryParse(HttpContext.Session.GetString(LastSentKey), null,
                System.Globalization.DateTimeStyles.RoundtripKind, out var lastSent)
            && (DateTime.UtcNow - lastSent).TotalSeconds < CooldownSeconds)
        {
            ModelState.AddModelError(string.Empty,
                "You sent a request a moment ago. Please wait a minute before sending another.");
            return View(model);
        }

        var name = model.OrganizationName.Trim();
        var email = model.Email.Trim().ToLowerInvariant();

        // Already part of the network
        if (await _db.Ngos.AnyAsync(n => n.Name == name))
        {
            ModelState.AddModelError(nameof(model.OrganizationName),
                "An NGO with this name is already registered with Give-AID.");
            return View(model);
        }

        // A request for this organisation or email is already waiting for review
        if (await _db.NgoApplications.AnyAsync(a =>
                a.Status == NgoApplication.Pending && (a.Email == email || a.OrganizationName == name)))
        {
            ModelState.AddModelError(string.Empty,
                "A registration request for this organisation or email is already waiting for review. We will email you as soon as it has been decided.");
            return View(model);
        }

        // 1) Save first, so the request is never lost even if email fails
        var application = new NgoApplication
        {
            OrganizationName = name,
            RegistrationNumber = Clean(model.RegistrationNumber),
            ContactPerson = model.ContactPerson.Trim(),
            Email = email,
            Phone = model.Phone.Trim(),
            City = resolvedCity,
            Address = Clean(model.Address),
            Website = website,
            Description = model.Description.Trim()
            // Status defaults to Pending
        };
        _db.NgoApplications.Add(application);
        await _db.SaveChangesAsync();
        HttpContext.Session.SetString(LastSentKey, DateTime.UtcNow.ToString("o"));

        // 2) Email the admin inbox and confirm to the NGO (only if email is configured)
        if (_settings.IsConfigured)
        {
            var reviewUrl = Url.Action("Details", "NgoRequests",
                new { area = "Admin", id = application.Id }, Request.Scheme) ?? "/";

            var notified = false;
            if (!string.IsNullOrWhiteSpace(_settings.AdminInbox))
            {
                notified = await _email.SendAsync(
                    _settings.AdminInbox, _settings.SenderName,
                    $"[NGO request] {application.OrganizationName}",
                    EmailTemplates.NgoRequestAdminNotice(
                        application.OrganizationName, application.ContactPerson, application.Email,
                        application.Phone, application.City, application.Description,
                        application.SubmittedOn, reviewUrl),
                    replyTo: application.Email);
            }

            var confirmed = await _email.SendAsync(
                application.Email, application.ContactPerson,
                "We received your NGO registration request - Give-AID",
                EmailTemplates.NgoRequestReceived(application.ContactPerson, application.OrganizationName));

            _logger.LogInformation("NGO request {Id} saved. Admin email sent: {Notified}, confirmation sent: {Confirmed}",
                application.Id, notified, confirmed);
        }
        else
        {
            _logger.LogWarning("NGO request {Id} was saved but not emailed: SMTP settings are incomplete.", application.Id);
        }

        return RedirectToAction(nameof(Submitted),
            new { area = "User", reference = $"NGO-{application.Id:D5}" });
    }

    // Confirmation page. The reference contains no personal data, so a refresh is harmless.
    [HttpGet]
    public IActionResult Submitted(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference) || !Regex.IsMatch(reference, @"^NGO-\d{5,}$"))
            return RedirectToAction(nameof(Index), new { area = "User" });

        ViewBag.Reference = reference;
        return View();
    }

    private async Task LoadCitiesAsync()
    {
        var names = await _db.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => c.Name)
            .ToListAsync();

        ViewBag.Cities = CityOptions.Build(names);
    }

    // Empty or whitespace becomes null
    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}