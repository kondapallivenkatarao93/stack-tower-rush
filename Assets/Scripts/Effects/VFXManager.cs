using System.Collections.Generic;
using StackTowerRush.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace StackTowerRush.Effects
{
    /// <summary>
    /// Pooled ParticleSystem manager covering all 8 required gameplay and UI milestone visual effects.
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        [Header("Particle Prefabs (Optional — procedural fallback built automatically)")]
        [SerializeField] private ParticleSystem blockDropPrefab;
        [SerializeField] private ParticleSystem blockLandingPrefab;
        [SerializeField] private ParticleSystem perfectPlacementPrefab;
        [SerializeField] private ParticleSystem blockSlicePrefab;
        [SerializeField] private ParticleSystem comboPrefab;
        [SerializeField] private ParticleSystem milestonePrefab;
        [SerializeField] private ParticleSystem gameOverPrefab;
        [SerializeField] private Material particleDefaultMaterial;

        private readonly Dictionary<string, ObjectPool<ParticleSystem>> _pools = new Dictionary<string, ObjectPool<ParticleSystem>>();
        private readonly List<ActivePooledEffect> _activeEffects = new List<ActivePooledEffect>(24);

        private struct ActivePooledEffect
        {
            public string Key;
            public ParticleSystem System;
            public float ExpireAt;
        }

        private void Awake()
        {
            if (particleDefaultMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    particleDefaultMaterial = new Material(shader);
                    particleDefaultMaterial.SetFloat("_Surface", 1f);
                    particleDefaultMaterial.SetFloat("_Blend", 2f);
                    particleDefaultMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    particleDefaultMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    particleDefaultMaterial.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    particleDefaultMaterial.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                    particleDefaultMaterial.SetFloat("_ZWrite", 0f);
                    particleDefaultMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    particleDefaultMaterial.renderQueue = 3000;
                }
            }
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                if (now >= _activeEffects[i].ExpireAt)
                {
                    ActivePooledEffect fx = _activeEffects[i];
                    _activeEffects.RemoveAt(i);
                    if (fx.System != null && _pools.TryGetValue(fx.Key, out var pool))
                    {
                        pool.Release(fx.System);
                    }
                }
            }
        }

        public void ClearActiveEffects()
        {
            for (int i = _activeEffects.Count - 1; i >= 0; i--)
            {
                ActivePooledEffect fx = _activeEffects[i];
                if (fx.System != null && _pools.TryGetValue(fx.Key, out var pool))
                {
                    fx.System.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    pool.Release(fx.System);
                }
            }
            _activeEffects.Clear();
        }

        public void PlayBlockDropEffect(Vector3 pos, Color color)
        {
            SpawnPooled("drop", blockDropPrefab, pos, color, 8, 0.35f, 1.5f, 0.14f);
        }

        public void PlayBlockLandingEffect(Vector3 pos, Vector2 sizeXZ, Color color)
        {
            SpawnPooled("land", blockLandingPrefab, pos, color, 10, 0.45f, 2.2f, 0.18f);
        }

        public void PlayPerfectPlacementEffect(Vector3 pos, Vector2 sizeXZ, Color color)
        {
            SpawnPooled("perfect", perfectPlacementPrefab, pos, GamePalette.GoldenYellow, 22, 0.65f, 4.2f, 0.25f);
            SpawnPooled("perfect_accent", perfectPlacementPrefab, pos, color, 14, 0.55f, 3.0f, 0.20f);
        }

        public void PlayBlockSliceEffect(Vector3 cutPos, Color color)
        {
            SpawnPooled("slice", blockSlicePrefab, cutPos, color, 14, 0.50f, 3.8f, 0.16f);
        }

        public void PlayComboEffect(Vector3 pos, int comboCount)
        {
            int count = Mathf.Clamp(12 + comboCount * 4, 14, 34);
            Color tint = comboCount >= 4 ? GamePalette.NeonPink : GamePalette.CyanBlue;
            SpawnPooled("combo", comboPrefab, pos + Vector3.up * 0.2f, tint, count, 0.70f, 4.5f, 0.24f);
        }

        public void PlayMilestoneEffect(Vector3 pos)
        {
            SpawnPooled("milestone", milestonePrefab, pos + Vector3.up * 0.5f, GamePalette.GoldenYellow, 36, 1.0f, 6.0f, 0.26f);
        }

        public void PlayGameOverEffect(Vector3 pos, Color color)
        {
            SpawnPooled("gameover", gameOverPrefab, pos, color, 28, 0.85f, 5.2f, 0.24f);
        }

        private void SpawnPooled(
            string key,
            ParticleSystem prefab,
            Vector3 position,
            Color color,
            int burstCount,
            float lifetime,
            float speed,
            float size)
        {
            if (!_pools.TryGetValue(key, out var pool))
            {
                pool = new ObjectPool<ParticleSystem>(
                    createFunc: () => CreateEffectInstance(key, prefab, lifetime, speed, size),
                    actionOnGet: ps => ps.gameObject.SetActive(true),
                    actionOnRelease: ps =>
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        ps.gameObject.SetActive(false);
                    },
                    actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                    collectionCheck: false,
                    defaultCapacity: 4,
                    maxSize: 16);
                _pools[key] = pool;
            }

            ParticleSystem system = pool.Get();
            system.transform.position = position;

            var main = system.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.35f));

            system.Clear(true);
            system.Emit(burstCount);
            system.Play(true);

            _activeEffects.Add(new ActivePooledEffect
            {
                Key = key,
                System = system,
                ExpireAt = Time.unscaledTime + lifetime + 0.15f
            });
        }

        private ParticleSystem CreateEffectInstance(
            string key,
            ParticleSystem prefab,
            float lifetime,
            float speed,
            float size)
        {
            if (prefab != null)
            {
                ParticleSystem inst = Instantiate(prefab, transform);
                inst.name = $"VFX_{key}";
                return inst;
            }

            var go = new GameObject($"VFX_{key}");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lifetime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.gravityModifier = key == "slice" || key == "gameover" ? 0.85f : 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = key == "milestone" || key == "combo"
                ? ParticleSystemShapeType.Cone
                : ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null && particleDefaultMaterial != null)
            {
                renderer.sharedMaterial = particleDefaultMaterial;
            }

            return ps;
        }
    }
}
