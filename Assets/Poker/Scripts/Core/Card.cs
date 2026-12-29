using System;
using System.Collections.Generic;

namespace VelvetAce
{
    /// <summary>Card suits in the order used to index a 52 card deck.</summary>
    public enum Suit
    {
        Clubs = 0,
        Diamonds = 1,
        Hearts = 2,
        Spades = 3
    }

    /// <summary>A single playing card. Rank runs from 2 (deuce) to 14 (ace).</summary>
    [Serializable]
    public struct Card
    {
        public int Rank;
        public int Suit;

        public Card(int rank, int suit)
        {
            Rank = rank;
            Suit = suit;
        }

        public bool IsRed => Suit == 1 || Suit == 2;

        public bool IsValid => Rank >= 2 && Rank <= 14 && Suit >= 0 && Suit <= 3;

        public int DeckIndex => (Rank - 2) * 4 + Suit;

        public string RankLabel
        {
            get
            {
                switch (Rank)
                {
                    case 11: return "J";
                    case 12: return "Q";
                    case 13: return "K";
                    case 14: return "A";
                    default: return Rank.ToString();
                }
            }
        }

        public string SuitSymbol
        {
            get
            {
                switch (Suit)
                {
                    case 0: return "\u2663";
                    case 1: return "\u2666";
                    case 2: return "\u2665";
                    default: return "\u2660";
                }
            }
        }

        public override string ToString() => RankLabel + SuitSymbol;
    }

    /// <summary>Standard 52-card deck with Fisher-Yates shuffling.</summary>
    public sealed class Deck
    {
        private readonly List<Card> _cards = new List<Card>(52);
        private readonly Random _rng;
        private int _next;

        public Deck(Random rng = null)
        {
            _rng = rng ?? new Random();
            Reset();
            Shuffle();
        }

        public int Remaining => 52 - _next;

        public void Reset()
        {
            _cards.Clear();
            for (int suit = 0; suit < 4; suit++)
            {
                for (int rank = 2; rank <= 14; rank++)
                {
                    _cards.Add(new Card(rank, suit));
                }
            }

            _next = 0;
        }

        public void Shuffle()
        {
            for (int i = _cards.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                Card tmp = _cards[i];
                _cards[i] = _cards[j];
                _cards[j] = tmp;
            }

            _next = 0;
        }

        public Card Draw()
        {
            if (_next >= _cards.Count)
            {
                throw new InvalidOperationException("The deck is empty.");
            }

            return _cards[_next++];
        }
    }
}
