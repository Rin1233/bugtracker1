import { api } from '../api.js';
import { currentProject } from '../state.js';
import { esc } from '../utils.js';
import { timeAgo, pager, bindPager } from '../ui.js';

export async function renderSoftware(root) {
  const p = currentProject();
  if (!p) { location.hash = '#projects'; return; }
  let page = 1;
  await draw();

  async function draw() {
    const d = await api.get(`/api/projects/${p.id}/software?page=${page}&pageSize=10`);
    const pages = Math.max(1, Math.ceil(d.total / d.pageSize));
    root.innerHTML = `<div class="pagehead"><a class="btn olive" href="#projects">‹ Назад</a><h1>Программное обеспечение</h1></div>
      <div class="card"><h2>Репозиторий</h2>
        <p>${d.repoUrl ? `<a class="ul" style="color:var(--ac)" href="${esc(d.repoUrl)}" target="_blank" rel="noopener">${esc(d.repoUrl)}</a>` : '<span class="hint">Репозиторий не указан.</span>'}</p>
        <div class="tw mt"><table class="tbl"><thead><tr><th colspan="3">Коммиты, прикреплённые к тикетам</th></tr></thead><tbody>${d.items.length
          ? d.items.map(c => `<tr><td><a href="#ticket/${esc(c.ticketId)}">#${esc(c.number)}</a></td>
              <td><a href="${esc(c.url)}" target="_blank" rel="noopener">${esc(c.message || c.url)}</a></td><td>${esc(timeAgo(c.createdAt))}</td></tr>`).join('')
          : '<tr><td colspan="3" class="hint" style="padding:24px;text-align:center">Коммитов пока нет.</td></tr>'}</tbody></table></div>
        ${pager(page, pages)}</div>`;
    bindPager(root, n => { page = n; draw(); });
  }
}
