using System;
using System.Threading.Tasks;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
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

        // 初期ウィンドウサイズ
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1024, 768));

        // 最小サイズの強制
        AppWindow.Changed += AppWindow_Changed;

        TreeCanvas.Loaded += TreeCanvas_Loaded;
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

    private async void TreeCanvas_Loaded(object sender, RoutedEventArgs e)
    {
        TreeCanvas.Loaded -= TreeCanvas_Loaded;
        await PickAndLoadFolderAsync();
    }

    private async void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        await PickAndLoadFolderAsync();
    }

    private void ResetViewButton_Click(object sender, RoutedEventArgs e)
    {
        TreeCanvas.ResetView();
    }

    private void OpenFolder_Accelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        _ = PickAndLoadFolderAsync();
    }

    private void ResetView_Accelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        TreeCanvas.ResetView();
    }

    private void Cancel_Accelerator(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        TreeCanvas.CancelLoad();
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

        PathLabel.Text = folder.Path;
        Title = $"FireTree - {folder.Path}";

        await TreeCanvas.LoadRootAsync(folder.Path);
    }
}
