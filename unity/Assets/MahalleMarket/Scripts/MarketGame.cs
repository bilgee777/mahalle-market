using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahalleMarket
{
    public enum Overlay { None, Intro, Guide, DayEnd, Broke }

    public class FeedEntry { public CustomerTypeDef Type; public string Text, Clock; }

    /// <summary>
    /// Oyunun beyni. Boş bir sahnede boş bir GameObject'e eklemen yeterli:
    /// dükkânı, kamerayı, ışıkları ve arayüzü kendisi kurar.
    /// </summary>
    public class MarketGame : MonoBehaviour
    {
        public static MarketGame I;

        [Header("Ayarlar")]
        [Tooltip("Bir oyun gününün gerçek saniye cinsinden uzunluğu (08:00–22:00).")]
        public float DayLength = 120f;
        [Tooltip("Açılışta kayıtlı oyunu yüklemesin.")]
        public bool IgnoreSave = false;

        const string SaveKey = "MahalleMarket_v1";
        public static readonly Vector3 Door = new Vector3(0, 0, 9.6f);
        public static readonly Vector3 Warehouse = new Vector3(10.3f, 0, -6.4f);

        public SaveData S;
        public int Speed = 1;
        public bool Paused;
        public Overlay Overlay = Overlay.Intro;
        public bool ReturnPausedFromGuide;

        public readonly List<Customer> Customers = new List<Customer>();
        public readonly List<Checkout> Tills = new List<Checkout>();
        public readonly List<StaffWorker> Staff = new List<StaffWorker>();
        public readonly List<Light> Lamps = new List<Light>();
        public readonly List<FeedEntry> Feed = new List<FeedEntry>();
        public Shelf[] Shelves;
        public Transform World;
        public GameObject CamModel;
        public Light Sun;

        public string ToastText; public float ToastUntil;
        public DayLog LastLog; public int LastNet;
        public string Tooltip;

        Camera cam;
        float spawnT = 1, saveT, blinkT;
        static readonly Color SkyDay = Mat.Hex(0x9cc3c9), SkyNight = Mat.Hex(0x101820);

        public float Hour => 8f + S.t / DayLength * 14f;
        public string Clock { get { float m = 8 * 60 + S.t / DayLength * 14 * 60; return $"{(int)(m / 60):00}:{(int)(m % 60):00}"; } }
        public static float LaneZ(Lane l) => l == Lane.Back ? -2.4f : 2.0f;

        // ------------------------------------------------------------ kurulum
        void Awake()
        {
            I = this;
            Load();
            StoreBuilder.Build(this);
            for (int k = 0; k < S.tills; k++) Tills.Add(StoreBuilder.BuildTill(this, k));
            for (int k = 0; k < S.staff; k++) Staff.Add(StaffWorker.Create());
            CamModel.SetActive(S.cam);
            SetupCameraAndLights();
            if (GetComponent<MarketHUD>() == null) gameObject.AddComponent<MarketHUD>();
            if (string.IsNullOrEmpty(S.news)) S.news = "Açılış günü. Müşteriler meraklı.";
            Overlay = Overlay.Intro;
        }

        void SetupCameraAndLights()
        {
            cam = Camera.main;
            if (cam == null) { var cg = new GameObject("Main Camera") { tag = "MainCamera" }; cam = cg.AddComponent<Camera>(); cg.AddComponent<AudioListener>(); }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 48; cam.nearClipPlane = .1f; cam.farClipPlane = 150;
            if (cam.GetComponent<CameraRig>() == null) cam.gameObject.AddComponent<CameraRig>();

#if UNITY_2023_1_OR_NEWER
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
#else
            var lights = FindObjectsOfType<Light>();
#endif
            foreach (var l in lights) if (l.type == LightType.Directional) { Sun = l; break; }
            if (Sun == null) { Sun = new GameObject("Gunes").AddComponent<Light>(); Sun.type = LightType.Directional; }
            Sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 38; RenderSettings.fogEndDistance = 75;
        }

        // ------------------------------------------------------------ kayıt
        void Load()
        {
            S = null;
            if (!IgnoreSave && PlayerPrefs.HasKey(SaveKey))
            {
                try { S = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)); } catch { S = null; }
                if (S != null && (S.P == null || S.P.Count != GameData.Products.Length)) S = null;
            }
            if (S == null) S = SaveData.Fresh();
            if (S.log == null) S.log = new DayLog();
            S.tills = Mathf.Clamp(S.tills, 1, 3); S.staff = Mathf.Clamp(S.staff, 0, 2);
        }

        public void Save() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(S)); PlayerPrefs.Save(); }
        void OnApplicationPause(bool p) { if (p && S != null) Save(); }
        void OnApplicationQuit() { if (S != null) Save(); }

        public void NewGame()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        // ------------------------------------------------------------ döngü
        void Update()
        {
            bool running = Overlay == Overlay.None && !Paused;
            Time.timeScale = running ? Speed : 0f;

            if (Overlay == Overlay.None)
            {
                if (In.SpaceDown) Paused = !Paused;
                for (int d = 1; d <= GameData.Products.Length; d++) if (In.DigitDown(d)) Restock(d - 1, false);
            }

            if (running)
            {
                float dt = Time.deltaTime;
                S.t += dt;
                if (S.ad > 0) S.ad -= dt;
                spawnT -= dt;
                bool open = S.t < DayLength * .95f;
                if (open && spawnT <= 0 && Customers.Count < 24)
                {
                    Customers.Add(Customer.Spawn(PickType()));
                    spawnT = Mathf.Max(.7f, (6.2f - S.rep) * .85f) / (S.ad > 0 ? 2f : 1f) + Random.Range(0f, 1.3f);
                }
                if ((saveT += Time.unscaledDeltaTime) > 5f) { saveT = 0; Save(); }
                if (S.t >= DayLength) EndDay();
            }

            for (int i = 0; i < Shelves.Length; i++) Shelves[i].Refresh(S.P[i]);
            foreach (var t in Tills) t.Clerk.rotation = Quaternion.Euler(0, t.Queue.Count > 0 ? 0 : Mathf.Sin(Time.unscaledTime / 1.5f) * 25f, 0);
            if (S.cam) { blinkT += Time.unscaledDeltaTime; CamModel.transform.GetChild(2).gameObject.SetActive(((int)(blinkT / .6f)) % 2 == 0); }
            DayLight(S.t / DayLength);
        }

        void DayLight(float f)
        {
            float k = f < .75f ? 0 : (f - .75f) / .25f;
            var sky = Color.Lerp(SkyDay, SkyNight, k);
            cam.backgroundColor = sky; RenderSettings.fogColor = sky;
            RenderSettings.ambientLight = Color.Lerp(Mat.Hex(0x9a9a90), Mat.Hex(0x2a3038), k);
            Sun.intensity = Mathf.Lerp(1.1f, .15f, k);
            Sun.color = Color.Lerp(Mat.Hex(0xfff4e0), Mat.Hex(0xffb070), Mathf.Clamp01((f - .6f) / .3f));
            Sun.transform.rotation = Quaternion.Euler(15 + Mathf.Sin(f * Mathf.PI) * 45f, -150 + f * 120f, 0);
            foreach (var l in Lamps) l.intensity = .3f + k * 2.2f;
        }

        // ------------------------------------------------------------ müşteri üretimi ve rota
        CustomerTypeDef PickType()
        {
            var types = GameData.Types; float h = Hour, sum = 0;
            var w = new float[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                w[i] = types[i].HourWeight(h, S.day);
                if (types[i].Thief) w[i] *= (S.cam ? .5f : 1f) * S.thiefBoost;
                sum += w[i];
            }
            float r = Random.value * sum;
            for (int i = 0; i < types.Length; i++) { r -= w[i]; if (r <= 0) return types[i]; }
            return types[0];
        }

        /// <summary>Koridor rotası: kapı/kasa bölgesi → orta koridor → hedef şerit → hedef.</summary>
        public static List<Vector3> Route(Vector3 from, float off, Vector3 target, Lane lane)
        {
            var pts = new List<Vector3>();
            var cur = from.z > -1f ? Lane.Mid : Lane.Back;
            if (from.z > 3f) pts.Add(new Vector3(off, 0, LaneZ(Lane.Mid)));
            if (cur != lane) { pts.Add(new Vector3(off, 0, LaneZ(cur))); pts.Add(new Vector3(off, 0, LaneZ(lane))); }
            pts.Add(new Vector3(target.x, 0, LaneZ(lane)));
            pts.Add(new Vector3(target.x, 0, target.z));
            return pts;
        }

        public bool StaffNear(Vector3 p, float r) { foreach (var s in Staff) if (Vector3.Distance(s.transform.position, p) < r) return true; return false; }
        public bool StaffBusyWith(int i, StaffWorker me) { foreach (var s in Staff) if (s != me && s.Task == i) return true; return false; }

        public void RepDelta(CustomerTypeDef t, float d)
        {
            float w = d < 0 ? (t.Rep > 0 ? t.Rep : 1f) : Mathf.Max(.5f, t.Rep);
            S.rep = Mathf.Clamp(S.rep + d * w, .5f, 5f);
        }

        // ------------------------------------------------------------ ekonomi
        public void Toast(string t) { ToastText = t; ToastUntil = Time.unscaledTime + 2.4f; }

        public void AddFeed(CustomerTypeDef t, string text)
        {
            Feed.Insert(0, new FeedEntry { Type = t, Text = text, Clock = Clock });
            if (Feed.Count > 4) Feed.RemoveAt(Feed.Count - 1);
        }

        public void Buy(int i, int n)
        {
            var p = S.P[i]; int c = p.cost * n; var name = GameData.Products[i].Name;
            if (S.money < c) { Toast($"{n} {name} için {Mat.TL(c)} gerekli"); return; }
            S.money -= c; S.log.goods += c; p.stock += n;
            Toast($"{n} {name} depoya geldi ({Mat.TL(-c)})");
        }

        public int Restock(int i, bool quiet)
        {
            var p = S.P[i]; var name = GameData.Products[i].Name; int need = S.cap - p.shelf;
            if (need <= 0) { if (!quiet) Toast($"{name} rafı zaten dolu"); return 0; }
            if (p.stock <= 0) { if (!quiet) Toast($"Depoda {name} kalmadı. Toptancıdan al."); return 0; }
            int n = Mathf.Min(need, p.stock); p.stock -= n; p.shelf += n;
            if (!quiet) Toast($"{name} rafına {n} ürün kondu");
            return n;
        }

        public void ChangePrice(int i, int d) { var p = S.P[i]; p.price = Mathf.Max(1, p.price + d); }

        public int CostTill => 500 * S.tills;
        public int CostShelf => 300 + (S.cap - 8) * 80;
        public int CostStaff => 350 + S.staff * 250;
        public int CostCam => 400;
        public int CostAd => 180 + S.day * 10;

        bool Pay(int c, string what) { if (S.money < c) { Toast($"{what} için {Mat.TL(c)} gerekli"); return false; } S.money -= c; return true; }

        public void BuyTill()
        {
            if (S.tills >= 3) { Toast("Dükkâna en fazla 3 kasa sığar"); return; }
            if (!Pay(CostTill, "Yeni kasa")) return;
            Tills.Add(StoreBuilder.BuildTill(this, S.tills)); S.tills++; S.rent += 60;
            Toast("Yeni kasa açıldı. Günlük gider 60 TL arttı.");
        }
        public void BuyShelf()
        {
            if (S.cap >= 24) { Toast("Raflar en büyük boyutta"); return; }
            if (!Pay(CostShelf, "Raf büyütmek")) return;
            S.cap += 4; Toast($"Raf kapasitesi {S.cap} ürüne çıktı");
        }
        public void BuyStaff()
        {
            if (S.staff >= 2) { Toast("En fazla 2 reyon görevlisi çalışabilir"); return; }
            if (!Pay(CostStaff, "Görevli")) return;
            S.staff++; S.rent += 80; Staff.Add(StaffWorker.Create());
            Toast("Reyon görevlisi işe başladı. Boşalan rafları doldurur, kapkaççıyı kollar.");
        }
        public void BuyCam()
        {
            if (S.cam) { Toast("Güvenlik kamerası zaten takılı"); return; }
            if (!Pay(CostCam, "Kamera")) return;
            S.cam = true; CamModel.SetActive(true); Toast("Güvenlik kamerası takıldı. Kapkaççılar daha sık yakalanır.");
        }
        public void BuyAd()
        {
            if (S.ad > 0) { Toast("Reklam zaten yayında"); return; }
            if (!Pay(CostAd, "Reklam")) return;
            S.ad = 40; Toast("Mahalleye el ilanı dağıtıldı. 40 saniye boyunca müşteri iki katı.");
        }

        // ------------------------------------------------------------ gün sonu
        void EndDay()
        {
            LastLog = S.log;
            LastNet = S.log.sales - S.log.goods - S.rent;
            S.money -= S.rent;
            foreach (var c in Customers.ToArray()) if (c != null) c.ForceLeave();
            Overlay = S.money < -300 ? Overlay.Broke : Overlay.DayEnd;
            Save();
        }

        public void NextDay()
        {
            S.day++; S.t = 0; S.log = new DayLog();
            foreach (var p in S.P) p.cost = Mathf.Max(2, Mathf.RoundToInt(p.cost * Random.Range(.97f, 1.07f)));
            foreach (var p in S.P) p.mult = 1;
            S.thiefBoost = 1;
            var e = GameData.Events[Random.Range(0, GameData.Events.Length)];
            e.Apply(S); S.news = e.Text; Toast(e.Text);
            Save();
            Overlay = Overlay.None; Paused = false;
        }

        // ------------------------------------------------------------ efekt
        public void FloatText(Vector3 pos, string text)
        {
            var go = new GameObject("Para");
            go.transform.position = pos + Vector3.up * 2.5f;
            var tm = Mat.Text(go.transform, text, Vector3.zero, .35f, Mat.Hex(0x2f8a4f), false);
            tm.fontStyle = FontStyle.Bold;
            go.AddComponent<FloatUp>();
        }
    }

    public class FloatUp : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * .8f;
            if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
            if (t > 1.4f) Destroy(gameObject);
        }
    }
}
