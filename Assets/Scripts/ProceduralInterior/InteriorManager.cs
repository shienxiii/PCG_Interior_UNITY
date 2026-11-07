using System;
using System.Collections.Generic;
using ProceduralInterior;
using ProceduralInterior.FunctionLib;
using ProceduralInterior.Types;
using UnityEngine;

namespace ProceduralInterior
{
    public class InteriorManager : MonoBehaviour
    {
        private static InteriorManager _instance = null;
        private static ProceduralInteriorSettings _settings = null;
        private Dictionary<System.Guid, int> _interiorIndex;
        private static System.Random _random = null;
        private static SerializableDictionary<Interior, int> _interiorMap;

        public static InteriorManager Instance => _instance;
        public static ProceduralInteriorSettings Settings => _settings;

        private void Awake()
        {
            Initialize();
        }

        private void OnValidate()
        {
            Initialize();
        }

        [ContextMenu("Debug Spawn")]
        private void DebugSpawn()
        {
            Initialize();
            
            SpawnLevel();
        }

        [ContextMenu("Initialize")]
        private void Initialize()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            _settings = ProceduralInteriorSettings.TryGetSettings();
            ReSeed();
            CacheInteriorSettingsIndex();
        }

        [ContextMenu("Spawn Level")]
        public void SpawnLevel()
        {
            if (!Settings || _random == null) return;
            
            List<InteriorSettings> options = Settings.Interior;
            
            if (options == null || options.Count == 0) return;
            
            // Spawning single interior for now
            InteriorSettings option = SamplerHelperFunctions.GetRandomElement(options, _random);
            Interior prefab = option.Prefabs;

            if (!prefab) return;

            Interior newInterior = InteriorSpawner.SpawnInterior(prefab, _random, Vector3.zero);
            SampleInterior(newInterior);
            InteriorSpawner.SpawnStructures(newInterior);
        }

        // Sample everything from the interior to furniture placements
        public static void SampleInterior(Interior interior)
        {
            if (interior == null || _random == null || !Settings) return;
            
            // seed the interior here
            interior.SeedInterior(_random.Next(), _random.Next());
            
            List<Vector2Int> validSamples = interior.InitializeGrid(Settings);
            
            if (validSamples == null) return;
            
            // With the grid sampled, now we want to sample for rooms
            RoomSampler.GenerateRooms(interior, validSamples);
            RoomSampler.SampleBorder(interior);
            RoomSampler.SampleDoor(interior);

            for (int i = 0; i < interior.Rooms.Count; i++)
                WallSampler.GenerateWallForRoom(interior, i);
            
        }
        
        // Sample everything from the interior to furniture placements
        public static void DebugSampleInterior(Interior interior, bool reseed)
        {
            if (interior == null || _random == null || !Settings) return;
            
            // seed the interior here
            if(reseed)
                interior.SeedInterior(_random.Next(), _random.Next());
            
            List<Vector2Int> validSamples = interior.InitializeGrid(Settings);

            if (validSamples == null) return;
            
            // With the grid sampled, now we want to sample for rooms
            RoomSampler.GenerateRooms(interior, validSamples);
            RoomSampler.SampleBorder(interior);
            RoomSampler.SampleDoor(interior);

            for (int i = 0; i < interior.Rooms.Count; i++)
                WallSampler.GenerateWallForRoom(interior, i);
        }

        private void ReSeed()
        {
            int seed = unchecked((int)DateTime.Now.Ticks);
            _random = new System.Random(seed);
        }

        public static InteriorSettings GetInteriorSettingsFor(System.Guid inAssetID)
        {
            return ProceduralInteriorSettings.TryGetInteriorSettings(Instance._interiorIndex[inAssetID]);
        }

        private void CacheInteriorSettingsIndex()
        {
            // We want to cache the Interior assets to the index that corresponds to InteriorSettings._settings
            if(!_settings)
                _settings = ProceduralInteriorSettings.TryGetSettings();

            if (_interiorIndex == null)
                _interiorIndex = new Dictionary<Guid, int>();
            else
                _interiorIndex.Clear();

            List<InteriorSettings> intSettings = _settings.Interior;

            for (int i = 0; i < intSettings.Count; i++)
                _interiorIndex.Add(intSettings[i].Prefabs.AssetID, i);
        }
    }
}