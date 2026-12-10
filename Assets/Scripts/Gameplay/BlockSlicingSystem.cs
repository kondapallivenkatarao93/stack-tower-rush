using System;
using StackTowerRush.Data;
using UnityEngine;

namespace StackTowerRush.Gameplay
{
    /// <summary>
    /// Immutable result produced by BlockSlicingSystem for a block drop event.
    /// </summary>
    public struct BlockPlacementResult
    {
        public int LayerIndex;
        public MoveAxis Axis;
        public PlacementQuality Quality;
        public Vector3 PlacedPosition;
        public Vector2 RemainingSize;
        public bool HasFragment;
        public Vector3 FragmentPosition;
        public Vector2 FragmentSize;
        public Vector3 FragmentImpulseDirection;
        public Vector3 CutSeamPosition;
        public Color BlockColor;
    }

    /// <summary>
    /// Pure, deterministic rectangular overlap and slicing calculator for X and Z stacking axes.
    /// </summary>
    public static class BlockSlicingSystem
    {
        public static BlockPlacementResult CalculatePlacement(
            int layerIndex,
            MoveAxis axis,
            Vector3 previousCenter,
            Vector2 previousSizeXZ,
            Vector3 droppedCenter,
            Vector2 droppedSizeXZ,
            float blockHeight,
            float perfectThreshold,
            float goodOverlapRatio,
            float minValidOverlap,
            Color blockColor)
        {
            var result = new BlockPlacementResult
            {
                LayerIndex = layerIndex,
                Axis = axis,
                BlockColor = blockColor
            };

            float targetY = previousCenter.y + blockHeight;
            float prevPos = axis == MoveAxis.X ? previousCenter.x : previousCenter.z;
            float currPos = axis == MoveAxis.X ? droppedCenter.x : droppedCenter.z;
            float prevDim = axis == MoveAxis.X ? previousSizeXZ.x : previousSizeXZ.y;
            float currDim = axis == MoveAxis.X ? droppedSizeXZ.x : droppedSizeXZ.y;

            float delta = currPos - prevPos;
            float absDelta = Mathf.Abs(delta);

            // Perfect alignment: snap to previous center and keep full dimension
            if (absDelta <= perfectThreshold)
            {
                result.Quality = PlacementQuality.Perfect;
                result.PlacedPosition = new Vector3(previousCenter.x, targetY, previousCenter.z);
                result.RemainingSize = previousSizeXZ;
                result.HasFragment = false;
                return result;
            }

            float prevMin = prevPos - prevDim * 0.5f;
            float prevMax = prevPos + prevDim * 0.5f;
            float currMin = currPos - currDim * 0.5f;
            float currMax = currPos + currDim * 0.5f;

            float overlapMin = Mathf.Max(prevMin, currMin);
            float overlapMax = Mathf.Min(prevMax, currMax);
            float overlapSize = overlapMax - overlapMin;

            // Complete miss -> Game Over
            if (overlapSize <= minValidOverlap)
            {
                result.Quality = PlacementQuality.Missed;
                result.PlacedPosition = new Vector3(droppedCenter.x, targetY, droppedCenter.z);
                result.RemainingSize = Vector2.zero;
                result.HasFragment = true;
                result.FragmentPosition = result.PlacedPosition;
                result.FragmentSize = droppedSizeXZ;
                result.FragmentImpulseDirection = axis == MoveAxis.X
                    ? new Vector3(delta >= 0f ? 1f : -1f, 0f, 0f)
                    : new Vector3(0f, 0f, delta >= 0f ? 1f : -1f);
                return result;
            }

            float overlapCenter = (overlapMin + overlapMax) * 0.5f;
            float ratio = overlapSize / Mathf.Max(0.0001f, prevDim);
            result.Quality = ratio >= goodOverlapRatio ? PlacementQuality.Good : PlacementQuality.Normal;

            if (axis == MoveAxis.X)
            {
                result.PlacedPosition = new Vector3(overlapCenter, targetY, previousCenter.z);
                result.RemainingSize = new Vector2(overlapSize, previousSizeXZ.y);
            }
            else
            {
                result.PlacedPosition = new Vector3(previousCenter.x, targetY, overlapCenter);
                result.RemainingSize = new Vector2(previousSizeXZ.x, overlapSize);
            }

            // Compute sliced excess fragment size & center
            float fragSize = currDim - overlapSize;
            if (fragSize > 0.002f)
            {
                result.HasFragment = true;
                bool overhangPositive = delta > 0f;
                float fragCenterCoord = overhangPositive
                    ? overlapMax + fragSize * 0.5f
                    : overlapMin - fragSize * 0.5f;
                float cutSeamCoord = overhangPositive ? overlapMax : overlapMin;

                if (axis == MoveAxis.X)
                {
                    result.FragmentPosition = new Vector3(fragCenterCoord, targetY, previousCenter.z);
                    result.FragmentSize = new Vector2(fragSize, previousSizeXZ.y);
                    result.FragmentImpulseDirection = new Vector3(overhangPositive ? 1f : -1f, 0f, 0f);
                    result.CutSeamPosition = new Vector3(cutSeamCoord, targetY, previousCenter.z);
                }
                else
                {
                    result.FragmentPosition = new Vector3(previousCenter.x, targetY, fragCenterCoord);
                    result.FragmentSize = new Vector2(previousSizeXZ.x, fragSize);
                    result.FragmentImpulseDirection = new Vector3(0f, 0f, overhangPositive ? 1f : -1f);
                    result.CutSeamPosition = new Vector3(previousCenter.x, targetY, cutSeamCoord);
                }
            }

            return result;
        }
    }
}
