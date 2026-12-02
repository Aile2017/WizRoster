namespace WizRoster.Core.Scenario;

/// <summary>レコードの一部のバイトの変更(書き込み用)。</summary>
public sealed record RecordPatch(Zone Zone, int Index, int Offset, byte[] Data);

/// <summary>
/// アイテム表・モンスター表の編集用の作業コピー。レコードのバイト列を持ち、編集は定義(T)で渡す。
/// 変えた項目のバイトだけを作業コピーに書き、読み直した定義を返す(知らない項目や、同じ値のバイトは触らない)。
/// 保存では、保存したときのバイト列と違うバイトだけをイメージに書く(ボルタック商店の在庫など別の画面で書いたバイトを上書きしない)。
/// </summary>
internal sealed class EditableRecords<T> where T : class
{
    private readonly List<T> _defs;
    private readonly List<byte[]> _raw;
    private readonly List<byte[]> _saved;
    private readonly Func<int, byte[], T, T> _reparse;
    private readonly Action<T, byte[], T> _write;

    /// <param name="reparse">(番号, バイト列, 今の定義) → 読み直した定義。名前を別に持つ版は、今の定義から名前を引き継ぐ。</param>
    /// <param name="write">(新しい定義, バイト列, 今の定義): 違う項目のバイトを書く。</param>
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

    /// <summary>保存したときと違うバイトの連なりごとの変更。</summary>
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

    /// <summary>patch を作業コピーにそのまま当てる(同じシナリオの別のディスクへ変更を写すとき)。</summary>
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
