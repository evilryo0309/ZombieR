using System;
using System.Collections.Generic;
using System.Numerics;
using Kit;

namespace ZombieR
{
    /// <summary>A whole visit: the title, one night after another, the pause, the record, and what recent hits still show.</summary>
    public sealed class Stage
    {
        /// <summary>About the year of the first version. The first night opens with it on the dial, and it rolls to zero.</summary>
        public const int FirstYear = 2014;

        private const float LongestFrame = 0.1f, LongestStep = 1f / 59f;
        private const float HoldOnHit = 0.03f, HoldOnKill = 0.08f, ShakeFor = 0.28f, KeepEffects = 3f;
        /// <summary>How far the title looks to each side, in radians, and how fast it goes to and fro.</summary>
        private const float TitleSway = 0.26f, TitleSwaySpeed = 0.22f;
        /// <summary>The title opens when the crowd has had this many seconds to gather.</summary>
        private const float CrowdGathersFor = 14f;
        private const float HeardUntil = 22f, Faintest = 0.2f;

        private readonly Dice dice;
        private readonly HitStop hitStop = new HitStop();
        private readonly Moments<Happening> effects = new Moments<Happening>(KeepEffects);
        private readonly List<Happening> happenings = new List<Happening>();
        private readonly ScoreBoard seconds;
        private float sinceShock = ShakeFor;
        /// <summary>True until the player lets go of the press that started the night or went on with it.</summary>
        private bool pressIsHeld;

        public readonly Words Words;
        /// <summary>True when the player asked the system for reduced motion.</summary>
        public readonly bool Calm;

        public LevelFlow Flow { get; } = new LevelFlow(1);
        public Night Night { get; private set; }
        public Odometer Digits { get; } = new Odometer(FirstYear);

        /// <summary>The longest night so far, in whole seconds.</summary>
        public int Longest => seconds.Best;
        /// <summary>True when the night that just ended is the longest.</summary>
        public bool IsRecord => seconds.IsRecord;

        /// <summary>Seconds since the page opened, without the pauses. It never stops for a hit.</summary>
        public float Clock { get; private set; }

        /// <summary>True for a player who uses fingers, false for one with keys and a mouse.</summary>
        public bool Touch { get; set; }
        /// <summary>The lines that explain the controls this player has.</summary>
        public string HowTo => Touch ? Words.HowToTouch : Words.HowToKeys;
        public bool Muted { get; set; }
        public Pause Pause { get; } = new Pause();
        /// <summary>The button of the pause screen that a finger is on.</summary>
        public PauseChoice? PauseDown { get; set; }
        public bool CanPause => Flow.Step == FlowStep.Playing;

        /// <summary>What happened during the last <see cref="Advance"/>.</summary>
        public IReadOnlyList<Happening> Happenings => happenings;
        public IReadOnlyList<Moment<Happening>> Effects => effects.All;

        /// <summary>1 right after a big hit, 0 once the view is still again.</summary>
        public float Shake
        {
            get
            {
                var left = Calm ? 0f : 1f - Curve.Clamp01(sinceShock / ShakeFor);
                return left * left;
            }
        }

        /// <param name="best">The longest night of earlier visits, in seconds.</param>
        public Stage(Words words, uint seed, int best, bool calm)
        {
            Words = words;
            Calm = calm;
            dice = new Dice(seed);
            seconds = new ScoreBoard(best);
            OpenTitle();
        }

        /// <summary>Opens the pause screen, when there is a night to hold still.</summary>
        public void Halt()
        {
            if (CanPause) Pause.Open();
        }

        /// <param name="choice">What the player chose on the pause screen in this frame.</param>
        public void Advance(float dt, Controls controls, bool press, PauseChoice? choice = null)
        {
            happenings.Clear();
            if (Pause.IsOn)
            {
                Resume(choice);
                return;
            }
            dt = Math.Min(dt, LongestFrame);
            Clock += dt;
            sinceShock += dt;
            effects.Tick(dt);
            Digits.Tick(dt);
            Flow.Tick(dt);
            if (press && Flow.Press()) StartNight();
            pressIsHeld &= controls.Fire;

            PlayNight(hitStop.Pass(dt), Flow.Step == FlowStep.Title ? Sway(dt) : pressIsHeld ? controls.WithoutFire : controls);

            Answer();
            if (Flow.Step != FlowStep.Title) Digits.Show(Night.Score);
        }

        /// <summary>How loud something is where the player stands, from 0 to 1.</summary>
        public float LoudnessOf(in Happening happening)
        {
            switch (happening.What)
            {
                case What.Rose:
                case What.Swing:
                case What.StoneHit:
                case What.ZombieHit:
                case What.ZombieDown:
                case What.LampLit:
                    var near = 1f - Vector2.Distance(happening.At, Night.Player.At) / HeardUntil;
                    return Math.Max(Faintest, near * near);
                default:
                    return 1f;
            }
        }

        private Controls Sway(float dt) =>
            new Controls(turn: TitleSway * (float)(Math.Sin(Clock * TitleSwaySpeed) - Math.Sin((Clock - dt) * TitleSwaySpeed)));

        private void Resume(PauseChoice? choice)
        {
            if (!(choice is PauseChoice chosen) || !Pause.Take(chosen)) return;
            if (chosen == PauseChoice.GoOn)
            {
                pressIsHeld = true;
                return;
            }
            effects.Clear();
            sinceShock = ShakeFor;
            if (chosen == PauseChoice.StartAgain)
            {
                Flow.Restart();
                StartNight();
                Answer();
            }
            else
            {
                Flow.Leave();
                OpenTitle();
            }
        }

        private void OpenTitle()
        {
            Night = new Night(Yard.Clock, dice, _ => Hours.Title);
            PlayNight(CrowdGathersFor, new Controls(turn: TitleSway * (float)Math.Sin(Clock * TitleSwaySpeed)));
            happenings.Clear();
        }

        private void StartNight()
        {
            Night = new Night(Yard.Clock, dice, Hours.Wave);
            seconds.ReturnTo(0);
            pressIsHeld = true;
            happenings.Add(new Happening(What.HourStruck));
        }

        private void PlayNight(float dt, Controls controls)
        {
            Night.Step(0f, controls, happenings);
            var parts = (int)Math.Ceiling(dt / LongestStep);
            for (var i = 0; i < parts; i++) Night.Step(dt / parts, controls.Onwards, happenings);
        }

        private void Answer()
        {
            foreach (var happening in happenings) Answer(happening);
        }

        private void Answer(in Happening happening)
        {
            effects.Add(happening);
            switch (happening.What)
            {
                case What.ZombieHit:
                    if (!Calm) hitStop.Hold(HoldOnHit);
                    break;
                case What.PlayerDown:
                    Flow.Lose();
                    seconds.Add((int)Night.Survived);
                    goto case What.PlayerHit;
                case What.ZombieDown:
                case What.PlayerHit:
                    if (!Calm) hitStop.Hold(HoldOnKill);
                    sinceShock = 0f;
                    break;
            }
        }
    }
}
