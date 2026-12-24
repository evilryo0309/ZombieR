using System.Collections.Generic;
using Kit;

namespace ZombieR
{
    /// <summary>Every text on screen. After a change here, run tools/fonts.py so the fonts hold the new characters.</summary>
    public sealed class Words
    {
        public string Subtitle, Start, HowToTouch, HowToKeys;
        public string Survived, Kills, Score, Longest, Record, Again;
        public string Head, Reload, LampLit, Healed;
        /// <summary>From midnight to eleven.</summary>
        public IReadOnlyList<string> Hours;
        public PauseWords Pause;

        /// <summary>True when the words are Chinese and need the Chinese title font.</summary>
        public bool Chinese;

        public const string Name = "ZombieR";

        /// <param name="hour">Counted from midnight. The clock goes round after eleven.</param>
        public string HourName(int hour) => Hours[hour % Hours.Count];

        public static string Time(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        public static readonly Words Zh = new Words
        {
            Chinese = true,
            Subtitle = "2014 年左右的作品，檔案遺失\n2026 年因為喜歡，憑記憶重做",
            Start = "按一下，開始守夜",
            HowToTouch = "左手拖曳走路，右手拖曳轉頭\n準星對到就會自己開槍",
            HowToKeys = "WASD 走路，滑鼠瞄準，左鍵開槍，R 換彈匣\n沒有滑鼠：← → 轉頭，↑ ↓ 走路，空白鍵開槍",
            Survived = "你撐了",
            Kills = "擊倒 {0}",
            Score = "分數 {0}",
            Longest = "最久 {0}",
            Record = "新紀錄",
            Again = "再守一夜",
            Head = "爆頭",
            Reload = "換彈匣",
            LampLit = "清空了，去拿那盞燈",
            Healed = "回復一格",
            Hours = new[] { "午夜", "一點", "兩點", "三點", "四點", "五點", "六點", "七點", "八點", "九點", "十點", "十一點" },
            // The words of the kit speak of a level, and this game has nights without end.
            Pause = new PauseWords { Chinese = true, Paused = "暫停", GoOn = "繼續", StartAgain = "重新開始", Title = "回到標題" },
        };

        public static readonly Words En = new Words
        {
            Subtitle = "Made around 2014, files lost\nRemade in 2026, for the love of it",
            Start = "Press to start the watch",
            HowToTouch = "Left thumb walks, right thumb looks\nThe gun fires when the sight is on one",
            HowToKeys = "WASD to walk, mouse to aim and fire, R to reload\nNo mouse: ← → to look, ↑ ↓ to walk, space to fire",
            Survived = "You lasted",
            Kills = "{0} down",
            Score = "Score {0}",
            Longest = "Longest {0}",
            Record = "New record",
            Again = "One more night",
            Head = "HEAD",
            Reload = "Reloading",
            LampLit = "All clear. Take the lamp",
            Healed = "One hit healed",
            Hours = new[] { "Midnight", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven" },
            Pause = PauseWords.En,
        };
    }
}
