using ImageRotator.Core;

namespace ImageRotator;

/// <summary>
/// Главное окно приложения. Собирает интерфейс (верхняя панель инструментов,
/// нижняя панель поворота, строка состояния и холст), обрабатывает команды
/// открытия/сохранения, поворота, отражения и обрезки, темы оформления,
/// горячие клавиши и справку (F1). Работа с изображением делегируется
/// классу <see cref="ImageDocument"/> из библиотеки ImageRotator.Core.
/// </summary>
internal sealed class MainForm : Form
{
    // ----- Элементы интерфейса -----

    private readonly ImageCanvas _canvas = new() { Dock = DockStyle.Fill };
    private readonly ToolStrip _toolbar = new();
    private readonly ToolStrip _bottomBar = new() { Dock = DockStyle.Bottom };
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _sizeLabel = new() { Text = "—" };
    private readonly ToolStripStatusLabel _angleLabel = new() { Text = "0°" };
    private readonly ToolStripStatusLabel _fileLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    private readonly TrackBar _angleSlider = new()
    {
        Minimum = -180, Maximum = 180, Value = 0,
        TickFrequency = 45, SmallChange = 1, LargeChange = 15,
        TickStyle = TickStyle.BottomRight, AutoSize = false,
        Width = 260, Height = 40,
    };

    private ToolStripButton _cropButton = null!;
    private ToolStripButton _gridButton = null!;
    private ToolStripButton _applyCropButton = null!;

    // ----- Модель и настройки -----

    /// <summary>Текущий редактируемый документ-изображение (логика — в Core).</summary>
    private readonly ImageDocument _doc = new();
    /// <summary>Пользовательские настройки (тема, фон, сетка).</summary>
    private readonly AppSettings _settings = AppSettings.Load();
    /// <summary>Флаг защиты от рекурсии «ползунок → SetAngle → ползунок».</summary>
    private bool _syncing;

    /// <summary>Документ «грязный», если применены операции или есть несохранённый предпросмотр поворота.</summary>
    private bool Dirty => _doc.IsModified || _angleSlider.Value != 0;

    /// <param name="initialFile">Путь к файлу из командной строки (может быть null).</param>
    public MainForm(string? initialFile)
    {
        Text = "Инструмент вращения изображения";
        Width = 1000;
        Height = 720;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;   // окно получает нажатия клавиш раньше дочерних элементов — нужно для горячих клавиш

        BuildToolbar();
        BuildBottomBar();
        BuildStatusBar();

        // Документ уведомляет окно об изменениях — обновляем холст, статус и доступность команд.
        _doc.Changed += (_, _) => OnDocumentChanged();
        _canvas.SelectionChanged += (_, _) => UpdateCommandStates();

        // Порядок добавления важен для стыковки (docking): холст заполняет центр,
        // строка состояния прижата к самому низу, а панель поворота встаёт над ней.
        Controls.Add(_canvas);
        Controls.Add(_bottomBar);
        Controls.Add(_status);
        Controls.Add(_toolbar);

        KeyDown += OnKeyDown;

        // Применяем сохранённые настройки.
        _gridButton.Checked = _settings.ShowGrid;
        ApplyTheme();
        ApplyCanvasColor();

        UpdateCommandStates();
        if (!string.IsNullOrWhiteSpace(initialFile))
            LoadImage(initialFile);
    }

    // ----- Построение интерфейса ----------------------------------------------

    private void BuildToolbar()
    {
        _toolbar.GripStyle = ToolStripGripStyle.Hidden;
        _toolbar.ImageScalingSize = new Size(20, 20);   // цвета/отрисовщик задаются в ApplyTheme()

        _toolbar.Items.Add(Btn("Открыть", "Открыть изображение  (Ctrl+O)", (_, _) => OpenDialog()));
        _toolbar.Items.Add(Btn("Сохранить", "Сохранить  (Ctrl+S)", (_, _) => Save()));
        _toolbar.Items.Add(Btn("Сохранить как", "Сохранить как…  (Ctrl+Shift+S)", (_, _) => SaveAs()));
        _toolbar.Items.Add(new ToolStripSeparator());

        _toolbar.Items.Add(Btn("Отразить ⇆", "Отразить по горизонтали", (_, _) => Flip(true)));
        _toolbar.Items.Add(Btn("Отразить ⇅", "Отразить по вертикали", (_, _) => Flip(false)));
        _toolbar.Items.Add(new ToolStripSeparator());

        _cropButton = new ToolStripButton("Обрезка") { CheckOnClick = true, ToolTipText = "Включить режим обрезки, затем выделить прямоугольник мышью" };
        _cropButton.CheckedChanged += (_, _) =>
        {
            // Обрезка работает по реальным пикселям — сначала «запекаем» отложенный поворот.
            if (_cropButton.Checked) CommitRotation();
            _canvas.CropMode = _cropButton.Checked;
            UpdateCommandStates();
        };
        _toolbar.Items.Add(_cropButton);

        _applyCropButton = (ToolStripButton)Btn("Применить обрезку", "Обрезать по выделению  (Enter)", (_, _) => ApplyCrop());
        _toolbar.Items.Add(_applyCropButton);
        _toolbar.Items.Add(new ToolStripSeparator());

        _gridButton = new ToolStripButton("Сетка") { CheckOnClick = true, ToolTipText = "Показать/скрыть сетку" };
        _gridButton.CheckedChanged += (_, _) =>
        {
            _canvas.ShowGrid = _gridButton.Checked;
            _settings.ShowGrid = _gridButton.Checked;
            _settings.Save();
        };
        _toolbar.Items.Add(_gridButton);
        _toolbar.Items.Add(new ToolStripSeparator());

        // Настройки оформления.
        _toolbar.Items.Add(Btn("Тема", "Переключить светлую/тёмную тему", (_, _) => ToggleTheme()));
        _toolbar.Items.Add(Btn("Фон", "Выбрать цвет фона холста", (_, _) => ChooseCanvasColor()));
        _toolbar.Items.Add(new ToolStripSeparator());

        _toolbar.Items.Add(Btn("Справка", "Справка по управлению  (F1)", (_, _) => ShowHelp()));
    }

    private void BuildBottomBar()
    {
        _bottomBar.GripStyle = ToolStripGripStyle.Hidden;

        _bottomBar.Items.Add(Btn("⟲ 90°", "Повернуть влево на 90°", (_, _) => RotateBy(-90)));
        _bottomBar.Items.Add(Btn("⟳ 90°", "Повернуть вправо на 90°", (_, _) => RotateBy(90)));
        _bottomBar.Items.Add(Btn("180°", "Повернуть на 180°", (_, _) => RotateBy(180)));
        _bottomBar.Items.Add(new ToolStripSeparator());

        _bottomBar.Items.Add(new ToolStripLabel("Свободный поворот:"));
        // Перетаскивание ползунка задаёт угол; _syncing отсекает программные изменения.
        _angleSlider.ValueChanged += (_, _) => { if (!_syncing) SetAngle(_angleSlider.Value); };
        _bottomBar.Items.Add(new ToolStripControlHost(_angleSlider));
    }

    private static ToolStripItem Btn(string text, string tip, EventHandler onClick)
    {
        var b = new ToolStripButton(text)
        {
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ToolTipText = tip,
            AutoToolTip = false,
        };
        b.Click += onClick;
        return b;
    }

    private void BuildStatusBar()
    {
        _status.Items.Add(new ToolStripStatusLabel("Размер:"));
        _status.Items.Add(_sizeLabel);
        _status.Items.Add(new ToolStripStatusLabel("Угол:"));
        _status.Items.Add(_angleLabel);
        _status.Items.Add(_fileLabel);
    }

    // ----- Тема и настройки ----------------------------------------------------

    /// <summary>Переключает тему, сохраняет настройку и применяет оформление.</summary>
    private void ToggleTheme()
    {
        _settings.Theme = _settings.Theme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
        _settings.Save();
        ApplyTheme();
    }

    /// <summary>Применяет цвета текущей темы к окну и панелям.</summary>
    private void ApplyTheme()
    {
        bool dark = _settings.Theme == AppTheme.Dark;
        Color bg = dark ? Color.FromArgb(45, 45, 48) : SystemColors.Control;
        Color fg = dark ? Color.Gainsboro : SystemColors.ControlText;

        BackColor = bg;
        ForeColor = fg;

        // Для тёмной темы системный отрисовщик не закрашивает фон панелей —
        // подставляем профессиональный отрисовщик с тёмной палитрой.
        // Один экземпляр на все панели, чтобы выглядели одинаково.
        ToolStripRenderer renderer = dark
            ? new ToolStripProfessionalRenderer(new DarkColorTable())
            : new ToolStripProfessionalRenderer();
        foreach (var strip in new ToolStrip[] { _toolbar, _bottomBar, _status })
        {
            strip.Renderer = renderer;
            strip.BackColor = bg;
            strip.ForeColor = fg;
        }
    }

    /// <summary>Открывает диалог выбора цвета фона холста и сохраняет выбор.</summary>
    private void ChooseCanvasColor()
    {
        using var dlg = new ColorDialog { Color = _canvas.BackColor };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _settings.CanvasColor = ColorTranslator.ToHtml(dlg.Color);
        _settings.Save();
        ApplyCanvasColor();
    }

    /// <summary>Применяет сохранённый цвет фона к холсту.</summary>
    private void ApplyCanvasColor()
    {
        try { _canvas.BackColor = ColorTranslator.FromHtml(_settings.CanvasColor); }
        catch { _canvas.BackColor = Color.FromArgb(60, 60, 63); }
        _canvas.Invalidate();
    }

    // ----- Работа с файлами ---------------------------------------------------

    private void OpenDialog()
    {
        if (!ConfirmDiscard()) return;
        using var dlg = new OpenFileDialog
        {
            Title = "Открыть изображение",
            Filter = "Изображения|*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp;*.gif;*.heif;*.heic|Все файлы|*.*",
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            LoadImage(dlg.FileName);
    }

    private void LoadImage(string path)
    {
        try
        {
            _doc.Load(path);    // вся логика загрузки — в Core
            ResetAngle();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"Не удалось открыть файл.\n\n{ex.Message}\n\n" +
                "Примечание: для HEIF/HEIC нужны установленные в системе кодеки HEVC/HEIF.",
                "Ошибка открытия", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Save()
    {
        if (!_doc.HasImage) return;
        if (_doc.Path is null) { SaveAs(); return; }
        CommitRotation();          // «запекаем» отложенный угол в пиксели перед записью
        try { _doc.Save(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Не удалось сохранить.\n\n{ex.Message}", "Сохранение",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveAs()
    {
        if (!_doc.HasImage) return;
        using var dlg = new SaveFileDialog
        {
            Title = "Сохранить изображение как",
            Filter = "PNG|*.png|JPEG|*.jpg|TIFF|*.tiff|BMP|*.bmp|GIF|*.gif",
            FileName = _doc.Path is null ? "image" : Path.GetFileNameWithoutExtension(_doc.Path),
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        CommitRotation();
        try { _doc.SaveAs(dlg.FileName); }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Не удалось сохранить.\n\n{ex.Message}", "Сохранить как",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ----- Поворот (неразрушающий до сохранения) ------------------------------

    /// <summary>Изменяет отложенный угол на <paramref name="delta"/> градусов. Вызывается кнопками ±90°/180°.</summary>
    private void RotateBy(int delta)
    {
        if (!_doc.HasImage) return;
        SetAngle(ImageOps.WrapAngle(_angleSlider.Value + delta));
    }

    /// <summary>Устанавливает отложенный угол и синхронизирует ползунок, метку и предпросмотр.</summary>
    private void SetAngle(int value)
    {
        value = ImageOps.WrapAngle(value);
        _syncing = true;
        _angleSlider.Value = value;
        _syncing = false;
        _canvas.PreviewAngle = value;
        _angleLabel.Text = $"{value}°";
        UpdateStatus();
    }

    /// <summary>Сбрасывает угол в 0° (ползунок, метку и предпросмотр), не трогая пиксели.</summary>
    private void ResetAngle()
    {
        _syncing = true;
        _angleSlider.Value = 0;
        _syncing = false;
        _canvas.PreviewAngle = 0;
        _angleLabel.Text = "0°";
    }

    /// <summary>«Запекает» отложенный угол в растр через операцию документа и сбрасывает угол в 0°.</summary>
    private void CommitRotation()
    {
        if (!_doc.HasImage) return;
        int angle = _angleSlider.Value;
        if (angle != 0)
        {
            // Кратные 90° — без потерь; иначе бикубическая интерполяция.
            IImageOperation op = angle % 90 == 0
                ? new QuarterRotateOperation(angle / 90)
                : new FreeRotateOperation(angle, Color.Transparent);
            _doc.Apply(op);
        }
        ResetAngle();
    }

    // ----- Прочие операции редактирования -------------------------------------

    private void Flip(bool horizontal)
    {
        if (!_doc.HasImage) return;
        _doc.Apply(new FlipOperation(horizontal));
    }

    private void ApplyCrop()
    {
        if (!_doc.HasImage || !_canvas.HasSelection) return;
        _doc.Apply(new CropOperation(_canvas.SelectionImage));
        _cropButton.Checked = false;   // выходим из режима обрезки
    }

    // ----- Реакция на изменения документа -------------------------------------

    /// <summary>Документ изменился — обновляем холст, доступность команд и строку состояния.</summary>
    private void OnDocumentChanged()
    {
        _canvas.Image = _doc.Image;
        UpdateCommandStates();
        UpdateStatus();
    }

    // ----- Состояние и строка состояния ---------------------------------------

    private void UpdateStatus()
    {
        _sizeLabel.Text = _doc.Image is null ? "—" : $"{_doc.Image.Width} × {_doc.Image.Height} px";
        string name = _doc.Path is null ? "(без имени)" : Path.GetFileName(_doc.Path);
        _fileLabel.Text = (Dirty ? "● " : "") + name;
        Text = $"Инструмент вращения изображения — {name}{(Dirty ? " *" : "")}";
    }

    private void UpdateCommandStates()
    {
        bool has = _doc.HasImage;
        foreach (ToolStripItem item in _toolbar.Items)
            if (item is ToolStripButton b && b != _cropButton)
                b.Enabled = has || !RequiresImage(b);
        foreach (ToolStripItem item in _bottomBar.Items)
            if (item is ToolStripButton b)
                b.Enabled = has;
        _applyCropButton.Enabled = has && _canvas.HasSelection;
        _cropButton.Enabled = has;
        _angleSlider.Enabled = has;
    }

    /// <summary>Команды, которым не нужно открытое изображение (тема, фон, справка), остаются активными.</summary>
    private static bool RequiresImage(ToolStripButton b) =>
        b.Text is not ("Тема" or "Фон" or "Справка" or "Открыть");

    // ----- Горячие клавиши и справка ------------------------------------------

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.O) { OpenDialog(); e.Handled = true; }                       // Ctrl+O — открыть
        else if (e.Control && e.Shift && e.KeyCode == Keys.S) { SaveAs(); e.Handled = true; }           // Ctrl+Shift+S — сохранить как
        else if (e.Control && e.KeyCode == Keys.S) { Save(); e.Handled = true; }                        // Ctrl+S — сохранить
        else if (e.KeyCode == Keys.G) { _gridButton.Checked = !_gridButton.Checked; e.Handled = true; } // G — сетка
        else if (e.KeyCode == Keys.F1) { ShowHelp(); e.Handled = true; }                                // F1 — справка
        else if (e.KeyCode == Keys.Enter && _canvas.HasSelection) { ApplyCrop(); e.Handled = true; }    // Enter — применить обрезку
        else if (e.KeyCode == Keys.Escape) { _canvas.ClearSelection(); _cropButton.Checked = false; e.Handled = true; } // Esc — отмена выделения
    }

    /// <summary>Показывает модальное окно справки.</summary>
    private void ShowHelp()
    {
        using var help = new HelpForm();
        help.ShowDialog(this);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!ConfirmDiscard()) { e.Cancel = true; return; }
        _settings.Save();   // сохраняем настройки при выходе
        base.OnFormClosing(e);
    }

    private bool ConfirmDiscard()
    {
        if (!Dirty) return true;
        var r = MessageBox.Show(this, "Отменить несохранённые изменения?", "Инструмент вращения изображения",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        return r == DialogResult.Yes;
    }
}
