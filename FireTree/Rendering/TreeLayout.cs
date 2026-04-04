using System.Collections.Generic;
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
