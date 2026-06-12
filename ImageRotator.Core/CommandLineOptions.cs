using System.Drawing;

namespace ImageRotator.Core;

/// <summary>
/// Разбор аргументов командной строки и пакетная (без GUI) обработка изображения.
///
/// Поддерживаемые параметры:
///   &lt;входной_файл&gt;            путь к изображению (первый позиционный аргумент)
///   --rotate, -r &lt;град&gt;        повернуть на угол (кратные 90° — без потерь)
///   --flip, -f h|v               отразить по горизонтали (h) или вертикали (v)
///   --out, -o &lt;файл&gt;           сохранить результат в файл (включает пакетный режим)
///   --help, -h, /?               показать справку
/// </summary>
public sealed class CommandLineOptions
{
    public string? InputPath { get; private set; }
    public string? OutputPath { get; private set; }
    public int Rotate { get; private set; }
    public bool FlipHorizontal { get; private set; }
    public bool FlipVertical { get; private set; }
    public bool ShowHelp { get; private set; }

    /// <summary>Ошибки разбора (если список не пуст — аргументы заданы неверно).</summary>
    public IReadOnlyList<string> Errors => _errors;
    private readonly List<string> _errors = new();

    /// <summary>Нужно ли выполнять пакетную обработку (задан выходной файл).</summary>
    public bool IsBatch => OutputPath is not null;

    /// <summary>Текст справки по параметрам командной строки.</summary>
    public static string HelpText =>
        """
        Инструмент вращения изображения — параметры командной строки:

          ImageRotator.exe [<входной_файл>] [параметры]

          <входной_файл>           открыть изображение (в окне или для пакетной обработки)
          --rotate, -r <градусы>   повернуть (кратные 90° — без потери качества)
          --flip,   -f h|v         отразить по горизонтали (h) или вертикали (v)
          --out,    -o <файл>      сохранить результат и выйти (пакетный режим, без окна)
          --help,   -h, /?         показать эту справку

        Примеры:
          ImageRotator.exe photo.jpg
          ImageRotator.exe photo.jpg --rotate 90 --out turned.jpg
          ImageRotator.exe in.png -r -90 -f h -o out.png
        """;

    /// <summary>Разбирает массив аргументов в объект настроек.</summary>
    public static CommandLineOptions Parse(string[] args)
    {
        var o = new CommandLineOptions();
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            switch (a)
            {
                case "--help" or "-h" or "/?":
                    o.ShowHelp = true;
                    break;

                case "--rotate" or "-r":
                    if (TryNext(args, ref i, out string rot) && int.TryParse(rot, out int deg))
                        o.Rotate = ImageOps.WrapAngle(deg);
                    else
                        o._errors.Add("Параметр --rotate требует целое число градусов.");
                    break;

                case "--flip" or "-f":
                    if (TryNext(args, ref i, out string dir))
                    {
                        if (dir is "h" or "H") o.FlipHorizontal = true;
                        else if (dir is "v" or "V") o.FlipVertical = true;
                        else o._errors.Add("Параметр --flip принимает только 'h' или 'v'.");
                    }
                    else o._errors.Add("Параметр --flip требует значение 'h' или 'v'.");
                    break;

                case "--out" or "-o":
                    if (TryNext(args, ref i, out string outp)) o.OutputPath = outp;
                    else o._errors.Add("Параметр --out требует путь к файлу.");
                    break;

                default:
                    if (a.StartsWith('-'))
                        o._errors.Add($"Неизвестный параметр: {a}");
                    else if (o.InputPath is null)
                        o.InputPath = a;          // первый позиционный аргумент — входной файл
                    else
                        o._errors.Add($"Лишний аргумент: {a}");
                    break;
            }
        }
        return o;
    }

    /// <summary>Выполняет пакетную обработку: загружает, применяет операции, сохраняет.</summary>
    /// <returns>Сообщение о результате для вывода в консоль.</returns>
    public string RunBatch()
    {
        if (InputPath is null) return "Ошибка: не задан входной файл.";
        if (OutputPath is null) return "Ошибка: не задан выходной файл (--out).";
        if (!File.Exists(InputPath)) return $"Ошибка: файл не найден: {InputPath}";

        using var doc = new BatchImage(InputPath);
        if (Rotate != 0)
            doc.Apply(Rotate % 90 == 0
                ? new QuarterRotateOperation(Rotate / 90)
                : new FreeRotateOperation(Rotate, Color.White));
        if (FlipHorizontal) doc.Apply(new FlipOperation(true));
        if (FlipVertical) doc.Apply(new FlipOperation(false));

        doc.Save(OutputPath);
        return $"Готово: {OutputPath}";
    }

    private static bool TryNext(string[] args, ref int i, out string value)
    {
        if (i + 1 < args.Length)
        {
            value = args[++i];
            return true;
        }
        value = string.Empty;
        return false;
    }

    /// <summary>Простой контейнер изображения для пакетной обработки (с освобождением ресурсов).</summary>
    private sealed class BatchImage : IDisposable
    {
        private Image _image;
        public BatchImage(string path) => _image = ImageOps.LoadUnlocked(path);

        public void Apply(IImageOperation op)
        {
            Image next = op.Apply(_image);
            _image.Dispose();
            _image = next;
        }

        public void Save(string path) => ImageOps.Save(_image, path, ImageOps.FormatFromExtension(path));
        public void Dispose() => _image.Dispose();
    }
}
