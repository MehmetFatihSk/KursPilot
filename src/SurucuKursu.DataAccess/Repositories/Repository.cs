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

    public Repository(SurucuKursuDbContext context)
    {
        _context = context;
        _tablo = context.Set<T>();
    }

    public T? GetirId(int id) => _tablo.Find(id);

    public List<T> HepsiniGetir() => _tablo.ToList();

    public bool VarMi(Expression<Func<T, bool>> kosul) => _tablo.Any(kosul);

    public IQueryable<T> Sorgula() => _tablo;

    public void Ekle(T varlik) => _tablo.Add(varlik);

    public void Guncelle(T varlik) => _tablo.Update(varlik);

    public void Sil(T varlik) => _tablo.Remove(varlik);

    public int Kaydet() => _context.SaveChanges();

    public void DegisiklikleriGeriAl() => _context.ChangeTracker.Clear();
}
