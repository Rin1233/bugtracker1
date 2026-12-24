import { api } from '../api.js';
import { state, currentProject } from '../state.js';
import { esc } from '../utils.js';
import { ROLE_TITLE } from '../labels.js';
import { openModal, confirmDialog, pager, bindPager } from '../ui.js';

const PAGE = 8;

export async function renderMembers(root) {
  const p = currentProject();
  if (!p) { location.hash = '#projects'; return; }
  const isAdmin = p.role === 'Admin';
  let page = 1;
  await draw();

  async function draw() {
    const members = await api.get(`/api/projects/${p.id}/members`);
    const pages = Math.max(1, Math.ceil(members.length / PAGE));
    page = Math.min(page, pages);
    const rows = members.slice((page - 1) * PAGE, page * PAGE).map(m => {
      const editable = isAdmin && m.userId !== state.user.id;
      return `<tr><td><span class="ul">${esc(m.name)}</span></td><td>${esc(m.email)}</td><td>${editable
        ? `<div class="row"><select data-role="${esc(m.userId)}" aria-label="Роль: ${esc(m.name)}">${Object.keys(ROLE_TITLE).map(r =>
            `<option value="${r}" ${r === m.role ? 'selected' : ''}>${ROLE_TITLE[r]}</option>`).join('')}</select>
           <button class="btn ac" data-kick="${esc(m.userId)}" data-name="${esc(m.name)}">Исключить</button></div>`
        : esc(ROLE_TITLE[m.role] ?? m.role)}</td></tr>`;
    }).join('');

    root.innerHTML = `<div class="row sp gap"><h1>Участники</h1>${isAdmin ? '<button class="btn ac" id="invite">Пригласить</button>' : ''}</div>
      <div class="card"><div class="tw"><table class="tbl"><thead><tr><th>Имя</th><th>Почта</th><th>Роль</th></tr></thead><tbody>${rows}</tbody></table></div>
      <p class="hint">Изменять роли и исключать участников может только админ проекта.</p>${pager(page, pages)}</div>`;

    bindPager(root, n => { page = n; draw(); });
    root.querySelector('#invite')?.addEventListener('click', openInvite);
    root.querySelectorAll('[data-role]').forEach(s => s.addEventListener('change', async () => {
      try { await api.put(`/api/projects/${p.id}/members/${s.dataset.role}/role`, { role: s.value }); }
      catch (e) { alert(e.message); draw(); }
    }));
    root.querySelectorAll('[data-kick]').forEach(b => b.addEventListener('click', async () => {
      if (!await confirmDialog({ title: 'Исключить участника?', text: `${b.dataset.name} потеряет доступ к проекту.`, ok: 'Исключить', danger: true })) return;
      try { await api.del(`/api/projects/${p.id}/members/${b.dataset.kick}`); draw(); } catch (e) { alert(e.message); }
    }));
  }

  async function openInvite() {
    const m = openModal(`<h2>Пригласить в проект</h2>
      <p class="hint">Передайте код человеку вне системы. Он вводит его на экране «Войти по коду».</p>
      <div class="code" id="code">…</div>
      <p class="hint" id="life"></p>
      <p class="hint">Код одноразовый: после входа по нему он перестаёт действовать. Новый код сразу отменяет предыдущий. Действует 7 дней.</p>
      <div class="err" id="err" hidden></div>
      <div class="row end"><button class="btn" id="regen">Создать новый код</button><button class="btn olive" id="done">Готово</button></div>`);
    const code = m.el.querySelector('#code'), err = m.el.querySelector('#err');
    async function gen() {
      err.hidden = true;
      try { const r = await api.post(`/api/projects/${p.id}/invitations`); code.textContent = r.code; m.el.querySelector('#life').textContent = 'Действует до ' + new Date(r.expiresAt).toLocaleString('ru-RU', { dateStyle: 'short', timeStyle: 'short' }) + '.'; }
      catch (e) { code.textContent = '—'; err.textContent = e.message; err.hidden = false; }
    }
    m.el.querySelector('#regen').addEventListener('click', gen);
    m.el.querySelector('#done').addEventListener('click', m.close);
    gen();
  }
}
