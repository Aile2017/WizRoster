using WizRoster.Core;
using WizRoster.Core.Disk;
using WizRoster.Core.Ucsd;

// MSX2 版のモンスターの絵(200.MONSTERS。72×40 ドット、16 色)を、
// PC-98・PC-8801 版の 400.MONSTERS(96×80)と 200.MONSTERS(96×40。デジタル 8 色)に変換して書き込む。
//
//   dotnet run --project tools/msxpics -- <PC-98/PC-88 のイメージ> <MSX2 のゲームディスク> <書き出し先>
//
// - 元のイメージには書き込まず、書き出し先に写しを作る。
// - 絵の番号は MSX2 版と PC-98・PC-88 版で同じ(#1〜#3 の全モンスターで確認)なので、n 枚目を n 枚目に置き換える。
// - 横 72 ドットを中央に置き、左右 12 ドットは黒。400 ライン用は縦を 2 倍にする。
// - 暗い色(MSX2 のパレットで明るさ 4 の色と灰色)は、その色と黒の市松模様にする。
// - ゲームは色 1 と 7 を入れ替えている(色 1 = 白、色 7 = 青)ので、白は 1、青は 7 で書く。
// - D88 に複数のディスク(デュプリケイトとマスター)があるときは、全部に書く。
// 形式は docs/analysis/08-monsters.md の 3 章。
internal static class Program
{
    // MSX2 の色 -> (画面の色: 0 黒 1 青 2 赤 3 赤紫 4 緑 5 水色 6 黄 7 白, 暗い色か)。
    // 色 1 は絵の背景(#2・#3 のパレットでは暗い灰)なので黒にする。
    private static readonly (int Color, bool Dark)[] Map =
    [
        (0, false), (0, false), (2, true), (1, true), (3, true), (4, true), (6, true), (5, true),
        (7, true), (2, false), (1, false), (3, false), (4, false), (6, false), (5, false), (7, false),
    ];

    // 画面の色 -> 書く値(色 1 と 7 の入れ替え)
    private static readonly int[] Code = [0, 7, 2, 3, 4, 5, 6, 1];

    private const int MsxSlot = 2048;

    private static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            Console.Error.WriteLine("使い方: msxpics <PC-98/PC-88 のイメージ> <MSX2 のゲームディスク> <書き出し先>");
            return 2;
        }
        string targetPath = args[0], sourcePath = args[1], outputPath = args[2];
        if (Path.GetFullPath(outputPath).Equals(Path.GetFullPath(targetPath), StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("書き出し先は元のイメージと別のファイルにしてください。");
            return 2;
        }

        var target = RosterDocument.Open(targetPath);
        var source = RosterDocument.Open(sourcePath);
        if (source.Game.Platform != "MSX2" || target.Game.Platform is not ("PC-98" or "PC-8801")
            || source.Game.Scenario != target.Game.Scenario)
        {
            Console.Error.WriteLine($"組み合わせが違います: {source.Game.DisplayName} → {target.Game.DisplayName}");
            return 1;
        }

        var sourceEntry = UcsdDirectory.TryRead(source.Image)?.Find("200.MONSTERS");
        if (sourceEntry == null)
        {
            Console.Error.WriteLine("MSX2 のディスクに 200.MONSTERS がありません。");
            return 1;
        }
        byte[] msx = source.Image.ReadBytes(sourceEntry.FirstBlock, 0, sourceEntry.BlockLength * BlockImageExtensions.BlockSize);
        int scenario = source.Game.Scenario ?? 1;

        Console.WriteLine($"{source.Game.DisplayName} の絵 → {target.Game.DisplayName}");
        if (!Write(target, msx, scenario))
            return 1;
        File.WriteAllBytes(outputPath, target.Image.FileBytes);

        foreach (var disk in target.Disks.Where(d => d.Index != target.Image.DiskIndex))
        {
            var other = RosterDocument.Open(outputPath, disk.Index);
            if (!Write(other, msx, scenario))
                return 1;
            File.WriteAllBytes(outputPath, other.Image.FileBytes);
        }
        Console.WriteLine($"書き出しました: {outputPath}");
        return 0;
    }

    private static bool Write(RosterDocument target, byte[] msx, int scenario)
    {
        var directory = UcsdDirectory.TryRead(target.Image);
        if (directory == null)
            return false;
        string label = target.Image.DiskLabel ?? "ディスク";
        bool any = false;
        foreach (var (name, slot, tileHeight) in new[] { ("400.MONSTERS", 3072, 16), ("200.MONSTERS", 1536, 8) })
        {
            var entry = directory.Find(name);
            if (entry == null)
                continue;
            int count = entry.BlockLength * BlockImageExtensions.BlockSize / slot;
            if (count > msx.Length / MsxSlot)
            {
                Console.Error.WriteLine($"{label} {name}: MSX2 の絵が足りません({count} 枚必要、{msx.Length / MsxSlot} 枚)");
                return false;
            }
            for (int k = 0; k < count; k++)
                target.Image.WriteBytes(entry.FirstBlock, k * slot, Encode(Picture(msx, k, tileHeight * 5, scenario), tileHeight));
            Console.WriteLine($"  {label} {name}: {count} 枚");
            any = true;
        }
        if (!any)
            Console.Error.WriteLine($"{label}: 400.MONSTERS も 200.MONSTERS もありません");
        return any;
    }

    /// <summary>MSX2 の k 枚目(0 から)を、96 × height の書く値の並びにする。</summary>
    private static int[,] Picture(byte[] msx, int k, int height, int scenario)
    {
        var picture = new int[height, 96];
        for (int y = 0; y < height; y++)
        {
            int sy = y * 40 / height;
            for (int x = 12; x < 84; x++)
            {
                int sx = x - 12;
                // 1 行 48 バイト = 8 バイトずつ 6 組、各組の先頭 6 バイトが 12 ドット(上位 4 ビットが左)
                byte b = msx[k * MsxSlot + sy * 48 + sx / 12 * 8 + sx % 12 / 2];
                int c = sx % 2 == 0 ? b >> 4 : b & 15;
                var (color, dark) = Map[c];
                if (c == 4 && scenario == 1)
                    (color, dark) = (0, false); // #1 のパレットでは色 4 も黒
                if (dark && (x + y) % 2 == 1)
                    color = 0;
                picture[y, x] = Code[color];
            }
        }
        return picture;
    }

    /// <summary>16 ドット幅のタイル 6 × 5 枚、各タイルはプレーン 0・1・2 の順に 1 行 2 バイト(左のドットが上位ビット)。</summary>
    private static byte[] Encode(int[,] picture, int tileHeight)
    {
        var bytes = new List<byte>();
        for (int t = 0; t < 30; t++)
        {
            int tx = t % 6, ty = t / 6;
            for (int plane = 0; plane < 3; plane++)
            {
                for (int row = 0; row < tileHeight; row++)
                {
                    int bits = 0;
                    for (int x = 0; x < 16; x++)
                    {
                        if ((picture[ty * tileHeight + row, tx * 16 + x] >> plane & 1) != 0)
                            bits |= 0x8000 >> x;
                    }
                    bytes.Add((byte)(bits >> 8));
                    bytes.Add((byte)bits);
                }
            }
        }
        return bytes.ToArray();
    }
}
