# AR — практические работы (Unity, Android)

Курс «Виртуальная и дополненная реальность».
Выполнил: Рихсибоев Шохрух, группа SMMr 036-23.

## Приложения

| Работа | Приложение | APK |
|---|---|---|
| Практическое задание №1 | **Roomify AR** — размещение 3D-мебели в комнате (аналог IKEA Place) | [ROOMIFY_AR.apk](../../releases/download/roomify-v1.0/ROOMIFY_AR.apk) |
| Практическое задание №2 | **AR Treasure Hunt** — AR-игра со сбором сокровищ | [AR_TREASURE_HUNT.apk](../../releases/download/game-v1.0/AR_TREASURE_HUNT.apk) |

Все файлы для скачивания — в разделе [Releases](../../releases).

## Установка

1. Скачать APK на телефон.
2. Открыть файл и разрешить установку из этого источника.
3. Запустить приложение и разрешить доступ к камере.

Требования: Android 10+, 64-битный процессор, телефон с поддержкой ARCore
(список: https://developers.google.com/ar/devices).

## Исходный код

Проект Unity 6.3 LTS (6000.3.30f1), AR Foundation 6.3 + Google ARCore.

- `Assets/Common` — общий AR-код (запуск AR, плоскости, жесты, сборка APK)
- `Assets/RoomifyAR` — приложение Roomify AR
- `Assets/TreasureHunt` — игра AR Treasure Hunt
- `Screenshots` — скриншоты (сняты в Unity XR Simulation)

Открыть: Unity Hub → Add → папка проекта. Сборка: меню **AR Practice** в редакторе.

Скриншоты сняты в Unity XR Simulation (эмуляция AR в редакторе), на реальном телефоне приложения ещё не проверялись.
