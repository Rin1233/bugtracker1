import { api } from '../api.js';
import { state, currentProject, setProject } from '../state.js';
import { esc } from '../utils.js';
import { STATUS, PRIORITIES } from '../labels.js';
import { fmtDate, prio, pager, bindPager } from '../ui.js';
import { go } from '../router.js';
import { renderHeader } from '../components/header.js';

export async function renderTickets(root) {
  const p = currentProject();
  if (!p) { location.hash = '#projects'; return; }
  const f = state.ticketFilter;
  const members = await api.get(`/api/projects/${p.id}/members`);
  await draw();

  async function draw() {
    const qs = new URLSearchParams({ page: f.page || 1, pageSize: 10 });
    for (const [k, v] of [['status', f.status], ['priority', f.priority], ['assigneeId', f.assigneeId], ['deadlineFrom', f.from], ['deadlineTo', f.to]]) if (v) qs.set(k, v);
    const data = await api.get(`/api/projects/${p.id}/tickets?${qs}`);
    const pages = Math.max(1, Math.ceil(data.total / data.pageSize));
    const sel = (id, label, opts, all = 'Все') => `<div><label for="${id}">${label}</label><select id="${id}"><option value="">${all}</option>${opts}</select></div>`;
    const opt = (v, text, cur) => `<option value="${esc(v)}" ${cur === v ? 'selected' : ''}>${esc(text)}</option>`;

    root.innerHTML = `<div style="max-width:300px;margin-bottom:16px"><select id="proj" aria-label="Проект">${state.projects.map(x =>
        `<option value="${esc(x.id)}" ${x.id === p.id ? 'selected' : ''}>${esc(x.name)}</option>`).join('')}</select></div>
      <div class="card">
        <div class="filters">
          ${sel('fs', 'Статус', Object.keys(STATUS).map(s => opt(s, STATUS[s], f.status)).join(''), 'Открытые')}
          ${sel('fp', 'Приоритет', PRIORITIES.map(s => opt(s, s, f.priority)).join(''))}
          ${sel('fa', 'Назначен', members.filter(m => m.role === 'Developer').map(m => opt(m.userId, m.name, f.assigneeId)).join(''))}
          <div><label for="ff">Дедлайн от</label><input id="ff" type="date" value="${esc(f.from ?? '')}"></div>
          <div><label for="ft">Дедлайн до</label><input id="ft" type="date" value="${esc(f.to ?? '')}"></div>
          <button class="btn ac" id="search">Поиск</button>
        </div>
        <div class="row sp gap"><h2>Тикеты</h2>${p.role === 'Tester' ? '<a class="btn olive" href="#new-ticket">Создать тикет</a>' : ''}</div>
        <div class="tw"><table class="tbl"><thead><tr><th>#</th><th>Заголовок</th><th>Приоритет</th><th>Статус</th><th>Назначен</th><th>Дедлайн</th></tr></thead><tbody>${data.items.length
          ? data.items.map(t => `<tr><td class="num">${esc(t.number)}</td><td><a href="#ticket/${esc(t.id)}">${esc(t.title)}</a></td><td>${prio(t.priority)}</td>
              <td>${esc(STATUS[t.status] ?? t.status)}</td><td>${t.assignees?.length ? esc(t.assignees.map(a => a.name).join(', ')) : '–'}</td><td>${fmtDate(t.deadline)}</td></tr>`).join('')
          : '<tr><td colspan="6" class="hint" style="text-align:center;padding:28px">Тикетов не найдено.</td></tr>'}</tbody></table></div>
        ${pager(f.page || 1, pages)}
        ${f.status === 'Closed' ? '' : '<p class="hint" style="text-align:center">Закрытые тикеты скрыты. Чтобы их увидеть, выберите статус «Закрыт».</p>'}</div>`;

    root.querySelector('#proj').addEventListener('change', e => {
      setProject(e.target.value); state.ticketFilter = {}; renderHeader(); go('#tickets');
    });
    root.querySelector('#search').addEventListener('click', () => {
      Object.assign(f, { status: root.querySelector('#fs').value, priority: root.querySelector('#fp').value,
        assigneeId: root.querySelector('#fa').value, from: root.querySelector('#ff').value, to: root.querySelector('#ft').value, page: 1 });
      draw();
    });
    bindPager(root, n => { f.page = n; draw(); });
  }
}
