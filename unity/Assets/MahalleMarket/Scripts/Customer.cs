using System.Collections.Generic;
using UnityEngine;

namespace MahalleMarket
{
    public enum CState { Enter, Walk, Browse, Queue, Paid, Leave }

    public class Customer : MonoBehaviour
    {
        public CustomerTypeDef Type;
        public readonly List<int> Wants = new List<int>();
        public int Cart, Items;
        public CState State = CState.Enter;
        public bool Trolley;
        public float Off;

        readonly Queue<Vector3> path = new Queue<Vector3>();
        readonly List<Transform> basket = new List<Transform>();
        readonly List<Transform> onCounter = new List<Transform>();
        Checkout till;
        Carrier car;
        Transform[] legs, childLegs;
        Transform child;
        GameObject bag;
        Renderer moodRend;
        SpeechBubble speech;
        float wait, patience, speed, pay, moodT, walkT;
        int side, scanned;
        bool saidQ, cleared;

        static MarketGame G => MarketGame.I;
        ProductState P(int i) => G.S.P[i];

        // ------------------------------------------------------------ oluşturma
        public static Customer Spawn(CustomerTypeDef ty)
        {
            var go = Person.Build(ty.Body, ty.Key, out var legs);
            var c = go.AddComponent<Customer>();
            c.Type = ty; c.legs = legs;
            c.side = Random.value < .5f ? -1 : 1;
            go.transform.position = new Vector3(c.side * 20f, 0, Random.Range(12.6f, 13.6f));
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0, .85f, 0); cap.height = 1.7f; cap.radius = .35f;

            int n = Random.Range(ty.Count.x, ty.Count.y + 1);
            for (int k = 0; k < n * 3 && c.Wants.Count < n; k++) { int w = c.PickWant(); if (!c.Wants.Contains(w)) c.Wants.Add(w); }
            c.Wants.Sort((a, b) => GameData.Products[a].Row == GameData.Products[b].Row ? 0 : GameData.Products[a].Row == Lane.Back ? -1 : 1);

            float headTop = ty.Key == "sef" ? 2.3f : 2f;
            var mood = Mat.Prim(PrimitiveType.Sphere, go.transform, new Vector3(0, headTop, 0), Vector3.one * .3f, Color.white);
            c.moodRend = mood.GetComponent<Renderer>(); mood.SetActive(false);
            c.speech = SpeechBubble.Create(go.transform, headTop + .55f);
            c.bag = Mat.Box(go.transform, .3f, .35f, .2f, -.38f, .6f, 0, 0xf3efe4); c.bag.SetActive(false);

            c.Trolley = ty.Trolley;
            if (!ty.Thief)
            {
                c.car = Carrier.Make(go.transform, c.Trolley);
                if (!c.Trolley && (ty.Key == "by" || ty.Key == "emk")) c.car.Root.localPosition = new Vector3(-.44f, .42f, .08f);
            }
            if (ty.Child)
            {
                var ch = Person.Build(Mat.Hex(0xe0a526), "ogr", out c.childLegs);
                ch.transform.localScale = Vector3.one * .6f;
                ch.transform.position = go.transform.position + new Vector3(c.side * .8f, 0, 0);
                c.child = ch.transform;
            }
            c.patience = Random.Range(ty.Patience.x, ty.Patience.y);
            c.speed = Random.Range(ty.Speed.x, ty.Speed.y);
            c.Off = Random.Range(-.7f, .7f);
            c.path.Enqueue(new Vector3(Random.Range(-1f, 1f), 0, 11));
            c.path.Enqueue(MarketGame.Door);
            G.S.log.Get(ty.Key).came++;
            return c;
        }

        int PickWant()
        {
            float sum = 0;
            foreach (var kv in Type.Wants) sum += kv.Value * P(kv.Key).mult;
            float r = Random.value * sum;
            foreach (var kv in Type.Wants) { r -= kv.Value * P(kv.Key).mult; if (r <= 0) return kv.Key; }
            foreach (var kv in Type.Wants) return kv.Key;
            return 0;
        }

        // ------------------------------------------------------------ hareket
        bool MoveTo(Vector3 v, float dt)
        {
            var p = transform.position; v.y = 0;
            var d = v - p; d.y = 0;
            if (d.magnitude < .08f) { Person.AnimateLegs(legs, false, 0); return true; }
            transform.position = Vector3.MoveTowards(p, v, speed * dt);
            transform.rotation = Quaternion.LookRotation(d.normalized);
            walkT += dt * speed / 2.5f;
            Person.AnimateLegs(legs, true, walkT);
            return false;
        }

        void SetPath(List<Vector3> pts) { path.Clear(); foreach (var p in pts) path.Enqueue(p); }
        void FaceShelf() => transform.rotation = Quaternion.LookRotation(Vector3.back);

        public void ToExit()
        {
            path.Clear();
            if (transform.position.z <= 3f) foreach (var p in MarketGame.Route(transform.position, Off, new Vector3(Off, 0, MarketGame.LaneZ(Lane.Mid)), Lane.Mid)) path.Enqueue(p);
            path.Enqueue(MarketGame.Door);
            path.Enqueue(new Vector3(side * 20f, 0, 13));
            State = State == CState.Paid ? CState.Paid : CState.Leave;
        }

        void Mood(uint hex) { moodRend.sharedMaterial = Mat.Get(Mat.Hex(hex)); moodRend.gameObject.SetActive(true); moodT = 1.6f; }

        void Say(string text) { speech.Show(text, 3.2f); G.AddFeed(Type, text); }

        // ------------------------------------------------------------ karar
        void Decide()
        {
            if (Wants.Count > 0)
            {
                var sh = G.Shelves[Wants[0]];
                var sp = sh.Stand + new Vector3(Off, 0, Trolley ? .5f : 0);
                SetPath(MarketGame.Route(transform.position, Off, sp, sh.Lane));
                State = CState.Walk; return;
            }
            if (Type.Thief)
            {
                if (Items > 0) { G.S.log.stolen += Cart; G.Toast($"Kapkaççı {Mat.TL(Cart)} değerinde ürünle kaçtı"); Mood(0xc0442e); }
                speed *= 1.3f; ToExit(); return;
            }
            if (Items > 0)
            {
                till = G.Tills[0];
                foreach (var t in G.Tills) if (t.Queue.Count < till.Queue.Count) till = t;
                till.Queue.Add(this); wait = 0; State = CState.Queue;
                var pts = MarketGame.Route(transform.position, Off, till.Way[0], Lane.Mid);
                pts.Add(till.Way[1]);
                SetPath(pts); return;
            }
            ToExit();
        }

        void AtShelf()
        {
            int i = Wants[0]; Wants.RemoveAt(0);
            var p = P(i); var name = GameData.Products[i].Name; var ty = Type;
            if (ty.Thief)
            {
                if (p.shelf <= 0) return;
                int tq = Mathf.Min(p.shelf, Random.Range(ty.Qty.x, ty.Qty.y + 1));
                float chance = .12f + (G.S.cam ? .45f : 0f) + (G.StaffNear(transform.position, 5f) ? .5f : 0f);
                if (Random.value < chance)
                {
                    G.S.log.caught++; Wants.Clear(); Mood(0xe0a526);
                    G.Toast($"Kapkaççı {name} çalarken yakalandı");
                    G.S.rep = Mathf.Min(5, G.S.rep + .08f); speed *= 1.4f; Items = 0; Cart = 0;
                    Say(GameData.Line("yakalandi", ty)); return;
                }
                TakeItems(i, tq); p.shelf -= tq; Items += tq; Cart += p.price * tq; return;
            }
            float r = (float)p.price / p.fair;
            float pBuy = r <= 1 ? .9f + (1 - r) * .6f : .9f - (r - 1) * ty.Sens * 2.4f;
            pBuy = Mathf.Clamp(pBuy + (G.S.rep - 3) * .04f, 0, .98f);
            var stat = G.S.log.Get(ty.Key);
            if (p.shelf <= 0)
            {
                G.RepDelta(ty, -.1f); G.S.log.lost++; stat.lost++; Mood(0xc0442e);
                Say(GameData.Line("bos", ty, name, p.price));
            }
            else if (Random.value < pBuy)
            {
                int q = Mathf.Min(p.shelf, Random.Range(ty.Qty.x, ty.Qty.y + 1));
                TakeItems(i, q); p.shelf -= q; Cart += p.price * q; Items += q;
                G.RepDelta(ty, r < 1.05f ? .02f : .004f); Mood(0x2f8a4f);
                if (r < .95f) Say(GameData.Line("ucuz", ty, name, p.price));
                else if (Random.value < .25f) Say(GameData.Line("aldi", ty, name, p.price));
            }
            else
            {
                G.RepDelta(ty, -.04f); G.S.log.lost++; stat.lost++; Mood(0xe0a526);
                Say(GameData.Line("pahali", ty, name, p.price));
            }
        }

        // ------------------------------------------------------------ sepet
        void TakeItems(int i, int q)
        {
            var sh = G.Shelves[i];
            for (int j = 0; j < q; j++)
            {
                var from = sh.ItemWorldPos(P(i).shelf - 1 - j);
                var item = ItemFactory.Make(i).transform;
                if (car == null)
                {
                    item.localScale = Vector3.one * .7f;
                    var me = transform;
                    FlyingItem.Launch(item, from, () => me.TransformPoint(new Vector3(0, .85f, 0)), t => Destroy(t.gameObject));
                    continue;
                }
                var slot = car.SlotPos(basket.Count);
                basket.Add(item);
                item.localScale = Vector3.one * car.Scale;
                var content = car.Content;
                FlyingItem.Launch(item, from, () => content.TransformPoint(slot), t =>
                {
                    if (cleared || this == null) { Destroy(t.gameObject); return; }
                    t.SetParent(content, false);
                    t.localPosition = slot;
                    t.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                });
            }
        }

        void Scan()
        {
            int want = Mathf.Min(basket.Count, Mathf.FloorToInt(pay / .3f));
            while (scanned < want)
            {
                var m = basket[scanned]; int k = scanned; var t = till;
                if (m != null)
                    FlyingItem.Launch(m, m.position, () => t.CounterPos(k), it =>
                    {
                        if (cleared || this == null) { Destroy(it.gameObject); return; }
                        it.position = t.CounterPos(k); onCounter.Add(it);
                    });
                scanned++;
            }
        }

        void PackUp()
        {
            foreach (var m in onCounter) if (m != null) Destroy(m.gameObject);
            foreach (var m in basket) if (m != null) Destroy(m.gameObject);
            onCounter.Clear(); basket.Clear();
            int bags = Mathf.Clamp(Mathf.CeilToInt(Items / 3f), 1, 4);
            if (Trolley && car != null)
            {
                for (int k = 0; k < bags; k++)
                {
                    var s = car.SlotPos(k * 2); s.y = car.Y + .16f;
                    Mat.Box(car.Content, new Vector3(.22f, .3f, .18f), s, Mat.Hex(0xf3efe4));
                }
            }
            else
            {
                if (car != null) car.Root.gameObject.SetActive(false);
                bag.SetActive(true);
                bag.transform.localScale = new Vector3(.3f, .35f, .2f) * (.8f + Mathf.Min(1f, Items / 5f) * .5f);
            }
        }

        public void ClearCarrier()
        {
            cleared = true;
            foreach (var m in basket) if (m != null) Destroy(m.gameObject);
            foreach (var m in onCounter) if (m != null) Destroy(m.gameObject);
            basket.Clear(); onCounter.Clear();
            if (car != null && !Trolley) car.Root.gameObject.SetActive(false);
        }

        /// <summary>Gün bittiğinde: kuyruktan çık, ödemediyse sepeti bırak, dükkândan çık.</summary>
        public void ForceLeave()
        {
            if (State == CState.Leave || State == CState.Paid) return;
            if (till != null) till.Queue.Remove(this);
            ClearCarrier(); Items = 0; Cart = 0;
            ToExit();
        }

        // ------------------------------------------------------------ döngü
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (moodT > 0 && (moodT -= dt) <= 0) moodRend.gameObject.SetActive(false);
            if (child != null)
            {
                var back = transform.position + transform.rotation * new Vector3(-.55f, 0, -.5f);
                var d = back - child.position; float L = d.magnitude;
                if (L > .05f) { child.position += d * Mathf.Min(1f, dt * 4f); child.rotation = transform.rotation; }
                Person.AnimateLegs(childLegs, L > .15f, walkT * 1.6f);
            }

            if (path.Count > 0)
            {
                if (MoveTo(path.Peek(), dt)) path.Dequeue();
                if (path.Count > 0) return;
            }

            switch (State)
            {
                case CState.Enter: Decide(); break;
                case CState.Walk: State = CState.Browse; wait = 0; break;
                case CState.Browse:
                    FaceShelf(); wait += dt;
                    if (wait > (Type.Thief ? .5f : .9f)) { AtShelf(); Decide(); }
                    break;
                case CState.Queue: QueueTick(dt); break;
                case CState.Paid:
                case CState.Leave:
                    G.Customers.Remove(this);
                    if (child != null) Destroy(child.gameObject);
                    Destroy(gameObject);
                    break;
            }
        }

        void QueueTick(float dt)
        {
            var q = till.Queue; int idx = q.IndexOf(this);
            if (idx < 0) { ToExit(); return; }
            var spot = till.Spot + new Vector3(0, 0, till.QueueOffset(idx));
            wait += dt;
            if (!saidQ && wait > patience * .55f && idx > 0) { saidQ = true; Say(GameData.Line("sira", Type)); }
            if (wait > patience && idx > 0)
            {
                q.RemoveAt(idx); G.RepDelta(Type, -.2f); G.S.log.angry++; G.S.log.Get(Type.Key).lost++; Mood(0xc0442e);
                Say(GameData.Line("gitti", Type));
                ClearCarrier(); Items = 0; Cart = 0;
                G.Toast($"Bir {Type.Name.ToLower(new System.Globalization.CultureInfo("tr-TR"))} kuyrukta beklemekten sıkılıp gitti");
                ToExit(); return;
            }
            if (MoveTo(spot, dt) && idx == 0)
            {
                FaceShelf();
                pay += dt; Scan();
                if (scanned >= basket.Count && pay > scanned * .3f + .9f)
                {
                    PackUp();
                    G.S.money += Cart; G.S.log.sales += Cart; G.S.log.served++;
                    var st = G.S.log.Get(Type.Key); st.served++; st.sales += Cart;
                    q.RemoveAt(0);
                    G.FloatText(transform.position, "+" + Mat.TL(Cart));
                    Say(GameData.Line(wait > patience * .6f ? "gec" : "odedi", Type));
                    State = CState.Paid; ToExit();
                }
            }
        }

        public string Describe()
        {
            string st;
            switch (State)
            {
                case CState.Enter: st = "içeri giriyor"; break;
                case CState.Walk: st = "reyonlar arasında"; break;
                case CState.Browse: st = "rafa bakıyor"; break;
                case CState.Queue: st = "kasada sırada"; break;
                default: st = "çıkıyor"; break;
            }
            var s = $"{Type.Name} · {st}";
            if (Items > 0) s += $" · sepette {Items} ürün ({Mat.TL(Cart)})";
            if (Wants.Count > 0 && !Type.Thief)
            {
                var names = new List<string>(); foreach (var w in Wants) names.Add(GameData.Products[w].Name);
                s += " · arıyor: " + string.Join(", ", names);
            }
            return s;
        }
    }
}
