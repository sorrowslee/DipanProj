using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三階血統的「夾縫閃爍」（2026-12-07，維達爾）——每隔 20～30 秒（同克蘇魯觸手），身體像收訊不良的電視：
/// 切成 16 條等寬水平帶，**隨機一條條消失**（不是從頭到腳）→ 只剩上下各一條 → **隨機一條條恢復**。
/// 像人卡在兩個世界的夾縫裡。只是外觀、不影響碰撞與受擊。表B `RiftStyle` 有填才掛（目前只有維達爾 152）。
/// 見 readme/BLOODLINE.md §5b〈`RiftStyle`：夾縫閃爍〉。
///
/// ── 怎麼做到的 ──
/// 消失的是**角色本身的圖**，所以做在角色共用的 <c>Custom/SpriteFlash</c> shader 裡（`_Rift*`，關掉時整段跳過）。
/// 參數一定要經 <see cref="HitReactionHandler.SetRift"/> 寫——那個 renderer 的 MaterialPropertyBlock 只有一個寫入點（整包覆蓋的老坑）。
/// 帶子照**世界高度**切（腳底＝0、身高＝1），不照貼圖切：序列圖每幀裁切不同，照 uv 切帶子會跟著動畫跳；照身高切，走路、攻擊都穩。
///
/// ── 一次表演（作者看過 numpy 預覽後定：粗細一致、走路也要演）──
/// ・0～<see cref="OutDur"/> 秒：每條帶子在這段時間裡隨機挑一個時刻消失；消失前 <see cref="Flick"/> 秒快速閃爍＋左右錯位（訊號抖動）。
/// ・停 <see cref="Hold"/> 秒：只剩兩條（上半、下半各一條隨機，免得只剩一把劍浮在空中）。
/// ・<see cref="InDur"/> 秒：隨機一條條恢復，恢復後 <see cref="Flick"/> 秒一樣閃爍錯位。
/// ・消失的帶子留零星灰白雜訊點（只長在原本有身體的地方）。
/// 預覽：TempImage/vidar_glitch/preview_glitch.py（numpy 照抄算式；改這裡要兩邊一起改）。
/// 趴下／倒地（<c>PlayerAnimator.BodyFxVisible</c>）時中止、恢復完整；時間走 Time.deltaTime（暫停時凍住）。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineRift : MonoBehaviour
{
    [Header("出現節奏（秒；比照克蘇魯觸手）")]
    public float IntervalMin = 20f;
    public float IntervalMax = 30f;
    public float FirstDelayMin = 2f;   // 變身完第一次出現的等待（短一點，看得到）
    public float FirstDelayMax = 4f;

    [Header("一次表演（秒）")]
    public float OutDur = 1.2f;        // 一條條消失
    public float Hold = 0.3f;          // 只剩兩條
    public float InDur = 1.5f;         // 一條條恢復
    public float Flick = 0.15f;        // 每條消失前／恢復後的閃爍錯位時間

    [Header("外觀")]
    public float RangeBottom = -0.04f; // 帶子覆蓋的高度範圍（× 身高，腳底＝0；頭頂上方留一點給頭髮、扛在肩上的武器）
    public float RangeTop = 1.10f;
    public float ShiftMax = 0.035f;    // 閃爍時左右錯位最大量（× 貼圖寬）
    public float NoiseAlpha = 0.18f;   // 消失帶殘留雜訊的不透明度
    public float FlickRate = 24f;      // 閃爍每秒換幾次
    public float NoiseRate = 20f;      // 殘留雜訊每秒換幾次

    const int N = HitReactionHandler.RiftBands;

    PlayerController _pc;
    PlayerAnimator _anim;
    HitReactionHandler _hit;

    string _style;
    float _wait;
    float _t = -1f;      // < 0 ＝ 沒在演
    int _seed;
    readonly bool[] _keep = new bool[N];
    readonly float[] _out = new float[N];
    readonly float[] _in = new float[N];
    readonly float[] _vis = new float[N];
    readonly float[] _shift = new float[N];

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重來。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == _style) return;
        _style = style;
        StopShow();
        if (_style != null) _wait = Random.Range(FirstDelayMin, Mathf.Max(FirstDelayMin, FirstDelayMax));
    }

    void LateUpdate()
    {
        if (_style == null) return;
        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        if (_anim != null && !_anim.BodyFxVisible)
        {
            // 趴下／倒地：中止、身體恢復完整，爬起來重新倒數（短一點）
            if (_t >= 0f) StopShow();
            _wait = Random.Range(FirstDelayMin, Mathf.Max(FirstDelayMin, FirstDelayMax));
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：維持原狀（凍住）
        if (_t < 0f)
        {
            _wait -= dt;
            if (_wait > 0f) return;
            BeginShow();
        }
        else
        {
            _t += dt;
            if (_t > OutDur + Hold + InDur)
            {
                StopShow();
                _wait = Random.Range(IntervalMin, Mathf.Max(IntervalMin, IntervalMax));
                return;
            }
        }
        Push();
    }

    void BeginShow()
    {
        _t = 0f;
        _seed = Random.Range(1, 1 << 20);
        for (int i = 0; i < N; i++)
        {
            _keep[i] = false;
            _out[i] = Random.Range(0f, Mathf.Max(0f, OutDur - Flick));
            _in[i] = Random.Range(OutDur + Hold, OutDur + Hold + Mathf.Max(0f, InDur - Flick));
        }
        // 留兩條：上半、下半各一條（帶子 0＝腳底那條）
        _keep[Random.Range(1, N / 2)] = true;
        _keep[Random.Range(N / 2, N - 1)] = true;
    }

    void StopShow()
    {
        _t = -1f;
        if (_hit == null) _hit = GetComponent<HitReactionHandler>();
        if (_hit != null) _hit.ClearRift();
    }

    void Push()
    {
        if (_hit == null) _hit = GetComponent<HitReactionHandler>();
        if (_hit == null) return;
        int fstep = Mathf.FloorToInt(_t * FlickRate);
        for (int i = 0; i < N; i++) BandState(i, fstep, out _vis[i], out _shift[i]);
        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        float feetY = _pc != null ? _pc.FeetWorldPos.y : transform.position.y;
        _hit.SetRift(feetY, H, RangeBottom, RangeTop, _vis, _shift, Mathf.Floor(_t * NoiseRate), NoiseAlpha);
    }

    void BandState(int i, int fstep, out float vis, out float shift)
    {
        vis = 1f; shift = 0f;
        if (_keep[i]) return;
        int s = _seed + i * 131;
        float t = _t;
        if (t < _out[i]) return;
        if (t < _out[i] + Flick) { Flicker(s, fstep, (t - _out[i]) / Flick, out vis, out shift); return; }
        if (t < _in[i]) { vis = 0f; return; }
        if (t < _in[i] + Flick) { Flicker(s, fstep, 1f - (t - _in[i]) / Flick, out vis, out shift); return; }
    }

    /// <summary>閃爍中：「看得到」的機率隨 p（0→1）從 1 降到 0；每次換狀態順便亂錯位。</summary>
    void Flicker(int s, int fstep, float p, out float vis, out float shift)
    {
        vis = Hash(s, fstep, 1) > p ? 1f : 0f;
        shift = (Hash(s, fstep, 2) - 0.5f) * 2f * ShiftMax;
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

    void OnDisable() { StopShow(); }
    void OnDestroy() { StopShow(); }
}
