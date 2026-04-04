# ステップ 4: ズーム・パン

**マイルストーン**: マウスホイールでズーム、ドラッグでパン操作ができる

## 目的

`SKMatrix` による変換行列をマウス入力で更新し、任意のズーム・パン操作を実現する。

---

## 設計方針

`SKMatrix viewMatrix` を `TreeCanvasControl` で保持する。  
描画時に `canvas.SetMatrix(viewMatrix)` を呼ぶだけで全ノード・エッジに変換が適用される。

| 操作 | 実装 |
|------|------|
| マウスホイール上下 | カーソル位置を中心に拡大・縮小 |
| 左ボタンドラッグ | 平行移動 |
| ヒットテスト | `viewMatrix.Invert()` で逆変換して論理座標に戻す |

**スケール範囲**: 0.1x 〜 5.0x でクランプする。

---

## 1. TreeCanvasControl.xaml.cs の更新

### フィールド追加

```csharp
// ズーム・パン状態
private SKMatrix _viewMatrix = SKMatrix.Identity;
private bool _isDragging;
private SKPoint _dragStart;       // ドラッグ開始時の論理座標（逆変換後）
private SKPoint _matrixAtDragStart; // ドラッグ開始時の translate 値
```

### PointerPressed（パン開始）

```csharp
private void SkiaCanvas_PointerPressed(object sender, PointerRoutedEventArgs e)
{
    var point = e.GetCurrentPoint(SkiaCanvas);
    if (!point.Properties.IsLeftButtonPressed) return;

    _isDragging = true;
    _dragStart = ToLogical(point.Position);
    SkiaCanvas.CapturePointer(e.Pointer);
}

private SKPoint ToLogical(Windows.Foundation.Point p)
    => new((float)p.X, (float)p.Y);
```

### PointerMoved（パン中）

```csharp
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
```

### PointerReleased（パン終了）

```csharp
private void SkiaCanvas_PointerReleased(object sender, PointerRoutedEventArgs e)
{
    _isDragging = false;
    SkiaCanvas.ReleasePointerCapture(e.Pointer);
}
```

### PointerWheelChanged（ズーム）

カーソル位置を不動点として拡大・縮小する。

```csharp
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
    // 手順: pivot を原点に移動 → スケール → 元に戻す → 既存行列に合成
    var toOrigin = SKMatrix.CreateTranslation(-pivot.X, -pivot.Y);
    var scale    = SKMatrix.CreateScale(scaleFactor, scaleFactor);
    var toScreen = SKMatrix.CreateTranslation(pivot.X, pivot.Y);

    var scaleAroundPivot = toOrigin.PostConcat(scale).PostConcat(toScreen);
    _viewMatrix = scaleAroundPivot.PostConcat(_viewMatrix);

    SkiaCanvas.Invalidate();
}
```

---

## 2. PaintSurface への viewMatrix 適用

```csharp
private void SkiaCanvas_PaintSurface(object sender, SKPaintSurfaceEventArgs e)
{
    var canvas = e.Surface.Canvas;
    canvas.Clear(SKColors.Transparent);

    if (_root is null) return;

    _renderer.Draw(canvas, _root, _layoutCache, _expandedPaths,
        viewMatrix: _viewMatrix);  // ← viewMatrix を渡す
}
```

---

## 3. XAML でのイベント登録

```xml
<skia:SKXamlCanvas
    x:Name="SkiaCanvas"
    PaintSurface="SkiaCanvas_PaintSurface"
    PointerPressed="SkiaCanvas_PointerPressed"
    PointerMoved="SkiaCanvas_PointerMoved"
    PointerReleased="SkiaCanvas_PointerReleased"
    PointerWheelChanged="SkiaCanvas_PointerWheelChanged" />
```

---

## 4. ビューのリセット機能

ツールバーにリセットボタンを追加し、行列を初期状態に戻せるようにする。

```csharp
public void ResetView()
{
    _viewMatrix = SKMatrix.Identity;
    SkiaCanvas.Invalidate();
}
```

---

## 5. 確認事項

- [ ] マウスホイールで拡大・縮小できること
- [ ] ズームはカーソル位置を中心に行われること
- [ ] 左ドラッグでパン移動ができること
- [ ] スケール 0.1x 未満・5.0x 超にならないこと
- [ ] ズーム・パン後もノードのヒットテストが正しく機能すること（ステップ5で確認）
