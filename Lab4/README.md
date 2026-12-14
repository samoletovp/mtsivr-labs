# ЛР 4. Освещение поверхности

Вариант 2. Программа на C# строит модель по карте глубины и сохраняет картинку в BMP.

Нужен .NET 8. Положите `DepthMap_2 (1).dat` рядом с `Lab4/config.json`. Из папки репозитория запустите:

```powershell
dotnet run --project Lab4 -- Lab4/config.json
```

Картинка и модель появятся в `Lab4/results`. В `config.json` можно менять свет, камеру и материал. Модель освещения выбирается в `reflection_model`: `lambert`, `blinn-phong` или `cook-torrance`.

Чтобы сохранить модель в другом формате, поменяйте `output.format` и расширение в `output.file_name`. Есть OBJ, STL и PLY.
