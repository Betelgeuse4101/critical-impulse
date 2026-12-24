# Компоненты и права

Реестр исходного проекта беты 0.2.0. Владелец подтвердил право
публично разместить исходники и ресурсы проекта 24 декабря 2026 года.
Условия распространения Windows-сборки рассматриваются отдельно.

| Компонент | Версия | Источник и лицензия | Статус |
| --- | --- | --- | --- |
| Unity Editor/runtime | 6000.6.2f1 | Установленный Unity; условия Unity | Требует действующей лицензии и проверки условий внешней поставки |
| com.unity.ugui | 2.6.0 | Unity Package Manager, Unity Companion License | Условия найдены локально; отдельного письменного допуска нет |
| com.unity.ide.visualstudio | 2.0.29 | Unity Package Manager, MIT | MIT и notices сохранены в Licenses |
| VSWhere | 3.0.3 | Microsoft, MIT | Вложенный компонент VS Editor. Версия из метаданных исполняемого файла пакета |
| benbuck/EnvDTE | Не указана в notices | benbuck, 0BSD | Учтён как вложенный компонент VS Editor |
| Unity modules: audio, imgui, physics, physics2d, physicscore2d, ui | 1.0.0 | Встроенные модули Unity | Отдельные тексты не обнаружены; условия требуют проверки |
| IBM Plex Sans Regular | 3.5 (релиз IBM Plex v6.4.0) | [IBM Corp.](https://github.com/IBM/plex/releases/tag/v6.4.0), [OFL-1.1-RFN](https://github.com/IBM/plex/blob/v6.4.0/LICENSE.txt) | Унаследован для локальной проверки с уведомлением и полным текстом лицензии |
| Код и геометрия интерфейса | 0.2.0 | CriticalImpulse | Владелец подтвердил право публичного размещения исходников |

Версии и зависимости сверены с Packages/manifest.json, packages-lock.json
и локальными package.json. Тексты в Licenses скопированы из установленного
PackageCache соответствующих версий. SBOM в формате CycloneDX 1.6:
`sbom.cdx.json` описывает исходный проект. Пакеты разрешаются через Unity
Package Manager. Каталог `Build` и кэш зависимостей находятся вне состава
этого снимка. Состав Windows-сборки нужно сверять отдельно.

Первичные ссылки:
- https://unity.com/legal/terms-of-service
- https://unity.com/legal/editor-terms-of-service/software
- https://unity3d.com/legal/licenses/unity_companion_license
- https://docs.unity3d.com/Packages/com.unity.ugui@2.6/manual/index.html
- https://docs.unity3d.com/Packages/com.unity.ide.visualstudio@2.0/manual/index.html

Ссылки Unity оставлены для отдельной проверки условий внешней поставки.

В Canvas используется неизменённый статический TTF IBM Plex Sans Regular
из коммита 383c681f015ed2626e919ec4e3cca16ccc204e9d. Версия в заголовке
TTF — 3.005. Лицензия сохраняется вместе с уведомлением IBM и указанием
зарезервированного имени Plex. Файл шрифта отдельно не продаётся.
Полный текст приложен в Licenses и рядом с Windows-сборкой.
[Оригинал шрифта](https://github.com/IBM/plex/blob/383c681f015ed2626e919ec4e3cca16ccc204e9d/IBM-Plex-Sans/fonts/complete/ttf/IBMPlexSans-Regular.ttf) · [Текст OFL в репозитории IBM](https://github.com/IBM/plex/blob/383c681f015ed2626e919ec4e3cca16ccc204e9d/LICENSE.txt) · [Пояснение SIL](https://openfontlicense.org/how-to-use-the-ofl/).

Неиспользуемые Circle.png и RoundedPanel.png исключены из обеих выдаваемых
копий: ссылок из кода/сцены нет, происхождение и лицензия неизвестны.
Оригиналы сохранены в исходном проекте и резервном архиве.

Для распространения Windows-сборки нужно отдельно подтвердить условия
Unity Runtime и компонентов, вошедших в бинарный пакет.
## Ресурсы беты

Пять текстур `Assets/Resources/GameArt` созданы для проекта из
геометрических форм и линий. Восемь WAV в `Assets/Resources/GameSounds`
синтезированы из осцилляторов и детерминированного шума. Сторонние
изображения, записи и семплы для этих ресурсов не использовались.
Инструменты генерации файлов не входят в сборку. Состав и версии
пакетов Unity унаследованы из альфы.

`Assets/Settings/CanvasCircle.png` и `RoundedButton.png` используются в сцене
и по SHA-256 совпадают с ресурсами локальной альфы. Владелец подтвердил
право на их публикацию вместе с исходниками. Хеши внесены в SBOM.
