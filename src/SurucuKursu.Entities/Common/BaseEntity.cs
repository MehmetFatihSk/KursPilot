namespace SurucuKursu.Entities.Common;

/// <summary>
/// Tüm varlıkların ortak atası. Her tablonun Id ve oluşturulma tarihi vardır.
/// Soyuttur: doğrudan nesnesi oluşturulamaz.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}
