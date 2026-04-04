# ステップ 5: 展開・折りたたみ

**マイルストーン**: ノードをクリックすると展開・折りたたみができる

## 目的

- `HitTester` でクリック座標からノードを特定する
- `TreeViewModel` で展開状態を管理する
- クリック後にレイアウトを再計算して再描画する

---

## 1. HitTester.cs

`Rendering/HitTester.cs` を作成する。

スクリーン座標を `viewMatrix.Invert()` で論理座標に逆変換し、ノード矩形との当たり判定を行う。

```csharp
using FireTree.Models;
using FireTree.Rendering;
using SkiaSharp;

namespace FireTree.Rendering;

public sealed class HitTester
{
    /// <summary>
    /// スクリーン座標 screenPoint に対応するノードを返す。
    /// 該当なしの場合は null。
    /// </summary>
    public FileNode? HitTest(
        SKPoint screenPoint,
        SKMatrix viewMatrix,
        Dictionary<FileNode, SKPoint> layout)
    {
        // スクリーン座標 → 論理座標へ逆変換
        if (!viewMatrix.TryInvert(out var inverted)) return null;
        var logicalPoint = inverted.MapPoint(screenPoint);

        foreach (var (node, pos) in layout)
        {
            var rect = new SKRect(
                pos.X, pos.Y,
                pos.X + TreeLayout.NodeWidth,
                pos.Y + TreeLayout.NodeHeight);

            if (rect.Contains(logicalPoint))
                return node;
        }
        return null;
    }
}
```

---

## 2. TreeViewModel.cs

`ViewModels/TreeViewModel.cs` を作成する。

展開状態を `HashSet<string>` で管理し、変更時に `TreeChanged` イベントを発行する。

```csharp
using FireTree.Models;
using FireTree.Services;

namespace FireTree.ViewModels;

public sealed class TreeViewModel
{
    private readonly FileSystemScanner _scanner = new();

    public FileNode? Root { get; private set; }

    /// <summary>展開済みノードの FullPath セット。</summary>
    public HashSet<string> ExpandedPaths { get; } = new();

    /// <summary>ツリー状態が変化したときに発行される。再描画のトリガーに使う。</summary>
    public event Action? TreeChanged;

    /// <summary>ルートをセットして初期展開状態（深さ 1）にする。</summary>
    public void SetRoot(FileNode root)
    {
        Root = root;
        ExpandedPaths.Clear();
        ExpandedPaths.Add(root.FullPath);  // ルートのみ展開
        TreeChanged?.Invoke();
    }

    /// <summary>
    /// ノードの展開/折りたたみを切り替える。
    /// 未読み込みの子がある場合はスキャンしてから展開する（同期版）。
    /// </summary>
    public void ToggleNode(FileNode node)
    {
        if (!node.IsDirectory) return;

        if (ExpandedPaths.Contains(node.FullPath))
        {
            // 折りたたみ: このノード配下をすべて閉じる
            CollapseSubtree(node);
        }
        else
        {
            // 展開: 子が未読み込みならスキャン（ステップ6で非同期化）
            if (node.HasUnloadedChildren && node.Children.Count == 0)
            {
                LoadChildren(node);
            }
            ExpandedPaths.Add(node.FullPath);
        }

        TreeChanged?.Invoke();
    }

    private void CollapseSubtree(FileNode node)
    {
        ExpandedPaths.Remove(node.FullPath);
        foreach (var child in node.Children)
        {
            if (child.IsDirectory)
                CollapseSubtree(child);
        }
    }

    private void LoadChildren(FileNode node)
    {
        // 同期スキャンで子ノードを取得し、node に注入する
        // FileNode は不変のため、新しいインスタンスに置き換えてルートツリーを再構築する
        var children = _scanner.ScanChildren(node.FullPath);
        ReplaceNode(Root!, node, new FileNode(
            node.Name, node.FullPath, node.IsDirectory,
            children: children, hasUnloadedChildren: false));
    }

    /// <summary>ルートツリー内の oldNode を newNode に置き換えて Root を更新する。</summary>
    private void ReplaceNode(FileNode current, FileNode target, FileNode replacement)
    {
        // 再帰的に探索して置き換えた新しいツリーを構築
        // （FileNode が不変のため、親ノードも再生成が必要）
        Root = Rebuild(Root!, target, replacement);
    }

    private static FileNode Rebuild(FileNode node, FileNode target, FileNode replacement)
    {
        if (node == target) return replacement;

        var newChildren = node.Children
            .Select(c => Rebuild(c, target, replacement))
            .ToList();

        return new FileNode(node.Name, node.FullPath, node.IsDirectory,
            children: newChildren,
            hasUnloadedChildren: node.HasUnloadedChildren);
    }
}
```

---

## 3. FileSystemScanner への ScanChildren 追加

`Services/FileSystemScanner.cs` に子ノードのみを取得するメソッドを追加する。

```csharp
/// <summary>指定パスの直下1階層をスキャンして返す（遅延展開用）。</summary>
public IReadOnlyList<FileNode> ScanChildren(string directoryPath)
{
    var dir = new DirectoryInfo(directoryPath);
    var children = new List<FileNode>();

    try
    {
        foreach (var child in dir.EnumerateFileSystemInfos()
                                 .OrderBy(x => x is FileInfo)
                                 .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
        {
            children.Add(BuildNode(child, remainingDepth: 0));
        }
    }
    catch (UnauthorizedAccessException) { }
    catch (IOException) { }

    return children;
}
```

---

## 4. TreeCanvasControl への組み込み

### クリック判定の追加

`PointerReleased` でシングルクリックを検出し、`ToggleNode` を呼ぶ。  
ドラッグとクリックを区別するために、押下時の座標と離した座標の距離で判定する。

```csharp
private SKPoint _pressedAt;
private const float ClickThreshold = 5f;  // 論理px

private void SkiaCanvas_PointerPressed(object sender, PointerRoutedEventArgs e)
{
    var point = e.GetCurrentPoint(SkiaCanvas);
    if (!point.Properties.IsLeftButtonPressed) return;

    _pressedAt = ToLogical(point.Position);
    _isDragging = false;
    _dragStart = _pressedAt;
    SkiaCanvas.CapturePointer(e.Pointer);
}

private void SkiaCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
{
    var point = e.GetCurrentPoint(SkiaCanvas);
    var current = ToLogical(point.Position);

    float dist = SKPoint.Distance(current, _pressedAt);
    if (!point.Properties.IsLeftButtonPressed) return;

    if (!_isDragging && dist > ClickThreshold)
        _isDragging = true;

    if (_isDragging)
    {
        float dx = current.X - _dragStart.X;
        float dy = current.Y - _dragStart.Y;
        _viewMatrix = SKMatrix.CreateTranslation(dx, dy).PostConcat(_viewMatrix);
        _dragStart = current;
        SkiaCanvas.Invalidate();
    }
}

private void SkiaCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
{
    var point = e.GetCurrentPoint(SkiaCanvas);
    var released = ToLogical(point.Position);

    if (!_isDragging)
    {
        // シングルクリック: ヒットテスト → ToggleNode
        var hit = _hitTester.HitTest(released, _viewMatrix, _layoutCache);
        if (hit is not null)
        {
            _viewModel.ToggleNode(hit);
        }
    }

    _isDragging = false;
    SkiaCanvas.ReleasePointerCapture(e.Pointer);
}
```

### TreeViewModel との接続

```csharp
private readonly HitTester _hitTester = new();
private readonly TreeViewModel _viewModel = new();

// コンストラクタ内
_viewModel.TreeChanged += OnTreeChanged;

private void OnTreeChanged()
{
    if (_viewModel.Root is null) return;
    _layoutCache = _layout.Calculate(_viewModel.Root, _viewModel.ExpandedPaths);
    SkiaCanvas.Invalidate();
}

// SetRoot を TreeViewModel 経由に変更
public void SetRoot(FileNode root)
{
    _viewModel.SetRoot(root);
}
```

---

## 5. 確認事項

- [ ] ディレクトリノードをクリックすると子が表示されること
- [ ] もう一度クリックすると折りたたまれること
- [ ] 折りたたむと配下の展開状態もリセットされること
- [ ] ドラッグ操作でクリックが誤発火しないこと
- [ ] ズーム・パン後でもヒットテストが正確に動作すること
- [ ] ファイルノードをクリックしても何も起きないこと
