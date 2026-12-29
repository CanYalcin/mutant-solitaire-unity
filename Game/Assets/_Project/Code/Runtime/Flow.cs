using System;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Owns the screens and the run, and decides what comes next.</summary>
    internal sealed class Flow
    {
        private readonly Progress m_Progress;
        private readonly Action<string> m_Save;
        private readonly Feedback m_Feedback;
        private readonly Painter m_Painter;
        private Painter m_Screens;
        private HeroScreen m_Heroes;
        private NextEnemyScreen m_Next;
        private PageScreen[] m_Pages;
        private EndScreen m_End;
        private SettingsScreen m_Settings;
        private GiveUpScreen m_GiveUp;
        private TextScreen m_Licences;
        private TextScreen m_Credits;
        private IScreen[] m_All;
        private IScreen m_Behind; // the settings
        private float m_StageHeight = Stage.MinHeight;
        private int m_LongestBefore; // this run
        private bool m_IsFirstRun;

        /// <param name="phone">The language of the first start.</param>
        /// <param name="saved">What the last call of <paramref name="save"/> got, or nothing.</param>
        public Flow(Painter painter, Language phone, string saved, Action<string> save, SoundSet sounds, Action<AudioClip> play, Action<Buzz> vibrate)
        {
            m_Painter = painter;
            m_Progress = Progress.FromJson(saved, phone);
            m_Save = save;
            m_Feedback = new Feedback(m_Progress, sounds, play, vibrate);
            CreateScreens();
            Show(m_Heroes);
        }

        public Run Run { get; private set; }
        public FightScreen Table { get; private set; }
        public IScreen Current { get; private set; }

        internal HeroScreen Heroes => m_Heroes;
        internal Progress Progress => m_Progress;

        public void Resize(float stageHeight)
        {
            m_StageHeight = stageHeight;
            foreach (IScreen screen in m_All)
                screen.Resize(stageHeight);
        }

        public void Tick(float seconds)
        {
            Current.Tick(seconds);
            if (Current == Table && Table.IsDone)
                LeaveTable();
        }

        /// <summary>The back button of the phone. Returns whether the game is to be left.</summary>
        public bool GoBack()
        {
            if (Current == m_Heroes)
            {
                Save();
                return true;
            }
            if (Current is PageScreen)
                Show(m_Next);
            else if (Current is TextScreen || Current == m_GiveUp)
                Show(m_Settings);
            else if (Current == m_Settings)
                Show(m_Behind);
            else if (Current == m_End)
                Show(m_Heroes);
            return false; // a run is only given up in the settings
        }

        /// <summary>The finger will not come back, and the game may be closed.</summary>
        public void LoseFocus()
        {
            Current.Move(Vector2.negativeInfinity);
            Save();
        }

        /// <summary>Starts the next fight of this run.</summary>
        public void Play(Run run)
        {
            if (run != Run)
                (m_LongestBefore, m_IsFirstRun) = (m_Progress.LongestRun(run.Hero), m_Progress.IsNew);
            Run = run;
            Show(Table);
            Begin(run.StartFight());
            KeepProgress(); // the game may be closed during the fight
        }

        private void Begin(Fight fight) => Table.Begin(fight, m_IsFirstRun && Run.FightIndex == 0);

        private void CreateScreens()
        {
            Texts.Language = m_Progress.Language;
            m_Screens = m_Painter.On("Screens");
            Painter painter = m_Screens;
            Table = new FightScreen(painter.On("Table"), m_Feedback, m_Progress, OpenSettings);
            m_Heroes = new HeroScreen(painter.On("Heroes"), m_Feedback, m_Progress, StartRun, OpenSettings);
            m_Next = new NextEnemyScreen(painter.On("Next Enemy"), m_Feedback, Open, () => Play(Run), OpenSettings);
            m_Pages = new PageScreen[]
            {
                new ShopScreen(painter.On("Shop Page"), m_Feedback, Open, () => Show(m_Next), OpenSettings, thing => Open(thing.IsSkill ? Page.Skills : Page.Items, thing)),
                new ThingsScreen(painter.On("Skills Page"), m_Feedback, Page.Skills, Open, () => Show(m_Next), OpenSettings),
                new ThingsScreen(painter.On("Items Page"), m_Feedback, Page.Items, Open, () => Show(m_Next), OpenSettings)
            };
            m_End = new EndScreen(painter.On("End"), m_Feedback, StartRun, () => Show(m_Heroes), OpenSettings);
            m_Settings = new SettingsScreen(painter.On("Settings Page"), m_Feedback, m_Progress, Speak, () => Show(m_Licences), () => Show(m_Credits), () => Show(m_GiveUp), () => Show(m_Behind));
            m_GiveUp = new GiveUpScreen(painter.On("Give Up Page", Order.Question), m_Feedback, () => Show(m_Behind), GiveUp, () => Show(m_Settings));
            m_Licences = new TextScreen(painter.On("Licences Page"), m_Feedback, Texts.Licences, Texts.Paragraphs(painter.Art.FontLicence), 13, isCentered: false, () => Show(m_Settings));
            m_Credits = new TextScreen(painter.On("Credits Page"), m_Feedback, Texts.Credits, Texts.CreditsText, 18, isCentered: true, () => Show(m_Settings));
            m_All = m_Pages.Concat(new IScreen[] { Table, m_Heroes, m_Next, m_End, m_Settings, m_GiveUp, m_Licences, m_Credits }).ToArray();
            Table.IsShown = false;
        }

        /// <summary>All screens are made anew, so no word of the other language can stay. What the player saw there goes over, but not a half-finished tap or swap.</summary>
        private void Speak(Language language)
        {
            if (language == m_Progress.Language)
                return;
            m_Progress.Language = language;
            Save();
            int behind = Array.IndexOf(m_All, m_Behind);
            Thing? picked = (m_Behind as PageScreen)?.Picked;
            FightScreen table = Table;
            (bool isShopNew, bool isRecord) = (m_Next.IsShopNew, m_End.IsRecord);
            UnityEngine.Object.DestroyImmediate(m_Screens.Root);
            Current = null;
            CreateScreens();
            Resize(m_StageHeight);
            m_Behind = m_All[behind];
            (m_Next.Run, m_Next.IsShopNew) = (Run, isShopNew);
            (m_End.Run, m_End.IsRecord) = (Run, isRecord);
            (m_Behind as PageScreen)?.Enter(Run, picked);
            if (table.Fight != null)
            {
                Begin(table.Fight);
                Table.Director.TakeOver(table.Director);
            }
            Show(m_Settings);
        }

        private void OpenSettings()
        {
            m_Behind = Current;
            Show(m_Settings);
        }

        private void StartRun() => Play(new Run(m_Progress.Hero, m_Progress.Element, NewSeed()));

        private void KeepProgress()
        {
            m_Progress.Reach(Run);
            Save();
        }

        public static uint NewSeed() => (uint)UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        private void GiveUp()
        {
            Run.GiveUp();
            EndRun();
        }

        private void EndRun()
        {
            m_End.Run = Run;
            KeepProgress();
            m_End.IsRecord = m_Progress.LongestRun(Run.Hero) > m_LongestBefore && Run.FightIndex > 0; // losing to the first enemy is nothing to celebrate
            m_Feedback.Vibrate(Buzz.Knock);
            Show(m_End);
        }

        private void LeaveTable()
        {
            if (Run.IsLost || Run.IsWon)
            {
                EndRun();
                return;
            }
            m_Next.Run = Run;
            m_Next.IsShopNew = true;
            Show(m_Next);
        }

        private void Open(Page page) => Open(page, null);

        private void Open(Page page, Thing? picked)
        {
            if (page == Page.Shop)
                m_Next.IsShopNew = false;
            m_Pages[(int)page].Enter(Run, picked);
            Show(m_Pages[(int)page]);
        }

        private void Show(IScreen screen)
        {
            if (Current != null)
                Current.IsShown = false;
            m_Settings.IsInRun = Run != null && !Run.IsLost && !Run.IsWon;
            m_Settings.IsShown = screen == m_GiveUp; // it stays in sight behind the question
            Current = screen;
            Current.IsShown = true;
        }

        private void Save() => m_Save(m_Progress.ToJson());
    }
}
