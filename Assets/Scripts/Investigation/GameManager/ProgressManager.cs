using System;
using System.Collections.Generic;
using UnityEngine;

namespace Investigation
{
    /// <summary>Owns persisted Investigation progress independently of the scene coordinator.</summary>
    public sealed class ProgressManager
    {
        private readonly SaveManager saveManager;
        private readonly Func<object, object> normalize;
        private readonly Dictionary<string, object> values = new Dictionary<string, object>();
        private const string PositionsKey = "positions";
        private const string MapPartKey = "currentMapPart";
        public bool IsLoaded { get; private set; }

        public ProgressManager(SaveManager saveManager, Func<object, object> normalize)
        {
            this.saveManager = saveManager;
            this.normalize = normalize;
        }

        public void Load()
        {
            if (saveManager != null && saveManager.TryLoadData("progress", out Dictionary<string, object> loaded) &&
                saveManager.TryLoadData("general", out object _))
            {
                values.Clear();
                var normalized = normalize(loaded ?? new Dictionary<string, object>()) as Dictionary<string, object>;
                if (normalized != null)
                    foreach (var pair in normalized) values[pair.Key] = pair.Value;
            }
            IsLoaded = true;
        }

        public void Add(string key, object value, bool overwrite = true)
        {
            value = normalize(value);
            if (!values.ContainsKey(key)) values.Add(key, value);
            else if (overwrite) values[key] = value;
            else if (values[key] is List<object> current && value is List<object> incoming) current.AddRange(incoming);
            else
            {
                Debug.LogWarning("[ProgressManager] Cannot add a non-list value to the existing key: " + key);
                return;
            }
            Save();
        }

        public bool TryGet(string key, out object value) => values.TryGetValue(key, out value);
        public void Save() { if (saveManager != null) saveManager.SaveData("progress", data: values); }
        public void Clear() => values.Clear();

        public bool TryLoadMapPart(out string mapPartID)
        {
            mapPartID = values.TryGetValue(MapPartKey, out object value) ? value as string : null;
            return !string.IsNullOrWhiteSpace(mapPartID);
        }

        public void SavePlayerLocation(string mapPartID, Vector3 position)
        {
            if (string.IsNullOrWhiteSpace(mapPartID)) return;
            values[MapPartKey] = mapPartID;
            SavePosition("Player", position);
        }

        public void SavePosition(string characterID, Vector3 position)
        {
            Dictionary<string, object> positions;
            if (TryGet(PositionsKey, out object existing) && existing is Dictionary<string, object> storedPositions)
                positions = storedPositions;
            else
                positions = new Dictionary<string, object>();
            positions[characterID] = new Dictionary<string, object>
            {
                { "x", position.x }, { "y", position.y }, { "z", position.z }
            };
            Add(PositionsKey, positions);
        }

        public bool TryLoadPosition(string characterID, out Vector3 position)
        {
            position = Vector3.zero;
            if (!TryGet(PositionsKey, out object data) || !(data is Dictionary<string, object> positions) ||
                !positions.TryGetValue(characterID, out object characterData) || !(characterData is Dictionary<string, object> pos)) return false;
            try
            {
                position = new Vector3(Convert.ToSingle(pos["x"]), Convert.ToSingle(pos["y"]), Convert.ToSingle(pos["z"]));
                return true;
            }
            catch { return false; }
        }
    }
}
