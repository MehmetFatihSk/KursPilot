using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SurucuKursu.Entities.Common;

namespace SurucuKursu.DataAccess.Repositories;

/// <summary>
/// IRepository'nin EF Core ile genel uygulaması. Her tablo için ayrı sınıf yazmak yerine
/// Repository&lt;Kursiyer&gt;, Repository&lt;Arac&gt; gibi kullanılır.
/// </summary>
public class Repository<T> : IRepository<T> where T : BaseEntity
{
    private readonly SurucuKursuDbContext _context;
    private readonly DbSet<T> _tablo;

    /// <summary>Repository, ilgili tabloya veritabanı bağlantısı üzerinden erişir.</summary>
    public Repository(SurucuKursuDbContext context)
    {
        _context = context;
        _tablo = context.Set<T>();
    }

    /// <summary>Kaydı Id değerine göre getirir; bulunamazsa null döner.</summary>
    public T? GetirId(int id) => _tablo.Find(id);

    /// <summary>Tablodaki bütün kayıtları getirir.</summary>
    public List<T> HepsiniGetir() => _tablo.ToList();

    /// <summary>Koşula uyan en az bir kayıt olup olmadığını kontrol eder.</summary>
    public bool VarMi(Expression<Func<T, bool>> kosul) => _tablo.Any(kosul);

    /// <summary>Tabloyu sorgulanabilir hâlde verir; filtreleme ve ilişkili tabloları yükleme servislerde yapılır.</summary>
    public IQueryable<T> Sorgula() => _tablo;

    /// <summary>Yeni kaydı eklenmek üzere işaretler; veritabanına Kaydet ile yazılır.</summary>
    public void Ekle(T varlik) => _tablo.Add(varlik);

    /// <summary>Kaydı güncellenmek üzere işaretler; veritabanına Kaydet ile yazılır.</summary>
    public void Guncelle(T varlik) => _tablo.Update(varlik);

    /// <summary>Kaydı silinmek üzere işaretler; veritabanına Kaydet ile yazılır.</summary>
    public void Sil(T varlik) => _tablo.Remove(varlik);

    /// <summary>Bekleyen bütün değişiklikleri veritabanına yazar.</summary>
    public int Kaydet() => _context.SaveChanges();

    /// <summary>Henüz kaydedilmemiş değişiklikleri iptal eder.</summary>
    public void DegisiklikleriGeriAl() => _context.ChangeTracker.Clear();
}
