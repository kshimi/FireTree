using System.Collections.Generic;
using FireTree.Models;
using SkiaSharp;

namespace FireTree.Rendering;

public sealed class TreeRenderer
{
    // --- カラーパレット（ライトテーマ基準、ステップ7でテーマ対応） ---
    private static readonly SKColor ColorNodeBg      = new(0xFF2D2D2D);
    private static readonly SKColor ColorNodeBgHover = new(0xFF3A3A3A);
    private static readonly SKColor ColorNodeBorder  = new(0xFF555555);
    private static readonly SKColor ColorEdge        = new(0xFF888888);
    private static readonly SKColor ColorText        = new(0xFFE8E8E8);
    private static readonly SKColor ColorExpandIcon  = new(0xFFAAAAAA);
    private static readonly SKColor ColorSpinner     = new(0xFF6AB4F5);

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
    /// ツリー全体を描画する。viewMatrix はズーム・パン変換。
    /// canvasSize が指定された場合はビューポート外ノードをカリングする。
    /// </summary>
    public void Draw(
        SKCanvas canvas,
        FileNode root,
        Dictionary<FileNode, SKPoint> layout,
        HashSet<string> expandedPaths,
        SKMatrix viewMatrix,
        SKSize canvasSize = default,
        FileNode? hoveredNode = null,
        string? loadingNodePath = null,
        float spinnerAngle = 0f)
    {
        // ビューポート矩形（スクリーン座標）を論理座標に逆変換してカリングに使う
        SKRect viewportLogical = default;
        if (!canvasSize.IsEmpty && viewMatrix.TryInvert(out var inv))
        {
            viewportLogical = inv.MapRect(
                new SKRect(0, 0, canvasSize.Width, canvasSize.Height));
        }

        canvas.Save();
        canvas.Concat(ref viewMatrix);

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
                loadingNodePath, spinnerAngle);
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
        HashSet<string> expandedPaths,
        string? loadingNodePath,
        float spinnerAngle)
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

        // ローディングスピナー（読み込み中のノード）
        if (node.FullPath == loadingNodePath)
        {
            DrawLoadingSpinner(canvas, pos, spinnerAngle);
        }
        else if (node.IsDirectory && (node.Children.Count > 0 || node.HasUnloadedChildren))
        {
            // 展開矢印（ディレクトリかつ子がある場合）
            DrawExpandIcon(canvas, pos, expandedPaths.Contains(node.FullPath));
        }
    }

    private void DrawLoadingSpinner(SKCanvas canvas, SKPoint nodePos, float spinnerAngle)
    {
        float cx = nodePos.X + TreeLayout.NodeWidth - 14f;
        float cy = nodePos.Y + TreeLayout.NodeHeight / 2f;
        float radius = 6f;

        using var paint = new SKPaint
        {
            Color = ColorSpinner,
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
