using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    /// <summary>Starts the game and leads from fight to fight. The scene has exactly one.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] private Camera m_Camera;
        [SerializeField] private ArtSet m_Art;
        [SerializeField] private TMP_FontAsset m_BoldFont;
        [SerializeField] private TMP_FontAsset m_NormalFont;

        private FightScreen m_Table;
        private SpriteRenderer m_Background;
        private Stage m_Stage;
        private Vector2 m_ScreenSize;
        private Rect m_SafeArea;

        public Run Run { get; private set; }
        public Fight Fight => m_Table.Fight;

        /// <summary>For the developer panel, which lies over the table.</summary>
        public bool IsInputOff { get; set; }

        /// <summary>The last command is still being shown.</summary>
        public bool IsBusy => m_Table.IsBusy;

        /// <summary>How fast everything is shown, 1 is normal.</summary>
        public float Speed
        {
            get => m_Table.Director.Speed;
            set => m_Table.Director.Speed = value;
        }

        private void Awake()
        {
            FrameRate.Apply();
            var painter = new Painter(m_Art, m_BoldFont, m_NormalFont, transform);
            m_Background = painter.Picture("Background", m_Art.Background, Order.Background);
            m_Table = new FightScreen(painter);
            FitScreen();
            Play(new Run(HeroClass.Warrior, Element.Poison, NewSeed()));
        }

        private void Update()
        {
            FitScreen();
            if (!IsInputOff)
                ReadPointer();
            m_Table.Tick(Time.deltaTime);
            if (m_Table.IsDone)
                GoOn();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                m_Table?.Move(Vector2.negativeInfinity); // the finger will not come back
        }

        /// <summary>Starts the next fight of this run.</summary>
        public void Play(Run run)
        {
            Run = run;
            m_Table.Begin(run.StartFight());
        }

        /// <summary>After a change of the fight that no command has made.</summary>
        public void Refresh() => m_Table.Refresh();

        /// <summary>Shows a command that did not come from a tap.</summary>
        public void ShowCommand() => m_Table.Play();

        public static uint NewSeed() => (uint)Random.Range(int.MinValue, int.MaxValue);

        private void GoOn()
        {
            if (Run.IsLost || Run.IsWon)
            {
                Play(new Run(Run.Hero, Run.Element, NewSeed()));
                return;
            }
            Shop(Run.OpenShop());
            Play(Run);
        }

        // shortcut: buys whatever comes first and has a slot, until there is a shop to look at
        private void Shop(Shop shop)
        {
            for (int i = shop.Skills.Count - 1; i >= 0 && Run.Skills.Count < Run.SkillSlots; i--)
                shop.Buy(shop.Skills[i]);
            for (int i = shop.Items.Count - 1; i >= 0 && Run.Items.Count < Run.ItemSlots; i--)
                shop.Buy(shop.Items[i]);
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
            m_Table.Resize(m_Stage.Height);
        }

        private void ReadPointer()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
                return;
            Vector2 point = m_Stage.FromScreen(pointer.position.ReadValue());
            // a quick tap can begin and end in the same frame
            if (pointer.press.wasPressedThisFrame)
                m_Table.Press(point);
            if (pointer.press.wasReleasedThisFrame)
                m_Table.Release(point);
            else if (pointer.press.isPressed)
                m_Table.Move(point);
        }
    }
}
