毛男 / HairMan
マルチプラットフォームビルド手順
Unity 6000.3.10f1

■ 共通
Unity Hub の Installs → 対象バージョン → Add modules で必要な Build Support を追加します。
File → Build Profiles で対象 OS を選び、Switch Platform を実行します。
切替と再インポートが完了したら Build → Release からビルドします。
有効な Editor Build Settings のシーンを使用します。
出力先は Build/Release/<対象>/<日時>/ です。
アプリ識別子、バージョン、アイコンは Project Settings → Player で配布前に確認します。
使用素材.txt と素材クレジット確認.txt の未確認項目は公開前に解決してください。

■ macOS
Mac Build Support を導入します。macOS 上で .app を生成します。
外部配布には署名・公証の準備をしてください。Intel / Apple Silicon の対象 CPU は Player 設定で確認します。

■ Windows
Windows Build Support を導入し、Windows x86_64 を選択します。
Mac からのクロスビルド可否は使用バックエンドと導入モジュールに依存します。
Windows 実機での最終確認を推奨します。.exe と同時生成された *_Data 等をまとめて配布します。

■ Android
Android Build Support、SDK & NDK Tools、OpenJDK を導入します。
直接インストールは APK、Google Play 提出用は AAB を選びます。
ストア用は Publishing Settings でリリース用キーストアを設定し、
Target API Level とバージョンコードをストアの最新要件に合わせてください。
署名鍵とパスワードをリポジトリに入れないでください。

■ iOS
iOS Build Support を Unity Hub で追加します。macOS と Xcode が必要です。
Build → Release → iOS Xcode で Xcode プロジェクトを生成します。
Xcode の Signing & Capabilities で Team、Bundle Identifier、署名を設定します。
実機テストと Archive / 配布には Apple の署名要件を満たす必要があります。
App Store 提出時は最新の Xcode・SDK 要件を確認してください。
Android と iOS は横画面のタッチ操作 UI を使用します。

■ コマンドライン
Unity を閉じた状態で、対象の Build Support を導入して実行します。
例 macOS
/Applications/Unity/Hub/Editor/6000.3.10f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD" -buildTarget StandaloneOSX -executeMethod PlatformBuildMenu.BuildMac -logFile -
Windows は -buildTarget Win64 -executeMethod PlatformBuildMenu.BuildWindows
Android は -buildTarget Android -executeMethod PlatformBuildMenu.BuildAndroidApk または BuildAndroidAab
iOS は -buildTarget iOS -executeMethod PlatformBuildMenu.BuildIos
ビルド先を切り替えてから実行することで対象 OS のコンパイル定義を適用します。
