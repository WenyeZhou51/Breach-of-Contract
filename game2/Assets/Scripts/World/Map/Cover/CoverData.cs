using System;
using UnityEngine;

[Serializable]
public struct CoverData
{
    public CoverType North; // top left
    public CoverType East; // top right
    public CoverType South; // bottom right
    public CoverType West; // bottom left

    public bool HasCover =>
        North != CoverType.None ||
        East != CoverType.None ||
        South != CoverType.None ||
        West != CoverType.None;

    public static CoverData None = new CoverData
    {
        North = CoverType.None,
        East = CoverType.None,
        South = CoverType.None,
        West = CoverType.None
    };
}
