using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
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
        private readonly string _directory;
        private readonly Func<ProgressSnapshot, bool> _isValid;
        private byte[] _validatedV2;
        private byte[] _comparisonBuffer;

        public const string FileName = "progress.json";
        public string SavePath { get; }

        public ProgressStore() : this(Application.persistentDataPath)
        {
        }

        public ProgressStore(string directory, Func<ProgressSnapshot, bool> isValid = null)
        {
            if (string.IsNullOrWhiteSpace(directory))
                throw new ArgumentException("A save directory is required.", nameof(directory));

            _directory = Path.GetFullPath(directory);
            _isValid = isValid;
            SavePath = Path.Combine(_directory, FileName);
        }

        public ProgressLoadStatus Load(out ProgressSnapshot snapshot)
        {
            lock (FileLock)
                return ReadSnapshot(out snapshot, out _);
        }

        public bool TryStartNewGame(ProgressSnapshot starting, Func<ProgressSnapshot, bool> isValid,
            Func<ProgressSnapshot, bool> hasProgress, bool confirmed)
        {
            if (isValid == null)
                throw new ArgumentNullException(nameof(isValid));
            if (hasProgress == null)
                throw new ArgumentNullException(nameof(hasProgress));

            lock (FileLock)
            {
                if (starting == null || !isValid(starting) || (_isValid != null && !_isValid(starting)))
                    throw new InvalidOperationException("Invalid starting campaign.");

                var status = ReadSnapshot(out var current, out _);
                if (status == ProgressLoadStatus.Missing)
                    return true;
                if (status != ProgressLoadStatus.Loaded || !isValid(current))
                    throw new InvalidOperationException("Progress needs recovery before starting a new game.");
                if (!confirmed && hasProgress(current))
                    return false;

                // An explicit reset replaces the slot without creating a migration backup.
                byte[] data = Utf8.GetBytes(ProgressJson.Write(starting));
                WriteAtomically(data, SavePath);
                _validatedV2 = data;
                return true;
            }
        }

        public void Save(ProgressSnapshot snapshot)
        {
            if (snapshot == null)
                throw new ArgumentNullException(nameof(snapshot));
            if (_isValid != null && !_isValid(snapshot))
                throw new ArgumentException("Cannot save invalid campaign progress.", nameof(snapshot));

            byte[] data = Utf8.GetBytes(ProgressJson.Write(snapshot));
            lock (FileLock)
            {
                var status = ReadSnapshot(out _, out byte[] legacy, validateOnly: true);
                if (status == ProgressLoadStatus.UnsupportedVersion || status == ProgressLoadStatus.Corrupt)
                    throw new InvalidOperationException($"Progress needs recovery before saving ({status}).");

                Directory.CreateDirectory(_directory);
                string backupPath = Path.Combine(_directory, "progress.v1.bak");
                if (legacy != null && !File.Exists(backupPath))
                    WriteAtomically(legacy, backupPath);

                WriteAtomically(data, SavePath);
                _validatedV2 = data;
            }
        }

        private void WriteAtomically(byte[] data, string destination)
        {
            string tempPath = Path.Combine(_directory, $"{FileName}.{Guid.NewGuid():N}.tmp");
            try
            {
                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(data, 0, data.Length);
                    stream.Flush(flushToDisk: true);
                }

                Commit(tempPath, destination);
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

        private ProgressLoadStatus ReadSnapshot(out ProgressSnapshot snapshot, out byte[] legacy,
            bool validateOnly = false)
        {
            snapshot = null;
            legacy = null;
            try
            {
                if (validateOnly && _validatedV2 != null && MatchesValidatedSave())
                    return ProgressLoadStatus.Loaded;

                byte[] bytes = File.ReadAllBytes(SavePath);
                var status = ProgressJson.Read(Utf8.GetString(bytes), out snapshot, out int version);
                if (status == ProgressLoadStatus.Loaded && _isValid != null && !_isValid(snapshot))
                {
                    snapshot = null;
                    return ProgressLoadStatus.Corrupt;
                }
                if (status == ProgressLoadStatus.Loaded)
                {
                    if (version == 1)
                        legacy = bytes;
                    else
                        _validatedV2 = bytes;
                }
                return status;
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

        // File length and timestamps alone cannot detect an externally replaced save.
        private bool MatchesValidatedSave()
        {
            using var stream = new FileStream(SavePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1);
            if (stream.Length != _validatedV2.Length)
                return false;

            _comparisonBuffer ??= new byte[4096];
            int offset = 0;
            while (offset < _validatedV2.Length)
            {
                int count = stream.Read(_comparisonBuffer, 0,
                    Math.Min(_comparisonBuffer.Length, _validatedV2.Length - offset));
                if (count == 0 || !_comparisonBuffer.AsSpan(0, count).SequenceEqual(_validatedV2.AsSpan(offset, count)))
                    return false;
                offset += count;
            }
            return stream.Length == offset;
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
