# 素材清單 Assets

遊戲裡每一個不是程式碼的檔案都在這裡。`tools/test/assets.test.mjs` 會檢查這張表，少列或多列，測試就不會過。

Every file in the game that is not code. `tools/test/assets.test.mjs` fails when a file is missing here, or listed but gone.

| 檔案 File | 用途 Use | 來源 Source | 授權 Licence |
| --- | --- | --- | --- |
| `Assets/ZombieR/Fonts/Anybody-ExtraBold.ttf` | 場景裡跳出的得分 | [Anybody](https://github.com/google/fonts/tree/main/ofl/anybody)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/ZombieR/Fonts/OFL-anybody.txt) |
| `Assets/ZombieR/Fonts/AnybodyWide-ExtraBold.ttf` | 分數、遊戲名稱和英文標題 | [Anybody](https://github.com/google/fonts/tree/main/ofl/anybody)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/ZombieR/Fonts/OFL-anybody.txt) |
| `Assets/ZombieR/Fonts/NotoSerifTC-Black.ttf` | 中文標題 | [Noto Serif TC](https://github.com/google/fonts/tree/main/ofl/notoseriftc)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/ZombieR/Fonts/OFL-notoseriftc.txt) |
| `Assets/ZombieR/Fonts/NotoSansTC-Regular.ttf` | 小字 | [Noto Sans TC](https://github.com/google/fonts/tree/main/ofl/notosanstc)，用 `tools/fonts.py` 切出來 | [OFL 1.1](Assets/ZombieR/Fonts/OFL-notosanstc.txt) |
| `Assets/ZombieR/Fonts/OFL-anybody.txt` | Anybody 的授權全文 | 同字型 | OFL 1.1 |
| `Assets/ZombieR/Fonts/OFL-notoseriftc.txt` | Noto Serif TC 的授權全文 | 同字型 | OFL 1.1 |
| `Assets/ZombieR/Fonts/OFL-notosanstc.txt` | Noto Sans TC 的授權全文 | 同字型 | OFL 1.1 |
| `Assets/ZombieR/ZombieR.unity` | 遊戲場景 | Ian Ho 自製 | Ian Ho |
| `Assets/ZombieR/View/Torch.shader` | 3D 物件的顏色、提燈的光和夜霧 | Ian Ho 自製 | Ian Ho |
| `Assets/Kit/Unity/Paint.shader` | 畫圖形和字 | Ian Ho 自製 | Ian Ho |
| `Assets/WebGLTemplates/FullPage/index.html` | 網頁外框、載入圓環、分頁圖示 | Ian Ho 自製 | Ian Ho |
| `docs/play.gif` | README 的遊戲畫面 | 用 `tools/play.mjs` 從網頁版錄下 | Ian Ho |

殭屍、墓碑、樹、鐘塔和槍都是程式搭出來的形狀，在 `Assets/ZombieR/View/Models.cs`。音效和音樂在開始時由程式合成，音符寫在 `Assets/ZombieR/Rules/Sounds.cs`。這兩類沒有素材檔。

The zombies, the graves, the trees, the clock tower and the gun are shapes built by code. The sounds and the music are synthesised by code when the game starts. Neither has a file.
