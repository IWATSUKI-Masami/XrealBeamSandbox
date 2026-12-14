# XrealBeamSandbox

XREAL Beam Pro + Air 2 Ultra（XREAL SDK）向けの Unity 検証プロジェクト。
動作確認用のテストシーンと、[Rehere](https://github.com/IWATSUKI-Masami/Rehere)（1枚の写真から作った3Dシーンを実物大で表示するビューア）の XREAL 版シーンが入っている。

XREAL AURA（Android XR）向けは別リポジトリ [AuraSandbox](https://github.com/IWATSUKI-Masami/AuraSandbox)。

## 構成

| 項目 | 値 |
|---|---|
| Unity | 6000.6.11f1（XREAL SDK の公式対応は 6000.0 LTS まで。6.6 は非公式だが動作確認済み）＋ Android Build Support |
| XREAL SDK | 3.1.0（`com.xreal.xr`）。`../com.xreal.xr.tar.gz` を manifest から参照する（248MB のため Git 管理外。[XREAL Developer](https://developer.xreal.com/download) から入手） |
| パッケージ | XR Interaction Toolkit 3.0.11、AR Foundation 6.7.1、XR Hands、glTFast 6.21.0、Rehere（`file:../../../Rehere/com.iwatsuki.rehere`） |
| Player | IL2CPP / ARM64 / OpenGLES3 / minSdk 29。パッケージ名 `com.hoseixr.xrealbeamsandbox` |
| 入力 | XREAL Settings の Initial Input Source。Air 2 Ultra 版は **Hands**、One Pro 版は **Controller**（シーンを作るメニューで切り替わる） |

フォルダの配置（Rehere パッケージと XREAL SDK を相対パスで読むため、この位置関係で clone する）:

```
UnityProjects/
├── Rehere/                       ← github.com/IWATSUKI-Masami/Rehere
└── XrealSDK/
    ├── com.xreal.xr.tar.gz       ← XREAL SDK（別途入手）
    └── XrealBeamSandbox/         ← このリポジトリ
```

## シーン

| シーン | 作り方 | 中身 |
|---|---|---|
| `Assets/Rehere/Scenes/RehereXreal.unity` | `Tools > Rehere > Build XREAL Scene (Hands, Air 2 Ultra)`<br>`Tools > Rehere > Build XREAL Scene (Controller, One Pro)` | Rehere。写真の3Dシーンを床に実物大で置き、物体を手（One Pro 版は Beam Pro のコントローラー）でつかんで動かせる。操作パネルと録画ボタン付き |
| `Assets/XrealSandbox/Scenes/XrealTest.unity` | `Tools > XREAL Sandbox > Build Test Scene` | 動作確認用。つかめるキューブ、ステータス HUD（FPS・トラッキング・入力） |

シーンはスクリプトで毎回同じ構成に作り直せる。One Pro には手の認識がないので、One Pro で使う APK は Controller 版のシーンでビルドする
（例：`--output-path Builds/RehereXreal_OnePro.apk`）。ビルド後は Hands 版に作り直しておくと、普段の設定に戻る。
共通パッケージ（Rehere）を変えたら、ビルド前にシーンを作り直す。

## Editor で試す（XR Device Simulator）

グラスなしで、Play Mode の中でキーボードとマウスを使って頭とコントローラーを動かせる（XRI 3.0.11 のサンプル。
`XRDeviceSimulatorSettings` で Editor の Play Mode にだけ自動で出る設定にしてあり、APK には入らない）。
AURA 版の XR Interaction Simulator（XRI 3.1 以降）より古い型で、操作も少し違う。

1. `Assets/Rehere/Scenes/RehereXreal.unity`（またはテストシーン）を開いて ▶
2. Game ビューをクリックしてから操作する。左にキー一覧が出る（右上の − で畳める）

| 操作 | キー |
|---|---|
| 動かす対象 | `U` 頭、`T` 左コントローラー、`Y` 右コントローラー（`T` / `Y` はトグル、Tab で順に切り替え） |
| 移動（前後左右・上下） | W / S / A / D、Q / E |
| 見回す・向きを変える | マウス（`]` でカーソルを固定）。`R` で元に戻す |
| つかむ・押す | コントローラーを選んだ状態で左クリック（Trigger / Grip は画面左下の図を参照） |

XREAL の手（ハンドトラッキング）はシミュレーターでは使えないので、コントローラーで代わりに試す。
Play Mode では平面検出が動かないので、床は「目の高さから推定」になる。右下に Beam Pro の仮想コントローラー画面も出るが、操作には使わない。

## ビルドと実機への転送

```bash
P="<このフォルダのフルパス>"
unity command build run --project-path "$P" --scenes '["Assets/Rehere/Scenes/RehereXreal.unity"]' \
  --output-path Builds/RehereXreal.apk --confirm true
unity command build status --project-path "$P"      # status: completed まで待つ
```

Beam Pro とはワイヤレスデバッグで接続する（USB では PC から見えなかった）:

```powershell
$adb = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
& $adb pair <IP:ペア用ポート> <コード>      # 開発者向けオプション → ワイヤレスデバッグ → ペア設定コード
& $adb connect <IP:接続用ポート>
& $adb install -r Builds\RehereXreal.apk
& $adb logcat -s Unity                      # Rehere のログは "[Rehere]" で始まる
```

起動は Beam Pro の **Nebula** から。「デフォルトエアキャスティング」はオフにしておく（オンだとステレオ表示にならず終了する）。

## 操作（Rehere）

- 物体：手のレイ（または近くで直接）ピンチしてつかむと移動。両手でつかむと回転・拡大縮小
- パネル：上のタイトルバーで移動、右下の角で拡大縮小。手で置いた場所にとどまる
  - ◀ Scene / Scene ▶：シーンの切り替え　In front：いま見ている方向に置き直す（パネルも目の前に戻る）
  - Floor ▲▼：床の高さを 5cm ずつ補正　Reset：読み直し（物体を写真どおりの位置に戻す）
  - ● Rec：録画の開始。押すと「■ Stop」に変わり、もう一度押すと止まる（下の「録画」）

## 録画（デモ映像）

パネルの **● Rec** で、グラスに映っているものを XREAL SDK のキャプチャ機能で録画する（[RehereXrealRecorder.cs](Assets/Rehere/Scripts/RehereXrealRecorder.cs)）。

| グラス | 録れるもの |
|---|---|
| **One Pro + XREAL Eye** | Eye のカメラ映像と 3D を合成（部屋に実物大のシーンがある映像がそのまま録れる）。2026-12-14 に 1920×1080・30fps で確認 |
| Air 2 Ultra | 3D だけ（カメラ映像を使えないため）。背景はグリーンバックなので、別に撮った部屋の映像とクロマキー合成できる |

- パネル、コントローラーや手のレイも映る。音声は録らない
- 初回は画面録画の許可を求められるので「許可」する（権限 `FOREGROUND_SERVICE_MEDIA_PROJECTION` はシーンを作るときに追加される）
- 保存先は Beam Pro のギャラリー（`Movies/Rehere`）と、アプリのフォルダ。PC へは adb で取り出す:

```powershell
& $adb shell ls /sdcard/Android/data/com.hoseixr.xrealbeamsandbox/files/
& $adb pull /sdcard/Android/data/com.hoseixr.xrealbeamsandbox/files/Rehere_<日時>.mp4 .
```

録画が始まらないときは logcat の `[Rehere] recording failed` を見る。

### AURA 版の録画（参考）

AURA 版（[AuraSandbox](https://github.com/IWATSUKI-Masami/AuraSandbox)）は、Android の画面録画で
**パススルーのカメラ映像と 3D が合成された映像**が録れる（2026-12-14 に確認）。AURATHON 本番のデモは AURA でこれを使う。

![AURA で録った Rehere のデモ映像のフレーム](https://github.com/IWATSUKI-Masami/Rehere/blob/main/docs/aura_demo.jpg?raw=true)

デモ映像（2026-12-14、AURA の「● Rec」で撮影、30 秒、1920×1200）は [YouTube](https://youtu.be/hkO6dlGJTVY)。元のファイルは Rehere の `recordings/aura_demo_Rehere_20261214_142209.mp4`
（git には入れていない）。説明は [Rehere の README](https://github.com/IWATSUKI-Masami/Rehere#録画デモ映像)。

録り方は 3 つ。

- アプリで：パネルの「● Rec」（XREAL 版と同じ位置）。押すとシステムの確認ダイアログが出るので「開始」を押す（録画のたびに出る）。
  1920×1200 で `/sdcard/Movies/Rehere/Rehere_<日時>.mp4` に保存。XREAL SDK ではなく Android の MediaProjection を使っている
- クイック設定で：AURA の「スクリーン レコーダー」で開始・停止（1920×1080、`/sdcard/Movies/screen-<日時>.mp4`、74 秒まで確認）
- PC から：`adb shell screenrecord --time-limit 60 /sdcard/rehere.mp4`（1920×1200、最長 180 秒）

詳しくは [AuraSandbox の README](https://github.com/IWATSUKI-Masami/AuraSandbox#録画デモ映像) の「録画」。

## 実機で分かった注意点

- グラスが2本ある（Air 2 Ultra と無印 Air 2）。無印は 3DoF でハンド・平面なし。`adb shell dumpsys usb | grep product_name` で確認する
- ハンドで掴むには、Input Source = Hands に加えて、XRI の `XRI Default Input Actions` に XREAL の手の割り当て（`<XREALHandTracking>`）が必要。Starter Assets を再インポートすると消える
- ハンドで UI ボタンを押すと、ピンチ中にレイが揺れて通常のクリックにならない。Rehere のボタンは押した瞬間に反応する。手の UI Press の Release Threshold は 0.5 にしている
- Gradle の `:launcher:packageRelease` が失敗したら `Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/` の `intermediates/apk` と `outputs` を消して再ビルド

詳しい経緯は親フォルダの `XrealSDK/CLAUDE.md`（Git 管理外）にある。
