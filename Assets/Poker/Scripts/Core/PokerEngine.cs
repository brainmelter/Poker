using System;
using System.Collections.Generic;
using System.Linq;

namespace VelvetAce
{
    public enum Street
    {
        PreFlop,
        Flop,
        Turn,
        River,
        Complete
    }

    public enum ActionType
    {
        Fold,
        Check,
        Call,
        Raise
    }

    public struct PlayerAction
    {
        public ActionType Type;
        /// <summary>For raises, the total amount this player will have in front of them on this street.</summary>
        public int Amount;

        public static PlayerAction Fold() => new PlayerAction { Type = ActionType.Fold };
        public static PlayerAction Check() => new PlayerAction { Type = ActionType.Check };
        public static PlayerAction Call() => new PlayerAction { Type = ActionType.Call };
        public static PlayerAction RaiseTo(int total) => new PlayerAction { Type = ActionType.Raise, Amount = total };
    }

    /// <summary>Mutable per-player state for the current hand.</summary>
    public sealed class PlayerState
    {
        public int Index;
        public string Name;
        public bool IsHuman;
        public int Stack;

        public Card Hole1;
        public Card Hole2;
        public bool InHand;
        public bool Folded;
        public bool AllIn;
        public bool Revealed;
        public int StreetBet;
        public int TotalContributed;
        public bool HasActed;
        public string LastAction = string.Empty;
        public int HandStartStack;
        public HandValue? ShowdownHand;

        public bool CanAct => InHand && !Folded && !AllIn && Stack > 0;

        public Card[] HoleCards => new[] { Hole1, Hole2 };
    }

    public sealed class PotAward
    {
        public int Amount;
        public List<int> Winners = new List<int>();
        public string HandName;
        public bool Uncontested;
    }

    public sealed class HandResult
    {
        public int TotalPot;
        public bool Uncontested;
        public bool WentToShowdown;
        public readonly List<PotAward> Awards = new List<PotAward>();
        public int[] WonByPlayer;

        public HandResult(int playerCount)
        {
            WonByPlayer = new int[playerCount];
        }
    }

    /// <summary>
    /// Complete no-limit Texas Hold'em hand engine for a fixed table of players:
    /// blinds, betting rounds, all-ins, side pots, run-outs and showdown.
    /// It has no Unity dependencies and can be driven synchronously.
    /// </summary>
    public sealed class PokerEngine
    {
        public const int MinPlayers = 2;
        public const int MaxPlayers = 10;

        private readonly Card[] _board = new Card[5];
        private int _boardCount;
        private int _pot;
        private int _currentBet;
        private int _minRaise;
        private int _actingIndex = -1;
        private readonly Random _rng;
        private readonly List<PlayerState> _players;

        public PokerEngine(string[] names, int humanIndex, int startingStack, int smallBlind, int bigBlind, int seed = 0)
        {
            if (names == null || names.Length < MinPlayers || names.Length > MaxPlayers)
            {
                throw new ArgumentException($"Between {MinPlayers} and {MaxPlayers} player names are required.", nameof(names));
            }

            _players = new List<PlayerState>(names.Length);
            SmallBlind = smallBlind;
            BigBlind = bigBlind;
            StartingStack = startingStack;
            HumanIndex = humanIndex;
            _rng = seed == 0 ? new Random() : new Random(seed);
            Deck = new Deck(_rng);

            for (int i = 0; i < names.Length; i++)
            {
                _players.Add(new PlayerState
                {
                    Index = i,
                    Name = names[i],
                    IsHuman = i == humanIndex,
                    Stack = startingStack,
                    HandStartStack = startingStack
                });
            }
        }

        public IReadOnlyList<PlayerState> Players => _players;
        public int PlayerCount => _players.Count;
        public IReadOnlyList<Card> Board => _board;
        public int BoardCount => _boardCount;
        public Deck Deck { get; }
        public int StartingStack { get; }
        public int HumanIndex { get; }
        public int SmallBlind { get; }
        public int BigBlind { get; }

        public Street Street { get; private set; } = Street.Complete;
        public int Pot => _pot;
        public int TotalPot => _pot + _players.Sum(p => p.StreetBet);
        public int CurrentBet => _currentBet;
        public int MinRaise => _minRaise;
        public int ActingIndex => _actingIndex;
        public int DealerIndex { get; private set; } = -1;
        public int SmallBlindIndex { get; private set; } = -1;
        public int BigBlindIndex { get; private set; } = -1;
        public int HandNumber { get; private set; }
        public HandResult LastResult { get; private set; }
        public bool HandInProgress => Street != Street.Complete;

        public int PlayersWithChips => _players.Count(p => p.Stack > 0);
        public bool TableHasWinner => PlayersWithChips <= 1;

        public PlayerState HumanPlayer => _players[HumanIndex];

        /// <summary>Starts a fresh hand. Returns false when there are not enough players with chips.</summary>
        public bool StartHand()
        {
            if (PlayersWithChips < 2)
            {
                return false;
            }

            HandNumber++;
            LastResult = null;
            _pot = 0;
            _currentBet = 0;
            _minRaise = BigBlind;
            _boardCount = 0;
            _actingIndex = -1;
            Street = Street.PreFlop;

            for (int i = 0; i < _board.Length; i++) _board[i] = default;

            foreach (PlayerState p in _players)
            {
                p.InHand = p.Stack > 0;
                p.Folded = false;
                p.AllIn = false;
                p.Revealed = false;
                p.StreetBet = 0;
                p.TotalContributed = 0;
                p.HasActed = false;
                p.LastAction = string.Empty;
                p.HandStartStack = p.Stack;
                p.ShowdownHand = null;
                p.Hole1 = default;
                p.Hole2 = default;
            }

            // Button moves one seat clockwise among players who still have chips.
            DealerIndex = NextSeatWithChipsAfter(DealerIndex);
            Deck.Shuffle();

            int activeCount = _players.Count(p => p.InHand);
            int dealt = DealerIndex;
            for (int round = 0; round < 2; round++)
            {
                for (int k = 0; k < activeCount; k++)
                {
                    dealt = NextSeatInHandAfter(dealt);
                    if (round == 0) _players[dealt].Hole1 = Deck.Draw();
                    else _players[dealt].Hole2 = Deck.Draw();
                }
            }

            if (activeCount == 2)
            {
                // Heads-up: the button posts the small blind and acts first pre-flop.
                SmallBlindIndex = DealerIndex;
                BigBlindIndex = NextSeatWithChipsAfter(SmallBlindIndex);
            }
            else
            {
                SmallBlindIndex = NextSeatWithChipsAfter(DealerIndex);
                BigBlindIndex = NextSeatWithChipsAfter(SmallBlindIndex);
            }

            PostBlind(_players[SmallBlindIndex], SmallBlind);
            PostBlind(_players[BigBlindIndex], BigBlind);
            _currentBet = BigBlind;
            _minRaise = BigBlind;

            if (CountCanAct() == 0)
            {
                // Everyone is all-in from the blinds; run the board out immediately.
                CollectBets();
                AdvanceStreet();
            }
            else
            {
                _actingIndex = NextSeatCanActAfter(BigBlindIndex);
            }

            return true;
        }

        private void PostBlind(PlayerState p, int amount)
        {
            int pay = Math.Min(amount, p.Stack);
            p.Stack -= pay;
            p.StreetBet += pay;
            p.TotalContributed += pay;
            if (p.Stack == 0) p.AllIn = true;
        }

        public int GetToCall(int index)
        {
            PlayerState p = _players[index];
            return Math.Max(0, _currentBet - p.StreetBet);
        }

        /// <summary>Largest total street bet this player can make (their all-in amount).</summary>
        public int GetMaxRaiseTo(int index)
        {
            PlayerState p = _players[index];
            return p.StreetBet + p.Stack;
        }

        /// <summary>Smallest legal raise-to total. If the player cannot cover a full raise this is their all-in total.</summary>
        public int GetMinRaiseTo(int index)
        {
            int raw = _currentBet == 0 ? BigBlind : _currentBet + _minRaise;
            return Math.Min(raw, GetMaxRaiseTo(index));
        }

        public bool CanRaise(int index)
        {
            PlayerState p = _players[index];
            if (!p.CanAct) return false;
            if (GetMaxRaiseTo(index) <= _currentBet) return false;

            for (int i = 0; i < _players.Count; i++)
            {
                if (i == index) continue;
                PlayerState o = _players[i];
                if (o.CanAct) return true;
            }

            return false;
        }

        public bool ApplyAction(PlayerAction action)
        {
            if (_actingIndex < 0 || Street == Street.Complete) return false;

            PlayerState p = _players[_actingIndex];
            if (!p.CanAct) return false;

            int toCall = GetToCall(_actingIndex);

            switch (action.Type)
            {
                case ActionType.Fold:
                    p.Folded = true;
                    p.HasActed = true;
                    p.LastAction = "FOLD";
                    break;

                case ActionType.Check:
                    if (toCall > 0) return false;
                    p.HasActed = true;
                    p.LastAction = "CHECK";
                    break;

                case ActionType.Call:
                    if (toCall <= 0)
                    {
                        p.HasActed = true;
                        p.LastAction = "CHECK";
                    }
                    else
                    {
                        int pay = Math.Min(toCall, p.Stack);
                        p.Stack -= pay;
                        p.StreetBet += pay;
                        p.TotalContributed += pay;
                        if (p.Stack == 0) p.AllIn = true;
                        p.HasActed = true;
                        p.LastAction = p.AllIn ? $"ALL IN ${p.StreetBet}" : $"CALL ${pay}";
                    }
                    break;

                case ActionType.Raise:
                {
                    int total = action.Amount;
                    int maxTo = GetMaxRaiseTo(_actingIndex);
                    if (total <= _currentBet || total > maxTo) return false;

                    int fullMin = _currentBet == 0 ? BigBlind : _currentBet + _minRaise;
                    if (total < fullMin && total != maxTo) return false; // only an all-in may be below the minimum

                    int previousBet = _currentBet;
                    int raiseIncrement = total - previousBet;
                    int pay = total - p.StreetBet;

                    p.Stack -= pay;
                    p.StreetBet = total;
                    p.TotalContributed += pay;
                    if (p.Stack == 0) p.AllIn = true;
                    _currentBet = total;
                    if (raiseIncrement >= _minRaise)
                    {
                        _minRaise = raiseIncrement;
                    }

                    foreach (PlayerState other in _players)
                    {
                        if (other.Index != p.Index && other.InHand && !other.Folded)
                        {
                            other.HasActed = false;
                        }
                    }

                    p.HasActed = true;
                    if (p.AllIn) p.LastAction = $"ALL IN ${total}";
                    else p.LastAction = previousBet == 0 ? $"BET ${total}" : $"RAISE ${total}";
                    break;
                }

                default:
                    return false;
            }

            if (CountNonFolded() == 1)
            {
                FinishUncontested();
                return true;
            }

            ContinueAfterAction();
            return true;
        }

        private void ContinueAfterAction()
        {
            if (RoundComplete())
            {
                CollectBets();
                _currentBet = 0;
                _minRaise = BigBlind;
                AdvanceStreet();
            }
            else
            {
                _actingIndex = NextSeatCanActAfter(_actingIndex);
            }
        }

        private bool RoundComplete()
        {
            foreach (PlayerState p in _players)
            {
                if (!p.InHand || p.Folded || p.AllIn) continue;
                if (!p.HasActed || p.StreetBet != _currentBet) return false;
            }

            return true; // also true when everyone remaining is all-in
        }

        private void CollectBets()
        {
            foreach (PlayerState p in _players)
            {
                _pot += p.StreetBet;
                p.StreetBet = 0;
                p.HasActed = false;
            }
        }

        private void AdvanceStreet()
        {
            while (true)
            {
                if (Street == Street.River)
                {
                    ResolveShowdown();
                    return;
                }

                if (Street == Street.PreFlop)
                {
                    Street = Street.Flop;
                    DealBoard(3);
                }
                else if (Street == Street.Flop)
                {
                    Street = Street.Turn;
                    DealBoard(1);
                }
                else
                {
                    Street = Street.River;
                    DealBoard(1);
                }

                _currentBet = 0;
                _minRaise = BigBlind;

                if (CountCanAct() >= 2)
                {
                    _actingIndex = NextSeatCanActAfter(DealerIndex);
                    return;
                }

                // Fewer than two players can still put chips in: run out the rest of the board.
                _actingIndex = -1;
            }
        }

        private void DealBoard(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _board[_boardCount++] = Deck.Draw();
            }
        }

        private void FinishUncontested()
        {
            CollectBets();
            PlayerState winner = _players.First(p => p.InHand && !p.Folded);
            int amount = _pot;
            winner.Stack += amount;

            var result = new HandResult(PlayerCount)
            {
                TotalPot = amount,
                Uncontested = true,
                WentToShowdown = false
            };
            result.WonByPlayer[winner.Index] = amount;
            result.Awards.Add(new PotAward
            {
                Amount = amount,
                Winners = new List<int> { winner.Index },
                HandName = null,
                Uncontested = true
            });

            _pot = 0;
            _actingIndex = -1;
            Street = Street.Complete;
            LastResult = result;
        }

        private void ResolveShowdown()
        {
            int totalPot = _pot;
            var result = new HandResult(PlayerCount)
            {
                TotalPot = totalPot,
                Uncontested = false,
                WentToShowdown = true
            };

            var contenders = new List<PlayerState>();
            foreach (PlayerState p in _players)
            {
                if (!p.InHand || p.Folded) continue;

                var seven = new[]
                {
                    p.Hole1, p.Hole2,
                    _board[0], _board[1], _board[2], _board[3], _board[4]
                };
                HandValue value = HandEvaluator.Evaluate7(seven);
                p.ShowdownHand = value;
                p.Revealed = true;
                contenders.Add(p);
            }

            // Build side pots from every distinct contribution level.
            int[] levels = _players
                .Where(p => p.TotalContributed > 0)
                .Select(p => p.TotalContributed)
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

            int previous = 0;
            foreach (int level in levels)
            {
                int amount = 0;
                foreach (PlayerState p in _players)
                {
                    amount += Math.Min(p.TotalContributed, level) - Math.Min(p.TotalContributed, previous);
                }

                List<PlayerState> eligible = contenders.Where(p => p.TotalContributed >= level).ToList();
                if (amount > 0 && eligible.Count > 0)
                {
                    int bestScore = eligible.Max(p => p.ShowdownHand.Value.Score);
                    List<PlayerState> winners = eligible.Where(p => p.ShowdownHand.Value.Score == bestScore).ToList();

                    int share = amount / winners.Count;
                    int remainder = amount % winners.Count;
                    int[] won = new int[PlayerCount];

                    foreach (PlayerState w in winners)
                    {
                        won[w.Index] += share;
                    }

                    // Odd chips go to the first winners clockwise (left) of the button.
                    if (remainder > 0)
                    {
                        List<PlayerState> ordered = winners
                            .OrderBy(p => (p.Index - DealerIndex - 1 + PlayerCount * 4) % PlayerCount)
                            .ToList();
                        for (int k = 0; k < remainder; k++)
                        {
                            won[ordered[k % ordered.Count].Index]++;
                        }
                    }

                    foreach (PlayerState w in winners)
                    {
                        int chips = won[w.Index];
                        w.Stack += chips;
                        result.WonByPlayer[w.Index] += chips;
                    }

                    PotAward last = result.Awards.LastOrDefault();
                    if (last != null && SameMembers(last.Winners, winners) && !last.Uncontested)
                    {
                        last.Amount += amount;
                    }
                    else
                    {
                        result.Awards.Add(new PotAward
                        {
                            Amount = amount,
                            Winners = winners.Select(w => w.Index).OrderBy(i => i).ToList(),
                            HandName = winners[0].ShowdownHand.Value.Name,
                            Uncontested = false
                        });
                    }
                }

                previous = level;
            }

            _pot = 0;
            _actingIndex = -1;
            Street = Street.Complete;
            LastResult = result;
        }

        private static bool SameMembers(List<int> a, List<PlayerState> b)
        {
            if (a == null || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (!b.Any(p => p.Index == a[i])) return false;
            }

            return true;
        }

        private int CountNonFolded()
        {
            int n = 0;
            foreach (PlayerState p in _players)
            {
                if (p.InHand && !p.Folded) n++;
            }

            return n;
        }

        private int CountCanAct()
        {
            int n = 0;
            foreach (PlayerState p in _players)
            {
                if (p.CanAct) n++;
            }

            return n;
        }

        private int NextSeatWithChipsAfter(int from)
        {
            for (int offset = 1; offset <= PlayerCount; offset++)
            {
                int idx = ((from + offset) % PlayerCount + PlayerCount) % PlayerCount;
                if (_players[idx].Stack > 0) return idx;
            }

            return -1;
        }

        private int NextSeatInHandAfter(int from)
        {
            for (int offset = 1; offset <= PlayerCount; offset++)
            {
                int idx = ((from + offset) % PlayerCount + PlayerCount) % PlayerCount;
                if (_players[idx].InHand) return idx;
            }

            return from;
        }

        private int NextSeatCanActAfter(int from)
        {
            for (int offset = 1; offset <= PlayerCount; offset++)
            {
                int idx = ((from + offset) % PlayerCount + PlayerCount) % PlayerCount;
                PlayerState p = _players[idx];
                if (p.InHand && !p.Folded && !p.AllIn && p.Stack > 0) return idx;
            }

            return -1;
        }
    }
}
