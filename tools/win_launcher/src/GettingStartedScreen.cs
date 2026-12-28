using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace StrataLauncher
{
    // Full-screen "Getting Started" onboarding wizard:
    //   Order of operations: 0 Python -> 1 rocBLAS -> 2 Model -> 3 Large Pages
    //   Completed non-active steps collapse into compact vertical tabs so remaining steps stand out.
    // All state is owned by LauncherForm; this control renders a WizardSnapshot and raises events.
    internal sealed partial class GettingStartedScreen : Panel
    {
        public event Action<int> StepChanged;
        public event Action<string> LanguageChanged;
        public event Action<string> FolderCheckRequested;      // path typed / browsed
        public event Action<string> FolderUseRequested;        // prepared folder to apply
        public event Action<string> RemakeRequested;           // stock GGUF (shard-1) to prepare, or "" to ask
        public event Action<string> ModelFileChanged;          // model GGUF path
        public event Action<string> PleFileChanged;            // n-gram / PLE GGUF path
        public event Action<bool> NoPleChanged;
        public event Action<string> PythonPathChanged;
        public event Action AutoDetectPythonRequested;
        public event Action SetupVenvRequested;
        public event Action DownloadPythonRequested;
        public event Action TuneRequested;
        public event Action EnableLargePagesRequested;
        public event Action RestartAsAdminRequested;
        public event Action RecheckLargePagesRequested;
        public event Action ExitToSetupRequested;
        public event Action FinishRequested;

        // Deck geometry
        private const int DeckPadX = 32;
        private const int DeckTop = 18;
        private const int StepCardsY = 82;
        private const int StepCardH = 78;
        private const int StepCardGap = 10;
        private const int CollapsedTabW = 84;
        private const int PanelGap = 16;
        private const int LangComboW = 114;

        private int DeckW { get { return Math.Max(700, ClientSize.Width - DeckPadX * 2); } }
        private int CardX { get { return DeckPadX; } }
        private int CardY { get { return StepCardsY + StepCardH + 26; } }
        private int CardW { get { return DeckW; } }
        private int BodyTop { get { return CardY + 66; } }
        private int FooterY { get { return Math.Max(BodyTop + 310, ClientSize.Height - 56); } }

        private int _step; // 0=Python, 1=rocBLAS, 2=Model, 3=Large Pages
        private WizardSnapshot _state = new WizardSnapshot();
        private bool _sync;
        private bool _manualExpanded;

        // Folder verdict band
        private int _verdictKind;          // 0 none, 1 ok, 2 warn, 3 err, 4 info
        private string _verdictTitle = "";
        private string _verdictDetail = "";
        private string _verdictAction = "";
        private int _verdictMode;          // 1 use folder, 2 remake shard, 3 re-check folder
        private string _verdictDir = "";
        private string _verdictShard = "";

        // Live per-artifact preview for the last folder checked via Path A
        private bool _hasPreview;
        private bool _pvDense, _pvIndex, _pvTrunk, _pvMtp, _pvPle;

        // Controls
        private InkCombo _cmbLang;
        private FieldBox _fbFolder, _fbTrunk, _fbPle, _fbPython;
        private InkButton _btnFolderBrowse, _btnFolderCheck, _btnVerdict;
        private InkButton _btnTrunkBrowse, _btnPleBrowse, _btnRemake;
        private InkToggle _cbNoPle;
        private InkButton _btnPyBrowse, _btnPyAuto, _btnPyVerify, _btnVenv;
        private InkButton _btnTune;
        private InkButton _btnEnableLp, _btnRecheckLp;
        private InkButton _btnSkip, _btnBack, _btnNext;
        private Timer _anim;
        private int _animTick;
        private int _hoverStep = -1;
        private Rectangle _manualToggleRect = Rectangle.Empty;
        private bool _hoverManual;

        public int CurrentStep { get { return _step; } }

        private string Tr(string key) { return WizardLoc.T(_state.Lang, key); }

        public GettingStartedScreen()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;

            _cmbLang = new InkCombo
            {
                Font = Fonts.UI(10.5f, FontStyle.Regular)
            };
            for (int i = 0; i < WizardLoc.Names.Length; i++)
                _cmbLang.Items.Add(WizardLoc.Names[i]);
            _cmbLang.SelectedIndex = 0;
            _cmbLang.SelectedIndexChanged += delegate
            {
                if (_sync) return;
                int idx = Math.Max(0, Math.Min(WizardLoc.Codes.Length - 1, _cmbLang.SelectedIndex));
                string code = WizardLoc.Codes[idx];
                _state.Lang = code;
                ApplyStateToControls();
                Invalidate();
                if (LanguageChanged != null) LanguageChanged(code);
            };

            _fbFolder = MakeField(36);
            _fbFolder.BackColor = Theme.Surface;
            _fbTrunk = MakeField(32);
            _fbTrunk.BackColor = Theme.Surface;
            _fbPle = MakeField(32);
            _fbPle.BackColor = Theme.Surface;
            _fbPython = MakeField(36);
            _fbPython.BackColor = Theme.Surface;

            _btnFolderBrowse = MakeBtn("Choose folder…", ButtonKind.Secondary, Theme.Surface);
            _btnFolderCheck = MakeBtn("Check", ButtonKind.Secondary, Theme.Surface);
            _btnVerdict = MakeBtn("", ButtonKind.Secondary, Theme.Surface2);
            _btnVerdict.Font = Fonts.UISemi(11.5f);

            _btnTrunkBrowse = MakeBtn("Browse…", ButtonKind.Secondary, Theme.Surface);
            _btnPleBrowse = MakeBtn("Browse…", ButtonKind.Secondary, Theme.Surface);
            _btnRemake = MakeBtn("Prepare from Stock GGUF…", ButtonKind.Primary, Theme.Surface);
            _btnRemake.Height = 38;

            _cbNoPle = new InkToggle
            {
                Text = "Run without n-gram",
                Font = Fonts.UI(11f, FontStyle.Regular),
                BackColor = Theme.Surface,
                Height = 24
            };

            _btnPyVerify = MakeBtn("Re-verify", ButtonKind.Secondary, Theme.Surface);
            _btnPyBrowse = MakeBtn("Browse python.exe…", ButtonKind.Ghost, Theme.Surface);
            _btnPyAuto = MakeBtn("Auto-detect", ButtonKind.Ghost, Theme.Surface);
            _btnVenv = MakeBtn("Rebuild .venv", ButtonKind.Secondary, Theme.Surface);
            _btnVenv.Height = 36;

            _btnTune = MakeBtn("Run rocBLAS tune (~45s)", ButtonKind.Primary, Theme.Surface);
            _btnTune.Height = 38;

            _btnEnableLp = MakeBtn("Enable Large Pages…", ButtonKind.Primary, Theme.Surface);
            _btnEnableLp.Height = 38;
            _btnRecheckLp = MakeBtn("Verify 2 MiB Allocation", ButtonKind.Secondary, Theme.Surface);
            _btnRecheckLp.Height = 38;

            _btnBack = MakeBtn("← Back", ButtonKind.Ghost, Theme.Bg);
            _btnSkip = MakeBtn("Skip to Setup", ButtonKind.Ghost, Theme.Bg);
            _btnNext = MakeBtn("Continue →", ButtonKind.Primary, Theme.Bg);

            Controls.AddRange(new Control[]
            {
                _cmbLang,
                _fbFolder, _btnFolderBrowse, _btnFolderCheck, _btnVerdict,
                _fbTrunk, _btnTrunkBrowse, _fbPle, _btnPleBrowse, _cbNoPle, _btnRemake,
                _fbPython, _btnPyVerify, _btnPyBrowse, _btnPyAuto, _btnVenv,
                _btnTune, _btnEnableLp, _btnRecheckLp,
                _btnBack, _btnSkip, _btnNext
            });

            // Wire events
            _btnFolderBrowse.Click += delegate { BrowseFolder(); };
            _btnFolderCheck.Click += delegate { RaiseFolderCheck(); };
            _fbFolder.Inner.TextChanged += delegate
            {
                if (!_sync)
                {
                    if (_fbFolder.Inner.Text.Trim().Length == 0 && _hasPreview)
                    {
                        _hasPreview = false;
                        _verdictKind = 0;
                        _verdictTitle = "";
                        _verdictDetail = "";
                        _verdictAction = "";
                        _verdictMode = 0;
                        ApplyVisibility();
                        Invalidate();
                    }
                    UpdateButtons();
                }
            };
            _fbFolder.Inner.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; RaiseFolderCheck(); }
            };
            _btnVerdict.Click += delegate
            {
                if (_verdictMode == 1 && _verdictDir.Length > 0 && FolderUseRequested != null) FolderUseRequested(_verdictDir);
                else if (_verdictMode == 2 && RemakeRequested != null) RemakeRequested(_verdictShard);
                else if (_verdictMode == 3) RaiseFolderCheck();
            };
            _btnTrunkBrowse.Click += delegate
            {
                string f = PickGguf("Select the model GGUF (trunk40-*.gguf)", _fbTrunk.Inner.Text);
                if (f != null)
                {
                    _fbTrunk.Inner.Text = f;
                    if (ModelFileChanged != null) ModelFileChanged(f);
                }
            };
            _btnPleBrowse.Click += delegate
            {
                string f = PickGguf("Select the n-gram / PLE GGUF shard", _fbPle.Inner.Text);
                if (f != null)
                {
                    _fbPle.Inner.Text = f;
                    if (PleFileChanged != null) PleFileChanged(f);
                }
            };
            _fbTrunk.Inner.TextChanged += delegate
            {
                if (_sync) return;
                if (ModelFileChanged != null) ModelFileChanged(_fbTrunk.Inner.Text.Trim());
            };
            _fbPle.Inner.TextChanged += delegate
            {
                if (_sync) return;
                if (PleFileChanged != null) PleFileChanged(_fbPle.Inner.Text.Trim());
            };
            _cbNoPle.CheckedChanged += delegate
            {
                if (!_sync && NoPleChanged != null) NoPleChanged(_cbNoPle.Checked);
            };
            _btnRemake.Click += delegate
            {
                using (var ofd = new OpenFileDialog
                {
                    Title = "Select a stock GGUF download (shard 1, e.g. *-00001-of-00002.gguf)",
                    Filter = "GGUF files (*.gguf)|*.gguf|All files (*.*)|*.*",
                    CheckFileExists = true
                })
                {
                    string cur = _fbTrunk.Inner.Text.Trim();
                    try { if (cur.Length > 0 && Directory.Exists(Path.GetDirectoryName(cur))) ofd.InitialDirectory = Path.GetDirectoryName(cur); } catch { }
                    if (ofd.ShowDialog(FindForm()) != DialogResult.OK) return;
                    if (RemakeRequested != null) RemakeRequested(ofd.FileName);
                }
            };

            _btnPyVerify.Click += delegate
            {
                if (PythonPathChanged != null) PythonPathChanged(_fbPython.Inner.Text.Trim());
            };
            _btnPyBrowse.Click += delegate
            {
                using (var ofd = new OpenFileDialog
                {
                    Title = "Select a Python 3.10+ executable (python.exe)",
                    Filter = "python.exe|python.exe|Executables (*.exe)|*.exe|All files (*.*)|*.*",
                    CheckFileExists = true
                })
                {
                    try
                    {
                        string cur = _fbPython.Inner.Text.Trim();
                        if (cur.Length > 0 && Directory.Exists(Path.GetDirectoryName(cur))) ofd.InitialDirectory = Path.GetDirectoryName(cur);
                        else
                        {
                            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python");
                            if (Directory.Exists(dir)) ofd.InitialDirectory = dir;
                        }
                    }
                    catch { }
                    if (ofd.ShowDialog(FindForm()) != DialogResult.OK) return;
                    _fbPython.Inner.Text = ofd.FileName;
                    if (PythonPathChanged != null) PythonPathChanged(ofd.FileName);
                }
            };
            _btnPyAuto.Click += delegate { if (AutoDetectPythonRequested != null) AutoDetectPythonRequested(); };
            _btnVenv.Click += delegate
            {
                if (_state.PythonOk) { if (SetupVenvRequested != null) SetupVenvRequested(); }
                else { if (DownloadPythonRequested != null) DownloadPythonRequested(); }
            };
            _btnTune.Click += delegate { if (TuneRequested != null) TuneRequested(); };
            _btnEnableLp.Click += delegate
            {
                if (_state.LpAdminLimited && !_state.LpActive)
                {
                    if (RestartAsAdminRequested != null) RestartAsAdminRequested();
                }
                else
                {
                    if (EnableLargePagesRequested != null) EnableLargePagesRequested();
                }
            };
            _btnRecheckLp.Click += delegate { if (RecheckLargePagesRequested != null) RecheckLargePagesRequested(); };
            _btnBack.Click += delegate { if (_step > 0) ShowStep(_step - 1); };
            _btnSkip.Click += delegate { if (ExitToSetupRequested != null) ExitToSetupRequested(); };
            _btnNext.Click += delegate
            {
                if (_step < 3) ShowStep(_step + 1);
                else if (FinishRequested != null) FinishRequested();
            };

            _anim = new Timer { Interval = 50 };
            _anim.Tick += delegate { _animTick++; Invalidate(); };

            ApplyVisibility();
            ApplyStateToControls();
        }

        private static FieldBox MakeField(int height)
        {
            return new FieldBox(height) { Font = Fonts.MonoFont(11.5f) };
        }

        private static InkButton MakeBtn(string text, ButtonKind kind, Color surface)
        {
            var b = new InkButton { Text = text, Kind = kind, Font = Fonts.UISemi(12f), Height = 36 };
            b.SurfaceOverride = surface;
            return b;
        }

        private void BrowseFolder()
        {
            using (var fbd = new FolderBrowserDialog
            {
                Description = "Pick a prepared Strata model folder (pack\\dense.bin + index.txt + trunk GGUF), or a folder holding a stock GGUF download"
            })
            {
                string cur = _fbFolder.Inner.Text.Trim();
                try { if (cur.Length > 0 && Directory.Exists(cur)) fbd.SelectedPath = cur; } catch { }
                if (fbd.ShowDialog(FindForm()) != DialogResult.OK) return;
                string p = fbd.SelectedPath;
                _sync = true;
                _fbFolder.Inner.Text = p;
                _sync = false;
                UpdateButtons();
                if (FolderCheckRequested != null) FolderCheckRequested(p);
            }
        }

        private void RaiseFolderCheck()
        {
            string p = _fbFolder.Inner.Text.Trim();
            if (p.Length == 0) return;
            if (FolderCheckRequested != null) FolderCheckRequested(p);
        }

        private string PickGguf(string title, string current)
        {
            using (var ofd = new OpenFileDialog
            {
                Title = title,
                Filter = "GGUF files (*.gguf)|*.gguf|All files (*.*)|*.*",
                CheckFileExists = true
            })
            {
                try { if (!string.IsNullOrEmpty(current) && Directory.Exists(Path.GetDirectoryName(current))) ofd.InitialDirectory = Path.GetDirectoryName(current); } catch { }
                if (ofd.ShowDialog(FindForm()) != DialogResult.OK) return null;
                return ofd.FileName;
            }
        }

        // ── public state API ─────────────────────────────────────────────────────────────────
        public void SetState(WizardSnapshot s)
        {
            _state = s ?? new WizardSnapshot();
            _state.Lang = WizardLoc.Normalize(_state.Lang);
            SyncVerdictFromState();
            _sync = true;
            try
            {
                SyncField(_fbTrunk, _state.Model.TrunkPath);
                SyncField(_fbPle, _state.Model.PlePath);
                SyncField(_fbPython, _state.PythonPath);
                if (_cbNoPle.Checked != _state.Model.NoPle) _cbNoPle.Checked = _state.Model.NoPle;
                int li = WizardLoc.IndexOf(_state.Lang);
                if (_cmbLang.SelectedIndex != li) _cmbLang.SelectedIndex = li;
            }
            finally { _sync = false; }
            if (_verdictDir.Length == 0 && _state.Model.PackFolder.Length > 0 && _fbFolder.Inner.Text.Trim().Length == 0)
            {
                _sync = true;
                _fbFolder.Inner.Text = _state.Model.PackFolder;
                _sync = false;
            }
            ApplyVisibility();
            ApplyStateToControls();
            UpdateTimer();
            Invalidate();
            PerformLayout();
        }

        private static void SyncField(FieldBox fb, string value)
        {
            value = value ?? "";
            if (fb.Inner.Text != value) fb.Inner.Text = value;
        }

        public void ShowStep(int step)
        {
            if (step < 0) step = 0;
            if (step > 3) step = 3;
            bool changed = _step != step;
            _step = step;
            ApplyVisibility();
            ApplyStateToControls();
            Invalidate();
            PerformLayout();
            if (changed && StepChanged != null) StepChanged(_step);
        }

        public void SetFolderVerdict(int kind, string title, string detail, string action, string dir, int mode, string shard)
        {
            _verdictKind = kind;
            _verdictTitle = title ?? "";
            _verdictDetail = detail ?? "";
            _verdictAction = action ?? "";
            _verdictDir = dir ?? "";
            _verdictMode = mode;
            _verdictShard = shard ?? "";
            ApplyVisibility();
            ApplyStateToControls();
            Invalidate();
            PerformLayout();
        }

        public void SetFolderText(string path)
        {
            _sync = true;
            _fbFolder.Inner.Text = path ?? "";
            _sync = false;
            UpdateButtons();
        }

        public void SetFolderPreview(bool active, bool denseOk, bool indexOk, bool trunkOk, bool mtpOk, bool pleOk)
        {
            _hasPreview = active;
            _pvDense = denseOk;
            _pvIndex = indexOk;
            _pvTrunk = trunkOk;
            _pvMtp = mtpOk;
            _pvPle = pleOk;
            Invalidate();
        }

        private void SyncVerdictFromState()
        {
            WizardModelInfo m = _state.Model;
            if (m.Busy) return;
            if (m.PackOk && m.TrunkOk && m.PleOk && _verdictKind != 0 && _verdictMode == 2)
            {
                _verdictKind = 1;
                _verdictTitle = "Prepared pack ready";
                _verdictDetail = SafeName(m.PackFolder) + "  ·  " + SafeName(m.TrunkPath) + (m.MtpOk ? "  ·  MTP" : "") + (m.ProfileOk ? "  ·  profile" : "");
                _verdictAction = "";
                _verdictMode = 0;
            }
        }

        private static string SafeName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            try
            {
                string t = path.TrimEnd('\\', '/');
                string n = Path.GetFileName(t);
                return n.Length > 0 ? n : t;
            }
            catch { return path; }
        }

        private void UpdateTimer()
        {
            bool anyBusy = _state.Model.Busy || _state.PythonBusy || _state.TuneBusy || _state.LpBusy ||
                           _state.StepBusy[0] || _state.StepBusy[1] || _state.StepBusy[2] || _state.StepBusy[3];
            if (anyBusy && !_anim.Enabled) _anim.Start();
            else if (!anyBusy && _anim.Enabled) _anim.Stop();
        }

        private static void Vis(Control c, bool v)
        {
            if (c != null) c.Visible = v;
        }

        private void ApplyVisibility()
        {
            if (_btnNext == null) return;
            // New step order: 0=Python, 1=rocBLAS, 2=Model, 3=Large Pages
            bool sPy = _step == 0, sTune = _step == 1, sMod = _step == 2, sLp = _step == 3;
            bool busy = _state.Model.Busy;

            Vis(_fbPython, sPy);
            Vis(_btnPyVerify, sPy);
            Vis(_btnPyBrowse, sPy);
            Vis(_btnPyAuto, sPy);
            Vis(_btnVenv, sPy);

            Vis(_btnTune, sTune);

            Vis(_fbFolder, sMod);
            Vis(_btnFolderBrowse, sMod && !busy);
            Vis(_btnFolderCheck, sMod && !busy);
            Vis(_btnVerdict, sMod && !busy && _verdictKind != 0 && _verdictAction.Length > 0);
            Vis(_fbPle, sMod && !busy);
            Vis(_btnPleBrowse, sMod && !busy);
            Vis(_cbNoPle, sMod && !busy);
            Vis(_fbTrunk, sMod && !busy && _manualExpanded);
            Vis(_btnTrunkBrowse, sMod && !busy && _manualExpanded);
            Vis(_btnRemake, sMod && !busy);

            Vis(_btnEnableLp, sLp && !_state.LpActive);
            Vis(_btnRecheckLp, sLp);

            Vis(_btnBack, _step > 0);
            Vis(_btnSkip, true);
        }

        private void ApplyStateToControls()
        {
            if (_btnNext == null) return;
            WizardModelInfo m = _state.Model;
            bool modelReady = m.PackOk && m.TrunkOk && m.PleOk;

            _btnBack.Text = Tr("btn_back");
            _btnSkip.Text = Tr("btn_skip");
            _btnNext.Text = _step == 3 ? Tr("btn_finish") : Tr("btn_next");
            _btnNext.Kind = ButtonKind.Primary;
            _btnNext.Enabled = _step != 2 || modelReady;
            _btnBack.Enabled = _step > 0;

            _btnFolderBrowse.Text = Tr("btn_folder");
            _btnFolderCheck.Text = Tr("btn_check");
            _btnPleBrowse.Text = Tr("btn_browse");
            _btnTrunkBrowse.Text = Tr("btn_browse");
            _cbNoPle.Text = Tr("btn_no_ple");
            _btnVerdict.Text = _verdictAction;
            _btnFolderCheck.Enabled = _fbFolder.Inner.Text.Trim().Length > 0;
            _fbPle.Enabled = !m.NoPle;
            _btnPleBrowse.Enabled = !m.NoPle;

            _btnRemake.Text = Tr("btn_remake");
            _btnRemake.Kind = modelReady ? ButtonKind.Secondary : ButtonKind.Primary;

            _btnPyVerify.Text = Tr("btn_verify");
            _btnPyBrowse.Text = Tr("btn_browse_py");
            _btnPyAuto.Text = Tr("btn_auto");
            _btnPyVerify.Enabled = !_state.PythonBusy;
            _btnPyAuto.Enabled = !_state.PythonBusy;
            _btnPyBrowse.Enabled = !_state.PythonBusy;
            _btnVenv.Text = _state.PythonBusy ? Tr(_state.PythonOk ? "btn_venv_busy" : "btn_dl_py_busy")
                : (_state.PythonOk ? Tr(_state.PythonVenv ? "btn_venv_rebuild" : "btn_venv_setup") : Tr("btn_dl_py"));
            _btnVenv.Kind = (!_state.PythonOk || (_state.PythonOk && !_state.PythonVenv)) ? ButtonKind.Primary : ButtonKind.Secondary;
            _btnVenv.Enabled = !_state.PythonBusy;

            bool tuneBusy = _state.TuneBusy;
            if (tuneBusy) { _btnTune.Text = Tr("btn_tune_busy"); _btnTune.Kind = ButtonKind.Secondary; _btnTune.Enabled = false; }
            else if (_state.TuneStatus == "active") { _btnTune.Text = Tr("btn_tune_rerun"); _btnTune.Kind = ButtonKind.Secondary; _btnTune.Enabled = true; }
            else if (_state.TuneStatus == "skipped") { _btnTune.Text = Tr("btn_tune"); _btnTune.Kind = ButtonKind.Secondary; _btnTune.Enabled = false; }
            else if (_state.TuneStatus == "error") { _btnTune.Text = Tr("btn_tune_retry"); _btnTune.Kind = ButtonKind.Warn; _btnTune.Enabled = true; }
            else { _btnTune.Text = Tr("btn_tune"); _btnTune.Kind = ButtonKind.Primary; _btnTune.Enabled = true; }

            bool lpBusy = _state.LpBusy;
            if (lpBusy) { _btnEnableLp.Text = Tr("btn_lp_busy"); _btnEnableLp.Kind = ButtonKind.Secondary; _btnEnableLp.Enabled = false; }
            else if (_state.LpAdminLimited && !_state.LpActive) { _btnEnableLp.Text = Tr("btn_lp_admin"); _btnEnableLp.Kind = ButtonKind.Warn; _btnEnableLp.Enabled = true; }
            else if (_state.LpGrantedPending) { _btnEnableLp.Text = Tr("btn_lp_rerun"); _btnEnableLp.Kind = ButtonKind.Warn; _btnEnableLp.Enabled = true; }
            else { _btnEnableLp.Text = Tr("btn_lp_enable"); _btnEnableLp.Kind = ButtonKind.Primary; _btnEnableLp.Enabled = true; }
            _btnRecheckLp.Text = Tr("btn_lp_verify");
            _btnRecheckLp.Enabled = !lpBusy;
            _btnRecheckLp.Kind = _state.LpActive ? ButtonKind.Secondary : ButtonKind.Ghost;
        }

        private void UpdateButtons()
        {
            if (_btnFolderCheck != null) _btnFolderCheck.Enabled = _fbFolder.Inner.Text.Trim().Length > 0;
        }

        private bool IsTabCollapsed(int i)
        {
            if (i == _step) return false;
            // Python (0) and rocBLAS (1) collapse into compact vertical tabs once done.
            // Model (2) and Large Pages (3) remain normal tabs.
            if (i == 2 || i == 3) return false;
            string w; Color h; bool done, busy;
            GetStepState(i, out w, out h, out done, out busy);
            return done && !busy;
        }

        // Dynamic widths: collapsed completed steps become narrow vertical tabs; remaining steps share space.
        private Rectangle GetStepCardRect(int i)
        {
            int avail = DeckW - StepCardGap * 3;
            int collapsedCount = 0;
            for (int k = 0; k < 4; k++)
                if (IsTabCollapsed(k)) collapsedCount++;
            int expandedCount = Math.Max(1, 4 - collapsedCount);
            int expW = Math.Max(130, (avail - collapsedCount * CollapsedTabW) / expandedCount);
            int x = DeckPadX;
            for (int k = 0; k < 4; k++)
            {
                int w = IsTabCollapsed(k) ? CollapsedTabW : expW;
                if (k == 3) w = (DeckPadX + DeckW) - x; // absorb integer rounding remainder
                if (k == i) return new Rectangle(x, StepCardsY, w, StepCardH);
                x += w + StepCardGap;
            }
            return new Rectangle(DeckPadX, StepCardsY, expW, StepCardH);
        }

        private void GetStepPanels(int height, out Rectangle left, out Rectangle right, float leftRatio)
        {
            int x = DeckPadX;
            int y = BodyTop;
            int lw = (int)((DeckW - PanelGap) * leftRatio);
            int rw = DeckW - PanelGap - lw;
            left = new Rectangle(x, y, lw, height);
            right = new Rectangle(x + lw + PanelGap, y, rw, height);
        }

        // ── layout ──────────────────────────────────────────────────────────────────────────
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_btnNext == null) return;

            _cmbLang.SetBounds(DeckPadX + DeckW - LangComboW, DeckTop + 19, LangComboW, 30);

            int fx = DeckPadX, fw = DeckW;
            if (_step > 0)
            {
                _btnBack.SetBounds(fx, FooterY, 92, 36);
                _btnSkip.SetBounds(fx + 100, FooterY, 124, 36);
            }
            else
            {
                _btnSkip.SetBounds(fx, FooterY, 124, 36);
            }
            _btnNext.SetBounds(fx + fw - 134, FooterY, 134, 36);

            const int pad = 22;

            // Step 0 – Python (2-column)
            Rectangle sPyL, sPyR;
            GetStepPanels(216, out sPyL, out sPyR, 0.56f);
            int verW = 92;
            _fbPython.SetBounds(sPyL.X + pad, sPyL.Y + 44, Math.Max(100, sPyL.Width - pad * 2 - verW - 8), 36);
            _btnPyVerify.SetBounds(sPyL.Right - pad - verW, sPyL.Y + 44, verW, 36);
            _btnPyBrowse.SetBounds(sPyL.Right - pad - 246, sPyL.Bottom - 36, 146, 26);
            _btnPyAuto.SetBounds(sPyL.Right - pad - 96, sPyL.Bottom - 36, 96, 26);
            _btnVenv.SetBounds(sPyR.X + pad, sPyR.Bottom - 20 - 36, sPyR.Width - pad * 2, 36);

            // Step 1 – rocBLAS (2-column)
            Rectangle sTuneL, sTuneR;
            GetStepPanels(186, out sTuneL, out sTuneR, 0.52f);
            _btnTune.SetBounds(sTuneL.X + pad, sTuneL.Bottom - 24 - 38, sTuneL.Width - pad * 2, 38);

            // Step 2 – Model (2-column Path A / Path B)
            Rectangle sModL, sModR;
            int sModH = _manualExpanded ? 368 : 322;
            GetStepPanels(sModH, out sModL, out sModR, 0.56f);
            int btnCheckW = 84, btnBrowseW = 128;
            int fW = Math.Max(80, sModL.Width - pad * 2 - btnBrowseW - btnCheckW - 16);
            _fbFolder.SetBounds(sModL.X + pad, sModL.Y + 42, fW, 36);
            _btnFolderBrowse.SetBounds(sModL.X + pad + fW + 8, sModL.Y + 42, btnBrowseW, 36);
            _btnFolderCheck.SetBounds(sModL.Right - pad - btnCheckW, sModL.Y + 42, btnCheckW, 36);

            _btnVerdict.SetBounds(sModL.Right - pad - 134, sModL.Y + 173, 134, 28);

            const int noPleW = 166;
            const int browseW = 82;
            int pleW = Math.Max(80, sModL.Width - pad * 2 - noPleW - browseW - 18);
            _fbPle.SetBounds(sModL.X + pad, sModL.Y + 240, pleW, 30);
            _btnPleBrowse.SetBounds(sModL.X + pad + pleW + 8, sModL.Y + 240, browseW, 30);
            _cbNoPle.SetBounds(sModL.Right - pad - noPleW, sModL.Y + 243, noPleW, 24);

            _manualToggleRect = new Rectangle(sModL.X + pad, sModL.Y + 284, sModL.Width - pad * 2, 28);
            if (_manualExpanded)
            {
                int rowW = sModL.Width - pad * 2 - browseW - 8;
                _fbTrunk.SetBounds(sModL.X + pad, sModL.Y + 322, rowW, 30);
                _btnTrunkBrowse.SetBounds(sModL.Right - pad - browseW, sModL.Y + 322, browseW, 30);
            }

            _btnRemake.SetBounds(sModR.X + pad, sModR.Bottom - 22 - 38, sModR.Width - pad * 2, 38);

            // Step 3 – Large Pages (2-column)
            Rectangle sLpL, sLpR;
            GetStepPanels(190, out sLpL, out sLpR, 0.52f);
            if (_state.LpActive)
            {
                _btnRecheckLp.SetBounds(sLpL.X + pad, sLpL.Bottom - 24 - 38, sLpL.Width - pad * 2, 38);
            }
            else
            {
                int half = (sLpL.Width - pad * 2 - 10) / 2;
                _btnEnableLp.SetBounds(sLpL.X + pad, sLpL.Bottom - 24 - 38, half + 26, 38);
                _btnRecheckLp.SetBounds(sLpL.X + pad + half + 36, sLpL.Bottom - 24 - 38, sLpL.Width - pad * 2 - half - 36, 38);
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            PerformLayout();
            Invalidate();
        }

        private int HitTestRailStep(Point p)
        {
            if (p.Y < StepCardsY || p.Y > StepCardsY + StepCardH) return -1;
            for (int i = 0; i < 4; i++)
                if (GetStepCardRect(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hs = HitTestRailStep(e.Location);
            bool hm = _step == 2 && !_state.Model.Busy && _manualToggleRect.Contains(e.Location);
            if (hs != _hoverStep || hm != _hoverManual)
            {
                _hoverStep = hs;
                _hoverManual = hm;
                Cursor = (hs >= 0 || hm) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverStep != -1 || _hoverManual)
            {
                _hoverStep = -1;
                _hoverManual = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int hs = HitTestRailStep(e.Location);
            if (hs >= 0 && hs != _step) { ShowStep(hs); return; }
            if (_step == 2 && !_state.Model.Busy && _manualToggleRect.Contains(e.Location))
            {
                _manualExpanded = !_manualExpanded;
                ApplyVisibility();
                PerformLayout();
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _anim != null) { _anim.Stop(); _anim.Dispose(); _anim = null; }
            base.Dispose(disposing);
        }
    }
}
