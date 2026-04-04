using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FireTree.Models;
using FireTree.Rendering;
using FireTree.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using SkiaSharp;
using SkiaSharp.Views.Windows;

namespace FireTree.Controls;

public sealed partial class TreeCanvasControl : UserControl
{
    private readonly TreeRenderer _renderer = new();
    private readonly TreeLayout _layout = new();
    private readonly HitTester _hitTester = new();
    private readonly TreeViewModel _viewModel = new();

    private Dictionary<FileNode, SKPoint> _layoutCache = new();

    // ズーム・パン状態
    private SKMatrix _viewMatrix = SKMatrix.Identity;
    private bool _isDragging;
    private SKPoint _dragStart;
    private SKPoint _pressedAt;
    private const float ClickThreshold = 5f;  // 論理px

    // ホバー状態
    private FileNode? _hoveredNode;

    // スピナーアニメーション
    private float _spinnerAngle;
    private readonly DispatcherTimer _spinnerTimer = new()
        { Interval = TimeSpan.FromMilliseconds(50) };

    public TreeCanvasControl()
    {
        InitializeComponent();
        _viewModel.TreeChanged += OnTreeChanged;

        _spinnerTimer.Tick += (_, _) =>
        {
            if (_viewModel.LoadingNodePath is not null)
            {
                _spinnerAngle = (_spinnerAngle + 20f) % 360f;
                SkiaCanvas.Invalidate();
            }
        };
        _spinnerTimer.Start();
    }

    /// <summary>ルートパスを非同期でスキャンして表示する。</summary>
    public async Task LoadRootAsync(string rootPath)
    {
        _viewMatrix = SKMatrix.Identity;
        _hoveredNode = null;
        await _viewModel.SetRootAsync(rootPath);
    }

    /// <summary>ビューをリセットして初期状態に戻す。</summary>
    public void ResetView()
    {
        _viewMatrix = SKMatrix.Identity;
        SkiaCanvas.Invalidate();
    }

    private void OnTreeChanged()
    {
        if (_viewModel.Root is null) return;
        _layoutCache = _layout.Calculate(_viewModel.Root, _viewModel.ExpandedPaths);
        SkiaCanvas.Invalidate();
    }

    private void SkiaCanvas_PaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        if (_viewModel.Root is null) return;

        // DIP 単位のサイズを渡す（e.Info は物理ピクセルなので使わない）
        var canvasSize = new SKSize((float)SkiaCanvas.ActualWidth, (float)SkiaCanvas.ActualHeight);
        _renderer.Draw(canvas, _viewModel.Root, _layoutCache, _viewModel.ExpandedPaths,
            viewMatrix: _viewMatrix,
            canvasSize: canvasSize,
            hoveredNode: _hoveredNode,
            loadingNodePath: _viewModel.LoadingNodePath,
            spinnerAngle: _spinnerAngle);
    }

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

        if (point.Properties.IsLeftButtonPressed)
        {
            float dist = SKPoint.Distance(current, _pressedAt);
            if (!_isDragging && dist > ClickThreshold)
            {
                _isDragging = true;
                // ドラッグ開始時にホバーをクリア
                if (_hoveredNode is not null)
                {
                    _hoveredNode = null;
                    SkiaCanvas.Invalidate();
                }
            }

            if (_isDragging)
            {
                float dx = current.X - _dragStart.X;
                float dy = current.Y - _dragStart.Y;
                _viewMatrix = SKMatrix.CreateTranslation(dx, dy).PostConcat(_viewMatrix);
                _dragStart = current;
                SkiaCanvas.Invalidate();
                return;
            }
        }

        // ホバー更新（ドラッグ中でない場合）
        var hit = _hitTester.HitTest(current, _viewMatrix, _layoutCache);
        if (hit != _hoveredNode)
        {
            _hoveredNode = hit;
            SkiaCanvas.Invalidate();
        }
    }

    private async void SkiaCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        var point = e.GetCurrentPoint(SkiaCanvas);
        var released = ToLogical(point.Position);

        if (!_isDragging)
        {
            // シングルクリック: ヒットテスト → ToggleNodeAsync
            var hit = _hitTester.HitTest(released, _viewMatrix, _layoutCache);
            if (hit is not null)
            {
                await _viewModel.ToggleNodeAsync(hit);
            }
        }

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
