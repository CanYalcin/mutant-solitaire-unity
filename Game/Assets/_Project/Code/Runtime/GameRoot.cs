using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Game.Runtime
{
    /// <summary>Starts the game and gives it the screen, the finger and the memory of the phone. The scene has exactly one.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] private Camera m_Camera;
        [SerializeField] private ArtSet m_Art;
        [SerializeField] private TMP_FontAsset m_BoldFont;
        [SerializeField] private TMP_FontAsset m_NormalFont;
        [SerializeField] private SoundSet m_Sounds;
        [SerializeField] private AudioSource m_Voice;

        private const string k_Saved = "Progress";

        private Flow m_Flow;
        private NewestFinger m_Fingers;
        private SpriteRenderer m_Background;
        private Stage m_Stage;
        private Vector2 m_ScreenSize;
        private Rect m_SafeArea;

        /// <summary>Nothing before the first one.</summary>
        public Run Run => m_Flow.Run;

        /// <summary>The one that is fought or was fought last, nothing before the first one.</summary>
        public Fight Fight => m_Flow.Table.Fight;

        /// <summary>For the developer panel, which lies over the game.</summary>
        public bool IsInputOff { get; set; }

        /// <summary>The last command is still being shown.</summary>
        public bool IsBusy => m_Flow.Table.IsBusy;

        /// <summary>Commands are possible. Not in the menus and not after the end of a fight.</summary>
        public bool IsFighting => IsAtTable && Fight.Outcome == Outcome.None;

        /// <summary>The screen of the fight is in sight, also after its end.</summary>
        public bool IsAtTable => m_Flow.Current == m_Flow.Table;

        /// <summary>How fast a fight is shown, 1 is normal.</summary>
        public float Speed
        {
            get => m_Flow.Table.Director.Speed;
            set => m_Flow.Table.Director.Speed = value;
        }

        private void Awake()
        {
            FrameRate.Apply();
            MotionSetting.AskPhone();
            var painter = new Painter(m_Art, m_BoldFont, m_NormalFont, transform);
            m_Background = painter.Picture("Background", m_Art.Background, Order.Background);
            Language phone = Application.systemLanguage == SystemLanguage.Turkish ? Language.Turkish : Language.English;
            m_Flow = new Flow(painter, phone, PlayerPrefs.GetString(k_Saved), Save, m_Sounds, m_Voice.PlayOneShot, new TouchFeedback().Play);
            m_Fingers = new NewestFinger(m_Flow);
            EnhancedTouchSupport.Enable();
            FitScreen();
        }

        private void OnDestroy() => EnhancedTouchSupport.Disable();

        private void Update()
        {
            FitScreen();
            if (!IsInputOff)
                ReadPointer();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && m_Flow.GoBack()) // Android's back button
                Application.Quit();
            m_Flow.Tick(Time.deltaTime);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                m_Flow?.LoseFocus();
        }

        /// <summary>Starts the next fight of this run.</summary>
        public void Play(Run run) => m_Flow.Play(run);

        /// <summary>After a change that no tap has made.</summary>
        public void Refresh() => m_Flow.Current.Refresh();

        /// <summary>Shows a command that did not come from a tap.</summary>
        public void ShowCommand() => m_Flow.Table.Play();

        /// <summary>For a measurement, whose random taps also hit the switches in the settings.</summary>
        public void TurnOnSoundAndVibration() => m_Flow.Progress.HasSound = m_Flow.Progress.HasVibration = true;

        /// <param name="point">From 0 to 1, from the lower left corner of the screen.</param>
        public void TapAnywhere(Vector2 point)
        {
            point = m_Stage.FromScreen(point * m_ScreenSize);
            m_Flow.Current.Press(point);
            m_Flow.Current.Release(point);
        }

        private static void Save(string progress)
        {
            PlayerPrefs.SetString(k_Saved, progress);
            PlayerPrefs.Save();
        }

        private void FitScreen()
        {
            var size = new Vector2(Screen.width, Screen.height);
            if (size == m_ScreenSize && Screen.safeArea == m_SafeArea)
                return;
            m_ScreenSize = size;
            m_SafeArea = Screen.safeArea;
            m_Stage = new Stage(size, m_SafeArea);
            m_Stage.Apply(m_Camera);
            Rect screen = m_Stage.Screen;
            Vector2 picture = m_Art.Background.bounds.size;
            m_Background.transform.localPosition = screen.center;
            m_Background.transform.localScale = Vector3.one * Mathf.Max(screen.width / picture.x, screen.height / picture.y);
            m_Flow.Resize(m_Stage.Height);
        }

        private void ReadPointer()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
                return;
            if (pointer is Touchscreen)
            {
                // the pointer itself stays with the first finger until all of them have left
                foreach (Touch touch in Touch.activeTouches)
                    m_Fingers.Follow(touch.touchId, touch.phase, m_Stage.FromScreen(touch.screenPosition));
                return;
            }
            Vector2 point = m_Stage.FromScreen(pointer.position.ReadValue());
            // a quick tap can begin and end in the same frame
            if (pointer.press.wasPressedThisFrame)
                m_Flow.Current.Press(point);
            if (pointer.press.wasReleasedThisFrame)
                m_Flow.Current.Release(point);
            else if (pointer.press.isPressed)
                m_Flow.Current.Move(point);
        }
    }
}
