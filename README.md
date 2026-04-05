# FireTree

ディレクトリ構造をグラフィカルなツリーとして表示する Windows デスクトップアプリです。

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-blue)
![.NET](https://img.shields.io/badge/.NET-8.0-purple)
![WinUI](https://img.shields.io/badge/WinUI-3-blueviolet)

## 概要

フォルダーを選択すると、そのディレクトリ配下のツリー構造を SkiaSharp によるカスタム Canvas でグラフィカル表示します。マウスによるズーム・パン操作やノードの展開・折りたたみが可能です。

## 機能

- フォルダー選択ダイアログでルートディレクトリを指定
- ディレクトリ構造をグラフィカルなツリーとして描画
- マウスホイールによるズーム、ドラッグによるパン
- ノードのクリックで展開・折りたたみ
- デフォルトでルートから 1 段階展開した状態で表示
- 非同期スキャン（キャンセル対応）
- ライト／ダークテーマ対応（Mica バックドロップ）

## キーボードショートカット

| キー | 操作 |
|------|------|
| `Ctrl+O` | フォルダーを開く |
| `Ctrl+0` | ビューをリセット |
| `Escape` | 読み込みをキャンセル |

## 動作環境

- Windows 10 1809 (10.0.17763.0) 以降
- x86 / x64 / ARM64

## 技術スタック

| 項目 | 内容 |
|------|------|
| フレームワーク | .NET 8 |
| UI フレームワーク | WinUI 3 (Windows App SDK 1.8) |
| 描画エンジン | SkiaSharp 2.88.9 |
| 言語 | C# |
| パッケージング | Single-project MSIX |

## ビルド方法

### 必要なもの

- Visual Studio 2022 (17.x 以降)
- Windows App SDK ワークロード

### ビルド手順

```bash
# Visual Studio でビルドする場合
# FireTree.slnx を開き、プラットフォームを x64 に設定して実行

# コマンドラインでビルドする場合
dotnet build FireTree/FireTree.csproj -p:Platform=x64
```

## プロジェクト構成

```
FireTree/
├── Models/
│   └── FileNode.cs            # ファイル・ディレクトリのデータモデル
├── Services/
│   └── FileSystemScanner.cs   # 非同期ディレクトリスキャン
├── ViewModels/
│   └── TreeViewModel.cs       # ツリー状態管理
├── Rendering/
│   ├── TreeLayout.cs          # ノード座標計算
│   ├── TreeRenderer.cs        # SkiaSharp 描画
│   └── HitTester.cs           # マウスヒットテスト
└── Controls/
    ├── TreeCanvasControl.xaml  # カスタムコントロール
    └── TreeCanvasControl.xaml.cs
```

## ライセンス

MIT
