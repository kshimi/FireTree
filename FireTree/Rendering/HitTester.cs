using System.Collections.Generic;
using FireTree.Models;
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
