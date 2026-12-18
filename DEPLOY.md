# Развёртывание

Перед любым вариантом: код в GitHub (вместе с папкой `BugTracker.Api/Migrations`), в репозитории нет паролей и файла `.env`.

## Вариант 1: Render (бесплатно, для демонстрации)
1. render.com → регистрация через GitHub.
2. База данных. Если Render просит карту для PostgreSQL, возьмите бесплатную базу на **neon.com** (карта не нужна): регистрация через GitHub или Google → Create project → регион поближе к вашему сервису Render (например Frankfurt) → на странице проекта кнопка Connect → отключите «Connection pooling» → скопируйте строку вида `postgresql://пользователь:пароль@хост/база?sslmode=require`.
   Если используете базу Render: New → **PostgreSQL** → имя `bugtracker-db` → тариф Free → Create → скопируйте **Internal Database URL**.
3. New → **Web Service** → выберите репозиторий → Language: **Docker** (Dockerfile в корне найдётся сам) → тариф Free.
4. Environment → добавьте переменную `DATABASE_URL` = строка подключения из пункта 2 (Neon или Internal Database URL Render).
5. Create Web Service. Первая сборка занимает несколько минут. Адрес вида `https://bugtracker-xxxx.onrender.com`.
Ограничения бесплатного тарифа: сайт «засыпает» через 15 минут без запросов (первое открытие ~1 минута), бесплатная база со временем удаляется, загруженные файлы пропадают при каждом перезапуске.

## Вариант 2: свой сервер (VPS), данные сохраняются
1. Арендуйте сервер с Ubuntu 22.04 или 24.04 (от 1 ГБ памяти), подключитесь: `ssh root@IP`.
2. Установите Docker: `curl -fsSL https://get.docker.com | sh`.
3. `git clone <адрес вашего репозитория> && cd BugTracker`.
4. `cp .env.example .env`, откройте `nano .env` и впишите длинный пароль БД.
5. `docker compose -f docker-compose.prod.yml up -d --build`.
6. Откройте `http://IP-сервера`. Для HTTPS: направьте домен на IP, впишите домен в `Caddyfile` (см. комментарии в файле) и выполните `docker compose -f docker-compose.prod.yml up -d`.
Обновление после новых коммитов: `git pull && docker compose -f docker-compose.prod.yml up -d --build`.
Логи: `docker compose -f docker-compose.prod.yml logs -f app`.
Резервная копия базы: `docker compose -f docker-compose.prod.yml exec db pg_dump -U bugtracker bugtracker > backup.sql`.
