# ステップ 3: 静的ツリー描画

**マイルストーン**: フォルダーを選択するとツリーがグラフィカルに表示される

## 目的

- `TreeLayout` でノード座標を計算する
- `TreeRenderer` で SkiaSharp によりノードとエッジを描画する
- `TreeCanvasControl` に切り出してメインウィンドウをシンプルに保つ

---

## 1. TreeLayout.cs

`Rendering/TreeLayout.cs` を作成する。  
Walker's algorithm（Reingold-Tilford 改良版）の簡易実装でノードを配置する。  
**水平方向 = 深さ（depth）、垂直方向 = 兄弟順序**のトップダウンレイアウト。

### 定数

| 定数 | デフォルト値 | 説明 |
|------|-------------|------|
| `NodeWidth` | 160f | ノード矩形の幅（論理px） |
| `NodeHeight` | 36f | ノード矩形の高さ（論理px） |
| `HorizontalSpacing` | 60f | 親子間の水平間隔 |
| `VerticalSpacing` | 12f | 兄弟間の垂直間隔 |

### 実装

```csharp
using FireTree.Models;
using SkiaSharp;

namespace FireTree.Rendering;

public sealed class TreeLayout
{
    public const float NodeWidth = 160f;
    public const float NodeHeight = 36f;
    public const float HorizontalSpacing = 60f;
    public const float VerticalSpacing = 12f;

    /// <summary>
    /// 各ノードの左上座標を計算して返す。
    /// expandedPaths に含まれるノードのみ子を表示する。
    /// </summary>
    public Dictionary<FileNode, SKPoint> Calculate(
        FileNode root, HashSet<string> expandedPaths)
    {
        var result = new Dictionary<FileNode, SKPoint>();
        float currentY = 0f;
        PlaceNode(root, expandedPaths, depth: 0, ref currentY, result);
        return result;
    }

    private void PlaceNode(
        FileNode node,
        HashSet<string> expandedPaths,
        int depth,
        ref float currentY,
        Dictionary<FileNode, SKPoint> result)
    {
        float x = depth * (NodeWidth + HorizontalSpacing);
        float y = currentY;
        result[node] = new SKPoint(x, y);
        currentY += NodeHeight + VerticalSpacing;

        bool isExpanded = expandedPaths.Contains(node.FullPath);
        if (!isExpanded || node.Children.Count == 0) return;

        foreach (var child in node.Children)
        {
            PlaceNode(child, expandedPaths, depth + 1, ref currentY, result);
        }
    }
}
```

> **将来の改善**: 現在の実装は単純な縦積みレイアウト。  
> ノード数が増えて視認性が落ちる場合は Walker's algorithm（部分木の幅を考慮した圧縮配置）に置き換える。

---

## 2. TreeRenderer.cs

`Rendering/TreeRenderer.cs` を作成する。

```csharp
using FireTree.Models;
using FireTree.ViewModels;
using SkiaSharp;

namespace FireTree.Rendering;

public sealed class TreeRenderer
{
    // --- カラーパレット（ライトテーマ基準、ステップ7でテーマ対応） ---
    private static readonly SKColor ColorNodeBg       = new(0xFF2D2D2D);
    private static readonly SKColor ColorNodeBgHover  = new(0xFF3A3A3A);
    private static readonly SKColor ColorNodeBorder   = new(0xFF555555);
    private static readonly SKColor ColorEdge         = new(0xFF888888);
    private static readonly SKColor ColorText         = new(0xFFE8E8E8);
    private static readonly SKColor ColorExpandIcon   = new(0xFFAAAAAA);

    private readonly SKPaint _edgePaint = new()
    {
        Color = ColorEdge,
        StrokeWidth = 1.5f,
        IsAntialias = true,
        IsStroke = true,
    };

    private readonly SKPaint _nodeBgPaint = new()
    {
        Color = ColorNodeBg,
        IsAntialias = true,
    };

    private readonly SKPaint _nodeBorderPaint = new()
    {
        Color = ColorNodeBorder,
        StrokeWidth = 1f,
        IsAntialias = true,
        IsStroke = true,
    };

    private readonly SKPaint _textPaint = new()
    {
        Color = ColorText,
        TextSize = 13f,
        IsAntialias = true,
    };

    /// <summary>
    /// ツリー全体を描画する。viewMatrix はズーム・パン変換（ステップ4で使用）。
    /// </summary>
    public void Draw(
        SKCanvas canvas,
        FileNode root,
        Dictionary<FileNode, SKPoint> layout,
        HashSet<string> expandedPaths,
        SKMatrix viewMatrix,
        FileNode? hoveredNode = null)
    {
        canvas.Save();
        canvas.SetMatrix(viewMatrix);

        // エッジを先に描画（ノードの下に隠れる）
        DrawEdges(canvas, root, layout, expandedPaths);

        // ノードを描画
        foreach (var (node, pos) in layout)
        {
            DrawNode(canvas, node, pos, hoveredNode == node, expandedPaths);
        }

        canvas.Restore();
    }

    private void DrawEdges(
        SKCanvas canvas,
        FileNode node,
        Dictionary<FileNode, SKPoint> layout,
        HashSet<string> expandedPaths)
    {
        if (!expandedPaths.Contains(node.FullPath)) return;

        foreach (var child in node.Children)
        {
            if (!layout.TryGetValue(node, out var parentPos)) continue;
            if (!layout.TryGetValue(child, out var childPos)) continue;

            // 親ノード右端中央 → 子ノード左端中央 を L 字で接続
            float x1 = parentPos.X + TreeLayout.NodeWidth;
            float y1 = parentPos.Y + TreeLayout.NodeHeight / 2f;
            float x2 = childPos.X;
            float y2 = childPos.Y + TreeLayout.NodeHeight / 2f;
            float midX = (x1 + x2) / 2f;

            using var path = new SKPath();
            path.MoveTo(x1, y1);
            path.LineTo(midX, y1);
            path.LineTo(midX, y2);
            path.LineTo(x2, y2);
            canvas.DrawPath(path, _edgePaint);

            DrawEdges(canvas, child, layout, expandedPaths);
        }
    }

    private void DrawNode(
        SKCanvas canvas,
        FileNode node,
        SKPoint pos,
        bool isHovered,
        HashSet<string> expandedPaths)
    {
        var rect = new SKRect(pos.X, pos.Y,
            pos.X + TreeLayout.NodeWidth, pos.Y + TreeLayout.NodeHeight);

        // 背景
        _nodeBgPaint.Color = isHovered ? ColorNodeBgHover : ColorNodeBg;
        canvas.DrawRoundRect(rect, 6f, 6f, _nodeBgPaint);
        canvas.DrawRoundRect(rect, 6f, 6f, _nodeBorderPaint);

        // アイコン
        string icon = node.IsDirectory ? "📁" : "📄";
        canvas.DrawText(icon, pos.X + 8f, pos.Y + TreeLayout.NodeHeight - 10f, _textPaint);

        // ノード名（省略）
        string displayName = TruncateName(node.Name, maxChars: 18);
        canvas.DrawText(displayName, pos.X + 30f, pos.Y + TreeLayout.NodeHeight - 10f, _textPaint);

        // 展開矢印（ディレクトリかつ子がある場合）
        if (node.IsDirectory && (node.Children.Count > 0 || node.HasUnloadedChildren))
        {
            DrawExpandIcon(canvas, pos, expandedPaths.Contains(node.FullPath));
        }
    }

    private void DrawExpandIcon(SKCanvas canvas, SKPoint nodePos, bool isExpanded)
    {
        float cx = nodePos.X + TreeLayout.NodeWidth - 14f;
        float cy = nodePos.Y + TreeLayout.NodeHeight / 2f;

        using var paint = new SKPaint
        {
            Color = ColorExpandIcon,
            IsAntialias = true,
        };

        using var path = new SKPath();
        if (isExpanded)
        {
            // 下向き三角形
            path.MoveTo(cx - 5f, cy - 3f);
            path.LineTo(cx + 5f, cy - 3f);
            path.LineTo(cx, cy + 4f);
        }
        else
        {
            // 右向き三角形
            path.MoveTo(cx - 3f, cy - 5f);
            path.LineTo(cx + 4f, cy);
            path.LineTo(cx - 3f, cy + 5f);
        }
        path.Close();
        canvas.DrawPath(path, paint);
    }

    private static string TruncateName(string name, int maxChars)
    {
        return name.Length <= maxChars ? name : name[..(maxChars - 1)] + "…";
    }
}
```

---

## 3. TreeCanvasControl

`Controls/TreeCanvasControl.xaml` を作成する。

```xml
<UserControl
    x:Class="FireTree.Controls.TreeCanvasControl"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:skia="using:SkiaSharp.Views.Windows">

    <skia:SKXamlCanvas x:Name="SkiaCanvas" PaintSurface="SkiaCanvas_PaintSurface" />
</UserControl>
```

`Controls/TreeCanvasControl.xaml.cs` を作成する。

```csharp
using FireTree.Models;
using FireTree.Rendering;
using Microsoft.UI.Xaml.Controls;
using SkiaSharp;
using SkiaSharp.Views.Windows;

namespace FireTree.Controls;

public sealed partial class TreeCanvasControl : UserControl
{
    private readonly TreeRenderer _renderer = new();
    private readonly TreeLayout _layout = new();

    private FileNode? _root;
    private Dictionary<FileNode, SKPoint> _layoutCache = new();
    private HashSet<string> _expandedPaths = new();

    public TreeCanvasControl()
    {
        InitializeComponent();
    }

    /// <summary>ルートノードをセットして再描画する。</summary>
    public void SetRoot(FileNode root, HashSet<string> expandedPaths)
    {
        _root = root;
        _expandedPaths = expandedPaths;
        _layoutCache = _layout.Calculate(root, expandedPaths);
        SkiaCanvas.Invalidate();
    }

    private void SkiaCanvas_PaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        if (_root is null) return;

        // この時点では viewMatrix = 単位行列（ステップ4でズーム・パンを追加）
        _renderer.Draw(canvas, _root, _layoutCache, _expandedPaths,
            viewMatrix: SKMatrix.Identity);
    }
}
```

---

## 4. MainWindow への組み込み

`MainWindow.xaml` の `SKXamlCanvas` を `TreeCanvasControl` に置き換える。

```xml
<local:Controls.TreeCanvasControl Grid.Row="1" x:Name="TreeCanvas" />
```

`MainWindow.xaml.cs` でスキャン後に `TreeCanvas.SetRoot` を呼ぶ。

```csharp
var root = scanner.Scan(folder.Path, depth: 1);

// 起点から 1 階層を展開済み状態にする
var expandedPaths = new HashSet<string> { root.FullPath };

TreeCanvas.SetRoot(root, expandedPaths);
```

---

## 5. 確認事項

- [ ] フォルダー選択後にツリーが画面に表示されること
- [ ] ノードが矩形で描画されること
- [ ] 親子間がエッジ（線）で接続されること
- [ ] 展開矢印が表示されること
- [ ] 長いファイル名が省略されること
