using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// **連鎖飛劍**（Chain 模式的「飛行」外觀，2026-12-07，誅魔之刃／維達爾專武）：
/// 黑劍本身射出去，貫穿第一隻後**像一道黑色閃電**閃到半徑內下一隻沒打過的怪，逐隻跳躍，跳完 <see cref="Context.Jumps"/> 次或附近沒怪就消散。
///
/// <para><b>跟連鎖閃電的關係</b>：規則完全沿用 Chain 模式的欄位——跳數 <c>ChainCount</c>（總命中＝1＋跳數）、每跳搜尋半徑 <c>ChainRadius</c>、
/// 首目標錐形鎖定 <c>AimConeAngle</c>、首段射程 <c>Range</c>、首段速度 <c>Speed</c>、多道 <c>SplitLv</c>——所以連鎖珠、遠射珠照樣有效。
/// 差別只在「瞬間結算＋畫鋸齒線」換成「劍飛到那隻才結算」。武器表 <c>ChainBladeStyle</c> 有填才走這裡（<c>PlayerController.CastOneChain</c>）。</para>
///
/// <para><b>規則</b>：① 首段直線飛（有鎖到首目標就追它）；撞到牆就停、撞到可破壞地上物算命中（同連鎖閃電）；超過射程消散。
/// ② 命中 → 傷害與擊中特效交給發射端（<see cref="Context.OnHit"/>）→ 劍插在那隻身上停一下（<see cref="StyleDef.HitDwell"/>，讓眼睛看得到「貫穿」）
/// → 找半徑內**還沒打過**的最近一隻 → **穿牆**閃過去（跳躍段不被牆擋，免得卡住）。
/// ③ 目標在半路死掉／消失 → 從劍當下位置重找；找不到就消散。④ 同一把劍不會打同一隻兩次。傷害每跳一樣（作者 2026-12-07：不遞增也不遞減）。</para>
///
/// <para><b>外觀</b>（作者 2026-12-07：「不要半月型的劍氣，用黑劍本身貫穿跳躍，像一道快速的黑色閃電」）：
/// ① 劍本體＝1×1 白點 quad＋<c>Custom/ChainBlade</c> 材質（墨黑、劍格一點暗紅、外圍極淡暗紅微光）；
/// ② 殘影每 <see cref="StyleDef.GhostInterval"/> 秒一道、<see cref="GhostLife"/> 秒淡掉（停住時不疊）；
/// ③ 黑色閃電：劍飛過的每一段路徑畫一條鋸齒黑電弧（<see cref="BoltTrail"/>，shader <c>Custom/ChainBolt</c>），劍到了之後 <see cref="BoltLife"/> 秒閃爍淡掉。
/// ⚠ 不能借 DipanVfx 的 BeamVisual 電弧：那套 shader 是純加色（alpha 輸出 0），畫不出黑色。
/// 樣式名 → 外觀設定在 <see cref="Styles"/>，新樣式加在那裡。</para>
///
/// <para>⚠ 只給玩家用（怪物的 Chain 武器走 MonsterWeaponUser 的瞬發閃電，填了 ChainBladeStyle 也不會飛）。
/// 時間走 <c>Time.deltaTime</c>：對話／選單暫停時劍一起停。換圖由 MapManager 清掉（同子彈）。</para>
/// </summary>
public class ChainBladeStrike : MonoBehaviour
{
    public struct Context
    {
        public Vector2 Origin;          // 出手點（MuzzleWorldPos）
        public Vector2 Dir;             // 首段方向（已正規化）
        public Collider2D FirstTarget;  // 首目標鎖定（AimConeAngle 鎖到的）；null＝直線飛
        public float Speed;             // 首段飛行速度（配方 Speed）
        public float Reach;             // 首段最遠距離（配方 Range）
        public int Jumps;               // 跳幾次（ChainCount）
        public float JumpRadius;        // 每跳搜尋半徑（ChainRadius）
        public float HitRadius;         // 首段命中半徑
        public float Size;              // 顯示長度基準（世界單位；1.8 × BulletScale，再乘樣式的 LengthMul）
        public string Style;            // 武器表 ChainBladeStyle
        public int EnemyMask, EnvMask;
        public GameObject Owner;        // 擁有者；被 Destroy 了劍就收掉
        /// <summary>命中一個目標：(目標, 飛行方向, 命中點)。傷害、擊中特效由發射端做（同 RunChain）。</summary>
        public Action<GameObject, Vector2, Vector2> OnHit;
    }

    /// <summary>一種樣式的外觀與手感（武器表 ChainBladeStyle 填名字）。</summary>
    public sealed class StyleDef
    {
        public string Tex;                  // 本體貼圖（Resources 路徑；圖的右邊＝飛行方向）
        public float LengthMul = 1f;        // 顯示長度 × Context.Size
        public float JumpSpeedMul = 1.8f;   // 跳躍段速度＝首段速度 × 這個
        public float HitDwell = 0f;         // 打到之後插在怪身上停多久（秒）
        public float GhostInterval = 0.02f; // 殘影間隔
        public bool Stretch = true;         // 跳躍段／消散時拉長（劍氣適合，實體劍不適合）
        public bool Bolt;                   // 路徑畫黑色閃電
        // ── 覆寫 ChainBlade.shader 的預設值（NaN＝用 shader 預設）──
        public float TailWarp = float.NaN, TailEat = float.NaN, Mottle = float.NaN, GlowAmount = float.NaN, GlowRadius = float.NaN;
    }

    // ── 手感常數（實機再調）──
    const float BaseSize = 1.8f;          // Context.Size 在 BulletScale 1 時的值（電弧粗細以此為 1 倍）
    const float MinJumpSpeed = 6f;
    const float ArriveDist = 0.15f;       // 離目標這麼近就算打到
    const float MaxLife = 12f;            // 安全上限：飛超過就消散（2026-12-07 放慢後夢境版跳完 10 次要 5 秒上下，6 秒會砍到正常的飛行）
    const float FadeTime = 0.18f;         // 消散長度（撞牆／飛滿射程）
    const float EndFadeTime = 0.07f;      // 打完最後一隻、或附近沒下一隻可跳：插在怪身上很快消失、不往前滑（作者 2026-12-07：沒得跳就早點消失）
    const float FadeSlideMax = 3f;        // 消散時往前滑的速度上限（世界單位/秒）
    const float JumpLegMax = 2f;          // 安全網：單一段跳躍飛超過這麼久還沒到（不該發生）就收掉，不要卡著
    const float GhostLife = 0.18f;        // 殘影存活
    const float GhostAlpha = 0.45f;       // 殘影起始不透明度
    const float GhostMinMove = 0.05f;     // 離上一道殘影不到這麼遠就不留（插在怪身上停住時不疊殘影）
    const int MaxGhosts = 16;
    const int SortOffset = 5;             // 排序：比同 Y 的角色前面一點（炸彈 +4）；殘影 -1、電弧 -2（都在劍底下）

    // ── 黑色閃電 ──
    const float BoltLife = 0.22f;         // 劍到了之後這段電弧多久淡掉
    const float BoltRate = 30f;           // 每秒重抽幾次鋸齒形狀（閃電在跳）
    const float BoltSegment = 0.45f;      // 每一折的長度（世界單位）
    const float BoltAmp = 0.42f;          // 左右亂竄幅度（世界單位，× 尺寸倍率；短段自動縮小）
    const float BoltHalfWidth = 0.22f;    // 主幹網格半寬（含外圍暗紅微光；黑芯約佔中間 1/3）
    const float BoltBranchChance = 0.22f; // 每個折點長分岔的機率
    const string BoltShaderPath = "Shaders/ChainBolt";

    /// <summary>樣式名 → 外觀。新樣式加在這裡；武器表 ChainBladeStyle 填左邊的名字。</summary>
    static readonly Dictionary<string, StyleDef> Styles = new Dictionary<string, StyleDef>(StringComparer.OrdinalIgnoreCase)
    {
        // 誅魔之刃（2026-12-07）：圖示那把黑色鋸齒巨劍轉水平、劍尖朝右、壓成墨黑、劍格寶石留暗紅；黑色閃電一段一段閃過去
        { "BlackSword", new StyleDef {
            Tex = "VfxEffects/ChainBlade/black_sword",
            LengthMul = 1.35f, JumpSpeedMul = 1.2f, HitDwell = 0.09f, GhostInterval = 0.015f,   // 2026-12-07 作者：太快看不清穿越 → 放慢兩次（×1.6／停 0.035 → ×1.4／0.06 → ×1.2／0.09）
            Stretch = false, Bolt = true,
            TailWarp = 0.006f, TailEat = 0.15f, Mottle = 0.2f, GlowAmount = 0.9f, GlowRadius = 0.016f } },
    };
    const string ShaderPath = "Shaders/ChainBlade";
    const string SmokeTexAPath = "UI/BossIntroPanel/BossIntroPanel_Smoke1";   // 同 BloodlineGhost：厚重霧體
    const string SmokeTexBPath = "UI/BossIntroPanel/BossIntroPanel_Smoke2";   // 細絮煙流

    public static bool IsKnownStyle(string style) => !string.IsNullOrWhiteSpace(style) && Styles.ContainsKey(style.Trim());

    // 共用資源（同一種樣式共用一份材質；每把劍的透明度與種子走 MaterialPropertyBlock）
    static Sprite _quad;
    static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, float> _aspect = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
    static Material _boltMat;
    static bool _warned, _boltWarned;

    /// <summary>進 Play 時清掉（Domain Reload 已關；材質是 HideAndDontSave，但貼圖參照可能指到上一輪）。由 PlayModeStaticReset 呼叫。</summary>
    public static void ResetForPlayMode() { _mats.Clear(); _aspect.Clear(); _quad = null; _boltMat = null; _warned = false; _boltWarned = false; }

    enum Phase { First, Jump, Fade }

    struct Ghost { public SpriteRenderer Sr; public float Age; }

    Context _c;
    StyleDef _style;
    Phase _phase;
    Vector2 _pos, _dir, _lastGhostPos;
    float _traveled, _age, _fadeT, _fadeLen = FadeTime, _ghostTimer, _seed, _len, _height, _dwell, _legT;
    bool _fadeSlide = true;
    int _jumpsLeft;
    Collider2D _target;
    readonly HashSet<int> _hit = new HashSet<int>();
    SpriteRenderer _sr;
    MaterialPropertyBlock _mpb;
    Material _mat;
    BoltTrail _bolt;
    readonly List<Ghost> _ghosts = new List<Ghost>();
    readonly Stack<SpriteRenderer> _ghostPool = new Stack<SpriteRenderer>();

    /// <summary>發射一把連鎖飛劍。樣式不認得或資源載不到時回 false（呼叫端退回瞬發閃電，不會什麼都沒有）。</summary>
    public static bool Launch(Context c)
    {
        string style = c.Style != null ? c.Style.Trim() : "";
        var mat = GetMaterial(style, out float aspect, out StyleDef def);
        if (mat == null) return false;

        var go = new GameObject("ChainBlade_" + style);   // 根物件留在原點不動（電弧網格用世界座標），移動的是子物件
        var s = go.AddComponent<ChainBladeStrike>();
        s._c = c;
        s._style = def;
        s._mat = mat;
        s._len = Mathf.Max(0.1f, c.Size * def.LengthMul);
        s._height = s._len * aspect;
        s._pos = c.Origin;
        s._lastGhostPos = c.Origin;
        s._dir = c.Dir.sqrMagnitude > 1e-6f ? c.Dir.normalized : Vector2.right;
        s._jumpsLeft = Mathf.Max(0, c.Jumps);
        s._target = c.FirstTarget;
        s._seed = UnityEngine.Random.Range(0f, 10f);
        s._phase = Phase.First;
        s._mpb = new MaterialPropertyBlock();
        s._sr = s.MakeRenderer("Blade");
        s.ApplyTransform(s._sr.transform, s._pos, s._dir, 1f);
        if (def.Bolt)
        {
            var bm = GetBoltMaterial();
            if (bm != null)
            {
                s._bolt = new BoltTrail(go.transform, bm, Mathf.Max(0.3f, c.Size / BaseSize), UnityEngine.Random.Range(1, 100000));
                s._bolt.Begin(c.Origin);
            }
        }

        // 貼身目標：起點就壓在怪身上時，CircleCast 會略過起點內的碰撞（queriesStartInColliders=false），先補抓一次
        if (s._target == null)
        {
            var near = FindNearest(c.Origin, Mathf.Max(0.1f, c.HitRadius), s._hit, c.EnemyMask);
            if (near != null) s.HitTarget(near);
        }
        return true;
    }

    static Material GetMaterial(string style, out float aspect, out StyleDef def)
    {
        aspect = 0.5f;
        if (!Styles.TryGetValue(style ?? "", out def))
        {
            if (!_warned) { _warned = true; Debug.LogWarning($"[ChainBladeStrike] 不認得的連鎖飛劍樣式「{style}」，改用瞬發閃電。可用：{string.Join("、", Styles.Keys)}。"); }
            return null;
        }
        if (_mats.TryGetValue(style, out var cached) && cached != null) { aspect = _aspect[style]; return cached; }

        var sh = Resources.Load<Shader>(ShaderPath);   // 專案慣例：不用 Shader.Find（打包後容易是 null）
        var tex = LoadTex(def.Tex);
        if (sh == null || tex == null)
        {
            if (!_warned) { _warned = true; Debug.LogWarning($"[ChainBladeStrike] 找不到 Resources/{ShaderPath} 或 Resources/{def.Tex}，改用瞬發閃電。"); }
            return null;
        }
        var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        m.SetTexture("_BladeTex", tex);
        var a = LoadTex(SmokeTexAPath); var b = LoadTex(SmokeTexBPath);
        if (a != null) m.SetTexture("_SmokeA", a);
        if (b != null) m.SetTexture("_SmokeB", b);
        SetIf(m, "_TailWarp", def.TailWarp);
        SetIf(m, "_TailEat", def.TailEat);
        SetIf(m, "_Mottle", def.Mottle);
        SetIf(m, "_GlowAmount", def.GlowAmount);
        SetIf(m, "_GlowRadius", def.GlowRadius);
        _mats[style] = m;
        _aspect[style] = tex.width > 0 ? (float)tex.height / tex.width : 0.5f;
        aspect = _aspect[style];
        if (_quad == null)
        {
            var qt = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            qt.SetPixel(0, 0, Color.white); qt.Apply();
            _quad = Sprite.Create(qt, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            _quad.hideFlags = HideFlags.HideAndDontSave;
        }
        return m;
    }

    static void SetIf(Material m, string prop, float v) { if (!float.IsNaN(v)) m.SetFloat(prop, v); }

    static Material GetBoltMaterial()
    {
        if (_boltMat != null) return _boltMat;
        var sh = Resources.Load<Shader>(BoltShaderPath);
        if (sh == null)
        {
            if (!_boltWarned) { _boltWarned = true; Debug.LogWarning($"[ChainBladeStrike] 找不到 Resources/{BoltShaderPath}，黑色閃電不畫（劍照飛）。"); }
            return null;
        }
        _boltMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        return _boltMat;
    }

    // 圖若以 Sprite 匯入，Texture2D 載不到就從 Sprite 拿（同 BloodlineGhost.LoadTex）
    static Texture2D LoadTex(string path)
    {
        var tex = Resources.Load<Texture2D>(path);
        if (tex != null) return tex;
        var spr = Resources.Load<Sprite>(path);
        return spr != null ? spr.texture : null;
    }

    SpriteRenderer MakeRenderer(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _quad;
        sr.sharedMaterial = _mat;
        return sr;
    }

    void ApplyTransform(Transform t, Vector2 pos, Vector2 dir, float stretch)
    {
        t.position = new Vector3(pos.x, pos.y, 0f);
        t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        t.localScale = new Vector3(_len * stretch, _height, 1f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停中
        _age += dt;
        // ⚠ `_c.Owner == null` 走 UnityEngine.Object 覆寫的 ==，被 Destroy 的物件才判得出來（PROBLEMS F26）
        if (_phase != Phase.Fade && (_age > MaxLife || _c.Owner == null)) BeginFade();

        switch (_phase)
        {
            case Phase.First: TickFirst(dt); break;
            case Phase.Jump:
                if (_dwell > 0f) _dwell -= dt;   // 插在怪身上停一下
                else TickJump(dt);
                break;
            case Phase.Fade: TickFade(dt); break;
        }
        if (_bolt != null)
        {
            _bolt.SetHead(_pos);
            _bolt.Tick(dt, MapDepthSort.Order(_pos.y, 0) + SortOffset - 2);
        }
        TickGhosts(dt);
        if (_phase == Phase.Fade && _fadeT >= _fadeLen && _ghosts.Count == 0 && (_bolt == null || _bolt.Empty))
        {
            Destroy(gameObject);
            return;
        }
        UpdateVisual();
    }

    // ── 首段：直線飛（有鎖首目標就追），撞牆停、撞怪或可破壞地上物命中 ──
    void TickFirst(float dt)
    {
        if (_target != null && !IsAlive(_target)) _target = null;   // 鎖定的那隻被別的攻擊打死了：照當下方向直線飛
        if (_target != null)
        {
            Vector2 to = (Vector2)_target.bounds.center - _pos;
            float d = to.magnitude;
            if (d > 1e-4f) _dir = to / d;
        }

        // 已經貼在怪身上（怪很近、或兩幀之間怪自己走進劍裡）：下面的 CircleCast 抓不到——專案全域
        // queriesStartInColliders=false，起點就重疊的碰撞會被略過（PROBLEMS B7）。不先補這一步，劍會鑽進鎖定那隻的中心
        // 原地抖到飛滿射程才消失（作者 2026-12-07 回報「插在怪身上不跳、一陣子後才消失」）。
        var touching = FindNearest(_pos, Mathf.Max(0.05f, _c.HitRadius), _hit, _c.EnemyMask);
        if (touching != null) { HitTarget(touching); return; }

        float step = Mathf.Max(0.01f, _c.Speed) * dt;

        RaycastHit2D wall = Physics2D.Raycast(_pos, _dir, step, _c.EnvMask);
        RaycastHit2D enemy = Physics2D.CircleCast(_pos, Mathf.Max(0.05f, _c.HitRadius), _dir, step, _c.EnemyMask);
        bool enemyOk = enemy.collider != null && !_hit.Contains(enemy.collider.gameObject.GetInstanceID())
                       && enemy.collider.GetComponent<IDamageable>() != null;

        if (enemyOk && (wall.collider == null || enemy.distance <= wall.distance))
        {
            _pos += _dir * enemy.distance;
            HitTarget(enemy.collider);
            return;
        }
        if (wall.collider != null)
        {
            _pos += _dir * wall.distance;
            if (wall.collider.GetComponent<IDamageable>() != null && !_hit.Contains(wall.collider.gameObject.GetInstanceID()))
                HitTarget(wall.collider);   // 擋路的可破壞家具（同連鎖閃電）
            else
                BeginFade();                // 純牆：停在牆上消散
            return;
        }

        _pos += _dir * step;
        _traveled += step;
        if (_traveled >= Mathf.Max(0.5f, _c.Reach)) BeginFade();
    }

    // ── 跳躍段：穿牆追下一隻；目標半路消失就從當下位置重找 ──
    void TickJump(float dt)
    {
        _legT += dt;
        if (_legT > JumpLegMax) { BeginEndFade(); return; }   // 安全網：一段飛太久（不該發生）就收掉
        if (!IsAlive(_target))
        {
            _target = FindNearest(_pos, _c.JumpRadius, _hit, _c.EnemyMask | _c.EnvMask);
            if (_target == null) { BeginEndFade(); return; }
        }
        Vector2 aim = _target.bounds.center;
        Vector2 to = aim - _pos;
        float d = to.magnitude;
        float step = Mathf.Max(MinJumpSpeed, _c.Speed * _style.JumpSpeedMul) * dt;
        if (d > 1e-4f) _dir = to / d;
        if (d <= step || d <= ArriveDist)
        {
            _pos = aim;
            HitTarget(_target);
            return;
        }
        _pos += _dir * step;
    }

    void HitTarget(Collider2D col)
    {
        if (col == null) { BeginFade(); return; }
        _hit.Add(col.gameObject.GetInstanceID());
        Vector2 at = col.bounds.center;
        _pos = at;
        _bolt?.EndLive(at);
        try { _c.OnHit?.Invoke(col.gameObject, _dir, at); }
        catch (Exception e) { Debug.LogException(e); }

        if (_jumpsLeft <= 0) { BeginEndFade(); return; }
        var next = FindNearest(at, _c.JumpRadius, _hit, _c.EnemyMask | _c.EnvMask);
        if (next == null) { BeginEndFade(); return; }   // 附近沒下一隻：插在這隻身上很快消失
        _jumpsLeft--;
        _target = next;
        _phase = Phase.Jump;
        _dwell = _style.HitDwell;
        _legT = 0f;
        _bolt?.Begin(at);
    }

    /// <summary>撞牆／飛滿射程／擁有者沒了：照 <see cref="FadeTime"/> 淡掉、往前滑一點。</summary>
    void BeginFade() => StartFade(FadeTime, true);

    /// <summary>打完最後一隻、或附近沒下一隻可跳：插在怪身上 <see cref="EndFadeTime"/> 秒內消失、不滑。</summary>
    void BeginEndFade() => StartFade(EndFadeTime, false);

    void StartFade(float len, bool slide)
    {
        if (_phase == Phase.Fade) return;
        _phase = Phase.Fade;
        _fadeT = 0f;
        _fadeLen = Mathf.Max(0.01f, len);
        _fadeSlide = slide;
        _bolt?.EndLive(_pos);
    }

    void TickFade(float dt)
    {
        _fadeT += dt;
        if (_fadeSlide)
            _pos += _dir * Mathf.Min(Mathf.Max(0.01f, _c.Speed) * 0.25f, FadeSlideMax) * dt;   // 消散時往前滑一點，不要原地停格
    }

    // ── 殘影 ──
    void TickGhosts(float dt)
    {
        for (int i = _ghosts.Count - 1; i >= 0; i--)
        {
            var g = _ghosts[i];
            g.Age += dt;
            if (g.Age >= GhostLife) { g.Sr.enabled = false; _ghostPool.Push(g.Sr); _ghosts.RemoveAt(i); continue; }
            _ghosts[i] = g;
            SetAlpha(g.Sr, GhostAlpha * (1f - g.Age / GhostLife));
        }
        if (_phase == Phase.Fade) return;
        _ghostTimer += dt;
        if (_ghostTimer < _style.GhostInterval) return;
        if ((_pos - _lastGhostPos).sqrMagnitude < GhostMinMove * GhostMinMove) return;   // 停住（插在怪身上）不疊殘影
        _ghostTimer = 0f;
        _lastGhostPos = _pos;
        if (_ghosts.Count >= MaxGhosts) return;
        var sr = _ghostPool.Count > 0 ? _ghostPool.Pop() : MakeRenderer("Ghost");
        sr.enabled = true;
        ApplyTransform(sr.transform, _pos, _dir, 1f);
        sr.sortingOrder = MapDepthSort.Order(_pos.y, 0) + SortOffset - 1;
        SetAlpha(sr, GhostAlpha);
        _ghosts.Add(new Ghost { Sr = sr, Age = 0f });
    }

    void UpdateVisual()
    {
        float alpha = 1f, stretch = 1f;
        if (_phase == Phase.Fade)
        {
            float k = Mathf.Clamp01(_fadeT / _fadeLen);
            alpha = 1f - k;
            if (_style.Stretch) stretch = 1f + 0.35f * k;
        }
        else if (_phase == Phase.Jump && _style.Stretch) stretch = 1.15f;   // 跳躍段拉長一點，看起來比較快
        ApplyTransform(_sr.transform, _pos, _dir, stretch);
        _sr.sortingOrder = MapDepthSort.Order(_pos.y, 0) + SortOffset;
        _sr.enabled = alpha > 0.001f;
        SetAlpha(_sr, alpha);
    }

    void SetAlpha(SpriteRenderer sr, float a)
    {
        sr.GetPropertyBlock(_mpb);
        _mpb.SetFloat("_Alpha", a);
        _mpb.SetFloat("_Seed", _seed);
        sr.SetPropertyBlock(_mpb);
    }

    /// <summary>
    /// 從一點找「半徑內、沒打過、有 IDamageable、沒死、最近」的目標。
    /// <para>兩路合併：① <c>OverlapCircleAll</c>（地上物等）；② 怪物登記表 <c>MonsterController.Active</c> 用 <c>ClosestPoint</c> 判距離——
    /// 補抓**碰撞包住查詢點**的怪（專案全域 queriesStartInColliders=false，① 會漏掉，PROBLEMS B7）：
    /// 從這隻的中心找下一隻時，跟這隻疊在一起的怪原本找不到；首段貼身檢查也靠它。</para>
    /// </summary>
    static Collider2D FindNearest(Vector2 from, float radius, HashSet<int> exclude, int mask)
    {
        radius = Mathf.Max(0.1f, radius);
        float best = float.MaxValue;
        Collider2D bestC = null;

        Collider2D[] cols = Physics2D.OverlapCircleAll(from, radius, mask);
        for (int i = 0; i < cols.Length; i++) Consider(cols[i], from, exclude, ref best, ref bestC);

        var all = MonsterController.Active;
        float r2 = radius * radius;
        for (int i = 0; i < all.Count; i++)
        {
            var mc = all[i];
            if (mc == null || mc.IsDead) continue;
            var c = mc.GetComponent<Collider2D>();
            if (c == null || !c.enabled || ((1 << c.gameObject.layer) & mask) == 0) continue;
            if ((c.ClosestPoint(from) - from).sqrMagnitude > r2) continue;   // 點在碰撞裡面時 ClosestPoint 回傳點本身（距離 0）
            Consider(c, from, exclude, ref best, ref bestC);
        }
        return bestC;
    }

    static void Consider(Collider2D c, Vector2 from, HashSet<int> exclude, ref float best, ref Collider2D bestC)
    {
        if (c == null || exclude.Contains(c.gameObject.GetInstanceID())) return;
        if (c.GetComponent<IDamageable>() == null) return;   // 牆等沒有 IDamageable 的排除
        if (!IsAlive(c)) return;                               // 死亡動畫中的怪碰撞可能還開著：不要跳去屍體
        float d = ((Vector2)c.bounds.center - from).sqrMagnitude;
        if (d < best) { best = d; bestC = c; }
    }

    /// <summary>還能打：碰撞開著，而且如果是怪就還沒死。</summary>
    static bool IsAlive(Collider2D c)
    {
        if (c == null || !c.isActiveAndEnabled) return false;
        var mc = c.GetComponent<MonsterController>();
        return mc == null || !mc.IsDead;
    }

    // ───────────────────────── 黑色閃電 ─────────────────────────

    /// <summary>
    /// 劍飛過的路徑：一段一段鋸齒黑電弧（每一段＝一次飛行：出手點→第一隻、第一隻→第二隻…）。
    /// 飛行中的那段頭跟著劍走（<see cref="SetHead"/>），劍到了就固定、閃爍淡掉。全部畫在同一個網格（世界座標）。
    /// 每段＝主幹＋一條細副線＋幾根短分岔；形狀每秒重抽 <see cref="BoltRate"/> 次（重抽之間形狀固定，不會每幀亂跳）。
    /// </summary>
    sealed class BoltTrail
    {
        struct Leg { public Vector2 A, B; public bool Live; public float Age; public int Seed; }

        readonly List<Leg> _legs = new List<Leg>();
        readonly Mesh _mesh;
        readonly MeshRenderer _mr;
        readonly float _scale;
        readonly int _seed;
        int _nextSeed;
        float _time;
        readonly List<Vector3> _v = new List<Vector3>(512);
        readonly List<Vector2> _uv = new List<Vector2>(512);
        readonly List<Color> _col = new List<Color>(512);
        readonly List<int> _tri = new List<int>(1024);
        readonly List<Vector2> _pts = new List<Vector2>(64);
        readonly List<Vector2> _trunk = new List<Vector2>(64);

        public bool Empty => _legs.Count == 0;

        public BoltTrail(Transform parent, Material mat, float scale, int seed)
        {
            var go = new GameObject("BlackBolt");
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            _mesh = new Mesh { name = "BlackBolt" };
            _mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _mr = go.AddComponent<MeshRenderer>();
            _mr.sharedMaterial = mat;
            _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _mr.receiveShadows = false;
            _scale = scale;
            _seed = seed;
        }

        public void Begin(Vector2 a)
        {
            EndLive(a);
            _legs.Add(new Leg { A = a, B = a, Live = true, Seed = _seed + 7919 * (_nextSeed++) });
        }

        public void SetHead(Vector2 b)
        {
            int i = _legs.Count - 1;
            if (i < 0 || !_legs[i].Live) return;
            var l = _legs[i]; l.B = b; _legs[i] = l;
        }

        public void EndLive(Vector2 b)
        {
            int i = _legs.Count - 1;
            if (i < 0 || !_legs[i].Live) return;
            var l = _legs[i]; l.B = b; l.Live = false; l.Age = 0f; _legs[i] = l;
        }

        public void Tick(float dt, int sortingOrder)
        {
            _time += dt;
            for (int i = _legs.Count - 1; i >= 0; i--)
            {
                var l = _legs[i];
                if (l.Live) continue;
                l.Age += dt;
                if (l.Age >= BoltLife) { _legs.RemoveAt(i); continue; }
                _legs[i] = l;
            }
            _mr.sortingOrder = sortingOrder;
            Rebuild();
        }

        void Rebuild()
        {
            _v.Clear(); _uv.Clear(); _col.Clear(); _tri.Clear();
            int step = Mathf.FloorToInt(_time * BoltRate);
            for (int li = 0; li < _legs.Count; li++)
            {
                var l = _legs[li];
                Vector2 d = l.B - l.A;
                float len = d.magnitude;
                if (len < 0.05f) continue;
                d /= len;
                Vector2 n = new Vector2(-d.y, d.x);
                float life = l.Live ? 1f : 1f - l.Age / BoltLife;
                float alpha = life * (0.75f + 0.25f * Hash(l.Seed, step, 999));   // 閃爍
                float amp = Mathf.Min(BoltAmp * _scale, len * 0.14f);
                float hw = BoltHalfWidth * _scale * Mathf.Lerp(0.6f, 1f, life);   // 淡出時一起變細
                int segs = Mathf.Clamp(Mathf.CeilToInt(len / BoltSegment), 2, 48);

                // 主幹
                Jagged(l.A, d, n, len, segs, amp, l.Seed, step, 0);
                AddStrip(hw, alpha, false);
                _trunk.Clear(); _trunk.AddRange(_pts);
                // 分岔：從主幹的折點斜斜長出去、尾端收尖
                for (int k = 1; k < _trunk.Count - 1; k++)
                {
                    if (Hash(l.Seed, step, 300 + k) > BoltBranchChance) continue;
                    float side = Hash(l.Seed, step, 400 + k) < 0.5f ? -1f : 1f;
                    float ang = Mathf.Lerp(25f, 55f, Hash(l.Seed, step, 500 + k)) * side * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                    Vector2 bd = new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
                    float blen = Mathf.Min(len * 0.3f, Mathf.Lerp(0.3f, 0.75f, Hash(l.Seed, step, 600 + k)) * _scale);
                    Jagged(_trunk[k], bd, new Vector2(-bd.y, bd.x), blen, 3, amp * 0.5f, l.Seed + 31 * k, step, 1);
                    AddStrip(hw * 0.45f, alpha * 0.8f, true);
                }
                // 副線：另一組亂數，細一點、淡一點
                Jagged(l.A, d, n, len, segs, amp * 0.8f, l.Seed + 17, step, 2);
                AddStrip(hw * 0.5f, alpha * 0.6f, false);
            }
            _mesh.Clear();
            _mesh.SetVertices(_v);
            _mesh.SetUVs(0, _uv);
            _mesh.SetColors(_col);
            _mesh.SetTriangles(_tri, 0);
            _mesh.RecalculateBounds();
        }

        /// <summary>A 沿 d 走 len，中間的折點往法線 n 亂偏（兩端不偏，中間偏最多）→ 填進 _pts。</summary>
        void Jagged(Vector2 a, Vector2 d, Vector2 n, float len, int segs, float amp, int seed, int step, int salt)
        {
            _pts.Clear();
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float off = 0f;
                if (i > 0 && i < segs)
                    off = (Hash(seed, step, salt * 1000 + i) * 2f - 1f) * amp * Mathf.Sqrt(Mathf.Sin(t * Mathf.PI));
                _pts.Add(a + d * (len * t) + n * off);
            }
        }

        /// <summary>把 _pts 鋪成一條帶子：uv.x＝沿線 0~1、uv.y＝橫向 -1~1；vertex color alpha＝不透明度。taper＝尾端收尖（分岔）。</summary>
        void AddStrip(float hw, float alpha, bool taper)
        {
            int cnt = _pts.Count;
            if (cnt < 2 || alpha <= 0.001f) return;
            int start = _v.Count;
            var c = new Color(1f, 1f, 1f, alpha);
            for (int i = 0; i < cnt; i++)
            {
                Vector2 prev = _pts[Mathf.Max(0, i - 1)], next = _pts[Mathf.Min(cnt - 1, i + 1)];
                Vector2 tg = next - prev;
                tg = tg.sqrMagnitude > 1e-8f ? tg.normalized : Vector2.right;
                Vector2 nn = new Vector2(-tg.y, tg.x);
                float t = (float)i / (cnt - 1);
                float w = hw * (taper ? (1f - t * 0.85f) : 1f);
                Vector2 p = _pts[i];
                _v.Add(p + nn * w); _uv.Add(new Vector2(t, 1f)); _col.Add(c);
                _v.Add(p - nn * w); _uv.Add(new Vector2(t, -1f)); _col.Add(c);
            }
            for (int i = 0; i < cnt - 1; i++)
            {
                int a = start + i * 2;
                _tri.Add(a); _tri.Add(a + 1); _tri.Add(a + 2);
                _tri.Add(a + 1); _tri.Add(a + 3); _tri.Add(a + 2);
            }
        }

        static float Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }
    }
}
