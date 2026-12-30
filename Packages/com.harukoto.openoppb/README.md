# OpenOPPB

VRChatアバター向け胸PhysBoneギミックのVPMパッケージです。詳細はリポジトリルートのREADMEを参照してください。

## NatuPy標準プリセット

オフライン標準プリセットは[NatuPy](https://github.com/mino-minomushi/NatuPy)を参照して生成しています。NatuPyはMITライセンス、Copyright (c) 2026 るーです。ライセンス全文は同梱の`THIRD_PARTY_NOTICES.md`を参照してください。

NatuPy作者から「大人のキャラクター専用」とのお願いがあります。これはMITライセンスに利用条件を追加するものではありません。`sports`（スポブラ）条件はNatuPy作者が信頼性の低さを注記しており、選択時にUnity Editorにも警告を表示します。

フィットは`tools/natupy-fit/fit_presets.py`で再現できます。NatuPyの取得、実行、JSON更新確認は`tools/natupy-fit/README.md`を参照してください。

## 水風船モーション

水風船モーションは常に有効です。通常モードでは二次揺れPhysBoneと体積保存つぶれ・伸びを適用します。PhysBoneは片側+1、両側合計+2、Constraintは通常合計+1です。左右の胸ボーンの親が異なる場合はConstraintが合計+2になります。同期Expressionパラメータは+0bitです。既存胸PhysBoneとの併用モードでは体積保存つぶれ・伸びのみを適用し、PhysBone+0、Constraint+0、同期Expressionパラメータ+0bitです。
