using System;

namespace VelvetAce
{
    public enum HandCategory
    {
        HighCard = 0,
        Pair = 1,
        TwoPair = 2,
        ThreeOfAKind = 3,
        Straight = 4,
        Flush = 5,
        FullHouse = 6,
        FourOfAKind = 7,
        StraightFlush = 8
    }

    /// <summary>Result of evaluating a five or seven card poker hand.</summary>
    public struct HandValue
    {
        public HandCategory Category;
        public int Score;
        public string Name;
        public Card[] BestFive;
        /// <summary>Indices into the original card array that make up the best five cards.</summary>
        public int[] BestIndices;
    }

    /// <summary>
    /// Evaluates Texas Hold'em hands. Scores pack the category and up to five
    /// tie-break ranks into a single integer, so hands compare with a single > test.
    /// </summary>
    public static class HandEvaluator
    {
        private const int WheelMask = (1 << 14) | (1 << 5) | (1 << 4) | (1 << 3) | (1 << 2);

        private static readonly int[][] SevenChooseFive = BuildCombinations();

        private static int[][] BuildCombinations()
        {
            var combos = new int[21][];
            int n = 0;
            for (int a = 0; a < 3; a++)
            for (int b = a + 1; b < 4; b++)
            for (int c = b + 1; c < 5; c++)
            for (int d = c + 1; d < 6; d++)
            for (int e = d + 1; e < 7; e++)
            {
                combos[n++] = new[] { a, b, c, d, e };
            }

            return combos;
        }

        /// <summary>Fast score for exactly five cards. Higher is better.</summary>
        public static int Score5(Card a, Card b, Card c, Card d, Card e)
        {
            return Score5(a, b, c, d, e, out _);
        }

        private static int Score5(Card a, Card b, Card c, Card d, Card e, out HandCategory category)
        {
            int[] counts = new int[15];
            int rankMask = 0;

            counts[a.Rank]++; rankMask |= 1 << a.Rank;
            counts[b.Rank]++; rankMask |= 1 << b.Rank;
            counts[c.Rank]++; rankMask |= 1 << c.Rank;
            counts[d.Rank]++; rankMask |= 1 << d.Rank;
            counts[e.Rank]++; rankMask |= 1 << e.Rank;

            bool flush = a.Suit == b.Suit && a.Suit == c.Suit && a.Suit == d.Suit && a.Suit == e.Suit;

            int straightHigh = 0;
            for (int high = 14; high >= 5; high--)
            {
                int mask = 0x1F << (high - 4);
                if ((rankMask & mask) == mask)
                {
                    straightHigh = high;
                    break;
                }
            }

            if (straightHigh == 0 && (rankMask & WheelMask) == WheelMask)
            {
                straightHigh = 5;
            }

            int quads = 0;
            int trips = 0;
            int pairHigh = 0;
            int pairLow = 0;
            int single1 = 0, single2 = 0, single3 = 0, single4 = 0, single5 = 0;
            int singles = 0;

            for (int r = 14; r >= 2; r--)
            {
                switch (counts[r])
                {
                    case 4:
                        quads = r;
                        break;
                    case 3:
                        if (trips == 0) trips = r;
                        else
                        {
                            // Two sets of trips: the lower trips plays as a pair in a full house.
                            if (pairHigh == 0) pairHigh = r;
                        }
                        break;
                    case 2:
                        if (pairHigh == 0) pairHigh = r;
                        else if (pairLow == 0) pairLow = r;
                        break;
                    case 1:
                        switch (singles++)
                        {
                            case 0: single1 = r; break;
                            case 1: single2 = r; break;
                            case 2: single3 = r; break;
                            case 3: single4 = r; break;
                            default: single5 = r; break;
                        }
                        break;
                }
            }

            if (straightHigh > 0 && flush)
            {
                category = HandCategory.StraightFlush;
                return Pack(category, straightHigh, 0, 0, 0, 0);
            }

            if (quads > 0)
            {
                category = HandCategory.FourOfAKind;
                int kicker = single1 != 0 ? single1 : pairHigh;
                return Pack(category, quads, kicker, 0, 0, 0);
            }

            if (trips > 0 && pairHigh > 0)
            {
                category = HandCategory.FullHouse;
                return Pack(category, trips, pairHigh, 0, 0, 0);
            }

            if (flush)
            {
                category = HandCategory.Flush;
                int[] ranks = SortedRanks(counts);
                return Pack(category, ranks[0], ranks[1], ranks[2], ranks[3], ranks[4]);
            }

            if (straightHigh > 0)
            {
                category = HandCategory.Straight;
                return Pack(category, straightHigh, 0, 0, 0, 0);
            }

            if (trips > 0)
            {
                category = HandCategory.ThreeOfAKind;
                return Pack(category, trips, single1, single2, 0, 0);
            }

            if (pairHigh > 0 && pairLow > 0)
            {
                category = HandCategory.TwoPair;
                int kicker = single1 != 0 ? single1 : (trips > 0 ? trips : 0);
                return Pack(category, pairHigh, pairLow, kicker, 0, 0);
            }

            if (trips > 0)
            {
                // Only reached when a set exists without another pair; handled above, kept for safety.
                category = HandCategory.ThreeOfAKind;
                return Pack(category, trips, single1, single2, 0, 0);
            }

            if (pairHigh > 0)
            {
                category = HandCategory.Pair;
                return Pack(category, pairHigh, single1, single2, single3, 0);
            }

            category = HandCategory.HighCard;
            return Pack(category, single1, single2, single3, single4, single5);
        }

        private static int[] SortedRanks(int[] counts)
        {
            int[] ranks = new int[5];
            int n = 0;
            for (int r = 14; r >= 2 && n < 5; r--)
            {
                for (int k = 0; k < counts[r] && n < 5; k++)
                {
                    ranks[n++] = r;
                }
            }

            return ranks;
        }

        private static int Pack(HandCategory category, int a, int b, int c, int d, int e)
        {
            return ((int)category << 20) | (a << 16) | (b << 12) | (c << 8) | (d << 4) | e;
        }

        /// <summary>Fast seven-card score without allocating or building descriptive data.</summary>
        public static int Score7(Card[] seven)
        {
            int best = -1;
            for (int i = 0; i < SevenChooseFive.Length; i++)
            {
                int[] idx = SevenChooseFive[i];
                int score = Score5(seven[idx[0]], seven[idx[1]], seven[idx[2]], seven[idx[3]], seven[idx[4]]);
                if (score > best) best = score;
            }

            return best;
        }

        /// <summary>Full evaluation of a seven-card hand, including the best five cards.</summary>
        public static HandValue Evaluate7(Card[] seven)
        {
            if (seven == null || seven.Length != 7)
            {
                throw new ArgumentException("Evaluate7 needs exactly seven cards.", nameof(seven));
            }

            int bestScore = -1;
            int bestCombo = 0;
            HandCategory bestCategory = HandCategory.HighCard;

            for (int i = 0; i < SevenChooseFive.Length; i++)
            {
                int[] idx = SevenChooseFive[i];
                int score = Score5(seven[idx[0]], seven[idx[1]], seven[idx[2]], seven[idx[3]], seven[idx[4]], out HandCategory cat);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCombo = i;
                    bestCategory = cat;
                }
            }

            int[] bestIdx = SevenChooseFive[bestCombo];
            var value = new HandValue
            {
                Category = bestCategory,
                Score = bestScore,
                BestIndices = bestIdx,
                BestFive = new[]
                {
                    seven[bestIdx[0]], seven[bestIdx[1]], seven[bestIdx[2]], seven[bestIdx[3]], seven[bestIdx[4]]
                }
            };
            value.Name = Describe(bestCategory, bestScore);
            return value;
        }

        public static HandValue Evaluate5(Card[] five)
        {
            if (five == null || five.Length != 5)
            {
                throw new ArgumentException("Evaluate5 needs exactly five cards.", nameof(five));
            }

            int score = Score5(five[0], five[1], five[2], five[3], five[4], out HandCategory cat);
            var value = new HandValue
            {
                Category = cat,
                Score = score,
                BestFive = (Card[])five.Clone(),
                BestIndices = new[] { 0, 1, 2, 3, 4 }
            };
            value.Name = Describe(cat, score);
            return value;
        }

        public static string Describe(HandCategory category, int score)
        {
            int a = (score >> 16) & 0xF;
            int b = (score >> 12) & 0xF;

            switch (category)
            {
                case HandCategory.StraightFlush:
                    return a == 14 ? "Royal Flush" : $"Straight Flush, {RankName(a)} High";
                case HandCategory.FourOfAKind:
                    return $"Four of a Kind, {Plural(a)}";
                case HandCategory.FullHouse:
                    return $"Full House, {Plural(a)} over {Plural(b)}";
                case HandCategory.Flush:
                    return $"Flush, {RankName(a)} High";
                case HandCategory.Straight:
                    return $"Straight, {RankName(a)} High";
                case HandCategory.ThreeOfAKind:
                    return $"Three of a Kind, {Plural(a)}";
                case HandCategory.TwoPair:
                    return $"Two Pair, {Plural(a)} & {Plural(b)}";
                case HandCategory.Pair:
                    return $"Pair of {Plural(a)}";
                default:
                    return $"{RankName(a)} High";
            }
        }

        public static string RankName(int rank)
        {
            switch (rank)
            {
                case 14: return "Ace";
                case 13: return "King";
                case 12: return "Queen";
                case 11: return "Jack";
                case 10: return "Ten";
                case 9: return "Nine";
                case 8: return "Eight";
                case 7: return "Seven";
                case 6: return "Six";
                case 5: return "Five";
                case 4: return "Four";
                case 3: return "Three";
                case 2: return "Two";
                default: return "High";
            }
        }

        public static string Plural(int rank)
        {
            switch (rank)
            {
                case 6: return "Sixes";
                default: return RankName(rank) + "s";
            }
        }
    }
}
