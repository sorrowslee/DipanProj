using UnityEngine;
using System.Collections;

/// <summary>
/// 通用受擊反應元件：白光閃爍、擊退位移、無敵時間（半透明）。
/// 可掛載在任何有 SpriteRenderer + Rigidbody2D 的角色或怪物上。
/// </summary>
public class HitReactionHandler : MonoBehaviour
{
    private SpriteRenderer _spriteRenderer;
    private Rigidbody2D _rb;
    private MaterialPropertyBlock _mpb;

    private float _invincibleTimeSec;
    private float _knockbackThreshold;
    private float _knockbackPercent;

    /// <summary>
    /// 擊退距離用的「圖寬」補償倍率（預設 1 = 不補償）。
    ///
    /// 擊退距離是「角色圖寬 × 百分比」算的，所以只要角色被畫大，擊退就會跟著變遠。
    /// 玩家的血統體型倍率（<c>PlayerController.BodyScale</c>）刻意定義成**純視覺**，
    /// 所以那邊會把倍率填進這裡除掉，讓 1.5 倍體型的角色被擊退的距離跟 1 倍一樣。
    /// 怪物不用管（牠們的顯示大小本來就代表體型差異，擊退跟著變遠是合理的）。
    /// </summary>
    public float WidthScaleCompensation = 1f;

    /// <summary>
    /// true ＝ 受擊照常（白閃、無敵幀、扣血都不變），**只是不擊退**。
    /// 給「被骨牢關住」用（<c>PlayerBind</c>）：玩家被鎖在籠子裡，被佛掌一打就飛出籠外會整個穿幫。
    /// 誰設誰負責放掉（PlayerBind.Unbind／OnDisable）。
    /// </summary>
    [System.NonSerialized] public bool SuppressKnockback;

    public bool IsInvincible { get; private set; }
    public bool IsKnockedBack { get; private set; }

    private const float FLASH_DURATION = 0.06f;
    private const int FLASH_COUNT = 3;
    private const float FLASH_INTENSITY = 0.65f;
    private const float KNOCKBACK_DURATION = 0.1f;
    private const float INVINCIBLE_ALPHA = 0.4f;

    private float _accumulatedDamage;
    private static Material _sharedFlashMaterial;
    private Color _originalColor;

    // 白閃量（要跟角色環境融合的參數寫進同一個 MPB，見 ApplyPropertyBlock）
    private float _flashAmount;
    // 看過的 CharacterEnvFusion.Version；不同代表模式被切過或量到新場景數據，要重寫一次 MPB
    private int _envVersion = -1;
    private float _envFusionScale = 1f;

    /// <summary>這個角色自己的「角色環境融合」強度（1＝照全域、0＝不融合）。由 MonsterController 依 NpcTable 的 EnvFusion 欄設定。</summary>
    public float EnvFusionScale
    {
        get => _envFusionScale;
        set { _envFusionScale = Mathf.Max(0f, value); ApplyPropertyBlock(); }
    }

    public void Configure(SpriteRenderer sr, Rigidbody2D rb,
        float invincibleTimeMs, float knockbackThreshold, float knockbackPercent)
    {
        _spriteRenderer = sr;
        _rb = rb;
        _invincibleTimeSec = invincibleTimeMs / 1000f;
        _knockbackThreshold = knockbackThreshold;
        _knockbackPercent = knockbackPercent;

        if (_spriteRenderer != null)
        {
            _originalColor = _spriteRenderer.color;
            ApplyFlashMaterial();
        }

        _mpb = new MaterialPropertyBlock();
    }

    private void ApplyFlashMaterial()
    {
        if (_sharedFlashMaterial == null)
        {
            Shader flashShader = Resources.Load<Shader>("Shaders/SpriteFlash");
            if (flashShader != null)
                _sharedFlashMaterial = new Material(flashShader);
            else
                Debug.LogWarning("SpriteFlash shader not found at Resources/Shaders/SpriteFlash. White flash effect disabled.");
        }

        if (_sharedFlashMaterial != null)
            _spriteRenderer.sharedMaterial = _sharedFlashMaterial;
    }

    /// <summary>
    /// 嘗試觸發受擊反應。若角色正在無敵中則回傳 false（呼叫端應忽略此次傷害）。
    /// </summary>
    public bool TryHitReaction(float damage, Vector2 hitDirection)
    {
        if (IsInvincible) return false;

        StopAllCoroutines();
        ResetVisuals();

        StartCoroutine(HitReactionSequence(damage, hitDirection));
        return true;
    }

    private IEnumerator HitReactionSequence(float damage, Vector2 hitDirection)
    {
        _accumulatedDamage += damage;

        if (!SuppressKnockback && _knockbackPercent > 0 && _accumulatedDamage >= _knockbackThreshold)
        {
            _accumulatedDamage = 0;
            StartCoroutine(ApplyKnockback(hitDirection));
        }

        if (_invincibleTimeSec > 0)
            StartCoroutine(InvincibilityPeriod());

        for (int i = 0; i < FLASH_COUNT; i++)
        {
            SetFlashAmount(FLASH_INTENSITY);
            yield return new WaitForSeconds(FLASH_DURATION);
            SetFlashAmount(0f);
            yield return new WaitForSeconds(FLASH_DURATION);
        }
    }

    private IEnumerator ApplyKnockback(Vector2 direction)
    {
        if (_rb == null || _spriteRenderer == null || _spriteRenderer.sprite == null)
            yield break;

        float spriteWidth = _spriteRenderer.sprite.bounds.size.x;
        float worldWidth = spriteWidth * Mathf.Abs(transform.lossyScale.x);
        if (WidthScaleCompensation > 0.01f) worldWidth /= WidthScaleCompensation;   // 見欄位說明
        float knockbackDistance = worldWidth * (_knockbackPercent / 100f);

        // 怪物現在是 trigger（無硬碰撞），擊退不會被牆擋 → 會飛穿牆再被 A* 拉回來。這裡用物理射線偵測「真正的牆」，
        // 把擊退距離夾到牆邊之前：後面空地就照原距離退、後面是牆就退到牆邊為止（退不夠遠也還是會退到能退的最遠處）。
        Vector2 dir = direction.normalized;
        knockbackDistance = ClampToWall(_rb.position, dir, knockbackDistance);
        Vector2 velocity = dir * (knockbackDistance / KNOCKBACK_DURATION);

        IsKnockedBack = true;
        _rb.velocity = velocity;

        yield return new WaitForSeconds(KNOCKBACK_DURATION);

        _rb.velocity = Vector2.zero;
        IsKnockedBack = false;
    }

    // 用物理射線沿擊退方向找「真正的牆/水」，把距離夾到牆邊之前（留一點邊距讓身體別陷進去）。
    // 用實際碰撞而非尋徑格：尋徑格為了怪身淨空把牆膨脹了一圈，會害怪退不進那圈；這裡要讓怪能一路退到真牆邊。
    // 後面沒牆 → 回原距離（正常退）；後面有牆 → 回「到牆邊」的距離（退到能退的最遠處，不會是 0，除非已經貼著牆）。
    private float ClampToWall(Vector2 start, Vector2 dir, float dist)
    {
        if (dist <= 0f) return dist;
        int mask = LayerMask.GetMask("Environment", "Water");
        if (mask == 0) return dist;
        const float margin = 0.15f;   // 約腳框半寬：讓身體停在牆邊而不是中心貼上牆
        RaycastHit2D hit = Physics2D.Raycast(start, dir, dist + margin, mask);
        if (hit.collider == null) return dist;             // 後面沒牆 → 照原距離退
        return Mathf.Max(0f, hit.distance - margin);       // 後面有牆 → 退到牆邊之前
    }

    private IEnumerator InvincibilityPeriod()
    {
        IsInvincible = true;

        Color semiTransparent = _originalColor;
        semiTransparent.a = INVINCIBLE_ALPHA;
        if (_spriteRenderer != null)
            _spriteRenderer.color = semiTransparent;

        yield return new WaitForSeconds(_invincibleTimeSec);

        if (_spriteRenderer != null)
            _spriteRenderer.color = _originalColor;
        IsInvincible = false;
    }

    private void SetFlashAmount(float amount)
    {
        _flashAmount = amount;
        ApplyPropertyBlock();
    }

    // ── 充能發光（自爆怪的引信；SpriteFlash shader 的 _Charge* 參數）──
    float _chargeAmount;
    Color _chargeColor = new Color(1f, 0.25f, 0.12f);

    /// <summary>
    /// **充能發光**：讓角色整個往 <paramref name="color"/> 加亮（0 ＝關掉，shader 那一行不做事）。
    /// 目前的使用者是自爆怪的引信（<see cref="SuicideBombBrain"/>）。
    ///
    /// <para>⚠⚠ <b>一定要走這支，不要自己去寫 <c>SpriteRenderer.color</c> 或自己 SetPropertyBlock。</b>
    /// 這個 renderer 的 MPB **只有 <see cref="ApplyPropertyBlock"/> 一個寫入點**（理由見它的註解：
    /// <c>SetPropertyBlock</c> 是整包覆蓋的，分開寫會互相沖掉）。
    /// 而 <c>SpriteRenderer.color</c> 更糟——受擊無敵閃爍會把它改成半透明、結束再還原成
    /// <c>_originalColor</c>，等於**把引信的顏色一起洗掉**。</para>
    /// </summary>
    public void SetCharge(float amount, Color color)
    {
        _chargeAmount = Mathf.Max(0f, amount);
        _chargeColor = color;
        ApplyPropertyBlock();
    }

    /// <summary>關掉充能發光。</summary>
    public void ClearCharge() => SetCharge(0f, _chargeColor);

    // ── 狀態效果染色（SpriteFlash shader 的 _StatusTint*；2026-11-18，readme/STATUS_EFFECT.md）──
    float _statusTintAmount;
    Color _statusTint = Color.white;

    /// <summary>
    /// **狀態效果染色**（燃燒、中毒、減速…，由 <c>StatusVisuals</c> 呼叫）：0 ＝關掉。
    /// 跟充能發光同理，<b>一定要走這支</b>——這個 renderer 的 MPB 只有 <see cref="ApplyPropertyBlock"/> 一個寫入點。
    /// 受擊重置（ResetVisuals）不清它：狀態還在身上就要一直有顏色。
    /// </summary>
    public void SetStatusTint(Color color, float amount)
    {
        amount = Mathf.Max(0f, amount);
        if (Mathf.Approximately(amount, _statusTintAmount) && color == _statusTint) return;
        _statusTintAmount = amount;
        _statusTint = color;
        ApplyPropertyBlock();
    }

    // ── 夾縫閃爍（SpriteFlash shader 的 _Rift*；2026-12-07，維達爾三階，BloodlineRift 每幀餵）──
    /// <summary>帶子條數（⚠ 要跟 SpriteFlash.shader 的 RIFT_N 一樣；MPB 陣列長度第一次寫入就定死）。</summary>
    public const int RiftBands = 16;
    bool _riftOn;
    float _riftFeetY, _riftH = 1f, _riftH0, _riftH1 = 1f, _riftStep, _riftNoiseA;
    readonly float[] _riftVis = new float[RiftBands];
    readonly float[] _riftShift = new float[RiftBands];

    /// <summary>
    /// **夾縫閃爍**（身體切成水平帶、一條條消失再恢復；由 <c>BloodlineRift</c> 在表演期間每幀呼叫）。
    /// 跟充能、狀態染色同理，<b>一定要走這支</b>——這個 renderer 的 MPB 只有 <see cref="ApplyPropertyBlock"/> 一個寫入點。
    /// <paramref name="vis"/>／<paramref name="shift"/> 長度至少 <see cref="RiftBands"/>（多的不讀）。
    /// </summary>
    public void SetRift(float feetY, float height, float h0, float h1, float[] vis, float[] shift, float noiseStep, float noiseAlpha)
    {
        _riftOn = true;
        _riftFeetY = feetY; _riftH = Mathf.Max(0.01f, height); _riftH0 = h0; _riftH1 = h1;
        _riftStep = noiseStep; _riftNoiseA = noiseAlpha;
        for (int i = 0; i < RiftBands; i++)
        {
            _riftVis[i] = vis != null && i < vis.Length ? vis[i] : 1f;
            _riftShift[i] = shift != null && i < shift.Length ? shift[i] : 0f;
        }
        ApplyPropertyBlock();
    }

    /// <summary>關掉夾縫閃爍（shader 那一段不做事）。重複呼叫無妨。</summary>
    public void ClearRift()
    {
        if (!_riftOn) return;
        _riftOn = false;
        ApplyPropertyBlock();
    }

    // 角色環境融合：模式被切換（P → G）或量到新場景數據時重寫一次 MPB。只是一個 int 比較，成本可忽略。
    private void Update()
    {
        if (_envVersion != CharacterEnvFusion.Version) ApplyPropertyBlock();
    }

    /// <summary>
    /// 把白閃量與角色環境融合參數**一次寫進同一個 MaterialPropertyBlock**。
    ///
    /// ⚠ 為什麼要合在一起：<c>SetPropertyBlock</c> 是**整包覆蓋**的。分成兩處各寫各的，
    ///   角色一挨打，受擊白閃那次的 block 就會把環境參數整組沖掉一瞬間
    ///   （症狀是「被打的時候角色顏色會跳一下」）。這裡是這個 renderer 唯一的 MPB 寫入點。
    /// ⚠ 刻意用 <c>GetPropertyBlock</c> 讀回既有內容再覆寫（＝這支本來就在用的模式），
    ///   而不是 <c>Clear()</c> 後全寫：SpriteRenderer 的 <c>_MainTex</c> 走 [PerRendererData]，
    ///   把整包清掉是沒必要冒的風險。
    /// </summary>
    private void ApplyPropertyBlock()
    {
        if (_spriteRenderer == null || _mpb == null) return;

        _envVersion = CharacterEnvFusion.Version;
        _spriteRenderer.GetPropertyBlock(_mpb);
        _mpb.SetFloat("_FlashAmount", _flashAmount);
        _mpb.SetFloat("_ChargeAmount", _chargeAmount);       // 0 ＝ shader 那一行不做事
        _mpb.SetColor("_ChargeColor", _chargeColor);
        _mpb.SetFloat("_StatusTintAmount", _statusTintAmount);   // 0 ＝ shader 那一段不做事
        _mpb.SetColor("_StatusTint", _statusTint);
        CharacterEnvFusion.FillPropertyBlock(_mpb, _envFusionScale);   // 角色環境融合：原狀／未量到場景時只寫 _EnvOn=0，shader 整段跳過
        _mpb.SetFloat("_RiftOn", _riftOn ? 1f : 0f);                    // 夾縫閃爍：0 ＝ shader 那一段不做事
        if (_riftOn)
        {
            _mpb.SetFloat("_RiftFeetY", _riftFeetY);
            _mpb.SetFloat("_RiftH", _riftH);
            _mpb.SetFloat("_RiftH0", _riftH0);
            _mpb.SetFloat("_RiftH1", _riftH1);
            _mpb.SetFloat("_RiftStep", _riftStep);
            _mpb.SetFloat("_RiftNoiseA", _riftNoiseA);
            _mpb.SetFloatArray("_RiftVis", _riftVis);
            _mpb.SetFloatArray("_RiftShift", _riftShift);
        }
        _spriteRenderer.SetPropertyBlock(_mpb);
    }

    private void ResetVisuals()
    {
        IsKnockedBack = false;
        IsInvincible = false;
        // ⚠ 刻意**不清掉** _chargeAmount：受擊只該重置受擊自己的視覺。
        //   引信一旦點著就不能被任何事打斷（見 SuicideBombBrain 的鐵則），挨打也不行。
        SetFlashAmount(0f);
        if (_spriteRenderer != null)
            _spriteRenderer.color = _originalColor;
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
    }
}
