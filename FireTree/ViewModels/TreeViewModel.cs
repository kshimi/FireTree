using System;
using System.Collections.Generic;
using System.Linq;
using FireTree.Models;
using FireTree.Services;

namespace FireTree.ViewModels;

public sealed class TreeViewModel
{
    private readonly FileSystemScanner _scanner = new();

    public FileNode? Root { get; private set; }

    /// <summary>展開済みノードの FullPath セット。</summary>
    public HashSet<string> ExpandedPaths { get; } = new();

    /// <summary>ツリー状態が変化したときに発行される。再描画のトリガーに使う。</summary>
    public event Action? TreeChanged;

    /// <summary>ルートをセットして初期展開状態（深さ 1）にする。</summary>
    public void SetRoot(FileNode root)
    {
        Root = root;
        ExpandedPaths.Clear();
        ExpandedPaths.Add(root.FullPath);  // ルートのみ展開
        TreeChanged?.Invoke();
    }

    /// <summary>
    /// ノードの展開/折りたたみを切り替える。
    /// 未読み込みの子がある場合はスキャンしてから展開する（同期版）。
    /// </summary>
    public void ToggleNode(FileNode node)
    {
        if (!node.IsDirectory) return;

        if (ExpandedPaths.Contains(node.FullPath))
        {
            // 折りたたみ: このノード配下をすべて閉じる
            CollapseSubtree(node);
        }
        else
        {
            // 展開: 子が未読み込みならスキャン（ステップ6で非同期化）
            if (node.HasUnloadedChildren && node.Children.Count == 0)
            {
                LoadChildren(node);
            }
            ExpandedPaths.Add(node.FullPath);
        }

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

    private void LoadChildren(FileNode node)
    {
        // 同期スキャンで子ノードを取得し、node に注入する
        // FileNode は不変のため、新しいインスタンスに置き換えてルートツリーを再構築する
        var children = _scanner.ScanChildren(node.FullPath);
        Root = Rebuild(Root!, node, new FileNode(
            node.Name, node.FullPath, node.IsDirectory,
            children: children, hasUnloadedChildren: false));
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
