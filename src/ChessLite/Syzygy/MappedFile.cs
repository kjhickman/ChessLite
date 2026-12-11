using System.IO.MemoryMappedFiles;

namespace ChessLite.Syzygy;

internal sealed unsafe class MappedFile : IDisposable
{
    private readonly MemoryMappedViewAccessor _view;
    private bool _isDisposed;

    public MappedFile(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1, FileOptions.RandomAccess);
        Length = stream.Length;
        if (Length == 0)
        {
            throw new InvalidDataException("Empty tablebase file.");
        }

        using var file = MemoryMappedFile.CreateFromFile(stream, mapName: null, capacity: 0, MemoryMappedFileAccess.Read, HandleInheritability.None, leaveOpen: true);
        _view = file.CreateViewAccessor(offset: 0, size: 0, MemoryMappedFileAccess.Read);
        byte* viewStart = null;
        try
        {
            _view.SafeMemoryMappedViewHandle.AcquirePointer(ref viewStart);
        }
        catch
        {
            _view.Dispose();
            throw;
        }

        Start = viewStart + _view.PointerOffset;
    }

    public byte* Start { get; }

    public long Length { get; }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _view.SafeMemoryMappedViewHandle.ReleasePointer();
        _view.Dispose();
    }
}
