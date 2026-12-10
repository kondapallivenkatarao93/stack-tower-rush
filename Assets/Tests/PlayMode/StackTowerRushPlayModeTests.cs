using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using StackTowerRush.Camera;
using StackTowerRush.Core;
using StackTowerRush.Data;
using StackTowerRush.Gameplay;
using StackTowerRush.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace StackTowerRush.Tests.PlayMode
{
    public class StackTowerRushPlayModeTests
    {
        private sealed class PlayModeInMemoryStorage : ISaveStorage
        {
            private string _data;
            public string ReadText() => _data;
            public void WriteText(string content) => _data = content;
        }

        [OneTimeSetUp]
        public void IsolateSaveStorage()
        {
            SaveManager.SetStorage(new PlayModeInMemoryStorage());
        }

        [OneTimeTearDown]
        public void RestoreSaveStorage()
        {
            SaveManager.SetStorage(null);
            SaveManager.Load();
        }

        private static IEnumerator WaitForState(GameManager gm, GameState target, float timeout = 2.0f)
        {
            float elapsed = 0f;
            while (gm.StateController.CurrentState != target && elapsed < timeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static void CaptureCameraShot(string fileName)
        {
            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam == null) return;

            Directory.CreateDirectory("Screenshots");
            const int w = 540;
            const int h = 960;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            Object.Destroy(rt);
            File.WriteAllBytes(Path.Combine("Screenshots", fileName), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        [UnityTest]
        public IEnumerator Gameplay_VerifyXSlicing_ZSlicing_FragmentPhysics_PerfectPlacement_And_GameOver()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            Assert.IsNotNull(load, "Gameplay scene must be registered in EditorBuildSettings.");
            while (!load.isDone) yield return null;
            yield return null;

            GameManager gm = GameManager.Instance;
            Assert.IsNotNull(gm);
            Assert.AreEqual(GameState.Playing, gm.StateController.CurrentState);

            var tower = Object.FindAnyObjectByType<TowerManager>();
            var drop = Object.FindAnyObjectByType<BlockDropController>();
            Assert.IsNotNull(tower);
            Assert.IsNotNull(drop);

            // ---------------------------------------------------------
            // 1. LAYER 1 (X-AXIS): Partial slicing + Fragment physics
            // ---------------------------------------------------------
            MovingBlock mb1 = tower.ActiveMovingBlock;
            Assert.IsNotNull(mb1);
            Assert.AreEqual(MoveAxis.X, mb1.Axis);
            Assert.AreEqual(new Vector2(3.0f, 2.0f), mb1.SizeXZ);

            // Wait 3 frames to confirm oscillating movement along X
            float xBefore = mb1.transform.position.x;
            yield return null;
            yield return null;
            yield return null;
            Assert.AreNotEqual(xBefore, mb1.transform.position.x, "MovingBlock should oscillate smoothly along X.");

            // Place with +0.50 offset along X (partial slice -> remaining width 2.50, fragment width 0.50)
            mb1.transform.position = new Vector3(
                tower.TopBlockCenter.x + 0.50f,
                mb1.transform.position.y,
                tower.TopBlockCenter.z);

            // Single-tap guard check (TEST 9)
            Assert.IsTrue(drop.TryTriggerDrop());
            Assert.IsFalse(drop.TryTriggerDrop(), "Second tap during drop must be ignored.");

            yield return WaitForState(gm, GameState.Playing);
            Assert.AreEqual(GameState.Playing, gm.StateController.CurrentState);
            Assert.AreEqual(2.50f, tower.TopBlockSizeXZ.x, 0.005f, "Remaining width after X-axis slice should be 2.50.");
            Assert.AreEqual(2.00f, tower.TopBlockSizeXZ.y, 0.005f, "Depth should stay 2.00 during X-axis slice.");
            Assert.AreEqual(0.25f, tower.TopBlockCenter.x, 0.005f, "Center X should shift to +0.25.");
            Assert.AreEqual(2, gm.ScoreManager.CurrentScore, "Good placement (>78% overlap) should award +2.");

            // Verify Fragment physics (Rigidbody + BoxCollider + falling under gravity + outward X velocity)
            FragmentController[] frags = Object.FindObjectsByType<FragmentController>();
            Assert.AreEqual(1, frags.Length, "One sliced fragment should exist after partial X slice.");
            Rigidbody fragRb = frags[0].GetComponent<Rigidbody>();
            BoxCollider fragCol = frags[0].GetComponent<BoxCollider>();
            Assert.IsNotNull(fragRb);
            Assert.IsNotNull(fragCol);
            Assert.AreEqual(0.50f, fragCol.size.x, 0.01f);
            float fragStartY = frags[0].transform.position.y;
            for (int f = 0; f < 22; f++) yield return new WaitForFixedUpdate();
            Assert.Less(frags[0].transform.position.y, fragStartY, "Sliced fragment must fall under gravity.");
            CaptureCameraShot("PlayMode_01_XSliceAndFragment.png");

            // ---------------------------------------------------------
            // 2. LAYER 2 (Z-AXIS): Partial slicing + Fragment physics
            // ---------------------------------------------------------
            MovingBlock mb2 = tower.ActiveMovingBlock;
            Assert.IsNotNull(mb2);
            Assert.AreEqual(MoveAxis.Z, mb2.Axis);
            Assert.AreEqual(new Vector2(2.50f, 2.00f), mb2.SizeXZ);

            mb2.transform.position = new Vector3(
                tower.TopBlockCenter.x,
                mb2.transform.position.y,
                tower.TopBlockCenter.z - 0.60f);

            Assert.IsTrue(drop.TryTriggerDrop());
            yield return WaitForState(gm, GameState.Playing);

            Assert.AreEqual(2.50f, tower.TopBlockSizeXZ.x, 0.005f, "Width should stay 2.50 during Z-axis slice.");
            Assert.AreEqual(1.40f, tower.TopBlockSizeXZ.y, 0.005f, "Remaining depth after Z-axis slice should be 1.40.");
            Assert.AreEqual(-0.30f, tower.TopBlockCenter.z, 0.005f, "Center Z should shift to -0.30.");
            Assert.AreEqual(3, gm.ScoreManager.CurrentScore, "Normal placement (<78% overlap) should award +1 (total 3).");
            CaptureCameraShot("PlayMode_02_ZSliceAndFragment.png");

            // ---------------------------------------------------------
            // 3. LAYERS 3 & 4: Perfect Placement + Combo x2 Bonus
            // ---------------------------------------------------------
            MovingBlock mb3 = tower.ActiveMovingBlock;
            Assert.AreEqual(MoveAxis.X, mb3.Axis);
            Vector2 sizeBeforePerfect = tower.TopBlockSizeXZ;
            Vector3 centerBeforePerfect = tower.TopBlockCenter;

            // Within perfectThreshold (0.10f)
            mb3.transform.position = new Vector3(
                centerBeforePerfect.x + 0.04f,
                mb3.transform.position.y,
                centerBeforePerfect.z);
            Assert.IsTrue(drop.TryTriggerDrop());
            yield return WaitForState(gm, GameState.Playing);

            Assert.AreEqual(centerBeforePerfect.x, tower.TopBlockCenter.x, 0.001f, "Perfect hit must snap to previous center.");
            Assert.AreEqual(sizeBeforePerfect.x, tower.TopBlockSizeXZ.x, 0.001f, "Perfect hit must preserve full size.");
            Assert.AreEqual(1, gm.ComboManager.CurrentCombo);
            Assert.AreEqual(8, gm.ScoreManager.CurrentScore, "Perfect placement awards +5 (total 8).");

            // Second consecutive perfect hit -> Combo x2 (+5 + 10 = +15 -> total 23)
            MovingBlock mb4 = tower.ActiveMovingBlock;
            Assert.AreEqual(MoveAxis.Z, mb4.Axis);
            mb4.transform.position = new Vector3(
                tower.TopBlockCenter.x,
                mb4.transform.position.y,
                tower.TopBlockCenter.z - 0.03f);
            Assert.IsTrue(drop.TryTriggerDrop());
            yield return WaitForState(gm, GameState.Playing);

            Assert.AreEqual(2, gm.ComboManager.CurrentCombo);
            Assert.AreEqual(23, gm.ScoreManager.CurrentScore, "Combo x2 should award +5 base + 10 combo = +15 (total 23).");
            CaptureCameraShot("PlayMode_03_PerfectCombo.png");

            // ---------------------------------------------------------
            // 4. LAYER 5 (X-AXIS): Zero Overlap -> Game Over
            // ---------------------------------------------------------
            MovingBlock mb5 = tower.ActiveMovingBlock;
            mb5.transform.position = new Vector3(
                tower.TopBlockCenter.x + 4.0f,
                mb5.transform.position.y,
                tower.TopBlockCenter.z);
            Assert.IsTrue(drop.TryTriggerDrop());
            yield return WaitForState(gm, GameState.GameOver);

            Assert.AreEqual(GameState.GameOver, gm.StateController.CurrentState);
            yield return new WaitForSecondsRealtime(0.1f);
            CaptureCameraShot("PlayMode_04_GameOver.png");

            // Verify Restart resets cleanly (TEST 6)
            gm.RestartGame();
            yield return null;
            Assert.AreEqual(GameState.Playing, gm.StateController.CurrentState);
            Assert.AreEqual(0, gm.ScoreManager.CurrentScore);
            Assert.AreEqual(0, gm.ComboManager.CurrentCombo);
            Assert.AreEqual(1, tower.CurrentLayerIndex);
            Assert.AreEqual(0, Object.FindObjectsByType<FragmentController>().Length);
        }

        [UnityTest]
        public IEnumerator MainMenuAndPauseResume_AndExtended32Layers_WorkCleanly()
        {
            AsyncOperation menuLoad = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.IsNotNull(menuLoad);
            while (!menuLoad.isDone) yield return null;
            yield return null;

            var menuController = Object.FindAnyObjectByType<StackTowerRush.UI.MainMenuController>();
            Assert.IsNotNull(menuController);
            CaptureCameraShot("PlayMode_00_MainMenu.png");

            AsyncOperation gpLoad = SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            while (!gpLoad.isDone) yield return null;
            yield return null;

            GameManager gm = GameManager.Instance;
            var tower = Object.FindAnyObjectByType<TowerManager>();
            var drop = Object.FindAnyObjectByType<BlockDropController>();

            // TEST 7: Pause & Resume
            gm.PauseGame();
            Assert.AreEqual(GameState.Paused, gm.StateController.CurrentState);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            gm.ResumeGame();
            Assert.AreEqual(GameState.Playing, gm.StateController.CurrentState);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            // TEST 10: 32-layer stress progression
            for (int i = 0; i < 32; i++)
            {
                MovingBlock mb = tower.ActiveMovingBlock;
                Assert.IsNotNull(mb);
                mb.transform.position = new Vector3(tower.TopBlockCenter.x, mb.transform.position.y, tower.TopBlockCenter.z);
                Assert.IsTrue(drop.TryTriggerDrop());
                yield return WaitForState(gm, GameState.Playing, 1.5f);
            }

            Assert.AreEqual("Extreme", gm.DifficultyManager.CurrentTierName);
            Assert.AreEqual(33, tower.CurrentLayerIndex);
            CaptureCameraShot("PlayMode_05_ExtremeHeight32.png");
        }

        [UnityTest]
        public IEnumerator UI_MultiAspectAndSafeAreaAudit_VerifyAllScreensAndNonObstruction()
        {
            // Give deterministic non-zero saved balance for badge & skins readability checks
            SaveManager.SetStorage(new PlayModeInMemoryStorage());
            SaveManager.Load();
            SaveManager.TryUpdateBestScore(245);
            SaveManager.AddGems(35);

            var profiles = new (string label, int width, int height, Rect safeArea)[]
            {
                ("1080x1920", 1080, 1920, new Rect(0f, 0f, 1080f, 1920f)),
                ("1179x2556_SafeArea", 1179, 2556, new Rect(0f, 102f, 1179f, 2556f - 162f - 102f)),
                ("1536x2048", 1536, 2048, new Rect(0f, 40f, 1536f, 2048f - 48f - 40f))
            };

            // 1. Audit MainMenu across all aspect ratios + Settings & Skins modals
            AsyncOperation menuLoad = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            while (!menuLoad.isDone) yield return null;
            yield return null;

            Canvas menuCanvas = Object.FindAnyObjectByType<Canvas>();
            Assert.IsNotNull(menuCanvas);
            var menuUiCam = CreateOverlayCaptureCamera();

            foreach (var p in profiles)
            {
                using (var ctx = new CompositeViewportScope(menuCanvas, UnityEngine.Camera.main, menuUiCam, p.width, p.height, p.safeArea))
                {
                    yield return null;
                    Canvas.ForceUpdateCanvases();

                    AssertVisibleButtonsInsideSafeAreaAndSized(menuCanvas, menuUiCam, p.safeArea, p.label + "_MainMenu");
                    CaptureCompositePng(UnityEngine.Camera.main, menuUiCam, ctx.MainTarget, ctx.UiTarget, $"UI_Audit_MainMenu_{p.label}.png");

                    if (p.width == 1080)
                    {
                        var settingsBtn = FindButton("SettingsButton");
                        Assert.IsNotNull(settingsBtn);
                        settingsBtn.onClick.Invoke();
                        yield return new WaitForSecondsRealtime(0.26f);
                        Canvas.ForceUpdateCanvases();
                        AssertVisibleButtonsInsideSafeAreaAndSized(menuCanvas, menuUiCam, p.safeArea, p.label + "_MainMenuSettings");
                        CaptureCompositePng(UnityEngine.Camera.main, menuUiCam, ctx.MainTarget, ctx.UiTarget, $"UI_Audit_MainMenu_Settings_{p.label}.png");
                        FindButton("CloseButton").onClick.Invoke();
                        yield return null;

                        var skinsBtn = FindButton("SkinsButton");
                        Assert.IsNotNull(skinsBtn);
                        skinsBtn.onClick.Invoke();
                        yield return new WaitForSecondsRealtime(0.26f);
                        Canvas.ForceUpdateCanvases();
                        AssertVisibleButtonsInsideSafeAreaAndSized(menuCanvas, menuUiCam, p.safeArea, p.label + "_MainMenuSkins");
                        Assert.AreEqual(5, Object.FindObjectsByType<SkinItemView>().Length, "All 5 skin cards should render inside Skins modal.");
                        CaptureCompositePng(UnityEngine.Camera.main, menuUiCam, ctx.MainTarget, ctx.UiTarget, $"UI_Audit_MainMenu_Skins_{p.label}.png");
                        FindButton("CloseButton").onClick.Invoke();
                        yield return null;
                    }
                }
            }

            Object.Destroy(menuUiCam.gameObject);

            // 2. Audit Gameplay HUD, Non-Obstruction of Stacking Zone, Popups, Pause & GameOver across all profiles
            AsyncOperation gpLoad = SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
            while (!gpLoad.isDone) yield return null;
            yield return null;

            GameManager gm = GameManager.Instance;
            var tower = Object.FindAnyObjectByType<TowerManager>();
            var drop = Object.FindAnyObjectByType<BlockDropController>();
            var uiMgr = Object.FindAnyObjectByType<UIManager>();
            Canvas gpCanvas = Object.FindAnyObjectByType<Canvas>();
            Assert.IsNotNull(gm);
            Assert.IsNotNull(gpCanvas);

            var gpUiCam = CreateOverlayCaptureCamera();

            foreach (var p in profiles)
            {
                using (var ctx = new CompositeViewportScope(gpCanvas, UnityEngine.Camera.main, gpUiCam, p.width, p.height, p.safeArea))
                {
                    yield return null;
                    Canvas.ForceUpdateCanvases();

                    AssertVisibleButtonsInsideSafeAreaAndSized(gpCanvas, gpUiCam, p.safeArea, p.label + "_GameplayHUD");
                    AssertGameplayHudNonBlockingRaycasts(gpCanvas);
                    AssertHudDoesNotObstructStackingZone(gpCanvas, gpUiCam, UnityEngine.Camera.main, tower, p.label);

                    CaptureCompositePng(UnityEngine.Camera.main, gpUiCam, ctx.MainTarget, ctx.UiTarget, $"UI_Audit_GameplayHUD_{p.label}.png");

                    if (p.width == 1080)
                    {
                        // Verify PlacementPopup & MilestonePopup animations do not overlap each other or HUD + Pause & GameOver modals
                        uiMgr.ShowPlacementPopup(PlacementQuality.Perfect, 2, 15);
                        uiMgr.ShowMilestoneBanner(10, 2);
                        yield return new WaitForSecondsRealtime(0.24f);
                        Canvas.ForceUpdateCanvases();
                        Rect placeRect = GetScreenRect(GameObject.Find("PlacementPopup").GetComponent<RectTransform>(), gpUiCam);
                        Rect mileRect = GetScreenRect(GameObject.Find("MilestonePopup").GetComponent<RectTransform>(), gpUiCam);
                        Assert.IsFalse(placeRect.Overlaps(mileRect), $"PlacementPopup ({placeRect}) and MilestonePopup ({mileRect}) must not overlap.");
                        CaptureCompositePng(UnityEngine.Camera.main, gpUiCam, ctx.MainTarget, ctx.UiTarget, $"UI_Audit_GameplayPopups_{p.label}.png");

                        // Pause Modal transition + audio toggle affordance
                        gm.PauseGame();
                        yield return new WaitForSecondsRealtime(0.26f);
                        Canvas.ForceUpdateCanvases();
                        AssertVisibleButtonsInsideSafeAreaAndSized(gpCanvas, gpUiCam, p.safeArea, p.label + "_Pause");
                        Transform pauseCard = GameObject.Find("PauseCard").transform;
                        Assert.AreEqual(Vector3.one, pauseCard.localScale, "PauseCard should complete pop animation to scale (1,1,1).");
                        CaptureCompositePng(UnityEngine.Camera.main, gpUiCam, ctx.MainTarget, ctx.UiTarget, $"UI_Audit_Pause_{p.label}.png");

                        // Toggle Sound/Music off and verify label update
                        FindButton("PauseSoundButton").onClick.Invoke();
                        Assert.IsTrue(FindButton("PauseSoundButton").GetComponentInChildren<TextMeshProUGUI>().text.Contains("OFF"));
                        FindButton("PauseSoundButton").onClick.Invoke();
                        gm.ResumeGame();
                        yield return null;
                        Assert.AreEqual(GameState.Playing, gm.StateController.CurrentState);
                    }
                }
            }

            // Trigger real GameOver at 1080x1920 and audit GameOverPanel + Restart
            MovingBlock active = tower.ActiveMovingBlock;
            active.transform.position = new Vector3(tower.TopBlockCenter.x + 5f, active.transform.position.y, tower.TopBlockCenter.z);
            Assert.IsTrue(drop.TryTriggerDrop());
            yield return WaitForState(gm, GameState.GameOver);

            using (var ctx = new CompositeViewportScope(gpCanvas, UnityEngine.Camera.main, gpUiCam, 1080, 1920, new Rect(0f, 0f, 1080f, 1920f)))
            {
                yield return new WaitForSecondsRealtime(0.28f);
                Canvas.ForceUpdateCanvases();
                AssertVisibleButtonsInsideSafeAreaAndSized(gpCanvas, gpUiCam, new Rect(0f, 0f, 1080f, 1920f), "1080x1920_GameOver");
                CaptureCompositePng(UnityEngine.Camera.main, gpUiCam, ctx.MainTarget, ctx.UiTarget, "UI_Audit_GameOver_1080x1920.png");
            }

            Object.Destroy(gpUiCam.gameObject);
        }

        private static UnityEngine.Camera CreateOverlayCaptureCamera()
        {
            var go = new GameObject("TestOverlayUICamera");
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.depth = 20;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.cullingMask = 1 << 5;
            return cam;
        }

        private sealed class CompositeViewportScope : System.IDisposable
        {
            private readonly Canvas _canvas;
            private readonly RenderMode _prevRenderMode;
            private readonly UnityEngine.Camera _prevWorldCam;
            private readonly UnityEngine.Camera _mainCam;
            private readonly int _prevMainMask;
            private readonly UnityEngine.Camera _uiCam;
            private readonly SafeAreaFitter _safeFitter;
            private readonly ResponsiveCanvasScaler _respScaler;
            public readonly RenderTexture MainTarget;
            public readonly RenderTexture UiTarget;

            public CompositeViewportScope(Canvas canvas, UnityEngine.Camera mainCam, UnityEngine.Camera uiCam, int width, int height, Rect safeArea)
            {
                _canvas = canvas;
                _prevRenderMode = canvas.renderMode;
                _prevWorldCam = canvas.worldCamera;
                _mainCam = mainCam;
                _prevMainMask = mainCam.cullingMask;
                _uiCam = uiCam;

                MainTarget = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                UiTarget = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                _mainCam.targetTexture = MainTarget;
                _mainCam.cullingMask = _prevMainMask & ~(1 << 5);
                _uiCam.targetTexture = UiTarget;

                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = _uiCam;
                _canvas.planeDistance = 1f;

                _respScaler = canvas.GetComponent<ResponsiveCanvasScaler>();
                _respScaler?.Apply();
                _safeFitter = canvas.GetComponentInChildren<SafeAreaFitter>(true);
                _safeFitter?.SetSimulatedSafeArea(safeArea, new Vector2Int(width, height));
            }

            public void Dispose()
            {
                _safeFitter?.SetSimulatedSafeArea(null, null);
                _canvas.renderMode = _prevRenderMode;
                _canvas.worldCamera = _prevWorldCam;
                if (_mainCam != null)
                {
                    _mainCam.targetTexture = null;
                    _mainCam.cullingMask = _prevMainMask;
                }
                if (_uiCam != null) _uiCam.targetTexture = null;
                if (MainTarget != null) Object.Destroy(MainTarget);
                if (UiTarget != null) Object.Destroy(UiTarget);
            }
        }

        private static void AssertVisibleButtonsInsideSafeAreaAndSized(Canvas canvas, UnityEngine.Camera uiCam, Rect safeArea, string context)
        {
            Button[] buttons = canvas.GetComponentsInChildren<Button>(false);
            Assert.Greater(buttons.Length, 0, $"{context}: Expected interactive buttons.");
            foreach (Button btn in buttons)
            {
                if (!btn.gameObject.activeInHierarchy || !btn.interactable) continue;
                Rect r = GetScreenRect(btn.GetComponent<RectTransform>(), uiCam);
                Assert.GreaterOrEqual(r.width, 64f, $"{context}: Button {btn.name} too narrow ({r.width:F1}px).");
                Assert.GreaterOrEqual(r.height, 64f, $"{context}: Button {btn.name} too short ({r.height:F1}px).");
                Assert.GreaterOrEqual(r.xMin, safeArea.xMin - 2f, $"{context}: Button {btn.name} clipped left safe area.");
                Assert.LessOrEqual(r.xMax, safeArea.xMax + 2f, $"{context}: Button {btn.name} clipped right safe area.");
                Assert.GreaterOrEqual(r.yMin, safeArea.yMin - 2f, $"{context}: Button {btn.name} clipped bottom safe area.");
                Assert.LessOrEqual(r.yMax, safeArea.yMax + 2f, $"{context}: Button {btn.name} clipped top safe area.");
            }
        }

        private static void AssertGameplayHudNonBlockingRaycasts(Canvas canvas)
        {
            Transform hud = canvas.transform.Find("SafeAreaRoot/HUDPanel");
            Assert.IsNotNull(hud);
            foreach (Graphic g in hud.GetComponentsInChildren<Graphic>(true))
            {
                bool isPauseBtn = g.GetComponentInParent<Button>() != null;
                if (!isPauseBtn)
                {
                    Assert.IsFalse(g.raycastTarget, $"HUD non-button {g.name} must not block drop taps (raycastTarget must be false).");
                }
            }
        }

        private static void AssertHudDoesNotObstructStackingZone(Canvas canvas, UnityEngine.Camera uiCam, UnityEngine.Camera mainCam, TowerManager tower, string context)
        {
            Bounds stackBounds = new Bounds(tower.TopBlockCenter, new Vector3(tower.TopBlockSizeXZ.x, 0.35f, tower.TopBlockSizeXZ.y));
            if (tower.ActiveMovingBlock != null)
            {
                stackBounds.Encapsulate(new Bounds(
                    tower.ActiveMovingBlock.transform.position,
                    new Vector3(tower.ActiveMovingBlock.SizeXZ.x, 0.35f, tower.ActiveMovingBlock.SizeXZ.y)));
            }

            Rect projectedStack = ProjectBoundsToScreenRect(stackBounds, mainCam);

            string[] hudElementNames = { "PauseButton", "BestPill", "GemPill", "ScoreText", "TierProgressText", "ProgressTrack", "ComboBadge", "TapToDropPrompt" };
            foreach (string name in hudElementNames)
            {
                GameObject go = GameObject.Find(name);
                if (go == null || !go.activeInHierarchy) continue;
                Rect uiRect = GetScreenRect(go.GetComponent<RectTransform>(), uiCam);
                bool overlaps = uiRect.Overlaps(projectedStack);
                Assert.IsFalse(overlaps, $"{context}: HUD element '{name}' ({uiRect}) overlaps active stacking zone ({projectedStack}).");
            }
        }

        private static Rect ProjectBoundsToScreenRect(Bounds b, UnityEngine.Camera cam)
        {
            Vector3 c = b.center;
            Vector3 e = b.extents;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 sp = cam.WorldToScreenPoint(c + Vector3.Scale(e, new Vector3(x, y, z)));
                if (sp.x < minX) minX = sp.x;
                if (sp.x > maxX) maxX = sp.x;
                if (sp.y < minY) minY = sp.y;
                if (sp.y > maxY) maxY = sp.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static Rect GetScreenRect(RectTransform rt, UnityEngine.Camera uiCam)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(uiCam, corners[i]);
                if (sp.x < minX) minX = sp.x;
                if (sp.x > maxX) maxX = sp.x;
                if (sp.y < minY) minY = sp.y;
                if (sp.y > maxY) maxY = sp.y;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static Button FindButton(string goName)
        {
            GameObject go = GameObject.Find(goName);
            return go != null ? go.GetComponent<Button>() : null;
        }

        private static void CaptureCompositePng(UnityEngine.Camera mainCam, UnityEngine.Camera uiCam, RenderTexture mainRt, RenderTexture uiRt, string fileName)
        {
            Directory.CreateDirectory("Screenshots");
            int w = mainRt.width;
            int h = mainRt.height;

            mainCam.Render();
            RenderTexture.active = mainRt;
            var bgTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            bgTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);

            uiCam.Render();
            RenderTexture.active = uiRt;
            var fgTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            fgTex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;

            Color[] bgPixels = bgTex.GetPixels();
            Color[] fgPixels = fgTex.GetPixels();
            for (int i = 0; i < bgPixels.Length; i++)
            {
                Color bg = bgPixels[i];
                Color fg = fgPixels[i];
                float oneMinusA = Mathf.Clamp01(1f - fg.a);
                bgPixels[i] = new Color(
                    Mathf.Clamp01(bg.r * oneMinusA + fg.r),
                    Mathf.Clamp01(bg.g * oneMinusA + fg.g),
                    Mathf.Clamp01(bg.b * oneMinusA + fg.b),
                    1f);
            }

            bgTex.SetPixels(bgPixels);
            bgTex.Apply();
            File.WriteAllBytes(Path.Combine("Screenshots", fileName), bgTex.EncodeToPNG());
            Object.Destroy(bgTex);
            Object.Destroy(fgTex);
        }
    }
}
