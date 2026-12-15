using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>
    /// 靈獸的游法（2026-11-19，DipanVfx；說明見 readme/DIPAN_VFX.md §4e）。純計算、不畫東西：
    /// <list type="bullet">
    /// <item>頭：等速往前游；前進方向用幾個不同頻率的正弦疊出「平滑亂轉」；靠近畫面邊緣就往中間轉（不碰牆、不出畫面）。</item>
    /// <item>追蹤：有目標時以 <see cref="TurnRate"/>（度/秒）轉向目標，亂轉減弱成三成。</item>
    /// <item>身體：頭走過的軌跡往回取 BodyLength 那麼長（像貪食蛇），再加一道往尾巴傳的左右擺動。
    ///   剛放出來時軌跡還不夠長 ⇒ 身體從出生點「長出來」。</item>
    /// </list>
    /// 遊戲端（傷害判定）與畫面端（<see cref="SpiritBeast"/>）讀同一份 <see cref="BuildBody"/> 的結果。
    /// </summary>
    public sealed class SpiritBeastMotion
    {
        public Vector2 Head { get; private set; }
        /// <summary>前進方向（弧度）。</summary>
        public float Heading { get; private set; }
        public float Speed = 4f;
        /// <summary>追蹤轉向速度（度/秒）；有目標才用。</summary>
        public float TurnRate = 180f;
        public float Wander = 1f;
        public float EdgeMargin = 2.2f;
        /// <summary>
        /// 地圖通行判斷（2026-12-14 夜鴉風暴）：給一個世界座標、回傳能不能進。<c>null</c>＝不限制（電龍等飛行靈獸照舊穿牆亂游）。
        /// 有設時：前方被擋就提早往空的方向轉開；真的要撞進去就沿牆滑、滑不動就原地轉。遊戲端 SpiritStrike 只對龍捲風設（MapNavGrid.IsFlyableWorld：只有牆擋）。
        /// </summary>
        public Func<Vector2, bool> Passable;
        /// <summary>判斷通行時中心點外圍再檢查的半徑（免得身體貼地部分插進牆）；0＝只查中心點。</summary>
        public float Clearance;
        /// <summary>
        /// 有追蹤目標時不做「靠近畫面邊緣往中間轉」（2026-12-14 夜鴉風暴：怪站在畫面最上緣時，邊緣推回的力量跟追蹤互相抵消、永遠追不到）。
        /// 目標本來就只挑畫面內的怪（SpiritStrike.FindTarget），所以不會追出畫面。false＝舊行為（電龍等）。
        /// </summary>
        public bool TargetIgnoresEdge;

        const float TrailStep = 0.05f;
        readonly List<Vector2> _trail = new List<Vector2>(256);   // 舊 → 新
        float _t, _seed, _trailKeep = 12f;
        int _avoidSign;         // 繞牆時固定往哪邊轉（+1 逆時針／-1 順時針），避免左右抖
        float _avoidHold;
        readonly List<Vector2> _normals = new List<Vector2>(128);

        public void Reset(Vector2 pos, float heading, float bodyLength, float seed)
        {
            Head = pos;
            Heading = heading;
            _seed = seed;
            _t = 0f;
            _trail.Clear();
            _trail.Add(pos);
            _trailKeep = bodyLength + 2f;
        }

        /// <summary>往前游一步。<paramref name="bounds"/>＝畫面範圍（世界座標；寬或高 ≤0 ⇒ 不限制）；<paramref name="target"/>＝追蹤目標（null＝亂游）。</summary>
        public void Step(float dt, Rect bounds, Vector2? target)
        {
            if (dt <= 0f) return;
            _t += dt;
            float s = _seed;
            float wander = Wander * (1.3f * Mathf.Sin(0.9f * _t + s) + 0.8f * Mathf.Sin(2.3f * _t + s * 2f) + 0.5f * Mathf.Sin(4.1f * _t + s * 3f));
            float turn;   // 弧度/秒
            if (target.HasValue)
            {
                Vector2 to = target.Value - Head;
                float want = Mathf.Atan2(to.y, to.x);
                float diff = Mathf.DeltaAngle(Heading * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                float maxTurn = TurnRate * Mathf.Deg2Rad;
                turn = Mathf.Clamp(diff * 6f, -maxTurn, maxTurn) + wander * 0.3f;
            }
            else turn = wander;

            // 畫面邊緣：越出內框越用力轉回中間（TargetIgnoresEdge 且有目標時不做）
            if (bounds.width > 0f && bounds.height > 0f && !(TargetIgnoresEdge && target.HasValue))
            {
                float m = Mathf.Min(EdgeMargin, Mathf.Min(bounds.width, bounds.height) * 0.3f);
                float outX = Mathf.Max(0f, bounds.xMin + m - Head.x) + Mathf.Max(0f, Head.x - (bounds.xMax - m));
                float outY = Mathf.Max(0f, bounds.yMin + m - Head.y) + Mathf.Max(0f, Head.y - (bounds.yMax - m));
                float outside = outX + outY;
                if (outside > 0f)
                {
                    Vector2 c = bounds.center - Head;
                    float want = Mathf.Atan2(c.y, c.x);
                    float diff = Mathf.DeltaAngle(Heading * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    turn += diff * Mathf.Clamp(outside / Mathf.Max(0.1f, m), 0f, 1f) * 4f;
                }
            }

            if (Passable != null) turn = AvoidWalls(turn, dt);

            Heading += turn * dt;
            Vector2 next = Head + new Vector2(Mathf.Cos(Heading), Mathf.Sin(Heading)) * Speed * dt;
            if (Passable != null) next = ResolveBlocked(next);
            Head = next;

            if ((Head - _trail[_trail.Count - 1]).sqrMagnitude >= TrailStep * TrailStep) _trail.Add(Head);
            // 只留夠用的長度
            float acc = 0f;
            for (int i = _trail.Count - 1; i > 0; i--)
            {
                acc += (_trail[i] - _trail[i - 1]).magnitude;
                if (acc > _trailKeep) { _trail.RemoveRange(0, i - 1); break; }
            }
        }

        bool Free(Vector2 p)
        {
            if (!Passable(p)) return false;
            if (Clearance <= 0f) return true;
            float r = Clearance;
            return Passable(p + new Vector2(r, 0f)) && Passable(p - new Vector2(r, 0f))
                && Passable(p + new Vector2(0f, r)) && Passable(p - new Vector2(0f, r));
        }

        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        /// <summary>前方一小段被擋 ⇒ 找最近的空方向（優先上次繞的那邊）用力轉過去。</summary>
        float AvoidWalls(float turn, float dt)
        {
            if (_avoidHold > 0f) { _avoidHold -= dt; if (_avoidHold <= 0f) _avoidSign = 0; }
            float look = Mathf.Max(0.5f, Speed * 0.35f) + Clearance;
            float ahead = Heading + turn * dt;
            if (Free(Head + Dir(ahead) * look)) return turn;

            int first = _avoidSign != 0 ? _avoidSign : (turn >= 0f ? 1 : -1);
            const float StepRad = 15f * Mathf.Deg2Rad;
            for (int k = 1; k <= 12; k++)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    int sgn = pass == 0 ? first : -first;
                    float a = Heading + sgn * k * StepRad;
                    if (!Free(Head + Dir(a) * look)) continue;
                    _avoidSign = sgn;
                    _avoidHold = 0.6f;
                    float diff = sgn * k * StepRad;
                    float maxTurn = Mathf.Max(TurnRate, 360f) * Mathf.Deg2Rad;
                    return Mathf.Clamp(diff * 8f, -maxTurn, maxTurn);
                }
            }
            return turn;   // 四面都擋（很窄的角落）：交給 ResolveBlocked 原地轉
        }

        /// <summary>下一步會進到不能進的地方 ⇒ 沿牆滑（只動 x 或只動 y）；都不行就停在原地、轉 90° 換方向。</summary>
        Vector2 ResolveBlocked(Vector2 next)
        {
            bool hereFree = Free(Head);
            if (hereFree ? Free(next) : (Passable(next) || !Passable(Head))) return next;   // 出生在牆邊（淨空不足）時只擋中心點、讓它走得出來
            Vector2 nx = new Vector2(next.x, Head.y), ny = new Vector2(Head.x, next.y);
            bool okX = hereFree ? Free(nx) : Passable(nx);
            bool okY = hereFree ? Free(ny) : Passable(ny);
            if (okX && (!okY || Mathf.Abs(next.x - Head.x) >= Mathf.Abs(next.y - Head.y))) return nx;
            if (okY) return ny;
            if (_avoidSign == 0) _avoidSign = UnityEngine.Random.value < 0.5f ? 1 : -1;
            _avoidHold = 0.6f;
            Heading += _avoidSign * Mathf.PI * 0.5f;
            return Head;
        }

        /// <summary>
        /// 取身體中心線（頭 → 尾），每 <paramref name="step"/> 一點，最多 <paramref name="length"/> 長；加上擺動。
        /// <paramref name="cum"/>＝每點到頭的距離。
        /// </summary>
        public void BuildBody(List<Vector2> pts, List<float> cum, float length, float step,
                              float waveAmp, float waveLength, float waveSpeed, float time)
        {
            pts.Clear(); cum.Clear();
            pts.Add(Head); cum.Add(0f);
            Vector2 prev = Head;
            float acc = 0f, next = step;
            // 從最新往回走（最新那點可能還沒進 _trail，先從 Head 接上）
            for (int i = _trail.Count - 1; i >= 0 && acc < length; i--)
            {
                Vector2 p = _trail[i];
                float seg = (p - prev).magnitude;
                while (seg > 1e-5f && acc + seg >= next && next <= length)
                {
                    float k = (next - acc) / seg;
                    pts.Add(Vector2.Lerp(prev, p, k));
                    cum.Add(next);
                    next += step;
                }
                acc += seg;
                prev = p;
            }
            if (pts.Count < 2) return;

            // 擺動：沿法線、往尾巴傳；頸部不擺、中段最大
            if (waveAmp <= 0f) return;
            _normals.Clear();
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[Mathf.Max(0, i - 1)], b = pts[Mathf.Min(pts.Count - 1, i + 1)];
                Vector2 t = (a - b); float tl = t.magnitude;
                _normals.Add(tl < 1e-5f ? Vector2.zero : new Vector2(-t.y, t.x) / tl);
            }
            for (int i = 1; i < pts.Count; i++)
            {
                float c = cum[i];
                float env = Mathf.Clamp01(c / 1.2f) * (1f - 0.3f * c / Mathf.Max(0.01f, length));
                pts[i] += _normals[i] * (waveAmp * Mathf.Sin(c * Mathf.PI * 2f / waveLength - time * waveSpeed) * env);
            }
        }
    }
}
