using System.Collections.Generic;
using ProceduralInterior;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;


public class FurnishingBase : MonoBehaviour
{
    // This GridSpan is made up of all _occupy, _reserves and _blocking points
    private GridSpan _blockSpan;
    
    [SerializeField, Tooltip("Sample points this furniture need to occupy, relative to this object's transform")]
    private List<Vector2Int> _occupy;
        
    [SerializeField, Tooltip("Sample points around this furniture to mark as walkable, preventing the points from being occupied while ensuring it's walkable.")]
    private List<Vector2Int> _walkables;
        
    [SerializeField, Tooltip("Sample points that needs to be reserved to ensure player can reach this object")]
    private List<Vector2Int> _reserves;
        
    [SerializeField, Tooltip("Sample points that needs to be reserved to ensure player can reach this object, treated as non-path")]
    private List<Vector2Int> _blockingReserves;
    
    public GridSpan BlockSpan                => _blockSpan;
    public List<Vector2Int> Occupy           => _occupy;
    public List<Vector2Int> Walkables        => _walkables;
    public List<Vector2Int> Reserves         => _reserves;
    public List<Vector2Int> BlockingReserves => _blockingReserves;

#if UNITY_EDITOR
    [SerializeField] private bool _drawDebug = false;
    private ProceduralInteriorSettings _settings;
    private Vector3 _sampleSize;
    private Vector3 _wallSize;
#endif
    
    
#if UNITY_EDITOR
    
    private void OnDrawGizmos()
    {
        if (!_drawDebug) return;
        
        if (!_settings)
        {
            _settings = InteriorManager.Settings;
            
            _sampleSize = new Vector3(_settings.SampleDimension.x - 0.1f, 0.0f, _settings.SampleDimension.x - 0.1f);

            if (!_settings) return;
        }
        
        Vector3 sampleSize = new Vector3(_settings.SampleDimension.x - 0.1f, 0.0f, _settings.SampleDimension.x - 0.1f);
        int rotQuadrant = (int)((transform.rotation.eulerAngles.y + 0.1f) / 90.0f) % 4;
        int yRotationEuler = rotQuadrant * 90;
        
        List<Vector2Int> occupy   = GridMathLibrary.RotatePointsAndOffset(yRotationEuler, Vector2Int.zero, _occupy);
        List<Vector2Int> walkable = GridMathLibrary.RotatePointsAndOffset(yRotationEuler, Vector2Int.zero, _walkables);
        List<Vector2Int> reserve  = GridMathLibrary.RotatePointsAndOffset(yRotationEuler, Vector2Int.zero, _reserves);
        List<Vector2Int> bReserve = GridMathLibrary.RotatePointsAndOffset(yRotationEuler, Vector2Int.zero, _blockingReserves);

        DrawDebugSamples(occupy, Color.red, sampleSize);
        DrawDebugSamples(walkable, Color.cyan, sampleSize);
        DrawDebugSamples(reserve, Color.green, sampleSize);
        DrawDebugSamples(bReserve, Color.yellow, sampleSize);
    }
    
    private void DrawDebugSamples(List<Vector2Int> samples, Color debugColor, Vector3 sampleSize)
    {
        Gizmos.color = debugColor;

        if (samples != null)
        {
            foreach (Vector2Int point in samples)
            {
                Vector3 offset = new Vector3(point.x * sampleSize.x, 0.0f, point.y * sampleSize.x);
                Vector3 pos = transform.position + offset;

                Gizmos.DrawCube(pos, sampleSize);
            }
        }
    }
#endif
}
