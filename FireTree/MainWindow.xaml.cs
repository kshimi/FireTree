using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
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
        TreeCanvas.Loaded += TreeCanvas_Loaded;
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

        var scanner = new Services.FileSystemScanner();
        var root = scanner.Scan(folder.Path, depth: 1);

        // 起点から 1 階層を展開済み状態にする
        var expandedPaths = new HashSet<string> { root.FullPath };

        TreeCanvas.SetRoot(root, expandedPaths);
    }
}
