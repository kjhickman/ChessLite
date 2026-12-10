namespace ChessLite.Syzygy;

internal sealed class SyzygyTableSet(SyzygyMaterial material, string wdlPath, string? dtzPath, TimeProvider clock) : IDisposable
{
    private readonly LazyTable<WdlTable> _wdl = new(() => WdlTable.Open(wdlPath, material), clock);

    private readonly LazyTable<DtzTable>? _dtz = dtzPath is null
        ? null
        : new LazyTable<DtzTable>(() => DtzTable.Open(dtzPath, material), clock);

    public bool HasDtz => _dtz is not null;

    public WdlTable? Wdl => _wdl.Table;

    public DtzTable? Dtz => _dtz?.Table;

    public void Dispose()
    {
        _wdl.Dispose();
        _dtz?.Dispose();
    }
}
