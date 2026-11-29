using UnityEngine;

public class Structure : MonoBehaviour
{
    [SerializeField, Tooltip("Base dimension of this structure in meter. This is the dimension of the structure that we're basing off of when resizing this structure")]
    private Vector3 _baseDimension = Vector3.one;
    [SerializeField, Tooltip("Local scale vector when resizing this structure")]
    private Vector3 _localScaleDir = Vector3.right;
}
