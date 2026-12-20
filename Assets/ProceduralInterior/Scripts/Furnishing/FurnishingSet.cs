using System;
using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEngine;

[Flags]
public enum PosShiftOpt : byte
{
    NULL    = 0,
    X_PLUS  = 1 << 0,
    X_MINUS = 1 << 1,
    Y_PLUS  = 1 << 2,
    Y_MINUS = 1 << 3,
    Z_PLUS  = 1 << 4,
    Z_MINUS = 1 << 5,
}

[Serializable]
public struct FurnishingPlacement
{
    public Furnishing prefab;
    public Vector2Int LocalOffset;
    [GridRotation] public int LocalRotation;
    public PosShiftOpt shiftOpt;
}

/// <summary>
/// Holds a collection of Furnishing with preset position, allowed positioning offset, and minimum required dimension
/// </summary>
[CreateAssetMenu(fileName = "FurnishingSet", menuName = "Scriptable Objects/FurnishingSet")]
public class FurnishingSet : ScriptableObject
{
    [SerializeField] private List<FurnishingPlacement> _furnishing;
    public List<FurnishingPlacement> Furnishings => _furnishing;
    public GridSpan BlockSpan;
}
