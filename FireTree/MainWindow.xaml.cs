using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using SkiaSharp;
using SkiaSharp.Views.Windows;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace FireTree;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SkiaCanvas.Loaded += SkiaCanvas_Loaded;
    }

    private async void SkiaCanvas_Loaded(object sender, RoutedEventArgs e)
    {
        SkiaCanvas.Loaded -= SkiaCanvas_Loaded;
        await PickAndLoadFolderAsync();
    }

    private async Task PickAndLoadFolderAsync()
    {
        var picker = new FolderPicker();
        picker.FileTypeFilter.Add("*");

        // WinUI 3 必須: ウィンドウハンドルを設定
        var hwnd = WindowNative.GetWindowHandle(this);
        InitializeWithWindow.Initialize(picker, hwnd);

        // IAsyncOperation<T> を Task<T> にラップ
        var tcs = new TaskCompletionSource<StorageFolder?>();
        IAsyncOperation<StorageFolder> asyncOp = picker.PickSingleFolderAsync();
        asyncOp.Completed = (op, status) =>
        {
            if (status == AsyncStatus.Completed)
                tcs.TrySetResult(op.GetResults());
            else
                tcs.TrySetResult(null);
        };

        var folder = await tcs.Task;
        if (folder is null) return;

        // スキャン確認（ステップ3でツリー描画に置き換える）
        var scanner = new Services.FileSystemScanner();
        var root = scanner.Scan(folder.Path, depth: 1);
        System.Diagnostics.Debug.WriteLine($"Root: {root.Name}, Children: {root.Children.Count}");
    }

    private void SkiaCanvas_PaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        // 動作確認用: テキストを描画
        using var typeface = SKTypeface.FromFamilyName("Yu Gothic UI",
            SKFontStyleWeight.Normal, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
            ?? SKTypeface.FromFamilyName("Meiryo")
            ?? SKTypeface.Default;
        using var paint = new SKPaint
        {
            Color = SKColors.Gray,
            TextSize = 16,
            IsAntialias = true,
            Typeface = typeface,
        };
        canvas.DrawText("FireTree - SkiaSharp 動作確認", 20, 40, paint);
    }
}
