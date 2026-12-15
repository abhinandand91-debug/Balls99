using Balls99.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Balls99.UI
{
    public sealed class HudScreen : UIPanel
    {
        [SerializeField] TMP_Text score;
        [SerializeField] TMP_Text row;
        [SerializeField] TMP_Text stars;
        [SerializeField] Button pauseButton;
        [SerializeField] Button recallButton;
        [SerializeField] GameObject speedBadge;
        [SerializeField] TMP_Text speedLabel;
        [SerializeField] GameObject tutorial;
        [SerializeField] TMP_Text grooveLabel;
        [SerializeField] Image[] groovePips;
        [SerializeField] GameObject dailyTag;
        [SerializeField] TMP_Text dailyLabel;
        [Tooltip("Big PERFECT / GOOD / OFF BEAT banner shown on every release.")]
        [SerializeField] TMP_Text judgement;
        [SerializeField] Color pipOn = new Color(1f, 0.85f, 0.25f);
        [SerializeField] Color pipOff = new Color(0.35f, 0.2f, 0.5f, 0.6f);

        UIManager _ui;
        GameController _game;
        float _groovePop, _scorePop;
        float _judgeT = 1f;
        Color _judgeColor;
        const float JudgeDuration = 0.75f;
        Vector3 _grooveScale, _scoreScale;

        //--------- Unity Methods ------
        protected override void Update()
        {
            base.Update();
            float dt = Time.unscaledDeltaTime;
            // the whole meter breathes with the music; it pops when the groove rises
            float beat = _game.BeatPulse;
            _groovePop = Mathf.MoveTowards(_groovePop, 0f, dt * 3f);
            grooveLabel.transform.localScale = _grooveScale * (1f + 0.06f * beat + 0.35f * _groovePop);
            _scorePop = Mathf.MoveTowards(_scorePop, 0f, dt * 4f);
            score.transform.localScale = _scoreScale * (1f + 0.12f * _scorePop);
            if (_judgeT < 1f)
            {
                _judgeT = Mathf.Min(1f, _judgeT + dt / JudgeDuration);
                // pop in with overshoot, hold, then rise and fade
                float pop = _judgeT < 0.18f ? Mathf.Lerp(0.5f, 1.15f, _judgeT / 0.18f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((_judgeT - 0.18f) * 5f));
                judgement.transform.localScale = Vector3.one * pop;
                var judgeColor = _judgeColor;
                judgeColor.a = 1f - Mathf.Clamp01((_judgeT - 0.6f) / 0.4f);
                judgement.color = judgeColor;
                ((RectTransform)judgement.transform).anchoredPosition = new Vector2(0f, 520f + 60f * _judgeT);
                if (_judgeT >= 1f)
                {
                    judgement.gameObject.SetActive(false);
                }
            }
            for (int index = 0; index < groovePips.Length && index < _game.Groove; index++)
            {
                groovePips[index].rectTransform.localScale = Vector3.one * (1f + 0.25f * beat);
            }
        }

        //--------- Unity Methods ------
        public void Init(UIManager ui)
        {
            _ui = ui;
            _game = ui.Game;
            _grooveScale = grooveLabel.transform.localScale;
            _scoreScale = score.transform.localScale;
            pauseButton.onClick.AddListener(ui.OpenPause);
            recallButton.onClick.AddListener(_game.Recall);
            _game.PointsChanged += points =>
            {
                score.SetText("{0}", points);
                _scorePop = Mathf.Max(_scorePop, 0.4f);
            };
            _game.ScoreChanged += rowIndex => row.SetText("ROW {0}", rowIndex + 1);
            _game.StarsChanged += starCount => stars.SetText("{0}", starCount);
            _game.SpeedChanged += OnSpeed;
            _game.StateChanged += OnState;
            _game.GrooveChanged += OnGroove;
            _game.StateChanged += gameState =>
            {
                if (gameState == GameState.Shooting)
                {
                    ShowJudgement(_game.Groove, _game.LastJudgement);
                }
            };
            judgement.gameObject.SetActive(false);
        }

        protected override void OnShow()
        {
            score.SetText("{0}", _game.Points);
            row.SetText("ROW {0}", _game.Score + 1);
            stars.SetText("{0}", _game.Save.Data.stars);
            bool daily = _game.Mode == GameMode.Daily;
            dailyTag.SetActive(daily);
            if (daily)
            {
                dailyLabel.text = "DAILY  " + DailySeed.Label(DailySeed.TodayUtc);
            }

            OnSpeed(_game.Speed);
            OnState(_game.State);
            OnGroove(_game.Groove, BeatJudgement.Good);
        }

        void OnSpeed(float speed)
        {
            bool fast = speed > 1f;
            speedBadge.SetActive(fast);
            if (fast)
            {
                speedLabel.SetText("x{0}", Mathf.RoundToInt(speed));
            }
        }

        void OnState(GameState state)
        {
            recallButton.gameObject.SetActive(state == GameState.Shooting);
            tutorial.SetActive(state == GameState.Aiming && _game.Score == 0);
        }

        void OnGroove(int level, BeatJudgement judgement)
        {
            grooveLabel.SetText("GROOVE x{0}", level);
            for (int groovePipIndex = 0; groovePipIndex < groovePips.Length; groovePipIndex++)
            {
                groovePips[groovePipIndex].color = groovePipIndex < level ? pipOn : pipOff;
            }

            if (judgement == BeatJudgement.Perfect)
            {
                _groovePop = 1f;
            }
        }

        void ShowJudgement(int level, BeatJudgement beatJudgement)
        {
            switch (beatJudgement)
            {
                case BeatJudgement.Perfect:
                    judgement.text = level > 1 ? $"PERFECT  x{level}" : "PERFECT";
                    _judgeColor = new Color(1f, 0.9f, 0.3f);
                    break;
                case BeatJudgement.Good:
                    judgement.text = "GOOD";
                    _judgeColor = new Color(0.5f, 1f, 1f);
                    break;
                default:
                    judgement.text = "OFF BEAT";
                    _judgeColor = new Color(0.75f, 0.68f, 0.95f);
                    break;
            }
            _judgeT = 0f;
            judgement.gameObject.SetActive(true);
        }
    }
}
