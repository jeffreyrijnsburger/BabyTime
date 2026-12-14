using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PdfExportController(
    ApplicationDbContext db, IWebHostEnvironment environment, UiText text, TimeProvider clock) : Controller
{
    private static readonly (string Key, string Label)[] Sections =
    [
        ("dashboard", "Memos"), ("babyprofielen", "BabyProfiles"), ("voeding", "Feeding"), ("kolven", "Pumping"), ("gewicht", "Weight"),
        ("temperatuur", "Temperature"), ("lengte", "Length"),
        ("taken", "Checklist"), ("aankopen", "Purchases"), ("fotos", "Photos"), ("bestanden", "Files"), ("chat", "Chat")
    ];

    [HttpGet("/export/pdf/{section}")]
    public async Task<IActionResult> Download(string section, [FromQuery] int? baby, [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to, CancellationToken cancellation)
    {
        var all = section == "dossier";
        var supportsRange = section is "gewicht" or "temperatuur" or "lengte" or "kolven";
        var range = supportsRange ? new MeasurementRange(from, to) : default;
        if (supportsRange && (!ModelState.IsValid || !range.IsValid)) return BadRequest();
        var selected = Sections.Where(item => all || item.Key == section).ToArray();
        if (selected.Length == 0) return NotFound();

        var now = clock.GetUtcNow();
        var local = FeedingTime.Local(now);
        var title = all ? text["ExportDossier"] : text[selected[0].Label];
        using var pdf = new BabyPdfDocument(title, local.ToString("g"), cancellation);

        var babies = selected.Any(x => x.Key is "babyprofielen" or "voeding" or "kolven" or "gewicht" or "temperatuur" or "lengte")
            ? await db.BabyProfiles.AsNoTracking().Where(x => !supportsRange || baby == null || x.Id == baby)
                .OrderBy(x => x.DueDate).ThenBy(x => x.Id).ToListAsync(cancellation)
            : [];
        var links = selected.Any(x => x.Key is "taken" or "aankopen" or "fotos")
            ? (await db.RelatedLinks.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(cancellation))
                .ToLookup(x => (x.OwnerType, x.OwnerId))
            : null;

        foreach (var item in selected)
        {
            if (all) pdf.Section(text[item.Label]);
            switch (item.Key)
            {
                case "dashboard": await WriteMemosAsync(pdf, cancellation); break;
                case "babyprofielen": WriteProfiles(pdf, babies); break;
                case "voeding": await WriteFeedingAsync(pdf, babies, now, cancellation); break;
                case "kolven": await WritePumpingAsync(pdf, babies, supportsRange ? baby : null, range, cancellation); break;
                case "gewicht": await WriteMeasurementsAsync(pdf, babies, MeasurementKind.Weight, range, cancellation); break;
                case "temperatuur": await WriteMeasurementsAsync(pdf, babies, MeasurementKind.Temperature, range, cancellation); break;
                case "lengte": await WriteMeasurementsAsync(pdf, babies, MeasurementKind.Length, range, cancellation); break;
                case "taken": await WriteChecklistAsync(pdf, links!, cancellation); break;
                case "aankopen": await WritePurchasesAsync(pdf, links!, cancellation); break;
                case "fotos": await WritePhotosAsync(pdf, links!, cancellation); break;
                case "bestanden": await WriteFilesAsync(pdf, cancellation); break;
                case "chat": await WriteChatAsync(pdf, cancellation); break;
            }
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(pdf.Finish(), "application/pdf", $"babytime-{section}-{local:yyyy-MM-dd}.pdf");
    }

    private async Task WriteMemosAsync(BabyPdfDocument pdf, CancellationToken cancellation)
    {
        var rows = await db.DashboardMemos.AsNoTracking().OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new { x.CreatedAt, x.Text, Name = x.CreatedByUser!.DisplayName }).ToListAsync(cancellation);
        if (rows.Count == 0) pdf.Empty(text["ExportEmpty"]);
        foreach (var row in rows) pdf.Entry(row.Name, DateTimeLabel(row.CreatedAt), row.Text);
    }

    private void WriteProfiles(BabyPdfDocument pdf, List<BabyProfile> babies)
    {
        if (babies.Count == 0) pdf.Empty(text["ExportEmpty"]);
        foreach (var baby in babies)
            pdf.Entry(baby.Nickname, Facts(
                baby.BirthDate is { } birth ? Field("BabyBirthDate", birth.ToString("d")) : null,
                baby.PregnancyStartDate is { } start ? Field("PregnancyStartDate", start.ToString("d")) : null,
                baby.DueDate is { } due ? Field("BabyDueDate", due.ToString("d")) : null), baby.Notes);
    }

    private async Task WriteFeedingAsync(BabyPdfDocument pdf, List<BabyProfile> babies, DateTimeOffset now, CancellationToken cancellation)
    {
        var feedings = (await db.FeedingSessions.AsNoTracking().VisibleInFeeding().Include(x => x.CreatedByUser).OrderBy(x => x.StartedAt)
            .ThenBy(x => x.Id).ToListAsync(cancellation)).ToLookup(x => x.BabyProfileId);
        if (babies.Count == 0) pdf.Empty(text["ExportEmpty"]);

        foreach (var baby in babies)
        {
            pdf.Section(baby.Nickname);
            if (!feedings.Contains(baby.Id)) pdf.Empty(text["ExportEmpty"]);
            foreach (var entry in feedings[baby.Id])
            {
                var sides = (entry.CompletedAt is null ? RunningSides(entry, now) : entry.Sides) switch
                {
                    FeedingSides.Left => DurationLabel(entry, BreastSide.Left, now),
                    FeedingSides.Right => DurationLabel(entry, BreastSide.Right, now),
                    FeedingSides.Both => Facts(DurationLabel(entry, BreastSide.Left, now), DurationLabel(entry, BreastSide.Right, now)),
                    _ => text["FeedingObservationsOnly"]
                };
                var facts = Facts(
                    sides,
                    entry.CompletedAt is null ? text["ExportFeedingActive"] : null,
                    entry.SpitUp == SpitUp.NotRecorded ? null : Field("FeedingSpitLabel", text["FeedingSpitSummary" + entry.SpitUp]),
                    entry.Urine == DiaperObservation.NotRecorded ? null : Field("FeedingUrine", text["FeedingDiaper" + entry.Urine]),
                    entry.Stool == DiaperObservation.NotRecorded ? null : Field("FeedingStool", text["FeedingDiaper" + entry.Stool]),
                    entry.CreatedByUser?.DisplayName);
                pdf.Entry(DateTimeLabel(entry.StartedAt), facts, entry.Notes);
            }
        }
    }

    private async Task WritePumpingAsync(BabyPdfDocument pdf, List<BabyProfile> babies, int? babyId,
        MeasurementRange range, CancellationToken cancellation)
    {
        if (babies.Count == 0) { pdf.Empty(text["ExportEmpty"]); return; }
        var rows = (await PumpingLog.History(db, babyId, range).OrderBy(row => row.PumpedAt)
            .ThenBy(row => row.Id).ToListAsync(cancellation)).ToLookup(row => row.BabyProfileId);
        foreach (var baby in babies)
        {
            pdf.Section(baby.Nickname);
            if (!rows.Contains(baby.Id)) pdf.Empty(text["PumpingEmpty"]);
            foreach (var row in rows[baby.Id])
                pdf.Entry(DateTimeLabel(row.PumpedAt), Facts(Field("FeedingLeft", text.FormatMilkVolume(row.LeftMl)),
                    Field("FeedingRight", text.FormatMilkVolume(row.RightMl)),
                    Field("PumpingTotal", text.FormatMilkVolume(row.TotalMl)),
                    row.DurationMinutes is null ? null : Field("PumpingDuration", text.FormatPumpingDuration(row.DurationMinutes))), row.Notes);
        }
    }

    private async Task WriteMeasurementsAsync(BabyPdfDocument pdf, List<BabyProfile> babies, MeasurementKind kind,
        MeasurementRange range, CancellationToken cancellation)
    {
        if (babies.Count == 0) pdf.Empty(text["ExportEmpty"]);
        var type = MeasurementType.For(kind);
        foreach (var baby in babies)
        {
            pdf.Section(baby.Nickname);
            var rows = await MeasurementHistory.Query(db, kind, baby.Id, range).ToListAsync(cancellation);
            if (rows.Count == 0) { pdf.Empty(text["ExportEmpty"]); continue; }
            pdf.MeasurementChart(kind, rows);
            foreach (var row in rows)
            {
                var value = type.Format(row.Value);
                if (kind == MeasurementKind.Temperature) value = Facts(value, text["Temperature" + TemperatureReading.Status(row.Value)]);
                pdf.Entry(DateTimeLabel(row.MeasuredAt), value);
            }
        }
    }

    private async Task WriteChecklistAsync(BabyPdfDocument pdf, ILookup<(RelatedLinkOwnerType, int), RelatedLink> links, CancellationToken cancellation)
    {
        var rows = await db.ChecklistItems.AsNoTracking().Include(x => x.AssignedUser)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(cancellation);
        if (rows.Count == 0) pdf.Empty(text["ExportEmpty"]);
        foreach (var row in rows)
        {
            pdf.Entry(row.Title, Facts(text["ExportCategory" + row.Category], text["ExportStatus" + row.Status],
                text["ExportPriority" + row.Priority], row.DueDate is { } due ? Field("DueDate", due.ToString("d")) : null,
                row.PregnancyWeek is { } week ? Field("PregnancyWeek", week.ToString()) : null,
                row.CompletedDate is { } completed ? Field("CompletedDate", DateTimeLabel(completed)) : null,
                row.AssignedUser?.DisplayName), row.Description);
            if (row.PhotoPath is { } photo) WritePhoto(pdf, photo, "checklist");
            WriteLinks(pdf, links[(RelatedLinkOwnerType.ChecklistItem, row.Id)]);
        }
    }

    private async Task WritePurchasesAsync(BabyPdfDocument pdf, ILookup<(RelatedLinkOwnerType, int), RelatedLink> links, CancellationToken cancellation)
    {
        var rows = await db.PurchaseItems.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync(cancellation);
        if (rows.Count == 0) { pdf.Empty(text["ExportEmpty"]); return; }
        pdf.Entry(text["EstimatedTotal"], Money(rows.Sum(x => x.EstimatedPrice * x.Quantity)));
        foreach (var row in rows)
        {
            pdf.Entry(row.Title, Facts(text["ExportCategory" + row.Category], $"{row.Quantity} × {Money(row.EstimatedPrice)}",
                row.IsPurchased ? text["Purchased"] : text["StillNeeded"]), row.Notes);
            WriteLinks(pdf, links[(RelatedLinkOwnerType.PurchaseItem, row.Id)]);
        }
    }

    private async Task WritePhotosAsync(BabyPdfDocument pdf, ILookup<(RelatedLinkOwnerType, int), RelatedLink> links, CancellationToken cancellation)
    {
        var rows = await db.BabyPhotos.AsNoTracking().OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToListAsync(cancellation);
        if (rows.Count == 0) pdf.Empty(text["ExportEmpty"]);
        foreach (var row in rows)
        {
            pdf.Entry(row.OriginalFileName, DateTimeLabel(row.CreatedAt), row.Caption);
            WritePhoto(pdf, row.Path, "photos");
            WriteLinks(pdf, links[(RelatedLinkOwnerType.BabyPhoto, row.Id)]);
        }
    }

    private async Task WriteFilesAsync(BabyPdfDocument pdf, CancellationToken cancellation)
    {
        var rows = await db.UploadedFiles.AsNoTracking().OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToListAsync(cancellation);
        if (rows.Count == 0) { pdf.Empty(text["ExportEmpty"]); return; }
        pdf.Empty(text["ExportFileHint"]);
        foreach (var row in rows)
        {
            pdf.Entry(row.OriginalFileName, Facts(DateTimeLabel(row.CreatedAt), $"{row.SizeBytes:N0} B", row.ContentType));
            pdf.Link(text["OpenFile"], $"{Request.Scheme}://{Request.Host}{Request.PathBase}{AppRoutes.Download(row.Id)}");
        }
    }

    private async Task WriteChatAsync(BabyPdfDocument pdf, CancellationToken cancellation)
    {
        var rows = await db.ChatMessages.AsNoTracking().OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new { x.CreatedAt, x.Text, Name = x.CreatedByUser!.DisplayName }).ToListAsync(cancellation);
        if (rows.Count == 0) pdf.Empty(text["ExportEmpty"]);
        foreach (var row in rows) pdf.Entry(row.Name, DateTimeLabel(row.CreatedAt), row.Text);
    }

    private void WritePhoto(BabyPdfDocument pdf, string path, string folder)
    {
        var prefix = $"/uploads/{folder}/";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { pdf.Empty(text["ExportPhotoUnavailable"]); return; }
        var name = path[prefix.Length..];
        if (name.Length != 36 || !name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || !Guid.TryParseExact(name[..32], "N", out _))
        {
            pdf.Empty(text["ExportPhotoUnavailable"]);
            return;
        }

        var file = Path.Combine(environment.WebRootPath, "uploads", folder, name);
        if (!System.IO.File.Exists(file) || !pdf.Photo(file)) pdf.Empty(text["ExportPhotoUnavailable"]);
    }

    private static void WriteLinks(BabyPdfDocument pdf, IEnumerable<RelatedLink> links)
    {
        foreach (var link in links) pdf.Link(link.Title, link.Url);
    }

    private static FeedingSides RunningSides(FeedingSession entry, DateTimeOffset now)
    {
        bool Used(BreastSide side) => entry.ActiveSide == side || entry.Duration(side, now) > TimeSpan.Zero;
        return (Used(BreastSide.Left), Used(BreastSide.Right)) switch
        {
            (true, true) => FeedingSides.Both,
            (true, false) => FeedingSides.Left,
            (false, true) => FeedingSides.Right,
            _ => entry.Sides
        };
    }

    private string DurationLabel(FeedingSession entry, BreastSide side, DateTimeOffset now)
    {
        var duration = entry.Duration(side, now);
        var label = text[side == BreastSide.Left ? "FeedingLeft" : "FeedingRight"];
        return duration == TimeSpan.Zero ? label : $"{label} {duration.TotalMinutes:0.##} {text["FeedingMinutesShort"]}";
    }

    private string Field(string key, string value) => $"{text[key]}: {value}";
    private static string Facts(params string?[] values) => string.Join("  ·  ", values.Where(value => !string.IsNullOrWhiteSpace(value)));
    private static string DateTimeLabel(DateTimeOffset date) => FeedingTime.Local(date).ToString("g");
    private static string Money(decimal amount) => $"€ {amount:N2}";
}
