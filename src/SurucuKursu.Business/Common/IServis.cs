using SurucuKursu.Entities.Common;

namespace SurucuKursu.Business.Common;

/// <summary>Arayüzün her varlık için kullandığı temel işlemler.</summary>
public interface IServis<T> where T : BaseEntity
{
    List<T> Listele();
    T Getir(int id);
    void Ekle(T varlik);
    void Guncelle(T varlik);
    void Sil(int id);
}
