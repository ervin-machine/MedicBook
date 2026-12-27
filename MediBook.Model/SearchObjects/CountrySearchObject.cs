namespace MediBook.Model.SearchObjects;

/// <summary>
/// Drzave se pretrazuju samo po nazivu (FTS iz bazne klase).
/// Za druge entitete ovdje se dodaju specificni filteri, npr. SpecializationId kod doktora.
/// </summary>
public class CountrySearchObject : BaseSearchObject
{
}
