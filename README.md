# PC Röntgeni

Windows bilgisayarın parçalarını, sağlığını ve geçmişini tek pencerede gösteren Türkçe program. Kurulum istemez: tek bir `.exe` dosyasıdır, USB bellekten de çalışır.

## İndirme

1. [Son sürüm](../../releases/latest) sayfasını açın. Aşağıdaki **Assets** başlığında `PC-Rontgeni.exe` dosyasına tıklayın; dosya İndirilenler klasörüne iner.
2. Tarayıcı "yaygın olarak indirilmiyor" derse dosyanın yanındaki **⋯** menüsünden **Sakla**'yı seçin.
3. Dosyayı kalıcı duracağı bir klasöre taşıyın (örneğin Belgeler). Kurulum yoktur; bu dosya programın kendisidir.
4. Çift tıklayın. Windows "Bilgisayarınız korundu" derse **Ek bilgi**, sonra **Yine de çalıştır** deyin. Bu uyarı dosya dijital imzalı olmadığı için çıkar; bir kez onaylamanız yeter.

**Güncelleme:** Yeni sürümün `PC-Rontgeni.exe` dosyasını indirip eskisinin yerine koyun. Kayıtlarınız ve ayarlarınız korunur.

**Kaldırma:** Önce programda **Kayıt merkezi > Hepsini sil ve izleri kaldır** deyin, sonra programı kapatıp `.exe` dosyasını silin. `%LOCALAPPDATA%\PC Rontgeni` klasörü yeniden oluşmuşsa onu da silebilirsiniz.

## Kullanım

- **Sol menüden** bölüm seçilir. İlk bakılacak yerler: **Özet** (bilgisayarın parçaları tek resimde), **Sağlık kontrolü** (dikkat isteyen her şey önem sırasıyla), bilgisayar yavaşsa **Neden yavaş?**.
- **Yönetici olarak aç** (sol altta): disk ömrü, açılış süresi ve uzun dönem program kullanımı gibi bilgiler yalnız yönetici izniyle okunur. Gerekince ilgili sayfada da bu düğme çıkar.
- **Arama (Ctrl+F):** "bellek", "batarya", "Wi-Fi" gibi bir sözcük yazın; bütün bölümlerdeki sonuçlar listelenir, Enter ilk sonuca götürür. **F5** açık bölümü yeniden okur.
- **Testler ve araçlar:** klavye, fare, ekran, ses, mikrofon, disk hızı ve internet hızı testleri; büyük dosya bulucu. İnternet testinde paket hızınızı yazarsanız sonuç paketin yüzdesi olarak gösterilir.
- **Rapor al:** bütün bilgileri tek dosyaya kaydeder. Raporu başkasına gönderecekseniz **Kişisel bilgileri gizle** kutusunu işaretleyin. Bilgisayarı satarken ya da servise verirken **Satış / servis raporu** kısa ve yeterlidir.
- **Kara kutu** ve **Ekran süresi** kapalı gelir; kendi sayfalarındaki kutuyu işaretleyince başlar. Açıkken pencereyi kapatsanız da program saatin yanındaki simgede çalışmayı sürdürür.
- **Görünüm:** sol alttaki **Renkler** düğmesi açık, koyu ve yüksek karşıtlık arasında geçer; **A− / A+** yazıyı küçültüp büyütür (Ctrl ile fare tekerleği de olur).

## Gereksinimler

- Windows 10'da denendi; Windows 11'de çalışması beklenir ama henüz denenmedi. .NET Framework 4.5 yeterli (Windows 8 ve sonrasında hazır gelir).
- Windows 7 SP1 ve 8.1'de açılması hedeflendi ama denenmedi. Orada bazı özellikler yok: kamera testi, Windows başlangıcındaki programları açıp kapama (Windows 7'de "msconfig" önerilir), Ayarlar uygulaması bağlantıları (Denetim Masası açılır).
- Dosya dijital olarak imzalı değil. İlk açılışta Windows SmartScreen uyarı verirse "Ek bilgi" ve "Yine de çalıştır" deyin.
- Yönetici izni şart değil. Disk ömrü, açılış süresi ve uzun dönem program kullanımı gibi bilgiler için program içindeki "Yönetici olarak aç" düğmesi kullanılır.

## Neler var

| Bölüm | İçindekiler |
|---|---|
| Neden yavaş? | O anki yavaşlığın olası nedenleri, etkisine göre sıralı: bellek, işlemci, dolu disk, HDD, ısı, güç planı, iki antivirüs, bekleyen güncelleme… |
| Parçalar | İşlemci, RAM yuvaları (lehimli bellek dahil), ekran kartı ve monitör, SSD/HDD sağlığı ve aşınma gidişatı, batarya yıpranması, anakart, ağ, ses, bütün aygıtlar |
| Sürücü yardımcısı | Sürücüsü eksik parçanın ne olduğu, gerekli olup olmadığı, ne yapılacağı, nereden kurulacağı; donanımı yeniden tarama |
| Geçmiş | Takılıp çıkarılan USB aygıtları, açma ve kapama, açılış süresi, program kullanımı, Wi-Fi geçmişi, çökmeler, kurulumlar, parça değişikliği |
| Kara kutu | Bilgisayar aniden kapanırsa hemen öncesindeki bellek, işlemci, disk ve sıcaklık durumu ile olası neden |
| Ekran süresi | Hangi programda günde ne kadar vakit geçtiği |
| Kayıt merkezi | Programın bu bilgisayara ne yazdığı, ne kadar sakladığı; tek tek ya da hepsini silme |
| Hızlandır | Windows ile açılan programları açıp kapatma, geçici dosya temizliği |
| Ağdaki cihazlar | Modeme bağlı telefon, televizyon ve bilgisayarlar, yeni cihaz uyarısı |
| Testler | Klavye, fare, ekran, ses, mikrofon, disk hızı, internet hızı (paket hızınızla karşılaştırma, ölçüm raporu), büyük dosya bulucu |
| Rapor | HTML ya da metin raporu; satış ya da servis için kısa durum raporu; istenirse kişisel bilgiler ve seri numaraları gizlenmiş olarak |

Görünüm: açık, koyu ve yüksek karşıtlık renkleri; Windows'ta yüksek karşıtlık açıksa onun renkleri kullanılır. Yazı boyutu %80–%160 arası (Ctrl + / Ctrl − / Ctrl 0 ya da Ctrl ile fare tekerleği).

## Gizlilik

- Program hiçbir kaydı internete göndermez. İnternete yalnız siz internet testini başlatınca (speed.cloudflare.com, en çok 270 MB) ya da bir bağlantı düğmesine basınca çıkılır.
- Ağdaki cihazlar taraması kendi ağınızdaki cihazlara sorar. Cihaz adlarını öğrenmek için modeme ters DNS sorusu da gönderilir; modem bunu internet sağlayıcınızın DNS sunucusuna iletebilir.
- Bütün kayıtlar yalnız o bilgisayarda, `%LOCALAPPDATA%\PC Rontgeni` klasöründe durur. **Kayıt merkezi** sayfası her birini, ne kadar saklandığını ve boyutunu gösterir; oradan silinebilir.
- **Kapalı gelenler:** kara kutu, ekran süresi, arka planda nöbet ve ağ izleme. Açarsanız:
  - Kara kutu otuz saniyede bir işlemci, bellek, disk ve sıcaklığı; o an öndeki programın ve en çok kaynak kullanan programların adını yazar. 30 gün saklanır.
  - Ekran süresi yalnız programın adını ve süresini tutar; pencere başlığı, açılan site ve yazılanlar kaydedilmez. 1 yıl saklanır.
- **Kendiliğinden yazılanlar** (Kayıt merkezinden silinebilir):
  - Parça karnesi: parçaların modeli ve seri numarası; yalnız bir parça değişince yeni dosya eklenir. Servisten dönen bilgisayarda neyin değiştiğini görmek için.
  - Disk geçmişi: disklerin günde bir kez çalışma saati, kalan ömrü, yazılan veri, sıcaklığı ve bozuk sektör sayısı. Dosya adında seri numarası yerine karışık bir kod vardır.
  - Takılan aygıtlar günlüğü: program açıkken takılıp çıkarılan aygıtlar, en çok 1 MB. Kayıt merkezinden kapatılabilir.
  - Test sonuçları ve programın kendi hata günlüğü (en çok 512 KB).
- Kayıtlı Wi-Fi şifreleri ve tarayıcı geçmişi bilerek gösterilmez.
- Gizli rapora "Neden yavaş?" bölümü (çalışan programların adları) girmez.
- Gizli raporda bilgisayar ve kullanıcı adı, Wi-Fi adları, MAC ve IP adresleri, seri numaraları, sürücü etiketleri, ağ yolları ve sizin eklediğiniz sözcükler gizlenir.
- Temizlikte hiçbir kutu işaretli gelmez, onay sorulmadan dosya silinmez. Geçici klasör yanlış bir yeri gösteriyorsa (sürücü kökü, kullanıcı klasörü…) temizlik yapılmaz.

## Kaynaktan derleme

Ek bir araç gerekmez, Windows'un içindeki C# derleyicisi kullanılır:

```powershell
powershell -ExecutionPolicy Bypass -File derle.ps1
```

Çıktı bir üst klasördeki `Uygulamalar\PC Röntgeni.exe` olur. `-Test klasör` parametresi, `test` klasöründeki sınamaları da içeren bir deneme sürümü üretir.

Komut satırından rapor (çıkış kodu, okuma hatası sayısıdır; 0 ise her şey okundu):

```
"PC Röntgeni.exe" --rapor rapor.html --gizle --gecmis
"PC Röntgeni.exe" --rapor servis.html --servis --gizle
```

## Lisans

[MIT](LICENSE): kodu dilediğiniz gibi kullanabilir, değiştirebilir ve dağıtabilirsiniz; telif notunu korumanız yeterli. Program olduğu gibi sunulur, garanti verilmez.

## Üçüncü taraf verisi

Ağ cihazlarının üretici adları `oui-data` paketinden (IEEE kayıtları, BSD-2-Clause) alınmıştır. Lisans metni: [kaynak/uretici-lisans.txt](kaynak/uretici-lisans.txt).
