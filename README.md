# OpenOPPB

VRChatアバター向けの胸PhysBoneギミックです。重力による垂れとつぶれ、揺れを扱い、Unityメニュー`Harukoto Project > OpenOPPB`からModular Avatar / NDMFで非破壊導入します。BOOTHでも無料配布する想定です。

プリセットは任意の追加コンテンツです。プリセットが無いアバターでも、胸ボーンの自動検出と汎用デフォルトで導入でき、揺れ・垂れ・つぶれが動作します。APIに届かない場合や一致するプリセットが無い場合もエラーで止めず、汎用設定でインストールを完了します。プリセットは見た目を整えるための任意機能です。

## 必要環境

- Unity 2022.3
- VRChat SDK Avatars 3.7.0以上 3.11.0未満
- Modular Avatar 1.9.0以上
- NDMF 1.6.0以上

## 導入

1. VCCまたはALCOMで、このリポジトリの`Packages/com.harukoto.openoppb`をユーザーパッケージとして追加します。
2. 対象プロジェクトへOpenOPPB、VRChat SDK Avatars、Modular Avatarを入れます。
3. Unityで`Harukoto Project > OpenOPPB`を開きます。

## 使い方

1. VRC Avatar Descriptor付きアバターを指定します。
2. HumanoidのChest（Upper Chestがあればそちら）配下から、Breast / Bust / Oppai / 胸 / Mune と L/R、Left/Right、`_L`、`.L`などの表記ゆれを見て左右ボーンを自動検出します。見つからない場合は手動で指定します。
3. **インストール**が主操作です。ボーン長と胸の大きさから、位置、コライダー半径、揺れの強さを自動計算した汎用設定で導入します。
4. 必要なら「プリセットを取得して適用」を使います。取得できなければ汎用設定のまま完了します。
5. Expression MenuのOpenOPPBから、揺れオフ、弱減衰、強減衰、重力強調、つぶれを切り替えます。PhysBoneの値は実行時に変えられないため、減衰違いのPhysBoneを複数用意して切り替えます。

生成物はアバター配下の`OpenOPPB`オブジェクトと`Assets/OpenOPPB Generated`以下の一意なフォルダです。同名アバターや複製したアバターでもフォルダを分けます。読み込まれていない別シーンが同じ生成フォルダを参照している場合は、再インストール前にそのシーンを開いてください。インストール時にアバター本体の胸ボーンは変更せず、アップロードやPlayモード用のビルド複製上で、胸ボーン自身とその連続した子ボーンを起点とするPhysBoneと制約をOpenOPPBの構成に置き換えます。導入画面で「置き換えずに併用する（つぶれ機能のみ適用）」を選ぶと、既存のPhysBoneと制約を残し、揺れ用のPhysBoneは追加しません。つぶれは既存PhysBoneのパラメータを使い、未設定ならビルド複製上でOpenOPPB用パラメータを割り当てます。PhysBoneが無い側は元のScaleを維持し、重力姿勢の変形は加えません。

### 揺れの対応

OpenOPPAIの研究ノートにあるばね・ダンパーモデル

`x'' + 2ζω₀x' + ω₀²x = -y''`

を使い、`ω₀ = 2Hz`、弱減衰`ζ = 0.10`、強減衰`ζ = 0.40`をPhysBoneのPull、Spring/Momentum、Stiffness、Immobile、Gravity、Gravity Falloffへ写像します。胸が大きいほど固有振動数を`1/√size`で下げます。写像と汎用デフォルトはUnity非依存のC#です。

### 重力とつぶれ

立位ではGravity Falloffでレスト姿勢を保ち、横になると重力方向へつぶれ・横流れし、前かがみでは伸び・垂れが出るようにしています。メニューの重力強調は`OpenOPPB_Gravity`で重力バリアントへ切り替えます。PhysBoneの`_Squish` / `_Stretch` / `_IsGrabbed` / `_Angle`をFXで読み、元のボーンスケールに対してつぶれと重力姿勢を合成します。

### プリセット作成補助

インストール後、シーン上のハンドルで位置を調整できます。`レポート送信`はアバター名、Prefab / FBXなどの同一性ハッシュ、ボーン構成、設定をAPIへ送ります。送信は任意です。

オフライン時は同梱のサイズ別デフォルトプリセットと汎用設定を使います。

### NatuPy標準プリセット

Unity Editorの「標準プリセット（NatuPy・オフライン）」から、9サイズ（100〜984.55mL）と条件を選べます。プリセットは[NatuPy](https://github.com/mino-minomushi/NatuPy)に基づきます。NatuPyはMITライセンス、Copyright (c) 2026 るーです。ライセンス全文は`THIRD_PARTY_NOTICES.md`に記載しています。

NatuPy作者から大人のキャラクター専用とのお願いがあります。これはライセンスに条件を追加するものではありません。`sports`（スポブラ）条件には作者による信頼性が低い旨の注記があり、選択時に警告を表示します。

フィットは`tools/natupy-fit/fit_presets.py`で再現できます。NatuPyの取得、実行、生成JSONの確認手順は`tools/natupy-fit/README.md`を参照してください。

### 水風船モーション

水風船モーションは常に有効です。通常モードでは二次揺れPhysBoneと体積保存つぶれ・伸びを適用し、PhysBoneが片側+1、両側合計+2、Constraint合計+1です。左右の胸ボーンの親が異なる場合はConstraintが合計+2になります。同期Expressionパラメータは+0bitです。既存胸PhysBoneとの併用モードでは体積保存つぶれ・伸びのみを適用し、PhysBone+0、Constraint+0、同期Expressionパラメータ+0bitです。

## API

公開URLは`https://api.hrkt.org/services/oppb/*`です。認証はありません。

| メソッド | パス | 内容 |
| --- | --- | --- |
| POST | `/services/oppb/reports` | レポート受付。検証、値のクランプ、送信元単位のレート制限 |
| GET | `/services/oppb/presets` | 公開済みプリセット一覧。`limit`と`cursor`でページ分割 |
| GET | `/services/oppb/presets/:avatarId` | 複数レポートの中央値から作ったアバター別プリセット |

送信元ごとに1票へ集約し、異なる送信元が3件そろうまでプリセットは公開しません。未公開のあいだGETは404を返し、Unity側は汎用設定で導入を続けます。レポート到着時に、そのアバターのプリセットを自動再計算します。IPv6は/64単位で制限します。`IP_HASH_SALT`が無い場合、レポート受付は503を返します。1つの送信元が新規に作れるアバターは32件までです。未公開のレポートは30日で削除します。

### 管理手順

不正なレポートやプリセットを消すときは、対象の`avatar_id`を指定してD1を操作します。公開の削除APIはありません。

```bash
pnpm wrangler d1 execute openoppb --remote --command "DELETE FROM reports WHERE avatar_id = '対象ID'; DELETE FROM presets WHERE avatar_id = '対象ID';"
```

### デプロイ手順（このリポジトリでは実行しません）

1. `api`でD1データベースを作成します。
2. `api/wrangler.jsonc`の`database_id`を発行されたIDへ置き換えます。
3. `pnpm wrangler d1 migrations apply openoppb --remote`でマイグレーションします。
4. `IP_HASH_SALT`をWrangler secretまたは`.dev.vars`で設定します。未設定の本番ではレポート受付を拒否します。
5. Workerを配置し、ルート`api.hrkt.org/services/oppb/*`を割り当てます。Cronで期限切れのレート制限行を削除します。

ローカル確認:

```bash
cd api
pnpm install
pnpm lint
pnpm format:check
pnpm typecheck
pnpm test
```

## ライセンス

Apache License 2.0
