using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using HarmonyLib;
using ORKFramework;
using ORKFramework.Behaviours;
using ORKFramework.Combatants;
using UnityEngine;

namespace MarchenTrainerHelper
{
    public static class Entry
    {
        static void RegisterResolver(string dir)
        {
            AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs args)
            {
                try
                {
                    string simple = new AssemblyName(args.Name).Name;
                    string p = Path.Combine(dir, simple + ".dll");
                    if (File.Exists(p)) return Assembly.LoadFrom(p);
                }
                catch { }
                return null;
            };
        }

        public static void Start()
        {
            try
            {
                string dir = Path.GetDirectoryName(typeof(Entry).Assembly.Location);
                RegisterResolver(dir);
                // Resolve Harmony/ORK references only after the resolver is installed.
                Type runtime = typeof(Entry).Assembly.GetType("MarchenTrainerHelper.TrainerRuntime", true);
                MethodInfo init = runtime.GetMethod("Init", BindingFlags.Public | BindingFlags.Static);
                init.Invoke(null, new object[] { dir });
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "MarchenTrainer_helper_fatal.log"), DateTime.Now + " " + ex + "\r\n"); } catch { }
            }
        }
    }

    public static class TrainerRuntime
    {
        const int Port = 48779;
        const int Version = 15;
        static string HelperDir;
        static volatile bool _fastFish;
        static volatile bool _forceSprint;
        static volatile bool _timeEnabled;
        static volatile float _timeMultiplier = 1f;
        static volatile float _moveMultiplier = 1f;
        static volatile bool _holyWater;
        static volatile bool _holyReleasePending;
        static int _lastHolyApplyFrame = -9999;
        static bool _pendingWindowFix;
        static int _windowFixFrame;
        static volatile bool _stop;
        static TcpListener _listener;
        static Thread _thread;
        static volatile bool _initialized;
        static Harmony _harmony;

        static int _lastTickFrame = -1;
        static float _baseTimeScale = 1f;
        static float _appliedTimeScale = 1f;
        static bool _timeApplied;
        static Combatant _cachedPlayer;
        static CombatantObject _cachedObject;
        static InputKey _sprintInputKey;
        static int _scanCounter;
        static float _cachedRunSpeed = -1f;
        static FieldInfo _useCharacterSpeedField;
        static FieldInfo _runSpeedField;
        static FieldInfo _sprintKeyField;

        static readonly Queue<PendingCommand> _pending = new Queue<PendingCommand>();
        static readonly object _pendingLock = new object();
        static readonly List<StatusFollowup> _statusFollowups = new List<StatusFollowup>();

        class StatusFollowup
        {
            public int StatusId;
            public int Value;
            public int FramesLeft;
        }

        class PendingCommand
        {
            public string Line;
            public string Response;
            public ManualResetEvent Done = new ManualResetEvent(false);
        }

        public static bool FastFish { get { return _fastFish; } }
        public static bool ForceSprint { get { return _forceSprint; } }

        public static void Init(string dir)
        {
            if (_initialized) return;
            _initialized = true;
            HelperDir = dir;
            try
            {
                _harmony = new Harmony("local.marchen.standalone.trainer.v15");
                Type[] patches = new Type[] {
                    typeof(VariableCheckFloatPatch),
                    typeof(MoveSpeedPatch),
                    typeof(GameTickPatch), typeof(ControllerUpdateFallbackPatch)
                };
                foreach (Type patch in patches)
                {
                    try
                    {
                        _harmony.CreateClassProcessor(patch).Patch();
                        Log("Patch OK: " + patch.Name);
                    }
                    catch (Exception ex) { Log("Patch FAILED: " + patch.Name + " :: " + ex); }
                }
            }
            catch (Exception ex) { Log("Harmony init failed: " + ex); }
            _thread = new Thread(ServerLoop);
            _thread.IsBackground = true;
            _thread.Name = "MarchenTrainerIpc";
            _thread.Start();
            Log("Standalone helper started v" + Version);
        }

        static void Log(string message)
        {
            try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "MarchenTrainer_helper.log"), DateTime.Now.ToString("HH:mm:ss") + " " + message + "\r\n"); } catch { }
        }

        static void ServerLoop()
        {
            while (!_stop)
            {
                try
                {
                    if (_listener == null)
                    {
                        _listener = new TcpListener(IPAddress.Loopback, Port);
                        _listener.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                        _listener.Start();
                    }
                    TcpClient client = _listener.AcceptTcpClient();
                    client.NoDelay = true;
                    Thread ct = new Thread(delegate() { HandleClient(client); });
                    ct.IsBackground = true;
                    ct.Start();
                }
                catch (Exception ex)
                {
                    if (!_stop) { Log("Server error: " + ex.Message); try { Thread.Sleep(300); } catch { } }
                }
            }
        }

        static void HandleClient(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream ns = client.GetStream())
                using (StreamReader reader = new StreamReader(ns, new UTF8Encoding(false)))
                using (StreamWriter writer = new StreamWriter(ns, new UTF8Encoding(false)))
                {
                    writer.AutoFlush = true;
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        string response;
                        try { response = HandleLine(line); }
                        catch (Exception ex) { response = "ERR\t" + Clean(ex.Message); }
                        writer.Write(response);
                        if (!response.EndsWith("\n")) writer.Write("\n");
                    }
                }
            }
            catch (Exception ex) { Log("Client error: " + ex.Message); }
        }

        static void ResetDynamicModes()
        {
            _fastFish = false;
            _forceSprint = false;
            _timeEnabled = false;
            _timeMultiplier = 1f;
            _moveMultiplier = 1f;
            if (_holyWater) _holyReleasePending = true;
            _holyWater = false;
        }

        public static bool IsFastFish()
        {
            return _fastFish;
        }
        public static bool IsForceSprint()
        {
            return _forceSprint;
        }
        public static bool IsSprintKey(InputKey key)
        {
            if (!_forceSprint || key == null) return false;
            try
            {
                if (ORK.Battle != null && ORK.Battle.InBattle) return false;
            }
            catch { }
            InputKey target = _sprintInputKey;
            return target != null && object.ReferenceEquals(key, target);
        }
        public static bool IsPlayerObject(CombatantObject obj)
        {
            return obj != null && _cachedObject != null && object.ReferenceEquals(obj, _cachedObject);
        }
        public static float MoveMultiplier { get { return _moveMultiplier; } }

        static float ParseFloat(string s, float fallback)
        {
            float f;
            if (float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) return f;
            return fallback;
        }
        static int ParseInt(string s, int fallback)
        {
            int n;
            if (int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n)) return n;
            return fallback;
        }
        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        static string F(float v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        static string Clean(string s) { return (s ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim(); }

        static string HandleLine(string line)
        {
            line = (line ?? "").Trim();
            if (line.Length == 0) return "ERR\tempty";
            string[] p = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string cmd = p[0].ToUpperInvariant();
            if (cmd == "PING") return "PONG\t" + Version + "\t" + F(Time.timeScale);
            if (cmd == "RESET") { ResetDynamicModes(); try { ResetFishVars(); } catch { } return "OK"; }
            if (cmd == "FASTFISH") { _fastFish = p.Length > 1 && p[1] == "1"; if (!_fastFish) { try { ResetFishVars(); } catch { } } return "OK\t" + (_fastFish ? "1" : "0"); }
            if (cmd == "TIMEON") { _timeEnabled = p.Length > 1 && p[1] == "1"; return "OK\t" + (_timeEnabled ? "1" : "0"); }
            if (cmd == "TIMEMULT") { _timeMultiplier = Clamp(ParseFloat(p.Length > 1 ? p[1] : "1", 1f), 0.5f, 5f); return "OK\t" + F(_timeMultiplier); }
            if (cmd == "MOVE") { _moveMultiplier = Clamp(ParseFloat(p.Length > 1 ? p[1] : "1", 1f), 1f, 5f); return "OK\t" + F(_moveMultiplier); }
            if (cmd == "HOLYWATER")
            {
                bool on = p.Length > 1 && p[1] == "1";
                _holyWater = on;
                if (on) _holyReleasePending = false;
                else _holyReleasePending = true;
                return "OK\t" + (on ? "1" : "0");
            }
            if (cmd == "GETSTATE") return "STATE\t" + (_fastFish ? "1" : "0") + "\t" + (_forceSprint ? "1" : "0") + "\t" + (_timeEnabled ? "1" : "0") + "\t" + F(_timeMultiplier) + "\t" + F(_moveMultiplier);

            PendingCommand pc = new PendingCommand();
            pc.Line = line;
            lock (_pendingLock) { _pending.Enqueue(pc); }
            if (!pc.Done.WaitOne(2500)) return "ERR\tmain_thread_timeout";
            return pc.Response ?? "ERR\tempty_response";
        }

        static void ResetFishVars()
        {
            try
            {
                if (ORK.Game != null && ORK.Game.Variables != null)
                {
                    ORK.Game.Variables.Set("uki_hit", 0f);
                    ORK.Game.Variables.Set("FishgingaFlag", false);
                }
            }
            catch { }
        }

        public static void Tick()
        {
            try
            {
                int frame = Time.frameCount;
                if (frame == _lastTickFrame) return;
                _lastTickFrame = frame;
                RefreshPlayerCache();
                ApplyTimeMultiplier();
                ApplyFallbackRunSpeed();
                ApplyFishingVars();
                ApplyHolyWater();
                ApplyPendingWindowFix();
                ProcessStatusFollowups();
                DrainCommands();
            }
            catch (Exception ex)
            {
                Log("Tick error: " + ex.Message);
                DrainCommandsWithError("ERR\t" + Clean(ex.Message));
            }
        }

        static void DrainCommandsWithError(string err)
        {
            while (true)
            {
                PendingCommand pc = null;
                lock (_pendingLock) { if (_pending.Count > 0) pc = _pending.Dequeue(); }
                if (pc == null) break;
                pc.Response = err;
                pc.Done.Set();
            }
        }

        static void DrainCommands()
        {
            while (true)
            {
                PendingCommand pc = null;
                lock (_pendingLock) { if (_pending.Count > 0) pc = _pending.Dequeue(); }
                if (pc == null) break;
                try { pc.Response = ExecuteMainThread(pc.Line); }
                catch (Exception ex) { pc.Response = "ERR\t" + Clean(ex.Message); }
                pc.Done.Set();
            }
        }

        static Combatant GetPlayer()
        {
            try
            {
                if (ORK.Game == null || ORK.Game.PlayerHandler == null) return null;
                Group g = ORK.Game.PlayerHandler.ActiveGroup;
                if (g == null) return null;
                return g.Leader;
            }
            catch { return null; }
        }

        static void RefreshPlayerCache()
        {
            _scanCounter++;
            bool needScan = _scanCounter >= 20 || _cachedPlayer == null || _cachedObject == null;
            if (!needScan) return;
            _scanCounter = 0;
            try
            {
                _cachedPlayer = GetPlayer();
                _cachedObject = _cachedPlayer == null ? null : _cachedPlayer.Object;
            }
            catch { _cachedPlayer = null; _cachedObject = null; }

            try
            {
                ButtonPlayerController[] controllers = Resources.FindObjectsOfTypeAll<ButtonPlayerController>();
                InputKey found = null;
                ButtonPlayerController active = null;
                if (controllers != null)
                {
                    foreach (ButtonPlayerController c in controllers)
                    {
                        if (c == null) continue;
                        GameObject go = c.gameObject;
                        if (go == null || !go.activeInHierarchy) continue;
                        if ((go.hideFlags & HideFlags.HideAndDontSave) != 0) continue;
                        active = c;
                        break;
                    }
                }
                if (_useCharacterSpeedField == null) _useCharacterSpeedField = typeof(ButtonPlayerController).GetField("useCharacterSpeed", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (_runSpeedField == null) _runSpeedField = typeof(ButtonPlayerController).GetField("runSpeed", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (_sprintKeyField == null) _sprintKeyField = typeof(ButtonPlayerController).GetField("sprintKey", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (active != null && _sprintKeyField != null)
                {
                    int sprintKeyId = (int)_sprintKeyField.GetValue(active);
                    if (ORK.InputKeys != null) found = ORK.InputKeys.Get(sprintKeyId);
                }
                _sprintInputKey = found;
                if (active == null) _cachedRunSpeed = -1f;
            }
            catch (Exception ex) { Log("Scan error: " + ex.Message); }
        }

        static void ApplyTimeMultiplier()
        {
            float cur = Time.timeScale;
            if (!_timeEnabled || Math.Abs(_timeMultiplier - 1f) < 0.0001f)
            {
                if (_timeApplied)
                {
                    if (Math.Abs(cur - _appliedTimeScale) < 0.01f) Time.timeScale = _baseTimeScale;
                    _timeApplied = false;
                }
                _baseTimeScale = Time.timeScale;
                return;
            }
            if (!_timeApplied)
            {
                _baseTimeScale = cur;
                _timeApplied = true;
            }
            else if (Math.Abs(cur - _appliedTimeScale) > 0.01f)
            {
                // The game changed the time scale (pause/menu/script). Treat it as the new base.
                _baseTimeScale = cur;
            }
            float target = _baseTimeScale <= 0.0001f ? 0f : _baseTimeScale * _timeMultiplier;
            if (Math.Abs(Time.timeScale - target) > 0.0001f) Time.timeScale = target;
            _appliedTimeScale = target;
        }

        static void ApplyFallbackRunSpeed()
        {
            if (_useCharacterSpeedField == null || _runSpeedField == null) return;
            try
            {
                ButtonPlayerController[] controllers = Resources.FindObjectsOfTypeAll<ButtonPlayerController>();
                if (controllers == null) return;
                foreach (ButtonPlayerController c in controllers)
                {
                    if (c == null || c.gameObject == null || !c.gameObject.activeInHierarchy) continue;
                    if ((c.gameObject.hideFlags & HideFlags.HideAndDontSave) != 0) continue;
                    bool useCharSpeed = (bool)_useCharacterSpeedField.GetValue(c);
                    float current = (float)_runSpeedField.GetValue(c);
                    if (!useCharSpeed)
                    {
                        if (_cachedRunSpeed < 0f) _cachedRunSpeed = current;
                        float desired = _cachedRunSpeed * _moveMultiplier;
                        if (Math.Abs(current - desired) > 0.001f) _runSpeedField.SetValue(c, desired);
                    }
                }
            }
            catch { }
        }

        static void ApplyFishingVars()
        {
            if (!_fastFish) return;
            try
            {
                if (ORK.Game == null || ORK.Game.Variables == null) return;
                VariableHandler vars = ORK.Game.Variables;
                vars.Set("uki_hit", 1f);
                float cast = vars.GetFloat("Fish_Cast");
                float battle = vars.GetFloat("fishbattle");
                if (cast <= 0.5f && battle > 0.5f) vars.Set("FishgingaFlag", true);
            }
            catch (Exception ex) { Log("Fishing var error: " + ex.Message); }
        }

        const int HolyWaterEffectId = 16;

        static StatusEffect FindHolyWaterEffect(Combatant pl)
        {
            if (pl == null) return null;
            try
            {
                CombatantEffects effects = pl.Status.Effects;
                if (effects == null) return null;
                BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                FieldInfo colField = typeof(CombatantEffects).GetField("effect", bf);
                object col = colField == null ? null : colField.GetValue(effects);
                if (col == null) return null;
                FieldInfo listField = col.GetType().GetField("list", bf);
                IList list = listField == null ? null : listField.GetValue(col) as IList;
                if (list == null) return null;
                FieldInfo realIdField = typeof(StatusEffect).GetField("realID", bf);
                foreach (object item in list)
                {
                    StatusEffect se = item as StatusEffect;
                    if (se == null || realIdField == null) continue;
                    object id = realIdField.GetValue(se);
                    if (id is int && (int)id == HolyWaterEffectId) return se;
                }
            }
            catch { }
            return null;
        }

        static void SetEffectEndAfter(StatusEffect se, float seconds)
        {
            if (se == null) return;
            FieldInfo f = typeof(StatusEffect).GetField("endAfter", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) f.SetValue(se, seconds);
        }

        static void TryStartHolyWaterEffect(Combatant pl)
        {
            if (pl == null) return;
            bool added = false;
            try
            {
                pl.Status.Effects.Add(HolyWaterEffectId, pl, null, true, true, null);
                added = FindHolyWaterEffect(pl) != null;
            }
            catch (Exception ex) { Log("Holy add failed: " + ex.Message); }
            if (!added)
            {
                try { ORK.GlobalEvents.CallGlobalEvent(24, pl.Object); }
                catch (Exception ex) { Log("Holy event24 failed: " + ex.Message); }
            }
        }

        static void ApplyHolyWater()
        {
            try
            {
                if (_holyWater)
                {
                    Combatant pl = GetPlayer();
                    if (pl == null) return;
                    StatusEffect se = FindHolyWaterEffect(pl);
                    if (se == null)
                    {
                        if (Time.frameCount - _lastHolyApplyFrame >= 30)
                        {
                            _lastHolyApplyFrame = Time.frameCount;
                            TryStartHolyWaterEffect(pl);
                        }
                    }
                    else
                    {
                        try
                        {
                            FieldInfo f = typeof(StatusEffect).GetField("endAfter", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            float end = f == null ? 0f : (float)f.GetValue(se);
                            if (end < 55f) SetEffectEndAfter(se, 60f);
                        }
                        catch { }
                    }
                }
                else if (_holyReleasePending)
                {
                    Combatant pl = GetPlayer();
                    if (pl == null) return;
                    _holyReleasePending = false;
                    StatusEffect se = FindHolyWaterEffect(pl);
                    if (se != null) SetEffectEndAfter(se, 5f);
                }
            }
            catch (Exception ex) { Log("ApplyHolyWater error: " + ex.Message); }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(uint uiAction, uint uiParam, out NativeRect pvParam, uint fWinIni);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll")]
        static extern bool AdjustWindowRectEx(ref NativeRect lpRect, uint dwStyle, bool bMenu, uint dwExStyle);
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        static IntPtr FindGameWindow()
        {
            uint pid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            IntPtr found = IntPtr.Zero;
            try
            {
                EnumWindows(delegate(IntPtr h, IntPtr l)
                {
                    if (!IsWindowVisible(h)) return true;
                    uint p;
                    GetWindowThreadProcessId(h, out p);
                    if (p != pid) return true;
                    StringBuilder sb = new StringBuilder(128);
                    GetClassNameW(h, sb, sb.Capacity);
                    if (sb.ToString() == "UnityWndClass")
                    {
                        found = h;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);
                if (found == IntPtr.Zero)
                {
                    EnumWindows(delegate(IntPtr h, IntPtr l)
                    {
                        if (!IsWindowVisible(h)) return true;
                        uint p;
                        GetWindowThreadProcessId(h, out p);
                        if (p == pid) { found = h; return false; }
                        return true;
                    }, IntPtr.Zero);
                }
            }
            catch { }
            return found;
        }

        static string MaximizeWindowCommand()
        {
            try
            {
                IntPtr hwnd = FindGameWindow();
                if (hwnd == IntPtr.Zero) return "ERR\tno_window";
                NativeRect work;
                if (!SystemParametersInfo(0x0030, 0, out work, 0)) return "ERR\tworkarea";
                int workW = work.Right - work.Left;
                int workH = work.Bottom - work.Top;
                IntPtr ex = GetWindowLongPtr(hwnd, -20);
                long style = GetWindowLongPtr(hwnd, -16).ToInt64();
                style &= ~(0x80000000L | 0x01000000L | 0x00C00000L | 0x00040000L | 0x00020000L | 0x00010000L | 0x00080000L);
                style |= 0x00C00000L | 0x00080000L | 0x00020000L | 0x00040000L | 0x00010000L;
                SetWindowLongPtr(hwnd, -16, new IntPtr(style));
                NativeRect rc;
                rc.Left = 0; rc.Top = 0; rc.Right = workW; rc.Bottom = workH;
                AdjustWindowRectEx(ref rc, (uint)style, false, (uint)ex.ToInt64());
                int outerW = rc.Right - rc.Left;
                int outerH = rc.Bottom - rc.Top;
                int clientW = workW - (outerW - workW);
                int clientH = workH - (outerH - workH);
                if (clientW < 800) clientW = 800;
                if (clientH < 600) clientH = 600;
                Screen.SetResolution(clientW, clientH, false);
                _windowFixFrame = Time.frameCount + 4;
                _pendingWindowFix = true;
                return "OK\t" + clientW + "\t" + clientH;
            }
            catch (Exception ex) { return "ERR\t" + Clean(ex.Message); }
        }

        static void ApplyPendingWindowFix()
        {
            if (!_pendingWindowFix) return;
            if (Time.frameCount < _windowFixFrame) return;
            _pendingWindowFix = false;
            try
            {
                IntPtr hwnd = FindGameWindow();
                if (hwnd == IntPtr.Zero) return;
                long style = GetWindowLongPtr(hwnd, -16).ToInt64();
                style &= ~(0x80000000L | 0x01000000L | 0x00C00000L | 0x00040000L | 0x00020000L | 0x00010000L | 0x00080000L);
                style |= 0x00C00000L | 0x00080000L | 0x00020000L | 0x00040000L | 0x00010000L;
                SetWindowLongPtr(hwnd, -16, new IntPtr(style));
                SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0004 | 0x0010 | 0x0020);
                ShowWindow(hwnd, 3);
                SetForegroundWindow(hwnd);
            }
            catch { }
        }

        static string ExecuteMainThread(string line)
        {
            string[] p = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) return "ERR\tempty";
            string cmd = p[0].ToUpperInvariant();
            if (cmd == "CATALOG") return BuildCatalog();
            if (cmd == "CATALOG2") return BuildCatalog2();
            if (cmd == "STATUSES") return BuildStatuses();
            if (cmd == "SETSTAT") return SetStatusCommand(p);
            if (cmd == "SETPAIR") return SetPairCommand(p);
            if (cmd == "ADDEXP") return AddExpCommand(p);
            if (cmd == "ADDITEM") return AddItemCommand(p);
            if (cmd == "CURRENCIES") return BuildCurrencies();
            if (cmd == "SETMONEY") return SetMoneyCommand(p);
            if (cmd == "MAXWINDOW") return MaximizeWindowCommand();
            if (cmd == "ITEMPROBE") return ItemProbeCommand(p);
            if (cmd == "EVENTPROBE") return EventProbeCommand(p);
            if (cmd == "VARS") return DumpVarsCommand();
            if (cmd == "EFFECTS") return DumpEffectsCommand();
            if (cmd == "PLAYER") { Combatant pl = GetPlayer(); return pl == null ? "ERR\tno_player" : "OK\t" + Clean(pl.GetName()); }
            return "ERR\tunknown_main_command";
        }

        static string ItemProbeCommand(string[] p)
        {
            if (p.Length < 2) return "ERR\tusage";
            int id;
            if (!int.TryParse(p[1], out id)) return "ERR\tbad_id";
            if (ORK.Items == null || id < 0 || id >= ORK.Items.Count) return "ERR\tno_item";
            Item item = ORK.Items.Get(id);
            if (item == null) return "ERR\tno_item";
            StringBuilder sb = new StringBuilder();
            sb.Append("ITEMPROBE_BEGIN\n");
            string name = "";
            try { name = ORK.Items.GetName(id); } catch { }
            sb.Append("NAME\t").Append(Clean(name)).Append('\t').Append(Clean(item.GetDescription())).Append('\n');
            string[] fields = new string[] {
                "itemType", "consume", "useableIn", "autoConsumeType", "itemAbility", "useAbilityID",
                "abilityLevel", "actionType", "callGlobalEvent", "globalEventID", "consumeShowNotification",
                "consumeShowConsole", "revive", "scanTarget", "useDelay", "delayTime", "reuseType",
                "reuseScope", "reuseAfter", "userChange", "targetChange", "variables", "variableSettings",
                "useRequirements", "targetSettings", "quantityLimit", "stackQuantityLimit"
            };
            foreach (string f in fields)
            {
                try
                {
                    FieldInfo fi = typeof(Item).GetField(f, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (fi == null) { sb.Append("FIELD\t").Append(f).Append("\t<missing>\n"); continue; }
                    DumpValue(sb, f, fi.GetValue(item), 0, 2);
                }
                catch (Exception ex) { sb.Append("FIELD\t").Append(f).Append("\tERR ").Append(Clean(ex.Message)).Append('\n'); }
            }
            sb.Append("ITEMPROBE_END\n");
            return sb.ToString();
        }

        static string EventProbeCommand(string[] p)
        {
            if (p.Length < 2) return "ERR\tusage";
            int id;
            if (!int.TryParse(p[1], out id)) return "ERR\tbad_id";
            StringBuilder sb = new StringBuilder();
            sb.Append("EVENTPROBE_BEGIN\n");
            try
            {
                BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
                PropertyInfo instProp = typeof(ORKFramework.ORK).GetProperty("Instance", bf);
                object ork = instProp == null ? null : instProp.GetValue(null, null);
                object gs = ork == null ? null : ork.GetType().GetProperty("GlobalEvents", bf).GetValue(ork, null);
                if (gs == null) { sb.Append("ERR\tno_global_events\n"); sb.Append("EVENTPROBE_END\n"); return sb.ToString(); }
                FieldInfo gf = gs.GetType().GetField("globalEvent", bf);
                FieldInfo df = gs.GetType().GetField("data", bf);
                Array ga = gf == null ? null : gf.GetValue(gs) as Array;
                Array da = df == null ? null : df.GetValue(gs) as Array;
                Array arr = (ga != null && ga.Length > id) ? ga : da;
                if (arr == null || id < 0 || id >= arr.Length) { sb.Append("ERR\tno_event\n"); sb.Append("EVENTPROBE_END\n"); return sb.ToString(); }
                object ev = arr.GetValue(id);
                DumpValue(sb, "globalEvent[" + id + "]", ev, 0, 5);
            }
            catch (Exception ex) { sb.Append("ERR\t").Append(Clean(ex.ToString())).Append('\n'); }
            sb.Append("EVENTPROBE_END\n");
            return sb.ToString();
        }

        static void DumpValue(StringBuilder sb, string label, object value, int depth, int maxDepth)
        {
            if (value == null) { sb.Append("V\t").Append(depth).Append('\t').Append(label).Append("\t<null>\n"); return; }
            Type t = value.GetType();
            if (value is string || t.IsPrimitive || value is Enum || value is decimal)
            {
                string s = Convert.ToString(value);
                if (s != null && s.Length > 300) s = s.Substring(0, 300) + "...";
                sb.Append("V\t").Append(depth).Append('\t').Append(label).Append('\t').Append(Clean(s)).Append('\n');
                return;
            }
            System.Collections.IEnumerable en = value as System.Collections.IEnumerable;
            if (en != null && !(value is string))
            {
                int n = 0;
                foreach (object o in en)
                {
                    if (n >= 24) { sb.Append("V\t").Append(depth).Append('\t').Append(label).Append("\t...\n"); break; }
                    DumpValue(sb, label + "[" + n + "]", o, depth + 1, maxDepth);
                    n++;
                }
                if (n == 0) sb.Append("V\t").Append(depth).Append('\t').Append(label).Append("\t<" + t.Name + " empty>\n");
                return;
            }
            sb.Append("V\t").Append(depth).Append('\t').Append(label).Append("\t<" + t.FullName + ">\n");
            if (depth >= maxDepth) return;
            FieldInfo[] fs = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            int c = 0;
            foreach (FieldInfo fi in fs)
            {
                if (fi.IsStatic) continue;
                string fn = fi.Name;
                if (fn == "target" || fn == "user" || fn == "owner" || fn == "source") continue;
                object v = null;
                try { v = fi.GetValue(value); } catch { continue; }
                if (v == null) continue;
                if (v is UnityEngine.Object && (UnityEngine.Object)v == null) continue;
                DumpValue(sb, label + "." + fn, v, depth + 1, maxDepth);
                c++;
                if (c >= 28) { sb.Append("V\t").Append(depth).Append('\t').Append(label).Append("\t...truncated\n"); break; }
            }
        }

        static string DumpVarsCommand()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("VARS_BEGIN\n");
            if (ORK.Game != null && ORK.Game.Variables != null)
            {
                VariableHandler vars = ORK.Game.Variables;
                BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                FieldInfo ff = typeof(VariableHandler).GetField("floatVars", bf);
                FieldInfo bof = typeof(VariableHandler).GetField("boolVars", bf);
                FieldInfo sf = typeof(VariableHandler).GetField("stringVars", bf);
                IDictionary<string, float> fd = ff == null ? null : ff.GetValue(vars) as IDictionary<string, float>;
                IDictionary<string, bool> bd = bof == null ? null : bof.GetValue(vars) as IDictionary<string, bool>;
                IDictionary<string, string> sd = sf == null ? null : sf.GetValue(vars) as IDictionary<string, string>;
                if (fd != null) foreach (KeyValuePair<string, float> kv in fd) sb.Append("F\t").Append(Clean(kv.Key)).Append('\t').Append(kv.Value.ToString("R")).Append('\n');
                if (bd != null) foreach (KeyValuePair<string, bool> kv in bd) sb.Append("B\t").Append(Clean(kv.Key)).Append('\t').Append(kv.Value ? "1" : "0").Append('\n');
                if (sd != null) foreach (KeyValuePair<string, string> kv in sd) sb.Append("S\t").Append(Clean(kv.Key)).Append('\t').Append(Clean(kv.Value)).Append('\n');
            }
            sb.Append("VARS_END\n");
            return sb.ToString();
        }

        static string DumpEffectsCommand()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("EFFECTS_BEGIN\n");
            Combatant pl = GetPlayer();
            if (pl == null) { sb.Append("EFFECTS_END\n"); return sb.ToString(); }
            try
            {
                sb.Append("PLAYER\t").Append(Clean(pl.GetName())).Append("\tTIME\t").Append(Time.time.ToString("R")).Append('\n');
                FieldInfo statusField = typeof(Combatant).GetField("status", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object status = statusField == null ? null : statusField.GetValue(pl);
                if (status == null) status = pl.Status;
                PropertyInfo effProp = status.GetType().GetProperty("Effects", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object eff = effProp == null ? null : effProp.GetValue(status, null);
                if (eff != null)
                {
                    BindingFlags bfe = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    FieldInfo colField = eff.GetType().GetField("effect", bfe);
                    object col = colField == null ? null : colField.GetValue(eff);
                    FieldInfo listField = col == null ? null : col.GetType().GetField("list", bfe);
                    System.Collections.IEnumerable list = listField == null ? null : listField.GetValue(col) as System.Collections.IEnumerable;
                    if (list != null)
                    {
                        int activeIdx = 0;
                        foreach (object seObj in list)
                        {
                            StatusEffect se = seObj as StatusEffect;
                            if (se == null) continue;
                            string nm = "";
                            try { nm = se.GetName(); } catch { }
                            BindingFlags ef = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                            FieldInfo fReal = typeof(StatusEffect).GetField("realID", ef);
                            FieldInfo fEnd = typeof(StatusEffect).GetField("endAfter", ef);
                            FieldInfo fTime = typeof(StatusEffect).GetField("timestamp", ef);
                            FieldInfo fGuid = typeof(StatusEffect).GetField("guid", ef);
                            object ovReal = fReal == null ? null : fReal.GetValue(se);
                            object ovEnd = fEnd == null ? null : fEnd.GetValue(se);
                            object ovTime = fTime == null ? null : fTime.GetValue(se);
                            object ovGuid = fGuid == null ? null : fGuid.GetValue(se);
                            sb.Append("E\t").Append(ovReal).Append('\t').Append(Clean(nm))
                              .Append("\tendAfter=").Append(ovEnd)
                              .Append("\ttimestamp=").Append(ovTime)
                              .Append("\tguid=").Append(Clean(Convert.ToString(ovGuid))).Append('\n');
                            DumpValue(sb, "activeEffect[" + activeIdx + "]", se, 0, 3);
                            activeIdx++;
                        }
                    }
                }
                sb.Append("STATUS_DUMP_BEGIN\n");
                DumpValue(sb, "status", status, 0, 3);
                sb.Append("STATUS_DUMP_END\n");
            }
            catch (Exception ex) { sb.Append("ERR\t").Append(Clean(ex.Message)).Append('\n'); }
            sb.Append("EFFECTS_END\n");
            return sb.ToString();
        }

        static string BuildCatalog()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("CATALOG_BEGIN\n");
            if (ORK.Items != null)
            {
                int count = ORK.Items.Count;
                for (int i = 0; i < count; i++)
                {
                    Item item = null;
                    string name = null;
                    try { item = ORK.Items.Get(i); } catch { }
                    try { name = ORK.Items.GetName(i); } catch { }
                    if (item == null && string.IsNullOrEmpty(name)) continue;
                    if (string.IsNullOrEmpty(name) && item != null)
                    {
                        try { name = item.GetTypeContent().GetName(); } catch { }
                    }
                    if (string.IsNullOrEmpty(name)) name = "(未命名 " + i + ")";
                    int stack = -1, qtyLimit = -1;
                    int itemType = -1;
                    try { stack = item.StackLimit; } catch { }
                    try { qtyLimit = item.QuantityLimit; } catch { }
                    try { itemType = item.itemType; } catch { }
                    string desc = "";
                    try { desc = item.GetDescription(); } catch { }
                    string icon = GetIconName(item);
                    if (!IsUsefulCatalogEntry(name, icon, desc)) continue;
                    sb.Append("ITEM\t").Append(i).Append('\t').Append(Clean(name)).Append('\t').Append(stack).Append('\t').Append(qtyLimit).Append('\t').Append(itemType).Append('\t').Append(Clean(icon)).Append('\t').Append(Clean(desc)).Append('\n');
                }
            }
            sb.Append("CATALOG_END\n");
            return sb.ToString();
        }

        static bool IsUsefulCatalogEntry(string name, string icon, string desc)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.StartsWith("(未命名", StringComparison.Ordinal)) return false;
            if (name.Equals("debug", StringComparison.OrdinalIgnoreCase)) return false;
            if (name.IndexOf("デバッグ", StringComparison.Ordinal) >= 0) return false;
            string[] generic = new string[] { "材料", "食物", "奥义书/菜谱", "探索用品", "遗物", "未鉴定品", "重要项目", "物品", "强化材料", "奖章", "药" };
            foreach (string g in generic)
            {
                if (name == g) return !string.IsNullOrEmpty(icon) || !string.IsNullOrEmpty(desc);
            }
            return true;
        }

        static string GetIconName(Item item)
        {
            try
            {
                object icon = item.GetIcon();
                if (icon == null) return "";
                UnityEngine.Object uo = icon as UnityEngine.Object;
                if (uo != null) return Clean(uo.name);
                return Clean(icon.ToString());
            }
            catch { return ""; }
        }

        static string BuildCatalog2()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("CATALOG2_BEGIN\n");
            if (ORK.Items != null)
            {
                int count = ORK.Items.Count;
                for (int i = 0; i < count; i++)
                {
                    Item item = null;
                    string name = null;
                    try { item = ORK.Items.Get(i); } catch { }
                    try { name = ORK.Items.GetName(i); } catch { }
                    if (item == null && string.IsNullOrEmpty(name)) continue;
                    if (string.IsNullOrEmpty(name) && item != null) { try { name = item.GetTypeContent().GetName(); } catch { } }
                    if (string.IsNullOrEmpty(name)) name = "(未命名 " + i + ")";
                    string desc = "";
                    try { desc = item.GetDescription(); } catch { }
                    int stack = -1, qtyLimit = -1, itemType = -1;
                    string price = "";
                    try { stack = item.StackLimit; } catch { }
                    try { qtyLimit = item.QuantityLimit; } catch { }
                    try { price = Clean(item.price == null ? "" : item.price.ToString()); } catch { }
                    try { itemType = item.itemType; } catch { }
                    string icon = GetIconName(item);
                    sb.Append("ITEM\t").Append(i).Append('\t').Append(Clean(name)).Append('\t').Append(stack).Append('\t').Append(qtyLimit).Append('\t').Append(itemType).Append('\t').Append(price).Append('\t').Append(icon).Append('\t').Append(Clean(desc)).Append('\n');
                }
            }
            sb.Append("CATALOG2_END\n");
            return sb.ToString();
        }

        static bool IsConsumableSafe(StatusValue sv)
        {
            try { return sv.IsConsumable(); } catch { return false; }
        }
        static int StatusValueSafe(StatusValue sv) { try { return sv.GetValue(); } catch { return 0; } }
        static int StatusMaxSafe(StatusValue sv) { try { return sv.GetMaxValue(); } catch { return 0; } }
        static int StatusMinSafe(StatusValue sv) { try { return sv.GetMinValue(); } catch { return 0; } }

        static string BuildStatuses()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("STATUSES_BEGIN\n");
            Combatant pl = GetPlayer();
            if (pl == null) { sb.Append("STATUSES_END\n"); return sb.ToString(); }
            CombatantStatus st = pl.Status;
            int count = 0;
            try { count = ORK.StatusValues == null ? 0 : ORK.StatusValues.Count; } catch { }
            bool[] consumed = new bool[count];
            try
            {
                int level = st.Level;
                int maxLevel = st.MaxLevel;
                if (maxLevel < 1) maxLevel = 9999;
                sb.Append("STATUS\t-2\t-1\t等级\t").Append(level).Append('\t').Append(maxLevel).Append("\t1\tLEVEL\n");
            }
            catch (Exception ex) { Log("BuildStatuses level error: " + ex.Message); }
            try
            {
                for (int i = 0; i < count; i++)
                {
                    StatusValueSetting setting = null;
                    try { setting = ORK.StatusValues.Get(i); } catch { }
                    if (setting == null) continue;
                    if (IsConsumableSafe(st[i]) && setting.maxStatusID >= 0 && setting.maxStatusID < count && setting.maxStatusID != i)
                    {
                        int maxId = setting.maxStatusID;
                        consumed[maxId] = true;
                        consumed[i] = true;
                        StatusValue cur = st[i];
                        StatusValue mx = st[maxId];
                        string name = GetStatusName(i);
                        int curVal = StatusValueSafe(cur);
                        int maxVal = StatusValueSafe(mx);
                        sb.Append("STATUS\t").Append(i).Append('\t').Append(maxId).Append('\t').Append(Clean(name)).Append('\t').Append(curVal).Append('\t').Append(maxVal).Append('\t').Append(1).Append("\tPAIR\n");
                    }
                }
            }
            catch (Exception ex) { Log("BuildStatuses pairs error: " + ex.Message); }
            try
            {
                for (int i = 0; i < count; i++)
                {
                    if (consumed[i]) continue;
                    StatusValue sv = null;
                    try { sv = st[i]; } catch { }
                    if (sv == null) continue;
                    string name = GetStatusName(i);
                    if (string.IsNullOrEmpty(name) || name.StartsWith("ORKFramework.")) continue;
                    int curVal = StatusValueSafe(sv);
                    int maxVal = StatusMaxSafe(sv);
                    sb.Append("STATUS\t").Append(i).Append("\t-1\t").Append(Clean(name)).Append('\t').Append(curVal).Append('\t').Append(maxVal).Append('\t').Append(1).Append("\tSINGLE\n");
                }
            }
            catch (Exception ex) { Log("BuildStatuses singles error: " + ex.Message); }
            sb.Append("STATUSES_END\n");
            return sb.ToString();
        }

        static string GetStatusName(int id)
        {
            string name = null;
            try { name = ORK.StatusValues.GetName(id); } catch { }
            if (string.IsNullOrEmpty(name)) { try { name = ORK.StatusValues.Get(id).GetName(); } catch { } }
            return name;
        }

        static int ClampStatusValue(StatusValue sv, int value)
        {
            if (value < 1) value = 1;
            int cap = StatusMaxSafe(sv);
            if (cap < 1) cap = 9999;
            if (value > cap) value = cap;
            return value;
        }

        static int SetNormalEffective(CombatantStatus st, StatusValue sv, int value)
        {
            value = ClampStatusValue(sv, value);
            int oldValue = StatusValueSafe(sv);
            int oldBase = sv.GetBaseValue();
            int bonus = oldValue - oldBase;
            int targetBase = value - bonus;
            if (targetBase < 0) targetBase = 0;
            sv.SetBaseValue(targetBase);
            sv.Set(targetBase, value);
            st.MarkStatusBoundsCheck();
            return value;
        }

        static void SetConsumableCurrent(StatusValue sv, int value)
        {
            if (sv == null) return;
            if (value < 1) value = 1;
            int max = StatusMaxSafe(sv);
            if (max < 1) max = 9999;
            if (value > max) value = max;
            int oldBase = sv.GetBaseValue();
            sv.Set(oldBase, value);
        }

        static void QueueStatusFollowup(int statusId, int value)
        {
            StatusFollowup f = new StatusFollowup();
            f.StatusId = statusId;
            f.Value = value;
            f.FramesLeft = 10;
            _statusFollowups.Add(f);
        }

        static void ProcessStatusFollowups()
        {
            if (_statusFollowups.Count == 0) return;
            Combatant pl = GetPlayer();
            if (pl == null) { _statusFollowups.Clear(); return; }
            for (int i = _statusFollowups.Count - 1; i >= 0; i--)
            {
                StatusFollowup f = _statusFollowups[i];
                f.FramesLeft--;
                try
                {
                    StatusValue sv = null;
                    try { sv = pl.Status[f.StatusId]; } catch { }
                    if (sv != null) SetConsumableCurrent(sv, f.Value);
                }
                catch { }
                f.FramesLeft--;
                if (f.FramesLeft <= 0) _statusFollowups.RemoveAt(i);
            }
        }

        static StatusValue GetStatusById(CombatantStatus st, int id)
        {
            try { return st[id]; } catch { return null; }
        }

        static StatusValueSetting GetSettingById(int id)
        {
            try { return ORK.StatusValues.Get(id); } catch { return null; }
        }

        static string SetPairCommand(string[] p)
        {
            if (p.Length < 5) return "ERR\targs";
            int curId = ParseInt(p[1], -1);
            int maxId = ParseInt(p[2], -1);
            int cur = ParseInt(p[3], int.MinValue);
            int max = ParseInt(p[4], int.MinValue);
            if (curId < 0 || maxId < 0 || cur == int.MinValue || max == int.MinValue) return "ERR\targs";
            if (cur < 1) cur = 1;
            if (max < 1) max = 1;
            Combatant pl = GetPlayer();
            if (pl == null) return "ERR\tno_player";
            CombatantStatus st = pl.Status;
            StatusValue curSv = GetStatusById(st, curId);
            StatusValue maxSv = GetStatusById(st, maxId);
            if (curSv == null || maxSv == null) return "ERR\tbad_status";
            try
            {
                int actualMax = SetNormalEffective(st, maxSv, max);
                if (cur > actualMax) cur = actualMax;
                QueueStatusFollowup(curId, cur);
                return "OK\t" + cur + "\t" + actualMax;
            }
            catch (Exception ex) { return "ERR\t" + Clean(ex.Message); }
        }

        static string SetStatusCommand(string[] p)
        {
            if (p.Length < 3) return "ERR\targs";
            int id = ParseInt(p[1], -100);
            int value = ParseInt(p[2], int.MinValue);
            if (id < -2 || id == -1 || value == int.MinValue) return "ERR\targs";
            if (value < 1) value = 1;
            Combatant pl = GetPlayer();
            if (pl == null) return "ERR\tno_player";
            CombatantStatus st = pl.Status;
            if (id == -2)
            {
                try
                {
                    int oldLevel = st.Level;
                    int maxLevel = st.MaxLevel;
                    if (maxLevel < 1) maxLevel = 9999;
                    if (value > maxLevel) value = maxLevel;
                    st.Level = value;
                    if (value < oldLevel)
                    {
                        // ORK auto-levels again from retained EXP; clear EXP so a deliberate downgrade sticks.
                        StatusValue expSv = GetStatusById(st, 11);
                        if (expSv != null)
                        {
                            int oldBase = expSv.GetBaseValue();
                            expSv.Set(oldBase, 0);
                        }
                    }
                    try { st.MarkResetStatus(); st.MarkStatusBoundsCheck(); } catch { }
                    return "OK\t" + value;
                }
                catch (Exception ex) { return "ERR\t" + Clean(ex.Message); }
            }
            StatusValue sv = GetStatusById(st, id);
            if (sv == null) return "ERR\tbad_status";
            StatusValueSetting setting = GetSettingById(id);
            if (setting == null) return "ERR\tbad_setting";
            try
            {
                if (IsConsumableSafe(sv))
                {
                    SetConsumableCurrent(sv, value);
                }
                else
                {
                    value = SetNormalEffective(st, sv, value);
                }
                return "OK\t" + value;
            }
            catch (Exception ex) { return "ERR\t" + Clean(ex.Message); }
        }

        static string AddExpCommand(string[] p)
        {
            if (p.Length < 2) return "ERR\targs";
            int amount = ParseInt(p[1], -1);
            if (amount < 1) return "ERR\targs";
            if (amount > 9999999) amount = 9999999;
            Combatant pl = GetPlayer();
            if (pl == null) return "ERR\tno_player";
            CombatantStatus st = pl.Status;
            StatusValue sv = GetStatusById(st, 11);
            if (sv == null) return "ERR\tno_exp_status";
            try
            {
                int before = StatusValueSafe(sv);
                try { sv.SetValue(amount, false, false, false, false, null); } catch { }
                int after = StatusValueSafe(sv);
                if (after == before)
                {
                    // Fallback when the game's change handler rejects a null source.
                    sv.Set(sv.GetBaseValue(), before + amount);
                }
                return "OK\t" + StatusValueSafe(sv);
            }
            catch (Exception ex) { return "ERR\t" + Clean(ex.Message); }
        }

        static string AddItemCommand(string[] p)
        {
            if (p.Length < 3) return "ERR\targs";
            int id = ParseInt(p[1], -1);
            int qty = ParseInt(p[2], -1);
            if (id < 0 || qty < 1) return "ERR\targs";
            if (qty > 9999) qty = 9999;
            Combatant pl = GetPlayer();
            if (pl == null) return "ERR\tno_player";
            if (pl.Inventory == null) return "ERR\tno_inventory";
            Item item = null;
            try { item = ORK.Items.Get(id); } catch { }
            if (item == null) return "ERR\tbad_item";
            try
            {
                ItemShortcut shortcut = new ItemShortcut(id, qty);
                bool ok = pl.Inventory.Add(shortcut, true, false, true);
                return (ok ? "OK\t" : "ERR\tinventory_rejected\t") + id + "\t" + qty;
            }
            catch (Exception ex) { return "ERR\t" + Clean(ex.Message); }
        }

        static string BuildCurrencies()
        {
            Combatant pl = GetPlayer();
            if (pl == null) return "ERR\tno_player";
            if (pl.Inventory == null) return "ERR\tno_inventory";
            StringBuilder sb = new StringBuilder();
            sb.Append("CURRENCIES_BEGIN\n");
            int count = 2;
            try { if (ORK.Currencies != null && ORK.Currencies.Count > count) count = ORK.Currencies.Count; } catch { count = 2; }
            if (count > 16) count = 16;
            for (int i = 0; i < count; i++)
            {
                string name = "";
                try { name = ORK.Currencies.GetName(i); } catch { }
                int value = 0;
                try { value = pl.Inventory.GetMoney(i); } catch { }
                sb.Append("CURRENCY\t").Append(i).Append('\t').Append(Clean(name)).Append('\t').Append(value).Append('\n');
            }
            sb.Append("CURRENCIES_END\n");
            return sb.ToString();
        }

        static string SetMoneyCommand(string[] p)
        {
            if (p.Length < 3) return "ERR\targs";
            int id = ParseInt(p[1], -1);
            int value = ParseInt(p[2], -1);
            if (id < 0 || value < 0) return "ERR\targs";
            if (value > 999999999) value = 999999999;
            Combatant pl = GetPlayer();
            if (pl == null) return "ERR\tno_player";
            if (pl.Inventory == null) return "ERR\tno_inventory";
            try
            {
                pl.Inventory.SetMoney(id, value, false, false);
                int now = pl.Inventory.GetMoney(id);
                return "OK\t" + now;
            }
            catch (Exception ex) { return "ERR\t" + Clean(ex.Message); }
        }
    }

    [HarmonyPatch(typeof(VariableHandler), "GetFloat")]
    public static class VariableGetFloatPatch
    {
        public static void Postfix(string key, ref float __result)
        {
            try { if (TrainerRuntime.IsFastFish() && key == "uki_hit") __result = 1f; } catch { }
        }
    }

    [HarmonyPatch(typeof(VariableHandler), "CheckFloat")]
    public static class VariableCheckFloatPatch
    {
        public static void Postfix(string key, ref bool __result)
        {
            try { if (TrainerRuntime.IsFastFish() && key == "uki_hit") __result = true; } catch { }
        }
    }

    [HarmonyPatch(typeof(CombatantObject), "GetMoveSpeed")]
    public static class MoveSpeedPatch
    {
        public static void Postfix(CombatantObject __instance, ref float __result)
        {
            try
            {
                float m = TrainerRuntime.MoveMultiplier;
                if (m != 1f && TrainerRuntime.IsPlayerObject(__instance)) __result *= m;
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(GameHandler), "Tick")]
    public static class GameTickPatch
    {
        public static void Postfix()
        {
            try { TrainerRuntime.Tick(); } catch { }
        }
    }

    [HarmonyPatch(typeof(ButtonPlayerController), "Update")]
    public static class ControllerUpdateFallbackPatch
    {
        public static void Postfix()
        {
            try { TrainerRuntime.Tick(); } catch { }
        }
    }
}
