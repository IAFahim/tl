using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

namespace Tl.Unity.Editor
{
    [Serializable]
    public struct TlParamSetting
    {
        public string Name;
        public global::Tl.ParamType Type;
    }

    [FilePath("ProjectSettings/TlSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class TlProjectSettings : ScriptableSingleton<TlProjectSettings>
    {
        public const int DefaultTicksPerSecond = 60;
        public const int ChannelCount = 15;
        internal const string TickRateHelp = "By default Tl bakes and exports at 60 ticks per second. Tl Director converts Playable Director time to ticks at the project rate. SubScenes advance one tick per ECS fixed step. At the default rate, a 50 Hz step plays at 0.83x speed. Enter 1 to 1,000 gameplay ticks per second. Match FixedStepSimulationSystemGroup.Timestep to 1 / this rate. Timeline display frames are independent.";

        [InitializeOnLoadMethod]
        static void InstallClock() => TlPreviewHook.AuthoringRate = instance.TicksPerSecond;

        static void UpdateTimelines(uint rate)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:TimelineAsset", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var contents = AssetDatabase.LoadAllAssetsAtPath(path);
                var wasDirty = Array.Exists(contents, item => item != null && EditorUtility.IsDirty(item));
                UnityEngine.Object changed = null;
                foreach (var asset in contents)
                {
                    if (asset is TlTrack track && track.bakedRate != rate)
                        track.bakedRate = rate;
                    else if (asset is TlMarker marker && marker.bakedRate != rate)
                        marker.bakedRate = rate;
                    else
                        continue;
                    EditorUtility.SetDirty(asset);
                    changed = asset;
                }
                if (changed != null && !wasDirty)
                    AssetDatabase.SaveAssetIfDirty(changed);
            }
            TlPreviewHook.AuthoringRate = rate;
        }

        [SerializeField] int _ticksPerSecond = DefaultTicksPerSecond;
        [SerializeField] string[] _channelNames = new string[0];
        [SerializeField] TlParamSetting[] _params = new TlParamSetting[0];

        public IReadOnlyList<TlParamSetting> Params => _params ?? Array.Empty<TlParamSetting>();

        void OnEnable()
        {
            Undo.undoRedoPerformed -= SaveAfterUndo;
            Undo.undoRedoPerformed += SaveAfterUndo;
        }

        void OnDisable() => Undo.undoRedoPerformed -= SaveAfterUndo;

        void SaveAfterUndo()
        {
            Save(true);
            if (TlPreviewHook.AuthoringRate != TicksPerSecond)
                UpdateTimelines(TicksPerSecond);
        }

        public bool TryParamType(string name, out global::Tl.ParamType type)
        {
            foreach (var param in Params)
                if (param.Name == name)
                {
                    type = param.Type;
                    return true;
                }
            type = global::Tl.ParamType.Float;
            return false;
        }

        public static string ParamNameProblem(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "A param needs a name.";
            if (System.Text.Encoding.UTF8.GetByteCount(name) > 60)
                return "Param names are at most 60 bytes.";
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                var ok = c == '_' || (c >= 'a' && c <= 'z') || (i > 0 && c >= '0' && c <= '9');
                if (!ok)
                    return "Param names use a to z, 0 to 9 and _, and start with a letter or _ (like jump_height).";
            }
            return null;
        }

        public bool TryAddParam(string name, global::Tl.ParamType type, out string error)
        {
            name = name?.Trim();
            error = ParamNameProblem(name);
            if (error != null)
                return false;
            if (TryParamType(name, out _))
            {
                error = "There is already a param called " + name + ".";
                return false;
            }
            AddParams(new[] { new TlParamSetting { Name = name, Type = type } }, "Add param " + name);
            return true;
        }

        internal void AddParams(IReadOnlyList<TlParamSetting> added, string undo)
        {
            if (added.Count == 0)
                return;
            Undo.RegisterCompleteObjectUndo(this, undo);
            var grown = new List<TlParamSetting>(Params);
            grown.AddRange(added);
            grown.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            _params = grown.ToArray();
            Save(true);
        }

        public void SetParamType(string name, global::Tl.ParamType type)
        {
            for (var i = 0; i < Params.Count; i++)
                if (_params[i].Name == name && _params[i].Type != type)
                {
                    Undo.RecordObject(this, "Change param " + name);
                    _params[i].Type = type;
                    Save(true);
                }
        }

        public void RemoveParam(string name)
        {
            var kept = new List<TlParamSetting>();
            foreach (var param in Params)
                if (param.Name != name)
                    kept.Add(param);
            if (kept.Count == Params.Count)
                return;
            Undo.RecordObject(this, "Remove param " + name);
            _params = kept.ToArray();
            Save(true);
        }

        public uint TicksPerSecond => (uint)_ticksPerSecond;

        public void SetTicksPerSecond(int value)
        {
            if (value < 1 || value > 1000)
                throw new ArgumentOutOfRangeException(nameof(value), "Enter a tick rate from 1 to 1,000.");
            if (value == _ticksPerSecond)
                return;
            Undo.RegisterCompleteObjectUndo(this, "Change Tl ticks per second");
            _ticksPerSecond = value;
            SaveAfterUndo();
        }

        public string ChannelName(int channel)
        {
            if (channel < 1 || channel > ChannelCount)
                return string.Empty;
            var custom = _channelNames != null && channel <= _channelNames.Length ? _channelNames[channel - 1] : null;
            return string.IsNullOrWhiteSpace(custom) ? channel.ToString(CultureInfo.InvariantCulture) : custom.Trim();
        }

        public bool HasCustomChannelName(int channel) => ChannelName(channel) != channel.ToString(CultureInfo.InvariantCulture);

        public bool TrySetChannelName(int channel, string name, out string error)
        {
            error = null;
            if (channel < 1 || channel > ChannelCount)
            {
                error = "Channels are numbered 1 to " + ChannelCount + ".";
                return false;
            }
            var wanted = string.IsNullOrWhiteSpace(name) ? channel.ToString(CultureInfo.InvariantCulture) : name.Trim();
            for (var other = 1; other <= ChannelCount; other++)
                if (other != channel && ChannelName(other) == wanted)
                {
                    error = "Channel " + other + " is already called " + wanted + ".";
                    return false;
                }
            if (_channelNames == null || _channelNames.Length < ChannelCount)
            {
                var grown = new string[ChannelCount];
                if (_channelNames != null)
                    System.Array.Copy(_channelNames, grown, _channelNames.Length);
                _channelNames = grown;
            }
            _channelNames[channel - 1] = wanted == channel.ToString(CultureInfo.InvariantCulture) ? string.Empty : wanted;
            Save(true);
            return true;
        }

        public void ResetChannelNames()
        {
            _channelNames = new string[0];
            Save(true);
        }
    }
}
