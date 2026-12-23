using System;
using System.Collections.Generic;
using Kit;
using UnityEngine;

namespace ZombieR
{
    /// <summary>Draws the yard and everyone in it from the player's eyes.</summary>
    public sealed class YardView : IDisposable
    {
        private const float Tall = 78f, Wide = 60f;
        private const float DownFor = 0.45f, GoneAfter = 1.5f;

        private static readonly int LimbsId = Shader.PropertyToID("_Limbs"), HipId = Shader.PropertyToID("_Hip"), BlinkId = Shader.PropertyToID("_Blink");

        private readonly Camera camera;
        private readonly Material material;
        private readonly MaterialPropertyBlock still = new MaterialPropertyBlock(), moving = new MaterialPropertyBlock();
        private readonly Vector4[] limbs = new Vector4[Limbs.Count];
        private readonly Dictionary<Breed, (Mesh Mesh, Vector3 Hip)> bodies = new Dictionary<Breed, (Mesh, Vector3)>();
        private readonly Mesh ground, stones, fence, sky, gun, lamp, hourHand, minuteHand;
        private readonly Glide health = new Glide(0.5f);
        private System.Numerics.Vector2 lastAt;
        private float walked;

        /// <summary>How high the view is, in degrees. A phone held upright sees more.</summary>
        public static float FieldOfView(float aspect) => aspect < 1f ? Tall : Wide;

        public YardView(Camera camera, Shader torch)
        {
            this.camera = camera;
            material = new Material(torch);
            still.SetVectorArray(LimbsId, limbs);
            ground = Models.Ground();
            stones = Models.Stones();
            fence = Models.Fence();
            sky = Models.Sky();
            gun = Models.Gun();
            lamp = Models.Lamp();
            hourHand = Models.ClockHand(1.35f, 0.24f);
            minuteHand = Models.ClockHand(2.15f, 0.14f);
            foreach (var breed in new[] { Breed.Walker, Breed.Runner, Breed.Brute }) bodies.Add(breed, (Models.Zombie(breed, out var hip), hip));
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(material);
            foreach (var mesh in new[] { ground, stones, fence, sky, gun, lamp, hourHand, minuteHand }) UnityEngine.Object.Destroy(mesh);
            foreach (var body in bodies.Values) UnityEngine.Object.Destroy(body.Mesh);
        }

        /// <summary>Call once a frame, after the stage has moved on.</summary>
        public void Draw(Stage stage, float dt)
        {
            var night = stage.Night;
            health.To(stage.Flow.Step == FlowStep.Title ? Player.MostHealth : night.Player.Health);
            health.Tick(dt);
            MoveCamera(stage);
            Light(stage);

            Put(sky, Matrix4x4.Translate(camera.transform.position));
            Put(ground, Matrix4x4.identity);
            Put(stones, Matrix4x4.identity);
            Put(fence, Matrix4x4.identity);
            DrawClock(night);
            DrawZombies(stage);
            if (night.Lamp is { } at) Put(lamp, Matrix4x4.TRS(On(at) + Vector3.up * (0.08f + Mathf.Sin(stage.Clock * 2.2f) * 0.05f), Quaternion.Euler(0f, stage.Clock * 40f, 0f), Vector3.one));
            if (stage.Flow.Step == FlowStep.Playing) DrawGun(stage);
        }

        private void MoveCamera(Stage stage)
        {
            var player = stage.Night.Player;
            walked += System.Numerics.Vector2.Distance(player.At, lastAt);
            lastAt = player.At;
            var bob = stage.Calm ? 0f : Mathf.Sin(walked * 3.4f) * 0.035f;
            // The last hit puts the player on the ground, looking up.
            var fall = stage.Flow.Step == FlowStep.Lost ? Curve.Smooth(stage.Flow.Age / 0.9f) : 0f;
            var shake = new Vector3(Mathf.Sin(stage.Clock * 95f), Mathf.Cos(stage.Clock * 71f), 0f) * (stage.Shake * 1.1f);
            var pitch = Mathf.Lerp(-player.Pitch * Mathf.Rad2Deg, -24f, fall);

            camera.fieldOfView = FieldOfView(camera.aspect);
            camera.transform.SetPositionAndRotation(
                On(player.At) + Vector3.up * Mathf.Lerp(Player.EyeHeight + bob, 0.32f, fall),
                Quaternion.Euler(pitch, player.Yaw * Mathf.Rad2Deg, stage.Calm ? 0f : fall * 17f) * Quaternion.Euler(shake));
        }

        // The player's health is the light: each hit makes it narrower and weaker.
        private void Light(Stage stage)
        {
            var share = Curve.Clamp01((health.Now - 1f) / (Player.MostHealth - 1f));
            var flicker = stage.Calm || share > 0.4f ? 1f : 0.88f + 0.12f * Mathf.Sin(stage.Clock * 23f) * Mathf.Sin(stage.Clock * 7.3f);
            var on = stage.Flow.Step == FlowStep.Lost ? 1f - Curve.Smooth(stage.Flow.Age / 1.4f) * 0.75f : 1f;
            var edge = Mathf.Lerp(20f, 33f, share) * Mathf.Deg2Rad;
            material.SetVector("_LampWay", camera.transform.forward);
            material.SetVector("_LampBeam", new Vector4(Mathf.Cos(edge), Mathf.Cos(edge * 0.42f), Mathf.Lerp(8f, 15f, share), 1.9f * flicker * on));
            material.SetVector("_LampInk", new Vector4(1.1f, 0.97f, 0.86f, 0f));
            material.SetVector("_SkyInk", new Vector4(0.42f, 0.38f, 0.56f, 0f));
            material.SetColor("_FogInk", new Color(0.075f, 0.047f, 0.11f));
            var flash = 1f - Curve.Clamp01(AgeOf(stage, What.Shot) / 0.07f);
            material.SetVector("_FlashInk", new Vector4(1f, 0.72f, 0.36f, stage.Calm ? 0f : flash * 0.9f));
            var glimmer = stage.Night.Lamp is { } at ? new Vector4(at.X, 0.5f, at.Y, 1.5f + 0.1f * Mathf.Sin(stage.Clock * 5f)) : Vector4.zero;
            material.SetVector("_Glimmer", glimmer);
            material.SetVector("_GlimmerInk", new Vector4(2.1f, 1.35f, 0.55f, 0f));
        }

        private void DrawClock(Night night)
        {
            void Hand(Mesh hand, float turn, float forward) =>
                Put(hand, Matrix4x4.TRS(Models.ClockFace + Vector3.back * forward, Quaternion.Euler(0f, 0f, -turn * 360f), Vector3.one));
            Hand(hourHand, (night.Hour + night.HourShare) / 12f, 0.06f);
            Hand(minuteHand, night.HourShare, 0.1f);
        }

        private void DrawZombies(Stage stage)
        {
            foreach (var zombie in stage.Night.Zombies)
            {
                var sunk = (1f - Curve.Smooth(zombie.Risen)) * (zombie.Breed.HeadHeight + 0.5f);
                Limbs.Of(zombie, stage.Clock, limbs);
                Put(zombie, Matrix4x4.TRS(On(zombie.At) + Vector3.down * sunk, Facing(zombie), Vector3.one), WasJustHit(stage, zombie) ? 0.85f : 0f);
            }
            foreach (var effect in stage.Effects)
            {
                if (effect.What.What != What.ZombieDown || effect.Age > GoneAfter) continue;
                var zombie = effect.What.Zombie;
                var fall = Curve.Smooth(effect.Age / DownFor);
                var sunk = Curve.Smooth(Curve.Seg(effect.Age, 0.75f, GoneAfter)) * 0.8f;
                Limbs.Of(zombie, 0f, limbs);
                Put(zombie, Matrix4x4.TRS(On(zombie.At) + Vector3.up * (0.2f * fall - sunk), Facing(zombie) * Quaternion.Euler(-86f * fall, 0f, 0f), Vector3.one), effect.Age < 0.07f ? 1f : 0f);
            }
        }

        private static bool WasJustHit(Stage stage, Zombie zombie)
        {
            foreach (var effect in stage.Effects)
                if (effect.What.What == What.ZombieHit && effect.What.Zombie == zombie && effect.Age < 0.07f) return true;
            return false;
        }

        private void DrawGun(Stage stage)
        {
            var kick = stage.Calm ? 0f : 1f - Curve.Out(AgeOf(stage, What.Shot) / 0.2f);
            var away = Mathf.Sin(Curve.Smooth(stage.Night.Gun.ReloadShare) * Mathf.PI);
            var rise = 1f - Curve.Out(stage.Flow.Age / 0.7f);
            var side = stage.Calm ? 0f : Mathf.Sin(walked * 1.7f) * 0.006f;
            var tall = camera.aspect < 1f;
            var at = new Vector3((tall ? 0.105f : 0.2f) + side, (tall ? -0.2f : -0.17f) - away * 0.16f - rise * 0.3f, 0.42f - kick * 0.07f);
            var turn = Quaternion.Euler(-kick * 11f + away * 38f, tall ? -5f : -7f, away * 12f);
            Put(gun, camera.transform.localToWorldMatrix * Matrix4x4.TRS(at, turn, Vector3.one));
        }

        private static float AgeOf(Stage stage, What what)
        {
            for (var i = stage.Effects.Count - 1; i >= 0; i--)
                if (stage.Effects[i].What.What == what) return stage.Effects[i].Age;
            return float.PositiveInfinity;
        }

        private void Put(Mesh mesh, Matrix4x4 place) => Graphics.DrawMesh(mesh, place, material, 0, camera, 0, still);

        private void Put(Zombie zombie, Matrix4x4 place, float blink)
        {
            var (mesh, hip) = bodies[zombie.Breed];
            moving.SetVectorArray(LimbsId, limbs);
            moving.SetVector(HipId, hip);
            moving.SetFloat(BlinkId, blink);
            Graphics.DrawMesh(mesh, place, material, 0, camera, 0, moving);
        }

        private static Quaternion Facing(Zombie zombie) => Quaternion.Euler(0f, zombie.Yaw * Mathf.Rad2Deg, 0f);

        private static Vector3 On(System.Numerics.Vector2 at) => new Vector3(at.X, 0f, at.Y);
    }
}
