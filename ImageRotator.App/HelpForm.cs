namespace ImageRotator;

/// <summary>
/// Окно справки (вызывается клавишей F1). Аккуратно оформлено: цветная «шапка»,
/// разделы с заголовками и выровненные таблицы горячих клавиш и параметров
/// командной строки. Содержимое собирается в <see cref="RichTextBox"/> с
/// форматированием (шрифты/цвета).
/// </summary>
internal sealed class HelpForm : Form
{
    private static readonly Color Accent = Color.FromArgb(45, 108, 223);
    private static readonly Color Ink = Color.FromArgb(40, 40, 44);
    private static readonly Color Muted = Color.FromArgb(110, 110, 120);

    private readonly Font _heading = new("Segoe UI Semibold", 11.5f, FontStyle.Bold);
    private readonly Font _body = new("Segoe UI", 9.75f);
    private readonly Font _mono = new("Consolas", 9.75f);

    private RichTextBox _rtb = null!;

    public HelpForm()
    {
        Text = "Справка по управлению и командной строке";
        ClientSize = new Size(620, 560);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        BackColor = Color.White;

        // Порядок важен для стыковки: сначала нижняя панель (Bottom), затем тело
        // (Fill) — добавляется последним, чтобы занять остаток без перекрытия.
        BuildFooter();
        BuildBody();
        FillContent();   // _rtb уже создан в BuildBody()
    }

    // ----- Разметка -----------------------------------------------------------

    private void BuildBody()
    {
        // Внешняя панель с отступами, чтобы текст не прилипал к краям.
        var pad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 8), BackColor = Color.White };
        _rtb = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ScrollBars = RichTextBoxScrollBars.Vertical,
        };
        pad.Controls.Add(_rtb);
        Controls.Add(pad);
    }

    private void BuildFooter()
    {
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.White };
        var close = new Button
        {
            Text = "Закрыть",
            Size = new Size(110, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Accent,
            ForeColor = Color.White,
            Anchor = AnchorStyles.Right,
        };
        close.FlatAppearance.BorderSize = 0;
        close.Location = new Point(ClientSize.Width - close.Width - 18, 11);
        close.Click += (_, _) => Close();
        footer.Controls.Add(close);
        Controls.Add(footer);
        AcceptButton = close;
        CancelButton = close;
    }

    // ----- Наполнение справки -------------------------------------------------

    private void FillContent()
    {
        Section("Управление");
        Bullet("Верхняя панель — открыть, сохранить, отражение, обрезка, сетка, тема, фон, справка.");
        Bullet("Нижняя панель — поворот −90° / +90° / 180° и ползунок свободного поворота (−180°…+180°). Кнопки также двигают ползунок.");
        Bullet("Поворот неразрушающий: угол виден в строке состояния и в предпросмотре, а «запекается» в пиксели при сохранении.");
        Bullet("Обрезка: включите «Обрезка», выделите мышью прямоугольник и нажмите Enter.");

        Section("Горячие клавиши");
        KeyRow("Ctrl+O", "Открыть изображение");
        KeyRow("Ctrl+S", "Сохранить");
        KeyRow("Ctrl+Shift+S", "Сохранить как…");
        KeyRow("G", "Показать / скрыть сетку");
        KeyRow("Enter", "Применить обрезку (если есть выделение)");
        KeyRow("Esc", "Отменить выделение / выйти из обрезки");
        KeyRow("F1", "Эта справка");

        Section("Командная строка");
        Mono("ImageRotator.exe [<файл>] [параметры]");
        Gap();
        KeyRow("<файл>", "Открыть изображение");
        KeyRow("--rotate, -r <град>", "Повернуть (кратные 90° — без потерь)");
        KeyRow("--flip, -f h|v", "Отразить: h — гориз., v — верт.");
        KeyRow("--out, -o <файл>", "Сохранить и выйти (пакетный режим)");
        KeyRow("--help, -h, /?", "Показать справку");
        Gap();
        Note("Пример:  ImageRotator.exe photo.jpg -r 90 -f h -o out.jpg");

        _rtb.SelectionStart = 0;
        _rtb.ScrollToCaret();
    }

    // ----- Помощники форматирования -------------------------------------------

    /// <summary>Заголовок раздела (отступ сверху, акцентный цвет).</summary>
    private void Section(string text)
    {
        if (_rtb.TextLength > 0) _rtb.AppendText("\n");
        Append(text + "\n", _heading, Accent);
    }

    /// <summary>Пункт списка с маркером.</summary>
    private void Bullet(string text) => Append("   •  " + text + "\n", _body, Ink);

    /// <summary>Строка таблицы «клавиша/параметр → описание» с выравниванием.</summary>
    private void KeyRow(string key, string description)
    {
        Append("   " + key.PadRight(22), _mono, Accent);
        Append(description + "\n", _body, Ink);
    }

    /// <summary>Моноширинная строка (команда/пример).</summary>
    private void Mono(string text) => Append("   " + text + "\n", _mono, Ink);

    /// <summary>Приглушённое примечание.</summary>
    private void Note(string text) => Append("   " + text + "\n", _mono, Muted);

    /// <summary>Пустая строка-разделитель.</summary>
    private void Gap() => _rtb.AppendText("\n");

    private void Append(string text, Font font, Color color)
    {
        _rtb.SelectionStart = _rtb.TextLength;
        _rtb.SelectionLength = 0;
        _rtb.SelectionFont = font;
        _rtb.SelectionColor = color;
        _rtb.AppendText(text);
    }
}
