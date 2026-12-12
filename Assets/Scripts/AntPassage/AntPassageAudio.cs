using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SaucerAnts
{
    internal enum BoardTone { Send, Arrival, Denied, Clear, Stuck }

    internal sealed class AntPassageAudio
    {
        private static readonly string[] ToneNames = { "send", "arrival", "denied", "clear", "stuck" };
        private static readonly float[] ToneVolumes = { .62f, .25f, .24f, .36f, .24f };
        private readonly AudioClip[] boardTones = new AudioClip[ToneNames.Length];
        private readonly GameObject owner;
        private readonly Func<string, AudioClip> loadClip;
        private AudioSource pickupAudio, menuMusic, gardenMusic;
        private AudioClip pickupClip;
        private float lastDenial = -1, lastPickupSound = -1;

        internal AntPassageAudio(GameObject owner, Func<string, AudioClip> loadClip)
        {
            this.owner = owner;
            this.loadClip = loadClip;
        }

        internal void PlayBite(float now)
        {
            if (now - lastPickupSound < .075f) return;
            lastPickupSound = now;
            PlayPickup(.55f);
        }

        internal void PlayPickup(float volume)
        {
            pickupClip ??= loadClip("pickup");
            if (pickupClip != null) FeedbackSource().PlayOneShot(pickupClip, volume);
        }

        private AudioSource FeedbackSource()
        {
            if (pickupAudio != null) return pickupAudio;
            pickupAudio = owner.AddComponent<AudioSource>();
            pickupAudio.hideFlags = HideFlags.HideAndDontSave;
            pickupAudio.playOnAwake = false;
            return pickupAudio;
        }

        internal void PlayTone(BoardTone tone, float now)
        {
            if (tone == BoardTone.Denied)
            {
                if (now - lastDenial < .12f) return;
                lastDenial = now;
            }
            int index = (int)tone;
            boardTones[index] ??= loadClip(ToneNames[index]);
            if (boardTones[index] != null) FeedbackSource().PlayOneShot(boardTones[index], ToneVolumes[index]);
        }

        internal void UpdateMusic(bool enabled, bool inGarden, float delta)
        {
            FadeMusic(ref menuMusic, "menu-music", enabled && !inGarden ? .34f : 0, delta);
            FadeMusic(ref gardenMusic, "garden-music", enabled && inGarden ? .25f : 0, delta);
        }

        private void FadeMusic(ref AudioSource track, string resource, float target, float delta)
        {
            if (track == null)
            {
                if (target <= 0) return;
                AudioClip clip = loadClip(resource);
                if (clip == null) return;
                track = owner.AddComponent<AudioSource>();
                track.hideFlags = HideFlags.HideAndDontSave;
                track.playOnAwake = false;
                track.loop = true;
                track.clip = clip;
                track.volume = 0;
                track.Play();
            }

            if (target > 0 && track.volume == 0) track.UnPause();
            float previous = track.volume;
            track.volume = Mathf.MoveTowards(previous, target, .64f * delta);
            if (target == 0 && previous > 0 && track.volume == 0) track.Pause();
        }

        internal void StopEffects()
        {
            if (pickupAudio != null) pickupAudio.Stop();
        }

        internal void Release()
        {
            ReleaseAudioSource(pickupAudio);
            ReleaseAudioSource(menuMusic);
            ReleaseAudioSource(gardenMusic);
            pickupAudio = menuMusic = gardenMusic = null;
            pickupClip = null;
            Array.Clear(boardTones, 0, boardTones.Length);
        }

        private static void ReleaseAudioSource(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            if (Application.isPlaying) Object.Destroy(source);
            else Object.DestroyImmediate(source);
        }
    }
}
