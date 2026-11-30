using COM3D2.MotionTimelineEditor;
using CrcMove;
using CrcMove.Controller;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace CRC3D3.MToonMaid.Plugin
{
    /// <summary>
    /// ウィンドウを動かし、表示中にゲーム側の入力がウィンドウの裏へ抜けないようにする。
    /// ウィンドウを閉じる（OnPluginDisable）と、自分が止めた入力を戻し、自分が外したカーソルのロックは移動モードが続いている場合に掛け直す
    /// </summary>
    internal sealed class WindowManager : WindowManagerBase
    {
        private readonly IMToonMaidHost _host;
        private readonly WindowPlacementConfig _placement;
        private readonly PluginConfig _config;

        public MToonMaidWindow MainWindow { get; private set; }

        private CameraMain _inputDisabledCamera;
        private EventSystem _disabledEventSystem;
        private bool _isCameraPressInProgress;
        private bool _isCameraDragFromOutside;
        private CameraMain _cursorUnlockedCamera;
        private bool _clickToRotateBeforeUnlock;

        public WindowManager(IMToonMaidHost host, WindowPlacementConfig placement, PluginConfig config)
        {
            _host = host;
            _placement = placement;
            _config = config;
        }

        public override void Init()
        {
            base.Init();
            GUIScale.scale = UIScaleClient.Resolve(_config.uiScale);
            MainWindow = new MToonMaidWindow(_host, _placement);
            AddWindow(MainWindow);
            ColorPickerWindow.windowId = 0x4D546F6F;
            AddWindow(ColorPickerWindow.instance);
            AddWindow(ComboBoxPopupWindow.instance);
            AddWindow(DialogPopupWindow.instance);
        }

        public override void Update()
        {
            GUIScale.scale = UIScaleClient.Resolve(_config.uiScale);

            base.Update();
        }

        protected override void OnAfterUpdate()
        {
            UpdateInputBlock();
            UpdateFieldCursor(MainWindow.isShowWnd);
        }

        protected override void OnBeforeCloseWindows()
        {
            RestoreInputBlock();
            UpdateFieldCursor(false);
        }

        public override void OnChangedSceneLevel(Scene scene, LoadSceneMode sceneMode)
        {
            RestoreInputBlock();
            UpdateFieldCursor(false);

            base.OnChangedSceneLevel(scene, sceneMode);
        }

        /// <summary>
        /// フィールドの移動中はゲームがカーソルをロックして隠すので、ウィンドウの表示中だけ外して操作できるようにする。
        /// 外し方と掛け直し方は、ゲームの F1 キー（カーソルのロックの切り替え）と同じ
        /// </summary>
        private void UpdateFieldCursor(bool isWindowShown)
        {
            var isUnlockedByPlugin = _cursorUnlockedCamera != null;
            var action = FieldCursorRule.Decide(
                isWindowShown, Cursor.lockState == CursorLockMode.Locked, IsFieldMoveMode(), isUnlockedByPlugin);

            if (action == FieldCursorRule.Action.Unlock)
            {
                var mainCamera = GameMain.MainCamera;
                if (mainCamera == null)
                    return;
                if (mainCamera != _cursorUnlockedCamera)
                {
                    if (isUnlockedByPlugin)
                        _cursorUnlockedCamera.clickToRotate = _clickToRotateBeforeUnlock;
                    _clickToRotateBeforeUnlock = mainCamera.clickToRotate;
                }
                Cursor.lockState = CursorLockMode.None;
                mainCamera.clickToRotate = true;
                _cursorUnlockedCamera = mainCamera;
                return;
            }

            if (isWindowShown)
                return;

            if (action == FieldCursorRule.Action.Relock)
                Cursor.lockState = CursorLockMode.Locked;
            if (isUnlockedByPlugin)
                _cursorUnlockedCamera.clickToRotate = _clickToRotateBeforeUnlock;
            _cursorUnlockedCamera = null;
        }

        private static bool IsFieldMoveMode()
        {
            var controller = PlayerMoveController.Instance;
            return controller != null
                && controller.playerInput != null
                && controller.playerInput.currentMode == PlayerInput.Mode.Move;
        }

        /// <summary>
        /// ウィンドウ上にカーソルがある間はゲーム側のマウス入力を止める。
        /// 止めないと右クリックや左ドラッグでカメラが動き、ウィンドウの裏に隠れたゲーム UI のボタンまで押される
        /// </summary>
        private void UpdateInputBlock()
        {
            var isMouseOverWindow = false;
            foreach (var window in windows)
            {
                if (window.isShowWnd && MTEUtils.IsMouseOverWindowRect(window.windowRect))
                {
                    isMouseOverWindow = true;
                    break;
                }
            }

            UpdateCameraDragFromOutside(isMouseOverWindow);

            UpdateCameraControl(isMouseOverWindow && !_isCameraDragFromOutside);
            UpdateUIInput(isMouseOverWindow);
        }

        /// <summary>
        /// ウィンドウ外で押し始めたドラッグは、途中でカーソルがウィンドウ内へ入ってもカメラ操作を続けさせる。
        /// 判定は押下フレームのカーソル位置だけで行い、以降はボタンをすべて離すまで維持する
        /// </summary>
        private void UpdateCameraDragFromOutside(bool isMouseOverWindow)
        {
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
            {
                _isCameraPressInProgress = false;
                _isCameraDragFromOutside = false;
                return;
            }

            if (_isCameraPressInProgress)
                return;
            _isCameraPressInProgress = true;
            _isCameraDragFromOutside = !isMouseOverWindow;
        }

        private void UpdateCameraControl(bool shouldBlock)
        {
            if (!shouldBlock)
            {
                RestoreCameraControl();
                return;
            }

            var mainCamera = GameMain.MainCamera;
            if (mainCamera == _inputDisabledCamera)
            {
                if (mainCamera != null)
                    mainCamera.inputEnabled = false;
                return;
            }

            RestoreCameraControl();
            if (mainCamera != null && mainCamera.inputEnabled)
            {
                mainCamera.inputEnabled = false;
                _inputDisabledCamera = mainCamera;
            }
        }

        private void RestoreCameraControl()
        {
            if (_inputDisabledCamera != null)
                _inputDisabledCamera.inputEnabled = true;
            _inputDisabledCamera = null;
        }

        /// <summary>
        /// ゲーム UI（uGUI）のイベント処理を止める。EventSystem はゲーム本体も入力の遮断に使いうるので、自分が止めたものだけを戻す
        /// </summary>
        private void UpdateUIInput(bool shouldBlock)
        {
            if (!shouldBlock)
            {
                RestoreUIInput();
                return;
            }

            if (_disabledEventSystem != null)
                return;

            var eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.enabled)
            {
                eventSystem.enabled = false;
                _disabledEventSystem = eventSystem;
            }
        }

        private void RestoreUIInput()
        {
            if (_disabledEventSystem != null)
                _disabledEventSystem.enabled = true;
            _disabledEventSystem = null;
        }

        private void RestoreInputBlock()
        {
            RestoreCameraControl();
            RestoreUIInput();
            _isCameraPressInProgress = false;
            _isCameraDragFromOutside = false;
        }
    }
}
