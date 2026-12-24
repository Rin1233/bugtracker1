# Контракт API (по нему работает фронтенд)

Формат: JSON, имена полей в camelCase. Ошибки: код 4xx и тело `{ "error": "Текст для пользователя" }`.
Значения перечислений: роль `Admin | Developer | Tester`; статус `New | InProgress | InReview | Closed`; приоритет `High | Medium | Low`.
Даты: `deadline` как `"2026-11-08"`, остальные как ISO-время в UTC. Все методы, кроме регистрации и входа, требуют входа (иначе 401).
Права проверяются на сервере; фронтенд лишь скрывает лишние кнопки.

## Аккаунт (готов на этапе 1)
| Метод | Адрес | Тело → ответ |
|---|---|---|
| POST | /api/auth/register | `{name,email,password}` → `{id,email,name}` |
| POST | /api/auth/login | `{email,password}` → `{id,email,name}` |
| POST | /api/auth/logout | → 204 |
| GET / PUT | /api/me | PUT `{name,email,newPassword?}` → `{id,email,name}` |

## Проекты и команда (этап 2)
| Метод | Адрес | Тело → ответ | Кто |
|---|---|---|---|
| GET | /api/projects | → `[{id,name,role}]` (роль текущего пользователя) | любой |
| POST | /api/projects | `{name,repoUrl?}` (репозиторий: GitHub, GitLab или Bitbucket) → `{id,name,role:"Admin"}` | любой |
| GET | /api/projects/{id} | → `{id,name,repoUrl,role,counts:{New,InProgress,InReview,Closed} (главная страница больше не показывает счётчики),updates:[{ticketId,number,text,createdAt}]}` (3 последних) | участник |
| DELETE | /api/projects/{id} | → 204 | Admin |
| POST | /api/projects/{id}/leave | → 204 | участник |
| POST | /api/projects/join | `{code}` (регистр букв не важен) → `{id,name,role}`; ошибки 404 (нет кода), 410 (код использован, заменён или просрочен), 409 (уже участник). Код после входа гасится | любой |
| GET | /api/projects/{id}/members | → `[{userId,name,email,role}]` | участник |
| PUT | /api/projects/{id}/members/{userId}/role | `{role}` → 204 | Admin |
| DELETE | /api/projects/{id}/members/{userId} | → 204 | Admin |
| POST | /api/projects/{id}/invitations | → `{code,expiresAt}`; код действует 7 дней и подходит одному человеку; новый код отменяет все прежние коды проекта | Admin |

## Тикеты (этап 3)
| Метод | Адрес | Тело → ответ | Кто |
|---|---|---|---|
| GET | /api/projects/{id}/tickets?status&priority&assigneeId&deadlineFrom&deadlineTo&page&pageSize (без `status` закрытые тикеты скрыты) | → `{items:[{id,number,title,priority,status,deadline,assignees:[{id,name}]}],total,page,pageSize}` | участник |
| POST | /api/projects/{id}/tickets | `{title,description}` → тикет из списка | Tester |
| GET | /api/tickets/{id} | → `{id,projectId,number,title,description,status,priority,deadline,role,assignees:[{id,name}],attachments:[{id,fileName,size}],commits:[{id,url,createdAt}],comments:[{id,author,text,createdAt}]}` (`role` роль вызывающего в проекте) | участник |
| PUT | /api/tickets/{id} | `{priority,deadline}` (оба могут быть null; новый дедлайн не раньше сегодняшнего, иначе 400) → 204 | Admin |
| PUT | /api/tickets/{id}/assignees | `{userIds:[...]}` (только Developer) → 204. Новый тикет с ответственными становится «В процессе»; если ответственных не осталось, снова «Новый» | Admin |
| POST | /api/tickets/{id}/take | New/InProgress → InProgress, вызывающий становится ответственным | Developer |
| POST | /api/tickets/{id}/commit | `{url}` New или InProgress → InReview; ссылка на коммит GitHub (`.../владелец/репо/commit/хеш`), GitLab (`.../группа/репо/-/commit/хеш`) или Bitbucket (`.../владелец/репо/commits/хеш`) из репозитория проекта | Developer-ответственный |
| POST | /api/tickets/{id}/accept | InReview → Closed | Tester |
| POST | /api/tickets/{id}/reject | InReview → InProgress | Tester |
| POST | /api/tickets/{id}/comments | `{text}` → 204 | участник |
| POST | /api/tickets/{id}/attachments | multipart, поле `file` (до 10 МБ, до 5 файлов) → 204 | Tester, Admin |
| GET / DELETE | /api/attachments/{id} | скачать / удалить | участник / Tester, Admin |

## Обновления и ПО (этап 4)
| Метод | Адрес | Ответ |
|---|---|---|
| GET | /api/projects/{id}/updates?page&pageSize | `{items:[{ticketId,number,text,createdAt}],total,page,pageSize}` |
| GET | /api/projects/{id}/software?page&pageSize | `{repoUrl,items:[{ticketId,number,url,message?,createdAt}],total,page,pageSize}` |

Записи в `activity_log` создаются при: создании тикета, take, commit, accept, reject, назначении, комментарии.
Размер страницы по умолчанию 10. Список участников возвращается целиком, страницы режутся на клиенте.
