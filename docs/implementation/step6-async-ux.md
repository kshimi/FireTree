# ステップ 6: 非同期化と UX 改善

**マイルストーン**: 全仕様を満たし、大規模ディレクトリでも快適に動作する

## 目的

- ファイルシステム走査を非同期化して UI をブロックしない
- ホバーハイライトを追加する
- ローディング中の視覚フィードバックを追加する
- ツールバーで別フォルダーを開けるようにする

---

## 1. FileSystemScanner の非同期化

`Services/FileSystemScanner.cs` を更新して非同期メソッドを追加する。  
既存の同期メソッドは内部実装として残し、`Task.Run` でラップする。

```csharp
/// <summary>非同期でルートをスキャンする（UI スレッドをブロックしない）。</summary>
public Task<FileNode> ScanAsync(
    string rootPath, int depth = 1,
    CancellationToken ct = default)
{
    return Task.Run(() =>
    {
        ct.ThrowIfCancellationRequested();
        return Scan(rootPath, depth);
    }, ct);
}

/// <summary>非同期で子ノードのみをスキャンする（遅延展開用）。</summary>
public Task<IReadOnlyList<FileNode>> ScanChildrenAsync(
    string directoryPath,
    CancellationToken ct = default)
{
    return Task.Run(() =>
    {
        ct.ThrowIfCancellationRequested();
        return ScanChildren(directoryPath);
    }, ct);
}
```

---

## 2. TreeViewModel の非同期化

`ViewModels/TreeViewModel.cs` を更新する。

### CancellationToken 管理

```csharp
private CancellationTokenSource? _loadCts;

public async Task SetRootAsync(string rootPath)
{
    _loadCts?.Cancel();
    _loadCts = new CancellationTokenSource();

    IsLoading = true;
    TreeChanged?.Invoke();

    try
    {
        var root = await _scanner.ScanAsync(rootPath, depth: 1, _loadCts.Token);
        Root = root;
        ExpandedPaths.Clear();
        ExpandedPaths.Add(root.FullPath);
    }
    catch (OperationCanceledException) { return; }
    finally
    {
        IsLoading = false;
    }

    TreeChanged?.Invoke();
}
```

### ToggleNode の非同期化

```csharp
public bool IsLoading { get; private set; }

public async Task ToggleNodeAsync(FileNode node)
{
    if (!node.IsDirectory) return;

    if (ExpandedPaths.Contains(node.FullPath))
    {
        CollapseSubtree(node);
        TreeChanged?.Invoke();
        return;
    }

    if (node.HasUnloadedChildren && node.Children.Count == 0)
    {
        // 読み込み中表示
        LoadingNodePath = node.FullPath;
        TreeChanged?.Invoke();

        try
        {
            _loadCts?.Cancel();
            _loadCts = new CancellationTokenSource();
            var children = await _scanner.ScanChildrenAsync(node.FullPath, _loadCts.Token);

            Root = Rebuild(Root!, node, new FileNode(
                node.Name, node.FullPath, node.IsDirectory,
                children: (List<FileNode>)children,
                hasUnloadedChildren: false));
        }
        catch (OperationCanceledException) { return; }
        finally
        {
            LoadingNodePath = null;
        }
    }

    ExpandedPaths.Add(node.FullPath);
    TreeChanged?.Invoke();
}

/// <summary>読み込み中のノードの FullPath。null なら読み込みなし。</summary>
public string? LoadingNodePath { get; private set; }
```

---

## 3. PointerReleased の非同期対応

`TreeCanvasControl.xaml.cs` の `PointerReleased` を更新する。

```csharp
private async void SkiaCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
{
    var point = e.GetCurrentPoint(SkiaCanvas);
    var released = ToLogical(point.Position);

    if (!_isDragging)
    {
        var hit = _hitTester.HitTest(released, _viewMatrix, _layoutCache);
        if (hit is not null)
        {
            await _viewModel.ToggleNodeAsync(hit);
        }
    }

    _isDragging = false;
    SkiaCanvas.ReleasePointerCapture(e.Pointer);
}
```

---

## 4. ホバーハイライト

`PointerMoved` でホバーノードを更新し、再描画する。  
ドラッグ中はホバー判定をスキップする。

```csharp
private FileNode? _hoveredNode;

private void SkiaCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
{
    var point = e.GetCurrentPoint(SkiaCanvas);
    var current = ToLogical(point.Position);

    // パン処理（既存コード）
    if (_isDragging) { /* ... */ return; }

    // ホバー更新
    var hit = _hitTester.HitTest(current, _viewMatrix, _layoutCache);
    if (hit != _hoveredNode)
    {
        _hoveredNode = hit;
        SkiaCanvas.Invalidate();
    }
}
```

`PaintSurface` でホバーノードを `TreeRenderer.Draw` に渡す。

```csharp
_renderer.Draw(canvas, _root, _layoutCache, _expandedPaths,
    viewMatrix: _viewMatrix, hoveredNode: _hoveredNode);
```

---

## 5. ローディングインジケーター

`TreeRenderer` でローディング中のノードにスピナーを表示する。  
スピナーは回転する円弧で表現する。

```csharp
// TreeRenderer.DrawNode 内の末尾に追加
if (node.FullPath == loadingNodePath)
{
    DrawLoadingSpinner(canvas, pos);
}
```

```csharp
private void DrawLoadingSpinner(SKCanvas canvas, SKPoint nodePos)
{
    float cx = nodePos.X + TreeLayout.NodeWidth - 14f;
    float cy = nodePos.Y + TreeLayout.NodeHeight / 2f;
    float radius = 6f;

    // 回転角度は外部から渡す（後述）
    using var paint = new SKPaint
    {
        Color = SKColors.LightBlue,
        StrokeWidth = 2f,
        IsStroke = true,
        IsAntialias = true,
    };

    canvas.DrawArc(
        new SKRect(cx - radius, cy - radius, cx + radius, cy + radius),
        startAngle: _spinnerAngle,
        sweepAngle: 270f,
        useCenter: false,
        paint);
}
```

スピナーのアニメーションには `DispatcherTimer` を使う。

```csharp
// TreeCanvasControl のフィールド
private float _spinnerAngle;
private readonly DispatcherTimer _spinnerTimer = new()
    { Interval = TimeSpan.FromMilliseconds(50) };

// コンストラクタ内
_spinnerTimer.Tick += (_, _) =>
{
    if (_viewModel.LoadingNodePath is not null)
    {
        _spinnerAngle = (_spinnerAngle + 20f) % 360f;
        SkiaCanvas.Invalidate();
    }
};
_spinnerTimer.Start();
```

---

## 6. ツールバー: 別フォルダーを開く

`MainWindow.xaml` のツールバーにボタンを追加する。

```xml
<StackPanel Grid.Row="0" Orientation="Horizontal" Padding="8,4" Spacing="8">
    <Button x:Name="OpenFolderButton" Content="フォルダーを開く"
            Click="OpenFolderButton_Click" />
    <TextBlock x:Name="PathLabel" VerticalAlignment="Center"
               Style="{StaticResource CaptionTextBlockStyle}" />
</StackPanel>
```

```csharp
private async void OpenFolderButton_Click(object sender, RoutedEventArgs e)
{
    await PickAndLoadFolderAsync();
}

private async Task PickAndLoadFolderAsync()
{
    var picker = new FolderPicker();
    picker.FileTypeFilter.Add("*");
    var hwnd = WindowNative.GetWindowHandle(this);
    InitializeWithWindow.Initialize(picker, hwnd);

    var folder = await picker.PickSingleFolderAsync();
    if (folder is null) return;

    PathLabel.Text = folder.Path;
    Title = $"FireTree - {folder.Path}";

    await TreeCanvas.LoadRootAsync(folder.Path);
}
```

---

## 7. Culling（大規模ツリー向け最適化）

ビューポート外のノードをスキップして描画コストを削減する。  
`TreeRenderer.Draw` の先頭でビューポート矩形を論理座標に変換する。

```csharp
public void Draw(SKCanvas canvas, ..., SKMatrix viewMatrix, SKSize canvasSize, ...)
{
    // ビューポート矩形（スクリーン座標）を論理座標に逆変換
    SKRect viewportLogical = default;
    if (viewMatrix.TryInvert(out var inv))
    {
        viewportLogical = inv.MapRect(
            new SKRect(0, 0, canvasSize.Width, canvasSize.Height));
    }

    canvas.Save();
    canvas.SetMatrix(viewMatrix);

    DrawEdges(canvas, root, layout, expandedPaths, viewportLogical);

    foreach (var (node, pos) in layout)
    {
        var nodeRect = new SKRect(pos.X, pos.Y,
            pos.X + TreeLayout.NodeWidth, pos.Y + TreeLayout.NodeHeight);

        // ビューポート外はスキップ
        if (!viewportLogical.IsEmpty && !viewportLogical.IntersectsWith(nodeRect))
            continue;

        DrawNode(canvas, node, pos, hoveredNode == node, expandedPaths, loadingNodePath);
    }

    canvas.Restore();
}
```

---

## 8. 確認事項

- [ ] 大きなフォルダーを開いても UI がフリーズしないこと
- [ ] 展開中にスピナーが回転して表示されること
- [ ] ホバーするとノードがハイライトされること
- [ ] ツールバーのボタンで別フォルダーを開けること
- [ ] タイトルバーにパスが表示されること
- [ ] フォルダー選択をキャンセルしても前の状態が維持されること
