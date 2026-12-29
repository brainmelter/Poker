using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace VelvetAce
{
    /// <summary>
    /// Main controller for the Velvet Ace Texas Hold'em table. Builds the whole
    /// interface at runtime, runs hands through <see cref="PokerEngine"/> and
    /// animates dealing, betting and showdowns.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class PokerGame : MonoBehaviour
    {
        public const int StartingStack = 1000;
        public const int SmallBlind = 10;
        public const int BigBlind = 20;
        public const int HumanIndex = 0;
        public const int MinPlayers = PokerEngine.MinPlayers;
        public const int MaxPlayers = PokerEngine.MaxPlayers;
        public const int DefaultPlayerCount = 4;
        public const float RefWidth = 1280f;
        public const float RefHeight = 720f;

        private static readonly string[] PlayerNames = { "You", "Maya", "Viktor", "Nova", "Ezra", "Ivy", "Dante", "Sage", "Rex", "Luna" };
        private static readonly string[] PlayerInitials = { "Y", "M", "V", "N", "E", "I", "D", "S", "R", "L" };

        private enum Phase
        {
            Deal,
            HeroTurn,
            RaiseSelect,
            AITurn,
            Resolving,
            Showdown,
            HandOver,
            GameOver
        }

        // ------------------------------------------------------------------ runtime state
        private PokerEngine _engine;
        private PokerAI[] _ai;
        private AIPersonality[] _personas;
        private PokerAudio _audio;
        private Phase _phase = Phase.Deal;
        private readonly System.Random _uiRng = new System.Random();
        private int _shownBoardCount;
        private int _playerCount = DefaultPlayerCount;
        private int _pendingPlayerCount = DefaultPlayerCount;
        private bool _heroIsBot;
        private bool _pendingHeroIsBot;

        public PokerEngine Engine => _engine;
        public string PhaseName => _phase.ToString();
        public bool HeroIsBot => _heroIsBot;

        // ------------------------------------------------------------------ UI references
        private Canvas _canvas;
        private RectTransform _tableRoot;
        private RectTransform _hudRoot;
        private RectTransform _actionBar;
        private RectTransform _seatsRoot;
        private readonly SeatView[] _seats = new SeatView[MaxPlayers];
        private readonly SeatLayout[] _layouts = new SeatLayout[MaxPlayers];
        private readonly CardView[] _boardCards = new CardView[5];
        private readonly Image[] _boardSlots = new Image[5];

        private RectTransform _potRoot;
        private Image _potBg;
        private Image _potStroke;
        private Image _potChip;
        private RectTransform _potChipRt;
        private Text _potText;
        private RectTransform _potTextRt;

        private RectTransform _bannerRoot;
        private Image _bannerBg;
        private Image _bannerStroke;
        private Text _bannerText;
        private float _bannerAnim = 1f;

        private Text _handText;
        private Button _helpButton;
        private Button _soundButton;
        private Text _soundLabel;
        private Button _newGameButton;

        private Button _foldButton;
        private Button _callButton;
        private Button _raiseButton;
        private Text _foldLabel;
        private Text _callLabel;
        private Text _raiseLabel;

        private Button _nextHandButton;
        private Text _nextHandLabel;

        private RectTransform _raisePanel;
        private Slider _raiseSlider;
        private Text _raiseCaptionText;
        private Text _raiseAmountText;
        private bool _raiseIsBet;
        private Button _confirmRaiseButton;
        private Text _confirmRaiseLabel;
        private Text _presetMinLabel;
        private Text _presetHalfLabel;
        private Text _presetPotLabel;
        private Text _presetAllInLabel;
        private int _raiseMin;
        private int _raiseMax;
        private int _raiseTarget;
        private int _presetMin;
        private int _presetHalf;
        private int _presetPot;
        private int _presetAllIn;
        private bool _updatingSlider;
        private float _raisePanelAnim = 1f;

        private RectTransform _modalShade;
        private RectTransform _helpModal;
        private RectTransform _newGameModal;
        private Text _newGameCountText;
        private Text _newGameHintText;
        private Button _countMinusButton;
        private Button _countPlusButton;
        private Button _heroHumanButton;
        private Button _heroBotButton;
        private Text _heroHumanLabel;
        private Text _heroBotLabel;
        private Text _newGameModeHintText;
        private bool _helpOpen;
        private bool _newGameOpen;

        // ------------------------------------------------------------------ lifecycle
        private void Awake()
        {
            _personas = CreatePersonas();
            BuildUI();
            _audio = PokerAudio.Create(transform);
            StartNewGame();
        }

        private static AIPersonality[] CreatePersonas()
        {
            return new[]
            {
                new AIPersonality("You", "Y", 0.50f, 0.50f, 0.00f),
                new AIPersonality("Maya", "M", 0.66f, 0.40f, 0.08f),
                new AIPersonality("Viktor", "V", 0.52f, 0.78f, 0.24f),
                new AIPersonality("Nova", "N", 0.30f, 0.54f, 0.36f),
                new AIPersonality("Ezra", "E", 0.70f, 0.36f, 0.05f),
                new AIPersonality("Ivy", "I", 0.46f, 0.52f, 0.20f),
                new AIPersonality("Dante", "D", 0.38f, 0.86f, 0.30f),
                new AIPersonality("Sage", "S", 0.62f, 0.42f, 0.10f),
                new AIPersonality("Rex", "R", 0.48f, 0.68f, 0.28f),
                new AIPersonality("Luna", "L", 0.32f, 0.56f, 0.38f)
            };
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_bannerRoot != null && _bannerRoot.gameObject.activeSelf && _bannerAnim < 1f)
            {
                _bannerAnim = Mathf.Min(1f, _bannerAnim + dt / 0.26f);
                float e = 1f - Mathf.Pow(1f - _bannerAnim, 3f);
                float overshoot = 1f + 0.05f * Mathf.Sin(_bannerAnim * Mathf.PI);
                float s = Mathf.LerpUnclamped(0.84f, 1f, e) * overshoot;
                _bannerRoot.localScale = new Vector3(s, s, 1f);
            }

            if (_raisePanel != null && _raisePanel.gameObject.activeSelf && _raisePanelAnim < 1f)
            {
                _raisePanelAnim = Mathf.Min(1f, _raisePanelAnim + dt / 0.16f);
                float e = 1f - Mathf.Pow(1f - _raisePanelAnim, 3f);
                _raisePanel.localScale = new Vector3(Mathf.LerpUnclamped(0.96f, 1f, e), Mathf.LerpUnclamped(0.86f, 1f, e), 1f);
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    if (_helpOpen || _newGameOpen) OnModalCloseClicked();
                    else if (_phase == Phase.RaiseSelect) OnCancelRaise();
                }

                bool enter = Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame;
                if (enter && !_helpOpen && !_newGameOpen)
                {
                    if (_phase == Phase.HandOver || _phase == Phase.GameOver) OnNextHandOrRestart();
                    else if (_phase == Phase.RaiseSelect) OnConfirmRaise();
                }
            }
        }

        private static WaitForSecondsRealtime WaitReal(float seconds)
        {
            return new WaitForSecondsRealtime(seconds);
        }

        private bool ModalOpen => _helpOpen || _newGameOpen;

        // ------------------------------------------------------------------ game flow
        private void StartNewGame(int? playerCount = null)
        {
            StopAllCoroutines();
            CloseModalsInternal();
            HideRaisePanel();

            if (playerCount.HasValue) _playerCount = Mathf.Clamp(playerCount.Value, MinPlayers, MaxPlayers);
            _pendingPlayerCount = _playerCount;
            _pendingHeroIsBot = _heroIsBot;

            string[] names = new string[_playerCount];
            Array.Copy(PlayerNames, names, _playerCount);

            _engine = new PokerEngine(names, HumanIndex, StartingStack, SmallBlind, BigBlind);
            _ai = new PokerAI[MaxPlayers];
            for (int i = 0; i < _playerCount; i++)
            {
                // In AI bot mode the main seat is driven by the same AI as the opponents.
                if (i == HumanIndex && !_heroIsBot) continue;
                _ai[i] = new PokerAI(_personas[i], Environment.TickCount + i * 7919 + 17);
            }

            BuildSeatsForCount(_playerCount);
            StartNextHand();
        }

        private void BuildSeatsForCount(int count)
        {
            if (_seatsRoot != null)
            {
                for (int i = _seatsRoot.childCount - 1; i >= 0; i--)
                {
                    Transform child = _seatsRoot.GetChild(i);
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            for (int i = 0; i < _seats.Length; i++)
            {
                _seats[i] = null;
                _layouts[i] = null;
            }

            SeatLayout[] layouts = BuildSeatLayouts(count);
            for (int i = 0; i < count; i++)
            {
                _layouts[i] = layouts[i];
                _seats[i] = SeatView.Create(_seatsRoot, "Seat" + i, i, layouts[i], SeatColors[i], SeatColors[i] * 0.6f);
                string seatName = i == HumanIndex && _heroIsBot ? "You (Bot)" : PlayerNames[i];
                _seats[i].SetIdentity(seatName, PlayerInitials[i], SeatColors[i]);
            }
        }

        private void StartNextHand()
        {
            if (!_engine.StartHand())
            {
                SetPhase(Phase.GameOver);
                return;
            }

            _shownBoardCount = 0;
            _bannerRoot.gameObject.SetActive(false);
            _potRoot.gameObject.SetActive(true);

            for (int i = 0; i < 5; i++)
            {
                _boardCards[i].ShowBackImmediate();
                _boardCards[i].gameObject.SetActive(false);
            }

            ClearHighlights();
            for (int i = 0; i < _engine.PlayerCount; i++) _seats[i].ClearAction();

            SetPhase(Phase.Deal);
            RefreshHandInfo();
            RefreshPot();
            StartCoroutine(DealRoutine());
        }

        private void RefreshHandInfo()
        {
            _handText.text = "HAND " + Mathf.Max(1, _engine.HandNumber) + "   •   BLINDS $" + SmallBlind + " / $" + BigBlind;
        }

        private IEnumerator DealRoutine()
        {
            Vector2 origin = new Vector2(640f, 392f);

            int activeCount = 0;
            foreach (PlayerState p in _engine.Players)
            {
                if (p.InHand) activeCount++;
            }

            var order = new List<int>(activeCount);
            int c = _engine.DealerIndex;
            for (int k = 0; k < activeCount; k++)
            {
                c = NextInHandSeat(c);
                order.Add(c);
            }

            float pitch = 0.90f;
            float dealStep = _engine.PlayerCount >= 8 ? 0.07f : 0.085f;
            for (int round = 0; round < 2; round++)
            {
                for (int k = 0; k < order.Count; k++)
                {
                    int seatIdx = order[k];
                    CardView cv = _seats[seatIdx].Cards[round];
                    Vector2 home = _layouts[seatIdx].PlateCenter + _layouts[seatIdx].CardOffsets[round];
                    cv.gameObject.SetActive(true);
                    cv.ShowBackImmediate();
                    cv.AnimateInBack(origin - home, 0.30f);
                    _audio.Play("deal", 0.60f, pitch);
                    pitch += 0.022f;
                    if (pitch > 1.10f) pitch = 0.90f;
                    yield return WaitReal(dealStep);
                }
            }

            yield return WaitReal(0.20f);

            // Flip the human's hole cards face up (unless they are already out of chips,
            // or the seat is AI-controlled and should stay hidden until showdown).
            PlayerState hero = _engine.HumanPlayer;
            if (hero.InHand && !_heroIsBot)
            {
                for (int k = 0; k < 2; k++)
                {
                    _seats[HumanIndex].Cards[k].FlipToFace(hero.HoleCards[k], 0.34f);
                    _audio.Play("flip", 0.72f, 1.0f + 0.05f * k);
                    yield return WaitReal(0.11f);
                }
            }

            yield return WaitReal(0.30f);
            BeginActorTurn();
        }

        private int NextInHandSeat(int from)
        {
            int n = _engine.PlayerCount;
            for (int off = 1; off <= n; off++)
            {
                int idx = ((from + off) % n + n) % n;
                if (_engine.Players[idx].InHand) return idx;
            }

            return from;
        }

        private void BeginActorTurn()
        {
            if (_engine.Street == Street.Complete)
            {
                StartCoroutine(HandCompleteRoutine());
                return;
            }

            int actor = _engine.ActingIndex;
            if (actor < 0)
            {
                StartCoroutine(HandCompleteRoutine());
                return;
            }

            if (actor == HumanIndex && !_heroIsBot)
            {
                SetPhase(Phase.HeroTurn);
                _audio.Play("click", 0.42f, 1.3f);
            }
            else
            {
                SetPhase(Phase.AITurn);
                StartCoroutine(AITurnRoutine(actor));
            }
        }

        private IEnumerator AITurnRoutine(int actor)
        {
            SeatView seat = _seats[actor];
            seat.ShowThinking();

            // Large tables need more actions per street, so opponents think a little faster.
            float pace = _engine.PlayerCount >= 8 ? 0.68f : (_engine.PlayerCount >= 6 ? 0.84f : 1f);
            float think = (0.62f + 0.40f * (float)_uiRng.NextDouble() + _ai[actor].Persona.Aggression * 0.18f) * pace;
            yield return WaitReal(think);

            while (ModalOpen) yield return null;

            if (_phase != Phase.AITurn || _engine.ActingIndex != actor)
            {
                yield break;
            }

            PlayerAction action = _ai[actor].Decide(_engine, actor);
            if (!_engine.ApplyAction(action))
            {
                // Safety net: never leave the table stuck on an illegal AI choice.
                int toCall = _engine.GetToCall(actor);
                action = toCall > 0 ? PlayerAction.Call() : PlayerAction.Check();
                if (!_engine.ApplyAction(action))
                {
                    _engine.ApplyAction(PlayerAction.Fold());
                }
            }

            PlayerState p = _engine.Players[actor];
            string last = p.LastAction;
            _seats[actor].ShowAction(last, ToneForAction(last));
            PlayActionSound(last);
            RefreshSeats();
            RefreshPot();

            yield return WaitReal(0.38f);
            yield return ContinueAfterTurnRoutine();
        }

        private IEnumerator HeroAftermathRoutine()
        {
            yield return WaitReal(0.28f);
            yield return ContinueAfterTurnRoutine();
        }

        /// <summary>Called after any action has been applied, once its bubble has been shown.</summary>
        private IEnumerator ContinueAfterTurnRoutine()
        {
            if (_engine.Street == Street.Complete)
            {
                yield return WaitReal(0.36f);
                yield return HandCompleteRoutine();
                yield break;
            }

            if (_engine.BoardCount > _shownBoardCount)
            {
                ClearAllBubbles();
                RefreshSeats();
                RefreshPot();
                yield return RevealNewBoardRoutine();
                yield return WaitReal(0.26f);
            }

            BeginActorTurn();
        }

        private IEnumerator RevealNewBoardRoutine()
        {
            for (int i = _shownBoardCount; i < _engine.BoardCount; i++)
            {
                CardView cv = _boardCards[i];
                cv.gameObject.SetActive(true);
                cv.ShowBackImmediate();
                cv.FlipToFace(_engine.Board[i], 0.42f, new Vector2(0f, 80f));
                _shownBoardCount = i + 1;
                _audio.Play("flip", 0.80f, 0.94f + 0.035f * i);
                yield return WaitReal(0.27f);
            }

            RefreshPot();
        }

        private IEnumerator HandCompleteRoutine()
        {
            HandResult result = _engine.LastResult;
            if (result == null)
            {
                SetPhase(Phase.HandOver);
                yield break;
            }

            ClearAllBubbles();
            SetPhase(Phase.Showdown);

            // Reveal any community cards that were dealt during an all-in run-out.
            if (_engine.BoardCount > _shownBoardCount)
            {
                yield return RevealNewBoardRoutine();
                yield return WaitReal(0.22f);
            }

            if (result.WentToShowdown)
            {
                float delay = 0f;
                bool anyFlip = false;
                float flipStep = _engine.PlayerCount > 5 ? 0.10f : 0.17f;

                for (int i = 0; i < _engine.PlayerCount; i++)
                {
                    PlayerState p = _engine.Players[i];
                    if ((i != HumanIndex || _heroIsBot) && p.InHand && !p.Folded)
                    {
                        for (int k = 0; k < 2; k++)
                        {
                            _seats[i].Cards[k].FlipToFace(p.HoleCards[k], 0.36f, Vector2.zero, delay);
                            delay += flipStep;
                            anyFlip = true;
                        }
                    }

                    if (p.InHand && !p.Folded && p.ShowdownHand.HasValue)
                    {
                        _seats[i].ShowAction(ShortHandLabel(p.ShowdownHand.Value.Category), ActionTone.Neutral);
                    }
                }

                if (anyFlip)
                {
                    _audio.Play("flip", 0.74f, 1.0f);
                    yield return WaitReal(delay + 0.42f);
                }

                ApplyShowdownHighlights(result);
                yield return WaitReal(0.22f);
            }

            _potRoot.gameObject.SetActive(false);
            ShowBanner(ComposeResultText(result), result.WonByPlayer[HumanIndex] > 0);
            if (result.WonByPlayer[HumanIndex] > 0) _audio.Play("win", 0.85f);
            else if (result.WentToShowdown) _audio.Play("lose", 0.60f);
            else _audio.Play("chip", 0.80f);

            RefreshSeats();
            RefreshPot();
            yield return WaitReal(0.42f);

            PlayerState human = _engine.HumanPlayer;
            if (human.Stack <= 0)
            {
                yield return WaitReal(0.85f);
                ShowBanner(_heroIsBot ? "GAME OVER   •   YOUR BOT IS OUT OF CHIPS" : "GAME OVER   •   YOU'RE OUT OF CHIPS", false);
                SetPhase(Phase.GameOver);
            }
            else if (_engine.TableHasWinner)
            {
                yield return WaitReal(0.85f);
                ShowBanner((_heroIsBot ? "YOUR BOT WINS THE TABLE!" : "YOU WIN THE TABLE!") + "   •   $" + human.Stack.ToString("N0"), true);
                SetPhase(Phase.GameOver);
            }
            else
            {
                SetPhase(Phase.HandOver);
                if (_heroIsBot) StartCoroutine(AutoNextHandRoutine());
            }
        }

        /// <summary>Keeps an AI-controlled main seat playing hand after hand without input.</summary>
        private IEnumerator AutoNextHandRoutine()
        {
            yield return WaitReal(1.7f);
            while (ModalOpen) yield return null;
            if (_phase == Phase.HandOver && _heroIsBot) StartNextHand();
        }

        // ------------------------------------------------------------------ result helpers
        private string DisplayName(int index)
        {
            if (index == HumanIndex && _heroIsBot) return "YOUR BOT";
            return PlayerNames[index].ToUpperInvariant();
        }

        private string ComposeResultText(HandResult result)
        {
            var sb = new StringBuilder();
            foreach (PotAward award in result.Awards)
            {
                if (sb.Length > 0) sb.Append("   •   ");
                if (award.Winners.Count == 1)
                {
                    int winner = award.Winners[0];
                    bool secondPerson = winner == HumanIndex && !_heroIsBot;
                    sb.Append(DisplayName(winner)).Append(secondPerson ? " WIN  $" : " WINS  $").Append(award.Amount.ToString("N0"));
                }
                else
                {
                    // Short joined list for two or three winners; big multiway splits are
                    // abbreviated so the result banner stays on one readable line.
                    if (award.Winners.Count <= 3)
                    {
                        for (int i = 0; i < award.Winners.Count; i++)
                        {
                            if (i > 0) sb.Append(i == award.Winners.Count - 1 ? " & " : ", ");
                            sb.Append(DisplayName(award.Winners[i]));
                        }
                    }
                    else
                    {
                        var ordered = new List<int>(award.Winners.Count);
                        if (award.Winners.Contains(HumanIndex)) ordered.Add(HumanIndex);
                        foreach (int w in award.Winners)
                        {
                            if (!ordered.Contains(w)) ordered.Add(w);
                        }

                        sb.Append(DisplayName(ordered[0])).Append(", ").Append(DisplayName(ordered[1]))
                            .Append(" & ").Append(ordered.Count - 2).Append(" OTHERS");
                    }

                    sb.Append(" SPLIT  $").Append(award.Amount.ToString("N0"));
                }

                if (!award.Uncontested && !string.IsNullOrEmpty(award.HandName) && result.Awards.Count == 1)
                {
                    sb.Append("   •   ").Append(award.HandName.ToUpperInvariant());
                }
            }

            return sb.ToString();
        }

        private static string ShortHandLabel(HandCategory category)
        {
            switch (category)
            {
                case HandCategory.StraightFlush: return "STRAIGHT FLUSH";
                case HandCategory.FourOfAKind: return "FOUR OF A KIND";
                case HandCategory.FullHouse: return "FULL HOUSE";
                case HandCategory.Flush: return "FLUSH";
                case HandCategory.Straight: return "STRAIGHT";
                case HandCategory.ThreeOfAKind: return "THREE OF A KIND";
                case HandCategory.TwoPair: return "TWO PAIR";
                case HandCategory.Pair: return "PAIR";
                default: return "HIGH CARD";
            }
        }

        private static ActionTone ToneForAction(string last)
        {
            if (string.IsNullOrEmpty(last)) return ActionTone.Neutral;
            if (last.StartsWith("FOLD")) return ActionTone.Fold;
            if (last.StartsWith("CHECK") || last.StartsWith("CALL")) return ActionTone.Passive;
            if (last.StartsWith("BET") || last.StartsWith("RAISE") || last.StartsWith("ALL IN")) return ActionTone.Aggressive;
            return ActionTone.Neutral;
        }

        private void PlayActionSound(string last)
        {
            if (string.IsNullOrEmpty(last)) return;
            if (last.StartsWith("FOLD")) _audio.Play("fold", 0.80f);
            else if (last.StartsWith("CHECK")) _audio.Play("check", 0.85f);
            else if (last.StartsWith("CALL")) _audio.Play("chip", 0.90f);
            else if (last.StartsWith("ALL IN"))
            {
                _audio.Play("chips", 0.90f);
                _audio.Play("allin", 0.55f);
            }
            else _audio.Play("chips", 0.90f);
        }

        // ------------------------------------------------------------------ refresh helpers
        private void SetPhase(Phase phase)
        {
            _phase = phase;
            RefreshSeats();
            RefreshPot();
            RefreshActionBar();
        }

        private void RefreshSeats()
        {
            if (_engine == null) return;
            bool highlight = _phase == Phase.HeroTurn || _phase == Phase.RaiseSelect || _phase == Phase.AITurn;
            bool handActive = _engine.HandInProgress;
            bool showCards = _phase != Phase.Deal;

            for (int i = 0; i < _engine.PlayerCount; i++)
            {
                PlayerState p = _engine.Players[i];
                bool isActing = highlight && handActive && _engine.ActingIndex == i;
                bool isDealer = handActive && _engine.DealerIndex == i;
                _seats[i].Refresh(p, isActing, isDealer, showCards, handActive);
            }
        }

        private void RefreshPot()
        {
            if (_engine == null || _potText == null) return;
            // The engine resolves an all-in run-out before the board finishes revealing,
            // so keep showing the awarded pot while the remaining cards are turned over.
            int potValue = _engine.TotalPot;
            if (potValue <= 0 && _engine.LastResult != null) potValue = _engine.LastResult.TotalPot;
            _potText.text = "POT   $" + potValue.ToString("N0");
            float w = Mathf.Max(48f, _potText.preferredWidth);
            float pillW = 31f + w + 16f;
            _potRoot.sizeDelta = new Vector2(pillW, 38f);
            _potChipRt.anchoredPosition = new Vector2(17f, 19f);
            _potChipRt.sizeDelta = new Vector2(22f, 22f);
            _potTextRt.anchoredPosition = new Vector2(31f + w * 0.5f, 19.5f);
            _potTextRt.sizeDelta = new Vector2(w, 24f);
        }

        private void RefreshActionBar()
        {
            if (_actionBar == null) return;

            bool heroTurn = _phase == Phase.HeroTurn;
            _actionBar.gameObject.SetActive(heroTurn);

            // AI bot mode auto-deals the next hand, so only Game Over needs a manual button.
            bool nextVisible = _phase == Phase.GameOver || (_phase == Phase.HandOver && !_heroIsBot);
            if (_nextHandButton.gameObject.activeSelf != nextVisible) _nextHandButton.gameObject.SetActive(nextVisible);
            if (nextVisible)
            {
                _nextHandLabel.text = _phase == Phase.HandOver ? "NEXT HAND" : "PLAY AGAIN";
            }

            if (!heroTurn || _engine == null) return;

            PlayerState hero = _engine.HumanPlayer;
            int toCall = _engine.GetToCall(HumanIndex);

            _foldLabel.text = "FOLD";
            if (toCall <= 0) _callLabel.text = "CHECK";
            else if (toCall >= hero.Stack) _callLabel.text = "ALL IN  $" + hero.Stack.ToString("N0");
            else _callLabel.text = "CALL  $" + toCall.ToString("N0");

            bool canRaise = _engine.CanRaise(HumanIndex);
            _raiseButton.interactable = canRaise;
            _raiseLabel.text = _engine.CurrentBet == 0 ? "BET" : "RAISE";
        }

        private void ClearAllBubbles()
        {
            if (_engine == null) return;
            for (int i = 0; i < _engine.PlayerCount; i++) _seats[i].ClearAction();
        }

        private void ShowBanner(string text, bool heroWon)
        {
            _bannerRoot.gameObject.SetActive(true);
            _bannerText.resizeTextForBestFit = false;
            _bannerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _bannerText.text = text;

            // Keep the banner in the clear channel between the side seats on crowded tables.
            int players = _engine != null ? _engine.PlayerCount : DefaultPlayerCount;
            float maxWidth = players >= 10 ? 540f : (players == 9 ? 700f : 760f);
            int fontSize = 16;
            float width = 220f;
            for (; fontSize >= 10; fontSize--)
            {
                _bannerText.fontSize = fontSize;
                float preferred = _bannerText.preferredWidth;
                width = Mathf.Clamp(preferred + 64f, 220f, maxWidth);
                if (preferred + 64f <= maxWidth) break;
            }

            if (fontSize < 10)
            {
                fontSize = 10;
                _bannerText.fontSize = fontSize;
                width = maxWidth;
            }

            _bannerBg.color = heroWon ? UISprites.Hex(0x10281F, 0.985f) : UISprites.Hex(0x081813, 0.97f);
            _bannerStroke.color = heroWon ? UISprites.Hex(0xF7D794, 0.95f) : UISprites.Hex(0xE6B95E, 0.55f);
            _bannerText.color = heroWon ? UISprites.Hex(0xFFE7AE) : UISprites.Hex(0xF0E4CC);

            _bannerRoot.sizeDelta = new Vector2(width, 38f);
            _bannerAnim = 0f;
            _bannerRoot.localScale = new Vector3(0.84f, 0.84f, 1f);
        }

        private void ClearHighlights()
        {
            for (int i = 0; i < _seats.Length; i++)
            {
                if (_seats[i] == null) continue;
                for (int k = 0; k < 2; k++)
                {
                    if (_seats[i].Cards[k] != null) _seats[i].Cards[k].SetHighlight(false);
                }
            }

            for (int i = 0; i < 5; i++)
            {
                if (_boardCards[i] != null) _boardCards[i].SetHighlight(false);
            }
        }

        private void ApplyShowdownHighlights(HandResult result)
        {
            ClearHighlights();
            bool[] boardHigh = new bool[5];

            for (int i = 0; i < _engine.PlayerCount; i++)
            {
                PlayerState p = _engine.Players[i];
                if (!p.InHand || p.Folded || !p.ShowdownHand.HasValue) continue;
                if (result.WonByPlayer[i] <= 0) continue;

                int[] idx = p.ShowdownHand.Value.BestIndices;
                for (int k = 0; k < 2; k++)
                {
                    if (Array.IndexOf(idx, k) >= 0) _seats[i].Cards[k].SetHighlight(true);
                }

                for (int b = 0; b < 5; b++)
                {
                    if (Array.IndexOf(idx, b + 2) >= 0) boardHigh[b] = true;
                }
            }

            for (int b = 0; b < 5; b++)
            {
                if (boardHigh[b] && _boardCards[b].gameObject.activeSelf) _boardCards[b].SetHighlight(true);
            }
        }
    }
}
