# Соответствие проектирования и кода

Как переносить изменения схем в проект: найти элемент в таблице, поправить указанный файл, затем обновить `API.md` и `js/mock.js`, если менялся формат данных.

## 1. Диаграмма классов -> код
| Класс на схеме | Класс в коде (`Data/Entities.cs`) | Таблица | Расхождения |
|---|---|---|---|
| User | `User` | `users` | На схеме `login`, в коде `Name` (в форме регистрации имя + почта). `login` в коде не нужен |
| Project | `Project` | `projects` | Схема: `title`, `description`. Код: `Name`, `RepoUrl` (репозиторий нужен для «Добавить ПО»). Поля `description` в макетах нет |
| ProjectMember | `ProjectMember` | `project_members` | Схема: отдельный `id`. Код: ключ (project_id, user_id), `id` не нужен |
| RoleType | `ProjectRole` | текст | `ADMIN/TESTER/DEVELOPER` на схеме = `Admin/Tester/Developer` в коде |
| Ticket | `Ticket` | `tickets` | На схеме нет `status` и `number` (#47), оба в коде есть и нужны. Связь Ticket-User нарисована как «один» (0..1), в коде много ответственных (`TicketAssignee`) |
| Priority | `TicketPriority` | текст | `LOW/MEDIUM/HIGH` = `Low/Medium/High` |
| Comment | `Comment` | `comments` | В коде добавлены `author` и `createdAt` (в окне тикета показываются автор и время) |
| Commit | `TicketCommit` | `ticket_commits` | На схеме есть `message`, в коде только `url`: текст сообщения без запроса к GitHub не получить (на экране «ПО» показывается «Коммит <хеш>») |
| Attachment | `Attachment` | `attachments` | Схема: `fileUrl`, `uploadDate`. Код: `StoredPath`, `FileName`, `ContentType`, `Size`, `UploadedById`, `CreatedAt` |
| нет на схеме | `Invitation` | `invitations` | Код приглашения (`code`, `expiresAt`, `revoked`) нужен для «Пригласить» и «Войти по коду» |
| нет на схеме | `ActivityLog` | `activity_log` | Источник блока «Последние обновления» |
| нет на схеме | `TicketStatus` | текст | `New, InProgress, InReview, Closed` |

Методы классов со схемы (`create`, `setPriority`, `assignDeveloper`, `attachFile`, `linkCommit`) в коде лежат в контроллерах и сервисах: `Controllers/TicketsController.cs`, `Services/TicketWorkflow.cs` (переходы статусов), `Services/ProjectAccess.cs` (права).

**Что исправить на схеме, чтобы она совпадала с работающей системой:** добавить `Ticket.status`, `Ticket.number`; сделать связь Ticket-User «много ко многим» (ответственные); заменить `User.login` на `name`; в `Project` указать `name`, `repoUrl`; добавить `Comment.author/createdAt`, класс `Invitation`; решить судьбу `Commit.message`.

## 2. Варианты использования -> экран -> API
| Вариант использования | Экран / окно (`js/pages`) | Метод API |
|---|---|---|
| Авторизоваться / зарегистрироваться | `login.js` | POST /api/auth/login, /register |
| Просмотреть список проектов, выбрать проект | `projects.js` | GET /api/projects, /api/projects/{id} |
| Создать проект, добавить ПО (ссылка на репозиторий) | `new-project.js` | POST /api/projects |
| Подключиться к проекту (код приглашения) | `join.js` | POST /api/projects/join |
| Удалить проект (админ) / покинуть проект | окна в `projects.js` | DELETE /api/projects/{id}, POST .../leave |
| Просмотреть список пользователей | `members.js` | GET .../members |
| Пригласить пользователя, сгенерировать код | окно в `members.js` | POST .../invitations |
| Присвоить / изменить роль, исключить | `members.js` | PUT .../members/{id}/role, DELETE .../members/{id} |
| Просмотреть список тикетов | `tickets.js` | GET .../tickets (без `status` закрытые скрыты) |
| Создать тикет (заголовок, описание, файлы) | `new-ticket.js` | POST .../tickets, POST /api/tickets/{id}/attachments |
| Указать приоритет | `ticket.js` (админ, кнопка «Сохранить») | PUT /api/tickets/{id} |
| Указать дедлайн | `ticket.js` (админ, календарь от сегодняшнего дня, сохраняется при выборе даты) | PUT /api/tickets/{id} |
| Назначить ответственного разработчика | окно в `ticket.js` | PUT .../assignees |
| Взять на себя исправление бага | `ticket.js` (разработчик, галочка) | POST .../take |
| Прикрепить ссылку на коммит | окно в `ticket.js` | POST .../commit |
| Отметить баг исправленным / вернуть в разработку | `ticket.js` (тестировщик) | POST .../accept, .../reject |
| Написать комментарий | `ticket.js` (все роли) | POST .../comments |
| Просмотреть ПО | `software.js` | GET .../software |

## 3. Статусы тикета
Новый -> (разработчик берёт) В процессе -> (прикреплён коммит) На проверке -> (тестировщик подтвердил) Закрыт. Из «На проверке» тестировщик возвращает тикет в «В процессе». Закрытый тикет скрыт из списка по умолчанию.
