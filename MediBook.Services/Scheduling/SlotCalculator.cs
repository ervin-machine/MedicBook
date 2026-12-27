namespace MediBook.Services.Scheduling;


/// <summary>Jedan interval radnog vremena, npr. 08:00-14:00, termini po 30 min.</summary>
public record ScheduleInterval(TimeOnly Start, TimeOnly End, int SlotMinutes);

/// <summary>Vremenski raspon termina (slobodnog ili zauzetog).</summary>
public record TimeSlot(DateTime Start, DateTime End);

/// <summary>
/// Racuna slobodne termine bez pristupa bazi i bez DateTime.Now:
/// sve sto treba dobija kroz parametre, pa je ponasanje uvijek isto i lako se testira.
/// </summary>
public static class SlotCalculator
{
    public static IReadOnlyList<TimeSlot> GetAvailableSlots(
        DateOnly date,
        IEnumerable<ScheduleInterval> intervals,
        IEnumerable<TimeSlot> booked,
        DateTime now
    )
    {
        var bookedList = booked.ToList();
        var result = new List<TimeSlot>();

        foreach (var interval in intervals.OrderBy(i => i.Start))
        {
            var intervalStart = date.ToDateTime(interval.Start);
            var intervalEnd = date.ToDateTime(interval.End);

            for(var slotStart = intervalStart;
                slotStart.AddMinutes(interval.SlotMinutes) <= intervalEnd;
                slotStart = slotStart.AddMinutes(interval.SlotMinutes))
            {
                var slotEnd = slotStart.AddMinutes(interval.SlotMinutes);
                
                if(slotStart <= now)
                {
                    continue;
                }

                if (bookedList.Any(b => slotStart < b.End && b.Start < slotEnd))
                {
                    continue;
                }

                result.Add(new TimeSlot(slotStart, slotEnd));
            }
        }

        return result;
    }
}