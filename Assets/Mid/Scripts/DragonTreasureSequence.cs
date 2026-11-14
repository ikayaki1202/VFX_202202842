using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DragonTreasure
{
    /// <summary>
    /// A seekable, single-clock performance of the three VFX events in the scenario.
    /// Scene objects and particle prefabs remain separately editable in the Inspector.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DragonTreasureSequence : MonoBehaviour
    {
        [Header("Playback — R replay / Space pause / 1–3 chapters")]
        [Min(0f)] public float sequenceTime;
        public bool autoPlay = true;
        [Min(24f)] public float duration = 28f;
        [Tooltip("Mid 제출 영상(30초 이상)을 위한 전체 재생 속도. 파티클·VFX·카메라가 함께 느려집니다.")]
        [Range(0.5f, 1f)] public float playbackSpeed = 0.9f;
        public bool Finished { get; private set; }
        public int HitCount { get; private set; }
        public string CurrentStage { get; private set; }

        [Header("Camera and actors")]
        [Tooltip("Optional parent that places the authored cinematic coordinates inside another map.")]
        public Transform stageRoot;
        public Camera sceneCamera;
        public bool animateCamera = true;
        public bool firstPersonFall = true;
        public Transform player;
        public Transform playerBody;
        public Transform dragonHead;
        public Transform dragonJaw;
        public Transform mouth;
        public Transform[] swordPivots = Array.Empty<Transform>();
        public TrailRenderer[] swordTrails = Array.Empty<TrailRenderer>();
        public LineRenderer[] swordArcRenderers = Array.Empty<LineRenderer>();
        public Renderer[] eyeRenderers = Array.Empty<Renderer>();
        public Vector3 playerStart = new Vector3(0f, 0f, -3f);
        public Vector3 playerEntrance = new Vector3(0f, 0f, 1f);
        public Vector3 playerApproach = new Vector3(0f, 0f, 7f);
        public Vector3 playerTreasure = new Vector3(0f, 0f, 18f);
        public Vector3 arrowTarget = new Vector3(0f, 2f, 13f);
        public float dragonSleepPitch = -10f;
        public float dragonAwakePitch = 8f;
        public float dragonJawOpenPitch = -26f;
        public float dragonHeadLift = 0.3f;

        [Header("Alarm and torches")]
        public Renderer runeRenderer;
        public Light alarmLight;
        public ParticleSystem[] torchFlames = Array.Empty<ParticleSystem>();
        public ParticleSystem[] torchSmoke = Array.Empty<ParticleSystem>();
        public Light[] torchLights = Array.Empty<Light>();
        public Renderer[] torchLampRenderers = Array.Empty<Renderer>();

        [Header("Water containment and three projectiles")]
        public GameObject waterBarrier;
        public Renderer waterRenderer;
        public Collider waterCollider;
        public ParticleSystem waterSpray;
        public Transform[] rippleRings = Array.Empty<Transform>();
        public Transform[] arrows = Array.Empty<Transform>();
        public ParticleSystem arrowImpact;

        [Header("Course pistol — three shots")]
        public Transform pistolRecoilPivot;
        public Transform pistolMuzzlePoint;
        public ParticleSystem pistolMuzzleFlash;
        public ParticleSystem pistolSmoke;
        public ParticleSystem pistolShells;
        public AudioSource pistolAudio;
        public AudioClip pistolShot;

        [Header("Dragon breath")]
        public ParticleSystem breathFire;
        public ParticleSystem breathSmoke;
        public ParticleSystem chargeParticles;
        public ParticleSystem embers;
        public Light mouthLight;
        public Light playerHitLight;

        [Header("Captions")]
        public bool showCaptions = true;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI statusText;
        public TextMeshProUGUI endText;
        public UnityEngine.UI.Image fadeImage;

        [Serializable]
        public struct CameraKey
        {
            public float time;
            public Vector3 position;
            public Vector3 lookAt;
            public float fieldOfView;

            public CameraKey(float time, Vector3 position, Vector3 lookAt, float fieldOfView)
            {
                this.time = time;
                this.position = position;
                this.lookAt = lookAt;
                this.fieldOfView = fieldOfView;
            }
        }

        [Header("Editable cinematic camera keys (ascending time)")]
        public CameraKey[] cameraKeys =
        {
            new CameraKey(0f, new Vector3(.2f, 3.2f, -7f), new Vector3(0f, 2f, 5f), 58f),
            new CameraKey(2f, new Vector3(.3f, 3.2f, -6f), new Vector3(0f, 2.2f, 3f), 64f),
            new CameraKey(3.5f, new Vector3(.5f, 3.2f, -5f), new Vector3(0f, 2.1f, 5f), 64f),
            new CameraKey(5f, new Vector3(2.7f, 3.1f, 4f), new Vector3(0f, 2.4f, 13f), 53f),
            new CameraKey(11.7f, new Vector3(2.5f, 3f, 7f), new Vector3(0f, 2.2f, 13f), 53f),
            new CameraKey(15.5f, new Vector3(5.7f, 3.7f, 15.3f), new Vector3(0f, 3.2f, 23f), 57f),
            new CameraKey(17.2f, new Vector3(5.7f, 3.7f, 16f), new Vector3(0f, 2.8f, 21.5f), 57f),
            new CameraKey(19.2f, new Vector3(5.5f, 3.5f, 16f), new Vector3(0f, 1.7f, 20f), 57f),
            new CameraKey(22f, new Vector3(5f, 3.8f, 15f), new Vector3(0f, 1.4f, 20f), 57f)
        };

        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Dissolve = Shader.PropertyToID("_Dissolve");
        private static readonly int Impact = Shader.PropertyToID("_Impact");
        private static readonly int TimeOverride = Shader.PropertyToID("_TimeOverride");
        private static readonly float[] LaunchTimes = { 5.99f, 8.19f, 10.39f };
        private static readonly float[] HitTimes = { 6.05f, 8.25f, 10.45f };
        private static readonly float[] MilestoneTimes = { 2f, 2.2f, 2.5f, 6.05f, 8.25f, 10.45f, 11.7f, 15.5f, 16.4f, 17.2f, 18.6f, 19.2f, 24f };
        private static readonly string[] MilestoneNames =
        {
            "침입 경보 1회", "보안 경보 / 붉은 곡선 잔광", "작업등 순차 점등",
            "수막 명중 1 / 작은 파문", "수막 명중 2 / 큰 출렁임", "수막 명중 3 / 붕괴",
            "수막 제거 / 문 통과", "용 각성", "화염 예열 0.8초", "화염 분사 2초",
            "플레이어 피격 / 쓰러짐", "분사 종료 / 잔불과 연기", "보물 탈취 실패"
        };

        private readonly List<ParticleTrack> particleTracks = new List<ParticleTrack>();
        private MaterialPropertyBlock propertyBlock;
        // Persist authored rest poses when an editor preview is saved into the scene.
        // Otherwise Awake would capture the sampled pose and apply its offset twice.
        [SerializeField, HideInInspector] private bool restPoseCaptured;
        [SerializeField, HideInInspector] private Quaternion[] swordRestRotations;
        [SerializeField, HideInInspector] private Vector3[] swordTipOffsets;
        [SerializeField, HideInInspector] private Vector3[] rippleRestScales;
        [SerializeField, HideInInspector] private Vector3[] arrowRestScales;
        [SerializeField, HideInInspector] private Quaternion playerBodyRestRotation;
        [SerializeField, HideInInspector] private Vector3 playerBodyRestPosition;
        [SerializeField, HideInInspector] private Quaternion headRestRotation;
        [SerializeField, HideInInspector] private Vector3 headRestPosition;
        [SerializeField, HideInInspector] private Quaternion jawRestRotation;
        [SerializeField, HideInInspector] private Quaternion pistolRestRotation;
        [SerializeField, HideInInspector] private Vector3 pistolRestPosition;
        [SerializeField, HideInInspector] private float[] torchIntensities;
        private float previousTime;
        private int loggedMilestones;
        private int playedShots;
        private bool initialized;
        private bool lastAutoPlay;

        private sealed class ParticleTrack
        {
            public ParticleSystem system;
            public float start;
            public float end;
            public bool emitting;

            public ParticleTrack(ParticleSystem system, float start, float end)
            {
                this.system = system;
                this.start = start;
                this.end = end;
            }
        }

        private void Awake()
        {
            Initialize();
            Apply(Mathf.Clamp(sequenceTime, 0f, duration), true);
            previousTime = sequenceTime;
            MarkEarlierMilestones(sequenceTime);
            MarkEarlierShots(sequenceTime);
        }

        private void Update()
        {
            Initialize();
            HandleKeyboard();
            if (Application.isPlaying)
                Time.timeScale = playbackSpeed;
            if (lastAutoPlay != autoPlay)
            {
                SetParticlesPaused(!autoPlay);
                lastAutoPlay = autoPlay;
            }

            if (!autoPlay || Finished)
                return;

            float nextTime = Mathf.Min(sequenceTime + Time.deltaTime, duration);
            Apply(nextTime, false);
            LogMilestones(previousTime, nextTime);
            PlayCrossedShots(previousTime, nextTime);
            previousTime = nextTime;
            if (Finished)
                SetParticlesPaused(true);
        }

        /// <summary>Evaluate a complete, deterministic still, including particle ages.</summary>
        public void SampleAt(float time)
        {
            SampleAt(time, true);
        }

        /// <summary>
        /// Explicit preview/seek uses simulateParticles=true; realtime playback avoids
        /// repeatedly resimulating complete particle histories.
        /// </summary>
        public void SampleAt(float time, bool simulateParticles)
        {
            Initialize();
            Apply(Mathf.Clamp(time, 0f, duration), simulateParticles);
            previousTime = sequenceTime;
            MarkEarlierMilestones(sequenceTime);
            MarkEarlierShots(sequenceTime);
        }

        public void Replay()
        {
            Initialize();
            autoPlay = true;
            loggedMilestones = 0;
            playedShots = 0;
            if (pistolAudio) pistolAudio.Stop();
            Apply(0f, true);
            previousTime = 0f;
            lastAutoPlay = true;
        }

        public void TogglePause()
        {
            autoPlay = !autoPlay;
            SetParticlesPaused(!autoPlay);
            lastAutoPlay = autoPlay;
        }

        public void Seek(float time)
        {
            SampleAt(time, true);
        }

        public Vector3 StagePoint(Vector3 point)
        {
            return stageRoot ? stageRoot.TransformPoint(point) : point;
        }

        /// <summary>
        /// Rebuild caches after replacing scene actors. Put the newly assigned
        /// transforms in their authored neutral poses before calling this method.
        /// It captures references without applying or advancing the performance.
        /// </summary>
        public void RestoreAuthoredRestPose()
        {
            Initialize();
            for(int i=0;i<swordPivots.Length;i++)if(swordPivots[i])swordPivots[i].localRotation=swordRestRotations[i];
            for(int i=0;i<rippleRings.Length;i++)if(rippleRings[i])rippleRings[i].localScale=rippleRestScales[i];
            if(playerBody){playerBody.localRotation=playerBodyRestRotation;playerBody.localPosition=playerBodyRestPosition;}
            if(dragonHead){dragonHead.localRotation=headRestRotation;dragonHead.localPosition=headRestPosition;}
            if(dragonJaw)dragonJaw.localRotation=jawRestRotation;
            if(pistolRecoilPivot){pistolRecoilPivot.localRotation=pistolRestRotation;pistolRecoilPivot.localPosition=pistolRestPosition;}
        }

        public void RebindSceneReferences()
        {
            foreach (ParticleTrack track in particleTracks)
                if (track.system) track.system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleTracks.Clear();
            initialized = false;
            restPoseCaptured = false;
            Initialize();
            previousTime = sequenceTime;
            MarkEarlierMilestones(sequenceTime);
            MarkEarlierShots(sequenceTime);
        }

        private void Initialize()
        {
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            if (initialized)
                return;

            initialized = true;
            lastAutoPlay = autoPlay;
            if (!restPoseCaptured || swordRestRotations == null || swordRestRotations.Length != swordPivots.Length ||
                rippleRestScales == null || rippleRestScales.Length != rippleRings.Length ||
                arrowRestScales == null || arrowRestScales.Length != arrows.Length ||
                torchIntensities == null || torchIntensities.Length != torchLights.Length)
            {
                swordRestRotations = new Quaternion[swordPivots.Length];
                swordTipOffsets = new Vector3[swordPivots.Length];
                for (int i = 0; i < swordPivots.Length; i++)
                {
                    Transform pivot = swordPivots[i];
                    if (!pivot) continue;
                    swordRestRotations[i] = pivot.localRotation;
                    swordTipOffsets[i] = i < swordTrails.Length && swordTrails[i]
                        ? pivot.InverseTransformPoint(swordTrails[i].transform.position)
                        : Vector3.up * 2f;
                }
                rippleRestScales = CaptureScales(rippleRings);
                arrowRestScales = CaptureScales(arrows);
                if (playerBody)
                {
                    playerBodyRestRotation = playerBody.localRotation;
                    playerBodyRestPosition = playerBody.localPosition;
                }
                if (dragonHead)
                {
                    headRestRotation = dragonHead.localRotation;
                    headRestPosition = dragonHead.localPosition;
                }
                if (dragonJaw) jawRestRotation = dragonJaw.localRotation;
                if (pistolRecoilPivot)
                {
                    pistolRestRotation = pistolRecoilPivot.localRotation;
                    pistolRestPosition = pistolRecoilPivot.localPosition;
                }

                torchIntensities = new float[torchLights.Length];
                for (int i = 0; i < torchLights.Length; i++)
                    torchIntensities[i] = torchLights[i] ? (torchLights[i].intensity > 0.001f ? torchLights[i].intensity : 6f) : 0f;
                restPoseCaptured = true;
            }

            for (int i = 0; i < torchFlames.Length; i++)
                AddParticles(torchFlames[i], 2.5f + 0.25f * i, duration);
            for (int i = 0; i < torchSmoke.Length; i++)
                AddParticles(torchSmoke[i], 2.5f + 0.25f * i, duration);
            AddParticles(waterSpray, 10.45f, 11.7f);
            AddParticles(chargeParticles, 16.4f, 17.2f);
            AddParticles(breathFire, 17.2f, 19.2f);
            AddParticles(breathSmoke, 17.2f, 22f);
            AddParticles(embers, 19.2f, 23.5f);
            AddParticles(arrowImpact, HitTimes[0], HitTimes[0] + 0.12f);
            AddParticles(pistolMuzzleFlash, LaunchTimes[0], LaunchTimes[0] + 0.045f);
            AddParticles(pistolSmoke, LaunchTimes[0], LaunchTimes[0] + 0.15f);
            AddParticles(pistolShells, LaunchTimes[0], LaunchTimes[0] + 0.05f);
        }

        private void AddParticles(ParticleSystem system, float start, float end)
        {
            if (!system) return;
            foreach (ParticleTrack existing in particleTracks)
                if (existing.system == system) return;
            system.useAutoRandomSeed = false;
            system.randomSeed = (uint)(10931 + particleTracks.Count * 137);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleTracks.Add(new ParticleTrack(system, start, end));
        }

        private void HandleKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.rKey.wasPressedThisFrame) Replay();
            if (keyboard.spaceKey.wasPressedThisFrame) TogglePause();
            if (keyboard.digit1Key.wasPressedThisFrame) Seek(1.8f);
            if (keyboard.digit2Key.wasPressedThisFrame) Seek(5f);
            if (keyboard.digit3Key.wasPressedThisFrame) Seek(15.3f);
        }

        private void Apply(float time, bool simulateParticles)
        {
            sequenceTime = time;
            Finished = time >= duration;
            HitCount = time >= HitTimes[2] ? 3 : time >= HitTimes[1] ? 2 : time >= HitTimes[0] ? 1 : 0;
            CurrentStage = time < 2f ? "산업시설 침입" : time < 5f ? "침입 경보" : time < 11.7f ? "봉쇄 해제" : time < 15.5f ? "격리 구역 진입" : time < 24f ? "격리 실패" : "보물 탈취 실패";

            ApplyPlayer(time);
            ApplySwords(time, simulateParticles);
            ApplyAlarmAndTorches(time);
            ApplyDragon(time);
            ApplyCamera(time);
            ApplyPistol(time);
            ApplyWaterAndArrows(time);
            ApplyCaptions(time);
            UpdateParticles(time, simulateParticles);
        }

        private void ApplyPlayer(float time)
        {
            if (player)
            {
                if (time < 2f)
                    player.position = StagePoint(Vector3.Lerp(playerStart, playerEntrance, Smooth(time, 0f, 2f)));
                else if (time < 5f)
                    player.position = StagePoint(Vector3.Lerp(playerEntrance, playerApproach, Smooth(time, 2f, 5f)));
                else
                    player.position = StagePoint(Vector3.Lerp(playerApproach, playerTreasure, Smooth(time, 11.7f, 15.5f)));
            }
            if (playerBody)
            {
                float fallen = Smooth(time, 18.6f, 19.3f);
                playerBody.localRotation = playerBodyRestRotation * Quaternion.Euler(-80f * fallen, 0f, 0f);
                playerBody.localPosition = playerBodyRestPosition + Vector3.down * (0.45f * fallen);
            }
        }

        private void ApplySwords(float time, bool explicitSample)
        {
            float raise = Smooth(time, 2.2f, 3.1f);
            for (int i = 0; i < swordPivots.Length; i++)
            {
                Transform pivot = swordPivots[i];
                if (!pivot) continue;
                pivot.localRotation = swordRestRotations[i] * Quaternion.Euler(Mathf.Lerp(-65f, 0f, raise), 0f, 0f);
                if (i >= swordTrails.Length || !swordTrails[i]) continue;
                TrailRenderer trail = swordTrails[i];
                trail.time = explicitSample ? 3600f : .22f;
                trail.emitting = !explicitSample && time >= 2.2f && time <= 3.1f;
                // A short sampled ribbon keeps the curved silhouette visible in
                // off-line previews as well as the live TrailRenderer history.
                if (i < swordArcRenderers.Length && swordArcRenderers[i])
                {
                    var arc = swordArcRenderers[i];
                    arc.enabled = time >= 2.22f && time <= 3.3f;
                    arc.positionCount = 16;
                    for (int j = 0; j < 16; j++)
                    {
                        float sample = Mathf.Lerp(Mathf.Max(2.2f,time-.24f),Mathf.Min(time,3.1f),j/15f);
                        Quaternion rot = swordRestRotations[i] * Quaternion.Euler(Mathf.Lerp(-65f,0f,Smooth(sample,2.2f,3.1f)),0,0);
                        Vector3 local = pivot.localPosition + rot * Vector3.Scale(swordTipOffsets[i],pivot.localScale);
                        arc.SetPosition(j,pivot.parent ? pivot.parent.TransformPoint(local) : local);
                    }
                }
                if (!explicitSample) continue;
                trail.Clear();
                if (time < 2.2f || time > 3.3f) continue;
                float end = Mathf.Min(time, 3.1f);
                float start = Mathf.Max(2.2f, time - 0.2f);
                for (int step = 0; step <= 12; step++)
                {
                    float sample = Mathf.Lerp(start, end, step / 12f);
                    Quaternion rotation = swordRestRotations[i] * Quaternion.Euler(Mathf.Lerp(-65f, 0f, Smooth(sample, 2.2f, 3.1f)), 0f, 0f);
                    Vector3 localTip = pivot.localPosition + rotation * Vector3.Scale(swordTipOffsets[i], pivot.localScale);
                    trail.AddPosition(pivot.parent ? pivot.parent.TransformPoint(localTip) : localTip);
                }
            }
        }

        private void ApplyAlarmAndTorches(float time)
        {
            float alarm = time >= 2f && time < 3.7f ? Mathf.Exp(-(time - 2f) * 1.5f) * (0.65f + 0.35f * Mathf.Cos((time - 2f) * 16f)) : 0f;
            if (alarmLight)
            {
                alarmLight.enabled = alarm > 0.001f;
                alarmLight.intensity = alarm * 35f;
            }
            SetEmission(runeRenderer, new Color(1f, 0.035f, 0.01f) * (0.08f + alarm * 6f));
            for (int i = 0; i < eyeRenderers.Length; i++)
            {
                Renderer eye = eyeRenderers[i];
                if (!eye) continue;
                float lit = Smooth(time, 2f, 2.2f);
                eye.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColor, Color.Lerp(new Color(0.009f, 0.003f, 0.002f), new Color(0.55f, 0.015f, 0.005f), lit));
                propertyBlock.SetColor(EmissionColor, new Color(1f, 0.025f, 0.005f) * (lit * 15f));
                eye.SetPropertyBlock(propertyBlock);
            }
            for (int i = 0; i < torchLights.Length; i++)
            {
                Light torch = torchLights[i];
                if (!torch) continue;
                float ignition = Smooth(time, 2.5f + i * 0.25f, 2.65f + i * 0.25f);
                torch.enabled = ignition > 0f;
                float flicker = 0.92f + 0.06f * Mathf.Sin(time * 18f + i * 2f) + 0.03f * Mathf.Sin(time * 31f + i);
                torch.intensity = torchIntensities[i] * ignition * flicker;
            }
            for (int i = 0; i < torchLampRenderers.Length; i++)
            {
                float ignition = Smooth(time, 2.5f + i * 0.25f, 2.65f + i * 0.25f);
                SetEmission(torchLampRenderers[i], Color.Lerp(new Color(0.01f, 0.01f, 0.01f), new Color(4f, 2f, 0.7f), ignition));
            }
        }

        private void ApplyPistol(float time)
        {
            float recoil = 0f;
            for (int i = 0; i < LaunchTimes.Length; i++)
            {
                float age = time - LaunchTimes[i];
                if (age < 0f || age >= 0.18f) continue;
                recoil += age < 0.035f ? Smooth(age, 0f, 0.035f) : 1f - Smooth(age, 0.035f, 0.18f);
            }
            if (pistolRecoilPivot)
            {
                pistolRecoilPivot.localRotation = pistolRestRotation * Quaternion.Euler(-7f * recoil, 0f, 0f);
                pistolRecoilPivot.localPosition = pistolRestPosition + new Vector3(0f, 0f, -0.035f * recoil);
            }
            SetRepeatedParticleWindow(pistolMuzzleFlash, time, LaunchTimes, 0.045f);
            SetRepeatedParticleWindow(pistolSmoke, time, LaunchTimes, 0.15f);
            SetRepeatedParticleWindow(pistolShells, time, LaunchTimes, 0.05f);
        }

        private void ApplyWaterAndArrows(float time)
        {
            bool curtainPresent = time < 11.7f;
            if (waterBarrier && waterBarrier.activeSelf != curtainPresent)
                waterBarrier.SetActive(curtainPresent);
            if (waterCollider) waterCollider.enabled = curtainPresent;
            float collapse = Smooth(time, 10.45f, 11.7f);
            float wave = 0f;
            for (int i = 0; i < HitTimes.Length; i++)
            {
                float age = time - HitTimes[i];
                if (age >= 0f && age < 1.3f)
                    wave += (i + 1f) / 3f * Mathf.Exp(-age * 2.5f);
            }
            if (waterRenderer)
            {
                waterRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetFloat(Dissolve, collapse);
                propertyBlock.SetFloat(Impact, wave);
                propertyBlock.SetFloat(TimeOverride, time);
                waterRenderer.SetPropertyBlock(propertyBlock);
            }
            for (int i = 0; i < rippleRings.Length; i++)
            {
                Transform ring = rippleRings[i];
                if (!ring) continue;
                int hit = Mathf.Min(i, 2);
                float age = time - HitTimes[hit];
                bool visible = age >= 0f && age < 0.95f;
                if (ring.gameObject.activeSelf != visible) ring.gameObject.SetActive(visible);
                float expansion = Mathf.Lerp(0.12f, 1.7f + hit * 0.8f, Mathf.Clamp01(age / 0.95f));
                ring.localScale = rippleRestScales[i] * expansion;
            }
            for (int i = 0; i < arrows.Length; i++)
            {
                Transform arrow = arrows[i];
                if (!arrow) continue;
                int shot = Mathf.Min(i, 2);
                float flight = (time - LaunchTimes[shot]) / 0.06f;
                bool visible = flight >= 0f && flight < 1f;
                if (arrow.gameObject.activeSelf != visible) arrow.gameObject.SetActive(visible);
                Vector3 start = pistolMuzzlePoint ? pistolMuzzlePoint.position : StagePoint(playerApproach + new Vector3(0.25f, 1.6f, 0.6f));
                Vector3 target = StagePoint(arrowTarget + new Vector3((shot - 1) * 0.12f, (shot - 1) * 0.1f, 0f));
                arrow.position = Vector3.Lerp(start, target, Mathf.Clamp01(flight));
                arrow.rotation = Quaternion.LookRotation((target - start).normalized, Vector3.up);
                arrow.localScale = arrowRestScales[i];
            }
            SetRepeatedParticleWindow(arrowImpact, time, HitTimes, 0.12f);
        }

        private void SetRepeatedParticleWindow(ParticleSystem system, float time, float[] starts, float window)
        {
            if (!system) return;
            int latest = 0;
            for (int i = 1; i < starts.Length; i++)
                if (time >= starts[i]) latest = i;
            foreach (ParticleTrack track in particleTracks)
            {
                if (track.system != system) continue;
                float nextStart = starts[latest];
                if (!Mathf.Approximately(track.start, nextStart))
                {
                    track.emitting = false;
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                track.start = nextStart;
                track.end = nextStart + window;
                break;
            }
        }

        private void ApplyDragon(float time)
        {
            float awake = Smooth(time, 15.5f, 16.4f);
            float charge = Smooth(time, 16.4f, 17.2f);
            float fire = time >= 17.2f && time < 19.2f ? 1f : 0f;
            float jawOpen = Smooth(time, 16.4f, 17.2f) * (1f - Smooth(time, 19.2f, 20.1f));
            if (dragonHead)
            {
                float breathing = time >= 17.2f && time < 19.2f ? Mathf.Sin(time * 24f) * 0.35f : 0f;
                dragonHead.localRotation = headRestRotation * Quaternion.Euler(Mathf.Lerp(dragonSleepPitch, dragonAwakePitch, awake) + breathing, 0f, 0f);
                dragonHead.localPosition = headRestPosition + Vector3.up * (dragonHeadLift * awake);
            }
            if (dragonJaw)
                dragonJaw.localRotation = jawRestRotation * Quaternion.Euler(dragonJawOpenPitch * jawOpen, 0f, 0f);
            if (mouth && player)
                mouth.rotation = Quaternion.LookRotation(player.position + Vector3.up * 1.1f - mouth.position, Vector3.up);
            if (mouthLight)
            {
                float glow = time < 17.2f ? charge : time < 19.2f ? 1f : 1f - Smooth(time, 19.2f, 20.4f);
                mouthLight.enabled = glow > 0f;
                mouthLight.intensity = glow * (fire > 0f ? 9f : 5f) * (0.95f + 0.05f * Mathf.Sin(time * 35f));
            }
            if (playerHitLight)
            {
                float hit = time >= 18.4f && time < 20f ? Mathf.Sin(Mathf.Clamp01((time - 18.4f) / 1.6f) * Mathf.PI) : 0f;
                playerHitLight.enabled = hit > 0f;
                playerHitLight.intensity = hit * 6f;
            }
        }

        private void ApplyCamera(float time)
        {
            if (!animateCamera || !sceneCamera || cameraKeys == null || cameraKeys.Length == 0)
                return;
            CameraKey a = cameraKeys[0];
            CameraKey b = a;
            for (int i = 1; i < cameraKeys.Length; i++)
            {
                b = cameraKeys[i];
                if (time <= b.time) break;
                a = b;
            }
            float blend = b.time > a.time ? Smooth(time, a.time, b.time) : 0f;
            Vector3 position = StagePoint(Vector3.Lerp(a.position, b.position, blend));
            Vector3 target = StagePoint(Vector3.Lerp(a.lookAt, b.lookAt, blend));
            Quaternion rotation = Quaternion.LookRotation(target - position, Vector3.up);
            if (firstPersonFall)
            {
                float fall = Smooth(time, 18.6f, 19.4f);
                position += Vector3.down * (0.9f * fall);
                rotation *= Quaternion.Euler(0f, 0f, 55f * fall);
            }
            sceneCamera.transform.SetPositionAndRotation(position, rotation);
            sceneCamera.fieldOfView = Mathf.Lerp(a.fieldOfView, b.fieldOfView, blend);
        }

        private void ApplyCaptions(float time)
        {
            if (titleText)
            {
                titleText.gameObject.SetActive(showCaptions && time < 22f);
                titleText.text = time < 2f ? "산업시설 침입" : time < 5f ? "01  침입 경보" : time < 15.5f ? "02  봉쇄 해제" : "03  격리 실패";
            }
            if (statusText)
            {
                statusText.gameObject.SetActive(showCaptions && time < 22f);
                statusText.text = time < 2f ? "202202842 황승경  |  산업시설 잠입 VFX" :
                    time < 2.5f ? "침입 감지 · 보안 경보 발동" :
                    time < 5f ? "붉은 잔광 · 작업등 순차 점등" :
                    time < 10.45f ? "물 방어막 · 권총  " + HitCount + " / 3" :
                    time < 11.7f ? "세 번째 명중 · 수막 붕괴" :
                    time < 15.5f ? "격리 구역으로 진입" :
                    time < 16.4f ? "잠들어 있던 용의 각성" :
                    time < 17.2f ? "화염 예열  0.8초" :
                    time < 19.2f ? "전방 화염 분사  2초" : "잔불과 연기";
            }
            if (fadeImage)
            {
                Color color = fadeImage.color;
                color.a = Smooth(time, 22f, 24f);
                fadeImage.color = color;
            }
            if (endText)
            {
                endText.gameObject.SetActive(time >= 24f);
                endText.text = "보물 탈취 실패\n<size=45%>202202842 황승경</size>";
            }
        }

        private void UpdateParticles(float time, bool simulate)
        {
            foreach (ParticleTrack track in particleTracks)
            {
                ParticleSystem system = track.system;
                if (!system) continue;
                bool shouldEmit = time >= track.start && time < track.end;
                if (simulate)
                {
                    system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ParticleSystem.EmissionModule emission = system.emission;
                    emission.enabled = true;
                    if (time >= track.start)
                    {
                        float activeAge = Mathf.Min(time, track.end) - track.start;
                        system.Simulate(activeAge, true, true, true);
                        if (time >= track.end)
                        {
                            emission.enabled = false;
                            system.Simulate(time - track.end, true, false, true);
                        }
                        if (Application.isPlaying && autoPlay && !Finished)
                        {
                            // Play resumes the sampled particle ages. Disabling emission
                            // after the event lets existing smoke and sparks decay.
                            emission.enabled = shouldEmit;
                            system.Play(true);
                        }
                        else system.Pause(true);
                    }
                    track.emitting = shouldEmit;
                    continue;
                }
                if (shouldEmit && !track.emitting)
                {
                    ParticleSystem.EmissionModule emission = system.emission;
                    emission.enabled = true;
                    system.Play(true);
                }
                else if (!shouldEmit && track.emitting)
                {
                    ParticleSystem.EmissionModule emission = system.emission;
                    emission.enabled = false;
                    system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                track.emitting = shouldEmit;
            }
        }

        private void SetParticlesPaused(bool paused)
        {
            foreach (ParticleTrack track in particleTracks)
            {
                if (!track.system || sequenceTime < track.start) continue;
                if (paused) track.system.Pause(true);
                else if (track.system.IsAlive(true) || track.emitting) track.system.Play(true);
            }
        }

        private void SetEmission(Renderer target, Color color)
        {
            if (!target) return;
            target.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(EmissionColor, color);
            target.SetPropertyBlock(propertyBlock);
        }

        private void LogMilestones(float from, float to)
        {
            for (int i = 0; i < MilestoneTimes.Length; i++)
            {
                int bit = 1 << i;
                if ((loggedMilestones & bit) != 0 || MilestoneTimes[i] <= from || MilestoneTimes[i] > to) continue;
                loggedMilestones |= bit;
                Debug.Log("[용의 보물] " + MilestoneTimes[i].ToString("0.00") + "s · " + MilestoneNames[i], this);
            }
        }

        private void MarkEarlierMilestones(float time)
        {
            loggedMilestones = 0;
            for (int i = 0; i < MilestoneTimes.Length; i++)
                if (MilestoneTimes[i] <= time) loggedMilestones |= 1 << i;
        }

        private void PlayCrossedShots(float from, float to)
        {
            for (int i = 0; i < LaunchTimes.Length; i++)
            {
                int bit = 1 << i;
                if ((playedShots & bit) != 0 || LaunchTimes[i] <= from || LaunchTimes[i] > to) continue;
                playedShots |= bit;
                if (pistolAudio && pistolShot) pistolAudio.PlayOneShot(pistolShot);
            }
        }

        private void MarkEarlierShots(float time)
        {
            playedShots = 0;
            for (int i = 0; i < LaunchTimes.Length; i++)
                if (LaunchTimes[i] <= time) playedShots |= 1 << i;
        }

        private static float Smooth(float time, float start, float end)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
        }

        private static Vector3[] CaptureScales(Transform[] transforms)
        {
            Vector3[] scales = new Vector3[transforms.Length];
            for (int i = 0; i < transforms.Length; i++)
                scales[i] = transforms[i] ? transforms[i].localScale : Vector3.one;
            return scales;
        }
    }
}
