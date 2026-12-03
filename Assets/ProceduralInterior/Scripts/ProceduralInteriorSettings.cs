using System.IO;
using System.Collections.Generic;
using ProceduralInterior.Types;
using UnityEditor;
using UnityEngine;

namespace ProceduralInterior
{
    public class ProceduralInteriorSettings : ScriptableObject
    {
        [Header("Assets")]
        [SerializeField] private List<InteriorSettings> _interiors = new();
        [SerializeField] private RoomKit _defaultRoomKit;
        [SerializeField] private StructurePrefab _defaultGround;
        [SerializeField] private StructurePrefab _defaultWall;
        [SerializeField] private StructurePrefab _defaultDoorWall;
        [SerializeField] private StructurePrefab _defaultCeiling;

        [Header("Sampler Settings")]
        [SerializeField] private Vector2 _sampleDimension = new Vector2(2.0f, 3.0f);
        [SerializeField] private int _roomSizeOffset = 5;
        [SerializeField] private int _minSamplesPerRoom = 4;
        [SerializeField] private bool _offsetWallEndPoints = true;
        [SerializeField] private float _offsetLength = 0.075f;

        public List<InteriorSettings> Interior => _interiors;
        public RoomKit DefaultRoomKit => _defaultRoomKit;
        public StructurePrefab DefaultGround => _defaultGround;
        public StructurePrefab DefaultWall => _defaultWall;
        public StructurePrefab DefaultDoorWall => _defaultDoorWall;
        public StructurePrefab DefaultCeiling => _defaultCeiling;
        
        public Vector2 SampleDimension => _sampleDimension;
        public int RoomSizeOffset => _roomSizeOffset;
        public int MinSamplesPerRoom => _minSamplesPerRoom;
        public bool OffsetWallEndPoints => _offsetWallEndPoints;
        public float OffsetLength => _offsetLength;

        #region ProjectSettings
        private const string _subDir = "Settings/";
        private const string _asset = "ProceduralInteriorSettings";

        public static ProceduralInteriorSettings TryGetSettings()
        {
            ProceduralInteriorSettings setting = (ProceduralInteriorSettings)Resources.Load(_subDir + _asset);
            return setting;
        }

        public static InteriorSettings TryGetInteriorSettings(int inIndex)
        {
            ProceduralInteriorSettings settings = TryGetSettings();

            if (!settings || inIndex < 0 || inIndex >= settings.Interior.Count) return InteriorSettings.Null;
            
            return settings.Interior[inIndex];
        }
        
        #endregion

#if (UNITY_EDITOR)
        private const string _directory = "Assets/Resources/";
        public const string Path = _directory + _subDir + _asset + ".asset";

        internal static ProceduralInteriorSettings GetOrCreateSettings()
        {
            ProceduralInteriorSettings settings;

            if (!File.Exists(Path))
            {
                if (!Directory.Exists(_directory + _subDir))
                    Directory.CreateDirectory(_directory + _subDir);
                settings = CreateInstance<ProceduralInteriorSettings>();
                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }
            else
                settings = AssetDatabase.LoadAssetAtPath<ProceduralInteriorSettings>(Path);

            return settings;
        }

        internal static SerializedObject GetSerializedSettings()
        {
            return new SerializedObject(GetOrCreateSettings());
        }
#endif
    }

#if (UNITY_EDITOR)
    static class ProceduralInteriorSettingsIMGUI
    {
        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new SettingsProvider("Project/Procedural Interior Settings", SettingsScope.Project)
            {
                label = "Procedural Interior",
                guiHandler = _ =>
                {
                    SerializedObject serializedObject = ProceduralInteriorSettings.GetSerializedSettings();
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_interiors"), new GUIContent("Interiors"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_defaultRoomKit"), new GUIContent("Default Room Kit"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_defaultGround"), new GUIContent("Default Ground"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_defaultWall"), new GUIContent("Default Wall"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_defaultDoorWall"), new GUIContent("Default Door Wall"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_defaultCeiling"), new GUIContent("Default Ceiling"));
                    
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_sampleDimension"), new GUIContent("Sample Dimension"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_roomSizeOffset"), new GUIContent("Offset"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_minSamplesPerRoom"), new GUIContent("MinSamplesPerRoom"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_offsetWallEndPoints"), new GUIContent("Offset Wall End Points"));
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("_offsetLength"), new GUIContent("Offset Length"));
                    serializedObject.ApplyModifiedProperties();
                },
                keywords = new System.Collections.Generic.HashSet<string>(new[] { "Number" })
            };
        }
    }
#endif
}