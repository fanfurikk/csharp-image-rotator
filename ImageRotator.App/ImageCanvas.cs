using System.Drawing.Drawing2D;

namespace ImageRotator;

/// <summary>
/// Холст для отображения изображения. Масштабирует картинку «по размеру окна» и
/// центрирует её, рисует необязательную сетку, показывает «живой» предпросмотр
/// свободного поворота и позволяет мышью выделять прямоугольник для обрезки.
/// Все координаты выделения, которые он отдаёт наружу, заданы в ПИКСЕЛЯХ изображения.
/// </summary>
internal sealed class ImageCanvas : Control
{
    private Image? _image;
    private float _previewAngle;          // угол предпросмотра поворота (ещё не «запечён» в пиксели), градусы
    private bool _showGrid;
    private bool _cropMode;

    // Состояние перетаскивания при обрезке (в координатах элемента/экрана во время перетаскивания).
    private bool _dragging;
    private Point _dragStart;
    private Point _dragEnd;
    private Rectangle _selectionImage = Rectangle.Empty; // зафиксированное выделение в координатах изображения

    public ImageCanvas()
    {
        DoubleBuffered = true;            // двойная буферизация — без мерцания при перерисовке
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Color.FromArgb(60, 60, 63);
    }

    /// <summary>Возникает при любом изменении выделения обрезки (в т.ч. при его сбросе).</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Отображаемое изображение. При установке сбрасывает выделение и перерисовывает холст.</summary>
    public Image? Image
    {
        get => _image;
        set { _image = value; ClearSelection(); Invalidate(); }
    }

    /// <summary>Угол предпросмотра поворота в градусах (не меняет пиксели).</summary>
    public float PreviewAngle
    {
        get => _previewAngle;
        set { _previewAngle = value; Invalidate(); }
    }

    /// <summary>Показывать ли сетку выравнивания поверх изображения.</summary>
    public bool ShowGrid
    {
        get => _showGrid;
        set { _showGrid = value; Invalidate(); }
    }

    /// <summary>Режим обрезки: при включении курсор становится «крестиком», при выключении выделение сбрасывается.</summary>
    public bool CropMode
    {
        get => _cropMode;
        set
        {
            _cropMode = value;
            Cursor = value ? Cursors.Cross : Cursors.Default;
            if (!value) ClearSelection();
            Invalidate();
        }
    }

    /// <summary>Текущее выделение обрезки в пикселях изображения или <see cref="Rectangle.Empty"/>.</summary>
    public Rectangle SelectionImage => _selectionImage;

    /// <summary>Есть ли непустое выделение обрезки.</summary>
    public bool HasSelection => _selectionImage.Width > 0 && _selectionImage.Height > 0;

    /// <summary>Сбрасывает выделение обрезки и уведомляет подписчиков (если оно было).</summary>
    public void ClearSelection()
    {
        _dragging = false;
        if (!_selectionImage.IsEmpty)
        {
            _selectionImage = Rectangle.Empty;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
        Invalidate();
    }

    // ----- Преобразование координат -------------------------------------------

    /// <summary>Вычисляет прямоугольник (в координатах элемента), куда вписывается изображение,
    /// и коэффициент масштаба. Учитывает габаритный прямоугольник повёрнутого предпросмотра,
    /// чтобы повёрнутая картинка целиком помещалась в окно.</summary>
    private (RectangleF dest, float scale, SizeF rotatedSize) GetLayout()
    {
        if (_image is null) return (RectangleF.Empty, 1f, SizeF.Empty);

        // При предпросмотре поворота вписываем габаритный прямоугольник повёрнутого
        // изображения, чтобы оно не обрезалось краями холста.
        double rad = _previewAngle * Math.PI / 180.0;
        double cos = Math.Abs(Math.Cos(rad));
        double sin = Math.Abs(Math.Sin(rad));
        float rw = (float)(_image.Width * cos + _image.Height * sin);
        float rh = (float)(_image.Width * sin + _image.Height * cos);

        float pad = 12f;                                  // поля вокруг изображения
        float availW = Math.Max(1, Width - 2 * pad);
        float availH = Math.Max(1, Height - 2 * pad);
        float scale = Math.Min(availW / rw, availH / rh); // масштаб «вписать целиком» с сохранением пропорций

        float drawW = rw * scale;
        float drawH = rh * scale;
        float x = (Width - drawW) / 2f;                   // центрируем по горизонтали
        float y = (Height - drawH) / 2f;                  // и по вертикали
        return (new RectangleF(x, y, drawW, drawH), scale, new SizeF(rw, rh));
    }

    /// <summary>Переводит точку из координат элемента в координаты пикселей изображения.</summary>
    private PointF ControlToImage(Point p)
    {
        var (dest, scale, _) = GetLayout();
        if (_image is null || scale <= 0) return PointF.Empty;
        float ix = (p.X - dest.X) / scale;
        float iy = (p.Y - dest.Y) / scale;
        return new PointF(ix, iy);
    }

    // ----- Отрисовка ----------------------------------------------------------

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(BackColor);
        if (_image is null)
        {
            // Подсказка на пустом холсте.
            TextRenderer.DrawText(g, "Откройте изображение  (Ctrl+O)", Font, ClientRectangle,
                Color.Gainsboro, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var (dest, scale, rotatedSize) = GetLayout();
        // Качественные режимы интерполяции/сглаживания для чёткого предпросмотра.
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.HighQuality;

        if (Math.Abs(_previewAngle) > 0.001f)
        {
            // Рисуем изображение, повёрнутое вокруг центра прямоугольника назначения.
            var state = g.Save();
            g.TranslateTransform(dest.X + dest.Width / 2f, dest.Y + dest.Height / 2f); // переносим начало координат в центр
            g.RotateTransform(_previewAngle);                                          // поворачиваем систему координат
            float dw = _image.Width * scale;
            float dh = _image.Height * scale;
            g.DrawImage(_image, -dw / 2f, -dh / 2f, dw, dh);                           // и рисуем картинку по центру
            g.Restore(state);
        }
        else
        {
            g.DrawImage(_image, dest);   // без поворота — просто вписываем
        }

        if (_showGrid) DrawGrid(g, dest);
        DrawSelection(g);
    }

    /// <summary>Рисует сетку 8×8 и рамку по границе изображения.</summary>
    private static void DrawGrid(Graphics g, RectangleF dest)
    {
        const int divisions = 8;
        using var pen = new Pen(Color.FromArgb(110, Color.White)) { DashStyle = DashStyle.Dash };
        for (int i = 1; i < divisions; i++)
        {
            float x = dest.X + dest.Width * i / divisions;
            g.DrawLine(pen, x, dest.Y, x, dest.Bottom);     // вертикальные линии
            float y = dest.Y + dest.Height * i / divisions;
            g.DrawLine(pen, dest.X, y, dest.Right, y);       // горизонтальные линии
        }
        using var border = new Pen(Color.FromArgb(160, Color.White));
        g.DrawRectangle(border, dest.X, dest.Y, dest.Width, dest.Height);
    }

    /// <summary>Рисует прямоугольник выделения обрезки (во время перетаскивания или зафиксированный).</summary>
    private void DrawSelection(Graphics g)
    {
        Rectangle? screenRect = null;
        if (_dragging)
            screenRect = NormalizedRect(_dragStart, _dragEnd);   // прямо во время перетаскивания
        else if (HasSelection)
            screenRect = ImageRectToControl(_selectionImage);    // зафиксированное выделение

        if (screenRect is not { } r || r.Width == 0 || r.Height == 0) return;

        using var fill = new SolidBrush(Color.FromArgb(40, Color.DeepSkyBlue));
        using var pen = new Pen(Color.DeepSkyBlue, 1.5f) { DashStyle = DashStyle.Dash };
        g.FillRectangle(fill, r);
        g.DrawRectangle(pen, r);
    }

    /// <summary>Переводит прямоугольник из координат изображения в координаты элемента.</summary>
    private Rectangle ImageRectToControl(Rectangle imgRect)
    {
        var (dest, scale, _) = GetLayout();
        return new Rectangle(
            (int)(dest.X + imgRect.X * scale),
            (int)(dest.Y + imgRect.Y * scale),
            (int)(imgRect.Width * scale),
            (int)(imgRect.Height * scale));
    }

    /// <summary>Строит нормализованный (с неотрицательными размерами) прямоугольник по двум углам.</summary>
    private static Rectangle NormalizedRect(Point a, Point b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    // ----- Мышь (выделение обрезки) -------------------------------------------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!_cropMode || _image is null || e.Button != MouseButtons.Left) return;
        _dragging = true;                 // начинаем выделение
        _dragStart = _dragEnd = e.Location;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging) return;
        _dragEnd = e.Location;            // тянем второй угол прямоугольника
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_dragging) return;
        _dragging = false;

        // Переводим оба угла из координат элемента в пиксели изображения и строим прямоугольник.
        var p0 = ControlToImage(_dragStart);
        var p1 = ControlToImage(_dragEnd);
        var rect = Rectangle.FromLTRB(
            (int)Math.Round(Math.Min(p0.X, p1.X)),
            (int)Math.Round(Math.Min(p0.Y, p1.Y)),
            (int)Math.Round(Math.Max(p0.X, p1.X)),
            (int)Math.Round(Math.Max(p0.Y, p1.Y)));
        // Ограничиваем выделение границами изображения.
        rect = Rectangle.Intersect(rect, new Rectangle(0, 0, _image!.Width, _image.Height));

        // Слишком маленькое выделение считаем случайным щелчком и сбрасываем.
        _selectionImage = rect.Width >= 2 && rect.Height >= 2 ? rect : Rectangle.Empty;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }
}
