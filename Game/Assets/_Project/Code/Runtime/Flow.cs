using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Owns the screens and the run, and decides what comes next.</summary>
    internal sealed class Flow
    {
        private readonly Progress m_Progress;
        private readonly Action<string> m_Save;
        private readonly HeroScreen m_Heroes;
        private readonly IScreen[] m_All;

        /// <param name="saved">What the last call of <paramref name="save"/> got, or nothing.</param>
        public Flow(Painter painter, string saved, Action<string> save)
        {
            m_Progress = Progress.FromJson(saved);
            m_Save = save;
            Table = new FightScreen(painter.On("Table"));
            m_Heroes = new HeroScreen(painter.On("Heroes"), m_Progress, StartRun);
            m_All = new IScreen[] { Table, m_Heroes };
            Table.IsShown = false;
            Show(m_Heroes);
        }

        public Run Run { get; private set; }
        public FightScreen Table { get; }
        public IScreen Current { get; private set; }

        internal HeroScreen Heroes => m_Heroes;
        internal Progress Progress => m_Progress;

        public void Resize(float stageHeight)
        {
            foreach (IScreen screen in m_All)
                screen.Resize(stageHeight);
        }

        public void Tick(float seconds)
        {
            Current.Tick(seconds);
            if (Current == Table && Table.IsDone)
                LeaveTable();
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
            Run = run;
            Show(Table);
            Table.Begin(run.StartFight());
            KeepProgress(); // the game may be closed during the fight
        }

        private void StartRun() => Play(new Run(m_Progress.Hero, m_Progress.Element, NewSeed()));

        private void KeepProgress()
        {
            m_Progress.Reach(Run);
            Save();
        }

        public static uint NewSeed() => (uint)UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        private void LeaveTable()
        {
            if (Run.IsLost || Run.IsWon)
            {
                KeepProgress();
                Show(m_Heroes);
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

        private void Show(IScreen screen)
        {
            if (Current != null)
                Current.IsShown = false;
            Current = screen;
            Current.IsShown = true;
        }

        private void Save() => m_Save(m_Progress.ToJson());
    }
}
