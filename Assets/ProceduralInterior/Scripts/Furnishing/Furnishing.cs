using System.Collections.Generic;
using ProceduralInterior;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;

[System.Flags]
public enum FurnishingFlags : byte
{
    NULL = 0, // No flag, free to place on any part of the level as long as it doesn't block anything
    CENTER = 1 << 0, // To be placed on the center of the space it's being assigned to
    WALL = 1 << 1, // To be placed such that one side is facing the wall
    FORWARD_X = 1 << 2, // WALL only, local X will be treated as forward against the wall normal, otherwise Z will be default
    INVERSE_FORWARD = 1 << 3 // WALL only, inverse the forward direction. Normally + side will be pointing at the same direction of the wall normal. This makes it the - side instead
    
}

public class Furnishing : MonoBehaviour
{
    // This GridSpan is made up of all _occupy, _reserves and _blocking points
    [SerializeField] private GridSpan _blockSpan;
    [SerializeField] private List<SampleTask> _samples;
    [SerializeField] private FurnishingFlags _flags;

    public GridSpan BlockSpan       => _blockSpan;
    public List<SampleTask> Samples => _samples;
    public FurnishingFlags Flags    => _flags;

#if UNITY_EDITOR
    [SerializeField] private bool _drawDebug = false;
    private ProceduralInteriorSettings _settings;
    private Vector3 _sampleSize;
    private Vector3 _wallSize;
#endif

    /// <summary>
    /// Return all this furnishing's SampleTasks with rotation and offset applied.
    /// NOTE: Offset is applied AFTER rotation
    /// </summary>
    /// <param name="rotation">rotation to apply</param>
    /// <param name="offset">offset to apply post rotation</param>
    /// <param name="outSamples">list to fill with the applied sample</param>
    public List<SampleTask> GetSamplesRotateAndOffset(int rotation, Vector2Int offset)
    {
        List<SampleTask> outSamples = new();
        foreach (SampleTask sample in _samples)
        {
            Vector2Int point = GridMathLibrary.RotatePoint(rotation, sample.Point);
            point += offset;
            
            outSamples.Add(new SampleTask(point, sample.Flags));
        }

        return outSamples;
    }
    
    
#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_samples == null) return;
        
        // Calculate the blocking span
        SampleFlags blockingFlags = SampleFlags.BLOCKING | SampleFlags.RESERVED;

        bool initialized = false;
        Vector2Int min = Vector2Int.zero, max = Vector2Int.zero;
        
        foreach (SampleTask sample in _samples)
        {
            if ((sample.Flags & blockingFlags) == SampleFlags.FREE)
                continue;

            if (!initialized)
            {
                min = max = sample.Point;
                initialized = true;
                continue;
            }

            min.x = Mathf.Min(min.x, sample.Point.x);
            min.y = Mathf.Min(min.y, sample.Point.y);
            
            max.x = Mathf.Max(max.x, sample.Point.x);
            max.y = Mathf.Max(max.y, sample.Point.y);
        }
        
        _blockSpan = new GridSpan(min, max);
    }
    
    private void OnDrawGizmos()
    {
        if (!_drawDebug) return;

        if (!_settings)
        {
            _settings = InteriorManager.Settings;
            
            if (!_settings) return;

            _sampleSize = new Vector3(_settings.SampleDimension.x - 0.1f, 0.0f, _settings.SampleDimension.x - 0.1f);
        }
        
        Vector3 sampleSize = new Vector3(_settings.SampleDimension.x, 0.0f, _settings.SampleDimension.x);
        int rotQuadrant = (int)((transform.rotation.eulerAngles.y + 0.1f) / 90.0f) % 4;
        int yRotationEuler = rotQuadrant * 90;

        foreach (SampleTask sample in _samples)
        {
            Gizmos.color = Sample.GetSampleFlagsColor(sample.Flags);
            Vector2Int offset = GridMathLibrary.RotatePoint(yRotationEuler, sample.Point);
            
            Vector3 pos = transform.position + new Vector3(offset.x * sampleSize.x, 0.0f, offset.y * sampleSize.x);
            
            Gizmos.DrawCube(pos, sampleSize);
        }

        DebugDrawSpan();
    }

    private void DebugDrawSpan()
    {
        GridSpan span = GridMathLibrary.RotateSpan((int)transform.rotation.eulerAngles.y, _blockSpan);
        Vector2Int min = span.Min;
        Vector2Int max = span.Max;
        Vector2Int blockDim = span.GetDimension();
        Vector2 dim = _settings.SampleDimension;

        Vector3 size = new Vector3(blockDim.x * dim.x, dim.y, blockDim.y * dim.x);

        Vector3 bl = transform.position + new Vector3(min.x * dim.x, 0.0f, min.y * dim.x);
        Vector3 tr = transform.position + new Vector3(max.x * dim.x, 0.0f, max.y * dim.x);

        Vector3 center = (tr + bl) / 2;
        center.y += (dim.y / 2);

        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(center, size);

    }
#endif
}
