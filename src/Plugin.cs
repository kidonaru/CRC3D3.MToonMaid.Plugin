using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using COM3D2.MotionTimelineEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CRC3D3.MToonMaid.Plugin
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin, IMToonMaidHost
    {
        internal static ManualLogSource Log;

        private PluginConfigStore _config;
        private MaidSettingsStore _store;
        private WindowManager _windowManager;
        private KeyBind _toggleKey;
        private bool _isWindowShown;
        private bool _flushFailureLogged;
        private int _activeMaidsFrame = -1;
        private readonly List<Maid> _activeMaids = new List<Maid>();
        private readonly List<TBodySkin> _skinBuffer = new List<TBodySkin>();
        private readonly List<string> _slotCategories = new List<string>();
        private readonly Dictionary<Maid, MaidMToonController> _controllers = new Dictionary<Maid, MaidMToonController>();
        private readonly List<Maid> _controllerRemoveBuffer = new List<Maid>();
        private readonly HashSet<Maid> _controllerFailures = new HashSet<Maid>();
        private MaterialConverter _converter;
        private Shader _hairShadowCaster;
        private EyeConverter _eyeConverter;
        private bool _eyeGazeWarned;
        private int _hairShadowFrame = -1;
        private HairSilhouetteRenderer _hairSilhouette;

        public bool IsShaderAvailable => _converter != null && _converter.MToonShader != null;
        public bool IsHairShadowAvailable => _hairShadowCaster != null;
        public bool IsEyeGlossAvailable => _eyeConverter != null;
        public PresetStore<EyePreset> EyePresets { get; private set; }
        public PresetStore<MaidPreset> Presets { get; private set; }

        internal bool IsWindowShown
        {
            get => _isWindowShown;
            set
            {
                if (_isWindowShown == value || _windowManager == null)
                    return;
                _isWindowShown = value;
                if (value)
                {
                    _windowManager.OnLoad();
                    _windowManager.OnPluginEnable();
                    _windowManager.MainWindow.isShowWnd = true;
                }
                else
                {
                    _windowManager.OnPluginDisable();
                }
            }
        }

        private void Awake()
        {
            Log = Logger;
            var shaders = MToonShaderProvider.Load(Log);
            _hairShadowCaster = shaders.hairShadowCaster;
            HairFillTextures.Install(shaders.hairFill);
            if (shaders.mtoon != null)
                _converter = new MaterialConverter(shaders.mtoon);
            if (shaders.eye != null)
                _eyeConverter = new EyeConverter(shaders.eye, shaders.hidden, shaders.eyeHi);
            MTEUtils.logOutput = WriteMteLog;
            var configRoot = Paths.ConfigPath;
            var settingsRoot = Path.Combine(configRoot, "MToonMaid");
            _config = new PluginConfigStore(Path.Combine(configRoot, "MToonMaid.xml"), Log.LogWarning);
            _store = new MaidSettingsStore(settingsRoot, Log.LogWarning);
            var presetRoot = Path.Combine(Path.GetDirectoryName(Info.Location), "MToonMaid");
            EyePresets = new PresetStore<EyePreset>(Path.Combine(presetRoot, "EyePresets"), "瞳のプリセット", Log.LogWarning);
            Presets = new PresetStore<MaidPreset>(Path.Combine(presetRoot, "Presets"), "プリセット", Log.LogWarning);
            _toggleKey = ToggleKeyRule.Resolve(_config.Config.toggleWindow, Log.LogWarning);
            GameHotkeyGuard.Install(() => _toggleKey);
            SceneManager.sceneLoaded += OnSceneLoaded;
            _hairSilhouette = new HairSilhouetteRenderer();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} を読み込みました");
        }

        private void Start()
        {
            try
            {
                GUIView.option = new GUIOption();
                var placement = new WindowPlacementConfig(_config, MToonMaidWindow.DefaultWidth, MToonMaidWindow.DefaultHeight);
                var manager = new WindowManager(this, placement, _config.Config);
                manager.Init();
                _windowManager = manager;
            }
            catch (Exception e)
            {
                Log.LogError($"ウィンドウを初期化できなかったため、ウィンドウなしで動かします: {e}");
            }
        }

        private void Update()
        {
            FlushSettings(false);
            TickControllers();
            try
            {
                if (_toggleKey != null && _toggleKey.GetKeyDown())
                    IsWindowShown = !IsWindowShown;
                else if (IsWindowShown && !_windowManager.MainWindow.isShowWnd)
                    IsWindowShown = false;
                if (IsWindowShown)
                    _windowManager.Update();
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnGUI()
        {
            if (!IsWindowShown)
                return;
            try
            {
                _windowManager.OnGUI();
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void LateUpdate()
        {
            if (!IsWindowShown)
                return;
            try
            {
                _windowManager.LateUpdate();
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RemoveAbsentControllers();
            try
            {
                if (scene.name == "SceneTitle")
                    IsWindowShown = false;
                _windowManager?.OnChangedSceneLevel(scene, mode);
            }
            catch (Exception e)
            {
                CloseWindowOnError(e);
            }
        }

        private void CloseWindowOnError(Exception error)
        {
            Log.LogError($"ウィンドウの処理で例外が出たため、ウィンドウを閉じます: {error}");
            _isWindowShown = false;
            try
            {
                _windowManager?.OnPluginDisable();
            }
            catch (Exception e)
            {
                Log.LogError($"ウィンドウを閉じる処理で例外が出ました: {e}");
            }
        }

        /// <summary>
        /// キャラの設定を保存する。保存の例外はここで止め、ウィンドウの開閉と入力の復元を続けさせる。
        /// 同じ失敗が毎フレーム続くため、ログは最初の 1 回だけ出す
        /// </summary>
        private void FlushSettings(bool all)
        {
            try
            {
                if (all)
                    _store?.FlushAll();
                else
                    _store?.FlushIfDue(Time.realtimeSinceStartup);
                _flushFailureLogged = false;
            }
            catch (Exception e)
            {
                if (_flushFailureLogged)
                    return;
                _flushFailureLogged = true;
                Log.LogError($"キャラの設定を保存できませんでした: {e}");
            }
        }

        private void OnApplicationQuit()
        {
            RestoreControllers();
            FlushSettings(true);
        }

        private void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            _hairSilhouette?.Dispose();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RestoreControllers();
            try
            {
                _eyeConverter?.Dispose();
                GameHotkeyGuard.Uninstall();
                HairFillTextures.Uninstall();
            }
            finally
            {
                try
                {
                    _isWindowShown = false;
                    _windowManager?.OnPluginDisable();
                }
                catch (Exception e)
                {
                    Log.LogError($"終了時にウィンドウを閉じられませんでした: {e}");
                }
                finally
                {
                    FlushSettings(true);
                }
            }
        }

        public List<Maid> GetActiveMaids()
        {
            if (_activeMaidsFrame != Time.frameCount)
            {
                CharacterList.Collect(_activeMaids);
                _activeMaidsFrame = Time.frameCount;
            }
            return _activeMaids;
        }

        public MaidSettings GetSettings(Maid maid)
        {
            return maid != null && maid.status != null ? _store.Get(maid.status.guid) : null;
        }

        public void SetEnabled(Maid maid, bool enabled)
        {
            var settings = GetSettings(maid);
            if (settings == null)
                return;
            settings.enabled = enabled;
            if (!enabled)
                RunForMaid(maid, () => RestoreController(maid));
            MarkDirty(maid);
        }

        public void NotifyGroupChanged(Maid maid, PartGroup group)
        {
            MarkDirty(maid);
            RunForMaid(maid, () =>
            {
                var settings = GetSettings(maid);
                if (settings == null)
                    return;
                if (!settings.enabled)
                    RestoreController(maid);
                else if (_controllers.TryGetValue(maid, out var controller))
                    controller.ApplyGroup(group, settings.Resolve(group));
            });
        }

        public void NotifyTargetsChanged(Maid maid)
        {
            MarkDirty(maid);
            RunForMaid(maid, () =>
            {
                var settings = GetSettings(maid);
                if (settings != null && !settings.enabled)
                    RestoreController(maid);
                else if (_controllers.TryGetValue(maid, out var controller))
                    controller.RequestScan();
            });
        }

        public void NotifyEyeChanged(Maid maid)
        {
            MarkDirty(maid);
            RunForMaid(maid, () =>
            {
                var settings = GetSettings(maid);
                if (settings == null)
                    return;
                if (!settings.enabled)
                    RestoreController(maid);
                else if (_controllers.TryGetValue(maid, out var controller))
                    controller.ApplyEye(settings.eye);
            });
        }
        public int GetConvertedCount(Maid maid)
        {
            return maid != null && _controllers.TryGetValue(maid, out var controller) ? controller.ConvertedCount : 0;
        }
        public bool IsScleraFound(Maid maid)
            => maid != null && _controllers.TryGetValue(maid, out var controller) && controller.IsScleraFound;

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!IsShaderAvailable || camera == null || camera != Camera.main || _hairShadowFrame == Time.frameCount)
                return;
            _hairShadowFrame = Time.frameCount;
            foreach (var pair in _controllers)
            {
                RunForMaid(pair.Key, () =>
                {
                    var maid = pair.Key;
                    if (maid == null || maid.status == null)
                    {
                        pair.Value.ClearHeadFrame();
                        pair.Value.ReleaseHairShadow();
                        return;
                    }
                    var settings = GetSettings(maid);
                    if (settings == null || !settings.enabled)
                    {
                        pair.Value.ClearHeadFrame();
                        pair.Value.ReleaseHairShadow();
                        return;
                    }
                    var face = settings.IsSlotActive(PartGroupRules.HeadSlot) ? settings.Resolve(PartGroup.Face) : null;
                    pair.Value.UpdateHeadFrame(face);
                    if (face == null)
                    {
                        pair.Value.ReleaseHairShadow();
                        return;
                    }
                    try
                    {
                        pair.Value.UpdateEyeGaze();
                    }
                    catch (Exception exception)
                    {
                        if (!_eyeGazeWarned)
                        {
                            _eyeGazeWarned = true;
                            Log.LogWarning("瞳の視線の更新に失敗しました: " + exception);
                        }
                    }
                    pair.Value.RenderHairShadow(face);
                });
            }
            _hairSilhouette.Draw(camera, _controllers.Values);
        }

        private void TickControllers()
        {
            if (!IsShaderAvailable)
                return;
            foreach (var maid in GetActiveMaids())
            {
                try
                {
                    var settings = GetSettings(maid);
                    if (settings != null && settings.enabled && !_controllers.ContainsKey(maid))
                        _controllers.Add(maid, new MaidMToonController(maid, maid.status.guid, _converter,
                            message => Log.LogWarning(message), _hairShadowCaster, _eyeConverter));
                }
                catch (Exception exception)
                {
                    WarnCharacterFailure(maid, exception);
                }
            }
            if (_controllers.Count == 0)
                return;
            RemoveAbsentControllers();
            _controllerRemoveBuffer.Clear();
            foreach (var pair in _controllers)
            {
                try
                {
                    var settings = GetSettings(pair.Key);
                    if (settings == null || !settings.enabled)
                    {
                        pair.Value.RestoreAll();
                        _controllerRemoveBuffer.Add(pair.Key);
                        continue;
                    }
                    pair.Value.ScanInterval = Mathf.Max(1, _config.Config.scanInterval);
                    pair.Value.Tick(settings);
                }
                catch (Exception exception)
                {
                    WarnCharacterFailure(pair.Key, exception);
                }
            }
            foreach (var maid in _controllerRemoveBuffer)
                _controllers.Remove(maid);
        }

        private void RemoveAbsentControllers()
        {
            if (_controllers.Count == 0)
                return;
            var characters = GameMain.CharacterManager?.allCharaList;
            _controllerRemoveBuffer.Clear();
            foreach (var pair in _controllers)
            {
                try
                {
                    if (pair.Key == null || characters == null || !characters.Contains(pair.Key))
                    {
                        pair.Value.ReleaseForRemovedMaid();
                        _controllerRemoveBuffer.Add(pair.Key);
                    }
                }
                catch (Exception exception)
                {
                    WarnCharacterFailure(pair.Key, exception);
                }
            }
            foreach (var maid in _controllerRemoveBuffer)
            {
                _controllers.Remove(maid);
                _controllerFailures.Remove(maid);
            }
        }

        private void RestoreController(Maid maid)
        {
            if (_controllers.TryGetValue(maid, out var controller))
            {
                controller.RestoreAll();
                _controllers.Remove(maid);
            }
        }

        private void RestoreControllers()
        {
            _controllerRemoveBuffer.Clear();
            foreach (var pair in _controllers)
            {
                RunForMaid(pair.Key, () =>
                {
                    pair.Value.RestoreAll();
                    _controllerRemoveBuffer.Add(pair.Key);
                });
            }
            foreach (var maid in _controllerRemoveBuffer)
                _controllers.Remove(maid);
        }

        private void RunForMaid(Maid maid, Action action)
        {
            if (ReferenceEquals(maid, null))
                return;
            try
            {
                action();
            }
            catch (Exception exception)
            {
                WarnCharacterFailure(maid, exception);
            }
        }

        private void WarnCharacterFailure(Maid maid, Exception exception)
        {
            if (_controllerFailures.Add(maid))
                Log.LogWarning("キャラの MToon 処理で例外が出ました: " + exception);
        }

        private void MarkDirty(Maid maid)
        {
            if (maid != null && maid.status != null)
                _store.MarkDirty(maid.status.guid, Time.realtimeSinceStartup);
        }

        public List<string> GetSlotCategories(Maid maid, PartGroup group)
        {
            _slotCategories.Clear();
            if (maid == null || maid.status == null || maid.body0 == null)
                return _slotCategories;
            CharacterSlots.CollectSkins(maid.body0, _skinBuffer);
            foreach (var skin in _skinBuffer)
                AddSlotCategory(skin.Category, group);
            foreach (var excluded in GetSettings(maid).excludedSlots)
                AddSlotCategory(excluded, group);
            _slotCategories.Sort(StringComparer.Ordinal);
            return _slotCategories;
        }

        private void AddSlotCategory(string category, PartGroup group)
        {
            if (!string.IsNullOrEmpty(category)
                && PartGroupRules.GetGroup(category) == group
                && !_slotCategories.Contains(category))
                _slotCategories.Add(category);
        }

        private static void WriteMteLog(MTEUtils.LogLevel level, string message, Exception e)
        {
            switch (level)
            {
                case MTEUtils.LogLevel.Exception:
                    Log.LogError(e);
                    break;
                case MTEUtils.LogLevel.Error:
                    Log.LogError(message);
                    break;
                case MTEUtils.LogLevel.Warning:
                    Log.LogWarning(message);
                    break;
                default:
                    Log.LogInfo(message);
                    break;
            }
        }
    }
}
