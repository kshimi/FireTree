using System.Collections.Generic;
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
