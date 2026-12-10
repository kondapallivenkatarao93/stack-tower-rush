using System;
using System.Collections.Generic;
using System.IO;
using StackTowerRush.Audio;
using StackTowerRush.Camera;
using StackTowerRush.Core;
using StackTowerRush.Data;
using StackTowerRush.Effects;
using StackTowerRush.Gameplay;
using StackTowerRush.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StackTowerRush.Editor
{
    /// <summary>
    /// Deterministic Unity Editor project builder that configures settings, imports/configures assets,
    /// creates materials, prefabs, MainMenu & Gameplay scenes, runs QA tests, and builds Android APK.
    /// </summary>
    public static class StackTowerRushBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string SettingsAssetPath = "Assets/Resources/GameSettings.asset";
        private const string VolumeProfilePath = "Assets/Settings/NeonSkyVolumeProfile.asset";

        [MenuItem("Stack Tower Rush/1. Build Complete Project", false, 1)]
        public static void BuildAll()
        {
            Debug.Log("[StackTowerRushBuilder] Starting complete project build...");
            EnsureFolderStructure();
            ImportTmpEssentialsIfMissing();
            ConfigureProjectSettings();
            ConfigureAssetImporters();
            GameSettings settings = CreateOrUpdateGameSettings();
            var mats = CreateMaterials();
            var prefabs = CreatePrefabs(mats);
            VolumeProfile volumeProfile = CreateOrUpdateVolumeProfile();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            BuildMainMenuScene(settings, mats, prefabs, volumeProfile);
            BuildGameplayScene(settings, mats, prefabs, volumeProfile);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StackTowerRushBuilder] Complete project build succeeded! Scenes MainMenu & Gameplay configured.");
        }

        public static void BuildAllFromBatchMode()
        {
            BuildAll();
        }

        [MenuItem("Stack Tower Rush/2. Run EditMode & PlayMode QA Tests", false, 2)]
        public static void RunAllTests()
        {
            RunTestsInternal(TestMode.EditMode, runPlayModeNext: true);
        }

        [MenuItem("Stack Tower Rush/5. Run PlayMode QA Tests & Capture Screenshots", false, 5)]
        public static void RunPlayModeTestsAndScreenshots()
        {
            RunTestsInternal(TestMode.PlayMode, runPlayModeNext: false);
        }

        [MenuItem("Stack Tower Rush/3. Capture Verification Screenshots", false, 3)]
        public static void CaptureVerificationScreenshots()
        {
            Directory.CreateDirectory("Screenshots");

            if (File.Exists(MainMenuScenePath))
            {
                Scene menu = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
                RenderCameraToPng(UnityEngine.Camera.main, "Screenshots/MainMenu_ScenePreview.png", 1080, 1920);
                EditorSceneManager.CloseScene(menu, false);
            }

            if (File.Exists(GameplayScenePath))
            {
                EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
                RenderCameraToPng(UnityEngine.Camera.main, "Screenshots/Gameplay_ScenePreview.png", 1080, 1920);
            }

            Debug.Log("[StackTowerRushBuilder] Captured preview screenshots into Screenshots/");
        }

        [MenuItem("Stack Tower Rush/4. Build Android Development APK", false, 4)]
        public static void BuildAndroidDevelopmentApk()
        {
            if (!File.Exists(MainMenuScenePath) || !File.Exists(GameplayScenePath))
            {
                BuildAll();
            }

            Directory.CreateDirectory("Builds/Android");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainMenuScenePath, GameplayScenePath },
                locationPathName = "Builds/Android/StackTowerRush-dev.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[StackTowerRushBuilder] Android APK succeeded: {summary.outputPath} ({summary.totalSize} bytes)");
            }
            else
            {
                Debug.LogError($"[StackTowerRushBuilder] Android APK failed: {summary.result}, errors={summary.totalErrors}");
            }
        }

        public static void BuildAndroidFromBatchMode()
        {
            BuildAll();
            BuildAndroidDevelopmentApk();
        }

        private static void EnsureFolderStructure()
        {
            string[] folders =
            {
                "Assets/Art/Materials",
                "Assets/Art/Models",
                "Assets/Art/Textures",
                "Assets/Art/Backgrounds",
                "Assets/Art/Icons",
                "Assets/Art/VFX",
                "Assets/Audio/Music",
                "Assets/Audio/SFX",
                "Assets/Prefabs/Blocks",
                "Assets/Prefabs/Environment",
                "Assets/Prefabs/UI",
                "Assets/Prefabs/Effects",
                "Assets/Scenes",
                "Assets/Settings",
                "Assets/Fonts",
                "Assets/Resources"
            };

            foreach (string f in folders)
            {
                if (!Directory.Exists(f)) Directory.CreateDirectory(f);
            }
            AssetDatabase.Refresh();
        }

        private static void ImportTmpEssentialsIfMissing()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro") ||
                !File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            TMPro.TMP_Settings.LoadDefaultSettings();
        }

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.productName = "Stack Tower Rush";
            PlayerSettings.companyName = "StackTowerRush";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.stacktowerrush.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.stacktowerrush.game");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Ensure "Fragment" physics layer exists on slot 8
            UnityEngine.Object[] tagManagers = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagers != null && tagManagers.Length > 0)
            {
                var so = new SerializedObject(tagManagers[0]);
                SerializedProperty layers = so.FindProperty("layers");
                bool exists = false;
                for (int i = 0; i < layers.arraySize; i++)
                {
                    if (layers.GetArrayElementAtIndex(i).stringValue == "Fragment")
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    for (int i = 8; i < layers.arraySize; i++)
                    {
                        SerializedProperty el = layers.GetArrayElementAtIndex(i);
                        if (string.IsNullOrEmpty(el.stringValue))
                        {
                            el.stringValue = "Fragment";
                            break;
                        }
                    }
                    so.ApplyModifiedProperties();
                }
            }
        }

        private static void ConfigureAssetImporters()
        {
            // UI 9-slice buttons & panels
            string[] slicedSprites =
            {
                "Assets/Art/Icons/UI_Button_White.png",
                "Assets/Art/Icons/UI_Button_Gold.png",
                "Assets/Art/Icons/UI_Button_Green.png",
                "Assets/Art/Icons/UI_Button_Blue.png",
                "Assets/Art/Icons/UI_Button_Purple.png",
                "Assets/Art/Icons/UI_Button_Pink.png",
                "Assets/Art/Icons/UI_Panel_Dark.png"
            };

            foreach (string path in slicedSprites)
            {
                ConfigureSpriteImporter(path, new Vector4(36, 36, 36, 36));
            }

            ConfigureSpriteImporter("Assets/Art/Icons/UI_Badge_Pill.png", new Vector4(32, 16, 32, 16));
            ConfigureSpriteImporter("Assets/Art/Icons/UI_Progress_Bar.png", new Vector4(16, 8, 16, 8));

            // Regular UI icons & logo
            string[] iconFiles = Directory.GetFiles("Assets/Art/Icons", "*.png", SearchOption.TopDirectoryOnly);
            foreach (string file in iconFiles)
            {
                string norm = file.Replace('\\', '/');
                if (norm.Contains("/UI_")) continue;
                ConfigureSpriteImporter(norm, Vector4.zero);
            }

            // Audio import settings: SFX mono DecompressOnLoad, Music Streaming Vorbis
            if (Directory.Exists("Assets/Audio/SFX"))
            {
                foreach (string wav in Directory.GetFiles("Assets/Audio/SFX", "*.wav"))
                {
                    ConfigureAudioImporter(wav.Replace('\\', '/'), isMusic: false);
                }
            }

            if (Directory.Exists("Assets/Audio/Music"))
            {
                foreach (string wav in Directory.GetFiles("Assets/Audio/Music", "*.wav"))
                {
                    ConfigureAudioImporter(wav.Replace('\\', '/'), isMusic: true);
                }
            }

            AssetDatabase.Refresh();
        }

        private static void ConfigureSpriteImporter(string assetPath, Vector4 border)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }
            if (importer.spriteBorder != border)
            {
                importer.spriteBorder = border;
                changed = true;
            }

            if (changed) importer.SaveAndReimport();
        }

        private static void ConfigureAudioImporter(string assetPath, bool isMusic)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;

            importer.forceToMono = !isMusic;
            importer.loadInBackground = isMusic;
            AudioImporterSampleSettings sampleSettings = importer.defaultSampleSettings;
            sampleSettings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            sampleSettings.compressionFormat = isMusic ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            sampleSettings.quality = 0.72f;
            importer.defaultSampleSettings = sampleSettings;
            importer.SetOverrideSampleSettings("Android", sampleSettings);
            importer.SaveAndReimport();
        }

        private static GameSettings CreateOrUpdateGameSettings()
        {
            GameSettings gs = AssetDatabase.LoadAssetAtPath<GameSettings>(SettingsAssetPath);
            if (gs == null)
            {
                gs = ScriptableObject.CreateInstance<GameSettings>();
                gs.skins = GameSettings.CreateBuiltInSkins();
                AssetDatabase.CreateAsset(gs, SettingsAssetPath);
            }
            else if (gs.skins == null || gs.skins.Length == 0)
            {
                gs.skins = GameSettings.CreateBuiltInSkins();
            }

            gs.blockBevelSize = 0.064f;
            gs.moveBoundsPadding = 0.58f;
            gs.cameraOffset = new Vector3(9.4f, 4.7f, -9.4f);
            gs.cameraLookAheadY = 0.90f;
            EditorUtility.SetDirty(gs);

            return gs;
        }

        private sealed class MaterialBundle
        {
            public Material Skybox;
            public Material[] BlockMaterials;
            public Material TowerBase;
            public Material TowerBaseNeonRing;
            public Material[] BuildingMaterials;
            public Material Cloud;
            public Material FloatingPlatform;
            public Material CollectibleGem;
            public Material CollectibleCrown;
            public Material CollectibleCoin;
            public Material CollectibleStar;
            public Material VfxGlow;
            public Material VfxSpark;
            public Material VfxRing;
            public Material VfxTrail;
        }

        private static MaterialBundle CreateMaterials()
        {
            var b = new MaterialBundle();

            // 1. Skybox
            Shader skyShader = Shader.Find("StackTowerRush/SkyGradient");
            b.Skybox = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_Sky_NeonCity.mat", skyShader, mat =>
            {
                mat.SetColor("_TopColor", GamePalette.Hex("#0735B8"));
                mat.SetColor("_MidColor", GamePalette.Hex("#1A84FF"));
                mat.SetColor("_HorizonColor", GamePalette.Hex("#C588FF"));
                mat.SetColor("_BottomColor", GamePalette.Hex("#302078"));
                mat.SetFloat("_HorizonHeight", -0.27f);
                mat.SetFloat("_HorizonSharpness", 1.75f);
                mat.SetVector("_SunDirection", new Vector4(-0.42f, 0.34f, 0.84f, 0f));
                mat.SetColor("_SunColor", new Color(0.72f, 0.94f, 1.0f, 1f));
                mat.SetFloat("_SunIntensity", 0.42f);
            });

            // 2. 8 Glossy Beveled Block Materials
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Texture2D detailTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_Block_Detail.png");
            Texture2D glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_Block_EdgeGlow.png");

            string[] blockNames =
            {
                "Mat_Block_01_NeonPink",
                "Mat_Block_02_CyanBlue",
                "Mat_Block_03_GoldenYellow",
                "Mat_Block_04_Purple",
                "Mat_Block_05_Orange",
                "Mat_Block_06_LimeGreen",
                "Mat_Block_07_DeepBlue",
                "Mat_Block_08_WhitePearl"
            };

            b.BlockMaterials = new Material[8];
            for (int i = 0; i < 8; i++)
            {
                Color c = GamePalette.DefaultNeonBlocks[i];
                b.BlockMaterials[i] = CreateOrUpdateMaterial($"Assets/Art/Materials/{blockNames[i]}.mat", urpLit, mat =>
                {
                    mat.SetColor("_BaseColor", c);
                    if (detailTex != null) mat.SetTexture("_BaseMap", detailTex);
                    mat.SetFloat("_Metallic", 0.14f);
                    mat.SetFloat("_Smoothness", 0.92f);
                    if (glowTex != null) mat.SetTexture("_EmissionMap", glowTex);
                    mat.SetColor("_EmissionColor", c * 0.78f);
                    mat.EnableKeyword("_EMISSION");
                });
            }

            // 3. Tower Base & Neon Ring
            Texture2D techTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_Platform_Tech.png");
            b.TowerBase = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_TowerBase.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", new Color(0.20f, 0.25f, 0.44f, 1f));
                if (techTex != null) mat.SetTexture("_BaseMap", techTex);
                mat.SetFloat("_Metallic", 0.84f);
                mat.SetFloat("_Smoothness", 0.86f);
            });

            b.TowerBaseNeonRing = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_TowerBase_NeonRing.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", GamePalette.CyanBlue);
                mat.SetFloat("_Metallic", 0.10f);
                mat.SetFloat("_Smoothness", 0.92f);
                mat.SetColor("_EmissionColor", GamePalette.CyanBlue * 2.5f);
                mat.EnableKeyword("_EMISSION");
            });

            // 4. Sky City Environment Materials
            b.BuildingMaterials = new[]
            {
                CreateOrUpdateMaterial("Assets/Art/Materials/Mat_SkyBuilding_A.mat", urpLit, mat =>
                {
                    mat.SetColor("_BaseColor", GamePalette.Hex("#283494"));
                    if (glowTex != null) mat.SetTexture("_EmissionMap", glowTex);
                    mat.SetColor("_EmissionColor", GamePalette.CyanBlue * 0.85f);
                    mat.SetFloat("_Metallic", 0.35f);
                    mat.SetFloat("_Smoothness", 0.78f);
                    mat.EnableKeyword("_EMISSION");
                }),
                CreateOrUpdateMaterial("Assets/Art/Materials/Mat_SkyBuilding_B.mat", urpLit, mat =>
                {
                    mat.SetColor("_BaseColor", GamePalette.Hex("#4B2896"));
                    if (glowTex != null) mat.SetTexture("_EmissionMap", glowTex);
                    mat.SetColor("_EmissionColor", GamePalette.NeonPink * 0.76f);
                    mat.SetFloat("_Metallic", 0.32f);
                    mat.SetFloat("_Smoothness", 0.75f);
                    mat.EnableKeyword("_EMISSION");
                }),
                CreateOrUpdateMaterial("Assets/Art/Materials/Mat_SkyBuilding_C.mat", urpLit, mat =>
                {
                    mat.SetColor("_BaseColor", GamePalette.Hex("#1E4AB0"));
                    if (glowTex != null) mat.SetTexture("_EmissionMap", glowTex);
                    mat.SetColor("_EmissionColor", GamePalette.VioletPurple * 0.78f);
                    mat.SetFloat("_Metallic", 0.35f);
                    mat.SetFloat("_Smoothness", 0.78f);
                    mat.EnableKeyword("_EMISSION");
                })
            };

            b.Cloud = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_Cloud.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", GamePalette.Hex("#F7F3FF"));
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.14f);
                mat.SetColor("_EmissionColor", new Color(0.46f, 0.48f, 0.80f) * 0.45f);
                mat.EnableKeyword("_EMISSION");
            });

            b.FloatingPlatform = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_FloatingPlatform.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", GamePalette.Hex("#3B3484"));
                mat.SetFloat("_Metallic", 0.42f);
                mat.SetFloat("_Smoothness", 0.68f);
                mat.SetColor("_EmissionColor", new Color(0.32f, 0.28f, 0.85f) * 0.35f);
                mat.EnableKeyword("_EMISSION");
            });

            // 5. Collectibles
            b.CollectibleGem = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_Collectible_Gem.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", GamePalette.NeonPink);
                mat.SetFloat("_Metallic", 0.25f);
                mat.SetFloat("_Smoothness", 0.95f);
                mat.SetColor("_EmissionColor", GamePalette.NeonPink * 1.4f);
                mat.EnableKeyword("_EMISSION");
            });

            b.CollectibleCrown = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_Collectible_Crown.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", GamePalette.GoldenYellow);
                mat.SetFloat("_Metallic", 0.85f);
                mat.SetFloat("_Smoothness", 0.92f);
                mat.SetColor("_EmissionColor", GamePalette.GoldenYellow * 0.85f);
                mat.EnableKeyword("_EMISSION");
            });

            b.CollectibleCoin = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_Collectible_Coin.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", GamePalette.GoldenYellow);
                mat.SetFloat("_Metallic", 0.90f);
                mat.SetFloat("_Smoothness", 0.90f);
                mat.SetColor("_EmissionColor", GamePalette.NeonOrange * 0.65f);
                mat.EnableKeyword("_EMISSION");
            });

            b.CollectibleStar = CreateOrUpdateMaterial("Assets/Art/Materials/Mat_Collectible_Star.mat", urpLit, mat =>
            {
                mat.SetColor("_BaseColor", GamePalette.CyanBlue);
                mat.SetFloat("_Metallic", 0.40f);
                mat.SetFloat("_Smoothness", 0.94f);
                mat.SetColor("_EmissionColor", GamePalette.CyanBlue * 1.3f);
                mat.EnableKeyword("_EMISSION");
            });

            // 6. VFX Particle Materials (URP Particles/Unlit with Surface=Transparent)
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            b.VfxGlow = CreateParticleMaterial("Assets/Art/Materials/Mat_VFX_Glow.mat", particleShader, "Assets/Art/VFX/VFX_GlowCircle.png");
            b.VfxSpark = CreateParticleMaterial("Assets/Art/Materials/Mat_VFX_Spark.mat", particleShader, "Assets/Art/VFX/VFX_SparkStar.png");
            b.VfxRing = CreateParticleMaterial("Assets/Art/Materials/Mat_VFX_Ring.mat", particleShader, "Assets/Art/VFX/VFX_Ring.png");
            b.VfxTrail = CreateParticleMaterial("Assets/Art/Materials/Mat_VFX_Trail.mat", particleShader, "Assets/Art/VFX/VFX_GlowCircle.png");

            return b;
        }

        private static Material CreateOrUpdateMaterial(string path, Shader shader, Action<Material> configure)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            configure?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateParticleMaterial(string path, Shader shader, string texturePath)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            return CreateOrUpdateMaterial(path, shader, mat =>
            {
                if (tex != null) mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 2f);   // Additive
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            });
        }

        private static T EnsureVolumeEffect<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var comp) || comp == null)
            {
                comp = profile.Add<T>(true);
            }

            comp.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            if (!AssetDatabase.Contains(comp))
            {
                AssetDatabase.AddObjectToAsset(comp, profile);
            }

            EditorUtility.SetDirty(comp);
            return comp;
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            profile.components.RemoveAll(c => c == null);

            var tone = EnsureVolumeEffect<Tonemapping>(profile);
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.Neutral;

            var bloom = EnsureVolumeEffect<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.90f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.45f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.66f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;

            var ca = EnsureVolumeEffect<ColorAdjustments>(profile);
            ca.active = true;
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.06f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 12f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 8f;

            var vig = EnsureVolumeEffect<Vignette>(profile);
            vig.active = true;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.16f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.42f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private sealed class PrefabBundle
        {
            public MovingBlock MovingBlock;
            public TowerBlock TowerBlock;
            public FragmentController CutFragment;
            public GameObject TowerBase;
            public GameObject[] SkyBuildings;
            public GameObject[] Clouds;
            public GameObject FloatingPlatform;
            public CollectibleController CollectibleGem;
            public ParticleSystem VfxDrop;
            public ParticleSystem VfxLanding;
            public ParticleSystem VfxPerfect;
            public ParticleSystem VfxSlice;
            public ParticleSystem VfxCombo;
            public ParticleSystem VfxMilestone;
            public ParticleSystem VfxGameOver;
            public SkinItemView SkinItemCard;
        }

        private static PrefabBundle CreatePrefabs(MaterialBundle mats)
        {
            var p = new PrefabBundle();

            Mesh blockMesh = LoadMeshFromModel("Assets/Art/Models/Block_Beveled.obj");
            Mesh towerBaseMesh = LoadMeshFromModel("Assets/Art/Models/TowerBase.obj");
            Mesh towerRingMesh = LoadMeshFromModel("Assets/Art/Models/TowerBase_NeonRing.obj");
            Mesh gemMesh = LoadMeshFromModel("Assets/Art/Models/Collectible_Gem.obj");
            Mesh fpMesh = LoadMeshFromModel("Assets/Art/Models/FloatingPlatform.obj");

            // 1. Block Prefabs
            p.MovingBlock = SavePrefab("Assets/Prefabs/Blocks/MovingBlock.prefab", go =>
            {
                go.AddComponent<MeshFilter>().sharedMesh = blockMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mats.BlockMaterials[0];
                go.AddComponent<BoxCollider>();
                return go.AddComponent<MovingBlock>();
            });

            p.TowerBlock = SavePrefab("Assets/Prefabs/Blocks/TowerBlock.prefab", go =>
            {
                go.AddComponent<MeshFilter>().sharedMesh = blockMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mats.BlockMaterials[1];
                go.AddComponent<BoxCollider>();
                return go.AddComponent<TowerBlock>();
            });

            p.CutFragment = SavePrefab("Assets/Prefabs/Blocks/CutFragment.prefab", go =>
            {
                int fragLayer = LayerMask.NameToLayer("Fragment");
                if (fragLayer >= 0) go.layer = fragLayer;
                go.AddComponent<MeshFilter>().sharedMesh = blockMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mats.BlockMaterials[0];
                go.AddComponent<BoxCollider>();
                var rb = go.AddComponent<Rigidbody>();
                rb.mass = 1.0f;
                rb.angularDamping = 0.05f;

                var trailGo = new GameObject("FragmentTrail");
                trailGo.transform.SetParent(go.transform, false);
                var tr = trailGo.AddComponent<TrailRenderer>();
                tr.time = 0.28f;
                tr.startWidth = 0.22f;
                tr.endWidth = 0.01f;
                tr.sharedMaterial = mats.VfxTrail;
                tr.emitting = false;

                return go.AddComponent<FragmentController>();
            });

            // 2. Tower Base Prefab
            p.TowerBase = SaveGameObjectPrefab("Assets/Prefabs/Environment/TowerBase.prefab", go =>
            {
                go.AddComponent<MeshFilter>().sharedMesh = towerBaseMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mats.TowerBase;
                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, -0.32f, 0f);
                col.size = new Vector3(4.5f, 0.64f, 4.5f);

                var ringGo = new GameObject("NeonRing");
                ringGo.transform.SetParent(go.transform, false);
                ringGo.AddComponent<MeshFilter>().sharedMesh = towerRingMesh;
                ringGo.AddComponent<MeshRenderer>().sharedMaterial = mats.TowerBaseNeonRing;
            });

            // 3. Environment Prefabs
            string[] buildingObjs =
            {
                "Assets/Art/Models/SkyBuilding_Spire.obj",
                "Assets/Art/Models/SkyBuilding_Twin.obj",
                "Assets/Art/Models/SkyBuilding_Tech.obj"
            };
            p.SkyBuildings = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                Mesh bm = LoadMeshFromModel(buildingObjs[i]);
                Material mat = mats.BuildingMaterials[i % mats.BuildingMaterials.Length];
                p.SkyBuildings[i] = SaveGameObjectPrefab($"Assets/Prefabs/Environment/SkyBuilding_{i}.prefab", go =>
                {
                    go.AddComponent<MeshFilter>().sharedMesh = bm;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                });
            }

            string[] cloudObjs = { "Assets/Art/Models/Cloud_Fluffy.obj", "Assets/Art/Models/Cloud_Wide.obj" };
            p.Clouds = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                Mesh cm = LoadMeshFromModel(cloudObjs[i]);
                p.Clouds[i] = SaveGameObjectPrefab($"Assets/Prefabs/Environment/Cloud_{i}.prefab", go =>
                {
                    go.AddComponent<MeshFilter>().sharedMesh = cm;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mats.Cloud;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    go.AddComponent<FloatingEnvironmentAnimator>();
                });
            }

            p.FloatingPlatform = SaveGameObjectPrefab("Assets/Prefabs/Environment/FloatingPlatform.prefab", go =>
            {
                go.AddComponent<MeshFilter>().sharedMesh = fpMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats.FloatingPlatform;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                go.AddComponent<FloatingEnvironmentAnimator>();
            });

            p.CollectibleGem = SavePrefab("Assets/Prefabs/Environment/Collectible_Gem.prefab", go =>
            {
                go.AddComponent<MeshFilter>().sharedMesh = gemMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mats.CollectibleGem;
                return go.AddComponent<CollectibleController>();
            });

            // 4. VFX Prefabs
            p.VfxDrop = CreateVfxPrefab("Assets/Prefabs/Effects/VFX_BlockDrop.prefab", mats.VfxGlow, 0.35f, 1.4f, 0.16f, ParticleSystemShapeType.Sphere, 0.1f);
            p.VfxLanding = CreateVfxPrefab("Assets/Prefabs/Effects/VFX_BlockLanding.prefab", mats.VfxGlow, 0.45f, 2.1f, 0.18f, ParticleSystemShapeType.Circle, 0.1f);
            p.VfxPerfect = CreateVfxPrefab("Assets/Prefabs/Effects/VFX_PerfectPlacement.prefab", mats.VfxRing, 0.65f, 4.0f, 0.32f, ParticleSystemShapeType.Circle, 0.0f);
            p.VfxSlice = CreateVfxPrefab("Assets/Prefabs/Effects/VFX_BlockSlice.prefab", mats.VfxSpark, 0.50f, 3.6f, 0.18f, ParticleSystemShapeType.Sphere, 0.85f);
            p.VfxCombo = CreateVfxPrefab("Assets/Prefabs/Effects/VFX_Combo.prefab", mats.VfxSpark, 0.70f, 4.5f, 0.25f, ParticleSystemShapeType.Cone, 0.15f);
            p.VfxMilestone = CreateVfxPrefab("Assets/Prefabs/Effects/VFX_TowerMilestone.prefab", mats.VfxSpark, 1.0f, 5.8f, 0.26f, ParticleSystemShapeType.Cone, 0.35f);
            p.VfxGameOver = CreateVfxPrefab("Assets/Prefabs/Effects/VFX_GameOver.prefab", mats.VfxGlow, 0.85f, 5.0f, 0.26f, ParticleSystemShapeType.Sphere, 0.75f);

            // 5. UI Skin Card Prefab
            p.SkinItemCard = CreateSkinItemCardPrefab();

            return p;
        }

        private static T LoadPrefabComponent<T>(string path) where T : Component
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            T comp = go != null ? go.GetComponent<T>() : null;
            if (comp == null)
            {
                Debug.LogError($"[StackTowerRushBuilder] LoadPrefabComponent<{typeof(T).Name}> failed for {path}");
            }
            return comp;
        }

        private static T SavePrefab<T>(string path, Func<GameObject, T> build) where T : Component
        {
            var temp = new GameObject(Path.GetFileNameWithoutExtension(path));
            build(temp);
            PrefabUtility.SaveAsPrefabAsset(temp, path, out bool success);
            UnityEngine.Object.DestroyImmediate(temp);
            if (!success)
            {
                Debug.LogError($"[StackTowerRushBuilder] Failed to save prefab: {path}");
                return null;
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            T result = asset != null ? asset.GetComponent<T>() : null;
            if (result == null)
            {
                Debug.LogError($"[StackTowerRushBuilder] Component {typeof(T).Name} missing after saving prefab: {path}");
            }
            return result;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            if (go == null || layer < 0) return;
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static GameObject SaveGameObjectPrefab(string path, Action<GameObject> build)
        {
            var temp = new GameObject(Path.GetFileNameWithoutExtension(path));
            build(temp);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
            UnityEngine.Object.DestroyImmediate(temp);
            return saved;
        }

        private static ParticleSystem CreateVfxPrefab(
            string path,
            Material mat,
            float lifetime,
            float speed,
            float size,
            ParticleSystemShapeType shapeType,
            float gravity)
        {
            return SavePrefab(path, go =>
            {
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = lifetime;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
                main.gravityModifier = gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 64;

                var emission = ps.emission;
                emission.enabled = false;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = shapeType;
                shape.radius = 0.4f;

                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));

                var r = go.GetComponent<ParticleSystemRenderer>();
                if (r != null && mat != null) r.sharedMaterial = mat;
                return ps;
            });
        }

        private static SkinItemView CreateSkinItemCardPrefab()
        {
            Sprite panelSprite = LoadSprite("Assets/Art/Icons/UI_Panel_Dark.png");
            Sprite lockSprite = LoadSprite("Assets/Art/Icons/Icon_Lock.png");
            Sprite checkSprite = LoadSprite("Assets/Art/Icons/Icon_Check.png");
            Sprite swatchSprite = LoadSprite("Assets/Art/Icons/UI_Progress_Bar.png");

            return SavePrefab("Assets/Prefabs/UI/SkinItemCard.prefab", root =>
            {
                var rt = root.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(790f, 124f);

                var le = root.AddComponent<LayoutElement>();
                le.preferredHeight = 124f;
                le.minHeight = 124f;

                var bg = root.AddComponent<Image>();
                bg.sprite = panelSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(0.14f, 0.12f, 0.36f, 0.96f);

                var btn = root.AddComponent<Button>();
                btn.targetGraphic = bg;

                // Skin name on left
                var nameTmp = CreateTmpText("SkinName", root.transform, "NEON", 32, TextAlignmentOptions.Left, Color.white);
                nameTmp.fontStyle = FontStyles.Bold;
                var nameRt = nameTmp.rectTransform;
                nameRt.anchorMin = new Vector2(0f, 0.5f);
                nameRt.anchorMax = new Vector2(0f, 0.5f);
                nameRt.pivot = new Vector2(0f, 0.5f);
                nameRt.anchoredPosition = new Vector2(34f, 20f);
                nameRt.sizeDelta = new Vector2(320f, 44f);

                // Swatches row below name
                var swatches = new Image[4];
                for (int i = 0; i < 4; i++)
                {
                    var swGo = new GameObject($"Swatch_{i}");
                    swGo.transform.SetParent(root.transform, false);
                    var swRt = swGo.AddComponent<RectTransform>();
                    swRt.anchorMin = new Vector2(0f, 0.5f);
                    swRt.anchorMax = new Vector2(0f, 0.5f);
                    swRt.pivot = new Vector2(0f, 0.5f);
                    swRt.anchoredPosition = new Vector2(34f + i * 52f, -24f);
                    swRt.sizeDelta = new Vector2(44f, 24f);
                    var swImg = swGo.AddComponent<Image>();
                    swImg.sprite = swatchSprite;
                    swImg.type = Image.Type.Sliced;
                    swImg.raycastTarget = false;
                    swatches[i] = swImg;
                }

                // Status badge right
                var statusTmp = CreateTmpText("StatusLabel", root.transform, "EQUIPPED", 28, TextAlignmentOptions.Right, GamePalette.LimeGreen);
                statusTmp.fontStyle = FontStyles.Bold;
                statusTmp.enableAutoSizing = true;
                statusTmp.fontSizeMin = 18f;
                statusTmp.fontSizeMax = 28f;
                var stRt = statusTmp.rectTransform;
                stRt.anchorMin = new Vector2(1f, 0.5f);
                stRt.anchorMax = new Vector2(1f, 0.5f);
                stRt.pivot = new Vector2(1f, 0.5f);
                stRt.anchoredPosition = new Vector2(-94f, 0f);
                stRt.sizeDelta = new Vector2(220f, 48f);

                // Lock & Check icons
                Image lockImg = CreateIconImage("LockIcon", root.transform, lockSprite, new Vector2(44f, 44f), new Vector2(-36f, 0f), new Vector2(1f, 0.5f), GamePalette.GoldenYellow);
                Image checkImg = CreateIconImage("CheckIcon", root.transform, checkSprite, new Vector2(44f, 44f), new Vector2(-36f, 0f), new Vector2(1f, 0.5f), GamePalette.LimeGreen);

                var view = root.AddComponent<SkinItemView>();
                var so = new SerializedObject(view);
                so.FindProperty("nameLabel").objectReferenceValue = nameTmp;
                so.FindProperty("statusLabel").objectReferenceValue = statusTmp;
                so.FindProperty("backgroundImage").objectReferenceValue = bg;
                so.FindProperty("lockIcon").objectReferenceValue = lockImg;
                so.FindProperty("checkIcon").objectReferenceValue = checkImg;
                so.FindProperty("actionButton").objectReferenceValue = btn;
                var swProp = so.FindProperty("swatchImages");
                swProp.arraySize = swatches.Length;
                for (int i = 0; i < swatches.Length; i++)
                {
                    swProp.GetArrayElementAtIndex(i).objectReferenceValue = swatches[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
                return view;
            });
        }

        // ============================================================
        // SHARED LIGHTING & SKY CITY ENVIRONMENT
        // ============================================================
        private static void SetupSkyAndLighting(MaterialBundle mats, VolumeProfile profile)
        {
            RenderSettings.skybox = mats.Skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.68f, 1.0f);
            RenderSettings.ambientEquatorColor = new Color(0.64f, 0.46f, 0.96f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.18f, 0.48f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = GamePalette.Hex("#5E58DC");
            RenderSettings.fogDensity = 0.0068f;

            // Key Sunlight (warm-crisp front-right key for beveled top + front-right specular & soft shadows)
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = GamePalette.Hex("#F5F9FF");
            light.intensity = 1.38f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.62f;
            light.shadowBias = 0.02f;
            light.shadowNormalBias = 0.02f;
            lightGo.transform.rotation = Quaternion.Euler(44f, -38f, 0f);
            lightGo.AddComponent<UniversalAdditionalLightData>();

            // Cool Sky Bounce Rim Fill Light (keeps shaded side luminous & catches secondary bevel rims)
            var rimGo = new GameObject("SkyRimLight");
            var rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = GamePalette.Hex("#85C0FF");
            rimLight.intensity = 0.50f;
            rimLight.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(20f, 138f, 0f);
            rimGo.AddComponent<UniversalAdditionalLightData>();

            // Zero-runtime-cost Skybox Reflection Probe (populates sleek sky gradients onto glossy blocks)
            var probeGo = new GameObject("SkyReflectionProbe");
            probeGo.transform.position = new Vector3(0f, 10f, 0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.size = new Vector3(80f, 120f, 80f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0;
            probe.resolution = 128;
            probe.intensity = 1.05f;

            // Global Post-Processing Volume
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        private static Vector3 SkyBackdropPos(float forwardDist, float lateralOffset, float y)
        {
            // Camera sits at (+X, +Y, -Z) looking forward along normalize(-1, 0, +1); screen-right is normalize(+1, 0, +1).
            const float invSqrt2 = 0.70710678f;
            return new Vector3(
                -invSqrt2 * forwardDist + invSqrt2 * lateralOffset,
                y,
                invSqrt2 * forwardDist + invSqrt2 * lateralOffset);
        }

        private static void BuildSkyCityEnvironment(PrefabBundle prefabs)
        {
            var envRoot = new GameObject("SkyCityEnvironment");

            // 1. Stylized Distant Skyline Arc framing behind & flanking camera view
            for (int i = 0; i < 14; i++)
            {
                float t = i / 13f;
                float lateral = Mathf.Lerp(-23f, 23f, t);
                float forward = 29f + (i % 3) * 4.5f + Mathf.Abs(t - 0.5f) * 4f;
                // Keep central corridor behind top Score slightly lower while left & right spires frame the hero tower
                bool isCenterBay = Mathf.Abs(lateral) < 6.0f;
                float y = isCenterBay ? -14.2f + (i % 2) * 1.2f : -12.0f + (i % 3) * 1.3f;
                float hScale = isCenterBay ? 1.05f : (1.35f + (i % 4) * 0.42f);

                GameObject bPrefab = prefabs.SkyBuildings[i % prefabs.SkyBuildings.Length];
                var b = (GameObject)PrefabUtility.InstantiatePrefab(bPrefab, envRoot.transform);
                b.name = $"SkyBuilding_{i:00}";
                b.transform.position = SkyBackdropPos(forward, lateral, y);
                b.transform.rotation = Quaternion.Euler(0f, -45f + i * 18f, 0f);
                b.transform.localScale = new Vector3(1.5f, hScale, 1.5f);
            }

            // 2. Seven Floating Islands cleanly framed inside portrait margins across low through Extreme altitudes
            (float forward, float lateral, float y, float scale)[] islandSpecs =
            {
                (23f, -6.9f, -1.6f, 0.84f),
                (24f, 7.2f, 1.8f, 0.92f),
                (26f, -7.8f, 7.4f, 0.85f),
                (25f, 7.6f, 12.6f, 0.90f),
                (27f, -7.4f, 18.0f, 0.88f),
                (26f, 7.5f, 24.5f, 0.92f),
                (28f, -7.2f, 31.0f, 0.86f)
            };
            for (int i = 0; i < islandSpecs.Length; i++)
            {
                var spec = islandSpecs[i];
                var island = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.FloatingPlatform, envRoot.transform);
                island.name = $"FloatingPlatform_{i:00}";
                island.transform.position = SkyBackdropPos(spec.forward, spec.lateral, spec.y);
                island.transform.rotation = Quaternion.Euler(0f, -45f + i * 24f, 0f);
                island.transform.localScale = Vector3.one * spec.scale;

                var miniTower = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.SkyBuildings[i % prefabs.SkyBuildings.Length], island.transform);
                miniTower.transform.localPosition = new Vector3(0f, 0.1f, 0f);
                miniTower.transform.localScale = Vector3.one * 0.44f;
            }

            // 3. Nine Layered Stylized Clouds (soft lower cloud bed leaving sky behind blocks clean + side accents)
            (float forward, float lateral, float y, float scale)[] cloudSpecs =
            {
                (19f, -5.8f, -4.6f, 1.35f),
                (21f, 6.4f, -4.2f, 1.45f),
                (25f, 0.2f, -8.2f, 2.25f),
                (23f, -8.6f, 4.2f, 1.30f),
                (24f, 8.8f, 6.8f, 1.40f),
                (26f, -7.6f, 13.0f, 1.55f),
                (25f, 8.0f, 15.8f, 1.45f),
                (27f, -8.4f, 21.8f, 1.65f),
                (26f, 8.6f, 24.5f, 1.55f)
            };
            for (int i = 0; i < cloudSpecs.Length; i++)
            {
                var cs = cloudSpecs[i];
                var cloud = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Clouds[i % prefabs.Clouds.Length], envRoot.transform);
                cloud.name = $"SkyCloud_{i:00}";
                cloud.transform.position = SkyBackdropPos(cs.forward, cs.lateral, cs.y);
                cloud.transform.rotation = Quaternion.Euler(0f, -45f + i * 21f, 0f);
                cloud.transform.localScale = Vector3.one * cs.scale;
            }
        }

        // ============================================================
        // MAIN MENU SCENE
        // ============================================================
        private static void BuildMainMenuScene(
            GameSettings settings,
            MaterialBundle mats,
            PrefabBundle prefabs,
            VolumeProfile profile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupSkyAndLighting(mats, profile);
            BuildSkyCityEnvironment(prefabs);

            // Camera framing decorative tower + floating sky city
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 48f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.transform.position = new Vector3(8.2f, 4.1f, -8.2f);
            camGo.transform.LookAt(new Vector3(0f, 1.25f, 0f));
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;

            // Decorative Circular Base + 4 animated stacked preview blocks
            var baseGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.TowerBase);
            baseGo.transform.position = Vector3.zero;

            var decorRoot = new GameObject("DecorativeTowerPreview");
            var anim = decorRoot.AddComponent<FloatingEnvironmentAnimator>();
            SetField(anim, "bobAmplitude", 0.08f);
            SetField(anim, "bobFrequency", 1.2f);
            SetField(anim, "spinSpeedDegrees", 12f);

            var previewRenderers = new MeshRenderer[4];
            Mesh blockMesh = LoadMeshFromModel("Assets/Art/Models/Block_Beveled.obj");
            for (int i = 0; i < 4; i++)
            {
                var b = new GameObject($"PreviewBlock_{i}");
                b.transform.SetParent(decorRoot.transform, false);
                b.transform.localPosition = new Vector3((i - 1.5f) * 0.06f, 0.15f + i * 0.30f, 0f);
                b.transform.localScale = new Vector3(3.0f - i * 0.25f, 0.3f, 2.0f - i * 0.15f);
                b.AddComponent<MeshFilter>().sharedMesh = blockMesh;
                var mr = b.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats.BlockMaterials[i % mats.BlockMaterials.Length];
                previewRenderers[i] = mr;
            }

            // AudioManager
            var audioGo = new GameObject("AudioManager");
            var audioMgr = audioGo.AddComponent<AudioManager>();
            WireAudioClips(audioMgr);

            // EventSystem + Canvas (1080x1920 Portrait)
            EnsureEventSystem();
            Canvas canvas = CreatePortraitCanvas("MainMenuCanvas");
            RectTransform safeRoot = CreateSafeAreaRoot(canvas.transform);

            // Top Counters Bar
            Sprite pillSprite = LoadSprite("Assets/Art/Icons/UI_Badge_Pill.png");
            Sprite crownSprite = LoadSprite("Assets/Art/Icons/Icon_Crown.png");
            Sprite gemSprite = LoadSprite("Assets/Art/Icons/Icon_Gem.png");
            Sprite logoSprite = LoadSprite("Assets/Art/Icons/Logo_Crown.png");

            TextMeshProUGUI bestTmp = CreateCounterPill("BestScorePill", safeRoot, pillSprite, crownSprite, "0", new Vector2(-240f, -72f), new Vector2(0.5f, 1f));
            TextMeshProUGUI gemTmp = CreateCounterPill("GemBalancePill", safeRoot, pillSprite, gemSprite, "0", new Vector2(240f, -72f), new Vector2(0.5f, 1f));

            // Logo
            var logoGo = new GameObject("GameLogo");
            logoGo.transform.SetParent(safeRoot, false);
            var logoRt = logoGo.AddComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0.5f, 0.72f);
            logoRt.anchorMax = new Vector2(0.5f, 0.72f);
            logoRt.pivot = new Vector2(0.5f, 0.5f);
            logoRt.sizeDelta = new Vector2(760f, 440f);
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = logoSprite;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;

            // Main Play Button (Large glossy gold CTA)
            Button playBtn = CreateStyledButton(
                "PlayButton",
                safeRoot,
                LoadSprite("Assets/Art/Icons/UI_Button_Gold.png"),
                LoadSprite("Assets/Art/Icons/Icon_Play.png"),
                "PLAY",
                new Vector2(0f, -330f),
                new Vector2(540f, 146f),
                56,
                Color.white);

            // Secondary Buttons: SKINS & SETTINGS
            Button skinsBtn = CreateStyledButton(
                "SkinsButton",
                safeRoot,
                LoadSprite("Assets/Art/Icons/UI_Button_Blue.png"),
                LoadSprite("Assets/Art/Icons/Icon_Skins.png"),
                "SKINS",
                new Vector2(-175f, -510f),
                new Vector2(310f, 114f),
                36,
                Color.white);

            Button settingsBtn = CreateStyledButton(
                "SettingsButton",
                safeRoot,
                LoadSprite("Assets/Art/Icons/UI_Button_Purple.png"),
                LoadSprite("Assets/Art/Icons/Icon_Settings.png"),
                "SETTINGS",
                new Vector2(175f, -510f),
                new Vector2(310f, 114f),
                30,
                Color.white);

            // Settings Modal & Skins Modal
            var settingsUI = BuildSettingsModal(safeRoot);
            var skinsUI = BuildSkinsModal(safeRoot, prefabs.SkinItemCard);

            // Controller
            var menuCtrlGo = new GameObject("MainMenuController");
            var menuCtrl = menuCtrlGo.AddComponent<MainMenuController>();
            var so = new SerializedObject(menuCtrl);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.FindProperty("audioManager").objectReferenceValue = audioMgr;
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("skinsButton").objectReferenceValue = skinsBtn;
            so.FindProperty("bestScoreText").objectReferenceValue = bestTmp;
            so.FindProperty("gemBalanceText").objectReferenceValue = gemTmp;
            so.FindProperty("logoTransform").objectReferenceValue = logoRt;

            so.FindProperty("settingsModal").objectReferenceValue = settingsUI.Root;
            so.FindProperty("settingsCloseButton").objectReferenceValue = settingsUI.CloseButton;
            so.FindProperty("soundToggleButton").objectReferenceValue = settingsUI.SoundButton;
            so.FindProperty("musicToggleButton").objectReferenceValue = settingsUI.MusicButton;
            so.FindProperty("vibrationToggleButton").objectReferenceValue = settingsUI.VibrationButton;
            so.FindProperty("soundStatusText").objectReferenceValue = settingsUI.SoundStatus;
            so.FindProperty("musicStatusText").objectReferenceValue = settingsUI.MusicStatus;
            so.FindProperty("vibrationStatusText").objectReferenceValue = settingsUI.VibrationStatus;

            so.FindProperty("skinsModal").objectReferenceValue = skinsUI.Root;
            so.FindProperty("skinsCloseButton").objectReferenceValue = skinsUI.CloseButton;
            so.FindProperty("skinsGemBalanceText").objectReferenceValue = skinsUI.GemBalanceText;
            so.FindProperty("skinsListContainer").objectReferenceValue = skinsUI.Container;
            SkinItemView menuSkinCard = LoadPrefabComponent<SkinItemView>("Assets/Prefabs/UI/SkinItemCard.prefab");
            so.FindProperty("skinItemPrefab").objectReferenceValue = menuSkinCard;

            var prProp = so.FindProperty("previewBlockRenderers");
            prProp.arraySize = previewRenderers.Length;
            for (int i = 0; i < previewRenderers.Length; i++)
            {
                prProp.GetArrayElementAtIndex(i).objectReferenceValue = previewRenderers[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            if (menuCtrl != null) EditorUtility.SetDirty(menuCtrl);

            SetLayerRecursively(canvas.gameObject, LayerMask.NameToLayer("UI"));
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        // ============================================================
        // GAMEPLAY SCENE
        // ============================================================
        private static void BuildGameplayScene(
            GameSettings settings,
            MaterialBundle mats,
            PrefabBundle prefabs,
            VolumeProfile profile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupSkyAndLighting(mats, profile);
            BuildSkyCityEnvironment(prefabs);

            // Camera + CameraFollow (positioned at startup offset in Edit Mode too!)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 50f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.transform.position = settings.cameraOffset;
            camGo.transform.LookAt(new Vector3(0f, settings.cameraLookAheadY, 0f), Vector3.up);
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            var camFollow = camGo.AddComponent<CameraFollow>();
            SetField(camFollow, "settings", settings);
            SetField(camFollow, "targetCamera", cam);
            SetField(camFollow, "baseFieldOfView", 50f);

            // Tower Base & Containers
            var towerBase = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.TowerBase);
            towerBase.transform.position = Vector3.zero;
            var towerContainer = new GameObject("TowerContainer").transform;
            var fragmentsContainer = new GameObject("FragmentsContainer").transform;

            // Managers Root
            var managersRoot = new GameObject("Managers").transform;

            var stateCtrl = CreateChildComponent<GameStateController>(managersRoot, "GameStateController");
            SetFieldEnum(stateCtrl, "initialState", (int)GameState.Playing);

            var inputCtrl = CreateChildComponent<InputController>(managersRoot, "InputController");
            var scoreMgr = CreateChildComponent<ScoreManager>(managersRoot, "ScoreManager");
            SetField(scoreMgr, "settings", settings);

            var comboMgr = CreateChildComponent<ComboManager>(managersRoot, "ComboManager");
            SetField(comboMgr, "settings", settings);

            var diffMgr = CreateChildComponent<DifficultyManager>(managersRoot, "DifficultyManager");
            SetField(diffMgr, "settings", settings);

            var audioMgr = CreateChildComponent<AudioManager>(managersRoot, "AudioManager");
            WireAudioClips(audioMgr);

            var vfxMgr = CreateChildComponent<VFXManager>(managersRoot, "VFXManager");
            var vfxSo = new SerializedObject(vfxMgr);
            vfxSo.FindProperty("blockDropPrefab").objectReferenceValue = prefabs.VfxDrop;
            vfxSo.FindProperty("blockLandingPrefab").objectReferenceValue = prefabs.VfxLanding;
            vfxSo.FindProperty("perfectPlacementPrefab").objectReferenceValue = prefabs.VfxPerfect;
            vfxSo.FindProperty("blockSlicePrefab").objectReferenceValue = prefabs.VfxSlice;
            vfxSo.FindProperty("comboPrefab").objectReferenceValue = prefabs.VfxCombo;
            vfxSo.FindProperty("milestonePrefab").objectReferenceValue = prefabs.VfxMilestone;
            vfxSo.FindProperty("gameOverPrefab").objectReferenceValue = prefabs.VfxGameOver;
            vfxSo.FindProperty("particleDefaultMaterial").objectReferenceValue = mats.VfxGlow;
            vfxSo.ApplyModifiedPropertiesWithoutUndo();

            var spawner = CreateChildComponent<BlockSpawner>(managersRoot, "BlockSpawner");
            var spSo = new SerializedObject(spawner);
            spSo.FindProperty("movingBlockPrefab").objectReferenceValue = LoadPrefabComponent<MovingBlock>("Assets/Prefabs/Blocks/MovingBlock.prefab");
            spSo.FindProperty("towerBlockPrefab").objectReferenceValue = LoadPrefabComponent<TowerBlock>("Assets/Prefabs/Blocks/TowerBlock.prefab");
            spSo.FindProperty("fragmentPrefab").objectReferenceValue = LoadPrefabComponent<FragmentController>("Assets/Prefabs/Blocks/CutFragment.prefab");
            spSo.FindProperty("collectiblePrefab").objectReferenceValue = LoadPrefabComponent<CollectibleController>("Assets/Prefabs/Environment/Collectible_Gem.prefab");
            spSo.FindProperty("fallbackBlockMaterial").objectReferenceValue = mats.BlockMaterials[0];
            spSo.FindProperty("towerContainer").objectReferenceValue = towerContainer;
            spSo.FindProperty("fragmentsContainer").objectReferenceValue = fragmentsContainer;
            var matProp = spSo.FindProperty("paletteMaterials");
            matProp.arraySize = mats.BlockMaterials.Length;
            for (int i = 0; i < mats.BlockMaterials.Length; i++)
            {
                matProp.GetArrayElementAtIndex(i).objectReferenceValue = mats.BlockMaterials[i];
            }
            spSo.ApplyModifiedPropertiesWithoutUndo();

            var towerMgr = CreateChildComponent<TowerManager>(managersRoot, "TowerManager");
            var tmSo = new SerializedObject(towerMgr);
            tmSo.FindProperty("settings").objectReferenceValue = settings;
            tmSo.FindProperty("spawner").objectReferenceValue = spawner;
            tmSo.FindProperty("difficultyManager").objectReferenceValue = diffMgr;
            tmSo.FindProperty("towerBaseTransform").objectReferenceValue = towerBase.transform;
            tmSo.ApplyModifiedPropertiesWithoutUndo();

            var dropCtrl = CreateChildComponent<BlockDropController>(managersRoot, "BlockDropController");
            var dcSo = new SerializedObject(dropCtrl);
            dcSo.FindProperty("settings").objectReferenceValue = settings;
            dcSo.FindProperty("stateController").objectReferenceValue = stateCtrl;
            dcSo.FindProperty("inputController").objectReferenceValue = inputCtrl;
            dcSo.FindProperty("towerManager").objectReferenceValue = towerMgr;
            dcSo.FindProperty("audioManager").objectReferenceValue = audioMgr;
            dcSo.FindProperty("vfxManager").objectReferenceValue = vfxMgr;
            dcSo.ApplyModifiedPropertiesWithoutUndo();

            // UI Canvas
            EnsureEventSystem();
            Canvas canvas = CreatePortraitCanvas("GameplayCanvas");
            RectTransform safeRoot = CreateSafeAreaRoot(canvas.transform);

            var uiMgr = CreateChildComponent<UIManager>(managersRoot, "UIManager");
            var gameMgr = CreateChildComponent<GameManager>(managersRoot, "GameManager");

            BuildGameplayUIHierarchy(safeRoot, uiMgr, gameMgr, scoreMgr, comboMgr, diffMgr, audioMgr, LoadPrefabComponent<SkinItemView>("Assets/Prefabs/UI/SkinItemCard.prefab"));

            // Wire GameManager
            var gmSo = new SerializedObject(gameMgr);
            gmSo.FindProperty("settings").objectReferenceValue = settings;
            gmSo.FindProperty("startPlayingOnAwake").boolValue = true;
            gmSo.FindProperty("stateController").objectReferenceValue = stateCtrl;
            gmSo.FindProperty("inputController").objectReferenceValue = inputCtrl;
            gmSo.FindProperty("towerManager").objectReferenceValue = towerMgr;
            gmSo.FindProperty("dropController").objectReferenceValue = dropCtrl;
            gmSo.FindProperty("scoreManager").objectReferenceValue = scoreMgr;
            gmSo.FindProperty("comboManager").objectReferenceValue = comboMgr;
            gmSo.FindProperty("difficultyManager").objectReferenceValue = diffMgr;
            gmSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            gmSo.FindProperty("audioManager").objectReferenceValue = audioMgr;
            gmSo.FindProperty("vfxManager").objectReferenceValue = vfxMgr;
            gmSo.FindProperty("uiManager").objectReferenceValue = uiMgr;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursively(canvas.gameObject, LayerMask.NameToLayer("UI"));
            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        private static void BuildGameplayUIHierarchy(
            RectTransform safeRoot,
            UIManager uiMgr,
            GameManager gameMgr,
            ScoreManager scoreMgr,
            ComboManager comboMgr,
            DifficultyManager diffMgr,
            AudioManager audioMgr,
            SkinItemView skinCardPrefab)
        {
            Sprite pillSprite = LoadSprite("Assets/Art/Icons/UI_Badge_Pill.png");
            Sprite progressSprite = LoadSprite("Assets/Art/Icons/UI_Progress_Bar.png");
            Sprite panelSprite = LoadSprite("Assets/Art/Icons/UI_Panel_Dark.png");
            Sprite crownSprite = LoadSprite("Assets/Art/Icons/Icon_Crown.png");
            Sprite gemSprite = LoadSprite("Assets/Art/Icons/Icon_Gem.png");

            // 1. HUD Panel
            GameObject hudPanel = CreateFullRect("HUDPanel", safeRoot);

            Button pauseBtn = CreateIconOnlyButton(
                "PauseButton",
                hudPanel.transform,
                LoadSprite("Assets/Art/Icons/UI_Button_Blue.png"),
                LoadSprite("Assets/Art/Icons/Icon_Pause.png"),
                new Vector2(88f, -88f),
                new Vector2(104f, 104f),
                new Vector2(0f, 1f));

            TextMeshProUGUI bestTxt = CreateCounterPill("BestPill", hudPanel.transform, pillSprite, crownSprite, "0", new Vector2(-145f, -68f), new Vector2(1f, 1f), new Vector2(230f, 66f));
            TextMeshProUGUI gemTxt = CreateCounterPill("GemPill", hudPanel.transform, pillSprite, gemSprite, "0", new Vector2(-145f, -144f), new Vector2(1f, 1f), new Vector2(230f, 66f));

            // Big center Score
            TextMeshProUGUI scoreTxt = CreateTmpText("ScoreText", hudPanel.transform, "0", 116, TextAlignmentOptions.Center, Color.white);
            scoreTxt.fontStyle = FontStyles.Bold;
            scoreTxt.enableAutoSizing = true;
            scoreTxt.fontSizeMin = 64f;
            scoreTxt.fontSizeMax = 116f;
            var sRt = scoreTxt.rectTransform;
            sRt.anchorMin = new Vector2(0.5f, 1f);
            sRt.anchorMax = new Vector2(0.5f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = new Vector2(0f, -115f);
            sRt.sizeDelta = new Vector2(500f, 128f);
            AddOutline(scoreTxt.gameObject, new Color(0.08f, 0.04f, 0.25f, 0.9f));

            // Difficulty / Floor Progress Bar
            TextMeshProUGUI tierTxt = CreateTmpText("TierProgressText", hudPanel.transform, "FL 0  •  EASY", 26, TextAlignmentOptions.Center, Color.white);
            tierTxt.fontStyle = FontStyles.Bold;
            AddOutline(tierTxt.gameObject, new Color(0.08f, 0.05f, 0.25f, 0.85f));
            var tRt = tierTxt.rectTransform;
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -260f);
            tRt.sizeDelta = new Vector2(460f, 38f);

            var barTrack = CreateImagePanel("ProgressTrack", hudPanel.transform, progressSprite, new Vector2(0f, -298f), new Vector2(360f, 26f), new Vector2(0.5f, 1f), new Color(0.14f, 0.14f, 0.44f, 0.78f));
            barTrack.raycastTarget = false;
            var barFillGo = new GameObject("ProgressFill");
            barFillGo.transform.SetParent(barTrack.transform, false);
            var barFillRt = barFillGo.AddComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.offsetMin = new Vector2(4f, 4f);
            barFillRt.offsetMax = new Vector2(-4f, -4f);
            var barFillImg = barFillGo.AddComponent<Image>();
            barFillImg.sprite = progressSprite;
            barFillImg.type = Image.Type.Filled;
            barFillImg.fillMethod = Image.FillMethod.Horizontal;
            barFillImg.fillOrigin = 0;
            barFillImg.fillAmount = 0f;
            barFillImg.color = GamePalette.CyanBlue;
            barFillImg.raycastTarget = false;

            // Combo Badge
            TextMeshProUGUI comboTxt = CreateTmpText("ComboBadge", hudPanel.transform, "COMBO x2", 42, TextAlignmentOptions.Center, GamePalette.GoldenYellow);
            comboTxt.fontStyle = FontStyles.Bold;
            AddOutline(comboTxt.gameObject, new Color(0.08f, 0.04f, 0.25f, 0.92f));
            var cbRt = comboTxt.rectTransform;
            cbRt.anchorMin = new Vector2(0.5f, 1f);
            cbRt.anchorMax = new Vector2(0.5f, 1f);
            cbRt.anchoredPosition = new Vector2(0f, -358f);
            cbRt.sizeDelta = new Vector2(420f, 56f);
            comboTxt.gameObject.SetActive(false);

            // Animated Placement & Milestone Popups (strictly separated vertically so simultaneous combo + floor-10 milestone never overlap)
            PopupTextAnimator placementPopup = CreatePopupText("PlacementPopup", hudPanel.transform, new Vector2(0f, 225f), 48);
            PopupTextAnimator milestonePopup = CreatePopupText("MilestonePopup", hudPanel.transform, new Vector2(0f, 415f), 42);

            // Tap prompt
            TextMeshProUGUI tapPrompt = CreateTmpText("TapToDropPrompt", hudPanel.transform, "TAP TO DROP", 34, TextAlignmentOptions.Center, Color.white);
            tapPrompt.fontStyle = FontStyles.Bold;
            AddOutline(tapPrompt.gameObject, new Color(0.08f, 0.04f, 0.25f, 0.85f));
            var tpRt = tapPrompt.rectTransform;
            tpRt.anchorMin = new Vector2(0.5f, 0.14f);
            tpRt.anchorMax = new Vector2(0.5f, 0.14f);
            tpRt.sizeDelta = new Vector2(460f, 60f);

            // 2. Pause Panel
            GameObject pausePanel = CreateScrimPanel("PausePanel", safeRoot);
            Image pauseCard = CreateImagePanel("PauseCard", pausePanel.transform, panelSprite, Vector2.zero, new Vector2(820f, 920f), new Vector2(0.5f, 0.5f), new Color(0.14f, 0.11f, 0.36f, 0.98f));
            CreateTmpText("PauseTitle", pauseCard.transform, "PAUSED", 64, TextAlignmentOptions.Center, Color.white, new Vector2(0f, 340f), new Vector2(600f, 90f));
            Button resumeBtn = CreateStyledButton("ResumeButton", pauseCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Green.png"), LoadSprite("Assets/Art/Icons/Icon_Play.png"), "RESUME", new Vector2(0f, 175f), new Vector2(560f, 124f), 42, Color.white);
            Button pRestartBtn = CreateStyledButton("PauseRestartButton", pauseCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Blue.png"), LoadSprite("Assets/Art/Icons/Icon_Restart.png"), "RESTART", new Vector2(0f, 25f), new Vector2(560f, 118f), 40, Color.white);
            Button pSoundBtn = CreateStyledButton("PauseSoundButton", pauseCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Purple.png"), LoadSprite("Assets/Art/Icons/Icon_SoundOn.png"), "SOUND: ON", new Vector2(-145f, -125f), new Vector2(270f, 110f), 26, Color.white);
            Button pMusicBtn = CreateStyledButton("PauseMusicButton", pauseCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Purple.png"), LoadSprite("Assets/Art/Icons/Icon_MusicOn.png"), "MUSIC: ON", new Vector2(145f, -125f), new Vector2(270f, 110f), 26, Color.white);
            Button pHomeBtn = CreateStyledButton("PauseHomeButton", pauseCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Pink.png"), LoadSprite("Assets/Art/Icons/Icon_Home.png"), "HOME", new Vector2(0f, -275f), new Vector2(560f, 114f), 38, Color.white);
            pausePanel.SetActive(false);

            // 3. Game Over Panel
            GameObject goPanel = CreateScrimPanel("GameOverPanel", safeRoot);
            Image goCard = CreateImagePanel("GameOverCard", goPanel.transform, panelSprite, Vector2.zero, new Vector2(840f, 1060f), new Vector2(0.5f, 0.5f), new Color(0.14f, 0.11f, 0.36f, 0.98f));
            CreateTmpText("GameOverTitle", goCard.transform, "GAME OVER", 72, TextAlignmentOptions.Center, GamePalette.NeonPink, new Vector2(0f, 400f), new Vector2(680f, 100f));
            var newBestBadge = CreateTmpText("NewBestBadge", goCard.transform, "NEW BEST SCORE!", 34, TextAlignmentOptions.Center, GamePalette.GoldenYellow, new Vector2(0f, 320f), new Vector2(520f, 48f)).gameObject;
            CreateTmpText("FinalScoreCaption", goCard.transform, "SCORE", 28, TextAlignmentOptions.Center, GamePalette.UiTextMuted, new Vector2(0f, 240f), new Vector2(360f, 40f));
            TextMeshProUGUI finalScoreTxt = CreateTmpText("FinalScoreValue", goCard.transform, "0", 104, TextAlignmentOptions.Center, Color.white, new Vector2(0f, 155f), new Vector2(600f, 120f));
            finalScoreTxt.fontStyle = FontStyles.Bold;
            finalScoreTxt.enableAutoSizing = true;
            finalScoreTxt.fontSizeMin = 36f;
            finalScoreTxt.fontSizeMax = 104f;
            CreateTmpText("BestCaption", goCard.transform, "BEST", 28, TextAlignmentOptions.Center, GamePalette.UiTextMuted, new Vector2(0f, 55f), new Vector2(360f, 40f));
            TextMeshProUGUI goBestTxt = CreateTmpText("GameOverBestValue", goCard.transform, "0", 54, TextAlignmentOptions.Center, GamePalette.GoldenYellow, new Vector2(0f, -5f), new Vector2(500f, 70f));
            goBestTxt.fontStyle = FontStyles.Bold;
            goBestTxt.enableAutoSizing = true;
            goBestTxt.fontSizeMin = 24f;
            goBestTxt.fontSizeMax = 54f;

            Button reviveBtn = CreateStyledButton("ReviveButton", goCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Pink.png"), LoadSprite("Assets/Art/Icons/Icon_Play.png"), "REVIVE", new Vector2(0f, -135f), new Vector2(560f, 118f), 40, Color.white);
            Button restartBtn = CreateStyledButton("RestartButton", goCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Gold.png"), LoadSprite("Assets/Art/Icons/Icon_Restart.png"), "RESTART", new Vector2(0f, -275f), new Vector2(560f, 128f), 44, Color.white);
            Button homeBtn = CreateStyledButton("HomeButton", goCard.transform, LoadSprite("Assets/Art/Icons/UI_Button_Blue.png"), LoadSprite("Assets/Art/Icons/Icon_Home.png"), "HOME", new Vector2(0f, -415f), new Vector2(560f, 114f), 38, Color.white);
            goPanel.SetActive(false);

            // 4. Settings & Skins Modals
            var settingsUI = BuildSettingsModal(safeRoot);
            var skinsUI = BuildSkinsModal(safeRoot, skinCardPrefab);

            // Wire UIManager fields
            var so = new SerializedObject(uiMgr);
            so.FindProperty("gameManager").objectReferenceValue = gameMgr;
            so.FindProperty("scoreManager").objectReferenceValue = scoreMgr;
            so.FindProperty("comboManager").objectReferenceValue = comboMgr;
            so.FindProperty("difficultyManager").objectReferenceValue = diffMgr;
            so.FindProperty("audioManager").objectReferenceValue = audioMgr;

            so.FindProperty("hudPanel").objectReferenceValue = hudPanel;
            so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            so.FindProperty("gameOverPanel").objectReferenceValue = goPanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsUI.Root;
            so.FindProperty("skinsPanel").objectReferenceValue = skinsUI.Root;

            so.FindProperty("scoreText").objectReferenceValue = scoreTxt;
            so.FindProperty("bestScoreText").objectReferenceValue = bestTxt;
            so.FindProperty("gemBalanceText").objectReferenceValue = gemTxt;
            so.FindProperty("comboBadgeText").objectReferenceValue = comboTxt;
            so.FindProperty("tierProgressText").objectReferenceValue = tierTxt;
            so.FindProperty("towerProgressFill").objectReferenceValue = barFillImg;
            so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            so.FindProperty("placementPopup").objectReferenceValue = placementPopup;
            so.FindProperty("milestonePopup").objectReferenceValue = milestonePopup;
            so.FindProperty("tapPromptText").objectReferenceValue = tapPrompt;

            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("pauseRestartButton").objectReferenceValue = pRestartBtn;
            so.FindProperty("pauseHomeButton").objectReferenceValue = pHomeBtn;
            so.FindProperty("pauseSoundToggleButton").objectReferenceValue = pSoundBtn;
            so.FindProperty("pauseMusicToggleButton").objectReferenceValue = pMusicBtn;
            so.FindProperty("pauseSoundLabel").objectReferenceValue = pSoundBtn.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("pauseMusicLabel").objectReferenceValue = pMusicBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.FindProperty("finalScoreText").objectReferenceValue = finalScoreTxt;
            so.FindProperty("gameOverBestText").objectReferenceValue = goBestTxt;
            so.FindProperty("newBestBadge").objectReferenceValue = newBestBadge;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("homeButton").objectReferenceValue = homeBtn;
            so.FindProperty("reviveButton").objectReferenceValue = reviveBtn;

            so.FindProperty("settingsCloseButton").objectReferenceValue = settingsUI.CloseButton;
            so.FindProperty("settingsSoundButton").objectReferenceValue = settingsUI.SoundButton;
            so.FindProperty("settingsMusicButton").objectReferenceValue = settingsUI.MusicButton;
            so.FindProperty("settingsVibrationButton").objectReferenceValue = settingsUI.VibrationButton;
            so.FindProperty("settingsSoundStatus").objectReferenceValue = settingsUI.SoundStatus;
            so.FindProperty("settingsMusicStatus").objectReferenceValue = settingsUI.MusicStatus;
            so.FindProperty("settingsVibrationStatus").objectReferenceValue = settingsUI.VibrationStatus;

            so.FindProperty("skinsCloseButton").objectReferenceValue = skinsUI.CloseButton;
            so.FindProperty("skinsGemLabel").objectReferenceValue = skinsUI.GemBalanceText;
            so.FindProperty("skinsContainer").objectReferenceValue = skinsUI.Container;
            so.FindProperty("skinItemPrefab").objectReferenceValue = skinCardPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class SettingsModalRefs
        {
            public GameObject Root;
            public Button CloseButton;
            public Button SoundButton;
            public Button MusicButton;
            public Button VibrationButton;
            public TextMeshProUGUI SoundStatus;
            public TextMeshProUGUI MusicStatus;
            public TextMeshProUGUI VibrationStatus;
        }

        private static SettingsModalRefs BuildSettingsModal(Transform parent)
        {
            Sprite panelSprite = LoadSprite("Assets/Art/Icons/UI_Panel_Dark.png");
            GameObject modal = CreateScrimPanel("SettingsModal", parent);
            Image card = CreateImagePanel("SettingsCard", modal.transform, panelSprite, Vector2.zero, new Vector2(840f, 820f), new Vector2(0.5f, 0.5f), new Color(0.14f, 0.11f, 0.36f, 0.98f));

            CreateTmpText("SettingsTitle", card.transform, "SETTINGS", 56, TextAlignmentOptions.Center, Color.white, new Vector2(0f, 300f), new Vector2(560f, 80f));
            Button closeBtn = CreateIconOnlyButton("CloseButton", card.transform, LoadSprite("Assets/Art/Icons/UI_Button_Pink.png"), LoadSprite("Assets/Art/Icons/Icon_Close.png"), new Vector2(-50f, -50f), new Vector2(92f, 92f), new Vector2(1f, 1f));

            Button soundBtn = CreateToggleRow("SoundRow", card.transform, LoadSprite("Assets/Art/Icons/Icon_SoundOn.png"), "SOUND FX", new Vector2(0f, 120f), out TextMeshProUGUI soundStat);
            Button musicBtn = CreateToggleRow("MusicRow", card.transform, LoadSprite("Assets/Art/Icons/Icon_MusicOn.png"), "MUSIC", new Vector2(0f, -30f), out TextMeshProUGUI musicStat);
            Button vibBtn = CreateToggleRow("VibrationRow", card.transform, LoadSprite("Assets/Art/Icons/Icon_Vibrate.png"), "VIBRATION", new Vector2(0f, -180f), out TextMeshProUGUI vibStat);

            modal.SetActive(false);
            return new SettingsModalRefs
            {
                Root = modal,
                CloseButton = closeBtn,
                SoundButton = soundBtn,
                MusicButton = musicBtn,
                VibrationButton = vibBtn,
                SoundStatus = soundStat,
                MusicStatus = musicStat,
                VibrationStatus = vibStat
            };
        }

        private sealed class SkinsModalRefs
        {
            public GameObject Root;
            public Button CloseButton;
            public TextMeshProUGUI GemBalanceText;
            public Transform Container;
        }

        private static SkinsModalRefs BuildSkinsModal(Transform parent, SkinItemView cardPrefab)
        {
            Sprite panelSprite = LoadSprite("Assets/Art/Icons/UI_Panel_Dark.png");
            Sprite pillSprite = LoadSprite("Assets/Art/Icons/UI_Badge_Pill.png");
            Sprite gemSprite = LoadSprite("Assets/Art/Icons/Icon_Gem.png");

            GameObject modal = CreateScrimPanel("SkinsModal", parent);
            Image card = CreateImagePanel("SkinsCard", modal.transform, panelSprite, Vector2.zero, new Vector2(860f, 1100f), new Vector2(0.5f, 0.5f), new Color(0.14f, 0.11f, 0.36f, 0.98f));

            CreateTmpText("SkinsTitle", card.transform, "SKINS", 58, TextAlignmentOptions.Center, Color.white, new Vector2(0f, 455f), new Vector2(520f, 80f));
            Button closeBtn = CreateIconOnlyButton("CloseButton", card.transform, LoadSprite("Assets/Art/Icons/UI_Button_Pink.png"), LoadSprite("Assets/Art/Icons/Icon_Close.png"), new Vector2(-50f, -50f), new Vector2(92f, 92f), new Vector2(1f, 1f));
            TextMeshProUGUI gemBal = CreateCounterPill("SkinsGemPill", card.transform, pillSprite, gemSprite, "0", new Vector2(0f, 375f), new Vector2(0.5f, 0.5f), new Vector2(260f, 66f));

            var listGo = new GameObject("SkinsListContainer");
            listGo.transform.SetParent(card.transform, false);
            var listRt = listGo.AddComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0.5f, 0.5f);
            listRt.anchorMax = new Vector2(0.5f, 0.5f);
            listRt.anchoredPosition = new Vector2(0f, -60f);
            listRt.sizeDelta = new Vector2(790f, 740f);
            var vlg = listGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            modal.SetActive(false);
            return new SkinsModalRefs
            {
                Root = modal,
                CloseButton = closeBtn,
                GemBalanceText = gemBal,
                Container = listGo.transform
            };
        }

        // ============================================================
        // UI HELPERS
        // ============================================================
        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static Canvas CreatePortraitCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<ResponsiveCanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) go.layer = uiLayer;
            return canvas;
        }

        private static RectTransform CreateSafeAreaRoot(Transform canvasTransform)
        {
            var go = new GameObject("SafeAreaRoot");
            go.transform.SetParent(canvasTransform, false);
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) go.layer = uiLayer;
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.AddComponent<SafeAreaFitter>();
            return rt;
        }

        private static GameObject CreateFullRect(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateScrimPanel(string name, Transform parent)
        {
            GameObject go = CreateFullRect(name, parent);
            var rt = go.GetComponent<RectTransform>();
            // Overscan past SafeAreaRoot so backdrop dimming covers notch and home-bar margins edge-to-edge while keeping center aligned.
            rt.anchorMin = new Vector2(-0.25f, -0.25f);
            rt.anchorMax = new Vector2(1.25f, 1.25f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = GamePalette.UiScrim;
            go.AddComponent<CanvasGroup>();
            return go;
        }

        private static Image CreateImagePanel(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Vector2 anchor, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = tint;
            return img;
        }

        private static Button CreateStyledButton(
            string name,
            Transform parent,
            Sprite bgSprite,
            Sprite iconSprite,
            string labelText,
            Vector2 anchoredPos,
            Vector2 size,
            float fontSize,
            Color textColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            float labelLeft = 16f;
            if (iconSprite != null)
            {
                float iconSize = size.y * 0.48f;
                Image ic = CreateIconImage("Icon", go.transform, iconSprite, new Vector2(iconSize, iconSize), new Vector2(28f, 0f), new Vector2(0f, 0.5f), Color.white);
                ic.rectTransform.pivot = new Vector2(0f, 0.5f);
                labelLeft = 28f + iconSize + 10f;
            }

            TextMeshProUGUI tmp = CreateTmpText("Label", go.transform, labelText, fontSize, TextAlignmentOptions.Center, textColor);
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 18f;
            tmp.fontSizeMax = fontSize;
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.offsetMin = new Vector2(labelLeft, 8f);
            tmp.rectTransform.offsetMax = new Vector2(-16f, -8f);
            tmp.raycastTarget = false;
            AddOutline(tmp.gameObject, new Color(0.06f, 0.04f, 0.2f, 0.85f));

            return btn;
        }

        private static Button CreateIconOnlyButton(
            string name,
            Transform parent,
            Sprite bgSprite,
            Sprite iconSprite,
            Vector2 anchoredPos,
            Vector2 size,
            Vector2 anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            Image ic = CreateIconImage("Icon", go.transform, iconSprite, size * 0.54f, Vector2.zero, new Vector2(0.5f, 0.5f), Color.white);
            ic.raycastTarget = false;
            return btn;
        }

        private static Button CreateToggleRow(
            string name,
            Transform parent,
            Sprite iconSprite,
            string title,
            Vector2 anchoredPos,
            out TextMeshProUGUI statusText)
        {
            Sprite pillSprite = LoadSprite("Assets/Art/Icons/UI_Button_Blue.png");
            var rowGo = new GameObject(name);
            rowGo.transform.SetParent(parent, false);
            var rt = rowGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(680f, 114f);

            var bg = rowGo.AddComponent<Image>();
            bg.sprite = LoadSprite("Assets/Art/Icons/UI_Badge_Pill.png");
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.20f, 0.17f, 0.48f, 0.96f);

            CreateIconImage("Icon", rowGo.transform, iconSprite, new Vector2(54f, 54f), new Vector2(46f, 0f), new Vector2(0f, 0.5f), Color.white);
            CreateTmpText("Title", rowGo.transform, title, 34, TextAlignmentOptions.Left, Color.white, new Vector2(260f, 0f), new Vector2(300f, 50f), new Vector2(0f, 0.5f));

            Button toggleBtn = CreateStyledButton("ToggleButton", rowGo.transform, pillSprite, null, "ON", new Vector2(215f, 0f), new Vector2(180f, 76f), 32, Color.white);
            statusText = toggleBtn.GetComponentInChildren<TextMeshProUGUI>();
            return toggleBtn;
        }

        private static TextMeshProUGUI CreateCounterPill(
            string name,
            Transform parent,
            Sprite pillSprite,
            Sprite iconSprite,
            string initialValue,
            Vector2 pos,
            Vector2 anchor,
            Vector2? overrideSize = null)
        {
            Vector2 size = overrideSize ?? new Vector2(280f, 74f);
            Image bg = CreateImagePanel(name, parent, pillSprite, pos, size, anchor, Color.white);
            bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bg.raycastTarget = false;

            Image icon = CreateIconImage("Icon", bg.transform, iconSprite, new Vector2(size.y * 0.66f, size.y * 0.66f), new Vector2(size.y * 0.45f, 0f), new Vector2(0f, 0.5f), Color.white);
            icon.raycastTarget = false;

            TextMeshProUGUI tmp = CreateTmpText("Value", bg.transform, initialValue, size.y * 0.44f, TextAlignmentOptions.Right, Color.white);
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 16f;
            tmp.fontSizeMax = size.y * 0.44f;
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.offsetMin = new Vector2(size.y * 0.8f, 4f);
            tmp.rectTransform.offsetMax = new Vector2(-24f, -4f);
            tmp.raycastTarget = false;
            AddOutline(tmp.gameObject, new Color(0.05f, 0.04f, 0.20f, 0.85f));
            return tmp;
        }

        private static PopupTextAnimator CreatePopupText(string name, Transform parent, Vector2 anchoredPos, float fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(720f, 165f);

            var cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset")
                ?? TMP_Settings.GetFontAsset();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
            }
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            AddOutline(go, new Color(0.08f, 0.04f, 0.25f, 0.95f));

            var anim = go.AddComponent<PopupTextAnimator>();
            SetField(anim, "label", tmp);
            SetField(anim, "canvasGroup", cg);
            go.SetActive(false);
            return anim;
        }

        private static Image CreateIconImage(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 pos, Vector2 anchor, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = tint;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI CreateTmpText(
            string name,
            Transform parent,
            string text,
            float size,
            TextAlignmentOptions alignment,
            Color color,
            Vector2? pos = null,
            Vector2? rectSize = null,
            Vector2? anchor = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            Vector2 anc = anchor ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = anc;
            rt.anchorMax = anc;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (pos.HasValue) rt.anchoredPosition = pos.Value;
            if (rectSize.HasValue) rt.sizeDelta = rectSize.Value;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset")
                ?? TMP_Settings.GetFontAsset();
            if (fontAsset != null)
            {
                tmp.font = fontAsset;
            }
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Mesh LoadMeshFromModel(string assetPath)
        {
            Mesh direct = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (direct != null) return direct;
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            foreach (UnityEngine.Object obj in all)
            {
                if (obj is Mesh m) return m;
            }
            return null;
        }

        private static void AddOutline(GameObject go, Color col)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = col;
            outline.effectDistance = new Vector2(3f, -3f);
        }

        private static void WireAudioClips(AudioManager mgr)
        {
            var so = new SerializedObject(mgr);
            so.FindProperty("tapClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/tap.wav");
            so.FindProperty("blockMoveClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/block_move.wav");
            so.FindProperty("blockDropClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/block_drop.wav");
            so.FindProperty("blockLandClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/block_land.wav");
            so.FindProperty("perfectHitClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/perfect_hit.wav");
            so.FindProperty("blockSliceClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/block_slice.wav");
            so.FindProperty("comboClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/combo.wav");
            so.FindProperty("gameOverClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/game_over.wav");
            so.FindProperty("buttonClickClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/button_click.wav");
            so.FindProperty("gemCollectClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/gem_collect.wav");
            so.FindProperty("menuMusicClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/menu_music.wav");
            so.FindProperty("gameplayMusicClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/gameplay_music.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static T CreateChildComponent<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static void SetField(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(UnityEngine.Object target, string fieldName, float value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.floatValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetFieldEnum(UnityEngine.Object target, string fieldName, int enumValueIndex)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.enumValueIndex = enumValueIndex;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void RenderCameraToPng(UnityEngine.Camera cam, string outputPath, int width, int height)
        {
            if (cam == null) return;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void RunTestsInternal(TestMode mode, bool runPlayModeNext)
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new TestLoggerCallback(mode, runPlayModeNext));
            api.Execute(new ExecutionSettings(new Filter { testMode = mode }));
        }

        private sealed class TestLoggerCallback : ICallbacks
        {
            private readonly TestMode _mode;
            private readonly bool _runPlayModeNext;

            public TestLoggerCallback(TestMode mode, bool runPlayModeNext)
            {
                _mode = mode;
                _runPlayModeNext = runPlayModeNext;
            }

            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result)
            {
                if (!result.HasChildren && result.TestStatus != TestStatus.Passed)
                {
                    Debug.LogError($"[QA Test] {result.Name}: {result.TestStatus} - {result.Message}");
                }
            }
            public void RunFinished(ITestResultAdaptor result)
            {
                Debug.Log($"[QA Tests Complete - {_mode}] Passed: {result.PassCount}, Failed: {result.FailCount}, Skipped: {result.SkipCount}");
                if (_runPlayModeNext && _mode == TestMode.EditMode)
                {
                    EditorApplication.delayCall += () => RunTestsInternal(TestMode.PlayMode, false);
                }
            }
        }
    }
}
