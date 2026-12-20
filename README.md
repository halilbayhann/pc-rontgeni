# PC Röntgeni

Windows bilgisayarın parçalarını, sağlığını ve geçmişini tek pencerede gösteren Türkçe program. Kurulum istemez: tek bir `.exe` dosyasıdır, USB bellekten de çalışır.

## İndirme

[Sürümler](../../releases/latest) sayfasından `PC-Rontgeni.exe` dosyasını indirip çift tıklayın.

- Windows 7 SP1 ve üstü hedeflendi, .NET Framework 4.5 yeterli (Windows 8 ve sonrasında hazır gelir). Denendiği yer: Windows 10.
- Dosya dijital olarak imzalı değil. İlk açılışta Windows SmartScreen uyarı verirse "Ek bilgi" ve "Yine de çalıştır" deyin.
- Yönetici izni şart değil. Disk ömrü ve uzun dönem program kullanımı gibi bilgiler için program içindeki "Yönetici olarak aç" düğmesi kullanılır.

## Neler var

| Bölüm | İçindekiler |
|---|---|
| Parçalar | İşlemci, RAM yuvaları, ekran kartı ve monitör, SSD/HDD sağlığı, batarya yıpranması, anakart, ağ, ses, bütün aygıtlar |
| Sürücü yardımcısı | Sürücüsü eksik parçanın ne olduğu, gerekli olup olmadığı, nereden kurulacağı |
| Geçmiş | Takılıp çıkarılan USB aygıtları, açma ve kapama, program kullanımı, Wi-Fi geçmişi, çökmeler, kurulumlar |
| Kara kutu | Bilgisayar aniden kapanırsa hemen öncesindeki bellek, işlemci, disk ve sıcaklık durumu ile olası neden |
| Ekran süresi | Hangi programda günde ne kadar vakit geçtiği |
| Hızlandır | Windows ile açılan programları açıp kapatma, geçici dosya temizliği |
| Ağdaki cihazlar | Modeme bağlı telefon, televizyon ve bilgisayarlar, yeni cihaz uyarısı |
| Testler | Klavye, fare, ekran, ses, mikrofon, disk hızı, internet hızı, büyük dosya bulucu |
| Rapor | HTML ya da metin raporu, istenirse kişisel bilgiler gizlenmiş olarak |

## Gizlilik

- Program hiçbir yere veri göndermez. İnternete yalnız siz internet testini başlatınca ya da bir bağlantı düğmesine basınca çıkılır. Ağdaki cihazlar taraması da yalnız kendi ağınızın içinde soru sorar.
- Kara kutu, ekran süresi, USB nöbeti ve ağ izleme **kapalı gelir**. Açarsanız kayıtlar yalnız o bilgisayarda, `%LOCALAPPDATA%\PC Rontgeni` klasöründe durur.
- Ekran süresi yalnız programın adını ve süresini tutar; pencere başlığı, açılan site ve yazılanlar kaydedilmez.
- Kayıtlı Wi-Fi şifreleri ve tarayıcı geçmişi bilerek gösterilmez.
- Temizlikte hiçbir kutu işaretli gelmez, onay sorulmadan dosya silinmez.

## Kaynaktan derleme

Ek bir araç gerekmez, Windows'un içindeki C# derleyicisi kullanılır:

```powershell
powershell -ExecutionPolicy Bypass -File derle.ps1
```

Çıktı bir üst klasördeki `Uygulamalar\PC Röntgeni.exe` olur. `-Test klasör` parametresi, `test` klasöründeki sınamaları da içeren bir deneme sürümü üretir.

Komut satırından rapor:

```
"PC Röntgeni.exe" --rapor rapor.html --gizle --gecmis
```

## Üçüncü taraf verisi

Ağ cihazlarının üretici adları `oui-data` paketinden (IEEE kayıtları, BSD-2-Clause) alınmıştır. Lisans metni: [kaynak/uretici-lisans.txt](kaynak/uretici-lisans.txt).
