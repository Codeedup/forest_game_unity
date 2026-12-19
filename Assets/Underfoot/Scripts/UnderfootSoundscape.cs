using UnityEngine;
using UnityEngine.UI;

namespace Underfoot
{
    public class UnderfootSoundscape : MonoBehaviour
    {
        public AudioSource music, forest, feedback, water, song;
        public AudioClip shrinkCue, growCue, lift, chime;
        public AudioSource harmony;
        public AudioClip firstLight, secondLight, awakening;
        public UnderfootDemo demo;
        public Text soundLabel;
        [Range(0, 1)] public float musicVolume = .42f;
        [Range(0, 1)] public float forestVolume = .52f;
        [Range(0, 1)] public float waterVolume = .34f;
        public bool Muted { get; private set; }
        public int ShrinkCueCount { get; private set; }
        public int GrowCueCount { get; private set; }
        public int VoiceLineCount { get; private set; }
        float mix, shelterMusic = .78f, fade, changedAt, cueReadyAt, sizeFrom, sizeTo;
        bool pendingSize;
        int changedFrame;

        void Start()
        {
            music.volume = forest.volume = water.volume = harmony.volume = 0;
            feedback.volume = Muted ? 0 : .22f * demo.settings.Effects;
            double start = AudioSettings.dspTime + .1;
            music.PlayScheduled(start);
            forest.PlayScheduled(start);
            // The spring still trickles into the pool behind the stones.
            water.PlayScheduled(start);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleMute();
            fade = Mathf.MoveTowards(fade, Muted ? 0 : 1, Time.deltaTime / 1.2f);
            var preferences = demo.settings;
            float goal = demo.river.Restored ? 1 : 0;
            mix = Mathf.MoveTowards(mix, goal, Time.deltaTime / 1.4f);
            shelterMusic = Mathf.MoveTowards(shelterMusic, demo.InCave ? .16f : .78f, Time.deltaTime * .55f);
            music.volume = musicVolume * fade * (1 - mix) * shelterMusic * preferences.Music;
            song.volume = musicVolume * fade * Mathf.Sqrt(mix) * preferences.Music;
            harmony.volume = fade * preferences.Music;
            // The tiny home shelters the listener from the canopy without muting the scene.
            Vector3 local = demo.home.InverseTransformPoint(demo.player.transform.position);
            bool indoors = Mathf.Abs(local.x) < .14f && local.z > .04f && local.z < .4f;
            // The thick trunk muffles the wind and birds while the river fills the hollow.
            float shelter = indoors ? .55f : demo.InCave ? .4f : 1;
            forest.volume = Mathf.MoveTowards(forest.volume, forestVolume * fade * shelter * preferences.Ambience, Time.deltaTime * .6f);
            feedback.volume = Muted ? 0 : .22f * demo.settings.Effects;
            water.volume = waterVolume * fade * preferences.Ambience * (.2f + .08f * demo.river.Freed + .56f * demo.river.Flow);
            if (preferences.Paused) return;
            // One cue after a deliberate adjustment finishes, including keyboard slider input.
            if (pendingSize && !Input.GetMouseButton(0) && Time.frameCount - changedFrame >= 3 &&
                Time.time - changedAt > .18f && Time.time >= cueReadyAt)
            {
                pendingSize = false;
                float change = Mathf.Log(sizeTo / sizeFrom);
                if (!Muted && Mathf.Abs(change) >= .05f)
                {
                    bool shrinking = change < 0;
                    feedback.PlayOneShot(shrinking ? shrinkCue : growCue);
                    if (shrinking) ShrinkCueCount++; else GrowCueCount++;
                    cueReadyAt = Time.time + .7f;
                }
            }
        }

        public void AcceptSizeChange(float before, float accepted, bool blocked)
        {
            if (blocked || Mathf.Abs(accepted - before) < .00001f) return;
            if (!pendingSize) sizeFrom = before;
            sizeTo = accepted; changedAt = Time.time; changedFrame = Time.frameCount; pendingSize = true;
        }

        // Pip's synthesised babble plays on the feedback source, so mute and reset cover it.
        public bool PlayVoice(string caption)
        {
            if (Muted || !feedback) return false;
            var clip = UnderfootGnomeVoice.For(caption);
            if (!clip) return false;
            feedback.PlayOneShot(clip, .8f);
            VoiceLineCount++;
            return true;
        }

        public void Cast(int count)
        {
            if (!Muted) feedback.PlayOneShot(lift, .79f + .08f * count);
        }

        public void Settle(int count)
        {
            if (Muted) return;
            // The same wooden impact belongs to Effects. Music adds a new voice on
            // each successful landing, even when the player changes the order.
            feedback.PlayOneShot(chime, .62f + count * .09f);
            if (count == 1) harmony.PlayOneShot(firstLight, .32f);
            else if (count == 2) harmony.PlayOneShot(secondLight, .38f);
            else harmony.PlayOneShot(awakening, .46f);
        }

        public void Sing()
        {
            song.volume = 0;
            song.Play();
        }

        public void ResetFeedback()
        {
            pendingSize = false; cueReadyAt = changedAt = 0;
            ShrinkCueCount = GrowCueCount = VoiceLineCount = 0;
            feedback.Stop();
            harmony.Stop();
            song.Stop(); song.volume = mix = 0; shelterMusic = .78f;
            // Preserve the listener's mute preference across reset.
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            if (Muted)
            {
                feedback.Stop();
                harmony.Stop();
                music.volume = forest.volume = water.volume = song.volume = harmony.volume = fade = 0;
            }
            feedback.volume = Muted ? 0 : .22f * demo.settings.Effects;
            if (soundLabel) soundLabel.text = Muted ? "Sound off  [M]" : "Sound on  [M]";
        }
    }
}
