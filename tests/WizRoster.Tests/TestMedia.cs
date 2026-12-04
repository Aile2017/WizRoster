using System.Runtime.CompilerServices;

namespace WizRoster.Tests;

/// <summary>
/// テストのディスクイメージは repo 直下の media フォルダ(git 管理外)に置く。
/// テストの中のパスは media からの相対パスなので、起動時に作業フォルダを media にする。
/// 環境変数 WIZROSTER_MEDIA で別の場所を指せる。media が無ければ各テストは黙って抜ける。
/// </summary>
internal static class TestMedia
{
    public static readonly string? Root = Find();

    [ModuleInitializer]
    internal static void Init()
    {
        if (Root != null)
            Environment.CurrentDirectory = Root;
    }

    private static string? Find()
    {
        string? env = Environment.GetEnvironmentVariable("WIZROSTER_MEDIA");
        if (!string.IsNullOrEmpty(env))
            return Directory.Exists(env) ? Path.GetFullPath(env) : null;

        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "WizRoster.sln")))
            {
                string media = Path.Combine(dir.FullName, "media");
                return Directory.Exists(media) ? media : null;
            }
        }
        return null;
    }
}
