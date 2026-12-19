using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Underfoot
{
    // Run before the wanderer, so entering the journal stops gameplay input in the same frame.
    [DefaultExecutionOrder(-80)]
    public class UnderfootSettings : MonoBehaviour
    {
        public UnderfootDemo demo;
        public Canvas canvas;
        public GameObject menu, heightFocus;
        public Text heightTitle, controls;
        string walkKeys;
        public Button pauseButton, muteButton, tinyButton, humanButton;
        public Image[] cards;

        public enum Item
        {
            Resume, TextSize, Contrast, Motion, Visuals, Hints, Speed, Invert, Mute, Music, Ambience, Effects, Reset
        }

        [System.Serializable]
        public struct Row
        {
            public Button button, less, more;
            public Text value;
            public Image cursor;
        }

        public Row[] rows;
        public bool Paused { get; private set; }
        public bool HeightFocused { get; private set; }
        public int TextSize { get; private set; }
        public bool HighContrast { get; private set; }
        public bool ReducedMotion { get; private set; }
        public bool ReducedEffects { get; private set; }
        public bool StrongGuidance { get; private set; }
        public float Sensitivity { get; private set; } = 1;
        public bool InvertY { get; private set; }
        public float Music { get; private set; } = 1;
        public float Ambience { get; private set; } = 1;
        public float Effects { get; private set; } = 1;

        Text[] labels;
        int[] fontSizes;
        Color[] ink, paper;
        int selected;
        float nextStep, oldTimeScale, fullBloom;
        bool hadMovement, hadCamera, audioWasPaused, lastMute;
        UnderfootStorybookGrade grade;
        const string Prefix = "Underfoot.";
        static readonly string[] scales = { "100%", "115%", "130%" };

        static bool Verifying
        {
            get
            {
#if UNITY_EDITOR
                return Application.isBatchMode || UnityEditor.SessionState.GetBool("UnderfootVerify", false);
#else
                return Application.isBatchMode;
#endif
            }
        }

        void Awake()
        {
            walkKeys = controls.text;
            labels = canvas.GetComponentsInChildren<Text>(true);
            fontSizes = System.Array.ConvertAll(labels, label => label.fontSize);
            ink = System.Array.ConvertAll(labels, label => label.color);
            paper = System.Array.ConvertAll(cards, card => card.color);
            grade = demo.player.orbit.GetComponent<UnderfootStorybookGrade>();
            fullBloom = grade.bloomIntensity;
            pauseButton.onClick.AddListener(() => SetPaused(true));
            muteButton.onClick.AddListener(demo.soundscape.ToggleMute);
            tinyButton.onClick.AddListener(() => PresetHeight(false));
            humanButton.onClick.AddListener(() => PresetHeight(true));
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].button.onClick.AddListener(() => Activate(index, 1));
                if (!rows[i].less) continue;
                rows[i].less.onClick.AddListener(() => Activate(index, -1));
                rows[i].more.onClick.AddListener(() => Activate(index, 1));
            }
            if (!Verifying)
            {
                bool Load(string key) => PlayerPrefs.GetInt(Prefix + key, 0) == 1;
                SetReading(PlayerPrefs.GetInt(Prefix + "Size", 0), Load("Contrast"));
                SetAssists(Load("Motion"), Load("Visuals"), Load("Hints"));
                SetCamera(PlayerPrefs.GetFloat(Prefix + "Speed", 1), Load("Invert"));
                SetMix(PlayerPrefs.GetFloat(Prefix + "Music", 1), PlayerPrefs.GetFloat(Prefix + "Ambience", 1),
                    PlayerPrefs.GetFloat(Prefix + "Effects", 1));
                if (demo.soundscape.Muted != Load("Mute")) demo.soundscape.ToggleMute();
            }
            lastMute = demo.soundscape.Muted;
        }

        void Save()
        {
            if (Verifying) return;
            void Flag(string key, bool on) => PlayerPrefs.SetInt(Prefix + key, on ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Size", TextSize);
            Flag("Contrast", HighContrast);
            Flag("Motion", ReducedMotion);
            Flag("Visuals", ReducedEffects);
            Flag("Hints", StrongGuidance);
            Flag("Invert", InvertY);
            Flag("Mute", demo.soundscape.Muted);
            PlayerPrefs.SetFloat(Prefix + "Speed", Sensitivity);
            PlayerPrefs.SetFloat(Prefix + "Music", Music);
            PlayerPrefs.SetFloat(Prefix + "Ambience", Ambience);
            PlayerPrefs.SetFloat(Prefix + "Effects", Effects);
            PlayerPrefs.Save();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetPaused(!Paused);
                return;
            }
            if (Paused)
            {
                bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (Input.GetKeyDown(KeyCode.Tab)) Select(selected + (back ? -1 : 1));
                else if (Input.GetKeyDown(KeyCode.UpArrow)) Select(selected - 1);
                else if (Input.GetKeyDown(KeyCode.DownArrow)) Select(selected + 1);
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Activate(selected, 1);
                else if (Input.GetKeyDown(KeyCode.R)) SetPaused(false); // Demo consumes R once after controls resume.
                else if (rows[selected].less)
                {
                    if (Input.GetKeyDown(KeyCode.LeftArrow)) Activate(selected, -1);
                    if (Input.GetKeyDown(KeyCode.RightArrow)) Activate(selected, 1);
                }
                return;
            }
            if (demo.fireside.Active)
            {
                if (Input.GetKeyDown(KeyCode.R)) { demo.ResetDemo(); return; }
                if (!demo.fireside.ShowingThanks) return;
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                    Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)) demo.fireside.ChangeChoice();
                if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) &&
                    !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt)) demo.fireside.Confirm();
                return;
            }
            if (!demo.player.ControlsEnabled) return;
            if (Input.GetKeyDown(KeyCode.Tab)) SetHeightFocus(!HeightFocused);
            if (Input.GetKeyDown(KeyCode.Alpha1) || (HeightFocused && Input.GetKeyDown(KeyCode.Home))) PresetHeight(false);
            if (Input.GetKeyDown(KeyCode.Alpha2) || (HeightFocused && Input.GetKeyDown(KeyCode.End))) PresetHeight(true);
            if (!HeightFocused) return;
            if (Input.GetKeyDown(KeyCode.Return)) { SetHeightFocus(false); return; }
            bool tap = Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow);
            if (tap || Time.unscaledTime >= nextStep)
            {
                int step = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
                if (step != 0)
                {
                    StepHeight(step);
                    nextStep = Time.unscaledTime + (tap ? .38f : .08f);
                }
            }
        }

        void LateUpdate()
        {
            if (lastMute == demo.soundscape.Muted) return;
            lastMute = demo.soundscape.Muted;
            RefreshRows();
            Save();
        }

        public void SetHeightFocus(bool focus)
        {
            HeightFocused = focus && !Paused;
            heightFocus.SetActive(HeightFocused);
            heightTitle.text = HeightFocused ? "ADJUST HEIGHT" : "HEIGHT   [Tab]";
            controls.text = HeightFocused ?
                "Left / Right  Adjust height    ·    Home  Tiny    ·    End  Human    ·    Tab  Return to look" : walkKeys;
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(HeightFocused ? demo.sizeSlider.gameObject : null);
        }

        public void StepHeight(int step)
        {
            if (!Paused && HeightFocused) demo.ChangeSize(Mathf.Clamp01(demo.sizeSlider.value + step * .025f));
        }

        public void PresetHeight(bool human)
        {
            if (!Paused) demo.ChangeSize(human ? 1 : 0);
        }

        public void SetPaused(bool pause)
        {
            if (Paused == pause) return;
            Paused = pause;
            SetHeightFocus(false);
            menu.SetActive(pause);
            demo.sizeSlider.interactable = !pause; // A drag in progress can outlive the menu raycast blocker.
            if (pause)
            {
                hadMovement = demo.player.ControlsEnabled;
                hadCamera = demo.player.orbit.ControlsEnabled;
                oldTimeScale = Time.timeScale;
                audioWasPaused = AudioListener.pause;
                demo.player.ControlsEnabled = demo.player.orbit.ControlsEnabled = false;
                Time.timeScale = 0;
                AudioListener.pause = true;
                RefreshRows();
                Select(0);
            }
            else
            {
                RestoreGame();
                Save();
            }
        }

        void RestoreGame()
        {
            Time.timeScale = oldTimeScale;
            AudioListener.pause = audioWasPaused;
            if (demo.player) demo.player.ControlsEnabled = hadMovement;
            if (demo.player && demo.player.orbit) demo.player.orbit.ControlsEnabled = hadCamera;
        }

        void OnApplicationQuit()
        {
            if (Paused) Save();
        }

        void OnDisable()
        {
            if (Paused) RestoreGame();
        }

        public void SetReading(int sizeIndex, bool highContrast)
        {
            TextSize = Mathf.Clamp(sizeIndex, 0, scales.Length - 1);
            HighContrast = highContrast;
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].fontSize = Mathf.RoundToInt(fontSizes[i] * (1 + TextSize * .15f));
                labels[i].color = highContrast ? Color.white : ink[i];
            }
            for (int i = 0; i < cards.Length; i++) cards[i].color = highContrast ? Color.black : paper[i];
            RefreshRows();
        }

        public void SetAssists(bool motion, bool effects, bool guidance)
        {
            ReducedMotion = motion;
            ReducedEffects = effects;
            StrongGuidance = guidance;
            grade.bloomIntensity = effects ? 0 : fullBloom;
            RefreshRows();
        }

        public void SetCamera(float sensitivity, bool invert)
        {
            Sensitivity = Mathf.Clamp(sensitivity, .25f, 2);
            InvertY = invert;
            RefreshRows();
        }

        public void SetMix(float music, float ambience, float effects)
        {
            Music = Mathf.Clamp01(music);
            Ambience = Mathf.Clamp01(ambience);
            Effects = Mathf.Clamp01(effects);
            RefreshRows();
        }

        void Select(int row)
        {
            rows[selected].cursor.enabled = false;
            selected = (row + rows.Length) % rows.Length;
            rows[selected].cursor.enabled = true;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(rows[selected].button.gameObject);
        }

        void Activate(int index, int direction)
        {
            Select(index);
            float delta = direction * .1f;
            switch ((Item)index)
            {
                case Item.Resume: SetPaused(false); break;
                case Item.TextSize: SetReading((TextSize + direction + scales.Length) % scales.Length, HighContrast); break;
                case Item.Contrast: SetReading(TextSize, !HighContrast); break;
                case Item.Motion: SetAssists(!ReducedMotion, ReducedEffects, StrongGuidance); break;
                case Item.Visuals: SetAssists(ReducedMotion, !ReducedEffects, StrongGuidance); break;
                case Item.Hints: SetAssists(ReducedMotion, ReducedEffects, !StrongGuidance); break;
                case Item.Speed: SetCamera(Sensitivity + .25f * direction, InvertY); break;
                case Item.Invert: SetCamera(Sensitivity, !InvertY); break;
                case Item.Mute: demo.soundscape.ToggleMute(); break;
                case Item.Music: SetMix(Music + delta, Ambience, Effects); break;
                case Item.Ambience: SetMix(Music, Ambience + delta, Effects); break;
                case Item.Effects: SetMix(Music, Ambience, Effects + delta); break;
                case Item.Reset: SetPaused(false); demo.ResetDemo(); break;
            }
        }

        void RefreshRows()
        {
            if (!Paused) return;
            string On(bool enabled) => enabled ? "On" : "Off";
            string Percent(float v) => Mathf.RoundToInt(v * 100) + "%";
            rows[(int)Item.TextSize].value.text = scales[TextSize];
            rows[(int)Item.Contrast].value.text = On(HighContrast);
            rows[(int)Item.Motion].value.text = On(ReducedMotion);
            rows[(int)Item.Visuals].value.text = On(ReducedEffects);
            rows[(int)Item.Hints].value.text = On(StrongGuidance);
            rows[(int)Item.Speed].value.text = Percent(Sensitivity);
            rows[(int)Item.Invert].value.text = On(InvertY);
            rows[(int)Item.Mute].value.text = On(demo.soundscape.Muted);
            rows[(int)Item.Music].value.text = Percent(Music);
            rows[(int)Item.Ambience].value.text = Percent(Ambience);
            rows[(int)Item.Effects].value.text = Percent(Effects);
        }
    }
}
