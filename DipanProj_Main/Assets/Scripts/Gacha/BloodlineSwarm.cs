using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第三階血統的「蟲龍捲」（2026-12-30，蟲族重製）——**站定不動幾秒後**演一次（約 9 秒）：
/// 四種異形蟲從土裡鑽出、四面八方爬向蟲皇 → 到腳邊起飛，沿三條螺旋帶盤升，前後兩層把他整個包住 →
/// 由頂端往下一隻隻脫隊，同種的匯成一股飛走，重新露出蟲皇。之後還站著就每 <see cref="IntervalMin"/>～<see cref="IntervalMax"/> 秒再演一次。
/// 一走路／攻擊／過場，蟲群立刻往外飛散（留在原地散，不跟著人跑），下次站定重新計時；倒下或被藏起來就立刻收掉。
/// 只是外觀、不打怪。目前只有蟲族第三階 蟲皇（表B `SwarmStyle` = <c>SwarmTornado</c>）；取代原本打中怪物時的綠色咬擊（`HitVfxId` 40）。
/// 見 readme/BLOODLINE.md §5b〈`SwarmStyle`：蟲龍捲〉。
///
/// 每隻蟲在哪、朝哪、第幾格由 <see cref="BloodlineSwarmSim"/> 算（每場都重抽，不會每次一樣），這裡只管觸發、載圖、上傳網格。
/// 每幀五次繪製：地板受光、土洞與影子、角色後面的蟲、角色受光、角色前面的蟲。不演的時候什麼都不算。
///
/// ・獨立物件（parent＝玩家的父節點），大小用 <c>ScaledCharacterHeight</c>（PROBLEMS E14）；位置問影子（<see cref="BlobShadow.TryGetGroundSpot"/>）。
/// ・全部用自己累加的時間，暫停凍住。沒有鏡頭震動。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineSwarm : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineSwarm";
    const string TexDir = "VfxEffects/BloodlineSwarm/";
    const int GroundOrder = 8;   // MapDepthSort 配置表的「地面特效」層
    const int PathsPerFrame = 24;   // 等待時每幀先算幾隻的爬行路線（全部約 37 幀）

    [Header("什麼時候演（秒）")]
    /// <summary>站定（畫面在播 idle）多久才演第一次。</summary>
    public float IdleDelay = 3f;
    /// <summary>一直站著時，演完到下一次的間隔。</summary>
    public float IntervalMin = 8f;
    public float IntervalMax = 12f;

    [Header("亮度")]
    /// <summary>橘光照在地板與角色身上的強度（0＝不照）。</summary>
    public float LightGain = 1f;

    static readonly int IdSwarm = Shader.PropertyToID("_Swarm"), IdLight = Shader.PropertyToID("_Light");

    static BloodlineSwarmSim.Frame[][] _frames;
    static Texture2D _atlas;
    static int _users;      // 幾個元件在用貼圖：最後一個關掉時才卸載
    static Sprite _quad;

    /// <summary>停止 Play 時歸零（專案關掉 Domain Reload，static 會殘留；由 PlayModeStaticReset 呼叫）。</summary>
    public static void ResetForPlayMode() { _frames = null; _atlas = null; _users = 0; }

    /// <summary>一張每幀重填的網格（噬界蟲潮 <see cref="SwarmTideField"/> 也用）。</summary>
    public sealed class Sheet
    {
        public Mesh mesh;
        public MeshRenderer mr;
        BloodlineSwarmSim.Quads _q;

        public Sheet(Transform root, string name, BloodlineSwarmSim.Quads q, Material mat)
        {
            _q = q;
            mesh = new Mesh { name = "BloodlineSwarm." + name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(q.v.Length,   // 緩衝開到最大、之後只改內容與要畫幾個
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
            var ix = new ushort[q.Max * 6];
            for (int i = 0, v = 0; i < ix.Length; i += 6, v += 4)
            {
                ix[i] = (ushort)v; ix[i + 1] = (ushort)(v + 1); ix[i + 2] = (ushort)(v + 2);
                ix[i + 3] = (ushort)v; ix[i + 4] = (ushort)(v + 2); ix[i + 5] = (ushort)(v + 3);
            }
            mesh.SetIndexBufferParams(ix.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(ix, 0, 0, ix.Length, NoCheck);
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.enabled = false;
        }

        const MeshUpdateFlags NoCheck = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;

        /// <summary>把這一幀的方片送上去；沒東西就不畫。</summary>
        public bool Upload()
        {
            if (_q.count == 0) { mr.enabled = false; return false; }
            int n = _q.count * 4;
            var box = new Bounds(Vector3.zero, new Vector3(5000f, 5000f, 10f));
            mesh.SetVertexBufferData(_q.v, 0, 0, n, 0, NoCheck);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, _q.count * 6) { firstVertex = 0, vertexCount = n, bounds = box }, NoCheck);
            mesh.bounds = box;
            return true;
        }
    }

    PlayerController _pc;
    PlayerAnimator _anim;
    BlobShadow _shadow;
    SpriteRenderer _hostSr;

    string _styleName;
    bool _built, _using;
    GameObject _root;
    BloodlineSwarmSim _sim;
    Material _mat, _floorMat, _bodyMat;
    Sheet _ground, _back, _front;
    SpriteRenderer _floor, _body;
    ResourceRequest _loading;

    float _idle, _wait;
    bool _playing, _scattering;
    float _H = 2f;
    Vector2 _foot;

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _shadow = GetComponent<BlobShadow>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重建。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _styleName = null; Clear(); return; }
        if (style == _styleName && _built) return;
        if (style != "SwarmTornado")
        {
            Debug.LogWarning($"[BloodlineSwarm] 不認得的 SwarmStyle「{style}」（可用：SwarmTornado），蟲龍捲不顯示。");
            _styleName = null; Clear(); return;
        }
        Clear();
        _styleName = style;
        Build();
    }

    // ───────────────────────── 建立／載入 ─────────────────────────

    void Build()
    {
        if (_built) return;
        _built = true;

        var sh = Resources.Load<Shader>(ShaderPath);   // 專案慣例：Shader.Find 打包後容易是 null
        if (sh == null) { Debug.LogWarning($"[BloodlineSwarm] 找不到 Resources/{ShaderPath}，蟲龍捲不顯示。"); return; }
        if (!LoadFrames()) return;

        _using = true;
        _users++;
        if (_atlas == null) _loading = Resources.LoadAsync<Texture2D>(TexDir + "swarm_atlas");   // 背景載入（變身那一下不卡）；載好之前只是不演

        if (_quad == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _quad = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);   // 1×1 世界單位
        }

        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineFireDragon：子物件會被角色 localScale／flipX 二次影響）。
        _root = new GameObject("BloodlineSwarm");
        _root.transform.SetParent(transform.parent, false);
        _mat = NewMat(sh, 0, BlendMode.One, BlendMode.OneMinusSrcAlpha);
        _floorMat = NewMat(sh, 1, BlendMode.DstColor, BlendMode.OneMinusSrcAlpha);
        _floorMat.renderQueue = (int)RenderQueue.Transparent - 1;   // 跟土洞同一個排序層，要先畫
        _bodyMat = NewMat(sh, 2, BlendMode.One, BlendMode.OneMinusSrcAlpha);

        _sim = new BloodlineSwarmSim { Frames = _frames };
        _sim.Prepare(Seed());
        _floor = NewSprite("FloorLight", _floorMat);
        _ground = new Sheet(_root.transform, "Ground", _sim.Ground, _mat);
        _back = new Sheet(_root.transform, "SwarmBack", _sim.Back, _mat);
        _body = NewSprite("BodyLight", _bodyMat);
        _front = new Sheet(_root.transform, "SwarmFront", _sim.Front, _mat);

        _idle = 0f;
        _wait = IdleDelay;
        Stop();
    }

    static uint Seed() => (uint)System.Environment.TickCount * 2654435761u;   // 不用 UnityEngine.Random：純外觀，別動到遊戲共用的亂數序列

    public static Material NewMat(Shader sh, int mode, BlendMode src, BlendMode dst)
    {
        var m = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        m.SetFloat("_Mode", mode);
        m.SetFloat("_SrcBlend", (float)src);
        m.SetFloat("_DstBlend", (float)dst);
        return m;
    }

    SpriteRenderer NewSprite(string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_root.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _quad;
        sr.sharedMaterial = mat;
        sr.enabled = false;
        return sr;
    }

    /// <summary>讀圖格表（只讀一次、所有元件共用）。</summary>
    static bool LoadFrames()
    {
        if (_frames != null) return true;
        var ta = Resources.Load<TextAsset>(TexDir + "frames");
        _frames = ta != null ? ParseFrames(ta.text) : null;
        if (_frames == null) Debug.LogWarning($"[BloodlineSwarm] Resources/{TexDir}frames.txt 不存在或缺格，蟲龍捲不顯示。");
        return _frames != null;
    }

    /// <summary>frames.txt → [蟲][格]（0~3 側飛、4~15 爬行、16~18 俯視飛）；缺格回 null。</summary>
    public static BloodlineSwarmSim.Frame[][] ParseFrames(string text)
    {
        var fr = new BloodlineSwarmSim.Frame[4][];
        for (int i = 0; i < 4; i++) fr[i] = new BloodlineSwarmSim.Frame[19];
        int got = 0;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var c = line.Split(',');
            if (c.Length < 13) continue;
            float F(int i) => float.Parse(c[i], CultureInfo.InvariantCulture);
            // 蟲,種類(S側飛4/W爬行12/T俯視飛3),格,圖集 x,y,w,h（像素、y 由上往下）,左,上,寬,高（蟲座標）,圖集寬,圖集高
            int f = (int)F(2) + (c[1] == "S" ? 0 : c[1] == "W" ? 4 : 16);
            float tw = F(11), th = F(12);
            fr[(int)F(0)][f] = new BloodlineSwarmSim.Frame
            {
                uv = new Vector4(F(3) / tw, 1f - F(4) / th, F(5) / tw, -F(6) / th),
                rect = new Vector4(F(7), F(8), F(9), F(10)),
            };
            got++;
        }
        return got == 76 ? fr : null;
    }

    /// <summary>借用圖集與圖格表（噬界蟲潮用；同步載入）。用完呼叫 <see cref="ReleaseAtlas"/>。缺檔回 null。</summary>
    public static Texture2D AcquireAtlas(out BloodlineSwarmSim.Frame[][] frames)
    {
        frames = null;
        if (!LoadFrames()) return null;
        if (_atlas == null) _atlas = Resources.Load<Texture2D>(TexDir + "swarm_atlas");
        if (_atlas == null) { Debug.LogWarning($"[BloodlineSwarm] 找不到 Resources/{TexDir}swarm_atlas。"); return null; }
        _users++;
        frames = _frames;
        return _atlas;
    }

    /// <summary>還圖集；沒有人用了就卸載。</summary>
    public static void ReleaseAtlas()
    {
        if (--_users > 0) return;
        _users = 0;
        if (_atlas != null) Resources.UnloadAsset(_atlas);
        _atlas = null;
    }

    bool TextureReady()
    {
        if (_atlas == null)
        {
            if (_loading == null || !_loading.isDone) return false;
            _atlas = _loading.asset as Texture2D;
            _loading = null;
            if (_atlas == null) { Debug.LogWarning($"[BloodlineSwarm] 找不到 Resources/{TexDir}swarm_atlas。"); return false; }
        }
        if (_mat.mainTexture != _atlas) _mat.mainTexture = _atlas;
        return true;
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_styleName == null) return;
        if (!_built) { Build(); return; }
        if (_root == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        bool visible = !Dipan.Cutscene.PlayerVisibility.IsHidden
                       && (_anim == null || _anim.BodyFxVisible)
                       && (_hostSr == null || _hostSr.enabled);
        if (!visible)   // 倒下／被藏起來：立刻收掉
        {
            _idle = 0f;
            _wait = IdleDelay;
            if (_playing) Stop();
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：維持上一幀的樣子（凍住）

        bool still = (_anim == null || _anim.CurrentAnimState == PlayerAnimator.State.Idle)
                     && !Dipan.Cutscene.CutsceneDirector.IsPlaying;
        if (still) _idle += dt;
        else
        {
            _idle = 0f;
            _wait = IdleDelay;
            if (_playing && !_scattering) { _scattering = true; _sim.Scatter(); }   // 被打斷：蟲群立刻四散
        }

        if (!_playing)
        {
            _sim.PrepareStep(PathsPerFrame);
            if (!still || _idle < _wait || !TextureReady()) return;
            _playing = true;
            _scattering = false;
            _sim.Begin();
        }

        _sim.Step(Mathf.Min(dt, 0.1f));
        if (_sim.Done)
        {
            Stop();
            _idle = 0f;
            if (still) _wait = Random.Range(Mathf.Min(IntervalMin, IntervalMax), Mathf.Max(IntervalMin, IntervalMax));
            return;
        }

        if (!_scattering)   // 被打斷後留在原地散
        {
            _H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
            _foot = GroundSpot();
        }
        Draw();
    }

    void Stop()
    {
        _playing = _scattering = false;
        if (_root == null) return;
        _floor.enabled = _body.enabled = _ground.mr.enabled = _back.mr.enabled = _front.mr.enabled = false;
        _sim.Prepare(Seed());   // 下一場重抽；爬行路線在等待時分幀算
    }

    void Draw()
    {
        _sim.Build();
        var swarm = new Vector4(_sim.T, _sim.Spin, _sim.HazeTop, _sim.Pulse);
        var light = new Vector4(_sim.Live, _sim.Live * _sim.Pulse * LightGain, 0f, 0f);
        _mat.SetVector(IdSwarm, swarm);
        _floorMat.SetVector(IdLight, light);
        _bodyMat.SetVector(IdLight, light);

        // 內部長度＝身高 1 ⇒ 根節點放在腳底、縮放成身高（抵銷父節點縮放）
        var t = _root.transform;
        Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
        t.position = new Vector3(_foot.x, _foot.y, 0f);
        t.rotation = Quaternion.identity;
        t.localScale = new Vector3(_H / Safe(ps.x), _H / Safe(ps.y), 1f);

        int order = _hostSr != null ? _hostSr.sortingOrder : 0;
        if (_sim.Live > 0.001f)
        {
            _floor.transform.localScale = new Vector3(4.4f, 1.9f, 1f);
            Show(_floor, GroundOrder);
        }
        else _floor.enabled = false;
        if (_ground.Upload()) Show(_ground.mr, GroundOrder);
        if (_back.Upload()) Show(_back.mr, order - 1);
        if (_front.Upload()) Show(_front.mr, order + 2);

        // 角色受光：同一張圖、同一個位置再疊一次。被打斷後人已經跑開，就不照了
        if (_hostSr != null && _hostSr.sprite != null && !_scattering && _sim.Live > 0.001f)
        {
            _body.sprite = _hostSr.sprite;
            _body.flipX = _hostSr.flipX;
            _body.flipY = _hostSr.flipY;
            Vector3 sc = _hostSr.transform.lossyScale, rs = t.lossyScale;
            _body.transform.SetPositionAndRotation(_hostSr.transform.position, _hostSr.transform.rotation);
            _body.transform.localScale = new Vector3(sc.x / Safe(rs.x), sc.y / Safe(rs.y), 1f);
            Show(_body, order + 1);
        }
        else _body.enabled = false;
    }

    static float Safe(float v) => Mathf.Abs(v) > 1e-5f ? v : 1f;

    void Show(Renderer r, int order)
    {
        if (_hostSr != null) r.sortingLayerID = _hostSr.sortingLayerID;
        r.sortingOrder = order;
        r.enabled = true;
    }

    /// <summary>腳下那一點：問影子（逐動作定版的錨點），拿不到才退回 FeetWorldPos。</summary>
    Vector2 GroundSpot()
    {
        if (_shadow == null) _shadow = GetComponent<BlobShadow>();
        if (_shadow != null && _shadow.TryGetGroundSpot(out var c, out _)) return c;
        return _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;
    }

    void Clear()
    {
        foreach (var s in new[] { _ground, _back, _front }) if (s != null && s.mesh != null) Destroy(s.mesh);
        foreach (var m in new[] { _mat, _floorMat, _bodyMat }) if (m != null) Destroy(m);
        if (_root != null) Destroy(_root);
        _root = null;
        _ground = _back = _front = null;
        _mat = _floorMat = _bodyMat = null;
        _floor = _body = null;
        _sim = null;
        _loading = null;
        if (_using)
        {
            _using = false;
            ReleaseAtlas();
        }
        _playing = _scattering = false;
        _idle = 0f;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
