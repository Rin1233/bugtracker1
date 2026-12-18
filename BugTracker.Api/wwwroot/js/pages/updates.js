import { api } from '../api.js';
import { currentProject } from '../state.js';
import { esc } from '../utils.js';
import { timeAgo, pager, bindPager } from '../ui.js';

export async function renderUpdates(root) {
  const p = currentProject();
  if (!p) { location.hash = '#projects'; return; }
  let page = 1;
  await draw();

  async function draw() {
    const d = await api.get(`/api/projects/${p.id}/updates?page=${page}&pageSize=10`);
    const pages = Math.max(1, Math.ceil(d.total / d.pageSize));
    root.innerHTML = `<div class="pagehead"><a class="btn olive" href="#projects">‹ Назад</a><h1>Обновления проекта</h1></div>
      <div class="card"><div class="list">${d.items.length ? d.items.map(u =>
        `<a class="li" href="#ticket/${esc(u.ticketId)}"><span>#${esc(u.number)}</span><span>${esc(u.text)}</span><small>${esc(timeAgo(u.createdAt))}</small></a>`).join('')
        : '<p class="hint" style="padding:12px 14px">Обновлений пока нет.</p>'}</div>${pager(page, pages)}</div>`;
    bindPager(root, n => { page = n; draw(); });
  }
}
