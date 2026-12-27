namespace MediBook.Services.Database;

/// <summary>
/// Svaki entitet ima cjelobrojni Id. Zahvaljujuci ovome bazni servis
/// moze generalno raditi GetById, Update i Delete za bilo koju tabelu.
/// </summary>
public interface IEntity
{
    int Id { get; set; }
}
