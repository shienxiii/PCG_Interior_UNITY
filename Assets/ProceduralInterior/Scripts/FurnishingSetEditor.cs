using System;
using System.Collections.Generic;
using System.Linq;
using ProceduralInterior;
using ProceduralInterior.Types;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Holds a set of FurnishingBase in a predetermined position that adheres to the
/// NOTE: To be removed from project later so no need to optimize
/// </summary>
public class FurnishingSetEditor : MonoBehaviour
{
    [SerializeField] private FurnishingSet _furnishingSet;
    [SerializeField] private List<FurnishingPlacement> _furnishings = new();
    [SerializeField] private bool _autoRefresh = true;
    [SerializeField] private GridSpan _setSpan;
    
    private List<Furnishing> _instances = new();

    [ContextMenu("Save")]
    public void SaveToFurnishingSet()
    {
        if (!_furnishingSet || _furnishings == null || _furnishings.Count == 0)
            return;
        
        _furnishingSet.Furnishings.Clear();
        _furnishingSet.Furnishings.AddRange(_furnishings);
        
        // Tells Unity the asset has unsaved changes
        EditorUtility.SetDirty(_furnishingSet);
        
        // Writes all unsaved asset changes to disk immediately
        AssetDatabase.SaveAssets();
    }
    
    [ContextMenu("Load")]
    public void LoadFurnishingSet()
    {
        if (!_furnishingSet) return;

        _furnishings = _furnishingSet.Furnishings.ToList();
        RefreshInstances();
    }

    [ContextMenu("Refresh")]
    public void RefreshInstances()
    {
        ProceduralInteriorSettings settings = InteriorManager.Settings;
        
        if (!settings || _instances == null) return;

        for (int i = 0; i < _furnishings.Count; i++)
        {
            if (i >= _instances.Count)
            {
                _instances.Add(SpawnFurnishing(_furnishings[i]));
                continue;
            }
            if (_instances[i] == null)
            {
                _instances[i] = SpawnFurnishing(_furnishings[i]);
                continue;
            }
            
            GetPositionAndRotation(_furnishings[i], out Vector3 pos, out Quaternion rot);
            Furnishing instance = _instances[i];

            instance.transform.position = pos;
            instance.transform.rotation = rot;
        }
    }

    [ContextMenu("Update from Instances")]
    public void UpdateFromInstances()
    {
        ProceduralInteriorSettings settings = InteriorManager.Settings;
        float space = settings.SampleDimension.x;

        List<Vector2Int> span = new();
        
        for(int i = 0; i < _instances.Count; i++)
        {
            Furnishing instance = _instances[i];
            
            if (!instance) continue;
            
            Transform instanceTransform = instance.transform;
            
            // convert position and rotation to grid space
            Vector3 localPos = transform.InverseTransformPoint(instanceTransform.position);
            Quaternion localRot = Quaternion.Inverse(transform.rotation) * instanceTransform.rotation;

            int x = (int)(localPos.x / space) + (int)((localPos.x + (space / 2)) % space);
            int y = (int)(localPos.z / space) + (int)((localPos.z + (space / 2)) % space);
            int rot = (int) (localRot.eulerAngles.y + 45.0f);
            rot /= 90;
            rot *= 90;

            FurnishingPlacement placement = _furnishings[i];
            placement.LocalOffset = new Vector2Int(x, y);
            placement.LocalRotation = rot;
            _furnishings[i] = placement;

            foreach (SampleTask sampleTask in instance.Samples)
                span.Add(placement.LocalOffset + sampleTask.Point);

        }

        _setSpan = new GridSpan(span);
        
        RefreshInstances();
    }

    [ContextMenu("Clear")]
    public void Clear()
    {
        foreach (Furnishing instance in _instances)
            if(instance)
                DestroyImmediate(instance.gameObject);

        _instances.Clear();
    }

    private Furnishing SpawnFurnishing(in FurnishingPlacement furnishing)
    {
        if (!furnishing.prefab || !InteriorManager.Settings) return null;
        
        GetPositionAndRotation(furnishing, out Vector3 pos, out Quaternion rot);
        
        Furnishing instance = Instantiate(furnishing.prefab, pos, rot, transform);

        return instance;
    }

    private void GetPositionAndRotation(in FurnishingPlacement placement, out Vector3 outPos, out Quaternion outRot)
    {
        ProceduralInteriorSettings settings = InteriorManager.Settings;
        
        if (!settings)
        {
            outPos = transform.position;
            outRot = transform.rotation;
            return;
        }
        
        Vector3 localOffset = new Vector3(placement.LocalOffset.x, 0.0f, placement.LocalOffset.y) * settings.SampleDimension.x;
        Quaternion localRot = Quaternion.Euler(0.0f, placement.LocalRotation, 0.0f);

        outPos = transform.TransformPoint(localOffset);
        outRot = localRot * transform.rotation;
    }

    private void OnValidate()
    {
        if(_autoRefresh)
            RefreshInstances();
    }
}
