using System.Drawing;

namespace ImageRotator.Core;

/// <summary>
/// Одна обратимая по смыслу операция редактирования над изображением.
/// Реализации применяются единообразно (полиморфно) и складываются в историю
/// <see cref="ImageDocument"/>.
/// </summary>
public interface IImageOperation
{
    /// <summary>Человекочитаемое название операции (для истории/журнала).</summary>
    string Name { get; }

    /// <summary>Применяет операцию к <paramref name="source"/> и возвращает НОВЫЙ растр.</summary>
    Bitmap Apply(Image source);
}

/// <summary>Поворот на произвольный угол (в градусах) с заполнением углов фоном.</summary>
public sealed class FreeRotateOperation : IImageOperation
{
    private readonly float _angle;
    private readonly Color _background;

    public FreeRotateOperation(float angleDegrees, Color background)
    {
        _angle = angleDegrees;
        _background = background;
    }

    public string Name => $"Поворот на {_angle:0.#}°";
    public Bitmap Apply(Image source) => ImageOps.Rotate(source, _angle, _background);
}

/// <summary>Поворот на кратное 90° без потери качества.</summary>
public sealed class QuarterRotateOperation : IImageOperation
{
    private readonly int _quarterTurns;

    public QuarterRotateOperation(int quarterTurnsClockwise) => _quarterTurns = quarterTurnsClockwise;

    public string Name => $"Поворот на {_quarterTurns * 90}°";
    public Bitmap Apply(Image source) => ImageOps.RotateOrthogonal(source, _quarterTurns);
}

/// <summary>Отражение по горизонтали или вертикали.</summary>
public sealed class FlipOperation : IImageOperation
{
    private readonly bool _horizontal;

    public FlipOperation(bool horizontal) => _horizontal = horizontal;

    public string Name => _horizontal ? "Отражение по горизонтали" : "Отражение по вертикали";
    public Bitmap Apply(Image source) => ImageOps.Flip(source, _horizontal);
}

/// <summary>Обрезка по заданному прямоугольнику (в пикселях изображения).</summary>
public sealed class CropOperation : IImageOperation
{
    private readonly Rectangle _region;

    public CropOperation(Rectangle region) => _region = region;

    public string Name => $"Обрезка {_region.Width}×{_region.Height}";
    public Bitmap Apply(Image source) => ImageOps.Crop(source, _region);
}
