using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Holds a set of FurnishingBase in a predetermined position that adheres to the 
/// </summary>
public class FurnishingSetEditor : MonoBehaviour
{
    [SerializeField] private FurnishingSet _furnishingSet;
    [SerializeField] private List<FurnishingPlacement> _furnishings;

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
    }
}
