using UnityEngine;
using Sorrows.Ballistics;

/// <summary>
/// 武器表 <c>BulletStyle = FleshBall</c>：貼地滾動的肉球（2026-12-16 太歲彈；只有 Normal 模式讀這欄）。
///
/// 只管「看起來」——傷害、反彈、追蹤、越撞越快、結束爆炸全部是彈道套件與配方欄位
/// （<c>BounceTarget=All</c>、<c>BounceAccel</c>、<c>RehitInterval</c>、<c>AreaRadius</c>／<c>BlastDamageMul</c>），
/// 這支拿掉子彈照樣一模一樣地打。
///
/// <para><b>做了五件事</b>（作者 2026-12-16：重點是滾動的速度感、威力感跟最後的爆裂）：</para>
/// <list type="number">
/// <item><b>滾動</b>：轉速＝實際速度 ÷ 球的半徑（真的在地上滾，不是原地自轉）；往右滾順時針、往左逆時針，接近垂直移動時平滑過渡（不會瞬間翻轉）。
///   越撞越快時轉速自動跟上。</item>
/// <item><b>殘影</b>：用專案既有的 <see cref="Afterimage"/>（踐踏怪下墜那套），速度越快吐得越密。</item>
/// <item><b>撞擊壓扁</b>：反彈那一刻沿撞擊法線壓扁、垂直方向撐開，0.16 秒彈回（帶一點回彈過頭）。
///   撞到怪再加極短的命中定格（<see cref="HitStop"/>，全域限頻，幾顆球同時亂撞也不會卡成慢動作）。</item>
/// <item><b>影子＋排序</b>：自己畫一個貼地柔邊橢圓；球與影子依「球底 Y」做 <see cref="MapDepthSort"/> 排序，
///   滾到怪後面會被怪擋住（一般子彈固定 22000、永遠在最上面，滾在地上的東西那樣很假）。</item>
/// <item><b>結束</b>：結束爆炸那一刻來一下較長的命中定格（爆炸本身是武器表 <c>BlastEffectID</c>，由 PlayerController 放）。</item>
/// </list>
///
/// <para><b>物件結構</b>：子彈本體（不轉、不縮，碰撞與位置照舊）→ <c>Squash</c>（轉到撞擊法線方向、只在本地 X 縮放）
/// → <c>Ball</c>（轉回來＋滾動角度，真正畫圖的 SpriteRenderer）。壓扁要沿「世界方向」、滾動要轉圖，
/// 兩件事放同一個 transform 會互相干擾（非等比縮放跟著滾動一起轉）。本體原本的 SpriteRenderer 關掉、圖搬到 Ball。</para>
///
/// <para><b>出發點</b>：PlayerController 對這個樣式改從腳邊（腳底往上一個碰撞半徑）發射，不從胸口——在地上滾的球從半空出生很怪。</para>
/// </summary>
[DisallowMultipleComponent]
public class FleshBallVisual : MonoBehaviour
{
    public const string StyleName = "FleshBall";

    public static bool IsKnownStyle(string style)
        => !string.IsNullOrEmpty(style) && string.Equals(style.Trim(), StyleName, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>武器表 BulletStyle 有填 FleshBall 才掛；其他（含空白）什麼都不做。</summary>
    public static void Attach(WeaponData weapon, BulletInstance bullet)
    {
        if (weapon == null || bullet == null || !IsKnownStyle(weapon.BulletStyle)) return;
        if (bullet.GetComponent<FleshBallVisual>() != null) return;
        bullet.gameObject.AddComponent<FleshBallVisual>().Init(bullet);
    }

    // ── 手感參數（都是起手值，實機再調）──
    const float SquashAlong = 0.68f;        // 撞擊瞬間：沿法線剩多少
    const float SquashAcross = 1.22f;       // 撞擊瞬間：垂直法線撐到多少
    const float SquashTime = 0.16f;         // 彈回原狀的時間（秒）
    const float AfterimageMinGap = 0.025f;  // 殘影最密幾秒一個（越撞越快時）
    const float AfterimageMaxGap = 0.06f;   // 殘影最疏幾秒一個（出生速度）
    const float AfterimageLife = 0.18f;
    const float AfterimageAlpha = 0.38f;
    const float HitStopOnEnemy = 0.035f;    // 撞到怪的命中定格（秒，真實時間）
    const float HitStopOnBlast = 0.07f;     // 結束爆炸的命中定格
    const float HitStopMinGap = 0.15f;      // 全域限頻：多顆球同時撞，最多每這麼久定格一次
    const float ShadowWidth = 2.1f;         // 影子寬＝球半徑 × 這個
    const float ShadowHeightRatio = 0.38f;  // 影子高／寬
    static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.35f);
    static readonly Color AfterimageTint = new Color(1f, 0.55f, 0.5f, 1f);   // 偏紅一點，讀起來是血肉的殘影

    static float _lastHitStopTime = -10f;
    static Sprite _shadowSprite;

    BulletInstance _bullet;
    Transform _squash, _ball;
    SpriteRenderer _ballSr, _shadowSr;
    GameObject _shadowGo;
    float _radius;        // 球的可見半徑（世界單位）：滾動轉速與影子大小用
    float _baseSpeed;
    float _rollDeg;
    float _squashT = 1f;  // 0＝剛撞、1＝回到原狀
    float _squashAngle;   // 撞擊法線角度（度）
    float _afterTimer;

    void Init(BulletInstance bullet)
    {
        _bullet = bullet;
        var rootSr = GetComponent<SpriteRenderer>();
        if (rootSr == null || rootSr.sprite == null) { Destroy(this); return; }

        // 本體 → Squash → Ball（見檔頭）
        _squash = new GameObject("Squash").transform;
        _squash.SetParent(transform, false);
        _ball = new GameObject("Ball").transform;
        _ball.SetParent(_squash, false);
        _ballSr = _ball.gameObject.AddComponent<SpriteRenderer>();
        _ballSr.sprite = rootSr.sprite;
        _ballSr.sharedMaterial = rootSr.sharedMaterial;
        _ballSr.color = rootSr.color;
        _ballSr.sortingLayerID = rootSr.sortingLayerID;
        rootSr.enabled = false;

        _radius = Mathf.Max(0.05f, _ballSr.bounds.extents.x);
        _baseSpeed = bullet.Velocity.magnitude;

        _shadowGo = new GameObject("FleshBallShadow");   // 獨立物件（不當子物件）：不跟著壓扁、也不被 Destroy 順序拖住，OnDestroy 收
        _shadowSr = _shadowGo.AddComponent<SpriteRenderer>();
        _shadowSr.sprite = ShadowSprite();
        _shadowSr.color = ShadowColor;
        _shadowSr.sortingLayerID = _ballSr.sortingLayerID;
        float w = _radius * ShadowWidth;
        _shadowGo.transform.localScale = new Vector3(w, w * ShadowHeightRatio, 1f);   // 貼圖是 1×1 世界單位

        bullet.OnBounced += OnBounced;
        bullet.OnBulletEnded += OnEnded;
        LateUpdate();
    }

    void OnBounced(BulletInstance b, RaycastHit2D hit)
    {
        Vector2 n = hit.normal;
        if (n.sqrMagnitude < 1e-6f) n = -b.Velocity;
        _squashAngle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg;
        _squashT = 0f;
        // 撞到怪（目標層）才定格；撞牆不定格（彈牆太頻繁，每下都停會很卡）
        if (hit.collider != null && ((1 << hit.collider.gameObject.layer) & b.HomingLayers.value) != 0)
            TryHitStop(HitStopOnEnemy);
    }

    void OnEnded(BulletInstance b, Vector2 pos, BulletEndReason reason) => TryHitStop(HitStopOnBlast, force: true);

    static void TryHitStop(float seconds, bool force = false)
    {
        float now = Time.unscaledTime;
        if (!force && now - _lastHitStopTime < HitStopMinGap) return;
        _lastHitStopTime = now;
        HitStop.Play(seconds);
    }

    void LateUpdate()
    {
        if (_bullet == null || _ball == null) return;
        float dt = Time.deltaTime;
        Vector2 v = _bullet.Velocity;
        float speed = v.magnitude;

        // ① 滾動：角速度＝線速度 ÷ 半徑；往右滾＝順時針（負角度）。
        // ⚠ 方向不能只看 v.x 的正負號（2026-12-16 作者：追蹤轉彎時「亂滾、很詭異」）：轉彎時 v.x 在 0 附近來回跳，
        //   轉向就每幀在順／逆時針之間瞬間翻轉。改成平滑：水平分量佔速度 35% 以上＝轉滿，接近垂直時轉速平滑降到 0 再反向。
        float dir = speed > 0.0001f ? -Mathf.Clamp(v.x / (speed * 0.35f), -1f, 1f) : 0f;
        _rollDeg += dir * speed / _radius * Mathf.Rad2Deg * dt;
        _rollDeg = Mathf.Repeat(_rollDeg, 360f);

        // ② 撞擊壓扁：沿法線壓、垂直撐，帶一點回彈過頭（sin 衰減）
        _squashT = Mathf.Min(1f, _squashT + dt / SquashTime);
        float k = (1f - _squashT);
        float wobble = Mathf.Sin(_squashT * Mathf.PI * 1.5f) * k;   // 1 → 回彈過頭 → 0
        float along = 1f - (1f - SquashAlong) * wobble;
        float across = 1f + (SquashAcross - 1f) * wobble;
        _squash.localRotation = Quaternion.Euler(0f, 0f, _squashAngle);
        _squash.localScale = new Vector3(along, across, 1f);
        _ball.localRotation = Quaternion.Euler(0f, 0f, -_squashAngle + _rollDeg);

        // ③ 排序（依球底 Y）＋影子
        Vector3 p = transform.position;
        float bottomY = p.y - _radius;
        int order = MapDepthSort.Order(bottomY, 0);
        _ballSr.sortingOrder = order;
        if (_shadowGo != null)
        {
            _shadowGo.transform.position = new Vector3(p.x, bottomY + _radius * 0.12f, p.z);
            _shadowSr.sortingOrder = order - 1;
        }

        // ④ 殘影：越快越密
        float t01 = _baseSpeed > 0.01f ? Mathf.Clamp01((speed / _baseSpeed - 1f)) : 0f;   // 出生速度 0 → 兩倍速 1
        float gap = Mathf.Lerp(AfterimageMaxGap, AfterimageMinGap, t01);
        _afterTimer += dt;
        if (speed > 0.5f && _afterTimer >= gap)
        {
            _afterTimer = 0f;
            Afterimage.Spawn(_ballSr, AfterimageLife, AfterimageAlpha, AfterimageTint, -2);
        }
    }

    void OnDestroy()
    {
        if (_bullet != null)
        {
            _bullet.OnBounced -= OnBounced;
            _bullet.OnBulletEnded -= OnEnded;
        }
        if (_shadowGo != null) Destroy(_shadowGo);
    }

    // 1×1 世界單位的柔邊橢圓（圓形貼圖，靠 localScale 壓扁）。全部肉球共用一張。
    static Sprite ShadowSprite()
    {
        if (_shadowSprite != null) return _shadowSprite;
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1f, r));
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        _shadowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        return _shadowSprite;
    }
}
