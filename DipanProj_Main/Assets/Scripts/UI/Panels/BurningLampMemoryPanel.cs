using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Dipan.Drama;
using Dipan.Gacha;
using Dipan.Localization;
using Dipan.Memory;
using Dipan.Progress;

namespace Dipan.UI
{
    /// <summary>
    /// 「燃燈記憶」——血統與劇本的畫冊風圖鑑（2026-12-17 起；設計見 readme/BURNING_LAMP_MEMORY.md）。
    ///
    /// <para><b>兩層結構</b>：</para>
    /// <list type="bullet">
    /// <item><b>外殼（固定）</b>：上方標題＋「血統｜劇本」分頁（劇本目前反灰）＋ESC 提示、底部系列頁籤列。</item>
    /// <item><b>版型（每個系列可不同）</b>：系列名、說明、屬性、三階立繪的位置全部讀 MemoryLayoutTable.csv，
    ///     哪個系列用哪個版型讀 MemoryBloodlineTable.csv。改擺法＝改表，不改程式。</item>
    /// </list>
    ///
    /// <para><b>揭露規則</b>（作者 2026-12-16）：某一階要「喝藥變身過」（<see cref="BloodlineMemoryRecords"/>）才算取得。
    /// 沒取得的那一階＝立繪轉成剪影、內文顯示隱晦短述；名字只有第一階一律顯示，第二、三階沒取得前是「？？？」。</para>
    ///
    /// 座標系：版型表一律是 1920×1080 設計稿像素、原點左上。整塊內容放在一個 1920×1080 的 <c>_stage</c> 裡、
    /// 依畫面等比縮放置中；背景與壓暗層另外鋪滿全螢幕，畫面比例不是 16:9 時兩側不會露黑。
    /// </summary>
    public class BurningLampMemoryPanel : UIPanel
    {
        public override UILayer Layer => UILayer.Window;
        public override bool PausesGame => true;
        public override bool ShowBackdrop => false;   // 自己是全版，不需要遮罩

        // ── 設計稿尺寸與外殼位置（外殼固定，不進版型表）──
        const float DesignW = 1920f, DesignH = 1080f;
        const float TabStripTop = 948f;          // 底部頁籤列的分隔線
        const float TabW = 86f, TabGap = 4f;
        const float TabStripLeft = 60f, TabStripRight = 1860f;

        // ── 語言表（14001–14099）──
        const int TxtTitle = 14001, TxtTabBloodline = 14002, TxtTabScript = 14003, TxtUnknown = 14004,
                  TxtStatsTitle = 14005, TxtStatsSoon = 14006, TxtStageOf = 14007, TxtAwakened = 14008,
                  TxtScriptLocked = 14009, TxtNumeralBig = 14011, TxtNumeralSmall = 14014, TxtNotAwakened = 14017;

        // ── 顏色（Linear 色彩空間：大面積半透明比直覺淡／重，見 PROBLEMS E11；這些是設計稿值，實機再調）──
        static readonly Color Gold = new Color(0.886f, 0.788f, 0.569f);
        static readonly Color Paper = new Color(0.945f, 0.910f, 0.839f);
        static readonly Color Dim = new Color(0.541f, 0.506f, 0.565f);
        static readonly Color SealRed = new Color(0.639f, 0.208f, 0.169f);
        static readonly Color PanelFill = new Color(0.071f, 0.051f, 0.086f, 0.82f);
        static readonly Color ScrimColor = new Color(0.078f, 0.059f, 0.094f, 1f);
        static readonly Color OwnedDim = new Color(0.74f, 0.72f, 0.78f, 1f);   // 已取得但沒選中的立繪
        // 名字背板（作者 2026-12-17：白字常被背景吃掉）：深墨紫籤牌＋內縮金線框＋上下菱形吊飾。數字同預覽工具 PLATE_*
        static readonly Color PlateFill = new Color(16f / 255f, 11f / 255f, 20f / 255f, 0.72f);
        const float PlateGoldA = 140f / 255f, PlateGoldSelA = 230f / 255f;
        const float PlatePadX = 7f, PlatePadY = 10f, PlateInset = 3f, PlateDiamond = 5f, PlateCord = 12f;
        // 選中角色描邊（作者 2026-12-17）：沿輪廓一圈淡金。角色後面疊單色複本（UI/SolidFill）往外偏移拼出來：
        // 軟光＝12 向、半徑 6、每份 alpha 0.08；硬邊＝8 向、半徑 3、每份 alpha 0.5（疊起來約 0.85）。數字同預覽工具 STROKE_*
        const int StrokeSoftDirs = 12, StrokeHardDirs = 8;
        const float StrokeSoftR = 6f, StrokeHardR = 3f, StrokeSoftA = 0.08f, StrokeHardA = 0.5f;
        const string StrokeShaderPath = "Shaders/UISolidFill";
        static Material _strokeMat;
        static bool _strokeMatTried;

        const string FontBold = "Fonts/NotoSerifTC/NotoSerifTC-Bold";
        const string FontRegular = "Fonts/NotoSerifTC/NotoSerifTC-Regular";

        Font _fontBold, _fontRegular;

        // 背景（全螢幕）
        Image _bgBase, _bgSky, _bgImage;
        AspectRatioFitter _bgFitter;
        RectTransform _bgStage;      // 對位用背景（跟 _stage 同座標），見 OnBuild
        Image _bgStageImage;
        RectMask2D _bgStageMask;
        const int BgEdgeSoft = 96;   // 對位背景兩側（或上下）淡進鋪滿背景的寬度（設計像素）

        // 1920×1080 內容區
        RectTransform _stage;

        // 版型元素
        Text _title, _sub;
        readonly StageView[] _stages = new StageView[BloodlineSeriesTable.MaxStage];
        Image _panelBox;
        RectTransform _descRoot, _statsRoot;
        Text _descName, _descSub, _descBody;
        Image _descLine;
        ScrollRect _descScroll;
        Image _descScrollTrack, _descScrollThumb;

        // 底部頁籤
        ScrollRect _tabScroll;
        RectTransform _tabContent;
        Text _tabArrowL, _tabArrowR;
        readonly List<SeriesTab> _tabs = new List<SeriesTab>();
        readonly List<HairlineSet> _hairlines = new List<HairlineSet>();
        float _hairPpu = -1f;   // 每設計像素＝幾個螢幕像素（UpdateHairlines 量）

        // 狀態
        int _seriesId;
        int _stageNo = 1;

        class StageView
        {
            public RectTransform Root;     // 整個階段（依 Order 排前後）
            public Image Glow;
            public Image Portrait;
            public Image[] Stroke;         // 選中描邊（在 Portrait 後面）
            public RectTransform Hit;      // 點選範圍（看得見的身體）
            public Text Label;
            public Image PlateBody;        // 名字背板
            public Image[] PlateLines, PlateCords, PlateGems;
            public int Order;
        }

        class SeriesTab
        {
            public int SeriesId;
            public RectTransform Root;
            public Image SelectedBg, Underline, Seal;
            public Image[] SealOutline;
            public Text SealText, Name;
            public Image[] Pips;
        }

        // ───────────────────────── 建構 ─────────────────────────

        protected override void OnBuild()
        {
            _fontBold = UIBuilder.LoadFont(FontBold);
            _fontRegular = UIBuilder.LoadFont(FontRegular);

            // 全版擋點擊（底下的遊戲畫面不該被點到）
            var blocker = UIBuilder.SolidPanel(transform, "Blocker", Color.black);

            // ── 背景：底色 → 漸層天空 → 背景插畫（有的話）──
            _bgBase = UIBuilder.SolidPanel(transform, "BgBase", Color.black);
            _bgBase.raycastTarget = false;
            _bgSky = UIBuilder.SolidPanel(transform, "BgSky", Color.white);
            _bgSky.sprite = MemorySprites.VerticalFade;   // 上不透明、下透明
            _bgSky.raycastTarget = false;

            var bgClip = UIBuilder.Create("BgClip", transform);
            UIBuilder.Stretch(UIBuilder.Rect(bgClip));
            _bgImage = UIBuilder.Image(bgClip.transform, "BgImage");
            _bgImage.raycastTarget = false;
            _bgFitter = _bgImage.gameObject.AddComponent<AspectRatioFitter>();
            _bgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            _bgFitter.aspectRatio = DesignW / DesignH;

            // ── 對位用背景：跟 _stage 完全同尺寸、同縮放（FitStage 一起改）──
            // 角色常要踩在背景的某個點上（月亮落在掌心、腳踩狼牙…），但上面那張鋪滿全螢幕（EnvelopeParent），
            // 畫面不是 16:9 時它的縮放跟 _stage（短邊貼齊）不同 ⇒ 角色跟背景對不上（2026-12-17 作者：九尾的手離月亮很遠）。
            // 所以另放一張跟 _stage 同座標系的背景蓋在上面；鋪滿那張只負責補滿 _stage 外的邊，交界用 RectMask2D 柔邊淡開。
            // 鋪滿那張用模糊版（見 ApplyBackground），不然放大後的物件會在旁邊重複出現。
            var bgStageGo = UIBuilder.Create("BgStage", transform);
            _bgStage = UIBuilder.Rect(bgStageGo);
            UIBuilder.Center(_bgStage, DesignW, DesignH);
            _bgStageMask = bgStageGo.AddComponent<RectMask2D>();
            _bgStageImage = UIBuilder.Image(_bgStage, "BgStageImage");
            _bgStageImage.raycastTarget = false;
            UIBuilder.Stretch(_bgStageImage.rectTransform);

            // ── 壓暗：下方（說明區與頁籤可讀）＋左側（系列名可讀）──
            var scrimB = UIBuilder.Image(transform, "ScrimBottom", MemorySprites.VerticalFadeUp, ScrimColor);
            UIBuilder.Anchor(scrimB.rectTransform, new Vector2(0, 0), new Vector2(1, 0.62f), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            scrimB.raycastTarget = false;
            var scrimL = UIBuilder.Image(transform, "ScrimLeft", MemorySprites.HorizontalFadeRight, new Color(ScrimColor.r, ScrimColor.g, ScrimColor.b, 0.45f));
            UIBuilder.Anchor(scrimL.rectTransform, new Vector2(0, 0), new Vector2(0.32f, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            scrimL.raycastTarget = false;

            // ── 1920×1080 內容區（等比縮放置中，見 FitStage）──
            var stageGo = UIBuilder.Create("Stage", transform);
            _stage = UIBuilder.Rect(stageGo);
            UIBuilder.Center(_stage, DesignW, DesignH);

            BuildPage();
            BuildHeader();
            BuildTabStrip();
        }

        void BuildHeader()
        {
            var title = MakeText(_stage, "HeaderTitle", T(TxtTitle, "燃燈記憶"), 34, Paper, TextAnchor.MiddleLeft, true);
            Place(title.rectTransform, 64, 30, 400, 44);

            var hair = UIBuilder.Image(_stage, "HeaderLine", MemorySprites.HorizontalFadeRight, new Color(Gold.r, Gold.g, Gold.b, 0.6f));
            Place(hair.rectTransform, 270, 50, 1270, 1);
            hair.raycastTarget = false;

            var tabB = MakeText(_stage, "TabBloodline", T(TxtTabBloodline, "血統"), 26, Paper, TextAnchor.MiddleCenter, true);
            PlaceCenter(tabB.rectTransform, 1600, 28, 120, 40);
            var under = UIBuilder.Image(_stage, "TabBloodlineUnderline", null, Gold);
            Place(under.rectTransform, 1572, 72, 56, 2);
            under.raycastTarget = false;

            var sep = MakeText(_stage, "TabSep", "｜", 20, new Color(Paper.r, Paper.g, Paper.b, 0.4f), TextAnchor.MiddleCenter, false);
            PlaceCenter(sep.rectTransform, 1650, 30, 30, 36);

            // 劇本分頁：先反灰、不能點，滑上去說明「尚未開放」
            var tabS = MakeText(_stage, "TabScript", T(TxtTabScript, "劇本"), 26, new Color(Paper.r, Paper.g, Paper.b, 0.28f), TextAnchor.MiddleCenter, false);
            PlaceCenter(tabS.rectTransform, 1700, 28, 120, 40);
            tabS.raycastTarget = true;
            HoverTip.Attach(tabS.gameObject, TxtScriptLocked);

            // ESC 提示框（點了也能關）
            var escGo = UIBuilder.Create("EscHint", _stage);
            var escRt = UIBuilder.Rect(escGo);
            Place(escRt, 1790, 40, 40, 24);
            var escHit = escGo.AddComponent<Image>();
            escHit.color = new Color(0, 0, 0, 0);
            var escBtn = escGo.AddComponent<Button>();
            escBtn.targetGraphic = escHit;
            escBtn.onClick.AddListener(() => UIManager.Instance?.Close<BurningLampMemoryPanel>());
            Outline(escRt, new Color(Paper.r, Paper.g, Paper.b, 0.45f), 1f);
            var escText = UIBuilder.Text(escRt, "Label", "ESC", 12, new Color(Paper.r, Paper.g, Paper.b, 0.7f));
            UIBuilder.Stretch(escText.rectTransform);
        }

        void BuildPage()
        {
            // 背到前：立繪（依 Order 排）→ 說明底框 → 文字。系列名放最後（壓在立繪上也看得到）。
            for (int i = 0; i < _stages.Length; i++)
            {
                int stage = i + 1;
                var root = UIBuilder.Rect(UIBuilder.Create($"Stage{stage}", _stage));
                UIBuilder.Stretch(root);
                var v = new StageView { Root = root };

                v.Glow = UIBuilder.Image(root, "Glow", MemorySprites.RadialGlow, new Color(0.95f, 0.86f, 0.69f, 0.30f));
                v.Glow.raycastTarget = false;

                v.Stroke = BuildStroke(root);   // 在立繪之前建＝畫在立繪後面
                v.Portrait = UIBuilder.Image(root, "Portrait");
                v.Portrait.raycastTarget = false;
                v.Portrait.preserveAspect = false;

                var hitGo = UIBuilder.Create("Hit", root);
                v.Hit = UIBuilder.Rect(hitGo);
                var hitImg = hitGo.AddComponent<Image>();
                hitImg.color = new Color(0, 0, 0, 0);
                var btn = hitGo.AddComponent<Button>();
                btn.targetGraphic = hitImg;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => SelectStage(stage));

                BuildLabelPlate(root, v);   // 在名字之前建＝畫在名字後面
                v.Label = MakeText(root, "Label", "", 24, Paper, TextAnchor.UpperCenter, false);
                v.Label.raycastTarget = true;
                // 名字壓在亮的立繪（白尾巴）或背景上也要讀得到：加一層暗色陰影（預覽工具同步）
                var lblShadow = v.Label.gameObject.AddComponent<Shadow>();
                lblShadow.effectColor = new Color(0.04f, 0.02f, 0.05f, 0.8f);
                lblShadow.effectDistance = new Vector2(2f, -2f);
                var lblBtn = v.Label.gameObject.AddComponent<Button>();
                lblBtn.targetGraphic = v.Label;
                lblBtn.transition = Selectable.Transition.None;
                lblBtn.onClick.AddListener(() => SelectStage(stage));

                _stages[i] = v;
            }

            _panelBox = UIBuilder.Image(_stage, "Panel", null, PanelFill);
            _panelBox.raycastTarget = false;
            Outline(_panelBox.rectTransform, new Color(Gold.r, Gold.g, Gold.b, 0.35f), 1f);

            // ── 說明區：階名＋（系列・第幾階）＋分隔線＋可捲動內文 ──
            _descRoot = UIBuilder.Rect(UIBuilder.Create("Desc", _stage));
            _descName = MakeText(_descRoot, "Name", "", 32, Paper, TextAnchor.MiddleLeft, true);
            UIBuilder.Anchor(_descName.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(600, 46));
            _descName.horizontalOverflow = HorizontalWrapMode.Overflow;
            _descSub = MakeText(_descRoot, "Sub", "", 16, new Color(Gold.r, Gold.g, Gold.b, 0.8f), TextAnchor.MiddleLeft, false);
            UIBuilder.Anchor(_descSub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(400, 46));
            _descLine = UIBuilder.Image(_descRoot, "Line", null, new Color(Gold.r, Gold.g, Gold.b, 0.25f));
            UIBuilder.Anchor(_descLine.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, -56), new Vector2(-24, 1));
            _descLine.raycastTarget = false;

            var viewport = UIBuilder.Rect(UIBuilder.Create("Viewport", _descRoot));
            UIBuilder.Stretch(viewport, 0, 24, 68, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();   // 捲動要有東西接滑鼠滾輪
            vpImg.color = new Color(0, 0, 0, 0);

            _descBody = MakeText(viewport, "Body", "", 22, new Color(Paper.r, Paper.g, Paper.b, 0.9f), TextAnchor.UpperLeft, false);
            _descBody.lineSpacing = 1.25f;
            var bodyRt = _descBody.rectTransform;
            UIBuilder.Anchor(bodyRt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
            var fitter = _descBody.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _descScroll = _descRoot.gameObject.AddComponent<ScrollRect>();
            _descScroll.viewport = viewport;
            _descScroll.content = bodyRt;
            _descScroll.horizontal = false;
            _descScroll.vertical = true;
            _descScroll.movementType = ScrollRect.MovementType.Clamped;
            _descScroll.scrollSensitivity = 30f;

            _descScrollTrack = UIBuilder.Image(_descRoot, "ScrollTrack", null, new Color(Paper.r, Paper.g, Paper.b, 0.12f));
            UIBuilder.Anchor(_descScrollTrack.rectTransform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -72), new Vector2(3, -76));
            _descScrollTrack.raycastTarget = false;
            _descScrollThumb = UIBuilder.Image(_descScrollTrack.rectTransform, "Thumb", null, new Color(Gold.r, Gold.g, Gold.b, 0.6f));
            _descScrollThumb.raycastTarget = false;

            // ── 屬性欄（之後才有內容）──
            _statsRoot = UIBuilder.Rect(UIBuilder.Create("Stats", _stage));
            var statsLine = UIBuilder.Image(_statsRoot, "Divider", null, new Color(Gold.r, Gold.g, Gold.b, 0.25f));
            UIBuilder.Anchor(statsLine.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(-28, 0), new Vector2(1, -12));
            statsLine.raycastTarget = false;
            var statsTitle = MakeText(_statsRoot, "Title", T(TxtStatsTitle, "血統屬性"), 20, new Color(Gold.r, Gold.g, Gold.b, 0.85f), TextAnchor.MiddleLeft, false);
            UIBuilder.Anchor(statsTitle.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), Vector2.zero, new Vector2(0, 46));
            var statsSoon = MakeText(_statsRoot, "Soon", T(TxtStatsSoon, "（之後開放）"), 16, new Color(Paper.r, Paper.g, Paper.b, 0.35f), TextAnchor.UpperLeft, false);
            UIBuilder.Anchor(statsSoon.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, -60), new Vector2(0, 30));

            // ── 系列名（直書大字）＋已覺醒 ──
            _title = MakeText(_stage, "SeriesTitle", "", 160, Paper, TextAnchor.UpperCenter, true);
            _title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _title.lineSpacing = 0.92f;
            _sub = MakeText(_stage, "SeriesSub", "", 15, new Color(Gold.r, Gold.g, Gold.b, 0.85f), TextAnchor.UpperCenter, false);
            _sub.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void BuildTabStrip()
        {
            var line = UIBuilder.Image(_stage, "TabLine", MemorySprites.HorizontalFadeBoth, new Color(Gold.r, Gold.g, Gold.b, 0.5f));
            Place(line.rectTransform, 80, TabStripTop, 1760, 1);
            line.raycastTarget = false;

            var vp = UIBuilder.Rect(UIBuilder.Create("TabViewport", _stage));
            Place(vp, TabStripLeft, TabStripTop + 4, TabStripRight - TabStripLeft, DesignH - TabStripTop - 4);
            vp.gameObject.AddComponent<RectMask2D>();
            var vpImg = vp.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0);

            _tabContent = UIBuilder.Rect(UIBuilder.Create("TabContent", vp));
            UIBuilder.Anchor(_tabContent, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 0));

            _tabScroll = vp.gameObject.AddComponent<ScrollRect>();
            _tabScroll.viewport = vp;
            _tabScroll.content = _tabContent;
            _tabScroll.horizontal = true;
            _tabScroll.vertical = false;
            _tabScroll.movementType = ScrollRect.MovementType.Clamped;
            _tabScroll.scrollSensitivity = 40f;

            _tabArrowL = MakeArrow("TabArrowL", "‹", 34, -1);
            _tabArrowR = MakeArrow("TabArrowR", "›", 1886, +1);
        }

        Text MakeArrow(string name, string glyph, float cx, int dir)
        {
            var t = MakeText(_stage, name, glyph, 30, new Color(Gold.r, Gold.g, Gold.b, 0.5f), TextAnchor.MiddleCenter, false);
            PlaceCenter(t.rectTransform, cx, 990, 40, 60);
            t.raycastTarget = true;
            var b = t.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            b.onClick.AddListener(() => ScrollTabsPage(dir));
            return t;
        }

        void RebuildTabs()
        {
            foreach (var t in _tabs) if (t.Root != null) Destroy(t.Root.gameObject);
            _tabs.Clear();

            var all = BloodlineSeriesTable.All.Where(s => s != null).OrderBy(s => s.SeriesId).ToList();
            float x = 0f;
            foreach (var s in all)
            {
                var tab = new SeriesTab { SeriesId = s.SeriesId };
                var rootGo = UIBuilder.Create($"Tab_{s.Key}", _tabContent);
                tab.Root = UIBuilder.Rect(rootGo);
                UIBuilder.Anchor(tab.Root, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(TabW, 0));
                var hit = rootGo.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var btn = rootGo.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                int sid = s.SeriesId;
                btn.onClick.AddListener(() => SelectSeries(sid, -1));

                tab.SelectedBg = UIBuilder.Image(tab.Root, "Selected", null, new Color(Gold.r, Gold.g, Gold.b, 0.07f));
                UIBuilder.Stretch(tab.SelectedBg.rectTransform);
                tab.SelectedBg.raycastTarget = false;
                tab.Underline = UIBuilder.Image(tab.Root, "Underline", null, Gold);
                UIBuilder.Anchor(tab.Underline.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(60, 2.5f));
                tab.Underline.raycastTarget = false;

                tab.Seal = UIBuilder.Image(tab.Root, "Seal", null, SealRed);
                tab.Seal.raycastTarget = false;
                tab.SealOutline = Outline(tab.Seal.rectTransform, new Color(Paper.r, Paper.g, Paper.b, 0.45f), 1f, 2.5f);
                tab.SealText = MakeText(tab.Seal.rectTransform, "Char", SealCharOf(s), 20, Paper, TextAnchor.MiddleCenter, true);
                UIBuilder.Stretch(tab.SealText.rectTransform);
                tab.SealText.horizontalOverflow = HorizontalWrapMode.Overflow;

                tab.Name = MakeText(tab.Root, "Name", s.DisplayName, 14, Paper, TextAnchor.MiddleCenter, false);
                UIBuilder.Anchor(tab.Name.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(0, 26));
                tab.Name.horizontalOverflow = HorizontalWrapMode.Overflow;

                tab.Pips = new Image[BloodlineSeriesTable.MaxStage];
                for (int k = 0; k < tab.Pips.Length; k++)
                {
                    var pip = UIBuilder.Image(tab.Root, $"Pip{k + 1}", MemorySprites.Circle, Gold);
                    UIBuilder.Anchor(pip.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f),
                                     new Vector2(-12f + k * 12f, -106f), new Vector2(6f, 6f));
                    pip.raycastTarget = false;
                    tab.Pips[k] = pip;
                }

                _tabs.Add(tab);
                x += TabW + TabGap;
            }
            float contentW = Mathf.Max(0f, x - TabGap);
            float viewW = TabStripRight - TabStripLeft;
            // 頁籤少於可視寬度時置中排；超過時從左邊開始、可以捲動並顯示左右箭頭。
            bool overflow = contentW > viewW + 0.5f;
            _tabContent.sizeDelta = new Vector2(contentW, 0);
            _tabContent.anchoredPosition = new Vector2(overflow ? 0f : (viewW - contentW) * 0.5f, 0);
            _tabScroll.horizontal = overflow;
            _tabArrowL.gameObject.SetActive(overflow);
            _tabArrowR.gameObject.SetActive(overflow);
        }

        string SealCharOf(BloodlineSeriesDef s)
        {
            var m = MemoryTables.GetBloodline(s.SeriesId);
            if (!string.IsNullOrEmpty(m.SealChar)) return m.SealChar;
            return string.IsNullOrEmpty(s.DisplayName) ? "?" : s.DisplayName.Substring(0, 1);
        }

        void ScrollTabsPage(int dir)
        {
            if (_tabScroll == null || !_tabScroll.horizontal) return;
            float viewW = TabStripRight - TabStripLeft;
            float contentW = _tabContent.sizeDelta.x;
            float range = Mathf.Max(1f, contentW - viewW);
            float step = (viewW * 0.8f) / range;
            _tabScroll.horizontalNormalizedPosition = Mathf.Clamp01(_tabScroll.horizontalNormalizedPosition + dir * step);
        }

        // ───────────────────────── 開關 ─────────────────────────

        protected override void OnOpen()
        {
            BloodlineMemoryRecords.OnBloodlineRecorded += OnRecorded;
            RebuildTabs();

            // 預設停在「本世血統」那個系列與階；還是人類就停在第一個取得過的系列；都沒有就第一個系列。
            int sid = 0, stage = 1;
            int cur = BloodlineSystem.RuleBloodlineId;
            if (BloodlineSeriesTable.TryLocate(cur, out var curSeries, out int curStage) && Has(cur))
            {
                sid = curSeries.SeriesId; stage = curStage;
            }
            else
            {
                foreach (var t in _tabs)
                {
                    int owned = HighestOwnedStage(t.SeriesId);
                    if (owned > 0) { sid = t.SeriesId; stage = owned; break; }
                }
            }
            if (sid == 0 && _tabs.Count > 0) sid = _tabs[0].SeriesId;
            FitStage();
            SelectSeries(sid, stage);
            ScrollTabIntoView(sid);
        }

        protected override void OnClose()
        {
            BloodlineMemoryRecords.OnBloodlineRecorded -= OnRecorded;
        }

        void OnRecorded(int bloodlineId)
        {
            if (!IsOpen) return;
            RefreshTabs();
            Apply();
        }

        void Update()
        {
            if (!IsOpen) return;
            FitStage();
            UpdateHairlines();
            UpdateDescScrollbar();
        }

        /// <summary>1920×1080 內容區等比縮放到畫面裡（短邊貼齊）。</summary>
        void FitStage()
        {
            var parent = _stage.parent as RectTransform;
            if (parent == null) return;
            var size = parent.rect.size;
            if (size.x <= 1f || size.y <= 1f) return;
            float k = Mathf.Min(size.x / DesignW, size.y / DesignH);
            _stage.localScale = new Vector3(k, k, 1f);
            if (_bgStage != null)
            {
                _bgStage.localScale = _stage.localScale;
                // 只在多出來的那一軸柔邊：寬螢幕淡左右、高螢幕淡上下；剛好 16:9 時不淡（兩張背景完全重疊）
                float aspect = size.x / size.y, design = DesignW / DesignH;
                var soft = aspect > design + 0.01f ? new Vector2Int(BgEdgeSoft, 0)
                         : aspect < design - 0.01f ? new Vector2Int(0, BgEdgeSoft) : Vector2Int.zero;
                if (_bgStageMask.softness != soft) _bgStageMask.softness = soft;
            }
        }

        void UpdateDescScrollbar()
        {
            var vp = _descScroll.viewport;
            float viewH = vp.rect.height;
            float contentH = _descBody.rectTransform.rect.height;
            bool scrollable = contentH > viewH + 1f;
            _descScrollTrack.gameObject.SetActive(scrollable);
            if (!scrollable) return;
            float trackH = _descScrollTrack.rectTransform.rect.height;
            float thumbH = Mathf.Max(24f, trackH * viewH / contentH);
            float t = 1f - _descScroll.verticalNormalizedPosition;   // 0＝最上面
            var rt = _descScrollThumb.rectTransform;
            UIBuilder.Anchor(rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -(trackH - thumbH) * t), new Vector2(0, thumbH));
        }

        // ───────────────────────── 選取 ─────────────────────────

        /// <summary>切換系列。stage &lt; 1＝自動挑（取得過的最高階；都沒有就第一階）。</summary>
        void SelectSeries(int seriesId, int stage)
        {
            _seriesId = seriesId;
            if (stage < 1)
            {
                stage = HighestOwnedStage(seriesId);
                if (stage < 1) stage = 1;
            }
            _stageNo = stage;
            RefreshTabs();
            Apply();
        }

        void SelectStage(int stage)
        {
            if (_stageNo == stage) return;
            _stageNo = stage;
            Apply();
        }

        void ScrollTabIntoView(int seriesId)
        {
            if (!_tabScroll.horizontal) return;
            int idx = _tabs.FindIndex(t => t.SeriesId == seriesId);
            if (idx < 0) return;
            float viewW = TabStripRight - TabStripLeft;
            float contentW = _tabContent.sizeDelta.x;
            float range = Mathf.Max(1f, contentW - viewW);
            float center = idx * (TabW + TabGap) + TabW * 0.5f;
            _tabScroll.horizontalNormalizedPosition = Mathf.Clamp01((center - viewW * 0.5f) / range);
        }

        /// <summary>
        /// 燃燈記憶預設全開（2026-12-17 作者）：true ＝ 每個血統三階都當作取得過——不出剪影、名字與說明全顯示；
        /// 要恢復「取得過才揭露」改成 false。只影響這個面板，玩家的取得紀錄（BloodlineMemoryRecords）不受影響。
        /// </summary>
        public static bool RevealAll = true;

        static bool Has(int bloodlineId) => RevealAll || BloodlineMemoryRecords.HasBloodline(bloodlineId);

        static int StageId(BloodlineSeriesDef s, int stage) => s != null ? s.IdOfStage(stage) : 0;

        static int HighestOwnedStage(int seriesId)
        {
            var s = BloodlineSeriesTable.Get(seriesId);
            if (s == null) return 0;
            for (int k = s.StageCount; k >= 1; k--)
                if (Has(s.IdOfStage(k))) return k;
            return 0;
        }

        static int OwnedCount(BloodlineSeriesDef s)
        {
            if (s == null) return 0;
            int n = 0;
            for (int k = 1; k <= s.StageCount; k++)
                if (Has(s.IdOfStage(k))) n++;
            return n;
        }

        /// <summary>第一階的名字一律可以顯示；第二、三階要取得過才顯示，否則「？？？」。</summary>
        string StageNameOf(BloodlineSeriesDef s, int stage)
        {
            int id = StageId(s, stage);
            bool known = stage == 1 || Has(id);
            return known ? BloodlineTable.NameOf(id, "？？？") : T(TxtUnknown, "？？？");
        }

        void RefreshTabs()
        {
            foreach (var t in _tabs)
            {
                var s = BloodlineSeriesTable.Get(t.SeriesId);
                int owned = OwnedCount(s);
                bool sel = t.SeriesId == _seriesId;
                bool any = owned > 0;

                t.SelectedBg.enabled = sel;
                t.Underline.enabled = sel;

                float sz = sel ? 50f : 40f;
                UIBuilder.Anchor(t.Seal.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                                 new Vector2(0, sel ? -9f : -18f), new Vector2(sz, sz));
                t.Seal.color = any ? new Color(SealRed.r, SealRed.g, SealRed.b, sel ? 1f : 0.85f) : new Color(0, 0, 0, 0);
                foreach (var o in t.SealOutline)
                    o.color = any ? new Color(Paper.r, Paper.g, Paper.b, 0.45f) : new Color(Dim.r, Dim.g, Dim.b, 0.5f);
                t.SealText.fontSize = Mathf.RoundToInt(sz * 0.6f);
                t.SealText.color = any ? Paper : new Color(Dim.r, Dim.g, Dim.b, 0.55f);

                t.Name.fontSize = sel ? 18 : 16;
                t.Name.color = sel ? Gold : any ? new Color(Paper.r, Paper.g, Paper.b, 0.75f) : new Color(Dim.r, Dim.g, Dim.b, 0.6f);

                for (int k = 0; k < t.Pips.Length; k++)
                {
                    bool has = s != null && k < s.StageCount && Has(s.IdOfStage(k + 1));
                    t.Pips[k].sprite = has ? MemorySprites.Circle : MemorySprites.Ring;
                    t.Pips[k].color = new Color(Gold.r, Gold.g, Gold.b, has ? 1f : any ? 0.6f : 0.25f);
                    t.Pips[k].enabled = s != null && k < s.StageCount;
                }
            }
        }

        // ───────────────────────── 套版型 ─────────────────────────

        void Apply()
        {
            var s = BloodlineSeriesTable.Get(_seriesId);
            var mem = MemoryTables.GetBloodline(_seriesId);
            var layout = MemoryTables.GetLayout(mem.LayoutId);

            ApplyBackground(mem);

            if (s == null || layout == null)
            {
                _title.text = s != null ? s.DisplayName : "";
                return;
            }

            // 系列名＋已覺醒
            var e = layout.Get("Title");
            SetTextElement(_title, e, s.DisplayName, SizeOf(e, 160));
            int owned = OwnedCount(s);
            var es = layout.Get("Sub");
            string subText = owned > 0 ? F(T(TxtAwakened, "已覺醒 {0} / {1}"), owned, s.StageCount) : T(TxtNotAwakened, "尚未覺醒");
            SetTextElement(_sub, es, subText, SizeOf(es, 15));

            // 三階立繪
            var db = DramaTalkDatabase.Instance;
            for (int i = 0; i < _stages.Length; i++)
            {
                int stage = i + 1;
                var v = _stages[i];
                var el = layout.Get("Stage" + stage);
                bool exists = stage <= s.StageCount && el != null;
                v.Root.gameObject.SetActive(exists);
                if (!exists)
                {
                    if (stage <= s.StageCount && el == null)
                        Debug.LogWarning($"[BurningLampMemoryPanel] 版型「{layout.LayoutId}」缺 Stage{stage}，第 {stage} 階不顯示。");
                    continue;
                }
                v.Order = el.Order;

                int id = StageId(s, stage);
                var def = BloodlineTable.Get(id);
                bool has = Has(id);
                bool sel = stage == _stageNo;

                // 圖：燃燈記憶專用圖（作者 2026-12-17：每一階都重畫 UI 專用素材）＞ 對話立繪
                Sprite sp = LoadArt(mem.StageArt[i]);
                if (sp == null && db != null && def != null)
                    sp = db.ResolveIntroPortrait(string.IsNullOrEmpty(def.SpriteFolder) ? "Base" : def.SpriteFolder.Trim());
                // 沒取得：有專用剪影圖就用它（原色），沒有就把上面那張圖乘上剪影色
                Sprite sil = has ? null : LoadArt(mem.StageSilhouette[i]);
                PlacePortrait(v, sil != null ? sil : sp, sp != null ? sp : sil, el);   // 剪影圖跟原圖同畫布：一律用原圖量位置，換圖不跳

                if (!has) v.Portrait.color = sil != null ? Color.white : mem.SilhouetteColor;
                else v.Portrait.color = sel ? Color.white : OwnedDim;
                v.Glow.enabled = sel && has && sp != null;
                UpdateStroke(v, sel && has && v.Portrait.enabled ? v.Portrait.sprite : null);

                // 名字標籤
                var lb = layout.Get("Label" + stage);
                v.Label.gameObject.SetActive(lb != null);
                v.PlateBody.gameObject.SetActive(lb != null && lb.Vertical);
                if (lb != null)
                {
                    string name = StageNameOf(s, stage);
                    int fs = SizeOf(lb, 24) + (sel ? 4 : 0);
                    v.Label.color = sel ? Gold : (has || stage == 1) ? new Color(Paper.r, Paper.g, Paper.b, 0.75f) : new Color(Paper.r, Paper.g, Paper.b, 0.6f);
                    SetTextElement(v.Label, lb, name, fs);
                    if (lb.Vertical) PlaceLabelPlate(v, lb, name, fs, sel);
                }
            }
            // 前後順序：Order 小的先畫（在後面）
            // （三階的根物件是 _stage 底下最前面的三個子物件，排在說明底框之前）
            var ordered = _stages.OrderBy(x => x.Order).ToList();
            for (int j = 0; j < ordered.Count; j++) ordered[j].Root.SetSiblingIndex(j);

            // 說明底框
            var ep = layout.Get("Panel");
            bool showPanel = ep != null && ep.W > 0 && ep.H > 0;
            _panelBox.gameObject.SetActive(showPanel);
            if (showPanel) Place(_panelBox.rectTransform, ep.X, ep.Y, ep.W, ep.H);

            // 說明文字
            var ed = layout.Get("Desc");
            _descRoot.gameObject.SetActive(ed != null);
            if (ed != null)
            {
                Place(_descRoot, ed.X, ed.Y, ed.W, ed.H);
                int id = StageId(s, _stageNo);
                bool has = Has(id);
                _descName.text = F("{0} · {1}", T(TxtNumeralBig + _stageNo - 1, _stageNo.ToString()), StageNameOf(s, _stageNo));
                float nameW = _descName.preferredWidth;
                _descSub.rectTransform.anchoredPosition = new Vector2(nameW + 24f, -2f);
                _descSub.text = F(T(TxtStageOf, "{0} · 第{1}階"), s.DisplayName, T(TxtNumeralSmall + _stageNo - 1, _stageNo.ToString()));
                _descBody.text = has ? T(MemoryTables.DetailLangId(_seriesId, _stageNo), "")
                                     : T(MemoryTables.HintLangId(_seriesId, _stageNo), "");
                _descScroll.verticalNormalizedPosition = 1f;
            }

            // 屬性欄
            var et = layout.Get("Stats");
            bool showStats = et != null && et.W > 0 && et.H > 0;
            _statsRoot.gameObject.SetActive(showStats);
            if (showStats) Place(_statsRoot, et.X, et.Y, et.W, et.H);
        }

        static Sprite LoadArt(string path) => string.IsNullOrEmpty(path) ? null : UIBuilder.LoadSprite(path);

        void ApplyBackground(MemoryBloodlineDef mem)
        {
            _bgBase.color = mem.SkyBottom;
            _bgSky.color = mem.SkyTop;
            Sprite bg = string.IsNullOrEmpty(mem.Background) ? null : UIBuilder.LoadSprite(mem.Background);
            _bgImage.enabled = bg != null;
            _bgStageImage.enabled = bg != null;
            if (bg != null)
            {
                // 外圈鋪滿那張用模糊壓暗版 <背景>_Fill（tools/memory/make_bg_fill.py 產生）：外圈跟中間那張縮放不同，
                // 畫面不是 16:9 時用原圖會在中間旁邊看到放大的同一物件（2026-12-19 夜鴉出現兩個黑日）。沒有 _Fill 就退回原圖。
                var fill = Resources.Load<Sprite>(mem.Background + "_Fill");
                _bgImage.sprite = fill != null ? fill : bg;
                _bgStageImage.sprite = bg;
                _bgFitter.aspectRatio = bg.rect.width / Mathf.Max(1f, bg.rect.height);
            }
        }

        /// <summary>
        /// 立繪依「看得見的身體」對位：X＝身體水平中心、Y＝腳底、H＝身體高度（立繪四周的透明邊不算，
        /// 用 <see cref="IconFit.ContentPx"/> 量）。沒有立繪時只留一塊點選範圍。
        /// </summary>
        void PlacePortrait(StageView v, Sprite sp, Sprite measure, MemoryLayoutElement el)
        {
            if (measure == null) measure = sp;
            float h = Mathf.Max(1f, el.H);
            if (sp == null)
            {
                v.Portrait.enabled = false;
                v.Glow.enabled = false;
                Place(v.Hit, el.X - h * 0.25f, el.Y - h, h * 0.5f, h);
                return;
            }

            v.Portrait.enabled = true;
            v.Portrait.sprite = sp;
            var c = IconFit.ContentPx(measure);   // 相對 sprite rect 左下角的像素
            float k = h / Mathf.Max(1f, c.height);
            float w = measure.rect.width * k, fullH = measure.rect.height * k;
            float left = el.X - c.center.x * k;
            float top = el.Y + c.yMin * k - fullH;   // 腳底（內容下緣）對齊 Y
            Place(v.Portrait.rectTransform, left, top, w, fullH);

            float bodyW = c.width * k;
            Place(v.Hit, el.X - bodyW * 0.5f, el.Y - h, bodyW, h);

            // 選中光暈：身體中心、比身體大一圈
            float gw = Mathf.Max(bodyW, h * 0.6f) * 1.3f, gh = h * 1.25f;
            Place(v.Glow.rectTransform, el.X - gw * 0.5f, el.Y - h * 0.5f - gh * 0.5f, gw, gh);
        }

        /// <summary>文字元素：X＝水平中心、Y＝頂端；Vertical＝一字一行。</summary>
        void SetTextElement(Text t, MemoryLayoutElement e, string text, int fs)
        {
            if (e == null) { t.gameObject.SetActive(false); return; }
            t.gameObject.SetActive(true);
            t.fontSize = fs;
            string shown = e.Vertical ? Verticalize(text) : text;
            t.text = shown;
            int lines = e.Vertical ? Mathf.Max(1, (text ?? "").Length) : 1;
            float lineH = fs * 1.3f * (t.lineSpacing > 0 ? t.lineSpacing : 1f);
            float w = e.Vertical ? fs * 1.4f : Mathf.Max(fs * 4f, t.preferredWidth + fs);
            float h = lineH * lines + fs * 0.3f;
            PlaceCenter(t.rectTransform, e.X, e.Y, w, h);
        }

        static Material StrokeMaterial
        {
            get
            {
                if (_strokeMat != null || _strokeMatTried) return _strokeMat;
                _strokeMatTried = true;
                var sh = Resources.Load<Shader>(StrokeShaderPath);   // 專案慣例：不用 Shader.Find（打包後容易是 null）
                if (sh == null) { Debug.LogWarning("[燃燈記憶] 找不到 " + StrokeShaderPath + "，選中描邊關閉"); return null; }
                _strokeMat = new Material(sh) { hideFlags = HideFlags.DontSave };
                return _strokeMat;
            }
        }

        /// <summary>描邊用的單色複本：先軟光、後硬邊（都在立繪後面）。平常關著，選中才開。</summary>
        Image[] BuildStroke(RectTransform root)
        {
            var imgs = new Image[StrokeSoftDirs + StrokeHardDirs];
            for (int i = 0; i < imgs.Length; i++)
            {
                var img = UIBuilder.Image(root, "Stroke" + i, null, Gold);
                img.raycastTarget = false;
                img.preserveAspect = false;
                img.material = StrokeMaterial;
                img.enabled = false;
                imgs[i] = img;
            }
            return imgs;
        }

        /// <summary>sp＝null 就關掉；否則每份複本對齊立繪、往第 i 個方向偏移。</summary>
        void UpdateStroke(StageView v, Sprite sp)
        {
            bool on = sp != null && StrokeMaterial != null;
            var prt = v.Portrait.rectTransform;
            for (int i = 0; i < v.Stroke.Length; i++)
            {
                var img = v.Stroke[i];
                img.enabled = on;
                if (!on) continue;
                bool soft = i < StrokeSoftDirs;
                int n = soft ? StrokeSoftDirs : StrokeHardDirs;
                int k = soft ? i : i - StrokeSoftDirs;
                float r = soft ? StrokeSoftR : StrokeHardR;
                float ang = k * Mathf.PI * 2f / n;
                img.sprite = sp;
                img.color = new Color(Gold.r, Gold.g, Gold.b, soft ? StrokeSoftA : StrokeHardA);
                var rt = img.rectTransform;
                rt.anchorMin = prt.anchorMin;
                rt.anchorMax = prt.anchorMax;
                rt.pivot = prt.pivot;
                rt.sizeDelta = prt.sizeDelta;
                rt.anchoredPosition = prt.anchoredPosition + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
            }
        }

        /// <summary>名字背板：深色籤牌＋內縮 1px 金框＋上下各一條短吊線與菱形（預覽工具 label_plate 同步）。</summary>
        void BuildLabelPlate(RectTransform root, StageView v)
        {
            v.PlateBody = UIBuilder.Image(root, "LabelPlate", null, PlateFill);
            v.PlateBody.raycastTarget = false;
            var prt = v.PlateBody.rectTransform;
            v.PlateLines = Outline(prt, Gold, 1f, PlateInset);
            v.PlateCords = new Image[2];
            v.PlateGems = new Image[2];
            for (int e = 0; e < 2; e++)
            {
                bool top = e == 0;
                var cord = UIBuilder.Image(prt, top ? "CordTop" : "CordBottom", null, Gold);
                cord.raycastTarget = false;
                var crt = cord.rectTransform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, top ? 1f : 0f);
                crt.pivot = new Vector2(0.5f, top ? 0f : 1f);
                crt.anchoredPosition = Vector2.zero;
                crt.sizeDelta = new Vector2(HairThickness(1f), PlateCord);
                v.PlateCords[e] = cord;

                var gem = UIBuilder.Image(prt, top ? "GemTop" : "GemBottom", null, Gold);
                gem.raycastTarget = false;
                var grt = gem.rectTransform;
                grt.anchorMin = grt.anchorMax = new Vector2(0.5f, top ? 1f : 0f);
                grt.pivot = new Vector2(0.5f, 0.5f);
                grt.anchoredPosition = Vector2.zero;
                grt.sizeDelta = new Vector2(PlateDiamond * 1.4142f, PlateDiamond * 1.4142f);   // 轉 45° 後半對角＝PlateDiamond
                grt.localEulerAngles = new Vector3(0f, 0f, 45f);
                v.PlateGems[e] = gem;
            }
        }

        /// <summary>背板對齊名字的文字框（寬 fs*1.4、高 fs*1.3*字數 + fs*0.3），四周各多 PlatePadX / PlatePadY。</summary>
        void PlaceLabelPlate(StageView v, MemoryLayoutElement e, string text, int fs, bool sel)
        {
            int lines = Mathf.Max(1, (text ?? "").Length);
            float lineH = fs * 1.3f * (v.Label.lineSpacing > 0 ? v.Label.lineSpacing : 1f);
            float w = fs * 1.4f + PlatePadX * 2f;
            float h = lineH * lines + fs * 0.3f + PlatePadY * 2f;
            PlaceCenter(v.PlateBody.rectTransform, e.X, e.Y - PlatePadY, Mathf.Round(w), Mathf.Round(h));

            float a = sel ? PlateGoldSelA : PlateGoldA;
            foreach (var l in v.PlateLines) l.color = new Color(Gold.r, Gold.g, Gold.b, a);
            foreach (var c in v.PlateCords) c.color = new Color(Gold.r, Gold.g, Gold.b, a * 2f / 3f);
            foreach (var g in v.PlateGems) g.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Min(1f, a + 40f / 255f));
        }

        static int SizeOf(MemoryLayoutElement e, int fallback) => e != null && e.FontSize > 0 ? e.FontSize : fallback;

        static string Verticalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length * 2);
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        // ───────────────────────── 小工具 ─────────────────────────

        Text MakeText(Transform parent, string name, string content, int size, Color color, TextAnchor align, bool bold)
        {
            var t = UIBuilder.Text(parent, name, content, size, color, align);
            t.font = bold ? _fontBold : _fontRegular;
            return t;
        }

        /// <summary>左上角定位（設計稿座標：原點左上、往下為正）。</summary>
        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>上緣置中定位：X＝水平中心、Y＝頂端。</summary>
        static void PlaceCenter(RectTransform rt, float cx, float top, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(cx, -top);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>四條細線圍一圈（同 SlotOutline 的作法，線粗不隨大小變）。inset＝往內縮。</summary>
        /// <summary>
        /// 細線框（上下左右 4 條 Image）。粗細以 1920×1080 設計座標計；實際畫面縮小時（CanvasScaler＋FitStage 等比縮放）
        /// 1 設計像素會小於 1 個螢幕像素，Unity 只替「像素中心被蓋到」的像素上色 ⇒ 細線整段消失（2026-12-17 作者：名牌金線缺邊）。
        /// 所以建好後登記起來，由 UpdateHairlines() 依目前縮放補粗到至少 1 個螢幕像素；1920×1080 以上外觀不變。
        /// </summary>
        Image[] Outline(RectTransform target, Color color, float thickness, float inset = 0f)
        {
            var lines = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var img = UIBuilder.Image(target, "Outline" + i, null, color);
                img.raycastTarget = false;
                lines[i] = img;
            }
            _hairlines.Add(new HairlineSet { Lines = lines, Thickness = thickness, Inset = inset });
            LayoutOutline(lines, HairThickness(thickness), inset);
            return lines;
        }

        static void LayoutOutline(Image[] lines, float thickness, float inset)
        {
            for (int i = 0; i < 4; i++)
            {
                if (lines[i] == null) continue;
                var rt = lines[i].rectTransform;
                switch (i)
                {
                    case 0: rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
                            rt.offsetMin = new Vector2(inset, -inset - thickness); rt.offsetMax = new Vector2(-inset, -inset); break;   // 上
                    case 1: rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
                            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, inset + thickness); break;       // 下
                    case 2: rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
                            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(inset + thickness, -inset); break;       // 左
                    default: rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 0.5f);
                            rt.offsetMin = new Vector2(-inset - thickness, inset); rt.offsetMax = new Vector2(-inset, -inset); break;    // 右
                }
            }
        }

        /// <summary>設計粗細 → 實際要用的粗細：至少 1 個螢幕像素（_hairPpu＝每設計像素對應幾個螢幕像素，還沒量到時當 1）。</summary>
        float HairThickness(float designThickness)
        {
            float ppu = _hairPpu > 0f ? _hairPpu : 1f;
            return Mathf.Max(designThickness, 1f / ppu);
        }

        /// <summary>每幀量一次縮放，變了才重排所有細線（名牌金線與吊繩、說明框、ESC 框、頁籤印章框）。</summary>
        void UpdateHairlines()
        {
            var canvas = _stage != null ? _stage.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            var root = canvas.rootCanvas;
            float rootScale = root.transform.lossyScale.x;
            if (rootScale <= 0f) return;
            float ppu = _stage.lossyScale.x / rootScale * root.scaleFactor;
            if (ppu <= 0f || Mathf.Abs(ppu - _hairPpu) < 0.0005f) return;
            _hairPpu = ppu;
            _hairlines.RemoveAll(h => h.Lines[0] == null);   // 頁籤重建時舊的框已銷毀
            foreach (var h in _hairlines) LayoutOutline(h.Lines, HairThickness(h.Thickness), h.Inset);
            float cordW = HairThickness(1f);
            foreach (var v in _stages)
                if (v != null && v.PlateCords != null)
                    foreach (var c in v.PlateCords)
                        if (c != null) c.rectTransform.sizeDelta = new Vector2(cordW, PlateCord);
        }

        sealed class HairlineSet { public Image[] Lines; public float Thickness; public float Inset; }

        static string T(int id, string fallback)
        {
            string s = null;
            try { s = Language.GetText(id); } catch { }
            if (string.IsNullOrEmpty(s) || s.StartsWith("[lang:")) return fallback;
            return s.Replace("\\n", "\n");
        }

        static string F(string fmt, params object[] args)
        {
            try { return string.Format(fmt, args); }
            catch { return fmt; }
        }
    }

    /// <summary>燃燈記憶用到的程序產生小圖（圓點、圓環、光暈、漸層）。一次產生、整個遊戲共用。</summary>
    static class MemorySprites
    {
        static Sprite _circle, _ring, _glow, _vFade, _vFadeUp, _hFadeRight, _hFadeBoth;

        public static Sprite Circle => _circle ? _circle : (_circle = MakeDisc(32, 0f));
        public static Sprite Ring => _ring ? _ring : (_ring = MakeDisc(32, 0.62f));
        public static Sprite RadialGlow => _glow ? _glow : (_glow = MakeGlow(128));
        /// <summary>上 1 → 下 0。</summary>
        public static Sprite VerticalFade => _vFade ? _vFade : (_vFade = MakeRamp(false, t => 1f - t));
        /// <summary>下深上淺的壓暗：底部 0.92、中段 0.55、頂端 0。</summary>
        public static Sprite VerticalFadeUp => _vFadeUp ? _vFadeUp : (_vFadeUp = MakeRamp(false, t =>
            t < 0.55f ? Mathf.Lerp(0f, 0.55f, t / 0.55f) : Mathf.Lerp(0.55f, 0.92f, (t - 0.55f) / 0.45f)));
        /// <summary>左 1 → 右 0。</summary>
        public static Sprite HorizontalFadeRight => _hFadeRight ? _hFadeRight : (_hFadeRight = MakeRamp(true, t => 1f - t));
        /// <summary>兩端 0、中間 1（細線兩頭淡出）。</summary>
        public static Sprite HorizontalFadeBoth => _hFadeBoth ? _hFadeBoth : (_hFadeBoth = MakeRamp(true, t =>
            Mathf.Clamp01(Mathf.Min(t, 1f - t) / 0.2f)));

        static Sprite MakeDisc(int size, float innerRatio)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            float r = size * 0.5f, inner = r * innerRatio;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float a = Mathf.Clamp01(r - d);                       // 外緣抗鋸齒
                    if (innerRatio > 0f) a *= Mathf.Clamp01(d - inner);   // 內緣挖空
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static Sprite MakeGlow(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            float r = size * 0.5f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>一維漸層。horizontal=false 時 t＝由上(0)往下(1)；true 時 t＝由左(0)往右(1)。f(t) 回傳 alpha。</summary>
        static Sprite MakeRamp(bool horizontal, System.Func<float, float> f)
        {
            const int n = 256;
            int w = horizontal ? n : 2, h = horizontal ? 2 : n;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // 貼圖的 y 是由下往上，換成「由上往下」的 t
                    float t = horizontal ? (x + 0.5f) / n : 1f - (y + 0.5f) / n;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(t)) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
