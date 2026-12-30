using System.Text;
using MedicBook.Model.Enums;
using MedicBook.Services.Database.Configurations;
using MedicBook.Services.Database.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediBook.Services.Database.Seed;

/// <summary>
/// Puni praznu bazu testnim podacima. Pokrece se pri startu API-ja, nakon migracija.
/// Ako baza vec ima korisnike, ne radi nista (idempotentno).
/// </summary>
public static class DataSeeder
{
    /// <summary>Lozinka svih seed korisnika (desktop/test, doktor/test, mobile/test...).</summary>
    public const string DefaultPassword = "test";

    private static readonly PasswordHasher<ApplicationUser> Hasher = new();

    public static async Task SeedAsync(MediBookDbContext db, ILogger logger, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct))
        {
            logger.LogInformation("Seed preskočen: baza već sadrži korisnike");
            return;
        }

        logger.LogInformation("Pokrećem seed podataka...");

        // EnableRetryOnFailure ne dozvoljava rucnu transakciju van execution strategy-ja.
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            // Ako je prvi pokusaj pao pa se ponavlja, ocisti entitete iz prethodnog pokusaja.
            db.ChangeTracker.Clear();
            var ctx = new SeedContext();

            await using var transaction = await db.Database.BeginTransactionAsync(ct);

            await SeedReferenceDataAsync(db, ctx, ct);
            await SeedUsersAsync(db, ctx, ct);
            await SeedAppointmentsAsync(db, ctx, ct);
            await SeedPatientActivityAsync(db, ctx, ct);

            await transaction.CommitAsync(ct);

            logger.LogInformation(
                "Seed završen: {Doctors} doktora, {Patients} pacijenata, {Appointments} termina",
                ctx.Doctors.Count, ctx.Patients.Count, ctx.Appointments.Count);
        });
    }

    // ------------------------------------------------------------------
    // 1. Referentni podaci
    // ------------------------------------------------------------------
    private static async Task SeedReferenceDataAsync(MediBookDbContext db, SeedContext ctx, CancellationToken ct)
    {
        foreach (var (countryName, cityNames) in SeedData.CountriesWithCities)
        {
            var country = new Country { Name = countryName };
            foreach (var cityName in cityNames)
            {
                var city = new City { Name = cityName, Country = country };
                ctx.Cities[cityName] = city;
                db.Cities.Add(city);   // drzava se doda sama, preko navigacije
            }
        }

        foreach (var seed in SeedData.Specializations)
        {
            var specialization = new Specialization { Name = seed.Name, Description = seed.Description, Keywords = seed.Keywords };
            ctx.Specializations[seed.Name] = specialization;
            db.Specializations.Add(specialization);
        }

        foreach (var name in SeedData.BloodTypes)
        {
            var bloodType = new BloodType { Name = name };
            ctx.BloodTypes.Add(bloodType);
            db.BloodTypes.Add(bloodType);
        }

        foreach (var (name, description, isIdentity) in SeedData.DocumentTypes)
        {
            var documentType = new DocumentType { Name = name, Description = description, IsIdentityDocument = isIdentity };
            ctx.DocumentTypes[name] = documentType;
            db.DocumentTypes.Add(documentType);
        }

        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------
    // 2. Korisnici, doktori, pacijenti, uloge
    // ------------------------------------------------------------------
    private static async Task SeedUsersAsync(MediBookDbContext db, SeedContext ctx, CancellationToken ct)
    {
        ctx.Admin = CreateUser("desktop", "admin@medibook.ba", "Admin", "MediBook", "+38761000001");
        db.Users.Add(ctx.Admin);

        for (var i = 0; i < SeedData.Doctors.Length; i++)
        {
            var seed = SeedData.Doctors[i];
            var doctor = new Doctor
            {
                User = CreateUser(seed.UserName, $"{seed.UserName}@medibook.ba", seed.FirstName, seed.LastName, $"+3876110{i:D4}"),
                Specialization = ctx.Specializations[seed.Specialization],
                City = ctx.Cities[seed.City],
                OfficeAddress = seed.Address,
                Biography = seed.Bio,
                ConsultationPrice = seed.Price,
                Schedules = BuildSchedule(i)
            };
            ctx.Doctors.Add(doctor);
            db.Doctors.Add(doctor);
        }

        for (var i = 0; i < SeedData.Patients.Length; i++)
        {
            var seed = SeedData.Patients[i];
            var patient = new Patient
            {
                User = CreateUser(seed.UserName, $"{seed.UserName}@medibook.ba", seed.FirstName, seed.LastName, $"+3876220{i:D4}"),
                DateOfBirth = seed.DateOfBirth,
                City = ctx.Cities[seed.City],
                BloodType = ctx.BloodTypes[i % ctx.BloodTypes.Count],
                Address = $"Ulica {i + 1}, {seed.City}"
            };
            ctx.Patients.Add(patient);
            db.Patients.Add(patient);
        }

        // Prvi SaveChanges dodijeli Id-eve korisnicima; tek onda mozemo vezati uloge.
        await db.SaveChangesAsync(ct);

        db.UserRoles.Add(new IdentityUserRole<int> { UserId = ctx.Admin.Id, RoleId = RoleConfiguration.AdminRoleId });
        foreach (var doctor in ctx.Doctors)
        {
            db.UserRoles.Add(new IdentityUserRole<int> { UserId = doctor.UserId, RoleId = RoleConfiguration.DoctorRoleId });
        }
        foreach (var patient in ctx.Patients)
        {
            db.UserRoles.Add(new IdentityUserRole<int> { UserId = patient.UserId, RoleId = RoleConfiguration.PatientRoleId });
        }

        await db.SaveChangesAsync(ct);
    }

    private static ApplicationUser CreateUser(string userName, string email, string firstName, string lastName, string phone)
    {
        var user = new ApplicationUser
        {
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = phone,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        };
        user.PasswordHash = Hasher.HashPassword(user, DefaultPassword);
        return user;
    }

    /// <summary>Tri razlicita obrasca radnog vremena, da slobodni termini ne izgledaju isto kod svih.</summary>
    private static List<DoctorSchedule> BuildSchedule(int doctorIndex)
    {
        static DoctorSchedule Interval(DayOfWeek day, int fromHour, int toHour, int slotMinutes) => new()
        {
            DayOfWeek = day,
            StartTime = new TimeOnly(fromHour, 0),
            EndTime = new TimeOnly(toHour, 0),
            SlotDurationMinutes = slotMinutes
        };

        var schedule = new List<DoctorSchedule>();

        if (doctorIndex % 2 == 0)
        {
            // Jutarnja smjena, ponedjeljak-petak
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                schedule.Add(Interval(day, 8, 14, 30));
            }
        }
        else
        {
            // Popodne pon/sri/pet, jutro uto/cet
            schedule.Add(Interval(DayOfWeek.Monday, 12, 18, 20));
            schedule.Add(Interval(DayOfWeek.Wednesday, 12, 18, 20));
            schedule.Add(Interval(DayOfWeek.Friday, 12, 18, 20));
            schedule.Add(Interval(DayOfWeek.Tuesday, 8, 12, 30));
            schedule.Add(Interval(DayOfWeek.Thursday, 8, 12, 30));
        }

        if (doctorIndex % 3 == 0)
        {
            schedule.Add(Interval(DayOfWeek.Saturday, 9, 12, 30));
        }

        return schedule;
    }

    // ------------------------------------------------------------------
    // 3. Termini sa historijom, placanjima, nalazima i recenzijama
    // ------------------------------------------------------------------
    private static async Task SeedAppointmentsAsync(MediBookDbContext db, SeedContext ctx, CancellationToken ct)
    {
        var today = DateTime.Today;

        for (var i = 0; i < ctx.Patients.Count; i++)
        {
            var patient = ctx.Patients[i];

            // Test pacijent "mobile" ima historiju kod kardiologa i neurologa,
            // pa recommender odmah ima jasan profil (content-based preporuke).
            string?[] preferred = i == 0 ? ["Kardiologija", "Neurologija", "Kardiologija"] : [null, null, null];

            foreach (var specialization in preferred)
            {
                AddAppointment(ctx, patient, PickDoctor(ctx, specialization), today.AddDays(-90), today.AddDays(-1), AppointmentStatusEnum.Completed);
            }
            AddAppointment(ctx, patient, PickDoctor(ctx, null), today.AddDays(-45), today.AddDays(-1), AppointmentStatusEnum.Cancelled);
            AddAppointment(ctx, patient, PickDoctor(ctx, null), today.AddDays(1), today.AddDays(14), AppointmentStatusEnum.Confirmed);
            AddAppointment(ctx, patient, PickDoctor(ctx, null), today.AddDays(2), today.AddDays(21), AppointmentStatusEnum.Pending);
        }

        db.Appointments.AddRange(ctx.Appointments);
        await db.SaveChangesAsync(ct);

        // Prosjecna ocjena i broj recenzija na doktoru (vidi dio 2: cuvaju se, ne racunaju pri citanju).
        foreach (var doctor in ctx.Doctors)
        {
            var ratings = ctx.Appointments
                .Where(a => a.DoctorId == doctor.Id && a.Review != null)
                .Select(a => a.Review!.Rating)
                .ToList();

            doctor.ReviewCount = ratings.Count;
            doctor.AvgRating = ratings.Count == 0 ? 0 : Math.Round((decimal)ratings.Average(), 2);
        }

        await db.SaveChangesAsync(ct);
    }

    private static Doctor PickDoctor(SeedContext ctx, string? specialization)
    {
        var candidates = specialization is null
            ? ctx.Doctors
            : ctx.Doctors.Where(d => d.Specialization.Name == specialization).ToList();
        return candidates[ctx.Random.Next(candidates.Count)];
    }

    private static void AddAppointment(SeedContext ctx, Patient patient, Doctor doctor, DateTime from, DateTime to, AppointmentStatusEnum status)
    {
        var slot = FindFreeSlot(ctx, doctor, patient, from, to);
        if (slot is null)
        {
            return;   // doktor nema slobodan termin u tom periodu: preskoci
        }

        var (start, end) = slot.Value;
        var random = ctx.Random;

        // Rezervacija napravljena 2-10 dana prije termina, ali nikad u buducnosti.
        var createdLocal = start.AddDays(-random.Next(2, 10));
        if (createdLocal > DateTime.Now)
        {
            createdLocal = DateTime.Now.AddHours(-random.Next(1, 48));
        }
        var createdAt = createdLocal.ToUniversalTime();
        var endUtc = end.ToUniversalTime();

        var appointment = new Appointment
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            StatusId = (int)status,
            StartTime = start,
            EndTime = end,
            Reason = Pick(random, SeedData.Reasons),
            Price = doctor.ConsultationPrice,
            CreatedAt = createdAt,
            ReminderSent = status == AppointmentStatusEnum.Completed
        };

        // Audit trag uvijek pocinje kreiranjem od strane pacijenta.
        appointment.StatusHistory.Add(History(null, AppointmentStatusEnum.Pending, patient.UserId, createdAt));

        switch (status)
        {
            case AppointmentStatusEnum.Confirmed:
                appointment.StatusHistory.Add(History(AppointmentStatusEnum.Pending, AppointmentStatusEnum.Confirmed, doctor.UserId, createdAt.AddHours(2)));
                if (random.NextDouble() < 0.5)
                {
                    AddPayment(appointment, createdAt.AddHours(3));
                }
                break;

            case AppointmentStatusEnum.Completed:
                appointment.StatusHistory.Add(History(AppointmentStatusEnum.Pending, AppointmentStatusEnum.Confirmed, doctor.UserId, createdAt.AddHours(2)));
                appointment.StatusHistory.Add(History(AppointmentStatusEnum.Confirmed, AppointmentStatusEnum.Completed, doctor.UserId, endUtc));
                AddPayment(appointment, createdAt.AddHours(3));
                AddClinicalData(ctx, appointment, doctor, endUtc);
                if (random.NextDouble() < 0.8)
                {
                    appointment.Review = new Review
                    {
                        PatientId = patient.Id,
                        DoctorId = doctor.Id,
                        Rating = random.Next(3, 6),   // 3, 4 ili 5
                        Comment = Pick(random, SeedData.ReviewComments),
                        CreatedAt = endUtc.AddDays(1)
                    };
                }
                break;

            case AppointmentStatusEnum.Cancelled:
                var reason = Pick(random, SeedData.RejectionReasons);
                appointment.CancellationReason = reason;
                appointment.StatusHistory.Add(History(AppointmentStatusEnum.Pending, AppointmentStatusEnum.Cancelled, ctx.Admin.Id, createdAt.AddHours(3), reason));
                break;
        }

        ctx.Appointments.Add(appointment);
    }

    /// <summary>
    /// Trazi nasumican slot koji postoji u rasporedu doktora i nije zauzet
    /// ni kod doktora ni kod pacijenta. Isto pravilo kasnije provjerava API (T-043, T-051).
    /// </summary>
    private static (DateTime Start, DateTime End)? FindFreeSlot(SeedContext ctx, Doctor doctor, Patient patient, DateTime from, DateTime to)
    {
        var random = ctx.Random;
        var days = (to.Date - from.Date).Days;
        var wantsFuture = from.Date >= DateTime.Today;

        for (var attempt = 0; attempt < 100; attempt++)
        {
            var day = from.Date.AddDays(random.Next(days + 1));
            var intervals = doctor.Schedules.Where(s => s.DayOfWeek == day.DayOfWeek).ToList();
            if (intervals.Count == 0)
            {
                continue;   // doktor ne radi taj dan
            }

            var interval = intervals[random.Next(intervals.Count)];
            var fromMinutes = interval.StartTime.Hour * 60 + interval.StartTime.Minute;
            var toMinutes = interval.EndTime.Hour * 60 + interval.EndTime.Minute;
            var slotCount = (toMinutes - fromMinutes) / interval.SlotDurationMinutes;
            if (slotCount <= 0)
            {
                continue;
            }

            var start = day.AddMinutes(fromMinutes + random.Next(slotCount) * interval.SlotDurationMinutes);
            var end = start.AddMinutes(interval.SlotDurationMinutes);

            if (wantsFuture ? start <= DateTime.Now : end >= DateTime.Now)
            {
                continue;
            }
            if (ctx.DoctorSlots.Contains((doctor.Id, start)))
            {
                continue;
            }

            var patientSlots = ctx.PatientSlots.TryGetValue(patient.Id, out var list) ? list : ctx.PatientSlots[patient.Id] = [];
            if (patientSlots.Any(s => s.Start < end && start < s.End))
            {
                continue;   // pacijent vec ima termin koji se preklapa
            }

            ctx.DoctorSlots.Add((doctor.Id, start));
            patientSlots.Add((start, end));
            return (start, end);
        }

        return null;
    }

    private static AppointmentStatusHistory History(AppointmentStatusEnum? oldStatus, AppointmentStatusEnum newStatus,
                                                    int changedByUserId, DateTime changedAt, string? reason = null) => new()
    {
        OldStatusId = (int?)oldStatus,
        NewStatusId = (int)newStatus,
        ChangedByUserId = changedByUserId,
        ChangedAt = changedAt,
        Reason = reason
    };

    private static void AddPayment(Appointment appointment, DateTime paidAt)
    {
        appointment.IsPaid = true;
        appointment.Payments.Add(new Payment
        {
            Amount = appointment.Price,
            Currency = "bam",
            Status = PaymentStatus.Paid,
            StripePaymentIntentId = $"pi_seed_{Guid.NewGuid():N}",
            CreatedAt = paidAt,
            PaidAt = paidAt
        });
    }

    private static void AddClinicalData(SeedContext ctx, Appointment appointment, Doctor doctor, DateTime createdAt)
    {
        var clinical = SeedData.Clinical[doctor.Specialization.Name];

        var record = new MedicalRecord
        {
            PatientId = appointment.PatientId,
            DoctorId = doctor.Id,
            Diagnosis = clinical.Diagnosis,
            Findings = clinical.Findings,
            Therapy = clinical.Therapy,
            CreatedAt = createdAt
        };

        if (ctx.Random.NextDouble() < 0.6)
        {
            record.Prescriptions.Add(new Prescription
            {
                PatientId = appointment.PatientId,
                DoctorId = doctor.Id,
                IssuedAt = createdAt,
                Items =
                {
                    new PrescriptionItem { MedicationName = clinical.Medication, Dosage = clinical.Dosage, Instructions = clinical.Instructions }
                }
            });
        }

        appointment.MedicalRecord = record;
    }

    // ------------------------------------------------------------------
    // 4. Aktivnost pacijenata: pretrage, notifikacije, osiguranje, dokument
    // ------------------------------------------------------------------
    private static async Task SeedPatientActivityAsync(MediBookDbContext db, SeedContext ctx, CancellationToken ct)
    {
        var mobile = ctx.Patients[0];
        var now = DateTime.UtcNow;

        // Pretrage test pacijenta: potvrduju profil "srce + glava" za recommender.
        var mobileSearches = new (string Term, string Specialization, int DaysAgo)[]
        {
            ("kardiolog", "Kardiologija", 20),
            ("visok pritisak", "Kardiologija", 15),
            ("glavobolja", "Neurologija", 10),
            ("migrena", "Neurologija", 3),
        };
        foreach (var (term, specialization, daysAgo) in mobileSearches)
        {
            db.SearchHistory.Add(new SearchHistory
            {
                PatientId = mobile.Id,
                SearchTerm = term,
                SpecializationId = ctx.Specializations[specialization].Id,
                CityId = ctx.Cities["Sarajevo"].Id,
                SearchedAt = now.AddDays(-daysAgo)
            });
        }

        // Ostali pacijenti: po dvije nasumicne pretrage.
        var specializations = ctx.Specializations.Values.ToList();
        foreach (var patient in ctx.Patients.Skip(1))
        {
            for (var k = 0; k < 2; k++)
            {
                var specialization = specializations[ctx.Random.Next(specializations.Count)];
                db.SearchHistory.Add(new SearchHistory
                {
                    PatientId = patient.Id,
                    SearchTerm = specialization.Name.ToLowerInvariant(),
                    SpecializationId = specialization.Id,
                    SearchedAt = now.AddDays(-ctx.Random.Next(1, 30))
                });
            }
        }

        // Notifikacije za test pacijenta, za odgovarajuce termine.
        var mobileAppointments = ctx.Appointments.Where(a => a.PatientId == mobile.Id).ToList();

        var confirmed = mobileAppointments.FirstOrDefault(a => a.StatusId == (int)AppointmentStatusEnum.Confirmed);
        if (confirmed is not null)
        {
            db.Notifications.Add(new Notification
            {
                UserId = mobile.UserId,
                AppointmentId = confirmed.Id,
                Type = NotificationType.AppointmentConfirmed,
                Title = "Termin potvrđen",
                Message = $"Vaš termin kod dr. {DoctorName(ctx, confirmed.DoctorId)} {confirmed.StartTime:dd.MM.yyyy. 'u' HH:mm} je potvrđen.",
                CreatedAt = now.AddHours(-5)
            });
        }

        var cancelled = mobileAppointments.FirstOrDefault(a => a.StatusId == (int)AppointmentStatusEnum.Cancelled);
        if (cancelled is not null)
        {
            db.Notifications.Add(new Notification
            {
                UserId = mobile.UserId,
                AppointmentId = cancelled.Id,
                Type = NotificationType.AppointmentRejected,
                Title = "Rezervacija odbijena",
                Message = $"Rezervacija kod dr. {DoctorName(ctx, cancelled.DoctorId)} je odbijena. Razlog: {cancelled.CancellationReason}",
                IsRead = true,
                ReadAt = now.AddDays(-2),
                CreatedAt = now.AddDays(-3)
            });
        }

        db.PatientInsurances.Add(new PatientInsurance
        {
            PatientId = mobile.Id,
            InsuranceProvider = "Zavod zdravstvenog osiguranja Kantona Sarajevo",
            PolicyNumber = "ZZO-2026-004512",
            ValidFrom = new DateOnly(2026, 1, 1),
            ValidUntil = new DateOnly(2027, 12, 31)
        });

        // Jedan mali PDF nalaz, da download dokumenta odmah ima sta preuzeti.
        var completed = mobileAppointments.FirstOrDefault(a => a.StatusId == (int)AppointmentStatusEnum.Completed);
        if (completed is not null)
        {
            var pdf = MinimalPdf();
            db.Documents.Add(new Document
            {
                PatientId = mobile.Id,
                DocumentTypeId = ctx.DocumentTypes["Laboratorijski nalaz"].Id,
                AppointmentId = completed.Id,
                UploadedByUserId = ctx.Doctors.First(d => d.Id == completed.DoctorId).UserId,
                FileName = "krvna-slika.pdf",
                ContentType = "application/pdf",
                SizeBytes = pdf.Length,
                Description = "Kompletna krvna slika",
                UploadedAt = now.AddDays(-7),
                Content = new DocumentContent { Data = pdf }
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private static string DoctorName(SeedContext ctx, int doctorId)
    {
        var user = ctx.Doctors.First(d => d.Id == doctorId).User;
        return $"{user.FirstName} {user.LastName}";
    }

    /// <summary>Najmanji ispravan PDF (prazna stranica). Pocinje s %PDF, pa prolazi provjeru magic bytes (T-062).</summary>
    private static byte[] MinimalPdf() => Encoding.ASCII.GetBytes(
        "%PDF-1.4\n" +
        "1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n" +
        "2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n" +
        "3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 595 842]>>endobj\n" +
        "trailer<</Root 1 0 R>>\n%%EOF");

    private static T Pick<T>(Random random, IReadOnlyList<T> items) => items[random.Next(items.Count)];

    /// <summary>Stanje koje seed dijeli izmedu koraka.</summary>
    private sealed class SeedContext
    {
        /// <summary>Fiksan seed (42): isti podaci pri svakom pokretanju, lakse za testiranje.</summary>
        public Random Random { get; } = new(42);

        public Dictionary<string, City> Cities { get; } = new();
        public Dictionary<string, Specialization> Specializations { get; } = new();
        public List<BloodType> BloodTypes { get; } = new();
        public Dictionary<string, DocumentType> DocumentTypes { get; } = new();

        public ApplicationUser Admin { get; set; } = null!;
        public List<Doctor> Doctors { get; } = new();
        public List<Patient> Patients { get; } = new();
        public List<Appointment> Appointments { get; } = new();

        public HashSet<(int DoctorId, DateTime Start)> DoctorSlots { get; } = new();
        public Dictionary<int, List<(DateTime Start, DateTime End)>> PatientSlots { get; } = new();
    }
}