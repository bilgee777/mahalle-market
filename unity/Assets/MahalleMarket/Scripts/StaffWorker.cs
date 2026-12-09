using System.Collections.Generic;
using UnityEngine;

namespace MahalleMarket
{
    /// <summary>Reyon görevlisi: yarıdan fazla boşalan rafı depodan kasayla doldurur, boşta reyonlarda dolaşır.</summary>
    public class StaffWorker : MonoBehaviour
    {
        enum S { Idle, Load, Carry }
        S state = S.Idle;
        readonly Queue<Vector3> path = new Queue<Vector3>();
        Transform[] legs; GameObject crate;
        public int Task = -1;
        float wait, walkT; const float Speed = 2.8f;
        static MarketGame G => MarketGame.I;

        public static StaffWorker Create()
        {
            var go = Person.Build(Mat.Hex(0xe0a526), "staff", out var legs);
            go.transform.position = MarketGame.Warehouse;
            var w = go.AddComponent<StaffWorker>();
            w.legs = legs;
            w.crate = Mat.Box(go.transform, .5f, .35f, .4f, 0, 1.0f, .3f, 0x9a7a52);
            w.crate.SetActive(false);
            return w;
        }

        bool MoveTo(Vector3 v, float dt)
        {
            var d = v - transform.position; d.y = 0;
            if (d.magnitude < .08f) { Person.AnimateLegs(legs, false, 0); return true; }
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(v.x, 0, v.z), Speed * dt);
            transform.rotation = Quaternion.LookRotation(d.normalized);
            walkT += dt; Person.AnimateLegs(legs, true, walkT);
            return false;
        }

        void Go(Vector3 target, Lane lane) { path.Clear(); foreach (var p in MarketGame.Route(transform.position, 0, target, lane)) path.Enqueue(p); }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return;
            if (path.Count > 0) { if (MoveTo(path.Peek(), dt)) path.Dequeue(); if (path.Count > 0) return; }
            switch (state)
            {
                case S.Idle:
                {
                    int best = -1; float bv = 1;
                    for (int i = 0; i < G.S.P.Count; i++)
                    {
                        var p = G.S.P[i]; float f = (float)p.shelf / G.S.cap;
                        if (p.stock > 0 && f < .5f && f < bv && !G.StaffBusyWith(i, this)) { bv = f; best = i; }
                    }
                    if (best >= 0) { Task = best; state = S.Load; Go(MarketGame.Warehouse, Lane.Back); }
                    else if ((wait += dt) > 3f)
                    {
                        wait = 0; var sh = G.Shelves[Random.Range(0, G.Shelves.Length)];
                        Go(sh.Stand + new Vector3(1.4f, 0, 0), sh.Lane);
                    }
                    break;
                }
                case S.Load:
                    if ((wait += dt) > .8f)
                    {
                        wait = 0; crate.SetActive(true); state = S.Carry;
                        var sh = G.Shelves[Task]; Go(sh.Stand + new Vector3(1.3f, 0, 0), sh.Lane);
                    }
                    break;
                case S.Carry:
                    if ((wait += dt) > 1.2f)
                    {
                        wait = 0; G.Restock(Task, true); crate.SetActive(false); Task = -1; state = S.Idle;
                    }
                    break;
            }
        }
    }
}
