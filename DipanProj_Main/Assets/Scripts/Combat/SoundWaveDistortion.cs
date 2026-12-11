using UnityEngine;

/// <summary>
/// 地面特效的「聲波」畫法（GroundEffectTable RenderMode=<c>SoundWave</c>，2026-12-11 女妖之嚎）：**空氣擾動**——
/// 圈內的畫面像熱浪一樣被往外推的同心波扭曲（比熱浪明顯：波峰微亮、輕微色散），沒有畫出任何環或邊線，
/// 擾動強度往外緣淡到 0，所以範圍外的空氣就是不動。shader：<c>Resources/Shaders/SoundWaveDistort</c>（GrabPass）。
/// 純視覺——傷害判定仍由 GroundEffectInstance 嚴格按 Radius 走 OverlapCircle。
/// 由 <see cref="GroundEffectInstance"/> 生成為子物件（跟著佛光式的 Aura 一起移動、一起被銷毀）；排序由它每幀餵（同佛光的 Y 排序）。
/// ⚠ GrabPass 只扭得到「排序在它之前已經畫好」的東西：地面、背景、站在後面的角色；玩家自己（排序在它之後）不會被扭，這是刻意的。
/// （2026-12-11 第一版是程式畫的發光音波環，作者：不是要那種——要的是空氣的擾動、不要明顯邊界。）
/// </summary>
public class SoundWaveDistortion : MonoBehaviour
{
    const float FadeInTime = 0.25f;   // 開始放的時候擾動淡入

    static Sprite _quad;
    SpriteRenderer _sr;
    Material _mat;
    float _age;

    /// <summary>建立：<paramref name="radius"/>＝本地座標下的半徑（GroundEffectInstance.Radius）。</summary>
    public void Init(float radius, int sortingLayerId)
    {
        radius = Mathf.Max(0.05f, radius);
        Shader sh = Resources.Load<Shader>("Shaders/SoundWaveDistort");
        if (sh == null || !sh.isSupported)
        {
            Debug.LogWarning("[SoundWaveDistortion] 找不到或不支援 Shaders/SoundWaveDistort，聲波擾動不顯示（傷害照常）。");
            return;
        }
        _mat = new Material(sh);
        if (_quad == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _quad = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);   // 1×1 世界單位
        }
        _sr = gameObject.AddComponent<SpriteRenderer>();
        _sr.sprite = _quad;
        _sr.sharedMaterial = _mat;
        _sr.sortingLayerID = sortingLayerId;
        _sr.color = new Color(1f, 1f, 1f, 0f);
        transform.localScale = new Vector3(2f * radius, 2f * radius, 1f);
        _age = 0f;
    }

    /// <summary>每幀由 GroundEffectInstance 餵 Y 排序（跟佛光同一套）。</summary>
    public void SetSortingOrder(int order)
    {
        if (_sr != null) _sr.sortingOrder = order;
    }

    void Update()
    {
        if (_sr == null) return;
        _age += Time.deltaTime;
        float a = Mathf.Clamp01(_age / FadeInTime);
        _sr.color = new Color(1f, 1f, 1f, a);   // alpha 只當擾動強度的倍率（shader 讀 i.color.a）
    }

    void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
        _mat = null;
    }
}
