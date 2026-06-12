namespace ImageRotator;

/// <summary>
/// Цветовая таблица для тёмной темы панелей инструментов и строки состояния.
/// Системный отрисовщик ToolStrip игнорирует заданный фон, поэтому для тёмной темы
/// используется профессиональный отрисовщик с этой таблицей.
/// </summary>
internal sealed class DarkColorTable : ProfessionalColorTable
{
    private static readonly Color Bg = Color.FromArgb(45, 45, 48);
    private static readonly Color Hover = Color.FromArgb(62, 62, 66);
    private static readonly Color Checked = Color.FromArgb(80, 80, 86);
    private static readonly Color Border = Color.FromArgb(70, 70, 74);

    public DarkColorTable() => UseSystemColors = false;

    // Фон панелей.
    public override Color ToolStripGradientBegin => Bg;
    public override Color ToolStripGradientMiddle => Bg;
    public override Color ToolStripGradientEnd => Bg;
    public override Color ToolStripBorder => Border;
    public override Color ToolStripContentPanelGradientBegin => Bg;
    public override Color ToolStripContentPanelGradientEnd => Bg;
    public override Color ToolStripPanelGradientBegin => Bg;
    public override Color ToolStripPanelGradientEnd => Bg;

    // Строка состояния.
    public override Color StatusStripGradientBegin => Bg;
    public override Color StatusStripGradientEnd => Bg;

    // Наведение на кнопку.
    public override Color ButtonSelectedGradientBegin => Hover;
    public override Color ButtonSelectedGradientMiddle => Hover;
    public override Color ButtonSelectedGradientEnd => Hover;
    public override Color ButtonSelectedHighlight => Hover;
    public override Color ButtonSelectedBorder => Border;

    // Нажатая кнопка.
    public override Color ButtonPressedGradientBegin => Checked;
    public override Color ButtonPressedGradientMiddle => Checked;
    public override Color ButtonPressedGradientEnd => Checked;

    // Включённая кнопка-переключатель (Обрезка/Сетка).
    public override Color ButtonCheckedGradientBegin => Checked;
    public override Color ButtonCheckedGradientMiddle => Checked;
    public override Color ButtonCheckedGradientEnd => Checked;

    // Разделители.
    public override Color SeparatorDark => Border;
    public override Color SeparatorLight => Bg;
}
