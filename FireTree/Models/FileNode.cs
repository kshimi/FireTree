using System;
using System.Collections.Generic;

namespace FireTree.Models;

public sealed class FileNode
{
    public string Name { get; }
    public string FullPath { get; }
    public bool IsDirectory { get; }

    /// <summary>走査済みの子ノード。未展開の場合は空リスト。</summary>
    public IReadOnlyList<FileNode> Children { get; }

    /// <summary>子が存在するがまだ読み込んでいない場合 true。</summary>
    public bool HasUnloadedChildren { get; }

    public FileNode(
        string name,
        string fullPath,
        bool isDirectory,
        IReadOnlyList<FileNode>? children = null,
        bool hasUnloadedChildren = false)
    {
        Name = name;
        FullPath = fullPath;
        IsDirectory = isDirectory;
        Children = children ?? Array.Empty<FileNode>();
        HasUnloadedChildren = hasUnloadedChildren;
    }
}
