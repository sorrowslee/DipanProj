using UnityEngine;

namespace Sorrows.Ballistics
{
    /// <summary>
    /// 拋物線行為：接管子彈移動，地面位置從 startPos 線性插值到 targetPos，
    /// 視覺上加上「假高度」Y 偏移，模擬丟炸彈的弧線。抵達目標即觸發 OnGroundLanded 事件並結束。
    /// 飛行期間 CollisionMask = 0，不參與任何 layer 命中。
    ///
    /// 飛行時間採「固定秒數」模式（與距離無關）：建構子的 flightDuration = N 秒，
    /// 不論起點到目標多遠，都用這個時間抵達——遠的飛快、近的飛慢，便於同一發配方多顆炸彈同時抵達。
    /// 透過 Initialize() 由主遊戲端提供發射起點與目標點。
    ///
    /// <para><b>落地彈跳（2026-12-10，慾望地獄）</b>：<c>groundBounces</c> &gt; 0 時，第一次觸地**不炸**，
    /// 順著飛進來的方向往前彈 N 下（第一下 <c>bounceDistance</c> 世界單位、之後每下減半，高度＝距離 × <see cref="BounceHeightPerDistance"/>），
    /// 最後一下落地才觸發 OnGroundLanded。<b>targetPos 是「最後停下來爆炸的點」</b>——第一次觸地點由這裡往回推，
    /// 所以呼叫端給的落點（滑鼠點／畫面內隨機點）就是爆炸點，不會因為彈跳跑掉。彈跳期間同樣不參與碰撞。</para>
    /// </summary>
    public class ParabolicBehavior : IBulletBehavior
    {
        /// <summary>彈跳高度＝那一下的距離 × 這個倍率。</summary>
        public const float BounceHeightPerDistance = 0.45f;
        /// <summary>彈跳總距離最多佔整段（起點→落點）距離的比例；近距離丟的時候不會往回彈過起點。</summary>
        const float MaxBounceShare = 0.6f;
        const int MaxSegments = 9;   // 主弧 1 段＋最多 8 下彈跳

        private readonly float _arcHeight;
        private readonly float _flightDuration;
        private readonly int _bounces;
        private readonly float _bounceDistance;

        // 每一段弧：起點、終點、弧頂高度、秒數。第 0 段＝主弧，之後是彈跳
        private readonly Vector2[] _segFrom = new Vector2[MaxSegments];
        private readonly Vector2[] _segTo = new Vector2[MaxSegments];
        private readonly float[] _segHeight = new float[MaxSegments];
        private readonly float[] _segTime = new float[MaxSegments];
        private int _segCount;
        private int _seg;

        private Vector2 _arcEnd;
        private float _elapsed;
        private bool _isInitialized;
        private bool _hasFinished;

        public ParabolicBehavior(float arcHeight, float flightDuration) : this(arcHeight, flightDuration, 0, 1f) { }

        /// <param name="groundBounces">落地後再彈幾下才觸發落地（0＝照舊一落地就觸發）。</param>
        /// <param name="bounceDistance">第一下彈多遠（世界單位），之後每下減半。</param>
        public ParabolicBehavior(float arcHeight, float flightDuration, int groundBounces, float bounceDistance)
        {
            _arcHeight = arcHeight;
            _flightDuration = Mathf.Max(0.0001f, flightDuration);
            _bounces = Mathf.Clamp(groundBounces, 0, MaxSegments - 1);
            _bounceDistance = Mathf.Max(0f, bounceDistance);
        }

        /// <summary>由主遊戲端在 Spawn 後呼叫，提供發射起點與目標點（有彈跳時＝最後停下來的點）。</summary>
        public void Initialize(Vector2 startPos, Vector2 targetPos) => Initialize(startPos, targetPos, 1f);

        /// <param name="flightTimeScale">主弧秒數倍率（1＝照配方 FlightTime）。一次丟很多顆時給一點亂數，落地才不會整齊得像同一顆。</param>
        public void Initialize(Vector2 startPos, Vector2 targetPos, float flightTimeScale)
        {
            _arcEnd = targetPos;
            _elapsed = 0f;
            _seg = 0;
            _isInitialized = true;
            _hasFinished = false;

            Vector2 travel = targetPos - startPos;
            float dist = travel.magnitude;
            Vector2 dir = dist > 0.0001f ? travel / dist : Vector2.right;

            // 彈跳每一下的距離：d, d/2, d/4…；總長超過整段的 MaxBounceShare 就整組等比縮小
            float total = 0f;
            for (int i = 0, n = _bounces; i < n; i++) total += _bounceDistance * Mathf.Pow(0.5f, i);
            float shrink = (total > 0f && total > dist * MaxBounceShare) ? dist * MaxBounceShare / total : 1f;
            total *= shrink;

            Vector2 touch = targetPos - dir * total;   // 第一次觸地點
            _segCount = 0;
            AddSegment(startPos, touch, _arcHeight, _flightDuration * Mathf.Max(0.05f, flightTimeScale));
            Vector2 p = touch;
            for (int i = 0; i < _bounces; i++)
            {
                float len = _bounceDistance * Mathf.Pow(0.5f, i) * shrink;
                if (len < 0.01f) break;
                float h = len * BounceHeightPerDistance;
                Vector2 q = (i == _bounces - 1) ? targetPos : p + dir * len;
                AddSegment(p, q, h, Mathf.Max(0.1f, 0.45f * Mathf.Sqrt(h)));   // 秒數 ∝ √高度（像真的落體）
                p = q;
            }
        }

        void AddSegment(Vector2 from, Vector2 to, float height, float time)
        {
            if (_segCount >= MaxSegments) return;
            _segFrom[_segCount] = from;
            _segTo[_segCount] = to;
            _segHeight[_segCount] = height;
            _segTime[_segCount] = Mathf.Max(0.0001f, time);
            _segCount++;
        }

        public void OnSpawn(BulletInstance instance)
        {
            // 拋物線飛行不參與 layer 命中：mask = 0 → CircleCast 不會找到任何 collider
            instance.CollisionMask = 0;
            // 不依賴 LifeTime 自動超時，由本行為控制銷毀（落地時設 0）
            instance.LifeTime = -1f;
            // 清掉 BallisticsEngine 預設給的方向速度，由 OnProcessMovement 完全接管
            instance.Velocity = Vector2.zero;
        }

        public void OnProcessMovement(BulletInstance instance, ref Vector2 velocity, ref Vector2 position, float deltaTime)
        {
            if (!_isInitialized || _hasFinished || _segCount == 0)
            {
                velocity = Vector2.zero;
                return;
            }

            _elapsed += deltaTime;
            // 一幀可能跨過一段的終點：把多出來的時間帶進下一段
            while (_elapsed >= _segTime[_seg] && _seg < _segCount - 1)
            {
                _elapsed -= _segTime[_seg];
                _seg++;
            }
            float progress = Mathf.Clamp01(_elapsed / _segTime[_seg]);

            Vector2 groundPos = Vector2.Lerp(_segFrom[_seg], _segTo[_seg], progress);
            float height = 4f * _segHeight[_seg] * progress * (1f - progress);

            Vector3 desiredPos = new Vector3(groundPos.x, groundPos.y + height, 0f);
            Vector3 currentPos = instance.transform.position;

            // 利用 BulletInstance 既有的 transform.position += Velocity * dt 流程驅動位置（與 OrbitalBehavior 同套）
            Vector3 deltaPos = desiredPos - currentPos;
            velocity = new Vector2(deltaPos.x, deltaPos.y) / Mathf.Max(0.0001f, deltaTime);

            if (progress >= 1f && _seg == _segCount - 1)
            {
                instance.RaiseGroundLanded(_arcEnd);
                _hasFinished = true;
                instance.LifeTime = 0f;
            }
        }

        public bool OnHit(BulletInstance instance, RaycastHit2D hit, ref Vector2 velocity)
        {
            // 飛行期間 CollisionMask = 0，理論上不會走到這裡；保險起見回傳 false
            return false;
        }
    }
}
