using System;
using System.Threading;
using System.Windows.Forms;

namespace Full_Bot
{
    public enum BotMode
    {
        AutoCultivoSolo = 0,
        AutoCultivoGrupo = 1,
        AutoFarme = 2,
        AutoColetaMatts = 3
    }

    public enum BotConfigWindow
    {
        BatalhaSolo = 0,
        BatalhaGrupo = 1,
        RotasMatts = 2,
        AutoCultivo = 3,
        Geral = 4
    }

    public partial class BotEngine : IDisposable
    {
        private readonly object _sync = new object();
        private readonly CharConfigManager _charConfigManager;
        private System.Threading.Timer _pulseTimer;
        private int _pulseIntervalMs = 250;
        private int _isPulsing = 0;

        public PlayerSession Session { get; private set; }
        public PlayerCore Player => Session?.Player;
        public int? SelectedProcessId => Session?.Memory?.Process?.Id;
        public string SelectedProcessName => Session?.Memory?.Process?.ProcessName ?? string.Empty;

        public CharBotConfig CharConfig { get; private set; }

        public bool IsEnabled { get; private set; }
        public BotMode Mode { get; private set; } = BotMode.AutoFarme;

        public event Action<bool> EnabledChanged;
        public event Action<BotMode> ModeChanged;
        public event Action<PlayerSession> SessionChanged;
        public event Action<BotConfigWindow> ConfigWindowRequested;

        public BotEngine(PlayerSession session, CharConfigManager charConfigManager = null)
        {
            _charConfigManager = charConfigManager ?? new CharConfigManager();
            SelectSession(session, loadCharConfig: true);
        }

        public void SelectSession(PlayerSession session, bool loadCharConfig = true)
        {
            lock (_sync)
            {
                Session = session ?? throw new ArgumentNullException(nameof(session));

                if (loadCharConfig)
                    LoadCharConfig();
            }

            SessionChanged?.Invoke(Session);
        }

        public bool SelectProcessById(int pid, bool loadCharConfig = true)
        {
            var snapshot = BotHub.GetSnapshot();
            foreach (var s in snapshot)
            {
                if (s?.Memory?.Process != null && !s.Memory.Process.HasExited && s.Memory.Process.Id == pid)
                {
                    SelectSession(s, loadCharConfig);
                    return true;
                }
            }
            return false;
        }

        public CharBotConfig LoadCharConfig()
        {
            CharBotConfig cfg = _charConfigManager.LoadOrCreate(Player);
            CharConfig = cfg;
            SetMode(cfg.Mode, saveToCharConfig: false);
            return cfg;
        }

        public void SaveCharConfig()
        {
            lock (_sync)
            {
                if (CharConfig == null)
                    CharConfig = _charConfigManager.LoadOrCreate(Player);

                if (Player != null)
                {
                    CharConfig.PlayerName = Player.Name;
                    CharConfig.PlayerId = Player.Id;
                }

                CharConfig.Mode = Mode;
                _charConfigManager.Save(CharConfig);
            }
        }

        public AutoFarmConfigForm OpenAutoFarmConfigForm(IWin32Window owner = null)
        {
            if (CharConfig == null)
                LoadCharConfig();

            var form = new AutoFarmConfigForm(this, _charConfigManager);
            if (owner != null)
                form.Show(owner);
            else
                form.Show();

            return form;
        }

        /*alteracao inicio*/

        partial void OpenAutoCultivoConfigFormCore(IWin32Window owner);

        public void OpenAutoCultivoConfigForm(IWin32Window owner = null)
        {
            OpenAutoCultivoConfigFormCore(owner);
        }
        /*
         alteracao fim
         */

        public virtual void SetEnabled(bool enabled)
        {
            bool changed = false;
            lock (_sync)
            {
                if (IsEnabled != enabled)
                {
                    IsEnabled = enabled;
                    changed = true;

                    if (IsEnabled)
                        EnsureTimerStartedLocked();
                    else
                        StopTimerLocked();
                }
            }

            if (changed)
                EnabledChanged?.Invoke(IsEnabled);
        }

        public virtual void SetMode(BotMode mode)
        {
            SetMode(mode, saveToCharConfig: true);
        }

        public void SetMode(BotMode mode, bool saveToCharConfig)
        {
            bool changed = false;
            lock (_sync)
            {
                if (Mode != mode)
                {
                    Mode = mode;
                    changed = true;
                }

                if (CharConfig != null)
                    CharConfig.Mode = Mode;

                if (saveToCharConfig)
                {
                    if (CharConfig == null)
                        CharConfig = _charConfigManager.LoadOrCreate(Player);

                    CharConfig.Mode = Mode;
                    _charConfigManager.Save(CharConfig);
                }
            }

            if (changed)
                ModeChanged?.Invoke(Mode);
        }

        public virtual void RequestConfigWindow(BotConfigWindow window)
        {
            ConfigWindowRequested?.Invoke(window);
        }

        public void StartLoop(int intervalMs = 250)
        {
            lock (_sync)
            {
                _pulseIntervalMs = intervalMs > 20 ? intervalMs : 20;
                EnsureTimerStartedLocked();
            }
        }

        public void StopLoop()
        {
            lock (_sync)
            {
                StopTimerLocked();
            }
        }

        private void EnsureTimerStartedLocked()
        {
            if (_pulseTimer == null)
                _pulseTimer = new System.Threading.Timer(OnTimerTick, null, 0, _pulseIntervalMs);
            else
                _pulseTimer.Change(0, _pulseIntervalMs);
        }

        private void StopTimerLocked()
        {
            _pulseTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        }
        public bool sim = true;
        private void OnTimerTick(object state)
        {
            //var testeste = Player.GetAvailableSkills(2253);

            if (sim)
            {//2253 mago , guerreiro 2252
                sim = false;
            }
            Pulse();

        }

        /// <summary>
        /// Quando ativado, lê o botão/modo selecionado no momento e executa apenas a rotina correspondente.
        /// </summary>
        public void Pulse()
        {
            if (!IsEnabled) return;

            PlayerSession currentSession = Session;
            if (currentSession == null || !currentSession.IsAlive || currentSession.Player == null || currentSession.Player.Base == 0u)
                return;

            if (Interlocked.CompareExchange(ref _isPulsing, 1, 0) != 0)
                return;

            try
            {
                SyncCharacterConfig();

                BotMode selectedMode;
                lock (_sync)
                {
                    selectedMode = Mode;
                }

                switch (selectedMode)
                {
                    case BotMode.AutoCultivoSolo:
                        PulseAutoCultivoSolo(currentSession);
                        break;

                    case BotMode.AutoCultivoGrupo:
                        PulseAutoCultivoGrupo(currentSession);
                        break;

                    case BotMode.AutoFarme:
                        PulseAutoFarme(currentSession);
                        break;

                    case BotMode.AutoColetaMatts:
                        PulseAutoColetaMatts(currentSession);
                        break;
                }
            }
            finally
            {
                Interlocked.Exchange(ref _isPulsing, 0);
            }
        }
        public bool SyncCharacterConfig()
        {
            var player = Player;
            if (player == null || player.Base == 0u)
                return false;

            string currentName = player.Name;
            uint currentId = player.Id;

            if (string.IsNullOrWhiteSpace(currentName) ||
                currentName.StartsWith("PID:", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(currentName, "Deslogado", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            bool charChanged = false;

            lock (_sync)
            {
                if (CharConfig == null)
                {
                    CharConfig = _charConfigManager.LoadOrCreate(currentName, currentId);
                    SetMode(CharConfig.Mode, saveToCharConfig: false);
                    charChanged = true;
                }
                else
                {
                    bool nameDiff = !string.Equals(CharConfig.PlayerName, currentName, StringComparison.Ordinal);
                    bool idDiff = currentId != 0u && CharConfig.PlayerId != 0u && CharConfig.PlayerId != currentId;

                    if (nameDiff || idDiff)
                    {
                        CharConfig = _charConfigManager.LoadOrCreate(currentName, currentId);
                        SetMode(CharConfig.Mode, saveToCharConfig: false);
                        charChanged = true;
                    }
                    else if (CharConfig.PlayerId == 0u && currentId != 0u)
                    {
                        CharConfig.PlayerId = currentId;
                        _charConfigManager.Save(CharConfig);
                    }
                }
            }

            return charChanged;
        }
        partial void PulseAutoCultivoSolo(PlayerSession session);
        partial void PulseAutoCultivoGrupo(PlayerSession session);
        partial void PulseAutoFarme(PlayerSession session);
        partial void PulseAutoColetaMatts(PlayerSession session);

        public void Dispose()
        {
            lock (_sync)
            {
                _pulseTimer?.Dispose();
                _pulseTimer = null;
            }
        }
    }
}