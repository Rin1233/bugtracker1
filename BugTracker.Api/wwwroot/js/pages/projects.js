import { api } from '../api.js';
import { state, currentProject, setProject, loadProjects } from '../state.js';
import { esc } from '../utils.js';
import { timeAgo, openModal, confirmDialog } from '../ui.js';
import { go } from '../router.js';
import { renderHeader } from '../components/header.js';

export async function renderProjects(root) {
  const p = currentProject();
  if (!p) {
    root.innerHTML = `<div class="card empty"><h2>У вас пока нет проектов</h2>
      <p class="hint">Создайте свой проект или присоединитесь по коду приглашения.</p>
      <div class="row center mt"><a class="btn olive" href="#new-project">Новый проект</a><a class="btn" href="#join">Войти по коду</a></div></div>`;
    return;
  }
  const info = await api.get(`/api/projects/${p.id}`);
  const isAdmin = p.role === 'Admin';

  root.innerHTML = `<div class="cols">
    <aside class="card">
      <h2>Мои проекты</h2>
      <div class="plist">${state.projects.map(x =>
        `<button class="pitem ${x.id === p.id ? 'on' : ''}" data-id="${esc(x.id)}">${esc(x.name)}${x.id === p.id ? '' : '<span>›</span>'}</button>`).join('')}</div>
      <a class="btn block mt" href="#join">Войти по коду</a>
      <a class="btn olive block" style="margin-top:10px" href="#new-project">Новый проект</a>
    </aside>
    <section class="card">
      <div class="row gap"><div class="titlebox">${esc(info.name)}</div><a class="btn" href="#members">Участники ›</a></div>
      <div class="row sp gap"><h2>Тикеты</h2><a class="btn ac" href="#tickets">Все тикеты</a></div>
      <div class="row sp mt gap"><h2>Последние обновления</h2><a class="btn ac" href="#updates">Посмотреть все</a></div>
      <div class="list">${info.updates?.length ? info.updates.map(u =>
        `<a class="li" href="#ticket/${esc(u.ticketId)}"><span>#${esc(u.number)}</span><span>${esc(u.text)}</span><small>${esc(timeAgo(u.createdAt))}</small></a>`).join('')
        : '<p class="hint" style="padding:12px 14px">Обновлений пока нет.</p>'}</div>
      <div class="row mt" style="margin-top:36px">
        <a class="btn ac grow" href="#software">Посмотреть ПО</a>
        ${isAdmin ? '<button class="btn olive" id="del">Удалить проект</button>' : '<button class="btn olive" id="leave">Покинуть проект</button>'}
      </div>
    </section></div>`;

  root.querySelectorAll('.pitem').forEach(b => b.addEventListener('click', () => {
    setProject(b.dataset.id); state.ticketFilter = {}; renderHeader(); go('#projects');
  }));
  root.querySelector('#leave')?.addEventListener('click', async () => {
    if (!await confirmDialog({ title: 'Покинуть проект?', text: `Вы больше не будете участником проекта «${info.name}».`, ok: 'Покинуть', danger: true })) return;
    try { await api.post(`/api/projects/${p.id}/leave`); await afterRemove(); } catch (e) { alert(e.message); }
  });
  root.querySelector('#del')?.addEventListener('click', () => {
    const m = openModal(`<h2>Удалить проект?</h2>
      <p>Тикеты, вложения и участники проекта «${esc(info.name)}» будут удалены без возможности восстановления.</p>
      <label for="dn">Введите название проекта для подтверждения</label><input id="dn" autocomplete="off">
      <div class="err" id="derr" hidden></div>
      <div class="row end mt"><button class="btn" id="dc">Отмена</button><button class="btn danger" id="dok" disabled>Удалить</button></div>`);
    const input = m.el.querySelector('#dn'), ok = m.el.querySelector('#dok');
    input.addEventListener('input', () => { ok.disabled = input.value.trim() !== info.name; });
    m.el.querySelector('#dc').addEventListener('click', m.close);
    ok.addEventListener('click', async () => {
      try { await api.del(`/api/projects/${p.id}`); m.close(); await afterRemove(); }
      catch (e) { const er = m.el.querySelector('#derr'); er.textContent = e.message; er.hidden = false; }
    });
  });
}

async function afterRemove() {
  setProject(null);
  await loadProjects();
  renderHeader();
  go('#projects');
}
