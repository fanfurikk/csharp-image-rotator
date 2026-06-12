# Примеры запуска

Демонстрация повторного использования библиотеки `ImageRotator.Core` и работы
через командную строку.

## Файлы

| Файл | Описание |
|------|----------|
| `demo.ipynb` | Jupyter-блокнот (.NET Interactive, C#): подключение библиотеки, операции, история, разбор аргументов. |
| `cli-examples.ps1` | PowerShell-скрипт с готовыми примерами запуска исполняемого файла. |

## Командная строка

Из корня проекта:

```powershell
dotnet build -c Release
$exe = './ImageRotator.App/bin/Release/net10.0-windows/ImageRotator.exe'

& $exe --help                                            # справка
& $exe view-example.png                                  # открыть в окне
& $exe view-example.png --rotate 90 --out turned.png     # повернуть и сохранить
& $exe in.png -r -90 -f h -o out.png                     # поворот + отражение
```

Готовый скрипт со всеми примерами:

```powershell
pwsh ./examples/cli-examples.ps1
```

## Jupyter-блокнот

Нужно ядро .NET Interactive:

```powershell
dotnet tool install -g Microsoft.dotnet-interactive
dotnet interactive jupyter install
```

Затем откройте `demo.ipynb` в Jupyter / VS Code и выполните ячейки сверху вниз
(перед этим соберите решение: `dotnet build`).
