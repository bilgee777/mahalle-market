# Mahalle Market – Unity

Tarayıcı sürümündeki 3D market simülasyonunun Unity karşılığı. Hazır sahne, prefab, model ya da ek paket gerektirmez: her şey koddan kurulur.

## Kurulum (2 dakika)

1. Unity Hub'dan yeni bir **3D** proje aç (Unity 2021.3 LTS, 2022.3 LTS ya da Unity 6; Built-in veya URP fark etmez).
2. Bu depodaki `unity/Assets/MahalleMarket` klasörünü projenin `Assets/` klasörüne kopyala (içinde `Scripts` ve `UI` var).
3. Yeni, boş bir sahne aç (File → New Scene → Basic).
4. Hierarchy'de sağ tık → **Create Empty**, adını `Oyun` yap.
5. Inspector'da **Add Component → Market Game**.
6. **Play**.

Kamera, ışık, dükkân, raflar, kasalar ve arayüz Play'e basınca kendiliğinden oluşur. Sahnedeki mevcut Main Camera ve Directional Light kullanılır, yoksa oluşturulur.

## Kontroller

| Girdi | İş |
|---|---|
| Sol tıkla sürükle | Kamerayı döndür |
| Fare tekerleği | Yakınlaş / uzaklaş |
| Rafa tıkla ya da 1–9 | Depodan rafı doldur |
| Müşterinin / rafın üstüne gel | Ne istediğini, raf durumunu gör |
| Boşluk | Duraklat |

## Dosyalar

| Dosya | İçerik |
|---|---|
| `MarketGame.cs` | Ana yönetici: ekonomi, gün döngüsü, müşteri üretimi, ışıklandırma, kayıt (PlayerPrefs) |
| `Customer.cs` | Müşteri yapay zekâsı: rota, raf gezme, satın alma kararı, sepet, kuyruk, okutma, yorumlar, hırsızlık |
| `StaffWorker.cs` | Reyon görevlisi: boşalan rafı depodan doldurur |
| `GameData.cs` | 9 ürün, 7 müşteri tipi, yorum cümleleri, mahalle olayları, kayıt yapısı |
| `Store.cs` | Mağazayı, rafları ve kasaları primitiflerden kuran kod |
| `Models.cs` | İnsan modelleri, ürün şekilleri, sepet/araba, uçan ürün, konuşma balonu |
| `CameraRig.cs` | Kamera kontrolü, tıklama ve üstüne gelme bilgisi |
| `MarketHUD.cs` | UI Toolkit arayüzünün mantığı: değerleri günceller, düğmeleri bağlar, diyalogları kurar |
| `UI/Resources/MarketHUD.uxml` | Arayüzün yerleşimi (paneller, düğmeler, diyalog alanı) |
| `UI/Resources/MarketHUD.uss` | Arayüzün görünüşü: renkler, boyutlar, köşeler; rengi buradaki `:root` değişkenlerinden değiştir |
| `UI/Resources/ProductCard.uxml` | Tek ürün kartının şablonu, 9 kez çoğaltılır |
| `Mat.cs`, `In.cs` | Malzeme/yazı yardımcıları; eski ve yeni Input System desteği |

## Ayarlar

`Market Game` bileşeninde:
- **Day Length**: bir oyun gününün gerçek saniyesi (varsayılan 120).
- **Ignore Save**: işaretlersen her Play'de sıfırdan başlar.

Kaydı silmek için oyun içinde "Yeni oyun" düğmesini kullan ya da `PlayerPrefs.DeleteKey("MahalleMarket_v1")`.

## Notlar

- Yeni Input System kullanan projelerde (Unity 6 varsayılanı) kod otomatik olarak onu kullanır; eski Input Manager'da da çalışır.
- Arayüz UI Toolkit ile yazıldı. PanelSettings Play'de koddan oluşturulur (1600×900 referans, ekran yüksekliğine göre ölçeklenir). Kendi PanelSettings'ini kullanmak istersen `Market Game` ile aynı objeye `Market HUD` bileşenini elle ekleyip Panel alanına sürükle.
- Arayüzü kod yazmadan düzenlemek için `MarketHUD.uxml` dosyasına çift tıkla; Unity'nin UI Builder aracı açılır.
- Unity tema dosyası kullanılmadığı için yazı tipi koddan veriliyor; kendi yazı tipini kullanmak istersen USS'e `-unity-font-definition` ekleyebilirsin.
- Görseller primitif bloklardan oluşur. Kendi modellerini koymak istersen `Person.Build` ve `ItemFactory.Make` fonksiyonlarını prefab yükleyecek şekilde değiştirmen yeterli.
