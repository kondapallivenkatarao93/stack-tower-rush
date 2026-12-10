using System.Collections.Generic;
using NUnit.Framework;
using StackTowerRush.Core;
using StackTowerRush.Data;
using StackTowerRush.Gameplay;
using UnityEngine;

namespace StackTowerRush.Tests.EditMode
{
    public class StackTowerRushEditModeTests
    {
        private sealed class InMemoryStorage : ISaveStorage
        {
            private string _data;
            public string ReadText() => _data;
            public void WriteText(string content) => _data = content;
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.SetStorage(null);
        }

        // TEST 1: Perfect alignment preserves entire block and snaps to previous center
        [Test]
        public void Test01_PerfectAlignment_PreservesFullSizeAndSnapsCenter()
        {
            BlockPlacementResult res = BlockSlicingSystem.CalculatePlacement(
                layerIndex: 1,
                axis: MoveAxis.X,
                previousCenter: new Vector3(0.25f, 0.15f, -0.10f),
                previousSizeXZ: new Vector2(3.0f, 2.0f),
                droppedCenter: new Vector3(0.31f, 0.45f, -0.10f),
                droppedSizeXZ: new Vector2(3.0f, 2.0f),
                blockHeight: 0.3f,
                perfectThreshold: 0.10f,
                goodOverlapRatio: 0.78f,
                minValidOverlap: 0.025f,
                blockColor: GamePalette.NeonPink);

            Assert.AreEqual(PlacementQuality.Perfect, res.Quality);
            Assert.IsFalse(res.HasFragment);
            Assert.AreEqual(3.0f, res.RemainingSize.x, 0.0001f);
            Assert.AreEqual(2.0f, res.RemainingSize.y, 0.0001f);
            Assert.AreEqual(0.25f, res.PlacedPosition.x, 0.0001f);
            Assert.AreEqual(0.45f, res.PlacedPosition.y, 0.0001f);
        }

        // TEST 2: Small misalignment slices excess fragment and resizes remaining block
        [Test]
        public void Test02_SmallMisalignment_SlicesExcessAndResizesRemaining()
        {
            BlockPlacementResult res = BlockSlicingSystem.CalculatePlacement(
                layerIndex: 1,
                axis: MoveAxis.X,
                previousCenter: new Vector3(0f, 0.15f, 0f),
                previousSizeXZ: new Vector2(3.0f, 2.0f),
                droppedCenter: new Vector3(0.40f, 0.45f, 0f),
                droppedSizeXZ: new Vector2(3.0f, 2.0f),
                blockHeight: 0.3f,
                perfectThreshold: 0.10f,
                goodOverlapRatio: 0.78f,
                minValidOverlap: 0.025f,
                blockColor: GamePalette.CyanBlue);

            Assert.AreEqual(PlacementQuality.Good, res.Quality);
            Assert.IsTrue(res.HasFragment);
            Assert.AreEqual(2.60f, res.RemainingSize.x, 0.001f);
            Assert.AreEqual(2.0f, res.RemainingSize.y, 0.001f);
            Assert.AreEqual(0.20f, res.PlacedPosition.x, 0.001f);
            Assert.AreEqual(0.40f, res.FragmentSize.x, 0.001f);
            Assert.AreEqual(1.70f, res.FragmentPosition.x, 0.001f);
            Assert.Greater(res.FragmentImpulseDirection.x, 0f);
        }

        // TEST 3: Large misalignment computes accurate narrow overlap without negative/corrupt dimensions
        [Test]
        public void Test03_LargeMisalignment_ProducesValidNarrowOverlap()
        {
            BlockPlacementResult res = BlockSlicingSystem.CalculatePlacement(
                layerIndex: 1,
                axis: MoveAxis.X,
                previousCenter: new Vector3(0f, 0.15f, 0f),
                previousSizeXZ: new Vector2(3.0f, 2.0f),
                droppedCenter: new Vector3(-2.50f, 0.45f, 0f),
                droppedSizeXZ: new Vector2(3.0f, 2.0f),
                blockHeight: 0.3f,
                perfectThreshold: 0.10f,
                goodOverlapRatio: 0.78f,
                minValidOverlap: 0.025f,
                blockColor: GamePalette.GoldenYellow);

            Assert.AreEqual(PlacementQuality.Normal, res.Quality);
            Assert.IsTrue(res.HasFragment);
            Assert.AreEqual(0.50f, res.RemainingSize.x, 0.001f);
            Assert.AreEqual(-1.25f, res.PlacedPosition.x, 0.001f);
            Assert.AreEqual(2.50f, res.FragmentSize.x, 0.001f);
            Assert.AreEqual(-2.75f, res.FragmentPosition.x, 0.001f);
            Assert.Less(res.FragmentImpulseDirection.x, 0f);
        }

        // TEST 4: No overlap reports Missed (Game Over)
        [Test]
        public void Test04_NoOverlap_ReturnsMissed()
        {
            BlockPlacementResult res = BlockSlicingSystem.CalculatePlacement(
                layerIndex: 1,
                axis: MoveAxis.X,
                previousCenter: new Vector3(0f, 0.15f, 0f),
                previousSizeXZ: new Vector2(3.0f, 2.0f),
                droppedCenter: new Vector3(3.10f, 0.45f, 0f),
                droppedSizeXZ: new Vector2(3.0f, 2.0f),
                blockHeight: 0.3f,
                perfectThreshold: 0.10f,
                goodOverlapRatio: 0.78f,
                minValidOverlap: 0.025f,
                blockColor: GamePalette.NeonOrange);

            Assert.AreEqual(PlacementQuality.Missed, res.Quality);
            Assert.AreEqual(0f, res.RemainingSize.x, 0.0001f);
        }

        // TEST 5: Alternating X and Z slicing preserves orthogonal axis dimension accurately
        [Test]
        public void Test05_AlternatingZAxisSlicing_WorksCorrectly()
        {
            BlockPlacementResult resZ = BlockSlicingSystem.CalculatePlacement(
                layerIndex: 2,
                axis: MoveAxis.Z,
                previousCenter: new Vector3(0.2f, 0.45f, 0f),
                previousSizeXZ: new Vector2(2.6f, 2.0f),
                droppedCenter: new Vector3(0.2f, 0.75f, -0.50f),
                droppedSizeXZ: new Vector2(2.6f, 2.0f),
                blockHeight: 0.3f,
                perfectThreshold: 0.10f,
                goodOverlapRatio: 0.78f,
                minValidOverlap: 0.025f,
                blockColor: GamePalette.VioletPurple);

            Assert.AreEqual(PlacementQuality.Normal, resZ.Quality);
            Assert.AreEqual(2.6f, resZ.RemainingSize.x, 0.001f);
            Assert.AreEqual(1.5f, resZ.RemainingSize.y, 0.001f);
            Assert.AreEqual(-0.25f, resZ.PlacedPosition.z, 0.001f);
            Assert.IsTrue(resZ.HasFragment);
            Assert.AreEqual(0.50f, resZ.FragmentSize.y, 0.001f);
            Assert.AreEqual(-1.25f, resZ.FragmentPosition.z, 0.001f);
            Assert.Less(resZ.FragmentImpulseDirection.z, 0f);
        }

        // TEST 8 & Cosmetics: SaveManager persists high score, gems, and skin unlocks locally
        [Test]
        public void Test08_SaveManager_PersistsBestScoreAndSkins()
        {
            SaveManager.SetStorage(new InMemoryStorage());
            SaveManager.Load();

            Assert.IsTrue(SaveManager.TryUpdateBestScore(120));
            Assert.IsFalse(SaveManager.TryUpdateBestScore(90));
            SaveManager.AddGems(50);

            var candy = GameSettings.CreateBuiltInSkins()[1];
            Assert.IsTrue(SaveManager.TryUnlockSkin(candy));
            Assert.IsTrue(SaveManager.IsSkinUnlocked("candy"));
            Assert.AreEqual("candy", SaveManager.Data.selectedSkinId);

            SaveData reloaded = SaveManager.Load();
            Assert.AreEqual(120, reloaded.bestScore);
            Assert.AreEqual(30, reloaded.gemBalance);
            Assert.AreEqual("candy", reloaded.selectedSkinId);
        }

        [Test]
        public void ComboAndDifficulty_MatchDesignSpec()
        {
            var go = new GameObject("ComboAndDiff");
            var combo = go.AddComponent<ComboManager>();
            Assert.AreEqual(0, combo.GetBonusPoints(1));
            Assert.AreEqual(10, combo.GetBonusPoints(2));
            Assert.AreEqual(15, combo.GetBonusPoints(3));
            Assert.AreEqual(20, combo.GetBonusPoints(4));
            Assert.AreEqual(25, combo.GetBonusPoints(5));

            Assert.AreEqual("Easy", DifficultyManager.GetTierName(1));
            Assert.AreEqual("Easy", DifficultyManager.GetTierName(5));
            Assert.AreEqual("Normal", DifficultyManager.GetTierName(6));
            Assert.AreEqual("Fast", DifficultyManager.GetTierName(15));
            Assert.AreEqual("Very Fast", DifficultyManager.GetTierName(25));
            Assert.AreEqual("Extreme", DifficultyManager.GetTierName(31));

            Object.DestroyImmediate(go);
        }

        [Test]
        public void BeveledMeshBuilder_ProducesValidGeometryAndSyncedCollider()
        {
            var go = new GameObject("MeshTest");
            var mf = go.AddComponent<MeshFilter>();
            var bc = go.AddComponent<BoxCollider>();
            Mesh mesh = null;
            Vector3[] buf = BeveledBlockMeshBuilder.CreateVertexBuffer();

            BeveledBlockMeshBuilder.ApplyTo(mf, bc, 2.4f, 0.3f, 1.5f, 0.042f, ref mesh, buf);

            Assert.IsNotNull(mf.sharedMesh);
            Assert.AreEqual(96, mf.sharedMesh.vertexCount);
            Assert.AreEqual(new Vector3(2.4f, 0.3f, 1.5f), bc.size);
            Assert.AreEqual(new Vector3(2.4f, 0.3f, 1.5f), mf.sharedMesh.bounds.size);

            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(go);
        }
    }
}
