using System.Linq.Expressions;
using SurucuKursu.Entities.Common;

namespace SurucuKursu.DataAccess.Repositories;

/// <summary>
/// Tüm tablolar için ortak CRUD işlemleri sözleşmesi.
/// Generic kısıt (where T : BaseEntity) sayesinde yalnızca varlık sınıflarıyla kullanılabilir.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    T? GetirId(int id);
    List<T> HepsiniGetir();
    bool VarMi(Expression<Func<T, bool>> kosul);

    /// <summary>
    /// İlişkili tabloları da yüklemek (Include) veya özel sorgu yazmak için
    /// tabloyu sorgulanabilir hâlde döner.
    /// </summary>
    IQueryable<T> Sorgula();

    void Ekle(T varlik);
    void Guncelle(T varlik);
    void Sil(T varlik);

    /// <summary>Bekleyen değişiklikleri veritabanına yazar, etkilenen satır sayısını döner.</summary>
    int Kaydet();

    /// <summary>Kaydedilemeyen bekleyen değişiklikleri unutur (hatalı kayıt sonrası temizlik).</summary>
    void DegisiklikleriGeriAl();
}
