using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三階血統的「寵物」——一隻在地上跟著宿主走的小動物（2026-12-08，伊邪那美的白貓，表B `PetStyle` = <c>IzanamiCat</c>）。
/// 跟 <see cref="BloodlineFamiliar"/>（停在肩上會飛的隨從）是兩回事：寵物不貼在宿主身上，自己在地面走、坐、睡。
/// 見 readme/BLOODLINE.md §5b〈`PetStyle`：寵物〉。
///
/// ── 什麼時候在 ──
/// 跟其他神格特效一樣由 <c>BloodlineSystem.ApplyGodhoodFx</c> 依表B 掛上／撤下：血統是伊邪那美就一直在，
/// 換成別的血統（作弊面板、輪迴）才消失。宿主死亡、變身倒地都**不會**讓牠消失（牠會在旁邊坐下、睡著）。
/// 主角被劇情藏起來（hidePlayer）時跟著藏，重新現身時出現在宿主身後並淡入。
///
/// ── 跟隨：沿宿主走過的路 ──
/// 記錄宿主腳底走過的點（<see cref="_trail"/>），貓沿著這條路走，停在「沿路落後 FollowDist」的地方——
/// 宿主不能穿牆，所以貓也不會穿牆；不必查可走層。路線打結時（宿主繞回貓身邊）直接抄近路。
/// 落後太遠（換地圖、傳送、被卡住）⇒ 直接出現在宿主身後。
///
/// ── 休息 ──
/// 停著 SitMin～SitMax 秒 → 坐下（sitDown）→ 坐著（sitIdle，會舔爪子）→ 再 LieMin～LieMax 秒 → 趴下（lieDown）→ 睡（sleep）。
/// 宿主走遠：坐著 ⇒ sitDown 倒播站起來；睡著 ⇒ lieDown 倒播到 WakeLieFrame、接 wakeUp 從 WakeUpFrame 播到完（伸懶腰站起來）。
/// 動作播到一半被打斷就從那一幀倒回去，不會跳。
///
/// ── 大小與定位 ──
/// 大小以**人類角色高**（<c>PlayerController.CharacterWorldHeight</c>，不乘 BodyScale）為準：idle 第一幀可見高 ＝ 角色高 × Size。
/// 每個動作另乘 ClipScale（AutoSprite 各動作畫的貓大小不一）。貼地點＝各動作第一幀的可見底緣、水平＝畫布中心。
/// 排序跟宿主同一套 Y 排序（<see cref="YSortByFeet"/>：用「腳底 → 宿主排序基準」的同一段位移），所以跟宿主、地上物都正確交錯。
///
/// ⚠ 獨立 GameObject、不是玩家子物件（同 BloodlineFamiliar：子物件會被角色 localScale 二次影響）。
/// </summary>
[DisallowMultipleComponent]
public class BloodlinePet : MonoBehaviour
{
    public enum Clip { Idle = 0, Walk = 1, Run = 2, SitDown = 3, SitIdle = 4, LieDown = 5, Sleep = 6, WakeUp = 7 }
    static readonly string[] ClipNames = { "idle", "walk", "run", "sitDown", "sitIdle", "lieDown", "sleep", "wakeUp" };

    enum Mode { Idle, Walk, Run, SitDown, Sit, StandUp, LieDown, Sleep, WakeLie, WakeUp }

    const float SampleStep = 0.05f;   // 宿主每走多遠記一個路徑點（× 角色高）
    const int MaxTrail = 600;
    const float ShortcutRange = 0.35f; // 路線打結時，往後找比較近的點的距離門檻（× 角色高）
    const int ShortcutLook = 60;
    const float CatchUpGain = 2.5f;   // 每落後 1 單位多跑多快（1/秒）
    const float Accel = 6f;           // 加減速（× 角色高／秒²）

    string _style;
    PetDef _def;
    bool _built;

    PlayerController _pc;
    SpriteRenderer _hostSr;
    YSortByFeet _hostSort;

    GameObject _go, _shadowGo;
    SpriteRenderer _sr, _shadowSr;
    readonly Sprite[][] _clips = new Sprite[8][];
    readonly float[] _ground = new float[8];   // 各動作第一幀可見底緣（世界單位 @ tileSize 1，相對畫布中心，往下為負）
    readonly float[] _visW = new float[8];     // 各動作第一幀可見寬
    readonly float[] _visCx = new float[8];    // 各動作第一幀可見框中心 X（相對畫布中心）
    float _idleVisH = 0.5f;

    readonly List<Vector2> _trail = new List<Vector2>(MaxTrail);
    int _wp;                     // 下一個要走去的路徑點
    Vector2 _pos;                // 貓的腳底（世界）
    bool _placed;
    Vector2 _lastHostFeet;
    float _hostSpeed;            // 宿主目前速度（世界單位／秒，平滑過）
    float _speed;                // 貓目前速度（世界單位／秒）
    bool _faceRight = true;

    Mode _mode = Mode.Idle;
    Clip _clip;
    float _frame;                // 目前幀（浮點，播放用）
    float _restT, _restLimit;
    float _alpha;
    bool _wasHidden;

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
        _hostSort = GetComponent<YSortByFeet>();
    }

    /// <summary>設定樣式（PetTable 的 Key）；留空 = 關掉這一層。重複傳同樣的值不會重建（貓不會因為重套血統而跳回原位）。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _style = null; Clear(); return; }
        if (style == _style && _built) return;
        Clear();
        _style = style;
        Build();
    }

    void Build()
    {
        _built = true;
        if (!PetTable.Instance.TryGetDef(_style, out _def))
        {
            Debug.LogWarning($"[BloodlinePet] PetTable 找不到「{_style}」，寵物不顯示。");
            _def = null;
            return;
        }
        var lib = PlayerSpriteLibrary.Instance;
        for (int i = 0; i < ClipNames.Length; i++)
        {
            _clips[i] = lib.GetFrames(_def.Folder, ClipNames[i], 1f, 1f);
            if (lib.TryGetVisibleBox(_def.Folder, ClipNames[i], out var size, out var off) && size.y > 0.001f)
            {
                _ground[i] = off.y - size.y * 0.5f;
                _visW[i] = size.x;
                _visCx[i] = off.x;
            }
        }
        if (_clips[(int)Clip.Idle] == null || _clips[(int)Clip.Idle].Length == 0)
        {
            Debug.LogWarning($"[BloodlinePet] 「{_def.Folder}/idle」沒有圖（序列圖放了嗎？跑過 Sync Map Assets 嗎？），寵物不顯示。");
            _def = null;
            return;
        }
        if (lib.TryGetVisibleBox(_def.Folder, "idle", out var isz, out _) && isz.y > 0.001f) _idleVisH = isz.y;
        // 缺的動作退回能用的（缺圖時動作會跳，但不會壞）
        for (int i = 1; i < _clips.Length; i++)
        {
            if (_clips[i] != null && _clips[i].Length > 0) continue;
            int fb = i == (int)Clip.Run ? (int)Clip.Walk : i == (int)Clip.Sleep ? (int)Clip.SitIdle : 0;
            if (_clips[fb] == null || _clips[fb].Length == 0) fb = 0;
            _clips[i] = _clips[fb];
            _ground[i] = _ground[fb]; _visW[i] = _visW[fb]; _visCx[i] = _visCx[fb];
            Debug.LogWarning($"[BloodlinePet] 「{_def.Folder}/{ClipNames[i]}」沒有圖，先用 {ClipNames[fb]} 代替。");
        }

        _go = new GameObject("BloodlinePet_" + _style);
        _go.transform.SetParent(transform.parent, false);
        _sr = _go.AddComponent<SpriteRenderer>();
        _shadowGo = new GameObject("BloodlinePet_" + _style + "_Shadow");
        _shadowGo.transform.SetParent(transform.parent, false);
        _shadowSr = _shadowGo.AddComponent<SpriteRenderer>();
        _shadowSr.sprite = ShadowSprite();
        if (_hostSr != null)
        {
            _sr.sortingLayerID = _hostSr.sortingLayerID;
            _sr.sharedMaterial = _hostSr.sharedMaterial;   // 跟宿主同一個材質（同樣吃場景的角色光照／融合）
            _shadowSr.sortingLayerID = _hostSr.sortingLayerID;
        }
        _sr.enabled = false;
        _shadowSr.enabled = false;
        _placed = false;
    }

    // ───────────────────────────── 每幀 ─────────────────────────────

    void LateUpdate()
    {
        if (_style == null || _def == null || _sr == null) return;
        if (_pc == null || _hostSr == null) return;
        if (_hostSort == null) _hostSort = GetComponent<YSortByFeet>();

        if (Dipan.Cutscene.PlayerVisibility.IsHidden)
        {
            _sr.enabled = false;
            _shadowSr.enabled = false;
            _wasHidden = true;
            return;
        }

        float dt = Time.deltaTime;
        float h = Mathf.Max(0.1f, _pc.CharacterWorldHeight);
        Vector2 host = _pc.FeetWorldPos;
        bool hostRight = _hostSr.flipX != _pc.SpriteSourceFacesRight;

        // 第一次、藏起來後重新現身、宿主瞬間移動（換圖／傳送）⇒ 直接出現在宿主身後
        bool jumped = _placed && (host - _lastHostFeet).sqrMagnitude > (_def.TeleportDist * h) * (_def.TeleportDist * h);
        if (!_placed || _wasHidden || jumped) Respawn(host, hostRight, h);
        _wasHidden = false;

        // 宿主速度（只拿來讓跑步追得上）
        if (dt > 0.0001f)
        {
            float v = (host - _lastHostFeet).magnitude / dt;
            _hostSpeed = Mathf.Lerp(_hostSpeed, v, 1f - Mathf.Exp(-dt * 8f));
        }
        _lastHostFeet = host;

        RecordTrail(host, h);
        float remain = PathLength(host);
        if (remain > _def.TeleportDist * h) { Respawn(host, hostRight, h); remain = PathLength(host); }
        bool wantMove = remain > _def.StartDist * h;

        switch (_mode)
        {
            case Mode.Idle:
                Play(Clip.Idle, _def.Fps, dt, true);
                if (wantMove) { _mode = remain > _def.RunDist * h ? Mode.Run : Mode.Walk; _speed = 0f; break; }
                FaceToward(host.x);
                _restT += dt;
                if (_restT >= _restLimit) StartClip(Mode.SitDown, Clip.SitDown, 0f);
                break;

            case Mode.Walk:
            case Mode.Run:
            {
                // 速度＝宿主速度＋落後量的追趕（落後越多跑越快），上限＝RunSpeed 與宿主速度×CatchUpMul 取大；加減速平滑。
                // 宿主一直在走時貓就用差不多的速度跟著（不會走走停停）；宿主停下、貓追到 FollowDist 才停。
                float gap = remain - _def.FollowDist * h;
                float cap = Mathf.Max(_def.RunSpeed * h, _hostSpeed * _def.CatchUpMul);
                float want = Mathf.Clamp(_hostSpeed + Mathf.Max(0f, gap) * CatchUpGain, 0f, cap);
                if (_hostSpeed < 0.05f * h) want = Mathf.Max(want, Mathf.Min(_def.WalkSpeed * h, cap));   // 宿主停了：至少用走的走完最後一段
                _speed = Mathf.MoveTowards(_speed, want, Accel * h * dt);
                Vector2 before = _pos;
                MoveAlong(host, _speed * dt, Mathf.Max(0f, gap), h);
                float dx = _pos.x - before.x;
                if (Mathf.Abs(dx) > 0.0005f) _faceRight = dx > 0f;
                // 動作依實際速度選（有遲滯），播放速度跟著速度微調，減少滑步
                float walkV = Mathf.Max(0.01f, _def.WalkSpeed * h);
                if (_mode == Mode.Walk && (_speed > walkV * 2f || gap > (_def.RunDist - _def.FollowDist) * h)) _mode = Mode.Run;
                else if (_mode == Mode.Run && _speed < walkV * 1.5f && gap < (_def.RunDist - _def.FollowDist) * h * 0.6f) _mode = Mode.Walk;
                if (_mode == Mode.Run)
                    Play(Clip.Run, _def.RunFps * Mathf.Clamp(_speed / Mathf.Max(0.01f, _def.RunSpeed * h), 0.6f, 1.5f), dt, true);
                else
                    Play(Clip.Walk, _def.Fps * Mathf.Clamp(_speed / walkV, 0.5f, 1.6f), dt, true);
                if (PathLength(host) <= _def.FollowDist * h + 0.001f && _hostSpeed < 0.05f * h) EnterIdle();
                break;
            }

            case Mode.SitDown:
                if (wantMove) { _mode = Mode.StandUp; break; }   // 坐到一半就要走：從這一幀倒回去
                if (PlayOnce(_def.TransitionFps, dt)) { StartClip(Mode.Sit, Clip.SitIdle, 0f); _restT = 0f; _restLimit = Random.Range(_def.LieMin, _def.LieMax); }
                break;

            case Mode.Sit:
                if (wantMove) { StartClip(Mode.StandUp, Clip.SitDown, LastFrame(Clip.SitDown)); break; }
                Play(Clip.SitIdle, _def.Fps, dt, true);
                _restT += dt;
                if (_restT >= _restLimit) StartClip(Mode.LieDown, Clip.LieDown, 0f);
                break;

            case Mode.StandUp:
                if (PlayBackTo(_def.TransitionFps, dt, 0)) EnterIdle();
                break;

            case Mode.LieDown:
                if (wantMove) { BeginWake(); break; }
                if (PlayOnce(_def.TransitionFps, dt)) StartClip(Mode.Sleep, Clip.Sleep, 0f);
                break;

            case Mode.Sleep:
                if (wantMove) { _clip = Clip.LieDown; _frame = LastFrame(Clip.LieDown); BeginWake(); break; }
                Play(Clip.Sleep, _def.Fps, dt, true);
                break;

            case Mode.WakeLie:
                if (PlayBackTo(_def.TransitionFps, dt, _wakeLieTarget))
                    StartClip(Mode.WakeUp, Clip.WakeUp, _wakeLieTarget == 0 ? 0f : Mathf.Min(_def.WakeUpFrame, LastFrame(Clip.WakeUp)));
                break;

            case Mode.WakeUp:
                if (PlayOnce(_def.TransitionFps, dt)) EnterIdle();
                break;
        }

        Render(h);
    }

    int _wakeLieTarget;

    /// <summary>從 lieDown 的目前幀醒來：還沒趴到 WakeLieFrame ⇒ 倒回第 1 幀（坐姿）接 wakeUp 從頭；趴過了 ⇒ 倒到 WakeLieFrame 接 wakeUp 的 WakeUpFrame。</summary>
    void BeginWake()
    {
        _wakeLieTarget = Mathf.Min(_def.WakeLieFrame, LastFrame(Clip.LieDown));
        if (Mathf.FloorToInt(_frame) < _wakeLieTarget) _wakeLieTarget = 0;
        _mode = Mode.WakeLie;
        _clip = Clip.LieDown;
    }

    void EnterIdle()
    {
        _mode = Mode.Idle;
        if (_clip != Clip.Idle) { _clip = Clip.Idle; _frame = 0f; }
        _restT = 0f;
        _restLimit = Random.Range(_def.SitMin, _def.SitMax);
    }

    void Respawn(Vector2 host, bool hostRight, float h)
    {
        _pos = host + new Vector2((hostRight ? -1f : 1f) * _def.FollowDist * h, 0f);
        _faceRight = hostRight;
        _trail.Clear();
        _wp = 0;
        _lastHostFeet = host;
        _hostSpeed = 0f;
        _placed = true;
        _alpha = 0f;
        _clip = Clip.Idle; _frame = 0f;
        EnterIdle();
    }

    // ───────────────────────────── 路徑 ─────────────────────────────

    void RecordTrail(Vector2 host, float h)
    {
        Vector2 last = _trail.Count > 0 ? _trail[_trail.Count - 1] : _pos;
        if ((host - last).sqrMagnitude < (SampleStep * h) * (SampleStep * h)) return;
        _trail.Add(host);
        if (_trail.Count > MaxTrail)
        {
            int cut = _trail.Count - MaxTrail;
            _trail.RemoveRange(0, cut);
            _wp = Mathf.Max(0, _wp - cut);
        }
    }

    /// <summary>貓沿路徑走到宿主腳底的長度。</summary>
    float PathLength(Vector2 host)
    {
        if (_wp >= _trail.Count) return Vector2.Distance(_pos, host);
        float len = Vector2.Distance(_pos, _trail[_wp]);
        for (int i = _wp; i < _trail.Count - 1; i++) len += Vector2.Distance(_trail[i], _trail[i + 1]);
        len += Vector2.Distance(_trail[_trail.Count - 1], host);
        // 宿主繞回貓身邊（路線打結）：直線比路徑短很多就抄近路，丟掉中間那段
        float straight = Vector2.Distance(_pos, host);
        if (straight <= _def.FollowDist * _pc.CharacterWorldHeight && len > straight * 1.5f)
        {
            _trail.Clear();
            _wp = 0;
            return straight;
        }
        return len;
    }

    void MoveAlong(Vector2 host, float step, float maxStep, float h)
    {
        step = Mathf.Min(step, maxStep);
        // 路線打結：前面有比目前目標點更近的點就跳過去
        if (_wp < _trail.Count)
        {
            float best = Vector2.Distance(_pos, _trail[_wp]);
            int end = Mathf.Min(_trail.Count, _wp + ShortcutLook);
            for (int i = _wp + 1; i < end; i++)
            {
                float d = Vector2.Distance(_pos, _trail[i]);
                if (d < best && d < ShortcutRange * h) { best = d; _wp = i; }
            }
        }
        while (step > 0.00001f)
        {
            Vector2 target = _wp < _trail.Count ? _trail[_wp] : host;
            Vector2 delta = target - _pos;
            float d = delta.magnitude;
            if (d <= step)
            {
                _pos = target;
                step -= d;
                if (_wp < _trail.Count) _wp++;
                else break;
            }
            else
            {
                _pos += delta / d * step;
                step = 0f;
            }
        }
        if (_wp > 64) { _trail.RemoveRange(0, _wp); _wp = 0; }
    }

    void FaceToward(float x)
    {
        if (Mathf.Abs(x - _pos.x) > 0.05f) _faceRight = x > _pos.x;
    }

    // ───────────────────────────── 播放 ─────────────────────────────

    int ClipLen(Clip c) => _clips[(int)c] != null ? _clips[(int)c].Length : 0;
    int LastFrame(Clip c) => Mathf.Max(0, ClipLen(c) - 1);

    void StartClip(Mode m, Clip c, float frame)
    {
        _mode = m;
        _clip = c;
        _frame = frame;
    }

    /// <summary>循環播。換動作時從第 1 幀開始。</summary>
    void Play(Clip c, float fps, float dt, bool loop)
    {
        if (_clip != c) { _clip = c; _frame = 0f; }
        int n = Mathf.Max(1, ClipLen(c));
        _frame += fps * dt;
        if (loop) _frame %= n; else _frame = Mathf.Min(_frame, n - 1);
    }

    /// <summary>往後播到最後一幀；播完（最後一幀也停滿一格）回 true。</summary>
    bool PlayOnce(float fps, float dt)
    {
        int n = Mathf.Max(1, ClipLen(_clip));
        _frame += fps * dt;
        if (_frame >= n) { _frame = n - 1; return true; }
        return false;
    }

    /// <summary>倒著播到第 <paramref name="to"/> 幀；到了回 true。</summary>
    bool PlayBackTo(float fps, float dt, int to)
    {
        _frame -= fps * dt;
        if (_frame <= to) { _frame = to; return true; }
        return false;
    }

    // ───────────────────────────── 繪製 ─────────────────────────────

    void Render(float h)
    {
        int ci = (int)_clip;
        var arr = _clips[ci];
        if (arr == null || arr.Length == 0) return;
        var sp = arr[Mathf.Clamp(Mathf.FloorToInt(_frame), 0, arr.Length - 1)];
        if (sp != null && _sr.sprite != sp) _sr.sprite = sp;

        float k = h * _def.Size / Mathf.Max(0.001f, _idleVisH) * _def.ClipScale[ci];
        _sr.flipX = !_faceRight;   // 來源圖朝右
        _go.transform.localScale = new Vector3(k, k, 1f);
        // sprite 的 pivot 是畫布中心（tileSize 1、bodyScale 1）；把「可見底緣」放到 _pos
        float pivotFix = sp != null && sp.pixelsPerUnit > 0.0001f ? (sp.pivot.y - sp.rect.height * 0.5f) / sp.pixelsPerUnit : 0f;
        _go.transform.position = new Vector3(_pos.x, _pos.y - (_ground[ci] + pivotFix) * k, _go.transform.position.z);

        // 排序：跟宿主同一套（宿主用 transform.y＋FeetYOffset，比腳底高一段；貓用同一段位移，兩者等於比腳底）
        float hostBase = _pc.transform.position.y + (_hostSort != null ? _hostSort.FeetYOffset : 0f);
        float sortY = _pos.y + (hostBase - _pc.FeetWorldPos.y);
        int order = MapDepthSort.Order(sortY, 0);
        _sr.sortingOrder = order;
        _shadowSr.sortingOrder = order - 1;

        _alpha = Mathf.Min(1f, _alpha + Time.deltaTime / _def.AppearTime);
        _sr.color = new Color(1f, 1f, 1f, _alpha);
        _sr.enabled = true;

        // 腳下影子：該動作可見寬 × ShadowWidth，扁橢圓
        float w = Mathf.Max(0.05f, _visW[ci] * k * _def.ShadowWidth);
        float cx = _visCx[ci] * k * (_faceRight ? 1f : -1f);
        _shadowGo.transform.position = new Vector3(_pos.x + cx, _pos.y, _shadowGo.transform.position.z);
        _shadowGo.transform.localScale = new Vector3(w, w * 0.3f, 1f);
        _shadowSr.color = new Color(0f, 0f, 0f, 0.3f * _alpha);
        _shadowSr.enabled = true;
    }

    static Sprite _shadowSprite;
    /// <summary>柔邊圓（64×64、PPU 64 ⇒ 1 世界單位寬），程式生成、全部寵物共用。</summary>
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
                float a = Mathf.Clamp01((1f - r) / 0.45f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        _shadowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        return _shadowSprite;
    }

    // ───────────────────────────── 清理 ─────────────────────────────

    void Clear()
    {
        if (_go != null) Destroy(_go);
        if (_shadowGo != null) Destroy(_shadowGo);
        _go = null; _shadowGo = null;
        _sr = null; _shadowSr = null;
        for (int i = 0; i < _clips.Length; i++) _clips[i] = null;
        _def = null;
        _built = false;
        _placed = false;
        _trail.Clear();
        _wp = 0;
    }

    void OnDisable()
    {
        if (_go != null) _go.SetActive(false);
        if (_shadowGo != null) _shadowGo.SetActive(false);
    }
    void OnEnable()
    {
        if (_go != null) _go.SetActive(true);
        if (_shadowGo != null) _shadowGo.SetActive(true);
    }
    void OnDestroy()
    {
        if (_go != null) Destroy(_go);
        if (_shadowGo != null) Destroy(_shadowGo);
    }
}
