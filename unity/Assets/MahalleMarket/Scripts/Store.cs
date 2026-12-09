using System.Collections.Generic;
using UnityEngine;

namespace MahalleMarket
{
    /// <summary>Tek ürünün rafı. Üzerine tıklanınca depodan doldurulur.</summary>
    public class Shelf : MonoBehaviour
    {
        public int Index;
        public Lane Lane;
        public Vector3 Stand;            // müşterinin durduğu nokta
        public GameObject[] Items = new GameObject[24];
        TextMesh priceText;
        int shownPrice = -1, shownCount = -1;

        public void Init(int i, TextMesh price) { Index = i; priceText = price; }

        public Vector3 ItemWorldPos(int k) => Items[Mathf.Clamp(k, 0, Items.Length - 1)].transform.position;

        public void Refresh(ProductState p)
        {
            if (p.shelf != shownCount)
            {
                shownCount = p.shelf;
                for (int k = 0; k < Items.Length; k++) Items[k].SetActive(k < p.shelf);
            }
            if (p.price != shownPrice) { shownPrice = p.price; priceText.text = p.price + " TL"; }
        }
    }

    /// <summary>Kasa: kuyruk, okutma tezgâhı ve kasiyer.</summary>
    public class Checkout
    {
        public float X, Z;
        public readonly List<Customer> Queue = new List<Customer>();
        public Vector3 Spot; public Vector3[] Way; public Transform Clerk;

        public Vector3 CounterPos(int k) => new Vector3(X - .85f + (k % 4) * .24f, 1.1f, Z + .25f - ((k / 4) % 3) * .25f);

        /// <summary>Kuyruktaki sıraya göre müşterinin bekleme noktası (arabalılar daha çok yer kaplar).</summary>
        public float QueueOffset(int idx)
        {
            if (Queue.Count == 0) return 0;
            float z = Queue[0].Trolley ? .7f : 0f;
            for (int k = 1; k <= idx && k < Queue.Count; k++) z += .95f + (Queue[k].Trolley ? .9f : 0f);
            return z;
        }
    }

    /// <summary>Mağazayı primitiflerden kurar.</summary>
    public static class StoreBuilder
    {
        public static readonly float[] TillX = { 5f, 8.4f, -6f };

        public static void Build(MarketGame g)
        {
            var w = new GameObject("Dukkan").transform;
            g.World = w;

            // Zemin: dama karo
            var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            tex.SetPixels(new[] { Mat.Hex(0xe2dccb), Mat.Hex(0xcdc4ad), Mat.Hex(0xcdc4ad), Mat.Hex(0xe2dccb) });
            tex.Apply();
            var floor = Mat.Box(w, new Vector3(22, .1f, 18), new Vector3(0, -.05f, 0), Color.white);
            var fm = new Material(Mat.LitShader) { mainTexture = tex, mainTextureScale = new Vector2(11, 9) };
            floor.GetComponent<Renderer>().sharedMaterial = fm;
            Mat.Box(w, 120, .1f, 120, 0, -.12f, 0, 0x56705c);       // çim
            Mat.Box(w, 44, .1f, 5, 0, -.08f, 12, 0x8b8a83);         // kaldırım

            // Duvarlar: arka ve yanlar yüksek, ön vitrin alçak (kamera görsün)
            Mat.Box(w, 22, 3.4f, .3f, 0, 1.7f, -9, 0x7d9a86);
            Mat.Box(w, .3f, 3.4f, 18, -11, 1.7f, 0, 0x8aa792);
            Mat.Box(w, .3f, 3.4f, 18, 11, 1.7f, 0, 0x8aa792);
            Mat.Box(w, 8.5f, .6f, .3f, -6.75f, .3f, 9, 0x7d9a86);
            Mat.Box(w, 8.5f, .6f, .3f, 6.75f, .3f, 9, 0x7d9a86);
            Mat.Box(w, .25f, 3.4f, .3f, -2.5f, 1.7f, 9, 0x5b4a3a);
            Mat.Box(w, .25f, 3.4f, .3f, 2.5f, 1.7f, 9, 0x5b4a3a);
            // Tabela ve tente
            Mat.Box(w, 7, .9f, .3f, 0, 3.8f, 9.2f, 0xe0a526);
            Mat.Text(w, "MAHALLE MARKET", new Vector3(0, 3.8f, 9.37f), .55f, Mat.Hex(0x22201b));
            for (int k = 0; k < 10; k++)
            {
                var s = Mat.Box(w, .7f, .08f, 1.4f, -3.15f + k * .7f, 3.1f, 9.8f, k % 2 == 1 ? 0xf3efe4u : 0xc0442eu);
                s.transform.localRotation = Quaternion.Euler(-20, 0, 0);
            }
            // Saksılar ve ağaçlar
            foreach (var p in new[] { new Vector2(-10, 8), new Vector2(10, 8), new Vector2(-10, -8), new Vector2(-10.2f, -1.5f) })
            {
                Mat.Box(w, .6f, .6f, .6f, p.x, .3f, p.y, 0x8a5a3a);
                Mat.Prim(PrimitiveType.Sphere, w, new Vector3(p.x, 1f, p.y), Vector3.one, Mat.Hex(0x3f7a45));
            }
            foreach (var p in new[] { new Vector2(-16, 13), new Vector2(-9, 15), new Vector2(9, 15), new Vector2(16, 13), new Vector2(-17, -4), new Vector2(17, 2) })
            {
                Mat.Box(w, .4f, 2, .4f, p.x, 1, p.y, 0x6b4a2e);
                Mat.Prim(PrimitiveType.Sphere, w, new Vector3(p.x, 2.8f, p.y), Vector3.one * 2.6f, Mat.Hex(0x3f7a45));
            }
            // Depo kapısı
            Mat.Box(w, 2, 2.6f, .1f, 9, 1.3f, -8.85f, 0x5b4a3a);
            Mat.Box(w, 2, .5f, .05f, 9, 2.9f, -8.8f, 0x22201b);
            Mat.Text(w, "DEPO", new Vector3(9, 2.9f, -8.76f), .32f, Mat.Hex(0xf3efe4));

            // Güvenlik kamerası (satın alınınca görünür)
            var cam = new GameObject("GuvenlikKamerasi").transform;
            cam.SetParent(w, false);
            Mat.Box(cam, .5f, .25f, .25f, 0, 0, 0, 0xdddddd);
            Mat.Box(cam, .12f, .12f, .12f, 0, 0, .18f, 0x111111);
            Mat.Prim(PrimitiveType.Sphere, cam, new Vector3(.18f, .08f, .13f), Vector3.one * .08f, Mat.Hex(0xff3030));
            cam.localPosition = new Vector3(-10.6f, 3.1f, 8.4f);
            cam.localRotation = Quaternion.Euler(25, 135, 0);
            g.CamModel = cam.gameObject;

            // Tavan lambaları
            foreach (var p in new[] { new Vector2(-5, -1), new Vector2(5, -1), new Vector2(-5, -6), new Vector2(5, -6), new Vector2(0, 4) })
            {
                var lg = new GameObject("Lamba");
                lg.transform.SetParent(w, false);
                lg.transform.localPosition = new Vector3(p.x, 3.6f, p.y);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.range = 13; l.color = Mat.Hex(0xffe2a8); l.intensity = 0;
                g.Lamps.Add(l);
                var disc = Mat.Prim(PrimitiveType.Cylinder, w, new Vector3(p.x, 3.95f, p.y), new Vector3(.7f, .04f, .7f), Mat.Hex(0xfff2d0));
                disc.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Raflar
            g.Shelves = new Shelf[GameData.Products.Length];
            for (int i = 0; i < GameData.Products.Length; i++) g.Shelves[i] = BuildShelf(w, i);
        }

        static Shelf BuildShelf(Transform w, int i)
        {
            var d = GameData.Products[i];
            float z = d.Row == Lane.Back ? -4.5f : .2f;
            var root = new GameObject("Raf_" + d.Name);
            var t = root.transform;
            t.SetParent(w, false);
            t.localPosition = new Vector3(d.X, 0, z);

            Mat.Box(t, 3.2f, .1f, 1.1f, 0, .08f, 0, 0x5b4a3a);
            Mat.Box(t, 3.2f, 2.3f, .12f, 0, 1.2f, -.5f, 0x4a3c2f);
            foreach (var y in new[] { .1f, 1.0f, 1.9f }) Mat.Box(t, 3.2f, .08f, 1.1f, 0, y + .12f, 0, 0x6d5a47);
            Mat.Box(t, .08f, 2.3f, 1.1f, -1.58f, 1.2f, 0, 0x4a3c2f);
            Mat.Box(t, .08f, 2.3f, 1.1f, 1.58f, 1.2f, 0, 0x4a3c2f);
            Mat.Prim(PrimitiveType.Cube, t, new Vector3(0, 2.6f, 0), new Vector3(3.2f, .45f, 1.15f), d.Color);
            Mat.Text(t, d.Name.ToUpper(new System.Globalization.CultureInfo("tr-TR")), new Vector3(0, 2.6f, .59f), .3f, d.DarkLabel ? Mat.Hex(0x22201b) : Color.white);

            var shelf = root.AddComponent<Shelf>();
            for (int k = 0; k < 24; k++)
            {
                int lvl = k / 8, c = k % 8;
                var it = ItemFactory.Make(i);
                it.transform.SetParent(t, false);
                float shelfTop = .26f + lvl * .9f;
                it.transform.localPosition = new Vector3(-1.3f + (c % 4) * .86f + (c > 3 ? .43f : 0), shelfTop + ItemFactory.HalfHeight(i), c > 3 ? -.15f : .25f);
                shelf.Items[k] = it;
            }
            Mat.Box(t, .8f, .3f, .02f, 0, .3f, .57f, 0xfffbe8);
            Mat.Box(t, .06f, .3f, .025f, -.37f, .3f, .57f, 0xc0442e);
            var price = Mat.Text(t, "", new Vector3(0, .3f, .59f), .2f, Mat.Hex(0x22201b));

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 1.4f, 0); col.size = new Vector3(3.3f, 2.9f, 1.3f);

            shelf.Init(i, price);
            shelf.Lane = d.Row;
            shelf.Stand = new Vector3(d.X, 0, z + 1.35f);
            return shelf;
        }

        public static Checkout BuildTill(MarketGame g, int n)
        {
            float x = TillX[n], z = 4.2f;
            var w = g.World;
            Mat.Box(w, 2.4f, 1, 1.1f, x, .5f, z, 0x3a3530);
            Mat.Box(w, .5f, .35f, .4f, x + .6f, 1.18f, z, 0x1d1d1d);
            Mat.Box(w, 1.2f, .04f, .9f, x - .4f, 1.02f, z, 0x777777);
            var clerk = Person.Build(Mat.Hex(0x2f8a4f), "clerk", out _);
            clerk.transform.SetParent(w, false);
            clerk.transform.localPosition = new Vector3(x, 0, z - 1);
            float wx = x > 0 ? x - 1.8f : x + 1.8f;
            return new Checkout
            {
                X = x, Z = z, Clerk = clerk.transform,
                Spot = new Vector3(x - .3f, 0, z + 1.1f),
                Way = new[] { new Vector3(wx, 0, MarketGame.LaneZ(Lane.Mid)), new Vector3(wx, 0, z + 1.1f) }
            };
        }
    }
}
