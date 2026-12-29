using System;
using System.Collections.Generic;
using UnityEngine;

namespace VelvetAce
{
    /// <summary>Simple opponent profile used to vary AI decisions.</summary>
    public sealed class AIPersonality
    {
        public string Name;
        public string Initial;
        public float Tightness;   // higher = folds more marginal hands
        public float Aggression;  // higher = bigger bets and more raises
        public float Bluff;       // chance to fire with a weak hand when checked to

        public AIPersonality(string name, string initial, float tightness, float aggression, float bluff)
        {
            Name = name;
            Initial = initial;
            Tightness = tightness;
            Aggression = aggression;
            Bluff = bluff;
        }
    }

    /// <summary>
    /// Decides AI actions using a fast Monte Carlo equity estimate against random
    /// opponent hands, combined with pot odds and a personality profile.
    /// </summary>
    public sealed class PokerAI
    {
        private readonly System.Random _rng;

        public AIPersonality Persona { get; }

        public PokerAI(AIPersonality persona, int seed)
        {
            Persona = persona;
            _rng = new System.Random(seed);
        }

        public PlayerAction Decide(PokerEngine engine, int playerIndex)
        {
            PlayerState p = engine.Players[playerIndex];
            int toCall = engine.GetToCall(playerIndex);
            int pot = engine.TotalPot;
            int opponents = 0;
            foreach (PlayerState other in engine.Players)
            {
                if (other.Index != playerIndex && other.InHand && !other.Folded) opponents++;
            }

            opponents = Math.Max(1, opponents);

            int baseIterations = engine.Street == Street.PreFlop ? 260 : 240;
            int iterations = Mathf.Max(80, baseIterations / Mathf.Max(1, opponents / 2));
            float rawEquity = EstimateEquity(p.Hole1, p.Hole2, engine.Board, engine.BoardCount, opponents, iterations, _rng);

            // Small noise keeps the same spot from being played identically every time.
            float noise = ((float)_rng.NextDouble() - 0.5f) * 0.07f;
            float equity = Mathf.Clamp01(rawEquity + noise + (Persona.Aggression - 0.5f) * 0.045f);

            float tight = Persona.Tightness;
            float aggr = Persona.Aggression;

            // With more opponents a hand must beat a larger fair share of the pot to put chips in voluntarily.
            float fairShare = 1f / (opponents + 1);
            float valueThreshold = Mathf.Min(0.70f, fairShare + 0.085f + tight * 0.10f + Mathf.Min(opponents - 1, 5) * 0.015f);

            float reraiseThreshold = valueThreshold + 0.075f;
            bool canRaise = engine.CanRaise(playerIndex);

            // ---- Nobody has bet (or we are closing the action in the big blind) ----
            if (toCall <= 0)
            {
                bool strong = equity >= valueThreshold;
                float bluffChance = Persona.Bluff * (engine.Street == Street.PreFlop ? 0.45f : 1f);
                bool bluff = !strong && equity < 0.40f && _rng.NextDouble() < bluffChance;

                if (canRaise && (strong || bluff))
                {
                    float fraction;
                    if (strong)
                    {
                        fraction = 0.48f + 0.34f * aggr;
                        if (equity > 0.80f) fraction += 0.16f;
                    }
                    else
                    {
                        fraction = 0.45f + 0.18f * aggr;
                    }

                    // On the river, value bets are a little smaller with medium-strong hands.
                    if (engine.Street == Street.River && strong && equity < 0.80f) fraction *= 0.9f;

                    int desired = engine.CurrentBet + RoundToChip(pot * fraction);
                    int minTo = engine.GetMinRaiseTo(playerIndex);
                    int maxTo = engine.GetMaxRaiseTo(playerIndex);
                    int target = Mathf.Clamp(desired, minTo, maxTo);
                    return PlayerAction.RaiseTo(target);
                }

                return PlayerAction.Check();
            }

            // ---- Facing a bet ----
            if (canRaise && equity >= reraiseThreshold && _rng.NextDouble() > 0.16f)
            {
                int potAfterCall = pot + toCall;
                int raiseBy = RoundToChip(potAfterCall * (0.62f + 0.28f * aggr));
                int desired = engine.CurrentBet + Math.Max(engine.MinRaise, raiseBy);
                int minTo = engine.GetMinRaiseTo(playerIndex);
                int maxTo = engine.GetMaxRaiseTo(playerIndex);
                int target = Mathf.Clamp(desired, minTo, maxTo);
                return PlayerAction.RaiseTo(target);
            }

            float potOdds = (float)toCall / (pot + toCall);
            float callThreshold = potOdds * (0.82f + tight * 0.40f) + Mathf.Min(opponents - 1, 8) * 0.008f;

            // Very cheap calls close to the pot odds are tempting even with a thin hand.
            if (equity >= callThreshold)
            {
                return PlayerAction.Call();
            }

            // Do not fold when checking is free (handled above, kept as a safety net).
            if (toCall <= 0) return PlayerAction.Check();

            return PlayerAction.Fold();
        }

        private static int RoundToChip(float amount)
        {
            int rounded = (int)Math.Round(amount / 5.0) * 5;
            return Math.Max(5, rounded);
        }

        /// <summary>
        /// Monte Carlo equity for hero's two cards against the given number of random
        /// opponent hands, given the known community cards.
        /// </summary>
        public static float EstimateEquity(Card hero1, Card hero2, IReadOnlyList<Card> board, int boardCount, int opponents, int iterations, System.Random rng)
        {
            bool[] used = new bool[52];
            used[hero1.DeckIndex] = true;
            used[hero2.DeckIndex] = true;
            for (int i = 0; i < boardCount; i++) used[board[i].DeckIndex] = true;

            Card[] unknown = new Card[52 - 2 - boardCount];
            int u = 0;
            for (int rank = 2; rank <= 14; rank++)
            {
                for (int suit = 0; suit < 4; suit++)
                {
                    int idx = (rank - 2) * 4 + suit;
                    if (!used[idx]) unknown[u++] = new Card(rank, suit);
                }
            }

            int boardNeeded = 5 - boardCount;
            int needed = boardNeeded + opponents * 2;

            Card[] heroSeven = new Card[7];
            heroSeven[0] = hero1;
            heroSeven[1] = hero2;

            Card[][] opponentSeven = new Card[opponents][];
            for (int o = 0; o < opponents; o++) opponentSeven[o] = new Card[7];

            Card[] fullBoard = new Card[5];
            for (int i = 0; i < boardCount; i++) fullBoard[i] = board[i];

            int wins = 0;
            int ties = 0;

            for (int iter = 0; iter < iterations; iter++)
            {
                // Partial Fisher-Yates: only shuffle the cards we actually need.
                for (int k = 0; k < needed; k++)
                {
                    int j = k + rng.Next(unknown.Length - k);
                    Card tmp = unknown[k];
                    unknown[k] = unknown[j];
                    unknown[j] = tmp;
                }

                int cursor = 0;
                for (int i = 0; i < boardNeeded; i++)
                {
                    fullBoard[boardCount + i] = unknown[cursor++];
                }

                for (int i = 0; i < 5; i++) heroSeven[i + 2] = fullBoard[i];

                int heroScore = HandEvaluator.Score7(heroSeven);
                int bestOpponent = -1;

                for (int o = 0; o < opponents; o++)
                {
                    opponentSeven[o][0] = unknown[cursor++];
                    opponentSeven[o][1] = unknown[cursor++];
                    for (int i = 0; i < 5; i++) opponentSeven[o][i + 2] = fullBoard[i];

                    int score = HandEvaluator.Score7(opponentSeven[o]);
                    if (score > bestOpponent) bestOpponent = score;
                }

                if (heroScore > bestOpponent) wins++;
                else if (heroScore == bestOpponent) ties++;
            }

            return (wins + ties * 0.5f) / iterations;
        }
    }
}
