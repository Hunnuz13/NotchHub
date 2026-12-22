using System;
using System.Collections.Generic;
using System.Linq;
using NotchHub;
using Xunit;

/// Isha in Ramadan. The Mac tests (Tests/macOS) check the same days.
public class PrayerTimesTests
{
    static double IshaDelay(string day, CalcMethod method, int offset = 0)
    {
        var t = PrayerCalculator.Times(DateTime.Parse(day), 21.4225, 39.8262, method, false, offset);
        return (t[Prayer.Isha] - t[Prayer.Maghrib]).TotalMinutes;
    }

    // Ramadan 1447 has 30 days (18 Feb – 19 Mar 2026), Ramadan 1448 has 29 (8 Feb – 8 Mar 2027)
    [Theory]
    [InlineData("2026-02-17", 90)]  // day before Ramadan
    [InlineData("2026-02-18", 120)] // 1 Ramadan
    [InlineData("2026-03-19", 120)] // 30 Ramadan
    [InlineData("2026-03-20", 90)]  // 1 Shawwal
    [InlineData("2027-02-07", 90)]
    [InlineData("2027-02-08", 120)]
    [InlineData("2027-03-08", 120)]
    [InlineData("2027-03-09", 90)]
    public void UmmAlQuraIshaIsLaterInRamadanOnly(string day, double minutes)
    {
        Assert.Equal(minutes, IshaDelay(day, CalcMethod.Makkah));
        Assert.Equal(minutes, IshaDelay($"{day} 23:59", CalcMethod.Makkah));
        Assert.Equal(90, IshaDelay(day, CalcMethod.Qatar));
    }

    // The Hijri date adjustment moves both ends of Ramadan
    [Theory]
    [InlineData(-2, "2027-02-10", "2027-03-10")]
    [InlineData(-1, "2027-02-09", "2027-03-09")]
    [InlineData(1, "2027-02-07", "2027-03-07")]
    [InlineData(2, "2027-02-06", "2027-03-06")]
    public void RamadanFollowsTheHijriAdjustment(int offset, string first, string last)
    {
        string Day(string d, int add) => DateTime.Parse(d).AddDays(add).ToString("yyyy-MM-dd");
        Assert.Equal(90, IshaDelay(Day(first, -1), CalcMethod.Makkah, offset));
        Assert.Equal(120, IshaDelay(first, CalcMethod.Makkah, offset));
        Assert.Equal(120, IshaDelay(last, CalcMethod.Makkah, offset));
        Assert.Equal(90, IshaDelay(Day(last, 1), CalcMethod.Makkah, offset));
    }

    public static IEnumerable<object[]> OtherMethods =>
        Enum.GetValues<CalcMethod>().Where(m => m != CalcMethod.Makkah).Select(m => new object[] { m });

    [Theory]
    [MemberData(nameof(OtherMethods))]
    public void OtherMethodsAreTheSameInRamadan(CalcMethod method) =>
        Assert.Equal(method.Params(ramadan: false), method.Params(ramadan: true));
}
