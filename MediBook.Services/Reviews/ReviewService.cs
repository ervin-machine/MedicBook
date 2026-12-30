using MapsterMapper;
using MedicBook.Model.Enums;
using MedicBook.Model.Exceptions;
using MedicBook.Model.Requests;
using MedicBook.Model.Responses;
using MedicBook.Model.SearchObjects;
using MedicBook.Services.Auth;
using MedicBook.Services.BaseServices;
using MedicBook.Services.Database;
using MedicBook.Services.Database.Entities;
using MedicBook.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediBook.Services.Reviews;

public interface IReviewService : IService<ReviewResponse, ReviewSearchObject>
{
    Task<ReviewResponse> CreateAsync(ReviewInsertRequest request, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public class ReviewService : BaseService<ReviewResponse, ReviewSearchObject, Review>, IReviewService
{
    private readonly ICurrentUser _currentUser;

    public ReviewService(MediBookDbContext context, IMapper mapper, ICurrentUser currentUser)
        : base(context, mapper)
    {
        _currentUser = currentUser;
    }

    protected override string EntityDisplayName => "Recenzija";

    // Citanje: recenzije su javne za sve prijavljene, bez filtera po vlasnistvu
    protected override IQueryable<Review> AddFilter(ReviewSearchObject search, IQueryable<Review> query)
    {
        if (search.DoctorId is not null)
        {
            query = query.Where(r => r.DoctorId == search.DoctorId);
        }
        if (search.PatientId is not null)
        {
            query = query.Where(r => r.PatientId == search.PatientId);
        }
        if (search.MinRating is not null)
        {
            query = query.Where(r => r.Rating >= search.MinRating);
        }
        return query;
    }

    protected override IQueryable<Review> ApplyOrdering(IQueryable<Review> query) => query.OrderByDescending(r => r.CreatedAt);

    // Nova recenzija
    public async Task<ReviewResponse> CreateAsync(ReviewInsertRequest request, CancellationToken ct = default)
    {
        var patientId = _currentUser.PatientId
                        ?? throw new ForbiddenException("Samo pacijent može ocijeniti doktora.");

        var appointment = await Context.Appointments
            .Where(a => a.Id == request.AppointmentId)
            .Select(a => new { a.Id, a.PatientId, a.DoctorId, a.StatusId, HasReview = a.Review != null })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException($"Termin s Id {request.AppointmentId} ne postoji.");

        if (appointment.PatientId != patientId)
        {
            throw new ForbiddenException("Možete ocijeniti samo doktora kod kojeg ste bili na pregledu.");
        }
        if (appointment.StatusId != (int)AppointmentStatusEnum.Completed)
        {
            throw new UserException("Doktora možete ocijeniti tek nakon završenog pregleda.");
        }
        if (appointment.HasReview)
        {
            throw new ConflictException("Ovaj pregled ste već ocijenili.");
        }

        var review = new Review
        {
            AppointmentId = appointment.Id,
            PatientId = patientId,
            DoctorId = appointment.DoctorId,
            Rating = request.Rating!.Value,
            Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        // Recenzija i novi prosjek doktora: sve ili nista.
        var strategy = Context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Context.Database.BeginTransactionAsync(ct);

            Context.Reviews.Add(review);
            await Context.SaveChangesAsync(ct);
            await RecalculateDoctorRatingAsync(review.DoctorId, ct);

            await transaction.CommitAsync(ct);
        });

        return await GetByIdAsync(review.Id, ct);
    }

    // Brisanje (moderacija, samo admin; uloga se provjerava u kontroleru)
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var review = await Context.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct)
                     ?? throw new NotFoundException($"Recenzija s Id {id} ne postoji.");

        var strategy = Context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Context.Database.BeginTransactionAsync(ct);

            Context.Reviews.Remove(review);
            await Context.SaveChangesAsync(ct);
            await RecalculateDoctorRatingAsync(review.DoctorId, ct);

            await transaction.CommitAsync(ct);
        });
    }

    /// <summary>
    /// Jedan SQL UPDATE s podupitima: prosjek i broj se racunaju iz SVIH recenzija u bazi,
    /// a ne "staro + nova", pa se eventualna greska ispravi pri sljedecem preracunavanju.
    /// </summary>
    private Task RecalculateDoctorRatingAsync(int doctorId, CancellationToken ct) =>
        Context.Doctors
            .Where(d => d.Id == doctorId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.ReviewCount,
                             d => Context.Reviews.Count(r => r.DoctorId == doctorId))
                .SetProperty(d => d.AvgRating,
                             d => Context.Reviews.Where(r => r.DoctorId == doctorId)
                                                 .Average(r => (decimal?)r.Rating) ?? 0m), ct);
}