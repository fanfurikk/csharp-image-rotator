# Примеры запуска «Инструмента вращения изображения» через командную строку.
# Запуск:  pwsh ./examples/cli-examples.ps1   (из корня проекта)

$ErrorActionPreference = 'Stop'

# Собираем приложение (если ещё не собрано).
dotnet build ./ImageRotator.App/ImageRotator.App.csproj -c Release | Out-Null

$exe = './ImageRotator.App/bin/Release/net10.0-windows/ImageRotator.exe'
$img = './view-example.png'     # тестовое изображение из репозитория

Write-Host '1) Справка по параметрам командной строки:' -ForegroundColor Cyan
& $exe --help

Write-Host "`n2) Поворот на 90° и сохранение:" -ForegroundColor Cyan
& $exe $img --rotate 90 --out ./examples/out-rotated.png
Write-Host '   → examples/out-rotated.png'

Write-Host "`n3) Поворот на -90° + отражение по горизонтали:" -ForegroundColor Cyan
& $exe $img -r -90 -f h -o ./examples/out-rotated-flipped.png
Write-Host '   → examples/out-rotated-flipped.png'

Write-Host "`n4) Поворот на 180° с перекодированием в JPEG:" -ForegroundColor Cyan
& $exe $img --rotate 180 --out ./examples/out-180.jpg
Write-Host '   → examples/out-180.jpg'

Write-Host "`n5) Открытие в окне (с предзагруженным файлом):" -ForegroundColor Cyan
Write-Host "   $exe $img"
