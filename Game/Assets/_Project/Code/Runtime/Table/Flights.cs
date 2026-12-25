using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Everything that flies over the table: symbols, coins, fists. Each picture is used again and again.</summary>
    internal sealed class Flights
    {
        private struct Flight
        {
            public SpriteRenderer Picture;
            public Vector2 From;
            public Vector2 To;
            public float Time; // below zero it waits
            public float Duration;
            public float Size;
            public float EndSize;
            public float Turn; // degrees over the whole way
            public bool IsHit;
            public int EnergyType;
            public int Energy;
        }

        private readonly Painter m_Painter;
        private readonly Transform m_Root;
        private readonly List<Flight> m_Flights = new List<Flight>(16);
        private readonly Stack<SpriteRenderer> m_Free = new Stack<SpriteRenderer>(16);
        private readonly int[] m_Energy = new int[4];

        public Flights(Painter painter)
        {
            m_Painter = painter;
            m_Root = painter.Group("Flights");
            for (int i = 0; i < 12; i++)
                m_Free.Push(Create());
        }

        internal int Count => m_Flights.Count;

        /// <summary>Energy the player already has and still sees coming.</summary>
        public int EnergyOnItsWay(CardType type) => m_Energy[(int)type];

        /// <param name="isHit">Gets faster until the end instead of slowing down.</param>
        public void Launch(Sprite sprite, Vector2 from, Vector2 to, float seconds, float size = 1, float endSize = 1, float turn = 0, float delay = 0, bool isHit = false) =>
            Add(new Flight { From = from, To = to, Time = -delay, Duration = seconds, Size = size, EndSize = endSize, Turn = turn, IsHit = isHit }, sprite);

        public void LaunchEnergy(CardType type, int amount, Vector2 from, Vector2 to, float seconds, float delay = 0)
        {
            m_Energy[(int)type] += amount;
            Add(new Flight { From = from, To = to, Time = -delay, Duration = seconds, Size = 1.5f, EndSize = 1, EnergyType = (int)type, Energy = amount }, m_Painter.Art.Symbol(type));
        }

        public void Clear()
        {
            for (int i = m_Flights.Count - 1; i >= 0; i--)
                Land(i);
        }

        public void Tick(float seconds)
        {
            for (int i = m_Flights.Count - 1; i >= 0; i--)
            {
                Flight flight = m_Flights[i];
                flight.Time += seconds;
                if (flight.Time >= flight.Duration)
                {
                    Land(i);
                    continue;
                }
                m_Flights[i] = flight;
                Draw(flight);
            }
        }

        private void Add(Flight flight, Sprite sprite)
        {
            if (flight.Duration <= 0)
                return;
            flight.Picture = m_Free.Count > 0 ? m_Free.Pop() : Create();
            flight.Picture.sprite = sprite;
            m_Flights.Add(flight);
            Draw(flight);
        }

        private static void Draw(in Flight flight)
        {
            flight.Picture.enabled = flight.Time >= 0;
            float part = Mathf.Clamp01(flight.Time / flight.Duration);
            float way = flight.IsHit ? part * part : 1 - (1 - part) * (1 - part);
            Transform picture = flight.Picture.transform;
            picture.localPosition = Vector2.LerpUnclamped(flight.From, flight.To, way);
            picture.localScale = Vector3.one * Mathf.Lerp(flight.Size, flight.EndSize, part);
            picture.localRotation = Quaternion.Euler(0, 0, flight.Turn * part);
        }

        private void Land(int index)
        {
            Flight flight = m_Flights[index];
            m_Energy[flight.EnergyType] -= flight.Energy;
            flight.Picture.enabled = false;
            m_Free.Push(flight.Picture);
            m_Flights.RemoveAt(index);
        }

        private SpriteRenderer Create()
        {
            SpriteRenderer picture = m_Painter.Picture("Flight", null, Order.Flight, m_Root);
            picture.enabled = false;
            return picture;
        }
    }
}
