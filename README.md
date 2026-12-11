<p align="center">
  <img src="docs/images/banner.svg" alt="Unity Physics Lab — четыре практики по игровой физике" width="100%">
</p>

<p align="center">
  <strong>Баллистика · Управление дроном · Аэродинамика самолёта · Картинг</strong><br>
  Четыре самостоятельных проекта Unity с исходным кодом, сценами и инструкциями.
</p>

---

## Практические работы

| Работа | Что реализовано | Версия Unity | Материалы |
| :--- | :--- | :--- | :--- |
| **01 · Пушка и мишени** | Настройка выстрела, сопротивление воздуха, ветер, прогноз траектории и поражение мишеней | **6000.0.48f1** | [Проект](Practice1/My%20project) · [Инструкция](Practice1/My%20project/Documentation/README_RU.md) |
| **02 · Дрон сквозь рамки** | Тяга, тангаж, крен и рыскание, отключаемая стабилизация, последовательное прохождение шести рамок | **6000.3.28f1** | [Проект](Practice2/Practice2) · [Инструкция](Practice2/Practice2/Documentation/README_RU.md) |
| **03 · Самолёт «Кукурузник»** | Четыре аэродинамические поверхности, двигатель, взлёт, устойчивый полёт, сваливание и восстановление | **6000.3.28f1** | [Проект](Practice3/Practice3) · [Инструкция](Practice3/Practice3/Documentation/README_RU.md) |
| **04 · Картинг / Neon Park** | Силы четырёх шин, фрикционный круг, двигатель с инерцией, ручник, слалом, трамплин и шпильки для заноса | **6000.3.28f1** | [Проект](Practice4/Practice4) · [Инструкция](Practice4/Practice4/Documentation/README_RU.md) |

## Быстрый запуск

1. Установите [Unity Hub](https://unity.com/download) и версию редактора для выбранной работы из таблицы.
2. Скачайте репозиторий кнопкой **Code → Download ZIP** и распакуйте архив либо клонируйте:

   ```bash
   git clone https://github.com/Kin41k/unity-physics-practices.git
   ```

3. В Unity Hub выберите **Add → Add project from disk** и укажите папку конкретного проекта:

   ```text
   Practice1/My project
   Practice2/Practice2
   Practice3/Practice3
   Practice4/Practice4
   ```

4. Дождитесь импорта ассетов и восстановления пакетов. При первом открытии нужен доступ к интернету.
5. Откройте нужную сцену и нажмите **Play**:

| Работа | Сцена |
| :--- | :--- |
| 01 | `Assets/Scenes/01-CannonAndTargets.unity` |
| 02 | `Assets/Scenes/Practice 2.unity` |
| 03 | `Assets/Scenes/Practice 3.unity` |
| 04 | `Assets/Scenes/Practice 4.unity` |

> Корневая папка репозитория объединяет работы. Открывать в Unity нужно вложенную папку выбранного проекта. Для первой практики используйте указанную для неё версию редактора.

## 01 · Пушка и мишени

Моделирование полёта снаряда с сопротивлением воздуха и ветром. Параметры выстрела настраиваются в сцене, линия прогноза позволяет оценить траекторию до выстрела. Мишени реагируют на физическое попадание.

<img src="Practice1/My%20project/Documentation/Captures/final-overview.png" alt="Пушка, прогноз траектории и летающие мишени" width="100%">

- [Игровые скрипты](Practice1/My%20project/Assets/Scripts)
- [Управление и объяснения](Practice1/My%20project/Documentation/README_RU.md)
- [Результаты проверки](Practice1/My%20project/Documentation/STATUS.md)
- [Источники моделей](Practice1/My%20project/Documentation/ASSET_SOURCES.md)

## 02 · Дрон сквозь рамки

Дрон построен на одном Rigidbody. Тяга направлена вдоль его собственной оси вверх; наклон превращает часть тяги в горизонтальное ускорение. PD-регулятор исправляет наклон и гасит вращение. Для зачёта нужно полностью пройти рамки по порядку, без касания перекладин.

<img src="Practice2/Practice2/Documentation/Practice2-Start.png" alt="Дрон на старте трассы с шестью бирюзовыми рамками" width="100%">

- [Игровые скрипты](Practice2/Practice2/Assets/Practice2/Scripts)
- [Управление и разбор компонентов](Practice2/Practice2/Documentation/README_RU.md)
- [Демонстрация MP4](Practice2/Practice2/Documentation/Practice2-Demo.mp4)
- [Отчёт Play Mode](Practice2/Practice2/Documentation/verification.txt)

## 03 · Самолёт «Кукурузник»

Стилизованный биплан на одном Rigidbody массой 500 кг. Каждая поверхность рассчитывает силу по скорости своей точки. Рули меняют эффективный угол атаки; вращение возникает от сил, приложенных с плечом. После критического угла подъёмная способность падает, сопротивление растёт и включается предупреждение о сваливании.

<img src="Practice3/Practice3/Documentation/Practice3-Start.jpg" alt="Биплан на взлётной полосе" width="100%">

- [Игровые скрипты](Practice3/Practice3/Assets/Practice3/Scripts)
- [Подробный разбор методов](Practice3/Practice3/Documentation/SCRIPTS_RU.md)
- [Принцип работы и ответы к защите](Practice3/Practice3/Documentation/ORAL_ANSWERS_RU.md)
- [Демонстрация MP4](Practice3/Practice3/Documentation/Practice3-Demo.mp4)
- [Результаты проверки](Practice3/Practice3/Documentation/STATUS.md)

## 04 · Картинг / Neon Park

Картинг на одном Rigidbody массой 220 кг. Четыре точки шин рассчитывают продольные и боковые силы, ограниченные фрикционным кругом μN. Двигатель учитывает кривую момента, инерцию маховика и нагрузку ведущей оси. Ручник отключает боковую жёсткость задних шин, позволяя входить в поворот в заносе.

Neon Park — замкнутая трасса со слаломом, трамплином, рампой приземления и двумя шпильками. Для опытов с параметрами сохранён отдельный полигон. На экране — телеметрия шин и двигателя; настройки доступны во время игры.

<img src="Practice4/Practice4/Documentation/Practice4-Course.png" alt="Картинг на старте Neon Park с цветными арками и слаломом" width="100%">

**Управление:** WASD — газ, тормоз и руль; Space — ручник; R/C — старт трассы; T — учебный полигон; V — камера; Tab — параметры.

**Геймплей — 54 секунды, 720p / 30 fps.** Непрерывный проезд слалома, прыжок с приземлением, занос с ручником, две шпильки, разгон и торможение. Ниже — короткое анимированное превью; по нажатию открывается полный MP4.

[![Анимированное превью геймплея картинга](Practice4/Practice4/Documentation/Practice4-Gameplay.gif)](Practice4/Practice4/Documentation/Practice4-Demo.mp4)

[Открыть / скачать полное видео MP4](Practice4/Practice4/Documentation/Practice4-Demo.mp4)

- [Игровые скрипты с русскими комментариями](Practice4/Practice4/Assets/Practice4/Scripts)
- [Подробный разбор методов и параметров](Practice4/Practice4/Documentation/SCRIPTS_RU.md)
- [Рассказ и ответы для защиты](Practice4/Practice4/Documentation/ORAL_ANSWERS_RU.md)
- [Общий вид трассы](Practice4/Practice4/Documentation/Practice4-TrackOverview.png)
- [20 проверок физики](Practice4/Practice4/Documentation/verification.txt) · [12 проверок полосы препятствий](Practice4/Practice4/Documentation/course-verification.txt)
- [Видео геймплея MP4](Practice4/Practice4/Documentation/Practice4-Demo.mp4) — актуальная трасса и HUD; демонстрационный водитель управляет через штатный ввод
- [Итоговый отчёт](Practice4/Practice4/Documentation/STATUS.md) · [Ассеты и лицензия](Practice4/Practice4/Documentation/ASSET_SOURCES.md)

## Проверки и сборка

В проектах сохранены инструменты редактора для воспроизводимых проверок и сборки Windows:

| Работа | Меню проверки | Меню сборки |
| :--- | :--- | :--- |
| 01 | `Practice 01 → Verify ballistics` | `Practice 01 → Build Windows player` |
| 02 | `Practice 2 → Run flight checks` | `Practice 2 → Build Windows player` |
| 03 | `Practice 3 → Run flight checks` | `Practice 3 → Build Windows player` |
| 04 | `Practice 4 → Run driving checks` и `Run obstacle course checks` | `Practice 4 → Build Windows player` |

Результат сборки появится в локальной папке `Build` соответствующего проекта. Для сборки нужен модуль Windows Build Support выбранной версии Unity. Кнопки повторного создания сцен предназначены для разработки и перезаписывают расстановку объектов.

## Состав репозитория

```text
Practice1/My project/
Practice2/Practice2/
Practice3/Practice3/
Practice4/Practice4/
  Assets/           # код, сцены, модели, материалы и .meta
  Packages/         # зависимости Unity
  ProjectSettings/  # настройки проекта и версия редактора
  Documentation/   # инструкции, объяснения и отчёты
```

Кэши Unity, временные файлы, локальные журналы и готовые исполняемые сборки исключены из Git. Unity создаёт служебные папки при первом открытии.

## Ассеты

- **Практика 1:** модели Kenney, CC0 — [источники и лицензии](Practice1/My%20project/Documentation/ASSET_SOURCES.md).
- **Практика 2:** Drone by NateGazzard, CC BY 3.0 — [атрибуция](Practice2/Practice2/Assets/Practice2/Art/NOTICE.txt).
- **Практика 3:** процедурная модель биплана и окружение созданы в коде проекта.
- **Практика 4:** картинг Kenney Car Kit 3.1, CC0; трасса и окружение создаются в коде — [источники и лицензия](Practice4/Practice4/Documentation/ASSET_SOURCES.md).

У сторонних моделей сохраняются их собственные лицензии и требования к атрибуции.
