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
        private bool pressIsUsed, probed, heldMouse;

        private static View View => Hud.Fit(Screen.width, Screen.height);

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
            var controls = ReadControls(out var press);
            PauseWhenAsked();
            stage.Advance(Time.unscaledDeltaTime, controls, press);
            if (press) speaker.PlayMusic(Sounds.Night, NightVolume);
            HoldMouse(press);
            PlaySounds();
            yard.Draw(stage, Time.unscaledDeltaTime);
            if (probed) WebPage.ShareState(Probe.Describe(stage));
        }

        private void OnPostRender() => painter.Paint(View, () => hud.Draw(painter, stage, eye, thumbs.Stick));

        private Controls ReadControls(out bool press)
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            var pointer = Pointer.Read();
            if (pointer.Began)
            {
                stage.Touch = pointer.Touch;
                View.ToField(pointer.At.x, pointer.At.y, out var x, out var y);
                pressIsUsed = MuteButton.Holds(View, x, y) && !WebPage.HoldsMouse;
                if (pressIsUsed) ToggleSound();
            }
            press = pointer.Began && !pressIsUsed || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
            // The press that starts a night does not also fire.
            if (press && pointer.Began && (stage.Flow.Step != FlowStep.Playing || stage.Paused)) pressIsUsed = true;
            return stage.Touch ? ReadThumbs() : ReadKeys(pointer.Held && !pressIsUsed);
        }

        private Controls ReadThumbs()
        {
            fingers.Clear();
            for (var i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                fingers.Add(new Finger(touch.fingerId, touch.position.x, touch.position.y, touch.phase == TouchPhase.Began));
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

        // Esc pauses. While the page holds the mouse, the browser keeps that key to itself and only gives the mouse back,
        // so a mouse that is lost pauses too. A page that refuses to hold the mouse has none to lose, and the night goes on.
        private void PauseWhenAsked()
        {
            var holds = WebPage.HoldsMouse;
            if (Input.GetKeyDown(KeyCode.Escape) || heldMouse && !holds) stage.Pause();
            heldMouse = holds;
        }

        // Unity asks for the mouse again at every click for as long as the state is Locked, so a night that waits lets go.
        private void HoldMouse(bool press)
        {
            if (stage.Flow.Step != FlowStep.Playing || stage.Paused) Cursor.lockState = CursorLockMode.None;
            else if (press && Input.GetMouseButtonDown(0) && !stage.Touch) Cursor.lockState = CursorLockMode.Locked;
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
