using SurucuKursu.Entities.Common;

namespace SurucuKursu.Entities.Entities;

public class Egitmen : Kisi
{
    public DateTime IseBaslamaTarihi { get; set; } = DateTime.Today;

    public bool Aktif { get; set; } = true;

    public ICollection<DireksiyonDersi> Dersler { get; set; } = new List<DireksiyonDersi>();

    public override string RolAdi => "Eğitmen";
}
