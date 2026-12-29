using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace VelvetAce
{
    public sealed partial class PokerGame
    {
        private static readonly Color Gold = UISprites.Gold;
        private static readonly Color GoldBright = UISprites.GoldBright;
        private static readonly Color GoldDeep = UISprites.GoldDeep;
        private static readonly Color Cream = UISprites.Cream;
        private static readonly Color CreamDim = UISprites.CreamDim;

        private static readonly Color[] SeatColors =
        {
            UISprites.Hex(0x2E9A74), // You
            UISprites.Hex(0xC85A6B), // Maya
            UISprites.Hex(0x5171C4), // Viktor
            UISprites.Hex(0xCB8F3E)  // Nova
        };

        private static SeatLayout HeroLayout()
        {
            return new SeatLayout
            {
                PlateCenter = new Vector2(640f, 122f),
                PlateSize = new Vector2(256f, 62f),
                CardSize = new Vector2(78f, 108f),
                CardOffsets = new[] { new Vector2(-38f, 92f), new Vector2(38f, 92f) },
                DealerOffset = new Vector2(118f, 18f),
                BubbleOffset = new Vector2(-158f, 92f),
                BetOffset = new Vector2(152f, 92f),
                NameFont = 16,
                StackFont = 15
            };
        }

        private static SeatLayout MayaLayout()
        {
            return new SeatLayout
            {
                PlateCenter = new Vector2(180f, 400f),
                PlateSize = new Vector2(196f, 60f),
                CardSize = new Vector2(64f, 90f),
                CardOffsets = new[] { new Vector2(132f, 0f), new Vector2(198f, 0f) },
                DealerOffset = new Vector2(-88f, 34f),
                BubbleOffset = new Vector2(0f, 54f),
                BetOffset = new Vector2(0f, -52f),
                NameFont = 15,
                StackFont = 14
            };
        }

        private static SeatLayout ViktorLayout()
        {
            return new SeatLayout
            {
                PlateCenter = new Vector2(640f, 592f),
                PlateSize = new Vector2(190f, 60f),
                CardSize = new Vector2(64f, 90f),
                CardOffsets = new[] { new Vector2(-38f, -82f), new Vector2(38f, -82f) },
                DealerOffset = new Vector2(108f, 16f),
                BubbleOffset = new Vector2(-124f, -82f),
                BetOffset = new Vector2(128f, -82f),
                NameFont = 15,
                StackFont = 14
            };
        }

        private static SeatLayout NovaLayput()
        {
            return new SeatLayout
            {
                PlateCenter = new Vector2(1100f, 400f),
                PlateSize = new Vector2(196f, 60f),
                CardSize = new Vector2(64f, 90f),
                CardOffsets = new[] { new Vector2(-196f, 0f), new Vector2(-130f, 0f) },
                DealerOffset = new Vector2(-88f, 34f),
                BubbleOffset = new Vector2(0f, 54f),
                BetOffset = new Vector2(0f, -52f),
                NameFont = 15,
                StackFont = 14
            };
        }

        private void BuildUI()
        {
            // ------------------------------------------------------------------ canvas
            var canvasGo = new GameObject("PokerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            EnsureEventSystem();

            // ------------------------------------------------------------------ backdrop
            Image backdrop = UIFactory.Img(_canvas.transform, "Backdrop", UISprites.Background(), Color.white);
            var backdropRt = (RectTransform)backdrop.transform;
            backdropRt.anchorMin = Vector2.zero;
            backdropRt.anchorMax = Vector2.one;
            backdropRt.pivot = new Vector2(0.5f, 0.5f);
            backdropRt.offsetMin = Vector2.zero;
            backdropRt.offsetMax = Vector2.zero;

            // ------------------------------------------------------------------ table
            _tableRoot = UIFactory.Container(_canvas.transform, "Table", 640f, 377f, 1080f, 540f);
            UIFactory.AddShadow(_tableRoot, 190, 30, 0.55f, 0f, -16f, 4);
            UIFactory.Fill(_tableRoot, "Felt", UISprites.TableFelt(), Color.white, false);

            // Subtle inlaid felt emblem behind the community cards.
            Image emblemRing = UIFactory.Img(_tableRoot, "EmblemRing", UISprites.Ring(256, 4f), new Color(1f, 0.93f, 0.80f, 0.055f));
            emblemRing.rectTransform.At(540f, 254f, 452f, 452f);
            Image emblemRing2 = UIFactory.Img(_tableRoot, "EmblemRingInner", UISprites.Ring(256, 3f), new Color(1f, 0.93f, 0.80f, 0.035f));
            emblemRing2.rectTransform.At(540f, 254f, 396f, 396f);

            // Top gradient sits above the table rail but below all HUD elements.
            Image topFade = UIFactory.Img(_canvas.transform, "TopFade", UISprites.TopFade(), Color.white);
            var fadeRt = (RectTransform)topFade.transform;
            fadeRt.anchorMin = new Vector2(0f, 1f);
            fadeRt.anchorMax = new Vector2(1f, 1f);
            fadeRt.pivot = new Vector2(0.5f, 1f);
            fadeRt.anchoredPosition = Vector2.zero;
            fadeRt.sizeDelta = new Vector2(0f, 118f);

            // ------------------------------------------------------------------ HUD root
            _hudRoot = UIFactory.Stretch("Hud", _canvas.transform);

            BuildBoard();
            BuildPotAndBanner();
            BuildSeats();
            BuildActionBar();
            BuildRaisePanel();
            BuildTopBar();
            BuildModals();
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var module = go.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        // ------------------------------------------------------------------ community board
        private void BuildBoard()
        {
            for (int i = 0; i < 5; i++)
            {
                float x = 640f + (i - 2) * 86f;
                RectTransform slot = UIFactory.Container(_hudRoot, "BoardSlot" + i, x, 362f, 78f, 108f);
                UIFactory.Fill(slot, "SlotFill", UISprites.Rounded(10), new Color(0f, 0f, 0f, 0.20f), true);
                UIFactory.Fill(slot, "SlotEdge", UISprites.RoundedStroke(10, 1.4f), new Color(1f, 0.93f, 0.80f, 0.11f));
                _boardSlots[i] = slot.GetComponentInChildren<Image>();
            }

            for (int i = 0; i < 5; i++)
            {
                float x = 640f + (i - 2) * 86f;
                _boardCards[i] = CardView.Create(_hudRoot, "BoardCard" + i, x, 362f, 78f, 108f);
                _boardCards[i].gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ pot pill and result banner
        private void BuildPotAndBanner()
        {
            _potRoot = UIFactory.Container(_hudRoot, "PotPill", 640f, 446f, 150f, 38f);
            UIFactory.AddShadow(_potRoot, 17, 8, 0.38f, 0f, -4f);
            _potBg = UIFactory.Fill(_potRoot, "PotBg", UISprites.Rounded(17), UISprites.Hex(0x06130F, 0.93f), true);
            _potStroke = UIFactory.Fill(_potRoot, "PotEdge", UISprites.RoundedStroke(17, 1.8f), UISprites.Hex(0xE6B95E, 0.62f));
            _potChip = UIFactory.Img(_potRoot, "PotChip", UISprites.Chip("gold", UISprites.Hex(0xD9A84E), UISprites.Hex(0xF7ECD0), UISprites.Hex(0x7A5420)), Color.white);
            _potChipRt = (RectTransform)_potChip.transform;
            _potText = UIFactory.Label(_potRoot, "PotText", "POT  $0", 14, GoldBright, TextAnchor.MiddleLeft, 40f, 19.5f, 80f, 24f, FontStyle.Bold);
            _potTextRt = (RectTransform)_potText.transform;

            _bannerRoot = UIFactory.Container(_hudRoot, "ResultBanner", 640f, 446f, 300f, 38f);
            UIFactory.AddShadow(_bannerRoot, 16, 10, 0.45f, 0f, -4f);
            _bannerBg = UIFactory.Fill(_bannerRoot, "BannerBg", UISprites.Rounded(16), UISprites.Hex(0x081813, 0.97f), true);
            _bannerStroke = UIFactory.Fill(_bannerRoot, "BannerEdge", UISprites.RoundedStroke(16, 2f), UISprites.Hex(0xE6B95E, 0.6f));
            _bannerText = UIFactory.FillText(_bannerRoot, "BannerText", string.Empty, 15, GoldBright, TextAnchor.MiddleCenter, FontStyle.Bold, 22f, 22f, 0f, 0f);
            UIFactory.AutoFit(_bannerText, 9, 15);
            _bannerRoot.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ seats
        private void BuildSeats()
        {
            SeatLayout[] layouts = { HeroLayout(), MayaLayout(), ViktorLayout(), NovaLayput() };
            for (int i = 0; i < 4; i++)
            {
                _layouts[i] = layouts[i];
                _seats[i] = SeatView.Create(_hudRoot, "Seat" + i, i, layouts[i], SeatColors[i], SeatColors[i] * 0.6f);
                _seats[i].SetIdentity(PlayerNames[i], PlayerInitials[i], SeatColors[i]);
            }
        }

        // ------------------------------------------------------------------ bottom action bar
        private void BuildActionBar()
        {
            _actionBar = UIFactory.Container(_hudRoot, "ActionBar", 640f, 44f, 700f, 60f);

            _foldButton = UIFactory.Button(_actionBar, "FoldButton", 124f, 30f, 190f, 56f, 18,
                UISprites.Hex(0x5B1F26), UISprites.Hex(0xFFE1E3), "FOLD", 19, OnFoldClicked, out _foldLabel,
                UISprites.Hex(0xF08A92, 0.45f));

            _callButton = UIFactory.Button(_actionBar, "CallButton", 340f, 30f, 210f, 56f, 18,
                UISprites.Hex(0x13553F), UISprites.Hex(0xF2FFF9), "CHECK", 19, OnCallClicked, out _callLabel,
                UISprites.Hex(0x63C9AE, 0.55f));

            _raiseButton = UIFactory.Button(_actionBar, "RaiseButton", 566f, 30f, 210f, 56f, 18,
                UISprites.Hex(0xE2B257), UISprites.Hex(0x241708), "RAISE", 19, OnRaiseClicked, out _raiseLabel,
                UISprites.Hex(0xFFEFC4, 0.85f));

            _nextHandButton = UIFactory.Button(_hudRoot, "NextHandButton", 640f, 44f, 290f, 56f, 18,
                UISprites.Hex(0xE2B257), UISprites.Hex(0x241708), "NEXT HAND", 19, OnNextHandOrRestart, out _nextHandLabel,
                UISprites.Hex(0xFFEFC4, 0.85f));
            _nextHandButton.gameObject.SetActive(false);

            _foldLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _callLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _raiseLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _nextHandLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ------------------------------------------------------------------ raise panel
        private void BuildRaisePanel()
        {
            _raisePanel = UIFactory.Container(_hudRoot, "RaisePanel", 640f, 80f, 920f, 156f);
            UIFactory.AddShadow(_raisePanel, 22, 18, 0.55f, 0f, -8f);
            UIFactory.Fill(_raisePanel, "PanelBg", UISprites.Rounded(22), UISprites.Hex(0x071612, 1f), true, true);
            UIFactory.Fill(_raisePanel, "PanelEdge", UISprites.RoundedStroke(22, 1.8f), UISprites.Hex(0xE6B95E, 0.5f));

            _raiseCaptionText = UIFactory.Label(_raisePanel, "RaiseCaption", "RAISE TO", 11, UISprites.Hex(0xC9A461), TextAnchor.MiddleCenter, 110f, 130f, 200f, 16f, FontStyle.Bold);
            _raiseAmountText = UIFactory.Label(_raisePanel, "RaiseAmount", "$0", 34, GoldBright, TextAnchor.MiddleCenter, 110f, 92f, 210f, 48f, FontStyle.Bold, true);
            UIFactory.Label(_raisePanel, "RaiseSub", "YOUR TOTAL BET", 9, UISprites.Hex(0x80968E), TextAnchor.MiddleCenter, 110f, 56f, 210f, 14f, FontStyle.Bold);

            BuildSlider();

            // Preset row
            float[] presetX = { 322f, 482f, 642f, 802f };
            Color presetBg = UISprites.Hex(0x0F2620);
            Color presetText = UISprites.Hex(0xF0DDB6);
            Color presetStroke = UISprites.Hex(0xE6B95E, 0.35f);
            UIFactory.Button(_raisePanel, "PresetMin", presetX[0], 82f, 150f, 36f, 14, presetBg, presetText, "MIN", 12, OnPresetMin, out _presetMinLabel, presetStroke);
            UIFactory.Button(_raisePanel, "PresetHalf", presetX[1], 82f, 150f, 36f, 14, presetBg, presetText, "1/2 POT", 12, OnPresetHalf, out _presetHalfLabel, presetStroke);
            UIFactory.Button(_raisePanel, "PresetPot", presetX[2], 82f, 150f, 36f, 14, presetBg, presetText, "POT", 12, OnPresetPot, out _presetPotLabel, presetStroke);
            UIFactory.Button(_raisePanel, "PresetAllIn", presetX[3], 82f, 150f, 36f, 14, presetBg, presetText, "ALL IN", 12, OnPresetAllIn, out _presetAllInLabel, presetStroke);

            UIFactory.Button(_raisePanel, "CancelRaise", 402f, 32f, 280f, 42f, 18,
                UISprites.Hex(0x15241F), UISprites.Hex(0xD9D0BC), "CANCEL", 15, OnCancelRaise,
                new Color(1f, 1f, 1f, 0.16f));

            _confirmRaiseButton = UIFactory.Button(_raisePanel, "ConfirmRaise", 722f, 32f, 310f, 42f, 18,
                UISprites.Hex(0xE2B257), UISprites.Hex(0x241708), "RAISE TO $0", 15, OnConfirmRaise, out _confirmRaiseLabel,
                UISprites.Hex(0xFFEFC4, 0.85f));
            _confirmRaiseLabel.horizontalOverflow = HorizontalWrapMode.Overflow;

            _raisePanel.gameObject.SetActive(false);
        }

        private void BuildSlider()
        {
            RectTransform root = UIFactory.Container(_raisePanel, "RaiseSlider", 562f, 126f, 632f, 28f);

            // Track background.
            Image track = UIFactory.Img(root, "Track", UISprites.Rounded(6), UISprites.Hex(0x1A3930), Image.Type.Sliced);
            var trackRt = (RectTransform)track.transform;
            trackRt.anchorMin = new Vector2(0f, 0.5f);
            trackRt.anchorMax = new Vector2(1f, 0.5f);
            trackRt.pivot = new Vector2(0.5f, 0.5f);
            trackRt.anchoredPosition = Vector2.zero;
            trackRt.sizeDelta = new Vector2(0f, 12f);

            Image trackEdge = UIFactory.Fill(trackRt, "TrackEdge", UISprites.RoundedStroke(6, 1.2f), new Color(1f, 1f, 1f, 0.10f));
            trackEdge.raycastTarget = false;

            // Fill area and fill.
            RectTransform fillArea = UIFactory.Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.anchoredPosition = Vector2.zero;
            fillArea.sizeDelta = new Vector2(0f, 12f);

            Image fill = UIFactory.Img(fillArea, "Fill", UISprites.Rounded(6), UISprites.Hex(0xE8BC63), Image.Type.Sliced);
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0.5f, 0.5f);
            fillRt.anchoredPosition = Vector2.zero;
            fillRt.sizeDelta = Vector2.zero;

            // Handle area and handle.
            RectTransform handleArea = UIFactory.Rect("Handle Slide Area", root);
            handleArea.anchorMin = new Vector2(0f, 0f);
            handleArea.anchorMax = new Vector2(1f, 1f);
            handleArea.pivot = new Vector2(0.5f, 0.5f);
            handleArea.offsetMin = new Vector2(14f, 0f);
            handleArea.offsetMax = new Vector2(-14f, 0f);

            Image handle = UIFactory.Img(handleArea, "Handle", UISprites.Circle(128), UISprites.Hex(0xFAE7BC), Image.Type.Simple, true);
            var handleRt = (RectTransform)handle.transform;
            handleRt.pivot = new Vector2(0.5f, 0.5f);
            handleRt.sizeDelta = new Vector2(28f, 0f);
            handleRt.anchoredPosition = Vector2.zero;
            Image handleDot = UIFactory.Img(handleRt, "HandleDot", UISprites.Circle(128), UISprites.Hex(0xB4883F));
            ((RectTransform)handleDot.transform).At(14f, 14f, 8f, 8f);

            _raiseSlider = root.gameObject.AddComponent<Slider>();
            _raiseSlider.fillRect = fillRt;
            _raiseSlider.handleRect = handleRt;
            _raiseSlider.targetGraphic = handle;
            _raiseSlider.direction = Slider.Direction.LeftToRight;
            _raiseSlider.transition = Selectable.Transition.None;
            _raiseSlider.wholeNumbers = true;
            _raiseSlider.minValue = 0f;
            _raiseSlider.maxValue = 100f;
            Navigation nav = _raiseSlider.navigation;
            nav.mode = Navigation.Mode.None;
            _raiseSlider.navigation = nav;
            _raiseSlider.onValueChanged.AddListener(OnRaiseSliderChanged);
        }

        // ------------------------------------------------------------------ top bar
        private void BuildTopBar()
        {
            // Logo emblem
            RectTransform emblem = UIFactory.Container(_hudRoot, "LogoEmblem", 44f, 686f, 38f, 38f);
            UIFactory.AddShadow(emblem, 11, 7, 0.38f, 0f, -3f);
            UIFactory.Fill(emblem, "EmblemBg", UISprites.Rounded(11), UISprites.Hex(0xD9AB51), true);
            UIFactory.Fill(emblem, "EmblemHi", UISprites.Rounded(11), new Color(1f, 0.93f, 0.74f, 0.20f), true, false, 2f);
            UIFactory.Fill(emblem, "EmblemEdge", UISprites.RoundedStroke(11, 1.6f), UISprites.Hex(0xFFE9B8, 0.7f));
            UIFactory.Suit(emblem, "EmblemSpade", 3, UISprites.Hex(0x221507), 19f, 19.5f, 22f);

            UIFactory.Label(_hudRoot, "BrandTitle", "VELVET ACE", 21, UISprites.Hex(0xF6E7C6), TextAnchor.MiddleLeft,
                68f + 130f, 694f, 260f, 26f, FontStyle.Bold, true);
            UIFactory.Label(_hudRoot, "BrandSub", "NO-LIMIT TEXAS HOLD'EM", 10, UISprites.Hex(0xC9A461), TextAnchor.MiddleLeft,
                68f + 130f, 673f, 260f, 15f, FontStyle.Bold);

            // Center hand / blinds pill
            RectTransform pill = UIFactory.Container(_hudRoot, "InfoPill", 640f, 686f, 316f, 34f);
            UIFactory.Fill(pill, "PillBg", UISprites.Rounded(15), UISprites.Hex(0x06130F, 0.82f), true);
            UIFactory.Fill(pill, "PillEdge", UISprites.RoundedStroke(15, 1.5f), UISprites.Hex(0xE6B95E, 0.36f));
            _handText = UIFactory.FillText(pill, "HandText", "HAND 1   •   BLINDS $10 / $20", 13, UISprites.Hex(0xEAD9B4), TextAnchor.MiddleCenter, FontStyle.Bold);
            _handText.horizontalOverflow = HorizontalWrapMode.Overflow;

            Color darkBtn = UISprites.Hex(0x0D2620, 0.92f);
            Color lightText = UISprites.Hex(0xEBD9B2);
            Color btnStroke = UISprites.Hex(0xE6B95E, 0.45f);

            _helpButton = UIFactory.Button(_hudRoot, "HelpButton", 976f, 686f, 124f, 34f, 15, darkBtn, lightText, "HOW TO PLAY", 12, OnHelpClicked, btnStroke);
            _soundButton = UIFactory.Button(_hudRoot, "SoundButton", 1086f, 686f, 82f, 34f, 15, darkBtn, lightText, "SOUND ON", 11, OnSoundClicked, out _soundLabel, btnStroke);
            _newGameButton = UIFactory.Button(_hudRoot, "NewGameButton", 1200f, 686f, 118f, 34f, 15, darkBtn, UISprites.Hex(0xF6D9A0), "NEW GAME", 12, OnNewGameClicked, btnStroke);
        }

        // ------------------------------------------------------------------ modals
        private void BuildModals()
        {
            _modalShade = UIFactory.Stretch("ModalShade", _hudRoot);
            var shadeImg = _modalShade.gameObject.AddComponent<Image>();
            shadeImg.color = new Color(0.01f, 0.035f, 0.03f, 0.74f);
            shadeImg.raycastTarget = true;

            // ---- How to play ----
            _helpModal = UIFactory.Container(_modalShade, "HelpModal", 640f, 380f, 780f, 540f);
            UIFactory.AddShadow(_helpModal, 24, 22, 0.55f, 0f, -10f);
            UIFactory.Fill(_helpModal, "Bg", UISprites.Rounded(24), UISprites.Hex(0x0A1B16, 0.995f), true, true);
            UIFactory.Fill(_helpModal, "Edge", UISprites.RoundedStroke(24, 2f), UISprites.Hex(0xE6B95E, 0.65f));

            UIFactory.Label(_helpModal, "Title", "HOW TO PLAY", 27, GoldBright, TextAnchor.MiddleCenter, 390f, 488f, 600f, 36f, FontStyle.Bold, true);
            UIFactory.Label(_helpModal, "Subtitle", "NO-LIMIT TEXAS HOLD'EM", 11, UISprites.Hex(0xC9A461), TextAnchor.MiddleCenter, 390f, 459f, 600f, 16f, FontStyle.Bold);
            Image rule = UIFactory.Img(_helpModal, "Rule", UISprites.Rounded(1), UISprites.Hex(0xE6B95E, 0.28f));
            rule.rectTransform.At(390f, 438f, 660f, 1.5f);

            const string body =
                "<color=#F0CE8A><b>THE GOAL</b></color>\n" +
                "Win every chip at the table. The last player holding chips takes the crown.\n\n" +
                "<color=#F0CE8A><b>THE DEAL</b></color>\n" +
                "Everyone receives two private hole cards, followed by five shared community cards: the flop (3), the turn (1) and the river (1).\n\n" +
                "<color=#F0CE8A><b>BETTING</b></color>\n" +
                "On each street you can Fold, Check when there is no bet, Call, or Raise. A player with no chips left is all-in and stays in for the showdown. Side pots are paid out automatically.\n\n" +
                "<color=#F0CE8A><b>MAKING HANDS</b></color>\n" +
                "Build the best five-card poker hand from your two hole cards and the five community cards. Use the raise panel to drag the slider or tap a preset, then confirm.\n\n" +
                "<color=#F0CE8A><b>HAND RANKINGS</b></color>\n" +
                "Royal flush, straight flush, four of a kind, full house, flush, straight, three of a kind, two pair, pair, high card.\n\n" +
                "<color=#F0CE8A><b>SHORTCUTS</b></color>\n" +
                "Esc cancels a raise or closes a dialog.  Enter deals the next hand.";

            Text bodyText = UIFactory.Label(_helpModal, "Body", body, 14, UISprites.Hex(0xE9DFCB), TextAnchor.UpperLeft,
                390f, 242f, 664f, 350f, FontStyle.Normal, false, true);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.lineSpacing = 1.08f;

            UIFactory.Button(_helpModal, "Close", 390f, 44f, 220f, 44f, 18,
                UISprites.Hex(0xE2B257), UISprites.Hex(0x241708), "GOT IT", 16, OnModalCloseClicked,
                UISprites.Hex(0xFFEFC4, 0.85f));

            // ---- New game confirmation ----
            _newGameModal = UIFactory.Container(_modalShade, "NewGameModal", 640f, 380f, 540f, 270f);
            UIFactory.AddShadow(_newGameModal, 24, 22, 0.55f, 0f, -10f);
            UIFactory.Fill(_newGameModal, "Bg", UISprites.Rounded(24), UISprites.Hex(0x0A1B16, 0.995f), true, true);
            UIFactory.Fill(_newGameModal, "Edge", UISprites.RoundedStroke(24, 2f), UISprites.Hex(0xE6B95E, 0.65f));

            UIFactory.Label(_newGameModal, "Title", "START A NEW GAME?", 23, GoldBright, TextAnchor.MiddleCenter, 270f, 210f, 460f, 34f, FontStyle.Bold, true);
            Text confirmBody = UIFactory.Label(_newGameModal, "Body",
                "This resets every stack and returns to Hand 1.\nYour current game will be lost.", 14, UISprites.Hex(0xE0D5C0),
                TextAnchor.MiddleCenter, 270f, 148f, 460f, 56f);
            confirmBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            confirmBody.lineSpacing = 1.12f;

            UIFactory.Button(_newGameModal, "CancelNewGame", 160f, 52f, 200f, 44f, 18,
                UISprites.Hex(0x15241F), UISprites.Hex(0xD9D0BC), "CANCEL", 15, OnModalCloseClicked,
                new Color(1f, 1f, 1f, 0.16f));
            UIFactory.Button(_newGameModal, "ConfirmNewGame", 380f, 52f, 200f, 44f, 18,
                UISprites.Hex(0xE2B257), UISprites.Hex(0x241708), "NEW GAME", 15, OnConfirmNewGameClicked,
                UISprites.Hex(0xFFEFC4, 0.85f));

            _helpModal.gameObject.SetActive(false);
            _newGameModal.gameObject.SetActive(false);
            _modalShade.gameObject.SetActive(false);
        }
    }
}
