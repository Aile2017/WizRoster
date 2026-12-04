namespace WizRoster.Core.Scenario;

/// <summary>A change to some bytes of a record (for writing).</summary>
public sealed record RecordPatch(Zone Zone, int Index, int Offset, byte[] Data);

/// <summary>
/// A working copy of the item or monster table for editing. It holds the bytes of the records; edits are given as definitions (T).
/// Only the bytes of the changed fields are written to the working copy, and the definition is read again (bytes of unknown fields and with the same value are not touched).
/// Saving writes to the image only the bytes that differ from when it was last saved (so bytes written by other screens, such as Boltac's stock, are not overwritten).
/// </summary>
internal sealed class EditableRecords<T> where T : class
{
    private readonly List<T> _defs;
    private readonly List<byte[]> _raw;
    private readonly List<byte[]> _saved;
    private readonly Func<int, byte[], T, T> _reparse;
    private readonly Action<T, byte[], T> _write;

    /// <param name="reparse">(number, bytes, current definition) → the definition read again. Versions that keep the names elsewhere take the name from the current definition.</param>
    /// <param name="write">(new definition, bytes, current definition): writes the bytes of the fields that differ.</param>
    public EditableRecords(List<T> defs, List<byte[]> raw, Func<int, byte[], T, T> reparse, Action<T, byte[], T> write)
    {
        _defs = defs;
        _raw = raw;
        _saved = raw.Select(r => (byte[])r.Clone()).ToList();
        _reparse = reparse;
        _write = write;
    }

    public IReadOnlyList<T> Defs => _defs;

    public void Set(int index, T def)
    {
        var raw = (byte[])_raw[index].Clone();
        _write(def, raw, _defs[index]);
        _raw[index] = raw;
        _defs[index] = _reparse(index, raw, _defs[index]);
    }

    public bool IsDirty(int index) => !_raw[index].AsSpan().SequenceEqual(_saved[index]);

    public bool AnyDirty => Enumerable.Range(0, _raw.Count).Any(IsDirty);

    public void Revert(int index)
    {
        _raw[index] = (byte[])_saved[index].Clone();
        _defs[index] = _reparse(index, _raw[index], _defs[index]);
    }

    public void RevertAll()
    {
        for (int i = 0; i < _raw.Count; i++)
            Revert(i);
    }

    /// <summary>The changes, one per run of bytes that differ from when it was saved.</summary>
    public IEnumerable<(int Index, int Offset, byte[] Data)> Patches()
    {
        for (int i = 0; i < _raw.Count; i++)
        {
            byte[] now = _raw[i], before = _saved[i];
            int k = 0;
            while (k < now.Length)
            {
                if (now[k] == before[k])
                {
                    k++;
                    continue;
                }
                int start = k;
                while (k < now.Length && now[k] != before[k])
                    k++;
                yield return (i, start, now[start..k]);
            }
        }
    }

    /// <summary>Applies patch to the working copy as it is (when copying changes to another disk of the same scenario).</summary>
    public void Apply(int index, int offset, byte[] data)
    {
        var raw = (byte[])_raw[index].Clone();
        data.CopyTo(raw, offset);
        _raw[index] = raw;
        _defs[index] = _reparse(index, raw, _defs[index]);
    }

    public void MarkSaved()
    {
        for (int i = 0; i < _raw.Count; i++)
            _saved[i] = (byte[])_raw[i].Clone();
    }
}
