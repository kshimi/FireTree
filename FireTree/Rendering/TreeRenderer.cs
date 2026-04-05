using System.Collections.Generic;
using FireTree.Models;
using SkiaSharp;

namespace FireTree.Rendering;

public sealed class TreeRenderer
{
    // 日本語対応フォント（Yu Gothic UI → Meiryo → 既定の順でフォールバック）
    private static readonly SKTypeface s_typeface = CreateTypeface();

    private static SKTypeface CreateTypeface()
    {
        var mgr = SKFontManager.Default;
        return mgr.MatchFamily("Yu Gothic UI")
            ?? mgr.MatchFamily("Meiryo UI")
            ?? mgr.MatchFamily("Meiryo")
            ?? mgr.MatchFamily("MS Gothic")
            ?? SKTypeface.Default;
    }

    private readonly SKPaint _edgePaint = new()
    {
        StrokeWidth = 1.5f,
        IsAntialias = true,
        IsStroke = true,
    };

    private readonly SKPaint _nodeBgPaint = new()
    {
        IsAntialias = true,
    };

    private readonly SKPaint _nodeBorderPaint = new()
    {
        StrokeWidth = 1f,
        IsAntialias = true,
        IsStroke = true,
    };

    private readonly SKPaint _textPaint = new()
    {
        TextSize = 13f,
        IsAntialias = true,
        Typeface = s_typeface,
    };

    /// <summary>
    /// ツリー全体を描画する。root が null の場合は案内テキストを表示する。
    /// viewMatrix はズーム・パン変換。canvasSize が指定された場合はビューポート外ノードをカリングする。
    /// </summary>
    public void Draw(
        SKCanvas canvas,
        FileNode? root,
        Dictionary<FileNode, SKPoint> layout,
        HashSet<string> expandedPaths,
        SKMatrix viewMatrix,
        ColorSet colors,
        SKSize canvasSize = default,
        FileNode? hoveredNode = null,
        string? loadingNodePath = null,
        float spinnerAngle = 0f)
    {
        if (root is null)
        {
            DrawEmptyState(canvas, canvasSize, colors);
            return;
        }

        _edgePaint.Color      = colors.Edge;
        _nodeBorderPaint.Color = colors.NodeBorder;
        _textPaint.Color      = colors.Text;

        // ビューポート矩形（スクリーン座標）を論理座標に逆変換してカリングに使う
        SKRect viewportLogical = default;
        if (!canvasSize.IsEmpty && viewMatrix.TryInvert(out var inv))
        {
            viewportLogical = inv.MapRect(
                new SKRect(0, 0, canvasSize.Width, canvasSize.Height));
        }

        canvas.Save();
        canvas.SetMatrix(viewMatrix);

        // エッジを先に描画（ノードの下に隠れる）
        DrawEdges(canvas, root, layout, expandedPaths);

        // ノードを描画（カリング付き）
        foreach (var (node, pos) in layout)
        {
            if (!viewportLogical.IsEmpty)
            {
                var nodeRect = new SKRect(pos.X, pos.Y,
                    pos.X + TreeLayout.NodeWidth, pos.Y + TreeLayout.NodeHeight);
                if (!viewportLogical.IntersectsWith(nodeRect))
                    continue;
            }

            DrawNode(canvas, node, pos, hoveredNode == node, expandedPaths,
                loadingNodePath, spinnerAngle, colors);
        }

        canvas.Restore();
    }

    private void DrawEmptyState(SKCanvas canvas, SKSize canvasSize, ColorSet colors)
    {
        using var paint = new SKPaint
        {
            Color = colors.TextSecondary,
            TextSize = 14f,
            IsAntialias = true,
            TextAlign = SKTextAlign.Center,
            Typeface = s_typeface,
        };
        canvas.DrawText(
            "フォルダーを開くには「フォルダーを開く」をクリックしてください",
            canvasSize.Width / 2f,
            canvasSize.Height / 2f,
            paint);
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
        HashSet<string> expandedPaths,
        string? loadingNodePath,
        float spinnerAngle,
        ColorSet colors)
    {
        var rect = new SKRect(pos.X, pos.Y,
            pos.X + TreeLayout.NodeWidth, pos.Y + TreeLayout.NodeHeight);

        // 背景
        _nodeBgPaint.Color = isHovered ? colors.NodeHover : colors.NodeBackground;
        canvas.DrawRoundRect(rect, 6f, 6f, _nodeBgPaint);
        canvas.DrawRoundRect(rect, 6f, 6f, _nodeBorderPaint);

        // アイコン（フォント非依存の描画）
        float iconCx = pos.X + 13f;
        float iconCy = pos.Y + TreeLayout.NodeHeight / 2f;
        if (node.IsDirectory)
            DrawFolderIcon(canvas, iconCx, iconCy, colors.ExpandIcon);
        else
            DrawFileIcon(canvas, iconCx, iconCy, colors.TextSecondary);

        // ノード名（省略）
        string displayName = TruncateName(node.Name, maxChars: 18);
        canvas.DrawText(displayName, pos.X + 26f, pos.Y + TreeLayout.NodeHeight - 10f, _textPaint);

        // ローディングスピナー（読み込み中のノード）
        if (node.FullPath == loadingNodePath)
        {
            DrawLoadingSpinner(canvas, pos, spinnerAngle, colors.LoadingSpinner);
        }
        else if (node.IsDirectory && (node.Children.Count > 0 || node.HasUnloadedChildren))
        {
            // 展開矢印（ディレクトリかつ子がある場合）
            DrawExpandIcon(canvas, pos, expandedPaths.Contains(node.FullPath), colors.ExpandIcon);
        }
    }

    /// <summary>フォルダーアイコンを描画する（フォント非依存）。</summary>
    private static void DrawFolderIcon(SKCanvas canvas, float cx, float cy, SKColor color)
    {
        // タブ付きフォルダーを 2 つの角丸矩形で表現
        using var paint = new SKPaint { Color = color, IsAntialias = true };

        // ボディ (10 x 8)
        float bx = cx - 5f;
        float by = cy - 3f;
        canvas.DrawRoundRect(new SKRect(bx, by, bx + 10f, by + 8f), 1.5f, 1.5f, paint);

        // タブ (4 x 2.5)
        canvas.DrawRoundRect(new SKRect(bx, by - 2.5f, bx + 5f, by + 0.5f), 1f, 1f, paint);
    }

    /// <summary>ファイルアイコンを描画する（フォント非依存）。</summary>
    private static void DrawFileIcon(SKCanvas canvas, float cx, float cy, SKColor color)
    {
        using var borderPaint = new SKPaint
        {
            Color = color,
            IsAntialias = true,
            IsStroke = true,
            StrokeWidth = 1.2f,
        };
        using var fillPaint = new SKPaint
        {
            Color = color.WithAlpha(40),
            IsAntialias = true,
        };

        // ページ形状 (10 x 12) — 右上に折り返し
        float bx = cx - 5f;
        float by = cy - 6f;
        float w = 10f;
        float h = 12f;
        float fold = 3f;

        using var path = new SKPath();
        path.MoveTo(bx, by);
        path.LineTo(bx + w - fold, by);
        path.LineTo(bx + w, by + fold);
        path.LineTo(bx + w, by + h);
        path.LineTo(bx, by + h);
        path.Close();

        canvas.DrawPath(path, fillPaint);
        canvas.DrawPath(path, borderPaint);

        // 折り返し線
        using var foldPath = new SKPath();
        foldPath.MoveTo(bx + w - fold, by);
        foldPath.LineTo(bx + w - fold, by + fold);
        foldPath.LineTo(bx + w, by + fold);
        canvas.DrawPath(foldPath, borderPaint);
    }

    private static void DrawLoadingSpinner(SKCanvas canvas, SKPoint nodePos, float spinnerAngle, SKColor color)
    {
        float cx = nodePos.X + TreeLayout.NodeWidth - 14f;
        float cy = nodePos.Y + TreeLayout.NodeHeight / 2f;
        float radius = 6f;

        using var paint = new SKPaint
        {
            Color = color,
            StrokeWidth = 2f,
            IsStroke = true,
            IsAntialias = true,
        };

        canvas.DrawArc(
            new SKRect(cx - radius, cy - radius, cx + radius, cy + radius),
            startAngle: spinnerAngle,
            sweepAngle: 270f,
            useCenter: false,
            paint);
    }

    private static void DrawExpandIcon(SKCanvas canvas, SKPoint nodePos, bool isExpanded, SKColor color)
    {
        float cx = nodePos.X + TreeLayout.NodeWidth - 14f;
        float cy = nodePos.Y + TreeLayout.NodeHeight / 2f;

        using var paint = new SKPaint
        {
            Color = color,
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
