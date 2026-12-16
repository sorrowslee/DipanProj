using UnityEngine;

/// <summary>
/// 「蟄伏」解除時的血肉爆開（2026-12-16，太歲第一個用；圖＝序列圖資料夾 dormant_burst，見 <see cref="PlayerSpriteLibrary.DormantBurst"/>）。
///
/// 玩家一移動／攻擊就**立刻**切回該播的動作（操作零延遲，作者 2026-12-16 定），肉球則由這個獨立物件在原位炸開：
/// 肉塊往外噴、一團紅霧、開頭一閃紅光（全部烘在圖裡）。播完自己銷毀。
///
/// <para><b>對位</b>：dormant_burst 的圖跟 dormant_loop 一樣**離線對齊在 idle 的畫布上**，PlayerAnimator 也用 idle 的縮放／pivot 建 sprite，
/// 所以這裡只要抄玩家 SpriteRenderer 的世界位置、旋轉、lossyScale、翻面，就會剛好疊在肉球原本的位置。</para>
///
/// <para><b>獨立物件、不當子物件</b>（同 BlobShadow／BloodMistVisual）：玩家立刻就走開了，掛成子物件爆開會跟著人跑。
/// 不掛父節點＝不跟地圖一起清，但壽命不到一秒、換場景時 Unity 會一起清掉。</para>
///
/// <para><b>外觀一致</b>：材質與 MaterialPropertyBlock 抄玩家的（角色環境融合 CharacterEnvFusion 的參數在 MPB 裡，
/// 不抄的話暗場景裡碎肉會比人亮一截）。排序＝玩家當下 +1，蓋在剛站起來的人身上。</para>
///
/// 吃 <c>Time.deltaTime</c>（同一般動畫）：遊戲暫停時停在那一格，恢復後播完。
/// </summary>
public class PlayerDormantBurst : MonoBehaviour
{
    Sprite[] _frames;
    SpriteRenderer _sr;
    float _frameDur;
    float _timer;
    int _idx;

    /// <summary>在 <paramref name="src"/>（玩家的 SpriteRenderer）當下的位置播一次 <paramref name="frames"/>。</summary>
    public static void Spawn(SpriteRenderer src, Sprite[] frames, float fps)
    {
        if (src == null || frames == null || frames.Length == 0 || frames[0] == null) return;

        var go = new GameObject("DormantBurst");
        var t = src.transform;
        go.transform.SetPositionAndRotation(t.position, t.rotation);
        go.transform.localScale = t.lossyScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = src.sharedMaterial;
        sr.flipX = src.flipX;
        sr.flipY = src.flipY;
        sr.color = src.color;
        sr.sortingLayerID = src.sortingLayerID;
        sr.sortingOrder = src.sortingOrder + 1;
        var mpb = new MaterialPropertyBlock();
        src.GetPropertyBlock(mpb);
        sr.SetPropertyBlock(mpb);
        sr.sprite = frames[0];

        var b = go.AddComponent<PlayerDormantBurst>();
        b._frames = frames;
        b._sr = sr;
        b._frameDur = 1f / Mathf.Max(0.01f, fps > 0.01f ? fps : 12f);
    }

    void Update()
    {
        if (_frames == null || _sr == null) { Destroy(gameObject); return; }
        _timer += Time.deltaTime;
        while (_timer >= _frameDur)
        {
            _timer -= _frameDur;
            _idx++;
            if (_idx >= _frames.Length) { Destroy(gameObject); return; }
        }
        _sr.sprite = _frames[_idx];
    }
}
