using System;
using System.Collections.Generic;
using COM3D2.MotionTimelineEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>キャラの選択・ON/OFF・共通と部位グループごとの調整値・対象スロット・瞳の光沢のウィンドウ</summary>
    public sealed class MToonMaidWindow : DockableWindowBase
    {
        public const int DefaultWidth = 380;
        public const int DefaultHeight = 640;

        private const int WindowId = 0x4D546F6E;
        private const float RowHeight = 20f;
        private const float LabelWidth = 110f;
        private const float TabWidth = 52f;
        private const float ResetButtonWidth = 200f;
        private const float MaidComboMinWidth = 110f;
        /// <summary>キャラの一覧の行で、名前の幅に足すチェックマークと左右の余白の幅（px）</summary>
        private const float MaidComboPadding = 36f;
        private const float OverrideToggleWidth = 20f;
        private const float CentimetersPerMeter = 100f;
        private const float ScrollTopSpace = 5f;
        private const int CommonTab = 0;
        private const int EyeTab = 5;
        private const int PresetTab = 6;

        private static readonly string[] TabLabels = { "共通", "肌", "顔", "髪", "衣装", "瞳", "プリセット" };
        private static readonly string[] ResolutionLabels = Array.ConvertAll(HairShadowProjection.Resolutions, r => r.ToString());
        private const float ChoiceWidth = 50f;
        private const float DataTabWidth = 24f;
        private const float DataButtonWidth = 44f;
        private const float PairResetButtonWidth = 20f;
        private const float PairDragSensitivity = 0.002f;
        private const float PresetNameLabelWidth = 40f;
        private const float SectionSpace = 6f;
        private const float SectionButtonWidth = 70f;
        private static readonly Color SectionColor = Color.white;
        private static GUIStyle _sectionStyle;

        private readonly IMToonMaidHost _host;
        private readonly WindowPlacementConfig _placement;
        private readonly GUIView _rootView = new GUIView();
        private readonly GUIView _contentView = new GUIView();
        private readonly GUIComboBox<Maid> _maidComboBox = new GUIComboBox<Maid>();
        private readonly List<string> _slots = new List<string>();
        private readonly GroupSettings _default = GroupSettings.CreateDefault();
        private readonly EyeSettings _eyeDefault = EyeSettings.CreateDefault();
        private readonly EyeHighlightSettings _newHighlight = EyeSettings.CreateNewHighlight();
        private readonly EyeHighlightSettings _emptyHighlight = EyeSettings.CreateNewHighlight();
        private int _width = DefaultWidth;
        private int _height = DefaultHeight;
        private int _tab = CommonTab;
        private bool _showCelDetails;
        private readonly float[] _tabWidths = new float[TabLabels.Length];
        private readonly float[] _eyeSubTabWidths = new float[EyeSubTabLabels.Length];
        private readonly bool[] _tabWrapsBefore = new bool[TabLabels.Length];
        private readonly bool[] _eyeSubTabWrapsBefore = new bool[EyeSubTabLabels.Length];
        private MaidSettings _settings;
        private PartGroup? _editGroup;
        private bool _groupChanged;
        private bool _targetsChanged;
        private bool _eyeChanged;
        private bool? _enabledRequest;
        private bool _baseEnabled = true;
        private int _highlightIndex;
        private enum EyeSubTab { Shade, Highlight, Color, Sclera, Preset }
        private static readonly EyeSubTab[] AllEyeSubTabs = { EyeSubTab.Shade, EyeSubTab.Highlight, EyeSubTab.Color, EyeSubTab.Sclera, EyeSubTab.Preset };
        private static readonly EyeSubTab[] AvailableEyeSubTabs = { EyeSubTab.Shade, EyeSubTab.Highlight, EyeSubTab.Sclera, EyeSubTab.Preset };
        private static readonly string[] EyeSubTabLabels = { "影・明るさ", "ハイライト", "瞳の色", "白目", "プリセット" };
        private static readonly string[] AvailableEyeSubTabLabels = { "影・明るさ", "ハイライト", "白目", "プリセット" };
        private int _eyeSubTabIndex;
        private EyeSubTab _eyeSubTab = EyeSubTab.Shade;
        private Maid _eyeColorMaid;
        private EyeColorSide _eyeColorSide;
        private EyeColorValues _eyeColorValues;
        private bool _eyeColorWritePending;
        private bool _eyeColorSidePending;
        private bool _eyeColorWarned;
        private readonly EyePickedColor _eyeMainPicked = new EyePickedColor();
        private readonly EyePickedColor _eyeShadowPicked = new EyePickedColor();
        private Maid _eyeColorShownMaid;
        private EyeColorSide _eyeColorShownSide;
        private readonly EyeColorBaselines _eyeColorBaselines = new EyeColorBaselines();
        private EyeColorSnapshot _eyeColorRestore;
        private bool _eyeColorRestorePending;
        private MaidSettings _eyeColorSettings;
        private static readonly string[] EyeColorSideLabels = { "左右", "左", "右" };
        private const string EyeMainColorKey = "瞳/瞳の色/メイン";
        private const string EyeShadowColorKey = "瞳/瞳の色/影";
        private object _shownPresets;
        private readonly PresetListState _eyePresetState = new PresetListState();
        private readonly PresetListState _presetState = new PresetListState();

        protected override int windowId => WindowId;
        protected override string windowTitle => "MToonMaid";
        protected override int minWidth => 380;
        protected override int minHeight => 320;

        public MToonMaidWindow(IMToonMaidHost host, WindowPlacementConfig placement)
        {
            _host = host;
            _placement = placement;
            windowIndex = 0;
            _maidComboBox.getName = (maid, index) => maid != null && maid.status != null ? CharacterList.DisplayName(maid) : "";
        }

        protected override void LoadPlacement(out int x, out int y, out int width, out int height)
        {
            _placement.Load(out x, out y, out width, out height);
        }

        protected override void StorePlacement(int x, int y, int width, int height)
        {
            _placement.Store(x, y, width, height);
        }

        public override void Init()
        {
            base.Init();
            _width = (int)localWindowRect.width;
            _height = (int)localWindowRect.height;
            InitView();
        }

        public override void Update()
        {
            base.Update();
            _placement.FlushIfReleased();
            // GUI の描画中にゲームへ書く案は採らない。瞳のテクスチャの作り直しと Blit が GUI の描画中に走る。
            FlushEyeColor();
        }

        public override void OnChangedSceneLevel(Scene scene, LoadSceneMode sceneMode)
        {
            base.OnChangedSceneLevel(scene, sceneMode);
            if (sceneMode == LoadSceneMode.Single)
            {
                _eyeColorBaselines.Clear();
                _eyeColorRestorePending = false;
                _eyeColorSidePending = false;
                _eyeColorWritePending = false;
                _eyeColorMaid = null;
                _eyeColorSettings = null;
                _eyeColorShownMaid = null;
                CloseEyeColorPickers();
            }
        }

        private void FlushEyeColor()
        {
            var maid = _eyeColorMaid;
            var restore = _eyeColorRestorePending;
            var side = _eyeColorSidePending;
            var write = _eyeColorWritePending;
            _eyeColorRestorePending = false;
            _eyeColorSidePending = false;
            _eyeColorWritePending = false;
            if (!(restore || side || write) || !CharacterEyeColor.IsAvailable(maid) || _eyeColorSettings == null)
            {
                return;
            }
            try
            {
                if (restore)
                {
                    MaidEyeColor.Restore(maid, _eyeColorSettings, _eyeColorRestore);
                    _host.NotifyEyeChanged(maid);
                    return;
                }
                if (side)
                {
                    MaidEyeColor.SetSide(maid, _eyeColorSettings, _eyeColorSide);
                    _host.NotifyEyeChanged(maid);
                }
                if (write)
                {
                    MaidEyeColor.Write(maid, _eyeColorSide, _eyeColorValues);
                }
            }
            catch (Exception e)
            {
                if (!_eyeColorWarned)
                {
                    _eyeColorWarned = true;
                    Plugin.Log.LogWarning("瞳の色を変えられませんでした: " + e);
                }
            }
        }

        protected override void OnSizeChanged(int width, int height)
        {
            _width = width;
            _height = height;
            InitView();
        }

        private void InitView()
        {
            _rootView.Init(0, 0, _width, _height);
            _contentView.Init(FRAME, HEADER_HEIGHT, _width - FRAME * 2, _height - HEADER_HEIGHT - FRAME);
            _contentView.parent = _rootView;
        }

        protected override void DrawContent()
        {
            _rootView.ResetLayout();
            DrawMain(_contentView);
            ComboBoxPopupWindow.instance.ProcessFocus(_rootView, this);
        }

        private void DrawMain(GUIView view)
        {
            view.ResetLayout();
            var presetsBefore = _shownPresets;
            _shownPresets = null;
            _baseEnabled = !ComboBoxPopupWindow.instance.IsOpenFor(this);
            view.SetEnabled(_baseEnabled);

            if (!_host.IsShaderAvailable)
            {
                // 1 行のまま出す案は採らない。gsLabel は折り返さず、ウィンドウの最小幅で文の末尾が切れる
                view.DrawLabel("シェーダーを読み込めないため、\nMToon への置き換えは行いません。ログを確認してください", -1, RowHeight * 2);
            }

            var maids = _host.GetActiveMaids();
            SyncMaidItems(maids);
            if (_maidComboBox.items.Count == 0)
            {
                view.DrawLabel("対象のキャラがいません", -1, RowHeight);
                return;
            }

            _maidComboBox.DrawButton("キャラ", view);
            var maid = _maidComboBox.currentItem;
            if (maid == null || maid.status == null)
            {
                return;
            }

            _settings = _host.GetSettings(maid);
            view.BeginHorizontal();
            const string enabledLabel = "MToon にする";
            view.DrawToggle(enabledLabel, _settings.enabled, GUIView.CalcWidthCached(GUIView.gsToggle, enabledLabel), RowHeight, v => _enabledRequest = v,
                "このキャラのマテリアルを MToon のシェーダーに置き換える\nOFF で元のシェーダーへ戻す");
            view.DrawLabel("変換済みマテリアル: " + _host.GetConvertedCount(maid), -1, RowHeight, style: GUIView.gsLabelRight);
            view.EndLayout();
            view.DrawHorizontalLine();

            _tab = DrawWrappedTabs(view, TabLabels, _tabWidths, _tabWrapsBefore, _tab);
            var eyeTab = _tab == EyeTab;
            _editGroup = null;
            var presetTab = _tab == PresetTab;
            if (!eyeTab && !presetTab && _tab != CommonTab)
            {
                _editGroup = (PartGroup)(_tab - 1);
            }
            if (eyeTab)
            {
                var eye = _settings.eye;
                view.DrawToggle("瞳を光沢のシェーダーにする", eye.enabled, -1, RowHeight, _host.IsEyeGlossAvailable && _baseEnabled, v =>
                {
                    eye.enabled = v;
                    _eyeChanged = true;
                }, "瞳を専用のシェーダーに置き換え、影・明るさ・ハイライトを足せるようにする\nOFF では影・明るさ・ハイライトの設定が効かない");
                var colorAvailable = CharacterEyeColor.IsAvailable(maid);
                var tabs = colorAvailable ? AllEyeSubTabs : AvailableEyeSubTabs;
                var labels = colorAvailable ? EyeSubTabLabels : AvailableEyeSubTabLabels;
                if (_eyeSubTabIndex < 0 || _eyeSubTabIndex >= tabs.Length)
                    _eyeSubTabIndex = 0;
                _eyeSubTabIndex = DrawWrappedTabs(view, labels, _eyeSubTabWidths, _eyeSubTabWrapsBefore, _eyeSubTabIndex);
                _eyeSubTab = tabs[_eyeSubTabIndex];
            }
            if (presetTab)
            {
                ShowPresets(_host.Presets, _presetState, presetsBefore);
            }
            else if (eyeTab && _eyeSubTab == EyeSubTab.Preset)
            {
                ShowPresets(_host.EyePresets, _eyePresetState, presetsBefore);
            }

            view.DrawHorizontalLine(Color.gray);
            view.AddSpace(ScrollTopSpace);
            view.BeginScrollView();
            if (presetTab)
            {
                DrawPresets(view);
            }
            else if (eyeTab)
            {
                if (_eyeSubTab == EyeSubTab.Preset)
                {
                    DrawEyePresets(view, maid);
                }
                else if (_eyeSubTab == EyeSubTab.Color)
                {
                    DrawEyeColor(view, maid);
                }
                else if (_eyeSubTab == EyeSubTab.Sclera)
                {
                    DrawScleraShadow(view, maid, _settings.eye, _eyeDefault);
                    DrawEyeResetButton(view);
                }
                else
                {
                    DrawEyeSettings(view);
                    DrawEyeResetButton(view);
                }
            }
            else
            {
                DrawSettings(view);
                DrawResetButton(view);
                if (_editGroup.HasValue)
                {
                    DrawSlots(view, maid, _editGroup.Value);
                }
            }
            view.EndScrollView();

            Commit(maid);
        }

        private int DrawWrappedTabs(GUIView view, string[] labels, float[] widths, bool[] wrapsBefore, int current)
        {
            var maxWidth = view.viewRect.width - view.currentPos.x - view.padding.x;
            var rows = 1;
            var rowWidth = 0f;
            var totalWidth = 0f;
            for (var i = 0; i < labels.Length; i++)
            {
                var width = Mathf.Max(TabWidth, GUIView.CalcWidthCached(GUIView.gsButton, labels[i]));
                widths[i] = width;
                var wraps = rowWidth > 0f && rowWidth + width > maxWidth;
                wrapsBefore[i] = wraps;
                if (wraps)
                {
                    rows++;
                    rowWidth = 0f;
                }
                rowWidth += width;
                totalWidth += width;
            }

            view.BeginSubView(view.GetDrawRect(Mathf.Min(totalWidth, maxWidth), RowHeight * rows), GUIView.LayoutDirection.Horizontal);
            var sub = view.subView;
            for (var i = 0; i < labels.Length; i++)
            {
                if (wrapsBefore[i])
                {
                    sub.EndLayout();
                    sub.BeginLayout(GUIView.LayoutDirection.Horizontal);
                }
                if (sub.DrawButton(labels[i], widths[i], RowHeight, true, i == current ? GUIView.option.accentColor : Color.white))
                {
                    current = i;
                }
            }
            view.EndSubView();
            view.AddSpace(5);
            return current;
        }

        private void SyncMaidItems(List<Maid> maids)
        {
            var current = _maidComboBox.currentItem;
            _maidComboBox.items.Clear();
            var width = MaidComboMinWidth;
            foreach (var maid in maids)
            {
                if (maid != null && maid.status != null)
                {
                    _maidComboBox.items.Add(maid);
                    width = Mathf.Max(width, GUIView.CalcWidthCached(GUIView.gsLabel, CharacterList.DisplayName(maid)) + MaidComboPadding);
                }
            }
            _maidComboBox.buttonSize.x = width;
            _maidComboBox.contentSize.x = width;
            var index = current != null ? _maidComboBox.items.IndexOf(current) : -1;
            _maidComboBox.currentIndex = index >= 0 ? index : 0;
        }

        private void DrawCelDetails(GUIView view, GroupSettings shown, GroupSettings def)
        {
            view.DrawLabel("0 で効果なし、1 で従来の強さ", -1, RowHeight);
            Slider(view, GroupSettingKeys.CelColorTone, "色調補正", "全体の明暗差を抑え、セル画の色味に寄せる",
                shown.celColorTone, 0f, 1f, def.celColorTone, (s, v) => s.celColorTone = v);
            Slider(view, GroupSettingKeys.CelIndoor, "屋内の陰影", "屋内の環境光の一部を主光源として使う",
                shown.celIndoor, 0f, 1f, def.celIndoor, (s, v) => s.celIndoor = v);
            if (_editGroup == PartGroup.Skin || _editGroup == PartGroup.Costume)
            {
                Slider(view, GroupSettingKeys.CelShadowShift, "明るい面の拡大", "照明の影の境界をずらして明るい面を広げる",
                    shown.celShadowShift, 0f, 2f, _default.celShadowShift, (s, v) => s.celShadowShift = v);
                Slider(view, GroupSettingKeys.CelShadowFade, "影を薄める", "描き込みと重なる主光源の影を薄くする",
                    shown.celShadowFade, 0f, 2f, _default.celShadowFade, (s, v) => s.celShadowFade = v);
                Slider(view, GroupSettingKeys.CelOutlineBoost, "線の太さ補正", "ゲームの太さがオフのときに輪郭線を太くする",
                    shown.celOutlineBoost, 0f, 2f, _default.celOutlineBoost, (s, v) => s.celOutlineBoost = v);
            }
            if (_editGroup == PartGroup.Skin)
            {
                Slider(view, GroupSettingKeys.CelSkinFlat, "肌の平坦化", "基準の肌色に近づけて細かな色むらを減らす",
                    shown.celSkinFlat, 0f, 1f, _default.celSkinFlat, (s, v) => s.celSkinFlat = v);
                Slider(view, GroupSettingKeys.CelSkinDetail, "描き込みの保持", "平坦化しても濃い影と明るい光を残す",
                    shown.celSkinDetail, 0f, 1f, _default.celSkinDetail, (s, v) => s.celSkinDetail = v);
                Slider(view, GroupSettingKeys.CelSkinSoft, "境界をぼかす", "照明の影の境界を柔らかくする",
                    shown.celSkinSoft, 0f, 2f, _default.celSkinSoft, (s, v) => s.celSkinSoft = v);
                Slider(view, GroupSettingKeys.CelSkinEdge, "肌の反射光", "手以外の肌の縁に反射光を入れる",
                    shown.celSkinEdge, 0f, 2f, _default.celSkinEdge, (s, v) => s.celSkinEdge = v);
                Slider(view, GroupSettingKeys.CelHandEdge, "手指の反射光", "手と指の縁に反射光を入れる",
                    shown.celHandEdge, 0f, 2f, _default.celHandEdge, (s, v) => s.celHandEdge = v);
                Slider(view, GroupSettingKeys.CelNail, "爪の光沢", "爪の細いハイライトの強さ",
                    shown.celNail, 0f, 2f, _default.celNail, (s, v) => s.celNail = v);
                DrawSection(view, "肌の血色");
                Slider(view, GroupSettingKeys.CelBlush, "血色の強さ", "肩から腕、肩甲骨、太もも、膝に加える赤みの全体量",
                    shown.celBlush, 0f, 2f, _default.celBlush, (s, v) => s.celBlush = v);
                Slider(view, GroupSettingKeys.CelShoulderBlush, "肩の赤み", "左右の赤みを血色の強さに対する倍率で調整する",
                    shown.celShoulderBlush, 0f, 2f, _default.celShoulderBlush, (s, v) => s.celShoulderBlush = v);
                Slider(view, GroupSettingKeys.CelScapulaBlush, "肩甲骨の赤み", "左右の赤みを血色の強さに対する倍率で調整する",
                    shown.celScapulaBlush, 0f, 2f, _default.celScapulaBlush, (s, v) => s.celScapulaBlush = v);
                Slider(view, GroupSettingKeys.CelUpperArmBlush, "上腕の赤み", "左右の赤みを血色の強さに対する倍率で調整する",
                    shown.celUpperArmBlush, 0f, 2f, _default.celUpperArmBlush, (s, v) => s.celUpperArmBlush = v);
                Slider(view, GroupSettingKeys.CelElbowBlush, "肘の赤み", "左右の赤みを血色の強さに対する倍率で調整する",
                    shown.celElbowBlush, 0f, 2f, _default.celElbowBlush, (s, v) => s.celElbowBlush = v);
                Slider(view, GroupSettingKeys.CelForearmBlush, "前腕の赤み", "左右の赤みを血色の強さに対する倍率で調整する",
                    shown.celForearmBlush, 0f, 2f, _default.celForearmBlush, (s, v) => s.celForearmBlush = v);
                Slider(view, GroupSettingKeys.CelThighBlush, "太ももの赤み", "左右の太もものハイライト周辺に加える赤みを調整する",
                    shown.celThighBlush, 0f, 2f, _default.celThighBlush, (s, v) => s.celThighBlush = v);
                Slider(view, GroupSettingKeys.CelKneeBlush, "膝頭の赤み", "左右の赤みを血色の強さに対する倍率で調整する",
                    shown.celKneeBlush, 0f, 2f, _default.celKneeBlush, (s, v) => s.celKneeBlush = v);
            }
            if (_editGroup == PartGroup.Face)
            {
                Slider(view, GroupSettingKeys.CelNoseFlat, "鼻筋の平坦化", "鼻筋の陰影を周囲の肌色でならす",
                    shown.celNoseFlat, 0f, 1f, _default.celNoseFlat, (s, v) => s.celNoseFlat = v);
                Slider(view, GroupSettingKeys.CelNoseTip, "鼻先の線", "鼻先に短い線を描く",
                    shown.celNoseTip, 0f, 1f, _default.celNoseTip, (s, v) => s.celNoseTip = v);
                Slider(view, GroupSettingKeys.CelFaceEdge, "頬の反射光", "頬からあごに沿って反射光を入れる",
                    shown.celFaceEdge, 0f, 2f, _default.celFaceEdge, (s, v) => s.celFaceEdge = v);
                Slider(view, GroupSettingKeys.CelFaceShadow, "顔の影色補正", "影用テクスチャを補正後の肌色に近づける",
                    shown.celFaceShadow, 0f, 1f, _default.celFaceShadow, (s, v) => s.celFaceShadow = v);
            }
            if (_editGroup == PartGroup.Hair)
            {
                view.DrawLabel("髪のベタ塗りを上げると有効", -1, RowHeight);
                Slider(view, GroupSettingKeys.CelHairTint, "髪の地色補正", "ベタ塗りに元の髪色を戻す",
                    shown.celHairTint, 0f, 1f, _default.celHairTint, (s, v) => s.celHairTint = v);
                Slider(view, GroupSettingKeys.CelHairStroke, "毛束の境界線", "毛束の両縁に描く線の強さ",
                    shown.celHairStroke, 0f, 2f, _default.celHairStroke, (s, v) => s.celHairStroke = v);
                Slider(view, GroupSettingKeys.CelHairDetail, "毛束の細線", "毛束の内側に描く細い線の強さ",
                    shown.celHairDetail, 0f, 2f, _default.celHairDetail, (s, v) => s.celHairDetail = v);
                Slider(view, GroupSettingKeys.CelHairShine, "髪の光沢", "元絵の明るい部分に加える光沢",
                    shown.celHairShine, 0f, 2f, _default.celHairShine, (s, v) => s.celHairShine = v);
                Slider(view, GroupSettingKeys.CelHairBrush, "光沢の形", "横につながる光沢を、毛流れに沿う細い筋にする",
                    shown.celHairBrush, 0f, 1f, _default.celHairBrush, (s, v) => s.celHairBrush = v);
                Slider(view, GroupSettingKeys.CelHairScatter, "光沢のばらつき", "光沢を間引いて位置をずらし、頭を囲む帯に見せない",
                    shown.celHairScatter, 0f, 1f, _default.celHairScatter, (s, v) => s.celHairScatter = v);
                Slider(view, GroupSettingKeys.CelHairKey, "光側の光沢", "主光源側の光沢の強さ",
                    shown.celHairKey, 0f, 2f, _default.celHairKey, (s, v) => s.celHairKey = v);
                Slider(view, GroupSettingKeys.CelHairBounce, "影側の光沢", "0で影側の光沢を消す。髪の縁の光は「髪の反射光」で調整する",
                    shown.celHairBounce, 0f, 2f, _default.celHairBounce, (s, v) => s.celHairBounce = v);
                Slider(view, GroupSettingKeys.CelHairEdge, "髪の反射光", "髪の縁に加える細い光の強さ",
                    shown.celHairEdge, 0f, 2f, _default.celHairEdge, (s, v) => s.celHairEdge = v);
                Slider(view, GroupSettingKeys.CelHairRecess, "奥の髪の影", "顔や首の奥に見える髪を影の面にする",
                    shown.celHairRecess, 0f, 2f, _default.celHairRecess, (s, v) => s.celHairRecess = v);
                Slider(view, GroupSettingKeys.CelHairOverlap, "髪の重なりの影", "手前の毛束の脇に、後ろの毛束へ落ちる影を入れる",
                    shown.celHairOverlap, 0f, 2f, _default.celHairOverlap, (s, v) => s.celHairOverlap = v);
                Slider(view, GroupSettingKeys.CelHairRoot, "根元の淡さ", "根元を淡く、毛先を鮮やかにして、髪の色に変化をつける",
                    shown.celHairRoot, 0f, 2f, _default.celHairRoot, (s, v) => s.celHairRoot = v);
                Slider(view, GroupSettingKeys.CelHairLine, "毛束の線幅補正", "前髪や横髪などに合わせて線を細くする",
                    shown.celHairLine, 0f, 1f, _default.celHairLine, (s, v) => s.celHairLine = v);
                Slider(view, GroupSettingKeys.CelHairFade, "後ろ髪の線抜き", "後ろ髪が重なる内側の線を減らす",
                    shown.celHairFade, 0f, 1f, _default.celHairFade, (s, v) => s.celHairFade = v);
            }
            if (_editGroup == PartGroup.Costume)
            {
                Slider(view, GroupSettingKeys.CelClothFilter, "生地の平滑化", "細かな縞や縫い目のちらつきを抑える",
                    shown.celClothFilter, 0f, 1f, _default.celClothFilter, (s, v) => s.celClothFilter = v);
                Slider(view, GroupSettingKeys.CelClothDark, "濃色の二色化", "暗い布の明暗を二色に寄せる",
                    shown.celClothDark, 0f, 1f, _default.celClothDark, (s, v) => s.celClothDark = v);
                Slider(view, GroupSettingKeys.CelClothPale, "淡色の平坦化", "明るい布の色むらを減らす",
                    shown.celClothPale, 0f, 1f, _default.celClothPale, (s, v) => s.celClothPale = v);
                Slider(view, GroupSettingKeys.CelFrill, "頭のフリル", "頭飾りのフリルの明暗を整える",
                    shown.celFrill, 0f, 1f, _default.celFrill, (s, v) => s.celFrill = v);
                Slider(view, GroupSettingKeys.CelClothFold, "しわの影", "布の折れ目に付ける影の強さ",
                    shown.celClothFold, 0f, 1f, _default.celClothFold, (s, v) => s.celClothFold = v);
                Slider(view, GroupSettingKeys.CelClothSeam, "縫い目の線", "線の強弱に連動する縫い目の強さ",
                    shown.celClothSeam, 0f, 2f, _default.celClothSeam, (s, v) => s.celClothSeam = v);
                Slider(view, GroupSettingKeys.CelClothEdge, "布の追加輪郭", "元の輪郭線がない布の縁に線を加える",
                    shown.celClothEdge, 0f, 2f, _default.celClothEdge, (s, v) => s.celClothEdge = v);
                Slider(view, GroupSettingKeys.CelSheerProtect, "透けた柄の保護", "半透明の下着・水着・靴下で平坦化や縫い目、しわの補正を弱める",
                    shown.celSheerProtect, 0f, 1f, _default.celSheerProtect, (s, v) => s.celSheerProtect = v);
                DrawSection(view, "靴下");
                Slider(view, GroupSettingKeys.CelSockDark, "濃色の縦帯抑制", "透けた濃色の靴下の縦縞を抑える",
                    shown.celSockDark, 0f, 1f, _default.celSockDark, (s, v) => s.celSockDark = v);
                Slider(view, GroupSettingKeys.CelSockLeg, "脚の影補正", "透けた靴下の膝・すね・足首の陰影を整える",
                    shown.celSockLeg, 0f, 1f, _default.celSockLeg, (s, v) => s.celSockLeg = v);
                Slider(view, GroupSettingKeys.CelSockOpaque, "厚手の影補正", "不透明な靴下の明るい面を他の布より広げる",
                    shown.celSockOpaque, 0f, 1f, _default.celSockOpaque, (s, v) => s.celSockOpaque = v);
            }
        }

        /// <summary>共通タブは共通の値を、グループのタブはそのグループに効く項目だけを解決後の値で出す</summary>
        private void DrawSettings(GUIView view)
        {
            var shown = _editGroup.HasValue ? _settings.Resolve(_editGroup.Value) : _settings.common;
            var def = _editGroup.HasValue ? _settings.common : _default;
            var prefix = TabLabels[_tab] + "/";
            var groupOnlyDef = _default;

            if (DrawSectionWithButton(view, "セル画調", _showCelDetails ? "閉じる" : "詳細", true))
            {
                _showCelDetails = !_showCelDetails;
            }
            Slider(view, GroupSettingKeys.CelTone, "セル画調",
                "明暗の差を抑える\n髪のベタ塗りと併用すると毛束の線と光沢を残す",
                shown.celTone, 0f, 1f, def.celTone, (s, v) => s.celTone = v);
            Slider(view, GroupSettingKeys.CelRedness, "セル画の赤み",
                "セル画調の色味と影の赤みを調整する\n0 で元の配色に近づけ、1 で従来の色味に戻す\n頬や肘などの赤みは残る",
                shown.celRedness, 0f, 1f, def.celRedness, (s, v) => s.celRedness = v);
            if (_showCelDetails)
            {
                DrawCelDetails(view, shown, def);
            }
            DrawSection(view, "陰影");
            ColorRow(view, GroupSettingKeys.ShadeColor, true, prefix + "影色", "影色",
                "影側に掛ける色", shown.shadeColor, def.shadeColor, true, s => s.shadeColor);
            Slider(view, GroupSettingKeys.ShadeStrength, "陰影の濃さ",
                "主光源の陰影の濃さ\n0 で影が消えて光側一色、1 より上で影側をさらに濃くする\n追加ライトには効かない",
                shown.shadeStrength, 0f, GroupSettings.MaxShadeStrength, def.shadeStrength, (s, v) => s.shadeStrength = v);
            var gameShadowRate = shown.useGameShadowRate;
            Toggle(view, GroupSettingKeys.GameShadowRate, "ゲームの陰影",
                "ゲームのシェーダーと同じ式で陰影・リム・輪郭線の色を付ける\nOFF では MToon の式で付ける (下の陰影の項目が効く)",
                gameShadowRate, (s, v) => s.useGameShadowRate = v);
            Slider(view, GroupSettingKeys.ShadingShift, "境界のずらし",
                "陰影の境界をずらす量\nプラスで光側が広がり、マイナスで影側が広がる",
                shown.shadingShift, -1f, 1f, def.shadingShift, (s, v) => s.shadingShift = v);
            if (gameShadowRate)
            {
                view.DrawLabel("ON の間、影色・境界・環境光・\n追加ライトの影側には効きません", -1, RowHeight * 2);
            }
            Slider(view, GroupSettingKeys.ShadingToony, "境界の硬さ",
                "陰影の境界の硬さ\n1 でくっきり分かれ、0 でなめらかなグラデーションになる",
                shown.shadingToony, 0f, 1f, def.shadingToony, (s, v) => s.shadingToony = v);
            Slider(view, GroupSettingKeys.GiEqualization, "環境光の均一化",
                "環境光の向きによる明るさの差をならす割合\n1 でどの向きの面も同じ明るさになる",
                shown.giEqualization, 0f, 1f, def.giEqualization, (s, v) => s.giEqualization = v);
            Slider(view, GroupSettingKeys.AdditionalLightShade, "追加ライトの影側",
                "追加ライトが影側を照らす明るさ (光側に対する割合)\n0 で影側を照らさず、1 で光側と同じ明るさ (色は影色)",
                shown.additionalLightShade, 0f, 1f, def.additionalLightShade, (s, v) => s.additionalLightShade = v);
            if (Shows(GroupSettingKeys.HairFlatness))
            {
                Slider(view, GroupSettingKeys.HairFlatness, "髪のベタ塗り",
                    "輪郭テクスチャの色を使って毛束の明暗を抑える\n輪郭テクスチャのない髪には効きません",
                    shown.hairFlatness, 0f, 1f, groupOnlyDef.hairFlatness, (s, v) => s.hairFlatness = v);
            }
            if (Shows(GroupSettingKeys.ReceiveShadows))
            {
                Toggle(view, GroupSettingKeys.ReceiveShadows, "顔が影を受ける", "顔に他の物の落ち影を映す",
                    shown.receiveShadows, (s, v) => s.receiveShadows = v);
                Toggle(view, GroupSettingKeys.CastShadows, "顔が影を落とす", "顔の落ち影を他の物へ落とす",
                    shown.castShadows, (s, v) => s.castShadows = v);
            }
            if (Shows(GroupSettingKeys.FaceHalfShadow))
            {
                DrawFaceHalfShadowSettings(view, shown, groupOnlyDef);
            }
            if (Shows(GroupSettingKeys.HairShadow))
            {
                DrawHairShadowSettings(view, shown, groupOnlyDef);
            }

            DrawSection(view, "リム");
            Toggle(view, GroupSettingKeys.RimColor, "色を上書きする",
                "リムを下の色で描く\nOFF ではゲームのマテリアルのリム色を使う",
                shown.rimColorOverride, (s, v) => s.rimColorOverride = v);
            ColorRow(view, GroupSettingKeys.RimColor, false, prefix + "リム色", "リム色",
                "リムの色 (色を上書きするときだけ効く)", shown.rimColor, def.rimColor, shown.rimColorOverride, s => s.rimColor);
            Slider(view, GroupSettingKeys.RimFresnelPowerScale, "鋭さの倍率",
                "ゲームのリムの鋭さに掛ける倍率\n大きいほどリムが縁へ寄って細くなる",
                shown.rimFresnelPowerScale, 0f, 4f, def.rimFresnelPowerScale, (s, v) => s.rimFresnelPowerScale = v);
            Slider(view, GroupSettingKeys.RimLiftOffset, "持ち上げの加算",
                "ゲームのリムの持ち上げに足す量\nプラスでリムが内側まで広がる",
                shown.rimLiftOffset, -1f, 1f, def.rimLiftOffset, (s, v) => s.rimLiftOffset = v);
            Slider(view, GroupSettingKeys.RimLightingMix, "ライト色の影響",
                "リムにライトの明るさと色を掛ける割合\n0 でライトによらずリム色のまま光る",
                shown.rimLightingMix, 0f, 1f, def.rimLightingMix, (s, v) => s.rimLightingMix = v);

            DrawSection(view, "アウトライン");
            Toggle(view, GroupSettingKeys.OutlineEnabled, "アウトラインを描く",
                "輪郭線を描く\nセル画調の服は「線の強弱」を上げると、元の線がない布にも縁を描く",
                shown.outlineEnabled, (s, v) => s.outlineEnabled = v);
            Toggle(view, GroupSettingKeys.OutlineUseGameWidth, "ゲームの太さ",
                "ゲームと同じ式で線の太さを決める\nOFF では下の幅と頭打ちの距離を使う",
                shown.outlineUseGameWidth, (s, v) => s.outlineUseGameWidth = v);
            Slider(view, GroupSettingKeys.OutlineGameWidthScale, "ゲームの太さの倍率", "ゲームの線の太さに掛ける倍率",
                shown.outlineGameWidthScale, 0f, OutlineParams.MaxGameWidthScale, def.outlineGameWidthScale,
                (s, v) => s.outlineGameWidthScale = v);
            Slider(view, GroupSettingKeys.OutlineWidth, "幅", "線の太さ",
                shown.outlineWidth, 0f, 0.01f, def.outlineWidth, (s, v) => s.outlineWidth = v, FloatFieldType.F4);
            Slider(view, GroupSettingKeys.OutlineAccent, "線の強弱",
                "「ゲームの太さ」がオフのとき、左上の線を細く淡く、右下を太く描く\nセル画調では毛束の細かい線も減らす",
                shown.outlineAccent, 0f, 1f, def.outlineAccent, (s, v) => s.outlineAccent = v);
            Slider(view, GroupSettingKeys.OutlineNearDistance, "頭打ちの距離",
                "カメラがこれより近いと画面上の線の太さを一定にする (m)\nこれより遠いと離れるほど細くなる\n大きくすると遠くの線が太くなり、0 で線が消える",
                shown.outlineNearDistance, 0f, 2f, def.outlineNearDistance, (s, v) => s.outlineNearDistance = v);
            Slider(view, GroupSettingKeys.OutlineLightingMix, "ライト色の影響",
                "線に面の色 (ライトの明るさを含む) を掛ける割合\n0 でライトによらず線の色のまま",
                shown.outlineLightingMix, 0f, 1f, def.outlineLightingMix, (s, v) => s.outlineLightingMix = v);
            Toggle(view, GroupSettingKeys.OutlineColor, "線の色を上書きする",
                "線を下の色で描く\nOFF ではゲームのマテリアルの線の色を使う",
                shown.outlineColorOverride, (s, v) => s.outlineColorOverride = v);
            ColorRow(view, GroupSettingKeys.OutlineColor, false, prefix + "線の色", "線の色",
                "線の色 (線の色を上書きするときだけ効く)", shown.outlineColor, def.outlineColor, shown.outlineColorOverride, s => s.outlineColor);
        }

        private bool Shows(string key)
        {
            return _editGroup.HasValue ? GroupSettingKeys.AppliesTo(key, _editGroup.Value) : !GroupSettingKeys.IsGroupOnly(key);
        }

        private void DrawFaceHalfShadowSettings(GUIView view, GroupSettings shown, GroupSettings def)
        {
            Toggle(view, GroupSettingKeys.FaceHalfShadow, "半面切り替えの影",
                "顔の自分の影を、面の向きではなく光の水平方向の角度で切り替える\n正面寄りの光で影なし、横からで光と反対側の半面、後ろ寄りで顔全体が影になる\n効くのは正面の範囲の面だけで、顎の下や耳は今どおり面の向きで影を付ける\n落ち影・前髪の影・追加ライトは今どおり",
                shown.faceHalfShadow, (s, v) => s.faceHalfShadow = v);
            var editable = shown.faceHalfShadow;
            Slider(view, GroupSettingKeys.FaceHalfAngle, "半面になる角度",
                "頭の正面から光までの水平の角度 (度) がこれを超えると、光と反対側の半面が影になる\n0 では光が正面をまたぐときに影の左右が一瞬で入れ替わる",
                shown.faceHalfAngle, 0f, GroupSettings.MaxFaceHalfAngle, def.faceHalfAngle, (s, v) => s.faceHalfAngle = v, editable: editable);
            Slider(view, GroupSettingKeys.FaceFullAngle, "全面になる角度",
                "頭の正面から光までの水平の角度 (度) がこれを超えると、顔全体が影になる\n半面になる角度より小さいときは半面になる角度として扱う\n180 では光が真後ろをまたぐときに影の左右が一瞬で入れ替わる",
                shown.faceFullAngle, 0f, GroupSettings.MaxFaceHalfAngle, def.faceFullAngle, (s, v) => s.faceFullAngle = v, editable: editable);
            Slider(view, GroupSettingKeys.FaceHalfFadeWidth, "フェード幅",
                "影を切り替える角度の幅 (度)\nこの幅の間で影がなめらかに濃くなり、0 で一瞬で切り替わる\n切り替わる角度から 0 や 180 までの 2 倍より広い分は効かない",
                shown.faceHalfFadeWidth, 0f, GroupSettings.MaxFaceHalfFadeWidth, def.faceHalfFadeWidth, (s, v) => s.faceHalfFadeWidth = v, editable: editable);
            Slider(view, GroupSettingKeys.FaceHalfSoftness, "境目のぼかし",
                "左右の半面の境目をぼかす幅 (cm)\n0 でくっきり分かれる",
                shown.faceHalfSoftness * CentimetersPerMeter,
                0f, GroupSettings.MaxFaceHalfSoftness * CentimetersPerMeter,
                def.faceHalfSoftness * CentimetersPerMeter,
                (s, v) => s.faceHalfSoftness = v / CentimetersPerMeter, editable: editable);
            Slider(view, GroupSettingKeys.FaceFrontAngle, "正面の範囲",
                "顔の正面から面の向きまでの角度 (度) がこれ以内の面だけを半面・全面で切り替える\n外側の顎の下や耳は面の向きで影を付け、境目はなめらかにつなぐ\n180 で顔全体を半面・全面で切り替える",
                shown.faceFrontAngle, 0f, GroupSettings.MaxFaceFrontAngle, def.faceFrontAngle, (s, v) => s.faceFrontAngle = v, editable: editable);
            Slider(view, GroupSettingKeys.FaceFrontShadowStrength, "正面の影の濃さ",
                "正面の範囲の半面・全面の影の濃さ\n1 で影色まで暗くなり、0 で影が消える\n顎の下や耳の影・落ち影・前髪の影は変わらない",
                shown.faceFrontShadowStrength, 0f, GroupSettings.MaxFaceFrontShadowStrength, def.faceFrontShadowStrength, (s, v) => s.faceFrontShadowStrength = v, editable: editable);
        }

        private void DrawHairShadowSettings(GUIView view, GroupSettings shown, GroupSettings def)
        {
            var editable = _host.IsHairShadowAvailable;
            DrawSection(view, "前髪の影");
            if (!editable)
            {
                view.DrawLabel("前髪の影のシェーダーを読めないため使えません (ログを確認してください)", -1, RowHeight);
            }
            Slider(view, GroupSettingKeys.HairShadow, "強さ", "前髪が顔へ落とす影の濃さ\n0 で影を作らない\n1 より上では影の中だけ陰影の濃さを掛け増し、2 で影の中の陰影の濃さが 2 倍になる",
                shown.hairShadow, 0f, GroupSettings.MaxHairShadow, def.hairShadow, (s, v) => s.hairShadow = v, editable: editable);
            Toggle(view, GroupSettingKeys.HairShadowMode, "ライトの向きに合わせる",
                "主光源の向きから影を落とす\nOFF では頭の正面から落とし、ライトの向きによらない",
                shown.hairShadowMode == HairShadowMode.Light, (s, v) => s.hairShadowMode = v ? HairShadowMode.Light : HairShadowMode.Fixed, editable);
            Slider(view, GroupSettingKeys.HairShadowOffsetX, "左右", "影を左右へずらす量 (m)\nメイドから見て右がプラス",
                shown.hairShadowOffsetX, -GroupSettings.MaxHairShadowOffset, GroupSettings.MaxHairShadowOffset, def.hairShadowOffsetX,
                (s, v) => s.hairShadowOffsetX = v, FloatFieldType.F4, editable);
            Slider(view, GroupSettingKeys.HairShadowOffsetY, "上下", "影を上下へずらす量 (m)\n頭の上がプラス",
                shown.hairShadowOffsetY, -GroupSettings.MaxHairShadowOffset, GroupSettings.MaxHairShadowOffset, def.hairShadowOffsetY,
                (s, v) => s.hairShadowOffsetY = v, FloatFieldType.F4, editable);
            ChoiceRow(view, GroupSettingKeys.HairShadowResolution, "解像度", "影を描く画像の一辺の画素数\n大きいほど影の縁が細かくなり、重くなる",
                ResolutionLabels, Array.IndexOf(HairShadowProjection.Resolutions, HairShadowProjection.ClampResolution(shown.hairShadowResolution)),
                (s, i) => s.hairShadowResolution = HairShadowProjection.Resolutions[i], editable);
            Slider(view, GroupSettingKeys.HairShadowSoftness, "ぼかし", "影の縁をぼかす幅 (影を描く画像の画素数)",
                shown.hairShadowSoftness, 0f, GroupSettings.MaxHairShadowSoftness, def.hairShadowSoftness, (s, v) => s.hairShadowSoftness = v, editable: editable);
        }

        private void DrawResetButton(GUIView view)
        {
            if (!_editGroup.HasValue)
            {
                if (view.DrawButton("共通の調整値を既定に戻す", ResetButtonWidth, RowHeight))
                {
                    _settings.common = GroupSettings.CreateDefault();
                    _groupChanged = true;
                }
                return;
            }
            if (view.DrawButton("このグループをリセット", ResetButtonWidth, RowHeight))
            {
                _settings.ResetGroup(_editGroup.Value);
                _groupChanged = true;
            }
        }

        private void DrawSlots(GUIView view, Maid maid, PartGroup group)
        {
            var settings = _settings;
            var slots = _slots;
            slots.Clear();
            slots.AddRange(_host.GetSlotCategories(maid, group));
            var allActive = true;
            for (var i = 0; i < slots.Count; i++)
            {
                allActive &= settings.IsSlotActive(slots[i]);
            }
            if (DrawSectionWithButton(view, "MToon にするスロット", allActive ? "全て OFF" : "全て ON", slots.Count > 0))
            {
                settings.SetSlotsActive(slots, !allActive);
                _targetsChanged = true;
            }
            foreach (var slot in slots)
            {
                view.DrawToggle(slot, settings.IsSlotActive(slot), -1, RowHeight, v =>
                {
                    settings.SetSlotExcluded(slot, !v);
                    _targetsChanged = true;
                }, "このスロットのマテリアルを MToon にする\nOFF では元のシェーダーのまま");
            }
        }

        /// <summary>瞳の行。ON/OFF やシェーダーの有無で行を増減させず無効表示にする (入力欄キャッシュの番号がずれるため)</summary>
        private void DrawEyeSettings(GUIView view)
        {
            var eye = _settings.eye;
            var def = _eyeDefault;
            var editable = _host.IsEyeGlossAvailable && eye.enabled;
            if (!_host.IsEyeGlossAvailable)
            {
                view.DrawLabel("瞳のシェーダーを読めないため、瞳の項目は使えません (ログを確認してください)", -1, RowHeight);
            }
            if (_eyeSubTab == EyeSubTab.Shade)
            {
                DrawEyeShade(view, eye, def, editable);
            }
            else if (_eyeSubTab == EyeSubTab.Highlight)
            {
                DrawEyeHighlights(view, eye, def, editable);
            }
        }

        private void DrawEyeShade(GUIView view, EyeSettings eye, EyeSettings def, bool editable)
        {
            DrawSection(view, "瞳全体");
            EyeSlider(view, "ライトの影響", "瞳にライトの明るさを掛ける割合\n0 でライトによらずテクスチャの色のまま",
                eye.irisLightInfluence, 0f, 1f, def.irisLightInfluence, v => eye.irisLightInfluence = v, editable);
            EyeSlider(view, "虹彩の透明感", "瞳の上に影、下に弧状の反射を重ねる",
                eye.irisLuster, 0f, 1f, def.irisLuster, v => eye.irisLuster = v, editable);
            EyeToggle(view, "瞳色連動にHSVを使う", "虹彩から色相・彩度・明度をずらして影と反射を作る\nオフで従来の色相連動に戻す",
                eye.useIrisHsv, v => eye.useIrisHsv = v, editable);
            EyeToggle(view, "まつ毛を墨色にする", "上下のまつ毛を青みのある黒で描く",
                eye.lashInk, v => eye.lashInk = v, editable);

            DrawSection(view, "上まぶたの影");
            EyeSlider(view, "影の瞳色連動", "上まぶたと虹彩の影に瞳の色を使う割合\n0 で固定色、1 で最大",
                eye.irisShadowTint, 0f, 1f, def.irisShadowTint, v => eye.irisShadowTint = v, editable);
            if (eye.useIrisHsv && eye.irisShadowTint > 0f)
                DrawEyeHsv(view, eye.shadowOffset, def.shadowOffset, editable);
            EyeSlider(view, "強さ", "瞳の上側を影の色で暗くする濃さ",
                eye.upperShadow, 0f, 1f, def.upperShadow, v => eye.upperShadow = v, editable);
            EyeColorRow(view, "瞳/上まぶたの影の色", "色", "瞳の上側に掛ける影の色",
                eye.upperShadowColor, def.upperShadowColor, editable && (!eye.useIrisHsv || eye.irisShadowTint < 1f));
            EyeSlider(view, "高さ", "影が瞳の上端から届く範囲 (瞳の高さに対する割合)",
                eye.upperShadowHeight, 0f, 1f, def.upperShadowHeight, v => eye.upperShadowHeight = v, editable);
            EyeSlider(view, "ぼかし", "影の下端をぼかす幅 (影の高さに対する割合)",
                eye.upperShadowSoftness, 0f, 1f, def.upperShadowSoftness, v => eye.upperShadowSoftness = v, editable);

            DrawSection(view, "下側の明るさ");
            EyeSlider(view, "反射の瞳色連動", "虹彩の下側の光に瞳の色を使う割合\nHSV使用時はハイライトの色を番号ごとに設定",
                eye.irisReflectionTint, 0f, 1f, def.irisReflectionTint, v => eye.irisReflectionTint = v, editable);
            if (eye.useIrisHsv && eye.irisReflectionTint > 0f)
                DrawEyeHsv(view, eye.reflectionOffset, def.reflectionOffset, editable);
            EyeSlider(view, "強さ", "瞳の下側を明るくする強さ",
                eye.lowerGlow, 0f, 1f, def.lowerGlow, v => eye.lowerGlow = v, editable);
            EyeColorRow(view, "瞳/下側の明るさの色", "色", "瞳の下側を明るくする色 (スクリーンで重ねる)",
                eye.lowerGlowColor, def.lowerGlowColor, editable && (!eye.useIrisHsv || eye.irisReflectionTint < 1f));
            EyeSlider(view, "高さ", "明るさが瞳の下端から届く範囲 (瞳の高さに対する割合)",
                eye.lowerGlowHeight, 0f, 1f, def.lowerGlowHeight, v => eye.lowerGlowHeight = v, editable);
            EyeSlider(view, "ぼかし", "明るさの上端をぼかす幅 (明るさの高さに対する割合)",
                eye.lowerGlowSoftness, 0f, 1f, def.lowerGlowSoftness, v => eye.lowerGlowSoftness = v, editable);
        }

        /// <summary>白目の影は瞳のシェーダーとは別の仕組み (MToon10) なので、瞳の光沢の ON/OFF やシェーダーの有無に関係なく編集できる</summary>
        private void DrawScleraShadow(GUIView view, Maid maid, EyeSettings eye, EyeSettings def)
        {
            DrawSection(view, "白目の影");
            if (eye.scleraShadowEnabled && !_host.IsScleraFound(maid))
            {
                view.DrawLabel("白目が見つかりません\n(顔を MToon にしていないか、対応していない顔です)", -1, RowHeight * 2);
            }
            EyeToggle(view, "白目の影を描く", "テクスチャに描かれた白目の影の代わりに、下の設定の影を描く\nOFF ではテクスチャの描き込みのまま",
                eye.scleraShadowEnabled, v => eye.scleraShadowEnabled = v, true);
            var editable = eye.scleraShadowEnabled;
            EyeSlider(view, "強さ", "白目の上側を影の色で暗くする濃さ",
                eye.scleraShadow, 0f, 1f, def.scleraShadow, v => eye.scleraShadow = v, editable);
            EyeColorRow(view, "瞳/白目の影の色", "色", "白目の上側に掛ける影の色 (白目の色に乗算する)",
                eye.scleraShadowColor, def.scleraShadowColor, editable);
            EyeSlider(view, "高さ", "影が白目の上端から届く範囲 (白目の高さに対する割合)",
                eye.scleraShadowHeight, 0f, 1f, def.scleraShadowHeight, v => eye.scleraShadowHeight = v, editable);
            EyeSlider(view, "ぼかし", "影の下端をぼかす幅 (影の高さに対する割合)",
                eye.scleraShadowSoftness, 0f, 1f, def.scleraShadowSoftness, v => eye.scleraShadowSoftness = v, editable);
            EyeSlider(view, "反り", "白目の左右の端ほど影の下端を下げる量 (白目の高さに対する割合)",
                eye.scleraShadowBend, 0f, 1f, def.scleraShadowBend, v => eye.scleraShadowBend = v, editable);
            EyeSlider(view, "ロール", "影の下端を傾ける量 (白目の高さに対する割合)\nプラスで目尻側を下げ、目頭側を同じだけ上げる",
                eye.scleraShadowRoll, -1f, 1f, def.scleraShadowRoll, v => eye.scleraShadowRoll = v, editable);
            EyeSlider(view, "まぶたへの追従", "まぶたを閉じるほど影を下へずらす割合",
                eye.scleraLidFollow, 0f, 1f, def.scleraLidFollow, v => eye.scleraLidFollow = v, editable);
            EyeToggle(view, "白目の色を指定する", "白目の色を下の色にする\nOFF ではテクスチャの白目の白い部分の色",
                eye.scleraColorOverride, v => eye.scleraColorOverride = v, editable);
            EyeColorRow(view, "瞳/白目の色", "白目の色", "白目の地の色",
                eye.scleraColor, def.scleraColor, editable && eye.scleraColorOverride);
        }

        private void DrawEyeHsv(GUIView view, EyeHsvOffset offset, EyeHsvOffset def, bool editable)
        {
            EyeSlider(view, "色相差 (°)", "左右それぞれの虹彩を基準に色相を回す角度",
                offset.hue, -180f, 180f, def.hue, v => offset.hue = v, editable);
            EyeSlider(view, "彩度差 (%)", "虹彩の彩度に加える値。彩度が60%なら、+15 で75%",
                offset.saturation, -100f, 100f, def.saturation, v => offset.saturation = v, editable);
            EyeSlider(view, "彩度倍率", "彩度差を加えた後の彩度に掛ける値。1でそのまま、0で無彩色",
                offset.saturationScale, 0f, 1f, def.saturationScale, v => offset.saturationScale = v, editable);
            EyeSlider(view, "明度差 (%)", "虹彩の明度に加える値。明度が60%なら、-35 で25%",
                offset.value, -100f, 100f, def.value, v => offset.value = v, editable);
        }

        private void DrawEyeHighlights(GUIView view, EyeSettings eye, EyeSettings def, bool editable)
        {
            EyeToggle(view, "eye_hi を消す", "ゲームの瞳のハイライト (eye_hi) を表示しない\n下のハイライトだけで描きたいときに使う",
                eye.hideEyeHighlight, v => eye.hideEyeHighlight = v, editable);

            DrawSection(view, "ハイライト");
            _highlightIndex = HighlightSelection.Clamp(_highlightIndex, eye.highlights.Count);
            DrawHighlightTabs(view, eye, editable);
            var hasHighlight = eye.highlights.Count > 0;
            var h = hasHighlight ? eye.highlights[_highlightIndex] : _emptyHighlight;
            var hd = _newHighlight;
            var hEditable = editable && hasHighlight;
            EyeSlider(view, "強さ", "このハイライトの濃さ",
                h.strength, 0f, 1f, hd.strength, v => h.strength = v, hEditable);
            if (eye.useIrisHsv)
                EyeToggle(view, "虹彩の色を使う", "この光の芯だけを虹彩の色に合わせる。オフで固定色に戻す",
                    h.useIrisColor, v => h.useIrisColor = v, hEditable);
            if (eye.useIrisHsv && h.useIrisColor)
                DrawEyeHsv(view, h.irisOffset, hd.irisOffset, hEditable);
            else
                EyeColorRow(view, "瞳/ハイライト" + (_highlightIndex + 1) + "の色", "色", "ハイライトの内側の色",
                    h.color, hd.color, hEditable);
            PairRow(view, "位置", "瞳の中心からの位置 (瞳の幅を 1 とした値)\nX は画面の右、Y は上がプラス", "X", "Y",
                h.x, h.y, -EyeSettings.MaxHighlightOffset, EyeSettings.MaxHighlightOffset, hd.x, hd.y,
                (a, b) => { h.x = a; h.y = b; }, hEditable);
            PairRow(view, "大きさ", "横幅 (W) と高さ (H) (瞳の幅を 1 とした値)", "W", "H",
                h.width, h.height, 0f, EyeSettings.MaxHighlightSize, hd.width, hd.height,
                (a, b) => { h.width = a; h.height = b; }, hEditable);
            EyeSlider(view, "角の強さ", "0 で楕円、1 で角の丸い四角形",
                h.squareness, 0f, 1f, hd.squareness, v => h.squareness = v, hEditable);
            EyeSlider(view, "ロール", "ハイライトの傾き (度)\n画面上で反時計回りがプラス",
                h.roll, -EyeSettings.MaxHighlightRoll, EyeSettings.MaxHighlightRoll, hd.roll, v => h.roll = v, hEditable);
            EyeColorRow(view, "瞳/ハイライト" + (_highlightIndex + 1) + "のにじみの色", "にじみの色",
                "縁から外へにじむ光の色\nアルファで不透明度を決める", h.glowColor, hd.glowColor, hEditable, true);
            EyeSlider(view, "にじみの強さ", "にじみの濃さの倍率 (1 で等倍)",
                h.glowStrength, 0f, EyeSettings.MaxGlowStrength, hd.glowStrength, v => h.glowStrength = v, hEditable);
            PairRow(view, "にじみの幅", "縁から外へにじませる幅\nW は横、H は縦の向き (瞳の幅を 1 とした値)", "W", "H",
                h.glowWidth, h.glowHeight, 0f, EyeSettings.MaxGlowWidth, hd.glowWidth, hd.glowHeight,
                (a, b) => { h.glowWidth = a; h.glowHeight = b; }, hEditable);

            DrawSection(view, "ハイライト全体");
            EyeSlider(view, "ライトの影響", "ハイライトに主光源と環境光の明るさを掛ける割合\n0 でライトによらず設定した色のまま",
                eye.highlightLightInfluence, 0f, 1f, def.highlightLightInfluence, v => eye.highlightLightInfluence = v, editable);

            DrawSection(view, "ハイライトの動き");
            EyeSlider(view, "視差", "視線の向きに合わせてハイライトを瞳の中でずらす量\nプラスとマイナスでずれる向きが逆になる",
                eye.parallax, -EyeSettings.MaxParallax, EyeSettings.MaxParallax, def.parallax, v => eye.parallax = v, editable);
            EyeSlider(view, "まぶたで中央へ", "まぶたを閉じるほどハイライトを中央の高さへ寄せる割合",
                eye.lidFollow, 0f, 1f, def.lidFollow, v => eye.lidFollow = v, editable);
            EyeSlider(view, "中央の高さ", "まぶたを閉じたときハイライトを寄せる先の高さ\n瞳の中心が 0 で上がプラス (瞳の幅を 1 とした値)",
                eye.lidCenter, -EyeSettings.MaxHighlightOffset, EyeSettings.MaxHighlightOffset, def.lidCenter, v => eye.lidCenter = v, editable);
        }

        /// <summary>虹彩の先頭色を編集する。ゲームへの書き込みは Update まで遅延する。</summary>
        private void DrawEyeColor(GUIView view, Maid maid)
        {
            var pending = _eyeColorWritePending || _eyeColorSidePending || _eyeColorRestorePending;
            if (pending && _eyeColorMaid != maid)
            {
                return;
            }
            var baseline = _eyeColorBaselines.GetOrCapture(maid.status.guid, () => MaidEyeColor.ReadSnapshot(maid, _settings));
            var eye = _settings.eye;
            var editable = eye.colorEnabled;
            if (!pending)
            {
                _eyeColorMaid = maid;
                _eyeColorSettings = _settings;
                var storedSide = _settings.eyeColorSide;
                _eyeColorSide = editable
                    ? MaidEyeColor.ResolveAndStoreSide(maid, _settings)
                    : EyeColorSides.ResolveSide(MaidEyeColor.GetSide(_settings),
                        MaidEyeColor.Read(maid, EyeColorSide.Left), MaidEyeColor.Read(maid, EyeColorSide.Right));
                _eyeColorValues = MaidEyeColor.Read(maid, _eyeColorSide);
                if (storedSide != _settings.eyeColorSide)
                {
                    _eyeChanged = true;
                }
            }
            EyeToggle(view, "瞳の色を変更する", "下の値でゲームの虹彩レイヤーの最初の色を変える\nプリセットにも保存し、ON で保存した瞳のプリセットだけが適用で色も変える\nOFF では瞳の色に触らない",
                eye.colorEnabled, v => eye.colorEnabled = v, true);
            view.SetEnabled(_baseEnabled && editable);
            view.BeginHorizontal();
            view.DrawLabel("変える目", LabelWidth, RowHeight,
                tooltip: "色を変える目\n左右は両目を同じ色にし、左・右はその目だけを変える\n左右へ切り替えると左の色を右へ写す (右の色は失われる)");
            var selected = view.DrawTabs((IList<string>)EyeColorSideLabels, (int)_eyeColorSide, ChoiceWidth, RowHeight);
            view.EndLayout();
            view.SetEnabled(_baseEnabled);
            if (selected != (int)_eyeColorSide)
            {
                _eyeColorSide = (EyeColorSide)selected;
                _eyeColorSidePending = true;
                _eyeColorValues = MaidEyeColor.Read(maid, _eyeColorSide);
            }

            if (_eyeColorShownMaid != maid || _eyeColorShownSide != _eyeColorSide)
            {
                CloseEyeColorPickers();
                _eyeColorShownMaid = maid;
                _eyeColorShownSide = _eyeColorSide;
            }

            var b = baseline.ValuesFor(_eyeColorSide);
            DrawSection(view, "メイン");
            EyePartsColorRow(view, EyeMainColorKey, "瞳の色 (ゲームの虹彩の最初の色)\nテクスチャの中間の明るさの部分に出る色で選ぶ",
                _eyeMainPicked, _eyeColorValues.mainHue, _eyeColorValues.mainChroma, _eyeColorValues.mainBrightness,
                b.mainHue, b.mainChroma, b.mainBrightness,
                (h, s, v) => { _eyeColorValues.mainHue = h; _eyeColorValues.mainChroma = s; _eyeColorValues.mainBrightness = v; }, editable);
            EyeColorSlider(view, "コントラスト", "瞳の色の明暗の差 (ゲームの虹彩の最初の色)",
                _eyeColorValues.mainContrast, EyeColorValues.MaxContrast, b.mainContrast, v => _eyeColorValues.mainContrast = v, editable);
            DrawSection(view, "影");
            EyeColorSlider(view, "割合", "瞳の影の色を混ぜる割合 (ゲームの虹彩の最初の色)",
                _eyeColorValues.shadowRate, EyeColorValues.MaxShadowRate, b.shadowRate, v => _eyeColorValues.shadowRate = v, editable);
            EyePartsColorRow(view, EyeShadowColorKey, "瞳の影の色 (ゲームの虹彩の最初の色)\nテクスチャの中間の明るさの部分に出る色で選ぶ",
                _eyeShadowPicked, _eyeColorValues.shadowHue, _eyeColorValues.shadowChroma, _eyeColorValues.shadowBrightness,
                b.shadowHue, b.shadowChroma, b.shadowBrightness,
                (h, s, v) => { _eyeColorValues.shadowHue = h; _eyeColorValues.shadowChroma = s; _eyeColorValues.shadowBrightness = v; }, editable);
            EyeColorSlider(view, "コントラスト", "瞳の影の色の明暗の差 (ゲームの虹彩の最初の色)",
                _eyeColorValues.shadowContrast, EyeColorValues.MaxContrast, b.shadowContrast, v => _eyeColorValues.shadowContrast = v, editable);

            view.SetEnabled(_baseEnabled && editable);
            if (view.DrawButton("瞳の色を編集前に戻す", ResetButtonWidth, RowHeight))
            {
                RequestEyeColorRestore(baseline);
            }
            view.SetEnabled(_baseEnabled);
        }

        private void RequestEyeColorRestore(EyeColorSnapshot baseline)
        {
            _eyeColorRestore = baseline;
            _eyeColorRestorePending = true;
            _eyeColorWritePending = false;
            _eyeColorSidePending = false;
            _eyeColorSide = baseline.side;
            _eyeColorValues = baseline.ValuesFor(baseline.side);
            CloseEyeColorPickers();
        }

        private void CloseEyeColorPickers()
        {
            var picker = ColorPickerWindow.instance;
            if (picker.IsEditing(EyeMainColorKey) || picker.IsEditing(EyeShadowColorKey))
            {
                picker.Close();
            }
            _eyeMainPicked.Forget();
            _eyeShadowPicked.Forget();
        }

        private void EyeColorSlider(GUIView view, string label, string tooltip, int value, int max, int defaultValue, Action<int> set,
            bool editable)
        {
            view.SetEnabled(_baseEnabled && editable);
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = label,
                labelWidth = LabelWidth,
                width = -1,
                fieldType = FloatFieldType.Int,
                snapStep = 1f,
                min = 0f,
                max = max,
                defaultValue = defaultValue,
                value = value,
                onChanged = v =>
                {
                    set(Mathf.RoundToInt(v));
                    _eyeColorWritePending = true;
                },
                tooltip = tooltip,
            });
        }

        private void EyePartsColorRow(GUIView view, string colorKey, string tooltip, EyePickedColor picked, int hue, int chroma, int brightness,
            int defaultHue, int defaultChroma, int defaultBrightness, Action<int, int, int> set, bool editable)
        {
            var shown = ToColor(picked.Shown(hue, chroma, brightness));
            var reset = ToColor(EyeColorHsl.ToColor(defaultHue, defaultChroma, defaultBrightness));
            view.SetEnabled(_baseEnabled && editable);
            view.DrawColor(view.GetColorFieldCache(colorKey, false), shown, reset, c =>
            {
                if (c == reset)
                {
                    picked.Forget();
                    set(defaultHue, defaultChroma, defaultBrightness);
                    _eyeColorWritePending = true;
                    return;
                }
                int h = hue, s = chroma, b = brightness;
                var raw = new ColorData(c.r, c.g, c.b, 1f);
                EyeColorHsl.FromColor(raw, ref h, ref s, ref b);
                picked.Remember(raw, h, s, b);
                set(h, s, b);
                _eyeColorWritePending = true;
            }, "色", tooltip);
        }

        private void DrawEyeResetButton(GUIView view)
        {
            if (view.DrawButton("瞳の調整値を既定に戻す", ResetButtonWidth, RowHeight))
            {
                var enabled = _settings.eye.enabled;
                var scleraEnabled = _settings.eye.scleraShadowEnabled;
                var colorEnabled = _settings.eye.colorEnabled;
                _settings.eye = EyeSettings.CreateDefault();
                _settings.eye.enabled = enabled;
                _settings.eye.scleraShadowEnabled = scleraEnabled;
                _settings.eye.colorEnabled = colorEnabled;
                _highlightIndex = 0;
                _eyeChanged = true;
            }
        }

        private sealed class PresetListState
        {
            public string Name = "";
            public string DeleteName;
        }

        private void ShowPresets<T>(PresetStore<T> store, PresetListState state, object shownBefore) where T : class, IPresetData
        {
            if (store != shownBefore)
            {
                store.Refresh();
                state.DeleteName = null;
            }
            _shownPresets = store;
        }

        private void DrawPresets(GUIView view)
        {
            DrawPresetList(view, _host.Presets, _presetState, true,
                name => _host.Presets.Save(name, MaidPreset.From(_settings)),
                name =>
                {
                    var preset = _host.Presets.Load(name);
                    if (preset == null)
                    {
                        return false;
                    }
                    _settings.ApplyPreset(preset);
                    _groupChanged = true;
                    return true;
                });
        }

        private void DrawEyePresets(GUIView view, Maid maid)
        {
            // 瞳の色が読めることを保存・適用の条件にする案は採らない。色を扱わない光沢・ハイライト・白目のプリセットまで使えなくなる。
            var ready = !(_eyeColorWritePending || _eyeColorSidePending || _eyeColorRestorePending);
            DrawPresetList(view, _host.EyePresets, _eyePresetState, ready,
                name => SaveEyePreset(maid, name), name => ApplyEyePreset(maid, name));
        }

        /// <summary>save / apply は成功したら true を返す。成功すると名前欄にその名前を入れる</summary>
        private void DrawPresetList<T>(GUIView view, PresetStore<T> store, PresetListState state, bool ready,
            Func<string, bool> save, Func<string, bool> apply) where T : class, IPresetData
        {
            var rowWidth = view.viewRect.width - view.padding.x * 2;
            var name = PresetStore.NormalizeName(state.Name);

            view.SetEnabled(_baseEnabled);
            view.BeginHorizontal();
            view.DrawLabel("名前", PresetNameLabelWidth, RowHeight);
            view.DrawTextField(state.Name, rowWidth - PresetNameLabelWidth - DataButtonWidth * 3 - view.margin * 4, RowHeight,
                v => state.Name = v);
            if (view.DrawButton(store.Exists(name) ? "上書き" : "保存", DataButtonWidth, RowHeight, ready && name.Length > 0))
            {
                if (save(name))
                {
                    state.Name = name;
                    state.DeleteName = null;
                }
            }
            if (view.DrawButton("開く", DataButtonWidth, RowHeight))
            {
                OpenPresetFolder(store);
            }
            if (view.DrawButton("更新", DataButtonWidth, RowHeight))
            {
                store.Refresh();
                state.DeleteName = null;
            }
            view.EndLayout();

            view.DrawHorizontalLine();
            var names = store.Names;
            if (names.Count == 0)
            {
                view.DrawLabel("保存したプリセットはありません", -1, RowHeight);
                return;
            }
            var nameWidth = rowWidth - DataButtonWidth - view.margin;
            for (var i = 0; i < names.Count; i++)
            {
                var presetName = names[i];
                var confirming = presetName == state.DeleteName;
                var deleted = false;
                view.BeginHorizontal();
                if (view.DrawButton(presetName, nameWidth, RowHeight, ready))
                {
                    state.DeleteName = null;
                    if (apply(presetName))
                    {
                        state.Name = presetName;
                    }
                }
                if (view.DrawButton(confirming ? "確定" : "削除", DataButtonWidth, RowHeight, true,
                    confirming ? GUIView.option.accentColor : (Color?)null))
                {
                    if (confirming)
                    {
                        store.Delete(presetName);
                        state.DeleteName = null;
                        deleted = true;
                    }
                    else
                    {
                        state.DeleteName = presetName;
                    }
                }
                view.EndLayout();
                if (deleted)
                {
                    break;
                }
            }
        }

        private static void OpenPresetFolder<T>(PresetStore<T> store) where T : class, IPresetData
        {
            try
            {
                MTEUtils.OpenDirectory(store.EnsureFolder());
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("プリセットのフォルダを開けませんでした: " + e.Message);
            }
        }

        private bool SaveEyePreset(Maid maid, string name)
        {
            var colorAvailable = CharacterEyeColor.IsAvailable(maid);
            var preset = new EyePreset
            {
                eye = _settings.eye,
                color = colorAvailable ? MaidEyeColor.ReadSnapshot(maid, _settings) : default(EyeColorSnapshot),
                IncludeColor = colorAvailable,
            };
            return _host.EyePresets.Save(name, preset);
        }

        private bool ApplyEyePreset(Maid maid, string name)
        {
            var preset = _host.EyePresets.Load(name);
            if (preset == null)
            {
                return false;
            }
            preset.eye.enabled = _settings.eye.enabled;
            _settings.eye = preset.eye;
            _highlightIndex = 0;
            _eyeChanged = true;
            if (preset.eye.colorEnabled && CharacterEyeColor.IsAvailable(maid))
            {
                _eyeColorBaselines.GetOrCapture(maid.status.guid, () => MaidEyeColor.ReadSnapshot(maid, _settings));
                _eyeColorMaid = maid;
                _eyeColorSettings = _settings;
                RequestEyeColorRestore(preset.color);
            }
            return true;
        }

        private void DrawHighlightTabs(GUIView view, EyeSettings eye, bool editable)
        {
            var list = eye.highlights;
            view.SetEnabled(_baseEnabled && editable);
            view.BeginHorizontal();
            for (var i = 0; i < list.Count; i++)
            {
                if (view.DrawButton((i + 1).ToString(), DataTabWidth, RowHeight, true,
                    i == _highlightIndex ? GUIView.option.accentColor : (Color?)null))
                {
                    _highlightIndex = i;
                }
            }
            if (view.DrawButton("追加", DataButtonWidth, RowHeight, list.Count < EyeSettings.MaxHighlightCount))
            {
                list.Add(EyeSettings.CreateNewHighlight());
                _highlightIndex = HighlightSelection.AfterAdd(list.Count);
                _eyeChanged = true;
            }
            if (view.DrawButton("削除", DataButtonWidth, RowHeight, list.Count > 0))
            {
                list.RemoveAt(_highlightIndex);
                _highlightIndex = HighlightSelection.AfterRemove(_highlightIndex, list.Count);
                _eyeChanged = true;
            }
            view.EndLayout();
            view.SetEnabled(_baseEnabled);
        }

        /// <summary>
        /// ラベル + 軸名のドラッグラベルと入力欄 ×2 + リセットの 1 行。
        /// MTEUtils の DrawVector2Row は軸名が X / Y 固定で、大きさの W / H に使えない
        /// </summary>
        private void PairRow(GUIView view, string label, string tooltip, string nameA, string nameB, float a, float b, float min, float max,
            float defaultA, float defaultB, Action<float, float> set, bool editable)
        {
            view.SetEnabled(_baseEnabled && editable);
            var available = view.viewRect.width - view.padding.x * 2 - LabelWidth - PairResetButtonWidth - view.margin * 4;
            var fieldWidth = Mathf.Max(available / 2f, GUIView.Vector3DragLabelWidth + GUIView.Vector3FieldMinWidth);
            view.BeginHorizontal();
            view.DrawLabel(label, LabelWidth, RowHeight, tooltip: tooltip);
            PairField(view, nameA, a, min, max, fieldWidth, v => set(v, b));
            PairField(view, nameB, b, min, max, fieldWidth, v => set(a, v));
            if (view.DrawButton("R", PairResetButtonWidth, RowHeight))
            {
                set(defaultA, defaultB);
                _eyeChanged = true;
            }
            view.EndLayout();
            view.SetEnabled(_baseEnabled);
        }

        private void PairField(GUIView view, string name, float value, float min, float max, float width, Action<float> set)
        {
            view.DrawFloatField(new GUIView.FloatFieldOption
            {
                label = name,
                labelWidth = GUIView.Vector3DragLabelWidth,
                dragSensitivity = PairDragSensitivity,
                fieldType = FloatFieldType.F3,
                value = value,
                minValue = min,
                maxValue = max,
                width = width,
                height = RowHeight,
                onChanged = v =>
                {
                    set(Mathf.Clamp(v, min, max));
                    _eyeChanged = true;
                },
            });
        }

        private void EyeSlider(GUIView view, string label, string tooltip, float value, float min, float max, float defaultValue, Action<float> set, bool editable)
        {
            view.SetEnabled(_baseEnabled && editable);
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = label,
                labelWidth = LabelWidth,
                width = -1,
                min = min,
                max = max,
                defaultValue = defaultValue,
                value = value,
                onChanged = v =>
                {
                    set(v);
                    _eyeChanged = true;
                },
                tooltip = tooltip,
            });
            view.SetEnabled(_baseEnabled);
        }

        private void EyeToggle(GUIView view, string label, string tooltip, bool value, Action<bool> set, bool editable)
        {
            view.SetEnabled(_baseEnabled && editable);
            view.DrawToggle(label, value, -1, RowHeight, v =>
            {
                set(v);
                _eyeChanged = true;
            }, tooltip);
            view.SetEnabled(_baseEnabled);
        }

        /// <summary>colorKey はカラーピッカーの同定に使うため、他のタブの色の行と重複させない</summary>
        private void EyeColorRow(GUIView view, string colorKey, string label, string tooltip, ColorData color, ColorData defaultColor, bool editable,
            bool hasAlpha = false)
        {
            view.SetEnabled(_baseEnabled && editable);
            view.DrawColor(view.GetColorFieldCache(colorKey, hasAlpha), ToColor(color), ToColor(defaultColor), c =>
            {
                color.r = c.r;
                color.g = c.g;
                color.b = c.b;
                if (hasAlpha)
                {
                    color.a = c.a;
                }
                _eyeChanged = true;
            }, label, tooltip);
            view.SetEnabled(_baseEnabled);
        }

        private void Commit(Maid maid)
        {
            if (_enabledRequest.HasValue)
            {
                _host.SetEnabled(maid, _enabledRequest.Value);
                _enabledRequest = null;
            }
            if (_targetsChanged)
            {
                _targetsChanged = false;
                _host.NotifyTargetsChanged(maid);
            }
            if (_eyeChanged)
            {
                _eyeChanged = false;
                _host.NotifyEyeChanged(maid);
            }
            if (_groupChanged)
            {
                _groupChanged = false;
                if (_editGroup.HasValue)
                {
                    _host.NotifyGroupChanged(maid, _editGroup.Value);
                }
                else
                {
                    foreach (PartGroup group in Enum.GetValues(typeof(PartGroup)))
                    {
                        _host.NotifyGroupChanged(maid, group);
                    }
                }
            }
        }

        /// <summary>
        /// 値を書く先。共通タブは共通、グループのタブはその項目を個別にしたうえでグループ
        /// (個別にするとき今の共通の値を写すので、編集は見えていた値から当たる)
        /// </summary>
        private GroupSettings BeginEdit(string key)
        {
            if (!_editGroup.HasValue)
            {
                return _settings.common;
            }
            var group = _editGroup.Value;
            _settings.SetOverride(group, key, true);
            return _settings.Get(group);
        }

        /// <summary>グループのタブでは行の先頭に個別のトグル (showToggle が false なら同じ幅の空き) を置く</summary>
        private void BeginRow(GUIView view, string key, bool showToggle)
        {
            if (!_editGroup.HasValue)
            {
                return;
            }
            view.BeginHorizontal();
            if (!showToggle || GroupSettingKeys.IsGroupOnly(key))
            {
                view.DrawEmpty(OverrideToggleWidth, RowHeight);
                return;
            }
            var group = _editGroup.Value;
            view.DrawToggle(_settings.Get(group).IsOverridden(key), OverrideToggleWidth, RowHeight, v =>
            {
                _settings.SetOverride(group, key, v);
                _groupChanged = true;
            }, "ON でこのタブだけの値を使う\nOFF で共通タブの値を使う");
        }

        private void EndRow(GUIView view)
        {
            if (_editGroup.HasValue)
            {
                view.EndLayout();
            }
        }

        private void Slider(GUIView view, string key, string label, string tooltip, float value, float min, float max, float defaultValue,
            Action<GroupSettings, float> set, FloatFieldType fieldType = FloatFieldType.Float, bool editable = true)
        {
            view.SetEnabled(_baseEnabled && editable);
            BeginRow(view, key, true);
            view.DrawSliderValue(new GUIView.SliderOption
            {
                label = label,
                labelWidth = LabelWidth,
                width = -1,
                fieldType = fieldType,
                min = min,
                max = max,
                defaultValue = defaultValue,
                value = value,
                onChanged = v =>
                {
                    set(BeginEdit(key), v);
                    _groupChanged = true;
                },
                tooltip = tooltip,
            });
            EndRow(view);
            view.SetEnabled(_baseEnabled);
        }

        private void Toggle(GUIView view, string key, string label, string tooltip, bool value, Action<GroupSettings, bool> set, bool editable = true)
        {
            view.SetEnabled(_baseEnabled && editable);
            BeginRow(view, key, true);
            view.DrawToggle(label, value, -1, RowHeight, v =>
            {
                set(BeginEdit(key), v);
                _groupChanged = true;
            }, tooltip);
            EndRow(view);
            view.SetEnabled(_baseEnabled);
        }

        /// <summary>ラベルの後ろに選択肢のボタンを並べる行。index は選択中の番号</summary>
        private void ChoiceRow(GUIView view, string key, string label, string tooltip, IList<string> labels, int index,
            Action<GroupSettings, int> set, bool editable)
        {
            view.SetEnabled(_baseEnabled && editable);
            if (_editGroup.HasValue)
            {
                BeginRow(view, key, true);
            }
            else
            {
                view.BeginHorizontal();
            }
            view.DrawLabel(label, LabelWidth, RowHeight, tooltip: tooltip);
            var selected = view.DrawTabs(labels, index, ChoiceWidth, RowHeight);
            if (selected != index)
            {
                set(BeginEdit(key), selected);
                _groupChanged = true;
            }
            view.EndLayout();
            view.SetEnabled(_baseEnabled);
        }

        /// <summary>グループの継承を考慮した色の編集行。colorKey はカラーピッカーの識別に使うため、タブ間で重複させない</summary>
        private void ColorRow(GUIView view, string key, bool showToggle, string colorKey, string label, string tooltip, ColorData color,
            ColorData defaultColor, bool editable, Func<GroupSettings, ColorData> target)
        {
            BeginRow(view, key, showToggle);
            // BeginEnabled は採らない。直後の 1 要素にしか効かず、色の編集ボタンを含む行全体を無効にできない
            view.SetEnabled(_baseEnabled && editable);
            view.DrawColor(view.GetColorFieldCache(colorKey, false), ToColor(color), ToColor(defaultColor), c =>
            {
                var dest = target(BeginEdit(key));
                dest.r = c.r;
                dest.g = c.g;
                dest.b = c.b;
                _groupChanged = true;
            }, label, tooltip);
            view.SetEnabled(_baseEnabled);
            EndRow(view);
        }

        /// <summary>項目のまとまりの見出し。上に間を空け、太字と下線で行と見分ける</summary>
        private void DrawSection(GUIView view, string title)
        {
            BeginSection(view);
            view.DrawLabel(title, -1, RowHeight, SectionColor, SectionStyle);
            view.DrawHorizontalLine(SectionColor);
        }

        /// <summary>右端にボタンを置いた見出し。押されたら true を返す</summary>
        private bool DrawSectionWithButton(GUIView view, string title, string buttonLabel, bool buttonEnabled)
        {
            BeginSection(view);
            var titleWidthBesideButton = view.viewRect.width - view.padding.x * 2 - SectionButtonWidth - view.margin;
            view.BeginHorizontal();
            view.DrawLabel(title, titleWidthBesideButton, RowHeight, SectionColor, SectionStyle);
            var clicked = view.DrawButton(buttonLabel, SectionButtonWidth, RowHeight, buttonEnabled);
            view.EndLayout();
            view.DrawHorizontalLine(SectionColor);
            return clicked;
        }

        private void BeginSection(GUIView view)
        {
            view.SetEnabled(_baseEnabled);
            view.AddSpace(SectionSpace);
        }

        private static GUIStyle SectionStyle
        {
            get
            {
                if (_sectionStyle == null)
                {
                    _sectionStyle = new GUIStyle(GUIView.gsLabel) { fontStyle = FontStyle.Bold };
                }
                return _sectionStyle;
            }
        }

        private static Color ToColor(ColorData c)
        {
            return new Color(c.r, c.g, c.b, c.a);
        }
    }
}
