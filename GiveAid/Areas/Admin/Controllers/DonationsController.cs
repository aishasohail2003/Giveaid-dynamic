using System.Globalization;
using System.Text;
using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

// Donations are financial records, so admins can view and export them but never edit or delete them
public class DonationsController : AdminBaseController
{
    private const int PageSize = 15;
    private readonly AppDbContext _db;

    public DonationsController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, int? causeId, DateTime? from, DateTime? to, int page = 1)
    {
        var query = BuildQuery(search, causeId, from, to);

        var totalCount = await query.CountAsync();
        var totalAmount = await query.SumAsync(d => (decimal?)d.Amount) ?? 0;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(d => d.DonatedOn)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var model = new AdminDonationListViewModel
        {
            Items = items,
            Causes = await _db.Causes.OrderBy(c => c.Name).ToListAsync(),
            Search = search,
            CauseId = causeId,
            From = from,
            To = to,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount,
            TotalAmount = totalAmount
        };

        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var donation = await _db.Donations
            .Include(d => d.Member)
            .Include(d => d.Cause)
            .FirstOrDefaultAsync(d => d.Id == id);

        return donation == null ? NotFound() : View(donation);
    }

    // Downloads the filtered list as a CSV file that opens in Excel
    public async Task<IActionResult> ExportCsv(string? search, int? causeId, DateTime? from, DateTime? to)
    {
        var rows = await BuildQuery(search, causeId, from, to)
            .OrderByDescending(d => d.DonatedOn)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Date,Transaction ID,Donor,Email,Cause,Amount,Card type,Card last 4,Status");

        foreach (var d in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(d.DonatedOn.ToString("yyyy-MM-dd HH:mm")),
                Csv(d.TransactionRef),
                Csv(d.Member?.FullName),
                Csv(d.Member?.Email),
                Csv(d.Cause?.Name),
                Csv(d.Amount.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(d.CardType),
                Csv(d.CardLast4),
                Csv(d.Status)));
        }

        // The byte-order mark makes Excel read the file as UTF-8
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"giveaid-donations-{DateTime.Now:yyyyMMdd}.csv");
    }

    // Shared by the list and the export, so both always use the same filters
    private IQueryable<Donation> BuildQuery(string? search, int? causeId, DateTime? from, DateTime? to)
    {
        var query = _db.Donations
            .Include(d => d.Member)
            .Include(d => d.Cause)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(d => d.TransactionRef.Contains(s)
                                  || d.Member!.FullName.Contains(s)
                                  || d.Member!.Email.Contains(s));
        }
        if (causeId.HasValue)
            query = query.Where(d => d.CauseId == causeId.Value);
        if (from.HasValue)
            query = query.Where(d => d.DonatedOn >= from.Value.Date);
        if (to.HasValue)
            query = query.Where(d => d.DonatedOn < to.Value.Date.AddDays(1));   // "to" includes the whole day

        return query;
    }

    // Quotes a CSV cell. A leading = + - @ is neutralised so Excel cannot run it as a formula.
    private static string Csv(string? value)
    {
        value ??= string.Empty;
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}