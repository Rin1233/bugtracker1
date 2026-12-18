-- Справочная схема БД (для ER-диаграммы и проверки). Это НЕ способ создать базу:
-- реальные таблицы создаёт EF Core командой `dotnet ef migrations add Initial` (см. README).
-- Значения перечислений хранятся строками, как их записывает приложение.

CREATE TABLE users (
    id            uuid PRIMARY KEY,
    email         text NOT NULL UNIQUE,
    password_hash text NOT NULL,
    name          text NOT NULL,
    created_at    timestamptz NOT NULL
);

CREATE TABLE projects (
    id            uuid PRIMARY KEY,
    name          text NOT NULL,
    repo_url      text,
    created_by_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    created_at    timestamptz NOT NULL
);

CREATE TABLE project_members (
    project_id uuid NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    user_id    uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role       varchar(20) NOT NULL CHECK (role IN ('Admin','Developer','Tester')),
    joined_at  timestamptz NOT NULL,
    PRIMARY KEY (project_id, user_id)
);

CREATE TABLE invitations (
    id            uuid PRIMARY KEY,
    project_id    uuid NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    code          text NOT NULL UNIQUE,
    created_by_id uuid NOT NULL,
    expires_at    timestamptz NOT NULL,
    revoked       boolean NOT NULL DEFAULT false
);

CREATE TABLE tickets (
    id            uuid PRIMARY KEY,
    project_id    uuid NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    number        integer NOT NULL,
    title         text NOT NULL,
    description   text NOT NULL,
    status        varchar(20) NOT NULL CHECK (status IN ('New','InProgress','InReview','Closed')),
    priority      varchar(20) CHECK (priority IN ('High','Medium','Low')),
    deadline      date,
    created_by_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    created_at    timestamptz NOT NULL,
    updated_at    timestamptz NOT NULL,
    UNIQUE (project_id, number)
);

CREATE TABLE ticket_assignees (
    ticket_id uuid NOT NULL REFERENCES tickets(id) ON DELETE CASCADE,
    user_id   uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    PRIMARY KEY (ticket_id, user_id)
);

CREATE TABLE attachments (
    id             uuid PRIMARY KEY,
    ticket_id      uuid NOT NULL REFERENCES tickets(id) ON DELETE CASCADE,
    file_name      text NOT NULL,
    stored_path    text NOT NULL,
    content_type   text NOT NULL,
    size           bigint NOT NULL,
    uploaded_by_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    created_at     timestamptz NOT NULL
);

CREATE TABLE ticket_commits (
    id          uuid PRIMARY KEY,
    ticket_id   uuid NOT NULL REFERENCES tickets(id) ON DELETE CASCADE,
    url         text NOT NULL,
    added_by_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    created_at  timestamptz NOT NULL
);

CREATE TABLE comments (
    id         uuid PRIMARY KEY,
    ticket_id  uuid NOT NULL REFERENCES tickets(id) ON DELETE CASCADE,
    author_id  uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    text       text NOT NULL,
    created_at timestamptz NOT NULL
);

CREATE TABLE activity_log (
    id         uuid PRIMARY KEY,
    project_id uuid NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    ticket_id  uuid,
    user_id    uuid NOT NULL,
    type       text NOT NULL,
    created_at timestamptz NOT NULL
);
CREATE INDEX ix_activity_log_project_created ON activity_log (project_id, created_at);
