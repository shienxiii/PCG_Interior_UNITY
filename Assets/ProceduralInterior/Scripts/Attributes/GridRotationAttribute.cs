using UnityEngine;

public class GridRotationAttribute : PropertyAttribute
{
    public string[] DisplayNames { get; }
    public int[] Values { get; }

    public GridRotationAttribute()
    {
        DisplayNames = new[] { "0", "90", "180", "270"};
        Values = new[] { 0, 90, 180, 270 };
    }
}
