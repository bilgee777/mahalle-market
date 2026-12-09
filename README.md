# Mahalle Market

A 3D neighbourhood grocery store management sim. You inherit a corner shop, stock the shelves, set the prices and try to stay out of debt. Customers walk the aisles, fill baskets, queue at the till and leave comments about your prices.

Built as one project in two forms:

| | Where | Tech |
|---|---|---|
| **Browser version** (playable, single file) | [`docs/index.html`](docs/index.html) | Three.js, vanilla JS, no build step |
| **Unity port** (C# scripts + UI Toolkit) | [`unity/`](unity/) | Unity 2021.3+, code-built scene, UI Toolkit UI |

**[▶ Play in your browser / Tarayıcıda oyna](https://bilgee777.github.io/mahalle-market/)**

![Gameplay recording](docs/gameplay.gif)

[Smoother video / Daha akıcı video (MP4)](docs/gameplay.mp4)

![Gameplay](docs/gameplay.png)

## Play it

Use the link above, or open `docs/index.html` in a browser. It loads Three.js from a CDN, so it needs an internet connection. No install, no build.

Controls: drag to orbit, scroll or pinch to zoom, click a shelf (or press `1`–`9`) to restock it, hover a customer to see what they want, `Space` to pause. Progress is saved in the browser.

## What is in the game

- **9 products**, each with its own wholesale cost, fair price and shelf model.
- **7 customer types** with their own look, arrival hours, budget, patience and shopping list: student, retiree, parent with child, office worker, builder, restaurant cook and a pickpocket.
- **Real shopping behaviour.** Customers pick items off the shelves, the items fly into a basket or trolley, get scanned at the till and bagged. A customer who finds an empty shelf or a high price leaves without buying and your reputation drops.
- **Comments.** Customers react in speech bubbles ("Cheese 92 TL? Expensive!", "Open another till!") and the latest ones are listed in the side panel.
- **Economy.** Daily rent, wholesale prices that drift, random neighbourhood events (heatwave, bakery price hike, a chain store opening across the street) and a debt limit that ends the run.
- **Upgrades.** More tills, bigger shelves, shelf-stocking staff, a security camera against theft and flyers that double foot traffic.
- **Day and night cycle** and an end-of-day receipt with a per-customer-type breakdown.

![End of day report](docs/day-report.png)

## Unity port

The Unity version reproduces the same simulation. It needs no prefabs or scene setup: add the `MarketGame` component to an empty GameObject and press Play. The store, camera, lights and UI are built from code.

- Game logic: `MarketGame`, `Customer`, `StaffWorker`, `GameData`
- Procedural 3D models: `Store`, `Models`
- UI: UI Toolkit, with layout in UXML and styling in USS (`unity/Assets/MahalleMarket/UI`)
- Works with both the old Input Manager and the new Input System

Setup steps and a file overview are in [`unity/README.md`](unity/README.md) (Turkish).

The C# code was compiled against the Unity 2021.3 API, but it has not yet been run inside the Unity Editor.

## Notes

- All art is generated from primitive shapes and canvas drawing, so there are no external assets.
- This is an original game. It is not a copy of any existing title.

---

# Mahalle Market (Türkçe)

3D mahalle bakkalı işletme simülasyonu. Köşedeki bakkalı devralıyorsun: mal alıyor, rafları dolduruyor, fiyatları belirliyor ve batmamaya çalışıyorsun. Müşteriler reyonları gezip sepetlerini dolduruyor, kasada sıraya giriyor ve fiyatlara yorum yapıyor.

Proje iki biçimde duruyor:

- **Tarayıcı sürümü:** [Buradan oyna](https://bilgee777.github.io/mahalle-market/) ([`docs/index.html`](docs/index.html)). Tek dosya, Three.js ile, kurulum gerektirmez. Tarayıcıda açman yeterli (Three.js'i internetten yüklediği için bağlantı gerekir).
- **Unity sürümü:** [`unity/`](unity/). C# script'leri ve UI Toolkit arayüzü. Kurulum adımları [`unity/README.md`](unity/README.md) dosyasında.

**Oyunda neler var:** 9 ürün, 7 müşteri tipi (öğrenci, emekli, anne ve çocuk, beyaz yaka, usta, lokanta aşçısı, kapkaççı), sepete ürün koyan ve kasada okutan müşteriler, konuşma balonlarıyla yorumlar, günlük kira, mahalle olayları, yeni kasa/raf/görevli/güvenlik kamerası/reklam geliştirmeleri, gece-gündüz döngüsü ve müşteri tiplerine göre gün sonu raporu.

**Kontroller:** Sürükle: kamerayı döndür · Tekerlek: yakınlaş · Rafa tıkla ya da `1`–`9`: rafı doldur · Müşterinin üstüne gel: ne istediğini gör · `Boşluk`: duraklat.

Unity kodu Unity 2021.3 API'sine karşı derlendi, ancak henüz Unity Editor içinde çalıştırılmadı.
