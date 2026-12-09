using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaucerAnts
{
    [RequireComponent(typeof(AudioSource))]
    public sealed partial class SaucerAntsGame : MonoBehaviour
    {
        private const float RoundTime = 90f;
        private const int Goal = 18;
        private const int Capacity = 6;
        private const float HalfWidth = 15.5f;
        private const float HalfDepth = 10f;
        private static readonly Vector3 Nest = new(0f, 0f, -7.4f);
        private static readonly Vector3[] Patches =
        {
            new(-10f, 0f, 3.5f), new(0f, 0f, 7.2f), new(10f, 0f, 3.5f)
        };

        [SerializeField] private Camera gameCamera;
        [SerializeField] private Material baseMaterial;

        private enum Phase { Briefing, Rescue, Victory, Timeout }

        private sealed class Ant
        {
            public Transform Body;
            public Vector3 Home;
            public float Seed;
        }

        private readonly List<Ant> ants = new();
        private readonly List<Ant> cargo = new();
        private readonly Transform[] sentries = new Transform[2];
        private Transform world;
        private Transform saucer;
        private Transform saucerHull;
        private Transform beam;
        private Transform beamRing;
        private Transform padLights;
        private AudioSource audioSource;
        private AudioClip liftSound;
        private AudioClip dockSound;
        private AudioClip hitSound;
        private Phase phase;
        private Vector3 velocity;
        private float elapsed;
        private float recovery;
        private float docking;
        private int rescued;
        private bool lifting;
        private float toastTime;
        private string toast;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            liftSound = Tone("Lift", 520f, 840f, 0.13f);
            dockSound = Tone("Dock", 420f, 1030f, 0.28f);
            hitSound = Tone("Hit", 160f, 65f, 0.28f);
            ConfigureCamera();
            BuildWorld();
            ResetRound(Phase.Briefing);
        }

        private void OnDestroy()
        {
            foreach (Material material in generatedMaterials)
                Destroy(material);
            Destroy(liftSound);
            Destroy(dockSound);
            Destroy(hitSound);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && Application.CanStreamedLevelBeLoaded("KarincaAtolyesi"))
            {
                SceneManager.LoadScene("KarincaAtolyesi");
                return;
            }

            ConfigureCamera();
            if (phase != Phase.Rescue)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    ResetRound(Phase.Rescue);
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetRound(Phase.Rescue);
                return;
            }

            float dt = Time.deltaTime;
            elapsed += dt;
            recovery = Mathf.Max(0f, recovery - dt);
            toastTime = Mathf.Max(0f, toastTime - dt);
            if (elapsed >= RoundTime)
            {
                SwitchPhase(Phase.Timeout);
                return;
            }

            MoveSaucer(dt);
            AnimateAnts();
            MoveSentries();
            UpdateRecovery();
            UpdateRescue(dt);
        }

        private void ResetRound(Phase next)
        {
            elapsed = 0f;
            recovery = 0f;
            docking = 0f;
            rescued = 0;
            toastTime = 0f;
            velocity = Vector3.zero;
            cargo.Clear();
            saucer.position = Nest;
            saucerHull.localPosition = Vector3.up * 1.55f;
            saucerHull.localRotation = Quaternion.identity;
            for (int i = 0; i < ants.Count; i++)
            {
                float angle = i * 2.39996f;
                float radius = 0.7f + 0.95f * (i % 8) / 7f;
                Ant ant = ants[i];
                ant.Home = Patches[i / 8] + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
                ant.Body.gameObject.SetActive(true);
            }
            AnimateAnts();
            MoveSentries();
            SwitchPhase(next);
        }

        private void SwitchPhase(Phase next)
        {
            phase = next;
            lifting = false;
            beam.gameObject.SetActive(false);
            beamRing.gameObject.SetActive(false);
        }

        private void ConfigureCamera()
        {
            float aspect = (float)Screen.width / Mathf.Max(Screen.height, 1);
            gameCamera.orthographicSize = Mathf.Max(12.7f, 19f / Mathf.Max(aspect, 0.5f));
        }

        private void MoveSaucer(float dt)
        {
            float x = Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow);
            float z = Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow);
            lifting = Input.GetKey(KeyCode.Space) && recovery <= 0f;
            Vector3 input = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
            float speed = recovery > 0f ? 2.7f : lifting ? 4.9f : 8.5f;
            velocity = Vector3.MoveTowards(velocity, input * speed, 26f * dt);
            Vector3 position = saucer.position + velocity * dt;
            position.x = Mathf.Clamp(position.x, -HalfWidth, HalfWidth);
            position.z = Mathf.Clamp(position.z, -HalfDepth, HalfDepth);
            saucer.position = position;
            saucerHull.localPosition = Vector3.up * (1.55f + 0.09f * Mathf.Sin(elapsed * 5f));
            saucerHull.localRotation = Quaternion.Euler(velocity.z * 2f, elapsed * 35f, -velocity.x * 2f);
            beam.gameObject.SetActive(lifting);
            beamRing.gameObject.SetActive(lifting);
            beamRing.localRotation = Quaternion.Euler(0f, elapsed * 55f, 0f);
            padLights.localScale = Vector3.one * (1f + 0.045f * Mathf.Sin(elapsed * 5f));
        }

        private static float Axis(KeyCode positive, KeyCode alternatePositive, KeyCode negative, KeyCode alternateNegative)
        {
            return (Input.GetKey(positive) || Input.GetKey(alternatePositive) ? 1f : 0f)
                 - (Input.GetKey(negative) || Input.GetKey(alternateNegative) ? 1f : 0f);
        }

        private void AnimateAnts()
        {
            foreach (Ant ant in ants)
            {
                if (!ant.Body.gameObject.activeSelf)
                    continue;
                float angle = ant.Seed + elapsed * (0.9f + 0.25f * Mathf.Sin(ant.Seed));
                ant.Body.position = ant.Home + new Vector3(Mathf.Cos(angle) * 0.35f, 0f, Mathf.Sin(angle) * 0.35f);
                ant.Body.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }
        }

        private void MoveSentries()
        {
            for (int i = 0; i < sentries.Length; i++)
            {
                float angle = elapsed * (i == 0 ? 0.58f : -0.72f) + i * 2.1f;
                float side = i == 0 ? -1f : 1f;
                sentries[i].position = new Vector3(side * 6.2f + 4.7f * Mathf.Cos(angle), 0f, 2.4f + 3.2f * Mathf.Sin(angle));
                sentries[i].rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
            }
        }

        private void UpdateRecovery()
        {
            if (recovery > 0f)
                return;

            foreach (Transform sentry in sentries)
            {
                if ((sentry.position - saucer.position).sqrMagnitude > 1.55f * 1.55f)
                    continue;

                recovery = 2f;
                for (int i = 0; i < cargo.Count; i++)
                {
                    float angle = i * 2.39996f;
                    Vector3 drop = saucer.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (2f + i * 0.12f);
                    drop.x = Mathf.Clamp(drop.x, -HalfWidth + 0.5f, HalfWidth - 0.5f);
                    drop.z = Mathf.Clamp(drop.z, -HalfDepth + 0.5f, HalfDepth - 0.5f);
                    cargo[i].Home = drop;
                    cargo[i].Body.position = drop;
                    cargo[i].Body.gameObject.SetActive(true);
                }
                bool spilled = cargo.Count > 0;
                cargo.Clear();
                lifting = false;
                beam.gameObject.SetActive(false);
                beamRing.gameObject.SetActive(false);
                ShowToast(spilled ? "Kargo dağıldı. Karıncaları yeniden topla." : "Sistemler sersemledi. Devriyelerden uzaklaş.", hitSound);
                break;
            }
        }

        private void UpdateRescue(float dt)
        {
            if ((saucer.position - Nest).sqrMagnitude <= 2.35f * 2.35f && cargo.Count > 0)
            {
                docking += dt;
                if (docking >= 0.45f)
                {
                    rescued += cargo.Count;
                    cargo.Clear();
                    ShowToast("Karıncalar güvenli bölgeye ulaştı.", dockSound);
                    if (rescued >= Goal)
                        SwitchPhase(Phase.Victory);
                }
                return;
            }

            docking = 0f;
            if (!lifting || cargo.Count == Capacity)
                return;

            foreach (Ant ant in ants)
            {
                if (cargo.Count == Capacity)
                    break;
                if (!ant.Body.gameObject.activeSelf || (ant.Body.position - saucer.position).sqrMagnitude > 1.7f * 1.7f)
                    continue;

                ant.Body.gameObject.SetActive(false);
                cargo.Add(ant);
                audioSource.PlayOneShot(liftSound, 0.25f);
            }
        }

        private void ShowToast(string message, AudioClip sound)
        {
            toast = message;
            toastTime = 2.6f;
            audioSource.PlayOneShot(sound, 0.3f);
        }

        private static AudioClip Tone(string title, float from, float to, float duration)
        {
            const int sampleRate = 24000;
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                phase += 2f * Mathf.PI * Mathf.Lerp(from, to, t) / sampleRate;
                samples[i] = Mathf.Sin(phase) * Mathf.Min(1f, t * 28f) * (1f - t) * (1f - t);
            }
            AudioClip clip = AudioClip.Create(title, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
