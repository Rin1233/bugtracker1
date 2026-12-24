// Демо-режим: имитация сервера в памяти браузера (данные пропадают при перезагрузке).
// Нужен, чтобы пройти все экраны, пока нет настоящих серверных методов. Формат ответов = API.md.
import { ApiError } from './api.js';

const ago = min => new Date(Date.now() - min * 60000).toISOString();
const PAGE_CODE = 'BUG-7K2Q';
const users = {
  u2: { id: 'u2', name: 'Петров', email: 'petrov@mail.com' },
  u3: { id: 'u3', name: 'Сидорова', email: 'sid@mail.com' },
  u4: { id: 'u4', name: 'Иванова М.', email: 'ivanova@mail.com' },
};
const db = {
  projects: [
    { id: 'p1', name: 'Интернет-магазин', repoUrl: 'https://github.com/team/shop', others: ['u2:Developer', 'u3:Tester'] },
    { id: 'p2', name: 'Лендинг', repoUrl: null, fixedRole: 'Developer', others: ['u2:Admin'] },
  ],
  tickets: [
    t(51, 'p1', 'Ошибка при загрузке фото', 'New', 'Medium', null, [], 5),
    t(49, 'p1', 'Поиск не находит товары', 'InProgress', 'High', '2026-11-08', ['u2'], 70),
    t(47, 'p1', 'Не работает кнопка «Подтвердить заказ»', 'InReview', 'High', '2026-11-08', ['u2'], 1500,
      'При нажатии на кнопку «Подтвердить заказ» на странице корзины ничего не происходит. В консоли — ошибка 500.'),
    t(44, 'p1', 'Съехала вёрстка в корзине', 'New', 'Low', null, [], 4000),
    t(40, 'p1', 'Не грузится превью фото', 'Closed', 'High', null, ['u2'], 4400),
  ],
  updates: [],
  invites: [],
  seq: 100,
};
function t(number, projectId, title, status, priority, deadline, assignees, ageMin, description = 'Описание бага: шаги воспроизведения и результат.') {
  return { id: `t${number}`, projectId, number, title, description, status, priority, deadline, assignees, createdAt: ago(ageMin),
    attachments: number === 47 ? [{ id: 'a1', fileName: 'console_error.png', size: 145408 }] : [],
    commits: number === 40 ? [{ id: 'c1', url: 'https://github.com/team/shop/commit/7be12d0', message: 'fix: загрузка превью фото (7be12d0)', createdAt: ago(4300) }] : [],
    comments: number === 47 ? [{ id: 'm1', authorId: 'u4', text: 'Воспроизводится только при оплате картой.', createdAt: ago(10) }] : [] };
}
db.updates.push(
  { projectId: 'p1', ticketId: 't51', number: 51, text: 'Добавлен комментарий — Иванова М.', createdAt: ago(10) },
  { projectId: 'p1', ticketId: 't49', number: 49, text: 'Тикет взят в работу — Петров', createdAt: ago(60) },
  { projectId: 'p1', ticketId: 't47', number: 47, text: 'Прикреплён коммит — Петров', createdAt: ago(1440) },
  { projectId: 'p1', ticketId: 't44', number: 44, text: 'Создан тикет — Сидорова', createdAt: ago(2900) },
  { projectId: 'p1', ticketId: 't40', number: 40, text: 'Исправление подтверждено — Иванова М.', createdAt: ago(4300) });

const localToday = () => { const d = new Date(); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; };
const load = () => { try { return JSON.parse(localStorage.getItem('bt.mockUser')); } catch { return null; } };
const fail = (msg, status) => { throw new ApiError(msg, status); };
const myRole = p => p.fixedRole || localStorage.getItem('bt.mockRole') || 'Admin';
const addUpdate = (tk, text) => db.updates.unshift({ projectId: tk.projectId, ticketId: tk.id, number: tk.number, text, createdAt: new Date().toISOString() });
const page = (items, q) => { const size = Number(q.get('pageSize')) || 10, n = Number(q.get('page')) || 1; return { items: items.slice((n - 1) * size, n * size), total: items.length, page: n, pageSize: size }; };

function members(p, me) {
  const rest = p.others.map(s => { const [id, role] = s.split(':'); return { userId: id, ...users[id], role }; });
  return [{ userId: me.id, name: me.name, email: me.email, role: myRole(p) }, ...rest];
}
const nameOf = (id, me) => id === me.id ? me.name : users[id]?.name ?? '?';
function listItem(tk, me) { return { id: tk.id, number: tk.number, title: tk.title, priority: tk.priority, status: tk.status, deadline: tk.deadline, assignees: tk.assignees.map(id => ({ id, name: nameOf(id, me) })) }; }

export async function mockRequest(method, url, body) {
  await new Promise(r => setTimeout(r, 120));
  const [path, qs] = url.split('?');
  const q = new URLSearchParams(qs || '');
  let m, me = load();
  const R = (meth, re) => method === meth && (m = path.match(re));

  if (R('POST', /^\/api\/auth\/(login|register)$/)) {
    const email = String(body.email || '').trim().toLowerCase();
    if (!email.includes('@') || String(body.password || '').length < 8)
      fail(m[1] === 'login' ? 'Неверная почта или пароль.' : 'Введите почту и пароль не короче 8 символов.', m[1] === 'login' ? 401 : 400);
    me = { id: 'u1', email, name: body.name || email.split('@')[0] };
    localStorage.setItem('bt.mockUser', JSON.stringify(me));
    return me;
  }
  if (R('POST', /^\/api\/auth\/logout$/)) { localStorage.removeItem('bt.mockUser'); return null; }
  if (!me) fail('Требуется вход.', 401);
  if (R('GET', /^\/api\/me$/)) return me;
  if (R('PUT', /^\/api\/me$/)) { me = { ...me, name: body.name, email: body.email }; localStorage.setItem('bt.mockUser', JSON.stringify(me)); return me; }

  if (R('GET', /^\/api\/projects$/)) return db.projects.map(p => ({ id: p.id, name: p.name, role: myRole(p) }));
  if (R('POST', /^\/api\/projects$/)) {
    const p = { id: `p${++db.seq}`, name: body.name, repoUrl: body.repoUrl, fixedRole: 'Admin', others: [] };
    db.projects.push(p); return { id: p.id, name: p.name, role: 'Admin' };
  }
  if (R('POST', /^\/api\/projects\/join$/)) {
    const typed = String(body.code).toUpperCase();
    const inv = db.invites.find(x => x.code === typed);
    if (inv) fail(inv.revoked ? 'Этот код уже использован или заменён новым. Попросите админа создать новый.' : 'Вы уже участник этого проекта.', inv.revoked ? 410 : 409);
    if (typed !== PAGE_CODE) fail('Код не найден. Проверьте, что он введён без ошибок.', 404);
    if (db.projects.some(p => p.name === 'Админ-панель')) fail('Вы уже участник этого проекта.', 409);
    const p = { id: `p${++db.seq}`, name: 'Админ-панель', repoUrl: null, fixedRole: 'Developer', others: ['u2:Admin'] };
    db.projects.push(p); return { id: p.id, name: p.name, role: 'Developer' };
  }
  if (R('GET', /^\/api\/projects\/([^/]+)$/)) {
    const p = db.projects.find(x => x.id === m[1]) ?? fail('Проект не найден.', 404);
    const counts = { New: 0, InProgress: 0, InReview: 0, Closed: 0 };
    db.tickets.filter(x => x.projectId === p.id).forEach(x => counts[x.status]++);
    return { id: p.id, name: p.name, repoUrl: p.repoUrl, role: myRole(p), counts, updates: db.updates.filter(u => u.projectId === p.id).slice(0, 3) };
  }
  if (R('DELETE', /^\/api\/projects\/([^/]+)$/)) { if (myRole(db.projects.find(x => x.id === m[1])) !== 'Admin') fail('Недостаточно прав.', 403); db.projects = db.projects.filter(x => x.id !== m[1]); return null; }
  if (R('POST', /^\/api\/projects\/([^/]+)\/leave$/)) { db.projects = db.projects.filter(x => x.id !== m[1]); return null; }
  if (R('GET', /^\/api\/projects\/([^/]+)\/members$/)) return members(db.projects.find(x => x.id === m[1]), me);
  if (R('PUT', /^\/api\/projects\/([^/]+)\/members\/([^/]+)\/role$/)) {
    const p = db.projects.find(x => x.id === m[1]); p.others = p.others.map(s => s.startsWith(m[2] + ':') ? `${m[2]}:${body.role}` : s); return null;
  }
  if (R('DELETE', /^\/api\/projects\/([^/]+)\/members\/([^/]+)$/)) { const p = db.projects.find(x => x.id === m[1]); p.others = p.others.filter(s => !s.startsWith(m[2] + ':')); return null; }
  if (R('POST', /^\/api\/projects\/([^/]+)\/invitations$/)) {
    const c = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789'; let code = 'BUG-'; for (let i = 0; i < 4; i++) code += c[Math.floor(Math.random() * c.length)];
    db.invites.filter(x => x.projectId === m[1]).forEach(x => { x.revoked = true; }); // новый код отменяет прежние
    db.invites.push({ code, projectId: m[1], revoked: false });
    return { code, expiresAt: new Date(Date.now() + 7 * 864e5).toISOString() };
  }
  if (R('GET', /^\/api\/projects\/([^/]+)\/updates$/)) return page(db.updates.filter(u => u.projectId === m[1]), q);
  if (R('GET', /^\/api\/projects\/([^/]+)\/software$/)) {
    const p = db.projects.find(x => x.id === m[1]);
    const items = db.tickets.filter(x => x.projectId === p.id).flatMap(x => x.commits.map(c => ({ ticketId: x.id, number: x.number, url: c.url, message: c.message, createdAt: c.createdAt })));
    return { repoUrl: p.repoUrl, ...page(items, q) };
  }
  if (R('GET', /^\/api\/projects\/([^/]+)\/tickets$/)) {
    let items = db.tickets.filter(x => x.projectId === m[1]).sort((a, b) => b.number - a.number);
    items = q.get('status') ? items.filter(x => x.status === q.get('status')) : items.filter(x => x.status !== 'Closed'); // закрытые скрыты по умолчанию
    if (q.get('priority')) items = items.filter(x => x.priority === q.get('priority'));
    if (q.get('assigneeId')) items = items.filter(x => x.assignees.includes(q.get('assigneeId')));
    if (q.get('deadlineFrom')) items = items.filter(x => x.deadline && x.deadline >= q.get('deadlineFrom'));
    if (q.get('deadlineTo')) items = items.filter(x => x.deadline && x.deadline <= q.get('deadlineTo'));
    const r = page(items, q); r.items = r.items.map(x => listItem(x, me)); return r;
  }
  if (R('POST', /^\/api\/projects\/([^/]+)\/tickets$/)) {
    const number = Math.max(0, ...db.tickets.filter(x => x.projectId === m[1]).map(x => x.number)) + 1;
    const tk = t(number, m[1], body.title, 'New', null, null, [], 0, body.description); db.tickets.push(tk);
    addUpdate(tk, `Создан тикет — ${me.name}`); return listItem(tk, me);
  }

  if (R('GET', /^\/api\/tickets\/([^/]+)$/)) {
    const tk = db.tickets.find(x => x.id === m[1]) ?? fail('Тикет не найден.', 404);
    return { ...listItem(tk, me), projectId: tk.projectId, description: tk.description, role: myRole(db.projects.find(p => p.id === tk.projectId)),
      attachments: tk.attachments, commits: tk.commits, comments: tk.comments.map(c => ({ ...c, author: nameOf(c.authorId, me) })) };
  }
  const T = re => R('POST', re) || R('PUT', re) || R('DELETE', re);
  if (T(/^\/api\/tickets\/([^/]+)(?:\/(take|commit|accept|reject|assignees|comments|attachments))?$/) && m) {
    const tk = db.tickets.find(x => x.id === m[1]) ?? fail('Тикет не найден.', 404);
    switch (m[2]) {
      case 'take': if (!['New', 'InProgress'].includes(tk.status)) fail('Тикет нельзя взять в работу.', 400);
        tk.status = 'InProgress'; if (!tk.assignees.includes(me.id)) tk.assignees.push(me.id); addUpdate(tk, `Тикет взят в работу — ${me.name}`); break;
      case 'commit': if (!['New', 'InProgress'].includes(tk.status)) fail('Коммит можно прикрепить, пока тикет в работе.', 400);
        tk.commits.push({ id: `c${++db.seq}`, url: body.url, message: 'fix: ' + body.url.split('/').pop(), createdAt: new Date().toISOString() });
        tk.status = 'InReview'; addUpdate(tk, `Прикреплён коммит — ${me.name}`); break;
      case 'accept': tk.status = 'Closed'; addUpdate(tk, `Исправление подтверждено — ${me.name}`); break;
      case 'reject': tk.status = 'InProgress'; addUpdate(tk, `Возвращён в разработку — ${me.name}`); break;
      case 'assignees': tk.assignees = body.userIds;
        if (tk.assignees.length && tk.status === 'New') tk.status = 'InProgress'; else if (!tk.assignees.length && tk.status === 'InProgress') tk.status = 'New';
        addUpdate(tk, `Назначены ответственные — ${me.name}`); break;
      case 'comments': tk.comments.push({ id: `m${++db.seq}`, authorId: me.id, text: body.text, createdAt: new Date().toISOString() });
        addUpdate(tk, `Добавлен комментарий — ${me.name}`); break;
      case 'attachments': { const f = body.get('file'); tk.attachments.push({ id: `a${++db.seq}`, fileName: f.name, size: f.size }); break; }
      default: if (method === 'PUT') {
        if (body.deadline && body.deadline !== tk.deadline && body.deadline < localToday()) fail('Дедлайн не может быть в прошлом. Выберите сегодняшнюю или более позднюю дату.', 400);
        tk.priority = body.priority; tk.deadline = body.deadline;
      }
    }
    return null;
  }
  if (R('DELETE', /^\/api\/attachments\/([^/]+)$/)) { db.tickets.forEach(x => { x.attachments = x.attachments.filter(a => a.id !== m[1]); }); return null; }
  fail(`Демо-режим: метод ${method} ${path} не реализован.`, 404);
}
