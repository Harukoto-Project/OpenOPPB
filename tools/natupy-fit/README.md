# NatuPyフィット再現手順

1. NatuPyを取得します。リポジトリはOpenOPPBの外に置きます。

   ```bash
   git clone https://github.com/mino-minomushi/NatuPy /path/to/NatuPy
   ```

2. Python 3、NumPy、SciPyを用意します。

   ```bash
   python3 -m pip install numpy scipy
   ```

3. OpenOPPBのルートでフィットを実行します。

   ```bash
   python3 tools/natupy-fit/fit_presets.py --natupy-dir /path/to/NatuPy --report /path/to/natupy-fit-report.json
   ```

4. `Packages/com.harukoto.openoppb/Runtime/Resources/OpenOppbNatuPyPresets.json`が更新され、レポートに36組のフィット値と誤差が出力されたことを確認します。

この処理はNatuPyを`--natupy-dir`から読み込みます。NatuPyのファイルをOpenOPPBへコピーしません。

同梱プリセットの生成元は[NatuPy](https://github.com/mino-minomushi/NatuPy)のコミット`534d8fec3f7889a4628ad308ebef43e2917c99d5`です。
