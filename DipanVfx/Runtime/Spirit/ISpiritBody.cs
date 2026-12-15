using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>
    /// 一隻「靈獸」對外的樣子（2026-12-14 夜鴉風暴起；說明見 readme/DIPAN_VFX.md §4e〈龍捲風〉）。
    /// 長條生物（<see cref="SpiritBeast"/>）與龍捲風（<see cref="SpiritTornado"/>）都實作它，
    /// 遊戲端（傷害判定 <c>SpiritStrike</c>）與地圖編輯器預覽器只認這個介面，不用分兩套。
    /// </summary>
    public interface ISpiritBody
    {
        GameObject gameObject { get; }
        /// <summary>還在「活著」（淡出中就不算，遊戲端不再判定傷害）。</summary>
        bool IsActive { get; }
        /// <summary>整體大小倍率（武器 BulletScale）。</summary>
        float Scale { get; }
        /// <summary>游法（游速、追蹤轉向、頭的位置；龍捲風的「頭」＝貼地的中心點）。</summary>
        SpiritBeastMotion Motion { get; }
        /// <summary>傷害判定點（世界座標）；長條生物＝整條身體，龍捲風＝貼地中心一點。</summary>
        IReadOnlyList<Vector2> BodyPoints { get; }
        /// <summary>每個判定點的半徑（世界單位）。</summary>
        IReadOnlyList<float> HalfWidths { get; }
        /// <summary>第 0 點（頭）的判定半徑要再乘多少（長條生物的頭圖比脖子寬＝1.3；龍捲風＝1）。</summary>
        float HeadHitScale { get; }
        /// <summary>畫面範圍（世界座標）；null＝主相機可見範圍。</summary>
        Func<Rect> Bounds { get; set; }
        /// <summary>追蹤目標；null 或回傳 null＝亂游。</summary>
        Func<Vector2, Vector2?> Target { get; set; }
        /// <summary>開始淡出，淡完自毀。</summary>
        void Stop();
        /// <summary>立刻消失。</summary>
        void Kill();
    }

    /// <summary>依 SpiritFxTable 那一列的 <c>Kind</c> 生出對的靈獸。</summary>
    public static class SpiritBodies
    {
        /// <summary>
        /// 放一隻靈獸（長條生物或龍捲風）。參數同 <see cref="SpiritBeast.Spawn"/>；表裡沒有這列回 null。
        /// </summary>
        public static ISpiritBody Spawn(int fxId, Vector2 pos, float headingRad, float scale, float speed, float life,
                                        float turnRate = 180f, string sortingLayer = "Default", Transform parent = null)
        {
            var d = SpiritFxDatabase.Get(fxId);
            if (d == null) return null;
            if (d.Kind == SpiritKind.Tornado)
                return SpiritTornado.Spawn(fxId, pos, headingRad, scale, speed, life, turnRate, sortingLayer, parent);
            return SpiritBeast.Spawn(fxId, pos, headingRad, scale, speed, life, turnRate, sortingLayer, parent);
        }
    }
}
