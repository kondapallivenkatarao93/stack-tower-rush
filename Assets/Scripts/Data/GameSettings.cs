using UnityEngine;

namespace StackTowerRush.Data
{
    /// <summary>
    /// Configurable gameplay, difficulty, scoring, camera, and cosmetic settings asset.
    /// </summary>
    [CreateAssetMenu(fileName = "GameSettings", menuName = "Stack Tower Rush/Game Settings")]
    public class GameSettings : ScriptableObject
    {
        [Header("Block Dimensions")]
        public float initialBlockWidth = 3.0f;
        public float blockHeight = 0.3f;
        public float initialBlockDepth = 2.0f;
        public float blockBevelSize = 0.064f;

        [Header("Movement & Difficulty")]
        public float baseMoveSpeed = 2.65f;
        public float maxMoveSpeed = 7.25f;
        public float moveBoundsPadding = 0.58f;
        public AnimationCurve difficultyCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 0.8f),
            new Keyframe(5f, 0.14f),
            new Keyframe(10f, 0.32f),
            new Keyframe(20f, 0.60f),
            new Keyframe(30f, 0.84f),
            new Keyframe(50f, 1.0f)
        );

        [Header("Drop Feel")]
        public float spawnHeightOffset = 0.35f;
        public float dropDuration = 0.06f;

        [Header("Alignment & Slicing")]
        [Tooltip("Maximum center offset along active axis counted as a Perfect placement.")]
        public float perfectThreshold = 0.10f;
        [Range(0.5f, 0.99f)]
        [Tooltip("Minimum overlap ratio (relative to previous dimension) for Good (+2) placement.")]
        public float goodOverlapRatio = 0.78f;
        [Tooltip("Overlap smaller than this is treated as a complete miss.")]
        public float minValidOverlap = 0.025f;

        [Header("Scoring & Combo")]
        public int normalPlacementScore = 1;
        public int goodPlacementScore = 2;
        public int perfectPlacementScore = 5;
        public int comboBonusStep = 5;
        public int maxComboBonusMultiplier = 6;
        public int milestoneLayerInterval = 10;
        public int gemsPerMilestone = 2;
        public int collectibleSpawnEveryNLayers = 5;
        public int collectibleGemReward = 3;

        [Header("Fragments")]
        public float fragmentOutwardImpulse = 3.1f;
        public float fragmentUpwardImpulse = 1.15f;
        public float fragmentTorque = 7.0f;
        public float fragmentLifetime = 2.3f;

        [Header("Camera & Feel")]
        public Vector3 cameraOffset = new Vector3(9.4f, 4.7f, -9.4f);
        public float cameraFollowSmoothTime = 0.22f;
        public float cameraLookAheadY = 0.90f;
        public float normalLandingShake = 0.045f;
        public float perfectLandingShake = 0.13f;
        public float shakeDuration = 0.14f;
        public float milestoneZoomPunch = 2.8f;
        public float gameOverSlowMoScale = 0.45f;
        public float gameOverSlowMoDuration = 0.35f;

        [Header("Cosmetic Skins")]
        public SkinDefinition[] skins;

        public SkinDefinition GetSkin(string skinId)
        {
            if (skins == null || skins.Length == 0)
            {
                return CreateDefaultSkin();
            }

            for (int i = 0; i < skins.Length; i++)
            {
                if (skins[i] != null && skins[i].id == skinId)
                {
                    return skins[i];
                }
            }

            return skins[0] ?? CreateDefaultSkin();
        }

        public static SkinDefinition[] CreateBuiltInSkins()
        {
            return new[]
            {
                CreateDefaultSkin(),
                new SkinDefinition
                {
                    id = "candy",
                    displayName = "Candy",
                    gemCost = 20,
                    previewAccent = GamePalette.Hex("#FF6EC7"),
                    emissionIntensity = 0.45f,
                    metallic = 0.08f,
                    smoothness = 0.92f,
                    colors = new[]
                    {
                        GamePalette.Hex("#FF6EC7"),
                        GamePalette.Hex("#6FE7FF"),
                        GamePalette.Hex("#FFE066"),
                        GamePalette.Hex("#C77DFF"),
                        GamePalette.Hex("#FF9F68"),
                        GamePalette.Hex("#88F79B"),
                        GamePalette.Hex("#73A8FF"),
                        GamePalette.Hex("#FFF4FA")
                    }
                },
                new SkinDefinition
                {
                    id = "ocean",
                    displayName = "Ocean",
                    gemCost = 35,
                    previewAccent = GamePalette.Hex("#00E7FF"),
                    emissionIntensity = 0.55f,
                    metallic = 0.22f,
                    smoothness = 0.90f,
                    colors = new[]
                    {
                        GamePalette.Hex("#00E7FF"),
                        GamePalette.Hex("#0099FF"),
                        GamePalette.Hex("#00FFB3"),
                        GamePalette.Hex("#3F51FF"),
                        GamePalette.Hex("#5CE1E6"),
                        GamePalette.Hex("#7A5CFF"),
                        GamePalette.Hex("#14B8A6"),
                        GamePalette.Hex("#E0FAFF")
                    }
                },
                new SkinDefinition
                {
                    id = "sunset",
                    displayName = "Sunset",
                    gemCost = 50,
                    previewAccent = GamePalette.Hex("#FF7A00"),
                    emissionIntensity = 0.55f,
                    metallic = 0.16f,
                    smoothness = 0.88f,
                    colors = new[]
                    {
                        GamePalette.Hex("#FF2E63"),
                        GamePalette.Hex("#FF6B35"),
                        GamePalette.Hex("#FFB703"),
                        GamePalette.Hex("#C9184A"),
                        GamePalette.Hex("#9D4EDD"),
                        GamePalette.Hex("#FF9E00"),
                        GamePalette.Hex("#FB5607"),
                        GamePalette.Hex("#FFF0DB")
                    }
                },
                new SkinDefinition
                {
                    id = "emerald",
                    displayName = "Emerald",
                    gemCost = 75,
                    previewAccent = GamePalette.Hex("#7CFF00"),
                    emissionIntensity = 0.60f,
                    metallic = 0.25f,
                    smoothness = 0.91f,
                    colors = new[]
                    {
                        GamePalette.Hex("#7CFF00"),
                        GamePalette.Hex("#00F5A0"),
                        GamePalette.Hex("#00D9F5"),
                        GamePalette.Hex("#AACC00"),
                        GamePalette.Hex("#2EC4B6"),
                        GamePalette.Hex("#FFD60A"),
                        GamePalette.Hex("#06D6A0"),
                        GamePalette.Hex("#E9FFE5")
                    }
                }
            };
        }

        private static SkinDefinition CreateDefaultSkin()
        {
            return new SkinDefinition
            {
                id = "neon",
                displayName = "Neon",
                gemCost = 0,
                previewAccent = GamePalette.NeonPink,
                emissionIntensity = 0.58f,
                metallic = 0.15f,
                smoothness = 0.88f,
                colors = (Color[])GamePalette.DefaultNeonBlocks.Clone()
            };
        }

        private void Reset()
        {
            skins = CreateBuiltInSkins();
        }
    }
}
