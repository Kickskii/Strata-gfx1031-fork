using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StrataLauncher
{
    internal sealed partial class LauncherForm : Form
    {
        // Phase 1 pinned Hugging Face URLs & checksums
        private const string HfUdQ2Url = "https://huggingface.co/unsloth/Qwen4-35B-A3B-GGUF/resolve/e1bd2361e113c6445bcacb4f1f9c8b99e46a2dda/UD-Q2_K_XL/Qwen4-35B-A3B-UD-Q2_K_XL-00001-of-00002.gguf";
        private const long HfUdQ2Bytes = 16161538144L;

        private const string HfIq3Url = "https://huggingface.co/ISTA-DASLab/Qwen4-35B-A3B-GSQ-RCO-GGUF/resolve/5b8788d17dd22efd7ba0b78c05ac2d02ce35a121/Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS-00001-of-00002.gguf";
        private const long HfIq3Bytes = 15537914144L;

        private const string HfPleUrl = "https://huggingface.co/ISTA-DASLab/Qwen4-35B-A3B-GSQ-RCO-GGUF/resolve/5b8788d17dd22efd7ba0b78c05ac2d02ce35a121/ngram/Qwen4-35B-A3B-ngram-BF16.gguf";
        private const long HfPleBytes = 40960917696L;

        private const string HfMtp1207Url = "https://huggingface.co/strata-engine/Qwen4-35B-A3B-Strata/resolve/be0314cb8e869650794a139c336a62af475ec561/Qwen4-35B-A3B-MTP-ptq-e45bb9529f2e.strata";
        private const long HfMtp1207Bytes = 375226368L;
        private const string HfMtp1207Sha = "33251c4b0d37c7f1daae070c85d27636310a097a7353f5595f6e9114a4632248";

        private const string HfDf2S1Url = "https://huggingface.co/KyokoTanaami/Universal-Qwen4-35B-A3B-DFlash2/resolve/db1dc8bc3b92aceb7aba106a2013310b9550bd63/strata/stage1_bf16.pack";
        private const string HfDf2S1Sha = "5b064b51e1e9c2c1bded203130de5b6e04defe226075dfb3f603c0132d345e8e";

        private const string HfDf2S2Url = "https://huggingface.co/KyokoTanaami/Universal-Qwen4-35B-A3B-DFlash2/resolve/db1dc8bc3b92aceb7aba106a2013310b9550bd63/strata/stage2_dreal_bf16.pack";
        private const string HfDf2S2Sha = "35c0fcb839608684a78d332a66ba23e1e2093f49115dfd5df02f9acebf70f2d4";
        private const long HfDf2Bytes = 415908864L;

        private CheckBox _cbDisableSdma;
        private ComboBox _cmbDraftMode;
        private TextBox _tbDraftPack;
        private TextBox _tbDraftConf;

        private string DefaultLocalRoot()
        {
            if (Directory.Exists(@"C:\Strata-local")) return @"C:\Strata-local";
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Strata-local");
        }

        private string PromptProfileChoice()
        {
            // Returns "6", "18", "skip", or null (cancelled)
            using (var dlg = new Form())
            {
                dlg.Text = "Learned Expert Profile";
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(470, 230);
                dlg.BackColor = BgDark;
                dlg.ForeColor = TextLight;

                var lbl = new Label
                {
                    Text = "Build a learned 40x256 expert profile on your GPU so hot experts start in VRAM.\nYou can also rebuild it anytime from Setup > Rebuild Profile.",
                    Bounds = new Rectangle(18, 16, 434, 42),
                    ForeColor = TextLight,
                    Font = Fonts.UI(9.5f, FontStyle.Regular)
                };
                var rb6 = new RadioButton
                {
                    Text = "Fast learned profile — 6 diverse traces (~2.5 min) [Recommended]",
                    Bounds = new Rectangle(22, 68, 426, 26),
                    Checked = true,
                    ForeColor = TextLight,
                    Font = Fonts.UI(9.5f, FontStyle.Regular)
                };
                var rb18 = new RadioButton
                {
                    Text = "Thorough learned profile — 18 diverse traces (~7.5 min)",
                    Bounds = new Rectangle(22, 98, 426, 26),
                    ForeColor = TextLight,
                    Font = Fonts.UI(9.5f, FontStyle.Regular)
                };
                var rbSkip = new RadioButton
                {
                    Text = "Skip for now (use neutral uniform 40x256 profile)",
                    Bounds = new Rectangle(22, 128, 426, 26),
                    ForeColor = MutedText,
                    Font = Fonts.UI(9.5f, FontStyle.Regular)
                };
                var ok = new Button
                {
                    Text = "Continue",
                    DialogResult = DialogResult.OK,
                    Bounds = new Rectangle(268, 176, 92, 32),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(46, 120, 96),
                    ForeColor = Color.White
                };
                var cancel = new Button
                {
                    Text = "Cancel",
                    DialogResult = DialogResult.Cancel,
                    Bounds = new Rectangle(368, 176, 84, 32),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(42, 46, 54),
                    ForeColor = TextLight
                };
                dlg.Controls.AddRange(new Control[] { lbl, rb6, rb18, rbSkip, ok, cancel });
                dlg.AcceptButton = ok;
                dlg.CancelButton = cancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return null;
                if (rb18.Checked) return "18";
                if (rbSkip.Checked) return "skip";
                return "6";
            }
        }

        private bool BuildLearnedProfileSync(string py, string packDir, string trunkPath, string plePath, string mtpDir, string destDir, string profOut, string mode)
        {
            string termDir = Path.Combine(_repoRoot, "terminal");
            string neutralPy = Path.Combine(termDir, "tools", "qwen4_neutral_profile.py");
            string collectPy = Path.Combine(termDir, "tools", "collect_profile_traces.py");
            string makeProfPy = Path.Combine(termDir, "tools", "make_profile.py");
            string corpusName = (mode == "18") ? "profile_corpus_qwen4_18.json" : "profile_corpus_qwen4_6.json";
            string corpusPath = Path.Combine(_repoRoot, "tools", "bench", corpusName);
            string strataExe = Path.Combine(_binDir, "strata.exe");

            if (!File.Exists(neutralPy) || !File.Exists(collectPy) || !File.Exists(makeProfPy) || !File.Exists(corpusPath) || !File.Exists(strataExe))
            {
                AppendLog("[profile] Missing profiling tool/corpus/engine; keeping neutral uniform profile.");
                WriteUniformProfile(profOut, 40, 256);
                return false;
            }

            string neutralPath = Path.Combine(destDir, "neutral-profile-40x256.bin");
            AppendLog("[profile] Generating neutral 40x256 base profile...");
            if (RunCaptured(py, string.Format("\"{0}\" \"{1}\"", neutralPy, neutralPath), termDir) != 0 || !File.Exists(neutralPath))
            {
                WriteUniformProfile(neutralPath, 40, 256);
            }

            var eArgs = new List<string>
            {
                "--pack", packDir,
                "--native", trunkPath,
                "--native-dense-gguf", trunkPath,
                "--expert-profile", neutralPath,
                "--expert-cache", "auto",
                "--prefill", "512",
                "--vram-reserve-mib", "1024",
                "--kv", "nvfp4",
                "--max-context", "2048"
            };
            if (!string.IsNullOrWhiteSpace(plePath) && File.Exists(plePath))
            {
                eArgs.Add("--ple-gguf"); eArgs.Add(plePath);
                eArgs.Add("--ple-io"); eArgs.Add("direct");
            }
            else
            {
                eArgs.Add("--no-ple");
            }
            if (!string.IsNullOrWhiteSpace(mtpDir) && File.Exists(Path.Combine(mtpDir, "experts.bin")))
            {
                eArgs.Add("--mtp"); eArgs.Add(mtpDir);
                eArgs.Add("--spec"); eArgs.Add("6");
                eArgs.Add("--spec-min-p"); eArgs.Add("0.6");
            }
            else
            {
                eArgs.Add("--spec"); eArgs.Add("4");
            }

            var env = new Dictionary<string, object>
            {
                { "STRATA_GFX103_DEFAULTS", "1" },
                { "STRATA_GFX103_FAST_DEFAULTS", "1" },
                { "STRATA_EXP_MODE", "8" },
                { "STRATA_EXP_IQ2S", "1" },
                { "STRATA_EXP_DOWN_EXPDEC", "2" },
                { "STRATA_MTP_HEAD_PROXY", "1" },
                { "STRATA_VERIFY_ASYNC_LAUNCH", "0" },
                { "PAL_DISABLE_SDMA", "1" },
                { "STRATA_RAM_KEEP_GIB", "4" },
                { "STRATA_ARENA_PIN_GIB", "11" },
                { "STRATA_ROCBLAS_TUNING", _binDir }
            };

            string traceCfgPath = Path.Combine(destDir, "profile-trace-config.json");
            var cfg = new Dictionary<string, object>
            {
                { "exe", strataExe },
                { "args", eArgs.ToArray() },
                { "env", env },
                { "lib_dirs", new[] { _binDir, Path.Combine(_binDir, "rocm", "bin") } },
                { "tokenizer", Path.Combine(packDir, "tokenizer") },
                { "cwd", termDir }
            };
            WriteJsonUtf8NoBom(traceCfgPath, cfg);

            string traceDir = Path.Combine(destDir, "profile-traces-" + mode + "t");
            AppendLog(string.Format("[profile] Collecting {0} routing traces ({1}) -> {2}", mode, corpusName, traceDir));
            int rcCol = RunCaptured(py, string.Format("\"{0}\" \"{1}\" \"{2}\" --corpus \"{3}\" --max-new 300 --mode routing", collectPy, traceCfgPath, traceDir, corpusPath), termDir);
            if (rcCol != 0 || !Directory.Exists(traceDir))
            {
                AppendLog("[profile] Trace collection failed (rc=" + rcCol + "); falling back to neutral profile.");
                WriteUniformProfile(profOut, 40, 256);
                return false;
            }

            string[] traces = Directory.GetFiles(traceDir, "*.trace");
            if (traces.Length == 0)
            {
                AppendLog("[profile] No trace files produced; falling back to neutral profile.");
                WriteUniformProfile(profOut, 40, 256);
                return false;
            }

            var quoted = new List<string>();
            for (int i = 0; i < traces.Length; i++) quoted.Add("\"" + traces[i] + "\"");
            string mkArgs = string.Format("\"{0}\" {1} --no-base --n-layer 40 --n-expert 256 --out \"{2}\"", makeProfPy, string.Join(" ", quoted.ToArray()), profOut);
            AppendLog(string.Format("[profile] Building learned profile from {0} traces -> {1}", traces.Length, profOut));
            int rcMk = RunCaptured(py, mkArgs, termDir);
            if (rcMk != 0 || !File.Exists(profOut))
            {
                AppendLog("[profile] make_profile.py failed; falling back to neutral profile.");
                WriteUniformProfile(profOut, 40, 256);
                return false;
            }
            AppendLog("[profile] DONE! Learned profile ready: " + profOut);
            return true;
        }

        private void RebuildLearnedProfileAsync()
        {
            string packDir = _tbPack.Text.Trim();
            string trunkPath = _tbTrunk.Text.Trim();
            if (!Directory.Exists(packDir) || !File.Exists(trunkPath))
            {
                AlertUser("Set a prepared Pack directory and Trunk GGUF first.", "Model Not Ready", MessageBoxIcon.Warning);
                return;
            }
            string py = _tbPythonExe.Text.Trim();
            if (string.IsNullOrEmpty(py) || !File.Exists(py)) { AutoDetectPython(); py = _tbPythonExe.Text.Trim(); }
            if (string.IsNullOrEmpty(py) || !File.Exists(py))
            {
                AlertUser("Select a Python 3.10+ executable first.", "Python Missing", MessageBoxIcon.Warning);
                return;
            }
            string mode = PromptProfileChoice();
            if (string.IsNullOrEmpty(mode) || mode == "skip") return;
            string destDir = Path.GetDirectoryName(trunkPath) ?? packDir;
            string profOut = Path.Combine(destDir, "expert-profile-40x256.bin");
            string plePath = _cbNoPle.Checked ? "" : _tbPle.Text.Trim();
            string mtpDir = _tbMtp.Text.Trim();

            Task.Run(delegate
            {
                bool ok = BuildLearnedProfileSync(py, packDir, trunkPath, plePath, mtpDir, destDir, profOut, mode);
                BeginInvoke(new Action(delegate
                {
                    if (ok)
                    {
                        _tbProfile.Text = profOut;
                        SaveState();
                        AlertUser("Learned profile built and applied:\n" + profOut, "Profile Ready", MessageBoxIcon.Information);
                    }
                    else
                    {
                        AlertUser("Learned profile build did not finish; see log for details.", "Profile Warning", MessageBoxIcon.Warning);
                    }
                }));
            });
        }

        private sealed class DownloadItem
        {
            public string Label;
            public string Url;
            public string DestPath;
            public long ExpectedBytes;
            public string ExpectedSha256;
        }

        private bool DownloadItemsWithDialog(DownloadItem[] items, string title)
        {
            using (var dlg = new Form())
            {
                dlg.Text = title;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(520, 170);
                dlg.BackColor = BgDark;
                dlg.ForeColor = TextLight;

                var lblFile = new Label { Text = "Starting...", Bounds = new Rectangle(18, 16, 484, 22), ForeColor = TextLight, Font = Fonts.UI(9.5f, FontStyle.Regular), AutoEllipsis = true };
                var bar = new ProgressBar { Bounds = new Rectangle(18, 46, 484, 24), Minimum = 0, Maximum = 1000, Style = ProgressBarStyle.Continuous };
                var lblStat = new Label { Text = "", Bounds = new Rectangle(18, 78, 484, 22), ForeColor = MutedText, Font = Fonts.MonoFont(9f) };
                var btnCancel = new Button { Text = "Cancel", Bounds = new Rectangle(410, 118, 92, 32), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(62, 42, 42), ForeColor = Color.White };
                dlg.Controls.AddRange(new Control[] { lblFile, bar, lblStat, btnCancel });

                var cts = new CancellationTokenSource();
                bool allOk = false;
                string errMsg = null;

                btnCancel.Click += delegate { btnCancel.Enabled = false; lblStat.Text = "Cancelling..."; cts.Cancel(); };
                dlg.FormClosing += delegate(object s, FormClosingEventArgs e)
                {
                    if (!cts.IsCancellationRequested && !allOk && errMsg == null) cts.Cancel();
                };

                dlg.Shown += delegate
                {
                    Task.Run(delegate
                    {
                        try
                        {
                            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072;
                            for (int i = 0; i < items.Length; i++)
                            {
                                DownloadItem it = items[i];
                                string dir = Path.GetDirectoryName(it.DestPath);
                                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                                if (File.Exists(it.DestPath) && (it.ExpectedBytes <= 0 || new FileInfo(it.DestPath).Length == it.ExpectedBytes))
                                {
                                    AppendLog("[download] Already present: " + it.DestPath);
                                    continue;
                                }
                                DriveInfo drv = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(it.DestPath)));
                                if (it.ExpectedBytes > 0 && drv.AvailableFreeSpace < it.ExpectedBytes + (512L * 1024 * 1024))
                                {
                                    throw new IOException(string.Format("Not enough free space on {0}: need {1:F1} GB, have {2:F1} GB.",
                                        drv.Name, it.ExpectedBytes / 1e9, drv.AvailableFreeSpace / 1e9));
                                }

                                string part = it.DestPath + ".part";
                                long existing = File.Exists(part) ? new FileInfo(part).Length : 0L;
                                if (it.ExpectedBytes > 0 && existing > it.ExpectedBytes)
                                {
                                    File.Delete(part);
                                    existing = 0L;
                                }

                                int idx = i + 1;
                                dlg.BeginInvoke(new Action(delegate
                                {
                                    lblFile.Text = string.Format("[{0}/{1}] {2}", idx, items.Length, it.Label);
                                    bar.Value = 0;
                                }));

                                var req = (HttpWebRequest)WebRequest.Create(it.Url);
                                req.AllowAutoRedirect = true;
                                req.UserAgent = "StrataLauncher/0.1.96";
                                req.Timeout = 30000;
                                req.ReadWriteTimeout = 30000;
                                if (existing > 0) req.AddRange(existing);

                                using (var resp = (HttpWebResponse)req.GetResponse())
                                {
                                    bool append = (existing > 0 && resp.StatusCode == HttpStatusCode.PartialContent);
                                    if (!append) existing = 0L;
                                    long total = resp.ContentLength > 0 ? (existing + resp.ContentLength) : it.ExpectedBytes;
                                    long done = existing;
                                    var sw = System.Diagnostics.Stopwatch.StartNew();
                                    long startBytes = done;

                                    using (Stream src = resp.GetResponseStream())
                                    using (var fs = new FileStream(part, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 1024))
                                    {
                                        byte[] buf = new byte[1024 * 1024];
                                        int read;
                                        long lastUi = 0;
                                        while ((read = src.Read(buf, 0, buf.Length)) > 0)
                                        {
                                            cts.Token.ThrowIfCancellationRequested();
                                            fs.Write(buf, 0, read);
                                            done += read;
                                            if (sw.ElapsedMilliseconds - lastUi >= 200)
                                            {
                                                lastUi = sw.ElapsedMilliseconds;
                                                double sec = Math.Max(0.05, sw.Elapsed.TotalSeconds);
                                                double mbps = ((done - startBytes) / (1024.0 * 1024.0)) / sec;
                                                long curDone = done;
                                                int pct = (total > 0) ? (int)Math.Min(1000, (curDone * 1000L) / total) : 0;
                                                dlg.BeginInvoke(new Action(delegate
                                                {
                                                    bar.Value = pct;
                                                    lblStat.Text = string.Format("{0:F2} / {1:F2} GB  ({2:F1} MB/s)",
                                                        curDone / 1e9, total / 1e9, mbps);
                                                }));
                                            }
                                        }
                                    }
                                }

                                if (it.ExpectedBytes > 0 && new FileInfo(part).Length != it.ExpectedBytes)
                                    throw new IOException(string.Format("Size mismatch for {0} (got {1}, expected {2}).", it.Label, new FileInfo(part).Length, it.ExpectedBytes));

                                if (!string.IsNullOrEmpty(it.ExpectedSha256))
                                {
                                    dlg.BeginInvoke(new Action(delegate { lblStat.Text = "Verifying SHA-256..."; }));
                                    string gotSha = ComputeSha256Hex(part);
                                    if (!string.Equals(gotSha, it.ExpectedSha256, StringComparison.OrdinalIgnoreCase))
                                    {
                                        File.Delete(part);
                                        throw new IOException("SHA-256 mismatch for " + it.Label + " (deleted partial file).");
                                    }
                                }

                                if (File.Exists(it.DestPath)) File.Delete(it.DestPath);
                                File.Move(part, it.DestPath);
                                AppendLog("[download] Verified: " + it.DestPath);
                            }
                            allOk = true;
                        }
                        catch (OperationCanceledException)
                        {
                            errMsg = "Download cancelled (partial file kept for resume).";
                        }
                        catch (Exception ex)
                        {
                            errMsg = ex.Message;
                            AppendLog("[download] Error: " + ex.Message);
                        }
                        finally
                        {
                            try { dlg.BeginInvoke(new Action(delegate { dlg.Close(); })); } catch { }
                        }
                    });
                };

                dlg.ShowDialog(this);
                if (!allOk && !string.IsNullOrEmpty(errMsg))
                    AlertUser(errMsg, "Download", MessageBoxIcon.Warning);
                return allOk;
            }
        }

        private static string ComputeSha256Hex(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new System.Text.StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private void ShowDownloadGgufDialog()
        {
            using (var dlg = new Form())
            {
                dlg.Text = "Download Qwen4-35B-A3B GGUF";
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(540, 295);
                dlg.BackColor = BgDark;
                dlg.ForeColor = TextLight;

                var rbQ2 = new RadioButton { Text = "UD-Q2_K_XL (Unsloth, 16.2 GB, lower KLD — recommended daily pick)", Bounds = new Rectangle(18, 18, 504, 24), Checked = true, ForeColor = TextLight, Font = Fonts.UI(9.5f, FontStyle.Regular) };
                var rbIq3 = new RadioButton { Text = "GSQ-RCO-IQ3_XXS (ISTA-DASLab, 15.5 GB, fastest decode)", Bounds = new Rectangle(18, 48, 504, 24), ForeColor = TextLight, Font = Fonts.UI(9.5f, FontStyle.Regular) };
                var rbCustom = new RadioButton { Text = "Custom direct Hugging Face .gguf URL:", Bounds = new Rectangle(18, 78, 504, 24), ForeColor = TextLight, Font = Fonts.UI(9.5f, FontStyle.Regular) };
                var tbUrl = new TextBox { Bounds = new Rectangle(38, 106, 480, 26), BackColor = Color.FromArgb(24, 27, 32), ForeColor = TextLight, Enabled = false };
                rbCustom.CheckedChanged += delegate { tbUrl.Enabled = rbCustom.Checked; };

                bool havePle = !string.IsNullOrWhiteSpace(_tbPle.Text) && File.Exists(_tbPle.Text.Trim());
                var cbPle = new CheckBox
                {
                    Text = havePle ? "Also download shared PLE ngram-BF16.gguf (already configured)" : "Also download shared PLE ngram-BF16.gguf (41.0 GB, required for full quality)",
                    Bounds = new Rectangle(18, 144, 504, 24),
                    Checked = !havePle,
                    ForeColor = TextLight,
                    Font = Fonts.UI(9f, FontStyle.Regular)
                };

                var lblDir = new Label { Text = "Download folder:", Bounds = new Rectangle(18, 178, 120, 20), ForeColor = MutedText, Font = Fonts.UI(9f, FontStyle.Regular) };
                var tbDir = new TextBox { Text = Path.Combine(DefaultLocalRoot(), "downloads"), Bounds = new Rectangle(18, 200, 408, 26), BackColor = Color.FromArgb(24, 27, 32), ForeColor = TextLight };
                var btnDir = new Button { Text = "Browse…", Bounds = new Rectangle(434, 199, 84, 28), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(42, 46, 54), ForeColor = TextLight };
                btnDir.Click += delegate
                {
                    using (var fbd = new FolderBrowserDialog { SelectedPath = tbDir.Text })
                    {
                        if (fbd.ShowDialog(dlg) == DialogResult.OK) tbDir.Text = fbd.SelectedPath;
                    }
                };

                var btnGo = new Button { Text = "Download & Prepare", DialogResult = DialogResult.OK, Bounds = new Rectangle(276, 244, 152, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 120, 96), ForeColor = Color.White };
                var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(434, 244, 84, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(42, 46, 54), ForeColor = TextLight };
                dlg.Controls.AddRange(new Control[] { rbQ2, rbIq3, rbCustom, tbUrl, cbPle, lblDir, tbDir, btnDir, btnGo, btnCancel });
                dlg.AcceptButton = btnGo;
                dlg.CancelButton = btnCancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string url; long bytes; string fname;
                if (rbQ2.Checked) { url = HfUdQ2Url; bytes = HfUdQ2Bytes; fname = "Qwen4-35B-A3B-UD-Q2_K_XL-00001-of-00002.gguf"; }
                else if (rbIq3.Checked) { url = HfIq3Url; bytes = HfIq3Bytes; fname = "Qwen4-35B-A3B-GSQ-RCO-IQ3_XXS-00001-of-00002.gguf"; }
                else
                {
                    url = tbUrl.Text.Trim();
                    if (string.IsNullOrEmpty(url)) { AlertUser("Enter a direct Hugging Face .gguf URL.", "Missing URL", MessageBoxIcon.Warning); return; }
                    bytes = 0;
                    fname = Path.GetFileName(new Uri(url).LocalPath);
                    if (string.IsNullOrEmpty(fname)) fname = "model-00001-of-00002.gguf";
                }

                string dir = tbDir.Text.Trim();
                string shardPath = Path.Combine(dir, fname);
                var items = new List<DownloadItem>
                {
                    new DownloadItem { Label = fname, Url = url, DestPath = shardPath, ExpectedBytes = bytes }
                };
                string plePath = Path.Combine(dir, "Qwen4-35B-A3B-ngram-BF16.gguf");
                if (cbPle.Checked)
                {
                    items.Add(new DownloadItem { Label = "Qwen4-35B-A3B-ngram-BF16.gguf (PLE)", Url = HfPleUrl, DestPath = plePath, ExpectedBytes = HfPleBytes });
                }

                if (DownloadItemsWithDialog(items.ToArray(), "Downloading Model Files"))
                {
                    if (cbPle.Checked && File.Exists(plePath)) { _tbPle.Text = plePath; _cbNoPle.Checked = false; }
                    SaveState();
                    PrepareRawGgufAsync(shardPath);
                }
            }
        }

        private void ShowDownloadDrafterDialog()
        {
            using (var dlg = new Form())
            {
                dlg.Text = "Optional Fast Drafters (Qwen4-35B-A3B)";
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ClientSize = new Size(520, 225);
                dlg.BackColor = BgDark;
                dlg.ForeColor = TextLight;

                var rbMtp1207 = new RadioButton { Text = "Qwen MTP 1207 (q4s, 375 MB) — fastest chat/prose on IQ3_XXS (109.0 conv)", Bounds = new Rectangle(18, 18, 484, 24), Checked = true, ForeColor = TextLight, Font = Fonts.UI(9.5f, FontStyle.Regular) };
                var rbDf2S1 = new RadioButton { Text = "Universal DFlash2 Stage 1 (416 MB) — best all-round on UD-Q2_K_XL (s8/0.60)", Bounds = new Rectangle(18, 50, 484, 24), ForeColor = TextLight, Font = Fonts.UI(9.5f, FontStyle.Regular) };
                var rbDf2S2 = new RadioButton { Text = "Universal DFlash2 Stage 2 D-REAL (416 MB) — fastest JSON on IQ3_XXS (195.0)", Bounds = new Rectangle(18, 82, 484, 24), ForeColor = TextLight, Font = Fonts.UI(9.5f, FontStyle.Regular) };
                var lblNote = new Label { Text = "Downloads straight from Hugging Face with SHA-256 verification and wires it into Setup.\nYour native Q4_K MTP pack stays untouched so you can switch back anytime.", Bounds = new Rectangle(18, 118, 484, 38), ForeColor = MutedText, Font = Fonts.UI(8.8f, FontStyle.Regular) };

                var btnGo = new Button { Text = "Download & Select", DialogResult = DialogResult.OK, Bounds = new Rectangle(260, 172, 152, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 120, 96), ForeColor = Color.White };
                var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(420, 172, 84, 34), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(42, 46, 54), ForeColor = TextLight };
                dlg.Controls.AddRange(new Control[] { rbMtp1207, rbDf2S1, rbDf2S2, lblNote, btnGo, btnCancel });
                dlg.AcceptButton = btnGo;
                dlg.CancelButton = btnCancel;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string localRoot = DefaultLocalRoot();
                if (rbMtp1207.Checked)
                {
                    string py = _tbPythonExe.Text.Trim();
                    if (string.IsNullOrEmpty(py) || !File.Exists(py)) { AutoDetectPython(); py = _tbPythonExe.Text.Trim(); }
                    if (string.IsNullOrEmpty(py) || !File.Exists(py))
                    {
                        AlertUser("Select a Python 3.10+ executable first (needed to convert the .strata MTP file).", "Python Missing", MessageBoxIcon.Warning);
                        return;
                    }
                    string dir = Path.Combine(localRoot, "mtp", "qwen4-1207");
                    string strataFile = Path.Combine(dir, "Qwen4-35B-A3B-MTP-ptq-e45bb9529f2e.strata");
                    string rtDir = Path.Combine(dir, "rt");
                    var item = new DownloadItem { Label = "Qwen4 MTP 1207 (.strata)", Url = HfMtp1207Url, DestPath = strataFile, ExpectedBytes = HfMtp1207Bytes, ExpectedSha256 = HfMtp1207Sha };
                    if (!DownloadItemsWithDialog(new[] { item }, "Downloading Qwen4 MTP 1207")) return;

                    string convPy = Path.Combine(_repoRoot, "terminal", "tools", "qwen4_mtp_strata_rt.py");
                    string termDir = Path.Combine(_repoRoot, "terminal");
                    AppendLog("[drafter] Converting MTP 1207 -> " + rtDir);
                    int rc = RunCaptured(py, string.Format("\"{0}\" --strata \"{1}\" --out \"{2}\"", convPy, strataFile, rtDir), termDir);
                    if (rc != 0 || !File.Exists(Path.Combine(rtDir, "dense.bin")))
                    {
                        AlertUser("MTP 1207 conversion failed; see log for details.", "Conversion Failed", MessageBoxIcon.Warning);
                        return;
                    }
                    _tbMtp.Text = rtDir;
                    _cbEnableMtp.Checked = true;
                    SetNumClamped(_nudSpec, 6);
                    _tbSpecMinP.Text = "0.6";
                    if (_cmbDraftMode != null) _cmbDraftMode.SelectedItem = "MTP";
                    SaveState();
                    AlertUser("MTP 1207 (q4s) ready and selected (spec=6, min-p=0.6).", "Drafter Ready", MessageBoxIcon.Information);
                }
                else
                {
                    bool isS1 = rbDf2S1.Checked;
                    string dest = Path.Combine(localRoot, "dflash2", isS1 ? "universal-stage1.pack" : "universal-stage2-dreal.pack");
                    var item = new DownloadItem
                    {
                        Label = isS1 ? "Universal DF2 Stage 1" : "Universal DF2 Stage 2 D-REAL",
                        Url = isS1 ? HfDf2S1Url : HfDf2S2Url,
                        DestPath = dest,
                        ExpectedBytes = HfDf2Bytes,
                        ExpectedSha256 = isS1 ? HfDf2S1Sha : HfDf2S2Sha
                    };
                    if (!DownloadItemsWithDialog(new[] { item }, "Downloading Universal DFlash2")) return;
                    if (_tbDraftPack != null) _tbDraftPack.Text = dest;
                    if (_cmbDraftMode != null) _cmbDraftMode.SelectedItem = "DFlash2";
                    SetNumClamped(_nudSpec, isS1 ? 8 : 6);
                    if (_tbDraftConf != null) _tbDraftConf.Text = "0.60";
                    SaveState();
                    AlertUser((isS1 ? "Universal DF2 Stage 1" : "Universal DF2 Stage 2 D-REAL") + " ready and selected.", "Drafter Ready", MessageBoxIcon.Information);
                }
            }
        }
    }
}
