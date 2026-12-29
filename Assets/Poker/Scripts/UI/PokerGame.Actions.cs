using System;
using UnityEngine;
using UnityEngine.UI;

namespace VelvetAce
{
    public sealed partial class PokerGame
    {
        // ------------------------------------------------------------------ hero actions
        private void OnFoldClicked()
        {
            if (_phase != Phase.HeroTurn) return;
            _audio.Play("click", 0.65f);
            ApplyHeroAction(PlayerAction.Fold());
        }

        private void OnCallClicked()
        {
            if (_phase != Phase.HeroTurn) return;
            _audio.Play("click", 0.65f);
            int toCall = _engine.GetToCall(HumanIndex);
            ApplyHeroAction(toCall <= 0 ? PlayerAction.Check() : PlayerAction.Call());
        }

        private void OnRaiseClicked()
        {
            if (_phase != Phase.HeroTurn) return;
            if (!_engine.CanRaise(HumanIndex)) return;
            _audio.Play("click", 0.65f);
            OpenRaisePanel();
        }

        private void ApplyHeroAction(PlayerAction action)
        {
            if (_phase != Phase.HeroTurn && _phase != Phase.RaiseSelect) return;
            if (!_engine.ApplyAction(action)) return;

            HideRaisePanel();
            PlayerState hero = _engine.HumanPlayer;
            _seats[hero.Index].ShowAction(hero.LastAction, ToneForAction(hero.LastAction));
            PlayActionSound(hero.LastAction);
            SetPhase(Phase.Resolving);
            StartCoroutine(HeroAftermathRoutine());
        }

        // ------------------------------------------------------------------ raise panel
        private static int RoundToChip5(int amount)
        {
            int rounded = (int)Math.Round(amount / 5.0, MidpointRounding.AwayFromZero) * 5;
            return rounded;
        }

        private void OpenRaisePanel()
        {
            _raiseMin = _engine.GetMinRaiseTo(HumanIndex);
            _raiseMax = _engine.GetMaxRaiseTo(HumanIndex);
            if (_raiseMax <= _engine.CurrentBet) return;
            _raiseMin = Mathf.Min(_raiseMin, _raiseMax);

            int toCall = _engine.GetToCall(HumanIndex);
            int pot = _engine.TotalPot;
            int currentBet = _engine.CurrentBet;
            _raiseIsBet = currentBet == 0;

            int rawHalf = currentBet + (pot + toCall) / 2;
            int rawPot = currentBet + pot + toCall;

            _presetMin = _raiseMin;
            _presetHalf = Mathf.Clamp(RoundToChip5(rawHalf), _raiseMin, _raiseMax);
            _presetPot = Mathf.Clamp(RoundToChip5(rawPot), _raiseMin, _raiseMax);
            _presetAllIn = _raiseMax;

            int defaultTarget = _presetHalf;
            if (defaultTarget <= 0) defaultTarget = _presetMin;
            defaultTarget = Mathf.Clamp(defaultTarget, _raiseMin, _raiseMax);

            SetPhase(Phase.RaiseSelect);
            _raisePanel.gameObject.SetActive(true);

            _presetMinLabel.text = "MIN  $" + _presetMin.ToString("N0");
            _presetHalfLabel.text = "1/2 POT  $" + _presetHalf.ToString("N0");
            _presetPotLabel.text = "POT  $" + _presetPot.ToString("N0");
            _presetAllInLabel.text = "ALL IN  $" + _presetAllIn.ToString("N0");

            _updatingSlider = true;
            _raiseSlider.minValue = _raiseMin;
            _raiseSlider.maxValue = _raiseMax;
            _raiseSlider.wholeNumbers = true;
            _raiseSlider.value = defaultTarget;
            _updatingSlider = false;

            _raiseTarget = defaultTarget;
            UpdateRaiseLabels();

            _raisePanelAnim = 0f;
            _raisePanel.localScale = new Vector3(0.96f, 0.86f, 1f);
        }

        private void HideRaisePanel()
        {
            if (_raisePanel != null) _raisePanel.gameObject.SetActive(false);
        }

        private void UpdateRaiseLabels()
        {
            string verb = _raiseIsBet ? "BET" : "RAISE TO";
            _raiseCaptionText.text = verb;
            _raiseAmountText.text = "$" + _raiseTarget.ToString("N0");
            _confirmRaiseLabel.text = verb + "  $" + _raiseTarget.ToString("N0");
        }

        private void SetRaiseTarget(int target)
        {
            int clamped = Mathf.Clamp(target, _raiseMin, _raiseMax);
            _raiseTarget = clamped;
            _updatingSlider = true;
            _raiseSlider.value = clamped;
            _updatingSlider = false;
            UpdateRaiseLabels();
        }

        private void OnRaiseSliderChanged(float v)
        {
            if (_updatingSlider || _phase != Phase.RaiseSelect) return;

            int rounded;
            if (v >= _raiseMax - 0.5f) rounded = _raiseMax;
            else if (v <= _raiseMin + 0.5f) rounded = _raiseMin;
            else rounded = Mathf.Clamp(RoundToChip5(Mathf.RoundToInt(v)), _raiseMin, _raiseMax);

            if (rounded == _raiseTarget) return;
            _raiseTarget = rounded;
            if (Mathf.Abs(_raiseSlider.value - rounded) > 0.001f)
            {
                _updatingSlider = true;
                _raiseSlider.value = rounded;
                _updatingSlider = false;
            }

            UpdateRaiseLabels();
        }

        private void OnPresetMin()
        {
            if (_phase != Phase.RaiseSelect) return;
            _audio.Play("click", 0.55f, 1.08f);
            SetRaiseTarget(_presetMin);
        }

        private void OnPresetHalf()
        {
            if (_phase != Phase.RaiseSelect) return;
            _audio.Play("click", 0.55f, 1.08f);
            SetRaiseTarget(_presetHalf);
        }

        private void OnPresetPot()
        {
            if (_phase != Phase.RaiseSelect) return;
            _audio.Play("click", 0.55f, 1.08f);
            SetRaiseTarget(_presetPot);
        }

        private void OnPresetAllIn()
        {
            if (_phase != Phase.RaiseSelect) return;
            _audio.Play("click", 0.55f, 1.08f);
            SetRaiseTarget(_presetAllIn);
        }

        private void OnCancelRaise()
        {
            if (_phase != Phase.RaiseSelect) return;
            _audio.Play("click", 0.6f, 0.92f);
            HideRaisePanel();
            SetPhase(Phase.HeroTurn);
        }

        private void OnConfirmRaise()
        {
            if (_phase != Phase.RaiseSelect) return;
            _audio.Play("click", 0.65f);
            ApplyHeroAction(PlayerAction.RaiseTo(_raiseTarget));
        }

        // ------------------------------------------------------------------ next hand / restart
        private void OnNextHandOrRestart()
        {
            if (_phase == Phase.HandOver)
            {
                _audio.Play("click", 0.7f);
                StartNextHand();
            }
            else if (_phase == Phase.GameOver)
            {
                _audio.Play("click", 0.7f);
                StartNewGame();
            }
        }

        // ------------------------------------------------------------------ top bar / modals
        private void OnHelpClicked()
        {
            _audio.Play("click", 0.6f);
            _helpOpen = true;
            _newGameOpen = false;
            _modalShade.gameObject.SetActive(true);
            _helpModal.gameObject.SetActive(true);
            _newGameModal.gameObject.SetActive(false);
        }

        private void OnSoundClicked()
        {
            _audio.Enabled = !_audio.Enabled;
            _soundLabel.text = _audio.Enabled ? "SOUND ON" : "SOUND OFF";
            _soundLabel.color = _audio.Enabled ? UISprites.Hex(0xEBD9B2) : UISprites.Hex(0x8B9A93);
            if (_audio.Enabled) _audio.Play("click", 0.6f);
        }

        private void OnNewGameClicked()
        {
            _audio.Play("click", 0.6f);
            _helpOpen = false;
            _newGameOpen = true;
            _pendingPlayerCount = _playerCount;
            _pendingHeroIsBot = _heroIsBot;
            RefreshNewGameCountUI();
            _modalShade.gameObject.SetActive(true);
            _helpModal.gameObject.SetActive(false);
            _newGameModal.gameObject.SetActive(true);
        }

        private void OnPlayerCountMinus()
        {
            if (_pendingPlayerCount <= MinPlayers) return;
            _pendingPlayerCount--;
            _audio.Play("click", 0.5f, 1.08f);
            RefreshNewGameCountUI();
        }

        private void OnPlayerCountPlus()
        {
            if (_pendingPlayerCount >= MaxPlayers) return;
            _pendingPlayerCount++;
            _audio.Play("click", 0.5f, 1.08f);
            RefreshNewGameCountUI();
        }

        private void OnMainPlayerHumanClicked()
        {
            if (!_pendingHeroIsBot) return;
            _pendingHeroIsBot = false;
            _audio.Play("click", 0.5f, 1.08f);
            RefreshNewGameCountUI();
        }

        private void OnMainPlayerBotClicked()
        {
            if (_pendingHeroIsBot) return;
            _pendingHeroIsBot = true;
            _audio.Play("click", 0.5f, 1.08f);
            RefreshNewGameCountUI();
        }

        private void RefreshNewGameCountUI()
        {
            _newGameCountText.text = _pendingPlayerCount + " PLAYERS";
            int opponents = _pendingPlayerCount - 1;
            if (_pendingHeroIsBot)
            {
                _newGameHintText.text = opponents == 1
                    ? "HEADS-UP  •  AUTOPLAY"
                    : "AUTOPLAY  •  " + opponents + " OPPONENTS";
            }
            else
            {
                _newGameHintText.text = opponents == 1
                    ? "HEADS-UP  •  YOU VS 1 OPPONENT"
                    : "YOU VS " + opponents + " OPPONENTS";
            }

            _countMinusButton.interactable = _pendingPlayerCount > MinPlayers;
            _countPlusButton.interactable = _pendingPlayerCount < MaxPlayers;
            RefreshMainPlayerToggleUI();
        }

        private void RefreshMainPlayerToggleUI()
        {
            StyleChoiceButton(_heroHumanButton, _heroHumanLabel, !_pendingHeroIsBot);
            StyleChoiceButton(_heroBotButton, _heroBotLabel, _pendingHeroIsBot);
            if (_newGameModeHintText != null)
            {
                _newGameModeHintText.text = _pendingHeroIsBot
                    ? "THE AI PLAYS YOUR SEAT  •  SIT BACK AND WATCH"
                    : "YOU CONTROL THE BOTTOM SEAT";
            }
        }

        private static void StyleChoiceButton(Button button, Text label, bool selected)
        {
            if (button == null) return;
            if (button.targetGraphic is Image bg)
            {
                bg.color = selected ? UISprites.Hex(0xE2B257) : UISprites.Hex(0x15241F);
            }

            if (label != null)
            {
                label.color = selected ? UISprites.Hex(0x241708) : UISprites.Hex(0xD9D0BC);
            }

            Transform outline = button.transform.Find("Outline");
            if (outline != null && outline.TryGetComponent(out Image edge))
            {
                edge.color = selected ? UISprites.Hex(0xFFEFC4, 0.85f) : UISprites.Hex(0xE6B95E, 0.5f);
            }
        }

        private void OnModalCloseClicked()
        {
            if (!_helpOpen && !_newGameOpen) return;
            _audio.Play("click", 0.6f, 0.94f);
            CloseModalsInternal();
        }

        private void OnConfirmNewGameClicked()
        {
            _audio.Play("click", 0.65f);
            _heroIsBot = _pendingHeroIsBot;
            StartNewGame(_pendingPlayerCount);
        }

        private void CloseModalsInternal()
        {
            _helpOpen = false;
            _newGameOpen = false;
            if (_modalShade != null) _modalShade.gameObject.SetActive(false);
            if (_helpModal != null) _helpModal.gameObject.SetActive(false);
            if (_newGameModal != null) _newGameModal.gameObject.SetActive(false);
        }
    }
}
