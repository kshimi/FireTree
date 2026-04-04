using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FireTree.Models;

namespace FireTree.Services;

public sealed class FileSystemScanner
{
    /// <summary>非同期でルートをスキャンする（UI スレッドをブロックしない）。</summary>
    public Task<FileNode> ScanAsync(
        string rootPath, int depth = 1,
        CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            return Scan(rootPath, depth);
        }, ct);
    }

    /// <summary>非同期で子ノードのみをスキャンする（遅延展開用）。</summary>
    public Task<IReadOnlyList<FileNode>> ScanChildrenAsync(
        string directoryPath,
        CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            return ScanChildren(directoryPath);
        }, ct);
    }

    /// <summary>
    /// rootPath を起点として depth 階層分スキャンする。
    /// depth=1 でルート直下の子ノードのみ読み込む（デフォルト表示用）。
    /// </summary>
    public FileNode Scan(string rootPath, int depth = 1)
    {
        var info = new DirectoryInfo(rootPath);
        return BuildNode(info, depth);
    }

    private FileNode BuildNode(FileSystemInfo info, int remainingDepth)
    {
        if (info is FileInfo file)
        {
            return new FileNode(file.Name, file.FullName, isDirectory: false);
        }

        var dir = (DirectoryInfo)info;

        if (remainingDepth <= 0)
        {
            // 子を読まずに「未読み込み」フラグだけ立てる
            bool hasChildren = HasAnyChildren(dir);
            return new FileNode(dir.Name, dir.FullName, isDirectory: true,
                hasUnloadedChildren: hasChildren);
        }

        var children = new List<FileNode>();
        try
        {
            foreach (var child in dir.EnumerateFileSystemInfos()
                                     .OrderBy(x => x is FileInfo)   // ディレクトリを先に
                                     .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                children.Add(BuildNode(child, remainingDepth - 1));
            }
        }
        catch (UnauthorizedAccessException) { /* アクセス拒否は無視 */ }
        catch (IOException) { /* IO エラーは無視 */ }

        return new FileNode(dir.Name, dir.FullName, isDirectory: true,
            children: children);
    }

    /// <summary>指定パスの直下1階層をスキャンして返す（遅延展開用）。</summary>
    public IReadOnlyList<FileNode> ScanChildren(string directoryPath)
    {
        var dir = new DirectoryInfo(directoryPath);
        var children = new List<FileNode>();

        try
        {
            foreach (var child in dir.EnumerateFileSystemInfos()
                                     .OrderBy(x => x is FileInfo)
                                     .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                children.Add(BuildNode(child, remainingDepth: 0));
            }
        }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }

        return children;
    }

    private static bool HasAnyChildren(DirectoryInfo dir)
    {
        try
        {
            return dir.EnumerateFileSystemInfos().Any();
        }
        catch
        {
            return false;
        }
    }
}
