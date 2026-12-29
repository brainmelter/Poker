using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VelvetAce
{
    public enum ActionTone
    {
        Fold,
        Passive,
        Aggressive,
        Thinking,
        Neutral
    }

    /// <summary>Screen-space layout data for one seat around the table.</summary>
    public sealed class SeatLayout
    {
        public Vector2 PlateCenter;
        public Vector2 PlateSize;
        public Vector2 CardSize;
        /// <summary>Hole card centers relative to the plate center.</summary>
        public Vector2[] CardOffsets;
        /// <summary>Dealer button center relative to the plate center.</summary>
        public Vector2 DealerOffset;
        /// <summary>Inner edge of the action bubble relative to the plate center.</summary>
        public Vector2 BubbleAnchor;
        /// <summary>Direction the bubble grows from its anchor (zero keeps it centered on the anchor).</summary>
        public Vector2 BubbleDir = Vector2.zero;
        /// <summary>Inner edge of the street-bet pill relative to the plate center.</summary>
        public Vector2 BetAnchor;
        /// <summary>Direction the bet pill grows from its anchor (zero keeps it centered on the anchor).</summary>
        public Vector2 BetDir = Vector2.zero;
        public int NameFont = 15;
        public int StackFont = 15;
        public int AvatarSize = 44;
        public int BubbleFont = 12;
        public float BubbleHeight = 28f;
        public int BetFont = 15;
        public float BetHeight = 28f;
        public float ChipSize = 24f;
    }

    /// <summary>
    /// Player plate (avatar, name, stack), hole cards, dealer button, current bet
    /// and action bubble for a single seat.
    /// </summary>
    public sealed class SeatView : MonoBehaviour
    {
        private SeatLayout _layout;
        private float _ox;
        private float _oy;
        private RectTransform _root;
        private RectTransform _plateRoot;
        private CanvasGroup _plateGroup;
        private Image _turnGlow;
        private Image _plateStroke;
        private Text _nameText;
        private Text _stackText;
        private Image _avatarImage;
        private Image _avatarRing;

        private RectTransform _dealerRoot;
        private RectTransform _betRoot;
        private Image _betChip;
        private Text _betText;
        private RectTransform _bubbleRoot;
        private Image _bubbleBg;
        private Image _bubbleStroke;
        private Text _bubbleText;

        private readonly CardView[] _cards = new CardView[2];
        private readonly Image[] _avatarDecor = new Image[4];

        private Color _strokeIdle = new Color(0.96f, 0.92f, 0.82f, 0.2f);
        private Color _bubbleStrokeColor = new Color(1f, 1f, 1f, 0.25f);

        private bool _activeTurn;
        private bool _thinking;
        private string _bubbleBaseText = string.Empty;

        public int Index { get; private set; }
        public IReadOnlyList<CardView> Cards => _cards;

        public static SeatView Create(Transform canvas, string name, int index, SeatLayout layout, Color themeColor, Color themeDark)
        {
            RectTransform rt = UIFactory.Container(canvas, name, layout.PlateCenter.x, layout.PlateCenter.y, layout.PlateSize.x, layout.PlateSize.y);
            var view = rt.gameObject.AddComponent<SeatView>();
            view.Build(index, layout, themeColor, themeDark);
            return view;
        }

        private void Build(int index, SeatLayout layout, Color themeColor, Color themeDark)
        {
            Index = index;
            _layout = layout;
            _root = (RectTransform)transform;

            float pw = layout.PlateSize.x;
            float ph = layout.PlateSize.y;
            float ox = pw * 0.5f;
            float oy = ph * 0.5f;
            _ox = ox;
            _oy = oy;
            int radius = 17;

            // Turn glow sits behind the plate and above its drop shadow.
            _turnGlow = UIFactory.Img(_root, "TurnGlow", UISprites.Rounded(radius + 4), new Color(1f, 0.85f, 0.5f, 0f), Image.Type.Sliced);
            ((RectTransform)_turnGlow.transform).StretchFill(-4f);

            // Plate container (dimmed when folded or out of the hand).
            _plateRoot = UIFactory.Container(_root, "Plate", ox, oy, pw, ph);
            _plateGroup = _plateRoot.gameObject.AddComponent<CanvasGroup>();
            UIFactory.AddShadow(_plateRoot, radius, 10, 0.46f, 0f, -5f);

            UIFactory.Fill(_plateRoot, "PlateBg", UISprites.Rounded(radius), new Color(0.045f, 0.105f, 0.092f, 0.96f), true);
            _plateStroke = UIFactory.Fill(_plateRoot, "PlateEdge", UISprites.RoundedStroke(radius, 1.6f), _strokeIdle);

            float avatarSize = Mathf.Min(layout.AvatarSize, ph - 10f);
            float avatarX = 10f + avatarSize * 0.5f;
            float avatarY = ph * 0.5f + 1f;

            // Avatar: tinted disc, dark ring, initial.
            var avatarHalo = UIFactory.Img(_plateRoot, "AvatarHalo", UISprites.Circle(128), new Color(0.02f, 0.05f, 0.04f, 0.55f));
            ((RectTransform)avatarHalo.transform).At(avatarX, avatarY, avatarSize + 6f, avatarSize + 6f);

            _avatarImage = UIFactory.Img(_plateRoot, "Avatar", UISprites.Circle(128), Color.white);
            ((RectTransform)_avatarImage.transform).At(avatarX, avatarY, avatarSize, avatarSize);

            // Two-tone avatar: a radial-looking gradient is approximated by stacking a lighter disc offset up-left.
            Image avHi = UIFactory.Img(_plateRoot, "AvatarHi", UISprites.Circle(128), new Color(1f, 1f, 1f, 0.16f));
            ((RectTransform)avHi.transform).At(avatarX - avatarSize * 0.10f, avatarY + avatarSize * 0.12f, avatarSize * 0.66f, avatarSize * 0.66f);

            _avatarRing = UIFactory.Img(_plateRoot, "AvatarRing", UISprites.Ring(128, 5f), new Color(1f, 0.94f, 0.82f, 0.42f));
            ((RectTransform)_avatarRing.transform).At(avatarX, avatarY, avatarSize + 2f, avatarSize + 2f);

            Text initial = UIFactory.Label(_plateRoot, "Initial", "?", Mathf.RoundToInt(avatarSize * 0.46f), new Color(1f, 0.96f, 0.88f, 0.96f),
                TextAnchor.MiddleCenter, avatarX, avatarY + 0.5f, avatarSize, avatarSize, FontStyle.Bold);
            initial.name = "Initial";
            var initialShadow = initial.gameObject.AddComponent<Shadow>();
            initialShadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
            initialShadow.effectDistance = new Vector2(0f, -1.2f);

            float textLeft = 10f + avatarSize + 9f;
            float textWidth = pw - textLeft - 10f;
            float textCenterX = textLeft + textWidth * 0.5f;

            _nameText = UIFactory.Label(_plateRoot, "Name", "PLAYER", layout.NameFont, UISprites.Hex(0xF4E9D4),
                TextAnchor.MiddleLeft, textCenterX, ph * 0.5f + 10f, textWidth, layout.NameFont + 6f, FontStyle.Bold);
            _nameText.horizontalOverflow = HorizontalWrapMode.Wrap;

            _stackText = UIFactory.Label(_plateRoot, "Stack", "$1,000", layout.StackFont, UISprites.Hex(0xF0C777),
                TextAnchor.MiddleLeft, textCenterX, ph * 0.5f - 10f, textWidth, layout.StackFont + 6f, FontStyle.Bold);

            // ---- dealer button ----
            _dealerRoot = UIFactory.Container(_root, "DealerButton", ox + layout.DealerOffset.x, oy + layout.DealerOffset.y, 28f, 28f);
            var dShadow = UIFactory.Img(_dealerRoot, "DealerShadow", UISprites.Circle(128), new Color(0f, 0f, 0f, 0.38f));
            ((RectTransform)dShadow.transform).At(14f, 12.2f, 28f, 28f);
            var dMain = UIFactory.Img(_dealerRoot, "DealerDisc", UISprites.Circle(128), UISprites.Hex(0xF2E4C5));
            ((RectTransform)dMain.transform).At(14f, 14.2f, 26f, 26f);
            var dRim = UIFactory.Img(_dealerRoot, "DealerRim", UISprites.Ring(128, 7f), UISprites.Hex(0x9B6B2E, 0.9f));
            ((RectTransform)dRim.transform).At(14f, 14.2f, 26f, 26f);
            UIFactory.Label(_dealerRoot, "DealerText", "D", 14, UISprites.Hex(0x2B1A0C), TextAnchor.MiddleCenter, 14f, 14.8f, 26f, 26f, FontStyle.Bold);
            _dealerRoot.SetAsLastSibling();
            _dealerRoot.gameObject.SetActive(false);

            // ---- hole cards ----
            RectTransform cardsLayer = UIFactory.Container(_root, "Cards", ox, oy, pw, ph);
            float cw = layout.CardSize.x;
            float ch = layout.CardSize.y;
            for (int i = 0; i < 2; i++)
            {
                Vector2 off = layout.CardOffsets[i];
                _cards[i] = CardView.Create(cardsLayer, "Card" + i, ox + off.x, oy + off.y, cw, ch);
            }

            // ---- current street bet ----
            float chip = layout.ChipSize;
            _betRoot = UIFactory.Container(_root, "Bet", ox, oy, 104f, layout.BetHeight);
            _betChip = UIFactory.Img(_betRoot, "BetChip", UISprites.Chip("red", UISprites.Hex(0xC54852), UISprites.Hex(0xF3E3C8), UISprites.Hex(0x79202A)), Color.white);
            ((RectTransform)_betChip.transform).At(6f + chip * 0.5f, layout.BetHeight * 0.5f, chip, chip);
            _betText = UIFactory.Label(_betRoot, "BetText", "$20", layout.BetFont, UISprites.Hex(0xF7ECD5), TextAnchor.MiddleLeft,
                6f + chip + 4f, layout.BetHeight * 0.5f + 0.5f, 76f, layout.BetHeight - 2f, FontStyle.Bold, true);
            _betText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _betRoot.gameObject.SetActive(false);

            // ---- action bubble ----
            _bubbleRoot = UIFactory.Container(_root, "ActionBubble", ox, oy, 80f, layout.BubbleHeight);
            _bubbleBg = UIFactory.Fill(_bubbleRoot, "BubbleBg", UISprites.Rounded(12), UISprites.Hex(0x0F3B37, 0.96f), true);
            _bubbleStroke = UIFactory.Fill(_bubbleRoot, "BubbleEdge", UISprites.RoundedStroke(12, 1.5f), _bubbleStrokeColor);
            _bubbleText = UIFactory.FillText(_bubbleRoot, "BubbleText", "CHECK", layout.BubbleFont, UISprites.Hex(0xD6EFE7), TextAnchor.MiddleCenter, FontStyle.Bold, 4f, 4f, 0f, 0f);
            _bubbleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _bubbleText.verticalOverflow = VerticalWrapMode.Overflow;
            _bubbleRoot.gameObject.SetActive(false);

            // Keep the bubble and dealer button drawn on top of cards/bets.
            _bubbleRoot.SetAsLastSibling();
            _dealerRoot.SetAsLastSibling();
        }

        public void SetIdentity(string displayName, string initial, Color themeColor)
        {
            _nameText.text = displayName.ToUpperInvariant();
            _avatarImage.color = themeColor;
            // Slight darker rim gives the avatar a little depth.
            if (_avatarRing != null) _avatarRing.color = new Color(1f, 0.94f, 0.82f, 0.42f);
            Text init = _plateRoot.Find("Initial").GetComponent<Text>();
            init.text = initial;
        }

        public void Refresh(PlayerState p, bool isActing, bool isDealer, bool showCards = true, bool handActive = true)
        {
            if (p.Stack == 0)
            {
                if (!p.InHand || !handActive)
                {
                    _stackText.text = "BUSTED";
                    _stackText.color = UISprites.Hex(0x93A39B, 0.85f);
                }
                else
                {
                    _stackText.text = "ALL IN";
                    _stackText.color = UISprites.Hex(0xF6D084);
                }
            }
            else
            {
                _stackText.text = "$" + p.Stack.ToString("N0");
                _stackText.color = UISprites.Hex(0xF0C777);
            }

            if (!p.InHand) _plateGroup.alpha = 0.36f;
            else if (p.Folded) _plateGroup.alpha = 0.56f;
            else _plateGroup.alpha = 1f;

            _dealerRoot.gameObject.SetActive(isDealer && p.InHand);

            bool showBet = p.InHand && !p.Folded && p.StreetBet > 0;
            _betRoot.gameObject.SetActive(showBet);
            if (showBet)
            {
                _betText.text = "$" + p.StreetBet.ToString("N0");
                LayoutBet();
            }

            bool cardsVisible = showCards && p.InHand && !p.Folded;
            for (int i = 0; i < _cards.Length; i++)
            {
                if (_cards[i].gameObject.activeSelf != cardsVisible) _cards[i].gameObject.SetActive(cardsVisible);
            }

            SetActiveTurn(isActing && p.InHand && !p.Folded);
        }

        public void PrepareCardsForNewHand(bool showBacks)
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].gameObject.SetActive(showBacks);
                if (showBacks) _cards[i].ShowBackImmediate();
            }
        }

        public void SetActiveTurn(bool active)
        {
            _activeTurn = active;
            if (!active)
            {
                _turnGlow.color = new Color(1f, 0.85f, 0.5f, 0f);
                _plateStroke.color = _strokeIdle;
            }
        }

        public void ShowAction(string text, ActionTone tone)
        {
            _thinking = false;
            if (string.IsNullOrEmpty(text))
            {
                ClearAction();
                return;
            }

            _bubbleBaseText = text.ToUpperInvariant();
            _bubbleText.text = _bubbleBaseText;

            Color bg, fg, edge;
            switch (tone)
            {
                case ActionTone.Fold:
                    bg = UISprites.Hex(0x16211F, 0.96f);
                    fg = UISprites.Hex(0x9FB0A9);
                    edge = UISprites.Hex(0x7A8C85, 0.45f);
                    break;
                case ActionTone.Aggressive:
                    bg = UISprites.Hex(0xE7B962, 0.98f);
                    fg = UISprites.Hex(0x261909);
                    edge = UISprites.Hex(0xFFE4A8, 0.85f);
                    break;
                case ActionTone.Thinking:
                    bg = UISprites.Hex(0x0B1A17, 0.93f);
                    fg = UISprites.Hex(0xC9B78F);
                    edge = UISprites.Hex(0x9C855B, 0.55f);
                    break;
                case ActionTone.Neutral:
                    bg = UISprites.Hex(0x12231F, 0.96f);
                    fg = UISprites.Hex(0xF2E7D2);
                    edge = UISprites.Hex(0xE6B95E, 0.45f);
                    break;
                default:
                    bg = UISprites.Hex(0x0F3B37, 0.97f);
                    fg = UISprites.Hex(0xD8F0E8);
                    edge = UISprites.Hex(0x4E9C91, 0.6f);
                    break;
            }

            _bubbleBg.color = bg;
            _bubbleStroke.color = edge;
            _bubbleText.color = fg;
            LayoutBubble();
            _bubbleRoot.gameObject.SetActive(true);
        }

        public void ShowThinking()
        {
            ShowAction("THINKING", ActionTone.Thinking);
            _thinking = true;
            _bubbleBaseText = "THINKING";
            _bubbleText.text = "THINKING.";
            LayoutBubble();
        }

        public void ClearAction()
        {
            _thinking = false;
            _bubbleRoot.gameObject.SetActive(false);
        }

        private void LayoutBubble()
        {
            float pref = _bubbleText.preferredWidth;
            float width = Mathf.Max(52f, pref + 28f);
            float h = _layout.BubbleHeight;
            _bubbleRoot.sizeDelta = new Vector2(width, h);
            float along = Mathf.Abs(_layout.BubbleDir.x) * width + Mathf.Abs(_layout.BubbleDir.y) * h;
            _bubbleRoot.anchoredPosition = new Vector2(_ox, _oy) + _layout.BubbleAnchor + _layout.BubbleDir * (along * 0.5f);
        }

        private void LayoutBet()
        {
            float textW = Mathf.Max(24f, _betText.preferredWidth);
            float h = _layout.BetHeight;
            float w = 6f + _layout.ChipSize + 4f + textW + 8f;
            _betRoot.sizeDelta = new Vector2(w, h);
            ((RectTransform)_betText.transform).At(6f + _layout.ChipSize + 4f + textW * 0.5f, h * 0.5f + 0.5f, textW, h - 2f);
            float along = Mathf.Abs(_layout.BetDir.x) * w + Mathf.Abs(_layout.BetDir.y) * h;
            _betRoot.anchoredPosition = new Vector2(_ox, _oy) + _layout.BetAnchor + _layout.BetDir * (along * 0.5f);
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            if (_activeTurn)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.4f);
                _turnGlow.color = new Color(1f, 0.83f, 0.48f, 0.2f + 0.34f * pulse);
                _plateStroke.color = Color.Lerp(_strokeIdle, UISprites.Hex(0xF7D794, 0.95f), 0.45f + 0.55f * pulse);
            }

            if (_thinking && _bubbleRoot.gameObject.activeSelf)
            {
                int dots = 1 + (int)(t * 2.4f) % 3;
                string s = _bubbleBaseText + new string('.', dots);
                if (_bubbleText.text != s)
                {
                    _bubbleText.text = s;
                    LayoutBubble();
                }
            }
        }
    }
}
