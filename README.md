# ZombieR

> A 3D zombie survival game from around 2014. The files are lost, so this is a remake from 2026, for the love of it.

**[在瀏覽器裡玩](https://evilryo0309.github.io/demos/zombier/)** · [Play in English](https://evilryo0309.github.io/demos/zombier/?lang=en) · [作品頁 Work page](https://evilryo0309.github.io/work/zombier/) · [自己跑 Run it yourself](#自己跑)

我從小喜歡恐怖生存遊戲，所以在 2014 年左右自己做了一個：一個恐怖的 3D 場景，一把槍，殭屍追過來，不斷湧現，看能活多久。

原本的檔案已經找不到了。因為還是喜歡，2026 年憑記憶重做了一次，沒有用到任何舊檔案。

![夜裡的墓園，發著紫光的殭屍一隻接一隻從鐘塔那邊走來，打中後碎成三角形，腳下的轉盤一直加分](docs/play.gif)

## 玩法

- 手機：左手拖曳走路，右手拖曳轉頭，準星對到殭屍就會自己開槍。
- 電腦：WASD 走路，滑鼠瞄準，左鍵開槍，R 換彈匣。沒有滑鼠時，← → 轉頭，↑ ↓ 走路，空白鍵開槍。
- M 靜音。
- 暫停：按右上角的暫停鈕，鍵盤是 Esc 或 P。滑鼠會放開，可以繼續、重新開始，或回到標題。離開網頁再回來也會停在這裡。
- 手機直拿、橫拿都能玩，玩到一半轉手機也能接著守。
- 鐘塔每 25 秒敲一次，每敲一次就來更多、走得更快。兩點開始有跑的，四點開始有大隻的。夜晚沒有盡頭。
- 被打中四次就結束。提燈的光就是體力，越少越暗、越窄。
- 打頭算兩槍。彈匣八發，打完會自己換。
- 清空墓園會亮起一盞燈。拿了可以補一格體力，滿血就換成 200 分，但時鐘會走得更快，下一批提早到。不拿就能多喘一口氣。
- 紀錄是撐得最久的一夜，沒守到最後的不算。
- 系統設定「減少動態」時，沒有震動、停格和碎片。

## 哪些是原本的，哪些是新的

| 照原本的 | 重做時新加的 |
| --- | --- |
| 一個恐怖的 3D 場景 | 場景長成時鐘的樣子，用整點分波 |
| 拿槍打追過來的殭屍 | 殭屍分成三種，打頭加倍 |
| 殭屍不斷湧現 | 清空後的燈、計分、紀錄 |
| 看能活多久 | 畫面、聲音、觸控、瀏覽器版 |

## 程式怎麼分

| 資料夾 | 內容 | 用到 Unity 嗎 |
| --- | --- | --- |
| `Assets/Kit/Core` | 可以重用的規則：曲線、流程、暫停、分數、圖形、聲音合成 | 沒有 |
| `Assets/Kit/Unity`、`Assets/Kit/Web` | 可以重用的外層：畫圖、觸控、播放、網頁建置 | 有 |
| `Assets/ZombieR/Rules` | 這個遊戲的規則：主角、槍、殭屍、墓園、一整夜 | 沒有 |
| `Assets/ZombieR/View` | 把規則畫成 3D 場景 | 有 |
| `tools` | 測試、建置、自動試玩 | |

沒有用到 Unity 的資料夾在 `.asmdef` 設了 `noEngineReferences`，不小心用到就編譯不過。

難度也有測試。三種自動玩家各玩五夜：只跑不開槍的一定會輸，新手要能撐過一分鐘，小心的人要比新手久得多，但沒有人能永遠活著。

`Assets/Kit` 和畫面風格來自 [Laser Defender](https://github.com/evilryo0309/laser-defender) 的重製版。

## 自己跑

需要 Unity 6000.7.1f1 加 Web Build Support、Unity CLI (`winget install Unity.CLI`)、Node.js 22 以上和 Chrome。全部在背景執行，不會跳出視窗。

```sh
node tools/unity-web.mjs check .              # 需要的東西都裝好了嗎
node tools/unity-web.mjs test .               # 規則和畫面的測試
node --test "tools/test/*.test.mjs"           # 工具和素材清單的測試
node tools/unity-web.mjs build . ../web       # 做出網頁版
node tools/play.mjs ../web                    # 用觸控守 30 秒，再站著不動直到結束
node tools/play.mjs ../web --with keys        # 換成鍵盤
node tools/play.mjs ../web --with mouse       # 換成滑鼠
node tools/pause.mjs ../web                   # 暫停、離開網頁、轉手機，每個按鈕都按過
```

`../web` 是靜態檔案，放到任何網站的任何子路徑都能玩。網址加 `?lang=en` 會換成英文。

## In English

**[Play in the browser](https://evilryo0309.github.io/demos/zombier/?lang=en)**. The [work page](https://evilryo0309.github.io/work/zombier/) is on my site.

I grew up loving survival horror games, so around 2014 I made one of my own: a single 3D horror scene, a gun, and zombies that kept coming after you. The aim was to see how long you could last.

The files are lost. This is a remake from memory, made in 2026, and nothing in it comes from the old game. The one scene, the gun, the endless zombies and the question of how long you last are as they were. The clock that calls each wave, the three kinds of zombie, the lamps, the scoring, the art, the sound and the browser version are new.

On a phone, the left thumb walks, the right thumb looks round, and the gun fires when the sight is on a zombie. On a computer, use WASD and the mouse, and R to reload. Without a mouse, use the arrow keys and space. The button in the corner, Esc or P pauses the night and gives the mouse back, and so does leaving the page. A phone works upright or sideways, and you can turn it during a night. The clock strikes every 25 seconds, and each hour sends more of them. Four hits end the night. An empty yard lights a lamp: take it to heal one hit, and the clock hurries to the next hour. Add `?lang=en` to the address to play in English.

The rules live in assemblies that cannot reference Unity. The tests cover how hard the night is, too: automatic players of three kinds play five nights each, the careful one has to last much longer than the beginner, and nobody may live forever.

## 素材 Assets

每個素材的來源和授權在 [ASSETS.md](ASSETS.md)。The source and licence of every asset is in [ASSETS.md](ASSETS.md).
程式和自製素材用 [MIT 授權](LICENSE)。`Assets/ZombieR/Fonts` 裡的字型不是我的，用 OFL 1.1。The code and my own assets are under the [MIT licence](LICENSE). The fonts in `Assets/ZombieR/Fonts` are not mine and stay under OFL 1.1.
