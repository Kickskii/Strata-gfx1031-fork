using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace StrataLauncher
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool smokeUi = false;
            bool expandOpt = false;
            string testConfig = null;
            string screenshotPath = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--smoke-ui", StringComparison.OrdinalIgnoreCase))
                    smokeUi = true;
                else if (string.Equals(args[i], "--expand-optional", StringComparison.OrdinalIgnoreCase))
                    expandOpt = true;
                else if (string.Equals(args[i], "--test-config", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    testConfig = args[++i];
                else if (string.Equals(args[i], "--screenshot", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    screenshotPath = args[++i];
            }

            using (var form = new LauncherForm(smokeUi, testConfig, screenshotPath, expandOpt))
            {
                Application.Run(form);
                if (form.ExitCode != 0) return form.ExitCode;
            }
            return 0;
        }
    }

    internal sealed class LauncherForm : Form
    {
        private readonly string _binDir;
        private readonly string _repoRoot;
        private readonly string _stateFile;
        private readonly bool _smokeUi;
        private readonly string _testConfig;
        private readonly string _screenshotPath;
        private bool _isLoadingState;
        public int ExitCode { get; private set; }

        private RadioButton _rbFast;
        private RadioButton _rbStrict;
        private RadioButton _rbCustom;
        private bool _updatingPreset;

        private TextBox _tbPack;
        private TextBox _tbTrunk;
        private TextBox _tbPle;
        private TextBox _tbProfile;
        private TextBox _tbMtp;
        private TextBox _tbTokenizer;
        private TextBox _tbMmproj;
        private TextBox _tbVisionExe;
        private TextBox _tbPythonExe;

        private CheckBox _cbUseDenseSameAsTrunk;
        private CheckBox _cbNoPle;
        private ComboBox _cmbPleIo;
        private CheckBox _cbEnableMtp;
        private NumericUpDown _nudSpec;
        private TextBox _tbSpecMinP;
        private CheckBox _cbVision;

        private ComboBox _cmbKv;
        private ComboBox _cmbMaxCtx;
        private ComboBox _cmbKvRes;
        private NumericUpDown _nudPrefill;
        private NumericUpDown _nudVramRes;
        private NumericUpDown _nudConvCache;
        private NumericUpDown _nudParallel;
        private ComboBox _cmbEffort;

        private CheckBox _cbExperimental;
        private CheckBox _cbPrefillMmq;
        private CheckBox _cbDenseI8;
        private CheckBox _cbExpdec;
        private CheckBox _cbExpdecDown;
        private CheckBox _cbMtpHeadProxy;
        private NumericUpDown _nudExpdecR;
        private NumericUpDown _nudExpdecDR;
        private NumericUpDown _nudExpdecMinB;
        private CheckBox _cbProvenSafe;
        private CheckBox _cbShStreamOff;
        private CheckBox _cbDeterministic;
        private NumericUpDown _nudArenaPin;
        private NumericUpDown _nudRamKeep;

        private TextBox _tbHost;
        private NumericUpDown _nudPort;
        private CheckBox _cbOpenBrowser;

        private Button _btnStart;
        private Button _btnStop;
        private Button _btnOpenUi;
        private Button _btnLargePages;
        private Button _btnBenchmark;
        private Button _btnTuneRocblas;
        private Label _lblLargePages;
        private Label _lblRocblasTuning;
        private Label _lblStatus;
        private RichTextBox _logBox;
        private volatile bool _benchmarkRunning;
        private volatile bool _tuneRocblasRunning;
        private volatile bool _serverLaunchActive;
        private bool _dismissedMissingTuningPrompt;
        private string _rocblasArch = "";
        private string _rocblasMp = "";
        private string _rocblasVersionTag = "";
        private string _rocblasCachePath = "";
        private string _rocblasTableStatus = "checking";

        private Panel _modelSpacer;
        private TableLayoutPanel _optionalGrid;
        private Button _btnToggleOptional;
        private bool _showOptional;

        private Process _serverProc;
        private CancellationTokenSource _healthCts;

        private static readonly Color BgDark = Color.FromArgb(24, 26, 32);
        private static readonly Color PanelDark = Color.FromArgb(33, 36, 44);
        private static readonly Color InputDark = Color.FromArgb(43, 47, 58);
        private static readonly Color BorderDark = Color.FromArgb(62, 68, 82);
        private static readonly Color TextLight = Color.FromArgb(236, 240, 248);
        private static readonly Color MutedText = Color.FromArgb(165, 174, 192);
        private static readonly Color AccentGreen = Color.FromArgb(35, 165, 90);
        private static readonly Color AccentBlue = Color.FromArgb(56, 132, 244);
        private static readonly Color AccentRed = Color.FromArgb(212, 68, 72);

        public LauncherForm(bool smokeUi, string testConfig, string screenshotPath, bool expandOpt)
        {
            _smokeUi = smokeUi;
            _testConfig = testConfig;
            _screenshotPath = screenshotPath;
            _binDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            _repoRoot = ResolveRepoRoot(_binDir);
            _stateFile = Path.Combine(_binDir, "launcher_state.json");

            Text = "Strata RDNA2 Launcher (gfx103x Hybrid Fork)";
            Size = new Size(1180, 855);
            MinimumSize = new Size(1060, 745);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextLight;
            Font = new Font("Segoe UI", 9.5f);

            BuildUi();
            ApplyPresetFast();
            AutoDetectPython();
            LoadState();
            AutoFillVisionExe(false);
            if (expandOpt) SetOptionalExpanded(true);
            HookAutoPersist();
            RefreshLargePagesStatusAsync();
            RefreshRocblasTuningStatusAsync(true);

            FormClosing += delegate
            {
                if (string.IsNullOrEmpty(_testConfig) && !_smokeUi && string.IsNullOrEmpty(_screenshotPath)) SaveState();
                StopServerInternal();
            };

            if (!string.IsNullOrEmpty(_screenshotPath))
            {
                Shown += delegate
                {
                    PerformLayout();
                    Refresh();
                    BeginInvoke(new Action(delegate
                    {
                        using (var bmp = new Bitmap(Width, Height))
                        {
                            DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
                            bmp.Save(_screenshotPath, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        Close();
                    }));
                };
            }
            else if (_smokeUi)
            {
                Shown += delegate
                {
                    AppendLog("[smoke-ui] Window initialized cleanly; verifying presets and closing.");
                    ApplyPresetStrict();
                    ApplyPresetFast();
                    var cfg = BuildConfigDict();
                    AppendLog("[smoke-ui] Built config keys=" + cfg.Count + ", kv=" + _cmbKv.Text + " verified.");
                    BeginInvoke(new Action(Close));
                };
            }
            else if (!string.IsNullOrEmpty(_testConfig))
            {
                Shown += delegate { RunAutomatedTestAsync(_testConfig); };
            }
        }

        private static string ResolveRepoRoot(string binDir)
        {
            var cur = new DirectoryInfo(binDir);
            while (cur != null)
            {
                if (File.Exists(Path.Combine(cur.FullName, "terminal", "serve", "server.py")))
                    return cur.FullName;
                cur = cur.Parent;
            }
            return Directory.GetParent(binDir) != null ? Directory.GetParent(binDir).FullName : binDir;
        }

        private void BuildUi()
        {
            var container = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                BackColor = BgDark
            };

            // 1. Top Bar: Presets & Utilities
            var topGroup = MakeGroup("1. Mode Preset · Quick Actions", 64);
            var topFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = true };
            _rbFast = new RadioButton { Text = "Fast (RDNA2 Hybrid)", AutoSize = true, Checked = true, Margin = new Padding(2, 6, 6, 4) };
            _rbStrict = new RadioButton { Text = "Strict (Exact)", AutoSize = true, Margin = new Padding(2, 6, 6, 4) };
            _rbCustom = new RadioButton { Text = "Custom", AutoSize = true, Margin = new Padding(2, 6, 8, 4) };
            _rbFast.CheckedChanged += delegate { if (_rbFast.Checked && !_updatingPreset) ApplyPresetFast(); };
            _rbStrict.CheckedChanged += delegate { if (_rbStrict.Checked && !_updatingPreset) ApplyPresetStrict(); };

            topFlow.Controls.Add(_rbFast);
            topFlow.Controls.Add(_rbStrict);
            topFlow.Controls.Add(_rbCustom);
            var utilButtons = new[]
            {
                MakeButton("Auto-Detect...", 104, delegate { AutoDetectModelFolder(); }),
                MakeButton("Prepare GGUF...", 124, delegate { PrepareRawGgufAsync(); }),
                MakeButton("Load...", 58, delegate { LoadConfigDialog(); }),
                MakeButton("Save...", 58, delegate { SaveConfigDialog(); }),
                MakeButton("Unpack Files", 92, delegate { EnsureComgrUnpackedAsync(); }),
                MakeButton("Check Device", 102, delegate { RunUtilityExe("strata-device.exe", "", _binDir); }),
                MakeButton("Parity Tests", 90, delegate { RunUtilityBatch(Path.Combine(_binDir, "tests", "run_tests.bat")); }),
                (_btnBenchmark = MakeButton("Benchmark", 86, delegate { RunBenchmarkAsync(); }))
            };
            foreach (var ub in utilButtons)
            {
                ub.Margin = new Padding(2, 3, 3, 3);
                topFlow.Controls.Add(ub);
            }
            topGroup.Controls.Add(topFlow);

            // 2. Model & Paths Selector (compact core rows + collapsible Optional Paths)
            var modelGroup = MakeGroup("2. Model Files · Server Python", 180);
            var modelWrap = new Panel { Dock = DockStyle.Fill, BackColor = PanelDark };

            var mgCore = new TableLayoutPanel { Dock = DockStyle.Top, Height = 120, AutoSize = false, ColumnCount = 4 };
            mgCore.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 205));
            mgCore.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mgCore.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            mgCore.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232));

            int row = 0;
            _tbPack = AddPathRow(mgCore, row++, "Pack Folder (--pack):", true, null);
            mgCore.Controls.Add(new Label { Text = "Optional if --native set", ForeColor = MutedText, AutoSize = true, Anchor = AnchorStyles.Left }, 3, row - 1);

            _tbTrunk = AddPathRow(mgCore, row++, "Model GGUF (--native):", false, "GGUF files (*.gguf)|*.gguf|All (*.*)|*.*");
            _cbUseDenseSameAsTrunk = MakeCheck("Also --native-dense-gguf", true);
            mgCore.Controls.Add(_cbUseDenseSameAsTrunk, 3, row - 1);

            _tbPle = AddPathRow(mgCore, row++, "PLE GGUF (--ple-gguf):", false, "GGUF files (*.gguf)|*.gguf|All (*.*)|*.*");
            var plePanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false, Margin = new Padding(0) };
            _cbNoPle = MakeCheck("--no-ple", false);
            _cmbPleIo = MakeCombo(76, "direct", "mmap", "ram");
            _cmbPleIo.Margin = new Padding(4, 2, 0, 0);
            plePanel.Controls.Add(_cbNoPle);
            plePanel.Controls.Add(_cmbPleIo);
            mgCore.Controls.Add(plePanel, 3, row - 1);

            _tbPythonExe = AddPathRow(mgCore, row++, "Server Python (.exe):", false, "python.exe|python.exe|All (*.*)|*.*");
            var pyBtn = MakeButton("Setup .venv", 104, delegate { SetupTerminalVenvAsync(); });
            pyBtn.Height = 24;
            pyBtn.Margin = new Padding(2, 2, 0, 0);
            mgCore.Controls.Add(pyBtn, 3, row - 1);

            // Slim toggle bar for optional paths
            var optBar = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(2, 4, 0, 4) };
            _btnToggleOptional = MakeButton("Show Optional Paths (Profile / MTP / Tokenizer / Vision)", 356, delegate { SetOptionalExpanded(!_showOptional); });
            _btnToggleOptional.Height = 25;
            _btnToggleOptional.Dock = DockStyle.Left;
            var optHint = new Label
            {
                Text = "  Hidden unless customized (Auto-Detect fills Profile & MTP)",
                UseMnemonic = false,
                ForeColor = MutedText,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            optBar.Controls.Add(optHint);
            optBar.Controls.Add(_btnToggleOptional);

            // Collapsible 5 optional rows
            _optionalGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 154, AutoSize = false, ColumnCount = 4, Visible = false };
            _optionalGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 205));
            _optionalGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            _optionalGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
            _optionalGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232));

            int orow = 0;
            _tbProfile = AddPathRow(_optionalGrid, orow++, "Expert Profile (--expert-profile):", false, "Profile (*.bin)|*.bin|All (*.*)|*.*");
            _optionalGrid.Controls.Add(new Label { Text = "Optional .bin", ForeColor = MutedText, AutoSize = true, Anchor = AnchorStyles.Left }, 3, orow - 1);

            _tbMtp = AddPathRow(_optionalGrid, orow++, "MTP Draft Dir (--mtp):", true, null);
            var mtpPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false, Margin = new Padding(0) };
            _cbEnableMtp = MakeCheck("MTP", true);
            _cbEnableMtp.Margin = new Padding(2, 4, 4, 0);
            _nudSpec = MakeNum(0, 8, 3, 42);
            _tbSpecMinP = new TextBox { Text = "0.5", Width = 40, BackColor = InputDark, ForeColor = TextLight, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(2, 3, 0, 0) };
            mtpPanel.Controls.Add(_cbEnableMtp);
            mtpPanel.Controls.Add(new Label { Text = "spec:", ForeColor = MutedText, AutoSize = true, Margin = new Padding(2, 5, 2, 0) });
            mtpPanel.Controls.Add(_nudSpec);
            mtpPanel.Controls.Add(new Label { Text = "min-p:", ForeColor = MutedText, AutoSize = true, Margin = new Padding(4, 5, 2, 0) });
            mtpPanel.Controls.Add(_tbSpecMinP);
            _optionalGrid.Controls.Add(mtpPanel, 3, orow - 1);

            _tbTokenizer = AddPathRow(_optionalGrid, orow++, "Tokenizer Dir:", true, null);
            _optionalGrid.Controls.Add(new Label { Text = "Default: <pack>\\tokenizer", ForeColor = MutedText, AutoSize = true, Anchor = AnchorStyles.Left }, 3, orow - 1);

            _tbMmproj = AddPathRow(_optionalGrid, orow++, "Vision mmproj GGUF:", false, "GGUF files (*.gguf)|*.gguf|All (*.*)|*.*");
            _cbVision = MakeCheck("Enable --vision", false);
            _optionalGrid.Controls.Add(_cbVision, 3, orow - 1);

            _tbVisionExe = AddPathRow(_optionalGrid, orow++, "Vision Executable:", false, "Executable (*.exe)|*.exe|All (*.*)|*.*");
            _tbMmproj.TextChanged += delegate
            {
                if (!_updatingPreset && !string.IsNullOrWhiteSpace(_tbMmproj.Text))
                    AutoFillVisionExe(true);
            };
            _optionalGrid.Controls.Add(new Label { Text = "Auto-filled from bin\\ if mmproj set", ForeColor = MutedText, AutoSize = true, Anchor = AnchorStyles.Left }, 3, orow - 1);

            // Reverse add order for Dock=Top stacking inside Panel
            modelWrap.Controls.Add(_optionalGrid);
            modelWrap.Controls.Add(optBar);
            modelWrap.Controls.Add(mgCore);
            modelGroup.Controls.Add(modelWrap);

            // 3. KV Cache & RDNA2 Kernel Toggles (structured 4-row grid, never overflows horizontally)
            var tuneGroup = MakeGroup("3. 256K KV Cache · RDNA2 Kernel Toggles · Server Endpoint", 162);
            var tg = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, ColumnCount = 1, RowCount = 4 };
            tg.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            tg.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            tg.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
            tg.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));

            var rowA = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false, Margin = new Padding(0) };
            _cmbKv = MakeCombo(78, "nvfp4", "q4_0", "k8v4", "int8", "fp16", "fp8");
            _cmbMaxCtx = MakeEditableCombo(86, "262144", "524288", "131072", "65536", "32768", "16384");
            _cmbKvRes = MakeEditableCombo(78, "20480", "36864", "0");
            _nudPrefill = MakeNum(512, 16384, 4096, 62);
            _nudVramRes = MakeNum(64, 4096, 256, 56);
            _nudConvCache = MakeNum(0, 16384, 2048, 52);
            _cmbEffort = MakeCombo(74, "xhigh", "high", "medium", "low", "off");
            _cmbEffort.SelectedItem = "high";
            AddLabeled(rowA, "KV (--kv):", _cmbKv);
            AddLabeled(rowA, "Max Ctx:", _cmbMaxCtx);
            AddLabeled(rowA, "KV VRAM Cells:", _cmbKvRes);
            AddLabeled(rowA, "Prefill:", _nudPrefill);
            AddLabeled(rowA, "VRAM Res MiB:", _nudVramRes);
            AddLabeled(rowA, "Conv Cache:", _nudConvCache);
            AddLabeled(rowA, "Thinking:", _cmbEffort);
            tg.Controls.Add(rowA, 0, 0);

            var rowB = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false, Margin = new Padding(0) };
            _nudArenaPin = MakeNum(0, 64, 11, 46);
            _nudRamKeep = MakeNum(0, 64, 4, 46);
            _nudExpdecR = MakeNum(1, 8, 2, 42);
            _nudExpdecDR = MakeNum(1, 8, 4, 42);
            _nudExpdecMinB = MakeNum(1, 16, 2, 42);
            _nudParallel = MakeNum(1, 8, 1, 40);
            _tbHost = new TextBox { Text = "127.0.0.1", Width = 96, BackColor = InputDark, ForeColor = TextLight, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(2, 3, 6, 0) };
            _nudPort = MakeNum(1024, 65535, 8179, 64);
            _cbOpenBrowser = MakeCheck("Open Browser Ready", false);
            AddLabeled(rowB, "Arena Pin (GiB):", _nudArenaPin);
            AddLabeled(rowB, "RAM Keep (GiB):", _nudRamKeep);
            AddLabeled(rowB, "EXPDEC R:", _nudExpdecR);
            AddLabeled(rowB, "DR:", _nudExpdecDR);
            AddLabeled(rowB, "MINB:", _nudExpdecMinB);
            AddLabeled(rowB, "Parallel:", _nudParallel);
            AddLabeled(rowB, "Host:", _tbHost);
            AddLabeled(rowB, "Port:", _nudPort);
            rowB.Controls.Add(_cbOpenBrowser);
            tg.Controls.Add(rowB, 0, 1);

            var rowC = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, ColumnCount = 4, RowCount = 1, Margin = new Padding(0) };
            var rowD = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, ColumnCount = 5, RowCount = 1, Margin = new Padding(0) };
            for (int c = 0; c < 4; c++)
                rowC.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            for (int c = 0; c < 5; c++)
                rowD.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));

            _cbExperimental = MakeCheck("Experimental RDNA2 (GFX103X)", true);
            _cbPrefillMmq = MakeCheck("PREFILL_MMQ (MMQ Prefill)", true);
            _cbDenseI8 = MakeCheck("DENSE_I8 (+UPMIX / F32O)", true);
            _cbProvenSafe = MakeCheck("Proven Flags (ROUTE/HC_Q8/TSUM)", true);
            _cbExpdec = MakeCheck("EXPDEC (Gate/Up)", true);
            _cbExpdecDown = MakeCheck("EXPDEC_DOWN (MoE Down)", true);
            _cbMtpHeadProxy = MakeCheck("MTP 2-bit Draft Proxy", true);
            _cbShStreamOff = MakeCheck("SH_STREAM=0 (Win Safe)", true);
            _cbDeterministic = MakeCheck("--deterministic", false);

            foreach (var cb in new[] { _cbExperimental, _cbPrefillMmq, _cbDenseI8, _cbProvenSafe, _cbExpdec, _cbExpdecDown, _cbMtpHeadProxy, _cbShStreamOff, _cbDeterministic })
                cb.CheckedChanged += delegate { if (!_updatingPreset) _rbCustom.Checked = true; };

            rowC.Controls.Add(_cbExperimental, 0, 0);
            rowC.Controls.Add(_cbPrefillMmq, 1, 0);
            rowC.Controls.Add(_cbDenseI8, 2, 0);
            rowC.Controls.Add(_cbProvenSafe, 3, 0);
            rowD.Controls.Add(_cbExpdec, 0, 0);
            rowD.Controls.Add(_cbExpdecDown, 1, 0);
            rowD.Controls.Add(_cbMtpHeadProxy, 2, 0);
            rowD.Controls.Add(_cbShStreamOff, 3, 0);
            rowD.Controls.Add(_cbDeterministic, 4, 0);
            tg.Controls.Add(rowC, 0, 2);
            tg.Controls.Add(rowD, 0, 3);

            tuneGroup.Controls.Add(tg);

            // 4. Launch Controls + Live Log
            var logGroup = new GroupBox
            {
                Text = "4. Server Control · Live Console Output",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(150, 190, 255),
                BackColor = PanelDark,
                Padding = new Padding(8, 6, 8, 8)
            };
            var logLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var ctrlFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false };
            _btnStart = MakeButton("Start Server", 124, delegate { StartServerAsync(); });
            _btnStart.BackColor = AccentGreen;
            _btnStop = MakeButton("Stop Server", 110, delegate { StopServerInternal(); });
            _btnStop.BackColor = AccentRed;
            _btnStop.Enabled = false;
            _btnOpenUi = MakeButton("Open Chat UI", 114, delegate { OpenWebUi(); });
            _btnOpenUi.BackColor = AccentBlue;
            var btnCopyUrl = MakeButton("Copy /v1 URL", 108, delegate
            {
                string u = string.Format("http://{0}:{1}/v1", _tbHost.Text.Trim(), (int)_nudPort.Value);
                Clipboard.SetText(u);
                AppendLog("[info] Copied " + u);
            });
            var btnClear = MakeButton("Clear Log", 90, delegate { _logBox.Clear(); });
            _lblStatus = new Label
            {
                Text = "Idle (Port 8179 stopped)",
                AutoSize = true,
                ForeColor = MutedText,
                Font = new Font("Segoe UI Semibold", 9.5f),
                Margin = new Padding(14, 7, 4, 4)
            };
            ctrlFlow.Controls.AddRange(new Control[] { _btnStart, _btnStop, _btnOpenUi, btnCopyUrl, btnClear, _lblStatus });

            var diagFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false };
            _btnLargePages = MakeButton("Large Pages (Admin)", 154, delegate { EnableLargePagesAsync(); });
            _btnLargePages.Height = 27;
            _btnLargePages.Margin = new Padding(3, 2, 4, 2);
            _lblLargePages = new Label
            {
                Text = "Large Pages: checking...",
                AutoSize = true,
                ForeColor = MutedText,
                Font = new Font("Segoe UI", 8.8f),
                Margin = new Padding(4, 6, 14, 2)
            };
            _btnTuneRocblas = MakeButton("Tune rocBLAS", 116, delegate { RunTuneRocblasAsync(); });
            _btnTuneRocblas.Height = 27;
            _btnTuneRocblas.Margin = new Padding(3, 2, 4, 2);
            _lblRocblasTuning = new Label
            {
                Text = "rocBLAS Tuning: checking...",
                AutoSize = true,
                ForeColor = MutedText,
                Font = new Font("Segoe UI", 8.8f),
                Margin = new Padding(4, 6, 4, 2)
            };
            diagFlow.Controls.AddRange(new Control[] { _btnLargePages, _lblLargePages, _btnTuneRocblas, _lblRocblasTuning });

            logLayout.Controls.Add(ctrlFlow, 0, 0);
            logLayout.Controls.Add(diagFlow, 0, 1);

            _logBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.FromArgb(16, 18, 22),
                ForeColor = Color.FromArgb(215, 224, 234),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.FixedSingle,
                WordWrap = false
            };
            logLayout.Controls.Add(_logBox, 0, 2);
            logGroup.Controls.Add(logLayout);

            // Reverse order so Dock=Top stacks top-down and Dock=Fill claims remaining space!
            _modelSpacer = WithSpacer(modelGroup, 6);
            container.Controls.Add(logGroup);
            container.Controls.Add(WithSpacer(tuneGroup, 6));
            container.Controls.Add(_modelSpacer);
            container.Controls.Add(WithSpacer(topGroup, 6));
            Controls.Add(container);
        }

        private void SetOptionalExpanded(bool expand)
        {
            _showOptional = expand;
            _optionalGrid.Visible = expand;
            _modelSpacer.Height = (expand ? 336 : 180) + 6;
            _btnToggleOptional.Text = expand
                ? "Hide Optional Paths (Profile / MTP / Tokenizer / Vision)"
                : "Show Optional Paths (Profile / MTP / Tokenizer / Vision)";
        }

        private static Panel WithSpacer(Control inner, int bottomGap)
        {
            return new Panel { Dock = DockStyle.Top, Height = inner.Height + bottomGap, Padding = new Padding(0, 0, 0, bottomGap), Controls = { inner } };
        }

        private GroupBox MakeGroup(string title, int height)
        {
            return new GroupBox
            {
                Text = title,
                Dock = DockStyle.Fill,
                Height = height,
                ForeColor = Color.FromArgb(150, 190, 255),
                BackColor = PanelDark,
                Padding = new Padding(8, 6, 8, 6)
            };
        }

        private Button MakeButton(string text, int width, EventHandler onClick)
        {
            var b = new Button
            {
                Text = text,
                Width = width,
                Height = 29,
                FlatStyle = FlatStyle.Flat,
                BackColor = InputDark,
                ForeColor = TextLight,
                Cursor = Cursors.Hand,
                Margin = new Padding(3, 3, 5, 3)
            };
            b.FlatAppearance.BorderColor = BorderDark;
            b.Click += onClick;
            return b;
        }

        private CheckBox MakeCheck(string text, bool isChecked)
        {
            return new CheckBox
            {
                Text = text,
                Checked = isChecked,
                AutoSize = true,
                ForeColor = TextLight,
                Margin = new Padding(6, 5, 10, 3)
            };
        }

        private ComboBox MakeCombo(int width, params string[] items)
        {
            var c = new ComboBox
            {
                Width = width,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = InputDark,
                ForeColor = TextLight,
                FlatStyle = FlatStyle.Flat
            };
            c.Items.AddRange(items);
            if (items.Length > 0) c.SelectedIndex = 0;
            return c;
        }

        private ComboBox MakeEditableCombo(int width, params string[] items)
        {
            var c = new ComboBox
            {
                Width = width,
                DropDownStyle = ComboBoxStyle.DropDown,
                BackColor = InputDark,
                ForeColor = TextLight,
                FlatStyle = FlatStyle.Flat
            };
            c.Items.AddRange(items);
            if (items.Length > 0) c.Text = items[0];
            return c;
        }

        private NumericUpDown MakeNum(int min, int max, int val, int width)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Value = val,
                Width = width,
                BackColor = InputDark,
                ForeColor = TextLight,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private void AddLabeled(FlowLayoutPanel panel, string label, Control ctrl)
        {
            panel.Controls.Add(new Label
            {
                Text = label,
                AutoSize = true,
                ForeColor = MutedText,
                Margin = new Padding(6, 6, 2, 3)
            });
            panel.Controls.Add(ctrl);
        }

        private TextBox AddPathRow(TableLayoutPanel grid, int row, string label, bool isFolder, string filter)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            var lbl = new Label { Text = label, ForeColor = MutedText, AutoSize = true, Anchor = AnchorStyles.Left };
            var tb = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = InputDark,
                ForeColor = TextLight,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(2, 3, 4, 3)
            };
            var btn = MakeButton("Browse...", 84, delegate
            {
                if (isFolder)
                {
                    using (var fbd = new FolderBrowserDialog())
                    {
                        if (Directory.Exists(tb.Text)) fbd.SelectedPath = tb.Text;
                        if (fbd.ShowDialog(this) == DialogResult.OK)
                            tb.Text = fbd.SelectedPath;
                    }
                }
                else
                {
                    using (var ofd = new OpenFileDialog { Filter = filter ?? "All files (*.*)|*.*" })
                    {
                        if (File.Exists(tb.Text)) ofd.InitialDirectory = Path.GetDirectoryName(tb.Text);
                        if (ofd.ShowDialog(this) == DialogResult.OK)
                            tb.Text = ofd.FileName;
                    }
                }
            });
            btn.Height = 24;
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(tb, 1, row);
            grid.Controls.Add(btn, 2, row);
            return tb;
        }

        private void ApplyPresetFast()
        {
            _updatingPreset = true;
            _rbFast.Checked = true;
            _cmbKv.SelectedItem = "nvfp4";
            _cmbMaxCtx.Text = "262144";
            _cmbKvRes.Text = "20480";
            _cbExperimental.Checked = true;
            _cbPrefillMmq.Checked = true;
            _cbDenseI8.Checked = true;
            _cbExpdec.Checked = true;
            _cbExpdecDown.Checked = true;
            _cbMtpHeadProxy.Checked = true;
            _nudExpdecR.Value = 2;
            _nudExpdecDR.Value = 4;
            _nudExpdecMinB.Value = 2;
            _cbProvenSafe.Checked = true;
            _cbShStreamOff.Checked = true;
            _cbDeterministic.Checked = false;
            _nudArenaPin.Value = 11;
            _nudRamKeep.Value = 4;
            _nudConvCache.Value = 2048;
            _nudParallel.Value = 1;
            _updatingPreset = false;
        }

        private void ApplyPresetStrict()
        {
            _updatingPreset = true;
            _rbStrict.Checked = true;
            _cmbKv.SelectedItem = "nvfp4";
            _cmbMaxCtx.Text = "262144";
            _cmbKvRes.Text = "20480";
            _cbExperimental.Checked = false;
            _cbPrefillMmq.Checked = false;
            _cbDenseI8.Checked = false;
            _cbExpdec.Checked = true;
            _cbExpdecDown.Checked = true;
            _cbMtpHeadProxy.Checked = false;
            _nudExpdecR.Value = 1;
            _nudExpdecDR.Value = 4;
            _nudExpdecMinB.Value = 4;
            _cbProvenSafe.Checked = true;
            _cbShStreamOff.Checked = true;
            _cbDeterministic.Checked = false;
            _nudArenaPin.Value = 11;
            _nudRamKeep.Value = 4;
            _nudConvCache.Value = 2048;
            _nudParallel.Value = 1;
            _updatingPreset = false;
        }

        private static string SanitizeSlug(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "model";
            var sb = new StringBuilder();
            foreach (char ch in name.Trim())
            {
                if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_') sb.Append(ch);
                else if (ch == ' ' || ch == '.') sb.Append('-');
            }
            string s = sb.ToString().Trim('-');
            return string.IsNullOrEmpty(s) ? "model" : s;
        }

        private string DeriveModelName()
        {
            string raw = "";
            if (!string.IsNullOrWhiteSpace(_tbTrunk.Text))
                raw = Path.GetFileNameWithoutExtension(_tbTrunk.Text.Trim());
            else if (!string.IsNullOrWhiteSpace(_tbPack.Text))
                raw = Path.GetFileName(_tbPack.Text.Trim().TrimEnd('\\', '/'));
            if (string.IsNullOrWhiteSpace(raw)) return "qwen4-35b-a3b";
            if (raw.StartsWith("trunk40-", StringComparison.OrdinalIgnoreCase))
                raw = raw.Substring(8);
            return SanitizeSlug(raw).ToLowerInvariant();
        }

        private static void WriteUniformProfile(string path, int nLayer, int nExpert)
        {
            int count = nLayer * nExpert;
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(Encoding.ASCII.GetBytes("STRP"));
                bw.Write((uint)1);
                bw.Write((uint)nLayer);
                bw.Write((uint)nExpert);
                bw.Write((uint)count);
                bw.Write((uint)count);
                var table = new int[nLayer * nExpert];
                int slot = 0;
                for (int e = 0; e < nExpert; e++)
                {
                    for (int l = 0; l < nLayer; l++)
                    {
                        bw.Write((ushort)l);
                        bw.Write((ushort)e);
                        table[l * nExpert + e] = slot++;
                    }
                }
                for (int i = 0; i < table.Length; i++)
                    bw.Write(table[i]);
            }
        }

        private void PrepareRawGgufAsync()
        {
            string py = _tbPythonExe.Text.Trim();
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AutoDetectPython();
                py = _tbPythonExe.Text.Trim();
            }
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AlertUser("Select a Python 3.10+ executable first (missing dependencies will be installed automatically).", "Python Missing", MessageBoxIcon.Warning);
                return;
            }
            string splitPy = Path.Combine(_repoRoot, "terminal", "tools", "qwen4_split_gguf.py");
            string packPy = Path.Combine(_repoRoot, "terminal", "tools", "iq_pack.py");
            string mtpPy = Path.Combine(_repoRoot, "terminal", "tools", "qwen4_mtp_rt.py");
            if (!File.Exists(splitPy) || !File.Exists(packPy))
            {
                AlertUser("Preparation tools missing under terminal\\tools\\.", "Tools Missing", MessageBoxIcon.Error);
                return;
            }

            string srcGguf;
            using (var ofd = new OpenFileDialog
            {
                Title = "Select Raw HuggingFace Shard-1 GGUF (e.g. *-00001-of-00002.gguf)",
                Filter = "GGUF files (*.gguf)|*.gguf|All (*.*)|*.*"
            })
            {
                if (File.Exists(_tbTrunk.Text)) ofd.InitialDirectory = Path.GetDirectoryName(_tbTrunk.Text);
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                srcGguf = ofd.FileName;
            }

            string stem = Path.GetFileNameWithoutExtension(srcGguf);
            if (stem.EndsWith("-00001-of-00002", StringComparison.OrdinalIgnoreCase))
                stem = stem.Substring(0, stem.Length - "-00001-of-00002".Length);
            string defaultDest = Directory.Exists(@"C:\Strata-local")
                ? Path.Combine(@"C:\Strata-local", SanitizeSlug(stem))
                : Path.Combine(Path.GetDirectoryName(srcGguf) ?? _binDir, SanitizeSlug(stem) + "-prepared");

            string destDir;
            using (var fbd = new FolderBrowserDialog
            {
                Description = "Pick output folder for prepared trunk40 GGUF, pack/, and mtp-rt/",
                SelectedPath = Directory.Exists(defaultDest) ? defaultDest : Path.GetDirectoryName(defaultDest)
            })
            {
                if (fbd.ShowDialog(this) != DialogResult.OK) return;
                destDir = string.Equals(fbd.SelectedPath, Path.GetDirectoryName(defaultDest), StringComparison.OrdinalIgnoreCase)
                    ? defaultDest
                    : fbd.SelectedPath;
            }

            string slug = SanitizeSlug(stem);
            string trunkOut = Path.Combine(destDir, "trunk40-" + slug + ".gguf");
            string packOut = Path.Combine(destDir, "pack");
            string mtpOut = Path.Combine(destDir, "mtp-rt-blk40");
            string profOut = Path.Combine(destDir, "expert-profile-40x256.bin");

            AppendLog("[prepare] Checking Python environment...");
            Task.Run(delegate
            {
                try
                {
                    string depErr;
                    if (!EnsurePythonDependenciesSync(ref py, true, out depErr))
                    {
                        BeginInvoke(new Action(delegate
                        {
                            AlertUser(depErr + "\n\nClick 'Setup .venv' in Section 2 or select a working Python 3.10+.", "Python Dependency Setup Failed", MessageBoxIcon.Warning);
                        }));
                        return;
                    }
                    Directory.CreateDirectory(destDir);

                    AppendLog("[prepare] 1/4 Splitting merged tensors & trunk view -> " + trunkOut);
                    string termDir = Path.Combine(_repoRoot, "terminal");
                    int rc1 = RunCaptured(py, string.Format("\"{0}\" --gguf \"{1}\" --out \"{2}\"", splitPy, srcGguf, trunkOut), termDir);
                    if (rc1 != 0 || !File.Exists(trunkOut))
                    {
                        AppendLog("[prepare] Failed at qwen4_split_gguf.py");
                        return;
                    }

                    AppendLog("[prepare] 2/4 Building runtime pack -> " + packOut);
                    int rc2 = RunCaptured(py, string.Format("\"{0}\" --gguf \"{1}\" --out \"{2}\" --compat-bf16", packPy, trunkOut, packOut), termDir);
                    if (rc2 != 0 || !File.Exists(Path.Combine(packOut, "index.txt")))
                    {
                        AppendLog("[prepare] Failed at iq_pack.py");
                        return;
                    }

                    bool mtpOk = false;
                    if (File.Exists(mtpPy))
                    {
                        AppendLog("[prepare] 3/4 Extracting MTP blk.40 runtime -> " + mtpOut);
                        int rc3 = RunCaptured(py, string.Format("\"{0}\" --gguf \"{1}\" --out \"{2}\" --experts native", mtpPy, srcGguf, mtpOut), termDir);
                        mtpOk = (rc3 == 0 && File.Exists(Path.Combine(mtpOut, "experts.bin")));
                        if (mtpOk && !File.Exists(Path.Combine(mtpOut, ".strata-prepared.json")))
                            WriteJsonUtf8NoBom(Path.Combine(mtpOut, ".strata-prepared.json"), new Dictionary<string, object> { { "tool", "qwen4_mtp_rt" }, { "version", 1 } });
                        if (!mtpOk) AppendLog("[prepare] Note: No in-file MTP block prepared (MTP will stay off unless supplied separately).");
                    }

                    AppendLog("[prepare] 4/4 Writing 40x256 expert profile -> " + profOut);
                    WriteUniformProfile(profOut, 40, 256);

                    BeginInvoke(new Action(delegate
                    {
                        _tbPack.Text = packOut;
                        _tbTrunk.Text = trunkOut;
                        _cbUseDenseSameAsTrunk.Checked = true;
                        _tbProfile.Text = profOut;
                        _tbTokenizer.Text = "";
                        if (mtpOk)
                        {
                            _tbMtp.Text = mtpOut;
                            _cbEnableMtp.Checked = true;
                        }
                        else
                        {
                            _tbMtp.Text = "";
                            _cbEnableMtp.Checked = false;
                        }
                        SaveState();
                        AppendLog("[prepare] DONE! Prepared files are filled in. Ensure PLE GGUF (--ple-gguf) points to your Qwen4 ngram-BF16 shard, then click Start Server.");
                    }));
                }
                catch (Exception ex)
                {
                    AppendLog("[prepare] Error: " + ex.Message);
                }
            });
        }

        private void AutoDetectModelFolder()
        {
            using (var fbd = new FolderBrowserDialog { Description = "Pick prepared model folder (auto-fills pack, trunk GGUF, profile, PLE, MTP)" })
            {
                if (fbd.ShowDialog(this) != DialogResult.OK) return;
                string dir = fbd.SelectedPath;

                // Detect pack folder (directory containing dense.bin + index.txt, not named *mtp*)
                string foundPack = null;
                var allDirs = new List<string> { dir };
                try { allDirs.AddRange(Directory.GetDirectories(dir, "*", SearchOption.AllDirectories)); } catch { }
                foreach (var d in allDirs)
                {
                    string dl = Path.GetFileName(d).ToLowerInvariant();
                    if (dl.Contains("mtp")) continue;
                    if (File.Exists(Path.Combine(d, "dense.bin")) && File.Exists(Path.Combine(d, "index.txt")))
                    {
                        foundPack = d;
                        break;
                    }
                }
                if (!string.IsNullOrEmpty(foundPack)) _tbPack.Text = foundPack;

                // Detect GGUF files (prefer prepared trunk40 over raw split shards)
                var ggufs = Directory.GetFiles(dir, "*.gguf", SearchOption.AllDirectories);
                string bestTrunk = null;
                foreach (var g in ggufs)
                {
                    string name = Path.GetFileName(g).ToLowerInvariant();
                    if (name.Contains("ngram") || name.Contains("ple"))
                        _tbPle.Text = g;
                    else if (name.Contains("mmproj"))
                    {
                        _tbMmproj.Text = g;
                        AutoFillVisionExe(true);
                    }
                    else if (name.Contains("trunk"))
                        bestTrunk = g;
                    else if (bestTrunk == null)
                        bestTrunk = g;
                }
                if (!string.IsNullOrEmpty(bestTrunk)) _tbTrunk.Text = bestTrunk;

                var profs = Directory.GetFiles(dir, "*expert-profile*.bin", SearchOption.AllDirectories);
                if (profs.Length > 0) _tbProfile.Text = profs[0];

                string foundMtp = null;
                foreach (var d in Directory.GetDirectories(dir, "*mtp*", SearchOption.AllDirectories))
                {
                    if (File.Exists(Path.Combine(d, "experts.bin")) && File.Exists(Path.Combine(d, "dense.bin")))
                    {
                        foundMtp = d;
                        break;
                    }
                    if (foundMtp == null) foundMtp = d;
                }
                if (!string.IsNullOrEmpty(foundMtp))
                {
                    _tbMtp.Text = foundMtp;
                    _cbEnableMtp.Checked = true;
                }

                // Clear redundant custom tokenizer override when <pack>\tokenizer exists
                if (!string.IsNullOrEmpty(foundPack) && Directory.Exists(Path.Combine(foundPack, "tokenizer")))
                    _tbTokenizer.Text = "";

                SaveState();
                AppendLog(string.Format("[auto-detect] Scanned {0} (pack={1}, gguf={2}, mtp={3})",
                    dir,
                    string.IsNullOrEmpty(foundPack) ? "(none)" : Path.GetFileName(foundPack),
                    string.IsNullOrEmpty(bestTrunk) ? "(none)" : Path.GetFileName(bestTrunk),
                    string.IsNullOrEmpty(foundMtp) ? "(none)" : Path.GetFileName(foundMtp)));
            }
        }

        private string FindBundledVisionExe()
        {
            string cpu = Path.Combine(_binDir, "strata-vision.exe");
            string hip = Path.Combine(_binDir, "strata-vision-hip.exe");
            if (File.Exists(cpu)) return cpu;
            if (File.Exists(hip)) return hip;
            return null;
        }

        private void AutoFillVisionExe(bool enableCheckbox)
        {
            if (string.IsNullOrWhiteSpace(_tbMmproj.Text)) return;
            if (string.IsNullOrWhiteSpace(_tbVisionExe.Text) || !File.Exists(_tbVisionExe.Text.Trim()))
            {
                string bundled = FindBundledVisionExe();
                if (!string.IsNullOrEmpty(bundled)) _tbVisionExe.Text = bundled;
            }
            if (enableCheckbox && File.Exists(_tbMmproj.Text.Trim()))
                _cbVision.Checked = true;
        }

        private void AutoDetectPython()
        {
            if (!string.IsNullOrWhiteSpace(_tbPythonExe.Text) && File.Exists(_tbPythonExe.Text)) return;
            var candidates = new[]
            {
                Path.Combine(_repoRoot, "terminal", "python", "python.exe"),
                Path.Combine(_repoRoot, "terminal", ".venv", "Scripts", "python.exe"),
                Path.Combine(_repoRoot, ".venv", "Scripts", "python.exe"),
                Path.Combine(_binDir, "python", "python.exe")
            };
            foreach (var c in candidates)
            {
                if (File.Exists(c)) { _tbPythonExe.Text = c; return; }
            }
            string fromWhere = FindOnPath("python.exe");
            if (!string.IsNullOrEmpty(fromWhere)) _tbPythonExe.Text = fromWhere;
        }

        private static string FindOnPath(string exeName)
        {
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var p in pathEnv.Split(';'))
            {
                try
                {
                    string cand = Path.Combine(p.Trim(), exeName);
                    if (File.Exists(cand) && !cand.ToLowerInvariant().Contains("windowsapps"))
                        return cand;
                }
                catch { }
            }
            return null;
        }

        private Dictionary<string, object> BuildConfigDict()
        {
            var args = new List<string>();
            if (!string.IsNullOrWhiteSpace(_tbPack.Text))
            {
                args.Add("--pack");
                args.Add(_tbPack.Text.Trim());
            }
            if (!string.IsNullOrWhiteSpace(_tbTrunk.Text))
            {
                args.Add("--native");
                args.Add(_tbTrunk.Text.Trim());
                if (_cbUseDenseSameAsTrunk.Checked)
                {
                    args.Add("--native-dense-gguf");
                    args.Add(_tbTrunk.Text.Trim());
                }
            }
            if (_cbNoPle.Checked)
            {
                args.Add("--no-ple");
            }
            else if (!string.IsNullOrWhiteSpace(_tbPle.Text))
            {
                args.Add("--ple-gguf");
                args.Add(_tbPle.Text.Trim());
                args.Add("--ple-io");
                args.Add(_cmbPleIo.Text);
            }
            if (!string.IsNullOrWhiteSpace(_tbProfile.Text))
            {
                args.Add("--expert-profile");
                args.Add(_tbProfile.Text.Trim());
            }
            args.AddRange(new[]
            {
                "--expert-cache", "auto",
                "--prefill", ((int)_nudPrefill.Value).ToString(),
                "--vram-reserve-mib", ((int)_nudVramRes.Value).ToString(),
                "--kv", _cmbKv.Text,
                "--max-context", string.IsNullOrWhiteSpace(_cmbMaxCtx.Text) ? "262144" : _cmbMaxCtx.Text.Trim(),
                "--kv-resident", string.IsNullOrWhiteSpace(_cmbKvRes.Text) ? "20480" : _cmbKvRes.Text.Trim(),
                "--conversation-cache-mib", ((int)_nudConvCache.Value).ToString()
            });
            if (_cbDeterministic.Checked) args.Add("--deterministic");
            if (_cbVision.Checked) args.Add("--vision");

            var env = new Dictionary<string, object>();
            if (!_cbExperimental.Checked)
            {
                env["STRATA_GFX103X_EXPERIMENTAL"] = "0";
                env["STRATA_NO_WAVE32_PATTN"] = "1";
            }
            env["STRATA_PREFILL_MMQ"] = _cbPrefillMmq.Checked ? "1" : "0";
            if (_cbDenseI8.Checked)
            {
                env["STRATA_DENSE_I8"] = "1";
                env["STRATA_DENSE_I8_UPMIX"] = "1";
                env["STRATA_DENSE_I8_F32O"] = "1";
            }
            else
            {
                env["STRATA_DENSE_I8"] = "0";
            }
            env["STRATA_EXPDEC"] = _cbExpdec.Checked ? "1" : "0";
            env["STRATA_EXPDEC_DOWN"] = _cbExpdecDown.Checked ? "1" : "0";
            env["STRATA_EXPDEC_R"] = ((int)_nudExpdecR.Value).ToString();
            env["STRATA_EXPDEC_DR"] = ((int)_nudExpdecDR.Value).ToString();
            env["STRATA_EXPDEC_MINB"] = ((int)_nudExpdecMinB.Value).ToString();
            if (!_cbMtpHeadProxy.Checked)
                env["STRATA_MTP_HEAD_PROXY"] = "0";

            if (_cbProvenSafe.Checked)
            {
                env["STRATA_ROUTE_WIN"] = "1";
                env["STRATA_HC_Q8"] = "1";
                env["STRATA_TSUM"] = "1";
                env["STRATA_CVEC_FUSE"] = "1";
            }
            if (_cbShStreamOff.Checked)
                env["STRATA_SH_STREAM"] = "0";
            env["STRATA_RAM_KEEP_GIB"] = ((int)_nudRamKeep.Value).ToString();
            env["STRATA_ARENA_PIN_GIB"] = ((int)_nudArenaPin.Value).ToString();
            env["STRATA_ROUTE_TAIL_SKIP"] = "0";
            if (_cbExperimental.Checked)
                env["STRATA_ROCBLAS_TUNING"] = _binDir;

            string tokDir = _tbTokenizer.Text.Trim();
            if (string.IsNullOrEmpty(tokDir) && !string.IsNullOrWhiteSpace(_tbPack.Text))
            {
                string guess = Path.Combine(_tbPack.Text.Trim(), "tokenizer");
                if (Directory.Exists(guess)) tokDir = guess;
            }

            string logDir = Path.Combine(_binDir, "logs");
            Directory.CreateDirectory(logDir);

            var cfg = new Dictionary<string, object>
            {
                { "arch", "qwen4exp_q4_lite" },
                { "args", args.ToArray() },
                { "backend", "hip" },
                { "cwd", Path.Combine(_repoRoot, "terminal") },
                { "drafting", "off" },
                { "effort", _cmbEffort.Text },
                { "env", env },
                { "exe", Path.Combine(_binDir, "strata.exe") },
                { "gpu", 0 },
                { "gpus_asked", true },
                { "hip_ordinal", 0 },
                { "host", _tbHost.Text.Trim() },
                { "lib_dirs", new[] { _binDir, Path.Combine(_binDir, "rocm", "bin") } },
                { "log", Path.Combine(logDir, "strata_launcher.log") },
                { "model_name", DeriveModelName() },
                { "open_browser", _cbOpenBrowser.Checked },
                { "port", (int)_nudPort.Value },
                { "thinking", string.Equals(_cmbEffort.Text, "off", StringComparison.OrdinalIgnoreCase) ? "off" : "on" }
            };

            if ((int)_nudParallel.Value > 1)
                cfg["parallel"] = (int)_nudParallel.Value;

            if (!string.IsNullOrEmpty(tokDir)) cfg["tokenizer"] = tokDir;
            if (_cbEnableMtp.Checked && !string.IsNullOrWhiteSpace(_tbMtp.Text))
            {
                cfg["qwen4_mtp"] = _tbMtp.Text.Trim();
                cfg["qwen4_mtp_mode"] = "on";
                cfg["qwen4_mtp_spec"] = (int)_nudSpec.Value;
                args.Add("--spec");
                args.Add(((int)_nudSpec.Value).ToString());
                args.Add("--spec-min-p");
                args.Add(string.IsNullOrWhiteSpace(_tbSpecMinP.Text) ? "0.5" : _tbSpecMinP.Text.Trim());
                cfg["args"] = args.ToArray();
            }
            if (_cbVision.Checked && !string.IsNullOrWhiteSpace(_tbMmproj.Text))
            {
                string visExe = _tbVisionExe.Text.Trim();
                if (string.IsNullOrEmpty(visExe) || !File.Exists(visExe))
                    visExe = FindBundledVisionExe() ?? visExe;
                bool useGpu = visExe.IndexOf("-hip", StringComparison.OrdinalIgnoreCase) >= 0;
                cfg["vision"] = new Dictionary<string, object>
                {
                    { "exe", visExe },
                    { "gpu", useGpu },
                    { "max_tokens", 1024 },
                    { "mmproj", _tbMmproj.Text.Trim() },
                    { "model", _tbTrunk.Text.Trim() },
                    { "threads", 8 }
                };
            }
            return cfg;
        }

        private bool EnsureComgrUnpackedSync()
        {
            string dll = Path.Combine(_binDir, "amd_comgr.dll");
            string dllRocm = Path.Combine(_binDir, "rocm", "bin", "amd_comgr.dll");
            string exe = Path.Combine(_binDir, "strata.exe");
            if (File.Exists(dll) && File.Exists(dllRocm) && File.Exists(exe)) return true;
            string bat = Path.Combine(_binDir, "unpack_comgr.bat");
            if (!File.Exists(bat))
            {
                AppendLog("[error] Runtime files missing (amd_comgr.dll / strata.exe) and unpack_comgr.bat not found in " + _binDir);
                return false;
            }
            AppendLog("[unpack] Extracting compressed runtime binaries (amd_comgr.dll.zip / strata.exe.zip)...");
            var p = Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"")
            {
                WorkingDirectory = _binDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });
            string outStr = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            p.WaitForExit();
            if (!string.IsNullOrWhiteSpace(outStr)) AppendLog(outStr.TrimEnd());
            return p.ExitCode == 0 && File.Exists(dll) && File.Exists(exe);
        }

        private void EnsureComgrUnpackedAsync()
        {
            Task.Run(delegate { EnsureComgrUnpackedSync(); });
        }

        private void SetupTerminalVenvAsync()
        {
            string py = _tbPythonExe.Text.Trim();
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AutoDetectPython();
                py = _tbPythonExe.Text.Trim();
            }
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                MessageBox.Show(this, "Pick an existing Python 3.10+ executable first in 'Server Python (.exe)'.", "Python Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string req = Path.Combine(_repoRoot, "terminal", "requirements.txt");
            if (!File.Exists(req))
            {
                MessageBox.Show(this, "Could not find terminal\\requirements.txt at:\n" + req, "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Task.Run(delegate
            {
                SetStatus("Setting up terminal\\.venv...", Color.Gold);
                string vpy;
                if (EnsureRepoVenvSync(py, out vpy))
                {
                    SetPythonExeThreadSafe(vpy);
                    AppendLog("[venv] Ready: " + vpy);
                    SetStatus("Idle", MutedText);
                }
                else
                {
                    AppendLog("[venv] Failed to configure terminal\\.venv.");
                    SetStatus("Setup .venv failed", AccentRed);
                }
            });
        }

        private void RunUtilityExe(string exeName, string args, string workDir)
        {
            Task.Run(delegate
            {
                EnsureComgrUnpackedSync();
                string exe = Path.Combine(_binDir, exeName);
                RunCaptured(exe, args, workDir);
            });
        }

        private void RunUtilityBatch(string batPath)
        {
            Task.Run(delegate
            {
                RunCaptured("cmd.exe", "/c \"" + batPath + "\"", Path.GetDirectoryName(batPath));
            });
        }

        private bool IsEndpointLoaded(string host, int port)
        {
            try
            {
                using (var wc = new WebClient())
                {
                    string body = wc.DownloadString(string.Format("http://{0}:{1}/health", host, port));
                    return body.Contains("\"loaded\":true") || body.Contains("\"loaded\": true");
                }
            }
            catch { return false; }
        }

        private void RunBenchmarkAsync()
        {
            if (_benchmarkRunning) return;
            string benchPy = Path.Combine(_repoRoot, "docs", "bench-results", "2026-12-13-rx6800m-gfx1031-qwen4-gsq-rco", "bench_ab.py");
            if (!File.Exists(benchPy))
            {
                AlertUser("Benchmark script not found at:\n" + benchPy, "Benchmark Script Missing", MessageBoxIcon.Warning);
                return;
            }
            string py = _tbPythonExe.Text.Trim();
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AutoDetectPython();
                py = _tbPythonExe.Text.Trim();
            }
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AlertUser("Select a Python 3.10+ executable first before running Benchmark.", "Python Missing", MessageBoxIcon.Warning);
                return;
            }

            string host = _tbHost.Text.Trim();
            int port = (int)_nudPort.Value;
            string baseUrl = string.Format("http://{0}:{1}", host, port);
            bool alreadyLoaded = IsEndpointLoaded(host, port);

            if (!alreadyLoaded && (_serverProc == null || _serverProc.HasExited))
            {
                string trunkFile = _tbTrunk.Text.Trim();
                if (string.IsNullOrWhiteSpace(trunkFile) || !File.Exists(trunkFile))
                {
                    AlertUser("Start a server first (or select a valid Model GGUF so Benchmark can start it automatically).", "Server Not Ready", MessageBoxIcon.Warning);
                    return;
                }
                AppendLog("[bench] Server not running; starting server automatically before running 6-prompt benchmark...");
                StartServerAsync();
                if (!_serverLaunchActive && !IsEndpointLoaded(host, port)) return;
            }

            _benchmarkRunning = true;
            _btnBenchmark.Enabled = false;
            SetStatus("Running 6-prompt benchmark...", Color.Gold);

            Task.Run(delegate
            {
                try
                {
                    DateTime deadline = DateTime.UtcNow.AddSeconds(240);
                    while (!IsEndpointLoaded(host, port))
                    {
                        if (DateTime.UtcNow >= deadline)
                        {
                            AppendLog("[bench] Timed out waiting for " + baseUrl + "/health to become ready.");
                            SetStatus("Benchmark wait timed out", AccentRed);
                            return;
                        }
                        if (!_serverLaunchActive && !IsEndpointLoaded(host, port))
                        {
                            AppendLog("[bench] Server stopped before becoming ready.");
                            SetStatus("Benchmark aborted (server stopped)", AccentRed);
                            return;
                        }
                        Thread.Sleep(1000);
                    }

                    string logDir = Path.Combine(_binDir, "logs");
                    Directory.CreateDirectory(logDir);
                    string engLog = Path.Combine(logDir, "strata_launcher.log");
                    string outJson = Path.Combine(logDir, string.Format("bench_{0}.json", DateTime.Now.ToString("yyyyMMdd_HHmmss")));
                    string cliArgs = string.Format("-u \"{0}\" --url \"{1}\" --label launcher_bench --log \"{2}\" --out \"{3}\" --wait-timeout 60",
                        benchPy, baseUrl, engLog, outJson);

                    AppendLog("[bench] Running 6-prompt suite against " + baseUrl + " ...");
                    int rc = RunCaptured(py, cliArgs, Path.GetDirectoryName(benchPy));
                    if (rc == 0)
                    {
                        AppendLog("[bench] Completed! Saved JSON report -> " + outJson);
                        if (IsEndpointLoaded(host, port))
                            SetStatus("READY " + baseUrl + "/v1 (Benchmark complete)", AccentGreen);
                        else
                            SetStatus("Benchmark complete", AccentGreen);
                    }
                    else
                    {
                        AppendLog("[bench] Failed with exit code " + rc);
                        SetStatus("Benchmark failed (exit " + rc + ")", AccentRed);
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[bench] Error: " + ex.Message);
                    SetStatus("Benchmark error", AccentRed);
                }
                finally
                {
                    _benchmarkRunning = false;
                    try { BeginInvoke(new Action(delegate { _btnBenchmark.Enabled = true; })); } catch { }
                }
            });
        }

        private void RefreshLargePagesStatusAsync()
        {
            if (_smokeUi || !string.IsNullOrEmpty(_testConfig) || !string.IsNullOrEmpty(_screenshotPath))
            {
                if (_lblLargePages != null) _lblLargePages.Text = "Large Pages: check skipped";
                return;
            }
            Task.Run(delegate
            {
                bool active = false;
                try
                {
                    var psi = new ProcessStartInfo("whoami.exe", "/priv")
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };
                    using (var p = Process.Start(psi))
                    {
                        string text = p.StandardOutput.ReadToEnd();
                        p.WaitForExit();
                        active = text.IndexOf("SeLockMemoryPrivilege", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
                catch { }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (_lblLargePages == null) return;
                        if (active)
                        {
                            _lblLargePages.Text = "Large Pages: 2 MiB Active";
                            _lblLargePages.ForeColor = Color.FromArgb(115, 220, 150);
                        }
                        else
                        {
                            _lblLargePages.Text = "Large Pages: 4 KB (Grant + Sign Out)";
                            _lblLargePages.ForeColor = Color.FromArgb(245, 196, 81);
                        }
                    }));
                }
                catch { }
            });
        }

        private static string ExtractProbeValue(string line, string key)
        {
            string marker = key + "=";
            int idx = line.IndexOf(marker, StringComparison.Ordinal);
            if (idx < 0) return "";
            int start = idx + marker.Length;
            if (string.Equals(key, "cache_path", StringComparison.Ordinal))
                return line.Substring(start).Trim();
            int end = line.IndexOf(' ', start);
            return (end < 0 ? line.Substring(start) : line.Substring(start, end - start)).Trim();
        }

        private void RefreshRocblasTuningStatusAsync(bool logWarningIfMissing)
        {
            if (_smokeUi || !string.IsNullOrEmpty(_testConfig) || !string.IsNullOrEmpty(_screenshotPath))
            {
                if (_lblRocblasTuning != null) _lblRocblasTuning.Text = "rocBLAS Tuning: check skipped";
                return;
            }
            string tuneExe = Path.Combine(_binDir, "tune_rocblas.exe");
            if (!File.Exists(tuneExe))
            {
                _rocblasTableStatus = "error";
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (_lblRocblasTuning == null) return;
                        _lblRocblasTuning.Text = "rocBLAS Tuning: tune_rocblas.exe missing";
                        _lblRocblasTuning.ForeColor = Color.FromArgb(245, 196, 81);
                    }));
                }
                catch { }
                return;
            }

            Task.Run(delegate
            {
                string output;
                int rc = -1;
                try { rc = RunQuiet(tuneExe, "--probe", _binDir, out output); }
                catch (Exception ex) { output = ex.Message; }

                string probeLine = "";
                if (!string.IsNullOrEmpty(output))
                {
                    foreach (string raw in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string t = raw.Trim();
                        if (t.StartsWith("probe ", StringComparison.Ordinal))
                        {
                            probeLine = t;
                            break;
                        }
                    }
                }

                string arch = ExtractProbeValue(probeLine, "device_arch");
                string mp = ExtractProbeValue(probeLine, "mp");
                string verTag = ExtractProbeValue(probeLine, "version_tag");
                string cachePath = ExtractProbeValue(probeLine, "cache_path");
                if (string.IsNullOrEmpty(verTag))
                    verTag = ExtractProbeValue(probeLine, "rocblas_version").TrimEnd('.');

                _rocblasArch = arch;
                _rocblasMp = mp;
                _rocblasVersionTag = verTag;
                _rocblasCachePath = cachePath;

                string status = "error";
                string badgeText = "rocBLAS Tuning: GPU probe unavailable";
                Color badgeColor = MutedText;
                bool highlightBtn = false;

                if (rc == 0 && !string.IsNullOrEmpty(arch) && !string.IsNullOrEmpty(verTag))
                {
                    bool hasCache = !string.IsNullOrEmpty(cachePath) && File.Exists(cachePath);
                    string binMpName = string.IsNullOrEmpty(mp) ? "" : string.Format("{0}-mp{1}-rocblas-{2}.txt", arch, mp, verTag);
                    string binArchName = string.Format("{0}-rocblas-{1}.txt", arch, verTag);
                    bool hasBinMp = !string.IsNullOrEmpty(binMpName) && File.Exists(Path.Combine(_binDir, binMpName));
                    bool hasBinArch = File.Exists(Path.Combine(_binDir, binArchName));

                    if (hasCache && hasBinMp)
                    {
                        status = "active";
                        badgeText = string.Format("rocBLAS Tuning: Active (Cache + bin, {0} mp{1})", arch, mp);
                        badgeColor = Color.FromArgb(115, 220, 150);
                    }
                    else if (hasCache)
                    {
                        status = "active";
                        badgeText = string.Format("rocBLAS Tuning: Active (Cache, {0} mp{1})", arch, mp);
                        badgeColor = Color.FromArgb(115, 220, 150);
                    }
                    else if (hasBinMp)
                    {
                        status = "active";
                        badgeText = string.Format("rocBLAS Tuning: Active (bin, {0} mp{1})", arch, mp);
                        badgeColor = Color.FromArgb(115, 220, 150);
                    }
                    else if (hasBinArch)
                    {
                        status = "arch";
                        badgeText = string.Format("rocBLAS Tuning: Arch match only ({0}; mp{1} untuned)", arch, mp);
                        badgeColor = Color.FromArgb(245, 220, 120);
                        highlightBtn = true;
                    }
                    else
                    {
                        status = "missing";
                        badgeText = string.Format("rocBLAS Tuning: MISSING ({0} mp{1}) — click Tune rocBLAS!", arch, mp);
                        badgeColor = Color.FromArgb(245, 196, 81);
                        highlightBtn = true;
                    }
                }

                _rocblasTableStatus = status;
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (_lblRocblasTuning != null)
                        {
                            _lblRocblasTuning.Text = badgeText;
                            _lblRocblasTuning.ForeColor = badgeColor;
                        }
                        if (_btnTuneRocblas != null)
                        {
                            _btnTuneRocblas.BackColor = highlightBtn ? Color.FromArgb(145, 102, 24) : InputDark;
                            _btnTuneRocblas.FlatAppearance.BorderColor = highlightBtn ? Color.FromArgb(245, 196, 81) : BorderDark;
                        }
                        if (logWarningIfMissing && status == "missing")
                        {
                            AppendLog(string.Format(
                                "[rocblas] WARNING: No rocBLAS tuning table found for {0} (mp={1}, rocBLAS {2}) in bin\\ or cache. " +
                                "Prefill falls back to rocBLAS default kernels (up to 6x slower on some shapes). Click 'Tune rocBLAS' to generate it (~1-2 min).",
                                arch, mp, verTag));
                        }
                        else if (logWarningIfMissing && status == "arch")
                        {
                            AppendLog(string.Format(
                                "[rocblas] INFO: Using architecture-wide table for {0}; no mp={1}-specific table found. Click 'Tune rocBLAS' to calibrate for this exact card.",
                                arch, mp));
                        }
                    }));
                }
                catch { }
            });
        }

        private void RunTuneRocblasAsync()
        {
            if (_tuneRocblasRunning) return;
            if (_benchmarkRunning)
            {
                AlertUser("Wait for the running Benchmark to finish before running Tune rocBLAS.", "Benchmark Running", MessageBoxIcon.Information);
                return;
            }
            if (_serverProc != null && !_serverProc.HasExited)
            {
                AlertUser("Stop the running Strata server first so Tune rocBLAS has exclusive access to the GPU.", "Server Running", MessageBoxIcon.Warning);
                return;
            }
            string tuneExe = Path.Combine(_binDir, "tune_rocblas.exe");
            if (!File.Exists(tuneExe))
            {
                AlertUser("Missing helper executable:\n" + tuneExe, "tune_rocblas.exe Missing", MessageBoxIcon.Error);
                return;
            }
            if (_rocblasTableStatus == "active")
            {
                var confirm = MessageBox.Show(this,
                    string.Format("A calibrated rocBLAS tuning table already exists for your GPU ({0} mp={1}, rocBLAS {2}).\n\nRe-run tune_rocblas calibration anyway? (Writes cache + bin\\ copy; takes ~1-2 minutes.)",
                        string.IsNullOrEmpty(_rocblasArch) ? "current GPU" : _rocblasArch,
                        string.IsNullOrEmpty(_rocblasMp) ? "?" : _rocblasMp,
                        string.IsNullOrEmpty(_rocblasVersionTag) ? "?" : _rocblasVersionTag),
                    "Re-run Tune rocBLAS?",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes) return;
            }

            _tuneRocblasRunning = true;
            _btnTuneRocblas.Enabled = false;
            SetStatus("Calibrating rocBLAS prefill kernels...", Color.Gold);
            AppendLog("[rocblas] Starting tune_rocblas.exe --qwen4 --to-cache (calibrating Qwen4-35B-A3B FP16 prefill shapes for your GPU)...");

            Task.Run(delegate
            {
                try
                {
                    int rc = RunCaptured(tuneExe, "--qwen4 --to-cache", _binDir);
                    if (rc == 0)
                    {
                        string cacheFile = _rocblasCachePath;
                        if (!string.IsNullOrEmpty(cacheFile) && File.Exists(cacheFile))
                        {
                            AppendLog("[rocblas] Saved user cache table -> " + cacheFile);
                            if (!string.IsNullOrEmpty(_rocblasArch) && !string.IsNullOrEmpty(_rocblasMp) && !string.IsNullOrEmpty(_rocblasVersionTag))
                            {
                                string binCopy = Path.Combine(_binDir, string.Format("{0}-mp{1}-rocblas-{2}.txt", _rocblasArch, _rocblasMp, _rocblasVersionTag));
                                try
                                {
                                    File.Copy(cacheFile, binCopy, true);
                                    AppendLog("[rocblas] Copied table to bin\\ -> " + binCopy);
                                }
                                catch (Exception copyEx)
                                {
                                    AppendLog("[rocblas] Note: cache table active, could not copy into bin\\ (" + copyEx.Message + ")");
                                }
                            }
                        }
                        else
                        {
                            AppendLog("[rocblas] Calibration finished (--to-cache).");
                        }
                        _dismissedMissingTuningPrompt = false;
                        SetStatus("rocBLAS tuning table ready", AccentGreen);
                        RefreshRocblasTuningStatusAsync(false);
                    }
                    else
                    {
                        AppendLog("[rocblas] tune_rocblas.exe exited with code " + rc);
                        SetStatus("Tune rocBLAS failed (exit " + rc + ")", AccentRed);
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[rocblas] Error: " + ex.Message);
                    SetStatus("Tune rocBLAS error", AccentRed);
                }
                finally
                {
                    _tuneRocblasRunning = false;
                    try { BeginInvoke(new Action(delegate { _btnTuneRocblas.Enabled = true; })); } catch { }
                }
            });
        }

        private void EnableLargePagesAsync()
        {
            string ps1 = Path.Combine(_binDir, "enable_large_pages.ps1");
            if (!File.Exists(ps1))
            {
                AlertUser("Missing helper script:\n" + ps1, "Helper Missing", MessageBoxIcon.Error);
                return;
            }
            string targetSid = "";
            bool isAdmin = false;
            try
            {
                var id = WindowsIdentity.GetCurrent();
                targetSid = id.User != null ? id.User.Value : "";
                isAdmin = new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { }

            string logDir = Path.Combine(_binDir, "logs");
            Directory.CreateDirectory(logDir);
            string lpLog = Path.Combine(logDir, "large_pages.log");
            string psExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            string args = string.Format("-NoProfile -ExecutionPolicy Bypass -File \"{0}\" -TargetSid \"{1}\" -LogFile \"{2}\"",
                ps1, targetSid, lpLog);

            if (isAdmin)
            {
                AppendLog("[large-pages] Launcher already elevated (Administrator); applying SeLockMemoryPrivilege...");
                Task.Run(delegate
                {
                    int rc = RunCaptured(psExe, args, _binDir);
                    CompleteLargePagesUpdate(rc, lpLog);
                });
                return;
            }

            AppendLog("[large-pages] Opening Windows UAC prompt (on UI STA thread)...");
            Process proc = null;
            try
            {
                var psi = new ProcessStartInfo(psExe, args)
                {
                    WorkingDirectory = _binDir,
                    UseShellExecute = true,
                    Verb = "runas",
                    ErrorDialog = true,
                    ErrorDialogParentHandle = Handle
                };
                proc = Process.Start(psi);
            }
            catch (Exception ex)
            {
                AppendLog("[large-pages] UAC prompt cancelled or failed: " + ex.Message);
                return;
            }

            if (proc == null)
            {
                AppendLog("[large-pages] Elevation process did not start.");
                return;
            }

            Task.Run(delegate
            {
                int rc = -1;
                try
                {
                    proc.WaitForExit();
                    rc = proc.ExitCode;
                }
                finally
                {
                    proc.Dispose();
                }
                CompleteLargePagesUpdate(rc, lpLog);
            });
        }

        private void CompleteLargePagesUpdate(int rc, string lpLog)
        {
            if (File.Exists(lpLog))
            {
                try
                {
                    foreach (string line in File.ReadAllLines(lpLog))
                        if (!string.IsNullOrWhiteSpace(line)) AppendLog("[large-pages] " + line);
                }
                catch { }
            }
            AppendLog("[large-pages] Helper exited with code " + rc);
            try
            {
                BeginInvoke(new Action(delegate
                {
                    RefreshLargePagesStatusAsync();
                    if (rc == 0)
                    {
                        MessageBox.Show(this,
                            "SeLockMemoryPrivilege is configured.\n\nIf the badge still says '4 KB (Grant + Sign Out)', sign out of Windows and sign back in (or reboot) once to activate 2 MiB Large Pages.",
                            "Large Pages Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }));
            }
            catch { }
        }

        private int RunCaptured(string file, string args, string workDir)
        {
            string unused;
            return RunProcessCore(file, args, workDir, true, out unused);
        }

        private int RunQuiet(string file, string args, string workDir, out string output)
        {
            return RunProcessCore(file, args, workDir, false, out output);
        }

        private int RunProcessCore(string file, string args, string workDir, bool logLive, out string combinedOutput)
        {
            var sb = new StringBuilder();
            object sbLock = new object();
            var psi = new ProcessStartInfo(file, args)
            {
                WorkingDirectory = Directory.Exists(workDir) ? workDir : _binDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.EnvironmentVariables["PATH"] = _binDir + ";" + Path.Combine(_binDir, "rocm", "bin") + ";" + Environment.GetEnvironmentVariable("PATH");
            psi.EnvironmentVariables["PYTHONUTF8"] = "1";
            using (var p = new Process { StartInfo = psi })
            {
                p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    lock (sbLock) sb.AppendLine(e.Data);
                    if (logLive) AppendLog(e.Data);
                };
                p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e)
                {
                    if (e.Data == null) return;
                    lock (sbLock) sb.AppendLine(e.Data);
                    if (logLive) AppendLog(e.Data);
                };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                lock (sbLock) combinedOutput = sb.ToString();
                if (logLive) AppendLog("[exit] " + Path.GetFileName(file) + " -> " + p.ExitCode);
                return p.ExitCode;
            }
        }

        private void SetPythonExeThreadSafe(string pyPath)
        {
            if (IsDisposed) return;
            Action apply = delegate
            {
                _tbPythonExe.Text = pyPath;
                if (string.IsNullOrEmpty(_testConfig) && !_smokeUi) SaveState();
            };
            if (InvokeRequired) Invoke(apply);
            else apply();
        }

        private bool IsRepoVenvPython(string py)
        {
            string expected = Path.Combine(_repoRoot, "terminal", ".venv", "Scripts", "python.exe");
            return string.Equals(Path.GetFullPath(py), Path.GetFullPath(expected), StringComparison.OrdinalIgnoreCase);
        }

        private bool CheckMissingPythonPackages(string py, bool fullRuntime, out List<string> missing, out string errorOut)
        {
            missing = new List<string>();
            errorOut = "";
            string checks = fullRuntime
                ? "[('jinja2','jinja2'),('numpy','numpy'),('yaml','pyyaml'),('regex','regex'),('PIL','pillow'),('psutil','psutil'),('zstandard','zstandard'),('requests','requests'),('tqdm','tqdm'),('colorama','colorama')]"
                : "[('numpy','numpy')]";
            string script = "import sys; req=" + checks + "; miss=[]; "
                + "exec('for m,p in req:\\n try:__import__(m)\\n except Exception:miss.append(p)'); "
                + "print('MISSING:'+' '.join(miss)) if miss else None; sys.exit(2 if miss else 0)";
            string termDir = Path.Combine(_repoRoot, "terminal");
            string workDir = Directory.Exists(termDir) ? termDir : _repoRoot;
            string outStr;
            int rc = RunQuiet(py, "-c \"" + script + "\"", workDir, out outStr);
            if (rc == 0) return true;
            foreach (string rawLine in outStr.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                if (line.StartsWith("MISSING:", StringComparison.Ordinal))
                {
                    string rest = line.Substring("MISSING:".Length).Trim();
                    foreach (string pkg in rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        if (!missing.Contains(pkg)) missing.Add(pkg);
                }
            }
            if (missing.Count == 0)
                errorOut = string.Format("Python import check failed (exit {0}): {1}", rc, outStr.Trim());
            return false;
        }

        private bool PipInstallPackages(string py, IEnumerable<string> packages, bool tryRequirementsFirst, string workDir)
        {
            string pipCheckOut;
            if (RunQuiet(py, "-m pip --version", workDir, out pipCheckOut) != 0)
            {
                AppendLog("[deps] Bootstrapping pip via ensurepip...");
                RunCaptured(py, "-m ensurepip --upgrade", workDir);
            }
            if (tryRequirementsFirst)
            {
                string req = Path.Combine(_repoRoot, "terminal", "requirements.txt");
                if (File.Exists(req))
                {
                    AppendLog("[deps] Installing packages from terminal\\requirements.txt...");
                    if (RunCaptured(py, string.Format("-m pip install --disable-pip-version-check --progress-bar off --no-input -r \"{0}\"", req), workDir) == 0)
                        return true;
                    AppendLog("[deps] Pinned requirements install failed; falling back to unpinned missing packages...");
                }
            }
            var pkgList = new List<string>(packages);
            if (pkgList.Count == 0) return true;
            string pkgArgs = string.Join(" ", pkgList);
            AppendLog("[deps] Running: pip install " + pkgArgs);
            return RunCaptured(py, "-m pip install --disable-pip-version-check --progress-bar off --no-input " + pkgArgs, workDir) == 0;
        }

        private bool EnsureRepoVenvSync(string basePy, out string venvPy)
        {
            string termDir = Path.Combine(_repoRoot, "terminal");
            string venvDir = Path.Combine(termDir, ".venv");
            venvPy = Path.Combine(venvDir, "Scripts", "python.exe");
            if (!File.Exists(venvPy))
            {
                AppendLog("[venv] Creating " + venvDir + " ...");
                if (RunCaptured(basePy, string.Format("-m venv \"{0}\"", venvDir), termDir) != 0 || !File.Exists(venvPy))
                    return false;
            }
            var allRuntime = new[] { "jinja2", "numpy", "pyyaml", "regex", "pillow", "psutil", "zstandard", "requests", "tqdm", "colorama" };
            return PipInstallPackages(venvPy, allRuntime, true, termDir);
        }

        private bool EnsurePythonDependenciesSync(ref string py, bool fullRuntime, out string failReason)
        {
            failReason = "";
            List<string> missing;
            string checkErr;
            if (CheckMissingPythonPackages(py, fullRuntime, out missing, out checkErr))
                return true;

            if (missing.Count == 0)
            {
                failReason = checkErr;
                return false;
            }

            string missSummary = string.Join(", ", missing);
            AppendLog("[deps] Missing Python packages detected (" + missSummary + "). Installing automatically...");
            SetStatus("Installing Python packages (" + missSummary + ")...", Color.Gold);

            string termDir = Path.Combine(_repoRoot, "terminal");
            string workDir = Directory.Exists(termDir) ? termDir : _repoRoot;
            bool isRepoVenv = IsRepoVenvPython(py);

            bool installed = PipInstallPackages(py, missing, isRepoVenv, workDir);
            if (installed && CheckMissingPythonPackages(py, fullRuntime, out missing, out checkErr))
            {
                AppendLog("[deps] All required Python dependencies verified.");
                return true;
            }

            if (!isRepoVenv && Directory.Exists(termDir))
            {
                AppendLog("[deps] Direct install into selected Python failed or stayed incomplete; falling back to repo terminal\\.venv...");
                SetStatus("Creating terminal\\.venv and installing dependencies...", Color.Gold);
                string vpy;
                if (EnsureRepoVenvSync(py, out vpy) && CheckMissingPythonPackages(vpy, fullRuntime, out missing, out checkErr))
                {
                    py = vpy;
                    SetPythonExeThreadSafe(vpy);
                    AppendLog("[deps] Switched Server Python to " + vpy + " with all dependencies installed.");
                    return true;
                }
            }

            failReason = missing.Count > 0
                ? "Auto-install could not install required Python packages (" + string.Join(", ", missing) + "). Check internet access or run Setup .venv manually."
                : (!string.IsNullOrEmpty(checkErr) ? checkErr : "Python dependency verification failed after install.");
            return false;
        }

        private void AlertUser(string text, string caption, MessageBoxIcon icon)
        {
            AppendLog("[alert] " + caption + ": " + text);
            if (!string.IsNullOrEmpty(_testConfig) || _smokeUi)
                throw new InvalidOperationException(caption + ": " + text);
            MessageBox.Show(this, text, caption, MessageBoxButtons.OK, icon);
        }

        private void StartServerAsync()
        {
            if (_serverProc != null && !_serverProc.HasExited) return;
            string py = _tbPythonExe.Text.Trim();
            string serverPy = Path.Combine(_repoRoot, "terminal", "serve", "server.py");
            if (!File.Exists(serverPy))
            {
                AlertUser("terminal\\serve\\server.py not found under:\n" + _repoRoot, "Missing Repo Files", MessageBoxIcon.Error);
                return;
            }
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AutoDetectPython();
                py = _tbPythonExe.Text.Trim();
            }
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AlertUser("Select a Python 3.10+ executable first (missing dependencies will be installed automatically on launch).", "Python Missing", MessageBoxIcon.Warning);
                return;
            }
            string trunkFile = _tbTrunk.Text.Trim();
            if (string.IsNullOrWhiteSpace(trunkFile) || !File.Exists(trunkFile))
            {
                AlertUser("Select a valid native Trunk GGUF model file first.", "Model Missing", MessageBoxIcon.Warning);
                return;
            }
            if (Path.GetFileName(trunkFile).ToLowerInvariant().Contains("-00001-of-") && string.IsNullOrWhiteSpace(_tbPack.Text))
            {
                AlertUser("You selected an unprepared HuggingFace split shard (*-00001-of-*.gguf) without a Pack Folder.\n\nClick 'Prepare GGUF...' in Section 1 first to generate trunk40 GGUF, pack/, mtp-rt-blk40/, and expert-profile.", "Raw Shard Needs Preparation", MessageBoxIcon.Warning);
                return;
            }
            if (_cbExperimental.Checked && _rocblasTableStatus == "missing" && !_dismissedMissingTuningPrompt && string.IsNullOrEmpty(_testConfig) && !_smokeUi)
            {
                var ans = MessageBox.Show(this,
                    string.Format("No rocBLAS tuning table was found in bin\\ or cache for your GPU ({0}, mp={1}, rocBLAS {2}).\n\nWithout a calibrated table, rocBLAS falls back to default kernels (up to 6x slower on some prefill shapes).\n\nRun Tune rocBLAS (--qwen4 --to-cache) now before starting the server? (~1-2 min)\n\nYes = Calibrate rocBLAS now\nNo = Start Server anyway",
                        string.IsNullOrEmpty(_rocblasArch) ? "detected GPU" : _rocblasArch,
                        string.IsNullOrEmpty(_rocblasMp) ? "?" : _rocblasMp,
                        string.IsNullOrEmpty(_rocblasVersionTag) ? "?" : _rocblasVersionTag),
                    "Missing rocBLAS Tuning Table",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (ans == DialogResult.Yes)
                {
                    RunTuneRocblasAsync();
                    return;
                }
                _dismissedMissingTuningPrompt = true;
            }

            if (string.IsNullOrEmpty(_testConfig) && !_smokeUi) SaveState();
            var cfg = BuildConfigDict();
            string cfgPath = Path.Combine(_binDir, "active_launch_config.json");
            WriteJsonUtf8NoBom(cfgPath, cfg);

            string host = _tbHost.Text.Trim();
            int port = (int)_nudPort.Value;

            _serverLaunchActive = true;
            _btnStart.Enabled = false;
            _btnStop.Enabled = true;
            SetStatus("Starting engine (loading weights)...", Color.Gold);

            Task.Run(delegate
            {
                if (!EnsureComgrUnpackedSync())
                {
                    _serverLaunchActive = false;
                    BeginInvoke(new Action(delegate
                    {
                        _btnStart.Enabled = true;
                        _btnStop.Enabled = false;
                        SetStatus("Failed to unpack amd_comgr.dll", AccentRed);
                    }));
                    return;
                }

                string depErr;
                if (!EnsurePythonDependenciesSync(ref py, true, out depErr))
                {
                    _serverLaunchActive = false;
                    BeginInvoke(new Action(delegate
                    {
                        _btnStart.Enabled = true;
                        _btnStop.Enabled = false;
                        SetStatus("Python package install failed", AccentRed);
                        AlertUser(depErr, "Python Packages Missing", MessageBoxIcon.Warning);
                    }));
                    return;
                }
                SetStatus("Starting engine (loading weights)...", Color.Gold);

                string cliArgs = string.Format("\"{0}\" --engine strata --config \"{1}\" --host {2} --port {3} --offline --no-api-key",
                    serverPy, cfgPath, host, port);
                var psi = new ProcessStartInfo(py, cliArgs)
                {
                    WorkingDirectory = Path.Combine(_repoRoot, "terminal"),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                psi.EnvironmentVariables["STRATA_NO_PRESET"] = "1";
                psi.EnvironmentVariables["PYTHONUTF8"] = "1";

                try
                {
                    _serverProc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                    _serverProc.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) AppendLog(e.Data); };
                    _serverProc.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) AppendLog(e.Data); };
                    _serverProc.Exited += delegate
                    {
                        _serverLaunchActive = false;
                        BeginInvoke(new Action(delegate
                        {
                            _btnStart.Enabled = true;
                            _btnStop.Enabled = false;
                            SetStatus("Stopped (exit " + (_serverProc != null ? _serverProc.ExitCode.ToString() : "?") + ")", MutedText);
                        }));
                    };
                    _serverProc.Start();
                    _serverProc.BeginOutputReadLine();
                    _serverProc.BeginErrorReadLine();
                    AppendLog("[launch] Started PID=" + _serverProc.Id + " config=" + cfgPath);

                    _healthCts = new CancellationTokenSource();
                    PollHealthLoop(host, port, _healthCts.Token);
                }
                catch (Exception ex)
                {
                    _serverLaunchActive = false;
                    AppendLog("[error] " + ex.Message);
                    BeginInvoke(new Action(delegate
                    {
                        _btnStart.Enabled = true;
                        _btnStop.Enabled = false;
                        SetStatus("Launch failed", AccentRed);
                    }));
                }
            });
        }

        private void PollHealthLoop(string host, int port, CancellationToken ct)
        {
            string url = string.Format("http://{0}:{1}/health", host, port);
            while (!ct.IsCancellationRequested && _serverProc != null && !_serverProc.HasExited)
            {
                try
                {
                    using (var wc = new WebClient())
                    {
                        string body = wc.DownloadString(url);
                        if (body.Contains("\"loaded\":true") || body.Contains("\"loaded\": true"))
                        {
                            BeginInvoke(new Action(delegate
                            {
                                SetStatus(string.Format("READY http://{0}:{1}/v1", host, port), Color.LightGreen);
                                if (_cbOpenBrowser.Checked) OpenWebUi();
                            }));
                            return;
                        }
                    }
                }
                catch { }
                Thread.Sleep(1000);
            }
        }

        private void StopServerInternal()
        {
            try
            {
                if (_healthCts != null) _healthCts.Cancel();
                if (_serverProc != null && !_serverProc.HasExited)
                {
                    AppendLog("[stop] Terminating server PID=" + _serverProc.Id + "...");
                    Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + _serverProc.Id)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false
                    }).WaitForExit();
                }
            }
            catch { }
        }

        private void OpenWebUi()
        {
            string u = string.Format("http://{0}:{1}/", _tbHost.Text.Trim(), (int)_nudPort.Value);
            Process.Start(new ProcessStartInfo(u) { UseShellExecute = true });
        }

        private void SaveConfigDialog()
        {
            using (var sfd = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "strata_config.json" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                WriteJsonUtf8NoBom(sfd.FileName, BuildConfigDict());
                AppendLog("[config] Saved " + sfd.FileName);
            }
        }

        private void LoadConfigDialog()
        {
            using (var ofd = new OpenFileDialog { Filter = "JSON (*.json)|*.json" })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                ApplyConfigFromJson(File.ReadAllText(ofd.FileName, Encoding.UTF8));
                AppendLog("[config] Loaded " + ofd.FileName);
            }
        }

        private static void SetNumClamped(NumericUpDown nud, decimal v)
        {
            if (v < nud.Minimum) v = nud.Minimum;
            if (v > nud.Maximum) v = nud.Maximum;
            nud.Value = v;
        }

        private void ApplyConfigFromJson(string json)
        {
            var ser = new JavaScriptSerializer();
            var d = ser.Deserialize<Dictionary<string, object>>(json);
            if (d == null) return;
            _updatingPreset = true;
            try
            {
                if (d.ContainsKey("args") && d["args"] is IList)
                {
                    var a = (IList)d["args"];
                    _cbDeterministic.Checked = false;
                    _cbVision.Checked = false;
                    _cbNoPle.Checked = false;
                    _cbUseDenseSameAsTrunk.Checked = false;
                    for (int i = 0; i < a.Count; i++)
                    {
                        string k = Convert.ToString(a[i]);
                        string v = (i + 1 < a.Count) ? Convert.ToString(a[i + 1]) : "";
                        if (k == "--pack") { _tbPack.Text = v; i++; }
                        else if (k == "--native") { _tbTrunk.Text = v; i++; }
                        else if (k == "--native-dense-gguf") { _cbUseDenseSameAsTrunk.Checked = true; i++; }
                        else if (k == "--ple-gguf") { _tbPle.Text = v; i++; }
                        else if (k == "--ple-io") { if (_cmbPleIo.Items.Contains(v)) _cmbPleIo.SelectedItem = v; i++; }
                        else if (k == "--no-ple") _cbNoPle.Checked = true;
                        else if (k == "--expert-profile") { _tbProfile.Text = v; i++; }
                        else if (k == "--kv") { if (_cmbKv.Items.Contains(v)) _cmbKv.SelectedItem = v; i++; }
                        else if (k == "--max-context") { _cmbMaxCtx.Text = v; i++; }
                        else if (k == "--kv-resident") { _cmbKvRes.Text = v; i++; }
                        else if (k == "--prefill") { int n; if (int.TryParse(v, out n)) SetNumClamped(_nudPrefill, n); i++; }
                        else if (k == "--vram-reserve-mib") { int n; if (int.TryParse(v, out n)) SetNumClamped(_nudVramRes, n); i++; }
                        else if (k == "--conversation-cache-mib") { int n; if (int.TryParse(v, out n)) SetNumClamped(_nudConvCache, n); i++; }
                        else if (k == "--deterministic") _cbDeterministic.Checked = true;
                        else if (k == "--vision") _cbVision.Checked = true;
                        else if (k == "--spec-min-p") { _tbSpecMinP.Text = v; i++; }
                    }
                }
                if (d.ContainsKey("tokenizer")) _tbTokenizer.Text = Convert.ToString(d["tokenizer"]);
                if (d.ContainsKey("qwen4_mtp")) { _tbMtp.Text = Convert.ToString(d["qwen4_mtp"]); _cbEnableMtp.Checked = !string.IsNullOrWhiteSpace(_tbMtp.Text); }
                if (d.ContainsKey("qwen4_mtp_spec")) SetNumClamped(_nudSpec, Convert.ToInt32(d["qwen4_mtp_spec"]));
                if (d.ContainsKey("effort")) { string eff = Convert.ToString(d["effort"]); if (_cmbEffort.Items.Contains(eff)) _cmbEffort.SelectedItem = eff; }
                if (d.ContainsKey("port")) SetNumClamped(_nudPort, Convert.ToInt32(d["port"]));
                if (d.ContainsKey("host")) _tbHost.Text = Convert.ToString(d["host"]);
                if (d.ContainsKey("vision") && d["vision"] is IDictionary)
                {
                    var vis = (IDictionary)d["vision"];
                    if (vis.Contains("mmproj")) _tbMmproj.Text = Convert.ToString(vis["mmproj"]);
                    if (vis.Contains("exe")) _tbVisionExe.Text = Convert.ToString(vis["exe"]);
                }
                if (d.ContainsKey("env") && d["env"] is IDictionary)
                {
                    var env = (IDictionary)d["env"];
                    _cbExperimental.Checked = !env.Contains("STRATA_GFX103X_EXPERIMENTAL") || Convert.ToString(env["STRATA_GFX103X_EXPERIMENTAL"]) != "0";
                    _cbPrefillMmq.Checked = env.Contains("STRATA_PREFILL_MMQ") && Convert.ToString(env["STRATA_PREFILL_MMQ"]) == "1";
                    _cbDenseI8.Checked = env.Contains("STRATA_DENSE_I8") && Convert.ToString(env["STRATA_DENSE_I8"]) == "1";
                    _cbExpdec.Checked = !env.Contains("STRATA_EXPDEC") || Convert.ToString(env["STRATA_EXPDEC"]) == "1";
                    _cbExpdecDown.Checked = env.Contains("STRATA_EXPDEC_DOWN") && Convert.ToString(env["STRATA_EXPDEC_DOWN"]) == "1";
                    _cbMtpHeadProxy.Checked = !env.Contains("STRATA_MTP_HEAD_PROXY") || Convert.ToString(env["STRATA_MTP_HEAD_PROXY"]) != "0";
                    _cbProvenSafe.Checked = !env.Contains("STRATA_ROUTE_WIN") || Convert.ToString(env["STRATA_ROUTE_WIN"]) == "1";
                    _cbShStreamOff.Checked = !env.Contains("STRATA_SH_STREAM") || Convert.ToString(env["STRATA_SH_STREAM"]) == "0";
                    if (env.Contains("STRATA_EXPDEC_R")) SetNumClamped(_nudExpdecR, Convert.ToInt32(env["STRATA_EXPDEC_R"]));
                    if (env.Contains("STRATA_EXPDEC_DR")) SetNumClamped(_nudExpdecDR, Convert.ToInt32(env["STRATA_EXPDEC_DR"]));
                    if (env.Contains("STRATA_EXPDEC_MINB")) SetNumClamped(_nudExpdecMinB, Convert.ToInt32(env["STRATA_EXPDEC_MINB"]));
                    if (env.Contains("STRATA_ARENA_PIN_GIB")) SetNumClamped(_nudArenaPin, Convert.ToInt32(env["STRATA_ARENA_PIN_GIB"]));
                    if (env.Contains("STRATA_RAM_KEEP_GIB")) SetNumClamped(_nudRamKeep, Convert.ToInt32(env["STRATA_RAM_KEEP_GIB"]));
                }
                _rbCustom.Checked = true;
            }
            finally
            {
                _updatingPreset = false;
            }
        }

        private void RunAutomatedTestAsync(string configPath)
        {
            ExitCode = 1;
            Task.Run(delegate
            {
                try
                {
                    AppendLog("[test-config] Loading " + configPath);
                    string raw = File.ReadAllText(configPath, Encoding.UTF8);
                    Invoke(new Action(delegate
                    {
                        ApplyConfigFromJson(raw);
                        var ser = new JavaScriptSerializer();
                        var d = ser.Deserialize<Dictionary<string, object>>(raw);
                        if (d != null && d.ContainsKey("python")) _tbPythonExe.Text = Convert.ToString(d["python"]);
                        StartServerAsync();
                    }));

                    string host = "127.0.0.1";
                    int port = 8179;
                    var d0 = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(raw);
                    if (d0 != null && d0.ContainsKey("host")) host = Convert.ToString(d0["host"]);
                    if (d0 != null && d0.ContainsKey("port")) port = Convert.ToInt32(d0["port"]);

                    DateTime deadline = DateTime.UtcNow.AddSeconds(150);
                    bool ready = false;
                    while (DateTime.UtcNow < deadline)
                    {
                        try
                        {
                            using (var wc = new WebClient())
                            {
                                string body = wc.DownloadString(string.Format("http://{0}:{1}/health", host, port));
                                if (body.Contains("\"loaded\":true") || body.Contains("\"loaded\": true"))
                                {
                                    AppendLog("[test-config] HEALTH_OK: " + body);
                                    ready = true;
                                    break;
                                }
                            }
                        }
                        catch { }
                        Thread.Sleep(1000);
                    }
                    if (!ready) throw new Exception("Timed out waiting for /health");

                    string reqModel = "qwen4-35b-a3b";
                    if (d0 != null && d0.ContainsKey("model_name")) reqModel = Convert.ToString(d0["model_name"]);
                    using (var wc = new WebClient())
                    {
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                        string req = string.Format("{{\"model\":\"{0}\",\"messages\":[{{\"role\":\"user\",\"content\":\"Reply with exactly: LAUNCHER_TEST_OK\"}}],\"max_tokens\":24,\"temperature\":0,\"chat_template_kwargs\":{{\"enable_thinking\":false}}}}", reqModel.Replace("\"", ""));
                        string resp = wc.UploadString(string.Format("http://{0}:{1}/v1/chat/completions", host, port), req);
                        AppendLog("[test-config] CHAT_OK: " + resp.Substring(0, Math.Min(300, resp.Length)));
                    }

                    StopServerInternal();
                    ExitCode = 0;
                    AppendLog("[test-config] PASSED cleanly.");
                }
                catch (Exception ex)
                {
                    AppendLog("[test-config] FAILED: " + ex);
                    StopServerInternal();
                    ExitCode = 1;
                }
                finally
                {
                    Thread.Sleep(500);
                    BeginInvoke(new Action(Close));
                }
            });
        }

        private void HookAutoPersist()
        {
            EventHandler onChange = delegate { if (!_isLoadingState && !_updatingPreset) SaveState(); };
            foreach (var tb in new[] { _tbPack, _tbTrunk, _tbPle, _tbProfile, _tbMtp, _tbSpecMinP, _tbTokenizer, _tbMmproj, _tbVisionExe, _tbPythonExe, _tbHost })
                tb.TextChanged += onChange;
            foreach (var cb in new[] { _cbUseDenseSameAsTrunk, _cbNoPle, _cbEnableMtp, _cbVision, _cbExperimental, _cbPrefillMmq, _cbDenseI8, _cbProvenSafe, _cbExpdec, _cbExpdecDown, _cbMtpHeadProxy, _cbShStreamOff, _cbDeterministic, _cbOpenBrowser })
                cb.CheckedChanged += onChange;
            foreach (var cmb in new[] { _cmbPleIo, _cmbKv, _cmbMaxCtx, _cmbKvRes, _cmbEffort })
            {
                cmb.SelectedIndexChanged += onChange;
                cmb.TextChanged += onChange;
            }
            foreach (var nud in new[] { _nudSpec, _nudPrefill, _nudVramRes, _nudConvCache, _nudParallel, _nudArenaPin, _nudRamKeep, _nudExpdecR, _nudExpdecDR, _nudExpdecMinB, _nudPort })
                nud.ValueChanged += onChange;
            _rbFast.CheckedChanged += onChange;
            _rbStrict.CheckedChanged += onChange;
            _rbCustom.CheckedChanged += onChange;
        }

        private Dictionary<string, object> CaptureFieldsDict()
        {
            return new Dictionary<string, object>
            {
                { "preset", _rbFast.Checked ? "fast" : (_rbStrict.Checked ? "strict" : "custom") },
                { "show_optional", _showOptional },
                { "pack", _tbPack.Text.Trim() },
                { "trunk", _tbTrunk.Text.Trim() },
                { "use_dense_same", _cbUseDenseSameAsTrunk.Checked },
                { "ple", _tbPle.Text.Trim() },
                { "no_ple", _cbNoPle.Checked },
                { "ple_io", _cmbPleIo.Text },
                { "profile", _tbProfile.Text.Trim() },
                { "mtp", _tbMtp.Text.Trim() },
                { "enable_mtp", _cbEnableMtp.Checked },
                { "spec", (int)_nudSpec.Value },
                { "spec_min_p", _tbSpecMinP.Text.Trim() },
                { "tokenizer", _tbTokenizer.Text.Trim() },
                { "mmproj", _tbMmproj.Text.Trim() },
                { "vision_exe", _tbVisionExe.Text.Trim() },
                { "enable_vision", _cbVision.Checked },
                { "python", _tbPythonExe.Text.Trim() },
                { "kv", _cmbKv.Text },
                { "max_ctx", _cmbMaxCtx.Text.Trim() },
                { "kv_res", _cmbKvRes.Text.Trim() },
                { "prefill", (int)_nudPrefill.Value },
                { "vram_res", (int)_nudVramRes.Value },
                { "conv_cache", (int)_nudConvCache.Value },
                { "parallel", (int)_nudParallel.Value },
                { "effort", _cmbEffort.Text },
                { "arena_pin", (int)_nudArenaPin.Value },
                { "ram_keep", (int)_nudRamKeep.Value },
                { "expdec_r", (int)_nudExpdecR.Value },
                { "expdec_dr", (int)_nudExpdecDR.Value },
                { "expdec_minb", (int)_nudExpdecMinB.Value },
                { "host", _tbHost.Text.Trim() },
                { "port", (int)_nudPort.Value },
                { "open_browser", _cbOpenBrowser.Checked },
                { "experimental", _cbExperimental.Checked },
                { "prefill_mmq", _cbPrefillMmq.Checked },
                { "dense_i8", _cbDenseI8.Checked },
                { "proven_safe", _cbProvenSafe.Checked },
                { "expdec", _cbExpdec.Checked },
                { "expdec_down", _cbExpdecDown.Checked },
                { "mtp_head_proxy", _cbMtpHeadProxy.Checked },
                { "sh_stream_off", _cbShStreamOff.Checked },
                { "deterministic", _cbDeterministic.Checked }
            };
        }

        private void RestoreFieldsDict(IDictionary f)
        {
            if (f == null) return;
            _updatingPreset = true;
            try
            {
                if (f.Contains("pack")) _tbPack.Text = Convert.ToString(f["pack"]);
                if (f.Contains("trunk")) _tbTrunk.Text = Convert.ToString(f["trunk"]);
                if (f.Contains("use_dense_same")) _cbUseDenseSameAsTrunk.Checked = Convert.ToBoolean(f["use_dense_same"]);
                if (f.Contains("ple")) _tbPle.Text = Convert.ToString(f["ple"]);
                if (f.Contains("no_ple")) _cbNoPle.Checked = Convert.ToBoolean(f["no_ple"]);
                if (f.Contains("ple_io") && _cmbPleIo.Items.Contains(Convert.ToString(f["ple_io"]))) _cmbPleIo.SelectedItem = Convert.ToString(f["ple_io"]);
                if (f.Contains("profile")) _tbProfile.Text = Convert.ToString(f["profile"]);
                if (f.Contains("mtp")) _tbMtp.Text = Convert.ToString(f["mtp"]);
                if (f.Contains("enable_mtp")) _cbEnableMtp.Checked = Convert.ToBoolean(f["enable_mtp"]);
                if (f.Contains("spec")) SetNumClamped(_nudSpec, Convert.ToInt32(f["spec"]));
                if (f.Contains("spec_min_p")) _tbSpecMinP.Text = Convert.ToString(f["spec_min_p"]);
                if (f.Contains("tokenizer")) _tbTokenizer.Text = Convert.ToString(f["tokenizer"]);
                if (f.Contains("mmproj")) _tbMmproj.Text = Convert.ToString(f["mmproj"]);
                if (f.Contains("vision_exe")) _tbVisionExe.Text = Convert.ToString(f["vision_exe"]);
                if (f.Contains("enable_vision")) _cbVision.Checked = Convert.ToBoolean(f["enable_vision"]);
                if (f.Contains("python") && !string.IsNullOrWhiteSpace(Convert.ToString(f["python"]))) _tbPythonExe.Text = Convert.ToString(f["python"]);
                if (f.Contains("kv") && _cmbKv.Items.Contains(Convert.ToString(f["kv"]))) _cmbKv.SelectedItem = Convert.ToString(f["kv"]);
                if (f.Contains("max_ctx")) _cmbMaxCtx.Text = Convert.ToString(f["max_ctx"]);
                if (f.Contains("kv_res")) _cmbKvRes.Text = Convert.ToString(f["kv_res"]);
                if (f.Contains("prefill")) SetNumClamped(_nudPrefill, Convert.ToInt32(f["prefill"]));
                if (f.Contains("vram_res")) SetNumClamped(_nudVramRes, Convert.ToInt32(f["vram_res"]));
                if (f.Contains("conv_cache")) SetNumClamped(_nudConvCache, Convert.ToInt32(f["conv_cache"]));
                if (f.Contains("parallel")) SetNumClamped(_nudParallel, Convert.ToInt32(f["parallel"]));
                if (f.Contains("effort") && _cmbEffort.Items.Contains(Convert.ToString(f["effort"]))) _cmbEffort.SelectedItem = Convert.ToString(f["effort"]);
                if (f.Contains("arena_pin")) SetNumClamped(_nudArenaPin, Convert.ToInt32(f["arena_pin"]));
                if (f.Contains("ram_keep")) SetNumClamped(_nudRamKeep, Convert.ToInt32(f["ram_keep"]));
                if (f.Contains("expdec_r")) SetNumClamped(_nudExpdecR, Convert.ToInt32(f["expdec_r"]));
                if (f.Contains("expdec_dr")) SetNumClamped(_nudExpdecDR, Convert.ToInt32(f["expdec_dr"]));
                if (f.Contains("expdec_minb")) SetNumClamped(_nudExpdecMinB, Convert.ToInt32(f["expdec_minb"]));
                if (f.Contains("host")) _tbHost.Text = Convert.ToString(f["host"]);
                if (f.Contains("port")) SetNumClamped(_nudPort, Convert.ToInt32(f["port"]));
                if (f.Contains("open_browser")) _cbOpenBrowser.Checked = Convert.ToBoolean(f["open_browser"]);
                if (f.Contains("experimental")) _cbExperimental.Checked = Convert.ToBoolean(f["experimental"]);
                if (f.Contains("prefill_mmq")) _cbPrefillMmq.Checked = Convert.ToBoolean(f["prefill_mmq"]);
                if (f.Contains("dense_i8")) _cbDenseI8.Checked = Convert.ToBoolean(f["dense_i8"]);
                if (f.Contains("proven_safe")) _cbProvenSafe.Checked = Convert.ToBoolean(f["proven_safe"]);
                if (f.Contains("expdec")) _cbExpdec.Checked = Convert.ToBoolean(f["expdec"]);
                if (f.Contains("expdec_down")) _cbExpdecDown.Checked = Convert.ToBoolean(f["expdec_down"]);
                if (f.Contains("mtp_head_proxy")) _cbMtpHeadProxy.Checked = Convert.ToBoolean(f["mtp_head_proxy"]);
                if (f.Contains("sh_stream_off")) _cbShStreamOff.Checked = Convert.ToBoolean(f["sh_stream_off"]);
                if (f.Contains("deterministic")) _cbDeterministic.Checked = Convert.ToBoolean(f["deterministic"]);
                string preset = f.Contains("preset") ? Convert.ToString(f["preset"]) : "fast";
                if (preset == "fast") ApplyPresetFast();
                else if (preset == "strict") ApplyPresetStrict();
                else _rbCustom.Checked = true;
                if (f.Contains("show_optional")) SetOptionalExpanded(Convert.ToBoolean(f["show_optional"]));
            }
            finally
            {
                _updatingPreset = false;
            }
        }

        private void SaveState()
        {
            if (_isLoadingState || !string.IsNullOrEmpty(_testConfig) || _smokeUi || !string.IsNullOrEmpty(_screenshotPath))
                return;
            try
            {
                var st = new Dictionary<string, object>
                {
                    { "python", _tbPythonExe.Text.Trim() },
                    { "fields", CaptureFieldsDict() },
                    { "cfg", BuildConfigDict() }
                };
                WriteJsonUtf8NoBom(_stateFile, st);
            }
            catch { }
        }

        private void LoadState()
        {
            _isLoadingState = true;
            try
            {
                if (!File.Exists(_stateFile)) return;
                var ser = new JavaScriptSerializer();
                var st = ser.Deserialize<Dictionary<string, object>>(File.ReadAllText(_stateFile, Encoding.UTF8));
                if (st == null) return;
                if (st.ContainsKey("fields") && st["fields"] is IDictionary)
                {
                    RestoreFieldsDict((IDictionary)st["fields"]);
                    return;
                }
                if (st.ContainsKey("python") && !string.IsNullOrWhiteSpace(Convert.ToString(st["python"])))
                    _tbPythonExe.Text = Convert.ToString(st["python"]);
                if (st.ContainsKey("cfg"))
                    ApplyConfigFromJson(ser.Serialize(st["cfg"]));
            }
            catch { }
            finally
            {
                _isLoadingState = false;
            }
        }

        private static void WriteJsonUtf8NoBom(string path, object obj)
        {
            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            string raw = ser.Serialize(obj);
            File.WriteAllText(path, PrettyJson(raw), new UTF8Encoding(false));
        }

        private static string PrettyJson(string json)
        {
            var sb = new StringBuilder();
            int indent = 0;
            bool inStr = false;
            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (ch == '"')
                {
                    bool escaped = false;
                    for (int k = i - 1; k >= 0 && json[k] == '\\'; k--) escaped = !escaped;
                    if (!escaped) inStr = !inStr;
                }
                if (!inStr)
                {
                    if (ch == '{' || ch == '[') { sb.Append(ch).Append('\n').Append(new string(' ', ++indent * 2)); continue; }
                    if (ch == '}' || ch == ']') { sb.Append('\n').Append(new string(' ', --indent * 2)).Append(ch); continue; }
                    if (ch == ',') { sb.Append(",\n").Append(new string(' ', indent * 2)); continue; }
                    if (ch == ':') { sb.Append(": "); continue; }
                }
                sb.Append(ch);
            }
            return sb.ToString();
        }

        private void SetStatus(string text, Color color)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, Color>(SetStatus), text, color); } catch { }
                return;
            }
            _lblStatus.Text = text;
            _lblStatus.ForeColor = color;
        }

        private void AppendLog(string line)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(AppendLog), line); } catch { }
                return;
            }
            _logBox.AppendText(line + Environment.NewLine);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }
    }
}
