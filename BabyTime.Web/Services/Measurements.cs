using BabyTime.Data;
using BabyTime.Models;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Services;

public sealed record Measurement(Guid Id, int Revision, DateTimeOffset MeasuredAt, decimal Value);

public readonly record struct MeasurementRange(DateOnly? From, DateOnly? To)
{
    public bool IsValid => From is null || To is null || From <= To;

    public DateTimeOffset? Start => From is { } date && date > DateOnly.MinValue ? FeedingTime.ToUtc(date.ToDateTime(TimeOnly.MinValue)) : null;
    public DateTimeOffset? End => To is { } date && date < DateOnly.MaxValue ? FeedingTime.DayBounds(date).End : null;
}

public sealed record MeasurementType(string Route, string Label, string Unit, string Example, decimal Min, decimal Max, decimal Step)
{
    public static MeasurementType For(MeasurementKind kind) => kind switch
    {
        MeasurementKind.Weight => new("gewicht", "Weight", "g", "3250", 1, 99999, 50),
        MeasurementKind.Temperature => new("temperatuur", "Temperature", "°C", "36,8", 0, 100, .5m),
        MeasurementKind.Length => new("lengte", "Length", "cm", "51,5", .1m, 300, .5m),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public string Number(decimal value) => value.ToString(Unit == "g" ? "N0" : "0.0");
    public string Format(decimal value) => $"{Number(value)} {Unit}";
}

public readonly record struct MeasurementAxis(decimal Lower, decimal Upper, decimal Step)
{
    public IEnumerable<decimal> Ticks()
    {
        for (var tick = Lower; tick <= Upper; tick += Step) yield return tick;
    }

    public static MeasurementAxis For(MeasurementKind kind, IReadOnlyList<Measurement> points)
    {
        var min = points.Min(point => point.Value);
        var max = points.Max(point => point.Value);
        if (kind == MeasurementKind.Temperature)
        {
            min = Math.Min(min, TemperatureReading.ColdLimit);
            max = Math.Max(max, TemperatureReading.FeverLimit);
        }

        var increment = MeasurementType.For(kind).Step;
        var step = Math.Max(increment, Math.Ceiling((max - min) / (4 * increment)) * increment);
        var lower = Math.Max(0, Math.Floor((min - step / 4) / step) * step);
        var upper = Math.Ceiling((max + step / 4) / step) * step;
        return new(lower, upper, step);
    }
}

public static class TemperatureReading
{
    public const decimal ColdLimit = 36m, NormalMinimum = 36.5m, NormalMaximum = 37.5m, FeverLimit = 38m;

    public static string Status(decimal value) => value switch
    {
        < ColdLimit => "Low",
        < NormalMinimum => "Cool",
        <= NormalMaximum => "Normal",
        < FeverLimit => "Warm",
        _ => "High"
    };
}

public static class MeasurementHistory
{
    public static IQueryable<Measurement> Query(ApplicationDbContext db, MeasurementKind kind, int babyId, MeasurementRange range)
    {
        var rows = kind == MeasurementKind.Weight
            ? db.WeightMeasurements.AsNoTracking().Where(row => row.BabyProfileId == babyId)
                .Select(row => new { row.Id, row.Revision, row.MeasuredAt, Value = (decimal)row.Grams })
            : db.HealthMeasurements.AsNoTracking().Where(row => row.BabyProfileId == babyId && row.Kind == kind)
                .Select(row => new { row.Id, row.Revision, row.MeasuredAt, row.Value });
        if (range.Start is { } start) rows = rows.Where(row => row.MeasuredAt >= start);
        if (range.End is { } end) rows = rows.Where(row => row.MeasuredAt < end);
        return rows.OrderBy(row => row.MeasuredAt).ThenBy(row => row.Id)
            .Select(row => new Measurement(row.Id, row.Revision, row.MeasuredAt, row.Value));
    }
}
