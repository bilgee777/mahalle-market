using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace MahalleMarket
{
    /// <summary>
    /// UI Toolkit arayüzü. Yerleşim Resources/MarketHUD.uxml, görünüş MarketHUD.uss,
    /// ürün kartı Resources/ProductCard.uxml içindedir. PanelSettings boşsa koddan oluşturulur.
    /// </summary>
    public class MarketHUD : MonoBehaviour
    {
        public static MarketHUD I;

        [Tooltip("Boş bırakılırsa Resources/MarketHUD yüklenir.")]
        public VisualTreeAsset Layout;
        [Tooltip("Boş bırakılırsa Resources/ProductCard yüklenir.")]
        public VisualTreeAsset CardTemplate;
        [Tooltip("Boş bırakılırsa 1600×900 referanslı bir PanelSettings oluşturulur.")]
        public PanelSettings Panel;

        class Card
        {
            public VisualElement Root, Fill;
            public Label Price, Meta;
            public Button Buy;
        }

        UIDocument doc;
        VisualElement root, overlay, dialogBody, dialogActions, chips, feed, timeFill, dock;
        Label money, day, rep, sales, clock, news, toast, tooltip;
        Button pauseButton, speed1Button, speed3Button;
        Label[] upTitles, upSubs;
        Label[] chipLabels;
        readonly List<Card> cards = new List<Card>();
        Overlay shownOverlay = (Overlay)(-1);
        FeedEntry shownFeedTop;
        float refreshT;

        MarketGame G => MarketGame.I;

        void Awake() { I = this; }

        void Start()
        {
            if (Layout == null) Layout = Resources.Load<VisualTreeAsset>("MarketHUD");
            if (CardTemplate == null) CardTemplate = Resources.Load<VisualTreeAsset>("ProductCard");
            if (Layout == null || CardTemplate == null)
            {
                Debug.LogError("Mahalle Market: Resources klasöründe MarketHUD.uxml ve ProductCard.uxml bulunamadı. UI klasörünü Assets altına kopyaladığından emin ol.");
                enabled = false; return;
            }
            if (Panel == null)
            {
                Panel = ScriptableObject.CreateInstance<PanelSettings>();
                Panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                Panel.referenceResolution = new Vector2Int(1600, 900);
                Panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                Panel.match = 1f;
            }
            doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = Panel;
            doc.visualTreeAsset = Layout;

            root = doc.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            // Tema dosyası kullanmadığımız için yazı tipini köke bir kez veriyoruz; tüm çocuklar miras alır.
            if (Mat.Font != null) root.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(Mat.Font));

            money = root.Q<Label>("moneyValue"); day = root.Q<Label>("dayValue"); rep = root.Q<Label>("repValue");
            sales = root.Q<Label>("salesValue"); clock = root.Q<Label>("clockValue"); timeFill = root.Q("timeFill");
            chips = root.Q("chips"); feed = root.Q("feed"); news = root.Q<Label>("newsText");
            toast = root.Q<Label>("toast"); tooltip = root.Q<Label>("tooltip");
            overlay = root.Q("overlay"); dialogBody = root.Q("dialogBody"); dialogActions = root.Q("dialogActions");
            dock = root.Q("dock");

            pauseButton = root.Q<Button>("pauseButton");
            speed1Button = root.Q<Button>("speed1Button");
            speed3Button = root.Q<Button>("speed3Button");
            pauseButton.clicked += () => G.Paused = !G.Paused;
            speed1Button.clicked += () => { G.Speed = 1; G.Paused = false; };
            speed3Button.clicked += () => { G.Speed = 3; G.Paused = false; };

            string[] ups = { "till", "shelf", "staff", "cam", "ad" };
            Action[] acts = { G.BuyTill, G.BuyShelf, G.BuyStaff, G.BuyCam, G.BuyAd };
            upTitles = new Label[ups.Length]; upSubs = new Label[ups.Length];
            for (int k = 0; k < ups.Length; k++)
            {
                var a = acts[k];
                root.Q<Button>(ups[k] + "Button").clicked += () => a();
                upTitles[k] = root.Q<Label>(ups[k] + "Title");
                upSubs[k] = root.Q<Label>(ups[k] + "Sub");
            }
            root.Q<Button>("guideButton").clicked += () => { G.ReturnPausedFromGuide = G.Paused; G.Overlay = Overlay.Guide; };

            chipLabels = new Label[GameData.Types.Length];
            for (int k = 0; k < chipLabels.Length; k++)
            {
                chipLabels[k] = new Label { enableRichText = true };
                chipLabels[k].AddToClassList("chip");
                chips.Add(chipLabels[k]);
            }

            for (int i = 0; i < GameData.Products.Length; i++) cards.Add(MakeCard(i));
            RebuildFeed();
            Refresh();
        }

        Card MakeCard(int i)
        {
            var d = GameData.Products[i];
            var tree = CardTemplate.Instantiate();
            var c = new Card
            {
                Root = tree.Q("card"),
                Fill = tree.Q("fill"),
                Price = tree.Q<Label>("price"),
                Meta = tree.Q<Label>("meta"),
                Buy = tree.Q<Button>("buyButton"),
            };
            // TemplateContainer yerine kartın kendisini dock'a koy: flex düzeni doğrudan kartlara uygulansın.
            dock.Add(c.Root);
            var stripeColor = d.Shape == ItemShape.Carton ? Mat.Hex(0x9fb7c9) : d.Color;
            // Ürün rengi veriden geldiği için tek dinamik stil burada.
            tree.Q("stripe").style.backgroundColor = stripeColor;
            c.Fill.style.backgroundColor = stripeColor;
            var name = tree.Q<Label>("productName");
            name.enableRichText = true;
            name.text = $"<size=10><color=#6f6a5c>{i + 1}</color></size> {d.Name}";
            c.Meta.enableRichText = true;
            tree.Q<Button>("minusButton").clicked += () => G.ChangePrice(i, -1);
            tree.Q<Button>("plusButton").clicked += () => G.ChangePrice(i, 1);
            c.Buy.clicked += () => G.Buy(i, 10);
            tree.Q<Button>("restockButton").clicked += () => G.Restock(i, false);
            return c;
        }

        // ------------------------------------------------------------ kamera için: imleç arayüzün üstünde mi?
        public bool IsOverUI(Vector2 screen)
        {
            if (G == null || G.Overlay != Overlay.None) return true;
            if (root == null || root.panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return root.panel.Pick(p) != null;
        }

        // ------------------------------------------------------------ güncelleme
        void Update()
        {
            if (root == null || G == null) return;

            if (G.Overlay != shownOverlay) { shownOverlay = G.Overlay; BuildOverlay(); }

            bool showToast = !string.IsNullOrEmpty(G.ToastText) && Time.unscaledTime < G.ToastUntil;
            if (showToast) toast.text = G.ToastText;
            toast.EnableInClassList("hidden", !showToast);

            bool showTip = !string.IsNullOrEmpty(G.Tooltip) && G.Overlay == Overlay.None;
            tooltip.EnableInClassList("hidden", !showTip);
            if (showTip && root.panel != null)
            {
                tooltip.text = G.Tooltip;
                var mp = In.MousePos;
                var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(mp.x, Screen.height - mp.y));
                // İmleci izleyen konum: dinamik olduğu için koddan veriliyor.
                tooltip.style.left = p.x + 14;
                tooltip.style.top = p.y - 34;
            }

            if ((refreshT -= Time.unscaledDeltaTime) <= 0) { refreshT = .1f; Refresh(); }
        }

        void Refresh()
        {
            var S = G.S;
            money.text = Mat.TL(S.money);
            money.EnableInClassList("row-value--bad", S.money < 0);
            day.text = S.day.ToString();
            int r = Mathf.RoundToInt(S.rep);
            rep.text = new string('★', r) + new string('☆', 5 - r) + $"  {S.rep:0.0}";
            sales.text = Mat.TL(S.log.sales);
            clock.text = G.Clock;
            timeFill.style.width = Length.Percent(Mathf.Clamp01(S.t / G.DayLength) * 100f);
            news.text = S.news;

            pauseButton.EnableInClassList("is-on", G.Paused);
            speed1Button.EnableInClassList("is-on", !G.Paused && G.Speed == 1);
            speed3Button.EnableInClassList("is-on", !G.Paused && G.Speed == 3);

            SetUp(0, S.tills >= 3 ? "Kasalar tam" : $"Yeni kasa · {Mat.TL(G.CostTill)}", S.tills >= 3 ? "3/3 kasa açık" : "Kuyruk kısalır, gider +60 TL");
            SetUp(1, S.cap >= 24 ? "Raflar en büyük" : $"Raf büyüt · {Mat.TL(G.CostShelf)}", $"Kapasite {S.cap} → {Mathf.Min(24, S.cap + 4)}");
            SetUp(2, S.staff >= 2 ? "Görevliler tam" : $"Reyon görevlisi · {Mat.TL(G.CostStaff)}", "Raf doldurur, gider +80 TL");
            SetUp(3, S.cam ? "Kamera takılı" : $"Güvenlik kamerası · {Mat.TL(G.CostCam)}", "Hırsızlığa karşı");
            SetUp(4, S.ad > 0 ? "Reklam yayında" : $"El ilanı · {Mat.TL(G.CostAd)}", S.ad > 0 ? $"{Mathf.CeilToInt(S.ad)} sn kaldı" : "40 sn çift müşteri");

            var counts = new int[GameData.Types.Length];
            foreach (var c in G.Customers)
                if (c != null && c.transform.position.z < 9.5f) counts[Array.IndexOf(GameData.Types, c.Type)]++;
            for (int k = 0; k < chipLabels.Length; k++)
            {
                var t = GameData.Types[k];
                var dot = t.Key == "sef" ? "#9aa3a8" : "#" + ColorUtility.ToHtmlStringRGB(t.Body);
                chipLabels[k].text = $"<color={dot}>●</color> {t.Name} {counts[k]}";
                chipLabels[k].EnableInClassList("chip--zero", counts[k] == 0);
            }

            var top = G.Feed.Count > 0 ? G.Feed[0] : null;
            if (top != shownFeedTop) RebuildFeed();

            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i]; var p = S.P[i];
                float ratio = (float)p.price / p.fair;
                c.Price.text = Mat.TL(p.price);
                c.Price.EnableInClassList("price-high", ratio > 1.2f);
                c.Price.EnableInClassList("price-low", ratio < .95f);
                c.Meta.text = $"Raf {p.shelf}/{S.cap} · Depo {p.stock}\nAlış {Mat.TL(p.cost)}" + (p.mult > 1 ? " · <color=#c0442e><b>talep ↑</b></color>" : "");
                c.Fill.style.width = Length.Percent(100f * p.shelf / Mathf.Max(1, S.cap));
                c.Buy.text = $"Al 10 · {Mat.TL(p.cost * 10)}";
                c.Root.EnableInClassList("card--empty", p.shelf == 0);
            }
        }

        void SetUp(int k, string title, string sub) { upTitles[k].text = title; upSubs[k].text = sub; }

        void RebuildFeed()
        {
            feed.Clear();
            shownFeedTop = G.Feed.Count > 0 ? G.Feed[0] : null;
            if (G.Feed.Count == 0) { feed.Add(Text("Henüz yorum yok.", "feed-empty")); return; }
            foreach (var f in G.Feed)
                feed.Add(Text($"<b>{f.Type.Name}</b> <color=#6f6a5c>{f.Clock}</color>\n“{f.Text}”", "feed-item"));
        }

        // ------------------------------------------------------------ diyaloglar
        static Label Text(string text, string cls)
        {
            var l = new Label(text) { enableRichText = true };
            l.AddToClassList(cls);
            return l;
        }

        void AddAction(string text, bool primary, Action onClick)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("button");
            b.AddToClassList("action-button");
            if (primary) b.AddToClassList("action-button--primary");
            dialogActions.Add(b);
        }

        VisualElement Row(VisualElement parent, string key, string value, string valueClass = null, bool total = false)
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            if (total) row.AddToClassList("row--total");
            row.Add(Text(key, "row-key"));
            var v = Text(value, "row-value");
            if (valueClass != null) v.AddToClassList(valueClass);
            row.Add(v);
            parent.Add(row);
            return row;
        }

        void ReportRow(VisualElement parent, bool head, params string[] cells)
        {
            var row = new VisualElement();
            row.AddToClassList("report-row");
            if (head) row.AddToClassList("report-row--head");
            for (int k = 0; k < cells.Length; k++)
            {
                var l = Text(cells[k], "report-cell");
                if (k == 0) l.AddToClassList("report-cell--name");
                row.Add(l);
            }
            parent.Add(row);
        }

        void BuildOverlay()
        {
            overlay.EnableInClassList("hidden", G.Overlay == Overlay.None);
            dialogBody.Clear(); dialogActions.Clear();
            var S = G.S;
            switch (G.Overlay)
            {
                case Overlay.Intro:
                {
                    bool cont = S.day > 1 || S.t > 0;
                    dialogBody.Add(Text(cont ? "Tekrar hoş geldin" : "Dükkânı aç", "dialog-title"));
                    dialogBody.Add(Text(cont
                        ? $"Kayıtlı oyunun duruyor: <b>Gün {S.day}</b>, kasada <b>{Mat.TL(S.money)}</b>."
                        : $"Mahallenin köşesindeki bakkalı devraldın. Kasada {Mat.TL(S.money)} var, günlük gider {Mat.TL(S.rent)}.", "dialog-text"));
                    dialogBody.Add(Text("Dokuz çeşit ürün, yedi tip müşteri var. Her tip farklı saatte gelir, farklı şeyler ister, fiyata ve sıraya farklı tepki verir. Müşteriler aldıklarını sepete koyar, kasada okutur ve yorum yapar.", "dialog-text"));
                    dialogBody.Add(Text("Sürükle: kamerayı döndür · Tekerlek: yakınlaş · Rafa tıkla ya da 1–9: depodan doldur · Müşterinin üstüne gel: ne istediğini gör · Boşluk: duraklat", "dialog-hint"));
                    AddAction(cont ? "Devam et" : "Dükkânı aç", true, () => G.Overlay = Overlay.None);
                    AddAction("Müşteri rehberi", false, () => { G.ReturnPausedFromGuide = false; G.Overlay = Overlay.Guide; });
                    if (cont) AddAction("Yeni oyun", false, G.NewGame);
                    break;
                }
                case Overlay.Guide:
                    dialogBody.Add(Text("Müşteri rehberi", "dialog-title"));
                    dialogBody.Add(Text("Başındaki top: yeşil aldı, sarı pahalı buldu, kırmızı rafı boş buldu ya da kızdı.", "dialog-hint"));
                    foreach (var t in GameData.Types)
                    {
                        var item = new VisualElement();
                        item.AddToClassList("guide-item");
                        var dot = t.Key == "sef" ? "#9aa3a8" : "#" + ColorUtility.ToHtmlStringRGB(t.Body);
                        item.Add(Text($"<color={dot}>●</color> {t.Name}", "guide-name"));
                        item.Add(Text(t.Desc, "guide-desc"));
                        dialogBody.Add(item);
                    }
                    AddAction("Kapat", true, () => { G.Overlay = Overlay.None; G.Paused = G.ReturnPausedFromGuide; });
                    break;
                case Overlay.DayEnd:
                case Overlay.Broke:
                {
                    var L = G.LastLog ?? S.log; bool broke = G.Overlay == Overlay.Broke;
                    dialogBody.Add(Text(broke ? "Dükkân kapandı" : $"Gün {S.day} kapandı", "dialog-title"));
                    var receipt = new VisualElement(); receipt.AddToClassList("receipt"); dialogBody.Add(receipt);
                    Row(receipt, $"Satış ({L.served} müşteri)", Mat.TL(L.sales));
                    Row(receipt, "Toptancı alımları", Mat.TL(-L.goods));
                    Row(receipt, "Kira ve maaşlar", Mat.TL(-S.rent));
                    Row(receipt, "Günün sonucu", Mat.TL(G.LastNet), G.LastNet >= 0 ? "row-value--good" : "row-value--bad", true);

                    if (L.types.Count > 0)
                    {
                        ReportRow(dialogBody, true, "MÜŞTERİ TİPİ", "GELEN", "ÖDEYEN", "CİRO");
                        foreach (var t in GameData.Types)
                        {
                            TypeStat x = null; foreach (var ts in L.types) if (ts.key == t.Key) x = ts;
                            if (x == null) continue;
                            ReportRow(dialogBody, false, t.Name, x.came.ToString(), t.Thief ? "—" : x.served.ToString(), t.Thief ? "—" : Mat.TL(x.sales));
                        }
                    }
                    dialogBody.Add(Text($"Kasa: <b>{Mat.TL(S.money)}</b> · İtibar: <b>{S.rep:0.0} / 5</b>", "dialog-text"));
                    var extra = $"{L.lost} kez müşteri istediğini alamadı";
                    if (L.angry > 0) extra += $", {L.angry} müşteri kuyruktan sıkılıp gitti";
                    if (L.stolen > 0) extra += $", {Mat.TL(L.stolen)} değerinde mal çalındı";
                    if (L.caught > 0) extra += $", {L.caught} kapkaççı yakalandı";
                    dialogBody.Add(Text(extra + ".", "dialog-hint"));
                    if (broke)
                    {
                        dialogBody.Add(Text("Borç 300 TL sınırını aştı. Banka dükkânı kapattı.", "dialog-text"));
                        AddAction("Baştan başla", true, G.NewGame);
                    }
                    else AddAction($"Gün {S.day + 1}'i başlat", true, G.NextDay);
                    break;
                }
            }
        }
    }
}
