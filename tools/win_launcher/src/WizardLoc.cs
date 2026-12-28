using System;
using System.Collections.Generic;

namespace StrataLauncher
{
    // Localisation strings for the Getting Started pre-flight wizard.
    // Supports English + 7 major languages with automatic fallback to English.
    internal static class WizardLoc
    {
        public static readonly string[] Codes = { "en", "es", "zh", "ja", "de", "fr", "ru", "pt" };
        public static readonly string[] Names =
        {
            "English",
            "Español",
            "中文",
            "日本語",
            "Deutsch",
            "Français",
            "Русский",
            "Português"
        };

        private static readonly Dictionary<string, Dictionary<string, string>> Tables = BuildTables();

        public static string Normalize(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return "en";
            string c = code.Trim().ToLowerInvariant();
            if (c.Length > 2) c = c.Substring(0, 2);
            return Tables.ContainsKey(c) ? c : "en";
        }

        public static int IndexOf(string code)
        {
            string n = Normalize(code);
            for (int i = 0; i < Codes.Length; i++)
                if (Codes[i] == n) return i;
            return 0;
        }

        public static string T(string lang, string key)
        {
            string n = Normalize(lang);
            Dictionary<string, string> tbl;
            string val;
            if (Tables.TryGetValue(n, out tbl) && tbl.TryGetValue(key, out val))
                return val;
            if (Tables["en"].TryGetValue(key, out val))
                return val;
            return key;
        }

        private static Dictionary<string, Dictionary<string, string>> BuildTables()
        {
            var all = new Dictionary<string, Dictionary<string, string>>();

            all["en"] = new Dictionary<string, string>
            {
                { "banner_caps", "FIRST-RUN PRE-FLIGHT  ·  {0} OF 4 READY" },
                { "banner_title", "Ready to run locally." },
                { "t0", "Python runtime" }, { "t1", "rocBLAS tuning" }, { "t2", "Model" }, { "t3", "Large Pages" },
                { "h0", "01 · Python Runtime" },
                { "h1", "02 · rocBLAS Prefill Tuning" },
                { "h2", "03 · Select or Prepare a Model" },
                { "h3", "04 · Windows 2 MiB Large Pages" },
                { "d0", "Isolated Python environment for pack preparation, tokenizer helpers, and server orchestration." },
                { "d1", "Calibrate RDNA2 GEMM kernels for your GPU, or keep the bundled 80-row table." },
                { "d2", "Load an existing Strata pack folder, or split a stock GGUF download into one." },
                { "d3", "Reduces TLB misses across the pinned host-RAM MoE expert arena during hybrid decode." },
                { "w_ready", "READY" }, { "w_needed", "NEEDED" }, { "w_setting_up", "SETTING UP" },
                { "w_tuned", "TUNED" }, { "w_tuning", "TUNING" }, { "w_optional", "OPTIONAL" },
                { "w_unavailable", "UNAVAILABLE" }, { "w_preparing", "PREPARING" }, { "w_incomplete", "INCOMPLETE" },
                { "w_active", "ACTIVE" }, { "w_applied", "APPLIED" }, { "w_applying", "APPLYING" },
                { "w_signout", "SIGN OUT" }, { "w_checking", "CHECKING" }, { "w_model_needed", "MODEL NEEDED" },
                { "btn_back", "← Back" }, { "btn_skip", "Skip to Setup" },
                { "btn_next", "Continue →" }, { "btn_finish", "Go to Setup →" },
                { "btn_dl_py", "Download Python (~11 MB)" }, { "btn_dl_py_busy", "Downloading Python…" },
                { "btn_venv_setup", "Set up .venv" }, { "btn_venv_rebuild", "Rebuild .venv" }, { "btn_venv_busy", "Setting up .venv…" },
                { "btn_verify", "Re-verify" }, { "btn_browse_py", "Browse python.exe…" }, { "btn_auto", "Auto-detect" },
                { "btn_tune", "Run rocBLAS tune (~45s)" }, { "btn_tune_rerun", "Re-run rocBLAS tune (~45s)" },
                { "btn_tune_retry", "Retry rocBLAS tune (~45s)" }, { "btn_tune_busy", "Calibrating…" },
                { "btn_folder", "Choose folder…" }, { "btn_check", "Check" }, { "btn_browse", "Browse…" },
                { "btn_remake", "Prepare from Stock GGUF…" }, { "btn_no_ple", "Run without n-gram" },
                { "btn_lp_enable", "Enable Large Pages (Admin)…" }, { "btn_lp_admin", "Restart as Admin" },
                { "btn_lp_rerun", "Re-run Large Pages setup…" }, { "btn_lp_busy", "Applying…" },
                { "btn_lp_verify", "Verify 2 MiB Allocation" },
                { "f_py_ok", "Python runtime is ready." },
                { "f_tune_skip", "Optional — you can skip and use the built-in 80-row table." },
                { "f_model_pick", "Pick a ready pack or prepare from a stock GGUF." },
                { "f_model_ple", "Pick an n-gram / PLE GGUF or tick “Run without n-gram” to continue." },
                { "f_done", "Pre-flight complete — head to Setup to launch." },
                { "f_step", "Step {0} of 4  ·  auto-saved to launcher_state.json" }
            };

            all["es"] = new Dictionary<string, string>
            {
                { "banner_caps", "VERIFICACIÓN INICIAL  ·  {0} DE 4 LISTOS" },
                { "banner_title", "Listo para ejecutarse en local." },
                { "t0", "Entorno Python" }, { "t1", "Ajuste rocBLAS" }, { "t2", "Modelo" }, { "t3", "Páginas Grandes" },
                { "h0", "01 · Entorno Python" },
                { "h1", "02 · Calibración rocBLAS Prefill" },
                { "h2", "03 · Seleccionar o Preparar Modelo" },
                { "h3", "04 · Páginas Grandes de 2 MiB" },
                { "d0", "Entorno Python aislado para preparar packs, tokenizador y servidor." },
                { "d1", "Calibra los kernels GEMM RDNA2 para tu GPU o usa la tabla incluida." },
                { "d2", "Carga un pack de Strata existente o convierte un GGUF original." },
                { "d3", "Reduce fallos TLB en la memoria RAM fijada de expertos MoE." },
                { "w_ready", "LISTO" }, { "w_needed", "NECESARIO" }, { "w_setting_up", "CONFIGURANDO" },
                { "w_tuned", "CALIBRADO" }, { "w_tuning", "CALIBRANDO" }, { "w_optional", "OPCIONAL" },
                { "w_unavailable", "NO DISP." }, { "w_preparing", "PREPARANDO" }, { "w_incomplete", "INCOMPLETO" },
                { "w_active", "ACTIVO" }, { "w_applied", "APLICADO" }, { "w_applying", "APLICANDO" },
                { "w_signout", "REINICIAR" }, { "w_checking", "COMPROBANDO" }, { "w_model_needed", "FALTA MODELO" },
                { "btn_back", "← Atrás" }, { "btn_skip", "Ir a Ajustes" },
                { "btn_next", "Continuar →" }, { "btn_finish", "Ir a Ajustes →" },
                { "btn_dl_py", "Descargar Python (~11 MB)" }, { "btn_dl_py_busy", "Descargando Python…" },
                { "btn_venv_setup", "Crear .venv" }, { "btn_venv_rebuild", "Reconstruir .venv" }, { "btn_venv_busy", "Configurando .venv…" },
                { "btn_verify", "Verificar" }, { "btn_browse_py", "Buscar python.exe…" }, { "btn_auto", "Auto-detectar" },
                { "btn_tune", "Calibrar rocBLAS (~45s)" }, { "btn_tune_rerun", "Re-calibrar rocBLAS (~45s)" },
                { "btn_tune_retry", "Reintentar rocBLAS (~45s)" }, { "btn_tune_busy", "Calibrando…" },
                { "btn_folder", "Elegir carpeta…" }, { "btn_check", "Comprobar" }, { "btn_browse", "Buscar…" },
                { "btn_remake", "Preparar desde GGUF…" }, { "btn_no_ple", "Ejecutar sin n-gram" },
                { "btn_lp_enable", "Activar Páginas Grandes…" }, { "btn_lp_admin", "Reiniciar como Admin" },
                { "btn_lp_rerun", "Re-ejecutar configuración…" }, { "btn_lp_busy", "Aplicando…" },
                { "btn_lp_verify", "Verificar 2 MiB" },
                { "f_py_ok", "El entorno Python está listo." },
                { "f_tune_skip", "Opcional — puedes usar la tabla incluida de 80 filas." },
                { "f_model_pick", "Elige un pack listo o prepara un GGUF original." },
                { "f_model_ple", "Elige un GGUF n-gram / PLE o marca «Ejecutar sin n-gram»." },
                { "f_done", "Listo — ve a Ajustes para iniciar el servidor." },
                { "f_step", "Paso {0} de 4  ·  guardado automáticamente" }
            };

            all["zh"] = new Dictionary<string, string>
            {
                { "banner_caps", "首次运行检查  ·  已完成 {0}/4" },
                { "banner_title", "准备在本地运行。" },
                { "t0", "Python 环境" }, { "t1", "rocBLAS 调优" }, { "t2", "模型" }, { "t3", "大页内存" },
                { "h0", "01 · Python 运行环境" },
                { "h1", "02 · rocBLAS 预填充调优" },
                { "h2", "03 · 选择或准备模型" },
                { "h3", "04 · Windows 2 MiB 大页内存" },
                { "d0", "独立的 Python 环境，用于模型打包、分词器与服务启动。" },
                { "d1", "为当前 GPU 校准 RDNA2 GEMM 内核，或使用内置 80 行表。" },
                { "d2", "加载已有 Strata 模型包，或从原始 GGUF 拆分转换。" },
                { "d3", "减少混合解码时 MoE 专家内存池的 TLB 未命中。" },
                { "w_ready", "就绪" }, { "w_needed", "需要" }, { "w_setting_up", "配置中" },
                { "w_tuned", "已调优" }, { "w_tuning", "调优中" }, { "w_optional", "可选" },
                { "w_unavailable", "不可用" }, { "w_preparing", "准备中" }, { "w_incomplete", "不完整" },
                { "w_active", "已启用" }, { "w_applied", "已应用" }, { "w_applying", "应用中" },
                { "w_signout", "需注销" }, { "w_checking", "检测中" }, { "w_model_needed", "需要模型" },
                { "btn_back", "← 上一步" }, { "btn_skip", "跳过到设置" },
                { "btn_next", "继续 →" }, { "btn_finish", "进入设置 →" },
                { "btn_dl_py", "下载便携版 Python (~11 MB)" }, { "btn_dl_py_busy", "正在下载 Python…" },
                { "btn_venv_setup", "创建 .venv" }, { "btn_venv_rebuild", "重建 .venv" }, { "btn_venv_busy", "正在配置 .venv…" },
                { "btn_verify", "重新验证" }, { "btn_browse_py", "浏览 python.exe…" }, { "btn_auto", "自动检测" },
                { "btn_tune", "运行 rocBLAS 调优 (~45秒)" }, { "btn_tune_rerun", "重新调优 (~45秒)" },
                { "btn_tune_retry", "重试调优 (~45秒)" }, { "btn_tune_busy", "校准中…" },
                { "btn_folder", "选择文件夹…" }, { "btn_check", "检查" }, { "btn_browse", "浏览…" },
                { "btn_remake", "从原始 GGUF 准备…" }, { "btn_no_ple", "不使用 n-gram" },
                { "btn_lp_enable", "启用大页内存 (管理员)…" }, { "btn_lp_admin", "以管理员重启" },
                { "btn_lp_rerun", "重新运行大页设置…" }, { "btn_lp_busy", "应用中…" },
                { "btn_lp_verify", "验证 2 MiB 分配" },
                { "f_py_ok", "Python 运行环境已就绪。" },
                { "f_tune_skip", "可选 — 可跳过并使用内置 80 行表。" },
                { "f_model_pick", "请选择已准备的模型包或从 GGUF 转换。" },
                { "f_model_ple", "请选择 n-gram / PLE GGUF 或勾选「不使用 n-gram」。" },
                { "f_done", "检查完成 — 前往设置页启动。" },
                { "f_step", "第 {0}/4 步  ·  已自动保存" }
            };

            all["ja"] = new Dictionary<string, string>
            {
                { "banner_caps", "初回プリフライト  ·  {0}/4 完了" },
                { "banner_title", "ローカル実行の準備。" },
                { "t0", "Python 環境" }, { "t1", "rocBLAS 調整" }, { "t2", "モデル" }, { "t3", "ラージページ" },
                { "h0", "01 · Python ランタイム" },
                { "h1", "02 · rocBLAS プリフィル調整" },
                { "h2", "03 · モデルの選択または作成" },
                { "h3", "04 · Windows 2 MiB ラージページ" },
                { "d0", "パック作成・トークナイザ・サーバー用の分離 Python 環境。" },
                { "d1", "GPU 向けに RDNA2 GEMM を調整、または内蔵テーブルを使用。" },
                { "d2", "既存の Strata パックを読み込むか、GGUF から変換します。" },
                { "d3", "MoE エキスパート RAM アリーナの TLB ミスを削減します。" },
                { "w_ready", "準備完了" }, { "w_needed", "必須" }, { "w_setting_up", "設定中" },
                { "w_tuned", "調整済" }, { "w_tuning", "調整中" }, { "w_optional", "任意" },
                { "w_unavailable", "利用不可" }, { "w_preparing", "準備中" }, { "w_incomplete", "未完了" },
                { "w_active", "有効" }, { "w_applied", "適用済" }, { "w_applying", "適用中" },
                { "w_signout", "再サインイン" }, { "w_checking", "確認中" }, { "w_model_needed", "モデル未設定" },
                { "btn_back", "← 戻る" }, { "btn_skip", "設定へスキップ" },
                { "btn_next", "次へ →" }, { "btn_finish", "設定画面へ →" },
                { "btn_dl_py", "Python を取得 (~11 MB)" }, { "btn_dl_py_busy", "ダウンロード中…" },
                { "btn_venv_setup", ".venv を作成" }, { "btn_venv_rebuild", ".venv を再作成" }, { "btn_venv_busy", ".venv 作成中…" },
                { "btn_verify", "再確認" }, { "btn_browse_py", "python.exe を参照…" }, { "btn_auto", "自動検出" },
                { "btn_tune", "rocBLAS 調整を実行 (~45秒)" }, { "btn_tune_rerun", "再調整 (~45秒)" },
                { "btn_tune_retry", "再試行 (~45秒)" }, { "btn_tune_busy", "調整中…" },
                { "btn_folder", "フォルダ選択…" }, { "btn_check", "確認" }, { "btn_browse", "参照…" },
                { "btn_remake", "GGUF から作成…" }, { "btn_no_ple", "n-gram なしで実行" },
                { "btn_lp_enable", "ラージページを有効化…" }, { "btn_lp_admin", "管理者として再起動" },
                { "btn_lp_rerun", "再設定…" }, { "btn_lp_busy", "適用中…" },
                { "btn_lp_verify", "2 MiB 割当を確認" },
                { "f_py_ok", "Python ランタイムは準備完了です。" },
                { "f_tune_skip", "任意 — 内蔵の 80 行テーブルで続行できます。" },
                { "f_model_pick", "パックを選ぶか GGUF から準備してください。" },
                { "f_model_ple", "n-gram / PLE を選ぶか「n-gram なし」にチェック。" },
                { "f_done", "準備完了 — 設定画面から起動できます。" },
                { "f_step", "ステップ {0}/4  ·  自動保存済み" }
            };

            all["de"] = new Dictionary<string, string>
            {
                { "banner_caps", "ERSTSTART-CHECK  ·  {0} VON 4 BEREIT" },
                { "banner_title", "Bereit für den lokalen Start." },
                { "t0", "Python" }, { "t1", "rocBLAS" }, { "t2", "Modell" }, { "t3", "Large Pages" },
                { "h0", "01 · Python-Laufzeit" },
                { "h1", "02 · rocBLAS-Prefill-Tuning" },
                { "h2", "03 · Modell wählen oder erstellen" },
                { "h3", "04 · Windows 2 MiB Large Pages" },
                { "d0", "Isolierte Python-Umgebung für Pack-Vorbereitung, Tokenizer und Server." },
                { "d1", "RDNA2-GEMM-Kernel kalibrieren oder integrierte 80-Zeilen-Tabelle nutzen." },
                { "d2", "Vorhandenes Strata-Pack laden oder ein GGUF aufteilen." },
                { "d3", "Reduziert TLB-Misses im angehefteten RAM-Arena für MoE-Experten." },
                { "w_ready", "BEREIT" }, { "w_needed", "FEHLT" }, { "w_setting_up", "EINRICHTEN" },
                { "w_tuned", "GETUNT" }, { "w_tuning", "TUNING" }, { "w_optional", "OPTIONAL" },
                { "w_unavailable", "FEHLER" }, { "w_preparing", "ERSTELLEN" }, { "w_incomplete", "TEILWEISE" },
                { "w_active", "AKTIV" }, { "w_applied", "GESETZT" }, { "w_applying", "ANWENDEN" },
                { "w_signout", "ABMELDEN" }, { "w_checking", "PRÜFEN" }, { "w_model_needed", "MODELL FEHLT" },
                { "btn_back", "← Zurück" }, { "btn_skip", "Zum Setup" },
                { "btn_next", "Weiter →" }, { "btn_finish", "Zum Setup →" },
                { "btn_dl_py", "Python laden (~11 MB)" }, { "btn_dl_py_busy", "Lade Python…" },
                { "btn_venv_setup", ".venv erstellen" }, { "btn_venv_rebuild", ".venv neu bauen" }, { "btn_venv_busy", "Richte .venv ein…" },
                { "btn_verify", "Prüfen" }, { "btn_browse_py", "python.exe…" }, { "btn_auto", "Auto" },
                { "btn_tune", "rocBLAS-Tuning (~45s)" }, { "btn_tune_rerun", "Neu tunen (~45s)" },
                { "btn_tune_retry", "Erneut (~45s)" }, { "btn_tune_busy", "Kalibriere…" },
                { "btn_folder", "Ordner wählen…" }, { "btn_check", "Prüfen" }, { "btn_browse", "Wählen…" },
                { "btn_remake", "Aus GGUF erstellen…" }, { "btn_no_ple", "Ohne n-gram" },
                { "btn_lp_enable", "Large Pages aktivieren…" }, { "btn_lp_admin", "Als Admin neu starten" },
                { "btn_lp_rerun", "Erneut anwenden…" }, { "btn_lp_busy", "Wende an…" },
                { "btn_lp_verify", "2 MiB prüfen" },
                { "f_py_ok", "Python-Laufzeit ist bereit." },
                { "f_tune_skip", "Optional — integrierte 80-Zeilen-Tabelle bleibt aktiv." },
                { "f_model_pick", "Wähle ein Pack oder erstelle eines aus GGUF." },
                { "f_model_ple", "Wähle ein n-gram / PLE oder aktiviere „Ohne n-gram“." },
                { "f_done", "Prüfung abgeschlossen — weiter zum Setup." },
                { "f_step", "Schritt {0} von 4  ·  automatisch gespeichert" }
            };

            all["fr"] = new Dictionary<string, string>
            {
                { "banner_caps", "VÉRIFICATION  ·  {0} SUR 4 PRÊTS" },
                { "banner_title", "Prêt pour l'exécution locale." },
                { "t0", "Python" }, { "t1", "rocBLAS" }, { "t2", "Modèle" }, { "t3", "Large Pages" },
                { "h0", "01 · Environnement Python" },
                { "h1", "02 · Calibration rocBLAS" },
                { "h2", "03 · Sélectionner ou préparer le modèle" },
                { "h3", "04 · Windows 2 MiB Large Pages" },
                { "d0", "Environnement Python isolé pour les packs, le tokenizer et le serveur." },
                { "d1", "Calibre les noyaux GEMM RDNA2 ou garde la table intégrée." },
                { "d2", "Chargez un pack Strata ou convertissez un GGUF original." },
                { "d3", "Réduit les défauts TLB sur l'arène RAM des experts MoE." },
                { "w_ready", "PRÊT" }, { "w_needed", "REQUIS" }, { "w_setting_up", "INSTALLATION" },
                { "w_tuned", "CALIBRÉ" }, { "w_tuning", "CALIBRATION" }, { "w_optional", "OPTIONNEL" },
                { "w_unavailable", "INDISP." }, { "w_preparing", "PRÉPARATION" }, { "w_incomplete", "INCOMPLET" },
                { "w_active", "ACTIF" }, { "w_applied", "APPLIQUÉ" }, { "w_applying", "APPLICATION" },
                { "w_signout", "RECONNEXION" }, { "w_checking", "CONTRÔLE" }, { "w_model_needed", "MODÈLE REQUIS" },
                { "btn_back", "← Retour" }, { "btn_skip", "Passer" },
                { "btn_next", "Continuer →" }, { "btn_finish", "Aller à Setup →" },
                { "btn_dl_py", "Télécharger Python (~11 Mo)" }, { "btn_dl_py_busy", "Téléchargement…" },
                { "btn_venv_setup", "Créer .venv" }, { "btn_venv_rebuild", "Recréer .venv" }, { "btn_venv_busy", "Création .venv…" },
                { "btn_verify", "Vérifier" }, { "btn_browse_py", "Parcourir python.exe…" }, { "btn_auto", "Auto" },
                { "btn_tune", "Lancer rocBLAS (~45s)" }, { "btn_tune_rerun", "Relancer (~45s)" },
                { "btn_tune_retry", "Réessayer (~45s)" }, { "btn_tune_busy", "Calibration…" },
                { "btn_folder", "Dossier…" }, { "btn_check", "Vérifier" }, { "btn_browse", "Choisir…" },
                { "btn_remake", "Préparer depuis GGUF…" }, { "btn_no_ple", "Sans n-gram" },
                { "btn_lp_enable", "Activer Large Pages…" }, { "btn_lp_admin", "Relancer en Admin" },
                { "btn_lp_rerun", "Ré-appliquer…" }, { "btn_lp_busy", "Application…" },
                { "btn_lp_verify", "Vérifier 2 MiB" },
                { "f_py_ok", "L'environnement Python est prêt." },
                { "f_tune_skip", "Optionnel — la table intégrée de 80 lignes est active." },
                { "f_model_pick", "Choisissez un pack prêt ou convertissez un GGUF." },
                { "f_model_ple", "Choisissez un n-gram / PLE ou cochez « Sans n-gram »." },
                { "f_done", "Prêt — allez dans Setup pour démarrer." },
                { "f_step", "Étape {0} sur 4  ·  sauvegarde auto" }
            };

            all["ru"] = new Dictionary<string, string>
            {
                { "banner_caps", "ПРОВЕРКА  ·  ГОТОВО {0} ИЗ 4" },
                { "banner_title", "Готово к локальному запуску." },
                { "t0", "Python" }, { "t1", "rocBLAS" }, { "t2", "Модель" }, { "t3", "Large Pages" },
                { "h0", "01 · Среда Python" },
                { "h1", "02 · Калибровка rocBLAS" },
                { "h2", "03 · Выбор или подготовка модели" },
                { "h3", "04 · Страницы 2 MiB (Large Pages)" },
                { "d0", "Изолированная среда Python для подготовки паков, токенизатора и сервера." },
                { "d1", "Калибровка ядер GEMM RDNA2 или встроенная таблица на 80 строк." },
                { "d2", "Выберите готовый пак Strata или разделите исходный GGUF." },
                { "d3", "Снижает промахи TLB в закреплённой RAM-арене экспертов MoE." },
                { "w_ready", "ГОТОВО" }, { "w_needed", "НУЖНО" }, { "w_setting_up", "НАСТРОЙКА" },
                { "w_tuned", "НАСТРОЕНО" }, { "w_tuning", "КАЛИБРОВКА" }, { "w_optional", "ОПЦИОН." },
                { "w_unavailable", "ОШИБКА" }, { "w_preparing", "ПОДГОТОВКА" }, { "w_incomplete", "НЕПОЛНО" },
                { "w_active", "АКТИВНО" }, { "w_applied", "ПРИМЕНЕНО" }, { "w_applying", "ПРИМЕНЕНИЕ" },
                { "w_signout", "ПЕРЕВХОД" }, { "w_checking", "ПРОВЕРКА" }, { "w_model_needed", "НУЖНА МОДЕЛЬ" },
                { "btn_back", "← Назад" }, { "btn_skip", "К настройкам" },
                { "btn_next", "Далее →" }, { "btn_finish", "К запуску →" },
                { "btn_dl_py", "Скачать Python (~11 МБ)" }, { "btn_dl_py_busy", "Загрузка Python…" },
                { "btn_venv_setup", "Создать .venv" }, { "btn_venv_rebuild", "Пересоздать .venv" }, { "btn_venv_busy", "Создание .venv…" },
                { "btn_verify", "Проверить" }, { "btn_browse_py", "Выбрать python.exe…" }, { "btn_auto", "Авто" },
                { "btn_tune", "Запустить rocBLAS (~45с)" }, { "btn_tune_rerun", "Повторить (~45с)" },
                { "btn_tune_retry", "Повторить (~45с)" }, { "btn_tune_busy", "Калибровка…" },
                { "btn_folder", "Выбрать папку…" }, { "btn_check", "Проверить" }, { "btn_browse", "Обзор…" },
                { "btn_remake", "Подготовить из GGUF…" }, { "btn_no_ple", "Без n-gram" },
                { "btn_lp_enable", "Включить Large Pages…" }, { "btn_lp_admin", "Перезапуск от Админа" },
                { "btn_lp_rerun", "Повторить…" }, { "btn_lp_busy", "Применение…" },
                { "btn_lp_verify", "Проверить 2 MiB" },
                { "f_py_ok", "Среда Python готова." },
                { "f_tune_skip", "Опционально — работает встроенная таблица на 80 строк." },
                { "f_model_pick", "Выберите готовый пак или подготовьте из GGUF." },
                { "f_model_ple", "Укажите n-gram / PLE или отметьте «Без n-gram»." },
                { "f_done", "Всё готово — перейдите к запуску." },
                { "f_step", "Шаг {0} из 4  ·  автосохранение" }
            };

            all["pt"] = new Dictionary<string, string>
            {
                { "banner_caps", "VERIFICAÇÃO INICIAL  ·  {0} DE 4 PRONTOS" },
                { "banner_title", "Pronto para rodar localmente." },
                { "t0", "Python" }, { "t1", "rocBLAS" }, { "t2", "Modelo" }, { "t3", "Large Pages" },
                { "h0", "01 · Ambiente Python" },
                { "h1", "02 · Calibração rocBLAS" },
                { "h2", "03 · Selecionar ou Preparar Modelo" },
                { "h3", "04 · Windows 2 MiB Large Pages" },
                { "d0", "Ambiente Python isolado para preparar packs, tokenizador e servidor." },
                { "d1", "Calibra kernels GEMM RDNA2 para sua GPU ou usa a tabela integrada." },
                { "d2", "Carregue um pack Strata pronto ou converta um GGUF original." },
                { "d3", "Reduz falhas TLB na arena de RAM fixada para especialistas MoE." },
                { "w_ready", "PRONTO" }, { "w_needed", "NECESSÁRIO" }, { "w_setting_up", "CONFIGURANDO" },
                { "w_tuned", "CALIBRADO" }, { "w_tuning", "CALIBRANDO" }, { "w_optional", "OPCIONAL" },
                { "w_unavailable", "INDISP." }, { "w_preparing", "PREPARANDO" }, { "w_incomplete", "INCOMPLETO" },
                { "w_active", "ATIVO" }, { "w_applied", "APLICADO" }, { "w_applying", "APLICANDO" },
                { "w_signout", "REINICIAR" }, { "w_checking", "VERIFICANDO" }, { "w_model_needed", "FALTA MODELO" },
                { "btn_back", "← Voltar" }, { "btn_skip", "Ir para Setup" },
                { "btn_next", "Continuar →" }, { "btn_finish", "Ir para Setup →" },
                { "btn_dl_py", "Baixar Python (~11 MB)" }, { "btn_dl_py_busy", "Baixando Python…" },
                { "btn_venv_setup", "Criar .venv" }, { "btn_venv_rebuild", "Recriar .venv" }, { "btn_venv_busy", "Criando .venv…" },
                { "btn_verify", "Verificar" }, { "btn_browse_py", "Procurar python.exe…" }, { "btn_auto", "Auto" },
                { "btn_tune", "Calibrar rocBLAS (~45s)" }, { "btn_tune_rerun", "Re-calibrar (~45s)" },
                { "btn_tune_retry", "Tentar de novo (~45s)" }, { "btn_tune_busy", "Calibrando…" },
                { "btn_folder", "Escolher pasta…" }, { "btn_check", "Checar" }, { "btn_browse", "Buscar…" },
                { "btn_remake", "Preparar do GGUF…" }, { "btn_no_ple", "Executar sem n-gram" },
                { "btn_lp_enable", "Ativar Large Pages…" }, { "btn_lp_admin", "Reiniciar como Admin" },
                { "btn_lp_rerun", "Re-aplicar…" }, { "btn_lp_busy", "Aplicando…" },
                { "btn_lp_verify", "Verificar 2 MiB" },
                { "f_py_ok", "Ambiente Python pronto." },
                { "f_tune_skip", "Opcional — usa a tabela integrada de 80 linhas." },
                { "f_model_pick", "Escolha um pack pronto ou converta um GGUF." },
                { "f_model_ple", "Escolha um n-gram / PLE ou marque «Executar sem n-gram»." },
                { "f_done", "Pronto — vá para Setup para iniciar." },
                { "f_step", "Passo {0} de 4  ·  salvo automaticamente" }
            };

            return all;
        }
    }
}
