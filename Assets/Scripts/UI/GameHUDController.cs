using System;
using UnityEngine;
using UnityEngine.UIElements;
#if UNITY_ANDROID || UNITY_IOS
using UnityEngine.TextCore.Text;
#endif
using Granny3OSP.Input;

namespace Granny3OSP.UI
{

    public class GameHUDController : MonoBehaviour
    {
        public static GameHUDController Instance { get; private set; }

        [Header("UI Toolkit Document")]
        public UIDocument uiDocument;

        [Header("Dynamic Sprites")]
        public Sprite[] daySprites; // 0..4 => Day1..Day5
        public Sprite bedHideSprite;
        public Sprite sofaHideSprite;
        public Sprite normalLockpickSprite;
        public Sprite nightmareLockpickSprite;
        public Sprite normalPaperSprite;
        public Sprite nightmarePaperSprite;
        public Sprite normalTicketSprite;
        public Sprite nightmareTicketSprite;
        public Sprite stoneNormalSprite;
        public Sprite stoneLavaSprite;
        public Sprite stoneIceSprite;
        public Sprite stonePowerSprite;
        public Sprite lockpickMeterSprite;

        private VisualElement _root;
        private VisualElement _mainUI;
        private VisualElement _bloodScreen, _bloodScreenSlendrina, _tvScreenSlender, _bloodScreenBiten, _bloodScreenDay4, _bloodScreenPlayerHit, _bloodScreenEnd;
        private VisualElement _blackStart, _blackEnd, _gameOverText, _theEndText;
        private VisualElement _dayBanner;

        private Label _timerLabel, _fpsLabel, _dropHint, _balloonSitHint, _grannyGoneText, _grandpaGoneText, _itemHighlightText, _needHintText;
        private VisualElement _crosshair, _doorHighlight, _othersHighlight, _climbHighlight;
        private VisualElement _lockPickPresence, _holdEPickLockHint, _lockPickRelated, _lockpickWiggleIcon, _lockpickCircularProgress, _lockpickMeterSource;
        private float _lockpickProgress01;
        private float _lockpickWigglePhase;
        private bool _isActivelyLockpicking;
        private bool _lockpickUIVisible;
        private bool _reticleDoorReq, _reticleOtherReq, _reticleClimbReq;
        private VisualElement _removeBearTrap, _bearTrapFill;
        private VisualElement _ammoUI, _ammo1, _ammo2;
        private VisualElement _stone1, _stone2, _stone3;
        private VisualElement _paperPanel, _ticketNormal, _ticketIntense;
        private Label _paperText, _shootGun, _shootSling, _batonUse, _throwDynamite, _blastBook;
        private Button _bedActionBtn;

        // Pause & Keybind & Modals
        private VisualElement _pauseMenu, _gameInfoOverlay, _keybindMenu, _areYouSureQuit, _areYouSureRestart;
        private Toggle _pauseMusicToggle;
        private Slider _pauseSensSlider, _pauseVolSlider;
        private Label _statDiff, _statGranny, _statGrandpa, _statSlendrina, _statPreset, _statExtras;
        private Label _vStatDiff, _vStatGranny, _vStatGrandpa, _vStatSlendrina, _vStatPreset, _vStatExtras;
        private Label _kbActionTitle, _kbSaveEnterText;
        private Button _kbRebindBtn;
        private bool _standaloneInfoVisible;

#if UNITY_ANDROID || UNITY_IOS
        private const float TouchLookScale = 0.12f;
        private const float BaseJoystickMaxRadius = 92f;

        private VisualElement _touchControlsRoot;
        private VisualElement _touchLookArea;
        private VisualElement _touchJoystickBase;
        private VisualElement _touchJoystickKnob;
        private Button _touchMenuButton;
        private VisualElement _touchGrabButton;
        private VisualElement _touchCrouchButton;
        private VisualElement _touchCrouchIcon;
        private Button _touchWeaponButton;
        private Label _touchWeaponLabel;
        private Button _touchDropButton;
        private Label _touchDropLabel;
        private FontAsset _corsivaFontAsset;

        private PlayerCrouch _playerCrouchRef;
        private LockPickRay _lockPickRayRef;
        private RayRemoveTraps _trapRayRef;
        private FallingHolder _fallingHolderRef;
        private bool _joystickHiddenForLandBad;

        private int _joystickPointerId = -1;
        private int _lookPointerId = -1;
        private int _grabPointerId = -1;
        private Vector2 _lastLookPointerPos;
        private float _touchUiScale = 1f;
        private float _joystickMaxRadius = BaseJoystickMaxRadius;
        private bool? _lastCrouchedIconState;
#endif

        private bool _bound;
        private bool _fpsEnabled;
        private int _fpsFrames;
        private float _fpsElapsed;
        private const float FpsRefreshInterval = 0.25f;
        private VisualElement _boundRoot;
        private IVisualElementScheduledItem _crosshairHideSchedule;
        private StyleSheet _commonStyleSheet;
        private StyleSheet _hudStyleSheet;

        public Paused PausedRef { get; set; }
        public KeyBindManage KeyBindRef { get; set; }
        public Action ActiveBedExitCallback { get; set; }

        private void Awake()
        {
            Instance = this;
            EnsureDocument();
        }

        private void OnEnable()
        {
            EnsureDocument();
            BindUI();
        }

        private void OnDisable()
        {
            _crosshairHideSchedule?.Pause();
            _crosshairHideSchedule = null;
            _bound = false;
            _boundRoot = null;
        }

        private void EnsureDocument()
        {
            if (uiDocument == null) uiDocument = GetComponent<UIDocument>();
            if (uiDocument == null) uiDocument = gameObject.AddComponent<UIDocument>();
            if (uiDocument.panelSettings == null)
            {
                var ps = Resources.Load<PanelSettings>("UI/OSPPanelSettings");
                if (ps != null) uiDocument.panelSettings = ps;
            }
            if (uiDocument.visualTreeAsset == null)
            {
                var vta = Resources.Load<VisualTreeAsset>("UI/Layouts/GameHUD");
                if (vta != null) uiDocument.visualTreeAsset = vta;
            }
        }

        private void EnsureStyleSheets(VisualElement root)
        {
            if (root == null) return;
            if (_commonStyleSheet == null) _commonStyleSheet = Resources.Load<StyleSheet>("UI/Styles/Common");
            if (_hudStyleSheet == null) _hudStyleSheet = Resources.Load<StyleSheet>("UI/Styles/GameHUD");

            if (_commonStyleSheet != null && !root.styleSheets.Contains(_commonStyleSheet))
                root.styleSheets.Add(_commonStyleSheet);
            if (_hudStyleSheet != null && !root.styleSheets.Contains(_hudStyleSheet))
                root.styleSheets.Add(_hudStyleSheet);
        }

        public void BindUI()
        {
            if (uiDocument == null) return;
            var currentRoot = uiDocument.rootVisualElement;
            if (currentRoot == null) return;

            EnsureStyleSheets(currentRoot);

            if (_bound && ReferenceEquals(_boundRoot, currentRoot)) return;
            if (_bound && !ReferenceEquals(_boundRoot, currentRoot))
            {
                _crosshairHideSchedule?.Pause();
                _crosshairHideSchedule = null;
            }

            _root = currentRoot;
            _boundRoot = currentRoot;
            _bound = true;

            _mainUI = _root.Q<VisualElement>("MainUIElements");
            _bloodScreen = _root.Q<VisualElement>("BloodScreen");
            _bloodScreenSlendrina = _root.Q<VisualElement>("BloodScreenSlendrina");
            _tvScreenSlender = _root.Q<VisualElement>("TVScreenSlender");
            _bloodScreenBiten = _root.Q<VisualElement>("BloodScreenBiten");
            _bloodScreenDay4 = _root.Q<VisualElement>("BloodScreenDay4");
            _bloodScreenPlayerHit = _root.Q<VisualElement>("BloodScreenPlayerHit");
            _bloodScreenEnd = _root.Q<VisualElement>("BloodScreenEnd");

            _blackStart = _root.Q<VisualElement>("BlackScreenStart");
            _blackEnd = _root.Q<VisualElement>("BlackScreenEnd");
            _gameOverText = _root.Q<VisualElement>("GameOverText");
            _theEndText = _root.Q<VisualElement>("TheEndText");
            _dayBanner = _root.Q<VisualElement>("DayBanner");

            _timerLabel = _root.Q<Label>("TimerGame");
            _fpsLabel = _root.Q<Label>("FpsCounter");
            RefreshFpsCounterSetting();
            _dropHint = _root.Q<Label>("DropObjectAction");
            EnsureBalloonSitHint();
            _grannyGoneText = _root.Q<Label>("GrannyGoneManage");
            _grandpaGoneText = _root.Q<Label>("GrandpaGoneManage");
            _itemHighlightText = _root.Q<Label>("TextItemHighlight");
            _needHintText = _root.Q<Label>("TextNeedToDoWhatever");

            _crosshair = _root.Q<VisualElement>("Crosshair");
            _doorHighlight = _root.Q<VisualElement>("DoorHighlight");
            _othersHighlight = _root.Q<VisualElement>("OthersHighlight");
            _climbHighlight = _root.Q<VisualElement>("ClimbHighlight");

            // Hide the center crosshair dot whenever an interaction ring is active.
            _crosshairHideSchedule = _root.schedule.Execute(() =>
            {
                bool anyRingActive =
                    (_doorHighlight != null && !_doorHighlight.ClassListContains("hidden") && _doorHighlight.resolvedStyle.display != DisplayStyle.None) ||
                    (_othersHighlight != null && !_othersHighlight.ClassListContains("hidden") && _othersHighlight.resolvedStyle.display != DisplayStyle.None) ||
                    (_climbHighlight != null && !_climbHighlight.ClassListContains("hidden") && _climbHighlight.resolvedStyle.display != DisplayStyle.None);

                _crosshair?.EnableInClassList("hidden", anyRingActive);
            }).Every(30);

            _lockPickPresence = _root.Q<VisualElement>("LockPickPresenceUI");
            _holdEPickLockHint = _root.Q<VisualElement>("HoldEPickLockPickHint");
            _lockPickRelated = _root.Q<VisualElement>("LockPickRelated");
            _lockpickWiggleIcon = _root.Q<VisualElement>("LockpickWiggleIcon");
            _lockpickCircularProgress = _root.Q<VisualElement>("LockpickCircularProgress");
            _lockpickMeterSource = _root.Q<VisualElement>("LockpickMeterSpriteSource");
            if (_lockpickCircularProgress != null)
                _lockpickCircularProgress.generateVisualContent += DrawLockpickCircularProgress;

            _removeBearTrap = _root.Q<VisualElement>("RemoveBeartrapAction");
            _bearTrapFill = _root.Q<VisualElement>("BearTrapHealthFill");

            _ammoUI = _root.Q<VisualElement>("AmmoUI");
            _ammo1 = _root.Q<VisualElement>("Ammo1");
            _ammo2 = _root.Q<VisualElement>("Ammo2");
            _stone1 = _root.Q<VisualElement>("Stone1");
            _stone2 = _root.Q<VisualElement>("Stone2");
            _stone3 = _root.Q<VisualElement>("Stone3");

            _paperPanel = _root.Q<VisualElement>("PaperNumberRegister");
            _paperText = _root.Q<Label>("PaperNumberText");
            _ticketNormal = _root.Q<VisualElement>("TicketUI");
            _ticketIntense = _root.Q<VisualElement>("TicketUIIntense");

            _shootGun = _root.Q<Label>("ShootGun");
            _shootSling = _root.Q<Label>("ShootSlingshot");
            _batonUse = _root.Q<Label>("BatonUse");
            _throwDynamite = _root.Q<Label>("ThrowDynamite");
            _blastBook = _root.Q<Label>("BlastBook");

            _bedActionBtn = _root.Q<Button>("BedActionButton");
            if (_bedActionBtn != null)
            {
                _bedActionBtn.focusable = false;
#if UNITY_ANDROID || UNITY_IOS
                _bedActionBtn.pickingMode = PickingMode.Position;
                _bedActionBtn.clicked += () => ActiveBedExitCallback?.Invoke();
#else
                // On desktop, bed hiding uses the R key only so UI button focus/clicks never steal or conflict with E/Space/LMB.
                _bedActionBtn.pickingMode = PickingMode.Ignore;
#endif
            }

            // Pause menu & modals
            _pauseMenu = _root.Q<VisualElement>("SettingsOpened");
            _gameInfoOverlay = _root.Q<VisualElement>("GameInfoOverlay");
            _keybindMenu = _root.Q<VisualElement>("KeyBindManagement");
            _areYouSureQuit = _root.Q<VisualElement>("AreYouSureUI");
            _areYouSureRestart = _root.Q<VisualElement>("AreYouSureUIRES");

            _pauseMusicToggle = _root.Q<Toggle>("PauseMusicT");
            _pauseSensSlider = _root.Q<Slider>("PauseSensitivity");
            _pauseVolSlider = _root.Q<Slider>("PauseVolume");

            _statDiff = _root.Q<Label>("Difficulty_Status");
            _statGranny = _root.Q<Label>("Status_Granny");
            _statGrandpa = _root.Q<Label>("Status_Grandpa");
            _statSlendrina = _root.Q<Label>("Status_Slendrina");
            _statPreset = _root.Q<Label>("Status_SeedSystem");
            _statExtras = _root.Q<Label>("Status_Extras");

            _vStatDiff = _root.Q<Label>("V_Difficulty_Status");
            _vStatGranny = _root.Q<Label>("V_Status_Granny");
            _vStatGrandpa = _root.Q<Label>("V_Status_Grandpa");
            _vStatSlendrina = _root.Q<Label>("V_Status_Slendrina");
            _vStatPreset = _root.Q<Label>("V_Status_SeedSystem");
            _vStatExtras = _root.Q<Label>("V_Status_Extras");

            _kbActionTitle = _root.Q<Label>("KBActionTitle");
            _kbSaveEnterText = _root.Q<Label>("KBSaveEnterText");
            _kbRebindBtn = _root.Q<Button>("KBRebindButton");

            if (_pauseMusicToggle != null)
            {
                _pauseMusicToggle.SetValueWithoutNotify(GameSettingsKeys.GetBool(GameSettingsKeys.MusicEnabled, true));
                _pauseMusicToggle.RegisterValueChangedCallback(evt =>
                {
                    GameSettingsKeys.SetBool(GameSettingsKeys.MusicEnabled, evt.newValue);
                    PausedRef?.ClickSound?.Play();
                });
            }
            if (_pauseSensSlider != null)
            {
                _pauseSensSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(GameSettingsKeys.Sensitivity, 2f));
                _pauseSensSlider.RegisterValueChangedCallback(evt =>
                {
                    PlayerPrefs.SetFloat(GameSettingsKeys.Sensitivity, evt.newValue);
                    PausedRef?.SensitivitySlider();
                });
            }
            if (_pauseVolSlider != null)
            {
                _pauseVolSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(GameSettingsKeys.Volume, 0.8f));
                _pauseVolSlider.RegisterValueChangedCallback(evt =>
                {
                    PlayerPrefs.SetFloat(GameSettingsKeys.Volume, evt.newValue);
                    AudioListener.volume = evt.newValue;
                });
            }

            BindBtn("PauseRebindB", () =>
            {
                PausedRef?.ClickSound?.Play();
                SetVisible(_pauseMenu, false);
                SetVisible(_keybindMenu, true);
                KeyBindRef?.RefreshUI();
            });
            BindBtn("PauseResumeB", () => { PausedRef?.ClickSound?.Play(); PausedRef?.ResumeGame(); });
            BindBtn("PauseRestartB", () => { PausedRef?.ClickSound?.Play(); SetVisible(_pauseMenu, false); SetVisible(_areYouSureRestart, true); });
            BindBtn("PauseQuitB", () => { PausedRef?.ClickSound?.Play(); SetVisible(_pauseMenu, false); SetVisible(_areYouSureQuit, true); });

            BindBtn("QuitYesB", () => { PausedRef?.ClickSound?.Play(); PausedRef?.GoToMainMenu(); });
            BindBtn("QuitNoB", () => { PausedRef?.ClickSound?.Play(); SetVisible(_areYouSureQuit, false); SetVisible(_pauseMenu, true); });
            BindBtn("RestartYesB", () => { PausedRef?.ClickSound?.Play(); PausedRef?.RestartP(); });
            BindBtn("RestartNoB", () => { PausedRef?.ClickSound?.Play(); SetVisible(_areYouSureRestart, false); SetVisible(_pauseMenu, true); });

            BindBtn("KBArrowBack", () => { PausedRef?.ClickSound?.Play(); KeyBindRef?.BackOrNextTab(-1); });
            BindBtn("KBArrowNext", () => { PausedRef?.ClickSound?.Play(); KeyBindRef?.BackOrNextTab(1); });
            BindBtn("KBRebindButton", () => { PausedRef?.ClickSound?.Play(); KeyBindRef?.StartCurrentTabRebind(); });
            BindBtn("KBBackB", () =>
            {
                PausedRef?.ClickSound?.Play();
                if (KeyBindRef != null) KeyBindRef.WaitingForKey = false;
                SetVisible(_keybindMenu, false);
                SetVisible(_pauseMenu, true);
            });

            ApplyNightmareHUDTheme(GameSettingsKeys.IsNightmareActive());
            RefreshGameInfoStats();

#if UNITY_ANDROID || UNITY_IOS
            BindTouchControls();
#else
            HideTouchControlsForDesktop();
#endif
        }

        private void Update()
        {
            if (!_bound) return;
            UpdateFpsCounter();
            UpdateLockpickWiggleAnimation();
#if UNITY_ANDROID || UNITY_IOS
            UpdateTouchControlVisuals();
#endif
        }

        private void RefreshFpsCounterSetting()
        {
            _fpsEnabled = GameSettingsKeys.GetBool(GameSettingsKeys.ShowFPS, false);
            _fpsFrames = 0;
            _fpsElapsed = 0f;

            if (_fpsLabel != null)
            {
                if (_fpsEnabled)
                {
                    _fpsLabel.text = "FPS  --";
                    _fpsLabel.RemoveFromClassList("hidden");
                }
                else
                {
                    _fpsLabel.AddToClassList("hidden");
                }
            }

            if (_timerLabel != null)
                _timerLabel.EnableInClassList("timer-label--below-fps", _fpsEnabled);
        }

        private void UpdateFpsCounter()
        {
            if (!_fpsEnabled || _fpsLabel == null) return;

            _fpsFrames++;
            _fpsElapsed += Time.unscaledDeltaTime;
            if (_fpsElapsed < FpsRefreshInterval) return;

            int fps = Mathf.RoundToInt(_fpsFrames / _fpsElapsed);
            _fpsLabel.text = $"FPS  {fps}";
            _fpsFrames = 0;
            _fpsElapsed = 0f;
        }

        private bool _lockpickIconReset = true;
        private float _lastBloodAlpha = -1f;
        private float _lastSlendrinaAlpha = -1f;
        private string _lastDropText;
        private string _lastWeaponText;
        private string _lastBalloonText;
        private float _lastBearTrapFill = -1f;

        private void UpdateLockpickWiggleAnimation()
        {
            if (_lockpickWiggleIcon == null) return;
            if (_isActivelyLockpicking)
            {
                _lockpickIconReset = false;
                _lockpickWigglePhase += Time.deltaTime * 14.0f;
                float angle = Mathf.Sin(_lockpickWigglePhase) * 8.5f + Mathf.Sin(_lockpickWigglePhase * 1.7f) * 2.5f;
                _lockpickWiggleIcon.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(angle)));
            }
            else if (!_lockpickIconReset)
            {
                _lockpickIconReset = true;
                _lockpickWigglePhase = 0f;
                _lockpickWiggleIcon.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(0f)));
            }
        }

        private void DrawLockpickCircularProgress(MeshGenerationContext ctx)
        {
            if (_lockpickCircularProgress == null) return;
            float progress = Mathf.Clamp01(_lockpickProgress01);
            if (progress <= 0.005f) return;

            Rect rect = _lockpickCircularProgress.contentRect;
            if (rect.width <= 4f || rect.height <= 4f) return;

            Sprite meter = lockpickMeterSprite != null
                ? lockpickMeterSprite
                : _lockpickMeterSource?.resolvedStyle.backgroundImage.sprite;

            if (meter != null && meter.texture != null)
            {
                DrawRadialSpriteFill(ctx, rect, meter, progress);
                return;
            }

            Vector2 center = new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.58f);
            float radius = Mathf.Min(rect.width, rect.height) * 0.42f;
            if (radius <= 2f) return;

            Painter2D painter = ctx.painter2D;
            painter.lineWidth = 11f;
            painter.lineCap = LineCap.Butt;
            painter.strokeColor = new Color(0.45f, 0.66f, 0.36f, 0.92f);
            float startDeg = 135f;
            float endDeg = startDeg + progress * 250f;
            painter.BeginPath();
            painter.Arc(center, radius, startDeg, endDeg);
            painter.Stroke();
        }

        private static void DrawRadialSpriteFill(MeshGenerationContext ctx, Rect rect, Sprite sprite, float progress)
        {
            Texture2D tex = sprite.texture;
            Rect tr = sprite.textureRect;
            float uMin = tr.x / tex.width;
            float uMax = tr.xMax / tex.width;
            float vMin = tr.y / tex.height;
            float vMax = tr.yMax / tex.height;

            // Sweep clockwise only across the visible horseshoe arc of LockpickMeter_0 (~46 deg to ~314 deg from bottom).
            const float cx = 0.5f;
            const float cy = 0.58f;
            const float arcStartRad = 46f * Mathf.Deg2Rad;
            const float arcEndRad = 314f * Mathf.Deg2Rad;
            float maxRad = Mathf.Lerp(arcStartRad, arcEndRad, progress);
            var angles = new System.Collections.Generic.List<float>(76);
            int steps = Mathf.Max(4, Mathf.CeilToInt(progress * 56f));
            for (int i = 0; i <= steps; i++)
                angles.Add(Mathf.Lerp(arcStartRad, maxRad, i / (float)steps));

            // Insert exact box-diagonal ray angles so radial fan edges wrap tightly around corners without rounding cutoffs.
            Vector2[] corners =
            {
                new Vector2(0f - cx, 1f - cy),
                new Vector2(0f - cx, 0f - cy),
                new Vector2(1f - cx, 0f - cy),
                new Vector2(1f - cx, 1f - cy),
            };
            for (int c = 0; c < corners.Length; c++)
            {
                float ca = Mathf.Atan2(-corners[c].x, corners[c].y);
                if (ca < 0f) ca += Mathf.PI * 2f;
                if (ca > arcStartRad + 0.001f && ca < maxRad - 0.001f)
                    angles.Add(ca);
            }
            angles.Sort();

            int edgeCount = angles.Count;
            if (edgeCount < 2) return;

            int vertexCount = 1 + edgeCount;
            int indexCount = (edgeCount - 1) * 3;
            MeshWriteData mwd = ctx.Allocate(vertexCount, indexCount, tex);
            if (mwd.vertexCount == 0) return;

            Rect uvRegion = mwd.uvRegion;
            var verts = new Vertex[vertexCount];
            var indices = new ushort[indexCount];

            verts[0] = MakeRadialVertex(rect, cx, cy, uMin, uMax, vMin, vMax, uvRegion);
            for (int i = 0; i < edgeCount; i++)
            {
                float a = angles[i];
                float dx = -Mathf.Sin(a);
                float dy = Mathf.Cos(a);
                float tx = Mathf.Abs(dx) > 1e-5f ? (dx > 0f ? (1f - cx) / dx : -cx / dx) : 1e6f;
                float ty = Mathf.Abs(dy) > 1e-5f ? (dy > 0f ? (1f - cy) / dy : -cy / dy) : 1e6f;
                float hit = Mathf.Min(tx, ty);
                float nx = Mathf.Clamp01(cx + dx * hit);
                float ny = Mathf.Clamp01(cy + dy * hit);
                verts[i + 1] = MakeRadialVertex(rect, nx, ny, uMin, uMax, vMin, vMax, uvRegion);
            }

            for (int i = 0; i < edgeCount - 1; i++)
            {
                int b = i * 3;
                indices[b] = 0;
                indices[b + 1] = (ushort)(i + 1);
                indices[b + 2] = (ushort)(i + 2);
            }

            mwd.SetAllVertices(verts);
            mwd.SetAllIndices(indices);
        }

        private static Vertex MakeRadialVertex(Rect rect, float nx, float ny, float uMin, float uMax, float vMin, float vMax, Rect uvRegion)
        {
            float u = Mathf.Lerp(uMin, uMax, nx);
            float v = Mathf.Lerp(vMax, vMin, ny);
            return new Vertex
            {
                position = new Vector3(rect.x + nx * rect.width, rect.y + ny * rect.height, Vertex.nearZ),
                tint = Color.white,
                uv = new Vector2(uvRegion.x + u * uvRegion.width, uvRegion.y + v * uvRegion.height)
            };
        }

#if UNITY_ANDROID || UNITY_IOS
        private void OnDestroy()
        {
            if (_corsivaFontAsset != null)
            {
                Destroy(_corsivaFontAsset);
                _corsivaFontAsset = null;
            }
        }

        private void BindTouchControls()
        {
            _touchControlsRoot = _root.Q<VisualElement>("TouchControlsRoot");
            _touchLookArea = _root.Q<VisualElement>("TouchLookArea");
            _touchJoystickBase = _root.Q<VisualElement>("TouchJoystickBase");
            _touchJoystickKnob = _root.Q<VisualElement>("TouchJoystickKnob");
            _touchMenuButton = _root.Q<Button>("TouchMenuButton");
            _touchGrabButton = _root.Q<VisualElement>("TouchGrabButton");
            _touchCrouchButton = _root.Q<VisualElement>("TouchCrouchButton");
            _touchCrouchIcon = _root.Q<VisualElement>("TouchCrouchIcon");
            _touchWeaponButton = _root.Q<Button>("TouchWeaponButton");
            _touchWeaponLabel = _root.Q<Label>("TouchWeaponLabel");
            _touchDropButton = _root.Q<Button>("TouchDropButton");
            _touchDropLabel = _root.Q<Label>("TouchDropLabel");

            if (_timerLabel != null)
                _timerLabel.AddToClassList("timer-label--mobile");

            if (_fpsLabel != null)
            {
                _fpsLabel.style.left = Length.Percent(11f);
                _fpsLabel.style.top = Length.Percent(4.5f);
            }

            SetVisible(_dropHint, false);
            SetVisible(_holdEPickLockHint, false);
            SetVisible(_shootGun, false);
            SetVisible(_shootSling, false);
            SetVisible(_batonUse, false);
            SetVisible(_throwDynamite, false);
            SetVisible(_blastBook, false);
            SetVisible(_touchControlsRoot, true);
            SetVisible(_touchDropButton, false);
            SetVisible(_touchWeaponButton, false);

            ApplyMobileReticleRing(_doorHighlight);
            ApplyMobileReticleRing(_othersHighlight);
            ApplyMobileReticleRing(_climbHighlight);

            ApplyMonotypeCorsivaToDropButton();
            RegisterTouchResponsiveLayout();
            RegisterTouchJoystickCallbacks();
            RegisterTouchLookCallbacks();
            RegisterTouchButtonCallbacks();
            ApplyCrouchIconState(false, force: true);
        }

        private static void ApplyMobileReticleRing(VisualElement ring)
        {
            if (ring == null) return;
            ring.style.backgroundImage = new StyleBackground(StyleKeyword.None);
            ring.AddToClassList("reticle-ring--mobile");
        }

        private void RegisterTouchResponsiveLayout()
        {
            if (_touchControlsRoot == null) return;
            _touchControlsRoot.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                ApplyResponsiveTouchScale(evt.newRect.width, evt.newRect.height);
            });
            var layoutRect = _touchControlsRoot.layout;
            if (layoutRect.width > 1f && layoutRect.height > 1f)
                ApplyResponsiveTouchScale(layoutRect.width, layoutRect.height);
        }

        private void ApplyResponsiveTouchScale(float width, float height)
        {
            if (width <= 1f || height <= 1f) return;

            float newScale = Mathf.Clamp(Mathf.Min(width / 1920f, height / 1080f), 0.7f, 1.25f);
            _touchUiScale = newScale;
            _joystickMaxRadius = BaseJoystickMaxRadius * newScale;

            if (_touchMenuButton != null)
            {
                float s = 96f * newScale;
                _touchMenuButton.style.width = s;
                _touchMenuButton.style.height = s;
            }

            if (_touchJoystickBase != null)
            {
                float baseSize = 304f * newScale;
                _touchJoystickBase.style.width = baseSize;
                _touchJoystickBase.style.height = baseSize;
            }

            if (_touchJoystickKnob != null)
            {
                float knobSize = 240f * newScale;
                float borderW = Mathf.Max(3f, 7f * newScale);
                _touchJoystickKnob.style.width = knobSize;
                _touchJoystickKnob.style.height = knobSize;
                _touchJoystickKnob.style.borderTopWidth = borderW;
                _touchJoystickKnob.style.borderBottomWidth = borderW;
                _touchJoystickKnob.style.borderLeftWidth = borderW;
                _touchJoystickKnob.style.borderRightWidth = borderW;
            }

            if (_touchCrouchButton != null)
            {
                float w = 140f * newScale;
                float h = 180f * newScale;
                _touchCrouchButton.style.width = w;
                _touchCrouchButton.style.height = h;
                _touchCrouchButton.style.marginLeft = -w * 0.5f;
                _touchCrouchButton.style.marginTop = -h * 0.5f;
            }

            if (_touchGrabButton != null)
            {
                float grabSize = 184f * newScale;
                _touchGrabButton.style.width = grabSize;
                _touchGrabButton.style.height = grabSize;
            }

            if (_touchDropButton != null)
            {
                float dropWidth = 320f * newScale;
                _touchDropButton.style.width = dropWidth;
                _touchDropButton.style.marginLeft = -dropWidth * 0.5f;
            }

            if (_touchDropLabel != null)
                _touchDropLabel.style.fontSize = 76f * newScale;

            if (_touchWeaponLabel != null)
                _touchWeaponLabel.style.fontSize = 62f * newScale;

            bool crouched = _playerCrouchRef != null && _playerCrouchRef.IsCrouched;
            ApplyCrouchIconState(crouched, force: true);
        }

        private void ApplyMonotypeCorsivaToDropButton()
        {
            var corsivaFont = Resources.Load<Font>("UI/Fonts/MTCORSVA");
            if (corsivaFont == null) return;

            if (_corsivaFontAsset == null)
                _corsivaFontAsset = FontAsset.CreateFontAsset(corsivaFont);

            FontDefinition fontDef = _corsivaFontAsset != null
                ? FontDefinition.FromSDFFont(_corsivaFontAsset)
                : FontDefinition.FromFont(corsivaFont);
            var styleFontDef = new StyleFontDefinition(fontDef);

            if (_touchDropLabel != null)
                _touchDropLabel.style.unityFontDefinition = styleFontDef;
            if (_touchDropButton != null)
                _touchDropButton.style.unityFontDefinition = styleFontDef;
        }

        private void RegisterTouchJoystickCallbacks()
        {
            if (_touchJoystickBase == null) return;

            _touchJoystickBase.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (_joystickPointerId != -1) return;
                _joystickPointerId = evt.pointerId;
                _touchJoystickBase.CapturePointer(evt.pointerId);
                UpdateJoystickFromLocalPos(evt.localPosition);
                evt.StopPropagation();
            });

            _touchJoystickBase.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (evt.pointerId != _joystickPointerId) return;
                UpdateJoystickFromLocalPos(evt.localPosition);
                evt.StopPropagation();
            });

            EventCallback<PointerUpEvent> releaseJoystick = evt =>
            {
                if (evt.pointerId != _joystickPointerId) return;
                ReleaseTouchJoystick(evt.pointerId);
                evt.StopPropagation();
            };
            _touchJoystickBase.RegisterCallback(releaseJoystick);
            _touchJoystickBase.RegisterCallback<PointerCancelEvent>(evt =>
            {
                if (evt.pointerId == _joystickPointerId)
                    ReleaseTouchJoystick(evt.pointerId);
            });
            _touchJoystickBase.RegisterCallback<PointerCaptureOutEvent>(evt =>
            {
                if (evt.pointerId == _joystickPointerId)
                    ResetJoystickVisualAndInput();
            });
        }

        private void UpdateJoystickFromLocalPos(Vector2 localPos)
        {
            Vector2 center = _touchJoystickBase != null ? _touchJoystickBase.layout.size * 0.5f : new Vector2(152f, 152f);
            if (center.x <= 1f || center.y <= 1f)
                center = new Vector2(152f * _touchUiScale, 152f * _touchUiScale);

            float maxRadius = Mathf.Max(20f, _joystickMaxRadius);
            Vector2 offset = localPos - center;
            if (offset.magnitude > maxRadius)
                offset = offset.normalized * maxRadius;

            if (_touchJoystickKnob != null)
                _touchJoystickKnob.style.translate = new Translate(offset.x, offset.y, 0f);

            Vector2 normalized = offset / maxRadius;
            // UI Toolkit Y grows downward; forward movement is +Y.
            InputAssetManager.Instance.SetTouchMove(new Vector2(normalized.x, -normalized.y));
        }

        private void ReleaseTouchJoystick(int pointerId)
        {
            if (_touchJoystickBase != null && _touchJoystickBase.HasPointerCapture(pointerId))
                _touchJoystickBase.ReleasePointer(pointerId);
            ResetJoystickVisualAndInput();
        }

        private void ResetJoystickVisualAndInput()
        {
            int pointerId = _joystickPointerId;
            _joystickPointerId = -1;
            if (pointerId != -1 && _touchJoystickBase != null && _touchJoystickBase.HasPointerCapture(pointerId))
                _touchJoystickBase.ReleasePointer(pointerId);
            if (_touchJoystickKnob != null)
                _touchJoystickKnob.style.translate = new Translate(0f, 0f, 0f);
            if (InputAssetManager.Instance != null)
                InputAssetManager.Instance.SetTouchMove(Vector2.zero);
        }

        private void RegisterTouchLookCallbacks()
        {
            if (_touchLookArea == null) return;

            _touchLookArea.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (_lookPointerId != -1) return;
                _lookPointerId = evt.pointerId;
                _lastLookPointerPos = evt.position;
                _touchLookArea.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });

            _touchLookArea.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (evt.pointerId != _lookPointerId) return;
                Vector2 currentPos = evt.position;
                Vector2 delta = currentPos - _lastLookPointerPos;
                _lastLookPointerPos = currentPos;
                // UI Toolkit Y grows downward; PlayerLook expects +Y for looking up.
                InputAssetManager.Instance.AddTouchLookDelta(new Vector2(delta.x, -delta.y) * TouchLookScale);
                evt.StopPropagation();
            });

            _touchLookArea.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (evt.pointerId != _lookPointerId) return;
                if (_touchLookArea.HasPointerCapture(evt.pointerId))
                    _touchLookArea.ReleasePointer(evt.pointerId);
                _lookPointerId = -1;
                evt.StopPropagation();
            });

            _touchLookArea.RegisterCallback<PointerCancelEvent>(evt =>
            {
                if (evt.pointerId != _lookPointerId) return;
                if (_touchLookArea.HasPointerCapture(evt.pointerId))
                    _touchLookArea.ReleasePointer(evt.pointerId);
                _lookPointerId = -1;
            });

            _touchLookArea.RegisterCallback<PointerCaptureOutEvent>(evt =>
            {
                if (evt.pointerId == _lookPointerId)
                    _lookPointerId = -1;
            });
        }

        private void RegisterTouchButtonCallbacks()
        {
            if (_touchMenuButton != null)
                _touchMenuButton.clicked += () => InputAssetManager.Instance.TriggerTouchPause();

            if (_touchCrouchButton != null)
            {
                _touchCrouchButton.RegisterCallback<PointerDownEvent>(evt =>
                {
                    InputAssetManager.Instance.TriggerTouchCrouch();
                    evt.StopPropagation();
                });
            }

            if (_touchDropButton != null)
            {
                _touchDropButton.RegisterCallback<PointerDownEvent>(evt =>
                {
                    InputAssetManager.Instance.TriggerTouchDrop();
                    evt.StopPropagation();
                }, TrickleDown.TrickleDown);
            }

            if (_touchWeaponButton != null)
            {
                _touchWeaponButton.RegisterCallback<PointerDownEvent>(evt =>
                {
                    InputAssetManager.Instance.TriggerTouchWeapon();
                    evt.StopPropagation();
                }, TrickleDown.TrickleDown);
            }

            if (_touchGrabButton != null)
            {
                _touchGrabButton.RegisterCallback<PointerDownEvent>(evt =>
                {
                    if (_grabPointerId != -1) return;
                    _grabPointerId = evt.pointerId;
                    _touchGrabButton.CapturePointer(evt.pointerId);
                    InputAssetManager.Instance.SetTouchPrimaryInteract(true);
                    InputAssetManager.Instance.SetTouchSecondaryInteract(true);
                    evt.StopPropagation();
                });

                _touchGrabButton.RegisterCallback<PointerUpEvent>(evt =>
                {
                    if (evt.pointerId != _grabPointerId) return;
                    ReleaseTouchGrab(evt.pointerId);
                    evt.StopPropagation();
                });

                _touchGrabButton.RegisterCallback<PointerCancelEvent>(evt =>
                {
                    if (evt.pointerId == _grabPointerId)
                        ReleaseTouchGrab(evt.pointerId);
                });

                _touchGrabButton.RegisterCallback<PointerCaptureOutEvent>(evt =>
                {
                    if (evt.pointerId == _grabPointerId)
                        ResetGrabInput();
                });
            }
        }

        private void ReleaseTouchGrab(int pointerId)
        {
            if (_touchGrabButton != null && _touchGrabButton.HasPointerCapture(pointerId))
                _touchGrabButton.ReleasePointer(pointerId);
            ResetGrabInput();
        }

        private void ResetGrabInput()
        {
            int pointerId = _grabPointerId;
            _grabPointerId = -1;
            if (pointerId != -1 && _touchGrabButton != null && _touchGrabButton.HasPointerCapture(pointerId))
                _touchGrabButton.ReleasePointer(pointerId);
            if (InputAssetManager.Instance != null)
            {
                InputAssetManager.Instance.SetTouchPrimaryInteract(false);
                InputAssetManager.Instance.SetTouchSecondaryInteract(false);
            }
        }

        private void ResetAllTouchControls()
        {
            ResetJoystickVisualAndInput();
            if (_lookPointerId != -1 && _touchLookArea != null && _touchLookArea.HasPointerCapture(_lookPointerId))
                _touchLookArea.ReleasePointer(_lookPointerId);
            _lookPointerId = -1;
            ResetGrabInput();
            if (InputAssetManager.Instance != null)
                InputAssetManager.Instance.ClearTouchState();
        }

        private void UpdateTouchControlVisuals()
        {
            if (_playerCrouchRef == null)
                _playerCrouchRef = FindFirstObjectByType<PlayerCrouch>();
            if (_lockPickRayRef == null)
                _lockPickRayRef = FindFirstObjectByType<LockPickRay>();
            if (_trapRayRef == null)
                _trapRayRef = FindFirstObjectByType<RayRemoveTraps>();
            if (_fallingHolderRef == null)
                _fallingHolderRef = FindFirstObjectByType<FallingHolder>();

            bool hideJoystick = _fallingHolderRef != null && _fallingHolderRef.IsLandBadPlaying;
            if (hideJoystick && !_joystickHiddenForLandBad)
            {
                _joystickHiddenForLandBad = true;
                if (_joystickPointerId != -1)
                    ReleaseTouchJoystick(_joystickPointerId);
                else
                    ResetJoystickVisualAndInput();
            }
            else if (!hideJoystick)
            {
                _joystickHiddenForLandBad = false;
            }
            SetVisible(_touchJoystickBase, !hideJoystick);

            if (_touchCrouchIcon != null)
            {
                bool crouched = _playerCrouchRef != null && _playerCrouchRef.IsCrouched;
                ApplyCrouchIconState(crouched, force: false);
            }

            if (_touchGrabButton != null)
            {
                var pi = PlayerInteraction.Instance;
                bool canInteract =
                    (pi != null && (pi.IsHoveringItem || pi.IsHoveringDoorOrInteractable || pi.IsHoveringClimb)) ||
                    (_lockPickRayRef != null && _lockPickRayRef.availableToLockPick) ||
                    (_trapRayRef != null && _trapRayRef.Trapped);

                if (canInteract)
                    _touchGrabButton.AddToClassList("touch-grab-btn--active");
                else
                    _touchGrabButton.RemoveFromClassList("touch-grab-btn--active");
            }
        }

        private void ApplyCrouchIconState(bool crouched, bool force)
        {
            if (_touchCrouchIcon == null) return;
            if (!force && _lastCrouchedIconState.HasValue && _lastCrouchedIconState.Value == crouched)
                return;

            _lastCrouchedIconState = crouched;

            if (crouched)
            {
                // Show crouch.svg (1:1 aspect ratio) while crouching
                _touchCrouchIcon.RemoveFromClassList("touch-crouch-icon--standing");
                _touchCrouchIcon.AddToClassList("touch-crouch-icon--crouched");
                float size = 114f * _touchUiScale;
                _touchCrouchIcon.style.width = size;
                _touchCrouchIcon.style.height = size;
            }
            else
            {
                // Show stand.svg (1:2 aspect ratio) while standing/walking
                _touchCrouchIcon.RemoveFromClassList("touch-crouch-icon--crouched");
                _touchCrouchIcon.AddToClassList("touch-crouch-icon--standing");
                _touchCrouchIcon.style.width = 82f * _touchUiScale;
                _touchCrouchIcon.style.height = 164f * _touchUiScale;
            }
        }
#else
        private void HideTouchControlsForDesktop()
        {
            SetVisible(_root.Q<VisualElement>("TouchControlsRoot"), false);
            SetVisible(_root.Q<Button>("TouchDropButton"), false);
            SetVisible(_root.Q<Button>("TouchWeaponButton"), false);
        }
#endif

        private void BindBtn(string name, Action cb)
        {
            var b = _root.Q<Button>(name);
            if (b != null) b.clicked += cb;
        }

        public void SetMainHudVisible(bool visible)
        {
            SetVisible(_mainUI, visible);
            if (!visible) ResetTouchInput();
        }

        public void ResetTouchInput()
        {
#if UNITY_ANDROID || UNITY_IOS
            ResetAllTouchControls();
#endif
        }
        public void SetBlackStartAlpha(float a)
        {
            if (_blackStart == null) return;
            _blackStart.style.backgroundColor = new StyleColor(new Color(0f, 0f, 0f, Mathf.Clamp01(a)));
            _blackStart.style.display = a <= 0.005f ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void SetBlackEndVisible(bool visible, float alpha = 1f)
        {
            if (_blackEnd == null) return;
            float a = Mathf.Clamp01(alpha);
            _blackEnd.style.backgroundColor = new StyleColor(new Color(0f, 0f, 0f, a));
            SetVisible(_blackEnd, visible && a > 0.005f);
        }

        public void ShowGameOverBanner(bool visible) => SetVisible(_gameOverText, visible);
        public void ShowTheEndBanner(bool visible) => SetVisible(_theEndText, visible);

        public void ShowDayBanner(int dayIndex, float alpha)
        {
            if (_dayBanner == null) return;
            if (alpha <= 0.005f || dayIndex < 1 || dayIndex > 5)
            {
                _dayBanner.AddToClassList("hidden");
                return;
            }
            _dayBanner.RemoveFromClassList("hidden");
            if (daySprites != null && dayIndex - 1 < daySprites.Length && daySprites[dayIndex - 1] != null)
                _dayBanner.style.backgroundImage = new StyleBackground(daySprites[dayIndex - 1]);
            _dayBanner.style.unityBackgroundImageTintColor = new StyleColor(new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
        }

        public void SetBloodScreenAlpha(float alpha)
        {
            float clamped = Mathf.Clamp01(alpha);
            if (_bloodScreen != null && !Mathf.Approximately(_lastBloodAlpha, clamped))
            {
                _lastBloodAlpha = clamped;
                _bloodScreen.style.unityBackgroundImageTintColor = new StyleColor(new Color(1f, 0f, 0f, clamped));
            }
        }

        public void SetSlendrinaBloodAlpha(float alpha)
        {
            float clamped = Mathf.Clamp01(alpha);
            if (_bloodScreenSlendrina != null && !Mathf.Approximately(_lastSlendrinaAlpha, clamped))
            {
                _lastSlendrinaAlpha = clamped;
                _bloodScreenSlendrina.style.unityBackgroundImageTintColor = new StyleColor(new Color(1f, 0f, 0f, clamped));
            }
        }

        public void SetTVGrainVisible(bool visible) => SetVisible(_tvScreenSlender, visible);
        public void SetBitenVisible(bool visible) => SetVisible(_bloodScreenBiten, visible);
        public void SetDay4BloodVisible(bool visible) => SetVisible(_bloodScreenDay4, visible);
        public void SetPlayerHitVisible(bool visible) => SetVisible(_bloodScreenPlayerHit, visible);
        public void SetEndBloodVisible(bool visible) => SetVisible(_bloodScreenEnd, visible);

        public void SetTimerVisible(bool visible) => SetVisible(_timerLabel, visible);
        public void SetTimerText(string text) { if (_timerLabel != null) _timerLabel.text = text; }

        public void SetReticleState(bool doorRing, bool otherRing, bool climbRing)
        {
            _reticleDoorReq = doorRing;
            _reticleOtherReq = otherRing;
            _reticleClimbReq = climbRing;
            ApplyReticleVisibility();
        }

        private void ApplyReticleVisibility()
        {
            bool hideForLockpick = _lockpickUIVisible;
            SetVisible(_doorHighlight, !hideForLockpick && _reticleDoorReq);
            SetVisible(_othersHighlight, !hideForLockpick && _reticleOtherReq);
            SetVisible(_climbHighlight, !hideForLockpick && _reticleClimbReq);
        }

        private void EnsureBalloonSitHint()
        {
            if (_mainUI == null || _balloonSitHint != null) return;
            _balloonSitHint = new Label("(R) = Sit in balloon");
            _balloonSitHint.name = "BalloonSitAction";
            _balloonSitHint.AddToClassList("osp-label");
            _balloonSitHint.AddToClassList("hidden");
            _balloonSitHint.pickingMode = PickingMode.Ignore;
            _balloonSitHint.style.position = Position.Absolute;
            _balloonSitHint.style.left = Length.Percent(50);
            _balloonSitHint.style.bottom = 94f;
            _balloonSitHint.style.width = 420f;
            _balloonSitHint.style.marginLeft = -210f;
            _balloonSitHint.style.fontSize = 32f;
            _balloonSitHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _mainUI.Add(_balloonSitHint);
        }

        public void SetBalloonSitPrompt(bool visible, bool isInside)
        {
            if (!visible && _balloonSitHint == null) return;
            if (_balloonSitHint == null) EnsureBalloonSitHint();
            if (_balloonSitHint == null) return;
            SetVisible(_balloonSitHint, visible);
            if (visible)
            {
                string targetText = isInside ? "(R) = Exit balloon" : "(R) = Sit in balloon";
                if (!string.Equals(_lastBalloonText, targetText, StringComparison.Ordinal))
                {
                    _lastBalloonText = targetText;
                    _balloonSitHint.text = targetText;
                }
            }
        }

        public void SetDropPrompt(bool visible, string keyLabel = null)
        {
#if UNITY_ANDROID || UNITY_IOS
            SetVisible(_dropHint, false);
            SetVisible(_touchDropButton, visible);
#else
            SetVisible(_dropHint, visible);
            if (visible && _dropHint != null)
            {
                if (string.IsNullOrEmpty(keyLabel))
                    keyLabel = InputAssetManager.Instance.GetSlotDisplayName((int)InputAssetManager.RebindSlot.Drop);
                if (string.IsNullOrEmpty(keyLabel))
                    keyLabel = "Space";
                string text = $"({keyLabel}) to drop";
                if (!string.Equals(_lastDropText, text, StringComparison.Ordinal))
                {
                    _lastDropText = text;
                    _dropHint.text = text;
                }
            }
#endif
        }

        public void SetWeaponPrompt(string mode, string keyLabel = null)
        {
#if UNITY_ANDROID || UNITY_IOS
            SetVisible(_shootGun, false);
            SetVisible(_shootSling, false);
            SetVisible(_batonUse, false);
            SetVisible(_throwDynamite, false);
            SetVisible(_blastBook, false);

            bool showTouchWeapon = !string.IsNullOrEmpty(mode);
            SetVisible(_touchWeaponButton, showTouchWeapon);
            if (_touchWeaponLabel != null && showTouchWeapon)
            {
                _touchWeaponLabel.text = mode switch
                {
                    "Baton" => "ATTACK",
                    "Grenade" => "THROW",
                    "Book" => "TARGET",
                    _ => "SHOOT"
                };
            }
#else
            SetVisible(_shootGun, mode == "Gun");
            SetVisible(_shootSling, mode == "Slingshot");
            SetVisible(_batonUse, mode == "Baton");
            SetVisible(_throwDynamite, mode == "Grenade");
            SetVisible(_blastBook, mode == "Book");

            if (string.IsNullOrEmpty(mode)) return;

            if (string.IsNullOrEmpty(keyLabel))
                keyLabel = InputAssetManager.Instance.GetSlotDisplayName((int)InputAssetManager.RebindSlot.Weapon);
            if (string.IsNullOrEmpty(keyLabel))
                keyLabel = "LMB";

            Label targetLbl = mode switch
            {
                "Gun" => _shootGun,
                "Slingshot" => _shootSling,
                "Baton" => _batonUse,
                "Grenade" => _throwDynamite,
                "Book" => _blastBook,
                _ => null
            };
            if (targetLbl != null)
            {
                string prompt = mode switch
                {
                    "Baton" => $"({keyLabel}) = Attack",
                    "Grenade" => $"({keyLabel}) = Throw",
                    "Book" => $"({keyLabel}) = Target",
                    _ => $"({keyLabel}) = Shoot"
                };
                if (!string.Equals(_lastWeaponText, prompt, StringComparison.Ordinal))
                {
                    _lastWeaponText = prompt;
                    targetLbl.text = prompt;
                }
            }
#endif
        }

        public void SetAmmoUI(bool showContainer, int count)
        {
            SetVisible(_ammoUI, showContainer);
            SetVisible(_ammo1, showContainer && count >= 1);
            SetVisible(_ammo2, showContainer && count >= 2);
        }

        public void SetStoneUI(int count)
        {
            SetVisible(_stone1, count >= 1);
            SetVisible(_stone2, count >= 2);
            SetVisible(_stone3, count >= 3);
        }

        public void SetLockpickPresence(bool visible) => SetVisible(_lockPickPresence, visible);
        public void SetLockpickActiveUI(bool visible, float progress01, bool isPicking = false)
        {
#if UNITY_ANDROID || UNITY_IOS
            SetVisible(_holdEPickLockHint, false);
#else
            SetVisible(_holdEPickLockHint, visible);
#endif
            _lockpickUIVisible = visible;
            SetVisible(_lockPickRelated, visible);
            ApplyReticleVisibility();
            _isActivelyLockpicking = visible && isPicking;
            float clamped = visible ? Mathf.Clamp01(progress01) : 0f;
            if (!Mathf.Approximately(_lockpickProgress01, clamped))
            {
                _lockpickProgress01 = clamped;
                _lockpickCircularProgress?.MarkDirtyRepaint();
            }
            if (!visible && _lockpickWiggleIcon != null)
            {
                _lockpickWigglePhase = 0f;
                _lockpickWiggleIcon.style.rotate = new StyleRotate(new Rotate(Angle.Degrees(0f)));
            }
        }

        public void SetBearTrapUI(bool visible, float progress01)
        {
            SetVisible(_removeBearTrap, visible);
            float pct = Mathf.Clamp01(progress01) * 100f;
            if (_bearTrapFill != null && !Mathf.Approximately(_lastBearTrapFill, pct))
            {
                _lastBearTrapFill = pct;
                _bearTrapFill.style.width = Length.Percent(pct);
            }
        }

        public void SetItemHighlight(string text)
        {
            if (_itemHighlightText == null) return;
            bool show = !string.IsNullOrEmpty(text);
            SetVisible(_itemHighlightText, show);
            if (show) _itemHighlightText.text = text;
        }

        public void SetNeedHint(string text)
        {
            if (_needHintText == null) return;
            bool show = !string.IsNullOrEmpty(text);
            SetVisible(_needHintText, show);
            if (show) _needHintText.text = text;
        }

        public void SetGrannyGoneText(string text)
        {
            if (_grannyGoneText == null) return;
            bool show = !string.IsNullOrEmpty(text);
            SetVisible(_grannyGoneText, show);
            if (show) _grannyGoneText.text = text;
        }

        public void SetGrandpaGoneText(string text)
        {
            if (_grandpaGoneText == null) return;
            bool show = !string.IsNullOrEmpty(text);
            SetVisible(_grandpaGoneText, show);
            if (show) _grandpaGoneText.text = text;
        }

        public void SetPaperCodeUI(bool visible, string code)
        {
            SetVisible(_paperPanel, visible);
            if (_paperText != null && !string.IsNullOrEmpty(code)) _paperText.text = code;
        }

        public void SetTicketUI(bool normal, bool intense)
        {
            SetVisible(_ticketNormal, normal);
            SetVisible(_ticketIntense, intense);
        }

        public void SetBedButton(bool visible, bool isSofa, Action onClick)
        {
            ActiveBedExitCallback = visible ? onClick : null;
            SetVisible(_bedActionBtn, visible);
            if (_bedActionBtn != null && visible)
            {
                Sprite s = isSofa ? sofaHideSprite : bedHideSprite;
                if (s != null) _bedActionBtn.style.backgroundImage = new StyleBackground(s);
            }
        }

        public void SetPauseMenuVisible(bool visible)
        {
            SetVisible(_pauseMenu, visible);
#if UNITY_ANDROID || UNITY_IOS
            if (visible)
                ResetAllTouchControls();
            SetVisible(_touchControlsRoot, !visible);
#endif
            if (!visible)
            {
                SetVisible(_keybindMenu, false);
                SetVisible(_areYouSureQuit, false);
                SetVisible(_areYouSureRestart, false);
            }
            else
            {
                SetVisible(_gameInfoOverlay, false);
                _standaloneInfoVisible = false;
                RefreshGameInfoStats();
            }
        }

        public void ToggleStandaloneGameInfo()
        {
            _standaloneInfoVisible = !_standaloneInfoVisible;
            if (_standaloneInfoVisible) RefreshGameInfoStats();
            SetVisible(_gameInfoOverlay, _standaloneInfoVisible);
        }

        public void SetStandaloneGameInfoVisible(bool visible)
        {
            _standaloneInfoVisible = visible;
            if (visible) RefreshGameInfoStats();
            SetVisible(_gameInfoOverlay, visible);
        }

        public bool IsSubModalOpen()
        {
            return (_keybindMenu != null && !_keybindMenu.ClassListContains("hidden")) ||
                   (_areYouSureQuit != null && !_areYouSureQuit.ClassListContains("hidden")) ||
                   (_areYouSureRestart != null && !_areYouSureRestart.ClassListContains("hidden"));
        }

        public void BackToPauseFromSubModal()
        {
            if (KeyBindRef != null) KeyBindRef.WaitingForKey = false;
            SetVisible(_keybindMenu, false);
            SetVisible(_areYouSureQuit, false);
            SetVisible(_areYouSureRestart, false);
            SetVisible(_pauseMenu, true);
        }

        public void UpdateKeybindUI(string actionTitle, string keyLabel, bool waitingForEnter)
        {
            if (_kbActionTitle != null) _kbActionTitle.text = actionTitle;
            if (_kbRebindBtn != null) _kbRebindBtn.text = keyLabel;
            SetVisible(_kbSaveEnterText, waitingForEnter);
        }

        public void ApplyNightmareHUDTheme(bool nightmare)
        {
            Sprite lpSpr = nightmare ? nightmareLockpickSprite : normalLockpickSprite;
            Sprite ppSpr = nightmare ? nightmarePaperSprite : normalPaperSprite;
            Sprite tkSpr = nightmare ? nightmareTicketSprite : normalTicketSprite;
            if (_lockPickPresence != null && lpSpr != null)
                _lockPickPresence.style.backgroundImage = new StyleBackground(lpSpr);
            if (_paperPanel != null && ppSpr != null)
                _paperPanel.style.backgroundImage = new StyleBackground(ppSpr);
            if (_ticketNormal != null && tkSpr != null)
                _ticketNormal.style.backgroundImage = new StyleBackground(tkSpr);

            string activeSkin = PlayerPrefs.GetString(GameSettingsKeys.ActiveSkin, "Default");
            Sprite stoneSpr = activeSkin switch
            {
                "Lava" => stoneLavaSprite,
                "Ice" => stoneIceSprite,
                "Magenta" => stonePowerSprite,
                _ => stoneNormalSprite
            };
            if (stoneSpr != null)
            {
                if (_stone1 != null) _stone1.style.backgroundImage = new StyleBackground(stoneSpr);
                if (_stone2 != null) _stone2.style.backgroundImage = new StyleBackground(stoneSpr);
                if (_stone3 != null) _stone3.style.backgroundImage = new StyleBackground(stoneSpr);
            }
        }

        public void RefreshGameInfoStats()
        {
            string[] diffs = { "Easy", "Normal", "Hard", "Extreme", "Impossible" };
            int d = DifficultyLevel.Current;
            string diffStr = "Difficulty : " + diffs[d];

            bool grannyOn = GameSettingsKeys.GetBool(GameSettingsKeys.GrannyEnabled, true);
            bool sling = GameSettingsKeys.GetBool(GameSettingsKeys.UnlockGrannyWP, false) &&
                         GameSettingsKeys.GetBool(GameSettingsKeys.GrannyWeapon, false);
            string grannyStr = !grannyOn ? "Granny : Off" : (sling ? "Granny : On (Slingshot)" : "Granny : On");

            bool grandpaOn = GameSettingsKeys.GetBool(GameSettingsKeys.GrandpaEnabled, true);
            string grandpaStr = grandpaOn ? "Grandpa : On (Shotgun)" : "Grandpa : Off";

            string slendrinaStr = GameSettingsKeys.GetBool(GameSettingsKeys.SlendrinaEnabled, true) ? "Slendrina : On" : "Slendrina : Off";

            bool seed = GameSettingsKeys.GetBool(GameSettingsKeys.UnlockSeedSystem, false) &&
                        GameSettingsKeys.GetBool(GameSettingsKeys.SeedSystemEnabled, false);
            int p = Mathf.Clamp(PlayerPrefs.GetInt(GameSettingsKeys.PresetChooser, 1), 1, 6);
            string[] presetWords = { "One", "Two", "Three", "Four", "Five", "Six" };
            string presetStr = seed ? $"Seed : {PlayerPrefs.GetInt(GameSettingsKeys.GameSeed, 0)}" : $"Preset : {presetWords[p - 1]}";

            int extrasMode = GameSettingsKeys.GetExtrasMode();
            string extrasStr = extrasMode switch
            {
                GameSettingsKeys.ExtrasModeEvolved => "Extras : Evolved",
                GameSettingsKeys.ExtrasModeEnhanced => "Extras : Enhanced",
                _ => "Extras : Off"
            };

            SetText(_statDiff, diffStr);
            SetText(_statGranny, grannyStr);
            SetText(_statGrandpa, grandpaStr);
            SetText(_statSlendrina, slendrinaStr);
            SetText(_statPreset, presetStr);
            SetText(_statExtras, extrasStr);

            SetText(_vStatDiff, diffStr);
            SetText(_vStatGranny, grannyStr);
            SetText(_vStatGrandpa, grandpaStr);
            SetText(_vStatSlendrina, slendrinaStr);
            SetText(_vStatPreset, presetStr);
            SetText(_vStatExtras, extrasStr);
        }

        private static void SetText(Label lbl, string txt)
        {
            if (lbl != null && !string.Equals(lbl.text, txt, StringComparison.Ordinal))
                lbl.text = txt;
        }

        private static void SetVisible(VisualElement el, bool visible)
        {
            if (el == null) return;
            bool isHidden = el.ClassListContains("hidden");
            if (visible && isHidden) el.RemoveFromClassList("hidden");
            else if (!visible && !isHidden) el.AddToClassList("hidden");
        }
    }
}
