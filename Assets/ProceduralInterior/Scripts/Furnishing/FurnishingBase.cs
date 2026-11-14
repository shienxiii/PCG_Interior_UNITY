using System.Collections.Generic;
using ProceduralInterior;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;

[System.Serializable]
public struct FurnishingSample
{
    public Vector2Int Point;
    public SampleFlags Flags;

    public FurnishingSample(Vector2Int inPoint, SampleFlags inFlag)
    {
        Point = inPoint;
        Flags = inFlag;
    }
}

public class FurnishingBase : MonoBehaviour
{
    // This GridSpan is made up of all _occupy, _reserves and _blocking points
    [SerializeField]
    private GridSpan _blockSpan;

    [SerializeField]
    private List<FurnishingSample> _samples;

    public GridSpan BlockSpan                => _blockSpan;
    public List<FurnishingSample> Samples    => _samples;

#if UNITY_EDITOR
    [SerializeField] private bool _drawDebug = false;
    private ProceduralInteriorSettings _settings;
    private Vector3 _sampleSize;
    private Vector3 _wallSize;
#endif

    /// <summary>
    /// Return all this furnishing's samples with rotation and offset appled.
    /// NOTE: Offset is applied AFTER rotation
    /// </summary>
    /// <param name="rotation"></param>
    /// <param name="offset"></param>
    /// <returns></returns>
    public List<FurnishingSample> GetSamplesRotateAndOffset(int rotation, Vector2Int offset)
    {
        List<FurnishingSample> outSamples = new();

        foreach (FurnishingSample sample in _samples)
        {
            Vector2Int point = GridMathLibrary.RotatePoint(rotation, sample.Point);
            point += offset;
            
            outSamples.Add(new FurnishingSample(point, sample.Flags));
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
        
        foreach (FurnishingSample sample in _samples)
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

        foreach (FurnishingSample sample in _samples)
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
        Vector2Int min = _blockSpan.Min;
        Vector2Int max = _blockSpan.Max;
        Vector2Int blockDim = _blockSpan.GetDimension();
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
