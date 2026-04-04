using System;
using System.Collections.Generic;
using FireTree.Models;
using FireTree.Rendering;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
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

    // ズーム・パン状態
    private SKMatrix _viewMatrix = SKMatrix.Identity;
    private bool _isDragging;
    private SKPoint _dragStart;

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

    /// <summary>ビューをリセットして初期状態に戻す。</summary>
    public void ResetView()
    {
        _viewMatrix = SKMatrix.Identity;
        SkiaCanvas.Invalidate();
    }

    private void SkiaCanvas_PaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        if (_root is null) return;

        _renderer.Draw(canvas, _root, _layoutCache, _expandedPaths,
            viewMatrix: _viewMatrix);
    }

    private void SkiaCanvas_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(SkiaCanvas);
        if (!point.Properties.IsLeftButtonPressed) return;

        _isDragging = true;
        _dragStart = ToLogical(point.Position);
        SkiaCanvas.CapturePointer(e.Pointer);
    }

    private void SkiaCanvas_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDragging) return;

        var point = e.GetCurrentPoint(SkiaCanvas);
        var current = ToLogical(point.Position);

        float dx = current.X - _dragStart.X;
        float dy = current.Y - _dragStart.Y;

        _viewMatrix = SKMatrix.CreateTranslation(dx, dy).PostConcat(_viewMatrix);
        _dragStart = current;

        SkiaCanvas.Invalidate();
    }

    private void SkiaCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _isDragging = false;
        SkiaCanvas.ReleasePointerCapture(e.Pointer);
    }

    private void SkiaCanvas_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(SkiaCanvas);
        var pivot = ToLogical(point.Position);

        float delta = point.Properties.MouseWheelDelta;
        float scaleFactor = delta > 0 ? 1.1f : 1f / 1.1f;

        // 現在のスケールを取得してクランプチェック
        float currentScale = MathF.Sqrt(
            _viewMatrix.ScaleX * _viewMatrix.ScaleX +
            _viewMatrix.SkewY  * _viewMatrix.SkewY);

        float newScale = currentScale * scaleFactor;
        if (newScale < 0.1f || newScale > 5.0f) return;

        // pivot を固定したままスケール変更
        var toOrigin = SKMatrix.CreateTranslation(-pivot.X, -pivot.Y);
        var scale    = SKMatrix.CreateScale(scaleFactor, scaleFactor);
        var toScreen = SKMatrix.CreateTranslation(pivot.X, pivot.Y);

        var scaleAroundPivot = toOrigin.PostConcat(scale).PostConcat(toScreen);
        _viewMatrix = scaleAroundPivot.PostConcat(_viewMatrix);

        SkiaCanvas.Invalidate();
    }

    private static SKPoint ToLogical(Windows.Foundation.Point p)
        => new((float)p.X, (float)p.Y);
}
