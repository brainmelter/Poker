using UnityEngine;
using UnityEngine.UI;

namespace VelvetAce
{
    /// <summary>
    /// A single playing card rendered in UGUI. Supports showing a card face or
    /// ornate back and lightweight slide/flip animations driven from Update.
    /// </summary>
    public sealed class CardView : MonoBehaviour
    {
        private enum AnimMode
        {
            None,
            DealBack,
            FlipToFace
        }

        private RectTransform _rt;
        private RectTransform _backRoot;
        private RectTransform _faceRoot;
        private SuitIcon _cornerSuit;
        private SuitIcon _centerSuit;
        private SuitIcon _backSpade;
        private Text _rankText;
        private Image _highlightGlow;
        private Image _highlightStroke;

        private float _w;
        private float _h;
        private int _rankFont;
        private int _cardRadius;
        private Vector2 _homePos;

        private bool _faceUp;
        private bool _highlighted;
        private Card _card;

        private AnimMode _animMode = AnimMode.None;
        private float _animTime;
        private float _animDuration;
        private float _animDelay;
        private Vector2 _animFrom;
        private Card _animCard;
        private bool _swapped;

        public Card Card => _card;
        public bool IsFaceUp => _faceUp;
        public bool IsAnimating => _animMode != AnimMode.None;
        public RectTransform Rect => _rt;

        public static CardView Create(Transform parent, string name, float x, float y, float w, float h)
        {
            RectTransform rt = UIFactory.Container(parent, name, x, y, w, h);
            var view = rt.gameObject.AddComponent<CardView>();
            view.Build(w, h);
            return view;
        }

        private void Build(float w, float h)
        {
            _rt = (RectTransform)transform;
            _w = w;
            _h = h;
            _homePos = _rt.anchoredPosition;
            _cardRadius = Mathf.RoundToInt(Mathf.Lerp(8f, 11f, Mathf.InverseLerp(84f, 108f, h)));
            _rankFont = Mathf.RoundToInt(h * 0.205f);

            UIFactory.AddShadow(_rt, _cardRadius, 7, 0.42f, 0f, -5f);

            // ---- ornate back ----
            _backRoot = UIFactory.Stretch("Back", transform);
            UIFactory.Fill(_backRoot, "BackImage", UISprites.CardBack(), Color.white, false);
            float spadeSize = w * 0.36f;
            _backSpade = UIFactory.Suit(_backRoot, "BackSpade", 3, UISprites.Hex(0xEBCB8A), w * 0.5f, h * 0.5f, spadeSize);

            // ---- face ----
            _faceRoot = UIFactory.Stretch("Face", transform);
            UIFactory.Fill(_faceRoot, "FaceBg", UISprites.Rounded(_cardRadius), UISprites.Hex(0xFCF8EE), true);
            UIFactory.Fill(_faceRoot, "FaceEdge", UISprites.RoundedStroke(_cardRadius, 1.3f), UISprites.Hex(0xA98F63, 0.45f));

            float pad = Mathf.Max(5f, w * 0.085f);
            float rankW = w * 0.42f;
            float rankH = _rankFont + 5f;
            float rankCx = pad + rankW * 0.5f;
            float rankCy = h - 3f - rankH * 0.5f;
            _rankText = UIFactory.Label(_faceRoot, "Rank", "A", _rankFont, UISprites.Hex(0x1D242C), TextAnchor.UpperLeft,
                rankCx, rankCy, rankW, rankH, FontStyle.Bold);

            float suitSize = h * 0.15f;
            float suitCx = pad + 2f + suitSize * 0.5f;
            float suitCy = h - 4f - rankH - suitSize * 0.42f;
            _cornerSuit = UIFactory.Suit(_faceRoot, "CornerSuit", 0, UISprites.Hex(0x1D242C), suitCx, suitCy, suitSize);

            float centerSize = h * 0.38f;
            _centerSuit = UIFactory.Suit(_faceRoot, "CenterSuit", 0, UISprites.Hex(0x1D242C),
                w * 0.57f, h * 0.46f, centerSize);

            // ---- winning-card highlight ----
            _highlightGlow = UIFactory.Img(transform, "HighlightGlow", UISprites.SoftShadow(_cardRadius, 8), UISprites.GoldBright, Image.Type.Sliced);
            var grt = (RectTransform)_highlightGlow.transform;
            grt.StretchFill(-8f);
            // The glow is a halo: keep it above the drop shadow but behind the card itself.
            _highlightGlow.transform.SetSiblingIndex(1);
            _highlightStroke = UIFactory.Img(transform, "HighlightStroke", UISprites.RoundedStroke(_cardRadius, 3.0f), UISprites.GoldBright, Image.Type.Sliced);
            ((RectTransform)_highlightStroke.transform).StretchFill(-1.6f);

            _highlightGlow.gameObject.SetActive(false);
            _highlightStroke.gameObject.SetActive(false);

            ShowBackImmediate();
        }

        // ------------------------------------------------------------------ public controls
        public void ShowBackImmediate()
        {
            StopAnimation();
            SetBackVisual();
            ResetTransform();
            SetHighlight(false);
        }

        public void SetFaceImmediate(Card card)
        {
            StopAnimation();
            SetFaceVisual(card);
            SetHighlight(false);
            _faceUp = true;
            ResetTransform();
        }

        public void SetHighlight(bool on)
        {
            _highlighted = on;
            if (_highlightGlow != null) _highlightGlow.gameObject.SetActive(on);
            if (_highlightStroke != null) _highlightStroke.gameObject.SetActive(on);
            if (_animMode == AnimMode.None)
            {
                _rt.localScale = on ? Vector3.one * 1.045f : Vector3.one;
            }
        }

        public void AnimateInBack(Vector2 startOffset, float duration, float delay = 0f)
        {
            StopAnimation();
            SetBackVisual();
            SetHighlight(false);
            _animMode = AnimMode.DealBack;
            _animTime = -delay;
            _animDelay = delay;
            _animDuration = Mathf.Max(0.01f, duration);
            _animFrom = _homePos + startOffset;
            _rt.anchoredPosition = _animFrom;
            _rt.localScale = new Vector3(0.82f, 0.82f, 1f);
        }

        public void FlipToFace(Card card, float duration = 0.36f, Vector2 startOffset = default, float delay = 0f)
        {
            StopAnimation();
            SetHighlight(false);
            SetBackVisual();
            _animMode = AnimMode.FlipToFace;
            _animTime = -delay;
            _animDelay = delay;
            _animDuration = Mathf.Max(0.05f, duration);
            _animFrom = _homePos + startOffset;
            _animCard = card;
            _faceUp = false;
            _swapped = false;
            _rt.anchoredPosition = _animFrom;
            _rt.localScale = new Vector3(0.94f, 0.94f, 1f);
        }

        public void StopAnimation()
        {
            if (_animMode == AnimMode.None) return;
            _animMode = AnimMode.None;
            _rt.anchoredPosition = _homePos;
            _rt.localScale = _highlighted ? Vector3.one * 1.055f : Vector3.one;
        }

        private void ResetTransform()
        {
            _rt.anchoredPosition = _homePos;
            _rt.localScale = _highlighted ? Vector3.one * 1.045f : Vector3.one;
        }

        private void SetBackVisual()
        {
            _faceUp = false;
            _backRoot.gameObject.SetActive(true);
            _faceRoot.gameObject.SetActive(false);
        }

        private void SetFaceVisual(Card card)
        {
            _card = card;
            _faceUp = true;
            bool red = card.IsRed;
            Color ink = red ? UISprites.Hex(0xC73242) : UISprites.Hex(0x1C232B);
            _rankText.text = card.RankLabel;
            _rankText.color = ink;
            _cornerSuit.Suit = card.Suit;
            _cornerSuit.color = ink;
            _centerSuit.Suit = card.Suit;
            _centerSuit.color = ink;
            _backRoot.gameObject.SetActive(false);
            _faceRoot.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (_animMode == AnimMode.None) return;

            _animTime += Time.unscaledDeltaTime;
            if (_animTime < 0f) return;

            float u = Mathf.Clamp01(_animTime / _animDuration);

            if (_animMode == AnimMode.DealBack)
            {
                float e = EaseOutCubic(u);
                _rt.anchoredPosition = Vector2.LerpUnclamped(_animFrom, _homePos, e);
                float s = Mathf.LerpUnclamped(0.82f, 1f, e);
                _rt.localScale = new Vector3(s, s, 1f);
                if (u >= 1f) CompleteDealBack();
            }
            else if (_animMode == AnimMode.FlipToFace)
            {
                const float slideEnd = 0.38f;
                const float flipMid = 0.56f;

                if (u < slideEnd)
                {
                    float k = u / slideEnd;
                    float e = EaseOutCubic(k);
                    _rt.anchoredPosition = Vector2.LerpUnclamped(_animFrom, _homePos, e);
                    float s = Mathf.LerpUnclamped(0.93f, 1.035f, e);
                    _rt.localScale = new Vector3(s, s, 1f);
                }
                else if (u < flipMid)
                {
                    _rt.anchoredPosition = _homePos;
                    float k = Mathf.InverseLerp(slideEnd, flipMid, u);
                    float sx = Mathf.Lerp(1.035f, 0.02f, Smooth(k));
                    _rt.localScale = new Vector3(sx, 1.035f, 1f);
                }
                else
                {
                    if (!_swapped)
                    {
                        _swapped = true;
                        SetFaceVisual(_animCard);
                    }

                    _rt.anchoredPosition = _homePos;
                    float k = Mathf.InverseLerp(flipMid, 1f, u);
                    float e = EaseOutCubic(k);
                    float sx = Mathf.Lerp(0.02f, 1f, e);
                    float sy = Mathf.Lerp(1.035f, 1f, e);
                    float pop = 1f + 0.05f * Mathf.Sin(k * Mathf.PI);
                    _rt.localScale = new Vector3(sx * pop, sy * pop, 1f);

                    if (u >= 1f) CompleteFlip();
                }
            }
        }

        private void CompleteDealBack()
        {
            _animMode = AnimMode.None;
            _rt.anchoredPosition = _homePos;
            _rt.localScale = Vector3.one;
        }

        private void CompleteFlip()
        {
            _animMode = AnimMode.None;
            _faceUp = true;
            _rt.anchoredPosition = _homePos;
            _rt.localScale = Vector3.one;
            SetHighlight(_highlighted);
        }

        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        private static float EaseOutCubic(float k)
        {
            k = Mathf.Clamp01(k);
            float inv = 1f - k;
            return 1f - inv * inv * inv;
        }
    }
}
