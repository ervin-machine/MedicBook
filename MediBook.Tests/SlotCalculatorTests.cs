using MedicBook.Services.Scheduling;

namespace MediBook.Tests;

/// <summary>Pokriva slucajeve iz AC T-043: prazan, djelimicno zauzet i potpuno zauzet dan, plus prosla vremena.</summary>
public class SlotCalculatorTests
{
    // Fiksni datumi: test daje isti rezultat bez obzira kada se pokrene.
    private static readonly DateOnly Monday = new(2027, 1, 4);
    private static readonly DateTime WeekBefore = new(2026, 12, 28, 0, 0, 0);

    // 08:00-10:00 po 30 min = 4 termina: 08:00, 08:30, 09:00, 09:30
    private static readonly ScheduleInterval Morning = new(new TimeOnly(8, 0), new TimeOnly(10, 0), 30);

    private static DateTime At(int hour, int minute) => Monday.ToDateTime(new TimeOnly(hour, minute));

    [Fact]
    public void DayWithoutSchedule_ReturnsEmpty()
    {
        var slots = SlotCalculator.GetAvailableSlots(Monday, [], [], WeekBefore);

        Assert.Empty(slots);
    }

    [Fact]
    public void FreeDay_ReturnsAllSlots()
    {
        var slots = SlotCalculator.GetAvailableSlots(Monday, [Morning], [], WeekBefore);

        Assert.Equal(4, slots.Count);
        Assert.Equal(At(8, 0), slots[0].Start);
        Assert.Equal(At(10, 0), slots[^1].End);
    }

    [Fact]
    public void PartiallyBookedDay_SkipsBookedSlot()
    {
        var booked = new[] { new TimeSlot(At(8, 30), At(9, 0)) };

        var slots = SlotCalculator.GetAvailableSlots(Monday, [Morning], booked, WeekBefore);

        Assert.Equal(3, slots.Count);
        Assert.DoesNotContain(slots, s => s.Start == At(8, 30));
    }

    [Fact]
    public void FullyBookedDay_ReturnsEmpty()
    {
        var booked = new[]
        {
            new TimeSlot(At(8, 0), At(8, 30)),
            new TimeSlot(At(8, 30), At(9, 0)),
            new TimeSlot(At(9, 0), At(9, 30)),
            new TimeSlot(At(9, 30), At(10, 0)),
        };

        var slots = SlotCalculator.GetAvailableSlots(Monday, [Morning], booked, WeekBefore);

        Assert.Empty(slots);
    }

    [Fact]
    public void Today_SkipsSlotsThatAlreadyStarted()
    {
        var now = At(8, 45);

        var slots = SlotCalculator.GetAvailableSlots(Monday, [Morning], [], now);

        Assert.Equal([At(9, 0), At(9, 30)], slots.Select(s => s.Start));
    }

    [Fact]
    public void BookingWithDifferentLength_BlocksEveryOverlappingSlot()
    {
        // Termin zakazan dok je trajanje bilo drugacije: 08:15-08:45 pokriva dio slota 08:00 i dio slota 08:30.
        var booked = new[] { new TimeSlot(At(8, 15), At(8, 45)) };

        var slots = SlotCalculator.GetAvailableSlots(Monday, [Morning], booked, WeekBefore);

        Assert.Equal([At(9, 0), At(9, 30)], slots.Select(s => s.Start));
    }

    [Fact]
    public void TwoIntervals_ReturnsSlotsFromBothInTimeOrder()
    {
        var afternoon = new ScheduleInterval(new TimeOnly(16, 0), new TimeOnly(17, 0), 30);

        // Namjerno obrnut redoslijed na ulazu: rezultat mora biti sortiran po vremenu.
        var slots = SlotCalculator.GetAvailableSlots(Monday, [afternoon, Morning], [], WeekBefore);

        Assert.Equal(6, slots.Count);
        Assert.Equal(At(8, 0), slots[0].Start);
        Assert.Equal(At(16, 30), slots[^1].Start);
    }
}