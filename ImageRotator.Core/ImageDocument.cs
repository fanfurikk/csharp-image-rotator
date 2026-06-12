using System.Drawing;
using System.Drawing.Imaging;

namespace ImageRotator.Core;

/// <summary>
/// Редактируемый документ-изображение: хранит текущий растр, путь и формат файла,
/// признак изменений и историю применённых операций. Уведомляет об изменениях
/// событием <see cref="Changed"/>. Не зависит от интерфейса — пригоден и для GUI,
/// и для консольной обработки.
/// </summary>
public sealed class ImageDocument
{
    private readonly List<IImageOperation> _history = new();

    /// <summary>Текущее изображение (null, пока ничего не загружено).</summary>
    public Image? Image { get; private set; }

    /// <summary>Путь к файлу на диске (null для нового документа).</summary>
    public string? Path { get; private set; }

    /// <summary>Формат-контейнер, в котором документ был загружен/сохранён.</summary>
    public ImageFormat Format { get; private set; } = ImageFormat.Png;

    /// <summary>Есть ли несохранённые изменения.</summary>
    public bool IsModified { get; private set; }

    /// <summary>Есть ли загруженное изображение.</summary>
    public bool HasImage => Image is not null;

    /// <summary>История применённых операций (только для чтения).</summary>
    public IReadOnlyList<IImageOperation> History => _history;

    /// <summary>Возникает при любом изменении изображения, пути или признака изменений.</summary>
    public event EventHandler? Changed;

    /// <summary>Загружает изображение из файла, сбрасывая историю и признак изменений.</summary>
    public void Load(string path)
    {
        ReplaceImage(ImageOps.LoadUnlocked(path));
        Path = path;
        Format = ImageOps.FormatFromExtension(path);
        _history.Clear();
        IsModified = false;
        OnChanged();
    }

    /// <summary>Применяет операцию к текущему изображению и заносит её в историю.</summary>
    public void Apply(IImageOperation operation)
    {
        if (Image is null) throw new InvalidOperationException("Нет изображения для редактирования.");
        ReplaceImage(operation.Apply(Image));
        _history.Add(operation);
        IsModified = true;
        OnChanged();
    }

    /// <summary>Сохраняет в текущий файл и формат.</summary>
    public void Save()
    {
        if (Image is null || Path is null) throw new InvalidOperationException("Документ не привязан к файлу.");
        ImageOps.Save(Image, Path, Format);
        IsModified = false;
        OnChanged();
    }

    /// <summary>Сохраняет под новым именем; формат определяется по расширению.</summary>
    public void SaveAs(string path)
    {
        if (Image is null) throw new InvalidOperationException("Нет изображения для сохранения.");
        Format = ImageOps.FormatFromExtension(path);
        ImageOps.Save(Image, path, Format);
        Path = path;
        IsModified = false;
        OnChanged();
    }

    /// <summary>Подставляет новое изображение, освобождая предыдущее.</summary>
    private void ReplaceImage(Image img)
    {
        Image?.Dispose();
        Image = img;
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
