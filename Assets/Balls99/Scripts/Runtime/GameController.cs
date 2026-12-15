using System;
using Balls99.Core;
using Balls99.Data;
using UnityEngine;

namespace Balls99.Runtime
{
    public enum GameState { Menu, Aiming, Shooting, Advancing, GameOver }

    /// <summary>
    /// Owns the run: board model, row generator and ball simulation, and drives the turn loop
    /// Aiming → Shooting → Advancing → Aiming (or GameOver). Views and UI only react to its events.
    /// Rhythm layer: each release is judged against the music's beat. PERFECT volleys hit for double damage and raise the
    /// groove multiplier (x1-x4) that scales every point scored; an off-beat release drops it back to x1.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameController : MonoBehaviour, ISimulationListener
    {
        [SerializeField] GameConfig config;
        [SerializeField] GameObject worldRoot;
        [SerializeField] BoardView boardView;
        [SerializeField] BallsView ballsView;
        [SerializeField] AimController aim;
        [SerializeField] LaunchMarker launchMarker;
        [SerializeField] FxService fx;
        [SerializeField] AudioService audioService;
        [SerializeField] CameraRig cameraRig;
        [Tooltip("Seed for the row generator; 0 uses a random seed per run.")]
        [SerializeField] int fixedSeed;

        public event Action<GameState> StateChanged;
        public event Action<int> ScoreChanged;
        public event Action<float> SpeedChanged;
        public event Action<int> StarsChanged;
        public event Action<int> PointsChanged;
        /// <summary>Groove level (1-4) and the judgement that produced it.</summary>
        public event Action<int, BeatJudgement> GrooveChanged;

        public const int MaxGroove = 4;

        public GameConfig Config => config;
        public GameState State { get; private set; } = GameState.Menu;
        /// <summary>Rows survived this run.</summary>
        public int Score { get; private set; }
        public int Points { get; private set; }
        public int Groove { get; private set; } = 1;
        public int Perfects { get; private set; }
        public GameMode Mode { get; private set; }
        public BeatClock Clock => audioService.Clock;
        /// <summary>1 right on the beat, decaying to 0 within the beat; everything that pulses reads this.</summary>
        public float BeatPulse { get; private set; }
        public BeatJudgement LastJudgement { get; private set; }
        public int BestForMode => Mode == GameMode.Daily ? DailyBest : Save.Data.best;
        public int DailyBest => Save.Data.dailyKey == DailySeed.Key(DailySeed.TodayUtc) ? Save.Data.dailyBest : 0;
        public int BallCount { get; private set; }
        public float Speed { get; private set; } = 1f;
        public bool Paused { get; private set; }
        public bool CanRevive => State == GameState.GameOver && Mode == GameMode.Endless && !_revived && Save.Data.stars >= config.reviveCost;
        public SaveService Save { get; private set; }
        public Haptics Haptics { get; private set; }
        public AudioService Audio => audioService;
        public BallSimulation Simulation => _sim;
        public BoardModel Board => _board;

        BoardModel _board;
        BallSimulation _sim;
        RowGenerator _generator;
        Cell[] _rowBuffer;
        Vector2 _shotDirection;
        float _launchTimer;
        float _turnTime;
        int _pendingBalls;
        bool _gameOverPending;
        bool _revived;
        int _volleyHits;
        int _volleyBreaks;
        int _nextComboMilestone;
        Color _skinColor = Color.white;
        static readonly int BeatId = Shader.PropertyToID("_Balls99Beat");

        static readonly int[] ComboMilestones = { 3, 5, 8, 12, 16, 20, 25, 30, 40, 50 };

        //--------- Unity Methods ------
        void Awake()
        {
            FrameRate.Apply();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Save = new SaveService();
            Haptics = new Haptics { Enabled = Save.Data.haptics };
            audioService.Enabled = Save.Data.sound;
            audioService.MusicEnabled = Save.Data.music;

            var rules = config.board;
            _board = new BoardModel(rules.rows, rules.columns);
            _rowBuffer = new Cell[rules.columns];
            _sim = new BallSimulation(rules, _board, this);

            boardView.Init(config, _board);
            ballsView.Init(config, _sim);
            audioService.Clock.UserOffset = Save.Data.audioOffsetMs / 1000.0;
            aim.Init(config, _sim, audioService.Clock);
            cameraRig.Init(rules, Save.Data.tiltedView ? ViewMode.Tilted : ViewMode.Flat);
            aim.Fired += Shoot;
            ApplySkin();
        }

        void Start()
        {
            GoToMenu();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            BeatPulse = Mathf.Exp(-Clock.Phase * 7f);
            Shader.SetGlobalFloat(BeatId, BeatPulse);
            boardView.BeatPulse = BeatPulse;
            cameraRig.SetLean(State == GameState.Aiming ? aim.Angle / config.board.maxAimAngle : 0f);
            switch (State)
            {
                case GameState.Shooting:
                    UpdateShooting(dt);
                    break;
                case GameState.Advancing:
                    if (!boardView.IsShifting)
                    {
                        if (_gameOverPending)
                        {
                            EnterGameOver();
                        }
                        else
                        {
                            SetState(GameState.Aiming);
                        }
                    }
                    break;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Save != null)
            {
                Save.Save();
            }
        }

        //--------- Unity Methods ------
        // ---------------------------------------------------------------- run lifecycle

        public void StartGame() => StartGame(Mode);

        public void StartGame(GameMode mode)
        {
            SetPaused(false);
            Mode = mode;
            _board.Clear();
            int seed = fixedSeed != 0 ? fixedSeed : mode == GameMode.Daily ? DailySeed.For(DailySeed.TodayUtc) : Environment.TickCount;
            _generator = new RowGenerator(config.rows, seed);
            Points = 0;
            Perfects = 0;
            Groove = 1;
            _sim.HitDamage = 1;
            _revived = false;
            _pendingBalls = 0;
            _gameOverPending = false;
            Score = 0;
            BallCount = 1;
            SpawnTopRow(1);

            worldRoot.SetActive(true);
            cameraRig.SetMenuBackdrop(false);
            fx.ClearTexts();
            boardView.Rebuild();
            boardView.SetDanger(false);
            _sim.Reset(BallCount, 0f);
            aim.ResetAim();
            launchMarker.SetX(0f, true);
            ScoreChanged?.Invoke(Score);
            PointsChanged?.Invoke(Points);
            GrooveChanged?.Invoke(Groove, BeatJudgement.Good);
            SetSpeed(1f);
            SetState(GameState.Aiming);
        }

        public void GoToMenu()
        {
            SetPaused(false);
            worldRoot.SetActive(false);
            cameraRig.SetMenuBackdrop(true);
            SetState(GameState.Menu);
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (paused)
            {
                aim.Cancel();
            }
        }

        /// <summary>Drop every ball straight back to the line and end the volley early.</summary>
        public void Recall()
        {
            if (State == GameState.Shooting)
            {
                _sim.RecallAll();
            }
        }

        public bool Revive()
        {
            if (!CanRevive || !Save.TrySpendStars(config.reviveCost))
            {
                return false;
            }

            _revived = true;
            for (int row = _board.Rows - 3; row < _board.Rows; row++)
            {
                _board.ClearRow(row);
            }

            boardView.Rebuild();
            boardView.SetDanger(false);
            fx.Flash(new Color(0.3f, 1f, 0.5f), 0.4f);
            audioService.Play(Sfx.Combo);
            StarsChanged?.Invoke(Save.Data.stars);
            SetState(GameState.Aiming);
            return true;
        }

        public void SetView(ViewMode mode)
        {
            Save.Data.tiltedView = mode == ViewMode.Tilted;
            Save.Save();
            cameraRig.SetView(mode);
        }

        public void ApplySkin()
        {
            var skins = config.skins;
            var color = Color.white;
            for (int skinIndex = 0; skinIndex < skins.Length; skinIndex++)
            {
                if (skins[skinIndex].id == Save.Data.selectedSkin)
                {
                    color = skins[skinIndex].color;
                }
            }

            _skinColor = color;
            ballsView.SetColor(color);
        }

        // ---------------------------------------------------------------- turn loop

        void Shoot(float angle)
        {
            if (State != GameState.Aiming || Paused)
            {
                return;
            }

            _shotDirection = config.board.AimDirection(angle);
            _turnTime = 0f;
            _launchTimer = config.launchInterval; // first ball leaves this frame
            _volleyHits = 0;
            _volleyBreaks = 0;
            _nextComboMilestone = 0;
            JudgeRelease(Clock.JudgeNow());
            SetState(GameState.Shooting);
            if (!Save.Data.tutorialDone)
            {
                Save.Data.tutorialDone = true;
                Save.Save();
            }
        }

        /// <summary>Scores the release timing and sets this volley's damage and the groove.</summary>
        void JudgeRelease(BeatJudgement judgement)
        {
            LastJudgement = judgement;
            switch (judgement)
            {
                case BeatJudgement.Perfect:
                    Perfects++;
                    Groove = Mathf.Min(MaxGroove, Groove + 1);
                    _sim.HitDamage = 2;
                    AddPoints(25 * Groove);
                    fx.Pickup(new Vector3(_sim.LaunchX, 0.1f, config.board.LaunchZ), new Color(1f, 0.85f, 0.2f));
                    fx.Flash(new Color(1f, 0.85f, 0.3f), 0.12f);
                    audioService.Play(Sfx.Perfect);
                    Haptics.Medium();
                    cameraRig.Punch(0.6f);
                    break;
                case BeatJudgement.Good:
                    _sim.HitDamage = 1;
                    audioService.Play(Sfx.Good);
                    break;
                default:
                    _sim.HitDamage = 1;
                    Groove = 1;
                    break;
            }
            GrooveChanged?.Invoke(Groove, judgement);
        }

        void AddPoints(int amount)
        {
            Points += amount;
            PointsChanged?.Invoke(Points);
        }

        void UpdateShooting(float dt)
        {
            _turnTime += dt;
            float speed = config.SpeedFor(_turnTime);
            if (speed != Speed)
            {
                SetSpeed(speed);
            }

            float simDt = dt * speed;

            _launchTimer += simDt;
            while (!_sim.AllLaunched && _launchTimer >= config.launchInterval)
            {
                _launchTimer -= config.launchInterval;
                _sim.LaunchNext(_shotDirection);
                audioService.Play(Sfx.Shoot);
                fx.Muzzle(new Vector3(_sim.LaunchX, config.board.ballRadius, config.board.LaunchZ), _skinColor);
            }
            launchMarker.SetCount(_sim.Count - _sim.LaunchedCount);

            _sim.Step(simDt);
            if (_sim.HasGatherX)
            {
                launchMarker.SetX(_sim.GatherX, false);
            }

            if (_sim.IsTurnComplete)
            {
                EndTurn();
            }
        }

        void EndTurn()
        {
            Score++;
            ScoreChanged?.Invoke(Score);
            BallCount += _pendingBalls;
            _pendingBalls = 0;
            SetSpeed(1f);
            Save.Save(); // persists stars picked up this turn

            if (_board.WillCrossLine)
            {
                _gameOverPending = true;
                boardView.SlideOverflow();
            }
            else
            {
                var shift = _board.ShiftDown();
                BallCount += shift.ballsCollected;
                SpawnTopRow(Score + 1);
                boardView.ShiftDownAndSpawnTop();
                boardView.SetDanger(_board.WillCrossLine);
                audioService.Play(Sfx.Shift);
            }

            _sim.Reset(BallCount, _sim.GatherX);
            launchMarker.SetX(_sim.LaunchX, true);
            SetState(GameState.Advancing);
        }

        void EnterGameOver()
        {
            _gameOverPending = false;
            Save.Data.perfectsTotal += Perfects;
            if (Mode == GameMode.Daily)
            {
                string today = DailySeed.Key(DailySeed.TodayUtc);
                if (Save.Data.dailyKey != today)
                {
                    Save.Data.dailyKey = today;
                    Save.Data.dailyBest = 0;
                }
                if (Points > Save.Data.dailyBest)
                {
                    Save.Data.dailyBest = Points;
                }
            }
            else if (Points > Save.Data.best)
            {
                Save.Data.best = Points;
            }

            Save.Save();
            audioService.Play(Sfx.GameOver);
            Haptics.Heavy();
            cameraRig.Shake(0.35f);
            fx.Flash(new Color(1f, 0.1f, 0.25f), 0.55f);
            SetState(GameState.GameOver);
        }

        void SpawnTopRow(int level)
        {
            _generator.Generate(level, _rowBuffer);
            _board.SetRow(0, _rowBuffer);
        }

        void SetState(GameState state)
        {
            State = state;
            aim.Active = state == GameState.Aiming;
            if (state == GameState.Aiming)
            {
                launchMarker.SetCount(BallCount);
            }

            StateChanged?.Invoke(state);
        }

        void SetSpeed(float speed)
        {
            Speed = speed;
            SpeedChanged?.Invoke(speed);
        }

        // ---------------------------------------------------------------- simulation callbacks

        void ISimulationListener.OnBlockHit(int row, int col, int hpLeft, int damage, Vector2 contact)
        {
            boardView.OnBlockHit(row, col, hpLeft);
            AddPoints(damage * Groove + (hpLeft > 0 ? 0 : 5 * Groove));
            var hitColor = boardView.TierColor(hpLeft + 1);
            fx.Hit(BoardView.ToWorld(contact, 0.15f), hitColor);
            if (hpLeft > 0)
            {
                audioService.PlayHit(_volleyHits++);
                return;
            }

            int combo = ++_volleyBreaks;
            var pos = boardView.CellWorld(row, col) + Vector3.up * 0.2f;
            fx.Break(pos, hitColor, combo);
            audioService.PlayBreak(combo);
            Haptics.Light();
            cameraRig.Shake(0.04f);
            cameraRig.Punch(0.35f + Mathf.Min(combo, 10) * 0.05f);

            if (_nextComboMilestone < ComboMilestones.Length && combo >= ComboMilestones[_nextComboMilestone])
            {
                _nextComboMilestone++;
                fx.FloatText(pos + Vector3.up * 0.4f, "COMBO x" + combo, new Color(1f, 0.95f, 0.4f), 1.5f);
                fx.Flash(hitColor, 0.22f);
                cameraRig.Shake(0.12f);
                cameraRig.Punch(1f);
                audioService.Play(Sfx.Combo);
                Haptics.Medium();
            }
        }

        void ISimulationListener.OnPickup(int row, int col, CellKind kind)
        {
            boardView.RemoveAt(row, col);
            var pos = boardView.CellWorld(row, col) + Vector3.up * 0.5f;
            if (kind == CellKind.BallPickup)
            {
                _pendingBalls++;
                fx.FloatText(pos, "+1", new Color(0.5f, 1f, 1f));
                fx.Pickup(pos, new Color(0.3f, 0.95f, 1f));
                audioService.Play(Sfx.PickupBall);
            }
            else if (kind == CellKind.Star)
            {
                Save.Data.stars++;
                StarsChanged?.Invoke(Save.Data.stars);
                fx.FloatText(pos, "+1", new Color(1f, 0.9f, 0.2f));
                fx.Pickup(pos, new Color(1f, 0.85f, 0.1f));
                audioService.Play(Sfx.PickupStar);
                Haptics.Light();
            }
        }

        void ISimulationListener.OnBallLanded(int ball, bool first)
        { }
    }
}
