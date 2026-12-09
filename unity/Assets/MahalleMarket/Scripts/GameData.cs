using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahalleMarket
{
    public enum Lane { Back, Mid }
    public enum ItemShape { Loaf, Carton, Ball, Box, Egg, Wedge, Water, Bar, Bottle }

    public class ProductDef
    {
        public string Name; public Color Color; public int Cost, Fair; public ItemShape Shape; public float X; public Lane Row; public bool DarkLabel;
        public ProductDef(string name, uint hex, int cost, int fair, ItemShape shape, float x, Lane row, bool dark = false)
        { Name = name; Color = Mat.Hex(hex); Cost = cost; Fair = fair; Shape = shape; X = x; Row = row; DarkLabel = dark; }
    }

    public class CustomerTypeDef
    {
        public string Key, Name, Desc;
        public Color Body;
        public Vector2 Speed, Patience;
        public float Sens, Rep;
        public Vector2Int Qty, Count;
        public bool Child, Trolley, Thief;
        public Dictionary<int, float> Wants;
        public Func<float, int, float> HourWeight; // (saat, gün) -> ağırlık
    }

    public struct NewsEvent
    {
        public string Text; public Action<SaveData> Apply;
        public NewsEvent(string t, Action<SaveData> a) { Text = t; Apply = a; }
    }

    public static class GameData
    {
        // 0 Ekmek, 1 Süt, 2 Meyve, 3 Çay, 4 Deterjan, 5 Yumurta, 6 Peynir, 7 Su, 8 Çikolata
        public static readonly ProductDef[] Products =
        {
            new ProductDef("Ekmek",    0xd9a35b,  6, 10, ItemShape.Loaf,   -8f,   Lane.Back),
            new ProductDef("Süt",      0xeef3f7, 18, 28, ItemShape.Carton, -4f,   Lane.Back, true),
            new ProductDef("Meyve",    0xd94a3a, 12, 20, ItemShape.Ball,    0f,   Lane.Back),
            new ProductDef("Çay",      0x2f8a4f, 30, 48, ItemShape.Box,     4f,   Lane.Back),
            new ProductDef("Deterjan", 0x3a7bd9, 45, 70, ItemShape.Bottle,  8f,   Lane.Back),
            new ProductDef("Yumurta",  0xf1e3c8, 30, 46, ItemShape.Egg,    -7.6f, Lane.Mid, true),
            new ProductDef("Peynir",   0xf2d16b, 60, 92, ItemShape.Wedge,  -4f,   Lane.Mid, true),
            new ProductDef("Su",       0x8fd3f0,  4,  8, ItemShape.Water,   4f,   Lane.Mid),
            new ProductDef("Çikolata", 0x6b3a22, 10, 18, ItemShape.Bar,     7.6f, Lane.Mid),
        };

        public static readonly CustomerTypeDef[] Types =
        {
            new CustomerTypeDef{ Key="ogr", Name="Öğrenci", Body=Mat.Hex(0x7a5cc4), Speed=new Vector2(2.8f,3.4f), Patience=new Vector2(14,22), Sens=1.8f, Qty=new Vector2Int(1,1), Count=new Vector2Int(1,2), Rep=1,
                Wants=new Dictionary<int,float>{{8,3},{7,3},{0,1},{2,1}}, HourWeight=(h,d)=> h>=15&&h<19?3f:h<9?1.2f:.5f,
                Desc="Bütçesi dar, fiyata çok duyarlı, sırada beklemez. 15:00–19:00 arası akın eder. Çikolata ve su ister." },
            new CustomerTypeDef{ Key="emk", Name="Emekli", Body=Mat.Hex(0x8a6a4a), Speed=new Vector2(1.3f,1.7f), Patience=new Vector2(50,70), Sens=1.4f, Qty=new Vector2Int(1,1), Count=new Vector2Int(2,3), Rep=2,
                Wants=new Dictionary<int,float>{{0,3},{1,3},{5,2},{6,1},{3,1},{2,1}}, HourWeight=(h,d)=> h<12?3f:h<17?1.2f:.4f,
                Desc="Sabahçıdır, yavaş yürür, sabırlıdır. Dedikodusu güçlüdür: itibara etkisi iki kattır." },
            new CustomerTypeDef{ Key="aile", Name="Anne ve çocuk", Body=Mat.Hex(0xd9707a), Speed=new Vector2(1.8f,2.3f), Patience=new Vector2(30,45), Sens=1f, Qty=new Vector2Int(1,2), Count=new Vector2Int(3,5), Rep=1.2f, Child=true, Trolley=true,
                Wants=new Dictionary<int,float>{{0,2},{1,2},{5,2},{2,2},{6,1},{4,1},{8,1},{7,1}}, HourWeight=(h,d)=> h>=10&&h<20?2f:.8f,
                Desc="Haftalık alışveriş yapar, market arabası iter. Sepeti en kalabalık olan budur." },
            new CustomerTypeDef{ Key="by", Name="Beyaz yaka", Body=Mat.Hex(0x2b3240), Speed=new Vector2(3f,3.6f), Patience=new Vector2(10,16), Sens=.4f, Qty=new Vector2Int(1,1), Count=new Vector2Int(1,3), Rep=1,
                Wants=new Dictionary<int,float>{{7,2},{3,2},{8,2},{6,1},{2,1}}, HourWeight=(h,d)=> h<10||(h>=17&&h<21)?3f:.6f,
                Desc="İşe giderken ve dönerken uğrar. Fiyata bakmaz ama kuyrukta hiç beklemez." },
            new CustomerTypeDef{ Key="usta", Name="Usta", Body=Mat.Hex(0xe07a26), Speed=new Vector2(2.2f,2.6f), Patience=new Vector2(22,30), Sens=.9f, Qty=new Vector2Int(2,3), Count=new Vector2Int(1,3), Rep=1,
                Wants=new Dictionary<int,float>{{0,3},{7,3},{3,2},{6,1}}, HourWeight=(h,d)=> (h>=12&&h<14)||(h>=17&&h<19)?2.5f:.8f,
                Desc="Şantiyeden öğle arası ve akşamüstü gelir. Ekmek, su ve çayı ikişer üçer alır." },
            new CustomerTypeDef{ Key="sef", Name="Lokanta aşçısı", Body=Mat.Hex(0xf5f5f5), Speed=new Vector2(2f,2.4f), Patience=new Vector2(25,35), Sens=.7f, Qty=new Vector2Int(3,5), Count=new Vector2Int(2,3), Rep=1.5f, Trolley=true,
                Wants=new Dictionary<int,float>{{6,3},{5,3},{1,2},{2,2}}, HourWeight=(h,d)=> d<2?0f:h<11?1.4f:.3f,
                Desc="2. günden itibaren sabahları gelir. Peynir, yumurta ve sütü toptan alır." },
            new CustomerTypeDef{ Key="kap", Name="Kapkaççı", Body=Mat.Hex(0x333338), Speed=new Vector2(3.2f,3.8f), Patience=new Vector2(5,5), Sens=0, Qty=new Vector2Int(1,2), Count=new Vector2Int(1,2), Rep=0, Thief=true,
                Wants=new Dictionary<int,float>{{8,2},{6,2},{3,1},{4,1}}, HourWeight=(h,d)=> d<2?0f:(h>=19?.5f:.25f),
                Desc="2. günden itibaren görülür. Pahalı ürünü cebine atıp kaçar. Görevli ve kamera yakalama şansını artırır." },
        };

        public static readonly Dictionary<string, string[]> Lines = new Dictionary<string, string[]>
        {
            {"pahali", new[]{"{n} {p} TL mi? Pahalı!","{n} karşıda daha ucuz.","Bu fiyata {n} alınmaz.","{n} yine zamlanmış."}},
            {"bos", new[]{"{n} kalmamış mı?","Yine {n} bitmiş!","{n} rafı bomboş.","Bakkal {n} getirmemiş."}},
            {"ucuz", new[]{"{n} çok uygun!","Bu fiyata kaçmaz.","{n} burada ucuz, iyi."}},
            {"aldi", new[]{"{n} tamam, alıyorum.","Taze görünüyor.","Şu {n} da olsun."}},
            {"sira", new[]{"Sıra hiç ilerlemiyor.","Bir kasa daha açın!","Ne kadar kalabalık..."}},
            {"gitti", new[]{"Bekleyemem, gidiyorum!","Başka yerden alırım.","Bu sıra bitmez!"}},
            {"odedi", new[]{"Kolay gelsin!","Hayırlı işler.","Teşekkürler, iyi akşamlar.","Bereketli olsun."}},
            {"gec", new[]{"Epey bekledim ama...","Bir kasa daha lazım."}},
            {"yakalandi", new[]{"Bırak beni!","Ben bir şey yapmadım!","Tamam tamam, bırakıyorum!"}},
        };

        public static readonly Dictionary<string, Dictionary<string, string[]>> TypeLines = new Dictionary<string, Dictionary<string, string[]>>
        {
            {"ogr", new Dictionary<string,string[]>{{"pahali",new[]{"Harçlığım yetmez ki!","{n} {p} TL? Öğrenciyiz abi!"}},{"ucuz",new[]{"Öğrenci dostu fiyat!"}}}},
            {"emk", new Dictionary<string,string[]>{{"pahali",new[]{"Bizim zamanımızda {n} bir liraydı.","Emekli maaşıyla {n} alınmaz."}},{"odedi",new[]{"Allah bereket versin evladım."}},{"sira",new[]{"Ayakta duramıyorum evladım."}}}},
            {"by", new Dictionary<string,string[]>{{"sira",new[]{"Toplantıya geç kalıyorum!","Temassız ödeme yok mu?"}},{"gitti",new[]{"Vaktim yok, gidiyorum."}}}},
            {"usta", new Dictionary<string,string[]>{{"aldi",new[]{"Usta, ekmek sıcak mı?","Şantiyeye yeter bu."}},{"odedi",new[]{"Eyvallah usta."}}}},
            {"sef", new Dictionary<string,string[]>{{"aldi",new[]{"Lokantaya {n} lazım, hepsini alıyorum."}},{"bos",new[]{"{n} yoksa yemek çıkmaz!"}}}},
            {"aile", new Dictionary<string,string[]>{{"aldi",new[]{"Çocuklar için {n} alalım."}},{"sira",new[]{"Çocuk sıkıldı artık..."}}}},
        };

        public static string Line(string key, CustomerTypeDef t, string n = "", int p = 0)
        {
            string[] arr = Lines[key];
            if (TypeLines.TryGetValue(t.Key, out var d) && d.TryGetValue(key, out var own) && UnityEngine.Random.value < .6f) arr = own;
            return arr[UnityEngine.Random.Range(0, arr.Length)].Replace("{n}", n).Replace("{p}", p.ToString());
        }

        public static readonly NewsEvent[] Events =
        {
            new NewsEvent("Fırınlar zam yaptı. Ekmek alış fiyatı arttı.", s=>{ s.P[0].cost+=2; s.P[0].fair+=3; }),
            new NewsEvent("Süt üreticileri indirim yaptı.", s=>{ s.P[1].cost=Mathf.Max(10,s.P[1].cost-4); }),
            new NewsEvent("Pazar kurulmadı. Bugün meyveye talep yüksek.", s=>{ s.P[2].mult=2.2f; }),
            new NewsEvent("Soğuk hava geldi. Herkes çay istiyor.", s=>{ s.P[3].mult=2.5f; }),
            new NewsEvent("Bayram temizliği başladı. Deterjan çok satar.", s=>{ s.P[4].mult=2.5f; }),
            new NewsEvent("Sıcak dalgası. Su rafı hızla boşalacak.", s=>{ s.P[7].mult=3f; }),
            new NewsEvent("Okulda karne günü. Öğrenciler çikolata peşinde.", s=>{ s.P[8].mult=2.5f; }),
            new NewsEvent("Kahvaltı salonu açıldı. Peynir ve yumurta aranıyor.", s=>{ s.P[5].mult=2f; s.P[6].mult=2f; }),
            new NewsEvent("Maaş günü. Müşteriler daha az pazarlık ediyor.", s=>{ foreach(var p in s.P) p.fair=Mathf.RoundToInt(p.fair*1.08f); }),
            new NewsEvent("Karşıya zincir market açıldı. Fiyatlara dikkat.", s=>{ foreach(var p in s.P) p.fair=Mathf.RoundToInt(p.fair*.93f); }),
            new NewsEvent("Mahallede kapkaç haberleri var. Gözünü dört aç.", s=>{ s.thiefBoost=3f; }),
            new NewsEvent("Sakin bir gün. Mahalle her zamanki gibi.", s=>{ }),
        };
    }

    // ---------- Kayıt yapısı (JsonUtility ile PlayerPrefs'e yazılır)
    [Serializable] public class ProductState { public int cost, price, fair, stock, shelf; public float mult = 1; }
    [Serializable] public class TypeStat { public string key; public int came, served, sales, lost; }

    [Serializable]
    public class DayLog
    {
        public int sales, goods, lost, served, angry, stolen, caught;
        public List<TypeStat> types = new List<TypeStat>();
        public TypeStat Get(string key)
        {
            foreach (var t in types) if (t.key == key) return t;
            var n = new TypeStat { key = key }; types.Add(n); return n;
        }
    }

    [Serializable]
    public class SaveData
    {
        public int money = 800, day = 1, cap = 8, tills = 1, staff = 0, rent = 170;
        public bool cam;
        public float rep = 3, t, ad, thiefBoost = 1;
        public string news = "";
        public List<ProductState> P = new List<ProductState>();
        public DayLog log = new DayLog();

        public static SaveData Fresh()
        {
            var s = new SaveData();
            foreach (var b in GameData.Products)
                s.P.Add(new ProductState { cost = b.Cost, price = b.Fair, fair = b.Fair, stock = b.Cost < 20 ? 20 : 8, shelf = 8, mult = 1 });
            return s;
        }
    }
}
