namespace ZombieR
{
    /// <summary>What the player asks for in one frame. A key and a thumb both end up here.</summary>
    public readonly struct Controls
    {
        /// <summary>From -1 to 1.</summary>
        public readonly float Forward, Strafe;
        /// <summary>How far to look round in this frame, in radians. Right and up are positive.</summary>
        public readonly float Turn, Tilt;
        public readonly bool Fire, Reload;
        /// <summary>True for a gun that fires by itself while it points at a zombie, for a player with two thumbs.</summary>
        public readonly bool Auto;

        public Controls(float forward = 0f, float strafe = 0f, float turn = 0f, float tilt = 0f, bool fire = false, bool reload = false, bool auto = false)
        {
            Forward = forward;
            Strafe = strafe;
            Turn = turn;
            Tilt = tilt;
            Fire = fire;
            Reload = reload;
            Auto = auto;
        }

        /// <summary>The same without the look round, for the rest of a frame that has already turned.</summary>
        public Controls Onwards => new Controls(Forward, Strafe, 0f, 0f, Fire, Reload, Auto);

        /// <summary>The same with the trigger let go.</summary>
        public Controls WithoutFire => new Controls(Forward, Strafe, Turn, Tilt, false, Reload, Auto);
    }
}
