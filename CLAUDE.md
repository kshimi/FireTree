# FireTree

WinUI 3 を使用した Windows デスクトップアプリ。

## プロジェクト構成

```
FireTree/
├── FireTree.slnx              # ソリューションファイル
├── FireTree/                  # メインプロジェクト
│   ├── App.xaml / App.xaml.cs
│   ├── MainWindow.xaml / MainWindow.xaml.cs
│   ├── Package.appxmanifest   # MSIX パッケージマニフェスト
│   ├── Assets/                # アイコン・スプラッシュ画像
│   └── Properties/
│       └── PublishProfiles/   # win-x86 / win-x64 / win-arm64
└── docs/                      # ドキュメント
```

## 技術スタック

| 項目 | 内容 |
|------|------|
| フレームワーク | .NET 8 (`net8.0-windows10.0.19041.0`) |
| UI フレームワーク | WinUI 3 (Windows App SDK 1.8) |
| 言語 | C# (Nullable enable) |
| パッケージング | Single-project MSIX |
| 対象プラットフォーム | x86 / x64 / ARM64 |
| 最低 OS バージョン | Windows 10 1809 (10.0.17763.0) |

## 主要パッケージ

- `Microsoft.WindowsAppSDK` 1.8.260317003
- `Microsoft.Windows.SDK.BuildTools` 10.0.28000.1721

## 特記事項

- `MicaBackdrop` を MainWindow に適用済み
- `systemAIModels` ケーパビリティが宣言済み（Windows AI / Phi Silica 利用を想定）
- `runFullTrust` ケーパビリティ付き

## ビルド

Visual Studio 2022 でソリューション (`FireTree.slnx`) を開き、プラットフォームを `x64` に設定してビルドする。  
MSBuild でのビルドは `win-x64` など RuntimeIdentifier を明示する必要がある。

```
dotnet build FireTree/FireTree.csproj -p:Platform=x64
```

## コーディング規約

- XAML の名前空間プレフィックスは既存ファイルに合わせる（`xmlns:local="using:FireTree"` など）
- コードビハインド (`*.xaml.cs`) は最小限に留め、ロジックは別クラスに分離する
- `Nullable` が有効なので `?` アノテーションを適切に付与する
