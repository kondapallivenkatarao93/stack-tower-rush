using System;
using UnityEngine;

namespace StackTowerRush.Data
{
    /// <summary>
    /// Cosmetic block skin theme containing an 8-color neon progression palette.
    /// </summary>
    [Serializable]
    public class SkinDefinition
    {
        public string id = "neon";
        public string displayName = "Neon";
        public int gemCost = 0;
        public Color previewAccent = Color.cyan;
        public float emissionIntensity = 0.55f;
        public float metallic = 0.15f;
        public float smoothness = 0.88f;
        public Color[] colors = new Color[8];
    }
}
