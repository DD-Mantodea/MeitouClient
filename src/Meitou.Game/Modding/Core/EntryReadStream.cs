using System;

namespace Meitou.Game.Modding.Core;

/// <summary>
/// A read-only view of one stored entry in a <see cref="KenshiModFile"/>.
/// </summary>
internal sealed class EntryReadStream : Stream
{
    /// <summary>
    /// The package this view belongs to.
    /// </summary>
    private readonly KenshiModFile _file;

    /// <summary>
    /// The entry whose bytes are exposed.
    /// </summary>
    private readonly KenshiModFile.FileEntry _entry;

    /// <summary>
    /// The underlying bytes while the view is open; null after it closes.
    /// </summary>
    private Stream? _stream;

    /// <summary>
    /// Whether closing this view keeps the underlying file handle open.
    /// </summary>
    private readonly bool _leaveOpen;

    /// <summary>
    /// The absolute offset of the entry in the package.
    /// </summary>
    private int Start => _entry.Offset;

    /// <summary>
    /// The entry name, for diagnostics.
    /// </summary>
    public string Name => _entry.Name;

    /// <summary>
    /// Creates a view over an entry and positions the underlying stream at its first byte.
    /// </summary>
    public EntryReadStream(KenshiModFile file, KenshiModFile.FileEntry entry, Stream stream, bool leaveOpen)
    {
        _file = file;

        _entry = entry;

        _stream = stream;

        _leaveOpen = leaveOpen;

        if (_stream.Position != Start)
            _stream.Position = Start;
    }

    /// <summary>
    /// Whether the underlying stream can read.
    /// </summary>
    public override bool CanRead => _stream?.CanRead ?? false;

    /// <summary>
    /// Whether the underlying stream supports seeking.
    /// </summary>
    public override bool CanSeek => _stream?.CanSeek ?? false;

    /// <summary>
    /// This view is read-only.
    /// </summary>
    public override bool CanWrite => false;

    /// <summary>
    /// The stored length of the entry.
    /// </summary>
    public override long Length
    {
        get
        {
            EnsureOpen();

            return _entry.CompressedLength;
        }
    }

    /// <summary>
    /// The byte offset relative to the first byte of the entry.
    /// </summary>
    public override long Position
    {
        get
        {
            EnsureOpen();

            return _stream!.Position - Start;
        }
        set
        {
            EnsureOpen();

            if (value < 0 || value > Length)
                throw new ArgumentOutOfRangeException(nameof(value), value, $"Position outside range (0-{Length}).");

            _stream!.Position = checked(Start + value);
        }
    }

    /// <summary>
    /// A flushed read-only stream has no buffered output to write.
    /// </summary>
    public override void Flush()
    {
        EnsureOpen();
    }

    /// <summary>
    /// Reads from the current position without crossing the end of the entry.
    /// </summary>
    public override int Read(byte[] buffer, int offset, int count)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        EnsureOpen();

        if (offset < 0 || count < 0 || offset > buffer.Length - count)
            throw new ArgumentOutOfRangeException(nameof(offset), "The offset and count must fit in the buffer.");

        long remaining = Length - Position;

        if (remaining <= 0 || count == 0)
            return 0;

        return _stream!.Read(buffer, offset, (int)Math.Min(count, remaining));
    }

    /// <summary>
    /// Moves the position relative to the beginning, current position or end of the entry.
    /// </summary>
    public override long Seek(long offset, SeekOrigin origin)
    {
        EnsureOpen();

        long target = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => Position + offset,
            SeekOrigin.End => Length + offset,
            _ => throw new ArgumentException($"Unknown seek origin: {origin}.", nameof(origin)),
        };

        if (target < 0 || target > Length)
            throw new IOException($"Seek target {target} is outside the entry range (0-{Length}).");

        _stream!.Position = checked(Start + target);

        return target;
    }

    /// <summary>
    /// Resizing a read-only entry is unsupported.
    /// </summary>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <summary>
    /// Writing to a package entry is unsupported.
    /// </summary>
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <summary>
    /// Detaches the view from the package exactly once.
    /// </summary>
    public override void Close()
    {
        Stream? stream = _stream;

        if (stream == null)
            return;

        _stream = null;

        try
        {
            if (!_leaveOpen)
                stream.Dispose();
        }
        finally
        {
            _file.OnStreamClosed(this);
        }
    }

    /// <summary>
    /// Ensures the view has not been closed.
    /// </summary>
    private void EnsureOpen()
    {
        if (_stream == null)
            throw new ObjectDisposedException(nameof(EntryReadStream));
    }
}
