using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

namespace DragonTreasure
{
    /// <summary>
    /// Performs the original W04 water material and W05 Visual Effect Graph assets
    /// on the same timeline as the scene's adapted effects. Original course assets
    /// are left intact; courseWater receives the builder's cloned water material.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class CourseVfxBridge : MonoBehaviour
    {
        public DragonTreasureSequence sequence;
        public VisualEffect[] torchFlames = Array.Empty<VisualEffect>();
        public VisualEffect breathFlame;
        public VisualEffect breathSmoke;
        public Renderer courseWater;
        public Renderer[] courseWaterExtra = Array.Empty<Renderer>();

        [Range(0f, 1f)] public float waterAlpha = 0.16f;
        [Range(0f, 2f)] public float effectTailSeconds = 0.8f;

        private static readonly int WaterAlpha = Shader.PropertyToID("_Water_Alpha");
        private MaterialPropertyBlock propertyBlock;
        private readonly List<EffectTrack> effects = new List<EffectTrack>();
        private bool initialized;
        private bool hasSample;
        private float lastTime;

        private sealed class EffectTrack
        {
            public VisualEffect effect;
            public float start;
            public float end;
            public bool emitting;
            public bool visible;

            public EffectTrack(VisualEffect effect, float start, float end)
            {
                this.effect = effect;
                this.start = start;
                this.end = end;
            }
        }

        private void Awake()
        {
            Initialize();
            SampleAt(sequence ? sequence.sequenceTime : 0f, true);
        }

        private void LateUpdate()
        {
            if (!sequence) return;
            float time = sequence.sequenceTime;
            // Replay and chapter seeks restart GPU simulations with a stable seed.
            // Ordinary playback only sends start/stop events at window boundaries.
            bool jumped = !hasSample || time < lastTime || time - lastTime > 0.35f;
            SampleAt(time, jumped);
        }

        public void SampleAt(float time, bool simulate = true)
        {
            Initialize();
            float sampleTime = Mathf.Max(0f, time);
            ApplyWater(courseWater, sampleTime);
            for (int i = 0; i < courseWaterExtra.Length; i++)
                ApplyWater(courseWaterExtra[i], sampleTime);

            bool paused = !Application.isPlaying || !sequence || !sequence.autoPlay || sequence.Finished;
            foreach (EffectTrack track in effects)
            {
                if (!track.effect) continue;
                if (simulate) SampleEffect(track, sampleTime, paused);
                else UpdateEffect(track, sampleTime, paused);
            }
            lastTime = sampleTime;
            hasSample = true;
        }

        private void Initialize()
        {
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            if (initialized) return;
            initialized = true;
            for (int i = 0; i < torchFlames.Length; i++)
                AddEffect(torchFlames[i], 2.5f + i * 0.25f, float.PositiveInfinity);
            AddEffect(breathFlame, 17.2f, 19.2f);
            AddEffect(breathSmoke, 17.2f, 22f);
        }

        private void AddEffect(VisualEffect effect, float start, float end)
        {
            if (!effect) return;
            foreach (EffectTrack existing in effects)
                if (existing.effect == effect) return;
            effect.resetSeedOnPlay = false;
            effect.startSeed = (uint)(2842 + effects.Count * 197);
            effects.Add(new EffectTrack(effect, start, end));
        }

        private void ApplyWater(Renderer target, float time)
        {
            if (!target) return;
            target.enabled = time < 11.7f;
            target.GetPropertyBlock(propertyBlock);
            float collapse = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10.45f, 11.7f, time));
            propertyBlock.SetFloat(WaterAlpha, waterAlpha * (1f - collapse));
            target.SetPropertyBlock(propertyBlock);
        }

        private void SampleEffect(EffectTrack track, float time, bool paused)
        {
            bool emitting = time >= track.start && time < track.end;
            bool visible = time >= track.start && time < track.end + effectTailSeconds;
            SetVisible(track, visible);
            if (!visible)
            {
                track.effect.Stop();
                track.effect.pause = true;
                track.emitting = false;
                return;
            }

            VisualEffect effect = track.effect;
            effect.pause = true;
            effect.Reinit();
            effect.Play();

            // These course graphs have short particle lifetimes. Two seconds of
            // pre-roll reproduces a steady flame without simulating the whole film.
            float tail = float.IsPositiveInfinity(track.end) ? 0f : Mathf.Max(0f, time - track.end);
            tail = Mathf.Min(tail, 2f);
            float activeAge = Mathf.Min(Mathf.Min(time, track.end) - track.start, 2f - tail);
            Advance(effect, Mathf.Max(0f, activeAge));
            if (!emitting)
            {
                effect.Stop();
                Advance(effect, tail);
            }
            effect.pause = paused;
            track.emitting = emitting;
        }

        private void UpdateEffect(EffectTrack track, float time, bool paused)
        {
            bool emitting = time >= track.start && time < track.end;
            bool visible = time >= track.start && time < track.end + effectTailSeconds;
            bool wasVisible = track.visible;
            SetVisible(track, visible);
            if (emitting && (!track.emitting || !wasVisible))
            {
                track.effect.Reinit();
                track.effect.Play();
            }
            else if (!emitting && track.emitting)
                track.effect.Stop();
            track.effect.pause = paused || !visible;
            track.emitting = emitting;
        }

        private static void SetVisible(EffectTrack track, bool visible)
        {
            // Only the prefab's VisualEffect object is toggled; scene lighting and
            // actor transforms live outside it and keep their timeline state.
            if (track.effect.gameObject.activeSelf != visible)
                track.effect.gameObject.SetActive(visible);
            track.effect.enabled = visible;
            track.visible = visible;
        }

        private static void Advance(VisualEffect effect, float seconds)
        {
            const float step = 1f / 60f;
            uint steps = (uint)Mathf.FloorToInt(seconds / step);
            if (steps > 0) effect.Simulate(step, steps);
            float remainder = seconds - steps * step;
            if (remainder > 0.00001f) effect.Simulate(remainder, 1);
        }
    }
}
