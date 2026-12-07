using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三階血統的「身邊電弧」（2026-12-07）——角色身邊**不斷閃現**一條條鋸齒電弧：貼著身體輪廓繞的弧、往外竄的短火花、偶爾一叢爆出來。
/// 只是外觀、不打怪。目前只有靈根系列第三階 化神期（表B `ArcStyle` = <c>BlueArc</c>，取代原本的 `AuraVfxId` 37 青雷序列圖）。
/// 見 readme/BLOODLINE.md §5b〈`ArcStyle`：身邊電弧〉。數值照 numpy 預覽 tools/art/bloodline_SpiritRoot/fx/preview_arc.py 調定（改算式要兩邊一起改）。
///
/// ── 是哪幾條既有結論拼起來的 ──
/// ① 鋸齒電弧的網格與亂數＝誅魔之刃的黑色閃電（<c>ChainBladeStrike.BoltTrail</c>）：折線鋪成帶子、uv.y 橫向 -1～1、形狀每秒重抽 <see cref="Rejag"/> 次。
/// ② **獨立物件**（parent＝玩家的父節點）＋位置大小用 <c>FeetWorldPos／ScaledCharacterHeight</c>（PROBLEMS E13、E14），同 BloodlineTentacle。
/// ③ **趴著／倒下時整層關掉**（<c>PlayerAnimator.BodyFxVisible</c>）。
/// ④ 全部用自己累加的時間（Time.deltaTime），開面板暫停時跟著凍住。
/// ⑤ 前後兩層：每條電弧隨機畫在角色前面或後面，才有「纏在身上」的立體感。
///
/// ── 電弧怎麼來 ──
/// 身體＝以腳底往上 <see cref="CenterY"/>×身高為中心、半徑 <see cref="RadiusX"/>／<see cref="RadiusY"/>×身高的橢圓。
/// 每條電弧在橢圓上挑一個角度（頭／兩側手臂／下半身加權），然後：
/// ・**繞身弧**（大部分）：沿橢圓掃 14°～38°、半徑上下抖 → 再疊鋸齒；三成機率長一根往外的小分岔。
/// ・**火花**（<see cref="SparkChance"/>）：從橢圓上往外斜斜竄一小段。
/// 每條活 <see cref="LifeMin"/>～<see cref="LifeMax"/> 秒，一出現最亮、最後三成時間淡掉，中間閃爍。
/// 平時保持約 <see cref="SpawnPerSec"/> 條/秒的生成率；每 <see cref="BurstMin"/>～<see cref="BurstMax"/> 秒一次爆一叢。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineArc : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineArc";

    /// <summary>樣式：顏色與混合方式。新樣式加在 <see cref="StyleOf"/>。</summary>
    struct Style
    {
        public Color Core, Glow;
        public float CoreAlpha, GlowAlpha;
        public float Additive;   // 1＝純加色（亮的電光）；0＝真的蓋上去（黑色電弧要用這個才畫得出黑）
    }

    static bool StyleOf(string name, out Style s)
    {
        switch (name)
        {
            case "BlueArc":   // 化神期：白藍細芯＋藍色外暈，加色（2026-12-07 作者：做成藍色電弧的感覺）
                s = new Style { Core = new Color(0.80f, 0.92f, 1f), Glow = new Color(0.16f, 0.45f, 1f), CoreAlpha = 1f, GlowAlpha = 1.15f, Additive = 1f };
                return true;
            case "BlackArc":  // 保留給維達爾（作者 2026-12-07：維達爾的待會再說）：黑芯＋極淡暗紅外圍，同誅魔之刃的閃電
                s = new Style { Core = new Color(0.01f, 0.005f, 0.005f), Glow = new Color(0.25f, 0.01f, 0.01f), CoreAlpha = 0.95f, GlowAlpha = 0.35f, Additive = 0f };
                return true;
        }
        s = default;
        return false;
    }

    [Header("身體橢圓（× 身高；腳底往上）")]
    public float CenterY = 0.52f;
    public float RadiusX = 0.21f;
    public float RadiusY = 0.50f;

    [Header("節奏")]
    public float SpawnPerSec = 6.67f;   // 平時每秒生幾條（× 平均壽命 ≈ 同時在場條數，約 4～5 條）。2026-12-07 作者：40 → 10 → 5 → 再加快 1/3
    public float LifeMin = 0.36f;      // 2026-12-07 作者：原 0.06～0.16 → 0.24～0.64 → 0.48～1.28 → 加快 1/3
    public float LifeMax = 0.96f;
    public float BurstMin = 4.8f;       // 每隔幾秒爆一叢（2026-12-07：原 0.8～2 → ×4 → ×2 → 加快 1/3）
    public float BurstMax = 12f;
    public int BurstCountMin = 4;
    public int BurstCountMax = 6;
    public int MaxArcs = 22;

    [Header("形狀（× 身高）")]
    public float SparkChance = 0.25f;   // 往外竄的火花佔幾成（其餘是繞身弧）
    public float BranchChance = 0.3f;   // 繞身弧長一根小分岔的機率
    public float Jag = 0.032f;          // 鋸齒亂偏幅度
    public float Width = 0.021f;        // 主弧網格半寬（含外暈；亮芯約佔中間 1/4）
    public float FrontChance = 0.55f;   // 畫在角色前面的比例（其餘在後面）
    public float Rejag = 5f;            // 每秒重抽幾次形狀（2026-12-07 作者：30 → 7.5 → 3.75 → 加快 1/3）

    const int FrontOffset = 2;          // 排序：角色 +2（環繞光 BloodlineAura 是 +1）
    const int BackOffset = -1;          // 角色 -1（同觸手、幽靈）

    struct Arc
    {
        public float Age, Life, Theta, Sweep, R, Len, Out;
        public int Seed;
        public bool Front, Spark, Branch;
    }

    PlayerController _pc;
    PlayerAnimator _anim;
    YSortByFeet _ysort;
    SpriteRenderer _hostSr;

    string _styleName;
    Style _style;
    bool _built;
    GameObject _go;
    Material _mat;
    Mesh _meshF, _meshB;
    MeshRenderer _mrF, _mrB;
    Matrix4x4 _w2l = Matrix4x4.identity;

    readonly List<Arc> _arcs = new List<Arc>();
    float _time, _spawnAcc, _burstWait;
    int _seedNext;

    readonly List<Vector3> _vF = new List<Vector3>(256), _vB = new List<Vector3>(256);
    readonly List<Vector2> _uvF = new List<Vector2>(256), _uvB = new List<Vector2>(256);
    readonly List<Color> _cF = new List<Color>(256), _cB = new List<Color>(256);
    readonly List<int> _tF = new List<int>(512), _tB = new List<int>(512);
    readonly List<Vector2> _pts = new List<Vector2>(16);

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _ysort = GetComponent<YSortByFeet>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重建。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _styleName = null; Clear(); return; }
        if (style == _styleName && _built) return;
        if (!StyleOf(style, out var s))
        {
            Debug.LogWarning($"[BloodlineArc] 不認得的 ArcStyle「{style}」（可用：BlueArc、BlackArc），身邊電弧不顯示。");
            _styleName = null; Clear(); return;
        }
        Clear();
        _styleName = style;
        _style = s;
        _burstWait = Random.Range(0.2f, 0.6f);   // 變身完很快就爆第一叢
        Build();
    }

    void Build()
    {
        if (_built) return;
        _built = true;

        var sh = Resources.Load<Shader>(ShaderPath);   // 專案慣例：Shader.Find 打包後容易是 null
        if (sh == null) { Debug.LogWarning($"[BloodlineArc] 找不到 Resources/{ShaderPath}，身邊電弧不顯示。"); return; }
        _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        _mat.SetColor("_CoreColor", _style.Core);
        _mat.SetColor("_GlowColor", _style.Glow);
        _mat.SetFloat("_CoreAlpha", _style.CoreAlpha);
        _mat.SetFloat("_GlowAlpha", _style.GlowAlpha);
        _mat.SetFloat("_Additive", _style.Additive);

        _go = new GameObject("BloodlineArc");
        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineTentacle／BloodlineGhost：子物件會被角色 localScale／flipX 二次影響）。
        _go.transform.SetParent(transform.parent, false);
        _go.transform.position = Vector3.zero;
        _meshF = NewMesh("BloodlineArcFront");
        _meshB = NewMesh("BloodlineArcBack");
        _mrF = NewChild("Front", _meshF);
        _mrB = NewChild("Back", _meshB);
    }

    static Mesh NewMesh(string name)
    {
        var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
        m.MarkDynamic();
        return m;
    }

    MeshRenderer NewChild(string name, Mesh mesh)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_go.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = _mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;
        return mr;
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_styleName == null) return;
        if (!_built) { Build(); return; }
        if (_mat == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        if (_anim != null && !_anim.BodyFxVisible)
        {
            // 趴下／倒地：收掉
            _arcs.Clear();
            _mrF.enabled = _mrB.enabled = false;
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：維持上一幀的樣子（凍住）
        _time += dt;

        // 老化
        for (int i = _arcs.Count - 1; i >= 0; i--)
        {
            var a = _arcs[i];
            a.Age += dt;
            if (a.Age >= a.Life) { _arcs.RemoveAt(i); continue; }
            _arcs[i] = a;
        }

        // 平時的生成
        _spawnAcc += dt * SpawnPerSec;
        while (_spawnAcc >= 1f) { _spawnAcc -= 1f; Spawn(); }
        // 一陣一陣爆一叢
        _burstWait -= dt;
        if (_burstWait <= 0f)
        {
            _burstWait = Random.Range(BurstMin, Mathf.Max(BurstMin, BurstMax));
            int n = Random.Range(BurstCountMin, BurstCountMax + 1);
            for (int i = 0; i < n; i++) Spawn();
        }

        BuildMeshes();
    }

    void Spawn()
    {
        if (_arcs.Count >= MaxArcs) return;
        var a = new Arc
        {
            Life = Random.Range(LifeMin, LifeMax),
            Seed = (_seedNext++ * 7919) ^ Random.Range(1, 1 << 20),
            Front = Random.value < FrontChance,
            Spark = Random.value < SparkChance,
            Theta = PickAngle(),
        };
        if (a.Spark)
        {
            a.R = Random.Range(0.75f, 1.0f);
            a.Len = Random.Range(0.08f, 0.17f);
            a.Out = Random.Range(-40f, 40f);   // 偏離正外方向的角度
        }
        else
        {
            a.R = Random.Range(0.70f, 1.08f);   // < 1 的會壓在身上（前層＝電弧爬在身上）
            a.Sweep = Random.Range(14f, 38f) * (Random.value < 0.5f ? -1f : 1f);
            a.Branch = Random.value < BranchChance;
        }
        _arcs.Add(a);
    }

    /// <summary>橢圓上的角度（度；0＝右、90＝頭頂）：頭 20%、兩側手臂一帶 45%、下半身 25%、其他 10%。</summary>
    static float PickAngle()
    {
        float r = Random.value;
        if (r < 0.20f) return Random.Range(60f, 120f);
        if (r < 0.65f) return Random.value < 0.5f ? Random.Range(-25f, 35f) : Random.Range(145f, 205f);
        if (r < 0.90f) return Random.value < 0.5f ? Random.Range(-80f, -45f) : Random.Range(-135f, -100f);
        return Random.Range(0f, 360f);
    }

    void BuildMeshes()
    {
        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 feet = _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;
        Vector2 c = feet + new Vector2(0f, CenterY * H);
        _w2l = _go.transform.worldToLocalMatrix;   // 頂點算成世界座標再換回物件座標（父節點有縮放也不會歪）

        _vF.Clear(); _uvF.Clear(); _cF.Clear(); _tF.Clear();
        _vB.Clear(); _uvB.Clear(); _cB.Clear(); _tB.Clear();
        int step = Mathf.FloorToInt(_time * Rejag);

        for (int i = 0; i < _arcs.Count; i++)
        {
            var a = _arcs[i];
            float k = a.Age / a.Life;
            // 一出現最亮（閃現）、最後三成淡掉、中間閃爍
            float alpha = (k < 0.25f ? 1.35f : 1f) * (k > 0.7f ? (1f - k) / 0.3f : 1f) * (0.65f + 0.35f * Hash(a.Seed, step, 7));
            var vs = a.Front ? _vF : _vB; var uvs = a.Front ? _uvF : _uvB; var cs = a.Front ? _cF : _cB; var ts = a.Front ? _tF : _tB;

            if (a.Spark)
            {
                float th = a.Theta * Mathf.Deg2Rad;
                Vector2 p0 = c + new Vector2(Mathf.Cos(th) * RadiusX, Mathf.Sin(th) * RadiusY) * (H * a.R);
                float outA = th + a.Out * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(outA), Mathf.Sin(outA));
                Line(p0, d, a.Len * H, 4, Jag * H, a.Seed, step, 1);
                Strip(vs, uvs, cs, ts, Width * 0.75f * H, alpha, true);
            }
            else
            {
                // 沿橢圓掃一段、半徑上下抖，再疊鋸齒
                int n = 8;
                _pts.Clear();
                for (int j = 0; j < n; j++)
                {
                    float t = (float)j / (n - 1);
                    float th = (a.Theta + a.Sweep * t) * Mathf.Deg2Rad;
                    float r = a.R * (1f + (Hash(a.Seed, step, 100 + j) - 0.5f) * 0.18f);
                    _pts.Add(c + new Vector2(Mathf.Cos(th) * RadiusX, Mathf.Sin(th) * RadiusY) * (H * r));
                }
                Jitter(Jag * H, a.Seed, step, 2);
                Vector2 mid = _pts[n / 2];
                Strip(vs, uvs, cs, ts, Width * H, alpha, false);
                if (a.Branch)
                {
                    Vector2 outward = (mid - c); outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : Vector2.up;
                    float rot = (Hash(a.Seed, 0, 3) - 0.5f) * 80f * Mathf.Deg2Rad;
                    Vector2 bd = new Vector2(outward.x * Mathf.Cos(rot) - outward.y * Mathf.Sin(rot), outward.x * Mathf.Sin(rot) + outward.y * Mathf.Cos(rot));
                    Line(mid, bd, Mathf.Lerp(0.06f, 0.13f, Hash(a.Seed, 0, 4)) * H, 3, Jag * 0.7f * H, a.Seed + 31, step, 3);
                    Strip(vs, uvs, cs, ts, Width * 0.55f * H, alpha * 0.85f, true);
                }
            }
        }

        Upload(_meshF, _vF, _uvF, _cF, _tF);
        Upload(_meshB, _vB, _uvB, _cB, _tB);

        float baseY = transform.position.y + (_ysort != null ? _ysort.FeetYOffset : 0f);
        int order = MapDepthSort.Order(baseY, 0);
        if (_hostSr != null) { _mrF.sortingLayerID = _hostSr.sortingLayerID; _mrB.sortingLayerID = _hostSr.sortingLayerID; }
        _mrF.sortingOrder = order + FrontOffset;
        _mrB.sortingOrder = order + BackOffset;
        _mrF.enabled = _vF.Count > 0;
        _mrB.enabled = _vB.Count > 0;
    }

    /// <summary>從 p0 沿 d 走 len 分 segs 段，中間折點往法線亂偏（起點不偏，尾端偏）→ _pts。</summary>
    void Line(Vector2 p0, Vector2 d, float len, int segs, float amp, int seed, int step, int salt)
    {
        _pts.Clear();
        Vector2 nrm = new Vector2(-d.y, d.x);
        for (int i = 0; i <= segs; i++)
        {
            float t = (float)i / segs;
            float off = i == 0 ? 0f : (Hash(seed, step, salt * 1000 + i) * 2f - 1f) * amp;
            _pts.Add(p0 + d * (len * t) + nrm * off);
        }
    }

    /// <summary>每個折點往該處法線亂偏（鋸齒）。</summary>
    void Jitter(float amp, int seed, int step, int salt)
    {
        int n = _pts.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 tg = _pts[Mathf.Min(n - 1, i + 1)] - _pts[Mathf.Max(0, i - 1)];
            tg = tg.sqrMagnitude > 1e-8f ? tg.normalized : Vector2.right;
            Vector2 nrm = new Vector2(-tg.y, tg.x);
            _pts[i] += nrm * ((Hash(seed, step, salt * 1000 + i) * 2f - 1f) * amp);
        }
    }

    /// <summary>把 _pts 鋪成帶子：uv.x＝沿線 0~1、uv.y＝橫向 -1~1；vertex color alpha＝亮度。taper＝尾端收尖。</summary>
    void Strip(List<Vector3> v, List<Vector2> uv, List<Color> col, List<int> tri, float hw, float alpha, bool taper)
    {
        int cnt = _pts.Count;
        if (cnt < 2 || alpha <= 0.001f) return;
        int start = v.Count;
        var cc = new Color(1f, 1f, 1f, alpha);
        for (int i = 0; i < cnt; i++)
        {
            Vector2 tg = _pts[Mathf.Min(cnt - 1, i + 1)] - _pts[Mathf.Max(0, i - 1)];
            tg = tg.sqrMagnitude > 1e-8f ? tg.normalized : Vector2.right;
            Vector2 nn = new Vector2(-tg.y, tg.x);
            float t = (float)i / (cnt - 1);
            float w = hw * (taper ? (1f - t * 0.85f) : (0.55f + 0.45f * Mathf.Sin(t * Mathf.PI)));   // 繞身弧兩頭細、中間粗
            Vector2 p = _pts[i];
            v.Add(_w2l.MultiplyPoint3x4(p + nn * w)); uv.Add(new Vector2(t, 1f)); col.Add(cc);
            v.Add(_w2l.MultiplyPoint3x4(p - nn * w)); uv.Add(new Vector2(t, -1f)); col.Add(cc);
        }
        for (int i = 0; i < cnt - 1; i++)
        {
            int a = start + i * 2;
            tri.Add(a); tri.Add(a + 1); tri.Add(a + 2);
            tri.Add(a + 1); tri.Add(a + 3); tri.Add(a + 2);
        }
    }

    static void Upload(Mesh m, List<Vector3> v, List<Vector2> uv, List<Color> c, List<int> t)
    {
        m.Clear();
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetColors(c);
        m.SetTriangles(t, 0, false);
        m.RecalculateBounds();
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

    void Clear()
    {
        if (_go != null) Destroy(_go);
        _go = null; _mrF = _mrB = null;
        if (_meshF != null) { Destroy(_meshF); _meshF = null; }
        if (_meshB != null) { Destroy(_meshB); _meshB = null; }
        if (_mat != null) { Destroy(_mat); _mat = null; }
        _arcs.Clear();
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
