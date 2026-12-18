# FLORA / Harmonic Geometry · Unity 6

**開くプロジェクト：** `20261214`（Unity 6000.7.1f1 LTS / URP 17.7.0 / Input System 6.7.0）。
`FLORA-VRChat` は別の 2022.3 用プロジェクトです。Unity 6 側はローカル体験用であり、VRChat SDK・AudioLink・Udon・同期・ヘッドセット動作は前提にしていません。Unity 6 で VRChat 版を開かないでください。

## 音源ファイルを選ぶ（Unity Editor）
 
- ワールドを開いて **Tools → FLORA → 04 - 音源ファイルを選ぶ**（F8、Macの設定によっては fn + F8）。Hierarchy の **Audio Manager** を選び、Inspector 上部の **音源ファイルを選ぶ** ボタンからも開けます。
- **Play 中**：ローカルの WAV・MP3・OGG Vorbis を一時再生。プロジェクトへのコピーはありません。Play を停止すると元の曲に戻ります。
- **停止中**：選んだ曲を `Assets/Flora/Audio/User` に別名衝突を避けてコピーし、現在のシーンに設定します。⌘S / Ctrl+S で保存後に Play。Undo は曲の設定だけを戻し、コピーした素材は残ります。再生成は不要です。
- ネットへの送信はありません。この選択画面は Unity Editor 用で、ビルドしたアプリや VRChat 内では使えません。配布する場合は楽曲の権利をご確認ください。

## 最初の再生

1. Project から `Assets/Flora/Scenes/Flora_World.unity` を単独で開きます。既存の SampleScene を変更する必要はありません。
2. ▶ Play で Game ビューにフォーカス。**4** で Resonance Core の正面へ。キーボードは上段の数字を使用します。
3. **WASD / 矢印** で移動、**Shift** で加速、**右ドラッグ** で見回し、**左クリック** で操作盤を操作します。**Home / 1** で入口へ戻ります。
4. 小規模で音の反応を比較する場合は `Assets/Flora/Scenes/Flora_AudioTest.unity` を単独で開きます。テストシーンでは 2〜5 の移動を無効化しています。

| キー | エリア | 見どころ |
|---|---|---|
| 1 | The Seed | 花への距離と開花、入口の操作盤 |
| 2 | Fibonacci Garden | 黄金角の配列と螺旋 |
| 3 | Harmonic Cathedral | 頭上の分岐と輪 |
| 4 | The Resonance Core | 極座標のバラ曲線、超公式、葉序と波紋 |
| 5 | Silent Bloom | 強い過渡反応を抑えた静かな区画と操作盤 |

## 展示版の撮影モード

`Assets/Flora/Scenes/Flora_World_Exhibition_Textured.unity` の Play 中に Game ビューで **C** を押すと、Resonance Core の正面に移動します。標準速度では8秒かけて花弁に寄り、8秒で元の画角に戻ります。**C** または **Esc** で撮影前の位置・向き・画角に戻ります。Low または Reduce Motion では画角の変化と拍の揺れが止まります。録画は開始しません。

## 編集

- **構成と楽曲**：Play を停止し、`Tools → FLORA → 01 - World settings` で設定を選択。Project に取り込んだ再生権限のある AudioClip を **Music** にドラッグします。**02 - Build new world** で別のシーンを作成し、選択されたシーンを開いて再生します。**03 - Build audio test** は小規模版です。いずれも元のシーンを上書きしません。
- **音への反応**：各シーンの Hierarchy で `Audio Manager` を検索。冒頭と最終区画の操作盤では再生・一時停止、前後の曲、音量・反応量、品質、動きの軽減、波紋を変更できます。再生時の変更は停止するとリセットされます。
- **形状**：`Assets/Flora/Generated/World_…` 内の各 family のレシピを複製して編集し、World settings の該当欄に割り当てて再構築します。生成したレシピの編集だけで既存シーンが自動更新されるわけではありません。
- **個別調整**：生成フォルダにはメッシュ、マテリアル、プレハブが保存されます。同じマテリアルを参照する花には変更が共通で反映されます。局所的な変更では複製してから再割り当てしてください。
- **負荷**：Quality、Flower Density、Ring Count、Particle Density、各レシピの解像度と分岐深度が主な調整項目です。形状の再現性・頂点属性・インデックス・頂点数上限は `Tools → FLORA → Geometry → Verify All Families` で検査できます。

Build Profiles やプロジェクト全体のレンダリング設定は自動変更しません。生成フォルダには各シーンが参照する素材があるため、シーンを使用している間は削除しないでください。

## オーディオ調整

- 既存シーンでは **Audio Manager → Clip** に AudioClip をドロップし、そのシーンを保存します。追加の楽曲は **Playlist**。Loop が有効なら現在の曲を繰り返し、無効なら次の曲へ進みます。初期デモは本作のために生成した 16 秒の楽曲です。
- **Tools → FLORA → Audio → Channel meters and settings** で両シーン共通の設定を開きます。再生中に12本のレベルメーターが表示されます。低域から高域へ7帯域と Kick、Snare、Hi-Hat、Volume、Beat。打音と拍はスペクトルや音量の立ち上がりによる推定で、楽器を分離する機能ではありません。
- 解析は第1チャンネルを使用。2,048 サンプルの Blackman–Harris 窓で FFT（1,024 ビン）を計算し、音量は直近 512 サンプルの RMS を使います。音源ごとにまず Gain、Threshold を調整し、Attack / Release と Smoothing を調整します。打音には Cooldown と Decay もあります。チャンネル設定は共有アセットなので、再生中の編集も保存される場合があります。
- **マイク入力**は Audio Manager → Input で Microphone を選択し、OS の利用許可を与えます。Microphone Device は空欄で既定の機器、指定時は機器名を入力します。解析専用でスピーカーには出力しません。部屋の位置による聴感フィルターは楽曲再生時のみ聴こえます。マイクの一時停止で録音を終了し、再開で再取得します。取得失敗時は Clip に戻って停止します。選曲すると楽曲再生に戻ります。
- **新しい解析設定**は3シーン共通の `Assets/Flora/Audio/Exhibition Analysis.asset` です。Preset を差し替えて無音閾値、ピーク追従、アタック、リリース、拍の検出感度と減衰を調整できます。既存の12チャンネルは引き続き Channel Profile を使います。
- シェーダーのグローバル値は 0〜1 です。`_AudioLevel` は音量、`_AudioBands[2]` は 20 Hz〜20 kHz（上限はナイキスト周波数）の対数8帯域を低域から順に float4 × 2 に格納します。`_AudioBass`、`_AudioMid`、`_AudioHigh` は順に先頭3帯域、中間3帯域、末尾2帯域の最大値です。`_AudioBeat` は各ビンの強度の増加量を直近の平均と分散に照らして検出したアタックで、一定のテンポを保証しません。
- **マテリアルの反応量**：生成フォルダの花や環境のマテリアルを選び、Inspector の **Zone response** で全体の反応量を調整します。**Audio / 4 additive routes** で各行を開くと、音域（Channel）と反応先（Destination）、乗数（Multiplier）、オフセット（Offset）、上下限（Minimum / Maximum）、有効・無効（Enabled）を最大4系統分変更できます。シーンの再生成は不要です。


## First Light の縦動画を書き出す

macOS で Unity 6000.7.1f1 と FFmpeg（libx264、AAC）を使います。Unity で開いていないプロジェクトのルートから実行してください。作業用の RGB データに約 6.12 GB 必要です。既に同名のファイルがある場合は先に別名で保存してください。

```bash
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath "$PWD" -executeMethod FloraPortrait.Run \
  -logFile "$PWD/portrait.log" &&
  Tools/encode-portrait.sh
```

Unity は Play Mode で展示シーンを描画し、自動終了します。描画に GPU が必要です。起動引数に `-quit` や `-nographics` は付けません。出力は `Recordings/FLORA-First-Light.mp4`（1080×1920、60 fps、16秒）です。動画の確認後、作業用の `Recordings/FirstLight.rgb` は削除できます。

このプリセットは付属の First Light（48 kHz、モノラル、16-bit PCM）専用です。カメラは16秒で一往復し、解析窓の中心は毎フレーム800サンプル進みます。音声には元の WAV を使います。会場内の位置によるフィルターは収録しません。映像の末尾24フレームには、同じ音声位置の開始前映像を重ねています。
