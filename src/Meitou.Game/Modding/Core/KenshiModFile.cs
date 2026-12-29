using System;
using System.Collections;
using System.Collections.Generic;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Meitou.Game.Modding.Extensions;

namespace Meitou.Game.Modding.Core;

/// <summary>
/// A compressed package owned by one code mod.
/// </summary>
public class KenshiModFile : IEnumerable<KenshiModFile.FileEntry>
{
    /// <summary>
    /// One file in a <see cref="KenshiModFile"/> table.
    /// </summary>
    public class FileEntry
    {
        /// <summary>
        /// The slash-normalized path inside the package.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The absolute offset of the stored bytes in the package.
        /// </summary>
        public int Offset { get; internal set; }

        /// <summary>
        /// The uncompressed length of the file.
        /// </summary>
        public int Length { get; }

        /// <summary>
        /// The number of bytes stored in the package.
        /// </summary>
        public int CompressedLength { get; }

        /// <summary>
        /// The stored bytes while a file is being built or has been cached.
        /// </summary>
        internal byte[]? CachedBytes;

        /// <summary>
        /// Creates an entry from its table values.
        /// </summary>
        internal FileEntry(string name, int offset, int length, int compressedLength, byte[]? cachedBytes = null)
        {
            Name = name;

            Offset = offset;

            Length = length;

            CompressedLength = compressedLength;

            CachedBytes = cachedBytes;
        }

        /// <summary>
        /// Whether the stored bytes are a Deflate stream.
        /// </summary>
        public bool IsCompressed => Length != CompressedLength;
    }

    /// <summary>
    /// Calls <see cref="Close"/> once for an <see cref="Open"/> lease.
    /// </summary>
    private sealed class DisposeWrapper(Action dispose) : IDisposable
    {
        /// <summary>
        /// The close callback of the file that granted the lease.
        /// </summary>
        private readonly Action _dispose = dispose;

        /// <summary>
        /// Releases the lease.
        /// </summary>
        public void Dispose() => _dispose();
    }

    /// <summary>
    /// Files at or below this size are stored without compression.
    /// </summary>
    public const uint MIN_COMPRESS_SIZE = 1 << 10;//1KB

    /// <summary>
    /// The largest stored entry loaded by <see cref="CacheFiles"/>.
    /// </summary>
    public const uint MAX_CACHE_SIZE = 1 << 17;//128KB

    /// <summary>
    /// Compression must save at least ten percent of the original bytes.
    /// </summary>
    public const float COMPRESSION_TRADEOFF = 0.9f;

    /// <summary>
    /// The ASCII header of a Kenshi mod package.
    /// </summary>
    private const string Magic = "KMOD";

    /// <summary>
    /// The only package layout understood by this reader.
    /// </summary>
    private const int CurrentFormatVersion = 1;

    /// <summary>
    /// The SHA-256 digest length stored in the header.
    /// </summary>
    private const int HashLength = 32;

    /// <summary>
    /// The absolute path of the package.
    /// </summary>
    public readonly string Path;

    /// <summary>
    /// The stable package name read from or written to the header.
    /// </summary>
    public string? Name;

    /// <summary>
    /// The package version read from or written to the header.
    /// </summary>
    public Version? Version;

    /// <summary>
    /// The archive currently leased by <see cref="Open"/>.
    /// </summary>
    private FileStream? _fileStream;

    /// <summary>
    /// Entries by their slash-normalized name.
    /// </summary>
    private IDictionary<string, FileEntry> _files = new Dictionary<string, FileEntry>(StringComparer.Ordinal);

    /// <summary>
    /// The entry array used for enumeration and offsets.
    /// </summary>
    private FileEntry[]? _entries;

    /// <summary>
    /// The number of outstanding <see cref="Open"/> leases.
    /// </summary>
    private int _openCounter;

    /// <summary>
    /// The entry stream shared by callers that do not request a private file handle.
    /// </summary>
    private EntryReadStream? _sharedEntryReadStream;

    /// <summary>
    /// The private entry streams reading directly from the package path.
    /// </summary>
    private readonly List<EntryReadStream> _independentEntryReadStream = [];

    /// <summary>
    /// Guards the open counter and the list of independent streams.
    /// </summary>
    private readonly object _openLock = new();

    /// <summary>
    /// The format version of the opened package.
    /// </summary>
    private int _formatVersion;

    /// <summary>
    /// The SHA-256 of the payload covered by the header digest.
    /// </summary>
    private byte[] _hash = [];

    /// <summary>
    /// The absolute offset where the hashed payload begins.
    /// </summary>
    private long _hashStartPos;

    /// <summary>
    /// Creates a package descriptor; use <see cref="Open"/> for an existing file and add files before <see cref="Save"/> for a new one.
    /// </summary>
    public KenshiModFile(string path, string? name = null, Version? version = null)
    {
        Path = path;

        Name = name;

        Version = version;
    }

    /// <summary>
    /// Normalizes an entry path and rejects absolute paths and parent traversal.
    /// </summary>
    private static string Sanitize(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("An entry name is required.", nameof(path));

        string normalized = path.Replace('\\', '/');

        if (normalized[0] == '/' || normalized.Contains('\0'))
            throw new ArgumentException($"Invalid entry name: '{path}'.", nameof(path));

        foreach (string segment in normalized.Split('/'))
            if (segment.Length == 0 || segment == "." || segment == "..")
                throw new ArgumentException($"Invalid entry name: '{path}'.", nameof(path));

        return normalized;
    }

    /// <summary>
    /// Whether a file name benefits from compression.
    /// </summary>
    private static bool ShouldCompress(string fileName) =>
        !fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) &&
        !fileName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) &&
        !fileName.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The current entries in insertion order.
    /// </summary>
    private FileEntry[] Entries => _entries ??= [.. _files.Values];

    /// <summary>
    /// The number of files in the package.
    /// </summary>
    public int Count => Entries.Length;

    /// <summary>
    /// The entry names in package order.
    /// </summary>
    public List<string> GetFileNames() => [.. Entries.Select(entry => entry.Name)];

    /// <summary>
    /// Opens a stream over an entry, optionally using a separate file handle.
    /// </summary>
    public Stream GetStream(FileEntry entry, bool newFileStream = false)
    {
        ArgumentNullException.ThrowIfNull(entry);

        Stream stream;

        if (entry.CachedBytes != null)
            stream = entry.CachedBytes.ToMemoryStream();
        else if (_fileStream == null)
            throw new IOException($"File not open: {Path}");
        else if (newFileStream)
        {
            var ers = new EntryReadStream(this, entry, File.OpenRead(Path), false);

            lock (_independentEntryReadStream)
                _independentEntryReadStream.Add(ers);

            stream = ers;
        }
        else stream = _sharedEntryReadStream != null
            ? throw new IOException($"Previous entry read stream not closed: {_sharedEntryReadStream.Name}")
            : (Stream)(_sharedEntryReadStream = new EntryReadStream(this, entry, _fileStream, true));

        if (entry.IsCompressed)
            stream = new DeflateStream(stream, CompressionMode.Decompress);

        return stream;
    }

    /// <summary>
    /// Opens a stream over a named entry.
    /// </summary>
    public Stream GetStream(string fileName, bool newFileStream = false)
    {
        return !_files.TryGetValue(Sanitize(fileName), out var entry)
            ? throw new KeyNotFoundException(fileName)
            : GetStream(entry, newFileStream);
    }

    /// <summary>
    /// Reads and decompresses one entry.
    /// </summary>
    public byte[] GetBytes(FileEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.CachedBytes != null && !entry.IsCompressed)
            return entry.CachedBytes;

        using var stream = GetStream(entry);

        return stream.ReadBytes(entry.Length);
    }

    /// <summary>
    /// Reads and decompresses an entry by name; null when it is absent.
    /// </summary>
    public byte[]? GetBytes(string fileName) => _files.TryGetValue(Sanitize(fileName), out var entry) ? GetBytes(entry) : null;

    /// <summary>
    /// Adds or replaces an entry while the package is being built.
    /// </summary>
    public void AddFile(string fileName, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        fileName = Sanitize(fileName);

        var size = data.Length;

        if (size > MIN_COMPRESS_SIZE && ShouldCompress(fileName))
        {
            using var ms = new MemoryStream(data.Length);

            using (var ds = new DeflateStream(ms, CompressionMode.Compress, leaveOpen: true))
                ds.Write(data, 0, data.Length);

            var compressed = ms.ToArray();

            if (compressed.Length < size * COMPRESSION_TRADEOFF)
                data = compressed;
        }

        lock (_files)
        {
            _files[fileName] = new FileEntry(fileName, -1, size, data.Length, data);

            _entries = null;
        }
    }

    /// <summary>
    /// Removes an entry while the package is being built.
    /// </summary>
    internal void RemoveFile(string fileName)
    {
        lock (_files)
        {
            _files.Remove(Sanitize(fileName));

            _entries = null;
        }
    }

    /// <summary>
    /// Enumerates the entry table.
    /// </summary>
    public IEnumerator<FileEntry> GetEnumerator()
    {
        foreach (var entry in Entries)
            yield return entry;
    }

    /// <summary>
    /// Enumerates the entry table without exposing its array.
    /// </summary>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Cleans up a shared or independent entry stream when it closes.
    /// </summary>
    internal void OnStreamClosed(EntryReadStream stream)
    {
        lock (_independentEntryReadStream)
        {
            if (ReferenceEquals(stream, _sharedEntryReadStream))
            {
                _sharedEntryReadStream = null;

                return;
            }

            if (!_independentEntryReadStream.Remove(stream))
                throw new IOException($"Closed EntryReadStream not associated with this file. {stream.Name} @ {Path}");
        }
    }

    /// <summary>
    /// Leases the open package; concurrent leases share one file handle until the returned object is disposed.
    /// </summary>
    public IDisposable Open()
    {
        lock (_openLock)
        {
            if (_openCounter++ == 0)
            {
                if (_fileStream != null)
                {
                    _openCounter--;

                    throw new IOException($"File already opened: {Path}");
                }

                try
                {
                    if (_entries == null || _hash.Length == 0)
                        Read();
                    else
                        Reopen();
                }
                catch
                {
                    try
                    {
                        Close();
                    }
                    catch
                    {
                    }

                    throw;
                }
            }

            return new DisposeWrapper(Close);
        }
    }

    /// <summary>
    /// Releases one open lease and closes the file when the last lease ends.
    /// </summary>
    private void Close()
    {
        string? sharedName = null;
        string? independentNames = null;

        lock (_openLock)
        {
            if (_openCounter == 0)
                return;

            if (--_openCounter != 0)
                return;

            if (_sharedEntryReadStream != null)
                sharedName = _sharedEntryReadStream.Name;

            if (_independentEntryReadStream.Count != 0)
                independentNames = string.Join(", ", _independentEntryReadStream.Select(stream => stream.Name));

            _fileStream?.Dispose();

            _fileStream = null;
        }

        if (sharedName != null)
            throw new IOException($"Previous entry read stream not closed: {sharedName}");

        if (independentNames != null)
            throw new IOException($"Shared entry read streams not closed: {independentNames}");
    }

    /// <summary>
    /// Whether the package currently holds an open file handle.
    /// </summary>
    public bool IsOpen => _fileStream != null;

    /// <summary>
    /// Writes the header, entry table, stored files and integrity digest to <see cref="Path"/>.
    /// </summary>
    public void Save()
    {
        if (_fileStream != null)
            throw new IOException($"File already open: {Path}");

        if (string.IsNullOrWhiteSpace(Name))
            throw new InvalidOperationException("A package name is required before saving.");

        var entries = Entries;

        foreach (var entry in entries)
            if (entry.CachedBytes == null || entry.CachedBytes.Length != entry.CompressedLength)
                throw new InvalidOperationException($"Entry '{entry.Name}' has no bytes ready to save.");

        string? directory = System.IO.Path.GetDirectoryName(Path);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        byte[] digest;

        using (var stream = File.Create(Path))
        using (var writer = new BinaryWriter(stream, new UTF8Encoding(false), leaveOpen: true))
        {
            stream.Write(Encoding.ASCII.GetBytes(Magic));

            writer.Write(CurrentFormatVersion);

            long hashPos = stream.Position;

            stream.Write(new byte[HashLength]);

            long dataPos = stream.Position;

            writer.Write(Name);

            writer.Write(Version?.ToString() ?? "");

            writer.Write(entries.Length);

            foreach (var entry in entries)
            {
                writer.Write(entry.Name);

                writer.Write(entry.Length);

                writer.Write(entry.CompressedLength);
            }

            foreach (var entry in entries)
            {
                int offset = checked((int)stream.Position);

                stream.Write(entry.CachedBytes!);

                entry.Offset = offset;
            }

            long endPos = stream.Position;

            stream.Position = dataPos;

            digest = SHA256.HashData(stream);

            stream.Position = hashPos;

            stream.Write(digest);

            stream.Position = endPos;
        }

        _formatVersion = CurrentFormatVersion;

        _hash = digest;

        _hashStartPos = 4 + sizeof(int) + HashLength;

        _entries = entries;
    }

    /// <summary>
    /// Opens the package and parses its table after checking the payload digest.
    /// </summary>
    private void Read()
    {
        _fileStream = File.OpenRead(Path);

        try
        {
            if (_fileStream.Length > int.MaxValue)
                throw new NotSupportedException($"Packages larger than {int.MaxValue} bytes are not supported.");

            var reader = new BinaryReader(_fileStream, Encoding.UTF8, leaveOpen: true);

            ReadHeader(reader);

            long hashStart = _fileStream.Position;

            byte[] actual = SHA256.HashData(_fileStream);

            if (!CryptographicOperations.FixedTimeEquals(_hash, actual))
                throw new InvalidDataException($"Hash mismatch in package: {Path}");

            _fileStream.Position = hashStart;

            try
            {
                ReadPayload(reader);
            }
            catch (Exception e) when (e is IOException or FormatException or OverflowException or ArgumentException)
            {
                throw new InvalidDataException($"Invalid package table: {Path}", e);
            }

            _hashStartPos = hashStart;
        }
        catch
        {
            _fileStream.Dispose();

            _fileStream = null;

            throw;
        }
    }

    /// <summary>
    /// Checks that a reopened package still has the expected layout and payload digest.
    /// </summary>
    private void Reopen()
    {
        _fileStream = File.OpenRead(Path);

        try
        {
            var reader = new BinaryReader(_fileStream, Encoding.UTF8, leaveOpen: true);

            ReadMagicAndVersion(reader, _formatVersion);

            byte[] stored = ReadExact(reader, HashLength);

            if (!CryptographicOperations.FixedTimeEquals(stored, _hash))
                throw new IOException($"File has been modified: {Path}");

            byte[] actual = SHA256.HashData(_fileStream);

            if (!CryptographicOperations.FixedTimeEquals(actual, _hash))
                throw new IOException($"File has been modified: {Path}");
        }
        catch
        {
            _fileStream.Dispose();

            _fileStream = null;

            throw;
        }
    }

    /// <summary>
    /// Reads the magic, format version and payload digest from an opened package.
    /// </summary>
    private void ReadHeader(BinaryReader reader)
    {
        ReadMagicAndVersion(reader, CurrentFormatVersion);

        _hash = ReadExact(reader, HashLength);
    }

    /// <summary>
    /// Validates the package magic and an expected format version; zero accepts the current version.
    /// </summary>
    private void ReadMagicAndVersion(BinaryReader reader, int expectedVersion)
    {
        string magic = Encoding.ASCII.GetString(ReadExact(reader, 4));

        if (magic != Magic)
            throw new InvalidDataException($"Magic header is not '{Magic}': {Path}");

        int formatVersion = reader.ReadInt32();

        if (formatVersion != CurrentFormatVersion || (expectedVersion != 0 && formatVersion != expectedVersion))
            throw new InvalidDataException($"Unsupported package format {formatVersion}: {Path}");

        _formatVersion = formatVersion;
    }

    /// <summary>
    /// Parses the package name, version, entry table and payload offsets.
    /// </summary>
    private void ReadPayload(BinaryReader reader)
    {
        string name = reader.ReadString();

        string versionText = reader.ReadString();

        Version? version = versionText.Length == 0
            ? null
            : System.Version.Parse(versionText);

        int count = reader.ReadInt32();

        long remaining = _fileStream!.Length - _fileStream.Position;

        if (count < 0 || count > remaining / 9)
            throw new InvalidDataException($"Invalid entry count {count} in package: {Path}");

        var entries = new FileEntry[count];

        var files = new Dictionary<string, FileEntry>(count, StringComparer.Ordinal);

        long relativeOffset = 0;

        for (int i = 0; i < count; i++)
        {
            string entryName = Sanitize(reader.ReadString());

            int length = reader.ReadInt32();

            int compressedLength = reader.ReadInt32();

            if (length < 0 || compressedLength < 0)
                throw new InvalidDataException($"Negative length for entry '{entryName}' in package: {Path}");

            var entry = new FileEntry(entryName, checked((int)relativeOffset), length, compressedLength);

            if (!files.TryAdd(entryName, entry))
                throw new InvalidDataException($"Duplicate entry '{entryName}' in package: {Path}");

            entries[i] = entry;

            relativeOffset = checked(relativeOffset + compressedLength);
        }

        int payloadStart = checked((int)_fileStream.Position);

        if (payloadStart + relativeOffset != _fileStream.Length)
            throw new InvalidDataException($"Package payload length does not match its table: {Path}");

        foreach (var entry in entries)
            entry.Offset = checked(payloadStart + entry.Offset);

        Name = name;

        Version = version;

        _files = files;

        _entries = entries;
    }

    /// <summary>
    /// Caches the stored bytes of small entries in memory.
    /// </summary>
    public void CacheFiles(ISet<string>? skip = null)
    {
        if (_fileStream == null)
            throw new IOException($"File not open: {Path}");

        foreach (var entry in Entries)
        {
            if (entry.CachedBytes != null || entry.CompressedLength > MAX_CACHE_SIZE || (skip?.Contains(entry.Name) ?? false))
                continue;

            _fileStream.Position = entry.Offset;

            entry.CachedBytes = ReadExact(_fileStream, entry.CompressedLength);
        }
    }

    /// <summary>
    /// Drops cached stored bytes for the named entries.
    /// </summary>
    public void RemoveFromCache(IEnumerable<string> fileNames)
    {
        ArgumentNullException.ThrowIfNull(fileNames);

        foreach (string fileName in fileNames)
            if (_files.TryGetValue(Sanitize(fileName), out var entry))
                entry.CachedBytes = null;
    }

    /// <summary>
    /// Drops all cached stored bytes.
    /// </summary>
    public void ResetCache()
    {
        foreach (var entry in Entries)
            entry.CachedBytes = null;
    }

    /// <summary>
    /// Computes the current payload digest and compares it with the package header.
    /// </summary>
    internal bool VerifyHash()
    {
        if (_hashStartPos <= 0 || _hash.Length != HashLength)
            return false;

        using var stream = File.OpenRead(Path);

        stream.Position = _hashStartPos;

        byte[] actual = SHA256.HashData(stream);

        return CryptographicOperations.FixedTimeEquals(actual, _hash);
    }

    /// <summary>
    /// Reads exactly <paramref name="length"/> bytes, throwing at end of stream.
    /// </summary>
    private static byte[] ReadExact(Stream stream, int length)
    {
        byte[] buffer = new byte[length];

        stream.ReadExactly(buffer);

        return buffer;
    }

    /// <summary>
    /// Reads exactly <paramref name="length"/> bytes from a binary reader's stream.
    /// </summary>
    private static byte[] ReadExact(BinaryReader reader, int length) => ReadExact(reader.BaseStream, length);
}
