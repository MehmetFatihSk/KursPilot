using Microsoft.EntityFrameworkCore;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Common;

namespace SurucuKursu.Business.Common;

/// <summary>
/// Tüm servislerin ortak atası (Template Method deseni).
/// Listele/Getir/Ekle/Guncelle/Sil akışı burada sabittir: önce yetki, sonra iş kuralları, sonra kayıt.
/// Alt sınıflar yalnızca gereken yetkileri ve "…Kontrol" / "KayitSonrasi" adımlarını tanımlar.
/// </summary>
public abstract class ServisBase<T> : IServis<T> where T : BaseEntity
{
    protected readonly IRepository<T> Repo;

    /// <summary>Giriş yapmış kullanıcı. Giriş öncesi işlemlerde (ör. GirisYap) null'dır.</summary>
    protected readonly Oturum? Oturum;

    /// <summary>Her servis kendi tablosunun repository'si ve giriş yapan kullanıcının oturumu ile çalışır.</summary>
    protected ServisBase(IRepository<T> repo, Oturum? oturum)
    {
        Repo = repo;
        Oturum = oturum;
    }

    /// <summary>Hata mesajlarında kullanılan ad (ör. "Kursiyer").</summary>
    protected abstract string VarlikAdi { get; }

    /// <summary>Listeleme ve görüntüleme için gereken yetki.</summary>
    protected abstract Yetki OkumaYetkisi { get; }

    /// <summary>Ekleme, güncelleme ve silme için gereken yetki.</summary>
    protected abstract Yetki YazmaYetkisi { get; }

    // --- Arayüzün kullandığı işlemler (yetki kontrollü) ---

    /// <summary>Okuma yetkisi kontrol edilir, ardından kayıtlar listelenir.</summary>
    public List<T> Listele()
    {
        YetkiGerekli(OkumaYetkisi);
        return TumKayitlar();
    }

    /// <summary>Okuma yetkisi kontrol edilir, ardından tek kayıt getirilir.</summary>
    public T Getir(int id)
    {
        YetkiGerekli(OkumaYetkisi);
        return KayitGetir(id);
    }

    /// <summary>Yazma yetkisi kontrol edilir, ardından kayıt kurallardan geçirilerek eklenir.</summary>
    public void Ekle(T varlik)
    {
        YetkiGerekli(YazmaYetkisi);
        EkleIslemi(varlik);
    }

    /// <summary>Yazma yetkisi kontrol edilir, ardından kayıt kurallardan geçirilerek güncellenir.</summary>
    public void Guncelle(T varlik)
    {
        YetkiGerekli(YazmaYetkisi);
        GuncelleIslemi(varlik);
    }

    /// <summary>Kayıt yeni ise (Id = 0) ekler, veritabanında varsa günceller.</summary>
    public void EkleVeyaGuncelle(T varlik)
    {
        if (varlik.Id == 0)
            Ekle(varlik);
        else
            Guncelle(varlik);
    }

    /// <summary>Yazma yetkisi kontrol edilir, silmeye engel bir durum yoksa kayıt silinir.</summary>
    public void Sil(int id)
    {
        YetkiGerekli(YazmaYetkisi);
        T varlik = KayitGetir(id);
        SilmeOncesiKontrol(varlik);
        Repo.Sil(varlik);
        Kaydet();
    }

    // --- Alt sınıfların kullandığı yardımcılar ---

    /// <summary>Oturum yoksa veya rol bu yetkiye sahip değilse YetkisizIslemException fırlatır.</summary>
    protected void YetkiGerekli(Yetki yetki)
    {
        if (Oturum is null)
            throw new YetkisizIslemException("Bu işlem için giriş yapmalısınız.");
        Oturum.YetkiGerekli(yetki);
    }

    /// <summary>Yetki kontrolü yapmadan kaydı getirir (yetki çağıran metotta kontrol edilmiş olmalı).</summary>
    protected T KayitGetir(int id) =>
        Repo.GetirId(id) ?? throw new IsKuraliException($"{VarlikAdi} bulunamadı (Id: {id}).");

    /// <summary>Ekleme akışı (Template Method): kontrol, kayıt, kayıt sonrası ve ekleme sonrası adımları sırayla çalışır.</summary>
    protected void EkleIslemi(T varlik)
    {
        EklemeOncesiKontrol(varlik);
        Repo.Ekle(varlik);
        Kaydet();
        KayitSonrasi(varlik);
        EklemeSonrasi(varlik);
    }

    /// <summary>Güncelleme akışı: kontrol, kayıt ve kayıt sonrası adımları sırayla çalışır.</summary>
    protected void GuncelleIslemi(T varlik)
    {
        GuncellemeOncesiKontrol(varlik);
        Repo.Guncelle(varlik);
        Kaydet();
        KayitSonrasi(varlik);
    }

    // --- Alt sınıfların özelleştirebileceği adımlar ---

    /// <summary>Listele'nin döndüreceği kayıtlar (ör. ilişkili tablolarla birlikte, sıralı).</summary>
    protected virtual List<T> TumKayitlar() => Repo.HepsiniGetir();

    /// <summary>Hem eklemede hem güncellemede geçerli kurallar.</summary>
    protected virtual void OrtakKontrol(T varlik) { }

    /// <summary>Eklemeden önce yapılan kontrol; varsayılan olarak ortak kurallar uygulanır.</summary>
    protected virtual void EklemeOncesiKontrol(T varlik) => OrtakKontrol(varlik);

    /// <summary>Güncellemeden önce yapılan kontrol; varsayılan olarak ortak kurallar uygulanır.</summary>
    protected virtual void GuncellemeOncesiKontrol(T varlik) => OrtakKontrol(varlik);

    /// <summary>Silmeden önce yapılan kontrol (ör. geçmiş kaydı olan veri silinmez); varsayılan olarak boştur.</summary>
    protected virtual void SilmeOncesiKontrol(T varlik) { }

    /// <summary>Ekleme veya güncelleme kaydedildikten sonra çalışan adım; varsayılan olarak boştur.</summary>
    protected virtual void KayitSonrasi(T varlik) { }

    /// <summary>Yalnızca yeni kayıt eklendikten sonra (ör. ödeme sonrası teşekkür e-postası).</summary>
    protected virtual void EklemeSonrasi(T varlik) { }

    /// <summary>
    /// Değişiklikleri yazar. Veritabanı hatasını kullanıcıya anlaşılır bir mesajla iletir
    /// ve sonraki kayıtların etkilenmemesi için başarısız değişiklikleri temizler.
    /// </summary>
    protected void Kaydet()
    {
        try
        {
            Repo.Kaydet();
        }
        catch (DbUpdateException ex)
        {
            Repo.DegisiklikleriGeriAl();
            throw new IsKuraliException(
                $"{VarlikAdi} kaydı veritabanına yazılamadı. Lütfen bilgileri kontrol edip tekrar deneyin.", ex);
        }
    }
}
