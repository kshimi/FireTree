# ステップ 7: 仕上げ

**マイルストーン**: テーマ対応・UX 改善によりリリース品質に仕上げる

## 目的

- ダーク・ライトテーマに対応したカラーパレットを適用する
- MicaBackdrop との視覚的な調和を取る
- ウィンドウ最小サイズ・初期サイズを設定する
- その他の UX 細部を整える

---

## 1. テーマ対応カラーパレット

`Rendering/ThemeColors.cs` を作成し、ダーク・ライト両テーマの色を定義する。

```csharp
using SkiaSharp;

namespace FireTree.Rendering;

public static class ThemeColors
{
    public static class Dark
    {
        public static readonly SKColor NodeBackground  = new(0xCC2A2A2A);
        public static readonly SKColor NodeHover       = new(0xCC3E3E3E);
        public static readonly SKColor NodeBorder      = new(0xFF484848);
        public static readonly SKColor Edge            = new(0xFF606060);
        public static readonly SKColor Text            = new(0xFFE8E8E8);
        public static readonly SKColor TextSecondary   = new(0xFFAAAAAA);
        public static readonly SKColor ExpandIcon      = new(0xFF888888);
        public static readonly SKColor LoadingSpinner  = new(0xFF60AAFF);
    }

    public static class Light
    {
        public static readonly SKColor NodeBackground  = new(0xCCF0F0F0);
        public static readonly SKColor NodeHover       = new(0xCCE0E0E0);
        public static readonly SKColor NodeBorder      = new(0xFFCCCCCC);
        public static readonly SKColor Edge            = new(0xFFAAAAAA);
        public static readonly SKColor Text            = new(0xFF1A1A1A);
        public static readonly SKColor TextSecondary   = new(0xFF555555);
        public static readonly SKColor ExpandIcon      = new(0xFF777777);
        public static readonly SKColor LoadingSpinner  = new(0xFF0070C0);
    }
}
```

### テーマ検出

`App.Current.RequestedTheme` で現在のテーマを取得し、`TreeRenderer` に渡す。

```csharp
// TreeCanvasControl.xaml.cs
private bool IsDarkTheme()
    => ActualTheme == ElementTheme.Dark;

// PaintSurface 内
var colors = IsDarkTheme() ? ThemeColors.Dark : ThemeColors.Light;
_renderer.Draw(canvas, ..., colors: colors);
```

テーマが切り替わったとき（システム設定の変更）は `ActualThemeChanged` イベントで再描画する。

```csharp
// コンストラクタ内
ActualThemeChanged += (_, _) => SkiaCanvas.Invalidate();
```

---

## 2. MicaBackdrop との調和

MicaBackdrop はウィンドウ背景をブラー効果でぼかす。  
ノード背景色にアルファ値（半透明）を設定することで Mica が透けて見える自然な表現になる。

- `NodeBackground` のアルファ値: `0xCC`（約 80%不透明）
- `NodeHover` のアルファ値: `0xCC`（同上）

`SKXamlCanvas` 自体の背景は透明にする（デフォルトで透明）。

---

## 3. ウィンドウサイズの設定

`MainWindow.xaml.cs` で初期サイズと最小サイズを設定する。

```csharp
public MainWindow()
{
    InitializeComponent();

    // ウィンドウ初期サイズ
    AppWindow.Resize(new Windows.Graphics.SizeInt32(1024, 768));

    // 最小サイズ（AppWindow API でタイトルバーを考慮）
    AppWindow.Changed += AppWindow_Changed;
}

private void AppWindow_Changed(AppWindow sender, AppWindowChangedEventArgs args)
{
    if (!args.DidSizeChange) return;
    var size = sender.Size;
    if (size.Width < 640 || size.Height < 480)
    {
        sender.Resize(new Windows.Graphics.SizeInt32(
            Math.Max(size.Width, 640),
            Math.Max(size.Height, 480)));
    }
}
```

---

## 4. カーソル変更

ホバー時・ドラッグ時にカーソルを変更して操作をわかりやすくする。

```csharp
// ホバー時: ノード上はポインターカーソル
private void UpdateCursor(FileNode? hoveredNode)
{
    var cursor = hoveredNode is { IsDirectory: true }
        ? InputSystemCursor.Create(InputSystemCursorShape.Hand)
        : InputSystemCursor.Create(InputSystemCursorShape.Arrow);

    ProtectedCursor = cursor;
}

// ドラッグ中: グラブカーソル
private void SetDraggingCursor(bool isDragging)
{
    ProtectedCursor = isDragging
        ? InputSystemCursor.Create(InputSystemCursorShape.SizeAll)
        : InputSystemCursor.Create(InputSystemCursorShape.Arrow);
}
```

---

## 5. キーボードショートカット

| キー | 動作 |
|------|------|
| `Ctrl + O` | フォルダーを開く |
| `Ctrl + 0` (ゼロ) | ビューをリセット（等倍・中央） |
| `Escape` | 読み込みをキャンセル |

```csharp
// MainWindow.xaml.cs
protected override void OnKeyDown(KeyRoutedEventArgs e)
{
    base.OnKeyDown(e);
    var ctrl = Microsoft.UI.Input.InputKeyboardSource
        .GetKeyStateForCurrentThread(VirtualKey.Control)
        .HasFlag(CoreVirtualKeyStates.Down);

    if (ctrl && e.Key == VirtualKey.O)
        _ = PickAndLoadFolderAsync();

    if (ctrl && e.Key == VirtualKey.Number0)
        TreeCanvas.ResetView();
}
```

---

## 6. 空状態の表示

フォルダー未選択時やキャンセル時に案内テキストを表示する。

```csharp
// TreeRenderer.Draw 内
if (root is null)
{
    using var paint = new SKPaint
    {
        Color = colors.TextSecondary,
        TextSize = 14f,
        IsAntialias = true,
        TextAlign = SKTextAlign.Center,
    };
    canvas.DrawText(
        "フォルダーを開くには「フォルダーを開く」をクリックしてください",
        canvasSize.Width / 2f,
        canvasSize.Height / 2f,
        paint);
    return;
}
```

---

## 7. パッケージマニフェストの更新

`Package.appxmanifest` の表示名・説明を更新する。

```xml
<uap:VisualElements
    DisplayName="FireTree"
    Description="ディレクトリ構造をグラフィカルに表示するツール"
    ...>
```

---

## 8. 確認事項

- [ ] ダークテーマ・ライトテーマ両方で視認性が良いこと
- [ ] MicaBackdrop との半透明が自然に馴染むこと
- [ ] ウィンドウを 640×480 未満にリサイズできないこと
- [ ] ホバー時・ドラッグ時にカーソルが変わること
- [ ] `Ctrl + O` でフォルダーを開けること
- [ ] `Ctrl + 0` でビューがリセットされること
- [ ] フォルダー未選択時に案内テキストが表示されること
