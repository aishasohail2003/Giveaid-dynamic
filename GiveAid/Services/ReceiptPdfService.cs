using System.Globalization;
using GiveAid.Web.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GiveAid.Web.Services;

// Builds a downloadable PDF receipt for a single donation.
// Only the masked card summary (last four digits) is ever printed.
public interface IReceiptPdfService
{
    byte[] Generate(Donation donation);
}

public class ReceiptPdfService : IReceiptPdfService
{
    // Brand palette, kept in sync with wwwroot/css/site.css.
    private const string Burgundy = "#493047";
    private const string Ink = "#28242B";
    private const string Sage = "#879889";
    private const string Beige = "#F7F3EC";
    private const string Line = "#DDD0BB";
    private const string Muted = "#6B656F";

    static ReceiptPdfService()
    {
        // QuestPDF is free to use under its community licence for this project.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(Donation donation)
    {
        var donorName = string.IsNullOrWhiteSpace(donation.Member?.FullName)
            ? donation.CardHolderName
            : donation.Member!.FullName;
        var donorEmail = donation.Member?.Email ?? string.Empty;
        var donorCity = donation.Member?.City ?? string.Empty;
        var cause = string.IsNullOrWhiteSpace(donation.Cause?.Name)
            ? "General donation"
            : donation.Cause!.Name;

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(48);
                page.DefaultTextStyle(style => style.FontSize(10).FontColor(Ink));

                page.Header().Element(container => ComposeHeader(container, donation));
                page.Content().Element(container =>
                    ComposeContent(container, donation, donorName, donorEmail, donorCity, cause));
                page.Footer().Element(ComposeFooter);
            });
        }).GeneratePdf();
    }

    private static void ComposeHeader(IContainer container, Donation donation)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Text("Give-AID").FontSize(26).Bold().FontColor(Burgundy);
                column.Item().Text("Together we help the needy")
                    .FontSize(9).FontColor(Muted);
            });

            row.ConstantItem(190).Column(column =>
            {
                column.Item().AlignRight().Text("DONATION RECEIPT")
                    .FontSize(15).Bold().FontColor(Burgundy);
                column.Item().AlignRight().Text($"No. {donation.TransactionRef}")
                    .FontSize(9).FontColor(Muted);
            });
        });
    }

    private static void ComposeContent(
        IContainer container,
        Donation donation,
        string donorName,
        string donorEmail,
        string donorCity,
        string cause)
    {
        container.PaddingTop(24).Column(column =>
        {
            column.Spacing(18);

            // Thank-you band
            column.Item()
                .Background(Beige)
                .BorderLeft(4).BorderColor(Sage)
                .Padding(16)
                .Column(box =>
                {
                    box.Item().Text("Thank you for your generosity")
                        .FontSize(16).SemiBold().FontColor(Burgundy);
                    box.Item().PaddingTop(4)
                        .Text("Your contribution helps us keep our programs running and reach the people who need them most.")
                        .FontSize(9.5f).FontColor(Muted);
                });

            // Donor and amount summary
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    left.Item().Text("DONOR").FontSize(8).Bold().FontColor(Sage);
                    left.Item().PaddingTop(3).Text(donorName).FontSize(12).SemiBold();
                    if (!string.IsNullOrWhiteSpace(donorEmail))
                        left.Item().Text(donorEmail).FontSize(9.5f).FontColor(Muted);
                    if (!string.IsNullOrWhiteSpace(donorCity))
                        left.Item().Text(donorCity).FontSize(9.5f).FontColor(Muted);
                });

                row.ConstantItem(210).Column(right =>
                {
                    right.Item().AlignRight().Text("AMOUNT DONATED")
                        .FontSize(8).Bold().FontColor(Sage);
                    right.Item().AlignRight().PaddingTop(3)
                        .Text($"Rs. {donation.Amount.ToString("N2", CultureInfo.InvariantCulture)}")
                        .FontSize(22).Bold().FontColor(Burgundy);
                });
            });

            column.Item().LineHorizontal(1).LineColor(Line);

            // Donation details
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.1f);
                    columns.RelativeColumn(1.9f);
                });

                void Detail(string label, string value)
                {
                    table.Cell().BorderBottom(1).BorderColor(Line)
                        .PaddingVertical(9).Text(label).FontSize(9).FontColor(Muted);
                    table.Cell().BorderBottom(1).BorderColor(Line)
                        .PaddingVertical(9).AlignRight().Text(value).FontSize(10).SemiBold();
                }

                Detail("Transaction reference", donation.TransactionRef);
                Detail("Donation date", donation.DonatedOn.ToString("dd MMMM yyyy, hh:mm tt"));
                Detail("Cause", cause);
                Detail("Payment method", $"{donation.CardType} ending in {donation.CardLast4}");
                Detail("Card holder", donation.CardHolderName);
                Detail("Status", donation.Status);
            });

            column.Item().PaddingTop(6)
                .Text("This is a computer-generated receipt for a demonstration donation. No real money was charged. Only the last four digits of the card are stored.")
                .FontSize(8).FontColor(Muted);
        });
    }

    private static void ComposeFooter(IContainer container)
    {
        container.PaddingTop(20).Column(column =>
        {
            column.Item().LineHorizontal(1).LineColor(Line);
            column.Item().PaddingTop(8).Row(row =>
            {
                row.RelativeItem()
                    .Text("Give-AID | giveaid.admin@gmail.com")
                    .FontSize(8).FontColor(Muted);
                row.ConstantItem(160).AlignRight()
                    .Text($"Generated {DateTime.Now.ToString("dd MMM yyyy, hh:mm tt")}")
                    .FontSize(8).FontColor(Muted);
            });
        });
    }
}
