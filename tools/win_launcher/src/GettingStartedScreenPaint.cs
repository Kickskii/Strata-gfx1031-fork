using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace StrataLauncher
{
    internal sealed partial class GettingStartedScreen
    {
        private string StepTitle(int i) { return Tr("t" + i); }
        private string StepHeading(int i) { return Tr("h" + i); }
        private string StepDesc(int i) { return Tr("d" + i); }

        private void GetStepState(int i, out string word, out Color hue, out bool done, out bool busy)
        {
            WizardModelInfo m = _state.Model;
            switch (i)
            {
                case 0: // Python Runtime
                    done = _state.PythonOk;
                    busy = _state.PythonBusy;
                    if (busy) { word = Tr("w_setting_up"); hue = Theme.Mint; }
                    else if (done) { word = Tr("w_ready"); hue = Theme.Mint; }
                    else { word = Tr("w_needed"); hue = Theme.Warn; }
                    break;
                case 1: // rocBLAS Tuning
                    done = _state.TuneStatus == "active";
                    busy = _state.TuneBusy;
                    if (busy) { word = Tr("w_tuning"); hue = Theme.Mint; }
                    else if (done) { word = Tr("w_tuned"); hue = Theme.Mint; }
                    else if (_state.TuneStatus == "error") { word = Tr("w_unavailable"); hue = Theme.Err; }
                    else { word = Tr("w_optional"); hue = Theme.Muted; }
                    break;
                case 2: // Model Setup
                    done = m.PackOk && m.TrunkOk && m.PleOk;
                    busy = m.Busy;
                    if (busy) { word = Tr("w_preparing"); hue = Theme.Mint; }
                    else if (done) { word = Tr("w_ready"); hue = Theme.Mint; }
                    else if (m.TrunkOk || m.PackOk || m.PleOk) { word = Tr("w_incomplete"); hue = Theme.Warn; }
                    else { word = Tr("w_needed"); hue = Theme.Warn; }
                    break;
                default: // Large Pages (left as-is, based strictly on live status)
                    done = _state.LpActive;
                    busy = _state.LpBusy;
                    if (busy) { word = Tr("w_applying"); hue = Theme.Mint; }
                    else if (done) { word = Tr("w_active"); hue = Theme.Mint; }
                    else if (_state.LpGrantedPending) { word = Tr("w_signout"); hue = Theme.Warn; }
                    else if (_state.LpDetail.Length == 0) { word = Tr("w_checking"); hue = Theme.Muted; }
                    else { word = Tr("w_optional"); hue = Theme.Warn; }
                    break;
            }
        }

        private string GetStepSubtitle(int i)
        {
            switch (i)
            {
                case 0:
                    if (_state.PythonOk)
                    {
                        string v = !string.IsNullOrEmpty(_state.PythonVersion) ? _state.PythonVersion : "Python 3.x";
                        return v + (_state.PythonVenv ? " · isolated" : " · system");
                    }
                    return "Interpreter & .venv";
                case 1:
                    return _state.TuneStatus == "active" ? "Calibrated for this GPU" : "80-row fallback active";
                case 2:
                    return (_state.Model.PackOk && _state.Model.TrunkOk) ? SafeName(_state.Model.PackFolder) : "Pack folder or stock GGUF";
                default:
                    return _state.LpActive ? "2 MiB expert arena" : "4 KB standard pages";
            }
        }

        private static Color HueForKind(int kind)
        {
            if (kind == 1) return Theme.Mint;
            if (kind == 2) return Theme.Warn;
            if (kind == 3) return Theme.Err;
            if (kind == 4) return Theme.Warn;
            return Theme.Muted;
        }

        private static void DrawCard(Graphics g, Rectangle r, Color fill, Color border, float radius)
        {
            RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            using (GraphicsPath gp = Ink.RoundRect(rf, radius))
            {
                using (var br = new SolidBrush(fill)) g.FillPath(br, gp);
                using (var pen = new Pen(border, 1f)) g.DrawPath(pen, gp);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Theme.Bg);
            int phase = (_animTick * 3) % 100;
            PaintDeckHeader(g);
            PaintStepHeader(g);
            switch (_step)
            {
                case 0: PaintStepPython(g, phase); break;
                case 1: PaintStepTune(g, phase); break;
                case 2: PaintStepModel(g, phase); break;
                default: PaintStepLargePages(g, phase); break;
            }
            PaintFooter(g);
        }

        // ── Banner + Hardware Pill + Language Combo + 4 Step Cards (Python/rocBLAS collapse when done) ──
        private void PaintDeckHeader(Graphics g)
        {
            int doneCount = 0;
            for (int i = 0; i < 4; i++)
            {
                string w0; Color h0; bool d0, b0;
                GetStepState(i, out w0, out h0, out d0, out b0);
                if (d0) doneCount++;
            }

            WizardPaint.Caps(g, string.Format(Tr("banner_caps"), doneCount), DeckPadX, DeckTop + 2f, Theme.Faint);
            TextRenderer.DrawText(g, Tr("banner_title"), Fonts.UIBold(24f),
                new Rectangle(DeckPadX, DeckTop + 18, 390, 34), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            // Right-aligned Hardware Summary Pill (leaving room for the language selector)
            string gpuPart = !string.IsNullOrEmpty(_state.GpuSummary) ? _state.GpuSummary : "Detecting GPU…";
            string cpuPart = !string.IsNullOrEmpty(_state.CpuSummary) ? _state.CpuSummary : "Detecting CPU & RAM…";
            string pillText = gpuPart + "  |  " + cpuPart;
            Font pf = Fonts.MonoFont(10.5f);
            Size psz = TextRenderer.MeasureText(pillText, pf, new Size(560, 32), TextFormatFlags.NoPadding);
            int pillRight = DeckPadX + DeckW - LangComboW - 10;
            int pw = Math.Min(Math.Max(0, pillRight - DeckPadX - 340), psz.Width + 38);
            if (pw > 150)
            {
                Rectangle pr = new Rectangle(pillRight - pw, DeckTop + 18, pw, 32);
                DrawCard(g, pr, Theme.Surface, Theme.LineSoft, 6f);
                using (var db = new SolidBrush(Theme.Mint)) g.FillEllipse(db, pr.X + 12f, pr.Y + 13f, 6f, 6f);
                TextRenderer.DrawText(g, pillText, pf,
                    new Rectangle(pr.X + 26, pr.Y, pr.Width - 36, pr.Height), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }

            // 4 Step Cards (completed Python/rocBLAS tabs collapse into compact vertical tabs)
            for (int i = 0; i < 4; i++)
            {
                Rectangle r = GetStepCardRect(i);
                string word; Color hue; bool done, busy;
                GetStepState(i, out word, out hue, out done, out busy);
                bool active = i == _step;
                bool hover = i == _hoverStep && !active;
                bool collapsed = IsTabCollapsed(i);

                Color bg = active ? Color.FromArgb(0x16, 0x17, 0x17) : (hover ? Color.FromArgb(0x14, 0x16, 0x16) : (collapsed ? Color.FromArgb(0x10, 0x14, 0x12) : Theme.Surface));
                Color border = active ? (done ? Theme.Line : Color.FromArgb(0x4a, 0x2a, 0x1c)) : (collapsed ? Color.FromArgb(0x1f, 0x45, 0x35) : Theme.LineSoft);
                DrawCard(g, r, bg, border, 7f);

                string num = "0" + (i + 1);
                if (collapsed)
                {
                    // Vertical Mint accent bar on the left edge + stacked check/number/short label
                    using (var vb = new SolidBrush(Theme.Mint))
                        g.FillRectangle(vb, r.X + 1, r.Y + 10, 2, r.Height - 20);
                    TextRenderer.DrawText(g, num, Fonts.MonoFont(9.5f),
                        new Rectangle(r.X + 4, r.Y + 10, r.Width - 8, 16), Theme.Mint,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    WizardPaint.Check(g, r.X + r.Width / 2f, r.Y + 35f, Theme.Mint, 10f);
                    string shortLbl = i == 0 ? "Python" : "rocBLAS";
                    TextRenderer.DrawText(g, shortLbl, Fonts.UISemi(10f),
                        new Rectangle(r.X + 4, r.Y + 49, r.Width - 8, 20), hover ? Theme.Text : Theme.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
                else
                {
                    // 2px top status bar: Ember for selected step, Mint for completed step
                    Color topBar = active ? Theme.Ember : (done ? Theme.Mint : (busy ? Theme.Mint : Theme.LineSoft));
                    using (var tb = new SolidBrush(topBar))
                        g.FillRectangle(tb, r.X + 7, r.Y + 1, r.Width - 14, 2);

                    TextRenderer.DrawText(g, num, Fonts.MonoFont(10.5f),
                        new Rectangle(r.X + 14, r.Y + 10, 28, 16), active ? Theme.EmberBright : (done ? Theme.Mint : Theme.Faint),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

                    string badge = done ? "✓ " + word : word;
                    TextRenderer.DrawText(g, badge, Fonts.MonoFont(9.5f),
                        new Rectangle(r.X + 44, r.Y + 10, r.Width - 58, 16), done ? Theme.Mint : hue,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                    TextRenderer.DrawText(g, StepTitle(i), Fonts.UISemi(13.5f),
                        new Rectangle(r.X + 14, r.Y + 30, r.Width - 28, 22), active || done ? Theme.Text : Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

                    TextRenderer.DrawText(g, GetStepSubtitle(i), Fonts.MonoFont(10f),
                        new Rectangle(r.X + 14, r.Y + 52, r.Width - 28, 16), Theme.Faint,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
            }

            using (var hline = new Pen(Theme.LineSoft, 1f))
                g.DrawLine(hline, DeckPadX, StepCardsY + StepCardH + 14, DeckPadX + DeckW, StepCardsY + StepCardH + 14);
        }

        private void PaintStepHeader(Graphics g)
        {
            string word; Color hue; bool done, busy;
            GetStepState(_step, out word, out hue, out done, out busy);
            string pillWord = _step == 2 && !done && !busy ? Tr("w_model_needed") : (_step == 3 && done ? "2 MiB " + Tr("w_active") : word);
            WizardPaint.Pill(g, pillWord, hue, DeckPadX + DeckW, CardY + 8f);

            TextRenderer.DrawText(g, StepHeading(_step), Fonts.UIBold(18.5f),
                new Rectangle(DeckPadX, CardY + 2, Math.Max(180, DeckW - 190), 28), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, StepDesc(_step), Fonts.UI(12.5f, FontStyle.Regular),
                new Rectangle(DeckPadX, CardY + 30, Math.Max(180, DeckW - 190), 22), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        private void PaintFooter(Graphics g)
        {
            using (var pen = new Pen(Theme.LineSoft, 1f))
                g.DrawLine(pen, DeckPadX, FooterY - 14, DeckPadX + DeckW, FooterY - 14);

            bool modelReady = _state.Model.PackOk && _state.Model.TrunkOk && _state.Model.PleOk;
            string hint;
            Color hc;
            if (_step == 0 && _state.PythonOk) { hint = Tr("f_py_ok"); hc = Theme.Mint; }
            else if (_step == 1 && _state.TuneStatus != "active") { hint = Tr("f_tune_skip"); hc = Theme.Warn; }
            else if (_step == 2 && !modelReady)
            {
                hint = (_state.Model.PackOk && _state.Model.TrunkOk && !_state.Model.PleOk) ? Tr("f_model_ple") : Tr("f_model_pick");
                hc = Theme.Warn;
            }
            else if (_step == 3) { hint = Tr("f_done"); hc = Theme.Mint; }
            else { hint = string.Format(Tr("f_step"), _step + 1); hc = Theme.Faint; }

            int hx = DeckPadX + (_step > 0 ? 234 : 134);
            int hw = _btnNext.Left - 14 - hx;
            if (hw > 40)
            {
                TextRenderer.DrawText(g, hint, Fonts.UI(11.5f, FontStyle.Regular),
                    new Rectangle(hx, FooterY, hw, 36), hc,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }

        private static void DrawStatusPillBox(Graphics g, Rectangle r, string label, bool ok, bool mutedWhenOff)
        {
            Color border = ok ? Color.FromArgb(0x1f, 0x5c, 0x43) : Theme.LineSoft;
            Color fill = ok ? Color.FromArgb(0x0d, 0x19, 0x15) : Color.FromArgb(0x0d, 0x0e, 0x0e);
            DrawCard(g, r, fill, border, 5f);
            Color tc = ok ? Theme.Text : (mutedWhenOff ? Theme.Faint : Theme.Muted);
            TextRenderer.DrawText(g, label, Fonts.MonoFont(11f),
                new Rectangle(r.X + 12, r.Y, r.Width - 34, r.Height), tc,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (ok) WizardPaint.Check(g, r.Right - 16f, r.Y + r.Height / 2f, Theme.Mint, 9f);
            else WizardPaint.Ring(g, r.Right - 16f, r.Y + r.Height / 2f, Theme.Faint, 3.2f);
        }

        private static int DrawKvRow(Graphics g, int x, int y, int w, string key, string val, Color vc)
        {
            TextRenderer.DrawText(g, key, Fonts.UI(12f, FontStyle.Regular),
                new Rectangle(x, y, w / 2, 22), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, val, Fonts.MonoFont(11.5f),
                new Rectangle(x + w / 2 - 20, y, w / 2 + 20, 22), vc,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            return y + 26;
        }

        // ── Step 0: Python Runtime (2-column) ──────────────────────────────────────────────
        private void PaintStepPython(Graphics g, int phase)
        {
            bool py = _state.PythonOk, venv = _state.PythonVenv, busy = _state.PythonBusy;
            Rectangle left, right;
            GetStepPanels(216, out left, out right, 0.56f);
            const int pad = 22;

            DrawCard(g, left, Theme.Surface, Theme.LineSoft, 8f);
            WizardPaint.Caps(g, "ACTIVE INTERPRETER", left.X + pad, left.Y + 18f, Theme.Faint);

            int pillGap = 10;
            int pillW = (left.Width - pad * 2 - pillGap) / 2;
            int ppy = left.Y + 94;
            string pyVer = !string.IsNullOrEmpty(_state.PythonVersion) ? _state.PythonVersion : (py ? "Python 3.x" : "Python missing");
            DrawStatusPillBox(g, new Rectangle(left.X + pad, ppy, pillW, 34), pyVer, py, false);
            DrawStatusPillBox(g, new Rectangle(left.X + pad + pillW + pillGap, ppy, pillW, 34), ".venv / portable", venv, false);
            DrawStatusPillBox(g, new Rectangle(left.X + pad, ppy + 42, pillW, 34), "numpy", _state.PythonNumpyOk || (py && venv), true);
            DrawStatusPillBox(g, new Rectangle(left.X + pad + pillW + pillGap, ppy + 42, pillW, 34), "gguf tools", _state.PythonGgufOk || (py && venv), true);

            TextRenderer.DrawText(g, "Dependencies stay isolated inside terminal\\.", Fonts.UI(11f, FontStyle.Regular),
                new Rectangle(left.X + pad, left.Bottom - 34, left.Width - pad * 2 - 252, 22), Theme.Faint,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            DrawCard(g, right, Theme.Surface, Theme.LineSoft, 8f);
            WizardPaint.Caps(g, "RUNTIME CHECKS", right.X + pad, right.Y + 18f, Theme.Faint);
            int ry = right.Y + 46;
            int rw = right.Width - pad * 2;
            ry = DrawKvRow(g, right.X + pad, ry, rw, "Environment", venv ? "Isolated" : (py ? "System Python" : "Not set"), Theme.Text);
            ry = DrawKvRow(g, right.X + pad, ry, rw, "GGUF splitter", py ? "Available" : "Waiting", py ? Theme.Mint : Theme.Warn);
            ry = DrawKvRow(g, right.X + pad, ry, rw, "Tokenizer bridge", py ? "Available" : "Waiting", py ? Theme.Mint : Theme.Warn);
            DrawKvRow(g, right.X + pad, ry, rw, "VRAM usage", "0 MiB (CPU only)", Theme.Muted);

            if (busy)
                WizardPaint.Progress(g, new RectangleF(right.X + pad, right.Bottom - 12, rw, 3), 0f, Theme.Mint, true, phase);
        }

        // ── Step 1: rocBLAS Tuning (2-column) ──────────────────────────────────────────────
        private void PaintStepTune(Graphics g, int phase)
        {
            string st = _state.TuneStatus ?? "";
            bool busy = _state.TuneBusy;
            bool active = st == "active";
            Rectangle left, right;
            GetStepPanels(186, out left, out right, 0.52f);
            const int pad = 22;

            DrawCard(g, left, Color.FromArgb(0x13, 0x12, 0x11), active ? Theme.LineSoft : Color.FromArgb(0x5a, 0x2c, 0x19), 8f);
            WizardPaint.Caps(g, "KERNEL CALIBRATION", left.X + pad, left.Y + 18f, active ? Theme.Mint : Theme.EmberBright);
            TextRenderer.DrawText(g, active ? "GPU tuning table active" : "Run 45-second prefill calibration",
                Fonts.UIBold(15f), new Rectangle(left.X + pad, left.Y + 44, left.Width - pad * 2, 26), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            string desc = busy
                ? "Benchmarking candidate rocBLAS GEMM shapes on your GPU — logs stream to Setup Console."
                : (active
                    ? "The calibrated rocBLAS table is cached for this exact GPU and reused automatically."
                    : "Benchmarks candidate rocBLAS GEMM shapes on your GPU and saves the winning table locally.");
            TextRenderer.DrawText(g, desc, Fonts.UI(12f, FontStyle.Regular),
                new Rectangle(left.X + pad, left.Y + 74, left.Width - pad * 2, 42), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            if (busy)
                WizardPaint.Progress(g, new RectangleF(left.X + pad, left.Bottom - 14, left.Width - pad * 2, 4), 0f, Theme.Mint, true, phase);

            DrawCard(g, right, Theme.Surface, Theme.LineSoft, 8f);
            WizardPaint.Caps(g, "TARGET HARDWARE & BASELINE", right.X + pad, right.Y + 18f, Theme.Faint);
            int ry = right.Y + 46;
            int rw = right.Width - pad * 2;
            ry = DrawKvRow(g, right.X + pad, ry, rw, "ISA Target", "gfx103x (RDNA2)", Theme.Text);
            ry = DrawKvRow(g, right.X + pad, ry, rw, "Bundled fallback", "80-row gfx1031", Theme.Text);
            ry = DrawKvRow(g, right.X + pad, ry, rw, "Expected prefill", "~1,570 tok/s (6800M)", Theme.Mint);
            DrawKvRow(g, right.X + pad, ry, rw, "MMQ kernel", "Wave32 FDOT2", Theme.Text);
            TextRenderer.DrawText(g, "Safe to skip on gfx1031 — gfx1030/gfx1032 users should run Tune rocBLAS.",
                Fonts.UI(11f, FontStyle.Regular), new Rectangle(right.X + pad, right.Bottom - 28, rw, 18), Theme.Faint,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        // ── Step 2: Model (Path A Pack Folder | Path B Stock GGUF Splitter) ────────────────
        private void PaintStepModel(Graphics g, int phase)
        {
            WizardModelInfo m = _state.Model;
            bool busy = m.Busy;
            Rectangle left, right;
            GetStepPanels(_manualExpanded ? 368 : 322, out left, out right, 0.56f);
            const int pad = 22;

            DrawCard(g, left, Theme.Surface, Theme.LineSoft, 8f);
            WizardPaint.Caps(g, "PATH A  ·  PREPARED PACK FOLDER", left.X + pad, left.Y + 18f, Theme.Faint);
            TextRenderer.DrawText(g, "Fastest start", Fonts.MonoFont(10.5f),
                new Rectangle(left.Right - pad - 120, left.Y + 16, 120, 16), Theme.Faint,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            bool pDense = _hasPreview ? _pvDense : m.PackDenseOk;
            bool pIndex = _hasPreview ? _pvIndex : m.PackIndexOk;
            bool pTrunk = _hasPreview ? _pvTrunk : m.TrunkOk;
            bool pMtp = _hasPreview ? _pvMtp : m.MtpOk;
            int pillGap = 10;
            int pillW = (left.Width - pad * 2 - pillGap) / 2;
            int py = left.Y + 90;
            DrawStatusPillBox(g, new Rectangle(left.X + pad, py, pillW, 32), "pack\\dense.bin", pDense, true);
            DrawStatusPillBox(g, new Rectangle(left.X + pad + pillW + pillGap, py, pillW, 32), "index.txt", pIndex, true);
            DrawStatusPillBox(g, new Rectangle(left.X + pad, py + 40, pillW, 32), "trunk40.gguf", pTrunk, true);
            DrawStatusPillBox(g, new Rectangle(left.X + pad + pillW + pillGap, py + 40, pillW, 32), "mtp-rt\\", pMtp, true);

            if (!busy && _verdictKind != 0)
            {
                Color vh = HueForKind(_verdictKind);
                using (var db = new SolidBrush(vh)) g.FillEllipse(db, left.X + pad + 2, left.Y + 177, 6, 6);
                int vw = left.Width - pad * 2 - (_verdictAction.Length > 0 ? 156 : 16);
                TextRenderer.DrawText(g, _verdictTitle, Fonts.UISemi(11.5f),
                    new Rectangle(left.X + pad + 14, left.Y + 170, Math.Max(40, vw), 18), vh,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                if (_verdictDetail.Length > 0)
                {
                    TextRenderer.DrawText(g, _verdictDetail, Fonts.UI(10.2f, FontStyle.Regular),
                        new Rectangle(left.X + pad + 14, left.Y + 188, Math.Max(40, vw), 16), Theme.Faint,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
            }

            using (var dl = new Pen(Theme.LineSoft, 1f))
                g.DrawLine(dl, left.X + pad, left.Y + 210, left.Right - pad, left.Y + 210);

            WizardPaint.Caps(g, "N-GRAM / PLE TABLE", left.X + pad, left.Y + 219f, m.PleOk ? Theme.Faint : Theme.Warn);
            string pleStatus = m.NoPle ? "✓ NO N-GRAM"
                : (m.PleOk ? "✓ LOADED"
                : ((_hasPreview && _pvPle) ? "FOUND — CLICK USE" : "REQUIRED · PICK OR SKIP"));
            Color pleCol = m.PleOk ? Theme.Mint : Theme.Warn;
            TextRenderer.DrawText(g, pleStatus, Fonts.MonoFont(9.5f),
                new Rectangle(left.Right - pad - 180, left.Y + 217, 180, 16), pleCol,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            using (var dl2 = new Pen(Theme.LineSoft, 1f))
                g.DrawLine(dl2, left.X + pad, left.Y + 280, left.Right - pad, left.Y + 280);

            string togLabel = _manualExpanded ? "COLLAPSE ▾" : "EXPAND ▸";
            Color togC = _hoverManual ? Theme.Text : Theme.Muted;
            TextRenderer.DrawText(g, "Or pick trunk40.gguf manually", Fonts.UI(11.5f, FontStyle.Regular),
                new Rectangle(left.X + pad, left.Y + 287, left.Width - pad * 2 - 96, 22), _hoverManual ? Theme.Text : Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, togLabel, Fonts.MonoFont(9.5f),
                new Rectangle(left.Right - pad - 92, left.Y + 288, 92, 20), togC,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            Color rbBorder = busy ? Theme.Mint : Color.FromArgb(0x5a, 0x2c, 0x19);
            DrawCard(g, right, Color.FromArgb(0x13, 0x12, 0x11), rbBorder, 8f);
            WizardPaint.Caps(g, "PATH B  ·  STOCK GGUF SPLITTER", right.X + pad, right.Y + 18f, Theme.EmberBright);
            TextRenderer.DrawText(g, "~3 min · Python", Fonts.MonoFont(10.5f),
                new Rectangle(right.Right - pad - 120, right.Y + 16, 120, 16), Theme.Faint,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (busy)
            {
                TextRenderer.DrawText(g, "Preparing pack from GGUF…", Fonts.UISemi(15f),
                    new Rectangle(right.X + pad, right.Y + 46, right.Width - pad * 2, 26), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                string[] prepLabels = { "Split merged tensors", "Build runtime pack", "Extract MTP block", "Expert profile" };
                bool[] pd = m.PrepDone ?? new bool[4];
                int cur = m.PrepCurrent;
                int doneCount = 0;
                for (int i = 0; i < 4; i++)
                {
                    bool isDone = i < pd.Length && pd[i];
                    if (isDone) doneCount++;
                    int iy = right.Y + 86 + i * 26;
                    if (isDone) WizardPaint.Check(g, right.X + pad + 8f, iy + 9f, Theme.Mint, 8f);
                    else if (i == cur) WizardPaint.Dot(g, right.X + pad + 8f, iy + 9f, Theme.Warn, 3.2f);
                    else WizardPaint.Ring(g, right.X + pad + 8f, iy + 9f, Theme.Faint, 3.2f);
                    TextRenderer.DrawText(g, (i + 1) + "/4  " + prepLabels[i], Fonts.UI(12f, FontStyle.Regular),
                        new Rectangle(right.X + pad + 24, iy, right.Width - pad * 2 - 24, 20), isDone ? Theme.Muted : (i == cur ? Theme.Text : Theme.Faint),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                WizardPaint.Progress(g, new RectangleF(right.X + pad, right.Bottom - 28, right.Width - pad * 2, 5),
                    (doneCount + 0.35f) / 4f, Theme.Mint, false, phase);
            }
            else
            {
                TextRenderer.DrawText(g, "No prepared pack yet?", Fonts.UIBold(15f),
                    new Rectangle(right.X + pad, right.Y + 42, right.Width - pad * 2, 24), Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "Convert a stock Qwen4 GGUF directly into a Strata hybrid pack with dense weights, MTP draft, and expert profile.",
                    Fonts.UI(11.5f, FontStyle.Regular),
                    new Rectangle(right.X + pad, right.Y + 68, right.Width - pad * 2, 34), Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

                string[] steps =
                {
                    "Pick your downloaded stock .gguf file",
                    "Choose output directory on NVMe SSD",
                    "NoTensorStrata splits & auto-loads the pack for Setup"
                };
                for (int i = 0; i < 3; i++)
                {
                    int sy = right.Y + 112 + i * 24;
                    Rectangle badge = new Rectangle(right.X + pad, sy + 1, 18, 18);
                    DrawCard(g, badge, Theme.EmberTint, Color.FromArgb(145, Theme.Ember), 3f);
                    TextRenderer.DrawText(g, (i + 1).ToString(), Fonts.MonoFont(10f), badge, Theme.EmberBright,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, steps[i], Fonts.UI(11.5f, FontStyle.Regular),
                        new Rectangle(right.X + pad + 26, sy, right.Width - pad * 2 - 26, 20), Theme.Muted,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
            }
        }

        // ── Step 3: Large Pages (left as-is, reflecting live token status) ─────────────────
        private void PaintStepLargePages(Graphics g, int phase)
        {
            bool active = _state.LpActive, busy = _state.LpBusy, pending = _state.LpGrantedPending;
            Rectangle left, right;
            GetStepPanels(190, out left, out right, 0.52f);
            const int pad = 22;

            DrawCard(g, left, Theme.Surface, active ? Theme.LineSoft : Color.FromArgb(0x4f, 0x3a, 0x16), 8f);
            WizardPaint.Caps(g, "PRIVILEGE STATUS", left.X + pad, left.Y + 18f, Theme.Faint);

            string pTitle = active ? "SeLockMemoryPrivilege granted"
                : (busy ? "Applying SeLockMemoryPrivilege…"
                : (_state.LpAdminLimited ? "UAC filtered — restart as Admin"
                : (pending ? "Granted — sign out to activate" : "SeLockMemoryPrivilege required")));
            Color pHue = active ? Theme.Mint : Theme.Warn;
            TextRenderer.DrawText(g, pTitle, Fonts.UIBold(15.5f),
                new Rectangle(left.X + pad, left.Y + 46, left.Width - pad * 2, 26), pHue,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            string pDesc = active
                ? string.Format("NoTensorStrata can allocate the {0} GiB host expert arena using 2 MiB large pages automatically on launch.", _state.ArenaPinGib)
                : (_state.LpAdminLimited
                    ? "Windows UAC strips SeLockMemoryPrivilege from non-elevated Admin windows. Click Restart as Admin so 2 MiB pages activate."
                    : (pending
                        ? "Sign out of Windows (or reboot), sign back in, and click Verify to confirm 2 MiB pages."
                        : "Grant SeLockMemoryPrivilege once via UAC to back the RAM expert arena with 2 MiB pages."));
            TextRenderer.DrawText(g, pDesc, Fonts.UI(12f, FontStyle.Regular),
                new Rectangle(left.X + pad, left.Y + 76, left.Width - pad * 2, 42), Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            if (busy)
                WizardPaint.Progress(g, new RectangleF(left.X + pad, left.Bottom - 14, left.Width - pad * 2, 4), 0f, Theme.Warn, true, phase);

            DrawCard(g, right, Theme.Surface, Theme.LineSoft, 8f);
            WizardPaint.Caps(g, "ARENA CONFIGURATION", right.X + pad, right.Y + 18f, Theme.Faint);
            int ry = right.Y + 46;
            int rw = right.Width - pad * 2;
            ry = DrawKvRow(g, right.X + pad, ry, rw, "Page size", active ? "2 MiB" : "4 KiB", active ? Theme.Mint : Theme.Warn);
            ry = DrawKvRow(g, right.X + pad, ry, rw, "Pinned arena", _state.ArenaPinGib + " GiB", Theme.Text);
            ry = DrawKvRow(g, right.X + pad, ry, rw, "OS reserve", _state.RamKeepGib + " GiB (RAM keep)", Theme.Text);
            DrawKvRow(g, right.X + pad, ry, rw, "Fallback", "4 KiB virtual alloc", Theme.Text);
            TextRenderer.DrawText(g, "Everything here can be adjusted later in Setup → Advanced.",
                Fonts.UI(11f, FontStyle.Regular), new Rectangle(right.X + pad, right.Bottom - 28, rw, 18), Theme.Faint,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }
}
