using BabyTime.Models;
using BabyTime.Services;
using Xunit;

namespace BabyTime.Tests;

public sealed class MeasurementTests
{
    [Theory]
    [InlineData(359, "Low")]
    [InlineData(360, "Cool")]
    [InlineData(364, "Cool")]
    [InlineData(365, "Normal")]
    [InlineData(375, "Normal")]
    [InlineData(376, "Warm")]
    [InlineData(379, "Warm")]
    [InlineData(380, "High")]
    public void TemperatureStatusUsesDisplayedBoundaries(int tenths, string expected)
    {
        Assert.Equal(expected, TemperatureReading.Status(tenths / 10m));
    }

    [Fact]
    public void RangeIncludesTheWholeAmsterdamDayWhenSummerTimeStarts()
    {
        var date = new DateOnly(2026, 3, 29);
        var range = new MeasurementRange(date, date);

        Assert.True(range.IsValid);
        Assert.Equal(new DateTimeOffset(2026, 3, 28, 23, 0, 0, TimeSpan.Zero), range.Start);
        Assert.Equal(new DateTimeOffset(2026, 3, 29, 22, 0, 0, TimeSpan.Zero), range.End);
        Assert.False(new MeasurementRange(date.AddDays(1), date).IsValid);
    }

    [Fact]
    public void TemperatureChartIncludesAllZonesForOneNormalReading()
    {
        var axis = MeasurementAxis.For(MeasurementKind.Temperature,
            [new Measurement(Guid.Empty, 0, DateTimeOffset.UnixEpoch, 37m)]);

        Assert.True(axis.Lower < TemperatureReading.ColdLimit);
        Assert.True(axis.Upper > TemperatureReading.FeverLimit);
        Assert.Contains(TemperatureReading.NormalMinimum, axis.Ticks());
        Assert.Contains(TemperatureReading.NormalMaximum, axis.Ticks());
    }
}
