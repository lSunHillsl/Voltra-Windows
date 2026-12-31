<p align="center"><img src="docs/images/icons/voltra-logo.png" width="84" height="84" alt="Voltra logo" /></p>

**RU Русский** • [EN English](docs/EN/README.md)

# Voltra

Приложение для Windows 10 и 11, которое готовит ПК к игровой сессии и возвращает исходные настройки после выхода.

- <img src="docs/images/icons/nav_home.png" width="16" height="16" alt="" /> **Главная** — быстрый старт, сводка ПК, статус VRR и подхват игр
- <img src="docs/images/icons/nav_games.png" width="16" height="16" alt="" /> **Игры и моды** — фильтры, избранное, скрытые, свой .exe и архивы генерации кадров на сессию
- <img src="docs/images/icons/nav_system.png" width="16" height="16" alt="" /> **Система и память** — две колонки процессов, защита VPN / DPI и кэш шейдеров (4–30 ГБ)
- <img src="docs/images/icons/nav_power.png" width="16" height="16" alt="" /> **Лимиты питания и частот** — штатный лимит мощности ГП (
nvidia-smi), потолок ЦП (powercfg), и проверка внешних правок
- <img src="docs/images/icons/nav_settings.png" width="16" height="16" alt="" /> **Отчёты и настройки** — темы, прозрачность 75–100%, язык RU / EN, логи FPS и обновления
- <img src="docs/images/icons/nav_contacts.png" width="16" height="16" alt="" /> **Контакты** — канал проекта, обратная связь и ссылки на документы

## Интерфейс

**Главная**

![Home](docs/images/home.png)

**Игры и моды**

![Games & Mods](docs/images/games.png)

**Система и память**

![System & Memory](docs/images/system.png)

**Лимиты питания и частот**

![Power & Clock Limits](docs/images/power.png)

**Предупреждение и риски**

![Отказ от ответственности & Risks](docs/images/power-disclaimer.png)

### Темы оформления

**AMOLED**

![AMOLED](docs/images/theme-amoled.png)

**Light Clean**

![Light Clean](docs/images/theme-light.png)

**Custom**

![Custom](docs/images/theme-custom.png)

## Быстрый старт (Windows)

1. Откройте **Releases** и скачайте одиночный файл `Voltra.exe` из блока **Assets**.
2. Запустите `Voltra.exe` из любой папки. Если `.NET 8 Desktop Runtime x64` ещё не установлен, Windows предложит открыть официальную страницу загрузки Microsoft.
3. Если положить `Voltra.exe` рядом с готовыми папками `Logs` и `Mods`, программа подхватит их сама. В остальных случаях `Документы\Voltra\Logs` и `Документы\Voltra\Mods` создаются только по вашему выбору.

> [!IMPORTANT]
> Voltra не ставит драйверы ядра (Ring0), не меняет кривую напряжения ГП напрямую, не вшивает чужие `.exe` и не закрывает активные VPN и обходы DPI (`winws`, `winws2`, `goodbyedpi`, `zapret2`, `v2rayN`, `v2rayTun`, `AmneziaWG`, `WireGuard`, `OpenVPN`, `NekoRay`, `Clash Verge`, `Hiddify`).

## Как это работает

Запуск игры -> Проверка PID -> Профиль сессии -> Откат при выходе

1. Ожидание живого процесса игры занимает до 300 секунд.
2. При генерации кадров или модах сохраняется штатный таймер Windows.
3. После закрытия игры питание, таймер и временные файлы откатываются сами.

## Трей и возможности

- **Трей:** возврат окна, статус сессии и выход с откатом.
- **Игры и моды:** категории, избранное, скрытые, свой .exe и архивы на сессию (ModOverlay.lock + *.gb_bak).
- **Система и питание:** пользовательские колонки, кэш шейдеров (4–30 ГБ) и проверка лимита ГП.
- **Логи FPS:** чтение готовых замеров сторонних утилит.
- **Оформление:** 5 тем (прозрачность 75–100%), RU / EN и проверка релизов.

## Документы и лицензия

Модель **All Rights Reserved (Source-Available)** — исходники ветки Release открыты для просмотра и локальной сборки.

- [Пользовательское соглашение](docs/TERMS.md)
- [Отказ от ответственности](docs/DISCLAIMER.md)
- [Разрешение на заимствование кода](docs/PERMISSION.md)
