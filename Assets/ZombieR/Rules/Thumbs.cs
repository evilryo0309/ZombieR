using System;
using System.Collections.Generic;

namespace ZombieR
{
    /// <summary>One finger on the screen, in pixels from the bottom left.</summary>
    public readonly struct Finger
    {
        public readonly int Id;
        public readonly float X, Y;
        /// <summary>True in the frame in which it landed.</summary>
        public readonly bool Began;

        public Finger(int id, float x, float y, bool began)
        {
            Id = id;
            X = x;
            Y = y;
            Began = began;
        }
    }

    /// <summary>The controls of a phone. A thumb that lands on the left walks, one that lands on the right looks round.</summary>
    public sealed class Thumbs
    {
        /// <summary>How far to push for full speed, as a share of the short side of the screen.</summary>
        public const float StickRadius = 0.15f;
        /// <summary>How far a swipe along the whole short side turns, in radians.</summary>
        private const float TurnPerSwipe = 3.2f;

        private int? walking, looking;
        private float stickX, stickY, thumbX, thumbY, lookX, lookY;

        /// <summary>Where the left thumb landed and where it is now, or null while it is up.</summary>
        public (float X, float Y, float ThumbX, float ThumbY)? Stick =>
            walking == null ? ((float, float, float, float)?)null : (stickX, stickY, thumbX, thumbY);

        /// <summary>Reads the fingers that are down in this frame.</summary>
        public Controls Read(IReadOnlyList<Finger> fingers, float width, float height)
        {
            float shortSide = Math.Min(width, height), turn = 0f, tilt = 0f;
            bool walks = false, looks = false;
            foreach (var finger in fingers)
            {
                if (finger.Began) Land(finger, width);
                if (finger.Id == walking)
                {
                    walks = true;
                    (thumbX, thumbY) = (finger.X, finger.Y);
                }
                else if (finger.Id == looking)
                {
                    looks = true;
                    turn = (finger.X - lookX) / shortSide * TurnPerSwipe;
                    tilt = (finger.Y - lookY) / shortSide * TurnPerSwipe;
                    (lookX, lookY) = (finger.X, finger.Y);
                }
            }
            if (!walks) walking = null;
            if (!looks) looking = null;
            var full = shortSide * StickRadius;
            return walks
                ? new Controls(Push((thumbY - stickY) / full), Push((thumbX - stickX) / full), turn, tilt, auto: true)
                : new Controls(turn: turn, tilt: tilt, auto: true);
        }

        private void Land(Finger finger, float width)
        {
            // A thumb can lift and land again between two frames, and it keeps its number.
            if (walking == finger.Id) walking = null;
            if (looking == finger.Id) looking = null;
            if (finger.X < width / 2f && walking == null)
            {
                walking = finger.Id;
                (stickX, stickY) = (finger.X, finger.Y);
            }
            else if (finger.X >= width / 2f && looking == null)
            {
                looking = finger.Id;
                (lookX, lookY) = (finger.X, finger.Y);
            }
        }

        private static float Push(float share) => Math.Clamp(share, -1f, 1f);
    }
}
