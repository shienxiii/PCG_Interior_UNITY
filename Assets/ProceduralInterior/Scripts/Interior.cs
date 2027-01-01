using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using ProceduralInterior.Types;
using ProceduralInterior.FunctionLib;
using UnityEngine.Splines;
using Debug = UnityEngine.Debug;


namespace ProceduralInterior
{
    [RequireComponent(typeof(SplineContainer))]
    public class Interior : MonoBehaviour
    {
        // Asset ID
        [SerializeField] private string _assetID;
        [SerializeField] private InteriorTheme _theme;

        // Components
        [SerializeField] private SplineContainer _areas;
        
        // Sample and rooms
        private Vector3Range _span;
        private Sample[,] _grid;
        private List<Border> _borders           = new();
        private List<Room> _rooms               = new();
        private System.Random _samplingRandom   = null;
        private System.Random _furnishingRandom = null;

        /*** PUBLIC PROPERTIES ***/
        public System.Guid AssetID            => System.Guid.Parse(_assetID);
        public InteriorTheme Theme            => _theme;
        public SplineContainer Areas          => _areas;
        public Sample[,] Grid                 => _grid;
        public List<Border> Borders           => _borders;
        public List<Room> Rooms               => _rooms;
        public System.Random SamplingRandom   => _samplingRandom;
        public System.Random FurnishingRandom => _furnishingRandom;

        #if UNITY_EDITOR
            [Header("Debug")]
            [SerializeField] private int _splineToDebug       = 0;
            [SerializeField] public bool _applySeed           = false;
            [SerializeField] private int _debugRoomSeed       = 5000;
            [SerializeField] private int _debugFurnishingSeed = 5000;
            [SerializeField] private bool _drawSamples        = false;
            [SerializeField] private bool _drawFloor          = false;
            [SerializeField] private bool _drawWall           = false;
            [SerializeField] private bool _drawSideSamples       = false;
            [SerializeField] private bool _drawReserved       = false;
            [SerializeField] private bool _spawnStructures    = false;
            [SerializeField] private bool _spawnFurnishing    = false;
            
            [SerializeField] private RoomTheme _debugTheme;
        #endif
        
        /// <summary>
        /// Initialize the grid based on the created splines in the SplineContainer
        /// </summary>
        /// <param name="inSettings"></param>
        /// <returns>A list of point on the created grid that is valid</returns>
        public List<Vector2Int> InitializeGrid(ProceduralInteriorSettings inSettings)
        {
            // make sure we received the settings and randoms are set 
            if (!inSettings) return null;
            
            // Clear everything in case we're reusing this Interior
            Clear();
            
            ParseSpline(inSettings, out List<Vector2> edges, out Vector2Int gridSize);
            ParseGrid(edges, gridSize, out List<Vector2Int> validSamples);
            return validSamples;
        }

        private void ParseSpline(ProceduralInteriorSettings settings,
                                out List<Vector2> edges, out Vector2Int gridSize)
        {
            edges = new List<Vector2>();
            gridSize = Vector2Int.zero;

            if (!settings) return;
            
            if (_areas == null)
                _areas = GetComponent<SplineContainer>();
            
            if(_areas.Splines == null || _areas.Splines.Count == 0) return;

            // pick the spline to sample
            //int splineIndex = _samplingRandom.Next(0, _areas.Splines.Count);
            int splineIndex = 0;
            Spline spline = _areas.Splines[splineIndex];
            
            #if UNITY_EDITOR
                _splineToDebug = splineIndex;
            #endif
            
            if (spline.Count == 0) return;
            
            // Holds the span in world space of the area to be initialized
            _span = new Vector3Range(_areas.transform.TransformPoint(spline[0].Position));
            
            for (int i = 0; i < spline.Count; i++)
            {
                Vector3 point = _areas.transform.TransformPoint(spline[i].Position);
                edges.Add(new Vector2(point.x, point.z));

                _span.A.x = Mathf.Min(point.x, _span.A.x);
                _span.A.z = Mathf.Min(point.z, _span.A.z);
                _span.B.x = Mathf.Max(point.x, _span.B.x);
                _span.B.z = Mathf.Max(point.z, _span.B.z);
            }
            
            gridSize = new Vector2Int(Mathf.CeilToInt((_span.B.x - _span.A.x) / settings.SampleDimension.x),
                Mathf.CeilToInt((_span.B.z - _span.A.z) / settings.SampleDimension.x));
        }

        private void ParseGrid(List<Vector2> edges, Vector2Int gridSize,
                                out List<Vector2Int> validSamples)
        {
            // Create the grid
            int maxX = gridSize.x;
            int maxY = gridSize.y;
            
            _grid = new Sample[maxX, maxY];
            
            validSamples = new List<Vector2Int>();
            
            for (int x = 0; x < maxX; x++)
            {
                for (int y = 0; y < maxY; y++)
                {
                    Vector3 worldPoint = GridPointToWorldPoint(x, y);

                    // if grid point is valid, create the Sample instance and add the grid point to validSamples
                    if (SamplerHelperFunctions.IsPointWithinPolygon(edges, new Vector2(worldPoint.x, worldPoint.z)))
                    {
                        _grid[x, y] = new Sample();
                        validSamples.Add(new Vector2Int(x, y));
                    }
                }
            }
        }
        
        public Vector3 GridPointToWorldPoint(Vector2Int point, bool bCenterH = true, bool bCenterV = false)
        {
            return GridPointToWorldPoint(point.x, point.y, bCenterH, bCenterV);
        }
        
        public Vector3 GridPointToWorldPoint(int x, int z, bool bCenterH = true, bool bCenterV = false)
        {
            ProceduralInteriorSettings settings = InteriorManager.Settings;

            if (!settings) return Vector3.zero;

            Vector3 worldPoint = _span.A;
            
            if (bCenterH)
            {
                worldPoint.x += (x * settings.SampleDimension.x) + (settings.SampleDimension.x / 2);
                worldPoint.z += (z * settings.SampleDimension.x) + (settings.SampleDimension.x / 2);
            }
            else
            {
                worldPoint.x += (x * settings.SampleDimension.x);
                worldPoint.z += (z * settings.SampleDimension.x);
            }

            if (bCenterV)
                worldPoint.y += (settings.SampleDimension.y / 2);

            return worldPoint;
        }

        public void SeedInterior(int inRoomSeed, int inFurnishingSeed)
        {
            #if UNITY_EDITOR
                if (!_applySeed)
                {
                    _debugRoomSeed = inRoomSeed;
                    _debugFurnishingSeed = inFurnishingSeed;
                }

                
            #endif
            
            _samplingRandom = new System.Random(_debugRoomSeed);
            _furnishingRandom = new System.Random(_debugFurnishingSeed);
        }

        public void SetTheme(InteriorTheme inTheme)
        {
            _theme = inTheme;
        }
        
        public void Clear()
        {
            // clear room
            _rooms.Clear();
            _borders.Clear();
        }
        
#region editor_only_code
    #if UNITY_EDITOR
        [ContextMenu("Debug Gen")]
        public void DebugGenerate()
        {
            InteriorObjectPool.Clear();
            
            Stopwatch stopwatch = new Stopwatch();

            stopwatch.Start();

            // !applySeed means that we want to reseed
            InteriorManager.SampleInterior(this);

            float sampling = stopwatch.ElapsedMilliseconds;
            
            RoomFurnisher.SampleInterior(this, _debugTheme);
            float furnished = stopwatch.ElapsedMilliseconds - sampling;
            
            if(_spawnStructures)
                InteriorObjectPool.SpawnInteriorStructures(this);

            float structure = stopwatch.ElapsedMilliseconds - furnished;
            
            if(_spawnFurnishing)
                InteriorObjectPool.RunSpawnJob();

            float deco = stopwatch.ElapsedMilliseconds - structure;

            stopwatch.Stop();

            Debug.Log($"Grid Size {_grid.Length} | Sampling completed in {sampling} ms | Furnishing sampling completed in {furnished} | Structures spawned in {structure} ms | Furnishing spawned in {deco}");
        }
        
        private void OnDrawGizmos()
        {
            if (_areas == null) return;

            ProceduralInteriorSettings settings = InteriorManager.Settings;

            if (!settings || (_grid?.Length ?? 0) == 0 ||
                _areas.Splines.Count == 0 || _splineToDebug < 0 ||
                _splineToDebug >= _areas.Splines.Count) return;
            
            if(_drawSamples)
                DrawSamples(settings);

            if(_drawFloor || _drawSideSamples || _drawWall || _drawReserved)
                DrawRoomDebug(settings);
        }

        private void DrawSamples(ProceduralInteriorSettings settings)
        {
            if (!settings) return;
            
            Vector3 size = new Vector3(settings.SampleDimension.x - 0.1f, 0.0f, settings.SampleDimension.x - 0.1f);
            
            int maxX = _grid.GetLength(0);
            int maxY = _grid.GetLength(1);

            for (int x = 0; x < maxX; x++)
            {
                for (int y = 0; y < maxY; y++)
                {
                    Sample sample = _grid[x, y];
                    
                    if(sample == null) continue;
                    
                    Gizmos.color = Sample.GetSampleFlagsColor(sample.Flags);

                    Vector3 center = GridPointToWorldPoint(x, y);
                    Gizmos.DrawCube(center, size);
                }
            }
        }

        private void DrawRoomDebug(ProceduralInteriorSettings settings)
        {
            if (!settings) return;
            
            foreach (Room room in _rooms)
            {
                Gizmos.color = room.debugColor;
                
                if(_drawFloor)
                    foreach (RoomSpace roomSpace in room.Spaces)
                    {
                        GridSpan space = roomSpace.Span;
                        Vector3 startPoint = GridPointToWorldPoint(space.Min);
                        Vector3 endPoint   = GridPointToWorldPoint(space.Max);
                        Vector3 center     = (startPoint + endPoint) / 2;

                        Vector2Int dimension = space.GetDimension();
                        Vector3 size = new Vector3((settings.SampleDimension.x * dimension.x) - 0.1f, 0.0f, (settings.SampleDimension.x * dimension.y) - 0.1f);

                        Gizmos.DrawCube(center, size);
                    }

                if (_drawSideSamples)
                {
                    Gizmos.color = room.debugColor;
                    foreach (var space in room.Spaces)
                    {
                        foreach (SpaceWallInfo info in space.WallSamples)
                        {
                            foreach (var sample in info.Samples)
                            {
                                Vector3 point = GridPointToWorldPoint(sample);
                                Vector3 size = new Vector3(settings.SampleDimension.x * 0.75f, 0.2f, settings.SampleDimension.x * 0.75f);
                                
                                Gizmos.DrawWireCube(point, size);
                            }
                        }
                    }
                }


                if (_drawWall || _drawSideSamples)
                    foreach (Wall wall in room.Walls)
                    {
                        Gizmos.color = wall.IsDoor ? Color.green : Color.white;

                        if (_drawWall)
                        {
                            Vector3 size = wall.End - wall.Start;
                            Vector3 sizeNormal = size.normalized;

                            float x = Mathf.Abs(size.x) - (sizeNormal.x * 0.075f) + (sizeNormal.z * 0.05f);
                            float y = 3.0f;
                            float z = Mathf.Abs(size.z) - (sizeNormal.z * 0.075f) + (sizeNormal.x * 0.05f);

                            Vector3 wallNormal = new Vector3(wall.Normal.x, 0.0f, wall.Normal.y);
                            
                            Vector3 center = wall.Start + wall.End;
                            center.x /= 2;
                            center.y += 1.5f;
                            center.z /= 2;
                            center += (wallNormal * 0.1f);

                            Gizmos.DrawCube(center, new Vector3(x, y, z));
                        }

                        /*if (_drawSideSamples)
                        {
                            Gizmos.color = room.debugColor;
                            foreach (var sample in wall.Samples)
                            {
                                Vector3 point = GridPointToWorldPoint(sample);
                                Vector3 size = new Vector3(settings.SampleDimension.x - 0.35f, 0.2f, settings.SampleDimension.x - 0.35f);
                                
                                Gizmos.DrawCube(point, size);
                            }
                        }*/
                    }
                
                if(_drawReserved)
                    foreach (Vector2Int reserved in room.Reserved)
                    {
                        Sample sample = _grid[reserved.x, reserved.y];
                        if(sample == null) continue;
                        
                        Vector3 point = GridPointToWorldPoint(reserved);
                        Vector3 size = new Vector3(settings.SampleDimension.x - 0.35f, 0.2f, settings.SampleDimension.x - 0.35f);

                        Gizmos.color = sample.IsFlagSet(SampleFlags.RESERVED) ? Color.green : Color.red;
                        Gizmos.DrawCube(point, size);
                        Gizmos.color = room.debugColor;
                        Gizmos.DrawSphere(point, 0.4f);
                    }
            }
        }

        private void OnValidate()
        {
            if (!Guid.TryParse(_assetID, out Guid test))
            {
                Debug.Log($"{gameObject.name} Invalid Asset ID, assigning new ID");
                _assetID = Guid.NewGuid().ToString();
            }
        }
    #endif
#endregion
    }
}