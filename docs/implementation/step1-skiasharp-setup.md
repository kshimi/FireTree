# ステップ 1: SkiaSharp セットアップ

**マイルストーン**: アプリが起動し、`SKXamlCanvas` に背景色が塗れる

## 目的

SkiaSharp を WinUI 3 プロジェクトに組み込み、描画の土台となる `SKXamlCanvas` が動作することを確認する。

---

## 1. NuGet パッケージ追加

`FireTree.csproj` に以下を追加する。

```xml
<ItemGroup>
  <PackageReference Include="SkiaSharp" Version="2.88.9" />
  <PackageReference Include="SkiaSharp.Views.WinUI" Version="2.88.9" />
</ItemGroup>
```

---

## 2. MainWindow.xaml の修正

`SKXamlCanvas` をウィンドウに配置して動作確認する。

```xml
<Window
    x:Class="FireTree.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:local="using:FireTree"
    xmlns:skia="using:SkiaSharp.Views.Windows"
    Title="FireTree">

    <Window.SystemBackdrop>
        <MicaBackdrop />
    </Window.SystemBackdrop>

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="48" />
            <RowDefinition Height="*" />
        </Grid.RowDefinitions>

        <!-- ツールバー（ステップ2以降で実装） -->
        <Border Grid.Row="0" Padding="8,4" />

        <!-- SkiaSharp Canvas -->
        <skia:SKXamlCanvas
            Grid.Row="1"
            x:Name="SkiaCanvas"
            PaintSurface="SkiaCanvas_PaintSurface" />
    </Grid>
</Window>
```

---

## 3. MainWindow.xaml.cs の修正

`PaintSurface` イベントハンドラーで背景色を塗り、描画が動作することを確認する。

```csharp
using Microsoft.UI.Xaml;
using SkiaSharp;
using SkiaSharp.Views.Windows;

namespace FireTree;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void SkiaCanvas_PaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        // 動作確認用: テキストを描画
        using var paint = new SKPaint
        {
            Color = SKColors.Gray,
            TextSize = 16,
            IsAntialias = true,
        };
        canvas.DrawText("FireTree - SkiaSharp 動作確認", 20, 40, paint);
    }
}
```

---

## 4. DPI 対応の考え方

`PaintSurface` の `e.Info` はデバイス物理ピクセルサイズを持つ。  
論理ピクセル（XAML 座標系）との変換には以下のスケール値を使う。

```csharp
// 物理ピクセルサイズ
var width  = e.Info.Width;
var height = e.Info.Height;

// 論理ピクセルサイズ（XAML 座標系と一致）
var logicalWidth  = SkiaCanvas.ActualWidth;
var logicalHeight = SkiaCanvas.ActualHeight;

// DPI スケール
var scaleX = width  / (float)logicalWidth;
var scaleY = height / (float)logicalHeight;
```

描画サイズ・フォントサイズは**論理ピクセル単位**で計算し、`SKPaint` や `SKRect` の値はそのまま使う。  
`SKXamlCanvas` が内部で `canvas.Scale(scaleX, scaleY)` を適用済みのため、ほとんどの場面でスケール計算は不要。  
ただし `SKPaint.TextSize` は論理ピクセルで指定すること。

---

## 5. 確認事項

- [ ] ビルドエラーが出ないこと
- [ ] アプリが起動すること
- [ ] `SKXamlCanvas` 上にテキストが表示されること
- [ ] ウィンドウリサイズ時に Canvas が追従すること
