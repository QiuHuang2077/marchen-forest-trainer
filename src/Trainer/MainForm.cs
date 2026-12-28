using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MarchenTrainer
{
    public class MainForm : Form
    {
        const string RuntimeVersion = "runtime_v15";
        const int AcornCurrencyId = 0;
        const int SilverCurrencyId = 2;
        const int BattlePointsCurrencyId = 4;
        const string RepoUrl = "https://github.com/QiuHuang2077/marchen-forest-trainer";
        class TextBinding { public Control Control; public string Key; }
        readonly List<TextBinding> textBindings = new List<TextBinding>();
        string connectionStatusKey = "status.unconnected";
        int versionCheckState = 0;
        string latestVersionText = null;
        FlatIconButton btnLang, btnGithub, btnRickroll;
        Bitmap rickrollBitmap, flagZhBitmap, flagTwBitmap, flagEnBitmap, flagJaBitmap, flagKoBitmap, githubBitmap;
        ScrollingLabel lblVersion;
        int connectedPid = 0;
        readonly HelperClient client = new HelperClient();
        bool suppressEvents;
        bool busy;
        bool elevatedRetry;
        bool syncingMove;
        bool syncingTime;
        bool syncingMoney;
        volatile bool pingInFlight;
        volatile bool currencyLoading;
        volatile bool statusLoading;
        volatile bool catalogLoading;
        string pendingAttrMessage;

        Label lblConnection;
        Label lblMoveLabel, lblMoveSuffix, lblTimeLabel, lblTimeSuffix;
        Label lblSearch, lblCategory, lblQuantity, lblAcorn, lblCoin;
        Button btnConnect;
        Button btnMaxGame;
        CheckBox chkTopMost;
        CheckBox chkFastFish;
        CheckBox chkHolyWater;
        ThemedNumericBox numMove;
        ThemedNumericBox numTime;
        ThemedNumericBox numAcorn;
        ThemedNumericBox numCoin;
        ThemedNumericBox numQty;
        ComboBox cboCategory;
        ItemGridControl itemGrid;
        Panel pageHost;
        int currentTab;
        TabHeaderButton btnTabMain, btnTabAttr, btnTabItem;
        ToolTip itemTip;
        Bitmap bgBitmap, iconBitmap;
        Bitmap bgClientBitmap, bgPagesBitmap;
        bool bgLayoutApplied;
        int[] categoryTypes = new int[] { 0, 5, 19, 11, 13, 10, 12, 18, 22, 23, -1 };
        readonly string[] categoryKeys = new string[] { "category.medicine", "category.materials", "category.food", "category.explore", "category.books", "category.relics", "category.unidentified", "category.tools", "category.medals", "category.ingots", "category.other" };
        string[] categoryNames = new string[11];
        bool suppressItemEvents;
        public bool DisableAutoConnect;
        bool catalogRequested;
        bool attrLoaded;
        Panel tabMain, tabAttr, tabItem;
        ThemedCard gFish, gMove, gTime;
        ThemedCard gHoly, gCurrency;
        ThemedFootnote footMain;
        RoundedPanel tabTrack;
        RoundedPanel attrHeadBg, itemHeadBg;
        ThemedNumericBox numBattlePoints;
        ThemedButton btnApplyBattlePoints;
        int battlePointsValue = 0;
        Button btnRefreshAttrs, btnReloadItems;
        ThemedTextBox txtSearch;
        Label lblItemStatus;
        Label lblAttrStatus;
        Label lblMoveNow;
        Label lblTimeNow;
        BufferedFlowLayoutPanel attrPanel;
        System.Windows.Forms.Timer healthTimer;
        List<ItemInfo> catalog = new List<ItemInfo>();
        List<ItemInfo> filtered = new List<ItemInfo>();

        public MainForm() : this(false) { }
        public MainForm(bool elevatedRetry)
        {
            this.elevatedRetry = elevatedRetry;
            LoadLanguagePreference();
            LoadCategoryNames();
            BuildUi();
            LoadUiSettings();
            ApplyLanguageLayout();
            healthTimer = new System.Windows.Forms.Timer();
            healthTimer.Interval = 1000;
            healthTimer.Tick += delegate
            {
                if (busy || !client.Connected || pingInFlight) return;
                pingInFlight = true;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    bool ok = false;
                    try { ok = client.Ping(); } catch { }
                    Ui(delegate
                    {
                        pingInFlight = false;
                        if (!client.Connected) return;
                        if (!ok) HandleConnectionLost();
                        else if (connectedPid > 0) ApplyGameTitleSuffix();
                    });
                });
            };
            healthTimer.Start();
            this.Shown += delegate
            {
                Native.SetRedraw(this.Handle, false);
                try
                {
                    ApplyBackgroundLayout();
                    LayoutDynamicControls();
                }
                finally
                {
                    Native.SetRedraw(this.Handle, true);
                }
                this.Invalidate(true);
                this.Update();
                if (btnRickroll != null) btnRickroll.BringToFront();
                if (btnLang != null) btnLang.BringToFront();
                if (btnGithub != null) btnGithub.BringToFront();
                if (tabTrack != null) tabTrack.SendToBack();
                if (tabMain != null) tabMain.BringToFront();
                StartVersionCheck();
                if (!DisableAutoConnect) BeginInvoke(new Action(delegate { ConnectGame(true); }));
            };
        }

        void BuildUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Text = L.Get("window.title");
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1024, 576);
            MinimumSize = new Size(1024, 576);
            MaximumSize = new Size(1024, 576);
            Font = Theme.BodyFont;
            ForeColor = Theme.Text;
            BackColor = Theme.PageFallback;
            bgBitmap = LoadEmbeddedImage("bg.jpg");
            iconBitmap = LoadEmbeddedImage("icon.png");
            rickrollBitmap = LoadEmbeddedImage("rickroll.jpg");
            flagZhBitmap = LoadEmbeddedImage("flag_zh.png");
            flagTwBitmap = LoadEmbeddedImage("flag_tw.png");
            flagEnBitmap = LoadEmbeddedImage("flag_en.png");
            flagJaBitmap = LoadEmbeddedImage("flag_ja.png");
            flagKoBitmap = LoadEmbeddedImage("flag_ko.png");
            githubBitmap = LoadEmbeddedImage("github.png");
            if (bgBitmap != null)
            {
                bgClientBitmap = ScaleImage(bgBitmap, ClientSize.Width, ClientSize.Height);
                using (Graphics wg = Graphics.FromImage(bgClientBitmap))
                using (SolidBrush warm = new SolidBrush(Color.FromArgb(40, 255, 241, 211)))
                    wg.FillRectangle(warm, 0, 0, bgClientBitmap.Width, bgClientBitmap.Height);
                BackgroundImage = bgClientBitmap;
                BackgroundImageLayout = ImageLayout.None;
            }
            if (iconBitmap != null) Icon = Icon.FromHandle(iconBitmap.GetHicon());

            Panel top = new ThemedTopPanel();
            top.Location = new Point(0, 0);
            top.Size = new Size(ClientSize.Width, 46);
            top.BackColor = Color.Transparent;
            AttachDrag(top);

            PictureBox iconBox = new PictureBox();
            iconBox.Image = iconBitmap;
            iconBox.SizeMode = PictureBoxSizeMode.Zoom;
            iconBox.Location = new Point(10, 8);
            iconBox.Size = new Size(28, 28);
            iconBox.BackColor = Color.Transparent;
            AttachDrag(iconBox);
            top.Controls.Add(iconBox);

            Label title = new Label();
            Bind(title, "title.bar");
            title.ForeColor = Theme.TitleText;
            title.Font = Theme.TitleFont;
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            title.Location = new Point(46, 10);
            AttachDrag(title);
            top.Controls.Add(title);

            lblConnection = new Label();
            lblConnection.Text = L.Get("status.unconnected");
            lblConnection.ForeColor = Theme.StatusOffline;
            lblConnection.BackColor = Color.Transparent;
            lblConnection.Font = Theme.BodyFont;
            lblConnection.AutoSize = true;
            lblConnection.Location = new Point(505, 17);
            top.Controls.Add(lblConnection);

            chkTopMost = new ThemedCheckBox();
            Bind(chkTopMost, "top.topmost");
            chkTopMost.ForeColor = Theme.Text;
            chkTopMost.BackColor = Color.Transparent;
            chkTopMost.AutoSize = true;
            chkTopMost.Location = new Point(350, 15);
            chkTopMost.Checked = true;
            chkTopMost.CheckedChanged += delegate { this.TopMost = chkTopMost.Checked; };
            top.Controls.Add(chkTopMost);

            ThemedButton maxBtn = new ThemedButton();
            maxBtn.Kind = ThemeButtonKind.Secondary;
            btnMaxGame = maxBtn;
            Bind(btnMaxGame, "btn.maximize_game");
            btnMaxGame.Size = new Size(125, 30);
            btnMaxGame.Location = new Point(730, 8);
            btnMaxGame.Click += delegate
            {
                if (!client.Connected)
                {
                    AppDialog.Show(this, L.Get("dialog.connect_first"), bgClientBitmap, iconBitmap);
                    return;
                }
                try
                {
                    string r = client.Send("MAXWINDOW");
                    Diag.Log("MAXWINDOW -> " + r);
                    if (!r.StartsWith("OK")) AppDialog.Show(this, L.F("panel.maximize_failed", r), bgClientBitmap, iconBitmap);
                }
                catch (Exception ex)
                {
                    Diag.Log("MAXWINDOW failed: " + ex.Message);
                    HandleConnectionLost();
                }
            };
            top.Controls.Add(btnMaxGame);

            ThemedButton connBtn = new ThemedButton();
            connBtn.Kind = ThemeButtonKind.Primary;
            btnConnect = connBtn;
            btnConnect.Text = L.Get("btn.connect_game");
            btnConnect.Size = new Size(120, 30);
            btnConnect.Location = new Point(595, 8);
            btnConnect.Click += delegate { if (client.Connected) DisconnectGame(true); else ConnectGame(false); };
            top.Controls.Add(btnConnect);

            ThemedButton btnMin = new ThemedButton();
            btnMin.Kind = ThemeButtonKind.WindowCtl;
            btnMin.Text = "−";
            btnMin.Location = new Point(946, 8);
            btnMin.Size = new Size(28, 30);
            btnMin.Font = Theme.BodyFont;
            btnMin.TabStop = false;
            btnMin.Click += delegate { this.WindowState = FormWindowState.Minimized; };
            top.Controls.Add(btnMin);

            ThemedButton btnClose = new ThemedButton();
            btnClose.Kind = ThemeButtonKind.WindowCtl;
            btnClose.Text = "×";
            btnClose.Location = new Point(980, 7);
            btnClose.Size = new Size(30, 32);
            btnClose.Font = Theme.TitleFont;
            btnClose.TabStop = false;
            btnClose.Click += delegate { this.Close(); };
            top.Controls.Add(btnClose);

            Controls.Add(top);
            top.BringToFront();
            this.TopMost = true;

            pageHost = new Panel();
            pageHost.Location = new Point(0, 80);
            pageHost.Size = new Size(ClientSize.Width, ClientSize.Height - 80);
            pageHost.BackColor = Theme.PageFallback;
            Controls.Add(pageHost);

            tabMain = new Panel();
            tabAttr = new Panel();
            tabItem = new Panel();
            foreach (Panel tp in new Panel[] { tabMain, tabAttr, tabItem })
            {
                tp.Location = Point.Empty;
                tp.Size = pageHost.ClientSize;
                tp.BackColor = Theme.PageFallback;
                pageHost.Controls.Add(tp);
            }
            tabAttr.Visible = false;
            tabItem.Visible = false;

            tabTrack = new RoundedPanel();
            tabTrack.Location = new Point(8, 48);
            tabTrack.Size = new Size(300, 31);
            tabTrack.FillColor = Theme.TabTrack;
            tabTrack.Radius = 10;
            Controls.Add(tabTrack);
            tabTrack.BringToFront();

            btnTabMain = new TabHeaderButton();
            Bind(btnTabMain, "tab.main");
            btnTabMain.Location = new Point(4, 1);
            btnTabMain.Font = Theme.TabFont;
            btnTabMain.Click += delegate { SelectTab(0); };
            btnTabAttr = new TabHeaderButton();
            Bind(btnTabAttr, "tab.attr");
            btnTabAttr.Location = new Point(102, 1);
            btnTabAttr.Font = btnTabMain.Font;
            btnTabAttr.Click += delegate { SelectTab(1); };
            btnTabItem = new TabHeaderButton();
            Bind(btnTabItem, "tab.items");
            btnTabItem.Location = new Point(200, 1);
            btnTabItem.Font = btnTabMain.Font;
            btnTabItem.Click += delegate { SelectTab(2); };
            tabTrack.Controls.Add(btnTabMain);
            tabTrack.Controls.Add(btnTabAttr);
            tabTrack.Controls.Add(btnTabItem);
            btnTabMain.Selected = true;
            btnTabMain.BringToFront();
            btnTabAttr.BringToFront();
            btnTabItem.BringToFront();

            BuildMainTab(tabMain);
            BuildAttrTab(tabAttr);
            BuildItemTab(tabItem);
            currentTab = 0;

            btnRickroll = new FlatIconButton();
            btnRickroll.IconImage = rickrollBitmap;
            btnRickroll.Location = new Point(972, 43);
            btnRickroll.Size = new Size(32, 32);
            btnRickroll.Click += delegate
            {
                try
                {
                    string url = GetRickrollUrl();
                    Diag.Log("Open rickroll video: " + url);
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch (Exception ex) { Diag.Log("Open link failed: " + ex.Message); }
            };
            Controls.Add(btnRickroll);
            btnRickroll.BringToFront();

            btnLang = new FlatIconButton();
            btnLang.Location = new Point(932, 43);
            btnLang.Size = new Size(32, 32);
            btnLang.IconImage = GetLanguageFlag();
            btnLang.Click += delegate
            {
                L.Toggle();
                SaveUiSettings();
                ApplyLanguage();
            };
            Controls.Add(btnLang);
            btnLang.BringToFront();

            btnGithub = new FlatIconButton();
            btnGithub.Location = new Point(892, 43);
            btnGithub.Size = new Size(32, 32);
            btnGithub.IconImage = githubBitmap;
            btnGithub.Click += delegate
            {
                try
                {
                    Diag.Log("Open GitHub repository");
                    Process.Start(new ProcessStartInfo(RepoUrl) { UseShellExecute = true });
                }
                catch (Exception ex) { Diag.Log("Open GitHub link failed: " + ex.Message); }
            };
            Controls.Add(btnGithub);
            btnGithub.BringToFront();

            lblVersion = new ScrollingLabel();
            lblVersion.Location = new Point(664, 45);
            lblVersion.Size = new Size(220, 26);
            Controls.Add(lblVersion);
            lblVersion.BringToFront();
            UpdateVersionLabel();
            btnTabMain.BringToFront();
            btnTabAttr.BringToFront();
            btnTabItem.BringToFront();
        }

        void Bind(Control c, string key)
        {
            c.Text = L.Get(key);
            textBindings.Add(new TextBinding { Control = c, Key = key });
        }

        void Ui(Action action)
        {
            if (action == null || IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                if (IsHandleCreated) { try { BeginInvoke(action); } catch { } }
                return;
            }
            action();
        }

        void LoadCategoryNames()
        {
            for (int i = 0; i < categoryKeys.Length; i++) categoryNames[i] = L.Get(categoryKeys[i]);
        }

        void ReloadCategoryCombo()
        {
            if (cboCategory == null) return;
            int idx = cboCategory.SelectedIndex;
            bool old = suppressItemEvents;
            suppressItemEvents = true;
            cboCategory.Items.Clear();
            for (int i = 0; i < categoryNames.Length; i++) cboCategory.Items.Add(categoryNames[i]);
            cboCategory.SelectedIndex = (idx >= 0 && idx < cboCategory.Items.Count) ? idx : 0;
            suppressItemEvents = old;
        }

        void LoadLanguagePreference()
        {
            try
            {
                if (!File.Exists(UiSettingsPath)) return;
                foreach (string line in File.ReadAllLines(UiSettingsPath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    if (line.Substring(0, eq).Trim() == "language")
                    {
                        L.SetLanguage(line.Substring(eq + 1).Trim());
                        break;
                    }
                }
            }
            catch { }
        }

        void ApplyLanguage()
        {
            Text = L.Get("window.title");
            foreach (TextBinding b in textBindings)
            {
                if (b.Control != null && !b.Control.IsDisposed) b.Control.Text = L.Get(b.Key);
            }
            btnConnect.Text = L.Get(client.Connected ? "btn.disconnect_game" : "btn.connect_game");
            UpdateConnectionLabel();
            UpdateMoveStatusLabel();
            UpdateTimeStatusLabel();
            if (btnLang != null) btnLang.IconImage = GetLanguageFlag();
            LoadCategoryNames();
            ReloadCategoryCombo();
            UpdateVersionLabel();
            ApplyLanguageLayout();
            LayoutDynamicControls();
            if (client.Connected && connectedPid > 0) ApplyGameTitleSuffix();
            if (client.Connected)
            {
                if (currentTab == 1 && attrLoaded) RefreshStatuses(false);
                else if (currentTab == 2)
                {
                    if (catalog.Count > 0) RenderItemCategory();
                    else SetStatusLabel(lblItemStatus, L.Get("item.hint"), false);
                }
            }
            else
            {
                SetStatusLabel(lblAttrStatus, L.Get("attr.status_initial"), false);
                SetStatusLabel(lblItemStatus, L.Get("item.hint"), false);
            }
        }

        Bitmap GetLanguageFlag()
        {
            if (L.Current == "zh-TW") return flagTwBitmap;
            if (L.Current == "en-US") return flagEnBitmap;
            if (L.Current == "ja-JP") return flagJaBitmap;
            if (L.Current == "ko-KR") return flagKoBitmap;
            return flagZhBitmap;
        }

        string GetRickrollUrl()
        {
            if (L.Current == "en-US" || L.Current == "ja-JP" || L.Current == "ko-KR")
                return "https://www.youtube.com/watch?v=dQw4w9WgXcQ";
            return "https://www.bilibili.com/video/BV1GJ411x7h7";
        }

        void ApplyGameTitleSuffix()
        {
            if (connectedPid <= 0) return;
            Native.SetGameTitleSuffix(connectedPid, L.Get("title.game_window_suffix"), L.GetAll("title.game_window_suffix"));
        }

        void ClearGameTitleSuffix()
        {
            if (connectedPid <= 0) return;
            Native.ClearGameTitleSuffix(connectedPid, L.GetAll("title.game_window_suffix"));
        }

        string GetAppVersion()
        {
            Version v = Assembly.GetExecutingAssembly().GetName().Version;
            return string.Format("{0}.{1}.{2}", v.Major, v.Minor, Math.Max(0, v.Build));
        }

        void StartVersionCheck()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                string tag = null;
                try
                {
                    try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers["User-Agent"] = "MarchenTrainer";
                        wc.Encoding = Encoding.UTF8;
                        string json = wc.DownloadString("https://api.github.com/repos/QiuHuang2077/marchen-forest-trainer/releases/latest");
                        Match m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                        if (m.Success) tag = m.Groups[1].Value.TrimStart('v', 'V');
                    }
                }
                catch { }
                try
                {
                    if (string.IsNullOrEmpty(tag)) versionCheckState = 3;
                    else
                    {
                        Version remote;
                        Version local = Assembly.GetExecutingAssembly().GetName().Version;
                        if (!Version.TryParse(tag, out remote)) versionCheckState = 3;
                        else versionCheckState = (remote > local) ? 2 : 1;
                        latestVersionText = tag;
                    }
                    if (!IsDisposed && IsHandleCreated) BeginInvoke(new Action(delegate { UpdateVersionLabel(); }));
                }
                catch { }
            });
        }

        void UpdateVersionLabel()
        {
            if (lblVersion == null || lblVersion.IsDisposed) return;
            string v = GetAppVersion();
            if (versionCheckState == 1) lblVersion.Text = L.F("version.latest", v);
            else if (versionCheckState == 2) lblVersion.Text = L.F("version.outdated", v);
            else if (versionCheckState == 3) lblVersion.Text = L.F("version.failed", v);
            else lblVersion.Text = L.F("version.checking", v);
        }

        Bitmap LoadEmbeddedImage(string name)
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (s == null) return null;
                    using (Image tmp = Image.FromStream(s)) return new Bitmap(tmp);
                }
            }
            catch { return null; }
        }

        Bitmap ScaleImage(Bitmap source, int width, int height)
        {
            Bitmap b = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.DrawImage(source, new Rectangle(0, 0, width, height));
            }
            return b;
        }

        void ApplyBackgroundLayout()
        {
            if (bgLayoutApplied || bgClientBitmap == null || tabMain == null) return;
            try
            {
                Point origin = this.PointToScreen(Point.Empty);
                Point p = pageHost.PointToScreen(Point.Empty);
                int ox = p.X - origin.X;
                int oy = p.Y - origin.Y;
                int w = pageHost.ClientSize.Width;
                int h = pageHost.ClientSize.Height;
                if (w <= 0 || h <= 0) return;
                Rectangle src = new Rectangle(ox, oy, w, h);
                bgPagesBitmap = new Bitmap(w, h);
                using (Graphics g = Graphics.FromImage(bgPagesBitmap))
                {
                    g.Clear(Theme.PageFallback);
                    g.DrawImage(bgClientBitmap, new Rectangle(0, 0, w, h), src, GraphicsUnit.Pixel);
                }
                int bw = bgClientBitmap.Width, bh = bgClientBitmap.Height;
                Color edge = bgClientBitmap.GetPixel(bw / 2, bh - 3);
                pageHost.BackColor = edge;
                foreach (Panel tp in new Panel[] { tabMain, tabAttr, tabItem })
                {
                    tp.BackColor = edge;
                    tp.BackgroundImage = bgPagesBitmap;
                    tp.BackgroundImageLayout = ImageLayout.None;
                }
                bgLayoutApplied = true;
            }
            catch { }
        }

        void AttachDrag(Control c)
        {
            c.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) Native.BeginDrag(this.Handle);
            };
        }

        ThemedCard MakeGroup(string key, int x, int y, int w, int h)
        {
            ThemedCard g = new ThemedCard();
            Bind(g, key);
            g.Location = new Point(x, y);
            g.Size = new Size(w, h);
            g.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            return g;
        }

        void BuildMainTab(Panel page)
        {
            gFish = MakeGroup("group.fishing", 20, 4, 984, 72);
            page.Controls.Add(gFish);
            chkFastFish = new ThemedCheckBox();
            Bind(chkFastFish, "fishing.option");
            chkFastFish.AutoSize = true;
            chkFastFish.Location = new Point(16, 29);
            chkFastFish.CheckedChanged += delegate { if (!suppressEvents) SendToggle("FASTFISH", chkFastFish.Checked); };
            gFish.Controls.Add(chkFastFish);
            Label fishNote = new Label();
            Bind(fishNote, "fishing.note");
            fishNote.ForeColor = Theme.Muted;
            fishNote.BackColor = Color.Transparent;
            fishNote.Font = Theme.SmallFont;
            fishNote.AutoSize = true;
            fishNote.Location = new Point(40, 51);
            gFish.Controls.Add(fishNote);

            gMove = MakeGroup("group.move", 20, 80, 984, 92);
            page.Controls.Add(gMove);

            Label lm = new Label();
            lblMoveLabel = lm;
            Bind(lm, "move.multiplier_label");
            lm.ForeColor = Theme.Text;
            lm.BackColor = Color.Transparent;
            lm.Font = Theme.BodyFont;
            lm.AutoSize = true;
            lm.Location = new Point(16, 34);
            gMove.Controls.Add(lm);

            numMove = new ThemedNumericBox();
            numMove.DecimalPlaces = 1;
            numMove.Increment = 0.1m;
            numMove.Minimum = 1.0m;
            numMove.Maximum = 5.0m;
            numMove.Value = 1.0m;
            numMove.Location = new Point(178, 32);
            numMove.Size = new Size(90, 28);
            numMove.ValueChanged += delegate
            {
                if (suppressEvents) return;
                ApplyMove();
            };
            numMove.TextChanged += delegate
            {
                if (suppressEvents || syncingMove) return;
                decimal r;
                if (!TryParseOneDecimal(numMove.Text, 1.0m, 5.0m, out r)) return;
                if (numMove.Value != r)
                {
                    syncingMove = true;
                    numMove.Value = r;
                    syncingMove = false;
                }
                else ApplyMove();
            };
            gMove.Controls.Add(numMove);

            Label lm2 = new Label();
            lblMoveSuffix = lm2;
            Bind(lm2, "move.multiplier_suffix");
            lm2.ForeColor = Theme.Text;
            lm2.BackColor = Color.Transparent;
            lm2.Font = Theme.BodyFont;
            lm2.AutoSize = true;
            lm2.Location = new Point(280, 34);
            gMove.Controls.Add(lm2);

            lblMoveNow = new Label();
            lblMoveNow.Text = L.Get("current.not_applied");
            lblMoveNow.ForeColor = Theme.Muted;
            lblMoveNow.BackColor = Color.Transparent;
            lblMoveNow.Font = Theme.SmallFont;
            lblMoveNow.AutoSize = true;
            lblMoveNow.Location = new Point(34, 60);
            gMove.Controls.Add(lblMoveNow);

            gTime = MakeGroup("group.time", 20, 180, 984, 112);
            page.Controls.Add(gTime);
            Label lt = new Label();
            lblTimeLabel = lt;
            Bind(lt, "time.multiplier_label");
            lt.ForeColor = Theme.Text;
            lt.BackColor = Color.Transparent;
            lt.Font = Theme.BodyFont;
            lt.AutoSize = true;
            lt.Location = new Point(16, 34);
            gTime.Controls.Add(lt);

            numTime = new ThemedNumericBox();
            numTime.DecimalPlaces = 1;
            numTime.Increment = 0.1m;
            numTime.Minimum = 0.5m;
            numTime.Maximum = 5.0m;
            numTime.Value = 1.0m;
            numTime.Location = new Point(145, 30);
            numTime.Size = new Size(90, 28);
            numTime.ValueChanged += delegate
            {
                if (suppressEvents) return;
                ApplyTime();
            };
            numTime.TextChanged += delegate
            {
                if (suppressEvents || syncingTime) return;
                decimal r;
                if (!TryParseOneDecimal(numTime.Text, 0.5m, 5.0m, out r)) return;
                if (numTime.Value != r)
                {
                    syncingTime = true;
                    numTime.Value = r;
                    syncingTime = false;
                }
                else ApplyTime();
            };
            gTime.Controls.Add(numTime);

            Label lt2 = new Label();
            lblTimeSuffix = lt2;
            Bind(lt2, "time.multiplier_suffix");
            lt2.ForeColor = Theme.Text;
            lt2.BackColor = Color.Transparent;
            lt2.Font = Theme.BodyFont;
            lt2.AutoSize = true;
            lt2.Location = new Point(247, 34);
            gTime.Controls.Add(lt2);

            lblTimeNow = new Label();
            lblTimeNow.Text = L.Get("current.not_applied");
            lblTimeNow.ForeColor = Theme.Muted;
            lblTimeNow.BackColor = Color.Transparent;
            lblTimeNow.Font = Theme.SmallFont;
            lblTimeNow.AutoSize = true;
            lblTimeNow.Location = new Point(34, 56);
            gTime.Controls.Add(lblTimeNow);

            Label timeNote = new Label();
            Bind(timeNote, "time.note");
            timeNote.ForeColor = Theme.Muted;
            timeNote.BackColor = Color.Transparent;
            timeNote.Font = Theme.SmallFont;
            timeNote.AutoSize = true;
            timeNote.Location = new Point(34, 74);
            gTime.Controls.Add(timeNote);

            gHoly = MakeGroup("group.holy_water", 20, 300, 984, 50);
            page.Controls.Add(gHoly);
            chkHolyWater = new ThemedCheckBox();
            Bind(chkHolyWater, "holy_water.option");
            chkHolyWater.AutoSize = true;
            chkHolyWater.Location = new Point(16, 24);
            chkHolyWater.CheckedChanged += delegate { if (!suppressEvents) SendToggle("HOLYWATER", chkHolyWater.Checked); };
            gHoly.Controls.Add(chkHolyWater);

            gCurrency = MakeGroup("group.currency", 20, 358, 984, 62);
            page.Controls.Add(gCurrency);
            Label lAcorn = new Label();
            lblAcorn = lAcorn;
            Bind(lAcorn, "currency.acorn");
            lAcorn.ForeColor = Theme.Text;
            lAcorn.BackColor = Color.Transparent;
            lAcorn.Font = Theme.BodyFont;
            lAcorn.AutoSize = true;
            lAcorn.Location = new Point(16, 29);
            gCurrency.Controls.Add(lAcorn);
            numAcorn = new ThemedNumericBox();
            numAcorn.DecimalPlaces = 0;
            numAcorn.Minimum = 0;
            numAcorn.Maximum = 999999999;
            numAcorn.Location = new Point(68, 24);
            numAcorn.Size = new Size(130, 28);
            numAcorn.ValueChanged += delegate { if (!suppressEvents && !syncingMoney) ApplyCurrency(AcornCurrencyId, numAcorn); };
            gCurrency.Controls.Add(numAcorn);
            Label lCoin = new Label();
            lblCoin = lCoin;
            Bind(lCoin, "currency.coin");
            lCoin.ForeColor = Theme.Text;
            lCoin.BackColor = Color.Transparent;
            lCoin.Font = Theme.BodyFont;
            lCoin.AutoSize = true;
            lCoin.Location = new Point(230, 29);
            gCurrency.Controls.Add(lCoin);
            numCoin = new ThemedNumericBox();
            numCoin.DecimalPlaces = 0;
            numCoin.Minimum = 0;
            numCoin.Maximum = 999999999;
            numCoin.Location = new Point(282, 24);
            numCoin.Size = new Size(130, 28);
            numCoin.ValueChanged += delegate { if (!suppressEvents && !syncingMoney) ApplyCurrency(SilverCurrencyId, numCoin); };
            gCurrency.Controls.Add(numCoin);

            footMain = new ThemedFootnote();
            Bind(footMain, "main.footnote");
            footMain.Location = new Point(24, 432);
            page.Controls.Add(footMain);
        }

        void BuildAttrTab(Panel page)
        {
            attrHeadBg = new RoundedPanel();
            attrHeadBg.Location = new Point(12, 8);
            attrHeadBg.Size = new Size(1000, 40);
            attrHeadBg.FillColor = Theme.HeaderStripFill;
            attrHeadBg.BorderColor = Theme.FootnoteBorder;
            attrHeadBg.Radius = 10;
            page.Controls.Add(attrHeadBg);
            lblAttrStatus = new Label();
            lblAttrStatus.UseMnemonic = false;
            lblAttrStatus.Text = L.Get("attr.status_initial");
            lblAttrStatus.AutoSize = true;
            lblAttrStatus.ForeColor = Theme.Muted;
            lblAttrStatus.BackColor = Theme.HeaderStripFill;
            lblAttrStatus.Font = Theme.SmallFont;
            lblAttrStatus.Location = new Point(12, 14);
            attrHeadBg.Controls.Add(lblAttrStatus);

            ThemedButton refreshBtn = new ThemedButton();
            refreshBtn.Kind = ThemeButtonKind.Secondary;
            btnRefreshAttrs = refreshBtn;
            Bind(btnRefreshAttrs, "btn.refresh_attr");
            btnRefreshAttrs.Size = new Size(120, 32);
            btnRefreshAttrs.Location = new Point(870, 6);
            btnRefreshAttrs.Click += delegate { RefreshStatuses(true); LoadCurrencies(false); };
            attrHeadBg.Controls.Add(btnRefreshAttrs);

            attrPanel = new BufferedFlowLayoutPanel();
            attrPanel.Location = new Point(22, 58);
            attrPanel.Size = new Size(948, 422);
            attrPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            attrPanel.AutoScroll = true;
            attrPanel.FlowDirection = FlowDirection.TopDown;
            attrPanel.WrapContents = false;
            attrPanel.BackColor = Theme.AttrPanelSolid;
            attrPanel.Padding = new Padding(12, 10, 12, 10);
            attrPanel.Resize += delegate { AdjustAttrRowWidths(); };
            page.Controls.Add(attrPanel);
            attrHeadBg.SendToBack();
        }

        void BuildItemTab(Panel page)
        {
            itemHeadBg = new RoundedPanel();
            itemHeadBg.Location = new Point(12, 8);
            itemHeadBg.Size = new Size(1000, 78);
            itemHeadBg.FillColor = Theme.HeaderStripFill;
            itemHeadBg.BorderColor = Theme.FootnoteBorder;
            itemHeadBg.Radius = 10;
            page.Controls.Add(itemHeadBg);
            Label ls = new Label();
            lblSearch = ls;
            Bind(ls, "item.search_label");
            ls.AutoSize = true;
            ls.ForeColor = Theme.Text;
            ls.Font = Theme.BodyFont;
            ls.BackColor = Theme.HeaderStripFill;
            ls.Location = new Point(6, 16);
            itemHeadBg.Controls.Add(ls);

            txtSearch = new ThemedTextBox();
            txtSearch.Location = new Point(120, 12);
            txtSearch.Size = new Size(132, 28);
            txtSearch.TextChanged += delegate { if (!suppressItemEvents) RenderItemCategory(); };
            itemHeadBg.Controls.Add(txtSearch);

            Label lcat = new Label();
            lblCategory = lcat;
            Bind(lcat, "item.category_label");
            lcat.AutoSize = true;
            lcat.ForeColor = Theme.Text;
            lcat.Font = Theme.BodyFont;
            lcat.BackColor = Theme.HeaderStripFill;
            lcat.Location = new Point(266, 16);
            itemHeadBg.Controls.Add(lcat);

            cboCategory = new ComboBox();
            cboCategory.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCategory.FlatStyle = FlatStyle.Flat;
            cboCategory.DrawMode = DrawMode.OwnerDrawFixed;
            cboCategory.ItemHeight = 24;
            cboCategory.BackColor = Theme.InputFill;
            cboCategory.ForeColor = Theme.Text;
            cboCategory.Font = Theme.BodyFont;
            cboCategory.Location = new Point(318, 12);
            cboCategory.Size = new Size(165, 30);
            cboCategory.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0) return;
                bool selected = (e.State & DrawItemState.Selected) != 0;
                using (SolidBrush bg = new SolidBrush(selected ? Theme.AccentSoft : Theme.InputFill))
                    e.Graphics.FillRectangle(bg, e.Bounds);
                TextRenderer.DrawText(e.Graphics, cboCategory.Items[e.Index].ToString(), Theme.BodyFont,
                    new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 6, e.Bounds.Height), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            };
            cboCategory.SelectedIndexChanged += delegate
            {
                if (!suppressItemEvents) { RenderItemCategory(); SaveUiSettings(); }
            };
            itemHeadBg.Controls.Add(cboCategory);

            Label lq = new Label();
            lblQuantity = lq;
            Bind(lq, "item.quantity_label");
            lq.AutoSize = true;
            lq.ForeColor = Theme.Text;
            lq.Font = Theme.BodyFont;
            lq.BackColor = Theme.HeaderStripFill;
            lq.Location = new Point(498, 16);
            itemHeadBg.Controls.Add(lq);

            numQty = new ThemedNumericBox();
            numQty.Minimum = 1;
            numQty.Maximum = 9999;
            numQty.Value = 1;
            numQty.Location = new Point(554, 12);
            numQty.Size = new Size(108, 28);
            numQty.ValueChanged += delegate { if (!suppressItemEvents) SaveUiSettings(); };
            itemHeadBg.Controls.Add(numQty);

            ThemedButton reloadBtn = new ThemedButton();
            reloadBtn.Kind = ThemeButtonKind.Secondary;
            btnReloadItems = reloadBtn;
            Bind(btnReloadItems, "btn.refresh_items");
            btnReloadItems.Size = new Size(108, 32);
            btnReloadItems.Location = new Point(848, 10);
            btnReloadItems.Click += delegate { LoadCatalog(true); };
            itemHeadBg.Controls.Add(btnReloadItems);

            lblItemStatus = new Label();
            lblItemStatus.UseMnemonic = false;
            lblItemStatus.Text = L.Get("item.hint");
            lblItemStatus.AutoSize = true;
            lblItemStatus.ForeColor = Theme.Muted;
            lblItemStatus.BackColor = Theme.HeaderStripFill;
            lblItemStatus.Font = Theme.SmallFont;
            lblItemStatus.Location = new Point(12, 52);
            itemHeadBg.Controls.Add(lblItemStatus);

            itemTip = new ToolTip();
            itemTip.AutoPopDelay = 8000;
            itemTip.InitialDelay = 350;
            itemTip.ReshowDelay = 100;

            itemGrid = new ItemGridControl();
            itemGrid.Location = new Point(22, 92);
            itemGrid.Size = new Size(980, 448);
            itemGrid.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            itemGrid.Font = Theme.BodyFont;
            itemGrid.ItemActivated += delegate(ItemInfo it) { GetItemFromButton(it); };
            itemGrid.HoverChanged += delegate(ItemInfo it)
            {
                if (it == null) { itemTip.Hide(itemGrid); return; }
                string tip = "ID " + it.Id + " · " + CategoryNameForType(it.Type);
                if (!string.IsNullOrEmpty(it.Description)) tip += "\r\n" + it.Description;
                itemTip.SetToolTip(itemGrid, tip);
            };
            page.Controls.Add(itemGrid);
            suppressItemEvents = true;
            cboCategory.Items.Clear();
            for (int i = 0; i < categoryNames.Length; i++) cboCategory.Items.Add(categoryNames[i]);
            cboCategory.SelectedIndex = 0;
            suppressItemEvents = false;
            itemHeadBg.SendToBack();
        }

        void LayoutDynamicControls()
        {
            if (tabMain == null || tabAttr == null || tabItem == null) return;
            int w = tabMain.ClientSize.Width;
            if (w > 100)
            {
                gFish.Width = w - 40;
                gMove.Width = w - 40;
                gTime.Width = w - 40;
                gHoly.Width = w - 40;
                gCurrency.Width = w - 40;
            }
            int wa = tabAttr.ClientSize.Width, ha = tabAttr.ClientSize.Height;
            if (wa > 100)
            {
                if (attrHeadBg != null) attrHeadBg.SetBounds(12, 8, Math.Max(320, wa - 24), 40);
                btnRefreshAttrs.Location = new Point(Math.Max(12, attrHeadBg.ClientSize.Width - 10 - btnRefreshAttrs.Width), 6);
                attrPanel.SetBounds(22, 58, Math.Max(320, wa - 44), Math.Max(160, ha - 58 - 16));
            }
            int wi = tabItem.ClientSize.Width, hi = tabItem.ClientSize.Height;
            if (wi > 100)
            {
                if (itemHeadBg != null) itemHeadBg.SetBounds(12, 8, Math.Max(320, wi - 24), 78);
                btnReloadItems.Location = new Point(Math.Max(20, itemHeadBg.ClientSize.Width - 10 - btnReloadItems.Width), 10);
                itemGrid.SetBounds(22, 92, Math.Max(320, wi - 44), Math.Max(150, hi - 92 - 14));
            }
        }

        void ApplyLanguageLayout()
        {
            bool en = L.IsEnglish;
            if (chkTopMost != null)
            {
                chkTopMost.Location = new Point(en ? 320 : 350, 15);
                lblConnection.Location = new Point(en ? 465 : 505, 17);
                btnConnect.Location = new Point(en ? 575 : 595, 8);
                btnMaxGame.Location = new Point(en ? 710 : 730, 8);
                btnMaxGame.Size = new Size(en ? 145 : 125, 30);
            }
            if (btnTabMain != null)
            {
                TabHeaderButton[] tabs = new TabHeaderButton[] { btnTabMain, btnTabAttr, btnTabItem };
                int x = 4;
                int lastRight = 300;
                foreach (TabHeaderButton tb in tabs)
                {
                    int tw = TextRenderer.MeasureText(tb.Text, Theme.TabFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width + 28;
                    if (tw < 92) tw = 92;
                    tb.Location = new Point(x, 1);
                    tb.Size = new Size(tw, 28);
                    x += tw + 6;
                    lastRight = tb.Right;
                }
                if (tabTrack != null)
                {
                    tabTrack.Location = new Point(8, 48);
                    tabTrack.Width = Math.Max(300, lastRight + 8);
                }
            }
            if (numMove != null)
            {
                numMove.Location = new Point(en ? 225 : 178, 32);
                lblMoveLabel.Location = new Point(16, 34);
                lblMoveSuffix.Location = new Point(numMove.Right + 10, 34);
                numTime.Location = new Point(en ? 225 : 145, 30);
                lblTimeLabel.Location = new Point(16, 34);
                lblTimeSuffix.Location = new Point(numTime.Right + 10, 34);
                lblAcorn.Location = new Point(16, 29);
                numAcorn.Location = new Point(lblAcorn.Right + 8, 24);
                lblCoin.Location = new Point(numAcorn.Right + 18, 29);
                numCoin.Location = new Point(lblCoin.Right + 8, 24);
            }
            if (txtSearch != null)
            {
                lblSearch.Location = new Point(6, 16);
                txtSearch.Location = new Point(lblSearch.Right + 8, 12);
                txtSearch.Size = new Size(en ? 140 : 132, 28);
                lblCategory.Location = new Point(txtSearch.Right + 16, 16);
                cboCategory.Location = new Point(lblCategory.Right + 6, 12);
                cboCategory.Size = new Size(en ? 190 : 165, 30);
                lblQuantity.Location = new Point(cboCategory.Right + 16, 16);
                numQty.Location = new Point(lblQuantity.Right + 8, 12);
            }
            if (btnRefreshAttrs != null) btnRefreshAttrs.Width = en ? 170 : 120;
            if (btnReloadItems != null) btnReloadItems.Width = en ? 134 : 108;
        }

        void OnTabChanged()
        {
            if (!client.Connected) return;
            if (currentTab == 0)
            {
                LoadCurrencies(false);
            }
            else if (currentTab == 1)
            {
                LoadCurrencies(false);
                if (!attrLoaded) RefreshStatuses(false);
            }
            else if (currentTab == 2 && !catalogRequested)
            {
                catalogRequested = true;
                TryLoadCatalogSilently();
            }
        }

        void LoadCurrencies(bool showMessage)
        {
            if (!client.Connected)
            {
                if (showMessage) AppDialog.Show(this, L.Get("dialog.connect_first"), bgClientBitmap, iconBitmap);
                return;
            }
            if (currencyLoading) return;
            currencyLoading = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<CurrencyInfo> list = null;
                Exception error = null;
                try { list = client.GetCurrencies(); }
                catch (Exception ex) { error = ex; }
                Ui(delegate
                {
                    currencyLoading = false;
                    if (IsDisposed || !client.Connected) return;
                    if (error != null || list == null)
                    {
                        Diag.Log("Currency load failed: " + (error == null ? "null" : error.Message));
                        if (showMessage) AppDialog.Show(this, L.F("currency.load_failed", error == null ? "" : error.Message), bgClientBitmap, iconBitmap);
                        return;
                    }
                    syncingMoney = true;
                    foreach (CurrencyInfo c in list)
                    {
                        decimal v = Math.Max(0m, Math.Min(999999999m, (decimal)c.Value));
                        if (c.Id == AcornCurrencyId) numAcorn.Value = v;
                        else if (c.Id == SilverCurrencyId) numCoin.Value = v;
                        else if (c.Id == BattlePointsCurrencyId)
                        {
                            battlePointsValue = (int)v;
                            if (numBattlePoints != null && !numBattlePoints.IsDisposed)
                            {
                                numBattlePoints.Value = v;
                                numBattlePoints.Invalidate();
                            }
                        }
                    }
                    syncingMoney = false;
                    numAcorn.Invalidate();
                    numCoin.Invalidate();
                    Diag.Log("Currencies loaded: " + list.Count);
                });
            });
        }

        void ApplyCurrency(int id, ThemedNumericBox box)
        {
            if (!client.Connected) return;
            int value = (int)box.Value;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string resp = client.Send("SETMONEY " + id + " " + value);
                    Diag.Log("SETMONEY id=" + id + " value=" + value + " -> " + resp);
                    if (!resp.StartsWith("OK"))
                    {
                        Ui(delegate { if (!IsDisposed) AppDialog.Show(this, L.F("currency.set_failed", resp), bgClientBitmap, iconBitmap); });
                    }
                }
                catch (Exception ex)
                {
                    Diag.Log("SETMONEY failed: " + ex.Message);
                    Ui(HandleConnectionLost);
                }
            });
        }

        void ApplyBattlePoints()
        {
            if (!client.Connected)
            {
                AppDialog.Show(this, L.Get("dialog.connect_first"), bgClientBitmap, iconBitmap);
                return;
            }
            if (numBattlePoints == null || numBattlePoints.IsDisposed) return;
            int value = (int)numBattlePoints.Value;
            Diag.Log("SETMONEY id=" + BattlePointsCurrencyId + " (battle points) value=" + value);
            SetStatusLabel(lblAttrStatus, L.Get("attr.applying"), false);
            if (btnApplyBattlePoints != null && !btnApplyBattlePoints.IsDisposed)
            {
                btnApplyBattlePoints.Enabled = false;
                btnApplyBattlePoints.Invalidate();
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                string resp = null;
                Exception error = null;
                try { resp = client.Send("SETMONEY " + BattlePointsCurrencyId + " " + value); }
                catch (Exception ex) { error = ex; Diag.Log("SETMONEY battle points failed: " + ex.Message); }
                Ui(delegate
                {
                    if (btnApplyBattlePoints != null && !btnApplyBattlePoints.IsDisposed)
                    {
                        btnApplyBattlePoints.Enabled = true;
                        btnApplyBattlePoints.Invalidate();
                    }
                    if (IsDisposed) return;
                    if (error != null)
                    {
                        SetStatusLabel(lblAttrStatus, L.F("attr.battle_points_failed", error.Message), true);
                        return;
                    }
                    if (resp != null && resp.StartsWith("OK"))
                    {
                        battlePointsValue = value;
                        Diag.Log("SETMONEY battle points -> " + resp);
                        SetStatusLabel(lblAttrStatus, L.F("attr.battle_points_applied", value), false);
                    }
                    else
                    {
                        SetStatusLabel(lblAttrStatus, L.F("attr.battle_points_failed", resp ?? ""), true);
                    }
                });
            });
        }

        void SelectTab(int index)
        {
            currentTab = index;
            tabMain.Visible = index == 0;
            tabAttr.Visible = index == 1;
            tabItem.Visible = index == 2;
            btnTabMain.Selected = index == 0;
            btnTabAttr.Selected = index == 1;
            btnTabItem.Selected = index == 2;
            OnTabChanged();
        }

        void SetStatusLabel(Label l, string text, bool error)
        {
            if (l == null || l.IsDisposed) return;
            l.Text = text;
            l.ForeColor = error ? Theme.Error : Theme.Muted;
            l.Invalidate();
            l.Update();
        }

        void SetConnected(bool ok)
        {
            connectionStatusKey = ok ? "status.connected" : "status.unconnected";
            UpdateConnectionLabel();
            btnConnect.Text = L.Get(ok ? "btn.disconnect_game" : "btn.connect_game");
            if (btnConnect is ThemedButton) btnConnect.Invalidate();
            if (!ok)
            {
                lblMoveNow.Text = L.Get("current.not_applied");
                lblTimeNow.Text = L.Get("current.not_applied");
            }
            else
            {
                UpdateMoveStatusLabel();
                UpdateTimeStatusLabel();
            }
        }

        void UpdateConnectionLabel()
        {
            if (lblConnection == null || lblConnection.IsDisposed) return;
            lblConnection.Text = L.Get(connectionStatusKey);
            if (connectionStatusKey == "status.connected") lblConnection.ForeColor = Theme.StatusOnline;
            else if (connectionStatusKey == "status.connecting") lblConnection.ForeColor = Theme.StatusConnecting;
            else lblConnection.ForeColor = Theme.StatusOffline;
            lblConnection.Invalidate();
            lblConnection.Update();
        }

        void UpdateMoveStatusLabel()
        {
            if (lblMoveNow == null || lblMoveNow.IsDisposed) return;
            if (!client.Connected) { SetStatusLabel(lblMoveNow, L.Get("move.status_not_connected"), false); return; }
            float v = (float)numMove.Value;
            SetStatusLabel(lblMoveNow, Math.Abs(v - 1f) < 0.0001f ? L.Get("move.status_normal") : L.F("move.status_active", v.ToString("0.0")), false);
        }

        void UpdateTimeStatusLabel()
        {
            if (lblTimeNow == null || lblTimeNow.IsDisposed) return;
            if (!client.Connected) { SetStatusLabel(lblTimeNow, L.Get("time.status_not_connected"), false); return; }
            float v = (float)numTime.Value;
            SetStatusLabel(lblTimeNow, Math.Abs(v - 1f) < 0.0001f ? L.Get("time.status_normal") : L.F("time.status_active", v.ToString("0.0")), false);
        }

        string EnsureRuntimeFiles()
        {
            string[] names = new string[] {
                "MarchenBootstrap.dll", "MarchenHelperV15.dll", "0Harmony.dll",
                "MonoMod.RuntimeDetour.dll", "MonoMod.Utils.dll", "Mono.Cecil.dll",
                "Mono.Cecil.Mdb.dll", "Mono.Cecil.Pdb.dll", "Mono.Cecil.Rocks.dll"
            };
            string[] roots = new string[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarchenTrainer"),
                Path.Combine(Path.GetTempPath(), "MarchenTrainer"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "runtime")
            };
            Exception lastError = null;
            foreach (string root in roots)
            {
                try
                {
                    string dir = Path.Combine(root, RuntimeVersion);
                    Directory.CreateDirectory(dir);
                    foreach (string name in names)
                    {
                        string path = Path.Combine(dir, name);
                        byte[] data = HelperClient.ReadResource(name);
                        bool same = false;
                        if (File.Exists(path))
                        {
                            try
                            {
                                byte[] old = File.ReadAllBytes(path);
                                same = old.Length == data.Length;
                                if (same)
                                {
                                    for (int i = 0; i < old.Length; i++) if (old[i] != data[i]) { same = false; break; }
                                }
                            }
                            catch { same = false; }
                        }
                        if (!same) File.WriteAllBytes(path, data);
                    }
                    return dir;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                    Diag.Log("Runtime dir unusable: " + root + " :: " + ex.Message);
                }
            }
            throw new Exception(L.F("error.runtime_dir", lastError == null ? "" : lastError.Message));
        }

        void ConnectGame(bool silent)
        {
            if (busy) return;
            Diag.Log(silent ? "ConnectGame auto" : "ConnectGame clicked");
            int gamePid = Native.FindGamePid();
            if (gamePid <= 0)
            {
                Diag.Log("FindGamePid returned 0: " + Native.LastDiscovery);
                if (!silent) AppDialog.Show(this, L.Get("connect.no_game"), bgClientBitmap, iconBitmap);
                return;
            }
            Diag.Log("Found game pid=" + gamePid + " (" + Native.LastDiscovery + ")");
            busy = true;
            btnConnect.Enabled = false;
            connectionStatusKey = "status.connecting";
            UpdateConnectionLabel();
            if (btnConnect is ThemedButton) btnConnect.Invalidate();
            btnConnect.Update();
            ThreadPool.QueueUserWorkItem(delegate
            {
                Exception error = null;
                try
                {
                    bool ok = client.Connect();
                    if (!ok)
                    {
                        string dir = EnsureRuntimeFiles();
                        Diag.Log("Runtime extracted to " + dir);
                        string dll = Path.Combine(dir, "MarchenBootstrap.dll");
                        string err = Native.Inject(gamePid, dll);
                        Diag.Log("Inject result: " + (err ?? "OK"));
                        if (!string.IsNullOrEmpty(err)) throw new Exception(err);
                        for (int i = 0; i < 40 && !ok; i++)
                        {
                            Thread.Sleep(250);
                            ok = client.Connect();
                        }
                        if (!ok) throw new Exception(L.Get("connect.backend_timeout"));
                    }
                }
                catch (Exception ex) { error = ex; }
                Ui(delegate { FinishConnect(gamePid, silent, error); });
            });
        }

        void FinishConnect(int gamePid, bool silent, Exception ex)
        {
            try
            {
                if (ex == null)
                {
                    SetConnected(true);
                    connectedPid = gamePid;
                    catalogRequested = false;
                    attrLoaded = false;
                    ApplyGameTitleSuffix();
                    Diag.Log("Connected");
                    ApplyAllCurrent();
                    OnTabChanged();
                    return;
                }
                Diag.Log("Connect failed: " + ex);
                client.Disconnect();
                SetConnected(false);
                if (!elevatedRetry && RequiresElevation(ex))
                {
                    try
                    {
                        Diag.Log("Access denied; relaunching elevated");
                        RelaunchElevated();
                        BeginInvoke(new Action(delegate { this.Close(); }));
                        return;
                    }
                    catch (Exception ux)
                    {
                        Diag.Log("Elevation cancelled/failed: " + ux.Message);
                        AppDialog.Show(this, L.Get("connect.admin_cancelled"), bgClientBitmap, iconBitmap);
                        return;
                    }
                }
                if (!silent) AppDialog.Show(this, L.F("connect.failed", ex.Message), bgClientBitmap, iconBitmap);
            }
            finally
            {
                busy = false;
                btnConnect.Enabled = true;
                if (btnConnect is ThemedButton) btnConnect.Invalidate();
            }
        }

        bool RequiresElevation(Exception ex)
        {
            string m = ex == null ? "" : (ex.Message ?? "");
            return m.Contains("错误 5") || m.IndexOf("Access is denied", StringComparison.OrdinalIgnoreCase) >= 0 || m.Contains("拒绝访问");
        }

        void RelaunchElevated()
        {
            ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "--elevated");
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            Process.Start(psi);
        }

        void DisconnectGame(bool manual)
        {
            Diag.Log("Disconnect requested, manual=" + manual);
            if (connectedPid > 0) ClearGameTitleSuffix();
            connectedPid = 0;
            catalogRequested = false;
            attrLoaded = false;
            try { if (client.Connected) client.Send("RESET"); } catch { }
            try { client.Disconnect(); } catch { }
            suppressEvents = true;
            chkFastFish.Checked = false;
            chkHolyWater.Checked = false;
            syncingMoney = true;
            numAcorn.Value = 0;
            numCoin.Value = 0;
            syncingMoney = false;
            suppressEvents = false;
            SetConnected(false);
            if (manual) SetStatusLabel(lblItemStatus, L.Get("status.disconnected_full"), false);
        }

        void HandleConnectionLost()
        {
            DisconnectGame(false);
            if (!busy) { connectionStatusKey = "status.disconnected"; UpdateConnectionLabel(); }
        }

        void SendToggle(string cmd, bool value)
        {
            if (!client.Connected) return;
            string line = cmd + (value ? " 1" : " 0");
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string resp = client.Send(line);
                    Diag.Log("Toggle " + cmd + "=" + (value ? "1" : "0") + " resp=" + resp);
                    if (!resp.StartsWith("OK"))
                        Ui(delegate { if (!IsDisposed) AppDialog.Show(this, L.F("toggle.set_failed", resp), bgClientBitmap, iconBitmap); });
                }
                catch (Exception ex)
                {
                    Diag.Log("Toggle " + cmd + " failed: " + ex.Message);
                    Ui(HandleConnectionLost);
                    if (!(ex is IOException))
                        Ui(delegate { if (!IsDisposed) AppDialog.Show(this, L.F("toggle.send_failed", ex.Message), bgClientBitmap, iconBitmap); });
                }
            });
        }

        bool TryParseOneDecimal(string text, decimal min, decimal max, out decimal rounded)
        {
            rounded = 0m;
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim().Replace('。', '.').Replace('，', '.');
            decimal d;
            if (!decimal.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out d)
                && !decimal.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out d))
                return false;
            if (d < min || d > max) return false;
            rounded = Math.Round(d, 1, MidpointRounding.AwayFromZero);
            if (rounded < min) rounded = min;
            if (rounded > max) rounded = max;
            return true;
        }

        void ApplyTime()
        {
            float v = (float)numTime.Value;
            if (!client.Connected) { SetStatusLabel(lblTimeNow, L.Get("time.status_not_connected"), false); return; }
            UpdateTimeStatusLabel();
            string payload = v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    client.Send("TIMEMULT " + payload);
                    client.Send("TIMEON " + (Math.Abs(v - 1f) > 0.0001f ? "1" : "0"));
                    Diag.Log("Time multiplier set to " + payload);
                }
                catch { Ui(HandleConnectionLost); }
            });
        }

        void ApplyMove()
        {
            float v = (float)numMove.Value;
            if (!client.Connected) { SetStatusLabel(lblMoveNow, L.Get("move.status_not_connected"), false); return; }
            UpdateMoveStatusLabel();
            string payload = v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    client.Send("MOVE " + payload);
                    Diag.Log("Move multiplier set to " + payload);
                }
                catch { Ui(HandleConnectionLost); }
            });
        }

        void ApplyAllCurrent()
        {
            int fastFish = chkFastFish.Checked ? 1 : 0;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { client.Send("FASTFISH " + fastFish); }
                catch { Ui(HandleConnectionLost); }
            });
            ApplyTime();
            ApplyMove();
        }

        void RefreshStatuses(bool showMessage)
        {
            if (!client.Connected)
            {
                if (showMessage) AppDialog.Show(this, L.Get("dialog.connect_first"), bgClientBitmap, iconBitmap);
                return;
            }
            if (statusLoading) return;
            statusLoading = true;
            SetStatusLabel(lblAttrStatus, L.Get("attr.loading"), false);
            if (btnRefreshAttrs != null && !btnRefreshAttrs.IsDisposed)
            {
                btnRefreshAttrs.Enabled = false;
                btnRefreshAttrs.Invalidate();
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<StatusInfo> list = null;
                Exception error = null;
                try { list = client.GetStatuses(); }
                catch (Exception ex) { error = ex; }
                Ui(delegate
                {
                    statusLoading = false;
                    if (btnRefreshAttrs != null && !btnRefreshAttrs.IsDisposed)
                    {
                        btnRefreshAttrs.Enabled = true;
                        btnRefreshAttrs.Invalidate();
                    }
                    if (IsDisposed || !client.Connected) return;
                    if (error != null || list == null)
                    {
                        pendingAttrMessage = null;
                        SetStatusLabel(lblAttrStatus, L.F("attr.load_failed", error == null ? "" : error.Message), true);
                        Diag.Log("Status refresh failed: " + (error == null ? "null" : error.Message));
                        return;
                    }
                    PopulateStatuses(list);
                });
            });
        }

        void PopulateStatuses(List<StatusInfo> list)
        {
            bool redrawOff = false;
            try
            {
                attrPanel.SuspendLayout();
                try { attrPanel.CreateControl(); Native.SetRedraw(attrPanel.Handle, false); redrawOff = true; } catch { }
                attrPanel.Controls.Clear();
                if (list.Count == 0)
                {
                    Label none = new Label();
                    none.Text = L.Get("attr.empty_panel");
                    none.UseMnemonic = false;
                    none.AutoSize = true;
                    none.ForeColor = Theme.Muted;
                    none.BackColor = Color.Transparent;
                    none.Font = Theme.BodyFont;
                    none.Margin = new Padding(4, 10, 4, 10);
                    attrPanel.Controls.Add(none);
                    attrPanel.ResumeLayout(true);
                    if (redrawOff) { Native.SetRedraw(attrPanel.Handle, true); attrPanel.Invalidate(true); attrPanel.Update(); }
                    attrLoaded = false;
                    pendingAttrMessage = null;
                    SetStatusLabel(lblAttrStatus, L.Get("attr.empty_status"), true);
                    return;
                }
                AddAttrHeader();
                bool battleRowAdded = false;
                foreach (StatusInfo info in list)
                {
                    AddAttrRow(info);
                    if (!battleRowAdded && info.Id == 12)
                    {
                        AddBattlePointsRow();
                        battleRowAdded = true;
                    }
                }
                if (!battleRowAdded) AddBattlePointsRow();
                AdjustAttrRowWidths();
                attrPanel.ResumeLayout(true);
                if (redrawOff) { Native.SetRedraw(attrPanel.Handle, true); attrPanel.Invalidate(true); attrPanel.Update(); }
                attrLoaded = true;
                if (!string.IsNullOrEmpty(pendingAttrMessage))
                {
                    SetStatusLabel(lblAttrStatus, pendingAttrMessage, false);
                    pendingAttrMessage = null;
                }
                else SetStatusLabel(lblAttrStatus, L.F("attr.loaded", list.Count), false);
                Diag.Log("Statuses refreshed: " + list.Count);
            }
            catch (Exception ex)
            {
                try
                {
                    attrPanel.ResumeLayout(true);
                    if (redrawOff) { Native.SetRedraw(attrPanel.Handle, true); attrPanel.Invalidate(true); attrPanel.Update(); }
                }
                catch { }
                SetStatusLabel(lblAttrStatus, L.F("attr.load_failed", ex.Message), true);
                Diag.Log("Status refresh failed: " + ex.Message);
            }
        }

        void AddAttrHeader()
        {
            Panel h = new Panel();
            h.Width = 890; h.Height = 30;
            h.BackColor = Color.Transparent;
            string[] texts = new string[] { L.Get("attr.header_name"), L.Get("attr.header_current"), L.Get("attr.header_max"), L.Get("attr.header_action") };
            int[] xs = new int[] { 8, 240, 470, 710 };
            int[] ws = new int[] { 220, 180, 180, 120 };
            for (int i = 0; i < texts.Length; i++)
            {
                Label l = new Label();
                l.Text = texts[i];
                l.Font = Theme.GroupFont;
                l.ForeColor = Theme.GroupTitle;
                l.BackColor = Color.Transparent;
                l.Location = new Point(xs[i], 4);
                l.Size = new Size(ws[i], 24);
                h.Controls.Add(l);
            }
            attrPanel.Controls.Add(h);
            Panel sep = new Panel(); sep.Width = 880; sep.Height = 1; sep.BackColor = Theme.RowLine; attrPanel.Controls.Add(sep);
        }

        void AdjustAttrRowWidths()
        {
            if (attrPanel == null) return;
            int w = Math.Max(760, attrPanel.ClientSize.Width - 42);
            foreach (Control c in attrPanel.Controls)
            {
                Panel p = c as Panel;
                if (p == null) continue;
                p.Width = p.Height <= 2 ? Math.Max(700, w - 10) : w;
            }
        }

        void AddAttrRow(StatusInfo info)
        {
            bool isTp = info.Id == 14;
            bool isPair = info.IsPair && !isTp;
            Panel row = new Panel();
            row.Width = 890; row.Height = 38;
            row.BackColor = Theme.RowFill;
            Label name = new Label();
            name.Text = info.Name;
            name.Location = new Point(8, 8); name.Size = new Size(220, 24);
            name.ForeColor = Theme.Text;
            name.BackColor = Color.Transparent;
            name.Font = Theme.BodyFont;
            row.Controls.Add(name);

            ThemedNumericBox cur = new ThemedNumericBox();
            cur.DecimalPlaces = 0; cur.Minimum = 1;
            cur.Maximum = isTp ? 10 : 999999;
            if (isTp) cur.Value = Math.Max(1, Math.Min(10, info.Current));
            else cur.Value = info.Id == 11 ? 100 : Math.Max(1, Math.Min(999999, info.Current));
            cur.Location = new Point(240, 5); cur.Size = new Size(130, 28);
            cur.Enabled = isTp || !info.IsPair;
            row.Controls.Add(cur);

            ThemedNumericBox mx = new ThemedNumericBox();
            mx.DecimalPlaces = 0; mx.Minimum = 1;
            mx.Maximum = isTp ? 10 : 999999;
            mx.Value = isTp ? 10 : Math.Max(1, Math.Min(999999, info.Max));
            mx.Location = new Point(470, 5); mx.Size = new Size(130, 28);
            mx.Enabled = isPair;
            row.Controls.Add(mx);

            if (isTp) name.Text = L.F("attr.value_limit_suffix", info.Name, 10);
            else if (!info.IsPair)
            {
                if (info.Id == -2) name.Text = L.F("attr.level_suffix", info.Max);
                else if (info.Id == 11) name.Text = L.F("attr.exp_label", info.Max);
                else name.Text = L.F("attr.value_limit_suffix", info.Name, info.Max);
            }

            ThemedButton apply = new ThemedButton();
            apply.Kind = ThemeButtonKind.Secondary;
            apply.Text = info.Id == 11 ? L.Get("btn.apply_exp") : L.Get("btn.apply");
            apply.Size = new Size(96, 28); apply.Location = new Point(704, 4);
            apply.Click += delegate { ApplyStatusRow(info, cur, mx); };
            row.Controls.Add(apply);
            attrPanel.Controls.Add(row);
            Panel sep = new Panel(); sep.Width = 880; sep.Height = 1; sep.BackColor = Theme.RowLine; attrPanel.Controls.Add(sep);
        }

        void AddBattlePointsRow()
        {
            Panel row = new Panel();
            row.Width = 890; row.Height = 38;
            row.BackColor = Theme.RowFill;
            Label name = new Label();
            name.Text = L.Get("attr.battle_points_label");
            name.Location = new Point(8, 8); name.Size = new Size(220, 24);
            name.ForeColor = Theme.Text;
            name.BackColor = Color.Transparent;
            name.Font = Theme.BodyFont;
            row.Controls.Add(name);

            ThemedNumericBox box = new ThemedNumericBox();
            box.DecimalPlaces = 0; box.Minimum = 0; box.Maximum = 999999999;
            box.Value = Math.Max(0, Math.Min(999999999, battlePointsValue));
            box.Location = new Point(240, 5); box.Size = new Size(130, 28);
            row.Controls.Add(box);
            numBattlePoints = box;

            Label max = new Label();
            max.Text = "—";
            max.Location = new Point(470, 8); max.Size = new Size(130, 24);
            max.ForeColor = Theme.Muted;
            max.BackColor = Color.Transparent;
            max.Font = Theme.BodyFont;
            row.Controls.Add(max);

            ThemedButton apply = new ThemedButton();
            apply.Kind = ThemeButtonKind.Secondary;
            apply.Text = L.Get("btn.apply");
            apply.Size = new Size(96, 28); apply.Location = new Point(704, 4);
            apply.Click += delegate { ApplyBattlePoints(); };
            row.Controls.Add(apply);
            btnApplyBattlePoints = apply;

            attrPanel.Controls.Add(row);
            Panel sep = new Panel(); sep.Width = 880; sep.Height = 1; sep.BackColor = Theme.RowLine; attrPanel.Controls.Add(sep);
        }

        void ApplyStatusRow(StatusInfo info, ThemedNumericBox cur, ThemedNumericBox mx)
        {
            bool isTp = info.Id == 14;
            int newCur = (int)cur.Value;
            int newMax = isTp ? 10 : (int)mx.Value;
            if (isTp) newCur = Math.Max(1, Math.Min(10, newCur));
            if (newCur < 1 || (info.IsPair && !isTp && newMax < 1)) { AppDialog.Show(this, L.Get("attr.min_value_error"), bgClientBitmap, iconBitmap); return; }
            if (!client.Connected) { SetStatusLabel(lblAttrStatus, L.Get("dialog.connect_first"), true); return; }
            Diag.Log("Apply status: id=" + info.Id + " name=" + info.Name + " currentField=" + newCur + " maxField=" + newMax + " pair=" + info.IsPair);
            SetStatusLabel(lblAttrStatus, L.Get("attr.applying"), false);
            int expGain = newCur;
            ThreadPool.QueueUserWorkItem(delegate
            {
                string fail = null;
                string success = null;
                bool disconnected = false;
                try
                {
                    if (info.Id == 11)
                    {
                        string re = client.Send("ADDEXP " + newCur);
                        Diag.Log("ADDEXP " + newCur + " -> " + re);
                        if (!re.StartsWith("OK")) fail = L.F("attr.add_exp_failed", re);
                        else { Thread.Sleep(500); success = L.F("attr.exp_added", expGain); }
                    }
                    else if (isTp)
                    {
                        string rm = client.Send("SETSTAT " + info.MaxId + " 10");
                        Diag.Log("SETSTAT tp max id=" + info.MaxId + " value=10 -> " + rm);
                        if (!rm.StartsWith("OK")) fail = L.F("attr.set_max_failed", rm);
                        else
                        {
                            string r = client.Send("SETSTAT " + info.Id + " " + newCur);
                            Diag.Log("SETSTAT tp id=" + info.Id + " value=" + newCur + " -> " + r);
                            if (!r.StartsWith("OK")) fail = L.F("attr.set_failed", r);
                            else { Thread.Sleep(120); success = L.F("attr.applied", info.Name); }
                        }
                    }
                    else if (info.IsPair)
                    {
                        string r = client.Send("SETSTAT " + info.MaxId + " " + newMax);
                        Diag.Log("SETSTAT max id=" + info.MaxId + " value=" + newMax + " -> " + r);
                        if (!r.StartsWith("OK")) fail = L.F("attr.set_max_failed", r);
                        else { Thread.Sleep(160); success = L.F("attr.applied", info.Name); }
                    }
                    else
                    {
                        string r = client.Send("SETSTAT " + info.Id + " " + newCur);
                        Diag.Log("SETSTAT id=" + info.Id + " value=" + newCur + " -> " + r);
                        if (!r.StartsWith("OK")) fail = L.F("attr.set_failed", r);
                        else { Thread.Sleep(info.Id == -2 ? 250 : 80); success = L.F("attr.applied", info.Name); }
                    }
                }
                catch (Exception ex)
                {
                    Diag.Log("Apply status failed: " + ex.Message);
                    fail = L.F("attr.apply_failed", ex.Message);
                    disconnected = true;
                }
                Ui(delegate
                {
                    if (IsDisposed) return;
                    if (fail != null)
                    {
                        SetStatusLabel(lblAttrStatus, fail, true);
                        if (disconnected) HandleConnectionLost();
                        return;
                    }
                    if (!client.Connected) return;
                    pendingAttrMessage = success;
                    RefreshStatuses(false);
                });
            });
        }

        void TryLoadCatalogSilently()
        {
            LoadCatalog(false);
        }

        void LoadCatalog(bool showMessage)
        {
            if (!client.Connected)
            {
                if (showMessage) AppDialog.Show(this, L.Get("dialog.connect_first"), bgClientBitmap, iconBitmap);
                return;
            }
            if (catalogLoading) return;
            catalogLoading = true;
            if (btnReloadItems != null && !btnReloadItems.IsDisposed)
            {
                btnReloadItems.Enabled = false;
                btnReloadItems.Invalidate();
            }
            SetStatusLabel(lblItemStatus, L.Get("item.loading"), false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<ItemInfo> list = null;
                Exception error = null;
                try { list = client.GetCatalog().OrderBy(x => x.Id).ToList(); }
                catch (Exception ex) { error = ex; }
                Ui(delegate
                {
                    catalogLoading = false;
                    if (btnReloadItems != null && !btnReloadItems.IsDisposed)
                    {
                        btnReloadItems.Enabled = true;
                        btnReloadItems.Invalidate();
                    }
                    if (IsDisposed || !client.Connected) return;
                    if (error != null || list == null)
                    {
                        string msg = error == null ? "" : error.Message;
                        if (showMessage) AppDialog.Show(this, L.F("item.load_failed_dialog", msg), bgClientBitmap, iconBitmap);
                        SetStatusLabel(lblItemStatus, L.F("item.load_failed_status", msg), true);
                        Diag.Log("Catalog load failed: " + msg);
                        return;
                    }
                    catalog = list;
                    RenderItemCategory();
                    SetStatusLabel(lblItemStatus, L.F("item.ready", catalog.Count), false);
                    Diag.Log("Catalog loaded: " + catalog.Count + " useful items");
                });
            });
        }

        string CategoryNameForType(int type)
        {
            for (int i = 0; i < categoryTypes.Length; i++)
                if (categoryTypes[i] == type) return categoryNames[i];
            return categoryNames[categoryNames.Length - 1];
        }

        void RenderItemCategory()
        {
            if (itemGrid == null) return;
            string q = (txtSearch.Text ?? "").Trim();
            int idx = cboCategory.SelectedIndex;
            if (idx < 0 || idx >= categoryTypes.Length) idx = 0;
            int wantedType = categoryTypes[idx];
            HashSet<int> knownTypes = new HashSet<int>(categoryTypes);
            Dictionary<string, int> nameCounts = new Dictionary<string, int>();
            foreach (ItemInfo it in catalog)
            {
                if (!nameCounts.ContainsKey(it.Name)) nameCounts[it.Name] = 0;
                nameCounts[it.Name]++;
            }
            filtered = new List<ItemInfo>();
            foreach (ItemInfo it in catalog)
            {
                if (q.Length > 0)
                {
                    if (it.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 && it.Id.ToString() != q) continue;
                }
                else
                {
                    bool isOther = !knownTypes.Contains(it.Type);
                    if (wantedType == -1) { if (!isOther) continue; }
                    else if (it.Type != wantedType) continue;
                }
                filtered.Add(it);
            }
            List<ItemGridEntry> entries = new List<ItemGridEntry>();
            foreach (ItemInfo it in filtered)
            {
                string label = it.Name;
                int dup;
                if (nameCounts.TryGetValue(it.Name, out dup) && dup > 1) label += " [" + it.Id + "]";
                entries.Add(new ItemGridEntry { Item = it, Label = label });
            }
            int width = itemGrid.ClientSize.Width;
            if (width < 100) width = itemGrid.Width;
            int cols = Math.Max(3, Math.Min(6, (Math.Max(200, width - 24)) / 200));
            itemGrid.SetEntries(entries, cols);
            SetStatusLabel(lblItemStatus, q.Length > 0 ? L.F("item.search_result", filtered.Count, q) : L.F("item.category_status", categoryNames[idx], filtered.Count), false);
        }

        void GetItemFromButton(ItemInfo it)
        {
            if (!client.Connected)
            {
                AppDialog.Show(this, L.Get("dialog.connect_first"), bgClientBitmap, iconBitmap);
                return;
            }
            int qty = (int)numQty.Value;
            Diag.Log("Add item requested: id=" + it.Id + " name=" + it.Name + " qty=" + qty);
            SetStatusLabel(lblItemStatus, L.Get("item.adding"), false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string resp = null;
                Exception error = null;
                try
                {
                    resp = client.Send("ADDITEM " + it.Id + " " + qty);
                    Diag.Log("ADDITEM " + it.Id + " x" + qty + " -> " + resp);
                }
                catch (Exception ex)
                {
                    error = ex;
                    Diag.Log("Add item failed: " + ex.Message);
                }
                Ui(delegate
                {
                    if (IsDisposed || !client.Connected) return;
                    if (error != null) SetStatusLabel(lblItemStatus, L.F("item.add_failed_error", error.Message), true);
                    else if (resp != null && resp.StartsWith("OK")) SetStatusLabel(lblItemStatus, L.F("item.add_success", it.Name, it.Id, qty), false);
                    else SetStatusLabel(lblItemStatus, L.Get("item.add_failed_limit"), true);
                });
            });
        }

        string UiSettingsPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "trainer_ui.ini"); } }

        void SaveUiSettings()
        {
            try
            {
                string search = (txtSearch.Text ?? "").Replace("\r", "").Replace("\n", " ");
                File.WriteAllLines(UiSettingsPath, new string[] { "language=" + L.Current, "category=" + Math.Max(0, cboCategory.SelectedIndex), "qty=" + (int)numQty.Value, "search=" + search }, new UTF8Encoding(false));
            }
            catch { }
        }

        void LoadUiSettings()
        {
            try
            {
                if (!File.Exists(UiSettingsPath)) return;
                suppressItemEvents = true;
                foreach (string line in File.ReadAllLines(UiSettingsPath))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq), v = line.Substring(eq + 1);
                    if (k == "category") { int n; if (int.TryParse(v, out n) && n >= 0 && n < cboCategory.Items.Count) cboCategory.SelectedIndex = n; }
                    else if (k == "qty") { decimal d; if (decimal.TryParse(v, out d) && d >= 1 && d <= 9999) numQty.Value = d; }
                    else if (k == "search") txtSearch.Text = v;
                }
                suppressItemEvents = false;
            }
            catch { suppressItemEvents = false; }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { healthTimer.Stop(); } catch { }
            if (connectedPid > 0) ClearGameTitleSuffix();
            try { if (client.Connected) client.Send("RESET"); } catch { }
            try { client.Disconnect(); } catch { }
            SaveUiSettings();
            base.OnFormClosing(e);
        }
    }
}
