using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace StrataLauncher
{
    // Bounded console. Keeps at most MaxLines coloured lines in memory and trims the oldest,
    // so the control can never grow without limit (the old unbounded RichTextBox did). Header,
    // copy and clear live on the surrounding card; this panel is just the terminal surface.
    // CPU-rasterised only.
    internal sealed class LogPanel : UserControl
    {
        private const int MaxLines = 5000;

        private readonly RichTextBox _box;
        private readonly Queue<string> _ring = new Queue<string>();
        private readonly Queue<Color> _colors = new Queue<Color>();
        private bool _follow = true;
        private bool _appending;

        public LogPanel()
        {
            BackColor = Theme.LogBg;
            Padding = new Padding(10, 8, 4, 8);
            _box = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Theme.LogBg,
                ForeColor = Theme.LogText,
                Font = Fonts.MonoFont(11.5f),
                BorderStyle = BorderStyle.None,
                WordWrap = true,
                DetectUrls = false,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };
            Controls.Add(_box);

            _box.MouseWheel += delegate { _follow = AtBottom(); };
            _box.MouseUp += delegate { _follow = AtBottom(); };
            _box.VScroll += delegate { _follow = AtBottom(); };
        }

        private bool AtBottom()
        {
            // Considered "at bottom" when the caret scroll is within one line of the end.
            return _box.SelectionStart >= _box.TextLength - 4;
        }

        public void Append(string line, Color color)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { try { BeginInvoke(new Action<string, Color>(Append), line, color); } catch { } return; }

            _ring.Enqueue(line);
            _colors.Enqueue(color);
            if (_ring.Count > MaxLines)
            {
                _ring.Dequeue();
                _colors.Dequeue();
                TrimIfNeeded();
            }
            AppendColoured(line, color);
        }

        public void AppendInfo(string line) { Append(line, Theme.LogLevelInfo); }
        public void AppendOk(string line) { Append(line, Theme.LogLevelOk); }
        public void AppendWarn(string line) { Append(line, Theme.LogLevelWarn); }
        public void AppendErr(string line) { Append(line, Theme.LogLevelErr); }

        private void AppendColoured(string line, Color color)
        {
            _appending = true;
            try
            {
                _box.SelectionStart = _box.TextLength;
                _box.SelectionLength = 0;
                _box.SelectionColor = color;
                _box.AppendText(line + Environment.NewLine);
                if (_follow)
                {
                    _box.SelectionStart = _box.TextLength;
                    _box.ScrollToCaret();
                }
            }
            finally { _appending = false; }
        }

        // Rebuild from the ring when we overflow, keeping memory bounded. Runs on the rare
        // overflow only, so the rebuild cost is amortised.
        private void TrimIfNeeded()
        {
            if (_appending) return;
            if (_box.Lines.Length <= MaxLines + 50) return;
            var sb = new StringBuilder();
            string[] all = _box.Lines;
            int start = Math.Max(0, all.Length - _ring.Count);
            for (int i = start; i < all.Length; i++) sb.Append(all[i]).Append(Environment.NewLine);
            _box.Text = sb.ToString();
            _box.SelectionStart = _box.TextLength;
            _box.ScrollToCaret();
        }

        public void CopyAll()
        {
            try { Clipboard.SetText(_box.Text); } catch { }
        }

        public void Clear()
        {
            _ring.Clear();
            _colors.Clear();
            _box.Clear();
        }
    }
}
