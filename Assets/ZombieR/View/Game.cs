using System;
using System.Collections.Generic;
using Kit;
using UnityEngine;

namespace ZombieR
{
    /// <summary>Connects the page, the player's hands and the speaker to the rules, and the rules to the screen.</summary>
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    public sealed class Game : MonoBehaviour
    {
        private const string LongestKey = "longest", MutedKey = "muted";
        private const float NightVolume = 0.5f;
        private const float KeyTurn = 2.3f, MouseTurn = 0.05f;

        [SerializeField] private Hud hud;
        [SerializeField] private Shader paint;
        [SerializeField] private Shader torch;

        private readonly Thumbs thumbs = new Thumbs();
        private readonly List<Finger> fingers = new List<Finger>();
        private Stage stage;
        private Painter painter;
        private YardView yard;
        private Speaker speaker;
        private Camera eye;
        private readonly PauseControls pauseControls = new PauseControls();
        /// <summary>The finger that pressed a button in the corner. It does not play until it lifts.</summary>
        private int? onButton;
        private bool pressIsUsed, probed, heldMouse, usesMouse;

        private static View View => HudLayout.Fit(Screen.width, Screen.height, WebPage.PixelRatio);
        private Pause Pause => stage.Pause;

        private void Awake()
        {
            var words = WebPage.Query("lang") == "en" ? Words.En : Words.Zh;
            stage = new Stage(words, (uint)DateTime.Now.Ticks, PlayerPrefs.GetInt(LongestKey), WebPage.ReducedMotion)
            {
                Touch = WebPage.FingerFirst,
                Muted = PlayerPrefs.GetInt(MutedKey) == 1,
            };
            eye = GetComponent<Camera>();
            painter = new Painter(paint);
            yard = new YardView(eye, torch);
            speaker = new Speaker(gameObject) { Muted = stage.Muted };
            foreach (What what in Enum.GetValues(typeof(What))) speaker.Prepare(Sounds.For(what));
            speaker.Prepare(Sounds.Night, loop: true);
            probed = WebPage.Query("probe") != null;
            WebPage.SleepWhenHidden();
            WebPage.LetMouseBeRefused();
        }

        private void OnDestroy()
        {
            painter.Dispose();
            yard.Dispose();
        }

        private void Update()
        {
            // They are read while the night waits too, so a thumb that moved meanwhile does not jerk the view after it.
            var controls = ReadControls(out var press);
            PauseChoice? choice = null;
            if (MustPause()) stage.Halt();
            else if (Pause.IsOn) choice = pauseControls.Read(Pause, PauseScreen.Lay(Pause, stage.Words.Pause, View), View);
            stage.PauseDown = pauseControls.Down;
            stage.Advance(Time.unscaledDeltaTime, controls, press, choice);
            speaker.Paused = Pause.IsOn;
            // Paused music counts as not playing, so a click on the pause screen would start it from its beginning.
            if (press && !Pause.IsOn) speaker.PlayMusic(Sounds.Night, NightVolume);
            HoldMouse(press, choice);
            PlaySounds();
            yard.Draw(stage, Pause.IsOn ? 0f : Time.unscaledDeltaTime);
            if (probed) WebPage.ShareState(Probe.Describe(stage, View));
        }

        private void OnPostRender() => painter.Paint(View, () => hud.Draw(painter, stage, eye, thumbs.Stick));

        private Controls ReadControls(out bool press)
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            var pointer = Pointer.Read();
            if (pointer.Began)
            {
                stage.Touch = pointer.Touch;
                var button = WebPage.HoldsMouse ? null : ButtonAt(pointer.At);
                pressIsUsed = button != null;
                if (!pointer.Touch) Press(button);
            }
            press = pointer.Began && !pressIsUsed || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
            var thumbed = ReadThumbs();
            return stage.Touch ? thumbed : ReadKeys(pointer.Held && !pressIsUsed);
        }

        private CornerButton? ButtonAt(Vector2 at)
        {
            View.ToField(at.x, at.y, out var x, out var y);
            return Corner.At(View, x, y, stage.CanPause && !Pause.IsOn);
        }

        private void Press(CornerButton? button)
        {
            if (button == CornerButton.Sound) ToggleSound();
            if (button == CornerButton.Pause) stage.Halt();
        }

        private Controls ReadThumbs()
        {
            fingers.Clear();
            for (var i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                var began = touch.phase == TouchPhase.Began;
                if (began)
                {
                    // It can have lifted between two frames, and a new finger gets its number.
                    if (touch.fingerId == onButton) onButton = null;
                    var button = ButtonAt(touch.position);
                    if (button != null) onButton = touch.fingerId;
                    Press(button);
                }
                if (touch.fingerId != onButton) fingers.Add(new Finger(touch.fingerId, touch.position.x, touch.position.y, began));
            }
            return thumbs.Read(fingers, Screen.width, Screen.height);
        }

        private static Controls ReadKeys(bool trigger)
        {
            float Axis(KeyCode less, KeyCode more) => (Input.GetKey(more) ? 1f : 0f) - (Input.GetKey(less) ? 1f : 0f);
            var turn = Axis(KeyCode.LeftArrow, KeyCode.RightArrow) * KeyTurn * Time.unscaledDeltaTime + Input.GetAxisRaw("Mouse X") * MouseTurn;
            return new Controls(
                Mathf.Clamp(Axis(KeyCode.S, KeyCode.W) + Axis(KeyCode.DownArrow, KeyCode.UpArrow), -1f, 1f),
                Axis(KeyCode.A, KeyCode.D),
                turn,
                Input.GetAxisRaw("Mouse Y") * MouseTurn,
                trigger || Input.GetKey(KeyCode.Space),
                Input.GetKeyDown(KeyCode.R));
        }

        // While the page holds the mouse, the browser keeps Esc to itself and only gives the mouse back, so a mouse that
        // is lost pauses too. A page that refuses to hold the mouse has none to lose, and the night goes on.
        private bool MustPause()
        {
            var holds = WebPage.HoldsMouse;
            var lost = heldMouse && !holds;
            heldMouse = holds;
            return WebPage.WasLeft() || lost || PauseControls.Asked && !Pause.IsOn;
        }

        // Unity asks for the mouse again at every click for as long as the state is Locked, so a night that waits lets go.
        private void HoldMouse(bool press, PauseChoice? choice)
        {
            if (stage.Touch) usesMouse = false;
            else if (Input.GetMouseButtonDown(0)) usesMouse = true;
            if (stage.Flow.Step != FlowStep.Playing || Pause.IsOn) Cursor.lockState = CursorLockMode.None;
            else if (usesMouse && (choice != null || press && Input.GetMouseButtonDown(0))) Cursor.lockState = CursorLockMode.Locked;
        }

        private void ToggleSound()
        {
            stage.Muted = speaker.Muted = !speaker.Muted;
            PlayerPrefs.SetInt(MutedKey, stage.Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void PlaySounds()
        {
            foreach (var happening in stage.Happenings)
            {
                speaker.Play(Sounds.For(happening.What), stage.LoudnessOf(happening));
                if (happening.What != What.PlayerDown) continue;
                PlayerPrefs.SetInt(LongestKey, stage.Longest);
                PlayerPrefs.Save();
            }
        }
    }
}
