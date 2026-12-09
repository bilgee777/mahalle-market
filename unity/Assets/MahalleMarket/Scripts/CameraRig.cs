using UnityEngine;

namespace MahalleMarket
{
    /// <summary>Sürükle: döndür · Tekerlek: yakınlaş · Rafa tıkla: doldur · Müşteri/raf üstüne gel: bilgi.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        public Vector3 Target = new Vector3(0, 0, -.5f);
        float yaw = .35f, pitch = .8f, dist = 25f, tYaw, tPitch, tDist;
        Vector2 last; bool dragging; float moved;
        Camera cam;

        void Awake() { cam = GetComponent<Camera>(); tYaw = yaw; tPitch = pitch; tDist = dist; }

        void LateUpdate()
        {
            var g = MarketGame.I; if (g == null) return;
            var hud = MarketHUD.I;
            Vector2 mp = In.MousePos;
            bool overUI = hud != null && hud.IsOverUI(mp);

            if (In.LeftDown && !overUI) { dragging = true; last = mp; moved = 0; }
            if (dragging && In.LeftHeld)
            {
                var d = mp - last; moved += Mathf.Abs(d.x) + Mathf.Abs(d.y);
                tYaw -= d.x * .006f; tPitch = Mathf.Clamp(tPitch - d.y * .005f, .2f, 1.45f); last = mp;
            }
            if (dragging && In.LeftUp) { dragging = false; if (moved < 6) Click(mp); }
            if (!overUI) tDist = Mathf.Clamp(tDist - In.Scroll * 2f, 10f, 42f);

            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            yaw += (tYaw - yaw) * k; pitch += (tPitch - pitch) * k; dist += (tDist - dist) * k;
            transform.position = Target + new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch)) * dist;
            transform.LookAt(Target);

            g.Tooltip = null;
            if (!overUI && !dragging && Physics.Raycast(cam.ScreenPointToRay(mp), out var hit, 200f))
            {
                var c = hit.collider.GetComponentInParent<Customer>();
                if (c != null) g.Tooltip = c.Describe();
                else
                {
                    var sh = hit.collider.GetComponentInParent<Shelf>();
                    if (sh != null)
                    {
                        var p = g.S.P[sh.Index];
                        g.Tooltip = $"{GameData.Products[sh.Index].Name} · raf {p.shelf}/{g.S.cap} · depo {p.stock} · tıkla: doldur";
                    }
                }
            }
        }

        void Click(Vector2 mp)
        {
            if (!Physics.Raycast(cam.ScreenPointToRay(mp), out var hit, 200f)) return;
            if (hit.collider.GetComponentInParent<Customer>() != null) return;
            var sh = hit.collider.GetComponentInParent<Shelf>();
            if (sh != null) MarketGame.I.Restock(sh.Index, false);
        }
    }
}
