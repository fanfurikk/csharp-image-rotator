using System.Runtime.InteropServices;
using ImageRotator.Core;

namespace ImageRotator;

internal static class Program
{
    // Это приложение собрано как WinExe (без консоли). Чтобы в пакетном режиме и в
    // справке (--help) можно было печатать в консоль вызывающего терминала,
    // подключаемся к консоли родительского процесса.
    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);
    [DllImport("kernel32.dll")]
    private static extern bool FreeConsole();
    private const int ATTACH_PARENT_PROCESS = -1;

    /// <summary>
    /// Точка входа. Без аргументов или с одним путём к файлу — запускается оконный режим.
    /// С параметром --out выполняется пакетная обработка без окна, с --help печатается справка.
    /// </summary>
    [STAThread]   // Windows Forms требует однопоточную модель апартаментов (STA)
    private static int Main(string[] args)
    {
        var options = CommandLineOptions.Parse(args);

        // --help: печатаем справку в консоль и выходим.
        if (options.ShowHelp)
        {
            WriteConsole(CommandLineOptions.HelpText);
            return 0;
        }

        // Ошибки в аргументах — печатаем их и справку.
        if (options.Errors.Count > 0)
        {
            WriteConsole(string.Join(Environment.NewLine, options.Errors));
            WriteConsole(Environment.NewLine + CommandLineOptions.HelpText);
            return 1;
        }

        // Пакетный режим (задан --out): обрабатываем файл и выходим без окна.
        if (options.IsBatch)
        {
            string result = options.RunBatch();
            WriteConsole(result);
            return result.StartsWith("Ошибка", StringComparison.Ordinal) ? 1 : 0;
        }

        // Оконный режим.
        ApplicationConfiguration.Initialize();   // включает визуальные стили и настройки DPI
        string? file = options.InputPath is not null && File.Exists(options.InputPath) ? options.InputPath : null;
        Application.Run(new MainForm(file));
        return 0;
    }

    /// <summary>Печатает текст в консоль родительского процесса; если консоли нет
    /// (запуск из проводника), показывает текст в окне сообщения.</summary>
    private static void WriteConsole(string text)
    {
        if (AttachConsole(ATTACH_PARENT_PROCESS))
        {
            Console.WriteLine(text);
            FreeConsole();
        }
        else
        {
            // Родительской консоли нет — показываем справку/результат в окне.
            MessageBox.Show(text, "Инструмент вращения изображения",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
