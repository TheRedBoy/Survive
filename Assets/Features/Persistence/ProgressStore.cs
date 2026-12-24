using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Survive.Persistence
{
    public enum ProgressLoadStatus
    {
        Loaded,
        Missing,
        Corrupt,
        UnsupportedVersion
    }

    public sealed class ProgressStore
    {
        private static readonly object FileLock = new object();
        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private static readonly JsonLoadSettings LoadSettings =
            new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };
        private readonly string _directory;

        public const string FileName = "progress.json";
        public string SavePath { get; }

        public ProgressStore() : this(Application.persistentDataPath)
        {
        }

        public ProgressStore(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
                throw new ArgumentException("A save directory is required.", nameof(directory));

            _directory = Path.GetFullPath(directory);
            SavePath = Path.Combine(_directory, FileName);
        }

        public ProgressLoadStatus Load(out ProgressSnapshot snapshot)
        {
            lock (FileLock)
                return ReadSnapshot(out snapshot);
        }

        public void Save(ProgressSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));

            var json = new JObject
            {
                ["_version"] = snapshot.Version,
                ["_walletBalance"] = snapshot.WalletBalance,
                ["_currentWave"] = snapshot.CurrentWave,
                ["_clearedRoomIds"] = new JArray(snapshot.ClearedRoomIds),
                ["_hasBarbedWire"] = snapshot.HasBarbedWire,
                ["_hasHiredFloor2Defender"] = snapshot.HasHiredFloor2Defender,
                ["_isFloor2DefenderAssigned"] = snapshot.IsFloor2DefenderAssigned
            };
            byte[] data = Utf8.GetBytes(json.ToString(Formatting.None));
            lock (FileLock)
            {
                if (ReadSnapshot(out _) == ProgressLoadStatus.UnsupportedVersion)
                    throw new InvalidOperationException("The existing progress file uses an unsupported version.");

                Directory.CreateDirectory(_directory);
                string tempPath = Path.Combine(_directory, $"{FileName}.{Guid.NewGuid():N}.tmp");
                try
                {
                    using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        stream.Write(data, 0, data.Length);
                        stream.Flush(flushToDisk: true);
                    }

                    Commit(tempPath, SavePath);
                }
                finally
                {
                    // A cleanup error should preserve the original write or commit error.
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            }
        }

        private ProgressLoadStatus ReadSnapshot(out ProgressSnapshot snapshot)
        {
            snapshot = null;
            try
            {
                string json = Utf8.GetString(File.ReadAllBytes(SavePath));
                using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
                JObject record = JObject.Load(reader, LoadSettings);
                if (reader.Read() || !TryReadInt(record["_version"], out int version) || version < 1)
                    return ProgressLoadStatus.Corrupt;

                if (version != ProgressSnapshot.CurrentVersion)
                    return ProgressLoadStatus.UnsupportedVersion;

                JToken barbedWire = record["_hasBarbedWire"];
                JToken hiredDefender = record["_hasHiredFloor2Defender"];
                JToken assignedDefender = record["_isFloor2DefenderAssigned"];
                if (!TryReadInt(record["_walletBalance"], out int walletBalance)
                    || !TryReadInt(record["_currentWave"], out int currentWave)
                    || !(record["_clearedRoomIds"] is JArray roomIds)
                    || roomIds.Any(roomId => roomId.Type != JTokenType.String)
                    || (barbedWire != null && barbedWire.Type != JTokenType.Boolean)
                    || (hiredDefender != null && hiredDefender.Type != JTokenType.Boolean)
                    || (assignedDefender != null && assignedDefender.Type != JTokenType.Boolean))
                    return ProgressLoadStatus.Corrupt;

                snapshot = new ProgressSnapshot(walletBalance, currentWave, roomIds.Values<string>(),
                    barbedWire?.Value<bool>() ?? false, hiredDefender?.Value<bool>() ?? false,
                    assignedDefender?.Value<bool>() ?? false);
                return ProgressLoadStatus.Loaded;
            }
            catch (FileNotFoundException)
            {
                return ProgressLoadStatus.Missing;
            }
            catch (DirectoryNotFoundException)
            {
                return ProgressLoadStatus.Missing;
            }
            catch (Exception exception) when (exception is JsonException || exception is ArgumentException)
            {
                // Invalid UTF-8 or JSON.
                return ProgressLoadStatus.Corrupt;
            }
        }

        private static bool TryReadInt(JToken token, out int value)
        {
            value = 0;
            return token?.Type == JTokenType.Integer && int.TryParse(token.ToString(Formatting.None), out value);
        }

        private static void Commit(string tempPath, string savePath)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Android's POSIX rename atomically publishes the flushed file in the same directory.
            if (Rename(tempPath, savePath) != 0)
                throw new IOException($"Could not commit progress (errno {Marshal.GetLastWin32Error()}).");
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            // Same-volume rename with replacement. Copy-and-delete fallback is disabled.
            const int replaceExisting = 0x1;
            if (!MoveFileEx(tempPath, savePath, replaceExisting))
                throw new IOException($"Could not commit progress (Win32 error {Marshal.GetLastWin32Error()}).");
#else
            if (File.Exists(savePath))
                File.Replace(tempPath, savePath, null);
            else
                File.Move(tempPath, savePath);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        [DllImport("libc.so", EntryPoint = "rename", SetLastError = true)]
        private static extern int Rename(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string oldPath,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string newPath);
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode, ExactSpelling = true,
            SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MoveFileEx(string existingPath, string newPath, int flags);
#endif
    }
}
