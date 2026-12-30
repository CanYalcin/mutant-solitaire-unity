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
        private const float k_TakenTime = .28f;
        private const float k_KeyTime = .15f;
        private const float k_TakenPause = .04f; // between two coins or symbols
        private const float k_PayTime = .14f;
        private const int k_MostCoins = 9;
        private static readonly Color s_Gained = new Color32(0x9c, 0xf0, 0x7a, 0xff);
        private static readonly Vector2 s_GoldNumber = new Vector2(0, -48); // under the panel
        private static readonly Color s_Lost = new Color32(0xff, 0x7a, 0x7a, 0xff);
        private static readonly Color s_Charged = new Color32(0xff, 0xd3, 0x4d, 0xff);

        private readonly ArtSet m_Art;
        private readonly Feedback m_Feedback;
        private readonly StepPlayer m_Steps;
        private readonly Flights m_Flights;
        private readonly RisingNumbers m_Numbers;
        private Vector2 m_Source; // where the last effect came from
        private float m_SourceDelay;
        private Sprite m_Shot; // of the skill or element that is carried out
        private float m_ShotSize;
        private float m_ShotTurn;
        private bool m_IsLastCard; // the win is all that is heard of it
        private Vector2 m_KeyPlace; // of the last card that has left the board

        public Director(Painter painter, Feedback feedback)
        {
            m_Art = painter.Art;
            m_Feedback = feedback;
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

        /// <summary>How fast everything is shown. Taps keep their own time.</summary>
        public float Speed { get; set; } = 1;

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

        /// <summary>Goes on with a fight that another director has shown until now.</summary>
        public void TakeOver(Director before)
        {
            Enemy.TakeOver(before.Enemy);
            Draw(); // the clock hangs on the open card
        }

        /// <summary>Shows what the last command did. Taking and swapping cards never makes anybody wait.</summary>
        public void Play()
        {
            Fight fight = Shown.Fight;
            m_IsLastCard = fight.Events[0].Kind == FightEventKind.CardTaken && fight.Outcome == Outcome.Won;
            if (fight.Events[0].Kind != FightEventKind.CardTaken && fight.Events[0].Kind != FightEventKind.SpareSwapped)
            {
                m_Steps.Play(fight.Events);
                return;
            }
            if (fight.Events[0].Kind == FightEventKind.SpareSwapped)
                m_Feedback.Play(Sound.Button);
            else if (!m_IsLastCard)
                m_Feedback.PlayTake(Shown.Chain + 1);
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
            seconds *= Speed * m_Steps.Speed;
            m_Flights.Tick(seconds); // before the steps, so that nothing lands before it counts
            m_Steps.Tick(seconds);
            Table.Tick(seconds);
            Enemy.Tick(seconds);
            m_Numbers.Tick(seconds);
            Player.Tick(seconds);
        }

        /// <summary>Something sets off.</summary>
        private void Start(FightEvent happened, float lead)
        {
            Enemy.Hear(happened);
            if (SoundOfStart(happened) is Sound sound && (!m_IsLastCard || sound == Sound.Win))
                m_Feedback.Play(sound);
            switch (happened.Kind)
            {
                case FightEventKind.CardTaken:
                    m_KeyPlace = Table.KeyPlace(happened.Column);
                    StartAtCurrent();
                    break;
                case FightEventKind.CardDestroyed:
                    m_KeyPlace = Table.KeyPlace(happened.Column);
                    Shoot(Table.Front(happened.Column), lead);
                    break;
                case FightEventKind.CardMovedBack:
                    Shoot(Table.Front(happened.Column), lead);
                    break;
                case FightEventKind.CardChanged:
                    Shoot(Table.PlaceOf(happened.Id), lead);
                    break;
                case FightEventKind.SkillUsed:
                    StartSkill((SkillId)happened.Id, happened);
                    break;
                case FightEventKind.ElementUsed:
                    Player.HopElement();
                    m_Source = Layout.Element.center;
                    m_SourceDelay = 0;
                    m_Shot = m_Art.Element(Shown.Run.Element, isCharged: true);
                    m_ShotSize = .5f + .2f * happened.Amount;
                    m_ShotTurn = 0;
                    Table.IsMelting = Shown.Run.Element == Element.Poison;
                    break;
                case FightEventKind.Healed:
                    Shoot(Layout.Heart.center, lead);
                    break;
                case FightEventKind.ArmorGained:
                    Shoot(Layout.Shield, lead);
                    break;
                case FightEventKind.GuardGained:
                    Player.HopShield();
                    break;
                case FightEventKind.NextFitsAnything:
                    Shoot(Layout.Current.center, lead);
                    break;
                case FightEventKind.FutureShown:
                    Shoot(Layout.Known(1).center, lead);
                    break;
                case FightEventKind.ChargeDelayed:
                    Shoot(Enemy.Open.ClockPlace, lead);
                    break;
                case FightEventKind.FightWon:
                    for (int i = 0; i < Mathf.Min(happened.Amount, k_MostCoins); i++)
                        m_Flights.Launch(m_Art.Coin, Layout.EnemyHand, Layout.Coin, k_TakenTime, 1.4f, 1.1f, delay: i * k_TakenPause);
                    m_Numbers.Show("+{0}", happened.Amount, Layout.Gold.center + s_GoldNumber, s_Charged);
                    break;
                case FightEventKind.CardDrawn:
                    StartAtCurrent();
                    break;
                case FightEventKind.EnergyGained:
                    m_Flights.LaunchEnergy(happened.Type, happened.Amount, m_Source, Layout.EnergySymbol(happened.Type), k_EnergyTime, m_SourceDelay);
                    break;
                case FightEventKind.ChargeGained:
                    m_Feedback.Vibrate(Buzz.Tick);
                    Player.HopElement();
                    break;
                case FightEventKind.SkillsBanned:
                    Player.SlamBan();
                    break;
                case FightEventKind.KeyPlaced:
                    m_Flights.Launch(m_Art.Key, Table.LockPlace(happened.Amount), Table.KeyPlace(happened.Column), lead);
                    break;
                case FightEventKind.ColumnUnlocked:
                    OpenLock(happened.Column);
                    break;
                case FightEventKind.Blocked:
                    m_Flights.Launch(m_Art.Fist, Layout.EnemyHand, Layout.Shield, lead, .8f, 1.1f, isHit: true);
                    m_Source = Layout.Shield;
                    break;
                case FightEventKind.Hurt:
                    // what the shield has let through goes on from there
                    bool isPunched = m_Source == Layout.Shield;
                    m_Flights.Launch(m_Art.Fist, isPunched ? Layout.Shield : Layout.EnemyHand, Layout.Heart.center, lead, isPunched ? 1.1f : .8f, 1.1f, isHit: true);
                    m_Source = Layout.Heart.center;
                    m_SourceDelay = 0;
                    break;
                case FightEventKind.GoldTaken:
                    Take(m_Art.Coin, happened.Amount, Layout.Coin, Layout.Gold.center + s_GoldNumber);
                    break;
                case FightEventKind.EnergyTaken:
                    Take(m_Art.Symbol(happened.Type), happened.Amount, Layout.EnergySymbol(happened.Type), Layout.EnergySymbol(happened.Type) + new Vector2(28, 14));
                    break;
            }
        }

        private Sound? SoundOfStart(in FightEvent happened) => happened.Kind switch
        {
            FightEventKind.CardDrawn => Sound.Draw,
            FightEventKind.EnemyPlayed => Sound.Enemy,
            FightEventKind.ChargeGained => Sound.Ring,
            FightEventKind.ElementUsed => SoundOf(Shown.Run.Element),
            FightEventKind.SkillUsed => SoundOf(Skills.Get((SkillId)happened.Id).Element),
            FightEventKind.GoldTaken => Sound.Gold,
            FightEventKind.FightWon => Sound.Win,
            FightEventKind.FightLost => Sound.Lose,
            _ => null
        };

        /// <summary>The ones the eye may not be on yet. They are heard when they arrive.</summary>
        private static Sound? SoundOfLanding(FightEventKind kind) => kind switch
        {
            FightEventKind.Hurt => Sound.Hit,
            FightEventKind.Blocked => Sound.Shield,
            FightEventKind.ArmorGained => Sound.Shield,
            FightEventKind.ColumnLocked => Sound.Lock,
            _ => null
        };

        private static Sound SoundOf(Element element) => element switch
        {
            Element.Poison => Sound.Poison,
            Element.Electricity => Sound.Electricity,
            _ => Sound.Button
        };

        private void StartSkill(SkillId id, in FightEvent used)
        {
            int slot = Slot(id);
            Player.HopSkill(slot);
            m_Source = Layout.Skill(slot).center + new Vector2(0, 12);
            m_SourceDelay = 0;
            m_Shot = m_Art.Skill(id);
            m_ShotSize = 1.1f;
            m_ShotTurn = 360;
            Table.IsMelting = Skills.Get(id).Element == Element.Poison;
            for (int i = 0; i < used.Amount; i++)
                m_Flights.Launch(m_Art.Symbol(used.Type), Layout.EnergySymbol(used.Type), m_Source, k_PayTime, 1.2f, .8f, delay: i * k_TakenPause / 2);
        }

        private int Slot(SkillId id)
        {
            for (int i = 0; i < Run.SkillSlots && i < Shown.Run.Skills.Count; i++)
            {
                if (Shown.Run.Skills[i] == id)
                    return i;
            }
            return 0;
        }

        /// <summary>The picture of the skill or element flies to what it does something with.</summary>
        private void Shoot(Vector2 target, float seconds) => m_Flights.Launch(m_Shot, m_Source, target, seconds, m_ShotSize, m_ShotSize, m_ShotTurn);

        private void StartAtCurrent()
        {
            m_Source = Layout.Current.center + new Vector2(0, k_CurrentSymbol);
            m_SourceDelay = CardView.GlideTime * .7f; // while the card flies it would hide its symbol
        }

        /// <summary>By its key, when that has just left the board, or because its time is over.</summary>
        private void OpenLock(int column)
        {
            Vector2 place = Table.LockPlace(column);
            if (!Shown.IsOnBoard(Shown.KeyOf(column)))
                m_Flights.Launch(m_Art.Key, m_KeyPlace, place, k_KeyTime);
            m_Flights.Launch(m_Art.Lock, place, place + new Vector2(6, -70), .3f, 1, .5f, turn: -50, isHit: true);
        }

        /// <summary>It has arrived.</summary>
        private void Land(FightEvent happened)
        {
            Shown.Apply(happened);
            Draw();
            if (SoundOfLanding(happened.Kind) is Sound sound)
                m_Feedback.Play(sound);
            switch (happened.Kind)
            {
                case FightEventKind.Blocked:
                    Player.HopShield();
                    ShowLoss(happened.Amount, ShieldNumber);
                    break;
                case FightEventKind.Hurt:
                    m_Feedback.Vibrate(Buzz.Knock);
                    Player.HitHeart();
                    ShowLoss(happened.Amount, HeartNumber);
                    break;
                case FightEventKind.Healed:
                    Player.HopHeart();
                    m_Numbers.Show("+{0}", happened.Amount, HeartNumber, s_Gained);
                    break;
                case FightEventKind.ArmorGained:
                    Player.HopShield();
                    m_Numbers.Show("+{0}", happened.Amount, ShieldNumber, s_Gained);
                    break;
            }
        }

        private Vector2 HeartNumber => Layout.Heart.center + new Vector2(0, 32);
        private Vector2 ShieldNumber => Layout.Shield + new Vector2(16, 14);

        /// <summary>The enemy gets it one by one.</summary>
        private void Take(Sprite sprite, int amount, Vector2 from, Vector2 numberPlace)
        {
            for (int i = 0; i < amount; i++)
                m_Flights.Launch(sprite, from, Layout.EnemyHand, k_TakenTime, 1.4f, 1.1f, delay: i * k_TakenPause);
            if (amount > 0)
                ShowLoss(amount, numberPlace);
        }

        private void ShowLoss(int amount, Vector2 place) => m_Numbers.Show("-{0}", amount, place, s_Lost);

        /// <summary>Over the closed cards, so that the new front card stays free.</summary>
        private void ShowChain(int column)
        {
            if (Shown.Chain > 1)
                m_Numbers.Show("x{0}", Shown.Chain, Table.TopOfFront(column) + new Vector2(0, 15), Shown.Chain % Fight.CardsPerCharge == 0 ? s_Charged : Color.white);
        }
    }
}
