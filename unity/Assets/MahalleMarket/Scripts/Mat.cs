using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MahalleMarket
{
    /// <summary>Malzeme, primitif ve yazı yardımcıları. Built-in ve URP projelerinde çalışır.</summary>
    public static class Mat
    {
        static Shader _lit;
        static Font _font;
        static readonly Dictionary<Color, Material> Cache = new Dictionary<Color, Material>();

        public static Shader LitShader
        {
            get
            {
                if (_lit != null) return _lit;
                if (GraphicsSettings.currentRenderPipeline != null)
                    _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Standard");
                return _lit;
            }
        }

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (_font == null) try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
                return _font;
            }
        }

        public static Color Hex(uint hex) =>
            new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);

        public static Material Get(Color c)
        {
            if (Cache.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(LitShader) { color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            Cache[c] = m;
            return m;
        }

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color c, bool keepCollider = false)
        {
            var g = GameObject.CreatePrimitive(type);
            if (!keepCollider) Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Get(c);
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return g;
        }

        public static GameObject Box(Transform parent, Vector3 size, Vector3 localPos, Color c) =>
            Prim(PrimitiveType.Cube, parent, localPos, size, c);

        public static GameObject Box(Transform parent, float w, float h, float d, float x, float y, float z, uint hex) =>
            Prim(PrimitiveType.Cube, parent, new Vector3(x, y, z), new Vector3(w, h, d), Hex(hex));

        /// <summary>Yerel -Z yönüne bakan (kameraya dönük için Y'de 180° çevrilmiş) 3D yazı. height: satır yüksekliği (birim).</summary>
        public static TextMesh Text(Transform parent, string text, Vector3 localPos, float height, Color color, bool faceForward = true)
        {
            var go = new GameObject("Yazi");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (faceForward) go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = height * 10f / tm.fontSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            if (Font != null) go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return tm;
        }

        public static string TL(int n) => (n < 0 ? "−" : "") + Mathf.Abs(n).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.') + " TL";
        public static string TL(float n) => TL(Mathf.RoundToInt(n));
    }
}
