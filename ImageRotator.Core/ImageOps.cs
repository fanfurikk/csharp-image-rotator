using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ImageRotator.Core;

/// <summary>
/// Набор «чистых» операций над изображением. Каждый метод возвращает НОВЫЙ растр и
/// никогда не изменяет исходный — освобождение объектов остаётся за вызывающим кодом.
/// Зависит только от System.Drawing, поэтому пригоден для повторного использования
/// в Console/WinForms/WPF и т.п.
/// </summary>
public static class ImageOps
{
    /// <summary>Поворот на произвольный угол (в градусах, по часовой стрелке) с расширением
    /// холста так, чтобы ничего не обрезалось. Открывшиеся углы заполняются цветом
    /// <paramref name="background"/> (прозрачным или белым для форматов без альфа-канала).</summary>
    public static Bitmap Rotate(Image src, float angleDeg, Color background)
    {
        // Габариты повёрнутого изображения через проекции сторон на оси.
        double rad = angleDeg * Math.PI / 180.0;
        double cos = Math.Abs(Math.Cos(rad));
        double sin = Math.Abs(Math.Sin(rad));

        int newW = (int)Math.Round(src.Width * cos + src.Height * sin);
        int newH = (int)Math.Round(src.Width * sin + src.Height * cos);
        newW = Math.Max(1, newW);
        newH = Math.Max(1, newH);

        var dst = new Bitmap(newW, newH, PixelFormat.Format32bppArgb);
        dst.SetResolution(src.HorizontalResolution, src.VerticalResolution);  // сохраняем DPI
        using var g = Graphics.FromImage(dst);
        g.Clear(background);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        // Поворачиваем вокруг центра нового холста.
        g.TranslateTransform(newW / 2f, newH / 2f);              // начало координат — в центр холста
        g.RotateTransform(angleDeg);                             // поворот системы координат
        g.TranslateTransform(-src.Width / 2f, -src.Height / 2f); // совмещаем центр картинки с центром
        g.DrawImage(src, 0, 0, src.Width, src.Height);
        return dst;
    }

    /// <summary>Поворот строго на кратное 90° (без интерполяции, без потери качества).</summary>
    /// <param name="quarterTurnsClockwise">Число четвертей оборота по часовой стрелке (может быть отрицательным).</param>
    public static Bitmap RotateOrthogonal(Image src, int quarterTurnsClockwise)
    {
        var copy = new Bitmap(src);
        // Приводим число четвертей к диапазону 0..3 и выбираем готовый режим поворота.
        var type = (((quarterTurnsClockwise % 4) + 4) % 4) switch
        {
            1 => RotateFlipType.Rotate90FlipNone,
            2 => RotateFlipType.Rotate180FlipNone,
            3 => RotateFlipType.Rotate270FlipNone,
            _ => RotateFlipType.RotateNoneFlipNone,
        };
        copy.RotateFlip(type);
        return copy;
    }

    /// <summary>Отражение: по горизонтали (<paramref name="horizontal"/> = true) или по вертикали.</summary>
    public static Bitmap Flip(Image src, bool horizontal)
    {
        var copy = new Bitmap(src);
        copy.RotateFlip(horizontal ? RotateFlipType.RotateNoneFlipX : RotateFlipType.RotateNoneFlipY);
        return copy;
    }

    /// <summary>Обрезка по прямоугольнику <paramref name="region"/> (в пикселях изображения).</summary>
    public static Bitmap Crop(Image src, Rectangle region)
    {
        // Подрезаем область к границам изображения на случай выхода за край.
        region = Rectangle.Intersect(region, new Rectangle(0, 0, src.Width, src.Height));
        if (region.Width <= 0 || region.Height <= 0)
            throw new ArgumentException("Область обрезки пуста.");

        var dst = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb);
        dst.SetResolution(src.HorizontalResolution, src.VerticalResolution);
        using var g = Graphics.FromImage(dst);
        g.DrawImage(src, new Rectangle(0, 0, region.Width, region.Height), region, GraphicsUnit.Pixel);
        return dst;
    }

    /// <summary>
    /// Сохраняет <paramref name="image"/> в файл <paramref name="path"/> в исходном
    /// формате-контейнере. JPEG перекодируется с качеством <paramref name="jpegQuality"/>.
    /// </summary>
    public static void Save(Image image, string path, ImageFormat format, long jpegQuality = 95)
    {
        if (format.Equals(ImageFormat.Jpeg))
        {
            // У JPEG нет альфа-канала — сначала «накладываем» картинку на белый фон,
            // чтобы прозрачные углы после поворота не стали чёрными.
            using var flattened = Flatten(image, Color.White);
            var codec = GetEncoder(ImageFormat.Jpeg)
                        ?? throw new InvalidOperationException("Кодировщик JPEG недоступен.");
            using var ps = new EncoderParameters(1);
            ps.Param[0] = new EncoderParameter(Encoder.Quality, jpegQuality);   // параметр качества
            flattened.Save(path, codec, ps);
        }
        else
        {
            image.Save(path, format);
        }
    }

    /// <summary>Накладывает изображение на сплошной фон, убирая прозрачность.</summary>
    public static Bitmap Flatten(Image src, Color background)
    {
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);   // 24 бита — без альфа-канала
        dst.SetResolution(src.HorizontalResolution, src.VerticalResolution);
        using var g = Graphics.FromImage(dst);
        g.Clear(background);
        g.DrawImage(src, 0, 0, src.Width, src.Height);
        return dst;
    }

    /// <summary>Загружает изображение из файла без удержания блокировки на нём.</summary>
    public static Bitmap LoadUnlocked(string path)
    {
        // Читаем байты и открываем из потока в памяти — исходный файл остаётся свободным.
        byte[] bytes = File.ReadAllBytes(path);
        return new Bitmap(new MemoryStream(bytes));
    }

    /// <summary>Находит установленный в системе кодировщик для заданного формата.</summary>
    private static ImageCodecInfo? GetEncoder(ImageFormat format) =>
        ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.FormatID == format.Guid);

    /// <summary>По расширению файла подбирает подходящий <see cref="ImageFormat"/> (по умолчанию PNG).</summary>
    public static ImageFormat FormatFromExtension(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => ImageFormat.Png,
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".tif" or ".tiff" => ImageFormat.Tiff,
            ".bmp" => ImageFormat.Bmp,
            ".gif" => ImageFormat.Gif,
            _ => ImageFormat.Png,
        };

    /// <summary>Приводит угол к диапазону (−180; 180].</summary>
    public static int WrapAngle(int a)
    {
        a %= 360;
        if (a > 180) a -= 360;
        if (a <= -180) a += 360;
        return a;
    }
}
