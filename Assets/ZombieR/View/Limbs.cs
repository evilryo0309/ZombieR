using Kit;
using UnityEngine;

namespace ZombieR
{
    /// <summary>The limbs of one zombie in one frame, as pitch and roll round each joint. Torch.shader reads them.</summary>
    public static class Limbs
    {
        public const int Body = 0, Head = 1, LeftArm = 2, RightArm = 3, LeftLeg = 4, RightLeg = 5, HalfFace = 6;
        public const int Count = 7;

        /// <param name="limbs">Takes the pose. X is pitch, Y is roll, and W is 1 for a limb that is gone.</param>
        public static void Of(Zombie zombie, float clock, Vector4[] limbs)
        {
            var step = zombie.Walked * (zombie.Breed == Breed.Runner ? 2.6f : 4.2f);
            // Two of a kind that rose together still sway apart.
            var sway = Mathf.Sin(clock * 1.7f + zombie.At.X * 3f + zombie.At.Y);
            var swing = Mathf.Sin(Mathf.Min(1f, zombie.SwingShare * 1.4f) * Mathf.PI);
            var climb = 1f - Curve.Smooth(zombie.Risen);
            var (lean, reach, stride) = zombie.Breed == Breed.Runner ? (0.42f, -0.5f, 0.95f)
                : zombie.Breed == Breed.Brute ? (0.1f, -0.35f, 0.4f)
                : (0.14f, -1.25f, 0.5f);

            limbs[Body] = new Vector4(lean + swing * 0.3f + climb * 0.4f, sway * 0.05f + Mathf.Sin(step) * 0.05f);
            limbs[Head] = new Vector4(-lean - climb * 0.6f, sway * 0.13f);
            limbs[HalfFace] = limbs[Head];
            limbs[HalfFace].w = zombie.Health < zombie.Breed.Health && zombie.Health <= zombie.Breed.Health / 2 ? 1f : 0f;
            var arm = reach - swing * 1.3f - climb * 1.4f;
            limbs[LeftArm] = new Vector4(arm + Mathf.Sin(step) * 0.22f + sway * 0.06f, -0.12f);
            limbs[RightArm] = new Vector4(arm * 0.86f - Mathf.Sin(step) * 0.22f - sway * 0.05f, 0.1f);
            limbs[LeftLeg] = new Vector4(-Mathf.Sin(step) * stride, 0f);
            limbs[RightLeg] = new Vector4(Mathf.Sin(step) * stride, 0f);
        }
    }
}
