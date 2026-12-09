using System;
using UnityEngine;

namespace MahalleMarket
{
    /// <summary>Basit bloklardan insan modeli. Model yerel +Z yönüne bakar.</summary>
    public static class Person
    {
        static readonly uint[] Skins = { 0xf0c9a0, 0xd9a27a, 0xb57c55, 0xf5d6b8 };

        public static GameObject Build(Color body, string kind, out Transform[] legs)
        {
            var root = new GameObject("Kisi_" + kind);
            var t = root.transform;
            legs = new Transform[2];
            uint legCol = kind == "by" ? 0x22262eu : 0x2b2b33u;
            for (int k = 0; k < 2; k++)
            {
                var hip = new GameObject("Bacak").transform;
                hip.SetParent(t, false);
                hip.localPosition = new Vector3(k == 0 ? -.12f : .12f, .5f, 0);
                Mat.Box(hip, .16f, .5f, .18f, 0, -.25f, 0, legCol);
                legs[k] = hip;
            }
            Mat.Prim(PrimitiveType.Cube, t, new Vector3(0, .82f, 0), new Vector3(.56f, .62f, .34f), body);
            Mat.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.36f, 0), Vector3.one * .44f, Mat.Hex(Skins[UnityEngine.Random.Range(0, Skins.Length)]));

            switch (kind)
            {
                case "ogr":
                    Mat.Box(t, .38f, .42f, .18f, 0, .88f, -.26f, 0x2d6e9e);              // sırt çantası
                    Mat.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.52f, 0), new Vector3(.46f, .05f, .46f), Mat.Hex(0xc0442e));
                    Mat.Box(t, .2f, .03f, .18f, 0, 1.49f, .22f, 0xc0442e);              // siper
                    break;
                case "emk":
                    Mat.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.42f, -.02f), new Vector3(.47f, .32f, .47f), Mat.Hex(0xd8d8d8));
                    Mat.Prim(PrimitiveType.Cylinder, t, new Vector3(.36f, .52f, .12f), new Vector3(.06f, .52f, .06f), Mat.Hex(0x5b3a22)); // baston
                    break;
                case "by":
                    Mat.Box(t, .08f, .4f, .02f, 0, .86f, .18f, 0xc0442e);               // kravat
                    Mat.Box(t, .1f, .3f, .4f, .42f, .45f, 0, 0x3a2a1a);                 // çanta
                    Mat.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.44f, 0), new Vector3(.46f, .26f, .46f), Mat.Hex(0x2a1a10));
                    break;
                case "usta":
                    Mat.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.46f, 0), new Vector3(.52f, .34f, .52f), Mat.Hex(0xf2c41b)); // baret
                    Mat.Box(t, .3f, .04f, .3f, 0, 1.42f, .14f, 0xf2c41b);
                    Mat.Box(t, .58f, .1f, .36f, 0, .95f, 0, 0xe8e8e8);                  // yelek şeridi
                    break;
                case "sef":
                    Mat.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.72f, 0), new Vector3(.38f, .21f, .38f), Color.white);
                    Mat.Box(t, .58f, .1f, .36f, 0, .62f, 0, 0x222222);
                    break;
                case "kap":
                    Mat.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.4f, -.06f), new Vector3(.54f, .5f, .54f), Mat.Hex(0x333338)); // kapüşon
                    Mat.Box(t, .56f, .06f, .36f, 0, .55f, 0, 0x555560);
                    break;
                case "aile":
                    Mat.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.42f, -.03f), new Vector3(.48f, .3f, .48f), Mat.Hex(0x5b3a22));
                    Mat.Prim(PrimitiveType.Sphere, t, new Vector3(0, 1.38f, -.24f), Vector3.one * .26f, Mat.Hex(0x5b3a22)); // topuz
                    break;
                case "clerk":
                    Mat.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.52f, 0), new Vector3(.46f, .06f, .46f), body);
                    break;
                case "staff":
                    Mat.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.52f, 0), new Vector3(.46f, .06f, .46f), Mat.Hex(0x22201b));
                    break;
            }
            return root;
        }

        public static void AnimateLegs(Transform[] legs, bool moving, float t)
        {
            float a = moving ? Mathf.Sin(t * 12f) * 30f : 0f;
            legs[0].localRotation = Quaternion.Euler(a, 0, 0);
            legs[1].localRotation = Quaternion.Euler(-a, 0, 0);
        }
    }

    /// <summary>Ürün görselleri (raf, sepet ve tezgâh için).</summary>
    public static class ItemFactory
    {
        public static GameObject Make(int product, float scale = 1f)
        {
            var d = GameData.Products[product];
            PrimitiveType type; Vector3 size; Vector3 rot = Vector3.zero;
            switch (d.Shape)
            {
                case ItemShape.Loaf:   type = PrimitiveType.Capsule;  size = new Vector3(.26f, .22f, .26f); rot = new Vector3(0, 0, 90); break;
                case ItemShape.Carton: type = PrimitiveType.Cube;     size = new Vector3(.24f, .42f, .24f); break;
                case ItemShape.Ball:   type = PrimitiveType.Sphere;   size = Vector3.one * .34f; break;
                case ItemShape.Box:    type = PrimitiveType.Cube;     size = new Vector3(.34f, .3f, .22f); break;
                case ItemShape.Egg:    type = PrimitiveType.Cube;     size = new Vector3(.38f, .14f, .26f); break;
                case ItemShape.Wedge:  type = PrimitiveType.Cylinder; size = new Vector3(.4f, .09f, .4f); break;
                case ItemShape.Water:  type = PrimitiveType.Cylinder; size = new Vector3(.2f, .25f, .2f); break;
                case ItemShape.Bar:    type = PrimitiveType.Cube;     size = new Vector3(.32f, .06f, .16f); break;
                default:               type = PrimitiveType.Cylinder; size = new Vector3(.28f, .23f, .28f); break;
            }
            // Döndürülmüş şekiller için bir taşıyıcı obje kullan: dışarıdan bakınca tek parça.
            var holder = new GameObject(d.Name);
            var g = Mat.Prim(type, holder.transform, Vector3.zero, size, d.Color);
            g.transform.localRotation = Quaternion.Euler(rot);
            holder.transform.localScale = Vector3.one * scale;
            return holder;
        }

        /// <summary>Ürünün tabandan merkeze yüksekliği (rafa oturtmak için).</summary>
        public static float HalfHeight(int product)
        {
            switch (GameData.Products[product].Shape)
            {
                case ItemShape.Loaf: return .13f; case ItemShape.Carton: return .21f; case ItemShape.Ball: return .17f;
                case ItemShape.Box: return .15f; case ItemShape.Egg: return .07f; case ItemShape.Wedge: return .09f;
                case ItemShape.Water: return .25f; case ItemShape.Bar: return .03f; default: return .23f;
            }
        }
    }

    /// <summary>Müşterinin plastik sepeti ya da market arabası.</summary>
    public class Carrier
    {
        public Transform Root, Content;
        public float W, D, Y, Scale, LayerH; public int Cols, Rows;

        public static Carrier Make(Transform owner, bool trolley)
        {
            var c = new Carrier();
            c.Root = new GameObject(trolley ? "Araba" : "Sepet").transform;
            c.Root.SetParent(owner, false);
            c.Content = new GameObject("Icerik").transform;
            c.Content.SetParent(c.Root, false);
            var r = c.Root;
            if (!trolley)
            {
                uint[] cols = { 0xc0442e, 0x2d6e9e, 0x2f8a4f };
                uint col = cols[UnityEngine.Random.Range(0, cols.Length)];
                Mat.Box(r, .46f, .03f, .32f, 0, 0, 0, col);
                Mat.Box(r, .46f, .2f, .02f, 0, .1f, -.15f, col); Mat.Box(r, .46f, .2f, .02f, 0, .1f, .15f, col);
                Mat.Box(r, .02f, .2f, .32f, -.22f, .1f, 0, col); Mat.Box(r, .02f, .2f, .32f, .22f, .1f, 0, col);
                Mat.Box(r, .02f, .16f, .02f, 0, .27f, -.13f, 0x222222); Mat.Box(r, .02f, .16f, .02f, 0, .27f, .13f, 0x222222);
                Mat.Box(r, .02f, .02f, .28f, 0, .35f, 0, 0x222222);
                r.localPosition = new Vector3(.44f, .42f, .08f);
                c.W = .4f; c.D = .26f; c.Y = .03f; c.Cols = 3; c.Rows = 2; c.Scale = .55f; c.LayerH = .1f;
            }
            else
            {
                const uint m = 0xb8bec4;
                Mat.Box(r, .6f, .02f, .72f, 0, .55f, 0, m);
                Mat.Box(r, .6f, .34f, .02f, 0, .72f, -.36f, m); Mat.Box(r, .6f, .34f, .02f, 0, .72f, .36f, m);
                Mat.Box(r, .02f, .34f, .72f, -.3f, .72f, 0, m); Mat.Box(r, .02f, .34f, .72f, .3f, .72f, 0, m);
                foreach (var p in new[] { new Vector2(-.26f, -.3f), new Vector2(.26f, -.3f), new Vector2(-.26f, .3f), new Vector2(.26f, .3f) })
                {
                    Mat.Box(r, .03f, .5f, .03f, p.x, .28f, p.y, m);
                    var w = Mat.Prim(PrimitiveType.Cylinder, r, new Vector3(p.x, .06f, p.y), new Vector3(.12f, .02f, .12f), Mat.Hex(0x222222));
                    w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                }
                Mat.Box(r, .66f, .04f, .04f, 0, .98f, -.44f, 0xc0442e);
                Mat.Box(r, .03f, .24f, .03f, -.3f, .86f, -.4f, m); Mat.Box(r, .03f, .24f, .03f, .3f, .86f, -.4f, m);
                r.localPosition = new Vector3(0, 0, .78f);
                c.W = .54f; c.D = .66f; c.Y = .56f; c.Cols = 4; c.Rows = 4; c.Scale = .7f; c.LayerH = .12f;
            }
            return c;
        }

        public Vector3 SlotPos(int k)
        {
            int per = Cols * Rows, layer = k / per, j = k % per;
            return new Vector3(-W / 2 + (j % Cols + .5f) * W / Cols, Y + .06f + layer * LayerH, -D / 2 + (j / Cols + .5f) * D / Rows);
        }
    }

    /// <summary>Raftan sepete, sepetten tezgâha kavisli uçuş.</summary>
    public class FlyingItem : MonoBehaviour
    {
        Vector3 from; Func<Vector3> target; Action<Transform> done; float t;

        public static void Launch(Transform item, Vector3 fromWorld, Func<Vector3> target, Action<Transform> done)
        {
            var old = item.GetComponent<FlyingItem>();
            if (old != null) { old.done = null; DestroyImmediate(old); }
            item.SetParent(null, true);
            item.position = fromWorld;
            var f = item.gameObject.AddComponent<FlyingItem>();
            f.from = fromWorld; f.target = target; f.done = done;
        }

        void Update()
        {
            t = Mathf.Min(1f, t + Time.deltaTime * 2.4f);
            Vector3 to;
            try { to = target(); } catch { Destroy(gameObject); return; }
            transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .45f;
            transform.Rotate(0, 360f * Time.deltaTime, 0);
            if (t >= 1f)
            {
                var cb = done; done = null;
                Destroy(this);
                cb?.Invoke(transform);
            }
        }
    }

    /// <summary>Müşterinin başının üstünde kameraya dönük konuşma balonu.</summary>
    public class SpeechBubble : MonoBehaviour
    {
        TextMesh text; Transform bg, border; float life;

        public static SpeechBubble Create(Transform owner, float height)
        {
            var go = new GameObject("Balon");
            go.transform.SetParent(owner, false);
            go.transform.localPosition = new Vector3(0, height, 0);
            var b = go.AddComponent<SpeechBubble>();
            b.border = Mat.Box(go.transform, 1, .46f, .01f, 0, 0, .03f, 0x22201b).transform;
            b.bg = Mat.Box(go.transform, 1, .4f, .01f, 0, 0, .02f, 0xfffdf6).transform;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.text = Mat.Text(go.transform, "", Vector3.zero, .2f, Mat.Hex(0x22201b), false);
            go.SetActive(false);
            return b;
        }

        public void Show(string s, float seconds)
        {
            text.text = s;
            float w = s.Length * .105f + .3f;
            bg.localScale = new Vector3(w, .4f, .01f);
            border.localScale = new Vector3(w + .06f, .46f, .01f);
            life = seconds;
            transform.localScale = Vector3.one;
            gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
            life -= Time.deltaTime;
            if (life < .25f) transform.localScale = Vector3.one * Mathf.Max(0.01f, life / .25f);
            if (life <= 0) gameObject.SetActive(false);
        }
    }
}
