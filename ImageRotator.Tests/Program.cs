using System.Drawing;
using System.Drawing.Imaging;
using ImageRotator.Core;

namespace ImageRotator.Tests;

/// <summary>
/// Простой набор автоматических тестов библиотеки ImageRotator.Core без внешних
/// зависимостей. Запускается через `dotnet run` и возвращает ненулевой код при
/// провале хотя бы одного теста (удобно для CI и наглядной демонстрации).
/// </summary>
internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static int Main()
    {
        Console.WriteLine("Тесты ImageRotator.Core");
        Console.WriteLine("=======================");

        // --- WrapAngle: приведение угла в диапазон (−180; 180] ---
        Check("WrapAngle 270 → -90", ImageOps.WrapAngle(270) == -90);
        Check("WrapAngle -270 → 90", ImageOps.WrapAngle(-270) == 90);
        Check("WrapAngle 180 → 180", ImageOps.WrapAngle(180) == 180);
        Check("WrapAngle 360 → 0", ImageOps.WrapAngle(360) == 0);

        // --- FormatFromExtension: подбор формата по расширению ---
        Check("Формат .jpg → Jpeg", ImageOps.FormatFromExtension("a.jpg").Equals(ImageFormat.Jpeg));
        Check("Формат .PNG → Png", ImageOps.FormatFromExtension("a.PNG").Equals(ImageFormat.Png));
        Check("Формат .tiff → Tiff", ImageOps.FormatFromExtension("a.tiff").Equals(ImageFormat.Tiff));

        using var sample = MakeSample(40, 20);   // ширина 40, высота 20

        // --- RotateOrthogonal: поворот на 90° меняет ширину и высоту местами ---
        using (var r90 = ImageOps.RotateOrthogonal(sample, 1))
            Check("Поворот 90° меняет размеры (40×20 → 20×40)", r90.Width == 20 && r90.Height == 40);

        // --- RotateOrthogonal: поворот на 180° сохраняет размеры ---
        using (var r180 = ImageOps.RotateOrthogonal(sample, 2))
            Check("Поворот 180° сохраняет размеры", r180.Width == 40 && r180.Height == 20);

        // --- Flip: отражение сохраняет размеры ---
        using (var fh = ImageOps.Flip(sample, true))
            Check("Отражение сохраняет размеры", fh.Width == 40 && fh.Height == 20);

        // --- Crop: обрезка даёт заданный размер ---
        using (var cr = ImageOps.Crop(sample, new Rectangle(5, 5, 10, 8)))
            Check("Обрезка даёт размер 10×8", cr.Width == 10 && cr.Height == 8);

        // --- Rotate на 90° расширяет холст до повёрнутого габарита ---
        using (var free = ImageOps.Rotate(sample, 90, Color.Transparent))
            Check("Свободный поворот 90° → 20×40", free.Width == 20 && free.Height == 40);

        // --- ImageDocument: применение операции помечает документ и пишет историю ---
        var doc = new ImageDocument();
        bool changed = false;
        doc.Changed += (_, _) => changed = true;
        // Загрузить из файла нельзя без файла — проверим историю через прямое применение:
        TestDocumentHistory(doc, ref changed);

        // --- CommandLineOptions: разбор аргументов ---
        var opt = CommandLineOptions.Parse(new[] { "in.png", "--rotate", "90", "--flip", "h", "--out", "out.png" });
        Check("CLI: входной файл", opt.InputPath == "in.png");
        Check("CLI: угол 90", opt.Rotate == 90);
        Check("CLI: отражение по горизонтали", opt.FlipHorizontal);
        Check("CLI: выходной файл и пакетный режим", opt.OutputPath == "out.png" && opt.IsBatch);
        Check("CLI: нет ошибок", opt.Errors.Count == 0);

        var bad = CommandLineOptions.Parse(new[] { "--rotate", "abc" });
        Check("CLI: ошибка при нечисловом угле", bad.Errors.Count > 0);

        Console.WriteLine("=======================");
        Console.WriteLine($"Пройдено: {_passed}, провалено: {_failed}");
        return _failed == 0 ? 0 : 1;
    }

    /// <summary>Проверяет историю операций документа на изображении в памяти.</summary>
    private static void TestDocumentHistory(ImageDocument doc, ref bool changed)
    {
        // Сохраняем образец во временный файл, чтобы воспользоваться публичным API Load.
        string tmp = Path.Combine(Path.GetTempPath(), $"imgrot_test_{Guid.NewGuid():N}.png");
        using (var s = MakeSample(16, 16))
            s.Save(tmp, ImageFormat.Png);
        try
        {
            doc.Load(tmp);
            Check("Документ: изображение загружено", doc.HasImage);
            doc.Apply(new FlipOperation(true));
            Check("Документ: операция записана в историю", doc.History.Count == 1);
            Check("Документ: помечен как изменённый", doc.IsModified);
            Check("Документ: событие Changed сработало", changed);
        }
        finally
        {
            try { File.Delete(tmp); } catch { /* не критично */ }
        }
    }

    /// <summary>Создаёт тестовое изображение заданного размера.</summary>
    private static Bitmap MakeSample(int w, int h)
    {
        var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.CornflowerBlue);
        return bmp;
    }

    private static void Check(string name, bool ok)
    {
        if (ok) { _passed++; Console.WriteLine($"  [OK]   {name}"); }
        else { _failed++; Console.WriteLine($"  [FAIL] {name}"); }
    }
}
