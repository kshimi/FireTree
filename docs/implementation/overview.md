# FireTree 実装概要

## アーキテクチャ方針

- **描画エンジン**: SkiaSharp (`SKXamlCanvas`) によるカスタム Canvas 描画
- **ズーム・パン**: `SKMatrix` による変換行列管理
- **状態管理**: 軽量 MVVM（外部ライブラリなし）
- **ディレクトリ走査**: `Task.Run` + `CancellationToken` による非同期処理

## ファイル構成（最終形）

```
FireTree/
├── Models/
│   └── FileNode.cs
├── Services/
│   └── FileSystemScanner.cs
├── ViewModels/
│   └── TreeViewModel.cs
├── Rendering/
│   ├── TreeLayout.cs
│   ├── TreeRenderer.cs
│   └── HitTester.cs
└── Controls/
    ├── TreeCanvasControl.xaml
    └── TreeCanvasControl.xaml.cs
```

## 実装ステップ一覧

| ステップ | ドキュメント | マイルストーン |
|---|---|---|
| 1 | [SkiaSharp セットアップ](./step1-skiasharp-setup.md) | アプリが起動して Canvas に背景色が塗れる |
| 2 | [フォルダー選択とデータモデル](./step2-folder-picker-data-model.md) | フォルダー選択 → スキャン結果を確認できる |
| 3 | [静的ツリー描画](./step3-static-tree-rendering.md) | ツリーが画面にグラフィカル表示される |
| 4 | [ズーム・パン](./step4-zoom-pan.md) | マウスでズーム・パン操作ができる |
| 5 | [展開・折りたたみ](./step5-expand-collapse.md) | ノードのクリックで展開/折りたたみができる |
| 6 | [非同期化と UX 改善](./step6-async-ux.md) | 全仕様を満たして快適に動作する |
| 7 | [仕上げ](./step7-polish.md) | テーマ対応・リリース品質 |

## 追加 NuGet パッケージ

```xml
<PackageReference Include="SkiaSharp" Version="2.88.9" />
<PackageReference Include="SkiaSharp.Views.WinUI" Version="2.88.9" />
```
