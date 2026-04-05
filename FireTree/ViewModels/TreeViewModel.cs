using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireTree.Models;
using FireTree.Services;

namespace FireTree.ViewModels;

public sealed class TreeViewModel
{
    private readonly FileSystemScanner _scanner = new();
    private CancellationTokenSource? _loadCts;

    public FileNode? Root { get; private set; }

    /// <summary>展開済みノードの FullPath セット。</summary>
    public HashSet<string> ExpandedPaths { get; } = new();

    /// <summary>ルート読み込み中かどうか。</summary>
    public bool IsLoading { get; private set; }

    /// <summary>子を読み込み中のノードの FullPath。null なら読み込みなし。</summary>
    public string? LoadingNodePath { get; private set; }

    /// <summary>ツリー状態が変化したときに発行される。再描画のトリガーに使う。</summary>
    public event Action? TreeChanged;

    /// <summary>進行中の読み込みをキャンセルする。</summary>
    public void CancelLoad() => _loadCts?.Cancel();

    /// <summary>ルートパスを非同期でスキャンしてセットする。</summary>
    public async Task SetRootAsync(string rootPath)
    {
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();

        IsLoading = true;
        TreeChanged?.Invoke();

        try
        {
            var root = await _scanner.ScanAsync(rootPath, depth: 1, _loadCts.Token);
            Root = root;
            ExpandedPaths.Clear();
            ExpandedPaths.Add(root.FullPath);
        }
        catch (OperationCanceledException) { return; }
        finally
        {
            IsLoading = false;
        }

        TreeChanged?.Invoke();
    }

    /// <summary>
    /// ノードの展開/折りたたみを非同期で切り替える。
    /// 未読み込みの子がある場合は非同期でスキャンしてから展開する。
    /// </summary>
    public async Task ToggleNodeAsync(FileNode node)
    {
        if (!node.IsDirectory) return;

        if (ExpandedPaths.Contains(node.FullPath))
        {
            CollapseSubtree(node);
            TreeChanged?.Invoke();
            return;
        }

        if (node.HasUnloadedChildren && node.Children.Count == 0)
        {
            LoadingNodePath = node.FullPath;
            TreeChanged?.Invoke();

            try
            {
                _loadCts?.Cancel();
                _loadCts = new CancellationTokenSource();
                var children = await _scanner.ScanChildrenAsync(node.FullPath, _loadCts.Token);

                Root = Rebuild(Root!, node, new FileNode(
                    node.Name, node.FullPath, node.IsDirectory,
                    children: children,
                    hasUnloadedChildren: false));
            }
            catch (OperationCanceledException) { return; }
            finally
            {
                LoadingNodePath = null;
            }
        }

        ExpandedPaths.Add(node.FullPath);
        TreeChanged?.Invoke();
    }

    private void CollapseSubtree(FileNode node)
    {
        ExpandedPaths.Remove(node.FullPath);
        foreach (var child in node.Children)
        {
            if (child.IsDirectory)
                CollapseSubtree(child);
        }
    }

    private static FileNode Rebuild(FileNode node, FileNode target, FileNode replacement)
    {
        if (node == target) return replacement;

        var newChildren = node.Children
            .Select(c => Rebuild(c, target, replacement))
            .ToList();

        return new FileNode(node.Name, node.FullPath, node.IsDirectory,
            children: newChildren,
            hasUnloadedChildren: node.HasUnloadedChildren);
    }
}
