# ステップ 2: フォルダー選択とデータモデル

**マイルストーン**: フォルダーを選択し、スキャン結果を `Debug.WriteLine` で確認できる

## 目的

- `FolderPicker` で起点ディレクトリを取得する
- `FileNode` データモデルを定義する
- `FileSystemScanner` で深さ 1 の同期スキャンを実装する

---

## 1. FileNode.cs

`Models/FileNode.cs` を作成する。  
**データは不変**として設計し、展開状態はこのクラスに持たせない。

```csharp
namespace FireTree.Models;

public sealed class FileNode
{
    public string Name { get; }
    public string FullPath { get; }
    public bool IsDirectory { get; }

    /// <summary>走査済みの子ノード。未展開の場合は空リスト。</summary>
    public IReadOnlyList<FileNode> Children { get; }

    /// <summary>子が存在するがまだ読み込んでいない場合 true。</summary>
    public bool HasUnloadedChildren { get; }

    public FileNode(
        string name,
        string fullPath,
        bool isDirectory,
        IReadOnlyList<FileNode>? children = null,
        bool hasUnloadedChildren = false)
    {
        Name = name;
        FullPath = fullPath;
        IsDirectory = isDirectory;
        Children = children ?? Array.Empty<FileNode>();
        HasUnloadedChildren = hasUnloadedChildren;
    }
}
```

---

## 2. FileSystemScanner.cs

`Services/FileSystemScanner.cs` を作成する。  
この時点では深さ 1 の**同期スキャン**のみ実装する（非同期化はステップ 6）。

```csharp
using FireTree.Models;

namespace FireTree.Services;

public sealed class FileSystemScanner
{
    /// <summary>
    /// rootPath を起点として depth 階層分スキャンする。
    /// depth=1 でルート直下の子ノードのみ読み込む（デフォルト表示用）。
    /// </summary>
    public FileNode Scan(string rootPath, int depth = 1)
    {
        var info = new DirectoryInfo(rootPath);
        return BuildNode(info, depth);
    }

    private FileNode BuildNode(FileSystemInfo info, int remainingDepth)
    {
        if (info is FileInfo file)
        {
            return new FileNode(file.Name, file.FullName, isDirectory: false);
        }

        var dir = (DirectoryInfo)info;

        if (remainingDepth <= 0)
        {
            // 子を読まずに「未読み込み」フラグだけ立てる
            bool hasChildren = HasAnyChildren(dir);
            return new FileNode(dir.Name, dir.FullName, isDirectory: true,
                hasUnloadedChildren: hasChildren);
        }

        var children = new List<FileNode>();
        try
        {
            foreach (var child in dir.EnumerateFileSystemInfos()
                                     .OrderBy(x => x is FileInfo)   // ディレクトリを先に
                                     .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                children.Add(BuildNode(child, remainingDepth - 1));
            }
        }
        catch (UnauthorizedAccessException) { /* アクセス拒否は無視 */ }
        catch (IOException) { /* IO エラーは無視 */ }

        return new FileNode(dir.Name, dir.FullName, isDirectory: true,
            children: children);
    }

    private static bool HasAnyChildren(DirectoryInfo dir)
    {
        try
        {
            return dir.EnumerateFileSystemInfos().Any();
        }
        catch
        {
            return false;
        }
    }
}
```

---

## 3. FolderPicker の実装

WinUI 3 では `FolderPicker` の使用前にウィンドウハンドルを設定する必要がある。  
`MainWindow.xaml.cs` を以下のように修正する。

```csharp
using Microsoft.UI.Xaml;
using SkiaSharp.Views.Windows;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace FireTree;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await PickAndLoadFolderAsync();
    }

    private async Task PickAndLoadFolderAsync()
    {
        var picker = new FolderPicker();
        picker.FileTypeFilter.Add("*");

        // WinUI 3 必須: ウィンドウハンドルを設定
        var hwnd = WindowNative.GetWindowHandle(this);
        InitializeWithWindow.Initialize(picker, hwnd);

        var folder = await picker.PickSingleFolderAsync();
        if (folder is null) return;

        // スキャン確認（ステップ3でツリー描画に置き換える）
        var scanner = new Services.FileSystemScanner();
        var root = scanner.Scan(folder.Path, depth: 1);
        System.Diagnostics.Debug.WriteLine($"Root: {root.Name}, Children: {root.Children.Count}");
    }

    private void SkiaCanvas_PaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        // ステップ 1 の描画コードはここに残しておく
    }
}
```

---

## 4. 確認事項

- [ ] アプリ起動時にフォルダー選択ダイアログが表示されること
- [ ] フォルダーを選択すると `Debug.WriteLine` でスキャン結果が出力されること
- [ ] アクセスできないフォルダーがあってもクラッシュしないこと
- [ ] キャンセルしても問題ないこと
