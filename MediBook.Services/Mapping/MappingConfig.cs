using Mapster;
using MediBook.Model.Requests;
using MediBook.Model.Responses;
using MediBook.Services.Database.Entities;

namespace MediBook.Services.Mapping;

/// <summary>
/// Pravila mapiranja koja Mapster ne moze sam pogoditi.
/// Polja s istim imenom mapiraju se automatski, pa ovdje ide samo ono sto odstupa.
/// </summary>
public class MappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Id se nikad ne preuzima iz requesta, nego iz rute (PUT /api/countries/5).
        config.NewConfig<CountryUpsertRequest, Country>()
            .Ignore(dest => dest.Id);

        // Ime, email i telefon su na korisniku (Users), a ne na doktoru.
        config.NewConfig<Doctor, DoctorResponse>()
            .Map(dest => dest.FirstName, src => src.User.FirstName)
            .Map(dest => dest.LastName, src => src.User.LastName)
            .Map(dest => dest.UserName, src => src.User.UserName)
            .Map(dest => dest.Email, src => src.User.Email)
            .Map(dest => dest.PhoneNumber, src => src.User.PhoneNumber)
            .Map(dest => dest.HasImage, src => src.Image != null);
    }
}
