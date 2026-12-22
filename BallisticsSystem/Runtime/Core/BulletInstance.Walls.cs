using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sorrows.Ballistics
{
    /// <summary>
    /// **撞牆與打怪分開判定**（2026-12-23）。以前兩件事共用同一個 <see cref="Radius"/>：判定大的子彈（墜神爪夢境版 1.2、餓鬼牙符 1.6）
    /// 離牆還很遠就先撞牆消失，窄走廊裡一出手就沒了。現在：
    /// <list type="bullet">
    /// <item><b>撞牆</b>＝子彈<b>中心</b>走過的那條細線（停在牆前 <see cref="WallSkin"/>），跟雷射的「細線撞牆、粗圓打怪」同一套。</item>
    /// <item><b>打怪</b>＝照舊用 <see cref="Radius"/> 的圓；但中間隔著牆就不算（否則貼牆飛會打到隔壁房間的怪）。</item>
    /// <item><b>可破壞的地上物</b>（<see cref="SweepBreakables"/>，玩家的子彈）：圓從旁邊掃到＝照樣打、不擋子彈；
    ///   中心正面撞上＝打一下，打破了而且子彈有穿透力就繼續飛，沒打破（或沒有穿透力）就停。</item>
    /// <item><b>斜撞沿牆滑</b>（<see cref="SlideAngle"/> &gt; 0）：跟牆面夾角小於它就不消失，去掉往牆裡的分量、沿牆繼續飛。</item>
    /// </list>
    ///
    /// <para><b>不走這條、維持舊判定的</b>（<see cref="SlimWalls"/>＝false）：發射端沒給 <see cref="WallLayers"/> 的、會對牆反彈的
    /// （縮小了會整顆陷進牆裡再彈，PROBLEMS F35）、會穿牆的（<c>BlockedByEnvironment=0</c>，本來就不會被牆擋）。</para>
    ///
    /// <para>⚠ <b>為什麼撞牆不用「小一點的圓」</b>：專案全域 <c>queriesStartInColliders=false</c>，而整張地圖的牆是同一顆
    /// CompositeCollider2D——圓只要起點碰到牆，<b>整張地圖的牆都會被這次查詢忽略</b>，貼牆飛的子彈就直接穿出去（PROBLEMS B7／B16）。
    /// 所以這裡一律用細線、並在查詢期間暫時打開 <c>queriesStartInColliders</c>：中心已經在牆裡時會回「距離 0 的命中」，不會被漏掉。</para>
    /// </summary>
    public partial class BulletInstance
    {
        // ── 發射端給的（public 欄位：分裂子彈由 Instantiate 從母彈複製過去）──
        /// <summary>哪些層是「牆」（牆＋地上物）。0＝沒給 ⇒ 舊行為（撞牆與打怪共用 Radius）。</summary>
        [HideInInspector] public LayerMask WallLayers;
        /// <summary>跟牆面夾角小於這個（度）就沿牆滑、不消失。0＝不滑。壽命無限（LifeTime &lt; 0）的子彈一律不滑。</summary>
        [HideInInspector] public float SlideAngle = 0f;
        /// <summary>判定圓掃過可破壞的地上物時也打（玩家的子彈＝true；怪物的不打地上物）。</summary>
        [HideInInspector] public bool SweepBreakables = false;
        /// <summary>這顆會對牆反彈（<see cref="BallisticsEngine"/> 依配方算好）⇒ 維持舊判定。</summary>
        [HideInInspector] public bool WallBounces = false;

        /// <summary>子彈中心停在牆前多遠（世界單位），也是沿牆滑時離牆的距離。可調；太小圖會更陷進牆裡，太大窄縫會過不去。</summary>
        public static float WallSkin = 0.15f;
        /// <summary>滑到只剩出生速度的幾成就結束（一直往牆裡擠的保險）。</summary>
        const float SlideMinSpeedRatio = 0.25f;
        /// <summary>估「平滑牆面」取樣到多遠（世界單位）。牆是 0.25 的格子，斜牆其實是階梯，只看撞到的那一面會誤判成正面撞。</summary>
        const float SmoothRadius = 0.75f;

        /// <summary>主遊戲註冊：環境層的這個東西打不打得壞、是不是已經壞了。沒註冊＝全部當實心。</summary>
        public static Func<GameObject, BreakState> BreakStateOf;

        static readonly RaycastHit2D[] _rayBuf = new RaycastHit2D[16];
        static readonly RaycastHit2D[] _castBuf = new RaycastHit2D[64];

        private Vector2 _stepFrom;            // 上一步開始移動的位置（行為會改方向或直接擺位，所以要檢查「實際走過的路」）
        private bool _hasStepFrom;
        private float _spawnSpeed = -1f;
        // 圓已經碰到、但這一刻還不該打的：隔著牆的怪、正前方等中心撞上才算的地上物。
        // 一定要記下來——下一幀圓已經跟它重疊，CircleCast 就看不到它了（queriesStartInColliders=false）。
        private List<Collider2D> _pending;
        private List<RaycastHit2D> _breakHits;

        int WallMask => WallLayers.value & CollisionMask.value;

        /// <summary>這顆現在是不是走「撞牆與打怪分開判定」。</summary>
        public bool SlimWalls => WallMask != 0 && (WallMask & PierceableLayers.value) == 0 && !WallBounces;

        static BreakState StateOf(Collider2D c) => BreakStateOf != null ? BreakStateOf(c.gameObject) : BreakState.Solid;

        // ───────────────────────── 牆的查詢 ─────────────────────────

        /// <summary>
        /// 從 from 往 dir 走 dist，第一個擋路的東西（起點在裡面＝距離 0）。已經打壞、還沒消失的地上物不算。
        /// <paramref name="ignoreBreakables"/>＝可破壞的也不算（看「牆有沒有隔開」時用）。
        /// </summary>
        static bool FindWall(Vector2 from, Vector2 dir, float dist, int mask, bool ignoreBreakables, out RaycastHit2D wall)
        {
            wall = default;
            if (mask == 0 || dir.sqrMagnitude < 1e-12f) return false;
            bool prev = Physics2D.queriesStartInColliders;
            Physics2D.queriesStartInColliders = true;
            int n;
            try { n = Physics2D.RaycastNonAlloc(from, dir, _rayBuf, Mathf.Max(0.001f, dist), mask); }
            finally { Physics2D.queriesStartInColliders = prev; }
            bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = _rayBuf[i];
                if (h.collider == null || (found && h.distance >= wall.distance)) continue;
                var st = StateOf(h.collider);
                if (st == BreakState.Broken || (ignoreBreakables && st == BreakState.Breakable)) continue;
                wall = h; found = true;
            }
            return found;
        }

        /// <summary>這個點在不在牆（或地上物）裡面。</summary>
        public static bool IsInsideWall(Vector2 p, LayerMask walls)
        {
            if (walls.value == 0) return false;
            bool prev = Physics2D.queriesStartInColliders;
            Physics2D.queriesStartInColliders = true;
            try { return Physics2D.OverlapPoint(p, walls) != null; }
            finally { Physics2D.queriesStartInColliders = prev; }
        }

        /// <summary>
        /// 出手點落在牆裡（或已經越過牆）時，往 <paramref name="safe"/>（施放者站的地方，一定是空的）退回到牆前。
        /// ⚠ safe 要給「碰撞圓的中心」，不要給身體中心：體型大的血統貼著上方牆站時，身體中心本身就在牆裡。
        /// </summary>
        /// <param name="onlyIfInside">true＝只有出手點自己在牆裡才退（浮游武器的本體可以飄在桌子另一邊）。</param>
        public static Vector2 PullOutOfWall(Vector2 origin, Vector2 safe, LayerMask walls, bool onlyIfInside = false)
        {
            if (walls.value == 0) return origin;
            Vector2 d = origin - safe;
            float len = d.magnitude;
            if (len < 1e-4f || IsInsideWall(safe, walls)) return origin;
            if (onlyIfInside && !IsInsideWall(origin, walls)) return origin;
            d /= len;
            if (!FindWall(safe, d, len, walls, false, out var wall)) return origin;
            return safe + d * Mathf.Max(0f, wall.distance - WallSkin);
        }

        /// <summary>
        /// 從 eye 看不看得到這個目標（中間沒有牆）。目標框的任何一部分看得到就算——怪站在牆邊時身體框會伸進牆裡，
        /// 只看接觸點或中心會把貼牆的怪判成打不到。
        /// </summary>
        bool Visible(Vector2 eye, Collider2D target, Vector2 contact)
        {
            if (ClearLine(eye, contact)) return true;
            Bounds b = target.bounds;
            for (int ix = -1; ix <= 1; ix++)
                for (int iy = -1; iy <= 1; iy++)
                    if (ClearLine(eye, new Vector2(b.center.x + ix * b.extents.x * 0.9f, b.center.y + iy * b.extents.y * 0.9f))) return true;
            return false;
        }

        bool ClearLine(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-3f) return true;
            return !FindWall(a, d / len, len, WallMask, SweepBreakables, out _);
        }

        // ───────────────────────── 每一步 ─────────────────────────

        /// <summary>出生檢查（取代 CheckSpawnOverlap 的共用半徑版）。</summary>
        void CheckSpawnOverlapSlim()
        {
            Vector2 pos = transform.position;
            Vector2 dir = Velocity.sqrMagnitude > 1e-8f ? Velocity.normalized : Vector2.right;
            _stepFrom = pos; _hasStepFrom = true;

            // 1) 中心就在牆裡：該撞就撞（發射端已經用 PullOutOfWall 退過，還在裡面就是真的沒地方）
            if (FindWall(pos, dir, 0.001f, WallMask, false, out var inside) && inside.distance <= 0.001f)
            {
                if (!HitWall(inside, pos, dir, pos, out _)) return;
            }

            // 2) 貼身的目標（規則同舊版：背後的不算），隔著牆的先記著
            int targets = CollisionMask.value & ~WallMask;
            Collider2D col = null;
            foreach (var c in Physics2D.OverlapCircleAll(pos, Radius, targets))
            {
                if (c == null || IsBehindOverlap(c, pos, Velocity)) continue;
                if (!Visible(pos, c, c.ClosestPoint(pos))) { AddPending(c); continue; }
                col = c; break;
            }
            if (col != null && CanHit(col.gameObject.GetInstanceID()) && !HitOverlapping(col, pos)) return;

            // 3) 貼身的可破壞地上物
            if (!SweepBreakables) return;
            foreach (var c in Physics2D.OverlapCircleAll(pos, Radius, WallMask))
            {
                if (c == null || StateOf(c) != BreakState.Breakable || IsBehindOverlap(c, pos, Velocity)) continue;
                AddPending(c);
            }
            FlushPending(pos, dir);
        }

        /// <summary>這一步的碰撞。回傳 false＝子彈結束了。沿牆滑時會改 transform.position 與 Velocity。</summary>
        bool StepSlim(float dt)
        {
            Vector2 pos = transform.position;
            if (_spawnSpeed < 0f) _spawnSpeed = Velocity.magnitude;
            if (!_hasStepFrom) { _stepFrom = pos; _hasStepFrom = true; }

            // A) 上一步「實際走過的路」有沒有穿過牆：追蹤、散開、環繞、爪陣都會在碰撞檢查之後才改方向或直接擺位
            Vector2 moved = pos - _stepFrom;
            float movedLen = moved.magnitude;
            if (movedLen > 1e-4f)
            {
                Vector2 md = moved / movedLen;
                int guard = 0;
                while (guard++ < 8 && FindWall(_stepFrom, md, movedLen, WallMask, false, out var crossed))
                {
                    // 先把子彈放回牆前：命中特效、打中分裂都從它的位置算，不能讓它們生在牆裡
                    Vector2 endPos = _stepFrom + md * Mathf.Max(0f, crossed.distance - WallSkin);
                    transform.position = new Vector3(endPos.x, endPos.y, transform.position.z);
                    if (!HitWall(crossed, _stepFrom, md, endPos, out bool goOn)) return false;
                    if (!goOn) break;   // 滑開了（位置已經放回牆外）
                    transform.position = new Vector3(pos.x, pos.y, transform.position.z);
                }
                pos = transform.position;
            }

            // B) 先前記著的（隔牆的怪、正前方的地上物）現在能不能打了
            if (!FlushPending(pos, Velocity.normalized)) return false;

            // C) 這一步要走的路
            float dist = Velocity.magnitude * dt;
            bool retry = false;
            for (int guard = 0; dist > 0f && guard < 8; guard++)
            {
                Vector2 dir = Velocity.normalized;
                bool blocked = FindWall(pos, dir, dist + WallSkin, WallMask, false, out var wall);
                float reach = blocked ? Mathf.Min(dist, wall.distance) : dist;

                Vector2 before = Velocity;
                if (!SweepBreakable(pos, dir, reach)) return false;
                if (!SweepTarget(pos, dir, reach, retry)) return false;
                if (Velocity != before) break;      // 撞到怪彈開了：這一步剩下的路已經不是這個方向
                if (!blocked) break;

                if (!HitWall(wall, pos, dir, pos + dir * Mathf.Max(0f, wall.distance - WallSkin), out bool brokeThrough)) return false;
                if (!brokeThrough) { pos = transform.position; break; }
                retry = true;                        // 打破了、繼續飛：同一步再看後面還有什麼
            }

            _stepFrom = transform.position;
            return true;
        }

        /// <summary>
        /// 中心撞到環境層的東西。回傳 false＝子彈結束。
        /// <paramref name="goOn"/>＝true：那個東西被打破了，照原路繼續飛；false：沿牆滑開了（位置與速度已改好）。
        /// </summary>
        bool HitWall(RaycastHit2D wall, Vector2 from, Vector2 dir, Vector2 endPos, out bool goOn)
        {
            goOn = false;
            if (SweepBreakables && StateOf(wall.collider) == BreakState.Breakable)
            {
                int id = wall.collider.gameObject.GetInstanceID();
                if (CanHit(id))
                {
                    _passThrough = false;
                    OnBulletHitObject?.Invoke(this, wall.collider.gameObject, wall);
                    MarkHit(id);
                    _passThrough = false;
                }
                if (PierceCount != 0 && StateOf(wall.collider) == BreakState.Broken) { goOn = true; return true; }
                return ProcessHit(wall, endPos);   // 已經回報過，這裡只跑行為與結束
            }
            if (TrySlide(wall, from, dir)) return true;
            return ProcessHit(wall, endPos);
        }

        /// <summary>打怪：Radius 的圓掃過去，最近、不在背後、沒有隔著牆的那一個。</summary>
        bool SweepTarget(Vector2 pos, Vector2 dir, float dist, bool skipAlreadyHit)
        {
            int targets = CollisionMask.value & ~WallMask;
            if (targets == 0) return true;
            int n = Physics2D.CircleCastNonAlloc(pos, Radius, dir, _castBuf, dist, targets);
            RaycastHit2D best = default;
            for (int i = 0; i < n; i++)
            {
                var h = _castBuf[i];
                if (h.collider == null || (best.collider != null && h.distance >= best.distance)) continue;
                if (h.distance <= 0f && IsBehindOverlap(h.collider, pos, dir)) continue;
                if (skipAlreadyHit && !CanHit(h.collider.gameObject.GetInstanceID())) continue;
                if (!Visible(pos + dir * h.distance, h.collider, h.point)) { AddPending(h.collider); continue; }
                best = h;
            }
            return best.collider == null || ProcessHit(best, best.centroid);
        }

        /// <summary>圓從旁邊掃到可破壞的地上物：打一下、不擋子彈。正前方的留給中心撞上時處理。</summary>
        bool SweepBreakable(Vector2 pos, Vector2 dir, float dist)
        {
            if (!SweepBreakables) return true;
            int n = Physics2D.CircleCastNonAlloc(pos, Radius, dir, _castBuf, dist, WallMask);
            if (n == 0) return true;
            // 先抄出來再處理：命中回呼會生子武器，它的出生檢查會用到同一份共用緩衝區
            if (_breakHits == null) _breakHits = new List<RaycastHit2D>();
            _breakHits.Clear();
            for (int i = 0; i < n; i++)
                if (_castBuf[i].collider != null && StateOf(_castBuf[i].collider) == BreakState.Breakable) _breakHits.Add(_castBuf[i]);
            for (int i = 0; i < _breakHits.Count; i++)
            {
                var h = _breakHits[i];
                if (!CanHit(h.collider.gameObject.GetInstanceID())) continue;
                Vector2 at = pos + dir * h.distance;
                if (IsAhead(at, dir, h.collider) || !Visible(at, h.collider, h.point)) { AddPending(h.collider); continue; }
                BreakFromSide(h.collider, h);
            }
            return true;
        }

        void BreakFromSide(Collider2D c, RaycastHit2D hit)
        {
            _passThrough = false;
            OnBulletHitObject?.Invoke(this, c.gameObject, hit);
            MarkHit(c.gameObject.GetInstanceID());
            _passThrough = false;
        }

        /// <summary>照現在的方向飛，中心會不會正面撞上它。</summary>
        bool IsAhead(Vector2 pos, Vector2 dir, Collider2D c)
            => FindWall(pos, dir, Radius * 2f + WallSkin, WallMask, false, out var w) && w.collider.gameObject == c.gameObject;

        void AddPending(Collider2D c)
        {
            if (_pending == null) _pending = new List<Collider2D>();
            if (!_pending.Contains(c)) _pending.Add(c);
        }

        bool FlushPending(Vector2 pos, Vector2 dir)
        {
            if (_pending == null) return true;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var c = _pending[i];
                bool isWall = c != null && ((1 << c.gameObject.layer) & WallMask) != 0;
                if (c == null || !c.enabled || ((1 << c.gameObject.layer) & CollisionMask.value) == 0
                    || !CanHit(c.gameObject.GetInstanceID()) || (isWall && StateOf(c) != BreakState.Breakable))
                { _pending.RemoveAt(i); continue; }

                Vector2 near = c.ClosestPoint(pos);
                if ((near - pos).sqrMagnitude > (Radius + 0.02f) * (Radius + 0.02f)) { _pending.RemoveAt(i); continue; }   // 離開了，之後掃到會再記
                if (isWall && IsAhead(pos, dir, c)) continue;
                if (!Visible(pos, c, near)) continue;

                _pending.RemoveAt(i);
                if (isWall) BreakFromSide(c, new RaycastHit2D());
                else if (!HitOverlapping(c, pos)) return false;
            }
            return true;
        }

        /// <summary>打一個「已經跟圓重疊」的目標。規則同舊的出生檢查：沒有法線可用，不跑反彈，不能穿透就在原地結束。</summary>
        bool HitOverlapping(Collider2D col, Vector2 pos)
        {
            _passThrough = false;
            OnBulletHitObject?.Invoke(this, col.gameObject, new RaycastHit2D());
            MarkHit(col.gameObject.GetInstanceID());
            if (_passThrough) { _passThrough = false; return true; }
            if (((1 << col.gameObject.layer) & PierceableLayers) != 0 && PierceCount != 0)
            {
                if (PierceCount > 0) PierceCount--;
                return true;
            }
            End(pos, BulletEndReason.Hit);
            return false;
        }

        // ───────────────────────── 沿牆滑 ─────────────────────────

        bool TrySlide(RaycastHit2D wall, Vector2 from, Vector2 dir)
        {
            if (SlideAngle <= 0f || LifeTime < 0f || wall.distance <= 1e-4f) return false;   // 中心已經在牆裡：沒有牆面可以滑

            // 平行彈正在往旁邊散開：先不要再往旁邊擠，照前進方向飛（走廊窄＝那一道靠牆飛，不是消失）
            Vector2 vel = Velocity;
            foreach (var b in _behaviors) if (b is ILateralMotion lat) lat.CancelLateral(ref vel);
            float speed = vel.magnitude;
            if (speed < 1e-4f) return false;
            Vector2 d = vel / speed;

            Vector2 contact = from + dir * wall.distance;
            Vector2 n = wall.normal;
            if (!AlongWall(d, n, out Vector2 along))
            {
                n = SmoothNormal(contact);
                if (n == Vector2.zero || !AlongWall(d, n, out along)) return false;
            }

            float keep = speed * Mathf.Clamp01(Vector2.Dot(d, along));
            if (_spawnSpeed > 0f && keep < _spawnSpeed * SlideMinSpeedRatio) return false;

            // 放回牆外 WallSkin 的地方；縫太窄（對面也是牆）就擺在中間，連 0.05 都沒有就算了
            Vector2 foot = contact + wall.normal * 0.01f;
            float room = WallSkin;
            if (FindWall(foot, n, WallSkin * 2f, WallMask, false, out var other)) room = Mathf.Min(room, other.distance * 0.5f);
            if (room < 0.03f) return false;

            Vector2 newPos = foot + n * room;
            transform.position = new Vector3(newPos.x, newPos.y, transform.position.z);
            _stepFrom = newPos;
            Velocity = along * keep;
            return true;
        }

        /// <summary>方向 d 相對法線 n 的牆面夾角在 SlideAngle 內 ⇒ 給出沿牆方向；本來就沒有往牆裡飛＝照原方向。</summary>
        bool AlongWall(Vector2 d, Vector2 n, out Vector2 along)
        {
            along = d;
            float into = -Vector2.Dot(d, n);
            if (into <= 0f) return true;
            if (Mathf.Asin(Mathf.Min(1f, into)) * Mathf.Rad2Deg > SlideAngle) return false;
            along = (d + n * into).normalized;
            return true;
        }

        /// <summary>
        /// 撞擊點附近「大致的」牆面法線：周圍哪一邊是牆、就往反方向。斜牆在碰撞上是 0.25 一階的階梯，
        /// 單看撞到的那一階會是水平或垂直面（看起來像正面撞）。估不出來回 zero。
        /// </summary>
        Vector2 SmoothNormal(Vector2 at)
        {
            Vector2 sum = Vector2.zero;
            const int Rings = 3, Spokes = 16;
            for (int r = 1; r <= Rings; r++)
                for (int k = 0; k < Spokes; k++)
                {
                    float a = (k + (r & 1) * 0.5f) * (Mathf.PI * 2f / Spokes);
                    Vector2 o = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (SmoothRadius * r / Rings);
                    if (IsInsideWall(at + o, WallMask)) sum -= o;
                }
            return sum.sqrMagnitude < 0.01f ? Vector2.zero : sum.normalized;
        }
    }
}
