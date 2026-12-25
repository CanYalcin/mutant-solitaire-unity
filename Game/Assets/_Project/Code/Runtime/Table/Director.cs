using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// Shows a fight: moves the shown copy on event by event and lets every effect start at its source and travel to
    /// its target. It knows nothing of taps.
    /// </summary>
    internal sealed class Director
    {
        private const float k_EnergyTime = .22f;
        private const float k_CurrentSymbol = -25; // from the middle of the card
        private static readonly Color s_Charged = new Color32(0xff, 0xd3, 0x4d, 0xff);

        private readonly StepPlayer m_Steps;
        private readonly Flights m_Flights;
        private readonly RisingNumbers m_Numbers;
        private Vector2 m_Source; // where the last effect came from
        private float m_SourceDelay;

        public Director(Painter painter)
        {
            m_Flights = new Flights(painter);
            m_Numbers = new RisingNumbers(painter);
            Table = new TableView(painter);
            Enemy = new EnemyView(painter);
            Player = new PlayerView(painter, m_Flights);
            m_Steps = new StepPlayer(Start, Land, Draw);
        }

        public TableView Table { get; }
        public EnemyView Enemy { get; }
        public PlayerView Player { get; }
        public ShownFight Shown { get; private set; }
        public TableLayout Layout { get; set; }

        /// <summary>The skill that waits for a column.</summary>
        public SkillId? Aimed { get; set; }

        /// <summary>The last command is still being shown.</summary>
        public bool IsBusy => m_Steps.IsBusy;

        internal Flights Flights => m_Flights;

        /// <summary>Shows the fight as it is now, without a way there.</summary>
        public void Begin(Fight fight)
        {
            if (fight.Run != Shown?.Run)
                m_Steps.Forget();
            m_Steps.Clear();
            m_Flights.Clear();
            m_Numbers.Clear();
            Shown = new ShownFight(fight);
            Draw();
        }

        /// <summary>Shows what the last command did. Taking and swapping cards never makes anybody wait.</summary>
        public void Play()
        {
            Fight fight = Shown.Fight;
            if (fight.Events[0].Kind != FightEventKind.CardTaken && fight.Events[0].Kind != FightEventKind.SpareSwapped)
            {
                m_Steps.Play(fight.Events);
                return;
            }
            for (int i = 0; i < fight.Events.Count; i++)
            {
                Start(fight.Events[i], 0);
                Shown.Apply(fight.Events[i]);
            }
            Draw();
            if (fight.Events[0].Kind == FightEventKind.CardTaken)
                ShowChain(fight.Events[0].Column);
        }

        /// <summary>The player already wants to go on.</summary>
        public void Hurry() => m_Steps.Hurry();

        public void Draw()
        {
            Table.Show(Shown, Layout, Aimed);
            Enemy.Show(Shown, Layout);
            Player.Show(Shown, Layout, Aimed, !IsBusy);
        }

        public void Tick(float seconds)
        {
            seconds *= m_Steps.Speed;
            m_Steps.Tick(seconds);
            Table.Tick(seconds);
            m_Flights.Tick(seconds);
            m_Numbers.Tick(seconds);
            Player.Tick(seconds);
        }

        /// <summary>Something sets off.</summary>
        private void Start(FightEvent happened, float lead)
        {
            Enemy.Hear(happened, Layout);
            switch (happened.Kind)
            {
                case FightEventKind.CardTaken:
                case FightEventKind.CardDrawn:
                    m_Source = Layout.Current.center + new Vector2(0, k_CurrentSymbol);
                    m_SourceDelay = CardView.GlideTime * .7f; // while the card flies it would hide its symbol
                    break;
                case FightEventKind.EnergyGained:
                    m_Flights.LaunchEnergy(happened.Type, happened.Amount, m_Source, Layout.EnergySymbol(happened.Type), k_EnergyTime, m_SourceDelay);
                    break;
                case FightEventKind.ChargeGained:
                    Player.HopElement();
                    break;
            }
        }

        /// <summary>It has arrived.</summary>
        private void Land(FightEvent happened)
        {
            Shown.Apply(happened);
            Draw();
        }

        /// <summary>Over the closed cards, so that the new front card stays free.</summary>
        private void ShowChain(int column)
        {
            if (Shown.Chain > 1)
                m_Numbers.Show("x{0}", Shown.Chain, Table.TopOfFront(column) + new Vector2(0, 15), Shown.Chain % Fight.CardsPerCharge == 0 ? s_Charged : Color.white);
        }
    }
}
