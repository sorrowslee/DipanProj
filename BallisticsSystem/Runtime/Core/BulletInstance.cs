using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sorrows.Ballistics
{
    /// <summary>子彈為什麼結束（<see cref="BulletInstance.OnBulletEnded"/>）。</summary>
    public enum BulletEndReason { Hit, Expired }

    /// <summary>環境層的東西打不打得壞（主遊戲經 <see cref="BulletInstance.BreakStateOf"/> 回答；彈道套件不認識地上物元件）。</summary>
    public enum BreakState { Solid, Breakable, Broken }

    /// <summary>飛行中帶著「側向散開速度」的行為（平行彈）：撞牆時先把側向速度拿掉、改沿前進方向飛，而不是讓那一道消失。</summary>
    public interface ILateralMotion
    {
        /// <summary>把還沒收回的側向速度從 velocity 拿掉。沒有側向速度＝回 false、不動 velocity。</summary>
        bool CancelLateral(ref Vector2 velocity);
    }

    // partial：撞牆判定（中心細線、沿牆滑、隔牆不算）在 BulletInstance.Walls.cs
    public partial class BulletInstance : MonoBehaviour
    {
    [HideInInspector] public Vector2 Velocity;
    [HideInInspector] public float LifeTime = 3f;
    [HideInInspector] public float Radius = 0.1f;
    /// <summary>判定半徑倍率（2026-12-18）：Radius＝配方 Radius × 這個；發射端給（沿路冒地刺的武器＝武器 BulletScale／須彌珠），分裂子彈經 Instantiate 繼承。</summary>
    [HideInInspector] public float RadiusScale = 1f;
    [HideInInspector] public LayerMask CollisionMask;
    [HideInInspector] public LayerMask PierceableLayers;
    [HideInInspector] public LayerMask NonBounceLayers;
    /// <summary>追蹤（<see cref="HomingBehavior"/>）只找這些層的目標（2026-11-09 加）。發射端沒給＝沿用 PierceableLayers（舊行為）。
    /// ⚠ 為什麼要分開：配方勾了穿牆（BlockedByEnvironment=0）時 PierceableLayers 會含牆，追蹤就會去追牆——萬魂鬼手的鬼頭往上飄走繞一圈才回來打怪就是這個。</summary>
    [HideInInspector] public LayerMask HomingLayers;
    [HideInInspector] public int PierceCount = 0;
    /// <summary>
    /// 同一個目標隔多久可以再被這顆子彈打一次（秒，2026-12-16 太歲彈）。0＝舊行為：一輩子只打一次。
    /// 反彈＋追蹤的子彈會一直回頭撞同一隻，不給間隔就只有第一下有傷害；間隔太短又會一瞬間連撞好幾下。
    /// 冷卻中撞到照樣反彈，只是沒有傷害。
    /// </summary>
    [HideInInspector] public float RehitInterval = 0f;
    [HideInInspector] public float SpriteAngleOffset = 0f;
    // 往左飛（Velocity.x < 0）時把圖上下翻轉：有「上下之分」的子彈圖（骷髏鬼頭…）跟著飛行角度轉 180° 會變倒立。
    // 只在 SpriteAngleOffset != 0（有跟著飛行方向轉）時才有意義。分裂子彈由 Instantiate 複製母彈而繼承。
    [HideInInspector] public bool FlipYWhenMovingLeft = false;
    [HideInInspector] public Sprite[] AnimationSprites;
    [HideInInspector] public float AnimFPS;
    // 軌跡點間距（世界單位）：> 0 時每飛這麼遠就觸發一次 OnTrailPoint。0 = 不產生軌跡。
    [HideInInspector] public float TrailStep = 0f;

        public Action<BulletInstance, GameObject, RaycastHit2D> OnBulletHitObject;
        // 拋物線最終落地通知（不走 layer 命中流程）；非拋物線彈不會觸發
        public Action<BulletInstance, Vector2> OnGroundLanded;
        // 沿飛行路徑每隔 TrailStep 距離回報一次「經過此點」。彈道系統不知道種的是什麼（尖刺/火痕…），由主遊戲決定。
        public Action<BulletInstance, Vector2> OnTrailPoint;
        /// <summary>反彈的那一刻（<see cref="BounceBehavior"/> 呼叫；帶撞到的東西與法線）。外觀用（撞擊壓扁、命中定格），2026-12-16。</summary>
        public Action<BulletInstance, RaycastHit2D> OnBounced;
        /// <summary>
        /// 子彈結束的那一刻（2026-12-16 太歲彈：結束時爆炸）。<see cref="BulletEndReason.Hit"/>＝撞到東西停下來（位置＝撞上時的圓心）；
        /// <see cref="BulletEndReason.Expired"/>＝時間到。被外部直接 Destroy（換地圖、環繞彈整組到期…）不會通知。
        /// </summary>
        public Action<BulletInstance, Vector2, BulletEndReason> OnBulletEnded;
        public void RaiseBounced(RaycastHit2D hit) => OnBounced?.Invoke(this, hit);

        /// <summary>FlipYWhenMovingLeft 用：水平速度往左就上下翻轉圖（x ≈ 0 時維持上一次的狀態，避免垂直飛行時抖動）。</summary>
        public void ApplyFacingFlip(float velocityX)
        {
            if (Mathf.Abs(velocityX) < 0.0001f) return;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _sr.flipY = velocityX < 0f;
        }

        /// <summary>
        /// 重疊中的碰撞體是否在子彈「背後或側邊」（子彈沒有往它裡面鑽）。
        /// 子彈中心本身就在碰撞體裡（ClosestPoint＝自己）時回 false ⇒ 照舊算命中（生在牆裡本來就該撞）。
        /// </summary>
        static bool IsBehindOverlap(Collider2D col, Vector2 pos, Vector2 moveDir)
        {
            if (moveDir.sqrMagnitude < 1e-8f) return false;
            Vector2 toSurface = col.ClosestPoint(pos) - pos;
            if (toSurface.sqrMagnitude < 1e-8f) return false;
            return Vector2.Dot(toSurface, moveDir) <= 0f;
        }

        public void RaiseGroundLanded(Vector2 landPos)
        {
            OnGroundLanded?.Invoke(this, landPos);
        }

        private List<IBulletBehavior> _behaviors = new List<IBulletBehavior>();
        private HashSet<int> _hitObjects = new HashSet<int>();
        private Dictionary<int, float> _hitTime;   // 只有 RehitInterval > 0 才用：每個目標上次被打的時間
        private bool _isDestroyed = false;
        private SpriteRenderer _sr;
        private float _animTimer;
        private int _animFrame;
        private float _trailAccum;
        private Vector2 _trailLastPos;

        /// <summary>發射端額外掛的行為工廠（例：平行彈的 LaneBehavior）。每顆子彈呼叫一次拿新實例；OnSpawn 分裂出的子彈會繼承同一個工廠。NonSerialized：Instantiate 複製母彈時不能帶過去。</summary>
        [System.NonSerialized] public System.Func<IBulletBehavior> SpawnExtraBehavior;
        /// <summary>正在跑 OnSpawn（分裂子彈判斷「母彈還在出生點」用）。</summary>
        [System.NonSerialized] public bool IsSpawning;

        public void AddBehavior(IBulletBehavior behavior) => _behaviors.Add(behavior);
        public List<IBulletBehavior> GetBehaviors() => _behaviors;
        /// <summary>這個目標現在「打過、還不能再打」（追蹤據此跳過剛撞過的怪）。<see cref="RehitInterval"/> &gt; 0 時過了間隔就回 false。</summary>
        public bool HasHit(int instanceId) => !CanHit(instanceId);

        bool CanHit(int id)
        {
            if (!_hitObjects.Contains(id)) return true;
            return RehitInterval > 0f && _hitTime != null && _hitTime.TryGetValue(id, out float t) && Time.time - t >= RehitInterval;
        }

        void MarkHit(int id)
        {
            _hitObjects.Add(id);
            if (RehitInterval > 0f)
            {
                if (_hitTime == null) _hitTime = new Dictionary<int, float>();
                _hitTime[id] = Time.time;
            }
        }

        // 結束：先通知（結束爆炸），再銷毀。
        void End(Vector2 pos, BulletEndReason reason)
        {
            _isDestroyed = true;
            OnBulletEnded?.Invoke(this, pos, reason);
            Destroy(gameObject);
        }

        /// <summary>
        /// 清空「已命中過」名單：之後同一個目標可以再被這顆子彈打一次。
        /// 一般子彈一輩子對同一個目標只打一次；迴旋（<see cref="BoomerangBehavior"/>）每次轉向都呼叫它，
        /// 所以去程打過的怪回程還打得到。
        /// </summary>
        public void ClearHitHistory() { _hitObjects.Clear(); _hitTime?.Clear(); }

        /// <summary>
        /// 場上所有還在飛的子彈（2026-10-27 加）。給「會預判子彈而閃避」的怪用（聖子艾爾文，見主專案 HolyPrinceElvinBrain）：
        /// 子彈靠射線判定、身上沒有 Collider，沒有登記表就只能每幀 FindObjectsOfType。**唯讀**，不要在迭代時增刪。
        /// </summary>
        public static readonly List<BulletInstance> Active = new List<BulletInstance>();

        // 命中回呼裡要求「這一下不算」（見 PassThroughCurrentHit）。只在 OnBulletHitObject 呼叫期間有意義。
        [System.NonSerialized] private bool _passThrough;

        /// <summary>
        /// **在命中回呼（OnBulletHitObject）裡呼叫**：這一下不算命中——子彈不銷毀、不扣穿透數、不跑反彈等行為，照原路繼續飛
        /// （那個目標仍記進「已命中」名單，不會再被這顆打第二次）。2026-10-27 加：目標在被打中的那一瞬間閃開了
        /// （聖子艾爾文的 dodge 被受擊攔截觸發），子彈應該穿過去，而不是撞上一個已經不在那裡的身體。
        /// </summary>
        public void PassThroughCurrentHit() => _passThrough = true;

        private void OnEnable() { Active.Add(this); }
        private void OnDisable() { Active.Remove(this); }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _trailLastPos = transform.position;
        }

        // 生成時檢查起點周圍是否已有目標（處理 CircleCast 起點在 Collider 內部偵測不到的問題）
        public void CheckSpawnOverlap()
        {
            if (SlimWalls) { CheckSpawnOverlapSlim(); return; }   // 撞牆與打怪分開判定（BulletInstance.Walls.cs）

            // 取「第一個不在背後」的重疊物：判定半徑大的子彈（餓鬼牙符 1.6）貼牆往外射時，
            // 圓圈會蓋到背後那面牆，不排除就會一出生就撞牆自爆（見 PROBLEMS F31）。
            Vector2 pos = transform.position;
            Collider2D col = null;
            foreach (var c in Physics2D.OverlapCircleAll(pos, Radius, CollisionMask))
            {
                if (c == null || IsBehindOverlap(c, pos, Velocity)) continue;
                col = c; break;
            }
            if (col == null) return;

            int id = col.gameObject.GetInstanceID();
            if (!CanHit(id)) return;

            _passThrough = false;
            OnBulletHitObject?.Invoke(this, col.gameObject, new RaycastHit2D());
            MarkHit(id);
            if (_passThrough) { _passThrough = false; return; }   // 目標閃開了：這一下不算，繼續飛（見 PassThroughCurrentHit）

            // 穿透邏輯：PierceCount > 0 可穿透並遞減；PierceCount < 0 為無限穿透（不遞減）
            int hitLayer = col.gameObject.layer;
            if (((1 << hitLayer) & PierceableLayers) != 0 && (PierceCount > 0 || PierceCount < 0))
            {
                if (PierceCount > 0)
                    PierceCount--;
                return;
            }

            // 近距離重疊不適合做反彈（無法線方向），直接銷毀
            End(pos, BulletEndReason.Hit);
        }

        /// <summary>撞到一個東西：回報、扣穿透、跑行為（反彈、打中分裂…）。回傳 false＝子彈在 <paramref name="endPos"/> 結束了。</summary>
        private bool ProcessHit(RaycastHit2D hit, Vector2 endPos)
        {
            int id = hit.collider.gameObject.GetInstanceID();

            // 🟢 如果還沒撞過這個東西，才觸發回報
            bool passed = false;
            if (CanHit(id))
            {
                _passThrough = false;
                OnBulletHitObject?.Invoke(this, hit.collider.gameObject, hit);
                MarkHit(id);
                passed = _passThrough;   // 目標閃開了：這一下不算，照原路繼續飛（見 PassThroughCurrentHit）
                _passThrough = false;
            }

            bool shouldDestroy = !passed;

            // 穿透邏輯：PierceCount > 0 可穿透並遞減；PierceCount < 0 為無限穿透（不遞減）
            int hitLayer = hit.collider.gameObject.layer;
            if (!passed && ((1 << hitLayer) & PierceableLayers) != 0 && (PierceCount > 0 || PierceCount < 0))
            {
                if (PierceCount > 0)
                    PierceCount--;
                shouldDestroy = false; // 穿透時不銷毀
            }

            // 遍歷行為 (反彈等)；穿過去的那一下不算命中，不跑
            if (!passed) foreach (var behavior in _behaviors)
            {
                if (behavior.OnHit(this, hit, ref Velocity))
                {
                    shouldDestroy = false;
                }
            }

            if (!shouldDestroy) return true;
            End(endPos, BulletEndReason.Hit);
            return false;
        }

        private void Update()
        {
            if (_isDestroyed) return;

            Vector2 currentPos = transform.position;
            float frameDist = Velocity.magnitude * Time.deltaTime;
            
            if (SlimWalls)
            {
                // 撞牆與打怪分開判定（BulletInstance.Walls.cs）；false＝這一步結束了
                if (!StepSlim(Time.deltaTime)) return;
                currentPos = transform.position;   // 沿牆滑會把子彈放回牆面外側
            }
            else if (frameDist > 0)
            {
                Vector2 dir = Velocity.normalized;
                // 🟢 使用 CircleCast 代替 Raycast，增加判定面積
                RaycastHit2D hit = Physics2D.CircleCast(currentPos, Radius, dir, frameDist, CollisionMask);
                // 起點就重疊（distance 0）而且那個東西在背後 ⇒ 子彈正在離開它，不算命中；改找這一步路上第一個真正擋路的。
                if (hit.collider != null && hit.distance <= 0f && IsBehindOverlap(hit.collider, currentPos, dir))
                {
                    hit = default;
                    foreach (var h in Physics2D.CircleCastAll(currentPos, Radius, dir, frameDist, CollisionMask))
                    {
                        if (h.collider == null) continue;
                        if (h.distance <= 0f && IsBehindOverlap(h.collider, currentPos, dir)) continue;
                        hit = h; break;
                    }
                }

                if (hit.collider != null && !ProcessHit(hit, hit.centroid)) return;   // 撞上那一刻的圓心（不是牆面上的接觸點）
            }

            foreach (var behavior in _behaviors)
            {
                behavior.OnProcessMovement(this, ref Velocity, ref currentPos, Time.deltaTime);
            }

            if (SpriteAngleOffset != 0f)
            {
                float angle = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, angle + SpriteAngleOffset);
                if (FlipYWhenMovingLeft) ApplyFacingFlip(Velocity.x);
            }

            // 安全網：任何來源算出非有限（NaN/Inf）的速度都會讓 transform.position 變 NaN 並每幀狂洗 console。
            // 直接銷毀這顆壞彈，避免污染與洗版（例如上游落點被算成 NaN 時）。
            Vector2 step = Velocity * Time.deltaTime;
            if (float.IsNaN(step.x) || float.IsNaN(step.y) || float.IsInfinity(step.x) || float.IsInfinity(step.y))
            {
                _isDestroyed = true;
                Destroy(gameObject);
                return;
            }
            transform.position += (Vector3)step;

            if (AnimationSprites != null && AnimationSprites.Length > 1 && AnimFPS > 0 && _sr != null)
            {
                _animTimer += Time.deltaTime;
                float frameDuration = 1f / AnimFPS;
                if (_animTimer >= frameDuration)
                {
                    _animTimer -= frameDuration;
                    _animFrame = (_animFrame + 1) % AnimationSprites.Length;
                    _sr.sprite = AnimationSprites[_animFrame];
                }
            }

            // 軌跡點：每飛 TrailStep 距離回報一次「經過此點」（主遊戲沿路種特效）。
            // 用實際位移累計，故反彈/追蹤/分裂後的彎折路徑都能正確跟著種。
            if (TrailStep > 0f && OnTrailPoint != null)
            {
                Vector2 nowPos = transform.position;
                _trailAccum += Vector2.Distance(nowPos, _trailLastPos);
                _trailLastPos = nowPos;
                while (_trailAccum >= TrailStep)
                {
                    _trailAccum -= TrailStep;
                    OnTrailPoint.Invoke(this, transform.position);
                }
            }

            // LifeTime < 0（例如 -1）表示不因時間銷毀；否則正常倒數
            if (LifeTime >= 0f)
            {
                LifeTime -= Time.deltaTime;
                if (LifeTime <= 0f) End(transform.position, BulletEndReason.Expired);
            }
        }
    }
}