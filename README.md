# MiruNyan SDK

VRChatワールド向けリアルタイム人流分析SDK

## インストール

### VCC (VRChat Creator Companion) 経由

1. VCCを開く
2. Settings → Packages → Add Repository
3. 以下のURLを追加:
   ```
   https://your-org.github.io/miru-nyan-sdk/index.json
   ```
4. プロジェクトに `MiruNyan SDK` を追加

### 手動インストール

1. [Releases](https://github.com/your-org/miru-nyan-sdk/releases) から最新版をダウンロード
2. `.unitypackage` をプロジェクトにインポート

## 使い方

1. Hierarchy で右クリック → **MiruNyan** → **Add Tracker**
2. 必要に応じて設定を調整
3. ワールドをアップロード

## 設定項目

| 項目 | デフォルト | 説明 |
|------|-----------|------|
| Position Threshold | 0.05m | 位置変化の閾値 |
| Rotation Threshold | 3° | 体の向き変化の閾値 |
| Head Rotation Threshold | 5° | 頭の向き変化の閾値 |
| Tracking Interval | 0.5s | 計測間隔 |
| Max Players | 100 | 最大追跡人数 |
| Include Display Names | true | 表示名を含めるか |
| Debug Mode | false | デバッグログ出力 |

## 出力フォーマット (JSON / 1人1行)

```json
[MiruNyan]{"time":1703123456789,"id":1,"name":"Player1","body":{"position":[10.123,0.000,5.456],"rotation":180.00},"head":{"position":[10.123,1.650,5.456],"rotation":[-15.5,175.0,0.0]},"vr":true,"master":false}
```

### 整形表示

```json
{
  "time": 1703123456789,
  "id": 1,
  "name": "Player1",
  "body": {
    "position": [10.123, 0.000, 5.456],
    "rotation": 180.00
  },
  "head": {
    "position": [10.123, 1.650, 5.456],
    "rotation": [-15.5, 175.0, 0.0]
  },
  "vr": true,
  "master": false
}
```

### フィールド説明

| キー | 説明 |
|------|------|
| `time` | タイムスタンプ (Unix ms) |
| `id` | プレイヤーID |
| `name` | 表示名 |
| `body.position` | 体の位置 [x,y,z] |
| `body.rotation` | 体の向き (Y軸度数) |
| `head.position` | 頭の位置 [x,y,z] |
| `head.rotation` | 頭の向き [pitch,yaw,roll] |
| `vr` | VRユーザーか |
| `master` | インスタンスマスターか |

※ 同一 `time` の行が同じ計測サイクルに属する

## 動作の仕組み

1. 一定間隔（デフォルト0.5秒）で全プレイヤーの位置・向きを取得
2. 頭のトラッキングデータ（VR/デスクトップ両対応）を取得
3. 前回から閾値以上動いたプレイヤーのみ抽出
4. `Debug.Log()` でJSON形式で1人1行出力
5. MiruNyan Client がログファイルを監視して収集

## 収集データ

- **体の位置**: ワールド座標 (mm精度)
- **体の向き**: Y軸回転 (0.01度精度)
- **頭の位置**: トラッキングデータから取得
- **頭の向き**: Pitch/Yaw/Roll (視線分析用)
- **VR/デスクトップ**: ユーザーの環境
- **インスタンスマスター**: 権限情報

## パフォーマンス

- **起動時メモリ**: 約6KB（固定配列）
- **GC Alloc**: 変化があったプレイヤー数に比例
- **誰も動いていない場合**: 0 bytes/frame

## プライバシー

- `Include Display Names` を `false` にすると表示名を除外
- プレイヤーIDは一時的なもの（セッションごとに変わる）

## ライセンス

MIT License
